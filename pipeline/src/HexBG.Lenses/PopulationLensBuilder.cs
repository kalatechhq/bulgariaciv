using System.Globalization;

using HexBG.Geo;
using HexBG.Sources;

using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Prepared;

namespace HexBG.Lenses;

/// <summary>
/// Builds the population lens from the NSI 2025 final data (issue #3): municipality population
/// as of 31.12.2025 and 31.12.2015, change 2015-2025, density on the ADM2 geometry areas in the
/// equal-area projection, and 65+ from the working-age table. Reconciliation is exact: the sum
/// over municipalities and the file's own country row must both equal the published official
/// national total, or the build fails. Hex values are sums of settlement point values only —
/// municipality values are never smeared onto hexes.
/// </summary>
public static class PopulationLensBuilder
{
    /// <summary>The published official national total as of 31.12.2025 (NSI press release, final data: https://www.nsi.bg/press-release/naselenie-i-demografski-procesi-2025-godina-okonchatelni-danni-9002).</summary>
    public const long OfficialNationalTotal2025 = 6423207;

    private static readonly GeometryFactory Gf = new();

    /// <summary>
    /// Maps every obshtina ЕКАТТЕ code to its ADM2 feature by majority vote of its settlements'
    /// coordinates (point-in-polygon on the #2 geometry, joined through the ЕКАТТЕ spine).
    /// </summary>
    /// <param name="spine">The ЕКАТТЕ spine with settlement coordinates.</param>
    /// <param name="adm2">The ADM2 geometry layer from issue #2.</param>
    /// <returns>Obshtina ЕКАТТЕ code → ADM2 feature.</returns>
    public static IReadOnlyDictionary<string, AdminFeature> MapObshtinasToAdm2(SpineLoadResult spine, AdminLayer adm2)
    {
        // compare in the equal-area projected plane, where the settlement points are projected too
        var prepared = adm2.Features
            .Select(f => (Feature: f, Prepared: PreparedGeometryFactory.Prepare(BulgariaProjection.Project(f.Geometry))))
            .ToList();

        // Latin names of each obshtina's settlements, used only to disambiguate boundary ties
        var nameEnByObshtina = spine.Settlements
            .Where(s => s.Obshtina is not null && s.NameEn is not null)
            .GroupBy(s => s.Obshtina!)
            .ToDictionary(g => g.Key, g => g.Select(s => s.NameEn!).ToHashSet(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);

        var votes = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
        foreach (var settlement in spine.Settlements)
        {
            if (settlement.Obshtina is null || settlement.Lon is null || settlement.Lat is null)
            {
                continue;
            }

            var point = Gf.CreatePoint(BulgariaProjection.Forward(settlement.Lon.Value, settlement.Lat.Value));
            var covering = prepared.Where(p => p.Prepared.Covers(point)).ToList();
            if (covering.Count == 0)
            {
                continue;
            }

            // a point on a shared boundary is covered by both neighbours: vote for the nearest centroid
            var chosen = covering.Count == 1
                ? covering[0].Feature
                : covering
                    .OrderBy(p => p.Feature.Geometry.Centroid.Distance(point))
                    .ThenBy(p => p.Feature.ShapeId, StringComparer.Ordinal)
                    .First().Feature;

            if (!votes.TryGetValue(settlement.Obshtina, out var counts))
            {
                votes[settlement.Obshtina] = counts = new Dictionary<string, int>(StringComparer.Ordinal);
            }

            counts[chosen.ShapeId] = counts.TryGetValue(chosen.ShapeId, out var current) ? current + 1 : 1;
        }

        var map = new Dictionary<string, AdminFeature>(StringComparer.OrdinalIgnoreCase);

        // obshtinas whose settlements got no polygon coverage (boundary mismatch): fall back to
        // the ADM2 shapeName matching one of the obshtina's settlement Latin names, when unique
        foreach (var (obshtina, names) in nameEnByObshtina)
        {
            if (votes.ContainsKey(obshtina))
            {
                continue;
            }

            var byName = adm2.Features.Where(f => names.Contains(f.ShapeName)).ToList();
            if (byName.Count == 1)
            {
                map[obshtina] = byName[0];
            }
        }

        foreach (var (obshtina, counts) in votes)
        {
            var best = counts.OrderByDescending(kv => kv.Value).ToList();
            if (best.Count > 1 && best[0].Value == best[1].Value)
            {
                // boundary tie (e.g. община Сопот with one settlement per neighbouring polygon):
                // disambiguate by the ADM2 shapeName matching one of the obshtina's settlement Latin names
                var tied = best.Select(kv => kv.Key).ToList();
                var byName = tied.Where(id => adm2.Features.Single(f => f.ShapeId == id).ShapeName is { } shapeName
                        && nameEnByObshtina.TryGetValue(obshtina, out var names) && names.Contains(shapeName)).ToList();
                if (byName.Count == 1)
                {
                    map[obshtina] = adm2.Features.Single(f => f.ShapeId == byName[0]);
                    continue;
                }

                throw new InvalidDataException(
                    $"Obshtina '{obshtina}' has an unresolved tie between ADM2 features {string.Join(", ", tied)} ({best[0].Value} settlements each)");
            }

            map[obshtina] = adm2.Features.Single(f => f.ShapeId == best[0].Key);
        }

        // if two obshtinas claim the same ADM2 feature (geometry boundary mismatch), the one with
        // more settlement votes keeps it; the other stays unmapped and is exposed, never guessed
        foreach (var claimed in map.GroupBy(kv => kv.Value.ShapeId, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            var keep = claimed
                .OrderByDescending(kv => votes.TryGetValue(kv.Key, out var c) ? c.Values.Max() : 0)
                .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                .First();
            foreach (var kv in claimed)
            {
                if (!string.Equals(kv.Key, keep.Key, StringComparison.OrdinalIgnoreCase))
                {
                    map.Remove(kv.Key);
                }
            }
        }

        return map;
    }

    /// <summary>
    /// Sums point-referenced settlement values into their hexes. A settlement without a value
    /// contributes nothing (missing is null) and is counted; no administrative value is ever
    /// spread over the hexes.
    /// </summary>
    /// <param name="settlementHexIds">The settlement ЕКАТТЕ → hex id assignment from the #2 build.</param>
    /// <param name="settlementValues">Point-referenced values by settlement ЕКАТТЕ (null = missing).</param>
    /// <returns>The per-hex sums and the with/without value counts.</returns>
    public static HexAggregation AggregateToHexes(
        IReadOnlyDictionary<string, string> settlementHexIds,
        IReadOnlyDictionary<string, double?> settlementValues)
    {
        var values = new Dictionary<string, double>(StringComparer.Ordinal);
        var withValue = 0;
        var withoutValue = 0;
        foreach (var (ekatte, hexId) in settlementHexIds)
        {
            var value = settlementValues.TryGetValue(ekatte, out var v) ? v : null;
            if (value is null)
            {
                withoutValue++;
                continue;
            }

            withValue++;
            values[hexId] = values.TryGetValue(hexId, out var current) ? current + value.Value : value.Value;
        }

        return new HexAggregation(values, withValue, withoutValue);
    }

    /// <summary>
    /// Builds the population lens result; throws <see cref="InvalidDataException"/> when the
    /// reconciliation against the published official national total fails (the build fails).
    /// </summary>
    /// <param name="spine">The ЕКАТТЕ spine.</param>
    /// <param name="population2025">Pop_6.1.1 sheet 2025 (final data as of 31.12.2025).</param>
    /// <param name="population2015">Pop_6.1.1 sheet 2015, for the 2015-2025 change.</param>
    /// <param name="workingAge2025">Pop_6.1.10 sheet 2025, for 65+ per municipality.</param>
    /// <param name="adm2">The ADM2 geometry layer from issue #2.</param>
    /// <param name="settlementHexIds">The settlement ЕКАТТЕ → hex id assignment.</param>
    /// <param name="settlementValues">Settlement point values (empty when no machine-readable settlement source exists).</param>
    /// <param name="settlementYear">The vintage year of the settlement point values (e.g. the GRAO register snapshot year); defaults to 2025.</param>
    /// <param name="settlementSourceIds">The manifest source ids behind the settlement point values; defaults to the NSI population sources.</param>
    /// <param name="officialTotal">The published official national total; defaults to 6,423,207 (31.12.2025 final).</param>
    /// <returns>The built lens result with the reconciliation figures.</returns>
    public static PopulationLensResult Build(
        SpineLoadResult spine,
        TerritorialPopulationTable population2025,
        TerritorialPopulationTable population2015,
        WorkingAgeTable workingAge2025,
        AdminLayer adm2,
        IReadOnlyDictionary<string, string> settlementHexIds,
        IReadOnlyDictionary<string, double?> settlementValues,
        int? settlementYear = null,
        IReadOnlyList<string>? settlementSourceIds = null,
        long? officialTotal = null)
    {
        var official = officialTotal ?? OfficialNationalTotal2025;
        var obshtinaAdm2 = MapObshtinasToAdm2(spine, adm2);

        var obshtinas = spine.Settlements
            .Where(s => s.Obshtina is not null && s.ObshtinaName is not null)
            .Select(s => (Code: s.Obshtina!, Name: SpineTerritoryIndex.NormalizeName(s.ObshtinaName)))
            .Distinct()
            .OrderBy(o => o.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var municipalities = new List<MunicipalityLensValue>(obshtinas.Count);
        var withoutPopulation = new List<string>();
        var withoutAdm2 = new List<string>();
        long sum = 0;
        foreach (var (code, name) in obshtinas)
        {
            population2025.Municipalities.TryGetValue(code, out var p25);
            population2015.Municipalities.TryGetValue(code, out var p15);
            var pop25 = p25?.Population;
            var pop15 = p15?.Population;
            int? change = pop25 is not null && pop15 is not null ? pop25.Value - pop15.Value : null;
            var over65 = workingAge2025.Municipalities.TryGetValue(code, out var wa) ? wa.Over : null;

            var shapeId = string.Empty;
            double? density = null;
            if (obshtinaAdm2.TryGetValue(code, out var feature))
            {
                shapeId = feature.ShapeId;
                var areaKm2 = BulgariaProjection.Project(feature.Geometry).Area / 1e6;
                if (pop25 is not null)
                {
                    density = pop25.Value / areaKm2;
                }
            }
            else
            {
                withoutAdm2.Add(code);
            }

            if (pop25 is null)
            {
                withoutPopulation.Add(code);
            }
            else
            {
                sum += pop25.Value;
            }

            municipalities.Add(new MunicipalityLensValue(code, shapeId, name, pop25, pop15, change, density, over65));
        }

        // reconciliation (docs/METHOD.md): exact equality with the published official total, and the file's own country row must agree
        if (sum != official)
        {
            throw new InvalidDataException(
                $"Population reconciliation failed: sum over municipalities is {sum} but the published official national total is {official} (NSI press release 9002, 31.12.2025 final data)");
        }

        if (population2025.CountryTotal is null || (long)population2025.CountryTotal.Value != official)
        {
            throw new InvalidDataException(
                $"Population reconciliation failed: the file's country row is {population2025.CountryTotal?.ToString(CultureInfo.InvariantCulture) ?? "missing"} but the published official national total is {official}");
        }

        var hexPopulation = AggregateToHexes(settlementHexIds, settlementValues);
        var totalAreaKm2 = obshtinaAdm2.Values.Sum(f => BulgariaProjection.Project(f.Geometry).Area / 1e6);
        return new PopulationLensResult(
            municipalities,
            sum,
            official,
            population2025.CountryTotal,
            withoutPopulation,
            withoutAdm2,
            obshtinaAdm2,
            hexPopulation,
            settlementYear ?? 2025,
            settlementSourceIds ?? new[] { SourceRegistry.NsiPopulationByMunicipalityId, SourceRegistry.NsiPopulation2025FinalId },
            totalAreaKm2);
    }

    internal static int? ToInt(double? total, string xlsxPath, int year)
    {
        if (total is null)
        {
            return null;
        }

        if (total.Value % 1 != 0)
        {
            throw new InvalidDataException($"Non-integer population {total.Value.ToString(CultureInfo.InvariantCulture)} in {xlsxPath} sheet {year}");
        }

        return (int)total.Value;
    }
}

using HexBG.Geo;
using HexBG.Sources;
using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Prepared;
using NetTopologySuite.Index.Strtree;

namespace HexBG.Lenses;

/// <summary>
/// Builds the issue #5 economy lenses from the cached registered sources. Both lenses are
/// administrative statistics displayed at their own level only (adm2 municipalities, adm1 oblasts)
/// — never smeared onto hexes. Values are keyed by the geoBoundaries shapeID resolved through the
/// ЕКАТТЕ spine (settlement point-in-polygon, majority vote). Each lens is reconciled against the
/// published national total and the build fails on mismatch.
/// </summary>
public static class EconomyLensBuilder
{
    public const string UnemploymentLensId = "unemployment-rate";
    public const string GdpLensId = "gdp-per-capita";

    public static EconomyLensResult Build(
        IReadOnlyDictionary<string, string> cachePaths,
        SpineLoadResult spine,
        AdminLayer adm1,
        AdminLayer adm2)
    {
        var az = AzUnemploymentLens.Load(cachePaths[SourceRegistry.AzUnemployment2025Id], spine);
        az.Reconciliation.EnsureMatches();
        var gdp = NsiGdpLens.Load(cachePaths[SourceRegistry.NsiGdpRegional2024Id], NsiGdpLens.VintageYear);
        gdp.Reconciliation.EnsureMatches();

        var obshtinaToAdm2 = PopulationLensBuilder.MapObshtinasToAdm2(spine, adm2);
        var oblastToAdm1 = MapKeysToLayer(spine.Settlements, adm1, s => s.Oblast);

        var rateByObshtina = az.Municipalities.ToDictionary(m => m.ObshtinaCode, m => m.RatePercent, StringComparer.Ordinal);
        var unemploymentValues = new Dictionary<string, double?>(StringComparer.Ordinal);
        foreach (var feature in adm2.Features)
        {
            unemploymentValues[feature.ShapeId] =
                obshtinaToAdm2.FirstOrDefault(pair => pair.Value.ShapeId == feature.ShapeId).Key is { } obshtina
                && rateByObshtina.TryGetValue(obshtina, out var rate)
                    ? rate
                    : null;
        }

        var oblastToNuts3 = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var settlement in spine.Settlements)
        {
            if (settlement.Oblast is not null && settlement.Nuts3 is not null)
            {
                oblastToNuts3.TryAdd(settlement.Oblast, settlement.Nuts3);
            }
        }

        var gdpByNuts3 = gdp.Regions.ToDictionary(r => r.Nuts3, r => r.PerCapitaEur, StringComparer.Ordinal);
        var gdpValues = new Dictionary<string, double?>(StringComparer.Ordinal);
        foreach (var feature in adm1.Features)
        {
            gdpValues[feature.ShapeId] =
                oblastToAdm1.FirstOrDefault(pair => pair.Value.ShapeId == feature.ShapeId).Key is { } oblast
                && oblastToNuts3.TryGetValue(oblast, out var nuts3)
                && gdpByNuts3.TryGetValue(nuts3, out var perCapita)
                    ? perCapita
                    : null;
        }

        var unemployment = new LensDefinition(
            UnemploymentLensId,
            "adm2",
            AzUnemploymentLens.VintageYear,
            "viridis",
            new BilingualText("Равнище на безработица по общини", "Unemployment rate by municipality"),
            new BilingualText("% от икономически активното население", "% of economically active population"),
            "economy",
            new[] { SourceRegistry.AzUnemployment2025Id },
            UnemploymentLensId + ".json",
            unemploymentValues);
        var gdpLens = new LensDefinition(
            GdpLensId,
            "adm1",
            NsiGdpLens.VintageYear,
            "viridis",
            new BilingualText("БВП на човек от населението по области", "GDP per capita by region"),
            new BilingualText("евро", "EUR"),
            "economy",
            new[] { SourceRegistry.NsiGdpRegional2024Id },
            GdpLensId + ".json",
            gdpValues);

        var obshtinasWithoutAdm2 = spine.Settlements
            .Select(s => s.Obshtina)
            .Where(o => o is not null && !obshtinaToAdm2.ContainsKey(o))
            .Cast<string>()
            .Distinct(StringComparer.Ordinal)
            .OrderBy(o => o, StringComparer.Ordinal)
            .ToList();
        var oblastsWithoutAdm1 = spine.Settlements
            .Select(s => s.Oblast)
            .Where(o => o is not null && !oblastToAdm1.ContainsKey(o))
            .Cast<string>()
            .Distinct(StringComparer.Ordinal)
            .OrderBy(o => o, StringComparer.Ordinal)
            .ToList();

        return new EconomyLensResult(
            unemployment,
            gdpLens,
            az.Reconciliation,
            gdp.Reconciliation,
            az.UnmatchedNames,
            az.AmbiguousObshtina,
            obshtinasWithoutAdm2,
            oblastsWithoutAdm1);
    }

    /// <summary>Maps ЕКАТТЕ admin keys (oblast codes) to ADM1 features by majority point-in-polygon vote of the key's settlements.</summary>
    private static Dictionary<string, AdminFeature> MapKeysToLayer(IReadOnlyList<Settlement> settlements, AdminLayer layer, Func<Settlement, string?> keyOf)
    {
        var tree = new STRtree<AdminFeature>();
        var prepared = new Dictionary<AdminFeature, IPreparedGeometry>(ReferenceEqualityComparer.Instance);
        foreach (var feature in layer.Features)
        {
            var geometry = BulgariaProjection.Project(feature.Geometry);
            tree.Insert(geometry.EnvelopeInternal, feature);
            prepared[feature] = PreparedGeometryFactory.Prepare(geometry);
        }

        tree.Build();
        var factory = new GeometryFactory();
        var tally = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        foreach (var settlement in settlements)
        {
            var key = keyOf(settlement);
            if (key is null || settlement.Lon is null || settlement.Lat is null)
            {
                continue;
            }

            var point = factory.CreatePoint(BulgariaProjection.Forward(settlement.Lon.Value, settlement.Lat.Value));
            foreach (var candidate in tree.Query(point.EnvelopeInternal).Cast<AdminFeature>())
            {
                if (!prepared[candidate].Covers(point))
                {
                    continue;
                }

                if (!tally.TryGetValue(key, out var byShape))
                {
                    byShape = new Dictionary<string, int>(StringComparer.Ordinal);
                    tally[key] = byShape;
                }

                byShape[candidate.ShapeId] = byShape.TryGetValue(candidate.ShapeId, out var count) ? count + 1 : 1;
                break;
            }
        }

        var map = new Dictionary<string, AdminFeature>(StringComparer.Ordinal);
        foreach (var (key, byShape) in tally)
        {
            var best = byShape.OrderByDescending(pair => pair.Value).First();
            map[key] = layer.Features.First(f => f.ShapeId == best.Key);
        }

        return map;
    }
}

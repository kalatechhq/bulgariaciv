using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using HexBG.Geo;
using HexBG.Lenses;
using HexBG.Sources;
using NetTopologySuite.Geometries;

namespace HexBG.Pipeline;

/// <summary>
/// Builds the derived artifacts of issue #2 from the downloaded (cached) sources:
/// the ЕКАТТЕ spine table, the administrative geometry copies, the equal-area hex grid
/// and the settlement-to-hex assignment. Writes them to the out dir (never the repo cache).
/// </summary>
public static class DerivedBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static BuildSummary Build(IReadOnlyDictionary<string, string> cachePaths, string outDir)
    {
        Directory.CreateDirectory(outDir);
        var adminDir = Path.Combine(outDir, "admin");
        Directory.CreateDirectory(adminDir);

        var spine = EkatteSpine.Load(cachePaths[SourceRegistry.EkatteSpineId], cachePaths[SourceRegistry.EkatteLocationsId]);

        var adm0 = AdminGeometry.Load(cachePaths[SourceRegistry.GeoBoundariesAdm0Id], "ADM0");
        var adm1 = AdminGeometry.Load(cachePaths[SourceRegistry.GeoBoundariesAdm1Id], "ADM1");
        var adm2 = AdminGeometry.Load(cachePaths[SourceRegistry.GeoBoundariesAdm2Id], "ADM2");
        File.Copy(cachePaths[SourceRegistry.GeoBoundariesAdm0Id], Path.Combine(adminDir, "adm0.geojson"), overwrite: true);
        File.Copy(cachePaths[SourceRegistry.GeoBoundariesAdm1Id], Path.Combine(adminDir, "adm1.geojson"), overwrite: true);
        File.Copy(cachePaths[SourceRegistry.GeoBoundariesAdm2Id], Path.Combine(adminDir, "adm2.geojson"), overwrite: true);

        var country = adm0.Features.Select(f => f.Geometry).Aggregate((a, b) => a.Union(b));
        var countryProjected = BulgariaProjection.Project(country);
        var allHexes = HexGrid.Generate(countryProjected.EnvelopeInternal);
        var landHexes = HexGrid.Land(allHexes, countryProjected);
        var index = new HexIndex(allHexes);

        var assigned = 0;
        var unassigned = 0;
        var settlements = new List<Settlement>(spine.Settlements.Count);
        foreach (var s in spine.Settlements)
        {
            if (s.Lon is null || s.Lat is null)
            {
                settlements.Add(s);
                continue;
            }

            var cell = index.Find(BulgariaProjection.Forward(s.Lon.Value, s.Lat.Value));
            if (cell is null)
            {
                unassigned++;
                settlements.Add(s);
            }
            else
            {
                assigned++;
                settlements.Add(s with { HexId = cell.Id });
            }
        }

        WriteSpine(Path.Combine(outDir, "spine.json"), settlements);
        WriteHexGrid(Path.Combine(outDir, "hexgrid.geojson"), allHexes, landHexes);

        var electionsDir = Path.Combine(outDir, "elections");
        var lensesDir = Path.Combine(outDir, "lenses");
        Directory.CreateDirectory(electionsDir);
        Directory.CreateDirectory(lensesDir);
        var elections = new List<ElectionsDetail>();
        foreach (var round in CikRound.All)
        {
            var electionRound = CikExport.Load(cachePaths[round.SourceId], round);

            // reconciliation against the published official national totals: on mismatch this throws and the build fails
            var reconciliation = ElectionsReconciliation.Reconcile(electionRound);
            var lensResult = ElectionsLens.Build(electionRound, spine.Settlements, allHexes);
            var detail = ElectionsDetail.From(lensResult, reconciliation);
            elections.Add(detail);
            File.WriteAllText(Path.Combine(electionsDir, round.Id + ".json"), JsonSerializer.Serialize(detail, JsonOptions) + Environment.NewLine);
            foreach (var (fileName, json) in ElectionsLensFiles.ForRound(lensResult))
            {
                File.WriteAllText(Path.Combine(lensesDir, fileName), json.ToJsonString(JsonOptions) + Environment.NewLine);
            }
        }

        // the population lens (issue #3) from the NSI 2025 final data; Build throws when the
        // reconciliation against the published official national total fails, so the build fails
        var spineIndex = SpineTerritoryIndex.FromSpine(spine);
        var population2025 = TerritorialPopulationTable.Load(cachePaths[SourceRegistry.NsiPopulationByMunicipalityId], 2025, spineIndex);
        var population2015 = TerritorialPopulationTable.Load(cachePaths[SourceRegistry.NsiPopulationByMunicipalityId], 2015, spineIndex);
        var workingAge2025 = WorkingAgeTable.Load(cachePaths[SourceRegistry.NsiPopulationWorkingAgeId], 2025, spineIndex);
        var settlementHexIds = settlements
            .Where(s => s.HexId is not null)
            .ToDictionary(s => s.Ekatte, s => s.HexId!, StringComparer.Ordinal);

        // settlement-level population comes from the GRAO register (issue #4): the quarterly settlement
        // table is the only machine-readable settlement source (NSI's settlement-level 31.12 figures are
        // INFOSTAT-only, avoided per docs/SOURCES.md — see docs/METHOD.md). Hex values are sums of these
        // permanent-address point values per hex; register zeros map to null (missing is null, never zero)
        // and municipality values are never smeared onto hexes
        var graoSettlements = GraoTableParser.ParseSettlementTable(cachePaths[SourceRegistry.GraoSettlements20260915Id]);
        var graoMatch = GraoSettlementResolver.Resolve(spine, graoSettlements);
        var settlementValues = graoMatch.PermanentByEkatte
            .ToDictionary(kv => kv.Key, kv => (double?)(kv.Value == 0 ? null : kv.Value), StringComparer.Ordinal);
        var populationLens = PopulationLensBuilder.Build(
            spine,
            population2025,
            population2015,
            workingAge2025,
            adm2,
            settlementHexIds,
            settlementValues,
            settlementYear: graoSettlements.SnapshotDate.Year,
            settlementSourceIds: new[] { SourceRegistry.GraoSettlements20260915Id });
        foreach (var lens in PopulationLenses.Create(populationLens))
        {
            LensWriter.Write(lensesDir, lens);
        }

        // the economy lenses (issue #5): unemployment by municipality (AZ 2025) and GDP per
        // capita by region (NSI 2024); Build throws when a reconciliation against the published
        // national total fails, so the build fails
        var economy = EconomyLensBuilder.Build(cachePaths, spine, adm1, adm2);
        LensWriter.Write(lensesDir, economy.Unemployment);
        LensWriter.Write(lensesDir, economy.Gdp);
        var economyLensLines = new List<string>
        {
            $"lens {economy.Unemployment.Id} ({economy.Unemployment.Level}, {economy.Unemployment.Year}): reconciliation {economy.UnemploymentReconciliation.Describe()}; unmatched names {economy.UnmatchedAzNames.Count}, ambiguous obshtina {economy.AmbiguousAzObshtina.Count}, obshtinas without ADM2 {economy.ObshtinasWithoutAdm2.Count}, null values {economy.Unemployment.Values.Values.Count(v => v is null)} of {economy.Unemployment.Values.Count}",
            $"lens {economy.Gdp.Id} ({economy.Gdp.Level}, {economy.Gdp.Year}): reconciliation {economy.GdpReconciliation.Describe()}; oblasts without ADM1 {economy.OblastsWithoutAdm1.Count}, null values {economy.Gdp.Values.Values.Count(v => v is null)} of {economy.Gdp.Values.Count}",
        };

        // the remaining issue #24 lenses: the Census 2021 adm2 lenses in their own "census2021"
        // group; Build throws when a theme table's reconciliation against the published country
        // total fails, so the build fails
        var census2021 = Census2021LensBuilder.Build(cachePaths, spine, adm2);
        foreach (var lens in census2021.Lenses)
        {
            LensWriter.Write(lensesDir, lens);
        }

        var census2021LensLines = new List<string>
        {
            $"lens group {Census2021LensBuilder.Group}: {census2021.Lenses.Count} lenses ({string.Join(", ", census2021.Lenses.Select(l => l.Id))}); reconciliations: {string.Join("; ", census2021.Reconciliations.Select(r => r.Describe()))}; obshtinas without ADM2 {census2021.ObshtinasWithoutAdm2.Count}",
        };

        var summary = new BuildSummary(
            SettlementsTotal: settlements.Count,
            WithCoordinates: settlements.Count - spine.WithoutCoordinates.Count,
            WithoutCoordinates: spine.WithoutCoordinates,
            Adm0Features: adm0.Features.Count,
            Adm1Features: adm1.Features.Count,
            Adm2Features: adm2.Features.Count,
            GridHexes: allHexes.Count,
            LandHexes: landHexes.Count,
            SettlementsAssignedToHex: assigned,
            SettlementsUnassigned: unassigned,
            Elections: elections,
            LensMunicipalities: populationLens.Municipalities.Count,
            LensNationalSum: populationLens.NationalSum2025,
            LensOfficialTotal: populationLens.OfficialNationalTotal2025,
            LensFileCountryTotal: populationLens.FileCountryTotal2025 ?? double.NaN,
            LensAreaKm2: populationLens.TotalAreaKm2,
            LensSettlementsWithValue: populationLens.HexPopulation.SettlementsWithValue,
            LensSettlementsWithoutValue: populationLens.HexPopulation.SettlementsWithoutValue,
            LensObshtinasWithoutAdm2: populationLens.ObshtinasWithoutAdm2,
            LensObshtinasWithoutPopulation: populationLens.ObshtinasWithoutPopulation,
            LensIds: PopulationLenses.Create(populationLens).Select(l => l.Id).ToList(),
            EconomyLensLines: economyLensLines,
            Census2021LensLines: census2021LensLines,
            OutDir: outDir);
        WriteSummary(Path.Combine(outDir, "summary.json"), summary);
        return summary;
    }

    private static void WriteSpine(string path, IReadOnlyList<Settlement> settlements)
    {
        var payload = new
        {
            generatedAt = DateTimeOffset.UtcNow,
            joinSpine = "EKATTE",
            projection = $"{BulgariaProjection.ProjectionName} lat_0={BulgariaProjection.LatitudeOfCenter} lon_0={BulgariaProjection.LongitudeOfCenter} (WGS84)",
            settlements,
        };
        File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOptions) + Environment.NewLine);
    }

    private static void WriteHexGrid(string path, IReadOnlyList<HexCell> allHexes, IReadOnlyList<HexCell> landHexes)
    {
        var landIds = new HashSet<string>(landHexes.Select(h => h.Id), StringComparer.Ordinal);
        var features = new JsonArray();
        foreach (var hex in allHexes)
        {
            var unprojected = (Polygon)BulgariaProjection.Unproject(hex.Polygon);
            var ring = new JsonArray(unprojected.Shell.Coordinates
                .Select(c => (JsonNode)new JsonArray(c.X, c.Y)).ToArray());
            features.Add(new JsonObject
            {
                ["type"] = "Feature",
                ["properties"] = new JsonObject
                {
                    ["id"] = hex.Id,
                    ["areaKm2"] = Math.Round(HexGrid.AreaSquareKilometers, 3),
                    ["land"] = landIds.Contains(hex.Id),
                },
                ["geometry"] = new JsonObject
                {
                    ["type"] = "Polygon",
                    ["coordinates"] = new JsonArray(ring), // Polygon = array of rings
                },
            });
        }

        var fc = new JsonObject
        {
            ["type"] = "FeatureCollection",
            ["properties"] = new JsonObject
            {
                ["projection"] = $"{BulgariaProjection.ProjectionName} lat_0={BulgariaProjection.LatitudeOfCenter} lon_0={BulgariaProjection.LongitudeOfCenter}",
                ["hexCornerToCornerM"] = HexGrid.CornerToCornerMeters,
                ["hexAreaKm2"] = Math.Round(HexGrid.AreaSquareKilometers, 3),
                ["gridHexes"] = allHexes.Count,
                ["landHexes"] = landHexes.Count,
                ["attribution"] = Attribution.GeoBoundaries,
            },
            ["features"] = features,
        };
        File.WriteAllText(path, fc.ToJsonString(JsonOptions) + Environment.NewLine);
    }

    private static void WriteSummary(string path, BuildSummary s)
    {
        var payload = new
        {
            generatedAt = DateTimeOffset.UtcNow,
            settlementsTotal = s.SettlementsTotal,
            withCoordinates = s.WithCoordinates,
            withoutCoordinates = s.WithoutCoordinates.Count,
            withoutCoordinatesEkatte = s.WithoutCoordinates,
            admin = new { adm0 = s.Adm0Features, adm1 = s.Adm1Features, adm2 = s.Adm2Features },
            hexGrid = new
            {
                projection = $"{BulgariaProjection.ProjectionName} lat_0={BulgariaProjection.LatitudeOfCenter} lon_0={BulgariaProjection.LongitudeOfCenter}",
                hexCornerToCornerM = HexGrid.CornerToCornerMeters,
                hexAreaKm2 = Math.Round(HexGrid.AreaSquareKilometers, 3),
                gridHexes = s.GridHexes,
                landHexes = s.LandHexes,
            },
            assignment = new
            {
                settlementsAssignedToHex = s.SettlementsAssignedToHex,
                settlementsUnassigned = s.SettlementsUnassigned,
                rule = "every coordinate-bearing settlement in exactly one hex; settlements without usable coordinates are counted and exposed, never dropped",
            },
            elections = s.Elections,
            populationLens2025 = new
            {
                municipalities = s.LensMunicipalities,
                reconciliation = new
                {
                    nationalSum = s.LensNationalSum,
                    officialNationalTotal = s.LensOfficialTotal,
                    fileCountryTotal = s.LensFileCountryTotal,
                    rule = "the sum over municipalities and the file's country row must equal the published official national total exactly, or the build fails",
                },
                adm2AreaKm2 = Math.Round(s.LensAreaKm2, 3),
                obshtinasWithoutAdm2 = s.LensObshtinasWithoutAdm2,
                obshtinasWithoutPopulation = s.LensObshtinasWithoutPopulation,
                hexAggregation = new
                {
                    settlementsWithValue = s.LensSettlementsWithValue,
                    settlementsWithoutValue = s.LensSettlementsWithoutValue,
                    rule = "hex values are sums of settlement point values only; no areal interpolation of municipality values",
                },
                lenses = s.LensIds,
            },
            economyLenses = s.EconomyLensLines,
            census2021Lenses = s.Census2021LensLines,
            attribution = new { geometry = Attribution.GeoBoundaries, credits = Attribution.Credits },
        };
        File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOptions) + Environment.NewLine);
    }
}

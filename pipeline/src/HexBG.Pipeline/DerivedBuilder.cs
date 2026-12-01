using System.Globalization;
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
    public const string LandCoverLensId = "landcover-2024";

    public const string LandCoverLensFileName = "landcover-2024.json";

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

        // settlement-level population as of 31.12.2025 is not published in a machine-readable NSI
        // source (INFOSTAT only, avoided per docs/SOURCES.md — see docs/METHOD.md), so there are no
        // settlement point values: hex values stay empty (missing is null), never interpolated
        var settlementValues = new Dictionary<string, double?>();
        var populationLens = PopulationLensBuilder.Build(
            spine,
            population2025,
            population2015,
            workingAge2025,
            adm2,
            settlementHexIds,
            settlementValues);
        foreach (var lens in PopulationLenses.Create(populationLens))
        {
            LensWriter.Write(lensesDir, lens);
        }

        // the land-cover lens (issue #7) from the CORINE 2024 raster; Compute throws when the
        // area reconciliation is out of tolerance, so the build fails
        LandCoverSummary landCover;
        using (var raster = ClcRaster.Open(cachePaths[SourceRegistry.CorineClc2024Id]))
        {
            var lens = LandCoverLens.Compute(raster, landHexes, country);
            WriteLandCoverLens(Path.Combine(lensesDir, LandCoverLensFileName), lens, raster.CellWidthMeters);
            landCover = new LandCoverSummary(
                HexesClassified: lens.Hexes.Count(h => h.ClassShares is not null),
                HexesNull: lens.Hexes.Count(h => h.ClassShares is null),
                RasterCountryAreaKm2: lens.Reconciliation.RasterCountryAreaKm2,
                HexLandAreaKm2: lens.Reconciliation.HexLandAreaKm2,
                DifferenceKm2: lens.Reconciliation.DifferenceKm2,
                ToleranceKm2: lens.Reconciliation.ToleranceKm2);
        }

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
            OutDir: outDir,
            LandCover: landCover);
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

    private static void WriteLandCoverLens(string path, LandCoverResult lens, double cellSizeMeters)
    {
        var values = new JsonObject();
        var classes = new JsonObject();
        foreach (var hex in lens.Hexes)
        {
            values[hex.HexId] = hex.DominantClassCode is { } dominant ? JsonValue.Create(dominant) : null;
            if (hex.ClassShares is null)
            {
                classes[hex.HexId] = null; // missing is null, never zero
            }
            else
            {
                var shares = new JsonObject();
                foreach (var kv in hex.ClassShares.OrderBy(kv => kv.Key))
                {
                    shares[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;
                }

                classes[hex.HexId] = shares;
            }
        }

        var payload = new JsonObject
        {
            ["id"] = LandCoverLensId,
            ["level"] = "hex",
            ["year"] = 2024,
            ["palette"] = "viridis",
            ["titles"] = new JsonObject
            {
                ["bg"] = "Земно покритие 2024 (CORINE)",
                ["en"] = "Land cover 2024 (CORINE)",
            },
            ["unit"] = new JsonObject
            {
                ["bg"] = "доминантен клас по CLC",
                ["en"] = "dominant CLC class",
            },
            ["sourceIds"] = new JsonArray(SourceRegistry.CorineClc2024Id),
            ["file"] = LandCoverLensFileName,
            ["values"] = values,
            ["classes"] = classes,
            ["attribution"] = Attribution.Corine,
            ["crs"] = $"EPSG:{ClcRaster.EpsgCode}",
            ["cellSizeM"] = cellSizeMeters,
            ["reconciliation"] = new JsonObject
            {
                ["rasterCountryAreaKm2"] = Math.Round(lens.Reconciliation.RasterCountryAreaKm2, 3),
                ["hexLandAreaKm2"] = Math.Round(lens.Reconciliation.HexLandAreaKm2, 3),
                ["differenceKm2"] = Math.Round(lens.Reconciliation.DifferenceKm2, 3),
                ["toleranceKm2"] = Math.Round(lens.Reconciliation.ToleranceKm2, 3),
            },
        };
        File.WriteAllText(path, payload.ToJsonString(JsonOptions) + Environment.NewLine);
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
            landcover = new
            {
                lens = LandCoverLensId,
                file = LandCoverLensFileName,
                year = 2024,
                crs = $"EPSG:{ClcRaster.EpsgCode}",
                hexesClassified = s.LandCover.HexesClassified,
                hexesNull = s.LandCover.HexesNull,
                reconciliation = new
                {
                    rasterCountryAreaKm2 = Math.Round(s.LandCover.RasterCountryAreaKm2, 3),
                    hexLandAreaKm2 = Math.Round(s.LandCover.HexLandAreaKm2, 3),
                    differenceKm2 = Math.Round(s.LandCover.DifferenceKm2, 3),
                    toleranceKm2 = Math.Round(s.LandCover.ToleranceKm2, 3),
                    rule = "raster cell centres inside ADM0 (EPSG:3035) vs exact land-hex areas (LAEA-Bulgaria); the build fails outside the tolerance",
                },
                attribution = Attribution.Corine,
            },
            attribution = new { geometry = Attribution.GeoBoundaries, credits = Attribution.Credits },
        };
        File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOptions) + Environment.NewLine);
    }
}

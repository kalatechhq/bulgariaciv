using HexBG.Geo;

using HexBG.Lenses;
using HexBG.Pipeline;
using HexBG.Sources;

var cacheDir = OptionValue(args, "--cache") ?? Downloader.DefaultCacheDir;
var manifestPath = OptionValue(args, "--manifest") ?? FindDefaultManifestPath();
var outDir = OptionValue(args, "--out") ?? Path.Combine(Path.GetDirectoryName(manifestPath)!, "out");
var command = args.FirstOrDefault() ?? "help";

try
{
    switch (command)
    {
        case "fetch" when args.Length > 1 && !args[1].StartsWith("--", StringComparison.Ordinal):
            {
                var runner = new PipelineRunner(SourceRegistry.Default, new Downloader(cacheDir), manifestPath);
                var result = await runner.FetchAsync(args[1]);
                Console.WriteLine($"{Status(result)} {result.Source.Id} -> {result.CachePath}");
                Console.WriteLine($"manifest: {manifestPath}");
                return 0;
            }

        case "run":
            {
                var runner = new PipelineRunner(SourceRegistry.Default, new Downloader(cacheDir), manifestPath);
                var (manifest, results) = await runner.RunAsync();
                foreach (var result in results)
                {
                    var r = result.Record;
                    Console.WriteLine($"{Status(result)} {r.Id}: {r.Url} ({r.SizeBytes} bytes, sha256 {r.Sha256[..12]}..., {r.DownloadedAt:u})");
                }

                Console.WriteLine($"manifest: {manifestPath} ({manifest.Sources.Count} source(s))");

                var cachePaths = results.ToDictionary(r => r.Source.Id, r => r.CachePath, StringComparer.OrdinalIgnoreCase);
                var summary = DerivedBuilder.Build(cachePaths, outDir);
                Console.WriteLine($"spine: {summary.SettlementsTotal} settlements ({summary.WithCoordinates} with coordinates, {summary.WithoutCoordinates.Count} without: {string.Join(", ", summary.WithoutCoordinates)})");
                Console.WriteLine($"admin: ADM0={summary.Adm0Features} ADM1={summary.Adm1Features} ADM2={summary.Adm2Features} ({Attribution.GeoBoundaries})");
                Console.WriteLine($"hexgrid: {summary.LandHexes} land hexes, {HexGrid.CornerToCornerMeters / 1000.0} km corner to corner, {HexGrid.AreaSquareKilometers:F2} km2 each, {BulgariaProjection.ProjectionName} lat_0={BulgariaProjection.LatitudeOfCenter} lon_0={BulgariaProjection.LongitudeOfCenter}");
                Console.WriteLine($"assignment: {summary.SettlementsAssignedToHex} settlements in exactly one hex, {summary.SettlementsUnassigned} unassigned");
                foreach (var election in summary.Elections)
                {
                    var r = election.Reconciliation;
                    Console.WriteLine($"elections {election.RoundId} ({election.Year}): {election.SectionsTotal} sections, {election.MappedToHex} hex-binned, {election.WithoutCoordinates} without coordinates, {election.OutsideGrid} outside the grid, {election.UnjoinedEkatte} ЕКАТТЕ not in spine; reconciled valid votes {r.ComputedValidVotes} == published {r.PublishedValidVotes}");
                }

                Console.WriteLine($"lens population-2025: {summary.LensMunicipalities} municipalities; reconciliation: national sum {summary.LensNationalSum} == official {summary.LensOfficialTotal} == file country row {summary.LensFileCountryTotal} — OK");
                Console.WriteLine($"lens population-2025: density on ADM2 geometry area {summary.LensAreaKm2:F1} km2 (national {summary.LensNationalSum / summary.LensAreaKm2:F1} per km2); hex aggregation: {summary.LensSettlementsWithValue} settlements with point values, {summary.LensSettlementsWithoutValue} without (no areal interpolation); lenses: {string.Join(", ", summary.LensIds)}");

                var lensSummary = GraoLensBuilder.Build(cachePaths, outDir);
                foreach (var lens in lensSummary.Lenses)
                {
                    Console.WriteLine($"lens: {lens.Id} ({lens.File}) snapshot {lens.SnapshotDate:yyyy-MM-dd}: {lens.Rows} rows, {lens.Matched} matched, {lens.Ambiguous} ambiguous, {lens.Unmatched} unmatched, {lens.NullCount} null; permanent {lens.SumPermanent} vs printed {lens.PrintedPermanentTotal}, present {lens.SumPresent} vs printed {lens.PrintedPresentTotal}");
                }

                foreach (var table in lensSummary.Tables)
                {
                    Console.WriteLine($"reconcile: {table.SourceId} snapshot {table.SnapshotDate:yyyy-MM-dd}: {table.Blocks} blocks, {table.Rows} rows, permanent {table.SumPermanent} vs printed {table.PrintedPermanent}, present {table.SumPresent} vs printed {table.PrintedPresent}" + (table.SumSettlementCount is { } count ? $", settlements {count} vs printed {table.PrintedSettlementCount}" : string.Empty));
                }

                foreach (var delta in lensSummary.CrossFileDeltas)
                {
                    Console.WriteLine($"cross-file delta (reported, not smoothed): област {delta.Oblast} t41nm vs t41ob {SourceRegistry.GraoMunicipalities20260915Id}: permanent {delta.SettlementsPermanent} vs {delta.MunicipalitiesPermanent}, present {delta.SettlementsPresent} vs {delta.MunicipalitiesPresent}");
                }

                Console.WriteLine($"landcover: {summary.LandCover.HexesClassified} land hexes classified, {summary.LandCover.HexesNull} null, raster country area {summary.LandCover.RasterCountryAreaKm2:F1} km2 vs hex land area {summary.LandCover.HexLandAreaKm2:F1} km2, diff {summary.LandCover.DifferenceKm2:F1} km2 within tolerance {summary.LandCover.ToleranceKm2:F1} km2 ({Attribution.Corine})");
                Console.WriteLine($"out: {summary.OutDir} (spine.json, hexgrid.geojson, summary.json, admin/, elections/, lenses/, reconciliation.json)");
                return 0;
            }

        default:
            Console.WriteLine("usage:");
            Console.WriteLine("  hexbg-pipeline fetch <sourceId> [--cache <dir>] [--manifest <path>]");
            Console.WriteLine("  hexbg-pipeline run [--cache <dir>] [--manifest <path>] [--out <dir>]");
            return command == "help" ? 0 : 1;
    }
}
catch (KeyNotFoundException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 1;
}
catch (HttpRequestException ex)
{
    // never substitute data on a failed download: stop and report (docs/METHOD.md)
    Console.Error.WriteLine($"error: download failed: {ex.Message}");
    return 2;
}
catch (InvalidDataException ex)
{
    // a failed reconciliation or a malformed export fails the build (docs/METHOD.md)
    Console.Error.WriteLine($"error: {ex.Message}");
    return 3;
}

static string? OptionValue(string[] args, string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string Status(DownloadResult r) => r.FromCache ? "cached    " : "downloaded";

static string FindDefaultManifestPath()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "pipeline", "HexBG.sln")))
        {
            return Path.Combine(dir.FullName, "pipeline", "manifest.json");
        }

        dir = dir.Parent;
    }

    return Path.Combine(Directory.GetCurrentDirectory(), "pipeline", "manifest.json");
}

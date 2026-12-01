using HexBG.Sources;

var cacheDir = OptionValue(args, "--cache") ?? Downloader.DefaultCacheDir;
var manifestPath = OptionValue(args, "--manifest") ?? FindDefaultManifestPath();
var command = args.FirstOrDefault() ?? "help";

try
{
    switch (command)
    {
        case "fetch" when args.Length > 1 && !args[1].StartsWith("--"):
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
            return 0;
        }
        default:
            Console.WriteLine("usage:");
            Console.WriteLine("  hexbg-pipeline fetch <sourceId> [--cache <dir>] [--manifest <path>]");
            Console.WriteLine("  hexbg-pipeline run [--cache <dir>] [--manifest <path>]");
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
            return Path.Combine(dir.FullName, "pipeline", "manifest.json");
        dir = dir.Parent;
    }
    return Path.Combine(Directory.GetCurrentDirectory(), "pipeline", "manifest.json");
}

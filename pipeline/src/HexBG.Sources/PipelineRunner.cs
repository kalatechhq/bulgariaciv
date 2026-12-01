namespace HexBG.Sources;

/// <summary>
/// Runs the pipeline: fetch every registered source (idempotently) and write
/// pipeline/manifest.json. Also fetches a single source by id.
/// </summary>
public sealed class PipelineRunner
{
    private readonly SourceRegistry _registry;
    private readonly Downloader _downloader;
    private readonly string _manifestPath;

    public PipelineRunner(SourceRegistry registry, Downloader downloader, string manifestPath)
    {
        _registry = registry;
        _downloader = downloader;
        _manifestPath = Path.GetFullPath(manifestPath);
    }

    public async Task<(Manifest Manifest, IReadOnlyList<DownloadResult> Results)> RunAsync(CancellationToken ct = default)
    {
        var results = new List<DownloadResult>();
        foreach (var source in _registry.Sources)
            results.Add(await _downloader.FetchAsync(source, ct));

        var manifest = UpdateManifest(results.Select(r => r.Record));
        return (manifest, results);
    }

    public async Task<DownloadResult> FetchAsync(string sourceId, CancellationToken ct = default)
    {
        var source = _registry.Get(sourceId);
        var result = await _downloader.FetchAsync(source, ct);
        UpdateManifest(new[] { result.Record });
        return result;
    }

    private Manifest UpdateManifest(IEnumerable<ManifestSource> records)
    {
        var manifest = File.Exists(_manifestPath) ? Manifest.Load(_manifestPath) : new Manifest();
        foreach (var record in records)
        {
            manifest.Sources.RemoveAll(s => s.Id.Equals(record.Id, StringComparison.OrdinalIgnoreCase));
            manifest.Sources.Add(record);
        }
        manifest.Sources.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
        manifest.Save(_manifestPath);
        return manifest;
    }
}

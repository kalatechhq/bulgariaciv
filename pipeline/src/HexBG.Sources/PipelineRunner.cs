namespace HexBG.Sources;

/// <summary>
/// Runs the pipeline: fetch every registered source (idempotently) and write
/// pipeline/manifest.json. Also fetches a single source by id.
/// </summary>
public sealed class PipelineRunner
{
    private readonly SourceRegistry registry;
    private readonly Downloader downloader;
    private readonly string manifestPath;

    public PipelineRunner(SourceRegistry registry, Downloader downloader, string manifestPath)
    {
        this.registry = registry;
        this.downloader = downloader;
        this.manifestPath = Path.GetFullPath(manifestPath);
    }

    public async Task<(Manifest Manifest, IReadOnlyList<DownloadResult> Results)> RunAsync(CancellationToken ct = default)
    {
        var results = new List<DownloadResult>();
        foreach (var source in this.registry.Sources)
        {
            results.Add(await this.downloader.FetchAsync(source, ct));
        }

        var manifest = this.UpdateManifest(results.Select(r => r.Record));
        return (manifest, results);
    }

    public async Task<DownloadResult> FetchAsync(string sourceId, CancellationToken ct = default)
    {
        var source = this.registry.Get(sourceId);
        var result = await this.downloader.FetchAsync(source, ct);
        this.UpdateManifest(new[] { result.Record });
        return result;
    }

    private Manifest UpdateManifest(IEnumerable<ManifestSource> records)
    {
        var manifest = File.Exists(this.manifestPath) ? Manifest.Load(this.manifestPath) : new Manifest();
        foreach (var record in records)
        {
            manifest.Sources.RemoveAll(s => s.Id.Equals(record.Id, StringComparison.OrdinalIgnoreCase));
            manifest.Sources.Add(record);
        }

        manifest.Sources.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
        manifest.Save(this.manifestPath);
        return manifest;
    }
}

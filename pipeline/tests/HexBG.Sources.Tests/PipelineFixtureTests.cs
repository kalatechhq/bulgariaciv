using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace HexBG.Sources.Tests;

/// <summary>
/// Fake fixture source proving the registry-to-manifest path end to end:
/// registry -> download -> size/SHA-256 -> pipeline/manifest.json.
/// </summary>
public sealed class PipelineFixtureTests : IDisposable
{
    private const string FixtureContent = """[{"ekatte":"00014","name":"Абланица"},{"ekatte":"00021","name":"Аврамово"}]""";

    private static readonly DateTimeOffset LastModifiedV1 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "hexbg-test-" + Guid.NewGuid().ToString("N"));
    private readonly HttpListener _listener = new();
    private int _gets;
    private bool _republished;

    private string FixtureUrl { get; }

    public PipelineFixtureTests()
    {
        Directory.CreateDirectory(_root);
        var port = FreePort();
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        FixtureUrl = $"http://127.0.0.1:{port}/ekatte-fixture.json";
        _ = Task.Run(ServeAsync);
    }

    [Fact]
    public async Task Fixture_source_flows_from_registry_to_manifest_end_to_end()
    {
        var registry = new SourceRegistry(new[] { new SourceEntry("fixture", "Fixture source", FixtureUrl) }, includeBuiltIn: false);
        var runner = CreateRunner(registry);

        var (manifest, results) = await runner.RunAsync();

        var result = Assert.Single(results);
        Assert.False(result.FromCache);
        var record = Assert.Single(manifest.Sources);
        var expected = FixtureContent;
        Assert.Equal("fixture", record.Id);
        Assert.Equal(FixtureUrl, record.Url);
        Assert.Equal(Encoding.UTF8.GetByteCount(expected), record.SizeBytes);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(expected))).ToLowerInvariant(), record.Sha256);
        Assert.True(record.DownloadedAt > DateTimeOffset.MinValue);

        // the manifest on disk carries the same record and is readable by the web app
        var onDisk = Manifest.Load(ManifestPath);
        var diskRecord = Assert.Single(onDisk.Sources);
        Assert.Equal(record.Sha256, diskRecord.Sha256);
        Assert.Equal(record.SizeBytes, diskRecord.SizeBytes);

        // the download lands in the cache directory, not next to the manifest
        Assert.True(File.Exists(result.CachePath));
        Assert.Equal(CacheDir, Path.GetDirectoryName(result.CachePath));
        Assert.Equal(Path.Combine(_root, "pipeline"), Path.GetDirectoryName(ManifestPath));
    }

    [Fact]
    public async Task Second_run_is_idempotent_and_does_not_redownload()
    {
        var registry = new SourceRegistry(new[] { new SourceEntry("fixture", "Fixture source", FixtureUrl) }, includeBuiltIn: false);
        var runner = CreateRunner(registry);

        var first = await runner.RunAsync();
        var second = await runner.RunAsync();

        Assert.False(first.Results[0].FromCache);
        Assert.True(second.Results[0].FromCache);
        Assert.Equal(1, _gets);
        var record = Assert.Single(second.Manifest.Sources);
        Assert.Equal(first.Results[0].Record.Sha256, record.Sha256);
    }

    [Fact]
    public async Task Same_size_republished_content_is_redownloaded_when_validators_change()
    {
        var registry = new SourceRegistry(new[] { new SourceEntry("fixture", "Fixture source", FixtureUrl) }, includeBuiltIn: false);
        var runner = CreateRunner(registry);

        await runner.RunAsync();
        _republished = true; // server reports a newer Last-Modified for the same length
        var second = await runner.RunAsync();

        Assert.False(second.Results[0].FromCache);
        Assert.Equal(2, _gets);
    }

    [Fact]
    public async Task File_url_fixture_flows_through_the_same_path()
    {
        var fixtureFile = Path.Combine(_root, "local-fixture.json");
        await File.WriteAllTextAsync(fixtureFile, FixtureContent);
        var registry = new SourceRegistry(new[] { new SourceEntry("local", "Local fixture", new Uri(fixtureFile).AbsoluteUri) }, includeBuiltIn: false);
        var runner = CreateRunner(registry);

        var (manifest, _) = await runner.RunAsync();

        var record = Assert.Single(manifest.Sources);
        Assert.Equal(Encoding.UTF8.GetByteCount(FixtureContent), record.SizeBytes);
        Assert.Equal(64, record.Sha256.Length);
    }

    [Fact]
    public async Task Fetch_single_source_updates_only_that_entry()
    {
        var registry = new SourceRegistry(new[]
        {
            new SourceEntry("fixture", "Fixture source", FixtureUrl),
            new SourceEntry("other", "Other fixture", FixtureUrl),
        }, includeBuiltIn: false);
        var runner = CreateRunner(registry);

        await runner.FetchAsync("other");
        var (manifest, _) = await runner.RunAsync();

        Assert.Equal(2, manifest.Sources.Count);
        Assert.Equal(new[] { "fixture", "other" }, manifest.Sources.Select(s => s.Id).ToArray());
    }

    private PipelineRunner CreateRunner(SourceRegistry registry) =>
        new(registry, new Downloader(CacheDir), ManifestPath);

    private string CacheDir => Path.Combine(_root, "cache");
    private string ManifestPath => Path.Combine(_root, "pipeline", "manifest.json");

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await _listener.GetContextAsync();
            }
            catch (HttpListenerException)
            {
                return;
            }
            var bytes = Encoding.UTF8.GetBytes(FixtureContent);
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.AddHeader("Last-Modified", (_republished ? LastModifiedV1.AddDays(1) : LastModifiedV1).ToString("R"));
            if (ctx.Request.HttpMethod == "GET")
            {
                Interlocked.Increment(ref _gets);
                await ctx.Response.OutputStream.WriteAsync(bytes);
            }
            ctx.Response.Close();
        }
    }

    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    public void Dispose()
    {
        _listener.Stop();
        _listener.Close();
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }
}

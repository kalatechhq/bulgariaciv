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
public sealed class PipelineRunnerTests : IDisposable
{
    private const string FixtureContent = """[{"ekatte":"00014","name":"Абланица"},{"ekatte":"00021","name":"Аврамово"}]""";

    private static readonly DateTimeOffset LastModifiedV1 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly string[] ExpectedFixtureIds = { "fixture", "other" };

    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-test-" + Guid.NewGuid().ToString("N"));
    private readonly HttpListener listener = new();
    private int gets;
    private bool republished;

    public PipelineRunnerTests()
    {
        Directory.CreateDirectory(this.root);

        // FreePort has an inherent race: on a busy CI runner another process can
        // grab the port between probing and Start(), so retry with a fresh port.
        for (var attempt = 0; ; attempt++)
        {
            var port = FreePort();
            this.listener.Prefixes.Clear();
            this.listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            try
            {
                this.listener.Start();
                this.FixtureUrl = $"http://127.0.0.1:{port}/ekatte-fixture.json";
                break;
            }
            catch (HttpListenerException) when (attempt < 3)
            {
                // address already in use: probe another port
            }
        }

        _ = Task.Run(this.ServeAsync);
    }

    private string FixtureUrl { get; set; } = string.Empty;

    private string CacheDir => Path.Combine(this.root, "cache");

    private string ManifestPath => Path.Combine(this.root, "pipeline", "manifest.json");

    [Fact]
    public async Task RunAsync_FreshFixture_DownloadsAndRecordsEndToEnd()
    {
        var registry = new SourceRegistry(new[] { new SourceEntry("fixture", "Fixture source", this.FixtureUrl) }, includeBuiltIn: false);
        var runner = this.CreateRunner(registry);

        var (manifest, results) = await runner.RunAsync();

        var result = Assert.Single(results);
        Assert.False(result.FromCache);
        var record = Assert.Single(manifest.Sources);
        var expected = FixtureContent;
        Assert.Equal("fixture", record.Id);
        Assert.Equal(this.FixtureUrl, record.Url);
        Assert.Equal(Encoding.UTF8.GetByteCount(expected), record.SizeBytes);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(expected))).ToLowerInvariant(), record.Sha256);
        Assert.True(record.DownloadedAt > DateTimeOffset.MinValue);

        // the manifest on disk carries the same record and is readable by the web app
        var onDisk = Manifest.Load(this.ManifestPath);
        var diskRecord = Assert.Single(onDisk.Sources);
        Assert.Equal(record.Sha256, diskRecord.Sha256);
        Assert.Equal(record.SizeBytes, diskRecord.SizeBytes);

        // the download lands in the cache directory, not next to the manifest
        Assert.True(File.Exists(result.CachePath));
        Assert.Equal(this.CacheDir, Path.GetDirectoryName(result.CachePath));
        Assert.Equal(Path.Combine(this.root, "pipeline"), Path.GetDirectoryName(this.ManifestPath));
    }

    [Fact]
    public async Task RunAsync_UnchangedCachedSource_DoesNotRedownload()
    {
        var registry = new SourceRegistry(new[] { new SourceEntry("fixture", "Fixture source", this.FixtureUrl) }, includeBuiltIn: false);
        var runner = this.CreateRunner(registry);

        var first = await runner.RunAsync();
        var second = await runner.RunAsync();

        Assert.False(first.Results[0].FromCache);
        Assert.True(second.Results[0].FromCache);
        Assert.Equal(1, this.gets);
        var record = Assert.Single(second.Manifest.Sources);
        Assert.Equal(first.Results[0].Record.Sha256, record.Sha256);
    }

    [Fact]
    public async Task RunAsync_ChangedValidatorsSameSize_Redownloads()
    {
        var registry = new SourceRegistry(new[] { new SourceEntry("fixture", "Fixture source", this.FixtureUrl) }, includeBuiltIn: false);
        var runner = this.CreateRunner(registry);

        await runner.RunAsync();
        this.republished = true; // server reports a newer Last-Modified for the same length
        var second = await runner.RunAsync();

        Assert.False(second.Results[0].FromCache);
        Assert.Equal(2, this.gets);
    }

    [Fact]
    public async Task RunAsync_FileUrlFixture_GoesThroughTheSamePath()
    {
        var fixtureFile = Path.Combine(this.root, "local-fixture.json");
        await File.WriteAllTextAsync(fixtureFile, FixtureContent);
        var registry = new SourceRegistry(new[] { new SourceEntry("local", "Local fixture", new Uri(fixtureFile).AbsoluteUri) }, includeBuiltIn: false);
        var runner = this.CreateRunner(registry);

        var (manifest, _) = await runner.RunAsync();

        var record = Assert.Single(manifest.Sources);
        Assert.Equal(Encoding.UTF8.GetByteCount(FixtureContent), record.SizeBytes);
        Assert.Equal(64, record.Sha256.Length);
    }

    [Fact]
    public async Task FetchAsync_SingleSource_UpdatesOnlyThatEntry()
    {
        SourceEntry[] entries =
        {
            new("fixture", "Fixture source", this.FixtureUrl),
            new("other", "Other fixture", this.FixtureUrl),
        };
        var registry = new SourceRegistry(entries, includeBuiltIn: false);
        var runner = this.CreateRunner(registry);

        await runner.FetchAsync("other");
        var (manifest, _) = await runner.RunAsync();

        Assert.Equal(2, manifest.Sources.Count);
        Assert.Equal(ExpectedFixtureIds, manifest.Sources.Select(s => s.Id).ToArray());
    }

    public void Dispose()
    {
        // On Linux the managed HttpListener can throw "Address already in use"
        // from Close() while the socket is still tearing down (seen on CI); the
        // listener is test-only, so teardown failures must not fail the test.
        try
        {
            this.listener.Stop();
            this.listener.Close();
        }
        catch (HttpListenerException)
        {
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            Directory.Delete(this.root, recursive: true);
        }
        catch (IOException)
        {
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

    private PipelineRunner CreateRunner(SourceRegistry registry) =>
        new(registry, new Downloader(this.CacheDir), this.ManifestPath);

    private async Task ServeAsync()
    {
        while (this.listener.IsListening)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await this.listener.GetContextAsync();
            }
            catch (HttpListenerException)
            {
                return;
            }

            var bytes = Encoding.UTF8.GetBytes(FixtureContent);
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.AddHeader("Last-Modified", (this.republished ? LastModifiedV1.AddDays(1) : LastModifiedV1).ToString("R"));
            if (ctx.Request.HttpMethod == "GET")
            {
                Interlocked.Increment(ref this.gets);
                await ctx.Response.OutputStream.WriteAsync(bytes);
            }

            ctx.Response.Close();
        }
    }
}

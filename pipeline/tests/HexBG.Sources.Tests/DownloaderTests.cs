using System.Net;
using System.Net.Sockets;
using Xunit;

namespace HexBG.Sources.Tests;

/// <summary>Downloader behavior tests against a local loopback HttpListener fixture.</summary>
public sealed class DownloaderTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-test-" + Guid.NewGuid().ToString("N"));
    private readonly HttpListener listener = new();
    private readonly string emptyUrl;

    public DownloaderTests()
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
                this.emptyUrl = $"http://127.0.0.1:{port}/empty.bin";
                break;
            }
            catch (HttpListenerException) when (attempt < 3)
            {
                // address already in use: probe another port
            }
        }

        _ = Task.Run(this.ServeAsync);
    }

    public void Dispose()
    {
        this.listener.Stop();
        this.listener.Close();
        Directory.Delete(this.root, recursive: true);
    }

    [Fact]
    public async Task FetchAsync_EmptyBody_ThrowsAndDoesNotCache()
    {
        var source = new SourceEntry("empty-fixture", "Empty fixture source", this.emptyUrl, FileName: "empty.bin");
        var downloader = new Downloader(Path.Combine(this.root, "cache"));

        await Assert.ThrowsAsync<InvalidDataException>(() => downloader.FetchAsync(source));

        Assert.False(File.Exists(Path.Combine(this.root, "cache", "empty.bin")));
        Assert.False(File.Exists(Path.Combine(this.root, "cache", "empty-fixture.meta.json")));
    }

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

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

            // 200 with a zero-length body, like nsi.bg serves for missing file paths
            ctx.Response.ContentLength64 = 0;
            ctx.Response.Close();
        }
    }

}

using System.Diagnostics;

using System.Net;

using System.Net.Sockets;

using System.Security.Authentication;

using System.Security.Cryptography;

using System.Text;

using Xunit;

namespace HexBG.Sources.Tests;

/// <summary>
/// The CDN-challenge fallback: a host that answers .NET with 403 + "Cf-Mitigated: challenge"
/// (like results.cik.bg behind Cloudflare) is downloaded and HEAD-validated through the system
/// curl, which passes the challenge. The local listener plays both sides: no User-Agent (the
/// challenged .NET client) gets the challenge, a User-Agent (curl) gets the fixture + validators.
/// Shares the "Curl transport" collection with LegacyTlsCurlRetryTests, which shadows curl on PATH
/// and must not race these tests.
/// </summary>
[Collection("Curl transport")]
public sealed class DownloaderCurlFallbackTests : IDisposable
{
    private const string FixtureContent = """[{"ekatte":"00014","name":"Абланица"}]""";

    private static readonly DateTimeOffset LastModified = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-curl-test-" + Guid.NewGuid().ToString("N"));
    private readonly HttpListener listener = new();
    private bool plainForbidden;

    public DownloaderCurlFallbackTests()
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
                this.FixtureUrl = $"http://127.0.0.1:{port}/challenged.json";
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

    [Fact]
    public async Task FetchAsync_CdnChallengedSource_DownloadsViaCurlAndSecondFetchIsServedFromCache()
    {
        if (!CurlAvailable())
        {
            return; // the fallback transport needs the system curl; CI runners and dev machines have it
        }

        var http = new HttpClient();
        var downloader = new Downloader(Path.Combine(this.root, "cache"), http);
        http.DefaultRequestHeaders.UserAgent.Clear(); // the .NET client the CDN challenges
        var source = new SourceEntry("challenged", "Challenged fixture source", this.FixtureUrl, FileName: "challenged.json");

        var first = await downloader.FetchAsync(source);

        Assert.False(first.FromCache);
        Assert.Equal(Encoding.UTF8.GetByteCount(FixtureContent), first.Record.SizeBytes);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FixtureContent))).ToLowerInvariant(), first.Record.Sha256);

        var second = await downloader.FetchAsync(source);

        Assert.True(second.FromCache); // HEAD via .NET is challenged, curl HEAD returns the validators, cache is reused
        Assert.Equal(first.Record.Sha256, second.Record.Sha256);
    }

    [Fact]
    public async Task FetchAsync_PlainForbiddenWithoutChallengeHeader_StillDownloadsViaCurl()
    {
        if (!CurlAvailable())
        {
            return; // the fallback transport needs the system curl; CI runners and dev machines have it
        }

        this.plainForbidden = true; // 403 without "Cf-Mitigated: challenge", as Cloudflare also serves to .NET
        var http = new HttpClient();
        var downloader = new Downloader(Path.Combine(this.root, "cache-plain403"), http);
        http.DefaultRequestHeaders.UserAgent.Clear();
        var source = new SourceEntry("plain403", "Plain-403 fixture source", this.FixtureUrl, FileName: "plain403.json");

        var first = await downloader.FetchAsync(source);

        Assert.False(first.FromCache);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FixtureContent))).ToLowerInvariant(), first.Record.Sha256);

        var second = await downloader.FetchAsync(source);
        Assert.True(second.FromCache);
    }

    [Fact]
    public async Task FetchAsync_TlsHandshakeRejected_DownloadsViaCurlAndSecondFetchIsServedFromCache()
    {
        if (!CurlAvailable())
        {
            return; // the fallback transport needs the system curl; CI runners and dev machines have it
        }

        // .NET's TLS fingerprint is rejected at handshake time (SSL error), before any HTTP response exists
        var http = new HttpClient(new SslRejectingHandler());
        var downloader = new Downloader(Path.Combine(this.root, "cache-tls"), http);
        var source = new SourceEntry("tlsrejected", "TLS-rejected fixture source", this.FixtureUrl, FileName: "tlsrejected.json");

        var first = await downloader.FetchAsync(source);

        Assert.False(first.FromCache);
        Assert.Equal(Encoding.UTF8.GetByteCount(FixtureContent), first.Record.SizeBytes);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FixtureContent))).ToLowerInvariant(), first.Record.Sha256);

        var second = await downloader.FetchAsync(source);

        Assert.True(second.FromCache); // HEAD via .NET throws the SSL error, curl HEAD returns the validators
        Assert.Equal(first.Record.Sha256, second.Record.Sha256);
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

    private static bool CurlAvailable()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("curl", "--version") { RedirectStandardOutput = true, UseShellExecute = false });
            return process is not null && process.WaitForExit(5000) && process.ExitCode == 0;
        }
        catch (Exception)
        {
            return false;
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

            if (string.IsNullOrEmpty(ctx.Request.UserAgent))
            {
                ctx.Response.StatusCode = 403;
                if (!this.plainForbidden)
                {
                    ctx.Response.AddHeader("Cf-Mitigated", "challenge");
                }

                ctx.Response.ContentLength64 = 0;
                ctx.Response.Close();
                continue;
            }

            var bytes = Encoding.UTF8.GetBytes(FixtureContent);
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.AddHeader("Last-Modified", LastModified.ToString("R"));
            ctx.Response.AddHeader("ETag", "\"fixture-etag\"");
            if (ctx.Request.HttpMethod == "GET")
            {
                await ctx.Response.OutputStream.WriteAsync(bytes);
            }

            ctx.Response.Close();
        }
    }

    /// <summary>An HttpMessageHandler whose TLS handshake always fails, like a CDN rejecting .NET's TLS fingerprint.</summary>
    private sealed class SslRejectingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("The SSL connection could not be established", new AuthenticationException("handshake failed"));
    }
}

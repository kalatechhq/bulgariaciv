using System.Diagnostics;
using System.Net;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace HexBG.Sources.Tests;

/// <summary>
/// The legacy-TLS curl retry: hosts like az.government.bg offer only DHE cipher suites with a
/// small DH key, which OpenSSL 3 rejects at the default security level ("dh key too small",
/// curl exit 35). The curl fallback must retry once with DEFAULT@SECLEVEL=1. A fake curl,
/// shadowed onto PATH, plays the host: the first attempt fails with a TLS error, the attempt
/// carrying --cipher succeeds. Skipped on Windows, where Process.Start cannot execute the
/// shell-script fake. Shares the "Curl transport" collection with DownloaderCurlFallbackTests
/// so the PATH mutation never races the real-curl tests.
/// </summary>
[Collection("Curl transport")]
public sealed class LegacyTlsCurlRetryTests : IDisposable
{
    private const string FixtureContent = """[{"ekatte":"00014","name":"Test"}]""";

    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-legacytls-test-" + Guid.NewGuid().ToString("N"));
    private readonly string fakeBin;
    private readonly string originalPath;

    public LegacyTlsCurlRetryTests()
    {
        Directory.CreateDirectory(this.root);
        this.fakeBin = Path.Combine(this.root, "bin");
        Directory.CreateDirectory(this.fakeBin);
        File.WriteAllText(Path.Combine(this.fakeBin, "curl"), FakeCurlScript);
        this.originalPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
    }

    private static string FakeCurlScript =>
        "#!/bin/sh\n" +
        "if [ \"$1\" = \"--version\" ]; then echo \"curl 8.0.0 (fake)\"; exit 0; fi\n" +
        "dir=$(CDPATH= cd -- \"$(dirname -- \"$0\")\" && pwd)\n" +
        "echo \"$@\" >> \"$dir/args.log\"\n" +
        "head=0; out=\"\"; prev=\"\"\n" +
        "for a in \"$@\"; do\n" +
        "  if [ \"$a\" = \"-I\" ]; then head=1; fi\n" +
        "  if [ \"$prev\" = \"-o\" ]; then out=\"$a\"; fi\n" +
        "  prev=\"$a\"\n" +
        "done\n" +
        "marker=\"$dir/tried-$head\"\n" +
        "if [ ! -f \"$marker\" ]; then touch \"$marker\"; echo \"curl: (35) TLS connect error: error:0A00018A:SSL routines::dh key too small\" >&2; exit 35; fi\n" +
        "case \" $* \" in *\" --ciphers DEFAULT@SECLEVEL=1 \"*) ;; *) echo \"curl: (35) TLS connect error: no legacy cipher retry\" >&2; exit 35;; esac\n" +
        "if [ \"$head\" = \"1\" ]; then printf 'Content-Length: " + FixtureContent.Length + "\\r\\nLast-Modified: Thu, 01 Jan 2026 00:00:00 GMT\\r\\nETag: \"legacy-etag\"\\r\\n\\r\\n200\\n'; exit 0; fi\n" +
        "printf '%s' '" + FixtureContent + "' > \"$out\"\n" +
        "exit 0\n";

    [Fact]
    public async Task FetchAsync_LegacyTlsHost_RetriesCurlWithSecLevel1AndSecondFetchIsServedFromCache()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // the fake curl is a shell script; Process.Start cannot execute it on Windows
        }

        File.SetUnixFileMode(Path.Combine(this.fakeBin, "curl"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Environment.SetEnvironmentVariable("PATH", this.fakeBin + Path.PathSeparator + this.originalPath);
        try
        {
            // .NET's TLS attempt fails at handshake time, so the download goes through curl
            var http = new HttpClient(new SslRejectingHandler());
            var downloader = new Downloader(Path.Combine(this.root, "cache"), http);
            var source = new SourceEntry("legacytls", "Legacy-TLS fixture source", "https://legacy-tls.invalid/fixture.json", FileName: "legacytls.json");

            var first = await downloader.FetchAsync(source);

            Assert.False(first.FromCache);
            Assert.Equal(Encoding.UTF8.GetByteCount(FixtureContent), first.Record.SizeBytes);
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FixtureContent))).ToLowerInvariant(), first.Record.Sha256);

            var argsLog = File.ReadAllText(Path.Combine(this.fakeBin, "args.log"));
            Assert.Contains("--ciphers", argsLog);
            Assert.Contains("DEFAULT@SECLEVEL=1", argsLog); // the retry lowered the OpenSSL security level

            var second = await downloader.FetchAsync(source);

            Assert.True(second.FromCache); // HEAD via .NET throws the SSL error, curl HEAD retries and returns the validators
            Assert.Equal(first.Record.Sha256, second.Record.Sha256);
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", this.originalPath);
        }
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("PATH", this.originalPath);
        try
        {
            Directory.Delete(this.root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    /// <summary>An HttpMessageHandler whose TLS handshake always fails, like a host rejecting .NET's TLS fingerprint.</summary>
    private sealed class SslRejectingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("The SSL connection could not be established", new AuthenticationException("handshake failed"));
    }
}

using System.Diagnostics;

using System.Globalization;

using System.Net;

namespace HexBG.Sources;

/// <summary>
/// curl-based fallback transport for hosts that reject .NET's TLS fingerprint (results.cik.bg
/// behind Cloudflare answers .NET with a plain 403 or fails the SSL handshake outright, e.g. from
/// CI runners). curl passes, so downloads and HEAD validations for such hosts go through the
/// system curl. Everything else stays on HttpClient. A missing curl or a curl failure surfaces as HttpRequestException: the pipeline
/// stops and reports, never substitutes data (docs/METHOD.md).
/// Some government hosts (e.g. az.government.bg) additionally offer only DHE cipher suites with
/// a small DH key, which OpenSSL 3 rejects at the default security level ("dh key too small",
/// curl exit 35); any TLS-level curl failure is retried once at SECLEVEL=1 — the downloaded bytes
/// are still verified against the manifest SHA-256.
/// </summary>
internal static class Curl
{
    private const string LegacyTlsCipher = "DEFAULT@SECLEVEL=1";

    public static async Task<(long Size, string Sha256, DateTimeOffset? LastModified, string? ETag)> DownloadAsync(
        string url, string tmpPath, CancellationToken ct)
    {
        var args = new List<string> { "-sSfL", "-A", Downloader.BrowserUserAgent, "-o", tmpPath, url };
        var (exit, _, stderr) = await RunAsync(args, ct);
        if (IsLegacyTlsFailure(exit, stderr))
        {
            args.Add("--ciphers");
            args.Add(LegacyTlsCipher);
            (exit, _, stderr) = await RunAsync(args, ct);
        }

        if (exit != 0)
        {
            throw new HttpRequestException($"curl download failed for {url}: {stderr.Trim()}");
        }

        await using var input = new FileStream(tmpPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = await sha.ComputeHashAsync(input, ct);
        var size = new FileInfo(tmpPath).Length;
        var head = await HeadAsync(url, ct);
        return (size, Convert.ToHexString(hash).ToLowerInvariant(), head.LastModified, head.ETag);
    }

    public static async Task<(int Status, long? Length, DateTimeOffset? LastModified, string? ETag)> HeadAsync(string url, CancellationToken ct)
    {
        var args = new List<string> { "-sS", "-I", "-L", "-A", Downloader.BrowserUserAgent, "-w", "\n%{http_code}", url };
        var (exit, stdout, stderr) = await RunAsync(args, ct);
        if (IsLegacyTlsFailure(exit, stderr))
        {
            args.Add("--ciphers");
            args.Add(LegacyTlsCipher);
            (exit, stdout, stderr) = await RunAsync(args, ct);
        }

        if (exit != 0)
        {
            throw new HttpRequestException($"curl HEAD failed for {url}: {stderr.Trim()}");
        }

        // with redirects curl prints several header blocks; the last block plus the trailing status line is the answer
        var lines = stdout.TrimEnd('\r', '\n').Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        var statusLine = lines.LastOrDefault() ?? string.Empty;
        var status = int.TryParse(statusLine, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s) ? s : 0;
        var block = new List<string>();
        for (var i = lines.Count - 2; i >= 0; i--)
        {
            if (lines[i].Length == 0)
            {
                if (block.Count > 0)
                {
                    break; // end of the last header block (redirects print several)
                }

                continue; // blank line(s) between the headers and the -w status line
            }

            block.Insert(0, lines[i]);
        }

        long? length = null;
        DateTimeOffset? lastModified = null;
        string? etag = null;
        foreach (var line in block)
        {
            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            var name = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();
            if (name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) &&
                long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var len))
            {
                length = len;
            }
            else if (name.Equals("Last-Modified", StringComparison.OrdinalIgnoreCase) &&
                DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var lm))
            {
                lastModified = lm.ToUniversalTime();
            }
            else if (name.Equals("ETag", StringComparison.OrdinalIgnoreCase))
            {
                etag = value;
            }
        }

        return (status, length, lastModified, etag);
    }

    private static bool IsLegacyTlsFailure(int exit, string stderr) =>
        exit != 0 && (stderr.Contains("SSL", StringComparison.OrdinalIgnoreCase) || stderr.Contains("TLS", StringComparison.OrdinalIgnoreCase));

    private static async Task<(int Exit, string Stdout, string Stderr)> RunAsync(IReadOnlyList<string> args, CancellationToken ct)
    {
        Process process;
        try
        {
            var startInfo = new ProcessStartInfo("curl") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            process = Process.Start(startInfo) ?? throw new HttpRequestException("curl could not be started");
        }
        catch (Exception ex) when (ex is not HttpRequestException)
        {
            throw new HttpRequestException($"curl transport unavailable: {ex.Message}");
        }

        using (process)
        {
            var stdout = process.StandardOutput.ReadToEndAsync(ct);
            var stderr = process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);
            return (process.ExitCode, await stdout, await stderr);
        }
    }
}

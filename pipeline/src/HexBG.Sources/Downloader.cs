using System.Net;
using System.Security.Cryptography;
using System.Text.Json;

namespace HexBG.Sources;

/// <summary>
/// Downloads registered sources into a cache OUTSIDE the repository. Idempotent:
/// a cached file whose recorded URL still matches is checked with a HEAD request
/// (size, then Last-Modified/ETag) and is not redownloaded when unchanged.
/// Supports file:// URLs for test fixtures.
/// </summary>
public sealed class Downloader
{
    public const string CacheDirEnvVar = "HEXBG_CACHE_DIR";

    internal const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private static readonly JsonSerializerOptions MetaOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly string cacheDirPath;
    private readonly HttpClient http;

    public Downloader(string cacheDir, HttpClient? http = null)
    {
        this.cacheDirPath = Path.GetFullPath(cacheDir);
        this.http = http ?? new HttpClient();

        // results.cik.bg sits behind Cloudflare, which rejects requests without a browser User-Agent
        this.http.DefaultRequestHeaders.UserAgent.ParseAdd(BrowserUserAgent);
    }

    public static string DefaultCacheDir =>
        Environment.GetEnvironmentVariable(CacheDirEnvVar) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".hexbg", "cache");

    public string CacheDir => this.cacheDirPath;

    public async Task<DownloadResult> FetchAsync(SourceEntry source, CancellationToken ct = default)
    {
        Directory.CreateDirectory(this.cacheDirPath);
        var fileName = source.FileName ?? source.Id + ExtensionOf(source.Url);
        var cachePath = Path.Combine(this.cacheDirPath, fileName);
        var metaPath = Path.Combine(this.cacheDirPath, source.Id + ".meta.json");

        if (File.Exists(cachePath) && File.Exists(metaPath))
        {
            var meta = JsonSerializer.Deserialize<CacheMeta>(File.ReadAllText(metaPath), MetaOptions);
            if (meta is not null && meta.Url == source.Url && await this.IsUnchangedAsync(source.Url, meta, ct))
            {
                return new DownloadResult(source, cachePath, ToRecord(source, meta), FromCache: true);
            }
        }

        var tmp = cachePath + ".part";
        var (size, sha256, lastModified, etag) = await this.DownloadToAsync(source.Url, tmp, ct);

        // an empty body means the URL does not serve the file (nsi.bg answers missing paths with 200 + empty
        // body); never cache or record it — stop and report instead (docs/METHOD.md rule 7)
        if (size == 0)
        {
            File.Delete(tmp);
            throw new InvalidDataException($"Download of '{source.Id}' from {source.Url} returned an empty body (0 bytes); the URL does not serve the expected file");
        }

        File.Move(tmp, cachePath, overwrite: true);

        var newMeta = new CacheMeta
        {
            Url = source.Url,
            SizeBytes = size,
            Sha256 = sha256,
            DownloadedAt = DateTimeOffset.UtcNow,
            LastModified = lastModified,
            ETag = etag,
        };
        await File.WriteAllTextAsync(metaPath, JsonSerializer.Serialize(newMeta, MetaOptions), ct);
        return new DownloadResult(source, cachePath, ToRecord(source, newMeta), FromCache: false);
    }

    private static ManifestSource ToRecord(SourceEntry source, CacheMeta meta) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Url = meta.Url,
        DownloadedAt = meta.DownloadedAt,
        SizeBytes = meta.SizeBytes,
        Sha256 = meta.Sha256,
    };

    private static async Task<(long Size, string Sha256)> HashAsync(Stream input, string tmpPath, CancellationToken ct)
    {
        await using var output = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var sha = SHA256.Create();
        var buffer = new byte[81920];
        long size = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            sha.TransformBlock(buffer, 0, read, null, 0);
            size += read;
        }

        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return (size, Convert.ToHexString(sha.Hash!).ToLowerInvariant());
    }

    private static string ExtensionOf(string url)
    {
        var ext = Path.GetExtension(new Uri(url).AbsolutePath);
        return string.IsNullOrEmpty(ext) ? ".bin" : ext;
    }

    private static bool IsForbidden(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.Forbidden;

    private static bool ValidatorsAgree(long? length, DateTimeOffset? lastModified, string? etag, CacheMeta meta)
    {
        // unchanged only when every validator the server sends agrees with the cache;
        // with no validators at all we cannot prove "unchanged", so redownload (safe direction)
        if (length is null && lastModified is null && etag is null)
        {
            return false;
        }

        if (length is not null && length != meta.SizeBytes)
        {
            return false;
        }

        if (lastModified is not null && meta.LastModified != lastModified.Value)
        {
            return false;
        }

        if (etag is not null && meta.ETag != etag)
        {
            return false;
        }

        return true;
    }

    private async Task<(long Size, string Sha256, DateTimeOffset? LastModified, string? ETag)> DownloadToAsync(string url, string tmpPath, CancellationToken ct)
    {
        var uri = new Uri(url);
        if (uri.IsFile)
        {
            long fileSize;
            string fileSha;
            await using (var input = new FileStream(uri.LocalPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                (fileSize, fileSha) = await HashAsync(input, tmpPath, ct);
            }

            return (fileSize, fileSha, new DateTimeOffset(File.GetLastWriteTimeUtc(uri.LocalPath)), null);
        }

        HttpResponseMessage response;
        try
        {
            response = await this.http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (HttpRequestException)
        {
            // the host may reject .NET's TLS fingerprint at handshake time (Cloudflare from CI runners does); curl passes
            return await Curl.DownloadAsync(url, tmpPath, ct);
        }

        if (IsForbidden(response))
        {
            response.Dispose();

            // results.cik.bg answers .NET with 403 (with or without a Cf-Mitigated challenge header); curl passes
            return await Curl.DownloadAsync(url, tmpPath, ct);
        }

        response.EnsureSuccessStatusCode();
        long size;
        string sha256;
        await using (var input = await response.Content.ReadAsStreamAsync(ct))
        {
            (size, sha256) = await HashAsync(input, tmpPath, ct);
        }

        return (size, sha256, response.Content.Headers.LastModified?.ToUniversalTime(), response.Headers.ETag?.Tag);
    }

    private async Task<bool> IsUnchangedAsync(string url, CacheMeta meta, CancellationToken ct)
    {
        var uri = new Uri(url);
        if (uri.IsFile)
        {
            return new FileInfo(uri.LocalPath).Length == meta.SizeBytes;
        }

        using var request = new HttpRequestMessage(HttpMethod.Head, url);
        HttpResponseMessage response;
        try
        {
            response = await this.http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (HttpRequestException)
        {
            var tlsHead = await Curl.HeadAsync(url, ct);
            return tlsHead.Status == 200 && ValidatorsAgree(tlsHead.Length, tlsHead.LastModified, tlsHead.ETag, meta);
        }

        if (IsForbidden(response))
        {
            response.Dispose();
            var head = await Curl.HeadAsync(url, ct);
            return head.Status == 200 && ValidatorsAgree(head.Length, head.LastModified, head.ETag, meta);
        }

        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        return ValidatorsAgree(
            response.Content.Headers.ContentLength,
            response.Content.Headers.LastModified?.ToUniversalTime(),
            response.Headers.ETag?.Tag,
            meta);
    }
}

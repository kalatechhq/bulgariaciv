using System.Security.Cryptography;
using System.Text.Json;

namespace HexBG.Sources;

public sealed record DownloadResult(SourceEntry Source, string CachePath, ManifestSource Record, bool FromCache);

/// <summary>Cache-side metadata used for change detection (never part of the manifest).</summary>
internal sealed class CacheMeta
{
    public string Url { get; set; } = "";
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = "";
    public DateTimeOffset DownloadedAt { get; set; }
    public DateTimeOffset? LastModified { get; set; }
    public string? ETag { get; set; }
}

/// <summary>
/// Downloads registered sources into a cache OUTSIDE the repository. Idempotent:
/// a cached file whose recorded URL still matches is checked with a HEAD request
/// (size, then Last-Modified/ETag) and is not redownloaded when unchanged.
/// Supports file:// URLs for test fixtures.
/// </summary>
public sealed class Downloader
{
    public const string CacheDirEnvVar = "HEXBG_CACHE_DIR";

    private static readonly JsonSerializerOptions MetaOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly string _cacheDir;
    private readonly HttpClient _http;

    public Downloader(string cacheDir, HttpClient? http = null)
    {
        _cacheDir = Path.GetFullPath(cacheDir);
        _http = http ?? new HttpClient();
    }

    public static string DefaultCacheDir =>
        Environment.GetEnvironmentVariable(CacheDirEnvVar) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".hexbg", "cache");

    public string CacheDir => _cacheDir;

    public async Task<DownloadResult> FetchAsync(SourceEntry source, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_cacheDir);
        var fileName = source.FileName ?? source.Id + ExtensionOf(source.Url);
        var cachePath = Path.Combine(_cacheDir, fileName);
        var metaPath = Path.Combine(_cacheDir, source.Id + ".meta.json");

        if (File.Exists(cachePath) && File.Exists(metaPath))
        {
            var meta = JsonSerializer.Deserialize<CacheMeta>(File.ReadAllText(metaPath), MetaOptions);
            if (meta is not null && meta.Url == source.Url && await IsUnchangedAsync(source.Url, meta, ct))
                return new DownloadResult(source, cachePath, ToRecord(source, meta), FromCache: true);
        }

        var tmp = cachePath + ".part";
        var (size, sha256, lastModified, etag) = await DownloadToAsync(source.Url, tmp, ct);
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

        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        long size;
        string sha256;
        await using (var input = await response.Content.ReadAsStreamAsync(ct))
        {
            (size, sha256) = await HashAsync(input, tmpPath, ct);
        }
        return (size, sha256, response.Content.Headers.LastModified?.ToUniversalTime(), response.Headers.ETag?.Tag);
    }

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

    private async Task<bool> IsUnchangedAsync(string url, CacheMeta meta, CancellationToken ct)
    {
        var uri = new Uri(url);
        if (uri.IsFile)
            return new FileInfo(uri.LocalPath).Length == meta.SizeBytes;

        using var request = new HttpRequestMessage(HttpMethod.Head, url);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            return false;

        var length = response.Content.Headers.ContentLength;
        var lastModified = response.Content.Headers.LastModified?.ToUniversalTime();
        var etag = response.Headers.ETag?.Tag;

        // unchanged only when every validator the server sends agrees with the cache;
        // with no validators at all we cannot prove "unchanged", so redownload (safe direction)
        if (length is null && lastModified is null && etag is null)
            return false;
        if (length is not null && length != meta.SizeBytes)
            return false;
        if (lastModified is not null && meta.LastModified != lastModified.Value)
            return false;
        if (etag is not null && meta.ETag != etag)
            return false;
        return true;
    }

    private static string ExtensionOf(string url)
    {
        var ext = Path.GetExtension(new Uri(url).AbsolutePath);
        return string.IsNullOrEmpty(ext) ? ".bin" : ext;
    }
}

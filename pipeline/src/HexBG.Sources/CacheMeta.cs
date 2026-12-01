namespace HexBG.Sources;

/// <summary>Cache-side metadata used for change detection (never part of the manifest).</summary>
internal sealed class CacheMeta
{
    public string Url { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string Sha256 { get; set; } = string.Empty;

    public DateTimeOffset DownloadedAt { get; set; }

    public DateTimeOffset? LastModified { get; set; }

    public string? ETag { get; set; }
}

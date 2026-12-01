namespace HexBG.Sources;

/// <summary>One recorded download: URL, download date, size and SHA-256.</summary>
public sealed class ManifestSource
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public DateTimeOffset DownloadedAt { get; set; }

    public long SizeBytes { get; set; }

    public string Sha256 { get; set; } = string.Empty;
}

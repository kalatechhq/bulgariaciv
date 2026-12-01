namespace HexBG.Sources;

/// <summary>
/// A registered input source. Every download of a registered source is recorded
/// in pipeline/manifest.json with URL, download date, size and SHA-256.
/// </summary>
public sealed record SourceEntry(
    string Id,
    string Name,
    string Url,
    string? License = null,
    string? Notes = null,
    string? FileName = null);

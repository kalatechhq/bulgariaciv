namespace HexBG.Sources;

/// <summary>The outcome of one fetch: the source, its cache file, the manifest record and whether it came from the cache.</summary>
public sealed record DownloadResult(SourceEntry Source, string CachePath, ManifestSource Record, bool FromCache);

using System.Text.Encodings.Web;
using System.Text.Json;

namespace HexBG.Sources;

/// <summary>One recorded download: URL, download date, size and SHA-256.</summary>
public sealed class ManifestSource
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTimeOffset DownloadedAt { get; set; }
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = "";
}

/// <summary>
/// pipeline/manifest.json — written by the pipeline, read directly by the web app
/// for source attribution (source, year, download date, hash) on every lens.
/// </summary>
public sealed class Manifest
{
    public DateTimeOffset GeneratedAt { get; set; }
    public List<ManifestSource> Sources { get; set; } = new();

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Manifest Load(string path) =>
        JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path), Options) ?? new Manifest();

    public void Save(string path)
    {
        GeneratedAt = DateTimeOffset.UtcNow;
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(this, Options) + Environment.NewLine);
    }
}

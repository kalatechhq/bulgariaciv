using System.Text.Encodings.Web;
using System.Text.Json;

namespace HexBG.Sources;

/// <summary>
/// pipeline/manifest.json — written by the pipeline, read directly by the web app
/// for source attribution (source, year, download date, hash) on every lens.
/// </summary>
public sealed class Manifest
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public DateTimeOffset GeneratedAt { get; set; }

    public List<ManifestSource> Sources { get; set; } = new();

    public static Manifest Load(string path) =>
        JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path), Options) ?? new Manifest();

    public void Save(string path)
    {
        this.GeneratedAt = DateTimeOffset.UtcNow;
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(this, Options) + Environment.NewLine);
    }
}

using System.Text.Encodings.Web;
using System.Text.Json;

namespace HexBG.Lenses;

/// <summary>Writes lens files into pipeline/out/lenses/ (copied to the web app by scripts/collect-data.mjs).</summary>
public static class LensWriter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void Write(string lensesDir, LensDefinition lens)
    {
        Directory.CreateDirectory(lensesDir);
        var payload = new
        {
            lens.Id,
            lens.Level,
            lens.Year,
            lens.Palette,
            Titles = lens.Titles,
            Unit = lens.Unit,
            lens.Group,
            lens.SourceIds,
            lens.File,
            Values = lens.Values,
        };
        File.WriteAllText(Path.Combine(lensesDir, lens.File), JsonSerializer.Serialize(payload, Options) + Environment.NewLine);
    }
}

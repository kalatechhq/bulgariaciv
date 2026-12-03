using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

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
        var payload = new JsonObject
        {
            ["id"] = lens.Id,
            ["level"] = lens.Level,
            ["year"] = lens.Year,
            ["palette"] = lens.Palette,
            ["titles"] = JsonSerializer.SerializeToNode(lens.Titles, Options),
            ["unit"] = JsonSerializer.SerializeToNode(lens.Unit, Options),
            ["group"] = lens.Group,
            ["sourceIds"] = JsonSerializer.SerializeToNode(lens.SourceIds, Options),
            ["file"] = lens.File,
            ["values"] = JsonSerializer.SerializeToNode(lens.Values, Options),
        };

        // "format" is optional in the web schema; omitted entirely when the lens has none
        if (lens.Format is not null)
        {
            payload["format"] = lens.Format;
        }

        File.WriteAllText(Path.Combine(lensesDir, lens.File), payload.ToJsonString(Options) + Environment.NewLine);
    }
}

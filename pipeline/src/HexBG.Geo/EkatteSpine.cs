using System.Globalization;
using System.Text.Json;

namespace HexBG.Geo;

/// <summary>One spine row: a settlement keyed by its ЕКАТТЕ code, with parent keys and coordinates.</summary>
public sealed record Settlement(
    string Ekatte,
    string Name,
    string? NameEn,
    int Kind,
    int Category,
    string Oblast,
    string OblastName,
    string Obshtina,
    string ObshtinaName,
    string? Kmetstvo,
    double? Lon,
    double? Lat,
    string? HexId = null);

/// <summary>
/// The ЕКАТТЕ spine (join spine for every dataset, docs/METHOD.md): all settlements from the
/// official classifier export, joined with settlement coordinates by ЕКАТТЕ code.
/// Settlements without usable coordinates are kept with null coordinates and listed in
/// <see cref="SpineLoadResult.WithoutCoordinates"/> — never dropped, never estimated.
/// </summary>
public sealed record SpineLoadResult(IReadOnlyList<Settlement> Settlements, IReadOnlyList<string> WithoutCoordinates);

public static class EkatteSpine
{
    /// <summary>
    /// Loads the spine from the official territorial-units JSON export (nrnm.nsi.bg) and the
    /// settlement-coordinates CSV extract (yurukov/Bulgaria-geocoding, settlements_loc.csv).
    /// </summary>
    public static SpineLoadResult Load(string territorialUnitsJsonPath, string locationsCsvPath)
    {
        var locations = LoadLocations(locationsCsvPath);

        using var doc = JsonDocument.Parse(File.ReadAllText(territorialUnitsJsonPath));
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Expected a JSON array in {territorialUnitsJsonPath}");

        var settlements = new List<Settlement>();
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            // the export's last row is metadata ("Дата и час на изготвяне на справката"...) — skip rows without an ЕКАТТЕ code
            if (!element.TryGetProperty("ekatte", out var ekatteEl) || ekatteEl.ValueKind != JsonValueKind.String)
                continue;

            var ekatte = ekatteEl.GetString()!;
            locations.TryGetValue(ekatte, out var loc);
            settlements.Add(new Settlement(
                Ekatte: ekatte,
                Name: Str(element, "name"),
                NameEn: StrOrNull(element, "name_en"),
                Kind: Int(element, "kind"),
                Category: Int(element, "category"),
                Oblast: Str(element, "oblast"),
                OblastName: Str(element, "oblast_name"),
                Obshtina: Str(element, "obshtina"),
                ObshtinaName: Str(element, "obshtina_name"),
                Kmetstvo: StrOrNull(element, "kmetstvo"),
                Lon: loc?.lon,
                Lat: loc?.lat));
        }

        var withoutCoordinates = settlements
            .Where(s => s.Lon is null || s.Lat is null)
            .Select(s => s.Ekatte)
            .OrderBy(e => e, StringComparer.Ordinal)
            .ToList();

        return new SpineLoadResult(settlements, withoutCoordinates);
    }

    private static Dictionary<string, (double lon, double lat)?> LoadLocations(string csvPath)
    {
        var result = new Dictionary<string, (double, double)?>(StringComparer.Ordinal);
        var lines = File.ReadAllLines(csvPath);
        if (lines.Length == 0)
            return result;

        var header = ParseCsvLine(lines[0]);
        var ekatteCol = Array.FindIndex(header, h => h == "ekatte");
        var geoCol = Array.FindIndex(header, h => h == "geo");
        if (ekatteCol < 0 || geoCol < 0)
            throw new InvalidDataException($"locations CSV {csvPath} must have 'ekatte' and 'geo' columns");

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;
            var fields = ParseCsvLine(lines[i]);
            if (ekatteCol >= fields.Length || geoCol >= fields.Length)
                continue;
            var ekatte = fields[ekatteCol];
            if (ekatte.Length == 0)
                continue;
            result[ekatte] = TryParseGeo(fields[geoCol]);
        }
        return result;
    }

    private static (double lon, double lat)? TryParseGeo(string geo)
    {
        // geo is "lon,lat" (e.g. "23.075925,43.687317"); anything unparsable counts as no usable coordinates
        var parts = geo.Split(',');
        if (parts.Length != 2)
            return null;
        if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            return null;
        if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat))
            return null;
        return (lon, lat);
    }

    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var sb = new System.Text.StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { fields.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        fields.Add(sb.ToString());
        return fields.ToArray();
    }

    private static string Str(JsonElement element, string name) =>
        element.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

    private static string? StrOrNull(JsonElement element, string name) =>
        element.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int Int(JsonElement element, string name) =>
        element.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : 0;
}

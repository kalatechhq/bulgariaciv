using System.Globalization;
using System.Text.Json;

namespace HexBG.Geo;

public static class EkatteSpine
{
    /// <summary>
    /// Loads the spine from the official territorial-units JSON export (nrnm.nsi.bg) and the
    /// settlement-coordinates CSV extract (yurukov/Bulgaria-geocoding, settlements_loc.csv).
    /// </summary>
    /// <param name="territorialUnitsJsonPath">Path to the territorial-units JSON export.</param>
    /// <param name="locationsCsvPath">Path to the settlements_loc.csv coordinates extract.</param>
    /// <returns>The settlements with their ЕКАТТЕ keys, parents and coordinates, plus the codes without usable coordinates.</returns>
    public static SpineLoadResult Load(string territorialUnitsJsonPath, string locationsCsvPath)
    {
        var locations = LoadLocations(locationsCsvPath);

        using var doc = JsonDocument.Parse(File.ReadAllText(territorialUnitsJsonPath));
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException($"Expected a JSON array in {territorialUnitsJsonPath}");
        }

        var settlements = new List<Settlement>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            // the export's trailing row is metadata ("Дата и час на изготвяне на справката"...) — rows without an ЕКАТТЕ
            // code are not settlements and are skipped (as of 2026-12-01: 5,257 rows = 5,256 settlements + 1 metadata row)
            if (!element.TryGetProperty("ekatte", out var ekatteEl) || ekatteEl.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var ekatte = ekatteEl.GetString()!;
            if (!seen.Add(ekatte))
            {
                throw new InvalidDataException($"Duplicate ЕКАТТЕ code '{ekatte}' in {territorialUnitsJsonPath}");
            }

            locations.TryGetValue(ekatte, out var loc);
            settlements.Add(new Settlement(
                Ekatte: ekatte,
                Name: StrOrNull(element, "name"),
                NameEn: StrOrNull(element, "name_en"),
                Kind: IntOrNull(element, "kind"),
                Category: IntOrNull(element, "category"),
                Oblast: StrOrNull(element, "oblast"),
                OblastName: StrOrNull(element, "oblast_name"),
                Obshtina: StrOrNull(element, "obshtina"),
                ObshtinaName: StrOrNull(element, "obshtina_name"),
                Kmetstvo: StrOrNull(element, "kmetstvo"),
                Nuts3: StrOrNull(element, "nuts3"),
                Lon: loc?.Lon,
                Lat: loc?.Lat));
        }

        var withoutCoordinates = settlements
            .Where(s => s.Lon is null || s.Lat is null)
            .Select(s => s.Ekatte)
            .OrderBy(e => e, StringComparer.Ordinal)
            .ToList();

        return new SpineLoadResult(settlements, withoutCoordinates);
    }

    private static Dictionary<string, (double Lon, double Lat)?> LoadLocations(string csvPath)
    {
        var result = new Dictionary<string, (double, double)?>(StringComparer.Ordinal);
        var lines = File.ReadAllLines(csvPath);
        if (lines.Length == 0)
        {
            return result;
        }

        var header = ParseCsvLine(lines[0]);
        var ekatteCol = Array.FindIndex(header, h => h == "ekatte");
        var geoCol = Array.FindIndex(header, h => h == "geo");
        if (ekatteCol < 0 || geoCol < 0)
        {
            throw new InvalidDataException($"locations CSV {csvPath} must have 'ekatte' and 'geo' columns");
        }

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var fields = ParseCsvLine(lines[i]);
            if (ekatteCol >= fields.Length || geoCol >= fields.Length)
            {
                continue;
            }

            var ekatte = fields[ekatteCol];
            if (ekatte.Length == 0)
            {
                continue;
            }

            result[ekatte] = TryParseGeo(fields[geoCol]);
        }

        return result;
    }

    private static (double Lon, double Lat)? TryParseGeo(string geo)
    {
        // geo is "lon,lat" (e.g. "23.075925,43.687317"); anything unparsable counts as no usable coordinates
        var parts = geo.Split(',');
        if (parts.Length != 2)
        {
            return null;
        }

        if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
        {
            return null;
        }

        if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat))
        {
            return null;
        }

        return (Lon: lon, Lat: lat);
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
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        fields.Add(sb.ToString());
        return fields.ToArray();
    }

    private static string? StrOrNull(JsonElement element, string name) =>
        element.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? IntOrNull(JsonElement element, string name) =>
        element.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;
}

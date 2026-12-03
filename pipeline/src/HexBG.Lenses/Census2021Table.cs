using System.Text.RegularExpressions;

namespace HexBG.Lenses;

/// <summary>
/// One unit of a Census 2021 theme table: the unit row's own total plus its category rows
/// (indented labels in column A, values in column B), keyed by the normalized category label.
/// </summary>
public sealed record Census2021Unit(
    double? Total,
    IReadOnlyDictionary<string, double?> Categories);

/// <summary>
/// One NSI Census 2021 theme table (single-sheet XLSX, municipality level): the country row with
/// its category rows and the municipality units keyed by obshtina ЕКАТТЕ code. Unit rows (country,
/// oblast, municipality) are classified against the ЕКАТТЕ spine exactly like the NSI time-series
/// tables; indented rows are category rows of the current unit. An unrecognized non-indented row is
/// an error — never guessed. Missing is null, never zero.
/// </summary>
public sealed record Census2021Table(
    double? CountryTotal,
    IReadOnlyDictionary<string, double?> CountryCategories,
    IReadOnlyDictionary<string, Census2021Unit> Municipalities)
{
    public static Census2021Table Load(string xlsxPath, SpineTerritoryIndex spine)
    {
        var rows = NsiXlsx.LoadFirstSheet(xlsxPath);

        var start = -1;
        for (var i = 0; i < rows.Count; i++)
        {
            if (IsCountryLabel(SpineTerritoryIndex.NormalizeName(rows[i].Name)))
            {
                start = i;
                break;
            }
        }

        if (start < 0)
        {
            throw new InvalidDataException("No country row ('ОБЩО за страната' / 'ОБЩО') found; the sheet is not a Census 2021 theme table");
        }

        double? countryTotal = null;
        var countryCategories = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
        var municipalities = new Dictionary<string, (double? Total, Dictionary<string, double?> Categories)>(StringComparer.OrdinalIgnoreCase);
        string? currentOblast = null;
        string? currentMunicipality = null;
        var currentIsCountry = false;

        for (var i = start; i < rows.Count; i++)
        {
            var row = rows[i];
            if (string.IsNullOrWhiteSpace(row.Name))
            {
                continue;
            }

            var name = SpineTerritoryIndex.NormalizeName(row.Name);
            if (name.Length == 0 || name.StartsWith('*'))
            {
                continue;
            }

            // category rows are indented in the Census 2021 theme files; they attach to the current unit
            if (char.IsWhiteSpace(row.Name[0]))
            {
                var label = CategoryLabel(row.Name);
                if (currentMunicipality is not null)
                {
                    var unit = municipalities[currentMunicipality];
                    unit.Categories[label] = row.Total;
                }
                else if (currentIsCountry)
                {
                    countryCategories[label] = row.Total;
                }

                continue;
            }

            if (IsCountryLabel(name))
            {
                countryTotal = row.Total;
                currentOblast = null;
                currentMunicipality = null;
                currentIsCountry = true;
                continue;
            }

            currentIsCountry = false;

            // municipality first: an oblast whose name equals one of its obshtinas (Благоевград)
            // appears as an oblast row and then again as the obshtina row under it
            var municipality = ResolveMunicipality(name, currentOblast, spine);
            if (municipality is not null)
            {
                currentMunicipality = municipality;
                if (!municipalities.ContainsKey(municipality))
                {
                    municipalities[municipality] = (row.Total, new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase));
                }
                else
                {
                    // a split municipality (e.g. "X-селска" + "X-градска") contributes component rows: totals sum, categories merge
                    var unit = municipalities[municipality];
                    unit.Total = SumNullable(unit.Total, row.Total);
                    municipalities[municipality] = unit;
                }

                continue;
            }

            if (spine.OblastCodeByName.TryGetValue(name, out _))
            {
                currentOblast = name;
                currentMunicipality = null;
                continue;
            }

            throw new InvalidDataException($"Unrecognized row '{row.Name}' (row {row.RowNumber}) in {xlsxPath} — not in the ЕКАТТЕ spine and not an indented category row");
        }

        return new Census2021Table(
            countryTotal,
            countryCategories,
            municipalities.ToDictionary(
                kv => kv.Key,
                kv => new Census2021Unit(kv.Value.Total, kv.Value.Categories),
                StringComparer.OrdinalIgnoreCase));
    }

    private static string? ResolveMunicipality(string name, string? currentOblast, SpineTerritoryIndex spine)
    {
        if (currentOblast is null)
        {
            return null;
        }

        ObshtinaRef? OfCurrentOblast(string n) =>
            spine.ObshtinaByName.TryGetValue(n, out var refs)
                ? refs.FirstOrDefault(r => string.Equals(r.OblastName, currentOblast, StringComparison.OrdinalIgnoreCase))
                : null;

        if (OfCurrentOblast(name) is { } match)
        {
            return match.Obshtina;
        }

        // suffixed rows ("X-град"/"X-село") belong to the obshtina "X"
        if (name.EndsWith("-град", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-село", StringComparison.OrdinalIgnoreCase))
        {
            var baseName = name.Substring(0, name.LastIndexOf('-'));
            if (OfCurrentOblast(baseName) is { } baseMatch)
            {
                return baseMatch.Obshtina;
            }
        }

        return null;
    }

    private static double? SumNullable(double? a, double? b) =>
        a is null && b is null ? null : (a ?? 0) + (b ?? 0);

    private static string CategoryLabel(string rawName)
    {
        var collapsed = Regex.Replace(rawName.Trim(), @"\s+", " ");
        return collapsed;
    }

    private static bool IsCountryLabel(string normalizedName)
    {
        var upper = normalizedName.ToUpperInvariant();
        return upper is "ОБЩО" or "ОБЩО ЗА СТРАНАТА";
    }
}

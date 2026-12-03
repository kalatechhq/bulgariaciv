using System.Text.RegularExpressions;

using HexBG.Geo;

namespace HexBG.Lenses;

/// <summary>
/// One sheet of an NSI Census 2021 theme table in its real columnar layout: column A carries the
/// EKATTE code (BG = country, oblast codes, BGx statistical regions, 5-digit settlements, obshtina
/// codes), column B the name, column C the unit total ("Общо") and columns D on the categories under
/// a two-row header (optional group row above the label row, e.g. Общо / Мъже / Жени over the
/// 5-year age bands). The join to the spine is by obshtina EKATTE code in column A; oblast, region
/// and settlement rows are skipped, any other code fails the build. A blank row after the data ends
/// the table (footnote block below). Category keys are dash-normalized labels ("0 - 4" → "0-4"),
/// prefixed with the group when the group is not "Общо" ("Мъже 20 - 24" → "Мъже 20-24"). Missing
/// cells and "-" read as null, never zero.
/// </summary>
public sealed record Census2021Table(
    double? CountryTotal,
    IReadOnlyDictionary<string, double?> CountryCategories,
    IReadOnlyDictionary<string, Census2021Unit> Municipalities)
{
    private const string CountryCode = "BG";
    private const string TotalGroupLabel = "Общо";

    private static readonly Regex StatisticalRegionCode = new(@"^BG\d+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SettlementCode = new(@"^\d+$", RegexOptions.Compiled);

    public static Census2021Table Load(string xlsxPath, SpineLoadResult spine, int sheetNumber = 1)
    {
        var rows = NsiXlsx.LoadSheet(xlsxPath, sheetNumber);
        var obshtinaCodes = new HashSet<string>(
            spine.Settlements.Select(s => s.Obshtina).OfType<string>(),
            StringComparer.OrdinalIgnoreCase);
        var oblastCodes = new HashSet<string>(
            spine.Settlements.Select(s => s.Oblast).OfType<string>(),
            StringComparer.OrdinalIgnoreCase);

        // the label row is the first header row with a blank code cell, a total label in column C
        // and a different first category label in column D (a group row repeats column C in D)
        var labelRowIndex = -1;
        for (var i = 0; i < rows.Count && i < 10; i++)
        {
            if (Text(rows[i], 0) is not null)
            {
                continue;
            }

            var totalLabel = Text(rows[i], 2);
            var firstCategory = Text(rows[i], 3);
            if (totalLabel is null || firstCategory is null || totalLabel == firstCategory)
            {
                continue;
            }

            labelRowIndex = i;
            break;
        }

        if (labelRowIndex < 0)
        {
            throw new InvalidDataException(
                $"No category label row (blank code, total label in column C, category in column D) in the first 10 rows of sheet #{sheetNumber} in {xlsxPath}");
        }

        // the optional group row sits directly above the label row and repeats the total label in
        // column C (e.g. "Общо" over the bands, "Мъже"/"Жени" over the sex groups); the year row
        // above files without groups also carries text in some files, so require the same total label
        var groupRowIndex = labelRowIndex - 1;
        var hasGroups = groupRowIndex >= 0
            && Text(rows[groupRowIndex], 2) == Text(rows[labelRowIndex], 2)
            && Text(rows[groupRowIndex], 3) is not null;

        var columnKeys = new List<KeyValuePair<int, string>>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var c = 3; c < rows[labelRowIndex].Cells.Count; c++)
        {
            var label = NormalizeLabel(Text(rows[labelRowIndex], c));
            if (label is null)
            {
                continue;
            }

            string key;
            if (hasGroups)
            {
                var group = NormalizeLabel(Text(rows[groupRowIndex], c));
                key = string.IsNullOrEmpty(group) || string.Equals(group, TotalGroupLabel, StringComparison.OrdinalIgnoreCase)
                    ? label
                    : group + " " + label;
            }
            else
            {
                key = label;
            }

            if (!seenKeys.Add(key))
            {
                throw new InvalidDataException(
                    $"Duplicate category column '{key}' (column {c + 1}) in sheet #{sheetNumber} of {xlsxPath}");
            }

            columnKeys.Add(new KeyValuePair<int, string>(c, key));
        }

        double? countryTotal = null;
        var countryCategories = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
        var municipalities = new Dictionary<string, Census2021Unit>(StringComparer.OrdinalIgnoreCase);
        var sawData = false;
        foreach (var row in rows.Skip(labelRowIndex + 1))
        {
            var code = Code(row);
            if (code is null)
            {
                // a fully blank row after the data ends the table (the files carry a footnote block below)
                if (sawData && IsBlank(row))
                {
                    break;
                }

                continue;
            }

            // the files end with a footnote block ("Бележки" etc.): text in column A only, no name, no total
            if (sawData && IsFootnoteRow(row))
            {
                break;
            }

            sawData = true;
            if (string.Equals(code, CountryCode, StringComparison.OrdinalIgnoreCase))
            {
                if (countryTotal is not null)
                {
                    throw new InvalidDataException($"Duplicate country row ('{CountryCode}', row {row.RowNumber}) in sheet #{sheetNumber} of {xlsxPath}");
                }

                countryTotal = row.Cells.Count > 2 ? row.Cells[2].Number : null;
                foreach (var (column, key) in columnKeys)
                {
                    countryCategories[key] = Value(row, column);
                }

                continue;
            }

            if (obshtinaCodes.Contains(code))
            {
                if (municipalities.ContainsKey(code))
                {
                    throw new InvalidDataException($"Duplicate obshtina row '{code}' (row {row.RowNumber}) in sheet #{sheetNumber} of {xlsxPath}");
                }

                var categories = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);
                foreach (var (column, key) in columnKeys)
                {
                    categories[key] = Value(row, column);
                }

                municipalities[code] = new Census2021Unit(row.Cells.Count > 2 ? row.Cells[2].Number : null, categories);
                continue;
            }

            if (oblastCodes.Contains(code) || StatisticalRegionCode.IsMatch(code) || SettlementCode.IsMatch(code))
            {
                continue;
            }

            throw new InvalidDataException(
                $"Unrecognized code '{code}' (row {row.RowNumber}) in sheet #{sheetNumber} of {xlsxPath} — not an EKATTE obshtina or oblast code, statistical region or settlement");
        }

        if (countryTotal is null)
        {
            throw new InvalidDataException($"No country row ('{CountryCode}') found in sheet #{sheetNumber} of {xlsxPath}");
        }

        return new Census2021Table(countryTotal, countryCategories, municipalities);
    }

    private static string? Code(NsiGridRow row)
    {
        if (row.Cells.Count == 0)
        {
            return null;
        }

        var cell = row.Cells[0];
        if (cell.Text is not null)
        {
            var text = cell.Text.Trim();
            return text.Length == 0 ? null : text;
        }

        return cell.Number?.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string? Text(NsiGridRow row, int column)
    {
        if (column >= row.Cells.Count)
        {
            return null;
        }

        var text = row.Cells[column].Text?.Trim();
        return text is { Length: > 0 } ? text : null;
    }

    private static double? Value(NsiGridRow row, int column) =>
        column < row.Cells.Count ? row.Cells[column].Number : null;

    private static bool IsBlank(NsiGridRow row) =>
        row.Cells.All(c => c.Number is null && string.IsNullOrWhiteSpace(c.Text));

    private static bool IsFootnoteRow(NsiGridRow row) =>
        Text(row, 1) is null && (row.Cells.Count <= 2 || row.Cells[2].Number is null);

    private static string? NormalizeLabel(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        // NSI writes age bands as "0 - 4" with spaces around the dash; normalize to "0-4"
        var collapsed = Regex.Replace(raw.Trim(), @"\s*-\s*", "-");
        collapsed = Regex.Replace(collapsed, @"\s+", " ");
        return collapsed.Length == 0 ? null : collapsed;
    }
}

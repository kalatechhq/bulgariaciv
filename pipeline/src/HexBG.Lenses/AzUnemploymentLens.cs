using System.Globalization;
using System.Text.RegularExpressions;

using ClosedXML.Excel;

using HexBG.Geo;

namespace HexBG.Lenses;

/// <summary>
/// Loads registered unemployment from the Employment Agency annual labour-market review
/// (source az-unemployment-2025, issue #5). The agency publishes municipality-level unemployment
/// only in this review, as annual-average rates keyed by municipality name; the names are joined
/// to the ЕКАТТЕ spine by (oblast code, normalized name). The national reconciliation uses the
/// review's oblast counts sheet: the 28 oblast components must sum to the published national total.
/// </summary>
public static partial class AzUnemploymentLens
{
    public const string RatesSheetName = "Равнище на безработ. в страната";
    public const string CountsSheetName = "Регистрирани безработни лица";

    public const int VintageYear = 2025;

    // The counts sheet stores full-precision annual averages; compare at 10 decimals so the
    // summation order cannot flip the result, while any real discrepancy (>= 0.01) still fails.
    private const int ReconciliationDecimals = 10;

    private const string MunicipalityPrefix = "Община ";
    private const string OblastPrefix = "Област ";

    // column letters of the two sheets (ClosedXML cells are 1-based: A=1 ... J=10)
    private const int ColNuts = 1;
    private const int ColCode = 2;
    private const int ColLabel = 3;
    private const int ColRate2025 = 4;
    private const int ColCount2025 = 5;

    public static AzUnemploymentLoad Load(string xlsxPath, SpineLoadResult spine)
    {
        using var workbook = new XLWorkbook(xlsxPath);
        if (!workbook.Worksheets.TryGetWorksheet(RatesSheetName, out var ratesSheet))
        {
            throw new InvalidDataException($"Sheet '{RatesSheetName}' not found in {xlsxPath}; sheets: {string.Join(", ", workbook.Worksheets.Select(w => w.Name))}");
        }

        if (!workbook.Worksheets.TryGetWorksheet(CountsSheetName, out var countsSheet))
        {
            throw new InvalidDataException($"Sheet '{CountsSheetName}' not found in {xlsxPath}; sheets: {string.Join(", ", workbook.Worksheets.Select(w => w.Name))}");
        }

        var byOblastAndName = new Dictionary<string, string>(StringComparer.Ordinal);
        var obshtinaCountByOblast = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var group in spine.Settlements.Where(s => s.Oblast is not null && s.ObshtinaName is not null).GroupBy(s => (s.Oblast!, s.ObshtinaName!)))
        {
            var first = group.First();
            byOblastAndName[JoinKey(first.Oblast!, first.ObshtinaName!)] = first.Obshtina!;
            obshtinaCountByOblast[first.Oblast!] = obshtinaCountByOblast.TryGetValue(first.Oblast!, out var count) ? count + 1 : 1;
        }

        var rates = new List<(string Oblast, string Name, double? Rate)>();
        var currentOblast = string.Empty;
        foreach (var row in ratesSheet.RowsUsed())
        {
            var label = row.Cell(ColLabel).GetString();
            if (label.StartsWith(OblastPrefix, StringComparison.Ordinal))
            {
                currentOblast = row.Cell(ColCode).GetString().Trim();
                continue;
            }

            if (label.StartsWith(MunicipalityPrefix, StringComparison.Ordinal) && currentOblast.Length > 0)
            {
                var name = label[MunicipalityPrefix.Length..].Trim();
                rates.Add((currentOblast, name, ReadNumber(row.Cell(ColRate2025))));
            }
        }

        var unmatched = new List<string>();
        var ambiguous = new List<string>();
        var assigned = new Dictionary<string, double?>(StringComparer.Ordinal);
        var names = new Dictionary<string, (string Oblast, string Name)>(StringComparer.Ordinal);
        foreach (var (oblast, name, rate) in rates)
        {
            var code = ResolveObshtina(byOblastAndName, obshtinaCountByOblast, oblast, name);
            if (code is null)
            {
                unmatched.Add($"{oblast}/{name}");
                continue;
            }

            names.TryAdd(code, (oblast, name));
            if (assigned.ContainsKey(code))
            {
                // two published rows map to one obshtina (e.g. a town/villages split): never merge them
                assigned[code] = null;
                if (!ambiguous.Contains(code, StringComparer.Ordinal))
                {
                    ambiguous.Add(code);
                }

                continue;
            }

            assigned[code] = rate;
        }

        var municipalities = assigned
            .Select(pair => new AzMunicipalityRate(pair.Key, names[pair.Key].Oblast, names[pair.Key].Name, pair.Value))
            .OrderBy(m => m.ObshtinaCode, StringComparer.Ordinal)
            .ToList();

        var reconciliation = ReconcileCounts(countsSheet);
        return new AzUnemploymentLoad(municipalities, unmatched, ambiguous, reconciliation);
    }

    private static string? ResolveObshtina(Dictionary<string, string> byOblastAndName, Dictionary<string, int> obshtinaCountByOblast, string oblast, string name)
    {
        if (byOblastAndName.TryGetValue(JoinKey(oblast, name), out var code))
        {
            return code;
        }

        // the agency annotates some names ("Бяла (Русе)", "Добрич - град", "София (столица)"): retry without the suffix
        var cuts = new[] { name.IndexOf(" (", StringComparison.Ordinal), name.IndexOf(" - ", StringComparison.Ordinal) }
            .Where(i => i > 0)
            .ToList();
        if (cuts.Count > 0)
        {
            var baseName = name[..cuts.Min()].Trim();
            if (byOblastAndName.TryGetValue(JoinKey(oblast, baseName), out code))
            {
                return code;
            }
        }

        // an oblast with a single obshtina (Sofia-capital): any municipality row of that oblast is it
        if (obshtinaCountByOblast.TryGetValue(oblast, out var count) && count == 1)
        {
            return byOblastAndName.Where(pair => pair.Key.StartsWith(oblast + "|", StringComparison.Ordinal)).Select(pair => pair.Value).FirstOrDefault();
        }

        return null;
    }

    private static string JoinKey(string oblast, string name) => oblast + "|" + NormalizeName(name);

    private static string NormalizeName(string name)
    {
        // the agency files occasionally carry Latin look-alikes inside Cyrillic names (e.g. "Габрово")
        var mapped = new System.Text.StringBuilder(name.Length);
        foreach (var ch in name.ToLowerInvariant())
        {
            mapped.Append(ch switch
            {
                'a' => 'а',
                'c' => 'с',
                'e' => 'е',
                'o' => 'о',
                'p' => 'р',
                'x' => 'х',
                _ => ch,
            });
        }

        return SpineTerritoryIndex.NormalizeName(mapped.ToString());
    }

    private static LensReconciliation ReconcileCounts(IXLWorksheet countsSheet)
    {
        var components = new List<double>();
        double? national = null;
        foreach (var row in countsSheet.RowsUsed())
        {
            var nuts = row.Cell(ColNuts).GetString().Trim();
            if (nuts.Length == 0)
            {
                continue;
            }

            var value = ReadNumber(row.Cell(ColCount2025)); // 2025 annual-average count column
            if (value is null)
            {
                continue;
            }

            if (nuts == "BG" || nuts == "NUTS 3")
            {
                national = value; // the national row ("Средно за страната")
            }
            else if (Nuts3Pattern().IsMatch(nuts))
            {
                components.Add(value.Value);
            }
        }

        if (national is null)
        {
            throw new InvalidDataException($"Counts sheet '{CountsSheetName}' has no national total row");
        }

        return LensReconciliation.ForSum("az-unemployment", "registered unemployed persons (2025 annual average, persons)", components, national.Value, ReconciliationDecimals);
    }

    private static double? ReadNumber(IXLCell cell) =>
        !cell.IsEmpty() && cell.TryGetValue<double>(out var value) && !double.IsNaN(value)
            ? value
            : null;

    [GeneratedRegex("^BG[34][0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex Nuts3Pattern();
}

using System.Globalization;
using System.Text.RegularExpressions;

using ClosedXML.Excel;

namespace HexBG.Lenses;

/// <summary>
/// Loads regional GDP from the NSI direct publication file GDP_1.1.4_EUR.xlsx (source
/// nsi-gdp-regional-2024), sheet named by the vintage year (issue #5). The export carries
/// NUTS1/NUTS2/NUTS3 rows; the finest level is NUTS3 (the 28 oblasts), so the lens ships NUTS3
/// labelled with the year. Columns: I = GDP in million EUR, J = GDP per capita in EUR.
/// The reconciliation sums the NUTS3 GDP components and compares them with the national (BG) row.
/// </summary>
public static partial class NsiGdpLens
{
    public const int VintageYear = 2024;

    // The workbook publishes million EUR rounded to 0.01; compare at that published precision.
    private const int ReconciliationDecimals = 2;

    private const int ColNuts = 1;
    private const int ColName = 2;
    private const int ColGdpMlnEur = 9;
    private const int ColPerCapitaEur = 10;

    public static NsiGdpLoad Load(string xlsxPath, int year)
    {
        using var workbook = new XLWorkbook(xlsxPath);
        var sheetName = year.ToString(CultureInfo.InvariantCulture);
        if (!workbook.Worksheets.TryGetWorksheet(sheetName, out var sheet))
        {
            throw new InvalidDataException(
                $"Sheet '{sheetName}' not found in {xlsxPath}; sheets: {string.Join(", ", workbook.Worksheets.Select(w => w.Name))}");
        }

        NsiGdpRegion? national = null;
        var regions = new List<NsiGdpRegion>();
        foreach (var row in sheet.RowsUsed())
        {
            var code = row.Cell(ColNuts).GetString().Trim();
            if (code.Length == 0)
            {
                continue;
            }

            var gdp = ReadNumber(row.Cell(ColGdpMlnEur));
            var perCapita = ReadNumber(row.Cell(ColPerCapitaEur));
            if (gdp is null || perCapita is null)
            {
                continue;
            }

            var name = row.Cell(ColName).GetString().Trim();
            if (code == "BG")
            {
                national = new NsiGdpRegion(code, name, gdp.Value, perCapita.Value);
            }
            else if (Nuts3Pattern().IsMatch(code))
            {
                regions.Add(new NsiGdpRegion(code, name, gdp.Value, perCapita.Value));
            }
        }

        if (national is null)
        {
            throw new InvalidDataException($"Sheet '{sheetName}' has no national (BG) row");
        }

        var reconciliation = LensReconciliation.ForSum(
            "nsi-gdp-regional",
            $"GDP by NUTS3 region ({year}, million EUR)",
            regions.Select(r => r.GdpMlnEur).ToList(),
            national.GdpMlnEur,
            ReconciliationDecimals);
        return new NsiGdpLoad(regions, national, reconciliation);
    }

    private static double? ReadNumber(IXLCell cell) =>
        !cell.IsEmpty() && cell.TryGetValue<double>(out var value) && !double.IsNaN(value)
            ? value
            : null;

    [GeneratedRegex("^BG[34][0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex Nuts3Pattern();
}

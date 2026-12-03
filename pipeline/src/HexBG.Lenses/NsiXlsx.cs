using System.Globalization;

using ClosedXML.Excel;

namespace HexBG.Lenses;

/// <summary>
/// Reads one year sheet of an NSI time-series XLSX (the direct file endpoints under
/// nsi.bg/sites/default/files/files/data/timeseries/, linked from the statistical-data pages).
/// Missing is null, never zero: an empty cell or "-" reads as null.
/// </summary>
public static class NsiXlsx
{
    /// <summary>Loads the sheet named after the year (e.g. "2025"); throws when the sheet is missing.</summary>
    /// <param name="xlsxPath">The downloaded XLSX file (cache path).</param>
    /// <param name="year">The sheet to load, e.g. 2025.</param>
    /// <returns>The sheet's data rows in sheet order.</returns>
    public static IReadOnlyList<NsiSheetRow> LoadYearSheet(string xlsxPath, int year)
    {
        using var workbook = new XLWorkbook(xlsxPath);
        var sheetName = year.ToString(CultureInfo.InvariantCulture);
        if (!workbook.Worksheets.TryGetWorksheet(sheetName, out var sheet))
        {
            throw new InvalidDataException(
                $"Sheet '{sheetName}' not found in {xlsxPath}; sheets: {string.Join(", ", workbook.Worksheets.Select(w => w.Name))}");
        }

        return ReadRows(sheet);
    }

    /// <summary>Loads the first worksheet of a workbook (Census 2021 theme files are single-sheet).</summary>
    /// <param name="xlsxPath">The downloaded XLSX file (cache path).</param>
    /// <returns>The sheet's data rows in sheet order.</returns>
    public static IReadOnlyList<NsiSheetRow> LoadFirstSheet(string xlsxPath)
    {
        using var workbook = new XLWorkbook(xlsxPath);
        return ReadRows(workbook.Worksheets.First());
    }

    private static List<NsiSheetRow> ReadRows(IXLWorksheet sheet)
    {
        var rows = new List<NsiSheetRow>();
        foreach (var row in sheet.RowsUsed())
        {
            var name = row.Cell(1).GetString();
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            rows.Add(new NsiSheetRow(row.RowNumber(), name, ReadTotal(row.Cell(2)), ReadTotal(row.Cell(5))));
        }

        return rows;
    }

    private static double? ReadTotal(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.TryGetValue<double>(out var value))
        {
            return value;
        }

        // text in the total column (header labels above the country row, "-" for suppressed
        // values) reads as null — missing is null, never zero; classification decides what the
        // row is, and the reconciliation fails the build if a total row is affected
        return null;
    }
}

using ClosedXML.Excel;

using HexBG.Sources;

namespace HexBG.Lenses.Tests;

/// <summary>
/// Fixture builders for the Census 2021 lens tests: four theme workbooks in the real NSI columnar
/// layout (EKATTE code in column A, name in column B, total in column C, category columns from D on
/// under a label row, optionally a group row above it) over the LensFixtures spine (obshtina codes
/// BLG03, BLG02, VAR01, RUS01; oblast codes BLG, VAR, RUS). Municipality totals sum exactly to each
/// theme's country row; the population theme reconciles against the published Census 2021 national
/// total 6,519,789.
/// </summary>
internal static class CensusFixtures
{
    public const double CensusCountryTotal = 6519789;

    private static readonly string[] AgeBands =
    {
        "0 - 4", "5 - 9", "10 - 14", "15 - 19", "20 - 24", "25 - 29", "30 - 34", "35 - 39", "60 - 64", "65 - 69", "85+",
    };

    private static readonly string[] SexBands = { "20 - 24", "25 - 29", "30 - 34", "35 - 39" };

    public static Dictionary<string, string> CachePaths(string dir) => new()
    {
        [SourceRegistry.NsiCensus2021PopulationId] = WritePopulationTheme(Path.Combine(dir, "population.xlsx")),
        [SourceRegistry.NsiCensus2021EconomicId] = WriteEconomicTheme(Path.Combine(dir, "economic.xlsx")),
        [SourceRegistry.NsiCensus2021HouseholdsId] = WriteHouseholdsTheme(Path.Combine(dir, "households.xlsx")),
        [SourceRegistry.NsiCensus2021HousingId] = WriteHousingTheme(Path.Combine(dir, "housing.xlsx")),
    };

    public static string WritePopulationTheme(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("1");
        WritePopulationHeader(ws);

        var row = 6;
        PopulationRow(ws, row++, "BG", "Общо за страната", CensusCountryTotal, Bands(100), 100, 100);
        PopulationRow(ws, row++, "BG3", "Северна и Югоизточна България", 3182048, Bands(0), 0, 0);
        PopulationRow(ws, row++, "BLG", "Благоевград", 4000000, Bands(0), 0, 0);
        PopulationRow(ws, row++, "BLG03", "Благоевград", 56950, Bands(100, 100, 100, 200, 200, 200, 200, 200, 200, 100, 100), 110, 90);
        PopulationRow(ws, row++, "00001", "гр. Благоевград", 50000, Bands(0), 0, 0);
        PopulationRow(ws, row++, "BLG02", "Банско", 5462839, Bands(0), 0, 0);
        PopulationRow(ws, row++, "VAR", "Варна", 1000000, Bands(0), 0, 0);
        PopulationRow(ws, row++, "VAR01", "Бяла", 500000, Bands(50), 0, 0);
        PopulationRow(ws, row++, "RUS", "Русе", 1000000, Bands(0), 0, 0);
        PopulationRow(ws, row++, "RUS01", "Бяла", 500000, Bands(50), 0, 0);
        wb.SaveAs(path);
        return path;
    }

    public static string WritePopulationThemeMismatched(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("1");
        ws.Cell(1, 1).Value = "НАСЕЛЕНИЕ ПО ПОЛ И ВЪЗРАСТ";
        for (var c = 3; c <= 4; c++)
        {
            ws.Cell(2, c).Value = "(брой)";
            ws.Cell(3, c).Value = 2021;
        }

        ws.Cell(4, 3).Value = "Общо";
        ws.Cell(4, 4).Value = "0 - 4";
        DataRow(ws, 5, "BG", "Общо за страната", CensusCountryTotal, new double?[] { 100 });
        DataRow(ws, 6, "BLG03", "Благоевград", 1, new double?[] { 1 });
        wb.SaveAs(path);
        return path;
    }

    public static string WriteEconomicTheme(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("1");
        ws.Cell(1, 1).Value = "ОБРАЗОВАТЕЛНА СТРУКТУРА НА НАСЕЛЕНИЕТО НА 7 И ПОВЕЧЕ ГОДИНИ";
        var labels = new[] { "Общо", "Висше образование", "Средно образование", "Основно", "Начално и по-ниско образование" };
        for (var c = 3; c <= 2 + labels.Length; c++)
        {
            ws.Cell(2, c).Value = "(брой)";
            ws.Cell(3, c).Value = "2021"; // the real file stores the year as text
            ws.Cell(4, c).Value = labels[c - 3];
        }

        var row = 5;
        DataRow(ws, row++, "BG", "Общо за страната", 6000000, new double?[] { 1200000, 2800000, 800000, 200000 });
        DataRow(ws, row++, "BLG", "Благоевград", 3000000, new double?[] { 600000, 1400000, 600000, 0 });
        DataRow(ws, row++, "BLG03", "Благоевград", 3000000, new double?[] { 600000, 1400000, 600000, 0 });
        DataRow(ws, row++, "BLG02", "Банско", 1000000, new double?[] { 200000, 400000, 300000, 100000 });
        DataRow(ws, row++, "VAR", "Варна", 1000000, new double?[] { 0, 0, 0, 0 });
        DataRow(ws, row++, "VAR01", "Бяла", 1000000, new double?[] { 0, 0, 0, 0 });
        DataRow(ws, row++, "RUS", "Русе", 1000000, new double?[] { 0, 0, 0, 0 });
        DataRow(ws, row++, "RUS01", "Бяла", 1000000, new double?[] { 0, 0, 0, 0 });
        wb.SaveAs(path);
        return path;
    }

    public static string WriteHouseholdsTheme(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("1");
        ws.Cell(1, 1).Value = "ДОМАКИНСТВА ПО БРОЙ НА ЧЛЕНОВЕТЕ КЪМ 07.09.2021 ГОДИНА";
        var labels = new[] { "Общо за страната", "Едночленно", "Двучленно", "Тричленно", "Четиричленно", "Петчленно", "Шестчленно и повече" };
        for (var c = 3; c <= 2 + labels.Length; c++)
        {
            ws.Cell(2, c).Value = 2021;
            ws.Cell(3, c).Value = labels[c - 3];
        }

        var row = 4;
        DataRow(ws, row++, "BG", "Общо за страната", 2000000, new double?[] { 700000, 500000, 400000, 250000, 100000, 50000 });
        DataRow(ws, row++, "BLG", "Благоевград", 1000000, new double?[] { 0, 0, 0, 0, 0, 0 });
        DataRow(ws, row++, "BLG03", "Благоевград", 1000000, new double?[] { 200000, 100000, 100000, 100000, 50000, 50000 });
        DataRow(ws, row++, "BLG02", "Банско", 333334, new double?[] { 0, 0, 0, 0, 0, 0 });
        DataRow(ws, row++, "VAR", "Варна", 333333, new double?[] { 0, 0, 0, 0, 0, 0 });
        DataRow(ws, row++, "VAR01", "Бяла", 333333, new double?[] { 0, 0, 0, 0, 0, 0 });
        DataRow(ws, row++, "RUS", "Русе", 333333, new double?[] { 0, 0, 0, 0, 0, 0 });
        DataRow(ws, row++, "RUS01", "Бяла", 333333, new double?[] { 0, 0, 0, 0, 0, 0 });
        wb.SaveAs(path);
        return path;
    }

    public static string WriteHousingTheme(string path)
    {
        using var wb = new XLWorkbook();
        var byType = wb.AddWorksheet("1");
        byType.Cell(1, 1).Value = "ЖИЛИЩНИ СГРАДИ ПО ВИД";
        byType.Cell(2, 3).Value = "(брой)";
        byType.Cell(3, 3).Value = 2021;
        byType.Cell(4, 3).Value = "Общо";
        DataRow(byType, 5, "BG", "Общо за страната", 2123121, Array.Empty<double?>());

        var ws = wb.AddWorksheet("2");
        ws.Cell(1, 1).Value = "ЖИЛИЩНИ СГРАДИ, В Т.Ч. ОБИТАВАНИ, ПО СТАТУС";
        var labels = new[] { "Общо", "Обитавани", "Необитавани" };
        for (var c = 3; c <= 2 + labels.Length; c++)
        {
            ws.Cell(2, c).Value = "(брой)";
            ws.Cell(3, c).Value = 2021;
            ws.Cell(4, c).Value = labels[c - 3];
        }

        var row = 5;
        DataRow(ws, row++, "BG", "Общо за страната", 3000000, new double?[] { 2400000, 600000 });
        DataRow(ws, row++, "BLG", "Благоевград", 1500000, new double?[] { 1200000, 300000 });
        DataRow(ws, row++, "BLG03", "Благоевград", 1500000, new double?[] { 1200000, 300000 });
        DataRow(ws, row++, "BLG02", "Банско", 500000, new double?[] { 400000, 100000 });
        DataRow(ws, row++, "VAR", "Варна", 500000, new double?[] { 0, 0 });
        DataRow(ws, row++, "VAR01", "Бяла", 500000, new double?[] { 0, 0 });
        DataRow(ws, row++, "RUS", "Русе", 500000, new double?[] { 0, 0 });
        DataRow(ws, row++, "RUS01", "Бяла", 500000, new double?[] { 0, 0 });
        wb.SaveAs(path);
        return path;
    }

    private static void WritePopulationHeader(IXLWorksheet ws)
    {
        ws.Cell(1, 1).Value = "НАСЕЛЕНИЕ ПО ПОЛ И ВЪЗРАСТ";
        var columns = 3 + AgeBands.Length + 1 + SexBands.Length + 1 + SexBands.Length;
        for (var c = 3; c <= columns; c++)
        {
            ws.Cell(2, c).Value = "(брой)";
            ws.Cell(3, c).Value = 2021;
        }

        for (var c = 3; c <= 3 + AgeBands.Length; c++)
        {
            ws.Cell(4, c).Value = "Общо";
        }

        for (var c = 4 + AgeBands.Length; c <= 4 + AgeBands.Length + SexBands.Length; c++)
        {
            ws.Cell(4, c).Value = "Мъже";
        }

        for (var c = 5 + AgeBands.Length + SexBands.Length; c <= columns; c++)
        {
            ws.Cell(4, c).Value = "Жени";
        }

        ws.Cell(5, 3).Value = "Общо";
        for (var i = 0; i < AgeBands.Length; i++)
        {
            ws.Cell(5, 4 + i).Value = AgeBands[i];
        }

        ws.Cell(5, 4 + AgeBands.Length).Value = "Общо";
        for (var i = 0; i < SexBands.Length; i++)
        {
            ws.Cell(5, 5 + AgeBands.Length + i).Value = SexBands[i];
        }

        ws.Cell(5, 5 + AgeBands.Length + SexBands.Length).Value = "Общо";
        for (var i = 0; i < SexBands.Length; i++)
        {
            ws.Cell(5, 6 + AgeBands.Length + SexBands.Length + i).Value = SexBands[i];
        }
    }

    private static Dictionary<string, double> Bands(params double[] values)
    {
        var bands = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < values.Length && i < AgeBands.Length; i++)
        {
            bands[AgeBands[i]] = values[i];
        }

        return bands;
    }

    private static void PopulationRow(
        IXLWorksheet ws,
        int row,
        string code,
        string name,
        double total,
        Dictionary<string, double> bands,
        double maleSexBand,
        double femaleSexBand)
    {
        DataRow(ws, row, code, name, total, PopulationCells(bands, maleSexBand, femaleSexBand));
    }

    private static List<double?> PopulationCells(
        Dictionary<string, double> bands,
        double maleSexBand,
        double femaleSexBand)
    {
        var cells = new List<double?>(AgeBands.Length + 1 + SexBands.Length + 1 + SexBands.Length);
        foreach (var band in AgeBands)
        {
            cells.Add(bands.TryGetValue(band, out var value) ? value : (double?)null);
        }

        cells.Add(maleSexBand > 0 ? maleSexBand * SexBands.Length : (double?)null);
        for (var i = 0; i < SexBands.Length; i++)
        {
            cells.Add(maleSexBand > 0 ? maleSexBand : (double?)null);
        }

        cells.Add(femaleSexBand > 0 ? femaleSexBand * SexBands.Length : (double?)null);
        for (var i = 0; i < SexBands.Length; i++)
        {
            cells.Add(femaleSexBand > 0 ? femaleSexBand : (double?)null);
        }

        return cells;
    }

    private static void DataRow(IXLWorksheet ws, int row, string code, string name, double total, IReadOnlyList<double?> categoryValues)
    {
        ws.Cell(row, 1).Value = code;
        ws.Cell(row, 2).Value = name;
        ws.Cell(row, 3).Value = total;
        for (var i = 0; i < categoryValues.Count; i++)
        {
            if (categoryValues[i] is { } value)
            {
                ws.Cell(row, 4 + i).Value = value;
            }
        }
    }
}

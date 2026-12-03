using ClosedXML.Excel;

using HexBG.Sources;

namespace HexBG.Lenses.Tests;

/// <summary>
/// Fixture builders for the Census 2021 lens tests: five theme workbooks (single sheet, unit rows in
/// column A with category rows indented) over the LensFixtures spine, with municipality totals that
/// sum exactly to each theme's country row (the population theme reconciles against the published
/// Census 2021 national total 6,927,288).
/// </summary>
internal static class CensusFixtures
{
    public const double CensusCountryTotal = 6519789;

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
        var ws = wb.AddWorksheet("census2021");
        var row = 2;
        Row(ws, row++, "ОБЩО ЗА СТРАНАТА", CensusCountryTotal);
        Row(ws, row++, "Благоевград", 4000000.0);
        row = Unit(ws, row, "Благоевград", 56950, new (string, double)[]
        {
            ("0-4", 100), ("5-9", 100), ("10-14", 100),
            ("15-19", 200), ("20-24", 200), ("25-29", 200), ("30-34", 200), ("35-39", 200), ("60-64", 200),
            ("65-69", 100), ("85+", 100),
            ("Чужди граждани", 50),
            ("Мъже 20-24", 110), ("Мъже 25-29", 110), ("Мъже 30-34", 110), ("Мъже 35-39", 110),
            ("Жени 20-24", 90), ("Жени 25-29", 90), ("Жени 30-34", 90), ("Жени 35-39", 90),
        });
        row = Unit(ws, row, "Банско", 5462839, new (string, double)[] { ("0-4", 100) });
        Row(ws, row++, "Варна", 1000000.0);
        row = Unit(ws, row, "Бяла", 500000, new (string, double)[] { ("0-4", 50) });
        Row(ws, row++, "Русе", 1000000.0);
        Unit(ws, row, "Бяла", 500000, new (string, double)[] { ("0-4", 50) });
        wb.SaveAs(path);
        return path;
    }

    public static string WritePopulationThemeMismatched(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("census2021");
        Row(ws, 2, "ОБЩО ЗА СТРАНАТА", CensusCountryTotal);
        Row(ws, 3, "Благоевград", 4000000.0);
        Unit(ws, 4, "Благоевград", 1, Array.Empty<(string, double)>());
        wb.SaveAs(path);
        return path;
    }

    public static string WriteEconomicTheme(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("census2021");
        var row = 2;
        Row(ws, row++, "ОБЩО ЗА СТРАНАТА", 6000000.0);
        Row(ws, row++, "Благоевград", 3000000.0);
        row = Unit(ws, row, "Благоевград", 3000000, new (string, double)[]
        {
            ("Висше образование", 600000), ("Учащи", 300000), ("Заети", 1500000), ("Безработни", 500000),
        });
        row = Unit(ws, row, "Банско", 1000000, Array.Empty<(string, double)>());
        Row(ws, row++, "Варна", 1000000.0);
        row = Unit(ws, row, "Бяла", 1000000, Array.Empty<(string, double)>());
        Row(ws, row++, "Русе", 1000000.0);
        Unit(ws, row, "Бяла", 1000000, Array.Empty<(string, double)>());
        wb.SaveAs(path);
        return path;
    }

    public static string WriteHouseholdsTheme(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("census2021");
        var row = 2;
        Row(ws, row++, "ОБЩО ЗА СТРАНАТА", 2000000.0);
        Row(ws, row++, "Благоевград", 1000000.0);
        row = Unit(ws, row, "Благоевград", 1000000, new (string, double)[]
        {
            ("Лица в домакинствата", 2500000), ("1 лице", 200000), ("5 и повече лица", 100000),
        });
        row = Unit(ws, row, "Банско", 333334, Array.Empty<(string, double)>());
        Row(ws, row++, "Варна", 333333.0);
        row = Unit(ws, row, "Бяла", 333333, Array.Empty<(string, double)>());
        Row(ws, row++, "Русе", 333333.0);
        Unit(ws, row, "Бяла", 333333, Array.Empty<(string, double)>());
        wb.SaveAs(path);
        return path;
    }

    public static string WriteHousingTheme(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("census2021");
        var row = 2;
        Row(ws, row++, "ОБЩО ЗА СТРАНАТА", 3000000.0);
        Row(ws, row++, "Благоевград", 1500000.0);
        row = Unit(ws, row, "Благоевград", 1500000, new (string, double)[] { ("Под наем", 150000), ("Второ/празно жилище", 300000) });
        row = Unit(ws, row, "Банско", 500000, Array.Empty<(string, double)>());
        Row(ws, row++, "Варна", 500000.0);
        row = Unit(ws, row, "Бяла", 500000, Array.Empty<(string, double)>());
        Row(ws, row++, "Русе", 500000.0);
        Unit(ws, row, "Бяла", 500000, Array.Empty<(string, double)>());
        wb.SaveAs(path);
        return path;
    }

    private static int Unit(IXLWorksheet ws, int row, string name, double total, IReadOnlyList<(string Label, double Value)> categories)
    {
        Row(ws, row, name, total);
        var next = row + 1;
        foreach (var (label, value) in categories)
        {
            Row(ws, next++, "  " + label, value);
        }

        return next;
    }

    private static void Row(IXLWorksheet ws, int row, string name, double value)
    {
        ws.Cell(row, 1).Value = name;
        ws.Cell(row, 2).Value = value;
    }
}

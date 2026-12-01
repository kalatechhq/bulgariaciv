using ClosedXML.Excel;

using HexBG.Geo;

using NetTopologySuite.Geometries;

namespace HexBG.Lenses.Tests;

/// <summary>
/// Fixture builders for the population lens tests: a small ЕКАТТЕ spine (two oblasts that both
/// contain an obshtina named Бяла, one oblast whose name equals one of its obshtinas), the matching
/// NSI XLSX time-series files and an ADM2 layer with one polygon per obshtina.
/// </summary>
internal static class LensFixtures
{
    public const string BlagoevgradOblast = "BLG";

    public const string VarnaOblast = "VAR";

    public const string RuseOblast = "RUS";

    public static SpineLoadResult Spine() => new(
        new List<Settlement>
        {
            S("00001", "Благоевград", BlagoevgradOblast, "обл. Благоевград", "BLG03", "Благоевград", 23.10, 42.00, "h0-0"),
            S("00002", "Банско", BlagoevgradOblast, "обл. Благоевград", "BLG02", "Банско", 23.49, 41.84, "h0-0"),
            S("00003", "Бяла", VarnaOblast, "обл. Варна", "VAR01", "Бяла", 27.89, 43.07, "h1-0"),
            S("00004", "Бяла", RuseOblast, "обл. Русе", "RUS01", "Бяла", 26.15, 43.62, null),
        },
        new List<string>());

    public static Settlement S(
        string ekatte,
        string name,
        string oblast,
        string oblastName,
        string obshtina,
        string obshtinaName,
        double? lon,
        double? lat,
        string? hexId) =>
        new(
            Ekatte: ekatte,
            Name: name,
            NameEn: name,
            Kind: 1,
            Category: 1,
            Oblast: oblast,
            OblastName: oblastName,
            Obshtina: obshtina,
            ObshtinaName: obshtinaName,
            Kmetstvo: null,
            Lon: lon,
            Lat: lat,
            HexId: hexId);

    public static AdminLayer Adm2()
    {
        var gf = new GeometryFactory();
        return new AdminLayer(
            "ADM2",
            new List<AdminFeature>
            {
                new("F-BLG03", "Blagoevgrad", null, Square(gf, 23.0, 41.9, 23.3, 42.1)),
                new("F-BLG02", "Bansko", null, Square(gf, 23.4, 41.75, 23.6, 41.95)),
                new("F-VAR01", "Byala (Varna)", null, Square(gf, 27.7, 42.95, 28.1, 43.2)),
                new("F-RUS01", "Byala (Ruse)", null, Square(gf, 25.9, 43.5, 26.4, 43.8)),
            });
    }

    public static Polygon Square(GeometryFactory gf, double minLon, double minLat, double maxLon, double maxLat) =>
        gf.CreatePolygon(gf.CreateLinearRing(new[]
        {
            new Coordinate(minLon, minLat),
            new Coordinate(maxLon, minLat),
            new Coordinate(maxLon, maxLat),
            new Coordinate(minLon, maxLat),
            new Coordinate(minLon, minLat),
        }));

    /// <summary>Population time series (Pop_6.1.1 shape): country 100 in 2025 and 90 in 2015; municipality sum matches.</summary>
    /// <param name="path">The file to write.</param>
    /// <returns>The path.</returns>
    public static string WritePopulationWorkbook(string path)
    {
        using var wb = new XLWorkbook();
        var y2025 = wb.AddWorksheet("2025");
        Row(y2025, 6, "Общо за страната", 100);
        Row(y2025, 7, "Благоевград", 60);
        Row(y2025, 8, "Банско", 20);
        Row(y2025, 9, "Благоевград", 40);
        Row(y2025, 10, "Варна", 30);
        Row(y2025, 11, "Бяла", 30);
        Row(y2025, 12, "Русе", 10);
        Row(y2025, 13, "Бяла", 10);

        var y2015 = wb.AddWorksheet("2015");
        Row(y2015, 6, "Общо за страната", 90);
        Row(y2015, 7, "Благоевград", 55);
        Row(y2015, 8, "Банско", 25);
        Row(y2015, 9, "Благоевград", 30);
        Row(y2015, 10, "Варна", 25);
        Row(y2015, 11, "Бяла", 25);
        Row(y2015, 12, "Русе", 10);
        Row(y2015, 13, "Бяла", 10);

        wb.SaveAs(path);
        return path;
    }

    /// <summary>Working-age time series (Pop_6.1.10 shape): unit rows each followed by the three age-band rows.</summary>
    /// <param name="path">The file to write.</param>
    /// <returns>The path.</returns>
    public static string WriteWorkingAgeWorkbook(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("2025");
        Row(ws, 9, "ОБЩО", 100);
        Row(ws, 10, "  Под трудоспособна възраст", 30);
        Row(ws, 11, "  В трудоспособна възраст", 50);
        Row(ws, 12, "  Над трудоспособна възраст", 20);
        Row(ws, 13, "БЛАГОЕВГРАД", 60);
        Row(ws, 14, "  Под трудоспособна възраст", 18);
        Row(ws, 15, "  В трудоспособна възраст", 30);
        Row(ws, 16, "  Над трудоспособна възраст", 12);
        Row(ws, 17, "Банско", 20);
        Row(ws, 18, "  Под трудоспособна възраст", 6);
        Row(ws, 19, "  В трудоспособна възраст", 10);
        Row(ws, 20, "  Над трудоспособна възраст", 4);
        Row(ws, 21, "Благоевград", 40);
        Row(ws, 22, "  Под трудоспособна възраст", 12);
        Row(ws, 23, "  В трудоспособна възраст", 20);
        Row(ws, 24, "  Над трудоспособна възраст", 8);
        Row(ws, 25, "ВАРНА", 30);
        Row(ws, 26, "  Под трудоспособна възраст", 9);
        Row(ws, 27, "  В трудоспособна възраст", 15);
        Row(ws, 28, "  Над трудоспособна възраст", 6);
        Row(ws, 29, "Бяла", 30);
        Row(ws, 30, "  Под трудоспособна възраст", 9);
        Row(ws, 31, "  В трудоспособна възраст", 15);
        Row(ws, 32, "  Над трудоспособна възраст", 6);
        Row(ws, 33, "РУСЕ", 10);
        Row(ws, 34, "  Под трудоспособна възраст", 3);
        Row(ws, 35, "  В трудоспособна възраст", 5);
        Row(ws, 36, "  Над трудоспособна възраст", 2);
        Row(ws, 37, "Бяла", 10);
        Row(ws, 38, "  Под трудоспособна възраст", 3);
        Row(ws, 39, "  В трудоспособна възраст", 5);
        Row(ws, 40, "  Над трудоспособна възраст", 2);

        wb.SaveAs(path);
        return path;
    }

    public static string WriteWorkbookWithDashCell(string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("2025");
        Row(ws, 6, "Общо за страната", 100);
        Row(ws, 7, "Благоевград", 60);
        Row(ws, 8, "Банско", "-");
        wb.SaveAs(path);
        return path;
    }

    public static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "hexbg-lens-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void Row(IXLWorksheet ws, int row, string name, double value)
    {
        ws.Cell(row, 1).Value = name;
        ws.Cell(row, 2).Value = value;
    }

    private static void Row(IXLWorksheet ws, int row, string name, string value)
    {
        ws.Cell(row, 1).Value = name;
        ws.Cell(row, 2).Value = value;
    }
}

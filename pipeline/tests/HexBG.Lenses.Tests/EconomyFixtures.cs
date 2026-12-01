using ClosedXML.Excel;

using HexBG.Geo;

using NetTopologySuite.Geometries;

namespace HexBG.Lenses.Tests;

/// <summary>
/// Fixture builders for the issue #5 economy lens tests: a small ЕКАТТЕ spine, the AZ annual
/// review workbook (rates + counts sheets) and the NSI GDP workbook (2024 sheet), both built
/// with ClosedXML, plus ADM1/ADM2 layers with one polygon covering all fixture settlements.
/// </summary>
internal static class EconomyFixtures
{
    public const string VidOblast = "VID";
    public const string VrcOblast = "VRC";
    public const string RseOblast = "RSE";
    public const string DobOblast = "DOB";
    public const string SofOblast = "SOF";

    public static SpineLoadResult Spine() => new(
        new List<Settlement>
        {
            S("00179", VidOblast, "VID01", "Белоградчик", 22.8, 43.6, "BG311"),
            S("40525", VidOblast, "VID22", "Кула", 22.5, 43.85, "BG311"),
            S("06224", VrcOblast, "VRC01", "Враца", 23.55, 43.2, "BG313"),
            S("23800", RseOblast, "RSE04", "Бяла", 25.75, 43.45, "BG323"),
            S("40507", DobOblast, "DOB28", "Добрич", 27.83, 43.57, "BG332"),
            S("68134", SofOblast, "SOF46", "Столична", 23.32, 42.7, "BG411"),
        },
        new List<string>());

    public static Settlement S(string ekatte, string oblast, string obshtina, string obshtinaName, double lon, double lat, string nuts3) =>
        new(
            Ekatte: ekatte,
            Name: obshtinaName,
            NameEn: obshtinaName,
            Kind: 3,
            Category: 5,
            Oblast: oblast,
            OblastName: "обл. " + oblast,
            Obshtina: obshtina,
            ObshtinaName: obshtinaName,
            Kmetstvo: null,
            Lon: lon,
            Lat: lat,
            Nuts3: nuts3);

    public static AdminLayer Adm1() => Layer("ADM1", ("F-A1", "ADM1 region"));

    public static AdminLayer Adm2()
    {
        var gf = new GeometryFactory();
        var features = Spine().Settlements
            .Where(s => s.Obshtina is not null && s.Lon is not null && s.Lat is not null)
            .Select(s => new AdminFeature("F-" + s.Obshtina, s.Obshtina!, null, Square(gf, s.Lon!.Value - 0.2, s.Lat!.Value - 0.2, s.Lon!.Value + 0.2, s.Lat!.Value + 0.2)))
            .ToList();
        features.Add(new AdminFeature("F-NO-DATA", "ADM2 without data", null, Square(gf, 30.0, 41.0, 32.0, 43.0)));
        return new AdminLayer("ADM2", features);
    }

    public static string AzWorkbook(string root, double nationalCount = 1000, bool includeAmbiguousDobrich = false, bool includeSofia = false)
    {
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "az.xlsx");
        using var workbook = new XLWorkbook();

        var rates = workbook.Worksheets.Add(AzUnemploymentLens.RatesSheetName);
        var r = 1;
        Row(rates, r++, "NUTS", "Код", "ПОКАЗАТЕЛИ", "2025 г.");
        Row(rates, r++, "BG", "BG", "Средно за страната", 5.27);
        Row(rates, r++, "BG311", VidOblast, "Област Видин");
        Row(rates, r++, null, "438", "Община Белоградчик", 19.19);
        Row(rates, r++, null, "439", "Община Кула", 22.25);
        Row(rates, r++, "BG313", VrcOblast, "Област Враца");
        Row(rates, r++, null, "449", "Община Враца", 4.09);
        Row(rates, r++, "BG323", RseOblast, "Област Русе");
        Row(rates, r++, null, "450", "Община Бяла (Русе)", 5.5);
        if (includeAmbiguousDobrich)
        {
            Row(rates, r++, "BG332", DobOblast, "Област Добрич");
            Row(rates, r++, null, "451", "Община Добрич - град", 2.76);
            Row(rates, r++, null, "452", "Община Добрич - села", 4.42);
        }

        if (includeSofia)
        {
            Row(rates, r++, "BG411", SofOblast, "Област София-град");
            Row(rates, r++, null, "700", "Община София (столица)", 1.74);
        }

        var counts = workbook.Worksheets.Add(AzUnemploymentLens.CountsSheetName);
        var c = 1;
        Row(counts, c++, "NUTS", "код", "Област", "Безработни лица (брой)", "2025 г.");
        Row(counts, c++, "NUTS 3", "7", "България", 400.0, nationalCount);
        Row(counts, c++, "BG311", VidOblast, "Видин", 360.0, 600.0);
        Row(counts, c++, "BG313", VrcOblast, "Враца", 40.0, 400.0);

        workbook.SaveAs(path);
        return path;
    }

    public static string GdpWorkbook(string root, double nationalGdpMlnEur = 5391.89)
    {
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "gdp.xlsx");
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("2024");
        var r = 1;
        Row(sheet, r++, "NUTS код", "Зона", null, null, null, null, null, null, "БВП, млн.евро", "БВП на човек, евро");
        Row(sheet, r++, "BG", "БЪЛГАРИЯ", null, null, null, null, null, null, nationalGdpMlnEur, 100.0);
        Row(sheet, r++, "BG31", "Северозападен", null, null, null, null, null, null, 5391.89, 90.0);
        Row(sheet, r++, "BG311", "35", null, null, null, null, null, null, 1152.06, 16190.26);
        Row(sheet, r++, "BG313", "33", null, null, null, null, null, null, 4239.83, 28879.61);
        workbook.SaveAs(path);
        return path;
    }

    private static void Row(IXLWorksheet sheet, int row, params object?[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] is not null)
            {
                sheet.Cell(row, i + 1).Value = values[i] switch
                {
                    string text => text,
                    double number => number,
                    int integer => integer,
                    _ => throw new ArgumentException($"Unsupported fixture cell value: {values[i]}"),
                };
            }
        }
    }

    private static AdminLayer Layer(string level, params (string ShapeId, string Name)[] features)
    {
        var gf = new GeometryFactory();
        var list = features.Select(f =>
        {
            var isCovering = f.ShapeId != "F-NO-DATA";
            var polygon = Square(gf, isCovering ? 22.0 : 30.0, 41.0, isCovering ? 28.0 : 32.0, 44.0);
            return new AdminFeature(f.ShapeId, f.Name, null, polygon);
        }).ToList();
        return new AdminLayer(level, list);
    }

    private static Polygon Square(GeometryFactory gf, double minLon, double minLat, double maxLon, double maxLat) =>
        gf.CreatePolygon(gf.CreateLinearRing(new[]
        {
            new Coordinate(minLon, minLat),
            new Coordinate(maxLon, minLat),
            new Coordinate(maxLon, maxLat),
            new Coordinate(minLon, maxLat),
            new Coordinate(minLon, minLat),
        }));
}

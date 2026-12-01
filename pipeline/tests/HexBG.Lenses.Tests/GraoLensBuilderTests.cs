using System.Text;
using System.Text.Json;

using HexBG.Sources;

using Xunit;

namespace HexBG.Lenses.Tests;

public class GraoLensBuilderTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-lens-builder-tests-" + Guid.NewGuid().ToString("N"));

    public GraoLensBuilderTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    private static string SpineFixture => """
        [
          {"ekatte":"11111","t_v_m":"гр.","name":"Банско","oblast":"BLG","obshtina":"BLG52","oblast_name":"обл. Благоевград","obshtina_name":"Банско"},
          {"ekatte":"22222","t_v_m":"с.","name":"Гостун","oblast":"BLG","obshtina":"BLG52","oblast_name":"обл. Благоевград","obshtina_name":"Банско"},
          {"ekatte":"33333","t_v_m":"гр.","name":"София","oblast":"SOF","obshtina":"SOF01","oblast_name":"обл. София (столица)","obshtina_name":"Столична"},
          {"ekatte":"44444","t_v_m":"с.","name":"Вълчовци","oblast":"VT","obshtina":"VT07","oblast_name":"обл. Велико Търново","obshtina_name":"Елена"},
          {"ekatte":"55555","t_v_m":"с.","name":"Вълчовци","oblast":"VT","obshtina":"VT07","oblast_name":"обл. Велико Търново","obshtina_name":"Елена"},
          {"ekatte":"66666","t_v_m":"с.","name":"Добрич","oblast":"DOB","obshtina":"DOB01","oblast_name":"обл. Добрич","obshtina_name":"Добрич"},
          {"ekatte":"77777","t_v_m":"с.","name":"Крушари","oblast":"DOB","obshtina":"DOB20","oblast_name":"обл. Добрич","obshtina_name":"Добрич-селска"},
          {"ekatte":"88888","t_v_m":"с.","name":"БезГрао","oblast":"BLG","obshtina":"BLG52","oblast_name":"обл. Благоевград","obshtina_name":"Банско"},
          {"ekatte":"99999","t_v_m":"с.","name":"Своге","oblast":"SOF","obshtina":"SOF02","oblast_name":"обл. София","obshtina_name":"Своге"}
        ]
        """;

    private static string LocationsFixture => """
        ekatte,geo
        11111,23.5,42.0
        """;

    private static string Header(string oblast, string? obshtina)
    {
        var header = $"област {oblast}" + (obshtina is null ? string.Empty : $" община {obshtina}");
        return $"дата 15.09.2026\nТаблица на адресно регистрираните лица\n{header}\n\n------\n";
    }

    private static string SettlementFixture => Header("БЛАГОЕВГРАД", "БАНСКО")
        + """
        |                         | Постоянен |  Настоящ  |Постоянен и|
        |     Населено място      |   адрес   |   адрес   |наст.адрес |
        |                         |    общо   |    общо   |в същото НМ|
        ---------------------------------------------------------------
        |ГР.БАНСКО                |        100|         90|         80|
        |С.ГОСТУН                 |          0|          0|          0|
        |С.НЕПОКРЪСТЕН            |          5|          4|          3|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |        105|         94|         83|
        """
        + Header("СОФИЯ", "СТОЛИЧНА")
        + """
        ---------------------------------------------------------------
        |ГР.СОФИЯ                 |       1000|        900|        800|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |       1000|        900|        800|
        """
        + Header("ВЕЛИКО ТЪРНОВО", "ЕЛЕНА")
        + """
        ---------------------------------------------------------------
        |С.ВЪЛЧОВЦИ               |         50|         40|         30|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |         50|         40|         30|
        """
        + Header("ДОБРИЧ", "ДОБРИЧ-ГРАД")
        + """
        ---------------------------------------------------------------
        |С.ДОБРИЧ                 |        200|        180|        170|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |        200|        180|        170|
        """
        + Header("ДОБРИЧ", "ДОБРИЧКА")
        + """
        ---------------------------------------------------------------
        |С.КРУШАРИ                |         60|         55|         50|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |         60|         55|         50|
        """
        + Header("СОФИЙСКА", "СВОГЕ")
        + """
        ---------------------------------------------------------------
        |С.СВОГЕ                  |         70|         65|         60|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |         70|         65|         60|
        """;

    private static string Municipality0915Fixture => MunicipalityFixture("15.09.2026", 106, 94);

    private static string Municipality1115Fixture => MunicipalityFixture("15.11.2026", 107, 95);

    private static string MunicipalityFixture(string date, int banskoPermanent, int banskoPresent)
    {
        string Block(string oblast, (string Obshtina, int Count, int Perm, int Present)[] rows)
        {
            var lines = new List<string>
            {
                $"дата {date}",
                "Таблица на адресно регистрираните лица",
                $"област {oblast}",
                string.Empty,
                "------",
                "|      Община       | Брой |   Общо    |",
                "------",
            };
            var permSum = 0;
            var presentSum = 0;
            var countSum = 0;
            foreach (var (obshtina, count, perm, present) in rows)
            {
                countSum += count;
                permSum += perm;
                presentSum += present;
                lines.Add($"|{obshtina,-20}|{count,4} |{perm,10}|{perm - 1,10}|{1,10}|{0,10}|{present,10}|{present - 1,10}|{1,10}|{0,10}|");
            }

            lines.Add("------|");
            lines.Add($"|ВсBulgaria за областта |{countSum,4} |{permSum,10}|           |           |           |{presentSum,10}|           |           |           |");
            return string.Join('\n', lines) + '\n';
        }

        return Block("БЛАГОЕВГРАД", ("БАНСКО", 2, banskoPermanent, banskoPresent))
            + Block("СОФИЯ", ("СТОЛИЧНА", 1, 1000, 900))
            + Block("ВЕЛИКО ТЪРНОВО", ("ЕЛЕНА", 1, 50, 40))
            + Block("ДОБРИЧ", ("ДОБРИЧ-ГРАД", 1, 200, 180), ("ДОБРИЧКА", 1, 60, 55))
            + Block("СОФИЙСКА", ("СВОГЕ", 1, 70, 65));
    }

    [Fact]
    public void Build_ExactTotals_ReconcilesAndJoinsEveryRow()
    {
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, Municipality0915Fixture, Municipality1115Fixture);

        var summary = GraoLensBuilder.Build(cachePaths, outDir);

        var lens = Assert.Single(summary.Lenses, l => l.Id == "grao-settlement-permanent-2026");
        Assert.Equal(8, lens.Rows);
        Assert.Equal(6, lens.Matched);
        Assert.Equal(1, lens.Ambiguous);
        Assert.Equal(1, lens.Unmatched);
        Assert.Equal(4, lens.NullCount);
        Assert.Equal(1485, lens.SumPermanent);
        Assert.Equal(1485, lens.PrintedPermanentTotal);
        Assert.Equal(1334, lens.SumPresent);
        Assert.Equal(1334, lens.PrintedPresentTotal);
        Assert.Equal(new DateOnly(2026, 9, 15), lens.SnapshotDate);

        var delta = Assert.Single(summary.CrossFileDeltas);
        Assert.Equal("БЛАГОЕВГРАД", delta.Oblast);
        Assert.Equal(105, delta.SettlementsPermanent);
        Assert.Equal(106, delta.MunicipalitiesPermanent);
        Assert.Equal(94, delta.SettlementsPresent);
        Assert.Equal(94, delta.MunicipalitiesPresent);
    }

    [Fact]
    public void Build_ObshtinaMismatch_ThrowsInvalidDataException()
    {
        var bad = SettlementFixture.Replace("|ВсBulgaria за общината       |        105|         94|         83|", "|ВсBulgaria за общината       |        999|         94|         83|", StringComparison.Ordinal);
        var (cachePaths, outDir) = this.WriteEnvironment(bad, Municipality0915Fixture, Municipality1115Fixture);

        var ex = Assert.Throws<InvalidDataException>(() => GraoLensBuilder.Build(cachePaths, outDir));
        Assert.Contains("БАНСКО", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_OblastMismatch_ThrowsInvalidDataException()
    {
        var bad = Municipality0915Fixture.Replace("|ВсBulgaria за областта |   1 |      1000|", "|ВсBulgaria за областта |   1 |      9999|", StringComparison.Ordinal);
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, bad, Municipality1115Fixture);

        var ex = Assert.Throws<InvalidDataException>(() => GraoLensBuilder.Build(cachePaths, outDir));
        Assert.Contains("СОФИЯ", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_UniqueName_MapsToEkatteAndZeroBecomesNull()
    {
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, Municipality0915Fixture, Municipality1115Fixture);

        GraoLensBuilder.Build(cachePaths, outDir);

        var values = this.ReadLensValues(outDir, "grao-settlement-permanent-2026.json");
        Assert.Equal(100, values["11111"]);
        Assert.Null(values["22222"]); // register zero -> null, never zero
    }

    [Fact]
    public void Build_AmbiguousName_IsNullAndCounted()
    {
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, Municipality0915Fixture, Municipality1115Fixture);

        var summary = GraoLensBuilder.Build(cachePaths, outDir);

        var values = this.ReadLensValues(outDir, "grao-settlement-permanent-2026.json");
        Assert.Null(values["44444"]);
        Assert.Null(values["55555"]);
        var lens = Assert.Single(summary.Lenses);
        Assert.Equal(1, lens.Ambiguous);
    }

    [Fact]
    public void Build_UnmatchedName_IsNullAndCounted()
    {
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, Municipality0915Fixture, Municipality1115Fixture);

        var summary = GraoLensBuilder.Build(cachePaths, outDir);

        var values = this.ReadLensValues(outDir, "grao-settlement-permanent-2026.json");
        Assert.Null(values["88888"]); // spine settlement without a GRAO row
        var lens = Assert.Single(summary.Lenses, l => l.Id == "grao-settlement-present-2026");
        Assert.Equal(1, lens.Unmatched);
        var doc = this.ReadLens(outDir, "grao-settlement-present-2026.json");
        var unmatched = doc.RootElement.GetProperty("unmatchedRows");
        var row = Assert.Single(unmatched.EnumerateArray());
        Assert.Equal("НЕПОКРЪСТЕН", row.GetProperty("settlement").GetString());
    }

    [Fact]
    public void Build_Aliases_ResolveSofiaAndDobrich()
    {
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, Municipality0915Fixture, Municipality1115Fixture);

        GraoLensBuilder.Build(cachePaths, outDir);

        var values = this.ReadLensValues(outDir, "grao-settlement-permanent-2026.json");
        Assert.Equal(1000, values["33333"]); // ГРАО СОФИЯ -> обл. София (столица)
        Assert.Equal(70, values["99999"]); // ГРАО СОФИЙСКА -> обл. София
        Assert.Equal(200, values["66666"]); // ДОБРИЧ-ГРАД -> Добрич
        Assert.Equal(60, values["77777"]); // ДОБРИЧКА -> Добрич-селска
    }

    [Fact]
    public void Build_LensFile_MatchesWebContract()
    {
        var (cachePaths, outDir) = this.WriteEnvironment(SettlementFixture, Municipality0915Fixture, Municipality1115Fixture);

        GraoLensBuilder.Build(cachePaths, outDir);

        var lensesDir = Path.Combine(outDir, "lenses");
        var files = Directory.GetFiles(lensesDir, "*.json").Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "grao-settlement-permanent-2026.json", "grao-settlement-present-2026.json" }, files);
        Assert.True(File.Exists(Path.Combine(outDir, "reconciliation.json")), "reconciliation.json belongs at the out root, not in lenses/");

        var doc = this.ReadLens(outDir, "grao-settlement-permanent-2026.json");
        var root = doc.RootElement;
        Assert.Equal("grao-settlement-permanent-2026", root.GetProperty("id").GetString());
        Assert.Equal("settlement", root.GetProperty("level").GetString());
        Assert.Equal(2026, root.GetProperty("year").GetInt32());
        Assert.Equal("viridis", root.GetProperty("palette").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("titles").GetProperty("bg").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("titles").GetProperty("en").GetString()));
        Assert.Equal("души", root.GetProperty("unit").GetProperty("bg").GetString());
        Assert.Equal("people", root.GetProperty("unit").GetProperty("en").GetString());
        Assert.Equal(SourceRegistry.GraoSettlements20260915Id, Assert.Single(root.GetProperty("sourceIds").EnumerateArray()).GetString());
        Assert.Equal("grao-settlement-permanent-2026.json", root.GetProperty("file").GetString());
        Assert.Equal("2026-09-15", root.GetProperty("snapshotDate").GetString());
        Assert.Equal(4, root.GetProperty("nullCount").GetInt32());

        var values = root.GetProperty("values");
        Assert.Equal(9, values.EnumerateObject().Count()); // every spine settlement is a key
        foreach (var prop in values.EnumerateObject())
        {
            Assert.True(prop.Value.ValueKind is JsonValueKind.Number or JsonValueKind.Null, $"values[{prop.Name}] must be number or null");
        }

        Assert.True(root.TryGetProperty("unmatchedRows", out _));
        Assert.True(root.TryGetProperty("ambiguousRows", out _));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(this.root, recursive: true);
        }
        catch (IOException)
        {
        }

        GC.SuppressFinalize(this);
    }

    private Dictionary<string, int?> ReadLensValues(string outDir, string file)
    {
        using var doc = this.ReadLens(outDir, file);
        return doc.RootElement.GetProperty("values").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.ValueKind == JsonValueKind.Null ? (int?)null : p.Value.GetInt32());
    }

    private JsonDocument ReadLens(string outDir, string file) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(outDir, "lenses", file)));

    private (Dictionary<string, string> CachePaths, string OutDir) WriteEnvironment(string nm, string ob0915, string ob1115)
    {
        Directory.CreateDirectory(this.root);
        var outDir = Path.Combine(this.root, "out");
        var spine = this.WriteText("spine.json", SpineFixture, Encoding.UTF8);
        var locations = this.WriteText("loc.csv", LocationsFixture, Encoding.UTF8);
        var nmPath = this.WriteText("nm.txt", nm, Encoding.GetEncoding(1251));
        var ob0915Path = this.WriteText("ob0915.txt", ob0915, Encoding.GetEncoding(1251));
        var ob1115Path = this.WriteText("ob1115.txt", ob1115, Encoding.GetEncoding(1251));

        var cachePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [SourceRegistry.EkatteSpineId] = spine,
            [SourceRegistry.EkatteLocationsId] = locations,
            [SourceRegistry.GraoSettlements20260915Id] = nmPath,
            [SourceRegistry.GraoMunicipalities20260915Id] = ob0915Path,
            [SourceRegistry.GraoMunicipalities20261115Id] = ob1115Path,
        };
        return (cachePaths, outDir);
    }

    private string WriteText(string name, string content, Encoding encoding)
    {
        var path = Path.Combine(this.root, name);
        File.WriteAllBytes(path, encoding.GetBytes(content.Replace("\n", "\r\n", StringComparison.Ordinal)));
        return path;
    }
}

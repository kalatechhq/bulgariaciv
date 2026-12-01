using System.Text;

using Xunit;

namespace HexBG.Lenses.Tests;

public class GraoTableParserTests : IDisposable
{
    private static readonly int[] ExpectedBanskoPermanent = { 13766, 10962, 152, 2652 };

    private static readonly int[] ExpectedBanskoPresent = { 12795, 10962, 152, 1681 };

    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-lenses-tests-" + Guid.NewGuid().ToString("N"));

    public GraoTableParserTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    private static string SettlementFixture => """
                                                           дата 15.09.2026
        Таблица на адресно регистрираните по постоянен и по настоящ адрес лица
                          област БЛАГОЕВГРАД община БАНСКО

        ---------------------------------------------------------------
        |                         | Постоянен |  Настоящ  |Постоянен и|
        |     Населено място      |   адрес   |   адрес   |наст.адрес |
        |                         |    общо   |    общо   |в същото НМ|
        ---------------------------------------------------------------
        |ГР.БАНСКО                |       9943|       9190|       7745|
        |С.ГОСТУН                 |         20|          0|         15|
        |в т.ч.р-н 01_ОДЕСОС      |      88939|      82670|           |
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |      9963|       9190|       7760|
                                                           дата 15.09.2026
        Таблица на адресно регистрираните по постоянен и по настоящ адрес лица
                          област БЛАГОЕВГРАД община ГОЦЕ ДЕЛЧЕВ

        ---------------------------------------------------------------
        |                         | Постоянен |  Настоящ  |Постоянен и|
        |     Населено място      |   адрес   |   адрес   |наст.адрес |
        |                         |    общо   |    общо   |в същото НМ|
        ---------------------------------------------------------------
        |С.ГОЦЕ ДЕЛЧЕВ            |        100|         90|         80|
        ---------------------------------------------------------------
        |ВсBulgaria за общината       |        100|         90|         80|

        """;

    private static string MunicipalityFixture => """
                                                                                    дата 15.09.2026
                                       Таблица на адресно регистрираните по постоянен и по настоящ адрес лица
                                                               област БЛАГОЕВГРАД

        ---------------------------------------------------------------------------------------------------------------------------
        |                   |     |                Постоянен адрес                |                 Настоящ адрес                 |
        |                   | Брой|-----------------------------------------------------------------------------------------------|
        |      Община       | Нас.|           |Наст. адрес|Наст. адрес|Наст. адрес|           |Пост. адрес|Пост. адрес|Пост. адрес|
        |                   |места|   Общо    |     в     |в нас.място|   извън   |   Общо    |     в     |в нас.място|   извън   |
        |                   |     |           | нас.място |от общината| общината  |           | нас.място |от общината| общината  |
        ---------------------------------------------------------------------------------------------------------------------------
        |БАНСКО             | 8   |      13766|      10962|        152|       2652|      12795|      10962|        152|       1681|
        |БЕЛИЦА             | 12  |       9782|       8522|        312|        948|       9158|       8522|        312|        324|
        --------------------------------------------------------------------------------------------------------------------------|
        |ВсBulgaria за областта | 20 |     23548|           |           |           |     21953|           |           |           |

        """;

    [Fact]
    public void ParseSettlementTable_ValidFile_ExtractsSnapshotDateBlocksRowsAndPrintedTotals()
    {
        var table = GraoTableParser.ParseSettlementTable(this.WriteTable("nm.txt", SettlementFixture));

        Assert.Equal(new DateOnly(2026, 9, 15), table.SnapshotDate);
        Assert.Equal(2, table.Blocks.Count);

        var bansko = table.Blocks[0];
        Assert.Equal("БЛАГОЕВГРАД", bansko.Oblast);
        Assert.Equal("БАНСКО", bansko.Obshtina);
        Assert.Equal(2, bansko.Rows.Count); // the в т.ч. rayon row is not a settlement row
        Assert.Equal(new GraoObshtinaTotal(9963, 9190, 7760), bansko.PrintedTotal);

        var first = bansko.Rows[0];
        Assert.Equal("ГР.БАНСКО", first.RawName);
        Assert.Equal("ГР.", first.Prefix);
        Assert.Equal("БАНСКО", first.Name);
        Assert.Equal(9943, first.Permanent);
        Assert.Equal(9190, first.Present);
        Assert.Equal(7745, first.BothSame);

        var second = bansko.Rows[1];
        Assert.Equal("С.", second.Prefix);
        Assert.Equal("ГОСТУН", second.Name);
        Assert.Equal(0, second.Present); // zeros stay raw ints in the parser

        Assert.Equal("ГОЦЕ ДЕЛЧЕВ", table.Blocks[1].Obshtina);
        Assert.Single(table.Blocks[1].Rows);
    }

    [Fact]
    public void ParseMunicipalityTable_ValidFile_ExtractsSnapshotDateBlocksRowsAndPrintedTotals()
    {
        var table = GraoTableParser.ParseMunicipalityTable(this.WriteTable("ob.txt", MunicipalityFixture));

        Assert.Equal(new DateOnly(2026, 9, 15), table.SnapshotDate);
        var block = Assert.Single(table.OblastBlocks);
        Assert.Equal("БЛАГОЕВГРАД", block.Oblast);
        Assert.Equal(2, block.Rows.Count);
        Assert.Equal(new GraoOblastTotal(20, 23548, 21953), block.PrintedTotal);

        var bansko = block.Rows[0];
        Assert.Equal("БАНСКО", bansko.Obshtina);
        Assert.Equal(8, bansko.SettlementCount);
        Assert.Equal(13766, bansko.PermanentTotal);
        Assert.Equal(12795, bansko.PresentTotal);
        Assert.Equal(ExpectedBanskoPermanent, bansko.PermanentColumns.ToArray());
        Assert.Equal(ExpectedBanskoPresent, bansko.PresentColumns.ToArray());
    }

    [Fact]
    public void ParseSettlementTable_MissingDateLine_ThrowsInvalidDataException()
    {
        var content = SettlementFixture.Replace("дата 15.09.2026", "без дата", StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(() => GraoTableParser.ParseSettlementTable(this.WriteTable("nodate.txt", content)));
    }

    [Fact]
    public void ParseSettlementTable_MalformedRow_ThrowsInvalidDataException()
    {
        var content = SettlementFixture.Replace("|С.ГОСТУН                 |         20|          0|         15|", "|С.ГОСТУН                 |        -ab|          0|         15|", StringComparison.Ordinal);

        var ex = Assert.Throws<InvalidDataException>(() => GraoTableParser.ParseSettlementTable(this.WriteTable("badrow.txt", content)));
        Assert.Contains("ГОСТУН", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseMunicipalityTable_WrongFieldCount_ThrowsInvalidDataException()
    {
        var content = MunicipalityFixture.Replace("|БЕЛИЦА             | 12  |       9782|       8522|        312|        948|       9158|       8522|        312|        324|", "|БЕЛИЦА             | 12  |       9782|", StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(() => GraoTableParser.ParseMunicipalityTable(this.WriteTable("badfields.txt", content)));
    }

    [Fact]
    public void ParseSettlementTable_InconsistentDates_ThrowsInvalidDataException()
    {
        const string date = "дата 15.09.2026";
        var first = SettlementFixture.IndexOf(date, StringComparison.Ordinal);
        var second = SettlementFixture.IndexOf(date, first + 1, StringComparison.Ordinal);
        var content = SettlementFixture[..second] + "дата 01.01.2026" + SettlementFixture[(second + date.Length)..];

        Assert.Throws<InvalidDataException>(() => GraoTableParser.ParseSettlementTable(this.WriteTable("twodates.txt", content)));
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

    private string WriteTable(string name, string content)
    {
        Directory.CreateDirectory(this.root);
        var path = Path.Combine(this.root, name);
        var bytes = Encoding.GetEncoding(1251).GetBytes(content.Replace("\n", "\r\n", StringComparison.Ordinal));
        File.WriteAllBytes(path, bytes);
        return path;
    }
}

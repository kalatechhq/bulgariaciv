using HexBG.Geo;
using Xunit;

namespace HexBG.Geo.Tests;

public class EkatteSpineTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-geo-tests-" + Guid.NewGuid().ToString("N"));

    private string TerritorialUnitsFixture
    {
        get
        {
            var json = """
                [
                  {"ekatte":"11111","t_v_m":"гр.","name":"Тестов","oblast":"BLG","obshtina":"BLG52","kmetstvo":"BLG52-01","kind":1,"category":1,"name_en":"Testov","oblast_name":"обл. Благоевград","obshtina_name":"общ. Благоевград"},
                  {"ekatte":"22222","t_v_m":"с.","name":"Тестово","oblast":"BLG","obshtina":"BLG52","kmetstvo":"BLG52-02","kind":3,"category":5,"name_en":"Testovo","oblast_name":"обл. Благоевград","obshtina_name":"общ. Благоевград"},
                  {"ekatte":"33333","t_v_m":"с.","name":"БезКoord","oblast":"VAR","obshtina":"VAR01","kmetstvo":null,"kind":3,"category":5,"oblast_name":"обл. Варна","obshtina_name":"общ. Аврен"},
                  {"Дата и час на изготвяне на справката":"01/12/2026 03:30","Данните са актуални към":"15/05/2026"}
                ]
                """;
            return this.WriteFixture("tu.json", json);
        }
    }

    private string LocationsFixture
    {
        get
        {
            var csv = """
                "village","name","ekatte","province","municipality","postal code","municipality code","geo"
                "1","Тестов","11111","Благоевград","Благоевград","2700","BLG52","23.5,42.0"
                "1","Тестово","22222","Благоевград","Благоевград","2700","BLG52","23.6,42.1"
                """;
            return this.WriteFixture("loc.csv", csv);
        }
    }

    [Fact]
    public void Load_RowsWithEkatteKey_ReturnSettlementsWithParentsAndCoordinates()
    {
        var spine = EkatteSpine.Load(this.TerritorialUnitsFixture, this.LocationsFixture);

        Assert.Equal(3, spine.Settlements.Count);
        var first = spine.Settlements.Single(s => s.Ekatte == "11111");
        Assert.Equal("Тестов", first.Name);
        Assert.Equal("Testov", first.NameEn);
        Assert.Equal("BLG", first.Oblast);
        Assert.Equal("BLG52", first.Obshtina);
        Assert.Equal("BLG52-01", first.Kmetstvo);
        Assert.Equal(23.5, first.Lon);
        Assert.Equal(42.0, first.Lat);
    }

    [Fact]
    public void Load_MetadataRowWithoutEkatte_SkipsTheRow()
    {
        var spine = EkatteSpine.Load(this.TerritorialUnitsFixture, this.LocationsFixture);

        Assert.DoesNotContain(spine.Settlements, s => s.Ekatte.Length != 5);
    }

    [Fact]
    public void Load_SettlementWithoutCoordinates_IsCountedAndExposedNotDropped()
    {
        var spine = EkatteSpine.Load(this.TerritorialUnitsFixture, this.LocationsFixture);

        var missing = Assert.Single(spine.WithoutCoordinates);
        Assert.Equal("33333", missing);
        var s = spine.Settlements.Single(x => x.Ekatte == "33333");
        Assert.Null(s.Lon);
        Assert.Null(s.Lat);
    }

    [Fact]
    public void Load_MissingFields_AreNullNeverZero()
    {
        var spine = EkatteSpine.Load(this.TerritorialUnitsFixture, this.LocationsFixture);

        var third = spine.Settlements.Single(s => s.Ekatte == "33333");
        Assert.Null(third.NameEn); // absent in the fixture row
        Assert.Null(third.Kmetstvo);
    }

    [Fact]
    public void Load_DuplicateEkatte_ThrowsInvalidDataException()
    {
        var dupJson = """
            [
              {"ekatte":"11111","name":"А","oblast":"BLG","obshtina":"BLG52"},
              {"ekatte":"11111","name":"Б","oblast":"BLG","obshtina":"BLG52"}
            ]
            """;
        var dup = this.WriteFixture("dup.json", dupJson);

        Assert.Throws<InvalidDataException>(() => EkatteSpine.Load(dup, this.LocationsFixture));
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

    private string WriteFixture(string name, string content)
    {
        Directory.CreateDirectory(this.root);
        var path = Path.Combine(this.root, name);
        File.WriteAllText(path, content);
        return path;
    }
}

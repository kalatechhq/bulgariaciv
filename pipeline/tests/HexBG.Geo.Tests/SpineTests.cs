using HexBG.Geo;
using Xunit;

namespace HexBG.Geo.Tests;

public class SpineTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "hexbg-geo-tests-" + Guid.NewGuid().ToString("N"));

    private string WriteFixture(string name, string content)
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, name);
        File.WriteAllText(path, content);
        return path;
    }

    private string TerritorialUnitsFixture => WriteFixture("tu.json", """
        [
          {"ekatte":"11111","t_v_m":"гр.","name":"Тестов","oblast":"BLG","obshtina":"BLG52","kmetstvo":"BLG52-01","kind":1,"category":1,"name_en":"Testov","oblast_name":"обл. Благоевград","obshtina_name":"общ. Благоевград"},
          {"ekatte":"22222","t_v_m":"с.","name":"Тестово","oblast":"BLG","obshtina":"BLG52","kmetstvo":"BLG52-02","kind":3,"category":5,"name_en":"Testovo","oblast_name":"обл. Благоевград","obshtina_name":"общ. Благоевград"},
          {"ekatte":"33333","t_v_m":"с.","name":"БезКoord","oblast":"VAR","obshtina":"VAR01","kmetstvo":null,"kind":3,"category":5,"oblast_name":"обл. Варна","obshtina_name":"общ. Аврен"},
          {"Дата и час на изготвяне на справката":"01/12/2026 03:30","Данните са актуални към":"15/05/2026"}
        ]
        """);

    private string LocationsFixture => WriteFixture("loc.csv", """
        "village","name","ekatte","province","municipality","postal code","municipality code","geo"
        "1","Тестов","11111","Благоевград","Благоевград","2700","BLG52","23.5,42.0"
        "1","Тестово","22222","Благоевград","Благоевград","2700","BLG52","23.6,42.1"
        """);

    [Fact]
    public void Loads_all_settlements_with_ekatte_keys_and_parents_and_coordinates()
    {
        var spine = EkatteSpine.Load(TerritorialUnitsFixture, LocationsFixture);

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
    public void Metadata_row_without_ekatte_is_skipped()
    {
        var spine = EkatteSpine.Load(TerritorialUnitsFixture, LocationsFixture);

        Assert.DoesNotContain(spine.Settlements, s => s.Ekatte.Length != 5);
    }

    [Fact]
    public void Settlement_without_coordinates_is_counted_and_exposed_not_dropped()
    {
        var spine = EkatteSpine.Load(TerritorialUnitsFixture, LocationsFixture);

        var missing = Assert.Single(spine.WithoutCoordinates);
        Assert.Equal("33333", missing);
        var s = spine.Settlements.Single(x => x.Ekatte == "33333");
        Assert.Null(s.Lon);
        Assert.Null(s.Lat);
    }

    [Fact]
    public void Missing_fields_are_null_never_zero()
    {
        var spine = EkatteSpine.Load(TerritorialUnitsFixture, LocationsFixture);

        var third = spine.Settlements.Single(s => s.Ekatte == "33333");
        Assert.Null(third.NameEn); // absent in the fixture row
        Assert.Null(third.Kmetstvo);
    }

    [Fact]
    public void Duplicate_ekatte_throws_instead_of_silently_overwriting()
    {
        var dup = WriteFixture("dup.json", """
            [
              {"ekatte":"11111","name":"А","oblast":"BLG","obshtina":"BLG52"},
              {"ekatte":"11111","name":"Б","oblast":"BLG","obshtina":"BLG52"}
            ]
            """);

        Assert.Throws<InvalidDataException>(() => EkatteSpine.Load(dup, LocationsFixture));
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }
}

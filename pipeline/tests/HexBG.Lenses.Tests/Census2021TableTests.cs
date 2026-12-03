using ClosedXML.Excel;

using Xunit;

namespace HexBG.Lenses.Tests;

public class Census2021TableTests
{
    [Fact]
    public void Load_ValidTheme_ClassifiesUnitsAndAttachesCategories()
    {
        var dir = LensFixtures.TempDir();
        var path = CensusFixtures.WritePopulationTheme(Path.Combine(dir, "population.xlsx"));
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());

        var table = Census2021Table.Load(path, spine);

        Assert.Equal(CensusFixtures.CensusCountryTotal, table.CountryTotal);
        Assert.Equal(4, table.Municipalities.Count);
        var blagoevgrad = table.Municipalities[LensFixtures.BlagoevgradOblast + "03"];
        Assert.Equal(56950, blagoevgrad.Total ?? double.NaN);
        Assert.Equal(100.0, blagoevgrad.Categories["0-4"] ?? double.NaN);
        Assert.Equal(50.0, blagoevgrad.Categories["Чужди граждани"] ?? double.NaN);
        Assert.Equal(110.0, blagoevgrad.Categories["Мъже 20-24"] ?? double.NaN);

        // the two obshtinas named Бяла resolve to their own oblasts
        Assert.True(table.Municipalities.ContainsKey("VAR01"));
        Assert.True(table.Municipalities.ContainsKey("RUS01"));
    }

    [Fact]
    public void Load_UnrecognizedNonIndentedRow_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var path = Path.Combine(dir, "bad.xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.AddWorksheet("census2021");
            ws.Cell(2, 1).Value = "ОБЩО ЗА СТРАНАТА";
            ws.Cell(2, 2).Value = 100.0;
            ws.Cell(3, 1).Value = "Несъществуваща община";
            ws.Cell(3, 2).Value = 5.0;
            wb.SaveAs(path);
        }

        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        Assert.Throws<InvalidDataException>(() => Census2021Table.Load(path, spine));
    }

    [Fact]
    public void Load_NoCountryRow_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var path = Path.Combine(dir, "nocountry.xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.AddWorksheet("census2021");
            ws.Cell(2, 1).Value = "Благоевград";
            ws.Cell(2, 2).Value = 100.0;
            wb.SaveAs(path);
        }

        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        Assert.Throws<InvalidDataException>(() => Census2021Table.Load(path, spine));
    }
}

using ClosedXML.Excel;

using Xunit;

namespace HexBG.Lenses.Tests;

public class Census2021TableTests
{
    [Fact]
    public void Load_PopulationSheet1_ClassifiesRowsByEkatteCodeAndKeysCategoriesByHeader()
    {
        var dir = LensFixtures.TempDir();
        var path = CensusFixtures.WritePopulationTheme(Path.Combine(dir, "population.xlsx"));

        var table = Census2021Table.Load(path, LensFixtures.Spine());

        Assert.Equal(CensusFixtures.CensusCountryTotal, table.CountryTotal);
        Assert.Equal(4, table.Municipalities.Count);
        var blagoevgrad = table.Municipalities["BLG03"];
        Assert.Equal(56950, blagoevgrad.Total ?? double.NaN);

        // dash-normalized band labels ("0 - 4" header becomes "0-4"), group-prefixed sex bands
        Assert.Equal(100.0, blagoevgrad.Categories["0-4"] ?? double.NaN);
        Assert.Equal(100.0, blagoevgrad.Categories["85+"] ?? double.NaN);
        Assert.Equal(110.0, blagoevgrad.Categories["Мъже 20-24"] ?? double.NaN);
        Assert.Equal(90.0, blagoevgrad.Categories["Жени 35-39"] ?? double.NaN);

        // oblast (BLG), statistical region (BG3) and settlement (00001) rows are skipped
        Assert.False(table.Municipalities.ContainsKey("BLG"));
        Assert.False(table.Municipalities.ContainsKey("BG3"));
        Assert.False(table.Municipalities.ContainsKey("00001"));
        Assert.True(table.Municipalities.ContainsKey("VAR01"));
        Assert.True(table.Municipalities.ContainsKey("RUS01"));
    }

    [Fact]
    public void Load_HousingSheet2_ReadsTheRequestedSheet()
    {
        var dir = LensFixtures.TempDir();
        var path = CensusFixtures.WriteHousingTheme(Path.Combine(dir, "housing.xlsx"));

        var table = Census2021Table.Load(path, LensFixtures.Spine(), 2);

        Assert.Equal(3000000, table.CountryTotal ?? double.NaN);
        Assert.Equal(300000.0, table.Municipalities["BLG03"].Categories["Необитавани"] ?? double.NaN);
    }

    [Fact]
    public void Load_MissingSheet_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var path = CensusFixtures.WriteHousingTheme(Path.Combine(dir, "housing.xlsx"));

        Assert.Throws<InvalidDataException>(() => Census2021Table.Load(path, LensFixtures.Spine(), 3));
    }

    [Fact]
    public void Load_UnrecognizedCode_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var path = Path.Combine(dir, "bad.xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.AddWorksheet("1");
            ws.Cell(1, 1).Value = "ТЕМА";
            ws.Cell(2, 3).Value = "(брой)";
            ws.Cell(3, 3).Value = 2021;
            ws.Cell(4, 3).Value = "Общо";
            ws.Cell(4, 4).Value = "0 - 4";
            ws.Cell(5, 1).Value = "BG";
            ws.Cell(5, 2).Value = "Общо за страната";
            ws.Cell(5, 3).Value = 100.0;
            ws.Cell(6, 1).Value = "XXX9";
            ws.Cell(6, 2).Value = "Несъществуваща община";
            ws.Cell(6, 3).Value = 5.0;
            wb.SaveAs(path);
        }

        Assert.Throws<InvalidDataException>(() => Census2021Table.Load(path, LensFixtures.Spine()));
    }

    [Fact]
    public void Load_NoCountryRow_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var path = Path.Combine(dir, "nocountry.xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.AddWorksheet("1");
            ws.Cell(1, 1).Value = "ТЕМА";
            ws.Cell(2, 3).Value = "(брой)";
            ws.Cell(3, 3).Value = 2021;
            ws.Cell(4, 3).Value = "Общо";
            ws.Cell(4, 4).Value = "0 - 4";
            ws.Cell(5, 1).Value = "BLG03";
            ws.Cell(5, 2).Value = "Благоевград";
            ws.Cell(5, 3).Value = 100.0;
            wb.SaveAs(path);
        }

        Assert.Throws<InvalidDataException>(() => Census2021Table.Load(path, LensFixtures.Spine()));
    }
}

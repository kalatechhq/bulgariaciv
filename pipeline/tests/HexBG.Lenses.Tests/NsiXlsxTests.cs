using Xunit;

namespace HexBG.Lenses.Tests;

public class NsiXlsxTests
{
    [Fact]
    public void LoadYearSheet_ExistingSheet_ReturnsNamedRowsWithTotals()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));

        var rows = NsiXlsx.LoadYearSheet(path, 2025);

        Assert.Equal(8, rows.Count);
        Assert.Equal((6, "Общо за страната", 100.0), (rows[0].RowNumber, rows[0].Name, rows[0].Total));
        Assert.Equal((13, "Бяла", 10.0), (rows[^1].RowNumber, rows[^1].Name, rows[^1].Total));
    }

    [Fact]
    public void LoadYearSheet_OtherYear_ReturnsThatSheetsRows()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));

        var rows = NsiXlsx.LoadYearSheet(path, 2015);

        Assert.Equal(90.0, Assert.Single(rows, r => r.Name == "Общо за страната").Total);
    }

    [Fact]
    public void LoadYearSheet_MissingSheet_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));

        Assert.Throws<InvalidDataException>(() => NsiXlsx.LoadYearSheet(path, 1999));
    }

    [Fact]
    public void LoadYearSheet_DashCell_IsNullNotZero()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WriteWorkbookWithDashCell(Path.Combine(dir, "dash.xlsx"));

        var rows = NsiXlsx.LoadYearSheet(path, 2025);

        var filtered = Assert.Single(rows, r => r.Name == "Банско");
        Assert.Null(filtered.Total);
    }
}

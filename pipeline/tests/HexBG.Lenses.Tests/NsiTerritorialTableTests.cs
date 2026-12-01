using HexBG.Geo;

using Xunit;

namespace HexBG.Lenses.Tests;

public class NsiTerritorialTableTests
{
    [Fact]
    public void Classify_HierarchicalRows_ResolvesOblastAndMunicipalityCodesAgainstTheSpine()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var rows = NsiXlsx.LoadYearSheet(path, 2025);

        var classified = NsiTerritorialTable.Classify(rows, spine);

        Assert.Equal(NsiRowKind.Country, classified[0].Kind);
        Assert.Equal(NsiRowKind.Oblast, classified[1].Kind);
        Assert.Equal(LensFixtures.BlagoevgradOblast, classified[1].Code);

        // Банско and the obshtina Благоевград both belong to обл. Благоевград
        var bansko = Assert.Single(classified, r => r.Name == "Банско");
        Assert.Equal(NsiRowKind.Municipality, bansko.Kind);
        Assert.Equal("BLG02", bansko.Code);
        var blgObshtina = classified.Where(r => r.Name == "Благоевград" && r.Kind == NsiRowKind.Municipality).ToList();
        Assert.Single(blgObshtina);
        Assert.Equal("BLG03", blgObshtina[0].Code);
    }

    [Fact]
    public void Classify_SameObshtinaNameInTwoOblasts_ResolvesEachToItsOwnOblast()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var rows = NsiXlsx.LoadYearSheet(path, 2025);

        var classified = NsiTerritorialTable.Classify(rows, spine);

        var byala = classified.Where(r => r.Name == "Бяла").ToList();
        Assert.Equal(2, byala.Count);
        Assert.Equal("VAR01", byala[0].Code);
        Assert.Equal("RUS01", byala[1].Code);
        Assert.Equal("Варна", byala[0].OblastName);
        Assert.Equal("Русе", byala[1].OblastName);
    }

    [Fact]
    public void Classify_UnknownRowAfterCountry_ThrowsInvalidDataException()
    {
        var dir = LensFixtures.TempDir();
        var extra = Path.Combine(dir, "extra.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook())
        {
            var ws = wb.AddWorksheet("2025");
            ws.Cell(6, 1).Value = "Общо за страната";
            ws.Cell(6, 2).Value = 100;
            ws.Cell(7, 1).Value = "Несъществуваща община";
            ws.Cell(7, 2).Value = 5;
            wb.SaveAs(extra);
        }

        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var rows = NsiXlsx.LoadYearSheet(extra, 2025);

        Assert.Throws<InvalidDataException>(() => NsiTerritorialTable.Classify(rows, spine));
    }

    [Fact]
    public void Load_SplitMunicipalityComponentRows_AreSummedIntoTheObshtinaTotal()
    {
        // the real 2025 sheets split община Добрич into "Добрич - селска" + "Добрич"
        var spine = new SpineLoadResult(
            new List<Settlement>
            {
                LensFixtures.S("00010", "Добрич", "DOB", "обл. Добрич", "DOB06", "Добрич", 27.83, 43.57, null),
            },
            new List<string>());
        var dir = LensFixtures.TempDir();
        var path = Path.Combine(dir, "split.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook())
        {
            var ws = wb.AddWorksheet("2025");
            ws.Cell(6, 1).Value = "Общо за страната";
            ws.Cell(6, 2).Value = 30;
            ws.Cell(7, 1).Value = "Добрич";
            ws.Cell(7, 2).Value = 30;
            ws.Cell(8, 1).Value = "Добрич - селска";
            ws.Cell(8, 2).Value = 12;
            ws.Cell(9, 1).Value = "Добрич";
            ws.Cell(9, 2).Value = 18;
            wb.SaveAs(path);
        }

        var table = TerritorialPopulationTable.Load(path, 2025, SpineTerritoryIndex.FromSpine(spine));

        var entry = Assert.Single(table.Municipalities);
        Assert.Equal("DOB06", entry.Key);
        Assert.Equal(30, entry.Value.Population);
        Assert.Equal("Добрич", entry.Value.Name);
    }

    [Fact]
    public void Load_MunicipalityTotals_KeyedByObshtinaEkatteWithCountryTotal()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());

        var table = TerritorialPopulationTable.Load(path, 2025, spine);

        Assert.Equal(100.0, table.CountryTotal);
        Assert.Equal(4, table.Municipalities.Count);
        Assert.Equal(40, table.Municipalities["BLG03"].Population);
        Assert.Equal(20, table.Municipalities["BLG02"].Population);
        Assert.Equal(30, table.Municipalities["VAR01"].Population);
        Assert.Equal(10, table.Municipalities["RUS01"].Population);
    }

    [Fact]
    public void WorkingAgeLoad_UnitRowsWithBandRows_GivesOver65PerMunicipality()
    {
        var dir = LensFixtures.TempDir();
        var path = LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx"));
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());

        var table = WorkingAgeTable.Load(path, 2025, spine);

        Assert.Equal(100.0, table.CountryTotal);
        Assert.Equal(8, table.Municipalities["BLG03"].Over);
        Assert.Equal(4, table.Municipalities["BLG02"].Over);
        Assert.Equal(6, table.Municipalities["VAR01"].Over);
        Assert.Equal(2, table.Municipalities["RUS01"].Over);
        Assert.Equal(12, table.Municipalities["BLG03"].Under);
        Assert.Equal(20, table.Municipalities["BLG03"].At);
    }
}

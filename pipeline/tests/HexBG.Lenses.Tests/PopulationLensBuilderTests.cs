using ClosedXML.Excel;

using HexBG.Geo;
using HexBG.Sources;

using Xunit;

namespace HexBG.Lenses.Tests;

public class PopulationLensBuilderTests
{
    [Fact]
    public void MapObshtinasToAdm2_SettlementPointsInsidePolygons_MapsEachObshtinaToOneFeature()
    {
        var adm2 = LensFixtures.Adm2();

        var map = PopulationLensBuilder.MapObshtinasToAdm2(LensFixtures.Spine(), adm2);

        Assert.Equal(4, map.Count);
        Assert.Equal("F-BLG03", map["BLG03"].ShapeId);
        Assert.Equal("F-BLG02", map["BLG02"].ShapeId);
        Assert.Equal("F-VAR01", map["VAR01"].ShapeId);
        Assert.Equal("F-RUS01", map["RUS01"].ShapeId);
    }

    [Fact]
    public void MapObshtinasToAdm2_BoundaryTieBetweenTwoPolygons_DisambiguatesBySettlementLatinName()
    {
        // община Сопот in the real data: one settlement point per neighbouring polygon (1-1 tie)
        var spine = new SpineLoadResult(
            new List<Settlement>
            {
                LensFixtures.S("64700", "Сопот", "PDV", "обл. Пловдив", "PDV43", "Сопот", 24.75, 42.65, null) with { NameEn = "Sopot" },
                LensFixtures.S("01800", "Анево", "PDV", "обл. Пловдив", "PDV43", "Сопот", 24.65, 42.60, null) with { NameEn = "Anevo" },
            },
            new List<string>());
        var gf = new NetTopologySuite.Geometries.GeometryFactory();
        var adm2 = new AdminLayer(
            "ADM2",
            new List<AdminFeature>
            {
                new("F-SOPOT", "Sopot", null, LensFixtures.Square(gf, 24.70, 42.60, 24.85, 42.70)),
                new("F-OTHER", "Karlovo", null, LensFixtures.Square(gf, 24.55, 42.55, 24.70, 42.70)),
            });

        var map = PopulationLensBuilder.MapObshtinasToAdm2(spine, adm2);

        var entry = Assert.Single(map);
        Assert.Equal("PDV43", entry.Key);
        Assert.Equal("F-SOPOT", entry.Value.ShapeId);
    }

    [Fact]
    public void AggregateToHexes_PointValues_SumsThemPerHexOnly()
    {
        var hexIds = new Dictionary<string, string>
        {
            ["00001"] = "h0-0",
            ["00002"] = "h0-0",
            ["00003"] = "h1-0",
        };
        var values = new Dictionary<string, double?> { ["00001"] = 10, ["00002"] = 5, ["00003"] = null };

        var aggregation = PopulationLensBuilder.AggregateToHexes(hexIds, values);

        var only = Assert.Single(aggregation.Values);
        Assert.Equal("h0-0", only.Key);
        Assert.Equal(15.0, only.Value);
        Assert.False(aggregation.Values.ContainsKey("h1-0"));
        Assert.Equal(2, aggregation.SettlementsWithValue);
        Assert.Equal(1, aggregation.SettlementsWithoutValue);
    }

    [Fact]
    public void AggregateToHexes_NoPointValues_NeverSmearsMunicipalityValuesOntoHexes()
    {
        var hexIds = new Dictionary<string, string> { ["00001"] = "h0-0", ["00002"] = "h0-0" };

        // municipality values exist (100 total) but no settlement point values: hexes stay empty (missing is null)
        var aggregation = PopulationLensBuilder.AggregateToHexes(hexIds, new Dictionary<string, double?>());

        Assert.Empty(aggregation.Values);
        Assert.Equal(0, aggregation.SettlementsWithValue);
        Assert.Equal(2, aggregation.SettlementsWithoutValue);
    }

    [Fact]
    public void Build_ReconciledFixture_ProducesMunicipalityValuesWithChangeDensityAndOver65()
    {
        var dir = LensFixtures.TempDir();
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var pop2025 = TerritorialPopulationTable.Load(LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx")), 2025, spine);
        var pop2015 = TerritorialPopulationTable.Load(Path.Combine(dir, "pop.xlsx"), 2015, spine);
        var workingAge = WorkingAgeTable.Load(LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx")), 2025, spine);
        var hexIds = new Dictionary<string, string> { ["00001"] = "h0-0", ["00002"] = "h0-0", ["00003"] = "h1-0" };

        var result = PopulationLensBuilder.Build(
            LensFixtures.Spine(),
            pop2025,
            pop2015,
            workingAge,
            LensFixtures.Adm2(),
            hexIds,
            settlementValues: new Dictionary<string, double?>(),
            officialTotal: 100);

        Assert.Equal(100, result.NationalSum2025);
        Assert.Equal(100, result.OfficialNationalTotal2025);
        Assert.Equal(4, result.Municipalities.Count);

        var blg = result.Municipalities.Single(m => m.Obshtina == "BLG03");
        Assert.Equal("F-BLG03", blg.ShapeId);
        Assert.Equal(40, blg.Population2025);
        Assert.Equal(30, blg.Population2015);
        Assert.Equal(10, blg.Change2015To2025);
        Assert.Equal(8, blg.Over65);
        Assert.NotNull(blg.DensityPerKm2);
        Assert.True(blg.DensityPerKm2 > 0);

        var bansko = result.Municipalities.Single(m => m.Obshtina == "BLG02");
        Assert.Equal(-5, bansko.Change2015To2025);

        // density = population / ADM2 polygon area in the equal-area projection
        var expectedAreaKm2 = BulgariaProjection.Project(LensFixtures.Adm2().Features.Single(f => f.ShapeId == "F-BLG03").Geometry).Area / 1e6;
        Assert.Equal(40 / expectedAreaKm2, blg.DensityPerKm2!.Value, precision: 9);

        // no settlement point values for the 2025 NSI final data: hex aggregation is empty, never interpolated
        Assert.Empty(result.HexPopulation.Values);
        Assert.Equal(0, result.HexPopulation.SettlementsWithValue);
        Assert.Equal(3, result.HexPopulation.SettlementsWithoutValue);

        // without an explicit settlement vintage the hex lens keeps the NSI 2025 label
        Assert.Equal(2025, result.HexYear);
        Assert.Contains(SourceRegistry.NsiPopulationByMunicipalityId, result.HexSourceIds);
    }

    [Fact]
    public void Build_GraoSettlementValues_AggregatesPointSumsIntoHexesWithTheRegisterVintage()
    {
        var dir = LensFixtures.TempDir();
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var pop2025 = TerritorialPopulationTable.Load(LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx")), 2025, spine);
        var pop2015 = TerritorialPopulationTable.Load(Path.Combine(dir, "pop.xlsx"), 2015, spine);
        var workingAge = WorkingAgeTable.Load(LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx")), 2025, spine);
        var hexIds = new Dictionary<string, string> { ["00001"] = "h0-0", ["00002"] = "h0-0", ["00003"] = "h1-0" };

        // GRAO register values: 00001 and 00002 share hex h0-0, a register zero is missing (null), never zero
        var settlementValues = new Dictionary<string, double?>
        {
            ["00001"] = 10,
            ["00002"] = 5,
            ["00003"] = null,
        };

        var result = PopulationLensBuilder.Build(
            LensFixtures.Spine(),
            pop2025,
            pop2015,
            workingAge,
            LensFixtures.Adm2(),
            hexIds,
            settlementValues,
            settlementYear: 2026,
            settlementSourceIds: new[] { SourceRegistry.GraoSettlements20260915Id },
            officialTotal: 100);

        Assert.Equal(15.0, result.HexPopulation.Values["h0-0"]);
        Assert.False(result.HexPopulation.Values.ContainsKey("h1-0"));
        Assert.Equal(2, result.HexPopulation.SettlementsWithValue);
        Assert.Equal(1, result.HexPopulation.SettlementsWithoutValue);
        Assert.Equal(2026, result.HexYear);
        Assert.Contains(SourceRegistry.GraoSettlements20260915Id, result.HexSourceIds);
    }

    [Fact]
    public void Build_NationalSumDiffersFromOfficialTotal_ThrowsAndFailsTheBuild()
    {
        var dir = LensFixtures.TempDir();
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var pop2025 = TerritorialPopulationTable.Load(LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx")), 2025, spine);
        var pop2015 = pop2025;
        var workingAge = WorkingAgeTable.Load(LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx")), 2025, spine);

        var ex = Assert.Throws<InvalidDataException>(() => PopulationLensBuilder.Build(
            LensFixtures.Spine(),
            pop2025,
            pop2015,
            workingAge,
            LensFixtures.Adm2(),
            new Dictionary<string, string>(),
            new Dictionary<string, double?>(),
            officialTotal: 101));

        Assert.Contains("reconciliation", ex.Message);
    }

    [Fact]
    public void Build_FileCountryRowDiffersFromOfficialTotal_ThrowsAndFailsTheBuild()
    {
        var dir = LensFixtures.TempDir();
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));

        // tamper: country row says 101 while the municipality rows still sum to 100
        using (var wb = new XLWorkbook(path))
        {
            wb.Worksheet("2025").Cell(6, 2).Value = 101;
            wb.Save();
        }

        var pop2025 = TerritorialPopulationTable.Load(path, 2025, spine);
        var workingAge = WorkingAgeTable.Load(LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx")), 2025, spine);

        Assert.Throws<InvalidDataException>(() => PopulationLensBuilder.Build(
            LensFixtures.Spine(),
            pop2025,
            pop2025,
            workingAge,
            LensFixtures.Adm2(),
            new Dictionary<string, string>(),
            new Dictionary<string, double?>(),
            officialTotal: 100));
    }

    [Fact]
    public void Build_ObshtinaMissingFromTheTable_IsNullAndExposedNotZero()
    {
        var dir = LensFixtures.TempDir();
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var path = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));

        // blank out the RUS Бяла row and rebalance the country row to keep the sum reconciling
        using (var wb = new XLWorkbook(path))
        {
            var ws = wb.Worksheet("2025");
            ws.Cell(12, 1).Value = string.Empty;
            ws.Cell(12, 2).Value = string.Empty;
            ws.Cell(13, 1).Value = string.Empty;
            ws.Cell(13, 2).Value = string.Empty;
            ws.Cell(6, 2).Value = 90;
            wb.Save();
        }

        var pop2025 = TerritorialPopulationTable.Load(path, 2025, spine);
        var workingAge = WorkingAgeTable.Load(LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx")), 2025, spine);

        var result = PopulationLensBuilder.Build(
            LensFixtures.Spine(),
            pop2025,
            pop2025,
            workingAge,
            LensFixtures.Adm2(),
            new Dictionary<string, string>(),
            new Dictionary<string, double?>(),
            officialTotal: 90);

        var ruse = result.Municipalities.Single(m => m.Obshtina == "RUS01");
        Assert.Null(ruse.Population2025);
        Assert.Null(ruse.DensityPerKm2);
        Assert.Contains("RUS01", result.ObshtinasWithoutPopulation);
    }
}

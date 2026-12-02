using System.Text.Json;

using HexBG.Sources;

using Xunit;

namespace HexBG.Lenses.Tests;

public class LensWriterTests
{
    [Fact]
    public void Create_PopulationLensResult_EmitsAdm2LensesKeyedByShapeIdWithYear2025()
    {
        var result = BuildSampleResult();

        var lenses = PopulationLenses.Create(result);

        Assert.Equal(4, lenses.Count);
        var population = lenses.Single(l => l.Id == "population-2025");
        Assert.Equal("adm2", population.Level);
        Assert.Equal(2025, population.Year);
        Assert.Equal("viridis", population.Palette);
        Assert.Equal("population-2025.json", population.File);
        Assert.Equal(40.0, population.Values["F-BLG03"]);
        Assert.Equal(20.0, population.Values["F-BLG02"]);
        Assert.Equal(30.0, population.Values["F-VAR01"]);
        Assert.Equal(10.0, population.Values["F-RUS01"]);
        Assert.Contains(SourceRegistry.NsiPopulationByMunicipalityId, population.SourceIds);
        Assert.Contains(SourceRegistry.NsiPopulation2025FinalId, population.SourceIds);

        var change = lenses.Single(l => l.Id == "population-change-2015-2025");
        Assert.Equal(10.0, change.Values["F-BLG03"]);
        Assert.Equal(-5.0, change.Values["F-BLG02"]);
        Assert.Equal("blue-vermillion", change.Palette);

        var density = lenses.Single(l => l.Id == "population-density-2025");
        Assert.True(density.Values["F-BLG03"] > 0);

        var over65 = lenses.Single(l => l.Id == "population-over65-2025");
        Assert.Equal(8.0, over65.Values["F-BLG03"]);
    }

    [Fact]
    public void Create_NoHexValues_NoHexLensIsWritten()
    {
        var result = BuildSampleResult();

        var lenses = PopulationLenses.Create(result);

        Assert.DoesNotContain(lenses, l => l.Level == "hex");
    }

    [Fact]
    public void Create_HexValuesPresent_EmitsHexLensWithSumsOfSettlementPointValues()
    {
        var result = BuildSampleResult() with
        {
            HexPopulation = new HexAggregation(
                new Dictionary<string, double> { ["h0-0"] = 15 },
                SettlementsWithValue: 2,
                SettlementsWithoutValue: 1),
        };

        var lenses = PopulationLenses.Create(result);

        var hex = Assert.Single(lenses, l => l.Level == "hex");
        Assert.Equal("population-hex-2025", hex.Id);
        Assert.Equal(2025, hex.Year);
        Assert.Equal("population", hex.Group);
        Assert.Equal(15.0, hex.Values["h0-0"]);
    }

    [Fact]
    public void Create_HexValuesWithGraoVintage_EmitsHexLensLabelledWithThatYearAndSource()
    {
        var result = BuildSampleResult() with
        {
            HexPopulation = new HexAggregation(
                new Dictionary<string, double> { ["h0-0"] = 15 },
                SettlementsWithValue: 2,
                SettlementsWithoutValue: 1),
            HexYear = 2026,
            HexSourceIds = new[] { SourceRegistry.GraoSettlements20260915Id },
        };

        var lenses = PopulationLenses.Create(result);

        var hex = Assert.Single(lenses, l => l.Level == "hex");
        Assert.Equal("population-hex-2026", hex.Id);
        Assert.Equal(2026, hex.Year);
        Assert.Equal("population-hex-2026.json", hex.File);
        Assert.Contains(SourceRegistry.GraoSettlements20260915Id, hex.SourceIds);
    }

    [Fact]
    public void Write_Lens_WritesSelfDescribingJsonTheWebAppValidates()
    {
        var dir = LensFixtures.TempDir();
        var lenses = PopulationLenses.Create(BuildSampleResult());

        foreach (var lens in lenses)
        {
            LensWriter.Write(dir, lens);
        }

        var path = Path.Combine(dir, "population-2025.json");
        Assert.True(File.Exists(path));
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        Assert.Equal("population-2025", root.GetProperty("id").GetString());
        Assert.Equal("adm2", root.GetProperty("level").GetString());
        Assert.Equal(2025, root.GetProperty("year").GetInt32());
        Assert.Equal("viridis", root.GetProperty("palette").GetString());
        Assert.Equal("Население към 31.12.2025 г.", root.GetProperty("titles").GetProperty("bg").GetString());
        Assert.Equal("Population as of 31 Dec 2025", root.GetProperty("titles").GetProperty("en").GetString());
        Assert.True(root.GetProperty("unit").GetProperty("bg").GetString()!.Length > 0);
        Assert.Equal("population-2025.json", root.GetProperty("file").GetString());
        var sourceIds = root.GetProperty("sourceIds").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains(SourceRegistry.NsiPopulationByMunicipalityId, sourceIds);
        var values = root.GetProperty("values");
        Assert.Equal(40, values.GetProperty("F-BLG03").GetInt32());
    }

    [Fact]
    public void Write_LensWithMissingValue_WritesExplicitNullNotZero()
    {
        var dir = LensFixtures.TempDir();
        var result = BuildSampleResult();
        var missing = result with
        {
            Municipalities = result.Municipalities
                .Select(m => m.Obshtina == "RUS01" ? m with { Population2025 = null } : m)
                .ToList(),
        };
        var lenses = PopulationLenses.Create(missing);

        LensWriter.Write(dir, lenses.Single(l => l.Id == "population-2025"));

        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "population-2025.json")));
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("values").GetProperty("F-RUS01").ValueKind);
    }

    private static PopulationLensResult BuildSampleResult()
    {
        var dir = LensFixtures.TempDir();
        var spine = SpineTerritoryIndex.FromSpine(LensFixtures.Spine());
        var popPath = LensFixtures.WritePopulationWorkbook(Path.Combine(dir, "pop.xlsx"));
        var pop2025 = TerritorialPopulationTable.Load(popPath, 2025, spine);
        var pop2015 = TerritorialPopulationTable.Load(popPath, 2015, spine);
        var workingAge = WorkingAgeTable.Load(LensFixtures.WriteWorkingAgeWorkbook(Path.Combine(dir, "wa.xlsx")), 2025, spine);
        var hexIds = new Dictionary<string, string> { ["00001"] = "h0-0", ["00002"] = "h0-0", ["00003"] = "h1-0" };
        return PopulationLensBuilder.Build(
            LensFixtures.Spine(),
            pop2025,
            pop2015,
            workingAge,
            LensFixtures.Adm2(),
            hexIds,
            new Dictionary<string, double?>(),
            officialTotal: 100);
    }
}

using HexBG.Sources;

using Xunit;

namespace HexBG.Lenses.Tests;

public sealed class Census2021LensBuilderTests : IDisposable
{
    private static readonly string[] ExpectedLensIds =
    {
        "census2021-average-age", "census2021-under18-share", "census2021-foreign-nationals-share",
        "census2021-sex-ratio-20-39", "census2021-dependency-ratio", "census2021-ageing-index",
        "census2021-employment-rate", "census2021-higher-education-share", "census2021-students-share",
        "census2021-household-size", "census2021-single-person-households-share", "census2021-households-5plus-share",
        "census2021-rented-homes-share", "census2021-second-empty-homes-share",
    };

    private static readonly string[] PercentLensIds =
    {
        "census2021-under18-share", "census2021-foreign-nationals-share", "census2021-employment-rate",
        "census2021-higher-education-share", "census2021-students-share", "census2021-single-person-households-share",
        "census2021-households-5plus-share", "census2021-rented-homes-share", "census2021-second-empty-homes-share",
    };

    private static readonly string[] ExpectedShapeIds = { "F-BLG02", "F-BLG03", "F-RUS01", "F-VAR01" };

    private static readonly string[] NumberLensIds =
    {
        "census2021-average-age", "census2021-sex-ratio-20-39", "census2021-dependency-ratio",
        "census2021-ageing-index", "census2021-household-size",
    };

    private readonly string dir = LensFixtures.TempDir();

    public void Dispose() => Directory.Delete(this.dir, recursive: true);

    [Fact]
    public void Build_AllThemes_Produces14Census2021Adm2Lenses()
    {
        var result = Census2021LensBuilder.Build(CensusFixtures.CachePaths(this.dir), LensFixtures.Spine(), LensFixtures.Adm2());

        Assert.Equal(14, result.Lenses.Count);
        Assert.All(result.Lenses, lens =>
        {
            Assert.Equal("census2021", lens.Group);
            Assert.Equal("adm2", lens.Level);
            Assert.Equal(2021, lens.Year);
        });
        Assert.Equal(ExpectedLensIds, result.Lenses.Select(l => l.Id).ToArray());
    }

    [Fact]
    public void Build_PopulationLenses_ComputesValuesKeyedByAdm2ShapeId()
    {
        var result = Census2021LensBuilder.Build(CensusFixtures.CachePaths(this.dir), LensFixtures.Spine(), LensFixtures.Adm2());
        var byId = result.Lenses.ToDictionary(l => l.Id, StringComparer.Ordinal);

        // F-BLG03 is the ADM2 polygon of obshtina BLG03 (Благоевград), total 56,950
        Assert.Equal(300.0 / 56950, byId["census2021-under18-share"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(50.0 / 56950, byId["census2021-foreign-nationals-share"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(100.0 * 440 / 360, byId["census2021-sex-ratio-20-39"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(100.0 * 500 / 1200, byId["census2021-dependency-ratio"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(100.0 * 200 / 300, byId["census2021-ageing-index"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.NotNull(byId["census2021-average-age"].Values["F-BLG03"]);

        // theme lenses: employment rate 1,500,000 / 2,000,000 = 0.75 of the labour force
        Assert.Equal(0.75, byId["census2021-employment-rate"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(0.2, byId["census2021-higher-education-share"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(2.5, byId["census2021-household-size"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(0.2, byId["census2021-single-person-households-share"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(0.1, byId["census2021-households-5plus-share"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(0.1, byId["census2021-rented-homes-share"].Values["F-BLG03"] ?? double.NaN, 10);
        Assert.Equal(0.2, byId["census2021-second-empty-homes-share"].Values["F-BLG03"] ?? double.NaN, 10);

        Assert.Equal(
            ExpectedShapeIds,
            byId["census2021-under18-share"].Values.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Build_ShareLenses_CarryPercentFormatRatioLensesDoNot()
    {
        var result = Census2021LensBuilder.Build(CensusFixtures.CachePaths(this.dir), LensFixtures.Spine(), LensFixtures.Adm2());
        var byId = result.Lenses.ToDictionary(l => l.Id, StringComparer.Ordinal);

        foreach (var id in PercentLensIds)
        {
            Assert.Equal("percent", byId[id].Format);
        }

        foreach (var id in NumberLensIds)
        {
            Assert.Null(byId[id].Format);
        }
    }

    [Fact]
    public void Build_MismatchedPopulationTheme_ThrowsInvalidDataException()
    {
        var cachePaths = CensusFixtures.CachePaths(this.dir);
        cachePaths[SourceRegistry.NsiCensus2021PopulationId] =
            CensusFixtures.WritePopulationThemeMismatched(Path.Combine(this.dir, "bad-population.xlsx"));

        Assert.Throws<InvalidDataException>(() => Census2021LensBuilder.Build(cachePaths, LensFixtures.Spine(), LensFixtures.Adm2()));
    }

    [Fact]
    public void Build_AllThemes_ReconciliationsMatch()
    {
        var result = Census2021LensBuilder.Build(CensusFixtures.CachePaths(this.dir), LensFixtures.Spine(), LensFixtures.Adm2());

        Assert.Equal(4, result.Reconciliations.Count);
        Assert.All(result.Reconciliations, r => Assert.True(r.Matches));
        Assert.Empty(result.ObshtinasWithoutAdm2);
    }
}

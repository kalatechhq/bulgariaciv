using System.Text.Json;

using HexBG.Sources;

using Xunit;

namespace HexBG.Lenses.Tests;

public sealed class EconomyLensBuilderTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-economy-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Build_RegisteredLensSources_ProducesLensDefinitionsMatchingTheWebContract()
    {
        var cachePaths = this.CachePaths();

        var result = EconomyLensBuilder.Build(cachePaths, EconomyFixtures.Spine(), EconomyFixtures.Adm1(), EconomyFixtures.Adm2());

        Assert.True(result.UnemploymentReconciliation.Matches);
        Assert.True(result.GdpReconciliation.Matches);

        var unemployment = result.Unemployment;
        Assert.Equal(EconomyLensBuilder.UnemploymentLensId, unemployment.Id);
        Assert.Equal("adm2", unemployment.Level);
        Assert.Equal(AzUnemploymentLens.VintageYear, unemployment.Year);
        Assert.Equal(new[] { SourceRegistry.AzUnemployment2025Id }, unemployment.SourceIds);
        Assert.Equal(19.19, unemployment.Values["F-VID01"]);
        Assert.Equal(4.09, unemployment.Values["F-VRC01"]);
        Assert.Null(unemployment.Values["F-NO-DATA"]);
        Assert.False(string.IsNullOrEmpty(unemployment.Titles.Bg));
        Assert.False(string.IsNullOrEmpty(unemployment.Titles.En));
        Assert.False(string.IsNullOrEmpty(unemployment.Unit.Bg));
        Assert.False(string.IsNullOrEmpty(unemployment.Palette));

        var gdp = result.Gdp;
        Assert.Equal(EconomyLensBuilder.GdpLensId, gdp.Id);
        Assert.Equal("adm1", gdp.Level);
        Assert.Equal(NsiGdpLens.VintageYear, gdp.Year);
        Assert.Equal(new[] { SourceRegistry.NsiGdpRegional2024Id }, gdp.SourceIds);
        Assert.Equal(16190.26, gdp.Values["F-A1"]);
    }

    [Fact]
    public void Build_WritesLensJsonTheWebAppValidates_WhenWrittenThroughLensWriter()
    {
        var cachePaths = this.CachePaths();
        var result = EconomyLensBuilder.Build(cachePaths, EconomyFixtures.Spine(), EconomyFixtures.Adm1(), EconomyFixtures.Adm2());
        var lensesDir = Path.Combine(this.root, "out", "lenses");
        LensWriter.Write(lensesDir, result.Unemployment);
        LensWriter.Write(lensesDir, result.Gdp);

        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(lensesDir, EconomyLensBuilder.UnemploymentLensId + ".json")));
        var json = doc.RootElement;
        Assert.Equal(EconomyLensBuilder.UnemploymentLensId, json.GetProperty("id").GetString());
        Assert.Equal("adm2", json.GetProperty("level").GetString());
        Assert.Equal(AzUnemploymentLens.VintageYear, json.GetProperty("year").GetInt32());
        Assert.Equal(19.19, json.GetProperty("values").GetProperty("F-VID01").GetDouble());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("values").GetProperty("F-NO-DATA").ValueKind);
        Assert.Equal(
            SourceRegistry.AzUnemployment2025Id,
            json.GetProperty("sourceIds").EnumerateArray().Single().GetString());
    }

    [Fact]
    public void Build_ReconciliationMismatch_ThrowsInvalidDataExceptionSoTheBuildFails()
    {
        var cachePaths = this.CachePaths(azNationalCount: 999);

        Assert.Throws<InvalidDataException>(() => EconomyLensBuilder.Build(cachePaths, EconomyFixtures.Spine(), EconomyFixtures.Adm1(), EconomyFixtures.Adm2()));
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
    }

    private Dictionary<string, string> CachePaths(double azNationalCount = 1000)
    {
        var azPath = EconomyFixtures.AzWorkbook(Path.Combine(this.root, "az"), azNationalCount);
        var gdpPath = EconomyFixtures.GdpWorkbook(Path.Combine(this.root, "gdp"));
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [SourceRegistry.AzUnemployment2025Id] = azPath,
            [SourceRegistry.NsiGdpRegional2024Id] = gdpPath,
        };
    }
}

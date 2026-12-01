using Xunit;

namespace HexBG.Lenses.Tests;

public sealed class NsiGdpLensTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-economy-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Load_YearSheet_ReturnsNuts3RegionsAndNationalRowWithGdpAndPerCapita()
    {
        var path = EconomyFixtures.GdpWorkbook(this.root);

        var load = NsiGdpLens.Load(path, NsiGdpLens.VintageYear);

        Assert.Equal(2, load.Regions.Count);
        var vidin = load.Regions.Single(r => r.Nuts3 == "BG311");
        Assert.Equal(1152.06, vidin.GdpMlnEur);
        Assert.Equal(16190.26, vidin.PerCapitaEur);
        Assert.Equal("BG", load.National.Nuts3);
        Assert.Equal(5391.89, load.National.GdpMlnEur);
        Assert.Equal(100.0, load.National.PerCapitaEur);
    }

    [Fact]
    public void Load_Nuts2RowsAreNotTakenAsRegions()
    {
        var path = EconomyFixtures.GdpWorkbook(this.root);

        var load = NsiGdpLens.Load(path, NsiGdpLens.VintageYear);

        Assert.DoesNotContain(load.Regions, r => r.Nuts3 == "BG31");
    }

    [Fact]
    public void Load_MissingYearSheet_ThrowsInvalidDataException()
    {
        var path = EconomyFixtures.GdpWorkbook(this.root);

        Assert.Throws<InvalidDataException>(() => NsiGdpLens.Load(path, 2023));
    }

    [Fact]
    public void Reconciliation_Nuts3ComponentsSumToPublishedNationalGdp_MatchesAtPublishedPrecision()
    {
        var path = EconomyFixtures.GdpWorkbook(this.root);

        var reconciliation = NsiGdpLens.Load(path, NsiGdpLens.VintageYear).Reconciliation;

        Assert.True(reconciliation.Matches);
        Assert.Equal(2, reconciliation.Components);
        reconciliation.EnsureMatches();
    }

    [Fact]
    public void Reconciliation_Nuts3ComponentsOffByOneCent_EnsureMatchesThrowsInvalidDataException()
    {
        var path = EconomyFixtures.GdpWorkbook(this.root, nationalGdpMlnEur: 5391.88);

        var reconciliation = NsiGdpLens.Load(path, NsiGdpLens.VintageYear).Reconciliation;

        Assert.False(reconciliation.Matches);
        Assert.Throws<InvalidDataException>(() => reconciliation.EnsureMatches());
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
}

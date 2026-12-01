using Xunit;

namespace HexBG.Lenses.Tests;

public sealed class AzUnemploymentLensTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "hexbg-economy-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Load_MunicipalityRows_JoinToSpineByOblastAndNameAndKeyByEkatteObshtinaCode()
    {
        var path = EconomyFixtures.AzWorkbook(this.root);

        var load = AzUnemploymentLens.Load(path, EconomyFixtures.Spine());

        var byCode = load.Municipalities.ToDictionary(m => m.ObshtinaCode, StringComparer.Ordinal);
        Assert.Equal(19.19, byCode["VID01"].RatePercent);
        Assert.Equal(22.25, byCode["VID22"].RatePercent);
        Assert.Equal(4.09, byCode["VRC01"].RatePercent);
        Assert.Equal(EconomyFixtures.VidOblast, byCode["VID01"].OblastCode);
        Assert.Empty(load.UnmatchedNames);
        Assert.Empty(load.AmbiguousObshtina);
    }

    [Fact]
    public void Load_AnnotatedMunicipalityName_ResolvesByStrippingTheSuffix()
    {
        var path = EconomyFixtures.AzWorkbook(this.root);

        var load = AzUnemploymentLens.Load(path, EconomyFixtures.Spine());

        Assert.Equal(5.5, load.Municipalities.Single(m => m.ObshtinaCode == "RSE04").RatePercent);
    }

    [Fact]
    public void Load_SingleObshtinaOblast_ResolvesAnyMunicipalityRowOfThatOblast()
    {
        var path = EconomyFixtures.AzWorkbook(this.root, includeSofia: true);

        var load = AzUnemploymentLens.Load(path, EconomyFixtures.Spine());

        Assert.Equal(1.74, load.Municipalities.Single(m => m.ObshtinaCode == "SOF46").RatePercent);
        Assert.Empty(load.UnmatchedNames);
    }

    [Fact]
    public void Load_TwoRowsMappingToOneObshtina_AreMarkedAmbiguousWithNullRateNeverMerged()
    {
        var path = EconomyFixtures.AzWorkbook(this.root, includeAmbiguousDobrich: true);

        var load = AzUnemploymentLens.Load(path, EconomyFixtures.Spine());

        var dobrich = load.Municipalities.Single(m => m.ObshtinaCode == "DOB28");
        Assert.Null(dobrich.RatePercent);
        Assert.Contains("DOB28", load.AmbiguousObshtina);
    }

    [Fact]
    public void Load_UnknownMunicipalityName_IsCountedAsUnmatchedNotInvented()
    {
        var path = EconomyFixtures.AzWorkbook(Path.Combine(this.root, "unknown"));
        using (var workbook = new ClosedXML.Excel.XLWorkbook(path))
        {
            var rates = workbook.Worksheet(AzUnemploymentLens.RatesSheetName);
            rates.Row(5).Cell(3).Value = "Община Несъществуваща";
            workbook.Save();
        }

        var load = AzUnemploymentLens.Load(path, EconomyFixtures.Spine());

        Assert.DoesNotContain(load.Municipalities, m => m.Name.Contains("Несъществуваща"));
        Assert.Contains(load.UnmatchedNames, n => n.Contains("Несъществуваща"));
    }

    [Fact]
    public void Reconciliation_OblastCountsSumToPublishedNationalTotal_Matches()
    {
        var path = EconomyFixtures.AzWorkbook(this.root);

        var reconciliation = AzUnemploymentLens.Load(path, EconomyFixtures.Spine()).Reconciliation;

        Assert.True(reconciliation.Matches);
        Assert.Equal(2, reconciliation.Components);
        Assert.Equal(1000.0, reconciliation.ComponentSum);
        Assert.Equal(1000.0, reconciliation.PublishedTotal);
        reconciliation.EnsureMatches();
    }

    [Fact]
    public void Reconciliation_OblastCountsDoNotSumToNational_EnsureMatchesThrowsInvalidDataException()
    {
        var path = EconomyFixtures.AzWorkbook(this.root, nationalCount: 999);

        var reconciliation = AzUnemploymentLens.Load(path, EconomyFixtures.Spine()).Reconciliation;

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

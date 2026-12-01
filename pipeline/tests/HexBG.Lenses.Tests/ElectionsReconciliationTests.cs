using Xunit;

namespace HexBG.Lenses.Tests;

public class ElectionsReconciliationTests
{
    [Fact]
    public void Reconcile_ComputedNationalTotalsEqualPublishedTotals_ReturnsReconciledSummary()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);

        var summary = ElectionsReconciliation.Reconcile(round);

        Assert.True(summary.Reconciled);
        Assert.Equal(343, summary.ComputedValidVotes);
        Assert.Equal(343, summary.PublishedValidVotes);
        Assert.Equal(339, summary.ComputedVoted);
    }

    [Fact]
    public void Reconcile_ComputedValidVotesDifferFromPublished_ThrowsInvalidDataExceptionSoTheBuildFails()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);
        var wrong = round.Round with { PublishedValidVotes = 342 };

        var ex = Assert.Throws<InvalidDataException>(() => ElectionsReconciliation.Reconcile(round with { Round = wrong }));
        Assert.Contains("Reconciliation failed", ex.Message);
        Assert.Contains("342", ex.Message);
    }

    [Fact]
    public void Reconcile_PeFixture_ReconcilesAgainstItsPublishedTotals()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePeZip(root), CikFixtures.TestPeRound);

        var summary = ElectionsReconciliation.Reconcile(round);

        Assert.True(summary.Reconciled);
        Assert.Equal(550, summary.ComputedValidVotes);
    }
}

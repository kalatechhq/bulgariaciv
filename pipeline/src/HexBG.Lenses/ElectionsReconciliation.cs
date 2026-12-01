namespace HexBG.Lenses;

/// <summary>
/// The elections-lens reconciliation (docs/METHOD.md): the national totals computed from the
/// export must equal the official totals published on the round's results page exactly, or the
/// build fails. Never estimate or substitute on a mismatch.
/// </summary>
public static class ElectionsReconciliation
{
    public static ReconciliationSummary Reconcile(ElectionRound round)
    {
        var r = round.Round;
        var summary = new ReconciliationSummary(
            RoundId: r.Id,
            ComputedLists: round.NationalLists,
            PublishedLists: r.PublishedLists,
            ComputedAdded: round.NationalAdded,
            PublishedAdded: r.PublishedAdded,
            ComputedVoted: round.NationalVoted,
            PublishedVoted: r.PublishedVoted,
            ComputedValidVotes: round.NationalValidVotes,
            PublishedValidVotes: r.PublishedValidVotes);

        if (summary.ComputedLists != summary.PublishedLists ||
            summary.ComputedAdded != summary.PublishedAdded ||
            summary.ComputedVoted != summary.PublishedVoted ||
            summary.ComputedValidVotes != summary.PublishedValidVotes)
        {
            throw new InvalidDataException(
                $"Reconciliation failed for {r.Id} ({r.ResultsPageUrl}): computed lists/added/voted/valid = " +
                $"{summary.ComputedLists}/{summary.ComputedAdded}/{summary.ComputedVoted}/{summary.ComputedValidVotes}, " +
                $"published = {summary.PublishedLists}/{summary.PublishedAdded}/{summary.PublishedVoted}/{summary.PublishedValidVotes}");
        }

        return summary;
    }
}

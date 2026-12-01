namespace HexBG.Lenses;

/// <summary>The computed versus published national totals of one round; equal means reconciled.</summary>
public sealed record ReconciliationSummary(
    string RoundId,
    long ComputedLists,
    long PublishedLists,
    long ComputedAdded,
    long PublishedAdded,
    long ComputedVoted,
    long PublishedVoted,
    long ComputedValidVotes,
    long PublishedValidVotes)
{
    public bool Reconciled =>
        this.ComputedLists == this.PublishedLists &&
        this.ComputedAdded == this.PublishedAdded &&
        this.ComputedVoted == this.PublishedVoted &&
        this.ComputedValidVotes == this.PublishedValidVotes;
}

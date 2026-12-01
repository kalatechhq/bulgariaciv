namespace HexBG.Lenses;

/// <summary>
/// One election section of a ЦИК round: ЕКАТТЕ key, optional coordinates, turnout counters and
/// valid votes from its section protocol, and the per-candidate/party valid votes.
/// Missing coordinates are null, never zero (docs/METHOD.md).
/// </summary>
public sealed record ElectionSection(
    string SectionCode,
    string Ekatte,
    double? Lon,
    double? Lat,
    string AdminId,
    string AdminName,
    string? SettlementName,
    long Lists,
    long Added,
    long Voted,
    long ValidVotes,
    IReadOnlyList<CandidateVotes> Votes)
{
    /// <summary>Gets the turnout: voted over (lists + added in the supplementary pages). Null when the denominator is zero — never zero.</summary>
    public double? Turnout => this.Lists + this.Added > 0 ? (double)this.Voted / (this.Lists + this.Added) : null;
}

namespace HexBG.Lenses;

/// <summary>One loaded ЦИК round: its descriptor plus every section. National totals are sums over all sections.</summary>
public sealed record ElectionRound(CikRound Round, IReadOnlyList<ElectionSection> Sections)
{
    public long NationalLists => this.Sections.Sum(s => s.Lists);

    public long NationalAdded => this.Sections.Sum(s => s.Added);

    public long NationalVoted => this.Sections.Sum(s => s.Voted);

    public long NationalValidVotes => this.Sections.Sum(s => s.ValidVotes);
}

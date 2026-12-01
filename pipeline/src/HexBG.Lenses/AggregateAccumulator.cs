using System.Globalization;

namespace HexBG.Lenses;

/// <summary>Mutable per-cell accumulator behind <see cref="ElectionsLens"/>; ties for the lead go to the smaller candidate/party number.</summary>
internal sealed class AggregateAccumulator
{
    private readonly Dictionary<int, long> votesByNumber = new();
    private readonly Dictionary<int, string> namesByNumber = new();
    private long lists;
    private long added;
    private long voted;
    private long validVotes;

    public void Add(ElectionSection section)
    {
        this.lists += section.Lists;
        this.added += section.Added;
        this.voted += section.Voted;
        this.validVotes += section.ValidVotes;
        foreach (var vote in section.Votes)
        {
            this.votesByNumber[vote.Number] = this.votesByNumber.GetValueOrDefault(vote.Number) + vote.ValidVotes;
            this.namesByNumber[vote.Number] = vote.Name;
        }
    }

    public AggregateCell ToCell()
    {
        string? leadingNumber = null;
        string? leadingName = null;
        var leadingVotes = -1L;
        foreach (var (number, votes) in this.votesByNumber.OrderBy(kv => kv.Key))
        {
            if (votes > leadingVotes)
            {
                leadingVotes = votes;
                leadingNumber = number.ToString(CultureInfo.InvariantCulture);
                leadingName = this.namesByNumber[number];
            }
        }

        return new AggregateCell(
            Lists: this.lists,
            Added: this.added,
            Voted: this.voted,
            ValidVotes: this.validVotes,
            LeadingNumber: leadingNumber,
            LeadingName: leadingName,
            LeadingShare: this.validVotes > 0 && leadingVotes >= 0 ? (double)leadingVotes / this.validVotes : null,
            Turnout: this.lists + this.added > 0 ? (double)this.voted / (this.lists + this.added) : null);
    }
}

namespace HexBG.Lenses;

/// <summary>Valid votes for one candidate pair (presidential) or party (parliamentary) in one section.</summary>
public sealed record CandidateVotes(int Number, string Name, long ValidVotes);

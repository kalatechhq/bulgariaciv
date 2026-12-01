namespace HexBG.Lenses;

/// <summary>One aggregate cell (hex, obshtina or oblast): turnout counters, valid votes and the leading candidate/party.</summary>
public sealed record AggregateCell(
    long Lists,
    long Added,
    long Voted,
    long ValidVotes,
    string? LeadingNumber,
    string? LeadingName,
    double? LeadingShare,
    double? Turnout);

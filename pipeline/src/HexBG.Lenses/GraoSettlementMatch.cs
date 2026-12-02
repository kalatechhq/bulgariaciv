namespace HexBG.Lenses;

/// <summary>The result of resolving GRAO settlement rows to ЕКАТТЕ units: per-settlement permanent and present counts, plus the rows that did not resolve to exactly one unit (never guessed).</summary>
public sealed record GraoSettlementMatch(
    IReadOnlyDictionary<string, int> PermanentByEkatte,
    IReadOnlyDictionary<string, int> PresentByEkatte,
    IReadOnlyList<GraoRowRef> UnmatchedRows,
    IReadOnlyList<GraoRowRef> AmbiguousRows,
    int Matched);

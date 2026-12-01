namespace HexBG.Lenses;

/// <summary>
/// One written settlement lens: join counts (rows, matched, ambiguous, unmatched), the
/// null count exposed for the About page, and the national totals (row sums vs the
/// printed GRAO totals — reconciled exactly or the build fails).
/// </summary>
public sealed record GraoLensEntry(
    string Id,
    string File,
    DateOnly SnapshotDate,
    int Rows,
    int Matched,
    int Ambiguous,
    int Unmatched,
    int NullCount,
    long SumPermanent,
    long PrintedPermanentTotal,
    long SumPresent,
    long PrintedPresentTotal);

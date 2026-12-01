namespace HexBG.Lenses;

/// <summary>
/// The within-file reconciliation of one parsed GRAO table: row sums vs the printed block
/// totals, aggregated nationally. The counts are hard-checked block by block (a mismatch
/// throws and fails the build); settlement-count sums apply only to the t41ob tables.
/// </summary>
public sealed record GraoTableCheck(
    string SourceId,
    DateOnly SnapshotDate,
    int Blocks,
    int Rows,
    long SumPermanent,
    long PrintedPermanent,
    long SumPresent,
    long PrintedPresent,
    long? SumSettlementCount,
    long? PrintedSettlementCount);

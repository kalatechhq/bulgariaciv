namespace HexBG.Lenses;

/// <summary>
/// The result of one GRAO lens build: the written lenses, the within-file reconciliation
/// checks of all three parsed tables and the reported (never asserted) same-vintage
/// cross-file oblast deltas.
/// </summary>
public sealed record GraoLensSummary(
    IReadOnlyList<GraoLensEntry> Lenses,
    IReadOnlyList<GraoTableCheck> Tables,
    IReadOnlyList<GraoOblastDelta> CrossFileDeltas);

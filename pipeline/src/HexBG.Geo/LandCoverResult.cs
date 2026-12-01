namespace HexBG.Geo;

/// <summary>The land-cover lens build result: per-hex class shares plus the reconciliation summary.</summary>
/// <param name="Hexes">One entry per land hex.</param>
/// <param name="Reconciliation">The area reconciliation summary.</param>
public sealed record LandCoverResult(IReadOnlyList<HexLandCover> Hexes, LandCoverReconciliation Reconciliation);

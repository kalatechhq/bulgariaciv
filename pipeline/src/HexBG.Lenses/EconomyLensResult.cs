namespace HexBG.Lenses;

/// <summary>Both economy lenses of issue #5 plus their reconciliations and join diagnostics.</summary>
public sealed record EconomyLensResult(
    LensDefinition Unemployment,
    LensDefinition Gdp,
    LensReconciliation UnemploymentReconciliation,
    LensReconciliation GdpReconciliation,
    IReadOnlyList<string> UnmatchedAzNames,
    IReadOnlyList<string> AmbiguousAzObshtina,
    IReadOnlyList<string> ObshtinasWithoutAdm2,
    IReadOnlyList<string> OblastsWithoutAdm1);

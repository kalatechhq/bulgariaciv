namespace HexBG.Lenses;

/// <summary>The issue #24 Census 2021 lenses (group "census2021", adm2, year 2021) with their reconciliations.</summary>
public sealed record Census2021LensResult(
    IReadOnlyList<LensDefinition> Lenses,
    IReadOnlyList<LensReconciliation> Reconciliations,
    IReadOnlyList<string> ObshtinasWithoutAdm2);

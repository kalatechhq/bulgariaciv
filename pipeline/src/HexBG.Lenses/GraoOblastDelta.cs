namespace HexBG.Lenses;

/// <summary>
/// A same-vintage cross-file difference per oblast between the t41nm settlement table and
/// the t41ob municipality table (ГРАО's own two tables can disagree, e.g. БУРГАС and
/// ТЪРГОВИЩЕ at 15.09.2026). Reported in the reconciliation summary, never smoothed and
/// never asserted equal.
/// </summary>
public sealed record GraoOblastDelta(
    string Oblast,
    long SettlementsPermanent,
    long MunicipalitiesPermanent,
    long SettlementsPresent,
    long MunicipalitiesPresent);

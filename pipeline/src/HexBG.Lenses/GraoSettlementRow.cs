namespace HexBG.Lenses;

/// <summary>
/// One settlement row of a t41nm table, with the raw printed name (ГР./С./МАН. prefix included),
/// the prefix itself and the bare name. Counts are raw ints, zeros included — the 0→null
/// mapping happens in the lens builder (missing is null, never zero).
/// </summary>
public sealed record GraoSettlementRow(string RawName, string Prefix, string Name, int Permanent, int Present, int BothSame);

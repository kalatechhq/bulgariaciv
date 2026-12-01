namespace HexBG.Lenses;

/// <summary>A GRAO settlement row that did not resolve to exactly one ЕКАТТЕ unit, as printed (oblast, obshtina, raw row name).</summary>
public sealed record GraoRowRef(string Oblast, string Obshtina, string Settlement);

namespace HexBG.Lenses;

/// <summary>One municipality's population by working-age band (under / at / over working age; over = 65+). Null when the band row is missing.</summary>
public sealed record WorkingAgeEntry(int? Under, int? At, int? Over);

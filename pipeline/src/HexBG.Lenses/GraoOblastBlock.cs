namespace HexBG.Lenses;

/// <summary>One oblast block of a t41ob table: its obshtina rows and the printed oblast total.</summary>
public sealed record GraoOblastBlock(string Oblast, IReadOnlyList<GraoMunicipalityRow> Rows, GraoOblastTotal PrintedTotal);

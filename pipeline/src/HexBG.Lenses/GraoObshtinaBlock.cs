namespace HexBG.Lenses;

/// <summary>One obshtina block of a t41nm table: its settlement rows and the printed obshtina total.</summary>
public sealed record GraoObshtinaBlock(string Oblast, string Obshtina, IReadOnlyList<GraoSettlementRow> Rows, GraoObshtinaTotal PrintedTotal);

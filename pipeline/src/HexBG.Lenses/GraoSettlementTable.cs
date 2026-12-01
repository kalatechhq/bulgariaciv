namespace HexBG.Lenses;

/// <summary>One parsed ГРАО settlement table (t41nm): a snapshot date and one block per obshtina.</summary>
public sealed record GraoSettlementTable(DateOnly SnapshotDate, IReadOnlyList<GraoObshtinaBlock> Blocks);

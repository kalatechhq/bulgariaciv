namespace HexBG.Lenses;

/// <summary>One parsed ГРАО municipality table (t41ob): a snapshot date and one block per oblast.</summary>
public sealed record GraoMunicipalityTable(DateOnly SnapshotDate, IReadOnlyList<GraoOblastBlock> OblastBlocks);

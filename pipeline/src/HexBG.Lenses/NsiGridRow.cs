namespace HexBG.Lenses;

/// <summary>One raw grid row of an NSI XLSX sheet: the 1-based row number and the cells of columns 1..last used.</summary>
public sealed record NsiGridRow(int RowNumber, IReadOnlyList<NsiGridCell> Cells);

namespace HexBG.Lenses;

/// <summary>
/// One raw cell of an NSI XLSX sheet: either a number or a text label, never both. An empty cell
/// or a "-" suppression marker reads as (null, null) / (null, "-"); missing is null, never zero.
/// </summary>
public sealed record NsiGridCell(double? Number, string? Text);

namespace HexBG.Lenses;

/// <summary>
/// One data row of an NSI time-series sheet: the row number, the label in column A, the total in
/// column B and the urban (town) total in column E — all null when the cell is empty or "-".
/// The urban/rural split disambiguates plain names when a sheet also lists "X-град"/"X-селска"
/// rows (e.g. Добрич appears as a rural-only row in the 2015 sheet and an urban-only row in 2025).
/// </summary>
public sealed record NsiSheetRow(int RowNumber, string Name, double? Total, double? Urban);

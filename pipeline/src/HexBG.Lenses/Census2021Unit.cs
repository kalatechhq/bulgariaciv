namespace HexBG.Lenses;

/// <summary>
/// One unit of a Census 2021 theme table: the unit row's own total plus its category rows
/// (indented labels in column A, values in column B), keyed by the normalized category label.
/// </summary>
public sealed record Census2021Unit(
    double? Total,
    IReadOnlyDictionary<string, double?> Categories);

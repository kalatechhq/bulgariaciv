namespace HexBG.Lenses;

/// <summary>
/// One unit of a Census 2021 theme table: the unit row's total (column C) plus its category
/// columns (D on), keyed by the normalized category label (group-prefixed when the column has a
/// group header, e.g. "Мъже 20-24").
/// </summary>
public sealed record Census2021Unit(
    double? Total,
    IReadOnlyDictionary<string, double?> Categories);

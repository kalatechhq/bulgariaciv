namespace HexBG.Lenses;

/// <summary>The hex-level aggregation of a lens: sums of point-referenced settlement values per hex, plus the missing counts. Never area-weighted.</summary>
public sealed record HexAggregation(
    IReadOnlyDictionary<string, double> Values,
    int SettlementsWithValue,
    int SettlementsWithoutValue);

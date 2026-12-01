namespace HexBG.Lenses;

/// <summary>One classified NSI table row, resolved against the spine where applicable.</summary>
public sealed record NsiTerritorialRow(
    NsiRowKind Kind,
    string Name,
    double? Total,
    string? Code,
    string? OblastName,
    WorkingAgeBand? Band = null);

namespace HexBG.Geo;

/// <summary>One spine row: a settlement keyed by its ЕКАТТЕ code, with parent keys and coordinates.
/// Missing values are null, never zero or empty-string stand-ins (docs/METHOD.md).</summary>
public sealed record Settlement(
    string Ekatte,
    string? Name,
    string? NameEn,
    int? Kind,
    int? Category,
    string? Oblast,
    string? OblastName,
    string? Obshtina,
    string? ObshtinaName,
    string? Kmetstvo,
    double? Lon,
    double? Lat,
    string? HexId = null,
    string? Nuts3 = null);

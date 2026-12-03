namespace HexBG.Lenses;

/// <summary>
/// One self-describing lens file for pipeline/out/lenses/ (the schema the web app validates in
/// web/src/lenses.ts): values maps join keys (hex id / shapeID / ЕКАТТЕ) to number|null.
/// </summary>
public sealed record LensDefinition(
    string Id,
    string Level,
    int Year,
    string Palette,
    BilingualText Titles,
    BilingualText Unit,
    string Group,
    IReadOnlyList<string> SourceIds,
    string File,
    IReadOnlyDictionary<string, double?> Values,
    string? Format = null);

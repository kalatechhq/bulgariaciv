namespace HexBG.Geo;

/// <summary>
/// The ЕКАТТЕ spine (join spine for every dataset, docs/METHOD.md): all settlements from the
/// official classifier export, joined with settlement coordinates by ЕКАТТЕ code.
/// Settlements without usable coordinates are kept with null coordinates and listed in
/// <see cref="SpineLoadResult.WithoutCoordinates"/> — never dropped, never estimated.
/// </summary>
public sealed record SpineLoadResult(IReadOnlyList<Settlement> Settlements, IReadOnlyList<string> WithoutCoordinates);

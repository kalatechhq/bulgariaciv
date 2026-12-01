namespace HexBG.Pipeline;

/// <summary>The land-cover lens part of a build: classified hexes plus the area reconciliation.</summary>
/// <param name="HexesClassified">Land hexes with at least one classified raster cell.</param>
/// <param name="HexesNull">Land hexes without classified raster cells (null shares — missing is null, never zero).</param>
/// <param name="RasterCountryAreaKm2">Raster-derived country area (EPSG:3035 cell centres inside ADM0, cell area each).</param>
/// <param name="HexLandAreaKm2">Sum of the land-hex areas, exact in the LAEA-Bulgaria plane.</param>
/// <param name="DifferenceKm2">Absolute difference of the two areas.</param>
/// <param name="ToleranceKm2">The stated tolerance the build enforced.</param>
public sealed record LandCoverSummary(
    int HexesClassified,
    int HexesNull,
    double RasterCountryAreaKm2,
    double HexLandAreaKm2,
    double DifferenceKm2,
    double ToleranceKm2);

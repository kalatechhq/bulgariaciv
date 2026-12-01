namespace HexBG.Geo;

/// <summary>The area reconciliation of one land-cover build: raster-derived country area vs the sum of the land-hex areas.</summary>
/// <param name="RasterCountryAreaKm2">Country area from raster cells whose centre is inside the ADM0 polygon in EPSG:3035 (cell area each).</param>
/// <param name="HexLandAreaKm2">Sum of the land-hex polygon areas, exact in the LAEA-Bulgaria plane.</param>
/// <param name="DifferenceKm2">Absolute difference of the two areas.</param>
/// <param name="ToleranceKm2">The stated tolerance; the build fails when the difference exceeds it.</param>
public sealed record LandCoverReconciliation(double RasterCountryAreaKm2, double HexLandAreaKm2, double DifferenceKm2, double ToleranceKm2)
{
    /// <summary>Gets a value indicating whether the difference is within the stated tolerance.</summary>
    public bool WithinTolerance => this.DifferenceKm2 <= this.ToleranceKm2;
}

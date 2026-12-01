using NetTopologySuite.Geometries;

using NetTopologySuite.Geometries.Prepared;

namespace HexBG.Geo;

/// <summary>
/// The land-cover lens (issue #7): zonal statistics of the CORINE Land Cover 2024
/// raster over every land hex. Hex values are sums of raster cells whose centre
/// lies inside the hex polygon in EPSG:3035 — direct measurements, no areal
/// interpolation. A hex with zero classified cells gets null shares.
/// </summary>
public static class LandCoverLens
{
    /// <summary>Relative tolerance of the area reconciliation: 2% of the larger of the two areas (docs/METHOD.md).</summary>
    public const double ReconciliationToleranceFraction = 0.02;

    /// <summary>
    /// Computes the per-hex class shares and the area reconciliation, and fails the
    /// build when the reconciliation is out of tolerance.
    /// </summary>
    /// <param name="raster">The open CORINE raster (EPSG:3035).</param>
    /// <param name="landHexes">The land hexes (polygons in the LAEA-Bulgaria plane).</param>
    /// <param name="countryWgs84">The ADM0 country polygon in WGS84.</param>
    /// <returns>The per-hex shares and the reconciliation summary.</returns>
    public static LandCoverResult Compute(ClcRaster raster, IReadOnlyList<HexCell> landHexes, Geometry countryWgs84)
    {
        var country3035 = Epsg3035Projection.Project(countryWgs84);
        var preparedCountry = PreparedGeometryFactory.Prepare(country3035);

        var rasterCountryAreaKm2 = RasterAreaInsideCountry(raster, preparedCountry) / 1e6;
        var hexLandAreaKm2 = landHexes.Sum(h => h.Polygon.Area) / 1e6;
        var reconciliation = new LandCoverReconciliation(
            rasterCountryAreaKm2,
            hexLandAreaKm2,
            Math.Abs(rasterCountryAreaKm2 - hexLandAreaKm2),
            ReconciliationToleranceFraction * Math.Max(rasterCountryAreaKm2, hexLandAreaKm2));
        CheckReconciliation(reconciliation);

        var hexes = new List<HexLandCover>(landHexes.Count);
        foreach (var hex in landHexes)
        {
            var hex3035 = Epsg3035Projection.Project(BulgariaProjection.Unproject(hex.Polygon));
            hexes.Add(new HexLandCover(hex.Id, ClassSharesForPolygon(raster, hex3035)));
        }

        return new LandCoverResult(hexes, reconciliation);
    }

    /// <summary>
    /// Class shares for one polygon given in EPSG:3035: the fraction of classified
    /// raster cells (cell centre inside the polygon, value not nodata) per CLC class
    /// code. Null when the polygon covers no classified cell.
    /// </summary>
    /// <param name="raster">The open CORINE raster.</param>
    /// <param name="polygonEpsg3035">The zone polygon in EPSG:3035.</param>
    /// <returns>Class code to share, or null.</returns>
    public static IReadOnlyDictionary<int, double>? ClassSharesForPolygon(ClcRaster raster, Geometry polygonEpsg3035)
    {
        var window = raster.WindowForEnvelope(polygonEpsg3035.EnvelopeInternal);
        if (window.XSize == 0 || window.YSize == 0)
        {
            return null;
        }

        var values = raster.ReadWindow(window.XOff, window.YOff, window.XSize, window.YSize);
        var prepared = PreparedGeometryFactory.Prepare(polygonEpsg3035);
        var gf = polygonEpsg3035.Factory;
        var counts = new Dictionary<int, int>();
        var total = 0;
        for (var row = 0; row < window.YSize; row++)
        {
            for (var col = 0; col < window.XSize; col++)
            {
                var value = values[(row * window.XSize) + col];
                if (raster.HasNoDataValue && value == raster.NoDataValue)
                {
                    continue;
                }

                if (!prepared.Covers(gf.CreatePoint(raster.CellCenter(window.XOff + col, window.YOff + row))))
                {
                    continue;
                }

                counts[value] = counts.TryGetValue(value, out var count) ? count + 1 : 1;
                total++;
            }
        }

        return total == 0 ? null : counts.ToDictionary(kv => kv.Key, kv => (double)kv.Value / total);
    }

    /// <summary>
    /// The raster-derived country area: every raster cell (nodata included — this
    /// measures the polygon's area at cell resolution) whose centre lies inside the
    /// country polygon in EPSG:3035, times the cell area.
    /// </summary>
    /// <param name="raster">The open CORINE raster.</param>
    /// <param name="preparedCountry3035">The prepared ADM0 country polygon in EPSG:3035.</param>
    /// <returns>The country area in square metres.</returns>
    public static double RasterAreaInsideCountry(ClcRaster raster, IPreparedGeometry preparedCountry3035)
    {
        var geometry = preparedCountry3035.Geometry;
        var window = raster.WindowForEnvelope(geometry.EnvelopeInternal);
        if (window.XSize == 0 || window.YSize == 0)
        {
            return 0.0;
        }

        var gf = geometry.Factory;
        long cells = 0;
        for (var row = 0; row < window.YSize; row++)
        {
            for (var col = 0; col < window.XSize; col++)
            {
                if (preparedCountry3035.Covers(gf.CreatePoint(raster.CellCenter(window.XOff + col, window.YOff + row))))
                {
                    cells++;
                }
            }
        }

        return cells * raster.CellAreaSquareMeters;
    }

    /// <summary>Throws when the reconciliation is out of tolerance — the build fails (docs/METHOD.md).</summary>
    /// <param name="reconciliation">The reconciliation summary.</param>
    public static void CheckReconciliation(LandCoverReconciliation reconciliation)
    {
        if (!reconciliation.WithinTolerance)
        {
            throw new InvalidDataException(
                $"Land-cover area reconciliation out of tolerance: raster country area {reconciliation.RasterCountryAreaKm2:F1} km2 vs " +
                $"land-hex area {reconciliation.HexLandAreaKm2:F1} km2, diff {reconciliation.DifferenceKm2:F1} km2 exceeds tolerance " +
                $"{reconciliation.ToleranceKm2:F1} km2 ({ReconciliationToleranceFraction:P0} of the larger area — docs/METHOD.md)");
        }
    }
}

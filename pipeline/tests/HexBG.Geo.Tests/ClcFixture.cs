using OSGeo.GDAL;

namespace HexBG.Geo.Tests;

/// <summary>Builds small synthetic CORINE-like GeoTIFF fixtures with GDAL in a temp dir.</summary>
internal static class ClcFixture
{
    public const double CellSizeMeters = 100.0;
    public const int NoDataCode = 0;

    /// <summary>Writes a UInt16 single-band GeoTIFF and runs <paramref name="body"/> with its path.</summary>
    public static T WithGeoTiff<T>(double originX, double originY, int cols, int rows, Func<int, int, int> valueAt, Func<string, T> body, string? projectionWkt = null)
    {
        var dir = Path.Combine(Path.GetTempPath(), "hexbg-clc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "clc-fixture.tif");
            CreateGeoTiff(path, originX, originY, cols, rows, valueAt, projectionWkt);
            return body(path);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    public static void CreateGeoTiff(string path, double originX, double originY, int cols, int rows, Func<int, int, int> valueAt, string? projectionWkt = null)
    {
        ClcRaster.EnsureRegistered();
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        var driver = Gdal.GetDriverByName("GTiff");
        using var dataset = driver.Create(path, cols, rows, 1, DataType.GDT_UInt16, null);
        dataset.SetGeoTransform(new[] { originX, CellSizeMeters, 0, originY, 0, -CellSizeMeters });
        dataset.SetProjection(projectionWkt ?? Epsg3035Projection.Wkt);
        var band = dataset.GetRasterBand(1);
        band.SetNoDataValue(NoDataCode);
        var buffer = new int[cols * rows];
        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                buffer[(row * cols) + col] = valueAt(col, row);
            }
        }

        band.WriteRaster(0, 0, cols, rows, buffer, cols, rows, 0, 0);
        band.FlushCache();
    }
}

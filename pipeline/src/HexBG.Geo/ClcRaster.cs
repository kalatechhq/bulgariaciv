using System.Globalization;

using NetTopologySuite.Geometries;

using OSGeo.GDAL;

namespace HexBG.Geo;

/// <summary>
/// The CORINE Land Cover accounting raster (issue #7): a single-band GeoTIFF in
/// EPSG:3035 with square 100 m cells, opened with GDAL. Pixel values are CLC class
/// codes; the band nodata value marks unclassified cells. Reads pixel windows
/// clipped to an EPSG:3035 envelope (the national bbox).
/// </summary>
public sealed class ClcRaster : IDisposable
{
    private static readonly Lazy<bool> GdalRegistered = new(RegisterGdal);

    private readonly Dataset dataset;
    private readonly Band band;
    private readonly double[] geoTransform;
    private readonly double noDataValue;
    private readonly bool hasNoDataValue;

    private ClcRaster(Dataset dataset, Band band, double[] geoTransform, double noDataValue, bool hasNoDataValue)
    {
        this.dataset = dataset;
        this.band = band;
        this.geoTransform = geoTransform;
        this.noDataValue = noDataValue;
        this.hasNoDataValue = hasNoDataValue;
    }

    public static int EpsgCode => Epsg3035Projection.EpsgCode;

    public int RasterXSize => this.dataset.RasterXSize;

    public int RasterYSize => this.dataset.RasterYSize;

    public string ProjectionWkt => this.dataset.GetProjectionRef();

    public double[] GeoTransform => (double[])this.geoTransform.Clone();

    public double CellWidthMeters => this.geoTransform[1];

    public double CellHeightMeters => -this.geoTransform[5];

    public double CellAreaSquareMeters => this.CellWidthMeters * this.CellHeightMeters;

    public double NoDataValue => this.noDataValue;

    public bool HasNoDataValue => this.hasNoDataValue;

    /// <summary>GDAL driver/PROJ initialisation, done in exactly this one place.</summary>
    public static void EnsureRegistered() => _ = GdalRegistered.Value;

    public static ClcRaster Open(string path)
    {
        EnsureRegistered();
        var dataset = Gdal.Open(path, Access.GA_ReadOnly)
            ?? throw new InvalidDataException($"GDAL cannot open '{path}' as a raster");
        try
        {
            var band = dataset.GetRasterBand(1);
            var gt = new double[6];
            dataset.GetGeoTransform(gt);
            if (gt[1] == 0.0 || gt[5] == 0.0)
            {
                throw new InvalidDataException($"'{path}' has no usable geotransform");
            }

            if (gt[2] != 0.0 || gt[4] != 0.0)
            {
                throw new InvalidDataException($"'{path}' is rotated; only north-up rasters are supported");
            }

            if (Math.Abs(gt[1]) != Math.Abs(gt[5]))
            {
                throw new InvalidDataException($"'{path}' has non-square cells ({gt[1]} x {gt[5]})");
            }

            var authorityCode = dataset.GetSpatialRef()?.GetAuthorityCode(null);
            if (authorityCode != Epsg3035Projection.EpsgCode.ToString(CultureInfo.InvariantCulture))
            {
                throw new InvalidDataException($"'{path}' is {authorityCode ?? "not georeferenced"}; expected EPSG:{Epsg3035Projection.EpsgCode}");
            }

            band.GetNoDataValue(out var noData, out var hasNoData);
            return new ClcRaster(dataset, band, gt, noData, hasNoData == 1);
        }
        catch
        {
            dataset.Dispose();
            throw;
        }
    }

    /// <summary>The centre of pixel (col, row) in EPSG:3035.</summary>
    /// <param name="col">The zero-based column.</param>
    /// <param name="row">The zero-based row.</param>
    /// <returns>The cell centre coordinate in EPSG:3035 metres.</returns>
    public Coordinate CellCenter(int col, int row) =>
        new(this.geoTransform[0] + ((col + 0.5) * this.geoTransform[1]), this.geoTransform[3] + ((row + 0.5) * this.geoTransform[5]));

    /// <summary>The pixel window covering an EPSG:3035 envelope, clamped to the raster bounds (zero size when disjoint).</summary>
    /// <param name="envelope">The EPSG:3035 envelope to cover.</param>
    /// <returns>The (XOff, YOff, XSize, YSize) pixel window.</returns>
    public (int XOff, int YOff, int XSize, int YSize) WindowForEnvelope(Envelope envelope)
    {
        var gt = this.geoTransform;
        var xOff = Clamp((int)Math.Floor((envelope.MinX - gt[0]) / gt[1]), 0, this.RasterXSize);
        var xEnd = Clamp((int)Math.Ceiling((envelope.MaxX - gt[0]) / gt[1]), 0, this.RasterXSize);
        var yOff = Clamp((int)Math.Floor((envelope.MaxY - gt[3]) / gt[5]), 0, this.RasterYSize); // gt[5] < 0
        var yEnd = Clamp((int)Math.Ceiling((envelope.MinY - gt[3]) / gt[5]), 0, this.RasterYSize);
        return (xOff, yOff, Math.Max(0, xEnd - xOff), Math.Max(0, yEnd - yOff));
    }

    /// <summary>Reads band 1 of a pixel window as CLC class codes (converted to Int32).</summary>
    /// <param name="xOff">The zero-based column offset.</param>
    /// <param name="yOff">The zero-based row offset.</param>
    /// <param name="xSize">The window width in pixels.</param>
    /// <param name="ySize">The window height in pixels.</param>
    /// <returns>The class codes, row-major, <paramref name="xSize"/> * <paramref name="ySize"/> long.</returns>
    public int[] ReadWindow(int xOff, int yOff, int xSize, int ySize)
    {
        var buffer = new int[xSize * ySize];
        this.band.ReadRaster(xOff, yOff, xSize, ySize, buffer, xSize, ySize, 0, 0);
        return buffer;
    }

    public void Dispose()
    {
        this.band.Dispose();
        this.dataset.Dispose();
    }

    private static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);

    private static bool RegisterGdal()
    {
        // the MaxRev.Gdal.Universal native runtime ships proj.db under runtimes/<rid>/native/...;
        // point PROJ at it explicitly (proj.db is architecture-independent data)
        var projDb = Directory.GetFiles(AppContext.BaseDirectory, "proj.db", SearchOption.AllDirectories).FirstOrDefault();
        if (projDb is not null)
        {
            var projDir = Path.GetDirectoryName(projDb)!;
            Gdal.SetConfigOption("PROJ_LIB", projDir);
            Gdal.SetConfigOption("PROJ_DATA", projDir);
        }

        Gdal.AllRegister();
        return true;
    }
}

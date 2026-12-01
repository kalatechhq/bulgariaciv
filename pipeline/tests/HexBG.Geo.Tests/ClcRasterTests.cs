using HexBG.Geo;

using NetTopologySuite.Geometries;

using Xunit;

namespace HexBG.Geo.Tests;

public class ClcRasterTests
{
    private const double OriginX = 4000000.0;
    private const double OriginY = 3000000.0;

    [Fact]
    public void Open_FixtureGeoTiff_ExposesEpsg3035SquareCellsAndNoData()
    {
        ClcFixture.WithGeoTiff(OriginX, OriginY, 40, 30, ValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            Assert.Equal(3035, ClcRaster.EpsgCode);
            Assert.Equal(40, raster.RasterXSize);
            Assert.Equal(30, raster.RasterYSize);
            Assert.Equal(100.0, raster.CellWidthMeters);
            Assert.Equal(100.0, raster.CellHeightMeters);
            Assert.Equal(10000.0, raster.CellAreaSquareMeters);
            Assert.True(raster.HasNoDataValue);
            Assert.Equal(0.0, raster.NoDataValue);
            return 0;
        });
    }

    [Fact]
    public void ReadWindow_Fixture_ReturnsWrittenClassCodesAndCellCentersAreAtCellMiddles()
    {
        ClcFixture.WithGeoTiff(OriginX, OriginY, 40, 30, ValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            var left = raster.ReadWindow(5, 5, 10, 5);
            Assert.Equal(50, left.Length);
            Assert.All(left, v => Assert.Equal(111, v));

            var right = raster.ReadWindow(25, 10, 10, 5);
            Assert.All(right, v => Assert.Equal(211, v));

            var nodata = raster.ReadWindow(30, 0, 5, 5);
            Assert.All(nodata, v => Assert.Equal(ClcFixture.NoDataCode, v));

            var center = raster.CellCenter(0, 0);
            Assert.Equal(OriginX + 50.0, center.X);
            Assert.Equal(OriginY - 50.0, center.Y);
            return 0;
        });
    }

    [Fact]
    public void WindowForEnvelope_EnvelopeInsideRaster_MapsToPixelWindowAndClampsAtRasterEdges()
    {
        ClcFixture.WithGeoTiff(OriginX, OriginY, 40, 30, ValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            var inside = raster.WindowForEnvelope(new Envelope(4000500, 4001500, 2998500, 2999500));
            Assert.Equal((5, 5, 10, 10), inside);

            var beyond = raster.WindowForEnvelope(new Envelope(3999000, 4005000, 2995000, 3005000));
            Assert.Equal((0, 0, 40, 30), beyond);

            var outside = raster.WindowForEnvelope(new Envelope(5000000, 5001000, 1000000, 1001000));
            Assert.Equal(0, outside.XSize);
            Assert.Equal(0, outside.YSize);
            return 0;
        });
    }

    [Fact]
    public void Open_NonEpsg3035Raster_ThrowsInvalidDataException()
    {
        const string wgs84 = """
            GEOGCS["WGS 84",
              DATUM["WGS_1984", SPHEROID["WGS 84", 6378137, 298.257223563]],
              PRIMEM["Greenwich", 0], UNIT["degree", 0.0174532925199433]]
            """;
        ClcFixture.WithGeoTiff(
            23.0,
            42.0,
            10,
            10,
            (_, _) => 111,
            path =>
            {
                Assert.Throws<InvalidDataException>(() => ClcRaster.Open(path));
                return 0;
            },
            projectionWkt: wgs84);
    }

    // class pattern: columns < 20 are class 111, a nodata block sits at rows < 5 and columns >= 30, the rest is 211
    private static int ValueAt(int col, int row) =>
        col < 20 ? 111 : row < 5 && col >= 30 ? ClcFixture.NoDataCode : 211;
}

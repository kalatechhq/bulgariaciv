using HexBG.Geo;

using NetTopologySuite.Geometries;

using Xunit;

namespace HexBG.Geo.Tests;

public class LandCoverLensTests
{
    private static readonly GeometryFactory Gf = new();

    [Fact]
    public void ClassSharesForPolygon_AlignedSquareAcrossClassBoundary_ReturnsExactHalves()
    {
        ClcFixture.WithGeoTiff(4000000, 3000000, 40, 30, SmallValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            // covers exactly cells cols 19-20, rows 10-11: two 111 and two 211
            var shares = LandCoverLens.ClassSharesForPolygon(raster, Square(4001900, 2998800, 4002100, 2999000));

            Assert.NotNull(shares);
            Assert.Equal(2, shares.Count);
            Assert.Equal(0.5, shares[111], precision: 12);
            Assert.Equal(0.5, shares[211], precision: 12);
            return 0;
        });
    }

    [Fact]
    public void ClassSharesForPolygon_SquareFullyOverNodata_ReturnsNull()
    {
        ClcFixture.WithGeoTiff(4000000, 3000000, 40, 30, SmallValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            // covers exactly cells cols 30-31, rows 0-1: all nodata
            var shares = LandCoverLens.ClassSharesForPolygon(raster, Square(4003000, 2999800, 4003200, 3000000));

            Assert.Null(shares);
            return 0;
        });
    }

    [Fact]
    public void ClassSharesForPolygon_MixedNodataAndClass_SharesAreOverClassifiedCellsOnly()
    {
        ClcFixture.WithGeoTiff(4000000, 3000000, 40, 30, SmallValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            // covers cells cols 28-31, rows 0-1: four 211 classified, four nodata
            var shares = LandCoverLens.ClassSharesForPolygon(raster, Square(4002800, 2999800, 4003200, 3000000));

            Assert.NotNull(shares);
            Assert.Single(shares);
            Assert.Equal(1.0, shares[211], precision: 12);
            return 0;
        });
    }

    [Fact]
    public void ClassSharesForPolygon_PolygonOutsideRaster_ReturnsNull()
    {
        ClcFixture.WithGeoTiff(4000000, 3000000, 40, 30, SmallValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            Assert.Null(LandCoverLens.ClassSharesForPolygon(raster, Square(5000000, 1000000, 5000200, 1000200)));
            return 0;
        });
    }

    [Fact]
    public void ClassSharesForPolygon_LargePolygon_SharesAreExactAndSumToOne()
    {
        ClcFixture.WithGeoTiff(4000000, 3000000, 40, 30, SmallValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);

            // cols 0-29, all rows: 600 cells of 111, 300 of 211
            var shares = LandCoverLens.ClassSharesForPolygon(raster, Square(4000000, 2997000, 4003000, 3000000));

            Assert.NotNull(shares);
            Assert.Equal(2.0 / 3.0, shares[111], precision: 12);
            Assert.Equal(1.0 / 3.0, shares[211], precision: 12);
            Assert.Equal(1.0, shares.Values.Sum(), precision: 12);
            return 0;
        });
    }

    [Fact]
    public void Compute_FixtureCountryAndGrid_ClassifiesLandHexesAndReconcilesAreas()
    {
        var (countryWgs84, landHexes, env) = BuildFixtureCountry();
        var fixture = FixtureRasterSpec(env);

        ClcFixture.WithGeoTiff(fixture.OriginX, fixture.OriginY, fixture.Cols, fixture.Rows, fixture.ValueAt, path =>
        {
            using var raster = ClcRaster.Open(path);
            var result = LandCoverLens.Compute(raster, landHexes, countryWgs84);

            Assert.Equal(landHexes.Count, result.Hexes.Count);

            // reconciliation: raster cell centres inside the country vs the exact land-hex areas
            Assert.True(result.Reconciliation.WithinTolerance);
            Assert.True(
                Math.Abs(result.Reconciliation.RasterCountryAreaKm2 - result.Reconciliation.HexLandAreaKm2) / result.Reconciliation.HexLandAreaKm2 < 0.01,
                $"raster {result.Reconciliation.RasterCountryAreaKm2} vs hex {result.Reconciliation.HexLandAreaKm2}");

            // every classified hex: shares sum to exactly 1
            Assert.All(result.Hexes.Where(h => h.ClassShares is not null), h =>
                Assert.Equal(1.0, h.ClassShares!.Values.Sum(), precision: 9));

            // hexes fully inside the nodata block: null shares, null dominant (missing is null, never zero)
            var nullHexes = result.Hexes.Where(h => h.ClassShares is null).ToList();
            Assert.NotEmpty(nullHexes);
            Assert.All(nullHexes, h => Assert.Null(h.DominantClassCode));

            // a hex fully left of the class boundary is exactly class 111
            var leftHex = result.Hexes.First(h => h.ClassShares is { Count: 1 } && h.ClassShares.ContainsKey(111));
            Assert.Equal(1.0, leftHex.ClassShares![111], precision: 12);
            Assert.Equal(111, leftHex.DominantClassCode);
            return 0;
        });
    }

    [Fact]
    public void Compute_RasterCoversOnlyACornerOfTheCountry_ThrowsInvalidDataException()
    {
        var (countryWgs84, landHexes, env) = BuildFixtureCountry();
        var originX = Math.Floor(env.MinX / 100.0) * 100.0;
        var originY = Math.Ceiling(env.MaxY / 100.0) * 100.0;

        ClcFixture.WithGeoTiff(originX, originY, 40, 30, (_, _) => 111, path =>
        {
            using var raster = ClcRaster.Open(path);
            var ex = Assert.Throws<InvalidDataException>(() => LandCoverLens.Compute(raster, landHexes, countryWgs84));
            Assert.Contains("reconciliation", ex.Message);
            return 0;
        });
    }

    [Fact]
    public void CheckReconciliation_ExactAreas_DoesNotThrow()
    {
        LandCoverLens.CheckReconciliation(new LandCoverReconciliation(1000.0, 1000.0, 0.0, 20.0));
    }

    [Fact]
    public void CheckReconciliation_DiffBeyondTolerance_ThrowsInvalidDataException()
    {
        var reconciliation = new LandCoverReconciliation(1000.0, 1100.0, 100.0, 20.0);
        Assert.Throws<InvalidDataException>(() => LandCoverLens.CheckReconciliation(reconciliation));
    }

    // small 40x30 fixture raster: cols < 20 are 111, rows < 5 with col >= 30 are nodata, the rest 211
    private static int SmallValueAt(int col, int row) =>
        col < 20 ? 111 : row < 5 && col >= 30 ? ClcFixture.NoDataCode : 211;

    // a 120x90 km "country" in the LAEA-Bulgaria plane; the country polygon is the union of the land hexes
    private static (Geometry CountryWgs84, IReadOnlyList<HexCell> LandHexes, Envelope Env3035) BuildFixtureCountry()
    {
        var bounds = new Envelope(-60000, 60000, -45000, 45000);
        var all = HexGrid.Generate(bounds);
        var countryLaea = Square(-60000, -45000, 60000, 45000);
        var landHexes = HexGrid.Land(all, countryLaea);
        var countryWgs84 = BulgariaProjection.Unproject(landHexes.Select(h => (Geometry)h.Polygon).Aggregate((a, b) => a.Union(b)));
        var env = Epsg3035Projection.Project(countryWgs84).EnvelopeInternal;
        return (countryWgs84, landHexes, env);
    }

    // a raster covering the whole fixture country: class 111 west of centre, 211 east, a 40x40 km nodata block
    private static (double OriginX, double OriginY, int Cols, int Rows, Func<int, int, int> ValueAt) FixtureRasterSpec(Envelope env)
    {
        const double margin = 200.0;
        var originX = Math.Floor((env.MinX - margin) / 100.0) * 100.0;
        var originY = Math.Ceiling((env.MaxY + margin) / 100.0) * 100.0;
        var cols = (int)Math.Ceiling((env.MaxX + margin - originX) / 100.0);
        var rows = (int)Math.Ceiling((originY - (env.MinY - margin)) / 100.0);
        var midX = (env.MinX + env.MaxX) / 2.0;
        var blockMinX = env.Centre.X + 10000;
        var blockMinY = env.Centre.Y - 20000;
        const double blockSize = 40000;
        return (originX, originY, cols, rows, (col, row) =>
        {
            var cx = originX + ((col + 0.5) * 100.0);
            var cy = originY - ((row + 0.5) * 100.0);
            if (cx >= blockMinX && cx < blockMinX + blockSize && cy >= blockMinY && cy < blockMinY + blockSize)
            {
                return ClcFixture.NoDataCode;
            }

            return cx < midX ? 111 : 211;
        });
    }

    private static Polygon Square(double minX, double minY, double maxX, double maxY) =>
        Gf.CreatePolygon(Gf.CreateLinearRing(new[]
        {
            new Coordinate(minX, minY), new Coordinate(maxX, minY), new Coordinate(maxX, maxY),
            new Coordinate(minX, maxY), new Coordinate(minX, minY),
        }));
}

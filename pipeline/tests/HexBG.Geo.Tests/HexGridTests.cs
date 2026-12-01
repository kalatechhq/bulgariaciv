using HexBG.Geo;
using NetTopologySuite.Geometries;
using Xunit;

namespace HexBG.Geo.Tests;

public class HexGridTests
{
    private static readonly GeometryFactory Gf = new();

    private static Geometry Square(double minX, double minY, double maxX, double maxY) =>
        Gf.CreatePolygon(Gf.CreateLinearRing(new[]
        {
            new Coordinate(minX, minY), new Coordinate(maxX, minY), new Coordinate(maxX, maxY),
            new Coordinate(minX, maxY), new Coordinate(minX, minY),
        }));

    private static Envelope Bounds(double minX, double minY, double maxX, double maxY) =>
        new(minX, maxX, minY, maxY);

    [Fact]
    public void Projection_is_LAEA_centred_on_Bulgaria_and_roundtrips()
    {
        Assert.Equal("Lambert_Azimuthal_Equal_Area", BulgariaProjection.CoordinateSystem.Projection.Name);

        var centre = BulgariaProjection.Forward(BulgariaProjection.LongitudeOfCenter, BulgariaProjection.LatitudeOfCenter);
        Assert.Equal(0.0, centre.X, precision: 6);
        Assert.Equal(0.0, centre.Y, precision: 6);

        var sofia = BulgariaProjection.Forward(23.3219, 42.6977);
        var back = BulgariaProjection.Inverse(sofia.X, sofia.Y);
        Assert.Equal(23.3219, back.X, precision: 6);
        Assert.Equal(42.6977, back.Y, precision: 6);
    }

    [Fact]
    public void Hexagons_are_12_5_km_corner_to_corner_with_area_about_101_5_km2()
    {
        Assert.Equal(6250.0, HexGrid.Circumradius);
        var cells = HexGrid.Generate(Bounds(0, 0, 100_000, 100_000));

        Assert.NotEmpty(cells);
        foreach (var cell in cells)
        {
            Assert.Equal(HexGrid.AreaSquareMeters, cell.Polygon.Area, precision: 1); // exact in the projected plane
            Assert.Equal(101.5, cell.Polygon.Area / 1e6, precision: 1); // ~101.5 km²
            Assert.Equal(2.0 * HexGrid.Circumradius, cell.Polygon.EnvelopeInternal.Height, precision: 6); // corner to corner
        }
    }

    [Fact]
    public void Grid_is_deterministic_same_input_same_grid()
    {
        var bounds = Bounds(-60_000, -45_000, 60_000, 45_000);
        var country = Square(-60_000, -45_000, 60_000, 45_000);
        var first = HexGrid.Generate(bounds);
        var second = HexGrid.Generate(bounds);

        Assert.Equal(first.Count, second.Count);
        Assert.Equal(first.Select(c => c.Id), second.Select(c => c.Id));
        Assert.Equal(first.Select(c => (c.Center.X, c.Center.Y)), second.Select(c => (c.Center.X, c.Center.Y)));
        Assert.Equal(first.Select(c => c.Polygon.Area), second.Select(c => c.Polygon.Area));
    }

    [Fact]
    public void Land_hexes_are_exactly_the_hexes_whose_centre_is_inside_the_country()
    {
        var bounds = Bounds(0, 0, 60_000, 45_000);
        var all = HexGrid.Generate(bounds);
        var oneHex = all[3].Polygon; // a single hexagon as the country mask
        var land = HexGrid.Land(all, oneHex);

        var expected = all.Where(c => oneHex.Covers(Gf.CreatePoint(c.Center))).Select(c => c.Id).ToList();
        Assert.Single(land);
        Assert.Equal(expected, land.Select(c => c.Id).ToList());
    }

    [Fact]
    public void Every_point_inside_the_grid_is_in_exactly_one_hex_and_outside_points_get_none()
    {
        var bounds = Bounds(-60_000, -45_000, 60_000, 45_000);
        var cells = HexGrid.Generate(bounds);
        var index = new HexIndex(cells);

        foreach (var cell in cells)
            Assert.Equal(cell.Id, index.Find(cell.Center)?.Id);

        // points outside the grid bounds get no hex (counted as unassigned, never forced)
        Assert.Null(index.Find(new Coordinate(bounds.MaxX + 100_000, bounds.MaxY + 100_000)));
    }

    [Fact]
    public void Settlement_to_hex_assignment_gives_every_coordinate_bearing_settlement_exactly_one_hex()
    {
        // country: a square around the projection centre, in the projected plane
        var country = Square(-60_000, -45_000, 60_000, 45_000);
        var cells = HexGrid.Generate(country.EnvelopeInternal);
        var index = new HexIndex(cells);

        var points = new[]
        {
            BulgariaProjection.Inverse(10_000, 5_000),   // WGS84 near the centre
            BulgariaProjection.Inverse(-59_000, -44_000),
            BulgariaProjection.Inverse(59_500, 44_500),
        };
        var assigned = points.Select(p => index.Find(BulgariaProjection.Forward(p.X, p.Y))).ToList();

        // each coordinate-bearing settlement got exactly one hex (no null, no double count)
        Assert.All(assigned, c => Assert.NotNull(c));
        Assert.Equal(points.Length, assigned.Count(c => c is not null));
    }
}

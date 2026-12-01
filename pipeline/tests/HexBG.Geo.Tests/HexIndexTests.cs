using HexBG.Geo;
using NetTopologySuite.Geometries;
using Xunit;

namespace HexBG.Geo.Tests;

public class HexIndexTests
{
    private static readonly GeometryFactory Gf = new();

    [Fact]
    public void Find_PointInsideGrid_ReturnsExactlyOneHexAndNullOutside()
    {
        var bounds = Bounds(-60_000, -45_000, 60_000, 45_000);
        var cells = HexGrid.Generate(bounds);
        var index = new HexIndex(cells);

        foreach (var cell in cells)
        {
            Assert.Equal(cell.Id, index.Find(cell.Center)?.Id);
        }

        // points outside the grid bounds get no hex (counted as unassigned, never forced)
        Assert.Null(index.Find(new Coordinate(bounds.MaxX + 100_000, bounds.MaxY + 100_000)));
    }

    [Fact]
    public void Find_CoordinateBearingPoints_AssignsExactlyOneHexEach()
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

    private static Polygon Square(double minX, double minY, double maxX, double maxY) =>
        Gf.CreatePolygon(Gf.CreateLinearRing(new[]
        {
            new Coordinate(minX, minY), new Coordinate(maxX, minY), new Coordinate(maxX, maxY),
            new Coordinate(minX, maxY), new Coordinate(minX, minY),
        }));

    private static Envelope Bounds(double minX, double minY, double maxX, double maxY) =>
        new(minX, maxX, minY, maxY);
}

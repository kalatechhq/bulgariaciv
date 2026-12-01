using HexBG.Geo;
using NetTopologySuite.Geometries;
using Xunit;

namespace HexBG.Geo.Tests;

public class HexGridTests
{
    private static readonly GeometryFactory Gf = new();

    [Fact]
    public void Generate_Bounds_ReturnsHexagonsWithExpectedCornerToCornerAndArea()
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
    public void Generate_SameBoundsTwice_ProducesIdenticalGrid()
    {
        var bounds = Bounds(-60_000, -45_000, 60_000, 45_000);
        var first = HexGrid.Generate(bounds);
        var second = HexGrid.Generate(bounds);

        Assert.Equal(first.Count, second.Count);
        Assert.Equal(first.Select(c => c.Id), second.Select(c => c.Id));
        Assert.Equal(first.Select(c => (c.Center.X, c.Center.Y)), second.Select(c => (c.Center.X, c.Center.Y)));
        Assert.Equal(first.Select(c => c.Polygon.Area), second.Select(c => c.Polygon.Area));
    }

    [Fact]
    public void Land_Cells_KeepsExactlyTheCentresInsideTheCountry()
    {
        var bounds = Bounds(0, 0, 60_000, 45_000);
        var all = HexGrid.Generate(bounds);
        var oneHex = all[3].Polygon; // a single hexagon as the country mask
        var land = HexGrid.Land(all, oneHex);

        var expected = all.Where(c => oneHex.Covers(Gf.CreatePoint(c.Center))).Select(c => c.Id).ToList();
        Assert.Single(land);
        Assert.Equal(expected, land.Select(c => c.Id).ToList());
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

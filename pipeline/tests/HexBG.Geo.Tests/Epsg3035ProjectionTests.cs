using HexBG.Geo;

using NetTopologySuite.Geometries;

using Xunit;

namespace HexBG.Geo.Tests;

public class Epsg3035ProjectionTests
{
    [Fact]
    public void Forward_BulgariaCentre_ProjectsToKnownEpsg3035CoordinateAndInverseRoundtrips()
    {
        Assert.Equal("ETRS89-extended / LAEA Europe", Epsg3035Projection.CoordinateSystem.Name);

        var centre = Epsg3035Projection.Forward(25.5, 42.7);
        Assert.True(Math.Abs(centre.X - 5584771.21) < 1.0, $"x={centre.X}");
        Assert.True(Math.Abs(centre.Y - 2307952.83) < 1.0, $"y={centre.Y}");

        var back = Epsg3035Projection.Inverse(centre.X, centre.Y);
        Assert.Equal(25.5, back.X, precision: 6);
        Assert.Equal(42.7, back.Y, precision: 6);
    }

    [Fact]
    public void Project_Wgs84Polygon_ProjectsEveryShellCoordinate()
    {
        var gf = new GeometryFactory();
        var ring = gf.CreateLinearRing(new[]
        {
            new Coordinate(23.0, 42.0), new Coordinate(24.0, 42.0), new Coordinate(24.0, 43.0),
            new Coordinate(23.0, 43.0), new Coordinate(23.0, 42.0),
        });
        var polygon = gf.CreatePolygon(ring);

        var projected = (Polygon)Epsg3035Projection.Project(polygon);

        for (var i = 0; i < ring.NumPoints; i++)
        {
            var expected = Epsg3035Projection.Forward(ring.GetCoordinateN(i).X, ring.GetCoordinateN(i).Y);
            Assert.Equal(expected.X, projected.Shell.GetCoordinateN(i).X, precision: 9);
            Assert.Equal(expected.Y, projected.Shell.GetCoordinateN(i).Y, precision: 9);
        }
    }
}

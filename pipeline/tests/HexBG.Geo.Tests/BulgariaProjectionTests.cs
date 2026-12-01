using HexBG.Geo;
using Xunit;

namespace HexBG.Geo.Tests;

public class BulgariaProjectionTests
{
    [Fact]
    public void Forward_BulgariaCentre_ProjectsToOriginAndInverseRoundtrips()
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
}

using HexBG.Geo;
using Xunit;

namespace HexBG.Geo.Tests;

public class AttributionTests
{
    [Fact]
    public void Constants_AttributionStrings_ContainLicenceAndCredits()
    {
        Assert.Contains("geoboundaries.org", Attribution.GeoBoundaries);
        Assert.Contains("CC BY 4.0", Attribution.GeoBoundaries);
        Assert.Contains("usaciv", Attribution.Credits);
        Assert.Contains("Hexpaña", Attribution.Credits);
        Assert.Contains("MIT", Attribution.Credits);
        Assert.Contains("CORINE Land Cover 2024", Attribution.Corine);
        Assert.Contains("European Commission", Attribution.Corine);
        Assert.Contains("eea.europa.eu/legal/copyright", Attribution.Corine);
    }
}

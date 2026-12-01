using Xunit;

namespace HexBG.Sources.Tests;

public class SpineSourcesRegistryTests
{
    [Fact]
    public void Spine_sources_are_registered_with_url_licence_and_filename()
    {
        var spine = SourceRegistry.Default.Get(SourceRegistry.EkatteSpineId);
        Assert.Equal("https://nrnm.nsi.bg/ekatte/territorial-units/json", spine.Url);
        Assert.Contains("NSI Licence v2.0", spine.License);
        Assert.Equal("ekatte-territorial-units.json", spine.FileName);

        var locations = SourceRegistry.Default.Get(SourceRegistry.EkatteLocationsId);
        Assert.Contains("settlements_loc.csv", locations.Url);
        Assert.False(string.IsNullOrWhiteSpace(locations.License));
    }

    [Fact]
    public void GeoBoundaries_adm0_to_adm2_are_registered_with_attribution_licence()
    {
        foreach (var (id, adm) in new[]
                 {
                     (SourceRegistry.GeoBoundariesAdm0Id, "ADM0"),
                     (SourceRegistry.GeoBoundariesAdm1Id, "ADM1"),
                     (SourceRegistry.GeoBoundariesAdm2Id, "ADM2"),
                 })
        {
            var entry = SourceRegistry.Default.Get(id);
            Assert.Contains($"gbOpen/BGR/{adm}/geoBoundaries-BGR-{adm}.geojson", entry.Url);
            Assert.Contains("CC BY 4.0", entry.License);
            Assert.Contains("geoboundaries.org", entry.License);
            Assert.Equal($"geoBoundaries-BGR-{adm}.geojson", entry.FileName);
        }
    }
}

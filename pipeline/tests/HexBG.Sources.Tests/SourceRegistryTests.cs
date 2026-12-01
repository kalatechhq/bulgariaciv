using Xunit;

namespace HexBG.Sources.Tests;

public class SourceRegistryTests
{
    [Fact]
    public void Get_EkatteId_ReturnsRegisteredEntryWithUrlLicenceAndFileName()
    {
        var entry = SourceRegistry.Default.Get(SourceRegistry.EkatteId);

        Assert.Equal("https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json", entry.Url);
        Assert.False(string.IsNullOrWhiteSpace(entry.License));
        Assert.False(string.IsNullOrWhiteSpace(entry.FileName));
    }

    [Fact]
    public void Get_UnknownId_ThrowsKeyNotFoundExceptionListingRegisteredIds()
    {
        var ex = Assert.Throws<KeyNotFoundException>(() => SourceRegistry.Default.Get("nope"));
        Assert.Contains(SourceRegistry.EkatteId, ex.Message);
    }

    [Fact]
    public void Get_SpineSourceIds_ReturnEntriesWithUrlLicenceAndFileName()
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
    public void Get_GeoBoundariesIds_ReturnEntriesWithAttributionLicence()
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

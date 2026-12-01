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
    public void Get_NsiPopulationIds_ReturnEntriesWithDirectFileUrlsAndNsiLicence()
    {
        var byMunicipality = SourceRegistry.Default.Get(SourceRegistry.NsiPopulationByMunicipalityId);
        Assert.Equal("https://www.nsi.bg/sites/default/files/files/data/timeseries/Pop_6.1.1_Pop_DR.xlsx", byMunicipality.Url);
        Assert.Contains("NSI Licence v2.0", byMunicipality.License);
        Assert.Equal("Pop_6.1.1_Pop_DR.xlsx", byMunicipality.FileName);

        var workingAge = SourceRegistry.Default.Get(SourceRegistry.NsiPopulationWorkingAgeId);
        Assert.Equal("https://www.nsi.bg/sites/default/files/files/data/timeseries/Pop_6.1.10_Pop_DR.xlsx", workingAge.Url);
        Assert.Equal("Pop_6.1.10_Pop_DR.xlsx", workingAge.FileName);

        var pressRelease = SourceRegistry.Default.Get(SourceRegistry.NsiPopulation2025FinalId);
        Assert.Equal("https://www.nsi.bg/file/35318/naselenie_i_demografski_procesi.pdf", pressRelease.Url);
        Assert.Contains("NSI Licence v2.0", pressRelease.License);
        Assert.Contains("6,423,207", pressRelease.Notes);
=======
    public void Get_GraoIds_ReturnPinnedTableUrlsWithLicenceAndFileName()
    {
        var expected = new[]
        {
            (SourceRegistry.GraoSettlements20260915Id, "https://www.grao.bg/tna/t41nm-15-09-2026_2.txt", "grao-t41nm-15-09-2026_2.txt"),
            (SourceRegistry.GraoMunicipalities20261115Id, "https://www.grao.bg/tna/t41ob-15-11-2026_1.txt", "grao-t41ob-15-11-2026_1.txt"),
            (SourceRegistry.GraoMunicipalities20260915Id, "https://www.grao.bg/tna/t41ob-15-09-2026_1.txt", "grao-t41ob-15-09-2026_1.txt"),
        };
        foreach (var (id, url, fileName) in expected)
        {
            var entry = SourceRegistry.Default.Get(id);
            Assert.Equal(url, entry.Url);
            Assert.Contains("ЗДОI", entry.License);
            Assert.Contains("2019/1024", entry.License);
            Assert.Contains("ГРАО", entry.License);
            Assert.Equal(fileName, entry.FileName);
        }
>>>>>>> 71637ca (test: registry entries for the three pinned GRAO register tables)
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
<<<<<<< HEAD
    public void Get_NsiPopulationIds_ReturnEntriesWithDirectFileUrlsAndNsiLicence()
    {
        var byMunicipality = SourceRegistry.Default.Get(SourceRegistry.NsiPopulationByMunicipalityId);
        Assert.Equal("https://www.nsi.bg/sites/default/files/files/data/timeseries/Pop_6.1.1_Pop_DR.xlsx", byMunicipality.Url);
        Assert.Contains("NSI Licence v2.0", byMunicipality.License);
        Assert.Equal("Pop_6.1.1_Pop_DR.xlsx", byMunicipality.FileName);

        var workingAge = SourceRegistry.Default.Get(SourceRegistry.NsiPopulationWorkingAgeId);
        Assert.Equal("https://www.nsi.bg/sites/default/files/files/data/timeseries/Pop_6.1.10_Pop_DR.xlsx", workingAge.Url);
        Assert.Equal("Pop_6.1.10_Pop_DR.xlsx", workingAge.FileName);

        var pressRelease = SourceRegistry.Default.Get(SourceRegistry.NsiPopulation2025FinalId);
        Assert.Equal("https://www.nsi.bg/file/35318/naselenie_i_demografski_procesi.pdf", pressRelease.Url);
        Assert.Contains("NSI Licence v2.0", pressRelease.License);
        Assert.Contains("6,423,207", pressRelease.Notes);
=======
    public void Get_GraoIds_ReturnPinnedTableUrlsWithLicenceAndFileName()
    {
        var expected = new[]
        {
            (SourceRegistry.GraoSettlements20260915Id, "https://www.grao.bg/tna/t41nm-15-09-2026_2.txt", "grao-t41nm-15-09-2026_2.txt"),
            (SourceRegistry.GraoMunicipalities20261115Id, "https://www.grao.bg/tna/t41ob-15-11-2026_1.txt", "grao-t41ob-15-11-2026_1.txt"),
            (SourceRegistry.GraoMunicipalities20260915Id, "https://www.grao.bg/tna/t41ob-15-09-2026_1.txt", "grao-t41ob-15-09-2026_1.txt"),
        };
        foreach (var (id, url, fileName) in expected)
        {
            var entry = SourceRegistry.Default.Get(id);
            Assert.Equal(url, entry.Url);
            Assert.Contains("ЗДОI", entry.License);
            Assert.Contains("2019/1024", entry.License);
            Assert.Contains("ГРАО", entry.License);
            Assert.Equal(fileName, entry.FileName);
        }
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

using Xunit;

namespace HexBG.Sources.Tests;

public class RegistryTests
{
    [Fact]
    public void Default_registry_registers_ekatte_end_to_end()
    {
        var entry = SourceRegistry.Default.Get(SourceRegistry.EkatteId);

        Assert.Equal("https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json", entry.Url);
        Assert.False(string.IsNullOrWhiteSpace(entry.License));
        Assert.False(string.IsNullOrWhiteSpace(entry.FileName));
    }

    [Fact]
    public void Unknown_source_throws_with_registered_ids()
    {
        var ex = Assert.Throws<KeyNotFoundException>(() => SourceRegistry.Default.Get("nope"));
        Assert.Contains(SourceRegistry.EkatteId, ex.Message);
    }
}

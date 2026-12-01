using Xunit;

namespace HexBG.Sources.Tests;

public class ManifestRegistryTests
{
    [Fact]
    public void Every_registered_source_is_recorded_in_the_checked_in_manifest_with_url_size_and_sha256()
    {
        var manifest = Manifest.Load(Path.Combine(FindRepoRoot(), "pipeline", "manifest.json"));

        foreach (var source in SourceRegistry.Default.Sources)
        {
            var record = Assert.Single(manifest.Sources, s => s.Id.Equals(source.Id, StringComparison.OrdinalIgnoreCase));
            Assert.Equal(source.Url, record.Url);
            Assert.True(record.SizeBytes > 0, $"{source.Id}: size must be positive");
            Assert.Equal(64, record.Sha256.Length);
            Assert.Matches("^[0-9a-f]{64}$", record.Sha256);
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "pipeline", "HexBG.sln")))
            dir = dir.Parent;
        Assert.True(dir is not null, "repo root (pipeline/HexBG.sln) not found above the test assembly");
        return dir!.FullName;
    }
}

using HexBG.Geo;

using HexBG.Sources;

using NetTopologySuite.Geometries;

using Xunit;

namespace HexBG.Lenses.Tests;

public class ElectionsLensFilesTests
{
    [Fact]
    public void ForRound_EmitsTurnoutAndLeaderLensFilesMatchingTheWebContract()
    {
        var lens = BuildLens();
        var files = ElectionsLensFiles.ForRound(lens);

        Assert.Equal(2, files.Count);
        var (turnoutName, turnout) = files[0];
        var (leaderName, leader) = files[1];
        Assert.Equal(lens.RoundId + "-turnout.json", turnoutName);
        Assert.Equal(lens.RoundId + "-leader.json", leaderName);
        Assert.Equal(lens.RoundId + "-turnout", turnout["id"]!.GetValue<string>());
        Assert.Equal(lens.RoundId + "-leader", leader["id"]!.GetValue<string>());
        foreach (var (fileName, json) in files)
        {
            Assert.Equal("hex", json["level"]!.GetValue<string>());
            Assert.Equal(2026, json["year"]!.GetValue<int>());
            Assert.Equal(fileName, json["file"]!.GetValue<string>());
            Assert.Equal(lens.SourceId, json["sourceIds"]!.AsArray().Single()!.GetValue<string>());
            Assert.NotNull(json["titles"]!["bg"]);
            Assert.NotNull(json["titles"]!["en"]);
            Assert.NotNull(json["unit"]!["bg"]);
            Assert.NotNull(json["unit"]!["en"]);
            Assert.Equal(lens.ByHex.Count, json["values"]!.AsObject().Count);
        }

        var values = turnout["values"]!.AsObject();
        foreach (var (hexId, cell) in lens.ByHex)
        {
            double? expected = cell.Turnout is null ? null : Math.Round(cell.Turnout.Value, 6);
            var node = values[hexId];
            double? actual = node is null ? null : node.GetValue<double>();
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void CikRound_RegisteredRoundsMatchTheSourceRegistryIds()
    {
        var registryIds = new[]
        {
            SourceRegistry.CikPvr2026Tur1Id,
            SourceRegistry.CikPvr2026Tur2Id,
            SourceRegistry.CikParliament2026Id,
        };

        Assert.Equal(registryIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase), CikRound.All.Select(r => r.SourceId).OrderBy(id => id, StringComparer.OrdinalIgnoreCase));
        foreach (var round in CikRound.All)
        {
            Assert.True(round.PublishedValidVotes > 0);
            Assert.Equal(2026, round.Year);
            Assert.StartsWith("https://results.cik.bg/", round.ResultsPageUrl);
        }
    }

    [Fact]
    public void SourceRegistry_CikIds_ReturnOpenDataEntriesWithExportZipUrls()
    {
        foreach (var (id, path) in new[]
                 {
                     (SourceRegistry.CikPvr2026Tur1Id, "/pvr202610/tur1/opendata/export.zip"),
                     (SourceRegistry.CikPvr2026Tur2Id, "/pvr202610/tur2/opendata/export.zip"),
                     (SourceRegistry.CikParliament2026Id, "/pe202604/opendata/export.zip"),
                 })
        {
            var entry = SourceRegistry.Default.Get(id);
            Assert.Equal("https://results.cik.bg" + path, entry.Url);
            Assert.Contains("2019/1024", entry.License);
            Assert.EndsWith(".zip", entry.FileName);
        }
    }

    private static ElectionsLensResult BuildLens()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);
        var spine = new[]
        {
            new Settlement("11111", "Тестов", "Testov", 1, 1, "TES", "обл. Тест", "TES01", "общ. Тест", "TES01-01", 23.55, 42.05),
            new Settlement("22222", "БезКоординати", "NoCoords", 3, 5, "TES", "обл. Тест", "TES01", "общ. Тест", null, null, null),
            new Settlement("33333", "Форм26", "Form26", 1, 1, "TES", "обл. Тест", "TES02", "общ. Втора", null, 23.7, 42.2),
            new Settlement("44444", "Далеч", "Far", 1, 1, "TES", "обл. Тест", "TES02", "общ. Втора", null, 149.1, -35.3),
        };
        var center = BulgariaProjection.Forward(23.6, 42.1);
        var bounds = new Envelope(center.X - 200_000, center.X + 200_000, center.Y - 200_000, center.Y + 200_000);
        return ElectionsLens.Build(round, spine, HexGrid.Generate(bounds));
    }
}

using HexBG.Geo;

using NetTopologySuite.Geometries;

using Xunit;

namespace HexBG.Lenses.Tests;

public class ElectionsLensTests
{
    private static readonly IReadOnlyList<Settlement> Spine = new[]
    {
        new Settlement("11111", "Тестов", "Testov", 1, 1, "TES", "обл. Тест", "TES01", "общ. Тест", "TES01-01", 23.55, 42.05),
        new Settlement("22222", "БезКоординати", "NoCoords", 3, 5, "TES", "обл. Тест", "TES01", "общ. Тест", null, null, null),
        new Settlement("33333", "Форм26", "Form26", 1, 1, "TES", "обл. Тест", "TES02", "общ. Втора", null, 23.7, 42.2),
        new Settlement("44444", "Далеч", "Far", 1, 1, "TES", "обл. Тест", "TES02", "общ. Втора", null, 149.1, -35.3),
    };

    [Fact]
    public void Build_JoinsSectionsToSpineByEkatte_AndCountsSectionsWithUnknownEkatte()
    {
        var lens = BuildPvrLens();

        Assert.Equal(6, lens.SectionsTotal);
        Assert.Equal(5, lens.JoinedToSpine);
        Assert.Equal(1, lens.UnjoinedEkatte); // the abroad section (ЕКАТТЕ 100001) is not in the spine: counted, not dropped
    }

    [Fact]
    public void Build_SectionsWithoutCoordinatesOrOutsideGrid_AreCountedAndNotHexBinned()
    {
        var lens = BuildPvrLens();

        Assert.Equal(1, lens.WithoutCoordinates);
        Assert.Equal(1, lens.OutsideGrid); // the Australia section has coordinates but no hex covers it
        Assert.Equal(3, lens.MappedToHex);
        Assert.True(lens.ByHex.Count is >= 1 and <= 3); // the three mapped sections may share hexes
    }

    [Fact]
    public void Build_ByHexAndByObshtina_SumTurnoutCountersAndValidVotesWithLeadingCandidateShare()
    {
        var lens = BuildPvrLens();

        Assert.Equal(303, lens.ByHex.Values.Sum(c => c.Voted)); // 17 + 226 + 60 (mapped sections only)
        Assert.Equal(309, lens.ByHex.Values.Sum(c => c.ValidVotes)); // 17 + 226 + 66 (the form-26 section counts 66)
        var obshtina = lens.ByObshtina["TES01"];
        Assert.Equal(243, obshtina.Voted); // sections 010100001 + 010100002
        Assert.Equal(243, obshtina.ValidVotes);
        Assert.Equal("2", obshtina.LeadingNumber); // party 2 leads in 010100002 (30 > 20)
        Assert.Equal("Кандидат В и Кандидат Г", obshtina.LeadingName);
        Assert.True(obshtina.LeadingShare is > 0.0 and <= 1.0);
        Assert.Equal(243.0 / 666.0, obshtina.Turnout!.Value, precision: 9);
        var oblast = Assert.Single(lens.ByOblast);
        Assert.Equal("TES", oblast.Key);
    }

    [Fact]
    public void Build_TurnoutAndLeadingShareAreNullWhenDenominatorsAreZero_NeverZero()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);
        var empty = round.Sections.Single(s => s.SectionCode == "010100001") with { Lists = 0, Added = 0, Voted = 0, ValidVotes = 0 };
        var lens = ElectionsLens.Build(new ElectionRound(round.Round, new[] { empty }), Spine, Hexes());

        var cell = Assert.Single(lens.ByHex.Values);
        Assert.Null(cell.Turnout);
        Assert.Null(cell.LeadingShare);
    }

    private static ElectionsLensResult BuildPvrLens()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);
        return ElectionsLens.Build(round, Spine, Hexes());
    }

    private static IReadOnlyList<HexCell> Hexes()
    {
        var center = BulgariaProjection.Forward(23.6, 42.1);
        var bounds = new Envelope(center.X - 200_000, center.X + 200_000, center.Y - 200_000, center.Y + 200_000);
        return HexGrid.Generate(bounds);
    }
}

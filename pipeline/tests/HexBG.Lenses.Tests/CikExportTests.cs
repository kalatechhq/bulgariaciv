using Xunit;

namespace HexBG.Lenses.Tests;

public class CikExportTests
{
    [Fact]
    public void Load_PvrExport_ParsesSectionsProtocolsAndVotesWithEkatteKeysAndCoordinates()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);

        Assert.Equal(6, round.Sections.Count);
        var first = round.Sections.Single(s => s.SectionCode == "010100001");
        Assert.Equal("11111", first.Ekatte);
        Assert.Equal(23.5, first.Lon);
        Assert.Equal(42.0, first.Lat);
        Assert.Equal(25, first.Lists);
        Assert.Equal(6, first.Added);
        Assert.Equal(17, first.Voted);
        Assert.Equal(17, first.ValidVotes);
        Assert.Equal(2, first.Votes.Count);
        Assert.Equal("Кандидат А и Кандидат Б", first.Votes.Single(v => v.Number == 1).Name);
        Assert.Equal(10, first.Votes.Single(v => v.Number == 1).ValidVotes);
    }

    [Fact]
    public void Load_PvrExport_NationalTotalsSumAllSectionsIncludingUnmappableOnes()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);

        Assert.Equal(772, round.NationalLists);
        Assert.Equal(45, round.NationalAdded);
        Assert.Equal(339, round.NationalVoted);
        Assert.Equal(343, round.NationalValidVotes);
    }

    [Fact]
    public void Load_PvrForm26Section_ValidVotesIncludePaperAndBothMachineGroups()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);

        var form26 = round.Sections.Single(s => s.SectionCode == "010100004");
        Assert.Equal(100, form26.Lists);
        Assert.Equal(60, form26.Voted);
        Assert.Equal(66, form26.ValidVotes); // 10 + 15 + 3 + 30 + 8 across the form-26 columns
    }

    [Fact]
    public void Load_SectionWithoutCoordinates_LonLatAreNullNeverZero()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePvrZip(root), CikFixtures.TestPvrRound);

        var noCoords = round.Sections.Single(s => s.SectionCode == "010100003");
        Assert.Null(noCoords.Lon);
        Assert.Null(noCoords.Lat);
        Assert.Equal(8.0 / 12.0, noCoords.Turnout!.Value, precision: 9); // voted over lists + added
    }

    [Fact]
    public void Load_PeExport_UsesParliamentaryColumnLayoutAndLocalPartyNames()
    {
        var root = CikFixtures.TempDir();
        var round = CikExport.Load(CikFixtures.WritePeZip(root), CikFixtures.TestPeRound);

        Assert.Equal(6, round.Sections.Count);
        var mixed = round.Sections.Single(s => s.SectionCode == "010100002");
        Assert.Equal(629, mixed.Lists);
        Assert.Equal(19, mixed.Added);
        Assert.Equal(406, mixed.Voted);
        Assert.Equal(402, mixed.ValidVotes); // paper none + paper valid + machine none + machine valid
        Assert.Equal("ПЪРВА ЛОКАЛНА", mixed.Votes.Single(v => v.Number == 1).Name);
        Assert.Equal(769, round.NationalLists);
        Assert.Equal(527, round.NationalVoted);
        Assert.Equal(550, round.NationalValidVotes);
    }

    [Fact]
    public void Load_VotesRowForUnknownSection_ThrowsInvalidDataException()
    {
        var root = CikFixtures.TempDir();
        var zip = CikFixtures.WriteZip(root, "bad.zip", new Dictionary<string, string>
        {
            ["db/sections_01.01.2026.txt"] = CikFixtures.PvrSections,
            ["db/protocols_01.01.2026.txt"] = CikFixtures.PvrProtocols,
            ["db/votes_01.01.2026.txt"] = CikFixtures.PvrVotes + "\n999999999;1;1;1;0;1;1;0;2;0;0;0;0;0\n",
            ["db/cik_parties_01.01.2026.txt"] = CikFixtures.PvrParties,
            ["db/cik_candidates_01.01.2026.txt"] = CikFixtures.PvrCandidates,
        });

        Assert.Throws<InvalidDataException>(() => CikExport.Load(zip, CikFixtures.TestPvrRound));
    }

    [Fact]
    public void Load_DuplicateProtocolRowForSection_ThrowsInvalidDataException()
    {
        var root = CikFixtures.TempDir();
        var zip = CikFixtures.WriteZip(root, "dup.zip", new Dictionary<string, string>
        {
            ["db/sections_01.01.2026.txt"] = CikFixtures.PvrSections,
            ["db/protocols_01.01.2026.txt"] = CikFixtures.PvrProtocols + "\n24;010100001;1;|Q|;;1;0;1;1;0;1;1;0;;1;1;0;;;;;;;;;;;;;;;\n",
            ["db/votes_01.01.2026.txt"] = CikFixtures.PvrVotes,
            ["db/cik_parties_01.01.2026.txt"] = CikFixtures.PvrParties,
            ["db/cik_candidates_01.01.2026.txt"] = CikFixtures.PvrCandidates,
        });

        Assert.Throws<InvalidDataException>(() => CikExport.Load(zip, CikFixtures.TestPvrRound));
    }

    [Fact]
    public void Load_ZipWithoutSectionsFile_ThrowsInvalidDataException()
    {
        var root = CikFixtures.TempDir();
        var zip = CikFixtures.WriteZip(root, "empty.zip", new Dictionary<string, string>
        {
            ["db/readme_01.01.2026.txt"] = "no sections here",
        });

        Assert.Throws<InvalidDataException>(() => CikExport.Load(zip, CikFixtures.TestPvrRound));
    }
}

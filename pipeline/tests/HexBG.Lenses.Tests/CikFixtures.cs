using System.IO.Compression;

using System.Text;

namespace HexBG.Lenses.Tests;

/// <summary>
/// Builds small ЦИК export.zip fixtures in the exact layout of the real exports
/// (a database folder with semicolon-separated sections_/protocols_/votes_/nomenclature .txt files).
/// </summary>
internal static class CikFixtures
{
    public const string PvrSections = """
        010100001;1;01. ТЕСТ;11111;гр. Тестов;АДРЕС 1;23.5;42.0;0;0;1
        010100002;1;01. ТЕСТ;11111;гр. Тестов;АДРЕС 2;23.6;42.1;0;0;1
        010100003;1;01. ТЕСТ;22222;с. БезКоординати;АДРЕС 3;;;0;0;0
        010100004;1;01. ТЕСТ;33333;гр. Форм26;АДРЕС 4;23.7;42.2;0;0;2
        320010001;32;32. Извън страната;100001;Австралия, Канбера;АДРЕС 5;149.1;-35.3;0;0;1
        330010001;33;33. ДАЛЕЧ;44444;гр. Далеч;АДРЕС 6;149.1;-35.3;0;0;1
        """;

    public const string PvrProtocols = """
        24;010100001;1;|P|;;100;1;82;25;6;17;17;0;;17;17;0;;;;;;;;;;;;;;;;
        25;010100002;1;|P|;;600;1;599;631;4;226;;;226;;;;;;;;;;;;;;;;
        32;010100002;1;;MACH;;;;;;;;;;;;;;;;;;;;;;;226;215;11
        24;010100003;1;|P|;;50;0;40;10;2;8;8;0;;8;8;0;;;;;;;;;;;;;;;;
        26;010100004;1;|P|;M;900;1;899;100;5;60;0;0;;10;0;0;20;15;3;0;5;30;8;0;;;
        28;320010001;32;|P|;;100;1;81;1;18;18;18;1;;17;16;1;;;;;;;;;;;;;;;;
        28;330010001;33;|P|;;100;1;81;5;10;10;10;1;;9;8;1;;;;;;;;;;;;;;;;
        """;

    public const string PvrVotes = """
        010100001;1;1;10;0;10;10;0;2;5;0;5;5;0
        010100002;1;1;20;0;20;20;0;2;30;0;30;30;0
        010100003;1;1;1;0;1;1;0;2;1;0;1;1;0
        010100004;1;1;7;0;7;7;0;2;9;0;9;9;0
        320010001;32;1;4;0;4;4;0;2;6;0;6;6;0
        330010001;33;1;2;0;2;2;0;2;3;0;3;3;0
        """;

    public const string PvrParties = """
        1;ПЪРВА ПАРТИЯ
        2;ВТОРА ПАРТИЯ
        """;

    public const string PvrCandidates = """
        1;ПЪРВА ПАРТИЯ;1;Кандидат А и Кандидат Б
        2;ВТОРА ПАРТИЯ;1;Кандидат В и Кандидат Г
        """;

    public const string PeProtocols = """
        24;010100001;1;|P|;;;100;24;8;25;74;1;25;1;0;24;;;
        26;010100002;1;|P|;M;;500;629;19;406;322;1;177;4;2;171;229;3;226
        24;010100003;1;|P|;;;50;10;2;8;40;1;8;0;0;8;;;
        26;010100004;1;|P|;M;;300;100;5;60;200;1;50;1;0;49;40;2;38
        28;320010001;32;|P|;;;100;1;18;18;100;1;18;0;0;18;;;
        28;330010001;33;|P|;;;100;5;10;10;100;1;10;0;0;9;;;
        """;

    public const string PeVotes = """
        26;010100001;1;1;10;8;2;2;0;0;0
        26;010100002;1;1;20;15;5;2;30;25;5
        26;010100003;1;1;1;0;0;2;1;0;0
        26;010100004;1;1;7;5;2;2;9;7;0
        26;320010001;32;1;4;3;1;2;6;4;0
        26;330010001;33;1;2;0;1;2;3;2;3;0
        """;

    public const string PeParties = """
        1;ПЪРВА
        2;ВТОРА
        """;

    public const string PeLocalParties = """
        1;01. ТЕСТ;1;ПЪРВА ЛОКАЛНА
        1;01. ТЕСТ;2;ВТОРА ЛОКАЛНА
        """;

    public static readonly CikRound TestPvrRound = new(
        "test-pvr",
        "test-pvr",
        TitleBg: "Тестови президентски избори, първи тур",
        TitleEn: "Test presidential election, first round",
        Year: 2026,
        Kind: ElectionKind.Presidential,
        ResultsPageUrl: "https://results.cik.bg/test/rezultati/index.html",
        PublishedLists: 772,
        PublishedAdded: 45,
        PublishedVoted: 339,
        PublishedValidVotes: 343);

    public static readonly CikRound TestPeRound = new(
        "test-pe",
        "test-pe",
        TitleBg: "Тестови парламентарни избори",
        TitleEn: "Test parliamentary election",
        Year: 2026,
        Kind: ElectionKind.Parliamentary,
        ResultsPageUrl: "https://results.cik.bg/test-pe/rezultati/index.html",
        PublishedLists: 769,
        PublishedAdded: 62,
        PublishedVoted: 527,
        PublishedValidVotes: 550);

    public static string WritePvrZip(string root) =>
        WriteZip(root, "pvr-export.zip", new Dictionary<string, string>
        {
            ["db/sections_01.01.2026.txt"] = PvrSections,
            ["db/protocols_01.01.2026.txt"] = PvrProtocols,
            ["db/votes_01.01.2026.txt"] = PvrVotes,
            ["db/cik_parties_01.01.2026.txt"] = PvrParties,
            ["db/cik_candidates_01.01.2026.txt"] = PvrCandidates,
            ["db/readme_01.01.2026.txt"] = "fixture readme",
        });

    public static string WritePeZip(string root) =>
        WriteZip(root, "pe-export.zip", new Dictionary<string, string>
        {
            ["db/sections_01.01.2026.txt"] = PvrSections,
            ["db/protocols_01.01.2026.txt"] = PeProtocols,
            ["db/votes_01.01.2026.txt"] = PeVotes,
            ["db/cik_parties_01.01.2026.txt"] = PeParties,
            ["db/local_parties_01.01.2026.txt"] = PeLocalParties,
            ["db/readme_01.01.2026.txt"] = "fixture readme",
        });

    public static string WriteZip(string root, string name, IDictionary<string, string> files)
    {
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, name);
        using (var stream = File.Create(path))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            foreach (var (entryName, content) in files)
            {
                var entry = zip.CreateEntry(entryName);
                using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                writer.Write(content);
            }
        }

        return path;
    }

    public static string TempDir() =>
        Path.Combine(Path.GetTempPath(), "hexbg-lens-tests-" + Guid.NewGuid().ToString("N"));
}

namespace HexBG.Lenses;

/// <summary>
/// One ЦИК election round of the elections lens (issue #6): which registered export.zip it comes
/// from, its map label and year, and the official national totals published on its results page
/// (results.cik.bg, national protocol, read 2026-12-01) that the reconciliation test must match
/// exactly — or the build fails (docs/METHOD.md).
/// </summary>
public sealed record CikRound(
    string Id,
    string SourceId,
    string TitleBg,
    string TitleEn,
    int Year,
    ElectionKind Kind,
    string ResultsPageUrl,
    long PublishedLists,
    long PublishedAdded,
    long PublishedVoted,
    long PublishedValidVotes)
{
    public const string CikAttribution =
        "ЦИК — актуализирана база данни (решение 416-ПВР/27.10.2026), отворени данни по Директива 2019/1024 (ЗДОИ); results.cik.bg";

    public static readonly IReadOnlyList<CikRound> All = new[]
    {
        new CikRound(
            "cik-pvr202610-tur1",
            "cik-pvr202610-tur1",
            TitleBg: "Избори за президент и вицепрезидент, 25.10.2026, първи тур",
            TitleEn: "Presidential and vice-presidential election, 25 Oct 2026, first round",
            Year: 2026,
            Kind: ElectionKind.Presidential,
            ResultsPageUrl: "https://results.cik.bg/pvr202610/tur1/rezultati/index.html",
            PublishedLists: 6584025,
            PublishedAdded: 132022,
            PublishedVoted: 1525034,
            PublishedValidVotes: 1521723),
        new CikRound(
            "cik-pvr202610-tur2",
            "cik-pvr202610-tur2",
            TitleBg: "Избори за президент и вицепрезидент, 01.11.2026, втори тур",
            TitleEn: "Presidential and vice-presidential election, 1 Nov 2026, second round",
            Year: 2026,
            Kind: ElectionKind.Presidential,
            ResultsPageUrl: "https://results.cik.bg/pvr202610/tur2/rezultati/index.html",
            PublishedLists: 6591952,
            PublishedAdded: 171497,
            PublishedVoted: 1902933,
            PublishedValidVotes: 1900072),
        new CikRound(
            "cik-pe202604",
            "cik-pe202604",
            TitleBg: "Избори за народни представители, 19.04.2026",
            TitleEn: "Parliamentary election (National Assembly), 19 Apr 2026",
            Year: 2026,
            Kind: ElectionKind.Parliamentary,
            ResultsPageUrl: "https://results.cik.bg/pe202604/rezultati/index.html",
            PublishedLists: 6627747,
            PublishedAdded: 267045,
            PublishedVoted: 3360330,
            PublishedValidVotes: 3290772),
    };

    public static CikRound ById(string id) =>
        All.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Unknown ЦИК round '{id}'. Registered: {string.Join(", ", All.Select(r => r.Id))}");
}

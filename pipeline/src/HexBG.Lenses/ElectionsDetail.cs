namespace HexBG.Lenses;

/// <summary>
/// The full per-round elections output (pipeline/out/elections/&lt;roundId&gt;.json): join and
/// mapping counts (unmappable sections are counted and exposed, never dropped), national totals,
/// the reconciliation against the published official totals, and the per-hex / per-obshtina /
/// per-oblast aggregates with the leading candidate or party.
/// </summary>
public sealed record ElectionsDetail(
    string RoundId,
    string TitleBg,
    string TitleEn,
    int Year,
    string Kind,
    string SourceId,
    string ResultsPageUrl,
    string Attribution,
    int SectionsTotal,
    int JoinedToSpine,
    int UnjoinedEkatte,
    int WithoutCoordinates,
    int OutsideGrid,
    int MappedToHex,
    long Lists,
    long Added,
    long Voted,
    long ValidVotes,
    ReconciliationSummary Reconciliation,
    IReadOnlyDictionary<string, AggregateCell> ByHex,
    IReadOnlyDictionary<string, AggregateCell> ByObshtina,
    IReadOnlyDictionary<string, AggregateCell> ByOblast)
{
    public static ElectionsDetail From(ElectionsLensResult result, ReconciliationSummary reconciliation) =>
        new(
            RoundId: result.RoundId,
            TitleBg: result.TitleBg,
            TitleEn: result.TitleEn,
            Year: result.Year,
            Kind: result.Kind.ToString(),
            SourceId: result.SourceId,
            ResultsPageUrl: result.ResultsPageUrl,
            Attribution: CikRound.CikAttribution,
            SectionsTotal: result.SectionsTotal,
            JoinedToSpine: result.JoinedToSpine,
            UnjoinedEkatte: result.UnjoinedEkatte,
            WithoutCoordinates: result.WithoutCoordinates,
            OutsideGrid: result.OutsideGrid,
            MappedToHex: result.MappedToHex,
            Lists: result.Lists,
            Added: result.Added,
            Voted: result.Voted,
            ValidVotes: result.ValidVotes,
            Reconciliation: reconciliation,
            ByHex: result.ByHex,
            ByObshtina: result.ByObshtina,
            ByOblast: result.ByOblast);
}

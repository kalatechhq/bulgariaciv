namespace HexBG.Lenses;

/// <summary>
/// The aggregated elections lens for one ЦИК round: join/mapping counts (unmappable sections are
/// counted and exposed, never dropped), national totals and the per-hex / per-obshtina / per-oblast
/// aggregates with the leading candidate or party.
/// </summary>
public sealed record ElectionsLensResult(
    string RoundId,
    string TitleBg,
    string TitleEn,
    int Year,
    ElectionKind Kind,
    string SourceId,
    string ResultsPageUrl,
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
    IReadOnlyDictionary<string, AggregateCell> ByHex,
    IReadOnlyDictionary<string, AggregateCell> ByObshtina,
    IReadOnlyDictionary<string, AggregateCell> ByOblast);

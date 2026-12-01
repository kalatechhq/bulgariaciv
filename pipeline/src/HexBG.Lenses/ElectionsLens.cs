using System.Globalization;

using HexBG.Geo;

namespace HexBG.Lenses;

/// <summary>
/// Aggregates one loaded ЦИК round: joins sections to the ЕКАТТЕ spine, hex-bins them by their
/// coordinates and sums turnout and per-candidate/party votes per hex, per municipality (obshtina)
/// and per district (oblast). Sections without usable coordinates or outside the grid are excluded
/// from the hex view and counted, never dropped (docs/METHOD.md). Shares are of valid votes.
/// </summary>
public static class ElectionsLens
{
    public static ElectionsLensResult Build(ElectionRound round, IReadOnlyCollection<Settlement> spine, IReadOnlyList<HexCell> allHexes)
    {
        var spineByEkatte = spine.ToDictionary(s => s.Ekatte, StringComparer.Ordinal);
        var index = new HexIndex(allHexes);

        var byHex = new Dictionary<string, AggregateAccumulator>(StringComparer.Ordinal);
        var byObshtina = new Dictionary<string, AggregateAccumulator>(StringComparer.Ordinal);
        var byOblast = new Dictionary<string, AggregateAccumulator>(StringComparer.Ordinal);

        var joined = 0;
        var unjoined = 0;
        var withoutCoordinates = 0;
        var outsideGrid = 0;
        var mapped = 0;

        foreach (var section in round.Sections)
        {
            if (!spineByEkatte.TryGetValue(section.Ekatte, out var settlement))
            {
                unjoined++;
                continue;
            }

            joined++;
            if (section.Lon is null || section.Lat is null)
            {
                withoutCoordinates++;
                continue;
            }

            var cell = index.Find(BulgariaProjection.Forward(section.Lon.Value, section.Lat.Value));
            if (cell is null)
            {
                outsideGrid++;
                continue;
            }

            mapped++;
            Accumulator(byHex, cell.Id).Add(section);
            Accumulator(byObshtina, settlement.Obshtina ?? settlement.Ekatte).Add(section);
            Accumulator(byOblast, settlement.Oblast ?? settlement.Ekatte).Add(section);
        }

        var r = round.Round;
        return new ElectionsLensResult(
            RoundId: r.Id,
            TitleBg: r.TitleBg,
            TitleEn: r.TitleEn,
            Year: r.Year,
            Kind: r.Kind,
            SourceId: r.SourceId,
            ResultsPageUrl: r.ResultsPageUrl,
            SectionsTotal: round.Sections.Count,
            JoinedToSpine: joined,
            UnjoinedEkatte: unjoined,
            WithoutCoordinates: withoutCoordinates,
            OutsideGrid: outsideGrid,
            MappedToHex: mapped,
            Lists: round.NationalLists,
            Added: round.NationalAdded,
            Voted: round.NationalVoted,
            ValidVotes: round.NationalValidVotes,
            ByHex: byHex.ToDictionary(kv => kv.Key, kv => kv.Value.ToCell(), StringComparer.Ordinal),
            ByObshtina: byObshtina.ToDictionary(kv => kv.Key, kv => kv.Value.ToCell(), StringComparer.Ordinal),
            ByOblast: byOblast.ToDictionary(kv => kv.Key, kv => kv.Value.ToCell(), StringComparer.Ordinal));
    }

    private static AggregateAccumulator Accumulator(Dictionary<string, AggregateAccumulator> map, string key)
    {
        if (!map.TryGetValue(key, out var accumulator))
        {
            accumulator = new AggregateAccumulator();
            map[key] = accumulator;
        }

        return accumulator;
    }
}

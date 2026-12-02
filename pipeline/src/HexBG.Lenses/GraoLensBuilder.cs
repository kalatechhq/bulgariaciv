using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

using HexBG.Geo;
using HexBG.Sources;

namespace HexBG.Lenses;

/// <summary>
/// Builds the GRAO settlement lens (issue #4) from the three cached register tables and
/// the ЕКАТТЕ spine: reconciles every table within itself against its printed block totals
/// (a mismatch throws <see cref="InvalidDataException"/> and fails the build), reports the
/// same-vintage cross-file oblast deltas without asserting them, resolves each settlement
/// row to ЕКАТТЕ by name through the spine with an explicit alias map (ambiguous and
/// unmatched rows stay null and are listed), maps register zeros to null (missing is
/// null, never zero), and writes one lens file per address type into
/// <c>out/lenses/</c> in the web contract plus <c>out/reconciliation.json</c>.
/// </summary>
public static class GraoLensBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    // GRAO names that differ from the ЕКАТТЕ spine names; each alias maps to exactly one spine unit.
    private static readonly Dictionary<string, string> OblastAliases = new(StringComparer.Ordinal)
    {
        ["СОФИЯ"] = "СОФИЯ (СТОЛИЦА)", // ГРАО's СОФИЯ is the capital city, the spine's "обл. София (столица)"
        ["СОФИЙСКА"] = "СОФИЯ", // ГРАО's СОФИЙСКА is the surrounding district, the spine's "обл. София"
    };

    private static readonly Dictionary<string, string> ObshtinaAliases = new(StringComparer.Ordinal)
    {
        ["ДОБРИЧКА"] = "ДОБРИЧ-СЕЛСКА",
        ["ДОБРИЧ-ГРАД"] = "ДОБРИЧ",
    };

    /// <summary>Builds the settlement lens files and reconciliation.json; returns the summary for printing.</summary>
    /// <param name="cachePaths">Cache paths keyed by source id (the three GRAO tables plus the spine and locations).</param>
    /// <param name="outDir">Pipeline out dir; lenses go to <c>out/lenses/</c>, reconciliation.json to the out root.</param>
    /// <returns>The per-lens entries, the within-file table checks and the reported cross-file deltas.</returns>
    public static GraoLensSummary Build(IReadOnlyDictionary<string, string> cachePaths, string outDir)
    {
        var settlements = GraoTableParser.ParseSettlementTable(cachePaths[SourceRegistry.GraoSettlements20260915Id]);
        var municipalitiesCurrent = GraoTableParser.ParseMunicipalityTable(cachePaths[SourceRegistry.GraoMunicipalities20261115Id]);
        var municipalitiesSameVintage = GraoTableParser.ParseMunicipalityTable(cachePaths[SourceRegistry.GraoMunicipalities20260915Id]);

        var nmCheck = ReconcileSettlements(settlements);
        var obCurrentCheck = ReconcileMunicipalities(SourceRegistry.GraoMunicipalities20261115Id, municipalitiesCurrent);
        var obSameCheck = ReconcileMunicipalities(SourceRegistry.GraoMunicipalities20260915Id, municipalitiesSameVintage);
        var crossFileDeltas = CrossFileDeltas(settlements, municipalitiesSameVintage);

        var spine = EkatteSpine.Load(cachePaths[SourceRegistry.EkatteSpineId], cachePaths[SourceRegistry.EkatteLocationsId]);

        var index = new Dictionary<(string Oblast, string Obshtina, string Name), List<Settlement>>();
        foreach (var s in spine.Settlements)
        {
            var key = (SpineOblast(s.OblastName), Normalize(s.ObshtinaName), Normalize(s.Name));
            if (!index.TryGetValue(key, out var candidates))
            {
                candidates = [];
                index[key] = candidates;
            }

            candidates.Add(s);
        }

        var permanentByEkatte = new Dictionary<string, int>();
        var presentByEkatte = new Dictionary<string, int>();
        var unmatchedRows = new List<GraoRowRef>();
        var ambiguousRows = new List<GraoRowRef>();
        var matched = 0;
        foreach (var block in settlements.Blocks)
        {
            var oblastKey = Alias(OblastAliases, Normalize(block.Oblast));
            var obshtinaKey = Alias(ObshtinaAliases, Normalize(block.Obshtina));
            foreach (var row in block.Rows)
            {
                var key = (oblastKey, obshtinaKey, Normalize(row.Name));
                if (!index.TryGetValue(key, out var candidates) || candidates.Count == 0)
                {
                    unmatchedRows.Add(new GraoRowRef(block.Oblast, block.Obshtina, row.RawName));
                }
                else if (candidates.Count > 1 || permanentByEkatte.ContainsKey(candidates[0].Ekatte))
                {
                    // several spine units share the name, or two GRAO rows claim one ЕКАТТЕ — never guess
                    ambiguousRows.Add(new GraoRowRef(block.Oblast, block.Obshtina, row.RawName));
                }
                else
                {
                    matched++;
                    permanentByEkatte[candidates[0].Ekatte] = row.Permanent;
                    presentByEkatte[candidates[0].Ekatte] = row.Present;
                }
            }
        }

        var rows = settlements.Blocks.Sum(b => b.Rows.Count);
        var year = settlements.SnapshotDate.Year;
        var lensesDir = Path.Combine(outDir, "lenses");
        Directory.CreateDirectory(lensesDir);

        var tableChecks = new List<GraoTableCheck> { nmCheck, obCurrentCheck, obSameCheck };
        var entries = new List<GraoLensEntry>
        {
            WriteLens(lensesDir, $"grao-settlement-permanent-{year}", "Население по постоянен адрес", "Population by permanent address", permanentByEkatte, spine.Settlements, rows, matched, ambiguousRows.Count, unmatchedRows.Count, nmCheck, unmatchedRows, ambiguousRows),
            WriteLens(lensesDir, $"grao-settlement-present-{year}", "Население по настоящ адрес", "Population by present address", presentByEkatte, spine.Settlements, rows, matched, ambiguousRows.Count, unmatchedRows.Count, nmCheck, unmatchedRows, ambiguousRows),
        };
        var summary = new GraoLensSummary(entries, tableChecks, crossFileDeltas);

        var reconciliation = new
        {
            generatedAt = DateTimeOffset.UtcNow,
            lenses = summary.Lenses,
            unmatchedRows,
            ambiguousRows,
            tables = tableChecks,
            crossFileDeltas,
        };
        File.WriteAllText(Path.Combine(outDir, "reconciliation.json"), JsonSerializer.Serialize(reconciliation, JsonOptions) + Environment.NewLine);

        return summary;

        GraoLensEntry WriteLens(
            string dir,
            string id,
            string titleBg,
            string titleEn,
            Dictionary<string, int> byEkatte,
            IReadOnlyList<Settlement> spineSettlements,
            int rows,
            int matchedCount,
            int ambiguousCount,
            int unmatchedCount,
            GraoTableCheck nmCheck,
            List<GraoRowRef> unmatched,
            List<GraoRowRef> ambiguous)
        {
            var values = new Dictionary<string, int?>();
            foreach (var s in spineSettlements)
            {
                // register zeros are null, never zero (docs/METHOD.md)
                values[s.Ekatte] = byEkatte.TryGetValue(s.Ekatte, out var value) && value != 0 ? value : null;
            }

            var file = id + ".json";
            var payload = new
            {
                id,
                level = "settlement",
                year,
                palette = "viridis",
                titles = new { bg = titleBg, en = titleEn },
                unit = new { bg = "души", en = "people" },
                group = "population",
                sourceIds = new[] { SourceRegistry.GraoSettlements20260915Id },
                file,
                values,
                snapshotDate = settlements.SnapshotDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                nullCount = values.Count(kv => kv.Value is null),
                unmatchedRows = unmatched,
                ambiguousRows = ambiguous,
            };
            File.WriteAllText(Path.Combine(dir, file), JsonSerializer.Serialize(payload, JsonOptions) + Environment.NewLine);

            return new GraoLensEntry(
                id,
                file,
                settlements.SnapshotDate,
                rows,
                matchedCount,
                ambiguousCount,
                unmatchedCount,
                payload.nullCount,
                nmCheck.SumPermanent,
                nmCheck.PrintedPermanent,
                nmCheck.SumPresent,
                nmCheck.PrintedPresent);
        }
    }

    private static GraoTableCheck ReconcileSettlements(GraoSettlementTable table)
    {
        long sumPermanent = 0;
        long sumPresent = 0;
        long printedPermanent = 0;
        long printedPresent = 0;
        var rows = 0;
        foreach (var block in table.Blocks)
        {
            var blockPermanent = block.Rows.Sum(r => (long)r.Permanent);
            var blockPresent = block.Rows.Sum(r => (long)r.Present);
            if (blockPermanent != block.PrintedTotal.Permanent || blockPresent != block.PrintedTotal.Present)
            {
                throw new InvalidDataException(
                    $"GRAO t41nm reconciliation failed for област {block.Oblast} община {block.Obshtina}: " +
                    $"settlement rows sum to permanent {blockPermanent} / present {blockPresent}, " +
                    $"the printed 'Всичко за общината' total is {block.PrintedTotal.Permanent} / {block.PrintedTotal.Present}");
            }

            sumPermanent += blockPermanent;
            sumPresent += blockPresent;
            printedPermanent += block.PrintedTotal.Permanent;
            printedPresent += block.PrintedTotal.Present;
            rows += block.Rows.Count;
        }

        return new GraoTableCheck(
            SourceRegistry.GraoSettlements20260915Id,
            table.SnapshotDate,
            table.Blocks.Count,
            rows,
            sumPermanent,
            printedPermanent,
            sumPresent,
            printedPresent,
            SumSettlementCount: null,
            PrintedSettlementCount: null);
    }

    private static GraoTableCheck ReconcileMunicipalities(string sourceId, GraoMunicipalityTable table)
    {
        long sumPermanent = 0;
        long sumPresent = 0;
        long printedPermanent = 0;
        long printedPresent = 0;
        long sumCount = 0;
        long printedCount = 0;
        var rows = 0;
        foreach (var block in table.OblastBlocks)
        {
            var blockCount = block.Rows.Sum(r => (long)r.SettlementCount);
            var blockPermanent = block.Rows.Sum(r => (long)r.PermanentTotal);
            var blockPresent = block.Rows.Sum(r => (long)r.PresentTotal);
            if (blockCount != block.PrintedTotal.SettlementCount || blockPermanent != block.PrintedTotal.Permanent || blockPresent != block.PrintedTotal.Present)
            {
                throw new InvalidDataException(
                    $"GRAO t41ob reconciliation failed for област {block.Oblast}: obshtina rows sum to " +
                    $"count {blockCount} / permanent {blockPermanent} / present {blockPresent}, " +
                    $"the printed 'Всичко за областта' total is {block.PrintedTotal.SettlementCount} / {block.PrintedTotal.Permanent} / {block.PrintedTotal.Present}");
            }

            sumCount += blockCount;
            sumPermanent += blockPermanent;
            sumPresent += blockPresent;
            printedCount += block.PrintedTotal.SettlementCount;
            printedPermanent += block.PrintedTotal.Permanent;
            printedPresent += block.PrintedTotal.Present;
            rows += block.Rows.Count;
        }

        return new GraoTableCheck(
            sourceId,
            table.SnapshotDate,
            table.OblastBlocks.Count,
            rows,
            sumPermanent,
            printedPermanent,
            sumPresent,
            printedPresent,
            sumCount,
            printedCount);
    }

    private static List<GraoOblastDelta> CrossFileDeltas(GraoSettlementTable settlements, GraoMunicipalityTable municipalities)
    {
        var nmByOblast = settlements.Blocks
            .GroupBy(b => Normalize(b.Oblast))
            .ToDictionary(g => g.Key, g => (Permanent: g.Sum(b => b.Rows.Sum(r => (long)r.Permanent)), Present: g.Sum(b => b.Rows.Sum(r => (long)r.Present))));
        var obByOblast = municipalities.OblastBlocks
            .GroupBy(b => Normalize(b.Oblast))
            .ToDictionary(g => g.Key, g => (Permanent: g.Sum(b => b.Rows.Sum(r => (long)r.PermanentTotal)), Present: g.Sum(b => b.Rows.Sum(r => (long)r.PresentTotal))));

        var deltas = new List<GraoOblastDelta>();
        foreach (var oblast in nmByOblast.Keys.Union(obByOblast.Keys, StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
        {
            var nm = nmByOblast.GetValueOrDefault(oblast, (Permanent: 0L, Present: 0L));
            var ob = obByOblast.GetValueOrDefault(oblast, (Permanent: 0L, Present: 0L));
            if (nm.Permanent != ob.Permanent || nm.Present != ob.Present)
            {
                deltas.Add(new GraoOblastDelta(oblast, nm.Permanent, ob.Permanent, nm.Present, ob.Present));
            }
        }

        return deltas;
    }

    private static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : Whitespace.Replace(value.Trim().ToUpperInvariant(), " ");

    private static string SpineOblast(string? oblastName)
    {
        var normalized = Normalize(oblastName);
        return normalized.StartsWith("ОБЛ.", StringComparison.Ordinal) ? Normalize(normalized[4..]) : normalized;
    }

    private static string Alias(Dictionary<string, string> map, string key) => map.GetValueOrDefault(key, key);
}

using System.Text.RegularExpressions;

using HexBG.Geo;

namespace HexBG.Lenses;

/// <summary>
/// Resolves GRAO settlement-table rows to spine ЕКАТТЕ units by (oblast, obshtina, settlement name),
/// with the explicit alias map for the names GRAO and ЕКАТТЕ spell differently. A row matching zero or
/// several spine units — or two rows claiming one ЕКАТТЕ — is reported, never guessed.
/// </summary>
public static class GraoSettlementResolver
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    // GRAO names that differ from the ЕКАТТЕ spine names; each alias maps to exactly one spine unit.
    private static readonly Dictionary<string, string> OblastAliases = new(StringComparer.Ordinal)
    {
        ["СОФИЯ"] = "СОФИЯ (СТОЛИЦА)", // ГРАО's СОФИЯ is the capital city, the spine's "обл. СОФИЯ (столица)"
        ["СОФИЙСКА"] = "СОФИЯ", // ГРАО's СОФИЙСКА is the surrounding district, the spine's "обл. СОФИЯ"
    };

    private static readonly Dictionary<string, string> ObshtinaAliases = new(StringComparer.Ordinal)
    {
        ["ДОБРИЧКА"] = "ДОБРИЧ-СЕЛСКА",
        ["ДОБРИЧ-ГРАД"] = "ДОБРИЧ",
    };

    public static GraoSettlementMatch Resolve(SpineLoadResult spine, GraoSettlementTable settlements)
    {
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

        var permanentByEkatte = new Dictionary<string, int>(StringComparer.Ordinal);
        var presentByEkatte = new Dictionary<string, int>(StringComparer.Ordinal);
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

        return new GraoSettlementMatch(
            permanentByEkatte,
            presentByEkatte,
            unmatchedRows,
            ambiguousRows,
            matched);
    }

    internal static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : Whitespace.Replace(value.Trim().ToUpperInvariant(), " ");

    internal static string SpineOblast(string? oblastName)
    {
        var normalized = Normalize(oblastName);
        return normalized.StartsWith("ОБЛ.", StringComparison.Ordinal) ? Normalize(normalized[4..]) : normalized;
    }

    internal static string Alias(Dictionary<string, string> map, string key) => map.GetValueOrDefault(key, key);
}

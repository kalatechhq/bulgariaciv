using System.Text.RegularExpressions;

using HexBG.Geo;

namespace HexBG.Lenses;

/// <summary>
/// The spine's territorial hierarchy as lookup tables, used to classify NSI table rows
/// (which carry names, not codes) against the ЕКАТТЕ join spine. Names are normalized
/// (trimmed, whitespace collapsed, the "обл. " prefix stripped) and compared
/// case-insensitively; a name shared by two obshtinas (e.g. Бяла) is resolved by the
/// current oblast while walking the sheet's oblast-grouped rows.
/// </summary>
public sealed class SpineTerritoryIndex
{
    private SpineTerritoryIndex(
        IReadOnlyDictionary<string, string> oblastCodeByName,
        IReadOnlyDictionary<string, IReadOnlyList<ObshtinaRef>> obshtinaByName)
    {
        this.OblastCodeByName = oblastCodeByName;
        this.ObshtinaByName = obshtinaByName;
    }

    public IReadOnlyDictionary<string, string> OblastCodeByName { get; }

    public IReadOnlyDictionary<string, IReadOnlyList<ObshtinaRef>> ObshtinaByName { get; }

    public static SpineTerritoryIndex FromSpine(SpineLoadResult spine)
    {
        var oblasts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var obshtinas = new Dictionary<string, List<ObshtinaRef>>(StringComparer.OrdinalIgnoreCase);
        foreach (var settlement in spine.Settlements)
        {
            if (settlement.Oblast is not null && settlement.OblastName is not null)
            {
                var key = NormalizeName(settlement.OblastName);
                if (oblasts.TryGetValue(key, out var existing) && existing != settlement.Oblast)
                {
                    throw new InvalidDataException(
                        $"Oblast name '{settlement.OblastName}' maps to both '{existing}' and '{settlement.Oblast}' in the spine");
                }

                oblasts[key] = settlement.Oblast;
            }

            if (settlement.Obshtina is not null && settlement.ObshtinaName is not null && settlement.OblastName is not null)
            {
                var key = NormalizeName(settlement.ObshtinaName);
                if (!obshtinas.TryGetValue(key, out var list))
                {
                    obshtinas[key] = list = new List<ObshtinaRef>();
                }

                if (!list.Any(r => r.Obshtina == settlement.Obshtina))
                {
                    list.Add(new ObshtinaRef(settlement.Obshtina, NormalizeName(settlement.OblastName)));
                }
            }
        }

        return new SpineTerritoryIndex(
            oblasts,
            obshtinas.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<ObshtinaRef>)kv.Value, StringComparer.OrdinalIgnoreCase));
    }

    public static string NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        // " - " and "-" are the same dash in the NSI files vs the spine (e.g. "Добрич - селска"
        // in the XLSX is the spine's obshtina "Добрич-селска")
        var collapsed = Regex.Replace(name.Trim(), @"\s*-\s*", "-");
        collapsed = Regex.Replace(collapsed, @"\s+", " ");
        if (collapsed.StartsWith("обл.", StringComparison.OrdinalIgnoreCase))
        {
            collapsed = collapsed.Substring(4).TrimStart('-').Trim();
        }

        return collapsed;
    }
}

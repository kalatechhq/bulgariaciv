namespace HexBG.Lenses;

/// <summary>
/// Classifies the rows of an NSI territorial sheet (title/header rows, the country row,
/// oblast rows and their obshtina rows, optionally age-band rows) into spine codes.
/// Rows are walked in sheet order; an obshtina row belongs to the oblast row above it,
/// which resolves names shared between an oblast and an obshtina (Благоевград) and names
/// shared by obshtinas of different oblasts (Бяла). Anything unrecognized is an error —
/// never guessed.
/// </summary>
public static class NsiTerritorialTable
{
    public static IReadOnlyList<NsiTerritorialRow> Classify(IReadOnlyList<NsiSheetRow> rows, SpineTerritoryIndex spine)
    {
        var start = -1;
        for (var i = 0; i < rows.Count; i++)
        {
            if (IsCountryLabel(SpineTerritoryIndex.NormalizeName(rows[i].Name)))
            {
                start = i;
                break;
            }
        }

        if (start < 0)
        {
            throw new InvalidDataException("No country row ('Общо за страната' / 'ОБЩО') found; the sheet is not an NSI territorial table");
        }

        // suffixed rows present anywhere in the sheet ("X-град" / "X-селска"): when they exist,
        // a plain "X" row is the other half of the pair, told apart by its urban/rural columns
        var suffixedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            var n = SpineTerritoryIndex.NormalizeName(r.Name);
            if (n.EndsWith("-град", StringComparison.OrdinalIgnoreCase) || n.EndsWith("-селска", StringComparison.OrdinalIgnoreCase))
            {
                suffixedNames.Add(n);
            }
        }

        var result = new List<NsiTerritorialRow>();
        string? currentOblast = null;
        for (var i = start; i < rows.Count; i++)
        {
            var row = rows[i];
            var name = SpineTerritoryIndex.NormalizeName(row.Name);
            if (name.Length == 0)
            {
                continue;
            }

            if (IsCountryLabel(name))
            {
                result.Add(new NsiTerritorialRow(NsiRowKind.Country, row.Name, row.Total, null, null));
                continue;
            }

            // footnote rows at the bottom of the sheet ("*За 2025 г. ...")
            if (name.StartsWith('*'))
            {
                continue;
            }

            var band = WorkingAgeBandOf(name);
            if (band is not null)
            {
                result.Add(new NsiTerritorialRow(NsiRowKind.AgeCategory, row.Name, row.Total, null, currentOblast, band));
                continue;
            }

            var municipality = ResolveMunicipality(name, row, currentOblast, spine, suffixedNames);
            if (municipality is not null)
            {
                result.Add(new NsiTerritorialRow(NsiRowKind.Municipality, row.Name, row.Total, municipality, currentOblast));
                continue;
            }

            if (spine.OblastCodeByName.TryGetValue(name, out var oblastCode))
            {
                currentOblast = name;
                result.Add(new NsiTerritorialRow(NsiRowKind.Oblast, row.Name, row.Total, oblastCode, name));
                continue;
            }

            if (spine.ObshtinaByName.TryGetValue(name, out var anyRefs))
            {
                var codes = anyRefs.Select(r => r.Obshtina).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                throw new InvalidDataException(
                    $"Row '{row.Name}' (row {row.RowNumber}) matches obshtina(s) {string.Join(", ", codes)} but the current oblast is '{currentOblast ?? "(none)"}'");
            }

            throw new InvalidDataException($"Unrecognized row '{row.Name}' (row {row.RowNumber}) — not in the ЕКАТТЕ spine");
        }

        return result;
    }

    private static string? ResolveMunicipality(
        string name,
        NsiSheetRow row,
        string? currentOblast,
        SpineTerritoryIndex spine,
        HashSet<string> suffixedNames)
    {
        if (currentOblast is null)
        {
            return null;
        }

        ObshtinaRef? OfCurrentOblast(string n) =>
            spine.ObshtinaByName.TryGetValue(n, out var refs)
                ? refs.FirstOrDefault(r => string.Equals(r.OblastName, currentOblast, StringComparison.OrdinalIgnoreCase))
                : null;

        // plain name, but the sheet also lists "X-град"/"X-селска": the plain row is the other
        // half — rural-only (no urban total) maps to "X-селска", otherwise to "X"
        // (2015 lists Добрич rural as plain "Добрич" + "Добрич-град"; 2025 lists it as
        // "Добрич-селска" + plain urban "Добрич")
        if (OfCurrentOblast(name) is { } exact
            && (suffixedNames.Contains(name + "-град") || suffixedNames.Contains(name + "-селска"))
            && row.Urban is null && row.Total is not null
            && OfCurrentOblast(name + "-селска") is { } rural)
        {
            return rural.Obshtina;
        }

        if (OfCurrentOblast(name) is { } match)
        {
            return match.Obshtina;
        }

        // suffixed row with no obshtina of its own: "X-град"/"X-селска" belong to obshtina "X"
        if (name.EndsWith("-град", StringComparison.OrdinalIgnoreCase) || name.EndsWith("-селска", StringComparison.OrdinalIgnoreCase))
        {
            var baseName = name.Substring(0, name.LastIndexOf('-'));
            if (OfCurrentOblast(baseName) is { } baseMatch)
            {
                return baseMatch.Obshtina;
            }
        }

        return null;
    }

    private static bool IsCountryLabel(string normalizedName)
    {
        var upper = normalizedName.ToUpperInvariant();
        return upper is "ОБЩО" or "ОБЩО ЗА СТРАНАТА";
    }

    private static WorkingAgeBand? WorkingAgeBandOf(string normalizedName)
    {
        var upper = normalizedName.ToUpperInvariant();
        if (upper.StartsWith("ПОД ТРУДОСПОСОБНА", StringComparison.Ordinal))
        {
            return WorkingAgeBand.Under;
        }

        if (upper.StartsWith("НАД ТРУДОСПОСОБНА", StringComparison.Ordinal))
        {
            return WorkingAgeBand.Over;
        }

        if (upper.StartsWith("В ТРУДОСПОСОБНА", StringComparison.Ordinal))
        {
            return WorkingAgeBand.At;
        }

        return null;
    }
}

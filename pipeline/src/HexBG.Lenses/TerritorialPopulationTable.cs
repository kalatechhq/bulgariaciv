namespace HexBG.Lenses;

/// <summary>
/// An NSI territorial population sheet (Pop_6.1.1 shape: country row, then per oblast its row
/// followed by its obshtina rows): the country total and the municipality totals keyed by
/// obshtina ЕКАТТЕ code.
/// </summary>
public sealed record TerritorialPopulationTable(
    double? CountryTotal,
    IReadOnlyDictionary<string, MunicipalityPopulation> Municipalities)
{
    public static TerritorialPopulationTable Load(string xlsxPath, int year, SpineTerritoryIndex spine)
    {
        var rows = NsiTerritorialTable.Classify(NsiXlsx.LoadYearSheet(xlsxPath, year), spine);

        var countryTotal = rows.Where(r => r.Kind == NsiRowKind.Country).Select(r => r.Total).FirstOrDefault();
        var municipalities = new Dictionary<string, MunicipalityPopulation>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in rows.Where(r => r.Kind == NsiRowKind.Municipality).GroupBy(r => r.Code!, StringComparer.OrdinalIgnoreCase))
        {
            // a municipality split into component rows (e.g. "Добрич - селска" + "Добрич") is summed;
            // all-null components stay null (missing is null)
            var parts = group.Select(r => r.Total).ToList();
            var sum = parts.Any(p => p is not null) ? parts.Sum(p => p ?? 0) : (double?)null;

            // prefer the plain municipality name over a suffixed row name ("X-селска")
            var names = group.Select(r => SpineTerritoryIndex.NormalizeName(r.Name)).ToList();
            var name = names.FirstOrDefault(n => !n.Contains('-')) ?? names.FirstOrDefault() ?? group.Key;
            municipalities[group.Key] = new MunicipalityPopulation(group.Key, name, PopulationLensBuilder.ToInt(sum, xlsxPath, year));
        }

        return new TerritorialPopulationTable(countryTotal, municipalities);
    }
}

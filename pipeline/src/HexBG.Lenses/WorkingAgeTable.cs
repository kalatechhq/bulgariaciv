namespace HexBG.Lenses;

/// <summary>
/// An NSI working-age sheet (Pop_6.1.10 shape: the country row and every unit row are each
/// followed by the three age-band rows): the country total and per-municipality band entries
/// keyed by obshtina ЕКАТТЕ code.
/// </summary>
public sealed record WorkingAgeTable(
    double? CountryTotal,
    IReadOnlyDictionary<string, WorkingAgeEntry> Municipalities)
{
    public static WorkingAgeTable Load(string xlsxPath, int year, SpineTerritoryIndex spine)
    {
        var rows = NsiTerritorialTable.Classify(NsiXlsx.LoadYearSheet(xlsxPath, year), spine);

        double? countryTotal = null;
        var municipalities = new Dictionary<string, WorkingAgeEntry>(StringComparer.OrdinalIgnoreCase);
        string? currentMunicipality = null;
        var seenUnit = false;
        foreach (var row in rows)
        {
            switch (row.Kind)
            {
                case NsiRowKind.Country:
                    countryTotal = row.Total;
                    currentMunicipality = null;
                    seenUnit = true;
                    break;
                case NsiRowKind.Oblast:
                    currentMunicipality = null;
                    seenUnit = true;
                    break;
                case NsiRowKind.Municipality:
                    currentMunicipality = row.Code;
                    seenUnit = true;
                    if (!municipalities.ContainsKey(row.Code!))
                    {
                        municipalities[row.Code!] = new WorkingAgeEntry(null, null, null);
                    }

                    break;
                case NsiRowKind.AgeCategory when row.Band is not null && currentMunicipality is not null:
                    var value = PopulationLensBuilder.ToInt(row.Total, xlsxPath, year);
                    var entry = municipalities[currentMunicipality];

                    // band rows of a split municipality (e.g. "Добрич - селска" + "Добрич") add up
                    municipalities[currentMunicipality] = row.Band switch
                    {
                        WorkingAgeBand.Under => entry with { Under = AddBand(entry.Under, value) },
                        WorkingAgeBand.At => entry with { At = AddBand(entry.At, value) },
                        WorkingAgeBand.Over => entry with { Over = AddBand(entry.Over, value) },
                        _ => entry,
                    };
                    break;
                case NsiRowKind.AgeCategory when !seenUnit:
                    throw new InvalidDataException($"Age-band row '{row.Name}' without a preceding unit row in {xlsxPath} sheet {year}");
            }
        }

        return new WorkingAgeTable(countryTotal, municipalities);
    }

    private static int? AddBand(int? current, int? value) =>
        value is null ? current : (current ?? 0) + value;
}

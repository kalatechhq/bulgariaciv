using HexBG.Sources;

namespace HexBG.Lenses;

/// <summary>Builds the issue #3 population lens definitions (vintage 2025, one year label per lens) from a built <see cref="PopulationLensResult"/>.</summary>
public static class PopulationLenses
{
    public static IReadOnlyList<LensDefinition> Create(PopulationLensResult result)
    {
        var populationSources = new[] { SourceRegistry.NsiPopulationByMunicipalityId, SourceRegistry.NsiPopulation2025FinalId };
        var adm2 = result.Municipalities.Where(m => m.ShapeId.Length > 0).ToList();

        var lenses = new List<LensDefinition>
        {
            new(
                Id: "population-2025",
                Level: "adm2",
                Year: 2025,
                Palette: "viridis",
                Titles: new BilingualText("Население към 31.12.2025 г.", "Population as of 31 Dec 2025"),
                Unit: new BilingualText("души", "people"),
                Group: "population",
                SourceIds: populationSources,
                File: "population-2025.json",
                Values: adm2.ToDictionary(m => m.ShapeId, m => (double?)m.Population2025, StringComparer.Ordinal)),
            new(
                Id: "population-density-2025",
                Level: "adm2",
                Year: 2025,
                Palette: "plasma",
                Titles: new BilingualText("Гъстота на населението към 31.12.2025 г.", "Population density as of 31 Dec 2025"),
                Unit: new BilingualText("души/км²", "people/km²"),
                Group: "population",
                SourceIds: new[] { SourceRegistry.NsiPopulationByMunicipalityId, SourceRegistry.GeoBoundariesAdm2Id },
                File: "population-density-2025.json",
                Values: adm2.ToDictionary(m => m.ShapeId, m => m.DensityPerKm2, StringComparer.Ordinal)),
            new(
                Id: "population-change-2015-2025",
                Level: "adm2",
                Year: 2025,
                Palette: "blue-vermillion",
                Titles: new BilingualText("Изменение на населението 2015–2025 г.", "Population change 2015–2025"),
                Unit: new BilingualText("души", "people"),
                Group: "population",
                SourceIds: new[] { SourceRegistry.NsiPopulationByMunicipalityId },
                File: "population-change-2015-2025.json",
                Values: adm2.ToDictionary(m => m.ShapeId, m => (double?)m.Change2015To2025, StringComparer.Ordinal)),
            new(
                Id: "population-over65-2025",
                Level: "adm2",
                Year: 2025,
                Palette: "inferno",
                Titles: new BilingualText("Население на 65 и повече години към 31.12.2025 г.", "Population aged 65 and over as of 31 Dec 2025"),
                Unit: new BilingualText("души", "people"),
                Group: "population",
                SourceIds: new[] { SourceRegistry.NsiPopulationWorkingAgeId },
                File: "population-over65-2025.json",
                Values: adm2.ToDictionary(m => m.ShapeId, m => (double?)m.Over65, StringComparer.Ordinal)),
        };

        if (result.HexPopulation.Values.Count > 0)
        {
            var hexYear = result.HexYear;
            lenses.Add(new LensDefinition(
                Id: $"population-hex-{hexYear}",
                Group: "population",
                Level: "hex",
                Year: hexYear,
                Palette: "viridis",
                Titles: new BilingualText($"Население по шестоъгълници (регистър ГРАО, {hexYear} г.)", $"Population by hexagon (GRAO register, {hexYear})"),
                Unit: new BilingualText("души", "people"),
                SourceIds: result.HexSourceIds,
                File: $"population-hex-{hexYear}.json",
                Values: result.HexPopulation.Values.ToDictionary(kv => kv.Key, kv => (double?)kv.Value, StringComparer.Ordinal)));
        }

        return lenses;
    }
}

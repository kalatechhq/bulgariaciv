using System.Globalization;
using System.Text.RegularExpressions;

using HexBG.Geo;
using HexBG.Sources;

namespace HexBG.Lenses;

/// <summary>
/// Builds the remaining issue #24 lenses from the NSI Census 2021 municipality-level theme tables:
/// the People lenses not yet shipped (average age, under 18, foreign nationals, sex ratio 20-39,
/// dependency ratio, ageing index), the work-and-education lenses (employment rate, higher
/// education, students), the households lenses (size, single-person, 5+) and the housing lenses
/// (rented, second/empty). All are administrative statistics at level adm2, year 2021, group
/// "census2021" — never smeared onto hexes. Values are keyed by the geoBoundaries shapeID resolved
/// through the ЕКАТТЕ spine; every theme table is reconciled against its published country total and
/// the build fails on mismatch.
/// </summary>
public static class Census2021LensBuilder
{
    public const int CensusYear = 2021;
    public const string Group = "census2021";

    /// <summary>The published Census 2021 national population total.</summary>
    public const double OfficialPopulationTotal2021 = 6927288;

    private static readonly Regex BandRange = new(@"^(\d+)-(\d+)$", RegexOptions.Compiled);
    private static readonly Regex BandOpen = new(@"^(\d+)\+$", RegexOptions.Compiled);

    private static readonly IReadOnlyList<string> PopulationSource = new[] { SourceRegistry.NsiCensus2021PopulationId };
    private static readonly IReadOnlyList<string> EducationSource = new[] { SourceRegistry.NsiCensus2021EducationId };
    private static readonly IReadOnlyList<string> ActivitySource = new[] { SourceRegistry.NsiCensus2021ActivityId };
    private static readonly IReadOnlyList<string> HouseholdsSource = new[] { SourceRegistry.NsiCensus2021HouseholdsId };
    private static readonly IReadOnlyList<string> HousingSource = new[] { SourceRegistry.NsiCensus2021HousingId };

    public static Census2021LensResult Build(
        IReadOnlyDictionary<string, string> cachePaths,
        SpineLoadResult spine,
        AdminLayer adm2)
    {
        var spineIndex = SpineTerritoryIndex.FromSpine(spine);
        var population = Census2021Table.Load(cachePaths[SourceRegistry.NsiCensus2021PopulationId], spineIndex);
        var education = Census2021Table.Load(cachePaths[SourceRegistry.NsiCensus2021EducationId], spineIndex);
        var activity = Census2021Table.Load(cachePaths[SourceRegistry.NsiCensus2021ActivityId], spineIndex);
        var households = Census2021Table.Load(cachePaths[SourceRegistry.NsiCensus2021HouseholdsId], spineIndex);
        var housing = Census2021Table.Load(cachePaths[SourceRegistry.NsiCensus2021HousingId], spineIndex);

        var reconciliations = new List<LensReconciliation>
        {
            ReconcileTheme("census2021-population", population, OfficialPopulationTotal2021),
            ReconcileTheme("census2021-education", education, null),
            ReconcileTheme("census2021-economic-activity", activity, null),
            ReconcileTheme("census2021-households", households, null),
            ReconcileTheme("census2021-housing", housing, null),
        };
        foreach (var reconciliation in reconciliations)
        {
            reconciliation.EnsureMatches();
        }

        var obshtinaToAdm2 = PopulationLensBuilder.MapObshtinasToAdm2(spine, adm2);
        var obshtinasWithoutAdm2 = spine.Settlements
            .Select(s => s.Obshtina)
            .Where(o => o is not null && !obshtinaToAdm2.ContainsKey(o))
            .Cast<string>()
            .Distinct(StringComparer.Ordinal)
            .OrderBy(o => o, StringComparer.Ordinal)
            .ToList();

        var specs = new List<LensSpec>
        {
            new(
                "census2021-average-age",
                "plasma",
                null,
                new BilingualText("Средна възраст на населението (2021)", "Average age of the population (2021)"),
                new BilingualText("години", "years"),
                PopulationSource,
                ctx => AverageAge(ctx.Population)),
            new(
                "census2021-under18-share",
                "viridis",
                "percent",
                new BilingualText("Дял на населението под 18 години (2021)", "Share of the population under 18 (2021)"),
                new BilingualText("% от населението", "% of population"),
                PopulationSource,
                ctx => Share(SumAgeRange(ctx.Population, 0, 17), ctx.Population?.Total)),
            new(
                "census2021-foreign-nationals-share",
                "magma",
                "percent",
                new BilingualText("Дял на чуждестранните граждани (2021)", "Share of foreign nationals (2021)"),
                new BilingualText("% от населението", "% of population"),
                PopulationSource,
                ctx => Share(Category(ctx.Population, "Чужди граждани"), ctx.Population?.Total)),
            new(
                "census2021-sex-ratio-20-39",
                "blue-vermillion",
                null,
                new BilingualText("Мъже на 100 жени на възраст 20–39 г. (2021)", "Men per 100 women aged 20–39 (2021)"),
                new BilingualText("мъже на 100 жени", "men per 100 women"),
                PopulationSource,
                ctx => Ratio100(SumSexAge(ctx.Population, "Мъже", 20, 39), SumSexAge(ctx.Population, "Жени", 20, 39))),
            new(
                "census2021-dependency-ratio",
                "blue-vermillion",
                null,
                new BilingualText("Коефициент на зависимост (2021)", "Dependency ratio (2021)"),
                new BilingualText("на 100 лица в трудоспособна възраст", "per 100 working-age persons"),
                PopulationSource,
                ctx => Ratio100(Add(SumAgeRange(ctx.Population, 0, 14), SumAgeFrom(ctx.Population, 65)), SumAgeRange(ctx.Population, 15, 64))),
            new(
                "census2021-ageing-index",
                "inferno",
                null,
                new BilingualText("Индекс на застаряване (2021)", "Ageing index (2021)"),
                new BilingualText("лица 65+ на 100 лица 0–14", "persons 65+ per 100 persons 0–14"),
                PopulationSource,
                ctx => Ratio100(SumAgeFrom(ctx.Population, 65), SumAgeRange(ctx.Population, 0, 14))),
            new(
                "census2021-employment-rate",
                "viridis",
                "percent",
                new BilingualText("Коефициент на заетост (2021)", "Employment rate (2021)"),
                new BilingualText("% от работната сила", "% of the labour force"),
                ActivitySource,
                ctx => Ratio(Category(ctx.Activity, "Заети"), Add(Category(ctx.Activity, "Заети"), Category(ctx.Activity, "Безработни")))),
            new(
                "census2021-higher-education-share",
                "plasma",
                "percent",
                new BilingualText("Дял на населението с висше образование (2021)", "Share of the population with higher education (2021)"),
                new BilingualText("% от населението", "% of population"),
                EducationSource,
                ctx => Share(Category(ctx.Education, "Висше образование"), ctx.Education?.Total)),
            new(
                "census2021-students-share",
                "magma",
                "percent",
                new BilingualText("Дял на учащите се (2021)", "Share of students (2021)"),
                new BilingualText("% от населението", "% of population"),
                EducationSource,
                ctx => Share(Category(ctx.Education, "Учащи"), ctx.Education?.Total)),
            new(
                "census2021-household-size",
                "viridis",
                null,
                new BilingualText("Среден брой лица в домакинство (2021)", "Average household size (2021)"),
                new BilingualText("лица", "persons"),
                HouseholdsSource,
                ctx => Ratio(Category(ctx.Households, "Лица в домакинствата"), ctx.Households?.Total)),
            new(
                "census2021-single-person-households-share",
                "inferno",
                "percent",
                new BilingualText("Дял на едноличните домакинства (2021)", "Share of single-person households (2021)"),
                new BilingualText("% от домакинствата", "% of households"),
                HouseholdsSource,
                ctx => Share(Category(ctx.Households, "1 лице"), ctx.Households?.Total)),
            new(
                "census2021-households-5plus-share",
                "plasma",
                "percent",
                new BilingualText("Дял на домакинствата с 5 и повече лица (2021)", "Share of households with 5+ persons (2021)"),
                new BilingualText("% от домакинствата", "% of households"),
                HouseholdsSource,
                ctx => Share(Category(ctx.Households, "5 и повече лица"), ctx.Households?.Total)),
            new(
                "census2021-rented-homes-share",
                "viridis",
                "percent",
                new BilingualText("Дял на жилищата под наем (2021)", "Share of rented dwellings (2021)"),
                new BilingualText("% от жилищата", "% of dwellings"),
                HousingSource,
                ctx => Share(Category(ctx.Housing, "Под наем"), ctx.Housing?.Total)),
            new(
                "census2021-second-empty-homes-share",
                "inferno",
                "percent",
                new BilingualText("Дял на вторите и празните жилища (2021)", "Share of second and empty dwellings (2021)"),
                new BilingualText("% от жилищата", "% of dwellings"),
                HousingSource,
                ctx => Share(Category(ctx.Housing, "Второ/празно жилище"), ctx.Housing?.Total)),
        };

        var lenses = new List<LensDefinition>(specs.Count);
        foreach (var spec in specs)
        {
            var values = new Dictionary<string, double?>(StringComparer.Ordinal);
            foreach (var feature in adm2.Features)
            {
                var obshtina = obshtinaToAdm2.FirstOrDefault(pair => pair.Value.ShapeId == feature.ShapeId).Key;
                var ctx = ContextFor(obshtina, population, education, activity, households, housing);
                values[feature.ShapeId] = ctx is null ? null : spec.Compute(ctx);
            }

            lenses.Add(new LensDefinition(
                spec.Id,
                "adm2",
                CensusYear,
                spec.Palette,
                spec.Titles,
                spec.Unit,
                Group,
                spec.SourceIds,
                spec.Id + ".json",
                values,
                spec.Format));
        }

        return new Census2021LensResult(lenses, reconciliations, obshtinasWithoutAdm2);
    }

    private static LensReconciliation ReconcileTheme(string lensId, Census2021Table table, double? publishedTotal)
    {
        var components = table.Municipalities.Values.Select(u => u.Total ?? 0).ToList();
        var published = publishedTotal ?? table.CountryTotal
            ?? throw new InvalidDataException($"Census 2021 table for '{lensId}' has no country total to reconcile against");
        if (publishedTotal is not null && table.CountryTotal is not null && Math.Round(table.CountryTotal.Value) != Math.Round(publishedTotal.Value))
        {
            throw new InvalidDataException(
                $"Census 2021 table for '{lensId}': the file's country row ({table.CountryTotal}) disagrees with the published total ({publishedTotal})");
        }

        return LensReconciliation.ForSum(lensId, "theme country total", components, published, 0);
    }

    private static Census2021Context? ContextFor(
        string? obshtina,
        Census2021Table population,
        Census2021Table education,
        Census2021Table activity,
        Census2021Table households,
        Census2021Table housing)
    {
        if (obshtina is null)
        {
            return null;
        }

        return new Census2021Context(
            population.Municipalities.TryGetValue(obshtina, out var p) ? p : null,
            education.Municipalities.TryGetValue(obshtina, out var e) ? e : null,
            activity.Municipalities.TryGetValue(obshtina, out var a) ? a : null,
            households.Municipalities.TryGetValue(obshtina, out var h) ? h : null,
            housing.Municipalities.TryGetValue(obshtina, out var d) ? d : null);
    }

    private static double? Category(Census2021Unit? unit, string label) =>
        unit is not null && unit.Categories.TryGetValue(label, out var value) ? value : null;

    private static double? Add(double? a, double? b) =>
        a is null || b is null ? null : a + b;

    private static double? Ratio(double? numerator, double? denominator) =>
        numerator is null || denominator is null || denominator == 0 ? null : numerator / denominator;

    private static double? Ratio100(double? numerator, double? denominator) =>
        numerator is null || denominator is null || denominator == 0 ? null : 100 * numerator / denominator;

    private static double? Share(double? numerator, double? denominator) => Ratio(numerator, denominator);

    /// <summary>Sums the 5-year age-band categories fully inside [minAge, maxAge] ("0-4", "85+" labels).</summary>
    private static double? SumAgeRange(Census2021Unit? unit, int minAge, int maxAge)
    {
        if (unit is null)
        {
            return null;
        }

        double? sum = null;
        foreach (var (label, value) in unit.Categories)
        {
            var match = BandRange.Match(label);
            if (!match.Success)
            {
                continue;
            }

            var lo = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            var hi = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            if (lo >= minAge && hi <= maxAge)
            {
                sum = sum is null ? value : sum + value;
            }
        }

        return sum;
    }

    /// <summary>Sums the age-band categories at or above minAge (including the open "85+" band).</summary>
    private static double? SumAgeFrom(Census2021Unit? unit, int minAge)
    {
        if (unit is null)
        {
            return null;
        }

        double? sum = null;
        foreach (var (label, value) in unit.Categories)
        {
            var range = BandRange.Match(label);
            if (range.Success && int.Parse(range.Groups[1].Value, CultureInfo.InvariantCulture) >= minAge)
            {
                sum = sum is null ? value : sum + value;
                continue;
            }

            var open = BandOpen.Match(label);
            if (open.Success && int.Parse(open.Groups[1].Value, CultureInfo.InvariantCulture) >= minAge)
            {
                sum = sum is null ? value : sum + value;
            }
        }

        return sum;
    }

    /// <summary>Sums the sex-by-age categories ("Мъже 20-24" / "Жени 20-24") for ages [minAge, maxAge].</summary>
    private static double? SumSexAge(Census2021Unit? unit, string sex, int minAge, int maxAge)
    {
        if (unit is null)
        {
            return null;
        }

        double? sum = null;
        foreach (var (label, value) in unit.Categories)
        {
            if (!label.StartsWith(sex + " ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var range = BandRange.Match(label.Substring(sex.Length + 1));
            if (!range.Success)
            {
                continue;
            }

            var lo = int.Parse(range.Groups[1].Value, CultureInfo.InvariantCulture);
            var hi = int.Parse(range.Groups[2].Value, CultureInfo.InvariantCulture);
            if (lo >= minAge && hi <= maxAge)
            {
                sum = sum is null ? value : sum + value;
            }
        }

        return sum;
    }

    /// <summary>Average age from the 5-year band categories (band midpoints; the open "85+" band uses 87.5).</summary>
    private static double? AverageAge(Census2021Unit? unit)
    {
        if (unit is null || unit.Total is null || unit.Total == 0)
        {
            return null;
        }

        double? weighted = null;
        foreach (var (label, value) in unit.Categories)
        {
            if (value is null)
            {
                continue;
            }

            var range = BandRange.Match(label);
            if (range.Success)
            {
                var midpoint = (int.Parse(range.Groups[1].Value, CultureInfo.InvariantCulture) + int.Parse(range.Groups[2].Value, CultureInfo.InvariantCulture)) / 2.0;
                weighted = weighted is null ? midpoint * value : weighted + (midpoint * value);
                continue;
            }

            var open = BandOpen.Match(label);
            if (open.Success)
            {
                var openMidpoint = int.Parse(open.Groups[1].Value, CultureInfo.InvariantCulture) + 2.5;
                weighted = weighted is null ? openMidpoint * value : weighted + (openMidpoint * value);
            }
        }

        return weighted is null ? null : weighted / unit.Total;
    }

    private sealed record LensSpec(
        string Id,
        string Palette,
        string? Format,
        BilingualText Titles,
        BilingualText Unit,
        IReadOnlyList<string> SourceIds,
        Func<Census2021Context, double?> Compute);

    private sealed record Census2021Context(
        Census2021Unit? Population,
        Census2021Unit? Education,
        Census2021Unit? Activity,
        Census2021Unit? Households,
        Census2021Unit? Housing);
}

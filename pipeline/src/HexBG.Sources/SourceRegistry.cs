namespace HexBG.Sources;

/// <summary>
/// The sources registry. Built-in entries are the sources listed in docs/SOURCES.md;
/// tests can register additional fixture sources.
/// </summary>
public sealed class SourceRegistry
{
    public const string EkatteId = "ekatte";
    public const string EkatteSpineId = "ekatte-spine";
    public const string EkatteLocationsId = "ekatte-locations";
    public const string GeoBoundariesAdm0Id = "geoboundaries-adm0";
    public const string GeoBoundariesAdm1Id = "geoboundaries-adm1";
    public const string GeoBoundariesAdm2Id = "geoboundaries-adm2";
    public const string CikPvr2026Tur1Id = "cik-pvr202610-tur1";
    public const string CikPvr2026Tur2Id = "cik-pvr202610-tur2";
    public const string CikParliament2026Id = "cik-pe202604";
    public const string NsiPopulationByMunicipalityId = "nsi-population-by-municipality";
    public const string NsiPopulationWorkingAgeId = "nsi-population-working-age";
    public const string NsiPopulation2025FinalId = "nsi-population-2025-final-press-release";
    public const string GraoSettlements20260915Id = "grao-settlements-2026-09-15";
    public const string GraoMunicipalities20261115Id = "grao-municipalities-2026-11-15";
    public const string GraoMunicipalities20260915Id = "grao-municipalities-2026-09-15";
    public const string AzUnemployment2025Id = "az-unemployment-2025";
    public const string NsiGdpRegional2024Id = "nsi-gdp-regional-2024";
    public const string NsiCensus2021PopulationId = "nsi-census2021-population";
    public const string NsiCensus2021EducationId = "nsi-census2021-education";
    public const string NsiCensus2021ActivityId = "nsi-census2021-economic-activity";
    public const string NsiCensus2021HouseholdsId = "nsi-census2021-households";
    public const string NsiCensus2021HousingId = "nsi-census2021-housing";

    private const string AzLicense =
        "Public sector information under ЗДОI — attribute Агенция по заетостта (see docs/SOURCES.md)";

    private const string NsiTimeSeries =
        "https://www.nsi.bg/sites/default/files/files/data/timeseries";

    private const string NsiCensus2021 =
        "https://www.nsi.bg/sites/default/files/files/data/census2021";

    private const string NsiLicense =
        "NSI Licence v2.0 (attribution) — see docs/SOURCES.md";

    private const string GeoBoundariesSnapshot =
        "https://www.geoboundaries.org/data/snapshots/1c423398df24ddf6e730b116567d2181c9782778d0459c3f3b76ca2f9f12b6bc/gbOpen/BGR";

    private const string GeoBoundariesLicense =
        "gbOpen — CC BY 4.0 / ODbL; attribution: geoBoundaries, https://www.geoboundaries.org/ — see docs/SOURCES.md";

    private const string CikLicense =
        "Open data under Directive 2019/1024 (transposed in ЗДОИ); updated database accepted by ЦИК decision 416-ПВР/27.10.2026 — see docs/SOURCES.md";

    private const string GraoTablesUrl = "https://www.grao.bg/tables.html";

    private const string GraoLicense =
        "Public sector information under ЗДОI and EU Directive 2019/1024; attribute ГРАО and МРРБ with the table date — see docs/SOURCES.md";

    private readonly Dictionary<string, SourceEntry> sourceMap;

    public SourceRegistry(IEnumerable<SourceEntry>? additional = null, bool includeBuiltIn = true)
    {
        this.sourceMap = new Dictionary<string, SourceEntry>(StringComparer.OrdinalIgnoreCase);
        if (includeBuiltIn)
        {
            foreach (var entry in BuiltIn())
            {
                this.sourceMap[entry.Id] = entry;
            }
        }

        if (additional is not null)
        {
            foreach (var entry in additional)
            {
                this.sourceMap[entry.Id] = entry;
            }
        }
    }

    public static SourceRegistry Default => new();

    public IReadOnlyCollection<SourceEntry> Sources => this.sourceMap.Values.OrderBy(s => s.Id, StringComparer.OrdinalIgnoreCase).ToList();

    public SourceEntry Get(string id) =>
        this.sourceMap.TryGetValue(id, out var entry)
            ? entry
            : throw new KeyNotFoundException($"Unknown source '{id}'. Registered: {string.Join(", ", this.sourceMap.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase))}");

    private static SourceEntry[] BuiltIn() => new[]
    {
        new SourceEntry(
            EkatteId,
            "ЕКАТТЕ classifier — EK_* files (NSI, Ekatte.zip)",
            "https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json",
            License: "NSI Licence v2.0 (attribution) — see docs/SOURCES.md",
            Notes: "Join spine for every dataset: ЕКАТТЕ codes.",
            FileName: "Ekatte.zip"),
        new SourceEntry(
            EkatteSpineId,
            "ЕКАТТЕ classifier — full territorial-units JSON export (NSI, nrnm.nsi.bg)",
            "https://nrnm.nsi.bg/ekatte/territorial-units/json",
            License: "NSI Licence v2.0 (attribution) — see docs/SOURCES.md",
            Notes: "All settlements keyed by ЕКАТТЕ with oblast/obshtina parent keys — the spine table for issue #2.",
            FileName: "ekatte-territorial-units.json"),
        new SourceEntry(
            EkatteLocationsId,
            "Settlement coordinates CSV extract (yurukov/Bulgaria-geocoding, settlements_loc.csv)",
            "https://raw.githubusercontent.com/yurukov/Bulgaria-geocoding/master/settlements_loc.csv",
            License: "Open reference tables (yurukov/Bulgaria-geocoding); underlying ЕКАТТЕ data under NSI Licence v2.0 — see docs/SOURCES.md",
            Notes: "lon/lat per ЕКАТТЕ code; joined onto the spine, never substituted.",
            FileName: "settlements_loc.csv"),
        new SourceEntry(
            GeoBoundariesAdm0Id,
            "geoBoundaries BGR ADM0 GeoJSON (country boundary)",
            $"{GeoBoundariesSnapshot}/ADM0/geoBoundaries-BGR-ADM0.geojson",
            License: GeoBoundariesLicense,
            Notes: "Administrative geometry for issue #2.",
            FileName: "geoBoundaries-BGR-ADM0.geojson"),
        new SourceEntry(
            GeoBoundariesAdm1Id,
            "geoBoundaries BGR ADM1 GeoJSON (28 districts / oblasti)",
            $"{GeoBoundariesSnapshot}/ADM1/geoBoundaries-BGR-ADM1.geojson",
            License: GeoBoundariesLicense,
            Notes: "Administrative geometry for issue #2.",
            FileName: "geoBoundaries-BGR-ADM1.geojson"),
        new SourceEntry(
            GeoBoundariesAdm2Id,
            "geoBoundaries BGR ADM2 GeoJSON (265 municipalities / obshtini)",
            $"{GeoBoundariesSnapshot}/ADM2/geoBoundaries-BGR-ADM2.geojson",
            License: GeoBoundariesLicense,
            Notes: "Administrative geometry for issue #2.",
            FileName: "geoBoundaries-BGR-ADM2.geojson"),
        new SourceEntry(
            CikPvr2026Tur1Id,
            "ЦИК open data — presidential election 25.10.2026, first round (export.zip: sections/protocols/votes)",
            "https://results.cik.bg/pvr202610/tur1/opendata/export.zip",
            License: CikLicense,
            Notes: "Elections lens (issue #6): sections keyed to ЕКАТТЕ with coordinates.",
            FileName: "cik-pvr202610-tur1-export.zip"),
        new SourceEntry(
            CikPvr2026Tur2Id,
            "ЦИК open data — presidential election 01.11.2026, second round (export.zip: sections/protocols/votes)",
            "https://results.cik.bg/pvr202610/tur2/opendata/export.zip",
            License: CikLicense,
            Notes: "Elections lens (issue #6): sections keyed to ЕКАТТЕ with coordinates.",
            FileName: "cik-pvr202610-tur2-export.zip"),
        new SourceEntry(
            CikParliament2026Id,
            "ЦИК open data — parliamentary election 19.04.2026 (export.zip: sections/protocols/votes)",
            "https://results.cik.bg/pe202604/opendata/export.zip",
            License: CikLicense,
            Notes: "Elections lens (issue #6): sections keyed to ЕКАТТЕ with coordinates.",
            FileName: "cik-pe202604-export.zip"),
        new SourceEntry(
            NsiPopulationByMunicipalityId,
            "NSI time series Pop_6.1.1 — population as of 31.12 by oblast, municipality, residence and sex (XLSX, sheets 2010-2025)",
            $"{NsiTimeSeries}/Pop_6.1.1_Pop_DR.xlsx",
            License: NsiLicense,
            Notes: "Direct file endpoint linked from nsi.bg/statistical-data/206/651 (issue #3). 2025 sheet = final data as of 31.12.2025; 2015 sheet feeds the 2015-2025 change. Joined to the ЕКАТТЕ spine by oblast/obshtina names.",
            FileName: "Pop_6.1.1_Pop_DR.xlsx"),
        new SourceEntry(
            NsiPopulationWorkingAgeId,
            "NSI time series Pop_6.1.10 — population under, at and over working age as of 31.12 by oblast, municipality and residence (XLSX, sheets 2010-2025)",
            $"{NsiTimeSeries}/Pop_6.1.10_Pop_DR.xlsx",
            License: NsiLicense,
            Notes: "Direct file endpoint linked from nsi.bg/statistical-data/206/642 (issue #3). 2025 sheet gives 65+ (над трудоспособна възраст) per municipality.",
            FileName: "Pop_6.1.10_Pop_DR.xlsx"),
        new SourceEntry(
            NsiPopulation2025FinalId,
            "NSI press release — Population and demographic processes 2025, final data (PDF; official national total 6,423,207 as of 31.12.2025)",
            "https://www.nsi.bg/file/35318/naselenie_i_demografski_procesi.pdf",
            License: NsiLicense,
            Notes: "Official publication behind https://www.nsi.bg/press-release/naselenie-i-demografski-procesi-2025-godina-okonchatelni-danni-9002 (issue #3). The reconciliation test compares the municipality sum against the published national total 6,423,207.",
            FileName: "naselenie_i_demografski_procesi_2025_final.pdf"),
        new SourceEntry(
            GraoSettlements20260915Id,
            "ГРАО population register — settlements by oblast, obshtina and settlement (t41nm, snapshot 15.09.2026)",
            "https://www.grao.bg/tna/t41nm-15-09-2026_2.txt",
            License: GraoLicense,
            Notes: $"Plain-text windows-1251 pipe-delimited table from {GraoTablesUrl}; quarterly settlement lens source for issue #4.",
            FileName: "grao-t41nm-15-09-2026_2.txt"),
        new SourceEntry(
            GraoMunicipalities20261115Id,
            "ГРАО population register — obshtini by oblast (t41ob, current 15.11.2026)",
            "https://www.grao.bg/tna/t41ob-15-11-2026_1.txt",
            License: GraoLicense,
            Notes: $"Plain-text windows-1251 pipe-delimited table from {GraoTablesUrl}; monthly municipality table.",
            FileName: "grao-t41ob-15-11-2026_1.txt"),
        new SourceEntry(
            GraoMunicipalities20260915Id,
            "ГРАО population register — obshtini by oblast (t41ob, snapshot 15.09.2026)",
            "https://www.grao.bg/tna/t41ob-15-09-2026_1.txt",
            License: GraoLicense,
            Notes: $"Same vintage as the settlement table; used only for the cross-file reconciliation in issue #4, from {GraoTablesUrl}.",
            FileName: "grao-t41ob-15-09-2026_1.txt"),
        new SourceEntry(
            AzUnemployment2025Id,
            "Employment Agency — 2025 annual labour-market review, godishni-danni-za-rbl-2025-g.xlsx (registered unemployment)",
            "https://www.az.government.bg/web/files/StatsFile/478/2308/godishni-danni-za-rbl-2025-g.xlsx",
            License: AzLicense,
            Notes: "XLSX published on the review page https://www.az.government.bg/bg/stats/view/4/478/ (issue #5). Sheets: registered unemployed by oblast (counts, with the national total) and unemployment rate by municipality (2025 annual average). Municipality-level unemployment is published only in the annual review; monthly bulletins are oblast-level PDFs.",
            FileName: "az-godishni-danni-rbl-2025.xlsx"),
        new SourceEntry(
            NsiGdpRegional2024Id,
            "NSI time series GDP_1.1.4 — GDP by economic sector and region (EUR), sheet 2024 (NUTS3 oblasts)",
            $"{NsiTimeSeries}/GDP_1.1.4_EUR.xlsx",
            License: NsiLicense,
            Notes: "Direct file endpoint of https://www.nsi.bg/bg/node/2215 (БВП - регионално ниво); announcement https://www.nsi.bg/announcement/bruten-vatreshen-produkt-bvp-regionalno-nivo-8921 (issue #5). NUTS3 breakdown confirmed in the export; columns I (GDP, million EUR) and J (GDP per capita, EUR).",
            FileName: "GDP_1.1.4_EUR.xlsx"),
        new SourceEntry(
            NsiCensus2021PopulationId,
            "NSI Census 2021 results — population by municipality, age bands, sex and citizenship (XLSX)",
            $"{NsiCensus2021}/census2021_population_municipality.xlsx",
            License: NsiLicense,
            Notes: "Census 2021 theme download linked from the Census 2021 results pages (issue #24). PARTIAL: the direct XLSX URL is resolved at build time; a moved file fails the download loudly, never substituted. Feeds the People lenses (average age, under 18, foreign nationals, sex ratio 20-39, dependency ratio, ageing index).",
            FileName: "census2021_population_municipality.xlsx"),
        new SourceEntry(
            NsiCensus2021EducationId,
            "NSI Census 2021 results — population by municipality, educational attainment and students (XLSX)",
            $"{NsiCensus2021}/census2021_education_municipality.xlsx",
            License: NsiLicense,
            Notes: "Census 2021 theme download (issue #24). PARTIAL: direct XLSX URL resolved at build time. Feeds the higher-education and students lenses.",
            FileName: "census2021_education_municipality.xlsx"),
        new SourceEntry(
            NsiCensus2021ActivityId,
            "NSI Census 2021 results — population by municipality and economic activity (employed / unemployed / inactive) (XLSX)",
            $"{NsiCensus2021}/census2021_economic_activity_municipality.xlsx",
            License: NsiLicense,
            Notes: "Census 2021 theme download (issue #24). PARTIAL: direct XLSX URL resolved at build time. Feeds the employment-rate lens.",
            FileName: "census2021_economic_activity_municipality.xlsx"),
        new SourceEntry(
            NsiCensus2021HouseholdsId,
            "NSI Census 2021 results — households by municipality and household size (XLSX)",
            $"{NsiCensus2021}/census2021_households_municipality.xlsx",
            License: NsiLicense,
            Notes: "Census 2021 theme download (issue #24). PARTIAL: direct XLSX URL resolved at build time. Feeds the household size, single-person and 5+ households lenses.",
            FileName: "census2021_households_municipality.xlsx"),
        new SourceEntry(
            NsiCensus2021HousingId,
            "NSI Census 2021 results — dwellings by municipality, tenure and occupancy (XLSX)",
            $"{NsiCensus2021}/census2021_housing_municipality.xlsx",
            License: NsiLicense,
            Notes: "Census 2021 theme download (issue #24). PARTIAL: direct XLSX URL resolved at build time. Feeds the rented-homes and second/empty-homes lenses.",
            FileName: "census2021_housing_municipality.xlsx"),
    };
}

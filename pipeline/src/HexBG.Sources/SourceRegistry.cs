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

    private const string GeoBoundariesSnapshot =
        "https://www.geoboundaries.org/data/snapshots/1c423398df24ddf6e730b116567d2181c9782778d0459c3f3b76ca2f9f12b6bc/gbOpen/BGR";

    private const string GeoBoundariesLicense =
        "gbOpen — CC BY 4.0 / ODbL; attribution: geoBoundaries, https://www.geoboundaries.org/ — see docs/SOURCES.md";

    private const string CikLicense =
        "Open data under Directive 2019/1024 (transposed in ЗДОИ); updated database accepted by ЦИК decision 416-ПВР/27.10.2026 — see docs/SOURCES.md";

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
    };
}

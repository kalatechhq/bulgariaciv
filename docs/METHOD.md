# Methodology (binding)

This page is the binding methodology for every issue in this repo. Read `docs/SOURCES.md` first: it lists every allowed data source with URL, licence, vintage and machine-readability status. Use only the sources listed there.

## Project rules

1. **Sources.** Every download is registered in the sources registry (`pipeline/src/HexBG.Sources/SourceRegistry.cs`) and recorded in `pipeline/manifest.json` with URL, download date, size and SHA-256. Downloads cache outside the repository (default `~/.hexbg/cache`, override with the `HEXBG_CACHE_DIR` environment variable); the cache is never committed.
2. **Join spine.** ЕКАТТЕ codes are the join spine across every dataset.
3. **Missing is null, never zero.** Suppressed or estimated values are marked. Any fallback (e.g. a municipality value standing in for a settlement) is counted and exposed to the web app.
4. **No areal interpolation in v1.0.** Hex values are sums of point-referenced statistics (settlements, election sections) and raster cells. Administrative statistics are displayed at their own level, never smeared onto hexes.
5. **One vintage per lens**, labelled with its year on the map and on the About page.
6. **Reconciliation tests.** Every lens has a reconciliation test: the national total must equal the published official total exactly, or the build fails. Print a reconciliation summary per lens.
7. **Never invent data.** When a scrape or download fails, stop and report; do not substitute an estimate.
8. **Idempotent pipeline.** One command runs the whole pipeline end to end; unchanged sources are not redownloaded.

## Stack

- Pipeline: C# on .NET 10 (`pipeline/`). Geometry: NetTopologySuite. Projections: ProjNet (Lambert azimuthal equal-area centred on Bulgaria, lat_0=42.7 lon_0=25.5, as specified in issue #2 — equal-area like EPSG:3035). Raster (#7): MaxRev Gdal (GDAL .NET bindings).
- Web app (#8): TypeScript with MapLibre GL JS, served as static files from Codeberg Pages. Blazor WebAssembly was considered and rejected: Codeberg Pages serves static files only, the trimmed WebAssembly runtime payload (2–8 MB) works against mobile LinkedIn traffic, and the map layer needs JavaScript interop regardless.

## Pipeline commands

From the repository root:

- `dotnet test pipeline/HexBG.sln` — run the xunit test harness (a fake fixture source proves the registry-to-manifest path end to end).
- `dotnet run --project pipeline/src/HexBG.Pipeline -- run` — fetch every registered source and write `pipeline/manifest.json` (idempotent; unchanged sources are served from the cache and not redownloaded).
- `dotnet run --project pipeline/src/HexBG.Pipeline -- fetch <sourceId>` — fetch one registered source, e.g. `fetch ekatte`.

`pipeline/manifest.json` is read directly by the web app: every lens shows its source, year and download date from it.

## Lenses

Each lens is one self-describing JSON file in `pipeline/out/lenses/` (schema in `web/src/lenses.ts`): `{ id, level, year, palette, titles, unit, sourceIds, file, values }`, values keyed by join key (hex id / ADM2 shapeID / ЕКАТТЕ) as `number | null`.

## Elections lens (#6)

Source: the ЦИК open-data `export.zip` of each round (the updated database accepted by ЦИК decision 416-ПВР/27.10.2026), registered per round in the sources registry (`cik-pvr202610-tur1`, `cik-pvr202610-tur2`, `cik-pe202604`). One vintage per round, labelled with its year on the map and on the About page.

- The loader (`HexBG.Lenses.CikExport`) reads the `Актуализирана база данни` folder of the zip: semicolon-separated `sections`/`protocols`/`votes` plus the party (and candidate) nomenclature, column layouts per each export's readme (presidential forms 24/25/26/28/29/30, parliamentary forms 24/26/28/30).
- Sections join the ЕКАТТЕ spine by their ЕКАТТЕ key and are hex-binned by their own lon/lat (point-referenced statistics summed into hexes — no areal interpolation).
- Turnout per section/hex/municipality/district is voted over (voters in the list + added in the supplementary pages). Leading candidate (presidential) or party (parliamentary) per cell is the max of valid votes; shares are of valid votes. Missing denominators are null, never zero.
- Sections whose ЕКАТТЕ is not in the spine (e.g. sections abroad, ЕКАТТЕ 100xxx/162xxx) or without usable coordinates are excluded from the hex/city views and counted, exposed in `pipeline/out/elections/<round>.json` and `summary.json` — never silently dropped.
- Reconciliation: the national totals computed from the export (lists, added, voted, valid votes) must equal the official totals published on the round's results page (`results.cik.bg/<round>/rezultati/`) exactly, or the build fails. The pipeline prints a reconciliation summary per round; the constants live in `HexBG.Lenses.CikRound` with the results-page URL.
- Output: per-round detail in `pipeline/out/elections/<roundId>.json` (counts, national totals, reconciliation, per-hex/per-obshtina/per-oblast aggregates) and web-app lens files in `pipeline/out/lenses/` (`<roundId>-turnout.json`, `<roundId>-leader.json`, level `hex`, values keyed by hex id).
### Population lens (issue #3), vintage 2025 (final data as of 31.12.2025, published 29.04.2026)

- Sources (registered, hashed in `pipeline/manifest.json`): NSI time series `Pop_6.1.1_Pop_DR.xlsx` (population by oblast, obshtina, residence, sex; sheets 2010–2025 — 2025 and 2015 are used), `Pop_6.1.10_Pop_DR.xlsx` (under/at/over working age by oblast, obshtina, residence; 2025 used for 65+), and the press-release PDF holding the official national total 6,423,207.
- The NSI files carry names, not codes, so rows are classified against the ЕКАТТЕ spine hierarchy (oblast row, then its obshtina rows). NSI dash variants ("Добрич - селска" vs the spine's "Добрич-селска") are normalized; a plain name alongside suffixed rows ("X-град"/"X-селска") is disambiguated by the urban/rural columns. Anything unrecognized fails the build.
- Lenses written: `population-2025`, `population-density-2025`, `population-change-2015-2025`, `population-over65-2025`, all at level `adm2` (keyed by geoBoundaries shapeID) with year label 2025. Density = 2025 population / municipality area from the ADM2 geometry in the equal-area projection.
- Reconciliation: the sum over the 265 municipalities and the file's own country row must both equal the published official total 6,423,207 exactly, or the build fails. The `run` command prints the reconciliation summary; `summary.json` carries it.
- Density spot-check: geometry area of the 265 mapped municipalities is 110,877.3 km², so national density is 6,423,207 / 110,877.3 = 57.9/km² — the same 57.9/km² NSI publishes for 31.12.2025 (6,423,207 over the official territory 110,993.6 km²). The geometry area differs from the cadastral area by ~0.1%; municipality densities use the geometry area consistently.

## Land-cover lens (CORINE 2024)

- **Source.** CORINE Land Cover 2024 accounting layer, registered as `corine-clc2024`: direct GeoTIFF on the EEA SDI public datastore, `https://sdi.eea.europa.eu/webdav/datastore/public/eea_r_3035_100_m_clc-2024-acc_p_2024_v21_r01` (resolved via the EEA SDI dataset record a65428d3-bd66-4b47-bcf9-6bfd6fa5df0c, DOI 10.2909/a65428d3-bd66-4b47-bcf9-6bfd6fa5df0c, datahub item DAT-214-en). Raster 100 m, EPSG:3035 (LAEA Europe), version 21 (released Sep 2026), single band, CLC class codes 111-523, nodata where unclassified. Licence: EEA standard re-use policy, https://www.eea.europa.eu/legal/copyright. See docs/SOURCES.md section 4 for the current download status.
- **Clip.** All raster reads are clipped to the national bbox: every pixel window is the intersection of the requested EPSG:3035 envelope (country polygon or hex polygon) with the raster bounds.
- **Zonal statistics.** For every land hex (polygon transformed LAEA-Bulgaria → WGS84 → EPSG:3035), count the raster cell CENTRES inside the hex polygon per CLC class code; nodata cells are excluded from the tally. Per-hex class shares are those counts as fractions of the classified cells. Hex values are sums of raster cells — direct measurements, no areal interpolation in v1.0.
- **Missing is null.** A land hex with zero classified raster cells gets null shares (and a null dominant class in `values`), never zero.
- **One vintage.** The lens is labelled 2024 (`out/lenses/landcover-2024.json`, `year: 2024`).
- **Area reconciliation.** The raster-derived country area — every raster cell whose centre is inside the ADM0 country polygon in EPSG:3035 (nodata included: it measures the polygon's area at cell resolution), each cell 100 m × 100 m = 1 ha — must match the sum of the land-hex areas (exact in the LAEA-Bulgaria plane) within a tolerance of **2% of the larger of the two areas**. The lens build throws — the build fails — when the difference is outside the tolerance, and the per-lens reconciliation summary (both areas, difference, tolerance) is printed by the pipeline and written to the lens file and `summary.json`. On Bulgaria-shaped geometry the boundary-hex effect is ~0.8% of the country area, so 2% leaves margin while still catching a wrong raster, CRS or country polygon.
- **Attribution.** "CORINE Land Cover 2024 (c) European Commission / EEA — EEA standard re-use policy, https://www.eea.europa.eu/legal/copyright".

## Known limitations

Any assumption that affects displayed values must be stated here.

- GRAO register rows are keyed by name, not ЕКАТТЕ: the settlement lens resolves them through the spine by normalized (oblast, obshtina, settlement name) with an explicit alias map (СОФИЯ/СОФИЙСКА, ДОБРИЧКА/ДОБРИЧ-ГРАД). Exact unique matches join; ambiguous (10 rows at 15.09.2026) and unmatched (21 rows, incl. Sofia quarters like СОФИЯ,КВ.БЕНКОВСКИ and (ГАРА X) rows) stay null and are counted and listed in the lens output — never guessed. Register zeros are null, never zero. GRAO’s own same-vintage tables disagree for БУРГАС and ТЪРГОВИЩЕ (listed deltas) — reported in the reconciliation summary, never smoothed.

- Change detection for cached downloads relies on the validators a server returns to a HEAD request (Content-Length, Last-Modified, ETag); all sent validators must agree with the cache. A source that republishes identical-size content without any validators is redownloaded (the safe direction), never silently reused.
- `results.cik.bg` sits behind Cloudflare bot management that answers .NET's TLS fingerprint with a 403 challenge (`Cf-Mitigated: challenge`). Downloads and HEAD validations for such hosts fall back to the system `curl` (`HexBG.Sources.Curl`), which passes the challenge; all other hosts stay on `HttpClient`. If curl is unavailable or fails, the download fails and the pipeline stops and reports — no substitute data.
- Population lens 2025, settlement level: NSI publishes settlement-level population as of 31.12.2025 only in INFOSTAT (a fragile web app, avoided per docs/SOURCES.md), so there are no settlement point values for this vintage. Hex values are therefore empty (missing is null) — hex aggregation sums point values only and never smears municipality values onto hexes (the aggregation is unit-tested). Settlement-level population comes from the GRAO register (issue #4) and census detail moves to the v1.1 lenses.
- Population lens 2025, age detail: 65+ is published per municipality (Pop_6.1.10, "над трудоспособна възраст") and ships as `population-over65-2025`. Under-18 and average age are not published for 2025 below national level (the 5-year age bands span 18; no sub-national average-age table), so they move to the v1.1 census lenses, per issue #3's fallback.
- Two ЕКАТТЕ obshtinas have no polygon in the geoBoundaries ADM2 snapshot used for geometry (PAZ39 Сърница, SFO58 Челопеч); their density is null and they are listed in `summary.json` (`populationLens2025.obshtinasWithoutAdm2`), never estimated.

## Credits

The hex-mosaic idea comes from Andrej Karpathy's usaciv; the statistical-lens design follows Jose Fresco Benaim's Hexpaña; HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4. Licence: MIT.

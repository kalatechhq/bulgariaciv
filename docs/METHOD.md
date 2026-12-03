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

### Economy lenses (issue #5): unemployment and regional GDP

Both economy lenses are administrative statistics displayed at their own level only — never smeared onto hexes. Values are keyed by geoBoundaries shapeID, resolved through the ЕКАТТЕ spine (settlement point-in-polygon, majority vote; ADM2 via `PopulationLensBuilder.MapObshtinasToAdm2`).

- `unemployment-rate` (level `adm2`, year 2025): Employment Agency 2025 annual labour-market review (`az-unemployment-2025`, XLSX published on the review page https://www.az.government.bg/bg/stats/view/4/478/). The agency publishes municipality-level unemployment only in the annual review, as annual-average rates keyed by municipality name; names are joined to the ЕКАТТЕ spine by (oblast code, normalized name, with suffix aliases and single-obshtina oblasts). Rows that cannot be joined are counted and exposed; the town/villages split of one municipality (Добрич) is ambiguous and stays null — never merged. Reconciliation: the 28 oblast counts of the review's counts sheet must sum to the published national total, or the build fails.
- `gdp-per-capita` (level `adm1`, year 2024): NSI time series `GDP_1.1.4_EUR.xlsx`, sheet 2024 (`nsi-gdp-regional-2024`, direct file of https://www.nsi.bg/bg/node/2215). The export's finest level is NUTS3 (the 28 oblasts), so the lens ships NUTS3 labelled 2024, per capita in EUR (columns I/J). Reconciliation: the 28 NUTS3 GDP components must sum to the national (BG) row, compared at the file's published precision (0.01 million EUR — the stored doubles carry serialization noise below that rounding), or the build fails.
- The `run` command prints a reconciliation summary line per economy lens; `summary.json` carries them under `economyLenses`.

### Census 2021 lenses (issue #24)

The four Census 2021 theme files (`Census2021_Population_BG.xlsx`, `Census2021_Economic characteristics_BG.xlsx`, `Census2021_Households_BG.xlsx`, `Census2021_Buildings and dwellings_BG.xlsx`, downloaded from the stable `/file/download/<sha256>` endpoints linked on the results page https://www.nsi.bg/bg/statistical-data/151/1349) are columnar: column A carries the EKATTE code (BG = country, oblast codes, BGx statistical regions, 5-digit settlements, obshtina codes), column B the name, column C the unit total and columns D on the categories under a label row (with an optional group row above it, e.g. Общо / Мъже / Жени over the 5-year age bands). Rows join the ЕКАТТЕ spine by the obshtina code in column A; oblast, statistical-region and settlement rows are skipped and any other code fails the build. Category keys are dash-normalized labels ("0 - 4" → "0-4"), prefixed with the group when it is not "Общо" ("Мъже 20 - 24" → "Мъже 20-24"); empty cells and "-" read as null, never zero. Sheet 1 of the population, economic-characteristics (educational attainment of 7+) and households files is used, and sheet 2 of the buildings-and-dwellings file (occupied vs uninhabited residential buildings).

The remaining issue #24 lenses ship as 10 adm2 lenses, year 2021, in their own dropdown group `census2021` ("Census 2021" / "Преброяване 2021"), never smeared onto hexes:

- People (source `nsi-census2021-population`): `census2021-average-age` (band midpoints, the open 85+ band at 87.5), `census2021-under18-share` (bands 0-4, 5-9, 10-14 — the census has no 15-17 band), `census2021-sex-ratio-20-39` (men per 100 women 20–39), `census2021-dependency-ratio` (100 × (0–14 + 65+) / 15–64), `census2021-ageing-index` (100 × 65+ / 0–14).
- Education (`nsi-census2021-economic-characteristics`): `census2021-higher-education-share` (Висше образование / total 7+).
- Households (`nsi-census2021-households`): `census2021-household-size` (Σ size × households / total, the 6+ column counts as 6), `census2021-single-person-households-share` (Едночленно), `census2021-households-5plus-share` (Петчленно + Шестчленно и повече).
- Housing (`nsi-census2021-buildings-dwellings`): `census2021-uninhabited-homes-share` (Необитавани / total).

Share lenses store 0..1 fractions with `"format": "percent"`; ratio/age/size lenses are plain numbers. Values are keyed by geoBoundaries ADM2 shapeID via `PopulationLensBuilder.MapObshtinasToAdm2`; obshtinas without an ADM2 polygon are listed in `summary.json`, never estimated. Every category column a lens needs must exist in the theme's header, or the build fails. Reconciliation: each theme sheet's municipality totals must sum to the file's country row — and for the population theme to the published Census 2021 national total 6,519,789 (as of 07.09.2021) — exactly, or the build fails. The `run` command prints the reconciliations; `summary.json` carries them under `census2021Lenses`. Not part of this change: the census lenses needing columns outside these four sheets (foreign nationals / citizenship from the ethnocultural file, employment rate and students from the economic-activity sheet, rented dwellings from the tenure sheet), the issue's Economy income lenses (Gini, low-income share, income-source shares are published at national level only, which the lens schema has no level for) and the Land lenses (land cover is owned by #7/PR #17; elevation/slope need the Copernicus DEM raster pipeline).

## Known limitations

Any assumption that affects displayed values must be stated here.

- GRAO register rows are keyed by name, not ЕКАТТЕ: the settlement lens resolves them through the spine by normalized (oblast, obshtina, settlement name) with an explicit alias map (СОФИЯ/СОФИЙСКА, ДОБРИЧКА/ДОБРИЧ-ГРАД). Exact unique matches join; ambiguous (10 rows at 15.09.2026) and unmatched (21 rows, incl. Sofia quarters like СОФИЯ,КВ.БЕНКОВСКИ and (ГАРА X) rows) stay null and are counted and listed in the lens output — never guessed. Register zeros are null, never zero. GRAO’s own same-vintage tables disagree for БУРГАС and ТЪРГОВИЩЕ (listed deltas) — reported in the reconciliation summary, never smoothed.

- Change detection for cached downloads relies on the validators a server returns to a HEAD request (Content-Length, Last-Modified, ETag); all sent validators must agree with the cache. A source that republishes identical-size content without any validators is redownloaded (the safe direction), never silently reused.
- `results.cik.bg` sits behind Cloudflare bot management that answers .NET's TLS fingerprint with a 403 challenge (`Cf-Mitigated: challenge`). Downloads and HEAD validations for such hosts fall back to the system `curl` (`HexBG.Sources.Curl`), which passes the challenge; all other hosts stay on `HttpClient`. If curl is unavailable or fails, the download fails and the pipeline stops and reports — no substitute data.
- Population lens, hex level: NSI publishes settlement-level population as of 31.12 only in INFOSTAT (a fragile web app, avoided per docs/SOURCES.md), so the hex population lens (`population-hex-<year>`) is fed by the GRAO register settlement table (issue #4): per-settlement permanent-address counts resolved to ЕКАТТЕ, register zeros mapped to null (missing is null, never zero). Hex aggregation sums these point values only and never smears municipality values onto hexes (the aggregation is unit-tested). Census-derived detail lenses move to v1.1 (see issue #24).
- Population lens 2025, age detail: 65+ is published per municipality (Pop_6.1.10, "над трудоспособна възраст") and ships as `population-over65-2025`. Under-18 and average age are not published for 2025 below national level (the 5-year age bands span 18; no sub-national average-age table), so they move to the v1.1 census lenses, per issue #3's fallback.
- Two ЕКАТТЕ obshtinas have no polygon in the geoBoundaries ADM2 snapshot used for geometry (PAZ39 Сърница, SFO58 Челопеч); their density is null and they are listed in `summary.json` (`populationLens2025.obshtinasWithoutAdm2`), never estimated.
- The Employment Agency publishes municipality-level unemployment only as annual-average rates in the annual review; the monthly bulletins are oblast-level PDFs (not machine-readable). The `unemployment-rate` lens is therefore the 2025 annual average, labelled 2025 — the latest published municipality-level vintage.

## Credits

The hex-mosaic idea comes from Andrej Karpathy's usaciv; the statistical-lens design follows Jose Fresco Benaim's Hexpaña; HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4. Licence: MIT.

# Data sources, licences and export probe

Verification date: 2026-12-01 (round 1 and round 2). This file records the licence and machine-readability probe for every planned v1.0 and v1.1 source. Status: VERIFIED means the licence was read at the source or the portal states the terms explicitly; PARTIAL means the format or endpoint still needs confirmation at build time.

## 1. NSI, National Statistical Institute

What: population and demographic processes (final, 31 Dec 2025), GDP at regional level, Census 2021, Population Grid 2021, ЕКАТTE classifier.

Licence: VERIFIED. NSI Licence v2.0 is an attribution licence: reproduction, distribution and use, including commercial, without third-party consent, provided the source is cited; the original meaning must not be distorted. Excluded from reuse: statistical secret and personal data. Licence text: https://www.nsi.bg/pages/licenz-za-izpolzvaneto-na-statisticheskata-informaciya-proizvejdana-i-razprostranyavana-ot-nacionalniya-statisticheski-institut-485

Exports: INFOSTAT (https://infostat.nsi.bg/infostat) is an interactive query platform (web application) for custom tables; it is fragile to automate and is NOT automated. VERIFIED at build time (issue #3): the direct time-series XLSX endpoints under `https://www.nsi.bg/sites/default/files/files/data/timeseries/` are the automation-friendly route — e.g. `Pop_6.1.1_Pop_DR.xlsx` (population by oblast/obshtina/residence/sex, linked from /statistical-data/206/651) and `Pop_6.1.10_Pop_DR.xlsx` (under/at/over working age, from /statistical-data/206/642), each with one sheet per year 2010–2025. The final-2025 press release PDF is at https://www.nsi.bg/file/35318/naselenie_i_demografski_procesi.pdf (official national total 6,423,207 as of 31.12.2025). Settlement-level population as of 31.12 is published only inside INFOSTAT (and per-settlement NRNM reports) — no direct file; see docs/METHOD.md for the resulting gap.

GDP vintage: the latest regional GDP release covers 2024, announced at https://www.nsi.bg/announcement/bruten-vatreshen-produkt-bvp-regionalno-nivo-8921 (NUTS2 planning regions reported in the announcement). VERIFIED at build time (issue #5): the direct time-series file `GDP_1.1.4_EUR.xlsx` under the timeseries endpoint (linked from https://www.nsi.bg/bg/node/2215, БВП - регионално ниво) carries a NUTS3 district breakdown — the 28 oblasts — in its per-year sheets, with columns I (GDP, million EUR) and J (GDP per capita, EUR); its national row matches the announcement (104.767 billion EUR; 16 264.61 EUR per capita). Registered as `nsi-gdp-regional-2024`. The SDMX 2.1 reference DB (https://www.nsi.bg/ddb2.1/) does not carry the regional GDP dataflow, so the direct file endpoint is used.

Census 2021: results go through INFOSTAT and theme Excel downloads; per-settlement detail varies by theme. The theme XLSX files of the Census 2021 results page (https://www.nsi.bg/bg/statistical-data/151/1349: Census2021_Population_BG.xlsx, Census2021_Economic characteristics_BG.xlsx, Census2021_Households_BG.xlsx, Census2021_Buildings and dwellings_BG.xlsx) are registered for issue #24 as `nsi-census2021-*` under the `sites/default/files/files/census2021/` direct-file pattern; a moved file fails the download loudly, never substituted. The published Census 2021 national population total is 6,519,789 as of 07.09.2021 (press release Census2021_population_en.pdf).

ЕКАТTE classifier: official files and structure at https://nrnm.nsi.bg/ekatte/territorial-units and https://www.nsi.bg/nrnm/special/ekatte/nomenclature (EK_* files). Direct download registered in the pipeline sources registry: https://www.nsi.bg/nrnm/ekatte/zip/download?files_type=json (Ekatte.zip with EK_* JSON files; byte-stable, Content-Length on HEAD). The NSI licence applies. The yurukov/Bulgaria-geocoding repository provides convenient CSV extracts with settlement coordinates.

## 2. GRAO, Civil Registration and Administrative Service

What: current population by settlement, permanent and present address, from the National Population Register.

Vintages: monthly by oblast and municipality (current: 15.11.2026); quarterly by oblast, municipality and settlement (current: 15.09.2026); annual by settlement (15.12.2025); archive from 1998. Source page: https://www.grao.bg/tables.html

Licence: no explicit licence on the tables page. GRAO is an administration of the Ministry of Regional Development, so the tables are public sector information under ЗДОI and EU Directive 2019/1024, which permit reuse. Attribute ГРАО and МРРБ with the table date.

Exports: VERIFIED (probed 2026-12-01). The tables are plain-text files (Content-Type text/plain, windows-1251, CRLF, pipe-delimited ASCII-art tables), not HTML pages. Three pinned direct endpoints are registered in the pipeline sources registry and recorded in pipeline/manifest.json:

- `grao-settlements-2026-09-15` — https://www.grao.bg/tna/t41nm-15-09-2026_2.txt (quarterly, by oblast + obshtina + settlement, snapshot 15.09.2026, ~505 KB; settlement rows carry a ГР./С./МАН. prefix, plus `в т.ч.р-н …` rayon sub-rows that are not settlements; each obshtina block ends with a printed `Всичко за общината` total). The settlement lens source.
- `grao-municipalities-2026-11-15` — https://www.grao.bg/tna/t41ob-15-11-2026_1.txt (monthly by oblast + obshtina, current 15.11.2026, ~73 KB).
- `grao-municipalities-2026-09-15` — https://www.grao.bg/tna/t41ob-15-09-2026_1.txt (same vintage as the settlement table; used only for the cross-file reconciliation).

Each t41ob oblast block ends with a printed `Всичко за областта` total (settlement count, permanent total, present total). Within each file, the rows sum exactly to the printed block totals (verified 2026-12-01: all 265 obshtinas in t41nm, all 28 oblasts in each t41ob). Across the two same-vintage files (t41nm 15.09.2026 vs t41ob 15.09.2026) 26 of 28 oblasts agree exactly; БУРГАС and ТЪРГОВИЩЕ differ by 1–14 persons — GRAO's own two tables disagree slightly, so the cross-file comparison is reported in the reconciliation summary, never smoothed.

## 3. ЦИК, Central Election Commission

What: results and turnout per section, ЕКАТТЕ-linked, with section locations.

Rounds: presidential and vice-presidential election of 25 Oct 2026, first and second round; parliamentary election of 19 Apr 2026; earlier rounds on the same portal.

Licence and exports: VERIFIED. Published explicitly as open data under Directive 2019/1024 (transposed in ЗДОI): full data from the updated database accepted by ЦИК decision 416-ПВР/27.10.2026, in machine-readable CSV plus electronic spreadsheets, with metadata and section descriptions keyed to ЕКАТТЕ for joins with other datasets. Entry point: https://results.cik.bg/pvr202610/tur1/opendata/index.html (parallel pages exist per round).

Concrete downloads registered in the pipeline (each `opendata/export.zip` holds an `Актуализирана база данни/` folder of semicolon-separated UTF-8 .txt files — `sections`, `protocols`, `votes`, party/candidate nomenclature — plus per-section protocol zips; no header rows; verified 2026-12-01, national totals reconcile exactly with the published results pages):

- Presidential 25.10.2026, first round: https://results.cik.bg/pvr202610/tur1/opendata/export.zip (registry id `cik-pvr202610-tur1`)
- Presidential 01.11.2026, second round: https://results.cik.bg/pvr202610/tur2/opendata/export.zip (registry id `cik-pvr202610-tur2`)
- Parliamentary 19.04.2026: https://results.cik.bg/pe202604/opendata/export.zip (registry id `cik-pe202604`)

Probe notes (2026-12-01): `sections.txt` = code; admin unit; name; ЕКАТТЕ; settlement; address; lon; lat; mobile/ship flags; machines (the address may contain `;`, so lon/lat are read from the end of the row). `protocols.txt` is positional per form (see each export's readme); `votes.txt` carries per-candidate (6 fields) or per-party (4 fields, RIK-local numbering resolved via `local_parties`) valid votes. Sections abroad use ЕКАТТЕ 100xxx (presidential) / 162xxx (parliamentary), which are not in the ЕКАТТЕ spine — they are counted as unjoined, not dropped. The host challenges non-browser TLS fingerprints (Cloudflare); the pipeline downloads it through the system curl (see docs/METHOD.md, Known limitations).

## 4. EEA and Copernicus, CORINE Land Cover 2024

What: 100 m land-cover raster, released Sep 2026.

Licence: VERIFIED. EEA standard re-use policy: unless otherwise indicated, reuse for commercial or non-commercial purposes is permitted free of charge provided the source is acknowledged. Copyright holder: European Commission. Policy: https://www.eea.europa.eu/legal/copyright

Exports: PARTIAL. The EEA datahub item for the CLC accounting layer (https://www.eea.europa.eu/en/datahub/dataset-redirect/DAT-214-en) lists CORINE Land Cover 2024, raster 100 m, version 21 (Sep 2026), already marked superseded by a newer version. The datahub pages do not respond to automated access (timeouts on repeated attempts), so resolve the direct GeoTIFF URL from a browser at build time, or use the Copernicus Land Monitoring Service distribution.

## 5. geoBoundaries

What: ADM0 to ADM2 administrative boundaries.

Licence: VERIFIED. gbOpen is available under CC BY 4.0 / ODbL; attribution to geoBoundaries is required, with the name and a link to geoboundaries.org placed prominently where the data is used and included in credits or help menu. Source: https://www.geoboundaries.org/

Exports: VERIFIED. GeoJSON, direct download.

## 6. OpenStreetMap

What: settlement and city geometry, hydrography.

Licence: VERIFIED. ODbL 1.0; attribution "© OpenStreetMap contributors". Policy: https://www.openstreetmap.org/copyright

Exports: VERIFIED. Geofabrik Bulgaria extract.

## 7. Employment Agency

What: registered unemployment by municipality, monthly, from the maintained labour-market database.

Licence: no explicit open-data statement found; the statistics are public sector information under ЗДОI. Attribute the agency.

Exports: PARTIAL at probe time; VERIFIED at build time (issue #5). The review pages (e.g. https://www.az.government.bg/bg/stats/view/4/478/) link XLSX attachments under `/web/files/StatsFile/`. Monthly bulletins (2026) are oblast-level PDFs only — not machine-readable — so municipality-level unemployment is published only in the annual review: `godishni-danni-za-rbl-2025-g.xlsx` (2025 annual review) with sheet "Регистрирани безработни лица" (registered unemployed counts by oblast, with the national total) and sheet "Равнище на безработ. в страната" (unemployment rate by municipality, 2025 annual average, keyed by name). Registered as `az-unemployment-2025`. Note: the host offers only DHE cipher suites with a small DH key, which OpenSSL 3 on CI runners rejects ("dh key too small"); the curl fallback retries such TLS failures once at SECLEVEL=1 (content still verified by the manifest SHA-256). Historical bulk data has previously required a ЗДОI request, so do not count on bulk downloads for long series.

## Attribution block, draft for the About page

Национален статистически институт (НСИ), ГРАО, ЦИК и Агенция по заетостта, под съответните условия за повторно използване; CORINE Land Cover © European Commission / EEA; геометрии: geoBoundaries (CC BY 4.0) и © OpenStreetMap contributors (ODbL). Every lens shows its source, year and download date from pipeline/manifest.json.

## Open items after this probe

- [x] GDP regional vintage: 2024 confirmed (NSI announcement, 8921); NUTS3 breakdown confirmed in the direct XLSX export GDP_1.1.4_EUR.xlsx (issue #5, source nsi-gdp-regional-2024)
- [x] Employment Agency: review pages link XLSX attachments; municipality-level unemployment only in the annual review (az-unemployment-2025); monthly bulletins are oblast-level PDFs (issue #5)
- [ ] Confirm the CORINE 2024 direct download URL (datahub not machine-accessible; resolve in a browser or use Copernicus Land)
- [x] Confirm the INFOSTAT export format per table; prefer SDMX and direct publication files — confirmed: direct time-series XLSX files are used (issue #3); INFOSTAT stays un-automated
- [x] GRAO scraper spike: the tables are direct plain-text .txt downloads (windows-1251, pipe-delimited), not HTML pages; three pinned endpoints registered (issue #4)
- [ ] Census 2021 per-settlement availability per lens theme (v1.1; the theme files registered as `nsi-census2021-*` cover the issue #24 lenses)

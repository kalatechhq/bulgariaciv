# Data sources, licences and export probe

Verification date: 2026-12-01 (round 1 and round 2). This file records the licence and machine-readability probe for every planned v1.0 and v1.1 source. Status: VERIFIED means the licence was read at the source or the portal states the terms explicitly; PARTIAL means the format or endpoint still needs confirmation at build time.

## 1. NSI, National Statistical Institute

What: population and demographic processes (final, 31 Dec 2025), GDP at regional level, Census 2021, Population Grid 2021, ЕКАТTE classifier.

Licence: VERIFIED. NSI Licence v2.0 is an attribution licence: reproduction, distribution and use, including commercial, without third-party consent, provided the source is cited; the original meaning must not be distorted. Excluded from reuse: statistical secret and personal data. Licence text: https://www.nsi.bg/pages/licenz-za-izpolzvaneto-na-statisticheskata-informaciya-proizvejdana-i-razprostranyavana-ot-nacionalniya-statisticheski-institut-485

Exports: INFOSTAT (https://infostat.nsi.bg/infostat) is an interactive query platform (web application) for custom tables; it is fragile to automate and is NOT automated. VERIFIED at build time (issue #3): the direct time-series XLSX endpoints under `https://www.nsi.bg/sites/default/files/files/data/timeseries/` are the automation-friendly route — e.g. `Pop_6.1.1_Pop_DR.xlsx` (population by oblast/obshtina/residence/sex, linked from /statistical-data/206/651) and `Pop_6.1.10_Pop_DR.xlsx` (under/at/over working age, from /statistical-data/206/642), each with one sheet per year 2010–2025. The final-2025 press release PDF is at https://www.nsi.bg/file/35318/naselenie_i_demografski_procesi.pdf (official national total 6,423,207 as of 31.12.2025). Settlement-level population as of 31.12 is published only inside INFOSTAT (and per-settlement NRNM reports) — no direct file; see docs/METHOD.md for the resulting gap.

GDP vintage: the latest regional GDP release covers 2024, announced at https://www.nsi.bg/announcement/bruten-vatreshen-produkt-bvp-regionalno-nivo-8921 (NUTS2 planning regions reported in the announcement). Confirm the NUTS3 district breakdown inside the SDMX export.

Census 2021: results go through INFOSTAT and theme Excel downloads; per-settlement detail varies by theme; verify per lens in v1.1.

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

Exports: RESOLVED direct URL, currently DISRUPTED at the EEA. The direct GeoTIFF on the EEA SDI public datastore, resolved via the EEA SDI dataset record a65428d3-bd66-4b47-bcf9-6bfd6fa5df0c (mirrored on data.europa.eu, DOI 10.2909/a65428d3-bd66-4b47-bcf9-6bfd6fa5df0c; datahub item DAT-214-en / a55d9224-a326-4cb1-9b9c-3a324520341a): https://sdi.eea.europa.eu/webdav/datastore/public/eea_r_3035_100_m_clc-2024-acc_p_2024_v21_r01 — CORINE Land Cover 2024 accounting layer, raster 100 m, EPSG:3035 (LAEA Europe), version 21 (released Sep 2026), 44 classes coded 111-523, TIFF. Registered in the pipeline as `corine-clc2024` (file `clc2024-acc-100m-v21.tif`). Status 2026-12: the URL returns HTTP 503 ("Temporary disruption to European Environment Agency online services"), the datahub pages hang and land.copernicus.eu is unreachable, so the download currently fails — the pipeline stops and reports (exit code 2, "download failed"), never substitutes an estimate, and the manifest records the source only after a real successful download. Retry at build time.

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

Exports: PARTIAL. Labour-market reviews and bulletins are published as HTML pages with municipality-level unemployment (example: https://www.az.government.bg/bg/stats/view/4/438/); no bulk download or machine-readable format found; scraping required. Historical bulk data has previously required a ЗДОI request, so do not count on bulk downloads for long series.

## Attribution block, draft for the About page

Национален статистически институт (НСИ), ГРАО, ЦИК и Агенция по заетостта, под съответните условия за повторно използване; CORINE Land Cover © European Commission / EEA; геометрии: geoBoundaries (CC BY 4.0) и © OpenStreetMap contributors (ODbL). Every lens shows its source, year and download date from pipeline/manifest.json.

## Open items after this probe

- [x] GDP regional vintage: 2024 confirmed (NSI announcement, 8921)
- [x] Confirm the CORINE 2024 direct download URL — resolved to the EEA SDI public datastore GeoTIFF above (EEA SDI dataset record a65428d3-...; currently HTTP 503, EEA-side disruption)
- [ ] Employment Agency: HTML confirmed, scraper needed, no bulk format
- [x] Confirm the INFOSTAT export format per table; prefer SDMX and direct publication files — confirmed: direct time-series XLSX files are used (issue #3); INFOSTAT stays un-automated
- [x] GRAO scraper spike: the tables are direct plain-text .txt downloads (windows-1251, pipe-delimited), not HTML pages; three pinned endpoints registered (issue #4)
- [ ] Census 2021 per-settlement availability per lens theme (v1.1)

# web

The HexBG web app (issue #8): a static, bilingual (Bulgarian/English) map of
Bulgaria built only from public data. TypeScript built with Vite into a plain
static bundle; MapLibre GL JS renders the map; d3 provides the scales and the
legend. No framework, no server-side code, no analytics, no accounts, no API.

The app reads the pipeline outputs copied into `public/data/` by
`scripts/collect-data.mjs` (run automatically by `predev`/`prebuild`):
`manifest.json` (every download with URL, date, size, SHA-256 — shown in the
provenance panel), `hexgrid.geojson`, `spine.json`, `summary.json`,
`admin/adm{0,1,2}.geojson` and `lenses/index.json` plus one self-describing
JSON file per lens. `public/data/` is gitignored and regenerated from
`pipeline/out/` on every dev/build — never commit generated data.

## Development

From the repository root, run the pipeline once so `pipeline/out/` exists:

```
dotnet run --project pipeline/src/HexBG.Pipeline -- run
```

Then, from this `web/` directory:

```
npm ci          # install dependencies (Node.js >= 20)
npm run dev     # collect-data, then vite dev server
npm test        # vitest unit tests
npm run typecheck
npm run build   # collect-data, vite build -> web/dist, then tsc --noEmit
```

If `pipeline/out/` is missing, `collect-data` exits 1 and prints the pipeline
command above; it never fabricates data.

## How lenses plug in

A lens is one self-describing JSON file dropped into `pipeline/out/lenses/`
by a lens PR: `{ id, level: hex|adm1|adm2|settlement, year, palette, titles,
unit, group?, format?, sourceIds, file, values }` where `values` maps join
keys (hex id / shapeID / ЕКАТТЕ) to `number | null` (`null` = missing,
hatched on the map). The optional `format` is `"number"` (default) or
`"percent"` for share lenses whose values are 0..1 fractions — the app
displays those as percentages in the tooltip, sidebar, extremes and legend.
The optional `group` key (`population`, `economy`, `census2021`, `elections`,
…) groups the lens in the dropdown; the web app orders the known groups
generic-first and puts unknown groups last under "Other". The Census 2021
lenses (issue #24) form their own `census2021` section.
`collect-data` copies each file to `public/data/lenses/` and writes
`index.json` with the lens metadata (without the values map). The app's lens
switcher reads the index and loads a lens file on demand; `sourceIds` must
exist in `manifest.json`, which feeds the per-lens provenance section.

## Publishing on Codeberg Pages (EU)

The app is fully static — no server — and is hosted in the EU by Codeberg
(Codeberg e.V., a non-profit association based in Berlin, Germany), which
serves the `pages` branch of a Codeberg repository. There is deliberately no
US-provider deploy config (no `render.yaml` or similar).

Publish steps, from the repository root after `npm run build` in `web/`:

```
# 1. Create the Codeberg repository (once), e.g. https://codeberg.org/<user>/hexbg
#    and enable Pages for it in the repo settings (Pages serves the 'pages' branch).

# 2. Clone the empty 'pages' branch and copy the built app into it:
git clone --branch pages git@codeberg.org:<user>/hexbg.git hexbg-pages
cp -r web/dist/. hexbg-pages/

# 3. Commit and push:
cd hexbg-pages
git add .
git commit -m "Publish HexBG web app"
git push origin pages
```

Codeberg Pages then serves the contents of that branch at
`https://<user>.codeberg.page/hexbg/` (or the repo's Pages URL). Repeat steps
2–3 after every change to publish a new build.

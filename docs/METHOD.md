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

## Known limitations

Any assumption that affects displayed values must be stated here.

- Change detection for cached downloads relies on the validators a server returns to a HEAD request (Content-Length, Last-Modified, ETag); all sent validators must agree with the cache. A source that republishes identical-size content without any validators is redownloaded (the safe direction), never silently reused.

## Credits

The hex-mosaic idea comes from Andrej Karpathy's usaciv; the statistical-lens design follows Jose Fresco Benaim's Hexpaña; HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4. Licence: MIT.

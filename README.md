# hexbg
HexBG is an interactive, bilingual (Bulgarian/English) lens explorer of Bulgaria built only from public data: equal-area hexagons for the whole country, districts, municipalities, settlements, and election sections, where every number comes from a reproducible pipeline that records the exact source, date, and hash behind each figure.

## Pipeline

C# on .NET 10 in `pipeline/`. From the repository root:

- `dotnet test pipeline/HexBG.sln` — run the test harness
- `dotnet run --project pipeline/src/HexBG.Pipeline -- run` — fetch every registered source and write `pipeline/manifest.json` (idempotent; unchanged sources are not redownloaded)
- `dotnet run --project pipeline/src/HexBG.Pipeline -- fetch ekatte` — fetch one registered source

Downloads cache outside the repository (default `~/.hexbg/cache`, override with `HEXBG_CACHE_DIR`); every download is recorded in `pipeline/manifest.json` with URL, date, size and SHA-256. Methodology and project rules: [docs/METHOD.md](docs/METHOD.md). Data sources, licences and vintages: [docs/SOURCES.md](docs/SOURCES.md).

Credits: the hex-mosaic idea comes from Andrej Karpathy's usaciv; the statistical-lens design follows Jose Fresco Benaim's Hexpaña; HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4. Licence: MIT.

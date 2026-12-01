# CLAUDE.md

HexBG is a hex-mosaic map of Bulgaria: a C# pipeline (`pipeline/`, .NET 10) that downloads registered open-data sources into a cache outside the repo and builds the ЕКАТТЕ spine, the administrative geometry and the equal-area hex grid, feeding a static web app (`web/`).

**The binding methodology is [docs/METHOD.md](docs/METHOD.md), and the allowed data sources are [docs/SOURCES.md](docs/SOURCES.md).** Read both before starting work. Use only the sources listed in `docs/SOURCES.md`, at the vintage it records.

## Rules for the coding agent

- **Sources first.** Read `docs/SOURCES.md` before touching data code; use only the sources it lists.
- **Every download is registered.** Each source lives in the sources registry (`pipeline/src/HexBG.Sources/SourceRegistry.cs`), and every download is recorded in `pipeline/manifest.json` with URL, download date, size and SHA-256. The download cache stays outside the repository (default `~/.hexbg/cache`, override with the `HEXBG_CACHE_DIR` environment variable) and is never committed.
- **ЕКАТТЕ codes are the join spine** across every dataset.
- **Missing is null, never zero.** Suppressed or estimated values are marked; any fallback (e.g. a municipality value standing in for a settlement) is counted and exposed to the web app.
- **No areal interpolation in v1.0.** Hex values are sums of point-referenced statistics (settlements, election sections) and raster cells; administrative statistics are displayed at their own level, never smeared onto hexes.
- **One vintage per lens**, labelled with its year on the map and on the About page.
- **Reconciliation tests.** Every lens has a reconciliation test: the national total must equal the published official total exactly, or the build fails. Print a reconciliation summary per lens.
- **Never invent data.** When a scrape or download fails, stop and report; do not substitute an estimate.
- **Idempotent pipeline.** One command runs the whole pipeline end to end; unchanged sources are not redownloaded.
- TDD, one behavior at a time: write a failing test, make it pass with the least code, refactor, commit.
- Name tests `Method_Scenario_ExpectedBehavior` in PascalCase, such as `Load_DuplicateEkatte_ThrowsInvalidDataException`, with one test class per class under test.
- StyleCop.Analyzers and the recommended .NET analyzers run in every build, warnings as errors, with their exceptions in `.editorconfig`. No underscores in field, local or parameter names; test names are the only identifiers with them.
- Features, not futures: build only what the current issue's tests need. No options, config keys, interfaces or extension points for anything out of scope or in a later issue.

## Development loop

Agents open, review and merge the PRs, with the `gh` CLI or the GitHub MCP server. Every issue goes through these steps:

1. Take the next open issue and branch `issue-N-<name>` (or `fix-<name>` / `chore-<name>`) from the latest `main`.
2. Red, green, refactor until every test the issue calls for passes.
3. Open the PR, ending its description with `Closes #N`. It lists the tests added and the counts of the full local `dotnet test pipeline/HexBG.sln` (Debug and Release) on the final commit.
4. A separate review pass checks the diff against `docs/METHOD.md`, `docs/SOURCES.md` and the rules above, and posts its findings on the PR as one comment: one numbered item per finding, with its severity (blocker, should-fix or nit) and what became of it, so the review and its resolution read from the PR itself. The opening session fixes the should-fixes before the merge and says so where the findings comment is.
5. Squash-merge when CI is green and the review approves; delete the branch after merging. You don't merge your own PR when the orchestrator owns the merge.

CI runs on every PR to `main`, on one Ubuntu runner (`.github/workflows/ci.yml`): it builds the whole solution — so the analyzers check every project with warnings as errors — and runs `dotnet test pipeline/HexBG.sln --configuration Release`. Run the full suite locally in both Debug and Release before opening a PR and again on the final commit, and report the counts in the PR description. A session that cannot run the suite says so in the PR.

## Behavioral guidelines
### 1. Think Before Coding

**Don't assume. Don't hide confusion. Surface tradeoffs.**

Before implementing:

- State your assumptions explicitly. If uncertain, ask.
- If multiple interpretations exist, present them - don't pick silently.
- If a simpler approach exists, say so. Push back when warranted.
- If something is unclear, stop. Name what's confusing. Ask.

### 2. Simplicity First

**Minimum code that solves the problem. Nothing speculative.**

- No features beyond what was asked.
- No abstractions for single-use code.
- No "flexibility" or "configurability" that wasn't requested.
- No error handling for impossible scenarios.
- If you write 200 lines and it could be 50, rewrite it.

Ask yourself: "Would a senior engineer say this is overcomplicated?" If yes, simplify.

### 3. Surgical Changes

**Touch only what you must. Clean up only your own mess.**

When editing existing code:

- Don't "improve" adjacent code, comments, or formatting.
- Don't refactor things that aren't broken.
- Match existing style, even if you'd do it differently.
- If you notice unrelated dead code, mention it - don't delete it.

When your changes create orphans:

- Remove imports/variables/functions that YOUR changes made unused.
- Don't remove pre-existing dead code unless asked.

The test: Every changed line should trace directly to the user's request.

### 4. Goal-Driven Execution

**Define success criteria. Loop until verified.**

Transform tasks into verifiable goals:

- "Add validation" → "Write tests for invalid inputs, then make them pass"
- "Fix the bug" → "Write a test that reproduces it, then make it pass"
- "Refactor X" → "Ensure tests pass before and after"

For multi-step tasks, state a brief plan:
```
1. [Step] → verify: [check]
2. [Step] → verify: [check]
3. [Step] → verify: [check]
```

Strong success criteria let you loop independently. Weak criteria ("make it work") require constant clarification.

---

**These guidelines are working if:** fewer unnecessary changes in diffs, fewer rewrites due to overcomplication, and clarifying questions come before implementation rather than after mistakes.

## Git practices

- **Branches.** `main` is protected: changes land only through PRs whose CI is green and whose review approved. Branches are short-lived, cut from the latest `main`, and named `issue-N-<name>`, `fix-<name>` or `chore-<name>`. Rebase on `main` before opening the PR; never force-push to `main`.
- **Commits.** Small and in TDD order: a commit with the failing test, then the commit that makes it pass, then any refactor. Messages follow Conventional Commits (`test:`, `feat:`, `fix:`, `refactor:`, `docs:`, `ci:`, `chore:`), with an imperative subject under 72 characters and a body, wrapped at 72 characters, that sums up what changed and why.
- **PRs.** One issue or less per PR. The title is a Conventional Commit, because squash-merge turns it into the commit on `main`. CI must be green before the merge; squash-merge, then delete the branch.
- **Ignored files.** `.gitignore` covers `bin/`, `obj/`, the download cache (`.hexbg-cache/`, `*.part`) and the derived artifacts (`pipeline/out/`). Only `pipeline/manifest.json` holds downloaded-source records in the repo.

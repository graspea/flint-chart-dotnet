# Generator

The generator in `generator/` reads the pinned `flint-chart` package and writes four things: the committed IR (`generator/ir/flint-ir.json`), the C# under `src/Graspea.Flint/Generated/`, the documentation that depends on the pinned version (the marked sections of `README.md` and the whole `docs/package/AGENTS.md`), and the fixture corpus under `tests/fixtures/` ([fixtures.md](fixtures.md)). The design is in [part 2 §7](design/02-sdk-serialisation-validation-codegen.md). This page lists the decisions the first run against `flint-chart@0.5.1` produced.

## Commands

```
cd generator
npm ci --ignore-scripts
npm test                 # node:test via tsx
npm run typecheck        # tsc, no emit
npm run generate         # extract, emit, fixtures
npm run generate -- --check   # drift check: writes nothing, lists every file a fresh run would change, exits 1
npm run fixtures         # the fixture step alone (with the probe record)
npm run crosscheck -- <flint-chart checkout>    # one-off, not in CI (fixtures.md)
npm run ir-diff -- <before.json> [after.json]   # markdown table; after defaults to ir/flint-ir.json
cd .. && dotnet build -warnaserror && dotnet test -f net11.0
```

| Step | What it does |
|---|---|
| `extract` | Sets `TZ=UTC` and loads `overrides.json`. Builds `IR.types` with the TypeScript checker, starting from `package.json` `types`, and `IR.catalog` from the runtime registries, plus a synthetic one for Image-Charts, which has no template registry: its chart types are the own keys of `IMAGE_CHARTS_TYPE_MAP` and its channels the `overrides.json` entry `imageChartsChannels`. It checks the sha256 of `src/image-charts/assemble.ts` and `chart-types.ts` against `imageChartsSource` (any of the values listed for a file), and records `acceptsLabel` on each property whose template def has an `accepts` predicate, checking the files `acceptsSource` lists for its key ([Accepting properties](#accepting-properties)). It probes which channels `assembleImageCharts` reads per chart type under the synthetic bases of `src/extract/channel-reads.ts` and checks them against `imageChartsReads` and `imageChartsChannels`. Diffs the result against the committed IR and records each removal in `retired.json` ([Retired members](#retired-members)). Writes `ir/flint-ir.json` canonically: sorted keys, two-space indent, LF, trailing newline. |
| `emit` | Reads only the IR and `overrides.json`. Checks property kinds and the entry, builder, enum, channel and property names (design §7.6), then writes `Generated/Constants`, `Generated/Options`, `Generated/Theming`, `Generated/Interaction`, `Generated/Updates` (from flint-chart 1.1), `Generated/Json`, `Generated/Tables`, the fluent facades `Generated/Builders`, `Generated/Enums` and `Generated/Entries`, and `Generated/catalog.json` (the IR `catalog` node, canonical JSON, packed as `catalog/catalog.json`). Removes stale `*.g.cs` files and rewrites `PublicAPI.Unshipped.txt` (hand-written lines are kept; generated lines are owned by the generator, including the `*REMOVED*` lines of [Removed public API](#removed-public-api)). Rewrites the marked sections of `README.md` and writes `docs/package/AGENTS.md` (see [Documentation](#documentation)). Writes the spec-to-C# name tables `src/Graspea.Flint.CSharp/Generated/NameTables.g.cs` and `Catalog.g.cs` (see [Spec-to-C# name tables](#spec-to-c-name-tables)). |
| `fixtures` | Runs in a process of its own (the seed and `TZ` are process-wide): `TZ=UTC`, Park-Miller seed 42 in place of `Math.random`, then `flint-chart/test-data`. Writes `cases.jsonl`, `expectations.jsonl`, `manifest.json` and the probe record `probes.json` ([Probes](#probes)) to `tests/fixtures/flint-chart@<version>/`, and an empty `known-failures.txt` when there is none ([fixtures.md](fixtures.md)). |

`npm run generate` is deterministic: a second run, or a run from an empty `Generated/` and `ir/`, leaves `git status` clean. `generate -- --check` runs the same steps without writing: it fails when the IR, `retired.json`, a generated file (including a stale `*.g.cs`, and the files under `src/Graspea.Flint.CSharp/Generated/` written by the csharp-names emitter of [design part 7](design/07-spec-to-csharp-tool-and-generator.md) §12.7), `PublicAPI.Unshipped.txt`, a marked `README.md` section, `docs/package/AGENTS.md` or a fixture file would change, or when the `generator/package.json` pin differs from the installed version.

### Retired members

`extract` appends every vanished chart type, backend template, channel, property, option value, semantic type and theme preset to `generator/retired.json` (design §7.8), with `lastSeenIn`, `retiredIn` and the removed IR node as `was`. A member upstream restores and later removes again is retired afresh: `extract` replaces its entry with the new removal (`src/retired.ts` `mergeLedger`), so `was`, `lastSeenIn` and `retiredIn` are those of the last removal, its lifetime starts again, and an earlier `deletedIn` goes. A run that removes nothing leaves the ledger as it is, so an entry a maintainer corrected stays. `emit` reads the entries whose path the IR no longer has (`src/retired.ts`):

- **Facades.** An entry is *obsolete* while the pin is in the breaking line it was retired in (design part 3 §8.4: `0.<minor>` before 1.0, `<major>` after it), so it lives at least the rest of that upstream minor line. The builders, enums, entries and constants put an obsolete member back from its `was` node and emit it under `[Obsolete("Removed in flint-chart <retiredIn>; ignored upstream. Deleted in the next breaking window.", DiagnosticId = "FLINT0001", UrlFormat = ".../docs/deprecations.md#{0}")]`, so it compiles with a warning and still writes its key. A member stays unmarked while another backend of the template still declares it; that backend's declaration is then the only one in its docs. An entry is *removed* once the pin enters the next breaking line, or when a maintainer set `deletedIn` (the version whose breaking window deleted it early); its member is no longer emitted and leaves a `*REMOVED*` line ([Removed public API](#removed-public-api)). An obsolete entry without `was` fails generation. The README and `docs/package/AGENTS.md` tables and the spec-to-C# name tables leave obsolete members out, so `flint-cs to-csharp` and the source generator write a retired key through `Property(...)` or `Encode(...)`.
- **Validator.** Every catalog entry (`catalog.…`), obsolete or removed, goes into `CatalogTables.Retired` and `Catalog.Retired` (IR path -> `retiredIn`), from which `ChartValidator` and the catalog checks report `retired_member` (FLINT117; [validation-codes.md](validation-codes.md)).
- **Option members.** A removed key of a generated option or theming class (`types.<Type>.props[<key>]`, directly or in a nested object; not a member of a union member, an array element, a record value or a wrapper) is recorded only when the options emitter can keep it: a number member (`src/retired.ts` `keepable`). Any other removed member is not recorded. Its lines are `*REMOVED*` ([Removed public API](#removed-public-api)), and outside a breaking window the pull request stays a draft until a maintainer extends `keepable` on `main` (the kept member is rendered like any member, so another kind needs only the predicate and a golden case) or a breaking window deletes it. While obsolete, the options emitter puts a recorded member back in its class from `was`, at its ordinal place, as two members:
  - `Retained<Name>`: a public, non-obsolete auto-property, hidden by `[EditorBrowsable(EditorBrowsableState.Never)]`, with the shipped member's key, type and attributes. It owns the key, so a document reads and writes exactly as with the shipped member, under any host options. The spec-to-C# name tables list it, so `flint-cs to-csharp` and the source generator write `Retained<Name> = …` and never an obsolete member.
  - `<Name>` (or its `renames` entry): the shipped name and type, `[JsonPropertyName("<key>")]` and `[JsonIgnore]` under the FLINT0001 attribute, reading and writing `Retained<Name>`. Its PublicAPI lines are the shipped ones, so no `*REMOVED*` line results. The `docs` entry at the member's path becomes its remark.

  Every obsolete member the emitter writes is `[JsonIgnore]`: System.Text.Json's source generator suppresses only CS0612 and CS0618, so a serialised FLINT000x member would fail every source-generated context that includes its class, the library's and a host's. Every ignored member carries the key's own `[JsonPropertyName]`: an ignored member still claims a name, its C# name or the host naming policy's form of it, and would drop an unknown key of that name instead of leaving it in `Extensions`. Both members go when the entry becomes removed; their lines are then `*REMOVED*`, in a breaking window.

  An entry whose class is not emitted is skipped. Either its parent was removed or retyped (the class's own lines are `*REMOVED*`), or the type is hand-written core: its parity test then fails, and the maintainer keeps the member by hand in the same shape. The sync report says "retention eligible; owner absent/not generated" for such an entry. An entry whose member upstream restored is ignored, as below. The facade catalog, `CatalogTables.Retired` and `Catalog.Retired` read only catalog entries.
- **Overrides entries at a kept member's path.** Its `docs` and `renames` entries apply while the member is emitted. Once it is not (its lifetime ended, or its class is no longer generated), they match nothing and fail generation like any stale entry. To clean up:
  1. Before the sync that ends the retention, or after its failed run, list the member's path in `pending` on `main`. While the entries still apply, this changes nothing.
  2. Dispatch the sync again.
  3. After it lands, remove the entries and the `pending` path.
- **Sync report.** "Retired members" lists each new entry (a path the pin's ledger does not have, or one whose `lastSeenIn` changed because upstream removed it again) with what the SDK does with it (kept under `[Obsolete]`, or removed, or, for an option member the options emitter did not put back, "retention eligible; owner absent/not generated"), and each entry whose lifetime ends with the new version.

An entry whose path is in the IR again (upstream restored the member) is ignored. On flint-chart 1.0.0 the eight entries of KPI Card and Map carry `deletedIn: "1.0.0"` ([deprecations.md](deprecations.md)), so no member is obsolete.

### Widened members

When upstream widens a member that shipped as `string?` or `double?` into a union, the `unions` entry that maps the union would change the member's signature. A `widened` entry at the same IR path keeps it compatible: `{ "name": "<NewProperty>", "was": "string" | "double", "read": "<member of the union type that holds the shipped form>", "widenedIn": "<flint-chart version>" }`. Where the `unions` entry applies, the options emitter names the union-typed property `name`. It owns the JSON key and is the member in the spec-to-C# name tables. While the pin is in the breaking line of `widenedIn`, the emitter also emits the shipped name with the shipped type, `[JsonPropertyName("<key>")]` and `[JsonIgnore]` under `[Obsolete(..., DiagnosticId = "FLINT0002")]`. Its setter assigns the new property: a string through the union type's implicit conversion from `string?`, a number through its conversion from `double`. Its getter reads `read`, null for a form the shipped type cannot hold. Its PublicAPI lines are the shipped ones, so no `*REMOVED*` line results. Both the explicit name and `[JsonIgnore]` are needed for the reasons given under [Retired members](#retired-members). In the next breaking line the facade goes (its lines become `*REMOVED*`) and the new property stays; keep the entry, which names it. A `widened` entry needs a `unions` entry at its path that is not `JsonNode`. One that matches nothing fails generation unless `pending` lists its path. A widened member of a hand-written type is kept by hand in the same shape (`ChartEncoding.Scheme`).

### Probes

The `fixtures` step also records the runtime facts the design cites as probed (null handling, the backends that apply the theme, the inference of the values .NET writes, the `Date.parse` results the validator relies on, and the channel types of `resolveChannelSemantics` that the validator ports: snapshots, among them 9 to 50 dates a month, a quarter or about two weeks apart and dates with a time of day, the rewritten `YearMonth` and `Date` spellings, the inferred date strings, each probe with its document, `channelTypeInputs`, against which `ChannelTypesTests` checks the validator's type resolution; what `convertTemporalData` writes into the first of two rows for a grid of values (ISO midnights and times of day with and without a zone, padded or out of range, and the spellings it rewrites) and semantic types, `temporalConversion`, against which `TemporalConversionTests` checks the table values the Excel rules read; the channels `assembleExcel` and `assembleImageCharts` read per chart type and base, `channelReads.reads`, and the channels the four layout assemblers read there that the template does not declare, `channelReads.layoutReads`, against which `ChannelReadsTests` checks the validator: under every base, an undeclared channel ignored is `unsupported_channel`, and on Excel and Image-Charts a channel read is not (except where `channelReads.effects` records that Excel reads it for the layout or the metadata only, and draws nothing from it: a read channel absent there changes drawn data or the throw); the bases are one fixture case per encoding shape, the smallest that assembles, and five synthetic ones; on the layout backends a channel read though undeclared is not asserted, because their shared layout reacts to some undeclared channels (legend space, label fit, band steps, palettes, facets), `src/extract/channel-reads.ts`) per upstream version, in `tests/fixtures/flint-chart@<version>/probes.json`. `test/probes.test.ts` keeps the record of the pinned version equal to a fresh run, and pins the documented facts to the record of the version the design, `docs/validation-codes.md` and the validator describe (`DOCUMENTED` in the test, 1.0.0 today; the Image-Charts facts and the temporal facts are pinned to the 1.0.1 record in blocks of their own). The sync report diffs the pin's record against the new version's and lists each changed fact as a `behavioural` row under "Behaviour probes", which adds `needs-attention`; a changed fact does not fail `npm test`. The .NET parity tests that read the record (`ChannelReadsTests`, `ChannelTypesTests`, `TemporalConversionTests`, in `tests/Graspea.Flint.Tests/Parity/`) read the pinned version's, so a sync that changes a fact the validator ports fails them until the validator follows; an answer the validator leaves undecided because only V8's `Date.parse` could give it is accepted only for the probes each test lists. A change of the Image-Charts reads fails `extract` all the same, because `overrides.json` `imageChartsReads` records them ([Failure policy](#failure-policy)). The maintainer then decides whether the SDK follows it, and moves `DOCUMENTED`, its expectations, the docs and the validator together.

### Removed public API

When a fresh run no longer emits a line of `PublicAPI.Shipped.txt` that the generator owns, `emit` writes that line with the `*REMOVED*` prefix of the PublicAPI analyzers into `PublicAPI.Unshipped.txt`, so the build reports no RS0017 for it. A line is the generator's when it belongs to a generated type (including the types of the generated files `emit` removes), a generated member of a hand-written type (`Chart.Line`) or a generated constant of a hand-written struct. This covers:

- a member or type dropped by the new IR (a retired template property, a theme member upstream removed); a removed number option member is kept instead ([Retired members](#retired-members));
- a retyped member: the shipped line with the old type is `*REMOVED*`, the new line is added (unless a `widened` entry keeps it, [Widened members](#widened-members));
- `FlintUpstream.Version` on every pin change, because its line carries the version.

Hand-written shipped API is never marked; a hand-written `*REMOVED*` line stays as it is. A `*REMOVED*` line of a generated symbol goes again when the symbol is emitted again. One whose type file is already gone (a second run) is no longer attributable and stays, so `generate` stays idempotent. At release the maintainer removes the `*REMOVED*` lines together with their shipped lines (`docs/maintainers.md`). A `*REMOVED*` line in a sync pull request is a breaking change: expected in a breaking window (design §8.4; an upstream minor before 1.0, an upstream major after it), a reason to stop and add `[Obsolete]` outside one. Generation still succeeds either way. The sync report lists the `*REMOVED*` lines the regeneration added (all but the `FlintUpstream.Version` line) under "Removed public API" and labels the pull request `breaking`; outside a breaking window it also adds `needs-attention` and keeps the pull request a draft, so it cannot be merged as it is.

## A new flint-chart version

The scheduled workflow `upstream-sync.yml` does this ([part 4](design/04-companion-upstream-watch-bot.md)); by hand it is the same steps on a branch with the bot's name:

```
git switch -c upstream/flint-chart-0.6.0
cd generator && npm ci --ignore-scripts
npm run install-upstream -- 0.6.0   # the gate, see below
npm run fixtures                    # forward-compat probe: the old model reads the new fixtures
dotnet test ../tests/Graspea.Flint.ContractTests -f net11.0 --filter Category=RoundTrip
npm run generate
cd .. && dotnet build -warnaserror && dotnet test
npm --prefix generator run ir-diff -- <(git show main:generator/ir/flint-ir.json)
```

`npm run install-upstream -- <version>` (`scripts/install-upstream.mjs`) stops at the first failure: `npm install --save-exact --ignore-scripts flint-chart@<version>` (no package code runs), `npm audit signatures` (registry signature and Sigstore provenance), then `scripts/verify-provenance.mjs`, which requires the provenance to name the package and tarball digest, the repository `microsoft/flint-chart`, the workflow `.github/workflows/npm-publish.yml` and the packument's `gitHead` as the commit. Last it writes `generator/mcp-pin.json`. Versions without provenance (0.1.0) fail the gate.

The generator tests that run against the installed package (`extract-dts`, `extract-registry`, `fixtures`, `naming-ir`, `emit-docs`) read the values that change with every upstream release, such as member lists and counts, from the committed IR and the fixture set of the pinned version, which the sync writes; the rules behind them are pinned on synthetic input. A probe fact is recorded per version and a change is reported, not failed by `npm test` ([Probes](#probes)); the .NET parity tests fail on it where the validator ports it. A crafted case outcome that `test/fixtures.test.ts` asserts stays pinned, so a sync that changes one fails `npm test` until a maintainer updates the fact and the SDK code that relies on it; every crafted case outcome is also held against the validator by `FixtureExpectationTests`, so a sync that changes one the validator ports fails the contract tests until the SDK follows.

The scripts in `generator/scripts/` are plain Node modules with `node:test` tests in `generator/test/`, run by `npm test`:

| Script | Used by | Does |
|---|---|---|
| `install-upstream.mjs`, `verify-provenance.mjs` | the bot's `generate` job and the manual path | the gate above |
| `pick-upstream-version.mjs` | the bot's `detect` job | the lowest stable version above the pin that is not skipped, the queued, stale and backport lists, and the inputs of the suggested tag |
| `upstream-report.mjs` (`npm run upstream-report`) | the bot's `generate` job | the pull request body and `result.json`: IR diff rows with a computed severity, labels, the suggested tag |
| `release-check.mjs` | `release.yml` | the tag grammar, the first three parts against `FlintUpstream.Version` and the pin, the CHANGELOG entry, the release title and body |
| `versions.mjs`, `gha.mjs` | the scripts above | version grammar; GitHub Actions outputs and process helpers |

## Documentation

`src/emit/docs.ts` writes the documentation that depends on the pinned version from the same IR as the C#, so the names in it cannot drift from the compiled surface.

`README.md` is hand-written except for the lines between `<!-- flint:generated:<id> start -->` and `<!-- flint:generated:<id> end -->`. Every id below appears exactly once; a missing, duplicated, unknown or reversed marker fails generation.

| Section id | Content |
|---|---|
| `upstream-badge` | the flint-chart badge (version from the IR, linked to the upstream release) and the CI badge |
| `upstream-version` | the "tracks" sentence under the install line |
| `chart-catalog` | one row per chart type: `ChartType` constant, `Chart` entry, backends, channels, properties |
| `semantic-types` | the semantic types grouped by category, with the constant name where it differs (`NameType`) |
| `mcp-commands` | the `mcp.json` snippet for `npx -y flint-chart-mcp@<version>` and the hosted endpoint |
| `agent-identifiers` | the real `FlintBackend`, `ChartType`, `Channel`, `SemanticType` and `ThemePreset` names, the `flint-chart-mcp` command and the upstream `flint-chart-author` skill at the pinned tag |

The NuGet badge (`vpre` or `v`) and the two `dotnet add package` lines are outside the markers; the release pull request sets them ([maintainers.md](maintainers.md)).

`docs/package/AGENTS.md` is generated whole: a header, the README `## For AI agents` section verbatim (marker lines removed), then the chart catalog and semantic types tables. `Directory.Build.props` packs it at the package root, next to `catalog/catalog.json`; `scripts/check-nupkg.sh` fails CI when either is missing from the package. `Directory.Build.props` also strips the marker lines from the packed copy of `README.md`.

`generator/mcp-pin.json` holds the `flint-chart-mcp` version for `mcp-commands` and the upstream git ref for links: `{"flint-chart": "<pin>", "flint-chart-mcp": "<version>", "upstreamRef": "<tag or commit>"}`. The gate script that installs a new upstream version (`npm run install-upstream -- <version>`) resolves both: `npm view flint-chart-mcp@<pin> version`, or the newest version below the pin; and the upstream tag equal to the pin, or the version's `gitHead` commit when upstream did not tag it (upstream tagged 6 of its first 12 versions). `generate` stays offline. The badge links the upstream release at the tag, or the commit tree; the skill link uses the same ref. Generation fails when `flint-chart` in the file differs from the IR version; when the two versions differ, the section says which version it uses and why.

Every C# block of `README.md` is a `#region readme:<name>` of `tests/Graspea.Flint.Tests/Readme/ReadmeExamplesTests.cs`, which compiles and runs it; a block without a region fails that test. `tests/contract-node/readme.test.js` assembles the quick-start JSON with the pinned `flint-chart`.

## Failure policy

Generation fails, naming the IR path, on:
- a construct the type mapping cannot map, including a reference to a named union that is not discriminated ([Discriminated unions](#discriminated-unions));
- a member-name or class-name collision, including the base or `Unknown<Alias>` class of a discriminated union that takes the name of a generated class, and a member interface of a discriminated union that is also referenced directly;
- a property whose kind differs across the backends of one template;
- an `overrides.json` entry that matches nothing, unless its path is listed in `pending`.
- a chart type of `IMAGE_CHARTS_TYPE_MAP` without an `imageChartsChannels` entry; an entry for a chart type outside the map, unless `pending` lists `catalog.chartTypes[<name>].backends.image-charts`; a mapped chart type that no other backend has (Image-Charts would add a builder); a listed channel that is `column` or `row`, or that no other backend of the template declares (a builder would gain a member);
- an Image-Charts source file (`src/image-charts/assemble.ts`, `src/image-charts/chart-types.ts`) whose sha256 is none of the values `imageChartsSource` lists for it: the throw rules (`src/Graspea.Flint/Validation/Rules/ImageCharts.cs`), `imageChartsChannels` and the channels the validator knows Image-Charts reads undeclared were reviewed against those files. Review them against the new files, then record the new values. A change in a `src/core` helper they call is left to the read probe below;
- channels that `assembleImageCharts` reads on a chart type that differ from `imageChartsReads`. Per chart type the read probe (`src/extract/channel-reads.ts`) binds each catalog channel to a text and to a number field, or removes it from the base, under each synthetic base the chart type assembles from (`x` a category and `y` a measure; `x` and `y` measures; `color` a slice and `size` a value; `y` a measure; `y` a category and `x` a measure), and counts it read when the URL or the throw changes; the fixtures step adds the fixture bases (`probes.json` `channelReads`). Also a chart type that assembles from none of the bases, an `imageChartsReads` entry for a chart type outside the map (unless `pending` lists `catalog.chartTypes[<name>].backends.image-charts`), and an `imageChartsChannels` channel the probe does not find read. Review the Image-Charts throw rules, `imageChartsChannels`, the undeclared-read exemptions and `docs/validation-codes.md` against the new behaviour, then record the probed channels. The probe toggles one channel at a time on three rows, so a read that needs two more channels bound together, many rows (overflow filtering) or other values is not caught;
- a property with an `accepts` predicate whose key has no `acceptsSource` entry; a file an entry lists that the package does not have, or whose sha256 is none of the values listed for it; an entry for a key that no property with an `accepts` predicate has, unless `pending` lists `acceptsSource[<key>]` ([Accepting properties](#accepting-properties)). The message names the C# predicate to port or review;
- an `assemble*` export of the package that the catalog does not cover: a new backend without a template registry.
- two generated type names that coincide (a builder, an enum or its value table), or an entry that takes the name of a hand-written `Chart` member (`Of`);
- two option values of one discrete property that give the same enum member;
- an open literal union whose struct name is a generated class name, or a literal of it that gives no C# name or a member the struct declares (`Value`, `ToString`, `Equals`, `GetHashCode`) or another literal's member;
- an enum name whose key repeats the template name (`RegressionRegressionMethod`), until `renames["<Template>/enum/<key>"]` names it;
- a `PublicAPI.Shipped.txt` that ships an enum's `Default` as anything but 0, or two members of one enum with the same number.

The fix is always one reviewed line in `generator/overrides.json`, which is validated against `overrides.schema.json`.

A `unions` entry applies only where the type mapping cannot map the construct; a member the mapping maps (a string-literal union, for example) keeps its mapped type, and the entry then matches nothing.

`pending` lists the IR paths of entries written ahead for a `flint-chart` version that is not pinned yet. It lists the entries the pin does not use (it is empty when the pin uses them all), and, until the sync that ends it, the path of a kept option member whose retention ends ([Retired members](#retired-members)), whose entries apply as before while the pin still emits the member. Such an entry may match nothing; once the pin has a construct at the path that needs it, it applies like any other entry. So the upstream-sync bot never edits `overrides.json`: the entries for the next version are reviewed on `main` first. Remove a path from `pending` once the pin uses its entry.

IR paths:
- `Type.member.member` for object members;
- `<Alias>[<literal>].member` for a member of an inline object of a discriminated union (`ChartUpdateOp[set-style].targets`); the member of a referenced interface keeps `Interface.member` (`FreeformCloneBody.targets`);
- `[]` for an array element;
- `{*}` for a record value;
- `catalog.chartTypes[<name>].backends.<backend>.properties[<key>]` for the catalog;
- `<Template>/property/<key>`, `<Template>/channel/<channel>` and `<Template>/enum/<key>` for template-level overrides (the last renames the enum of a discrete property);
- `<Template>/enum/<key>/<value>` renames one enum member; `<value>` is the raw string, or the JSON of another value (`[10,50]`). The wire value does not change.
- `catalog.chartTypes[<name>]`, `catalog.channels[<channel>]`, `catalog.semanticTypes[<name>]` and `catalog.themePresets[<id>]` rename one catalog constant (`ChartType`, `Channel`, `SemanticType`, `ThemePreset`); the wire value does not change.
- `acceptsSource[<key>]` in `pending` lets the `acceptsSource` entry of a property key that no pinned template gives an `accepts` predicate yet match nothing.

`category` lives on each backend entry (`catalog.chartTypes[<name>].backends.<backend>.category`), not on the chart type, because upstream's categories differ between backends (`Lines & Areas` on vegalite, `Line & Area` on the others).

## Channel count: 26, 27 or 29

All three numbers appear in upstream material. The generator takes the union, derives it at extraction time and never hard-codes it. The counts below are those of flint-chart 1.2.2.

| Set | Count | Difference |
|---|---|---|
| Core `channels` constant (`src/core/types.ts:29-38`) | 26 | `radius` and `angle` are in the constant, but no template declares them |
| Channels declared by templates (all backends) | 27 | adds `theta` (Excel and Image-Charts Pie and Donut Chart) and, from 1.1.0, `strokeWidth` (Vega-Lite and Plotly Map) and `text` (Vega-Lite and Plotly Map and Choropleth) |
| Constant plus declared channels: **the IR `catalog.channels`** | **29** | the 26 plus `strokeWidth`, `text` and `theta` |
| ...plus the members of `channelGroups` (`src/core/types.ts:40-46`) | 29 | adds nothing: `text`, the one group member outside the constant, is declared from 1.1.0 |

`Channel` therefore has 29 constants on 1.2.2, including `Theta`, `StrokeWidth` and `Text` (27 on 0.5.1 to 1.0.1, where 25 channels are declared, the IR has 27 and `channelGroups` adds `text` as a 28th that is not emitted). The unit test `GeneratedConstantsTests.Channel_ConstantsEqualTheIrChannelUnion` and the generator test `extract-registry` compare the constants and the union with the committed IR.

## Type mapping of the 0.5.1 d.ts

Emission starts at three roots. `AssembleOptions` goes to `Graspea.Flint` (`Generated/Options`). `ThemeSpec` goes to `Graspea.Flint.Theming` (`Generated/Theming`, 53 classes on 0.5.1). From 1.0.0, `InteractionSpec` (the type of `ChartAssemblyInput.interaction_spec`) goes to `Graspea.Flint` (`Generated/Interaction`), and so do the interaction preset options ([Interaction presets](#interaction-presets)). From 1.1.0, `ChartUpdate` (the element type of `ChartAssemblyInput.updates`) goes to `Graspea.Flint` (`Generated/Updates`); a version without it (1.0.1) has no such root. A named type reached from more than one root goes to `Graspea.Flint` (`Generated/Options`), like the hand-written shared `ContinuousMarkCrossSection`; the namespace follows from which roots reach the type, not from the order the emitter meets it (see [Namespaces](#namespaces)). `ChartAssemblyInput`, `ChartEncoding` and `SemanticAnnotation` are extracted for the parity test only. So are the anonymous core types, stored under their SDK names: `ChartData`, `ChartSpec`, `ChartSize` and `ContinuousMarkCrossSection`.

| Construct found | Where | Decision |
|---|---|---|
| `number \| {x, y, elasticity?, maxStretch?, seriesCountAxis?}` | `AssembleOptions.continuousMarkCrossSection`, and the same member flattened into `ThemeCompileDefaults` | override → hand-written `Graspea.Flint.ContinuousMarkCrossSection` (both paths) |
| `{width: number; height: number}` | `AssembleOptions.facetFixedPadding`, `ThemeCompileDefaults.baseSize/canvasSize/facetFixedPadding` | `dedup` → `Graspea.Flint.ChartSize`; the emitter checks the shape (two required numbers) |
| `SizeToken = string \| number` | `TypeRole.size` | override → `JsonNode` (a token such as `text.100` or a pixel number); written through `JsonNodePassThroughConverter` |
| `Record<string, unknown>` inside the index signature of `ThemeChartDefaults` | `ThemeChartDefaults{*}{*}` | override → `JsonNode`, giving `Dictionary<string, Dictionary<string, JsonNode?>>` with `VerbatimKeyDictionaryConverter<Dictionary<string, JsonNode?>>` |
| `Partial<Omit<ThemeSpec, 'extends' \| 'id' \| 'label' \| 'ink' \| 'type' \| 'variants'>>` (mapped type) | `ThemeVariant.then` | `flatten` → generated class `ThemeVariantThen` with the members the checker resolves (the 13 policy blocks); see the note below |
| `interface ThemeCompileDefaults extends Partial<AssembleOptions>` | `ThemeSpec.compileDefaults` | flattened by the checker into the 29-member class `ThemeCompileDefaults`; no override needed (design §7.4) |
| `ThemeGuard`, `NumericGuard` | `ThemeVariant.when` | plain interfaces with optional members; mapped without an override |
| `ThemeChartDefaults { [chartType: string]: … }` | `ThemeSpec.chartDefaults` | an interface with only a string index signature is a record → `Dictionary<string, …>` |
| String-literal unions, including aliases such as `Presence`, `Frequency` and `LegendPlacement` | throughout the theme tree | aliases are inlined; → `string?`, with the literals listed in `<remarks>` |
| `Record<number, T>` | for example 1.0.0 `ThemeInk.series.categoricalByCount` | → `Dictionary<int, T>` with `IntKeyDictionaryConverter<T>`; the keys stay JSON strings in the integer's invariant form (`"3"`), and reading fails on a key of another form (`"03"`, `"2.5"`), which would not write back as itself |
| `Record<'a' \| 'b', T>` and its `Partial` | for example 1.0.0 `ThemeInk.series.byMark` | → class `<Parent><Prop>` (`ThemeInkSeriesByMark`) with one member per key (`Bar`; `renames` at `<path>.<key>`), all of one value type: a named or scalar type as mapped, an object literal once as `<Parent><Prop>Value` (`ThemeInkSeriesByMarkValue`). A key outside the set goes to `Extensions`, as on every generated class |
| A union of string literals and `string` (`'series' \| 'text' \| string`) | for example 1.0.0 `PointGeometry.ink`, `ThemeMarks.point.ink` | → an extensible string struct, see below |
| A single string literal (`swatch?: 'auto'`) | `ThemeLegend.swatch` | → `string?` with the value in `<remarks>` |
| `[number, number]` | `ThemeMarks.sizeRange` | → `double[]?` |
| `T[]` / `Array<T>` | `furniture`, `placement`, `redundantChannels`, `dash`, … | → `T[]?` |
| Nested object literal | for example `ThemeInk.series.status` | nested class `<Parent><Prop>` (`ThemeInkSeriesStatus`) |
| `(typeof NAMES)[number]` over a `readonly [...]` tuple of string literals | 1.0.0 `InteractionEntry.type` (`InteractionPresetType`) | the extractor resolves it through the checker into a closed literal union, in tuple order; → `string?` with the literals in `<remarks>`. An indexed access that resolves to one object type is that object ([Extracted shapes](#extracted-shapes)); any other stays `unsupported` |
| `any`, `never`, unions of objects | `ChartAssemblyInput.data`, `chartProperties`, `encodings` | parity-only types are never emitted, so they need no override. A member of an emitted class declared `any` fails generation until a `unions` entry maps it to `JsonNode` |
| `readonly any[]` | from 1.2.2 `AssembleOptions.scaleRows`, `ThemeCompileDefaults.scaleRows` | a `unions` entry at the array's path maps the array as a whole to `JsonNode`, as for `readonly unknown[]`; without one, generation fails naming `<path>[]: any` |
| A non-generic alias of a union of objects (`SemanticTargetSelector`, `FilterValue`; from 1.1.0 `ChartUpdateOp`, `FreeformOverlayBody`, `UpdateTarget`) | 1.0.1 `InspectOptions.selector`, `FilterControlsOptions.initial{*}` | a named union in the IR ([Extracted shapes](#extracted-shapes)). A discriminated one is a class hierarchy ([Discriminated unions](#discriminated-unions)); any other is a `unions` entry at the referencing path, as an inline union is (the 1.0.0 entries below did not change) |
| `T \| null` as a member's declared type | 1.0.1 `ChartEncoding.title` (parity only); from 1.1.0 the `value` of the update ops | `nullable` in the IR, `null` left out of the type; a required one is written as `null` when unset ([Required nullable members](#required-nullable-members)) |
| `readonly unknown[]` | from 1.1.0 `RegionAnnotationSpec.x`, `ChartUpdateOp[set-order].values` | a `unions` entry at the array's path maps the array as a whole to `JsonNode`, as for an array of an unmappable union |
| A tuple of other than numbers (`readonly [unknown, unknown]`) | from 1.1.0 `UpdateDomain` at `ChartUpdateOp[set-viewport].value.x` | a `unions` entry at its path; without one, generation fails |

Named interfaces are keyed by their name in the IR. When two different interfaces with one name are reachable (for example from two declaration files), extraction fails and names both files, rather than mapping the second one onto the first one's shape.

Note on `ThemeVariant.then`: the `interaction` member it inherits from `ThemeSpec` is an inline object, so it becomes a second class, `ThemeVariantThenInteraction`, structurally equal to `ThemeSpecInteraction`. This is accepted. Reusing the class across a mapped type would need declaration-identity tracking in the emitter.

Every generated class has these properties:
- `sealed partial`, with `[JsonNumberHandling(Strict)]`;
- every member nullable, with `[JsonPropertyName]` and `WhenWritingNull` (`Never` for a [required nullable member](#required-nullable-members));
- `VerbatimKeyDictionaryConverter<T>` on map members (`IntKeyDictionaryConverter<T>` on number-keyed ones) and `JsonNodePassThroughConverter` on `JsonNode` members;
- a trailing `[JsonExtensionData] Dictionary<string, JsonElement>? Extensions`.

A union of string literals and `string` takes any string; the literals are the documented values. It becomes a `public readonly partial record struct` in the namespace of its member's class, with a constructor from `string`, a `Value`, a `static readonly` field per literal (`PointInk.Series`), like the constant structs, implicit conversions from `string` and from `string?` (a null string gives null, so `Ink = "#333"`, `Ink = PointInk.Series` and `Ink = null` all compile), value equality, `ToString()` returning the string, and a converter `Graspea.Flint.Serialization.<Name>Converter` that writes the plain string. The struct is named Pascal(last segment of the owner's IR path) + Pascal(member): `ThemeMarks.point.ink` gives `PointInk`, `PointGeometry.ink` gives `PointGeometryInk`. Members with the same literals in the same order share one struct, named by the shortest of their names (then ordinal), so on 1.0.0 both are `PointInk`. The member remarks list each literal with its property. A new member with the same literals and a shorter name would rename the struct; `PublicAPI.Shipped.txt` then fails the build (RS0017).

Every map value type (other than `JsonNode`) gets a `[JsonSerializable]` line in the generated `FlintMapJsonContext`, from which `VerbatimKeyDictionaryConverter<T>` resolves it; on 0.5.1 that is `Dictionary<string, JsonNode?>` (the `chartDefaults` values) and `string`, which is always listed.

Required upstream members are nullable too, because "omitted" and "null" are one state in C# (design §5.2).

### Interaction presets

`extract` reads a second entry point, `flint-chart/interactive` (package.json `exports["./interactive"].types`), in the same TypeScript program, and starts from its `InteractionPresetOptions`: one member per preset type (the 23 `InteractionPresetType` literals on 1.0.0, which `extract-dts` checks), whose type is the options that preset's factory takes. Upstream calls it the option shape of `interaction_spec` "so the JSON shape and the code shape cannot drift apart"; the link is in the types, so it is extracted, not hand-written. A version without the entry point has no presets.

The options emitter treats `InteractionPresetOptions` as a root it does not emit:

- each member type becomes a class in `Graspea.Flint` (`Generated/Interaction`): a named interface under its upstream name (`SelectOptions` for `select`, `brush-x`, `brush-y` and `brush-angle`; `NavigateOptions`), a mapped one as `<Preset>Options` (`LassoSelectOptions`);
- these classes have no `id` member: `InteractionPresetSpec` omits it, upstream rejects `options.id`, and the id lives on the entry. A nested class (`ContextMenuItem`) keeps its own `id`;
- `InteractionEntry` gets one factory per preset, `InteractionEntry.<Preset>(options, id)` (`InteractionEntry.Navigate(new NavigateOptions { Axes = "x", Pan = false })`), in `Interaction/InteractionEntry.Presets.g.cs`. It writes the typed options into the generic `Options` map through the source-generated `InteractionPresetJsonContext` (trimming- and AOT-safe); options without a member set write none. A preset with a required option (`hover-group-focus`, `linked-brush`, `context-menu`) takes its options; the others default to none. `Options` stays `Dictionary<string, JsonNode?>`, the escape hatch for a preset or option this version does not know.

The members the type mapping cannot map are `unions` entries (the 1.0.0 table above), so 12 of the 23 presets have at least one `JsonNode` or `string` member. The spec-to-C# name tables list each preset with its factory and class (`Presets`), and the conversion writes an entry through its factory when that writes the entry exactly; otherwise (an unknown preset, a key beside `type`, `id` and `options`, an empty options object) it writes `new InteractionEntry { … }`.

### Namespaces

The options emitter places every named object type before it emits anything: it walks the IR from each root, without passing through another root, and records which roots reach the type. Reached from one root, the type takes that root's namespace and folder; reached from more than one, `Graspea.Flint` and `Generated/Options`. A nested `<Parent><Prop>` class takes its parent's namespace, and every PublicAPI line names the type in that namespace. On 0.5.1 no named type is reached from both roots; on 1.0.0 `CanvasTreatment` is (`AssembleOptions.canvasTreatment` and `ThemeCompileDefaults.canvasTreatment`), so it is `Graspea.Flint.CanvasTreatment`. The walk follows references into named unions, so a type reached through a union from one root and directly from another is shared too.

### Extracted shapes

Three IR rules of the extractor that the emitter builds on:

- **`nullable`.** A member whose declared type node, looked through parentheses only, is a union with the `null` literal (`value: AnnotationSpec | null`, `title?: (string | null)`) gets `"nullable": true`; `null` is left out of its `type`, as before. An alias that includes `null` (`type MaybeNote = Note | null`) and a `null` inside another type (`Record<string, string | null>`) do not set it. On 1.0.1 the only such member is `ChartEncoding.title`, which is parity-only.
- **Named unions.** A non-generic type alias whose type maps to a union of at least two members, each an inline object, a reference to an object interface (not an index-signature-only one) or a reference to another such named union, is recorded as the named type `types[<alias>] = {kind: "union", members, doc?}`, with the alias's JSDoc, and referenced as `{kind: "ref", name: <alias>}`. Any other alias stays inlined (`ChartChrome = false | {...}`, `SizeToken = string | number`, an alias of one object). A named union is keyed by its name like an interface: a second declaration under the name fails extraction with both files. A named union may refer to itself, as an interface may: `Tree = {kind: 'leaf'} | {kind: 'node'; children: Tree[]}` records `children` as an array of `{kind: "ref", name: "Tree"}`. Any other alias met again while its own type is being mapped fails extraction, naming it, because an inlined alias cannot hold itself. On 1.0.1 these are `SemanticTargetSelector` (`InspectOptions.selector`, `InspectIndexOptions.selector`) and `FilterValue` (`FilterControlsOptions.initial{*}`), whose `unions` entries apply as before.
- **Indexed access to an object.** An indexed access that the checker resolves to one object type, not an array, a tuple, a function or an index signature (1.1.0 `SemanticTargetRef.visual: SemanticTarget['visual']`), is `{kind: "object", props}` with the checker's members. A union of string literals (`(typeof NAMES)[number]`, `Target['visual']['kind']`) is a closed literal union as before; any other indexed access is `unsupported`.

### Discriminated unions

A reference to a named union is discriminated when every member is an object (inline, or a reference to an object interface) and exactly one member name is required with a string literal type in every member, the literals distinct: `op` for `ChartUpdateOp`, `type` for `FreeformOverlayBody`. It becomes:

- an abstract base class `<Alias>` in the namespace and folder of the union's placement ([Namespaces](#namespaces)), with `[JsonConverter(typeof(<Alias>Converter))]`, a `private protected` parameterless constructor, so only the generated classes derive from it ([versioning.md](versioning.md)), and `public abstract string <Disc> { get; }` with `[JsonPropertyName("<disc>")]`; its summary is the alias's JSDoc, else "The `<Alias>` union.", its remarks list the derived classes, followed by `docs["<Alias>"]` when there is one. Like every `docs` entry it is a remark and never replaces the summary, so it says what the list does not;
- one `sealed partial` derived class per member, in the base's namespace and folder. A referenced interface keeps its name (`FreeformSvgBody`); an inline member is named Pascal(literal) + the last Pascal word of the alias (`ChartUpdateOp` → `SetStyleOp`, `AnnotateTextOp`; `FreeformOverlayBody` → `…Body`), or `renames["<Alias>[<literal>]"]`. Its summary is the interface's JSDoc, else the discriminator member's JSDoc (upstream documents an inline member there: `annotate-text` "A caption on one mark"); `docs["<Alias>[<literal>]"]` (or `docs["<Interface>"]`) adds a remark. Its first member is `public override string <Disc> => "<literal>";` with `[JsonPropertyName]` and `[JsonIgnore(Condition = JsonIgnoreCondition.Never)]`, then the member's other members under the usual rules, then `Extensions`;
- `sealed partial class Unknown<Alias> : <Alias>` with a constructor taking the discriminator string, for a value this version does not know; every other member goes to `Extensions`, and it is written as the discriminator, then `Extensions`. Its discriminator override is get-only with `Never` too;
- the converter `Graspea.Flint.Serialization.<Alias>Converter` (public, `[EditorBrowsable(Never)]`, like the other converters). Its logic is the hand-written `DiscriminatedUnion` (`src/Graspea.Flint/Model/Json/Converters/DiscriminatedUnion.cs`, unit-tested over test-only types in `DiscriminatedUnionTests`): it reads an object, fails with a `JsonException` carrying the member path when the value is not an object or the discriminator is missing or not a string, reads the derived class through the generated `FlintUnionJsonContext` (one `[JsonSerializable]` per derived class, the options of the other contexts), and an unknown discriminator as `Unknown<Alias>`; it writes through the same context, the discriminator first. It ignores the caller's options (design §5.1) and uses source-generated metadata only, so it is trimming- and AOT-safe. `FlintUnionJsonContext` is written only when a union exists.

The guarantee holds for a value typed as the base, which is how the model reaches one (a member typed `ChartUpdateOp`, `JsonSerializer.Serialize<ChartUpdateOp>(op, hostOptions)`). System.Text.Json reads `[JsonConverter]` from the declared type only, so a derived class serialized or read as its own type (`JsonSerializer.Serialize(new SetStyleOp(), hostOptions)`) does not reach the converter. It goes through the caller's options: the attributes on its members still hold (wire names, null handling, strict numbers), and the get-only discriminator is written even under `IgnoreReadOnlyProperties = true`, because it carries `JsonIgnoreCondition.Never`; but reading one does not check the discriminator, and a discriminator in the JSON that differs from the class's literal is dropped. The converter is not put on the derived classes: it reads and writes them through `FlintUnionJsonContext`, whose metadata would then call it again (`DiscriminatedUnionTests.DerivedClassAsItsOwnType_BypassesTheConverter`).

A member interface of a discriminated union that is also referenced directly fails generation: one class cannot be both. A reference to a named union that is not discriminated (`UpdateTarget = SemanticTargetRef | SemanticTargetSelector`) fails with the reason, like an inline union, until `unions` maps its path; an array of one maps as a whole through a `unions` entry at the array's path. The spec-to-C# name tables list each discriminated union ([Spec-to-C# name tables](#spec-to-c-name-tables)). No discriminated union is reachable on 1.0.1.

### Required nullable members

A member that is `nullable` and not optional (`value: AnnotationSpec | null` on an update op, which upstream reads as clearing the note, region or overlay of that name) carries `[JsonIgnore(Condition = JsonIgnoreCondition.Never)]` instead of `WhenWritingNull`, so an unset member is written as `null`; its remarks say so. An optional nullable member keeps `WhenWritingNull`. No emitted class has one on 1.0.1.

## `overrides.json` entries for 0.5.1

| Entry | Reason |
|---|---|
| `unions["AssembleOptions.continuousMarkCrossSection"]`, `unions["ThemeCompileDefaults.continuousMarkCrossSection"]` = `Graspea.Flint.ContinuousMarkCrossSection` | union of number and object; the hand-written class and its converter own the wire shape |
| `unions["TypeRole.size"]` = `JsonNode` | `string \| number` with different meanings (a token reference or a pixel size); writing a number as a string would change it |
| `unions["ThemeChartDefaults{*}{*}"]` = `JsonNode` | `unknown`: chart-property values are an open namespace, as `chartProperties` is |
| `unions["Radar Chart/property/filled"]` = `JsonNode` | `filled` is `binary` on vegalite and `discrete [true, false]` on echarts, chartjs and plotly; the only kind mismatch on 0.5.1 (design §7.4). It affects the builder method only: `RadarChartBuilder<TRow>.Filled(JsonNode? value)`, and no enum |
| `flatten` = `ThemeVariant.then` | mapped type, accepted as the generated class `ThemeVariantThen` |
| `dedup["Graspea.Flint.ChartSize"]` = the four `{width, height}` paths | one public size type instead of four structurally identical classes |
| `renames["Regression/enum/regressionMethod"]` = `RegressionMethod` | rule 3 gives `RegressionRegressionMethod`, which repeats the template name; generation fails on such a name until a rename names the enum (design §7.6 rule 3) |
| `renames["Tree/enum/orient/LR"]` = `LeftToRight`, `renames["Tree/enum/orient/TB"]` = `TopToBottom` | rule 4 gives `Lr` and `Tb`, which do not say what they mean; the wire values stay `"LR"` and `"TB"` |
| `renames["Boxplot/enum/whiskerMethod/minmax"]` = `MinMax` | rule 4 gives `Minmax`, which hides the two words of "Min–Max"; the wire value stays `"minmax"` (owner decision, 2026-10-17) |
| `renames["catalog.semanticTypes[Name]"]` = `NameType` | the semantic type `Name` would collide with the `Name` property of the `SemanticType` struct (design §7.6 rule 6) |
| `renames["catalog.themePresets[powerbi]"]` = `PowerBi`, `renames["catalog.themePresets[powerbi-light]"]` = `PowerBiLight` | rule 5 gives `Powerbi` and `PowerbiLight`, which do not spell the product name; the wire ids stay `"powerbi"` and `"powerbi-light"` (owner decision, 2026-10-17) |
| `docs["AssembleOptions.maxStretch"]`, `docs["ThemeCompileDefaults.maxStretch"]` | the real default is 1.5 (`src/core/compute-layout.ts:178` on 0.5.1, `:180` on 1.0.0); the d.ts says 2 |
| `docs["AssembleOptions"]` | Excel reads no `options` |
| `docs["ThemeSpec"]` | the theme is applied by Vega-Lite and Plotly only (recorded probe); `T:3013` says Vega-Lite only |
| `backendsApplyingTheme` = vegalite, plotly | recorded probe: an unknown preset throws only there, and output changes only there |
| `hostStateKeys` | the ten keys read even where undeclared (design §2); the list is not provably closed |
| `ignoredOptions` | `maxStretchX/Y`, `bandStepFitCapacityX/Y` and `facetColumns` are overwritten by the four layout backends. The member docs of `AssembleOptions` and `ThemeCompileDefaults` say so, and the IR carries the list for the validator |

## `overrides.json` entries for 1.0.0

| Entry | Reason |
|---|---|
| `unions["InteractionSpec.assistedTargeting"]` = `Graspea.Flint.AssistedTargeting` | `boolean \| AssistedTargetingOptions`; the hand-written class carries the boolean form (`AssistedTargeting = false`) and the object form, whose `details` (`boolean \| TargetDetailsOptions`) is the hand-written `TargetDetails`. `CoreParityTests` pins both object forms to the IR |
| `unions["InteractionEntry.options{*}"]` = `JsonNode` | `Record<string, any>`: the options of any preset, also one this version does not know; the typed options of each known preset come from `flint-chart/interactive` ([Interaction presets](#interaction-presets)) and are written into this map by its factory |
| `unions` = `JsonNode` at `SelectOptions.guide`, `BrushZoomOptions.guide`, `LinkedBrushOptions.guide`, `InspectOptions.guide`, `InspectIndexOptions.guide`, `InteractionPresetOptions.lasso-select.guide` | `GestureGuideOptions<TStyle> \| false`: an instantiated generic interface (the extractor maps no type arguments) or `false` |
| `unions` = `JsonNode` at `ClickGroupFocusOptions.groupBy`, `HoverGroupFocusOptions.groupBy`, `LinkedBrushOptions.groupBy` | `GroupBy = string \| readonly string[]` |
| `unions` = `JsonNode` at `InspectOptions.selector`, `InspectIndexOptions.selector`, `InspectIndexOptions.show` | unions of objects (`SemanticTargetSelector`; `'all' \| 'single' \| {series}`) |
| `unions` = `JsonNode` at `FilterControlsOptions.fields`, `FilterControlsOptions.initial{*}` | `readonly (string \| FilterFieldOptions)[]` (an array of an unmappable union maps as a whole) and `FilterValue = {in} \| {range}` |
| `unions` = `string` at `InspectOptions.mode`, `InspectOptions.cycle[]` | `InspectMode`: three literals and template literal types (`` `x${InspectOperator}` ``), all strings |
| `flatten` = `InteractionPresetOptions.click-annotate`, `InteractionPresetOptions.lasso-select` | `Omit<ClickAnnotateOptions, 'format'>` and `Omit<SelectOptions, 'mode'>`, accepted as `ClickAnnotateOptions` and `LassoSelectOptions` |

## `overrides.json` entries written ahead for 1.0.0

These `unions` entries were reviewed on `main` while 0.5.1 was pinned, then listed in `pending`: on 0.5.1 their paths are absent or string-literal unions (`TypeRole.weight`, `ThemeStructure.frame`, `baseline` and `grid.category/measure/zero`), which keep `string?`. flint-chart 1.0.0 uses every one of them, and `pending` no longer lists them. The hand-written types live in `Graspea.Flint.Theming`; each has implicit conversions from its JSON forms, so `Weight = "bold"` and `Frame = "quiet"` still compile, and a converter that owns the wire shape (unknown object members go to `Extensions`).

| Entry | Type | 1.0.0 construct |
|---|---|---|
| `ThemeStructure.frame`, `.baseline`, `.grid.category`, `.grid.measure`, `.grid.zero` | `RuleSpec` | `RuleSpec = Presence \| {presence?, style?, dash?, weight?, color?, layer?}` |
| `ThemeStructure.grid.minor` | `MinorGridSpec` | `Presence \| (Exclude<RuleSpec, Presence> & {divisions?, on?})` |
| `TypeRole.weight`, `ThemeSource.leadInWeight`, `ThemeSource.credit.weight` | `TypeWeight` | `TypeWeight`: nine keywords or the numbers 100 to 900 |
| `ThemeMarks.group.gap/spacing`, `BandGeometry.group.gap/spacing`, `ThemeLabelFit.rowLimit/turnedLimit` | `ThemeLength` | ``number \| `${number}px` `` (`GapSize`) and ``number \| `${number}%` `` |
| `ThemeLabels.overflow` | `LabelOverflow` | `LabelFitStep \| LabelFitStep[]` |

## `overrides.json` entries for 1.0.1

| Entry | Reason |
|---|---|
| `imageChartsChannels` | Image-Charts has no template registry. Per chart type of `IMAGE_CHARTS_TYPE_MAP` it lists the channels `assembleImageCharts` reads that another backend of the template also declares, so no builder gains a member in a release of the same upstream version (`docs/versioning.md`): `x`, `y`, `color` on Bar, Stacked Bar, Line, Area, Radar Chart, Sparkline and Scatter Plot; `x`, `y`, `group`, `color` on Grouped Bar Chart; `size`, `color`, `theta` on Pie and Donut Chart. `column` and `row` are left out, because the assembler throws on a bound facet. `group` on the other chart types and the `x` and `y` fallbacks of Pie and Donut are read but declared by no other backend, so they are left out too; the validator does not report those as `unsupported_channel` (`ImageCharts.ReadsUndeclared`, mirrored in `CatalogCheck`) |
| `imageChartsReads` | Per chart type of `IMAGE_CHARTS_TYPE_MAP`, the channels the read probe finds `assembleImageCharts` of flint-chart 1.0.1 reading under any base: `color`, `column`, `group`, `row`, `x`, `y` on every chart type but Pie and Donut Chart, which read `color`, `column`, `row`, `size`, `theta`, `x`, `y` (`column` and `row` only to throw). `extract` fails when the probe differs ([Failure policy](#failure-policy)); `probes.json` keeps the reads per base ([Probes](#probes)) |
| `imageChartsSource` | The reviewed sha256 of `src/image-charts/assemble.ts` and `src/image-charts/chart-types.ts`: those of flint-chart 1.0.1, the files the Image-Charts rules, `imageChartsChannels` and the validator's undeclared-read exemptions were written from. A file may list several reviewed values (`["<sha256>", "<sha256>"]`), any of which is accepted: a file that changed between upstream versions without changing what those parts were read from keeps its earlier value beside the new one. `extract` fails when the installed files differ ([Failure policy](#failure-policy)); a change in the `src/core` helpers they call is left to the read probe (`imageChartsReads`). `assemble.ts` also lists the value reviewed for flint-chart 1.1.0 and 1.1.1 ([Image-Charts review for 1.1.0](#image-charts-review-for-110)) and the one reviewed for 1.2.0, 1.2.1 and 1.2.2 ([Image-Charts review for 1.2](#image-charts-review-for-12)) |
| `docs["AssembleOptions"]` | neither Excel nor Image-Charts reads `options` |
| `docs["ThemeSpec"]` | Image-Charts ignores `theme_spec` too (recorded probe against 1.0.1) |

## `overrides.json` entries written ahead for flint-chart 1.1.1

These entries were reviewed on `main` while 1.0.1 was pinned. Each path was listed in `pending`, because 1.0.1 has none of these constructs: no update model, no `sparseFill`, `titleWrap`, `notes`, `regions` or `enclosures` option, no `InteractionSpec.defaults`, no Map `mapStyle` and no `accepts` predicate. flint-chart 1.1.1 uses every one of them. On 1.1.1 every one of these entries applies, so `pending` is empty (`npm run generate -- --check` fails on an entry that matches nothing) and a later sync lists a path there only for an entry written ahead of its pin. The hand-written types (`src/Graspea.Flint/Model/`, `Theming/TypeWeight.cs`) each have a converter that owns the wire shape and keeps unknown object members in `Extensions`. Their spec-to-C# rows are in `NameTables.UnionObjectForms`.

| Entry | Type | 1.1.1 construct and reason |
|---|---|---|
| `unions["AssembleOptions.sparseFill"]`, `unions["ThemeCompileDefaults.sparseFill"]` | `Graspea.Flint.SparseFill` | `boolean \| { share?, barCap?, pointCap? }` (numbers); implicit `bool`, object initializer |
| `unions["AssembleOptions.titleWrap"]`, `unions["ThemeCompileDefaults.titleWrap"]` | `Graspea.Flint.TitleWrap` | `boolean \| { floor?, minWidth?, overhang? }` (numbers); implicit `bool`, object initializer |
| `unions["InteractionSpec.defaults"]` | `Graspea.Flint.InteractionDefaults` | `InteractionDefaults = boolean \| { tooltip?, legend? }` (booleans), upstream's own name |
| `unions["AssembleOptions.notes[].key{*}"]`, `unions["ThemeCompileDefaults.notes[].key{*}"]` | `JsonNode` | `key: Record<string, unknown>`: the fields of the noted row, any JSON value |
| `unions["AssembleOptions.regions[].x"]`, `.y`, and the same two under `ThemeCompileDefaults` | `JsonNode` | `readonly unknown[]`: two bounds (either `null`) on a continuous axis, or the categories on a banded one |
| `unions["AssembleOptions.enclosures[].targets"]`, `unions["ThemeCompileDefaults.enclosures[].targets"]` | `JsonNode` | `targets: readonly unknown[]`. The option declares `unknown`, not `UpdateTarget`: the interactive renderer copies the targets of its first `annotate-enclosure` updates here |
| `unions["ChartOverlaySpec.data.values[]{*}"]`, `unions["ChartUpdateOp[set-data].value.rows[]{*}"]` | `JsonNode` | `readonly Record<string, unknown>[]`: overlay or chart rows, any JSON value per field |
| `unions["UpdateRegionSelector.key{*}"]` | `JsonNode` | `key: Record<string, unknown>`: the row fields that name a region of a multi-level projected chart |
| `unions["ChartUpdateOp[set-order].values"]` | `JsonNode` | `readonly unknown[]`: an array of `unknown` maps as a whole ([Type mapping](#type-mapping-of-the-051-dts)) |
| `unions["ChartUpdateOp[set-viewport].value.x"]`, `.value.y` | `JsonNode` | `UpdateDomain = readonly [unknown, unknown]`: a tuple whose elements are not numbers |
| `unions["RegionAnnotationSpec.x"]`, `unions["RegionAnnotationSpec.y"]` | `JsonNode` | `readonly unknown[]`, as for the `regions` option |
| `unions["FreeformOverlayTransform.scale"]` | `JsonNode` | `number \| { x, y }` |
| `unions["FreeformSvgBody.content"]` | `string` | `string \| SVGElement`: only the string is JSON (upstream: "SVG markup is serializable; SVGElement supports local application components") |
| `unions["NoteTextStyle.fontWeight"]`, `unions["OverlayStyleSpec.fontWeight"]` | `Graspea.Flint.Theming.TypeWeight` | `number \| 'normal' \| 'bold'`: the keyword or number form of the theme's font weight. `normal` is not one of the keywords `TypeWeight` documents, but its converter keeps any string |
| `unions["OverlayStyleSpec.strokeDash"]` | `Graspea.Flint.StrokeDash` | `readonly number[] \| 'dash' \| 'dashed' \| 'dot' \| 'dotted'`: a keyword or dash lengths, with implicit conversions from `string` and `double[]`. The member is written `Graspea.Flint.StrokeDash? StrokeDash`, qualified because the property has the type's name |
| `unions["ChartUpdateOp[annotate-text].target"]`, `unions["ChartUpdateOp[set-annotation].target"]` | `Graspea.Flint.UpdateTarget` | `UpdateTarget = SemanticTargetRef \| SemanticTargetSelector`. This is a named union that is not discriminated: upstream tells the forms apart by which members are present (`src/core/target-selector.ts`). The hand-written class keeps every form, with the factories `UpdateTarget.Key` and `UpdateTarget.Where` for the selectors |
| `unions["ChartUpdateOp[set-style].targets[]"]`, `unions["EnclosureAnnotationSpec.targets[]"]`, `unions["FreeformCloneBody.targets[]"]` | `Graspea.Flint.UpdateTarget` | `readonly UpdateTarget[]`: the entry is on the element, so the member is `UpdateTarget[]?` |
| `renames["Map/enum/mapStyle"]` = `MapStyle` | | Rule 3 gives `MapMapStyle`, which repeats the template name, and generation fails on such a name until a rename names the enum. The Choropleth enum is `ChoroplethMapStyle` |
| `docs["ChartUpdateOp"]` | | The alias has no JSDoc, so the base's summary is the generic "The `ChartUpdateOp` union.", and the list of classes already says they are told apart by `op`. The remark adds what the d.ts says only on `ChartUpdate` and `ChartAssemblyInput.updates`: an op belongs to an update with an `id`, only the interactive runtime applies the updates (Vega-Lite), and a host's own update replaces the spec's update with the same `id` ([Discriminated unions](#discriminated-unions)) |
| `docs["ChartUpdateOp[set-annotation]"]` | | Upstream marks the op deprecated with a `@deprecated` tag on its `op` member. The class's summary does not carry the tag. flint-chart 1.1.0 deprecated `set-annotation`: it still reads it as `annotate-text` and reports a `deprecated_op` warning, and 2.0 removes it. The remark says to write `AnnotateTextOp` |
| `imageChartsSource["src/image-charts/assemble.ts"]` = [1.0.1 value, `191dafb0cda1684b0cd9120ce7dabc6f9036b15377dec251f09e5018b10bef19`] | | The review of the 1.1.0 file, below. Not in `pending`: an extra reviewed value is accepted on any version |
| `acceptsSource["boundaries"]`, `acceptsSource["mapStyle"]` | | The files the C# predicates are ported from, below. Both properties have an `accepts` predicate on 1.1.1, so neither is in `pending` |
| `acceptsSource["projectionCenter"]`, `pending` `acceptsSource[projectionCenter]` | | The file the C# predicate of flint-chart 1.2 is ported from ([Accepting properties of 1.2](#accepting-properties-of-12)). 1.1.1 gives `projectionCenter` no `accepts` predicate, so the entry matched nothing there and `pending` listed it until the 1.2.1 sync. `acceptsSource["mapStyle"]` also lists the 1.2.0 value of `map-style.ts` |

### Image-Charts review for 1.1.0

The 1.1.0 `src/image-charts/assemble.ts` (sha256 `191dafb0cda1684b0cd9120ce7dabc6f9036b15377dec251f09e5018b10bef19`) was reviewed against the 1.0.1 file; 1.1.1 ships the same file, and `chart-types.ts` keeps its 1.0.1 sha256 in both. The only change is how rows of one category, and one series, combine. 1.0.1 summed them unless the semantic type had another default, and ignored the encoding's `aggregate`. 1.1.0 reads the measure channel's `aggregate` (`sum`, `count`, `mean`/`average`; `count` counts the rows with a finite measure value), else the semantic type's default, else the mean (`resolvePivotAggregate`, `src/core/field-semantics.ts`). So a measure typed `Number`, or an untyped numeric field, is now averaged where 1.0.1 summed it. No throw, channel read or fallback changed: the five throw sites and their conditions are the same, and the only new read is `aggregate` on a measure channel already read. `ImageCharts.cs`, `imageChartsChannels`, `imageChartsReads` and the undeclared-read exemptions therefore stay as they are. The new catalog channels `strokeWidth` and `text` are not read (the read probe on 1.1.1 gives exactly `imageChartsReads`). The fixtures record throws and warnings only, so none shows the change in combined values.

### Image-Charts review for 1.2

The 1.2.0 `src/image-charts/assemble.ts` (sha256 `658eaa8ba7ee10b8445a376ccc5a0b31ea742ceda281d34250d7f0cd96268a11`) was reviewed against the 1.1.1 file; 1.2.1 and 1.2.2 ship the same file, and `chart-types.ts` keeps its sha256 in all three. The file changes in two places, both about `options.locale`. It passes `locale` to `resolveChannelSemantics`, which feeds it to the field semantics, the colour scheme hint and the order of month and day names, and it adds `_warnings` to the result (`localeWarnings`, `src/core/calendar-names.ts`) when the locale is not a known BCP 47 tag or its names are unavailable; an artifact without a locale warning has no `_warnings` member. No throw, channel read or fallback changed: the five throw sites and their conditions are the same, and the file diff shows no channel read that was not read before. The read probe on 1.2 confirms `imageChartsReads`: with the accepts entries of the Accepting properties review in place ([Accepting properties of 1.2](#accepting-properties-of-12)), `extract` runs on an installed 1.2.0, and the probe tests of `extract-registry.test.ts` (the read probe against `imageChartsReads`, the channel probe, the source fingerprint checks) pass there; only the three tests that compare the catalog with the committed 1.1.1 IR differ, as its catalog is smaller. `ImageCharts.cs`, `imageChartsChannels`, `imageChartsReads` and the undeclared-read exemptions therefore stay as they are. The contract harness reads the warnings of an Image-Charts artifact from `_warnings`, as for the other backends.

### Accepting properties of 1.1.1

On 1.1.1 two keys declare `accepts`, both only on the Vega-Lite Map and Choropleth templates (`src/vegalite/templates/map.ts`):
- `boundaries` takes a boundary file, by `isBoundaryFile` in `src/chart-types/boundaries.ts`. A file is an object with a non-blank `url` (or `{ coarse?, medium? }` with at least one), or with inline `values`, never both. It may also carry `feature` (a string), `ids` (one of `BOUNDARY_IDS`: `iso-numeric`, `iso3`, `iso2`, `fips`, `as-is`), `key` (a non-empty string), `disputed` (a string) and `attribution` (a string, or an object whose `text` is a string). Other members are allowed.
- `mapStyle` takes a map style of the caller's own, by `isCustomMapStyle` in `src/vegalite/templates/map-style.ts`. It is a non-empty object whose `base` is one of `MAP_STYLES` (`auto`, `light`, `muted`, `atlas`, `dark`, `minimal`) and whose other members are `sea`, `land`, `coast`, `border`, `noData`, `graticule` or `disputed`, each a non-blank string.

Each predicate reads only its own file, so each key has one fingerprint:

| Key | File | sha256 (1.1.0 = 1.1.1; 1.2.1 = 1.2.2 where it differs) |
|---|---|---|
| `boundaries` | `src/chart-types/boundaries.ts` | `fa2f2d9121b9672369b2f89dbc595cf9189505fa2f583309660145f1fa12e3f0` |
| `mapStyle` | `src/vegalite/templates/map-style.ts` | `300132fa949f199326b6016bec90a6afc587862296c978cb6aeaa0209637e557` (1.2.1: `0015465971fea0ecf8052242477f12f960bd08484b04561a8be4af8fb3b8b280`, which adds the diverging-skew classing and leaves `isCustomMapStyle` and `MAP_STYLES` as they were) |

The C# ports, `src/Graspea.Flint/Validation/Rules/Accepts.cs` and its mirror in `src/Graspea.Flint.CSharp/Spec/CatalogCheck.cs`, are read from these files of 1.2.1, whose predicates 1.2.2 ships unchanged. The crafted cases in `probe-cases.jsonl` ([fixtures.md](fixtures.md)) record upstream accepting and rejecting such values, and the contract tests check the validator against them and the catalog checks against the validator.

### Accepting properties of 1.2

flint-chart 1.2.0 (1.2.1 ships the same files; 1.2.2 the same predicate) adds an `accepts` predicate to `projectionCenter` on the Vega-Lite Map and Choropleth (`src/vegalite/templates/map.ts`). The label is `any [longitude, latitude] in degrees`: a value outside the preset options is kept when it is an array of exactly two finite numbers, the longitude within 180 and the latitude within 90. A string number, `null`, a third member and a number that reads as Infinity (`1e400`) are dropped. The predicate is ported to `Accepts.IsLongitudeLatitude` and mirrored in `CatalogCheck`, which must also compile for `netstandard2.0`, so it avoids `double.IsFinite`. On 1.1.1 the catalog rows of `projectionCenter` carry no `AcceptsLabel`, so `Keeps` is false and nothing changes; the tests apply the predicate to a hand-built row.

The predicate reads `map.ts` alone, so `acceptsSource["projectionCenter"]` records its sha256, `e0463c6d0060c40e44bb0f61e3a90718bbbbadc6d4df9497cde3b30eaf4f5ed5` (1.1.1 has `6d9a7751073e678b54e9472d387ba2499f68f943fe5be39c9e4714039e1f5de0`, without the predicate), and `pending` listed `acceptsSource[projectionCenter]` while the pin did not use it. Any later change to `map.ts` stops a sync until the predicate is reviewed again. The other two files were reviewed against 1.1.1 too: `boundaries.ts` is unchanged, and `map-style.ts` (sha256 `0015465971fea0ecf8052242477f12f960bd08484b04561a8be4af8fb3b8b280`) changed only in how a diverging choropleth field is classed (`SKEWED_CLASSES`, the `skew` option of `stepColorScale`); `MAP_STYLES`, `CUSTOM_COLORS` and `isCustomMapStyle` are as before, so the new value is listed beside the old one for `mapStyle`.

In flint-chart 1.2.2 `map.ts` has the sha256 `7c0c7c9713962734a0c7478079574e88dfd3b2fd7e3a6be2b8ce71a03f178f4a`. Against 1.2.1 it changed two interaction handlers, at `:1078` and `:1456`, which now pass the whole `context` to `targetFromHits` instead of `context.keyField`. The `accepts` predicate of `projectionCenter` and its label (`:245-248`) are unchanged, so the 1.2.2 value is listed beside the 1.2.1 one, as for `mapStyle`. It was reviewed on `main` while 1.2.1 was pinned and is not in `pending`: an extra reviewed value is accepted on any version.

### Boolean property type (flint-chart 1.2)

flint-chart 1.2 declares `equalAxes` on the Vega-Lite Scatter Plot with `type: "boolean"`, a type its `ChartPropertyDef` does not admit (the template casts it). Upstream treats such a def like a binary one: `normalize-properties.ts` normalises only discrete defs, and `_options` copies the type verbatim. The generator records `"boolean"` as `binary`, so the catalog says `binary` where upstream's `_options` says `boolean`. Any other unknown type still fails generation.

### Theme unions of flint-chart 1.2

These entries were reviewed on `main` while 1.1.1 was pinned. Each path was listed in `pending`: on 1.1.1 `AxisRole.tickDensity` and `ThemeLegend.swatch` are string-literal unions, which keep `string?`, and the other paths are absent. flint-chart 1.2.0, and 1.2.1, which is identical, uses every one of them, and the 1.2.1 sync removed them from `pending`.

| Entry | Type | 1.2 construct and reason |
|---|---|---|
| `unions["AxisRole.tickDensity"]`, `widened["AxisRole.tickDensity"]` | `Graspea.Flint.Theming.TickDensity`, property `TickDensityValue` | `'sparse' \| 'normal' \| 'dense' \| number` (`src/core/theme/types.ts:115`). The shipped `string? TickDensity` stays as the FLINT0002 facade, reading `Keyword` |
| `unions["ThemeLegend.swatch"]`, `widened["ThemeLegend.swatch"]` | `Graspea.Flint.Theming.LegendSwatchSpec`, property `SwatchValue` | `'auto' \| LegendSwatch \| Partial<Record<SwatchFamily, 'auto' \| LegendSwatch>>` (`:651-653`, `:689`). Upstream's `LegendSwatch` names only the four symbols, so the type is named for the whole member. The shipped `string? Swatch` stays as the facade, reading `Symbol` |
| `unions["AxisRole.ends"]` | `Graspea.Flint.Theming.AxisEnds` | `'guide' \| 'data' \| { bars?, lines? }` (`:129`), a new member; upstream gives the type no name |
| `unions["ThemeStructure.grid.crossMeasure"]` | `Graspea.Flint.Theming.RuleSpec` | `RuleSpec` (`:368`), as for `grid.category` |
| `unions["ReferenceAnnotationSpec.x"]`, `.y` | `JsonNode` | `unknown` (`src/core/interaction-contracts.ts:245-249`), as for `RegionAnnotationSpec.x` |

## `overrides.json` entries written ahead for flint-chart 1.2.2

These entries were reviewed on `main` while 1.2.1 was pinned. The `unions` paths were listed in `pending`, because 1.2.1 has no `scaleRows` option, so they matched nothing there; the 1.2.2 sync removed them from `pending`. flint-chart 1.2.2 adds four `AssembleOptions` members, also flattened into `ThemeCompileDefaults`: `nameStep` (`{ x?, y? }`, numbers), `scaleRows`, `selfLaidGrid` (a boolean) and `versionFields` (a string array). The options emitter maps all but `scaleRows`, an array of `any`.

| Entry | Type | 1.2.2 construct and reason |
|---|---|---|
| `unions["AssembleOptions.scaleRows"]`, `unions["ThemeCompileDefaults.scaleRows"]` | `JsonNode` | `scaleRows?: readonly any[]` (`src/core/types.ts:1853`). Per its doc, the rows the measure's scale, and its value labels' sides, are planned from where the rows drawn are a window over more, so the chart's rows, any JSON per field. An array of `any` maps as a whole, as an array of `unknown` does ([Type mapping](#type-mapping-of-the-051-dts)). Both paths were in `pending` until the 1.2.2 sync |
| `acceptsSource["projectionCenter"]`, the 1.2.2 value | | The sha256 of `src/vegalite/templates/map.ts` of 1.2.2, listed beside the 1.2.1 value ([Accepting properties of 1.2](#accepting-properties-of-12)). Not in `pending`: an extra reviewed value is accepted on any version |

## Naming results on the 0.5.1 IR

- **Entry names:** the 48 entry names (rule 2) are unique. Examples: `Line`, `KpiCard`, `Ecdf`, `RangedDot`, `SankeyDiagram`, `Boxplot`, `Donut` and `Doughnut`.
- **Channel and property collisions:** the only ones are `opacity` on Area Chart, Bubble Chart and Scatter Plot. In each case the channel is `Opacity` and the property is `OpacityValue`, as the design expected. No channel or property maps to a reserved core name. Range Area Chart, Regression and Strip Plot declare an `opacity` property but no `opacity` channel, so their property stays `Opacity(double)`; Funnel Chart's `sort` property is `Sort(FunnelChartSort)`.
- **Type names:** the 48 builders, 45 enums and 45 value tables have distinct names; no entry takes `Of`. One enum name repeats its template name (`RegressionRegressionMethod`) and is renamed to `RegressionMethod`.
- **Enum members:** no two option values of one property give the same member. The members not named from a string value are listed below.
- **Constants:** the only collision is the semantic type `Name` (see `renames` above). Two theme presets are renamed for readability, `powerbi` -> `PowerBi` and `powerbi-light` -> `PowerBiLight`; their wire ids do not change.
- **Template renames:** one enum rename, `Regression/enum/regressionMethod` -> `RegressionMethod`, and enum member renames on two enums, `Tree/enum/orient/LR` -> `LeftToRight`, `Tree/enum/orient/TB` -> `TopToBottom` and `Boxplot/enum/whiskerMethod/minmax` -> `MinMax` (see `renames` above); no channel or property method is renamed.

`npm run emit` computes these names on every run, so a collision in a future IR fails generation; `generator/test/naming-ir.test.ts` pins these results against the committed IR, and the .NET `FacadeSweepTests` re-derive every builder method, entry and enum from the IR and compare them with the compiled assembly.

## Fluent facades

The builders, enums and entries emitters (design §4.2, §7.4) share one model (`src/emit/fluent.ts`), so they cannot disagree on a name. Per chart type:

- `Builders/{Pascal(name)}Builder.g.cs`: `public sealed partial class {Name}Builder<TRow> : ChartBuilder<{Name}Builder<TRow>, TRow>` with an internal constructor. Channels are the union over the template's backends, in declaration order (first backend first); each has three overloads, `(string field, SemanticType? semanticType = null)`, `(Expression<Func<TRow, object?>> selector, SemanticType? semanticType = null)` and `(ChartEncoding encoding)`, each delegating to `Encode`. Properties are the union by key, in key order: discrete -> the per-template enum, binary -> `bool`, continuous -> `double`, a kind that differs across backends -> `JsonNode?` (only through `overrides.json`); each delegates to `Property`. The XML docs carry the upstream label, the backends that declare the channel or property, and the continuous ranges per backend. Each builder class has an `<example>`: two anonymous rows with one numeric member per channel, bound through the entry to the first two channels that are not `column` or `row` (`Chart.Line(rows).X(r => r.X).Y(r => r.Y).ToJson()`), so the snippet compiles for every template.
- `Enums/{Pascal(chartType)}{Pascal(key)}.g.cs` (or the `<Template>/enum/<key>` rename): the public enum and an internal `…Values.ToJson` table. `Default` (= 0) omits the key; the other members follow the union of option values (backends in IR order, options in declaration order). A value a backend does not offer is noted in its doc; `Validate(backend)` reports it as `invalid_option_value`. Every member carries an explicit number (`Monotone = 1,`), and the numbers are stable across upstream releases (design §8.2): the enums emitter reads the `Graspea.Flint.<Enum>.<Member> = N` lines of `PublicAPI.Shipped.txt`, keeps each shipped number, and gives a new member the next number above every number the enum has shipped, wherever upstream inserts its value; a retired member's number is never reused. `Default` is always 0. Generation fails when `PublicAPI.Shipped.txt` ships `Default` as anything but 0 or gives two members of one enum the same number. Before the first release nothing is shipped, so the numbers follow the union order.
- `Entries/Chart.{Entry}.g.cs`: `{Entry}<TRow>(IEnumerable<TRow>, RowOptions? = null)` with `[RequiresUnreferencedCode]`/`[RequiresDynamicCode]`, `{Entry}<TRow>(IEnumerable<TRow>, JsonTypeInfo<TRow>)`, the deferred entries without rows `{Entry}<TRow>(RowOptions? = null)` (annotated like the first) and `{Entry}<TRow>(JsonTypeInfo<TRow>)` (design §13.3.2; rows are bound later through `ToTemplate()`), `{Entry}(ChartData)` returning the `object` builder, and `[Obsolete(…, error: true)] {Entry}(string)`, so `Chart.Line("https://…")` is CS0619 instead of a `LineChartBuilder<char>`. A literal `null` second argument is ambiguous (CS0121) between the first two; the `options` docs say to omit it.

The public-api emitter owns the builder and enum types and the `Chart.{Entry}` overloads (`EmitResult.ownedMembers`); the hand-written core (`ChartBuilder`, `GenericChartBuilder`, `Chart.Of`) keeps its own lines. On 0.5.1 the facades add 1400 generated API lines: 192 entries, 944 builder lines (48 types, 896 methods) and 264 enum lines (45 types, 219 members).

Enum member names (design §7.6 rule 4) come from the raw value when it is a string (`step-after` -> `StepAfter`, `LR` -> `Lr` before the `TreeOrient` rename; the literal `default` -> `DefaultLiteral`, because `Default` means "omit the key"). A non-string value is named from its label. The 0.5.1 labels repeat the value in brackets (`Europe [10, 50]`) or mark the default (`Show (default)`); one trailing `[…]` and one trailing `(default)` are dropped before `Pascal`, which gives the design's `Europe`. Without a usable label a non-negative integer is `N<value>`; anything else fails generation.

| Enum member | Value | Label |
|---|---|---|
| `GaugeChartShowProgress.Show`, `.Hide` | `true`, `false` | "Show (default)", "Hide" |
| `TreemapBreadcrumb.Show`, `.Hide` | `true`, `false` | "Show (default)", "Hide" |
| `MapProjection.DefaultLiteral` | `"default"` | "Default" |
| `MapProjectionCenter.WorldAtlantic`, `.WorldPacific`, `.China`, `.Usa`, `.Europe`, `.Japan`, `.India`, `.Brazil`, `.Australia`, `.Russia`, `.Africa`, `.MiddleEast`, `.SoutheastAsia`, `.SouthAmerica`, `.NorthAmerica`, `.Uk`, `.Germany`, `.France`, `.Korea` | `[lon, lat]` pairs, written as the label | "World (Atlantic) [0, 0]", …, "Korea [128, 36]" |
| `SunburstChartLabelRotate.Horizontal` | `0` | "Horizontal" |

An array value is written as its label, not as the array: a label is what the registry lists for the option, and it is coerced to the option (Info `coerced-option-label`). flint-chart compares an array option by contents (`sameOptionValue`, `src/core/normalize-properties.ts:34-38`, used at `:63`), so an equal array would be kept too; the label stays the form the registry names. `test/enum-wire-values.test.ts` sends every emitted member through the installed flint-chart on each backend that offers it.

`GaugeChartShowProgress` and `TreemapBreadcrumb` are enums although their values are `true` and `false`: the IR declares both properties `discrete`, and the kind decides the type (discrete -> enum, binary -> `bool`), so `Gauge(...).ShowProgress(GaugeChartShowProgress.Hide)` sits next to `Line(...).ShowPoints(false)`. The enum keeps what a `bool` would lose: `Default` omits the key, and `Validate(backend)` checks the value against the declared options like every other discrete value. A caller who prefers a boolean writes `Property("showProgress", false)`.

Radar Chart `filled` is binary on vegalite and discrete `[true, false]` on echarts, chartjs and plotly; `overrides.json` maps it to `JsonNode`, so it is `RadarChartBuilder<TRow>.Filled(JsonNode? value)` and has no enum. That is why the 46 discrete template-and-key pairs of the design give 45 enums.

### Method names per template (0.5.1)

| Template | Entry | Builder | Channel methods | Property methods |
|---|---|---|---|---|
| Area Chart | `Chart.Area` | `AreaChartBuilder<TRow>` | X, Y, Color, Opacity, Column, Row | IndependentYAxis(bool), Interpolate(AreaChartInterpolate), OpacityValue(double), StackMode(AreaChartStackMode), XAxisType(AreaChartXAxisType), YAxisType(AreaChartYAxisType) |
| Bar Chart | `Chart.Bar` | `BarChartBuilder<TRow>` | X, Y, Color, Opacity, Column, Row | CornerRadius(double), IndependentYAxis(bool), ShowValueLabels(bool), XAxisType(BarChartXAxisType), YAxisType(BarChartYAxisType) |
| Bar Table | `Chart.BarTable` | `BarTableBuilder<TRow>` | Y, X, Color, Column, Row | IndependentYAxis(bool), MaxRows(double), ShowPercent(bool) |
| Boxplot | `Chart.Boxplot` | `BoxplotBuilder<TRow>` | X, Y, Color, Opacity, Column, Row | Dodge(BoxplotDodge), IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), ShowOutliers(bool), ShowPoints(bool), WhiskerMethod(BoxplotWhiskerMethod) |
| Bubble Chart | `Chart.Bubble` | `BubbleChartBuilder<TRow>` | X, Y, Size, Color, Opacity, Column, Row | OpacityValue(double) |
| Bullet Chart | `Chart.Bullet` | `BulletChartBuilder<TRow>` | Y, X, Goal, Color, Column, Row | IndependentYAxis(bool) |
| Bump Chart | `Chart.Bump` | `BumpChartBuilder<TRow>` | X, Y, Color, Detail, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), Interpolate(BumpChartInterpolate), LogScaleX(bool), LogScaleY(bool) |
| Calendar Heatmap | `Chart.CalendarHeatmap` | `CalendarHeatmapBuilder<TRow>` | X, Color | CornerRadius(double) |
| Candlestick Chart | `Chart.Candlestick` | `CandlestickChartBuilder<TRow>` | X, Open, High, Low, Close, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), MaWindow(double), ShowMa(bool) |
| Choropleth | `Chart.Choropleth` | `ChoroplethBuilder<TRow>` | Id, Color, Detail | Region(ChoroplethRegion) |
| Combo Chart | `Chart.Combo` | `ComboChartBuilder<TRow>` | X, Y, Column, Row | CornerRadius(double) |
| Connected Scatter Plot | `Chart.ConnectedScatter` | `ConnectedScatterPlotBuilder<TRow>` | X, Y, Order, Color, Detail, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool) |
| Density Contour | `Chart.DensityContour` | `DensityContourBuilder<TRow>` | X, Y, Column, Row | BinCount(double), ShowPoints(bool) |
| Density Plot | `Chart.Density` | `DensityPlotBuilder<TRow>` | X, Color, Column, Row | Bandwidth(double), IndependentYAxis(bool) |
| Donut Chart | `Chart.Donut` | `DonutChartBuilder<TRow>` | Size, Color, Column, Row, Theta | IndependentYAxis(bool), InnerRadius(double), LabelType(DonutChartLabelType), ShowValueLabels(bool), SortSlices(DonutChartSortSlices) |
| Doughnut Chart | `Chart.Doughnut` | `DoughnutChartBuilder<TRow>` | Size, Color, Column, Row | InnerRadius(double), SortSlices(DoughnutChartSortSlices) |
| ECDF Plot | `Chart.Ecdf` | `EcdfPlotBuilder<TRow>` | X, Color, Detail, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), ShowPoints(bool) |
| Funnel Chart | `Chart.Funnel` | `FunnelChartBuilder<TRow>` | Y, Size | Gap(double), Orient(FunnelChartOrient), Sort(FunnelChartSort) |
| Gantt Chart | `Chart.Gantt` | `GanttChartBuilder<TRow>` | Y, X, X2, Color, Detail, Column, Row | CornerRadius(double), IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), IntervalLabels(bool), LogScaleX(bool), LogScaleY(bool), TaskHeight(double) |
| Gauge Chart | `Chart.Gauge` | `GaugeChartBuilder<TRow>` | Size, Column | Max(double), Min(double), ShowProgress(GaugeChartShowProgress) |
| Grouped Bar Chart | `Chart.GroupedBar` | `GroupedBarChartBuilder<TRow>` | X, Y, Group, Column, Row, Color | Dodge(GroupedBarChartDodge), IndependentYAxis(bool), ShowValueLabels(bool) |
| Heatmap | `Chart.Heatmap` | `HeatmapBuilder<TRow>` | X, Y, Color, Column, Row | IndependentYAxis(bool), ShowValueLabels(bool), XAxisType(HeatmapXAxisType), YAxisType(HeatmapYAxisType) |
| Histogram | `Chart.Histogram` | `HistogramBuilder<TRow>` | X, Color, Column, Row | BinCount(double), IndependentYAxis(bool) |
| KPI Card | `Chart.KpiCard` | `KpiCardBuilder<TRow>` | Metric, Value, Goal | BehindThreshold(double), IncludeZeroX(bool), IncludeZeroY(bool), Layout(KpiCardLayout), LogScaleX(bool), LogScaleY(bool), Style(bool) |
| Line Chart | `Chart.Line` | `LineChartBuilder<TRow>` | X, Y, Color, StrokeDash, Detail, Opacity, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), Interpolate(LineChartInterpolate), LogScaleX(bool), LogScaleY(bool), ShowPoints(bool), XAxisType(LineChartXAxisType), YAxisType(LineChartYAxisType) |
| Lollipop Chart | `Chart.Lollipop` | `LollipopChartBuilder<TRow>` | X, Y, Color, Column, Row | DotSize(double), IndependentYAxis(bool), ShowValueLabels(bool), XAxisType(LollipopChartXAxisType), YAxisType(LollipopChartYAxisType) |
| Map | `Chart.Map` | `MapBuilder<TRow>` | Longitude, Latitude, Color, Size, Opacity | IncludeZeroX(bool), IncludeZeroY(bool), LogScaleX(bool), LogScaleY(bool), Projection(MapProjection), ProjectionCenter(MapProjectionCenter), Region(MapRegion) |
| Network Graph | `Chart.NetworkGraph` | `NetworkGraphBuilder<TRow>` | X, Y, Size | Layout(NetworkGraphLayout) |
| Parallel Coordinates | `Chart.ParallelCoordinates` | `ParallelCoordinatesBuilder<TRow>` | Color, Detail | (none) |
| Pie Chart | `Chart.Pie` | `PieChartBuilder<TRow>` | Size, Color, Column, Row, Theta | CornerRadius(double), IndependentYAxis(bool), InnerRadius(double), LabelType(PieChartLabelType), ShowValueLabels(bool), SortSlices(PieChartSortSlices) |
| Pyramid Chart | `Chart.Pyramid` | `PyramidChartBuilder<TRow>` | X, Y, Color | ShowValueLabels(bool) |
| Radar Chart | `Chart.Radar` | `RadarChartBuilder<TRow>` | X, Y, Color, Column, Row | FillOpacity(double), Filled(JsonNode?), IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), Shape(RadarChartShape), StrokeWidth(double) |
| Range Area Chart | `Chart.RangeArea` | `RangeAreaChartBuilder<TRow>` | X, Y, Y2, Color, Column, Row | IndependentYAxis(bool), Interpolate(RangeAreaChartInterpolate), Opacity(double) |
| Ranged Dot Plot | `Chart.RangedDot` | `RangedDotPlotBuilder<TRow>` | X, Y, Color | IncludeZeroX(bool), IncludeZeroY(bool), LogScaleX(bool), LogScaleY(bool) |
| Regression | `Chart.Regression` | `RegressionBuilder<TRow>` | X, Y, Size, Color, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), Opacity(double), PolyOrder(double), RegressionMethod(RegressionMethod) |
| Rose Chart | `Chart.Rose` | `RoseChartBuilder<TRow>` | X, Y, Color, Column, Row | Alignment(RoseChartAlignment), IndependentYAxis(bool), PadAngle(double), ShowValueLabels(bool), SortSlices(RoseChartSortSlices) |
| Sankey Diagram | `Chart.SankeyDiagram` | `SankeyDiagramBuilder<TRow>` | X, Y, Size | NodeGap(double), NodeWidth(double), Orient(SankeyDiagramOrient) |
| Scatter Plot | `Chart.Scatter` | `ScatterPlotBuilder<TRow>` | X, Y, Color, Size, Shape, Opacity, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), OpacityValue(double) |
| Slope Chart | `Chart.Slope` | `SlopeChartBuilder<TRow>` | X, Y, Color, Detail, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), ShowSeriesInLabel(bool), ShowText(bool) |
| Sparkline | `Chart.Sparkline` | `SparklineBuilder<TRow>` | X, Y, Color, Detail, Row, Column | Baseline(SparklineBaseline), IncludeZeroX(bool), IncludeZeroY(bool), Interpolate(SparklineInterpolate), LogScaleX(bool), LogScaleY(bool), TrendWidth(double) |
| Stacked Bar Chart | `Chart.StackedBar` | `StackedBarChartBuilder<TRow>` | X, Y, Color, Column, Row | IndependentYAxis(bool), ShowValueLabels(bool), StackMode(StackedBarChartStackMode) |
| Streamgraph | `Chart.Streamgraph` | `StreamgraphBuilder<TRow>` | X, Y, Color, Column, Row | IndependentYAxis(bool), Interpolate(StreamgraphInterpolate) |
| Strip Plot | `Chart.Strip` | `StripPlotBuilder<TRow>` | X, Y, Color, Size, Column, Row | IncludeZeroX(bool), IncludeZeroY(bool), IndependentYAxis(bool), LogScaleX(bool), LogScaleY(bool), Opacity(double), PointSize(double), StepWidth(double) |
| Sunburst Chart | `Chart.Sunburst` | `SunburstChartBuilder<TRow>` | Color, Size, Detail, Group | InnerRadius(double), LabelRotate(SunburstChartLabelRotate) |
| Tree | `Chart.Tree` | `TreeBuilder<TRow>` | Color, Detail, Size | Orient(TreeOrient) |
| Treemap | `Chart.Treemap` | `TreemapBuilder<TRow>` | Color, Size, Detail | Breadcrumb(TreemapBreadcrumb) |
| Violin Plot | `Chart.Violin` | `ViolinPlotBuilder<TRow>` | X, Y, Color, Row, Column | Bandwidth(double), IndependentYAxis(bool), MedianWidth(double), ShowBox(bool), ShowContour(bool), ShowMedian(bool), ShowPoints(bool) |
| Waterfall Chart | `Chart.Waterfall` | `WaterfallChartBuilder<TRow>` | X, Y, Color, Column, Row | CornerRadius(double), IndependentYAxis(bool), ShowTextLabels(bool), ShowValueLabels(bool), Totals(WaterfallChartTotals) |

### Enums (0.5.1)

| Enum | Members |
|---|---|
| `AreaChartInterpolate` | Default, Linear, Monotone, Step, StepBefore, StepAfter, Basis, Cardinal, CatmullRom |
| `AreaChartStackMode` | Default, Normalize, Center, Layered |
| `AreaChartXAxisType` | Default, Temporal, Nominal |
| `AreaChartYAxisType` | Default, Temporal, Nominal |
| `BarChartXAxisType` | Default, Temporal, Nominal |
| `BarChartYAxisType` | Default, Temporal, Nominal |
| `BoxplotDodge` | Default, Auto, Local, Global |
| `BoxplotWhiskerMethod` | Default, Iqr, MinMax (renamed from rule 4's `Minmax`) |
| `BumpChartInterpolate` | Default, Linear, Monotone, Step, StepBefore, StepAfter, Basis, Cardinal, CatmullRom |
| `ChoroplethRegion` | Default, Auto, Us, World |
| `DonutChartLabelType` | Default, CategoryPercent, Category, Value, Percent, None |
| `DonutChartSortSlices` | Default, None, Descending, Ascending |
| `DoughnutChartSortSlices` | Default, None, Descending, Ascending |
| `FunnelChartOrient` | Default, Vertical, Horizontal |
| `FunnelChartSort` | Default, Descending, Ascending, None |
| `GaugeChartShowProgress` | Default, Show, Hide |
| `GroupedBarChartDodge` | Default, Auto, Local, Global |
| `HeatmapXAxisType` | Default, Temporal, Nominal |
| `HeatmapYAxisType` | Default, Temporal, Nominal |
| `KpiCardLayout` | Default, Horizontal, Vertical, Grid |
| `LineChartInterpolate` | Default, Linear, Monotone, Step, StepBefore, StepAfter, Basis, Cardinal, CatmullRom |
| `LineChartXAxisType` | Default, Temporal, Nominal |
| `LineChartYAxisType` | Default, Temporal, Nominal |
| `LollipopChartXAxisType` | Default, Temporal, Nominal |
| `LollipopChartYAxisType` | Default, Temporal, Nominal |
| `MapProjection` | Default, DefaultLiteral, Mercator, EqualEarth, Orthographic, Stereographic, ConicEqualArea, ConicEquidistant, AzimuthalEquidistant, Mollweide |
| `MapProjectionCenter` | Default, WorldAtlantic, WorldPacific, China, Usa, Europe, Japan, India, Brazil, Australia, Russia, Africa, MiddleEast, SoutheastAsia, SouthAmerica, NorthAmerica, Uk, Germany, France, Korea |
| `MapRegion` | Default, Auto, Us, World |
| `NetworkGraphLayout` | Default, Circular, Force |
| `PieChartLabelType` | Default, CategoryPercent, Category, Value, Percent, None |
| `PieChartSortSlices` | Default, None, Descending, Ascending |
| `RadarChartShape` | Default, Circle |
| `RangeAreaChartInterpolate` | Default, Linear, Monotone, Step, StepBefore, StepAfter, Basis |
| `RegressionMethod` | Default, Linear, Log, Exp, Pow, Quad, Poly |
| `RoseChartAlignment` | Default, Left, Center |
| `RoseChartSortSlices` | Default, None, Descending, Ascending |
| `SankeyDiagramOrient` | Default, Horizontal, Vertical |
| `SparklineBaseline` | Default, Mean, Zero, Median, None |
| `SparklineInterpolate` | Default, Linear, Monotone, Step, StepBefore, StepAfter, Basis, Cardinal, CatmullRom |
| `StackedBarChartStackMode` | Default, Normalize, Center |
| `StreamgraphInterpolate` | Default, Linear, Monotone, Step, StepBefore, StepAfter, Basis, Cardinal, CatmullRom |
| `SunburstChartLabelRotate` | Default, Radial, Tangential, Horizontal |
| `TreeOrient` | Default, LeftToRight, TopToBottom (renamed from rule 4's `Lr`, `Tb`) |
| `TreemapBreadcrumb` | Default, Show, Hide |
| `WaterfallChartTotals` | Default, Auto, None, First, Last, Both |

## Spec-to-C# name tables

The csharp-names emitter (`src/emit/csharp-names.ts`, design §12.7) writes `src/Graspea.Flint.CSharp/Generated/NameTables.g.cs`
for the conversion core of the `flint-cs` tool and the source generator: per chart type its `ChartType` constant, `Chart` entry, facade channel
methods and property methods (kind `Bool`, `Double`, `Enum` or `Json`; for an enum its type and, per member, the JSON value
the member writes, which is the label for an array option), the `Channel`, `SemanticType` (with the first `visEncodings`
entry), `ThemePreset`, `EncodingType`, `Aggregate`, `SortOrder`, `Polarity`, `PercentScale` (empty before flint-chart 1.1.0), `UnitPlacement` (from flint-chart 1.2; empty before) and `SeriesCountAxis` constants, every generated options
and theming class with its members (wire name, C# property, declared type, such as `Dictionary<int, string[]>` or `PointInk`),
every open literal union struct with its literals (`StringUnions`), so the core writes a known literal as its property
(`PointInk.Series`), any other string as a string, and an integer-keyed map as `new() { [2] = … }`, and every
discriminated union (`Unions`): its namespace-qualified base class, the discriminator's wire name, each literal with its
derived class, and the `Unknown<Alias>` class; the derived classes are in `Classes`, without the discriminator. `Unions` is
empty on 1.0.1. The core writes a union value as `new <Derived> { … }`, the class its discriminator names, and a
discriminator no class has as `new Unknown<Alias>("…") { Extensions = … }`. The emitter does not mark the
[required nullable members](#required-nullable-members), which a class writes as `null` when unset: the core lists them by
hand (`NameTables.WrittenWhenNull`), leaves such a member out for a JSON `null`, and leaves a value without it to the
owner's `Extensions`; `NameTablesCrossCheckTests` checks the list against the library. It reads the shared fluent model, the
constants emitter and the options emitter, so the overrides.json renames apply and its names cannot differ from the
compiled facades. The file is plain arrays that compile for `netstandard2.0` and `net10.0`; the library gains no public
type. `tests/Graspea.Flint.CSharp.Tests` (`NameTablesCrossCheckTests`) loads `Graspea.Flint` by reflection and checks
every entry against it.

It also writes `src/Graspea.Flint.CSharp/Generated/Catalog.g.cs`, what the catalog checks of design §12.6.7 read: the
backends, the backends that apply themes, the host-state keys, and per chart type and backend the template's channels
and properties, with the property rows of the catalog tables below (kind, the JSON text of each discrete option with its
label, the continuous range, the accepts label or `null`). The core's `CatalogCheck` runs the validator's rules that need no data over the spec's JSON;
the tool prints its findings and the generator reports them as FLINT110 to FLINT117 and FLINT140.
`CatalogCheckTests` compares its codes, severities and paths with `ChartValidator` on a template without row keys over
every fixture and probe case.

## Catalog tables

`Generated/Tables/CatalogTables.g.cs` holds the following, all as `FrozenSet`s and `FrozenDictionary`s:
- the backends;
- `BackendsApplyingTheme`, `HostStateKeys` and `IgnoredOptions`;
- the channel union, the semantic types and the presets;
- for every template on every backend: its channels, its declared properties, for Excel `supportsFacets` and `hasValidate`, and for Image-Charts `supportsFacets`;
- for every semantic type, its candidate encodings (`visEncodings`, from `getRegistryEntry`), from which the validator resolves an annotated field's type the way upstream does.

Each property records its kind, its discrete option values as compact JSON (`null` = the omitted default) with their labels (upstream accepts a label in place of a value), its continuous `min/max/step`, and `AcceptsLabel` where its template def has an `accepts` predicate ([Accepting properties](#accepting-properties)). The constants emitter also gives each literal-union struct (`EncodingType`, `Aggregate`, `SortOrder`, `SeriesCountAxis`) an internal `Literals` set, against which the validator reports `invalid_literal`; `Polarity` and `PercentScale` get one too, which the validator does not read (upstream never rejects either value).

`PercentScale` (`SemanticAnnotation.percentScale`, `'fraction' | 'percent'`, flint-chart 1.1.0+) is generated as `Polarity` is, from its IR member, but the member may be absent from the pinned version: then the constants emitter writes no `Constants/PercentScale.g.cs`, and the hand-written struct (`src/Graspea.Flint/Model/PercentScale.cs`, its `PercentScaleConverter`, the spec-to-C# list `PercentScales` and lookup `NameTables.PercentScale`) has no constants. A `percentScale` member that is not a string-literal union fails generation, as for the other literal structs. The generator owns the struct's constant lines in `PublicAPI` either way, so a version that drops the member removes them ([Removed public API](#removed-public-api)). A struct without constants gets no generated file. The row types and the set/map helpers are hand-written in `src/Graspea.Flint/Model/CatalogTables.cs`.

`UnitPlacement` (`SemanticAnnotation.unitPlacement`, `'title' | 'ticks' | 'none'`, from flint-chart 1.2) is generated and hand-written the same way (`src/Graspea.Flint/Model/UnitPlacement.cs`, its `UnitPlacementConverter`, the spec-to-C# list `UnitPlacements` and lookup `NameTables.UnitPlacement`). On flint-chart 1.1.1 the IR has no such member, so it has no constants; from 1.2 it has the member and the constants.

`supportsFacets` is derived from the template's declared `column`/`row` channels. It is false for all 18 Excel templates and all 10 Image-Charts templates, because both assemblers throw on a bound facet. An Image-Charts template also carries its `IMAGE_CHARTS_TYPE_MAP` entry as `typeMapping`, so that a sync diff shows a change of its chart family.

### Accepting properties

From flint-chart 1.1.0 a discrete `ChartPropertyDef` may declare `accepts`, a function, and `acceptsLabel`, a string: upstream keeps a value outside the options when `accepts` holds for it, and appends `, or <acceptsLabel>` to the `invalid-option-value` warning when the label is not empty (`src/core/normalize-properties.ts`). On 1.1.1 the Vega-Lite Map and Choropleth `boundaries` (a boundary file) and `mapStyle` (a custom map style) declare one; 1.0.1 declares none.

`extract` records `acceptsLabel` on the IR property of every template whose def has `accepts` as a function: the label, or the empty string when the def has none. The key's other templates (another backend, or a def without `accepts`) get none, so the validator applies a predicate only where the row carries the label. The label flows into the catalog tables (`PropertyRow.AcceptsLabel`), the core's catalog (`CatalogPropertyRow.AcceptsLabel`, `null` where absent) and `catalog.json`.

The predicate is code, so it is ported by hand, per property key: `src/Graspea.Flint/Validation/Rules/Accepts.cs` for the library and its mirror in `src/Graspea.Flint.CSharp/Spec/CatalogCheck.cs`. `overrides.json` `acceptsSource` records what each port was read from: `{ "<key>": { "<package-relative file>": "<sha256>" | ["<sha256>", ...] } }`, every file under `src/`, at least one per key, any listed value accepted as for `imageChartsSource`. `extract` fails when a property with `accepts` has no entry, when a listed file is missing or matches none of its values, and when an entry matches no such property and `pending` does not list `acceptsSource[<key>]` ([Failure policy](#failure-policy)); review or port the predicate, then record the values. A change in a helper outside the listed files is not seen, so an entry lists every file the predicate reads from.

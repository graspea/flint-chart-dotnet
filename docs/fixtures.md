# Fixtures

The contract tests (`tests/Graspea.Flint.ContractTests`) run against a corpus generated from the pinned `flint-chart` package. Each upstream version has its own folder, and folders are append-only: `tests/fixtures/flint-chart@<version>/`. A folder is regenerated for its own version when the SDK covers more of that version: the `flint-chart@1.0.1` folder gained the Image-Charts outcomes and 35 crafted cases, then 33 crafted cases for facts that flint-chart 1.1 changes, and kept its 956 corpus cases. The `flint-chart@1.1.1` folder holds the same 956 corpus cases and 144 crafted cases (the 128 of the 1.0.1 folder and 16 for facts that flint-chart 1.2 changes) with the outcomes of 1.1.1; the `flint-chart@1.2.1` folder holds 960 corpus cases (the 956 of 1.1.1 and the four Slope Chart cases #9 to #12) and 147 crafted cases (143 of the 144 of the 1.1.1 folder, #137 replaced by a case the typed model can express, and 3 for forms that flint-chart 1.2 adds) with the outcomes of 1.2.1; the `flint-chart@1.2.2` folder holds the same 960 corpus cases (`Semantic Context|#4` now asks for its log axis) and the same 147 crafted cases with the outcomes of 1.2.2; flint-chart 1.1.0 and 1.2.0, which no release tracks ([versioning.md](versioning.md)), have no folder, and 1.2.1, which no release tracks either, keeps its folder, as folders are append-only. The design is in [part 2 §7.9](design/02-sdk-serialisation-validation-codegen.md) and [part 3 §10.3](design/03-sdk-versioning-runbook-tests-risks.md). The folder is generated; never edit it by hand.

```
cd generator
npm run fixtures            # this step only
npm run generate            # extract, emit, fixtures
npm run generate -- --check # writes nothing; fails when a generated file would change
```

## Provenance

The source is `TEST_GENERATORS` from `flint-chart/test-data` of the pinned package: on 1.2.2, as on 1.2.1, 132 groups and 960 test cases, covering all 51 chart types (on 1.1.1, 956 cases; on 0.5.1, 128 groups, 934 cases and 48 chart types). The tarball ships the generators, not their output. The generators call `Math.random` and read the local time zone, so the step:
- sets `TZ=UTC`;
- replaces `Math.random` with a Park-Miller generator (seed 42) before it imports `flint-chart` or `flint-chart/test-data`;
- runs in a process of its own, because both settings are process-wide.

`fixtures.test.ts` runs the step twice from a non-UTC shell and compares the hashes. `manifest.json` records the version, the integrity hash from the lock file, the case count, the time zone, the seed and `excludedNondeterministic` (empty).

## Mapping (TestCase to ChartAssemblyInput)

- `data = { values: data }`, with row keys in upstream's order.
- `semantic_types[f] = semanticAnnotations[f] ?? metadata[f].semanticType`, for every field in `metadata`. An empty name is dropped, and the key is omitted when no field has a type.
- `chart_spec.encodings[ch] = { field, type, aggregate, sortOrder, sortBy, scheme }` for each `encodingMap` entry that has a `fieldID`:
  - `field` is the name of the matching `fields` entry;
  - `type` is `dtype`;
  - empty values are dropped.

  On 0.5.1, only 4 of the 2430 encodings carry a `dtype`, and none carries the other four members.
- `chart_spec.chartProperties = chartProperties` and `options = assembleOptions`, both when present.
- Dropped: `title`, `description`, `tags`, `fields`, `metadata.type` and `metadata.levels`.

Upstream's own converters are not used, because they write an unread `semantic_annotations` key.

**`metadata.levels` (open question 3, decided).** `levels` is dropped. Upstream's own inputs, compared below, never turn `levels` into an encoding `sortOrder` or an annotation `sortOrder`: every matched input has the same `semantic_types`, and no upstream encoding has a `sortOrder`.

## Formats

| File | Content |
|---|---|
| `cases.jsonl` | One line per case: `{"id":"Semantic Context\|#0","title":"…","chartType":"Bar Chart","defaultBackend":"vegalite","input":{…}}`. The id is `<group>\|#<index>`. The title is there because the contract tests are named `<group>\|<title>` (unique on 0.5.1, as asserted by a generator test). `defaultBackend` is the backend the group belongs to in upstream's gallery: the group prefix (`ECharts: `, `Chart.js: `, `Plotly: `, `Image-Charts: `), else Vega-Lite; if that backend lacks the template, the first backend in the fixed order that has it. |
| `expectations.jsonl` | One line per case: `{"id":…,"backends":{"vegalite":{"throws":false,"warnings":[]},…,"excel":{"throws":true,"error":"…"}}}`, for every backend that has the template. `warnings` lists the distinct sorted codes of `_warnings` on the layout backends, and of the top-level `warnings` array on Excel; the Image-Charts artifact (`{ type, url }`) reports on `_warnings` from flint-chart 1.2; before 1.2 it has none, so its entries record `warnings: []`. A throw records the error message, which names the Excel or Image-Charts reason. |
| `probe-cases.jsonl` | The crafted cases of `generator/src/extract/probe-cases.ts`, in the `cases.jsonl` format with ids `Probe\|#<n>`: one small document per validator rule that the corpus never makes an assembler throw or warn on (each static-series rule, null and empty data, null and empty encodings, a null channel, an unknown chart type and one without a template on some backends, unknown and `Object.prototype`-named themes, null and primitive rows, invalid and label-valued options including `projectionCenter`, `Object.prototype`-named semantic types, each kind of `sortBy` and `sortOrder` that the 1.0.0 sort repair keeps or drops, and Boxplots over dates that read as snapshots or as a run of time, also as `YearMonth` numbers and spellings; from 1.0.1 the Image-Charts rules: a faceted Sparkline and one without `y`, which throw on Image-Charts only, the slice and value fallbacks of a Pie Chart, a Radar Chart with two metrics, a Scatter Plot without rows, with a URL only, or without `x` or `y`, a facet bound to an empty field, a faceted Pie, Donut, Stacked Bar and Grouped Bar Chart, an Area Chart without `y`, a Radar Chart without `x`, a Stacked Bar Chart from `x` and `color`, a Grouped Bar Chart from `y` and `group`, a Donut Chart with a slice field and no value, and the value order of a Pie Chart: an empty `size` before `theta`, an empty `theta` before `y`; and the Excel rules: a Grouped Bar Chart with a quantitative or a nominal `color` and no `group`, a Histogram with an empty `x` field beside `y`, and the row values Excel reads after its temporal conversion: a Histogram with an empty `x` field over a numeric and over a `YearMonth` `""` key, a Histogram of a quantitative `YearMonth` field, a Radar Chart with one `YearMonth` metric in three spellings, a Pyramid Chart with a date `color` and a null and with a `Year` `color` as numbers and strings, a Waterfall Chart of a quantitative `YearMonth` `y`, and a Candlestick Chart with a null first date and with month-name dates out of order; and the facts flint-chart 1.1 changes, each recorded with the outcome of the folder's version: Boxplots over 9 or 10 dates a month, a quarter or about two weeks apart and over dates with a time of day (the snapshot cadence), a Candlestick Chart over ISO midnights in two zones, a Pyramid Chart whose `color` holds one midnight as a timestamp and as a date or one time in two spellings, and a Radar Chart over midnights in two zones and over one time in two spellings (the ISO date-times Excel reads after its temporal conversion, with `DateTime` as the control), a Map and a Choropleth with a boundary file, inline boundary shapes or a map style of their own, accepted and rejected, a Map with `strokeWidth` and no `order`, a Bar Chart with a null note, a note without a key or without text on a row, a null region or one whose `x` is a string, also from a theme's `compileDefaults`, a Scatter Plot with a null enclosure or one whose `targets` are a string, and a Bar Chart with a null `updates` entry; each malformed option breaks upstream's declared type and throws on Vega-Lite 1.1, and no malformed shape that assembles there is recorded; and the facts flint-chart 1.2 changes, recorded with the outcome of the folder's version (1.1.1, 1.2.1 or 1.2.2): a Map and a Choropleth with a projection centre of their own, out of range and as a string (1.1.1 drops them with `invalid-option-value`, 1.2 keeps the first), a Bar Chart with an empty, an invalid and a German `options.locale` and with a null `referenceLabels` entry (1.1.1 reads neither option; 1.2.1 and 1.2.2 throw on Vega-Lite) and, in the 1.1.1 folder, with `referenceLabels` that are not an array (the 1.2.1 and 1.2.2 folders replace that case with a theme whose `compileDefaults` hold a null reference label, because a typed list cannot hold a non-array), a Scatter Plot and a Connected Scatter Plot over a typed temporal `x` and over ISO dates, a Pie Chart with `color`, `size`, `x` and `y` all bound, and a Line Chart with `detail`; in the 1.2.1 and 1.2.2 folders also a Bar Chart coloured by binned revenue with `bins: "auto"`, one with a numeric measure `tickDensity` and one with a legend swatch per mark). Only documents the SDK model can express are listed. A case is recorded on every backend that has the template; the unknown chart type and the missing template on every backend. |
| `probe-expectations.jsonl` | The outcomes of the crafted cases, in the `expectations.jsonl` format. |
| `manifest.json` | See Provenance; `probeCases` is the number of crafted cases. |
| `probes.json` | The runtime probe record of the version (`generator/src/probes.ts`; [generator.md](generator.md#probes)): null handling, row shapes, theme backends, `Object.prototype` names, value inference, `Date.parse`, the channel types of `resolveChannelSemantics` (`channelTypes`) with the document of each probe (`channelTypeInputs`), what `convertTemporalData` writes for a grid of values and semantic types (`temporalConversion`), the channels `assembleExcel` and `assembleImageCharts` read per chart type and base (`channelReads.reads`), and the channels the four layout assemblers read there that the template does not declare (`channelReads.layoutReads`). |
| `known-failures.txt` | Fixture ids, one per line, whose round-trip is a known failure (`#` starts a comment). The step creates the file empty and never rewrites it. |

## Counts on flint-chart 0.5.1

| Backend | Cases with the template | Throws | Recorded warnings |
|---|---|---|---|
| vegalite | 886 | 0 | `overflow` 76, `negative-values-pyramid` 1 |
| echarts | 866 | 0 | `overflow` 74 |
| chartjs | 743 | 0 | `overflow` 57 |
| plotly | 894 | 0 | `overflow` 63 |
| excel | 695 | 219 | `excel-radar-fill-unsupported` 13 |

The 219 Excel throws by reason:

| Count | Reason |
|---|---|
| 130 | faceting |
| 46 | quantitative x and y required (XY chart) |
| 7 | quantitative y required (line chart) |
| 7 | colour-grouped box and whisker |
| 5 | one quantitative measure axis required (bar chart) |
| 5 | non-initial total points (waterfall) |
| 3 | continuous colour (scatter) |
| 3 | continuous grouping |
| 3 | quantitative y required (box and whisker) |
| 2 | continuous colour (line chart) |
| 2 | final total (waterfall) |
| 1 each | shape encoding; continuous colour (stacked bar); unlegended detail series; negative pyramid values; quantitative y required (area chart); categorical radar x |

No corpus fixture produces `invalid-option-value`; the crafted cases do (`option value invalid`, `option array value`).

## Contract results on flint-chart 1.2.2

- `FixtureRoundTripTests`: every stored fixture of every folder round-trips: 934 on 0.5.1, 956 on 1.0.0, 1.0.1 and 1.1.1, and 960 on 1.2.1 and 1.2.2.
- `FixtureExpectationTests`: the 960 corpus cases and the 147 crafted cases of 1.2.2 pass (the same on 1.2.1; 956 and 144 on 1.1.1, 128 crafted cases on 1.0.1, 60 on 1.0.0, each run while that version was pinned). For each recorded backend: a throw is reported as an Error whose code explains the recorded message (a table maps message prefixes such as `Static series` or `Unknown theme` to codes, and an Excel `validate()` message to `excel_unsupported`, `data_empty`, `data_url_only` or the encodings codes; an unmapped message fails), no non-throwing case gets a throw-class Error, `invalid_option_value` is reported exactly when upstream records `invalid-option-value`, a `sort_by_invalid` Warning exactly when it records `invalid_sort`, and a `map_width_without_routes` Warning on Vega-Lite only where it records `map-width-without-routes` (one direction: the rule does not read whether the rows leave a route empty). `Validate(input, null).IsValid` holds exactly when no backend with the template throws. `FixtureSet_MatchesItsManifest` fails when a file is missing or truncated: the case counts must equal `manifest.json`, every case must have an expectation line, and `upstream` must equal `FlintUpstream.Version`.
- The crafted cases found one rule that was wrong: Excel was reported to reject every static series, but it reads an array encoding as an unbound channel and assembles a Line Chart with a static series on `color`.
- `known-failures.txt` is empty: no fixture needed a model or converter fix.
- The 1.2.2 folder has the cases of the 1.2.1 folder with corpus case `Semantic Context|#4` asking for its log axis (`chartProperties.logScale_y`, title `Population Log Scale (asked for)`), because flint-chart 1.2.2 no longer picks a log axis from the data; its outcomes are unchanged, and the crafted cases, their outcomes and `known-failures.txt` are the same as in the 1.2.1 folder. 37 corpus cases differ in their `overflow` warning and in nothing else: flint-chart 1.2.2 keeps every value of an axis that misses its room by a little and draws up to 36 panels (12 rows) past the canvas (`src/core/compute-layout.ts:106-121`), so `overflow` is gone from 27 Vega-Lite, 27 ECharts, 13 Chart.js and 20 Plotly outcomes (89 to 64, 88 to 61, 62 to 49 and 78 to 58 cases with it), mostly small multiples, and Vega-Lite records it on two Lollipop cases (`Discrete Axis Sizing|#33` and `#35`). No throw changes: Excel still throws on 197 of 701 cases and Image-Charts on 175 of 617. `warnings` records codes only, so the new `total`, `shown`, `needed` and `omitted` members of a warning are not recorded. `probes.json` differs only in six `layoutReads` entries: Sunburst, Tree and Treemap `row` are no longer read on ECharts, and Bar Table `group` is read by Vega-Lite instead of Plotly.
- The 1.2.1 folder has the cases of the 1.1.1 folder with crafted case #137 replaced (a theme whose `compileDefaults` hold a null reference label instead of `referenceLabels` that are not an array), the four Slope Chart cases and three crafted cases more. Its outcomes differ from those of 1.1.1 as follows. In the corpus Excel throws on 197 of 701 cases (218 on 1.1.1): 21 throws become none, all on a Scatter Plot with a temporal `x`, and the message of the 25 Scatter Plots that still throw changes (the XY rule now takes a quantitative or temporal `x`, and the message says so); the corpus warnings are the same, and Vega-Lite records 912 cases and Plotly 905 (908 and 901 on 1.1.1). Of the crafted cases, Excel throws on 62 (66) and Vega-Lite on 32 (30). The Excel messages of #67, #68, #75 and #76 change, #128 and #131 keep the projection centre without `invalid-option-value`, #134 records `unknown-locale` on all six backends (Image-Charts through `_warnings`), #136 throws on Vega-Lite, as does the replaced #137 (a different document than in the 1.1.1 folder), #138 to #141 no longer throw on Excel, and #144 to #146 are new. `probes.json` differs in `channelReads` (the new `effects`) and has 16 more `dateParse` entries (eleven dotted dates, one slash date and four decade words); the 35 entries both records share are equal.
- The 1.1.1 folder has the cases of the 1.0.1 folder and 16 more, the facts of flint-chart 1.2 below (recorded with the outcomes of 1.1.1, which ignores most of them). Its probe record differs in `channelTypes`, `temporalConversion` and `channelReads`, and its outcomes as follows. In the corpus, Plotly records 78 `overflow` warnings (71 on 1.0.1) and Vega-Lite 2 `map-total-on-choropleth`; Excel still throws on 218 cases and Image-Charts on 175. Of the crafted cases, 26 change: a malformed note, region or enclosure throws on Vega-Lite (8), a null `updates` entry on the four layout backends (1), Vega-Lite records `invalid-option-value` for a boundary file of unknown ids, an empty map style and a boundary URL beside inline shapes (4) and `map-width-without-routes` for a Map with `strokeWidth` and no `order` (1), and 12 Excel outcomes over dates change (6 Boxplots, 2 Candlestick, 2 Pyramid and 2 Radar Charts).

## Image-Charts on flint-chart 1.0.1, 1.1.1, 1.2.1 and 1.2.2

The corpus counts are the same on the four versions.

- 617 of the 956 corpus cases (960 on 1.2.1 and 1.2.2, with no Image-Charts case among the four added) have an Image-Charts chart type. Image-Charts throws on 175 of them (129 bound facets, 46 Scatter Plots without quantitative `x` and `y`) and records no warnings.
- 99 of the 144 crafted cases of 1.1.1 are recorded on Image-Charts, and 102 of the 147 of 1.2.1 and 1.2.2; 43 of them throw there on each.
- Two documents throw on Image-Charts alone: the crafted `sparkline faceted on column` and `sparkline without y` (a Sparkline has no Excel template). Every other Image-Charts throw also throws on another backend that has the template, so on the fixtures adding Image-Charts to the null target changes `IsValid` for those two only.
- `FixtureExpectationTests` maps the messages `Image-Charts backend does not support chart type` to `unknown_chart_type` or `chart_type_not_on_backend`, and every other `Image-Charts backend` message to `image_charts_unsupported` or an encodings or data code; the shared-core `TypeError`s map as on the other backends.

## Cross-check against upstream's shared test data

`generator/src/extract/crosscheck.ts` is a one-off step, not run in CI. It compares the mapped fixtures with the `shared/test-data/*/input.json` files of the upstream git tag `0.5.1`. Those files are not in the npm tarball. The step matches each file to a fixture by the generator group and the title in its `meta.json`.

```
curl -sL https://codeload.github.com/microsoft/flint-chart/tar.gz/refs/tags/0.5.1 | tar xz -C <dir>
cd generator && npm run crosscheck -- <dir>/flint-chart-0.5.1
```

Result of the run on 2026-10-17, against the tag tarball:

- Upstream has 705 `input.json` files; 645 match a fixture.
- 60 do not match:
  - 49 have no generator in `meta.json`: gallery pages for Bullet, Choropleth, Connected Scatter, ECDF, Gantt, Map, Range Area, Slope and Violin.
  - 11 have titles that no longer exist in the 0.5.1 generators: Area Chart 5, Streamgraph 3, Grouped Bar 1, Stacked Bar 1, Omni: Waterfall 1.

| Difference | Matched inputs |
|---|---|
| `chart_spec.baseSize` only upstream (always `{"width":400,"height":300}`) | 645 |
| `options` only upstream (always `{"addTooltips":true}`) | 631 |
| `options` differ (upstream adds `addTooltips: true` to the case's own options) | 14 |
| data values differ | 32 |
| data shape (row count or first-row keys) differs | 11 of those 32 |
| `chartType`, encoding fields, encoding types, `semantic_types`, `chartProperties` | identical in all 645 |

Reading:
- The mapping is semantically equal to upstream's inputs in everything the mapping writes.
- Upstream's converter adds two defaults that the mapping leaves out: `baseSize` and `addTooltips`.
- In 32 cases from 10 groups (Area, Bar, Candlestick, Dates: Hours, Dates: Year, Grouped Bar, Radar, Stacked Bar, Streamgraph, Waterfall), upstream's rows differ from a seeded UTC run. The cause was not investigated; the files were probably written with another random sequence or an earlier generator.

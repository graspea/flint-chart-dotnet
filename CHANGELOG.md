# Changelog

All notable changes to this project are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow the four-part scheme of [docs/versioning.md](docs/versioning.md): the first three parts are the `flint-chart` version the release tracks.

## [Unreleased]

## [1.2.2.1-preview.2] - 2026-12-25

### Added

- The package carries a `net11.0` build (`lib/net11.0/`) beside `net10.0`. The public API and the JSON output are identical on both.

### Changed

- `flint-cs` needs .NET 10 or later, as the library does, and installing it needs .NET SDK 10 or later.
- The source generator needs the C# compiler of Roslyn 5.0, which every SDK that builds `net10.0` has (.NET SDK 10.0.100, Visual Studio 2026 18.0). The analyzer sits under `analyzers/dotnet/roslyn5.0/cs/`. The C# 12 floor of the generated code is unchanged.

### Removed

- The `net8.0` build. .NET 8 and 9 went out of support on 2026-11-10, so the package targets `net10.0` and `net11.0`. A project on .NET 8 or 9 stays on `1.2.2.1-preview.1`, the last version with a `net8.0` build.

## [1.2.2.1-preview.1] - 2026-12-18

Tracks `flint-chart` 1.2.2 (npm). `flint-chart` 1.2.0 and 1.2.1 are skipped on purpose: no release tracks them ([docs/versioning.md](docs/versioning.md)); `1.2.1.1-preview.1` was prepared but never published, and its changes are listed here. This entry covers 1.2.0, 1.2.1 and 1.2.2 against 1.1.1, and names 1.2.0 (written `flint-chart` 1.2) or 1.2.2 where a change first appeared upstream. No `PublicAPI` line is removed except the value of the `FlintUpstream.Version` constant; the members whose upstream type widened keep their name and type under FLINT0002 and the removed `scale` keys under FLINT0001 ([docs/deprecations.md](docs/deprecations.md)). The validation outcome changes are listed under Added, Changed and Fixed.

<details>
<summary>IR diff, flint-chart 1.1.1 → 1.2.1 (from the 1.2.1 sync pull request; BREAKING 35 · behavioural 113 · additive 86 · cosmetic 17)</summary>

**Properties**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.chartTypes[Boxplot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Boxplot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Bump Chart].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Bump Chart].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Candlestick Chart].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Candlestick Chart].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[projectionCenter].acceptsLabel` |  | `"any [longitude, latitude] in degrees"` | additive |
| added | `catalog.chartTypes[Connected Scatter Plot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Connected Scatter Plot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[ECDF Plot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[ECDF Plot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Gantt Chart].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Gantt Chart].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Line Chart].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Line Chart].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[opacity]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[projectionCenter].acceptsLabel` |  | `"any [longitude, latitude] in degrees"` | additive |
| added | `catalog.chartTypes[Marginal Plot].backends.vegalite.properties[equalAxes]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Marginal Plot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Marginal Plot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Radar Chart].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Radar Chart].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Ranged Dot Plot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Ranged Dot Plot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Regression].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Regression].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Scatter Plot].backends.vegalite.properties[equalAxes]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Scatter Plot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Scatter Plot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Slope Chart].backends.vegalite.properties[showPoints]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Slope Chart].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Slope Chart].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Sparkline].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Sparkline].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Strip Plot].backends.vegalite.properties[zeroLine_x]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Strip Plot].backends.vegalite.properties[zeroLine_y]` |  | `{…}` | additive |

**Semantic types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.semanticTypes[IndexNumber]` |  | `{…}` | additive |

**Input types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `types.AssembleOptions.props[boxAspect]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[equalAxes]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[layoutSearchTry]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[layoutSearch]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[locale]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[plotAspect]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[referenceLabels]` |  | `{…}` | additive |
| changed | `types.AssembleOptions.props[rowNamesAbove].doc` | `` "Internal: the names down y stand on their own line above each bar. The y band starts at\\n`scale` ti… `` | `"Internal: the names down y stand on their own line above each bar. Each y band is the house\\nband a…` | cosmetic |
| added | `types.AssembleOptions.props[rowNamesAbove].type.props[room]` |  | `{…}` | BREAKING |
| removed | `types.AssembleOptions.props[rowNamesAbove].type.props[scale]` | `{…}` |  | BREAKING |
| added | `types.AssembleOptions.props[shapeHold]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[shortenValueLabels]` |  | `{…}` | additive |
| added | `types.AxisRole.props[ends]` |  | `{…}` | additive |
| added | `types.AxisRole.props[guides]` |  | `{…}` | additive |
| added | `types.AxisRole.props[restep]` |  | `{…}` | additive |
| added | `types.AxisRole.props[steps]` |  | `{…}` | additive |
| changed | `types.AxisRole.props[tickDensity].doc` | `"How finely a *measure* ruler is graduated: one gradation per 60 / 45 / 30px\\nof axis, floored at th…` | `"How finely a *measure* ruler is graduated. A name aims at a count of intervals, held between px\\nga…` | cosmetic |
| changed | `types.AxisRole.props[tickDensity].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.AxisRole.props[tickDensity].type.members` |  | `[…]` | additive |
| removed | `types.AxisRole.props[tickDensity].type.values` | `[…]` |  | BREAKING |
| added | `types.CanvasTreatment.props[columns]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[axis]` |  | `{…}` | additive |
| changed | `types.ChartEncoding.props[bins].doc` | `` "Colour channel: quantize a continuous measure into this many bins; `0` keeps the ramp continuous." `` | `` "Colour channel: step a continuous measure into about this many classes; `0` keeps the ramp\\ncontinu… `` | cosmetic |
| changed | `types.ChartEncoding.props[bins].type.kind` | `"number"` | `"union"` | BREAKING |
| added | `types.ChartEncoding.props[bins].type.members` |  | `[…]` | additive |
| added | `types.ChartEncoding.props[labels]` |  | `{…}` | additive |
| added | `types.ChartUpdateOp.members[10]` |  | `{…}` | additive |
| changed | `types.ChartUpdateOp.members[4].props[name].doc` | `` "Names the enclosure, so several stand together and each clears on its own (`value: null`)." `` | `` "Names the line, so several stand together and each clears on its own (`value: null`)." `` | cosmetic |
| changed | `types.ChartUpdateOp.members[4].props[op].type.value` | `"annotate-enclosure"` | `"annotate-reference"` | BREAKING |
| changed | `types.ChartUpdateOp.members[4].props[value].type.name` | `"EnclosureAnnotationSpec"` | `"ReferenceAnnotationSpec"` | BREAKING |
| removed | `types.ChartUpdateOp.members[5].props[axes]` | `{…}` |  | BREAKING |
| added | `types.ChartUpdateOp.members[5].props[name]` |  | `{…}` | BREAKING |
| changed | `types.ChartUpdateOp.members[5].props[op].type.value` | `"set-viewport"` | `"annotate-enclosure"` | BREAKING |
| removed | `types.ChartUpdateOp.members[5].props[value].doc` | `"A box on each axis, or a region of a multi-level projected chart to frame."` |  | cosmetic |
| added | `types.ChartUpdateOp.members[5].props[value].nullable` |  | `true` | additive |
| changed | `types.ChartUpdateOp.members[5].props[value].type.kind` | `"object"` | `"ref"` | BREAKING |
| added | `types.ChartUpdateOp.members[5].props[value].type.name` |  | `"EnclosureAnnotationSpec"` | additive |
| removed | `types.ChartUpdateOp.members[5].props[value].type.props` | `[…]` |  | BREAKING |
| added | `types.ChartUpdateOp.members[6].props[axes]` |  | `{…}` | BREAKING |
| removed | `types.ChartUpdateOp.members[6].props[field]` | `{…}` |  | BREAKING |
| changed | `types.ChartUpdateOp.members[6].props[op].type.value` | `"set-order"` | `"set-viewport"` | BREAKING |
| removed | `types.ChartUpdateOp.members[6].props[scope]` | `{…}` |  | BREAKING |
| added | `types.ChartUpdateOp.members[6].props[value]` |  | `{…}` | BREAKING |
| removed | `types.ChartUpdateOp.members[6].props[values]` | `{…}` |  | BREAKING |
| added | `types.ChartUpdateOp.members[7].props[field]` |  | `{…}` | BREAKING |
| removed | `types.ChartUpdateOp.members[7].props[name]` | `{…}` |  | BREAKING |
| changed | `types.ChartUpdateOp.members[7].props[op].type.value` | `"set-overlay"` | `"set-order"` | BREAKING |
| added | `types.ChartUpdateOp.members[7].props[scope]` |  | `{…}` | BREAKING |
| removed | `types.ChartUpdateOp.members[7].props[value]` | `{…}` |  | BREAKING |
| added | `types.ChartUpdateOp.members[7].props[values]` |  | `{…}` | BREAKING |
| changed | `types.ChartUpdateOp.members[8].props[op].type.value` | `"set-freeform-overlay"` | `"set-overlay"` | BREAKING |
| changed | `types.ChartUpdateOp.members[8].props[value].type.name` | `"FreeformOverlaySpec"` | `"ChartOverlaySpec"` | BREAKING |
| added | `types.ChartUpdateOp.members[9].props[name]` |  | `{…}` | BREAKING |
| changed | `types.ChartUpdateOp.members[9].props[op].type.value` | `"set-data"` | `"set-freeform-overlay"` | BREAKING |
| removed | `types.ChartUpdateOp.members[9].props[source]` | `{…}` |  | BREAKING |
| added | `types.ChartUpdateOp.members[9].props[value].nullable` |  | `true` | additive |
| changed | `types.ChartUpdateOp.members[9].props[value].type.kind` | `"object"` | `"ref"` | BREAKING |
| added | `types.ChartUpdateOp.members[9].props[value].type.name` |  | `"FreeformOverlaySpec"` | additive |
| removed | `types.ChartUpdateOp.members[9].props[value].type.props` | `[…]` |  | BREAKING |
| added | `types.PointGeometry.props[fillOpacity]` |  | `{…}` | additive |
| added | `types.PointGeometry.props[fill].doc` |  | `` "How every dot is filled: `solid`, `hollow` (a ring in the series ink, which a light ink darkens\\nin… `` | cosmetic |
| added | `types.PointGeometry.props[fill].type.values[tint]` |  | `"tint"` | additive |
| added | `types.PointGeometry.props[vertexFill]` |  | `{…}` | additive |
| added | `types.ReferenceAnnotationSpec` |  | `{…}` | additive |
| added | `types.SemanticAnnotation.props[unitPlacement]` |  | `{…}` | additive |
| changed | `types.ThemeAnnotation.props[numberFormat].type.props[compact].doc` | `"Number compaction (1,250,000 → 1.25M). The theme says whether, how and where; the field\\nsays wheth…` | `"Number compaction (1,250,000 → 1.25M). The theme says whether, how and where; the field\\nsays wheth…` | cosmetic |
| changed | `types.ThemeAnnotation.props[numberFormat].type.props[compact].type.props[per].doc` | `` "`scale` (default): one unit for a whole ruler or label set, from its largest value; `value`: each i… `` | `` "`scale`: one unit for a whole ruler or label set, from its largest value; `value`: each its own.\\nU… `` | cosmetic |
| changed | `types.ThemeAnnotation.props[numberFormat].type.props[compact].type.props[show].doc` | `` "`auto` (the default once `compact` is stated) compacts where the largest value reaches `threshold`.… `` | `` "How readily numbers are compacted, rulers (measure axes, keys to values) and value labels alike:\\n`… `` | cosmetic |
| added | `types.ThemeAnnotation.props[numberFormat].type.props[compact].type.props[show].type.values[readily]` |  | `"readily"` | additive |
| added | `types.ThemeAnnotation.props[numberFormat].type.props[compact].type.props[show].type.values[sparingly…` |  | `"sparingly"` | additive |
| changed | `types.ThemeAnnotation.props[numberFormat].type.props[compact].type.props[threshold].doc` | `"The least largest value that is compacted. Default 10,000."` | `` "The least largest value that is compacted. Default a million where `sparingly`, ten thousand where … `` | cosmetic |
| added | `types.ThemeAnnotation.props[unitPlacement]` |  | `{…}` | additive |
| added | `types.ThemeAnnotation.props[unitsInAxisTitle].doc` |  | `` "Write the unit in the axis title even where it is placed on the ticks (`unitPlacement: 'ticks'`)\\no… `` | cosmetic |
| changed | `types.ThemeCompileDefaults.doc` | `"Compiler settings the house prefers — the size it draws at, how far a chart\\nmay stretch, how much …` | `"Compiler settings the house prefers — the size it draws at, how far a chart\\nmay stretch, how much …` | cosmetic |
| added | `types.ThemeCompileDefaults.props[boxAspect]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[equalAxes]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[layoutSearchTry]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[layoutSearch]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[plotAspect]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[referenceLabels]` |  | `{…}` | additive |
| changed | `types.ThemeCompileDefaults.props[rowNamesAbove].doc` | `` "Internal: the names down y stand on their own line above each bar. The y band starts at\\n`scale` ti… `` | `"Internal: the names down y stand on their own line above each bar. Each y band is the house\\nband a…` | cosmetic |
| added | `types.ThemeCompileDefaults.props[rowNamesAbove].type.props[room]` |  | `{…}` | BREAKING |
| removed | `types.ThemeCompileDefaults.props[rowNamesAbove].type.props[scale]` | `{…}` |  | BREAKING |
| added | `types.ThemeCompileDefaults.props[shapeHold]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[shortenValueLabels]` |  | `{…}` | additive |
| added | `types.ThemeDataLabels.props[show].doc` |  | `` "The house's habit where the chart does not say (`showValueLabels`). Values printed beside a\\nvalue … `` | cosmetic |
| changed | `types.ThemeLabels.props[rowNames].doc` | `` "Where the names of horizontal bars stand. `beside` (the default): down the y axis, left of the\\nbar… `` | `` "Where the names of horizontal bars stand. `beside` (the default): down the y axis, left of the\\nbar… `` | cosmetic |
| added | `types.ThemeLabels.props[timeContext]` |  | `{…}` | additive |
| added | `types.ThemeLegend.props[frame]` |  | `{…}` | additive |
| added | `types.ThemeLegend.props[placement].doc` |  | `"The placements the house allows, best first. A key stands at another edge only where none of\\nthese…` | cosmetic |
| added | `types.ThemeLegend.props[swatchSize]` |  | `{…}` | additive |
| changed | `types.ThemeLegend.props[swatch].doc` | `` "The symbol beside each name in a key to categories: `auto` (default) takes it from the mark —\\na sq… `` | `` "The symbol beside each name in a key to categories: `auto` (default) takes it from the mark —\\na sq… `` | cosmetic |
| changed | `types.ThemeLegend.props[swatch].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.ThemeLegend.props[swatch].type.members` |  | `[…]` | additive |
| removed | `types.ThemeLegend.props[swatch].type.values` | `[…]` |  | BREAKING |
| added | `types.ThemeMarks.props[point].type.props[fillOpacity]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[point].type.props[fill].type.values[tint]` |  | `"tint"` | additive |
| added | `types.ThemeMarks.props[point].type.props[vertexFill]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[stackOrder]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[axis].type.props[crossMeasure]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[grid].type.props[crossMeasure]` |  | `{…}` | additive |

**Behaviour probes**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| removed | `probes.channelReads.bases.Connected Scatter Plot\|#5` | `{…}` |  | behavioural |
| removed | `probes.channelReads.layoutReads.chartjs.Range Area Chart.Range Area Chart\|#7[detail]` | `"detail"` |  | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.Image-Charts: Core Templates\|#3[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.Plotly: Core Templates\|#3[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Area Chart.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bar Chart.Probe\|#42[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bar Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bar Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bar Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Boxplot.Probe\|#54[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Boxplot.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Boxplot.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Boxplot.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Boxplot.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bump Chart.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bump Chart.y measure[y2]` |  | `"y2"` | behavioural |
| removed | `probes.channelReads.layoutReads.vegalite.Choropleth.x category, y measure[y2]` | `"y2"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.vegalite.Choropleth.y measure[y2]` | `"y2"` |  | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.Connected Scatter Plot\|#4[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.Connected Scatter Plot\|#4[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.Connected Scatter Plot\|#7[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.Connected Scatter Plot\|#7[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.Probe\|#141[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Connected Scatter Plot.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Density Plot.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Grouped Bar Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Grouped Bar Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Grouped Bar Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Histogram.Probe\|#86[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Histogram.Probe\|#86[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Histogram.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Histogram.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Histogram.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Histogram.y measure[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.Probe\|#143[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.Probe\|#29[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Line Chart.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Lollipop Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Lollipop Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Lollipop Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| removed | `probes.channelReads.layoutReads.vegalite.Map.x category, y measure[y2]` | `"y2"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.vegalite.Map.y measure[y2]` | `"y2"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.vegalite.Range Area Chart.Range Area Chart\|#7[detail]` | `"detail"` |  | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Range Area Chart.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Range Area Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Ranged Dot Plot.Ranged Dot Plot\|#1[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Ranged Dot Plot.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Ranged Dot Plot.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Ranged Dot Plot.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Ranged Dot Plot.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Ranged Dot Plot.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Regression.Regression\|#10[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Regression.Regression\|#11[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Regression.Regression\|#1[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Regression.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Regression.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Probe\|#139[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Probe\|#75[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Probe\|#76[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Scatter Plot\|#13[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Semantic Context\|#6[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Semantic Context\|#6[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.Chart.js: Slope\|#2[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.Slope Chart\|#5[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.Slope Chart\|#7[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.Slope Chart\|#8[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Slope Chart.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Stacked Bar Chart.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Stacked Bar Chart.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Stacked Bar Chart.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Streamgraph.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.Strip Plot\|#1[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.Strip Plot\|#2[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Strip Plot.y measure[y2]` |  | `"y2"` | behavioural |
| removed | `probes.channelReads.reads.excel.Connected Scatter Plot.Connected Scatter Plot\|#5` | `[…]` |  | behavioural |
| added | `probes.channelReads.reads.excel.Connected Scatter Plot.Probe\|#141` |  | `[…]` | behavioural |
| added | `probes.channelReads.reads.excel.Donut Chart.Donut Chart\|#4[x]` |  | `"x"` | behavioural |
| added | `probes.channelReads.reads.excel.Donut Chart.Donut Chart\|#4[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.reads.excel.Donut Chart.slice and value[x]` |  | `"x"` | behavioural |
| added | `probes.channelReads.reads.excel.Donut Chart.slice and value[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.reads.excel.Grouped Bar Chart.Omni: Grouped Bar\|#0[detail]` |  | `"detail"` | behavioural |
| added | `probes.channelReads.reads.excel.Line Chart.Line Chart\|#16[detail]` |  | `"detail"` | behavioural |
| added | `probes.channelReads.reads.excel.Line Chart.Line Chart\|#17[detail]` |  | `"detail"` | behavioural |
| added | `probes.channelReads.reads.excel.Pie Chart.Gallery: Pie\|#0[x]` |  | `"x"` | behavioural |
| added | `probes.channelReads.reads.excel.Pie Chart.Gallery: Pie\|#0[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.reads.excel.Pie Chart.Probe\|#142[x]` |  | `"x"` | behavioural |
| added | `probes.channelReads.reads.excel.Pie Chart.slice and value[x]` |  | `"x"` | behavioural |
| added | `probes.channelReads.reads.excel.Pie Chart.slice and value[y]` |  | `"y"` | behavioural |
| removed | `probes.channelReads.reads.excel.Scatter Plot.Probe\|#125` | `[…]` |  | behavioural |
| added | `probes.channelReads.reads.excel.Scatter Plot.Probe\|#139` |  | `[…]` | behavioural |

</details>

<details>
<summary>IR diff, flint-chart 1.2.1 → 1.2.2 (from the 1.2.2 sync pull request; BREAKING 0 · behavioural 6 · additive 9 · cosmetic 2)</summary>

**Input types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `types.AssembleOptions.props[nameStep]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[scaleRows]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[selfLaidGrid]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[versionFields]` |  | `{…}` | additive |
| changed | `types.FilterFieldOptions.props[all].doc` | `` "Whether a single-choice dropdown offers All. Defaults to true, except in `filter` mode for a\\nfield… `` | `` "Whether a single-choice dropdown offers All; `false` also makes an `auto` field that dropdown,\\nsin… `` | cosmetic |
| added | `types.ThemeCompileDefaults.props[nameStep]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[scaleRows]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[selfLaidGrid]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[versionFields]` |  | `{…}` | additive |
| added | `types.ThemeFacets.props[header].type.props[lines]` |  | `{…}` | additive |
| changed | `types.ThemeLegend.props[suppressWhenAxisNames].doc` | `"The legend restates the categorical axis — delete it."` | `"A key over the same field as a category axis restates it — every mark already stands at its\\nname —…` | cosmetic |

**Behaviour probes**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| removed | `probes.channelReads.layoutReads.echarts.Sunburst Chart.ECharts: Sunburst\|#1[row]` | `"row"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.echarts.Sunburst Chart.Omni: Sunburst\|#0[row]` | `"row"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.echarts.Tree.ECharts: Tree *\|#0[row]` | `"row"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.echarts.Treemap.ECharts: Treemap\|#1[row]` | `"row"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.plotly.Bar Table.Bar Table\|#18[group]` | `"group"` |  | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Bar Table.Bar Table\|#18[group]` |  | `"group"` | behavioural |

</details>

### Added

- The `flint-chart` 1.2 catalog: the Vega-Lite properties `zeroLine_x` and `zeroLine_y` on Boxplot, Bump Chart, Candlestick Chart, Connected Scatter Plot, ECDF Plot, Gantt Chart, Line Chart, Marginal Plot, Radar Chart, Ranged Dot Plot, Regression, Scatter Plot, Slope Chart, Sparkline and Strip Plot, `equalAxes` on Scatter Plot and Marginal Plot, `showPoints` on Slope Chart and `opacity` on Map; and the semantic type `IndexNumber` (`SemanticType.IndexNumber`).
- The options of `flint-chart` 1.2 on `AssembleOptions`, and the same members on `ThemeCompileDefaults`: `BoxAspect`, `EqualAxes`, `LayoutSearch`, `LayoutSearchTry`, `PlotAspect`, `ReferenceLabels`, `ShapeHold` and `ShortenValueLabels`; `Locale` on `AssembleOptions` only. `Room` on `AssembleOptionsRowNamesAbove` and `Theming.ThemeCompileDefaultsRowNamesAbove` adds px to the band step.
- The theme members of `flint-chart` 1.2: `AxisRole.Guides`, `AxisRole.Restep` and `AxisRole.Steps`; `CanvasTreatment.Columns`; `FillOpacity` and `VertexFill` on `PointGeometry` and `ThemeMarksPoint`; `ThemeAnnotation.UnitPlacement`; `ThemeLabels.TimeContext`; `ThemeLegend.Frame` and `ThemeLegend.SwatchSize`; `ThemeMarks.StackOrder`; and `ThemeStructureAxis.CrossMeasure` (`AxisRole`).
- New accepted values of existing `string?` members: `tint` for `PointGeometry.Fill` and `ThemeMarksPoint.Fill`, and `readily` and `sparingly` for `ThemeAnnotationNumberFormatCompact.Show`.
- The update op `AnnotateReferenceOp` (`annotate-reference`) with `ReferenceAnnotationSpec`: a reference line whose text stands in a gutter past the plot.
- `Theming.TickDensity`, the `tickDensity` of an axis role from flint-chart 1.2: `sparse`, `normal`, `dense` or a gap in px, assigned as a string or a number, with its converter `Serialization.TickDensityConverter`.
- `Theming.LegendSwatchSpec`, the `swatch` of a legend from flint-chart 1.2: one symbol for every mark, assigned as a string, or a symbol per mark family (`arc`, `area`, `bar`, `line`, `point`), with its converter `Serialization.LegendSwatchSpecConverter`.
- `Theming.AxisEnds`, the `ends` of an axis role from flint-chart 1.2: `guide` or `data`, assigned as a string, or per mark kind (`Bars`, `Lines`), with its converter `Serialization.AxisEndsConverter`.
- `ColorBins`, the `bins` of a colour encoding from flint-chart 1.2: a count of classes or `auto`, assigned as a number or a string, with its converter `Serialization.ColorBinsConverter`.
- `ChartEncoding.BinsValue` (`ColorBins`), which owns the `bins` key and also holds `auto`.
- `ChartEncoding.Axis` and `ChartEncoding.Labels` (`axis`, `labels`, flint-chart 1.2): `false` hides the encoding's axis, or only its labels, on Vega-Lite.
- `SemanticAnnotation.UnitPlacement` (`UnitPlacement`; `unitPlacement`, flint-chart 1.2): where the unit is drawn, `Title`, `Ticks` or `None`, or another string through its constructor, with its converter `Serialization.UnitPlacementConverter`.
- `Theming.AxisRole.TickDensityValue` (`TickDensity`), `Theming.ThemeLegend.SwatchValue` (`LegendSwatchSpec`), `Theming.AxisRole.Ends` (`AxisEnds`) and `Theming.ThemeStructureGrid.CrossMeasure` (`RuleSpec`).
- `RetainedScale` on `AssembleOptionsRowNamesAbove` and `Theming.ThemeCompileDefaultsRowNamesAbove`, hidden from IntelliSense. It owns the `scale` key that flint-chart 1.2 removed, so that generated code and source-generated contexts reach it without a warning. It is deleted with `Scale`.
- The options of `flint-chart` 1.2.2 on `AssembleOptions`, and the same members on `ThemeCompileDefaults`: `NameStep` (`AssembleOptionsNameStep`; `Theming.ThemeCompileDefaultsNameStep`), `ScaleRows` (`JsonNode`), `SelfLaidGrid` and `VersionFields`. Upstream marks the first three internal, set by its own plan, and sets `versionFields` from its interactive renderer.
- `AssembleOptions.VersionFields` (flint-chart 1.2.2): Vega-Lite, ECharts, Chart.js and Plotly aggregate each version on its own, and a Heatmap does not sum cells of different versions. Excel and Image-Charts ignore it.
- `Theming.ThemeFacetsHeader.Lines` (`facets.header.lines`, flint-chart 1.2.2): the most lines a small multiple's panel name may take on Vega-Lite, 1 to 3 (default 2; 1 never wraps). A chart's own cap is the chart property `facetLabelLines`, which no template declares, so `Validate` reports it as `unknown_chart_property` (Info) and passes it through.

### Changed

- The package carries a `net10.0` build beside `net8.0` (`lib/net8.0/` and `lib/net10.0/`). The public API and the JSON output are identical on both; .NET 8 consumers are unaffected and keep the same floor (C# 12, `net8.0`).
- `invalid_option_value` is no longer reported for a Vega-Lite Map or Choropleth `projectionCenter` that is a `[longitude, latitude]` pair in range: flint-chart 1.2 keeps it. Plotly still takes the presets only.
- An encoding's `axis` or `labels` that is not a boolean no longer deserialises; before, it was kept in `Extensions`. `flint-cs to-csharp` rejects it.
- `invalid_literal` (Info) also covers `unitPlacement`. A `unitPlacement` that is not a string no longer deserialises; before, it was kept as an unknown member.
- Validation decides `Date.parse` for a dotted date (`1.15.2020` parses, `15.01.2020` does not) and a decade word (`1950s` does not), as V8 does.
- `excel_unsupported` is no longer reported for a temporal `x` on a Scatter or Connected Scatter Plot: flint-chart 1.2 draws it on a date axis. The message now reads "requires a quantitative or temporal x field and a quantitative y field for a native Excel XY chart".
- `unsupported_channel` on Excel says "excel does not draw this channel; may affect layout or metadata" for an undeclared `x`, `y`, `color`, `group` or `detail` on a template that uses the shared layout, where flint-chart 1.2 reads it for the layout or the metadata only.
- `unknown_chart_property` (Info) now says the key "is not declared by this backend's template; passed through" instead of "may have no effect": flint-chart 1.2 reads some undeclared keys, for example `equalAxes` on Vega-Lite chart types other than Scatter and Marginal Plot and, on Excel, `logScale_x`, `logScale_y` and `dodge`.
- `option_overridden_by_backend` (Info) on Excel names only the options flint-chart 1.2 overwrites (`maxStretchX/Y`; `continuousMarkCrossSection` on Stacked Bar, Grouped Bar, Line and Area; `facetAspectRatioResistance` on Line and Area) and every option but `locale` on the templates that bypass the shared layout. Neither Excel nor Image-Charts reports `locale`, which both read.
- `invalid_annotation_option` also covers a null entry of `referenceLabels` (`options` or the theme's `compileDefaults`), which the Vega-Lite assembler of flint-chart 1.2 throws on; `flint-cs to-csharp` and `Graspea.Flint.Generators` report it as `FLINT115`.
- `referenceLabels` is a typed list: `FlintJson.Deserialize` refuses a `referenceLabels` that is not an array. flint-chart 1.2 throws on a non-empty string or an object with a truthy `length` there and assembles any other non-array.
- With `flint-chart` 1.2.2 a target selector (`UpdateTarget.Key`, `UpdateTarget.Where`, `TargetSelector`; the `selector` of `InspectOptions` and `InspectIndexOptions`) names marks by the chart's fields and the names its template states for a mark's value, in the interactive runtime and in `validate_chart`. A key on a column the renderer computes (a Histogram's bin ends, a Calendar's date key, a folded palette's colour key) no longer matches a mark. The chart's own field now does: a Histogram's binned field, a Calendar's `week`, `weekday` and date field, a Waterfall's `from`, `to` and `kind`, an ECDF's `share`, a Density's `density` and x field, and the colour field of a palette-folded chart. The SDK does not check selectors, so no validation outcome changes.
- `flint-chart` 1.2.2 no longer picks a log axis from the data; set `logScale_x` or `logScale_y` (`LogScaleX`, `LogScaleY`) to draw one.
- An `intrinsicDomain` bounds the axis rather than framing it (flint-chart 1.2.2): each end snaps to its bound only where the data comes near it, and a domain that starts above 0 draws no zero baseline.
- An `overflow` warning carries `total` and `shown` on Vega-Lite, ECharts, Chart.js and Plotly, and on Vega-Lite `needed`, the width or height in px that would draw every value (flint-chart 1.2.2). Vega-Lite adds the `info` warning `color-folded`, which lists in `omitted` the values a theme folds into its colour key's "Others (N)". `Validate` reports none of them.
- With `flint-chart` 1.2.2 an axis that misses its room by a little keeps every value, at steps down to 85% of the readable step, and a grid draws up to 36 panels (12 rows) past its canvas, so fewer charts report `overflow`. `Validate` does not report `overflow`.
- `FlintUpstream.Version` is `1.2.2`.

### Deprecated

- `ChartEncoding.Bins` (`FLINT0002`): use `ChartEncoding.BinsValue`. `Bins` still sets the count and reads null when the value is `auto` ([docs/deprecations.md](docs/deprecations.md#FLINT0002)).
- `Theming.AxisRole.TickDensity` and `Theming.ThemeLegend.Swatch` (FLINT0002): use `TickDensityValue` and `SwatchValue`, which also hold the forms flint-chart 1.2 added; the old members read null for them.
- `AssembleOptionsRowNamesAbove.Scale` and `Theming.ThemeCompileDefaultsRowNamesAbove.Scale` (FLINT0001): flint-chart 1.2 removed `scale` and ignores it. `Room` adds px to the band step where `scale` multiplied it, so `Scale` does not set `Room`. The key is read and written as before.

### Fixed

- An encoding key spelled exactly `Scheme` was dropped on read; it is now kept in `Extensions` like any other unknown key.
- A Native AOT app on `net9.0` or later no longer throws "There is no metadata token available for the given member" when a row selector such as `r => r.Month` is resolved against a source-generated `JsonTypeInfo`. The Native AOT sample is now published and run for an app on `net8.0` and on `net10.0`.
- `unsupported_channel` is no longer reported for `order` or `size` on an Excel Line Chart whose `x` holds times of day: flint-chart 1.2 draws that line on a numeric axis and reads both.

## [1.1.1.1-preview.1] - 2026-11-22

Tracks `flint-chart` 1.1.1 (npm). `flint-chart` 1.1.0 is skipped on purpose: no release tracks it ([docs/versioning.md](docs/versioning.md)), so this entry covers 1.1.0 and 1.1.1 against 1.0.1, and names 1.1.0 where a change first appeared upstream. The hand-written surface only grows (no `PublicAPI` removal); the validation outcome changes are listed under Added, Changed and Fixed.

<details>
<summary>IR diff, flint-chart 1.0.1 → 1.1.1 (from the sync pull request; BREAKING 0 · behavioural 179 · additive 80 · cosmetic 6)</summary>

**Channels**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.channels[strokeWidth]` |  | `"strokeWidth"` | additive |
| added | `catalog.channels[text]` |  | `"text"` | additive |
| added | `catalog.chartTypes[Bar Chart].backends.vegalite.channels[detail]` |  | `"detail"` | additive |
| added | `catalog.chartTypes[Choropleth].backends.plotly.channels[text]` |  | `"text"` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.channels[text]` |  | `"text"` | additive |
| added | `catalog.chartTypes[Grouped Bar Chart].backends.vegalite.channels[detail]` |  | `"detail"` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.channels[detail]` |  | `"detail"` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.channels[order]` |  | `"order"` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.channels[shape]` |  | `"shape"` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.channels[strokeWidth]` |  | `"strokeWidth"` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.channels[text]` |  | `"text"` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.channels[detail]` |  | `"detail"` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.channels[order]` |  | `"order"` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.channels[shape]` |  | `"shape"` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.channels[strokeWidth]` |  | `"strokeWidth"` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.channels[text]` |  | `"text"` | additive |
| added | `catalog.chartTypes[Stacked Bar Chart].backends.vegalite.channels[detail]` |  | `"detail"` | additive |

**Properties**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[borderWidth]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[boundaries]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[classCount]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[classes]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[fit]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[graticule]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[keyType]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[mapStyle]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Donut Chart].backends.plotly.properties[sliceNames]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.properties[arrows]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.plotly.properties[curve]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[arrows]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[borderWidth]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[boundaries]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[curve]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[fit]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[graticule]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Map].backends.vegalite.properties[mapStyle]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Pie Chart].backends.plotly.properties[sliceNames]` |  | `{…}` | additive |

**Semantic types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| changed | `catalog.semanticTypes[Number].doc` | `"Generic number (measure fallback)"` | `"Measure not to be added up (or additivity unknown); totals are Count, Amount, Quantity or Profit"` | cosmetic |

**Input types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `types.AnnotationSpec` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[background]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[enclosures]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[notes]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[references]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[regions]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[sparseFillBars]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[sparseFill]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[titleWrap]` |  | `{…}` | additive |
| added | `types.CanvasTreatment.props[contain]` |  | `{…}` | additive |
| added | `types.CanvasTreatment.props[keyScale]` |  | `{…}` | additive |
| added | `types.CanvasTreatment.props[labelScale]` |  | `{…}` | additive |
| changed | `types.ChartAssemblyInput.props[chart_spec].type.props[canvasSize].doc` | `"Hard ceiling on the rendered size in pixels (optional).\\n\\nThe final image — a single plot OR an en…` | `"The box the host shows the chart in, in pixels (optional).\\n\\nThe plot — a single plot OR an entire…` | cosmetic |
| changed | `types.ChartAssemblyInput.props[chart_spec].type.props[chrome].doc` | `` "The house chrome this chart keeps. Unset follows the theme. `false` drops it all; an object\\nturns … `` | `` "The house chrome this chart keeps. Unset follows the theme, except on a map (`Map`,\\n`Choropleth`),… `` | cosmetic |
| added | `types.ChartAssemblyInput.props[updates]` |  | `{…}` | additive |
| added | `types.ChartOverlaySpec` |  | `{…}` | additive |
| changed | `types.ChartSpec.props[canvasSize].doc` | `"Hard ceiling on the rendered size in pixels (optional).\\n\\nThe final image — a single plot OR an en…` | `"The box the host shows the chart in, in pixels (optional).\\n\\nThe plot — a single plot OR an entire…` | cosmetic |
| changed | `types.ChartSpec.props[chrome].doc` | `` "The house chrome this chart keeps. Unset follows the theme. `false` drops it all; an object\\nturns … `` | `` "The house chrome this chart keeps. Unset follows the theme, except on a map (`Map`,\\n`Choropleth`),… `` | cosmetic |
| added | `types.ChartUpdate` |  | `{…}` | additive |
| added | `types.ChartUpdateOp` |  | `{…}` | additive |
| added | `types.EnclosureAnnotationSpec` |  | `{…}` | additive |
| added | `types.FreeformCloneBody` |  | `{…}` | additive |
| added | `types.FreeformOverlayBody` |  | `{…}` | additive |
| added | `types.FreeformOverlaySpec` |  | `{…}` | additive |
| added | `types.FreeformOverlayTransform` |  | `{…}` | additive |
| added | `types.FreeformSvgBody` |  | `{…}` | additive |
| added | `types.HighlightStyle` |  | `{…}` | additive |
| added | `types.InteractionSpec.props[defaults]` |  | `{…}` | additive |
| added | `types.NoteTextStyle` |  | `{…}` | additive |
| added | `types.OverlayFieldEncoding` |  | `{…}` | additive |
| added | `types.OverlayStyleSpec` |  | `{…}` | additive |
| added | `types.RegionAnnotationSpec` |  | `{…}` | additive |
| added | `types.SemanticAnnotation.props[divergingNeutral]` |  | `{…}` | additive |
| added | `types.SemanticAnnotation.props[percentScale]` |  | `{…}` | additive |
| added | `types.SemanticElement` |  | `{…}` | additive |
| added | `types.SemanticTargetRef` |  | `{…}` | additive |
| added | `types.StyleSpec` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[background]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[enclosures]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[notes]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[references]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[regions]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[sparseFillBars]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[sparseFill]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[titleWrap]` |  | `{…}` | additive |
| added | `types.ThemeInteraction.props[highlight]` |  | `{…}` | additive |
| changed | `types.ThemeLegend.props[swatch].doc` | `` "The symbol beside each name in a key to categories: `auto` (default) takes it from the mark —\\na sq… `` | `` "The symbol beside each name in a key to categories: `auto` (default) takes it from the mark —\\na sq… `` | cosmetic |
| added | `types.UpdateRegionSelector` |  | `{…}` | additive |
| added | `types.UpdateTarget` |  | `{…}` | additive |

**Behaviour probes**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `probes.channelReads.bases.Image-Charts: Core Templates\|#5` |  | `{…}` | behavioural |
| added | `probes.channelReads.bases.Probe\|#101` |  | `{…}` | behavioural |
| removed | `probes.channelReads.bases.Probe\|#102` | `{…}` |  | behavioural |
| added | `probes.channelReads.bases.Probe\|#107` |  | `{…}` | behavioural |
| removed | `probes.channelReads.bases.Probe\|#108` | `{…}` |  | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.Density Plot\|#1[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.Density Plot\|#4[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.Density Plot\|#5[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.x and y measures[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.echarts.Density Plot.y category, x measure[x2]` |  | `"x2"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Choropleth.Probe\|#117[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Donut Chart.Probe\|#70[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Donut Chart.Probe\|#78[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.KPI Card.KPI Card\|#1[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Map.Probe\|#118[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Map.Probe\|#19[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Pie Chart.Probe\|#63[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Pie Chart.Probe\|#65[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Pie Chart.Probe\|#81[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Pie Chart.Probe\|#82[column]` |  | `"column"` | behavioural |
| removed | `probes.channelReads.layoutReads.plotly.Range Area Chart.Range Area Chart\|#7[detail]` | `"detail"` |  | behavioural |
| removed | `probes.channelReads.layoutReads.plotly.Slope Chart.Slope Chart\|#5[group]` | `"group"` |  | behavioural |
| added | `probes.channelReads.layoutReads.plotly.Sparkline.Probe\|#60[column]` |  | `"column"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Choropleth.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Choropleth.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Choropleth.x category, y measure[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Choropleth.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Choropleth.y measure[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Map.x and y measures[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Map.x category, y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Map.x category, y measure[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Map.y measure[y2]` |  | `"y2"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Map.y measure[y]` |  | `"y"` | behavioural |
| added | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Image-Charts: Core Templates\|#5` |  | `[…]` | behavioural |
| removed | `probes.channelReads.layoutReads.vegalite.Scatter Plot.Probe\|#125` | `[…]` |  | behavioural |
| added | `probes.channelReads.reads.excel.Candlestick Chart.Probe\|#101` |  | `[…]` | behavioural |
| removed | `probes.channelReads.reads.excel.Candlestick Chart.Probe\|#102` | `[…]` |  | behavioural |
| added | `probes.channelReads.reads.excel.Radar Chart.Probe\|#107` |  | `[…]` | behavioural |
| removed | `probes.channelReads.reads.excel.Radar Chart.Probe\|#108` | `[…]` |  | behavioural |
| changed | `probes.channelTypes.banded x, 10 dates on the 15th of consecutive months` | `"ordinal snapshots"` | `"temporal"` | behavioural |
| changed | `probes.channelTypes.banded x, 10 quarter ends` | `"ordinal snapshots"` | `"temporal"` | behavioural |
| changed | `probes.channelTypes.banded x, 10 semi-monthly dates` | `"ordinal snapshots"` | `"temporal"` | behavioural |
| changed | `probes.channelTypes.banded x, 10 weekly dates with irregular gaps` | `"ordinal snapshots"` | `"temporal"` | behavioural |
| changed | `probes.channelTypes.banded x, 9 days at 10:00Z and one far` | `"temporal"` | `"ordinal snapshots"` | behavioural |
| changed | `probes.channelTypes.banded x, 9 hours UTC and one far` | `"temporal"` | `"ordinal snapshots"` | behavioural |
| changed | `probes.channelTypes.banded x, 9 months on the 5th at 10:00Z every other month and one far` | `"temporal"` | `"ordinal snapshots"` | behavioural |
| changed | `probes.channelTypes.banded x, Date on the 15th of 10 consecutive months` | `"ordinal snapshots"` | `"temporal"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Date` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .DateTime` | `"  2024-01-15T00:00:00  "` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Day` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Decade` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Hour` | `"  2024-01-15T00:00:00  "` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Month` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Quarter` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Timestamp` | `"  2024-01-15T00:00:00  "` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .Year` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .YearMonth` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .YearQuarter` | `"  2024-01-15T00:00:00  "` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.  2024-01-15T00:00:00  .untyped` | `"  2024-01-15T00:00:00  "` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Date` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.DateTime` | `"2024-01-15 00:00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Day` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Decade` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Hour` | `"2024-01-15 00:00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Month` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Quarter` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Timestamp` | `"2024-01-15 00:00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.Year` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.YearMonth` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.YearQuarter` | `"2024-01-15 00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 00:00:00.untyped` | `"2024-01-15 00:00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Date` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.DateTime` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Day` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Decade` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Hour` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Month` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Quarter` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Timestamp` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.Year` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.YearMonth` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.YearQuarter` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15 10:00.untyped` | `"2024-01-15 10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Date` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.DateTime` | `"2024-01-15T00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Day` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Decade` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Hour` | `"2024-01-15T00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Month` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Quarter` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Timestamp` | `"2024-01-15T00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.Year` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.YearMonth` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.YearQuarter` | `"2024-01-15T00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00.untyped` | `"2024-01-15T00:00"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Date` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.DateTime` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Day` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Decade` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Hour` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Month` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Quarter` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Timestamp` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.Year` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.YearMonth` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.YearQuarter` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00
.untyped` | `"2024-01-15T00:00:00\\n"` | `"2024-01-15T00:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05.Date` | `"2024-01-15T00:00:00+05"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05.Decade` | `"2024-01-15T00:00:00+05"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05.Year` | `"2024-01-15T00:00:00+05"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05.YearMonth` | `"2024-01-15T00:00:00+05"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05.YearQuarter` | `"2024-01-15T00:00:00+05"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.Date` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.Day` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.Decade` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.Month` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.Quarter` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.Year` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.YearMonth` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00+05:00.YearQuarter` | `"2024-01-15T00:00:00+05:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.Date` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.Day` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.Decade` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.Month` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.Quarter` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.Year` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.YearMonth` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00-12:00.YearQuarter` | `"2024-01-15T00:00:00-12:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.Date` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.Day` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.Decade` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.Month` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.Quarter` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.Year` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.YearMonth` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.000.YearQuarter` | `"2024-01-15T00:00:00.000"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.Date` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.Day` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.Decade` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.Month` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.Quarter` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.Year` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.YearMonth` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00.YearQuarter` | `"2024-01-15T00:00:00"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.Date` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.Day` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.Decade` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.Month` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.Quarter` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.Year` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.YearMonth` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T00:00:00Z.YearQuarter` | `"2024-01-15T00:00:00Z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Date` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.DateTime` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Day` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Decade` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Hour` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Month` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Quarter` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Timestamp` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.Year` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.YearMonth` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.YearQuarter` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15T10:00.untyped` | `"2024-01-15T10:00"` | `"2024-01-15T10:00:00"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15t00:00:00z.Date` | `"2024-01-15t00:00:00z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15t00:00:00z.Decade` | `"2024-01-15t00:00:00z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15t00:00:00z.Year` | `"2024-01-15t00:00:00z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15t00:00:00z.YearMonth` | `"2024-01-15t00:00:00z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-01-15t00:00:00z.YearQuarter` | `"2024-01-15t00:00:00z"` | `"2024-01-15"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.Date` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.Day` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.Decade` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.Month` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.Quarter` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.Year` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.YearMonth` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |
| changed | `probes.temporalConversion.converted.2024-02-30T00:00:00.YearQuarter` | `"2024-02-30T00:00:00"` | `"2024-02-30"` | behavioural |

</details>

### Added

- The `flint-chart` 1.1.1 catalog: the channels `strokeWidth` and `text` (`Channel.StrokeWidth`, `Channel.Text`); on a Map `order`, `shape`, `strokeWidth`, `text` and `detail`, on a Choropleth `text`, and `detail` on the Vega-Lite Bar, Grouped Bar and Stacked Bar Chart, each with its builder methods (`MapBuilder<TRow>.Order(...)`, `ChoroplethBuilder<TRow>.Text(...)`, …); the Map and Choropleth chart properties `boundaries`, `mapStyle`, `fit`, `graticule` and `borderWidth`, `arrows` and `curve` on the Map, `classes`, `classCount` and `keyType` on the Choropleth, and `sliceNames` on the Plotly Pie and Donut Chart; and the options and theme members the sync pull request lists.
- The options of `flint-chart` 1.1.x on `AssembleOptions`, and the same members on `ThemeCompileDefaults`: `Background`, `Notes`, `Regions` and `Enclosures` (the annotations a chart is drawn with from the start), `References`, `SparseFill`, `SparseFillBars` and `TitleWrap`; `CanvasTreatment.Contain`, `KeyScale` and `LabelScale`; `InteractionSpec.Defaults`; and `ThemeInteraction.Highlight`.
- The hand-written types these members and the update ops use: `SparseFill`, `TitleWrap` and `InteractionDefaults` (each `true`/`false`, converted implicitly, or an object), `UpdateTarget` (a target ref, or a selector by key or by condition: `UpdateTarget.Key(...)`, `UpdateTarget.Where(...)`), `StrokeDash` (a keyword such as `"dash"`, or a list of lengths) and `PercentScale`. `flint-cs to-csharp` and `Graspea.Flint.Generators` write each of them typed.
- `ChartAssemblyInput.Updates` (`updates`, `flint-chart` 1.1.0+), a list of `ChartUpdate`: the notes, overlays, emphasis and viewport the chart applies once it is drawn, kept with the spec. Only the interactive runtime applies them, on Vega-Lite only; a static assembly on any backend draws the chart without them. Each op of a `ChartUpdate` is the class its `op` names (`SetStyleOp`, `AnnotateTextOp`, `AnnotateRegionOp`, `AnnotateEnclosureOp`, `SetViewportOp`, `SetOrderOp`, `SetOverlayOp`, `SetFreeformOverlayOp`, `SetDataOp`, and the deprecated `SetAnnotationOp`); an op this version does not know reads as `UnknownChartUpdateOp` and is written back as read.
- The Error code `update_null` for a `null` entry of `updates`, which the Vega-Lite, ECharts, Chart.js and Plotly assemblers of `flint-chart` 1.1.1 throw on; Excel and Image-Charts never read `updates` ([docs/validation-codes.md](docs/validation-codes.md)). `flint-cs to-csharp` and `Graspea.Flint.Generators` report it as `FLINT115`.
- `SemanticAnnotation.PercentScale` (`percentScale`, `flint-chart` 1.1.0+): how a percentage field's numbers are stored, `PercentScale.Fraction` (0.45 is 45%) or `PercentScale.Percent` (45 is 45%).
- `SemanticAnnotation.DivergingNeutral` (`divergingNeutral`, `flint-chart` 1.1.0+), a `DivergingNeutral`: the half-width of the neutral class around a diverging midpoint, in the field's units (`DivergingNeutral = 0.1`), or `DivergingNeutral.Break` (`false`), which makes the midpoint a break.
- The Info code `negative_diverging_neutral` for an annotation's `divergingNeutral` below 0, which `flint-chart` reads as a break, as `false` ([docs/validation-codes.md](docs/validation-codes.md)). `flint-cs to-csharp` and `Graspea.Flint.Generators` report it as `FLINT116`.
- The Error code `invalid_annotation_option` for the throws of the Vega-Lite assembler of `flint-chart` 1.1.x on the annotation options a chart is drawn with from the start, `notes`, `regions` and `enclosures` of `options`, or of `theme_spec.compileDefaults` where `options` leaves the member out: a `null` entry; a note without a `key`, or with a key field and no `text`; a region captioned at the top whose `x` is not an array but has a length (a string); an enclosure whose `targets` is not an array, a target that is a non-empty string, a non-zero number or `true`, and a malformed `select` or `where` condition. The rule reads the option values by upstream's declared type, not the chart or the rows, so it can report a chart whose compiled spec never reads the entry (a Pie Chart, a chart without rows). It is Info on ECharts, Chart.js, Plotly, Excel and Image-Charts, which do not read these options. Such a document was valid for Vega-Lite, and for every backend, before ([docs/validation-codes.md](docs/validation-codes.md)). `flint-cs to-csharp` and `Graspea.Flint.Generators` report it as `FLINT115`.
- The Warning code `map_width_without_routes`: `strokeWidth` on a Map of `flint-chart` 1.1.x widens the legs of the routes that `order` joins the points into, and without `order`, `longitude` or `latitude` bound the map has none, so the Vega-Lite Map drops the encoding (`map-width-without-routes`) and the Plotly Map ignores it. A map whose rows leave every route empty is not reported, and `flint-cs to-csharp` and `Graspea.Flint.Generators` do not report it ([docs/validation-codes.md](docs/validation-codes.md)).

### Changed

- `updates`, `percentScale` and `divergingNeutral` no longer land in `Extensions` (`ChartAssemblyInput.Extensions`, `SemanticAnnotation.Extensions`): `FlintJson` reads them into the typed members. A value of another type, which was kept as given, now throws `JsonException` on read: an `updates` that is not an array, an update that is neither `null` nor an object, an op that is neither `null` nor an object with a string `op`, a `percentScale` that is not a non-empty string, and a `divergingNeutral` that is not a number, `false` or `null`. A `divergingNeutral` of `null` reads as `DivergingNeutral.Break` and is written as `false`, which `flint-chart` reads the same way. A value set in `Extensions` is still written as before, and read back into the typed member. A JSON `null` in `updates` or `percentScale` reads as unset and is not written back, where `Extensions` kept it.
- `invalid_literal` (Info, `FLINT116`) now also reports an annotation's `polarity` or `percentScale` outside its literals (`semantic_types.<field>.polarity`, `….percentScale`): `flint-chart` compares both with their literals, so another string makes neither choice.
- `flint-cs to-csharp` and `Graspea.Flint.Generators` write `updates`, `percentScale` and `divergingNeutral` through the typed members, where they wrote them into `Extensions`: `Updates = [new ChartUpdate { … }]` in the model style and `.Configure(d => d.Updates = [ … ])` in the fluent style and the generator, each op as the class its `op` names (`new SetStyleOp { … }`; an unknown `op` as `new UnknownChartUpdateOp("…") { Extensions = … }`), and `PercentScale = PercentScale.Fraction`, `DivergingNeutral = 0.1` or `DivergingNeutral.Break`. An op that lacks the `value` its class always writes stays in its update's `Extensions`. `updates` is no longer reported as `FLINT140`, and `FLINT103` reports the shapes of these members that `FlintJson.Deserialize` refuses.
- Excel validation reads the rows the Excel templates read as the temporal conversion of `flint-chart` 1.1.0 writes them (`readIsoTimestamp`): an ISO timestamp at midnight in a key whose semantic type is a calendar type (`Year`, `Decade`, `YearMonth`, `Month`, `YearQuarter`, `Quarter`, `Date` or `Day`; `Month`, `Quarter` and `Day` only when the values read as dates) is its date whatever its zone, and any other zoneless ISO timestamp is written with seconds and `T` (`2025-01-01 10:00` is `2025-01-01T10:00:00`). So a Radar Chart whose metrics are one `Date` as midnights in two zones and as a date, or one untyped time in two spellings, now reports fewer than three metrics; a Pyramid Chart whose `color` is one `Date` as a midnight timestamp and as a date now reports one group; and a Candlestick Chart orders `Date` midnights as those dates at midnight UTC, so `2025-01-01T00:00:00+05:00` before `2024-12-31T20:00:00Z` is out of order. Each is the `excel_unsupported` Error that `flint-chart` 1.1.1 throws. A key typed `DateTime`, `Hour` or `Timestamp` keeps the time of every timestamp.
- Excel validation of a Boxplot, and every rule that reads the type of a date `x` or `y` on a banded chart type, follows the snapshot rule of `flint-chart` 1.1.0 (`dateCadence`): nine to fifty dates are snapshots, read as categories, when they fill under half the periods between the first and the last at their cadence, which is now whole months whatever the day or the time, else the least gap when it divides every gap, else about one usual step. So a Boxplot over more than eight dates that fill most of their months, quarters or half-months (ten quarter ends, the 15th of ten consecutive months, the 1st and the 15th, gaps of 13 or 14 days) now reports the `excel_unsupported` Error "requires a categorical x field" that `flint-chart` 1.1.1 throws, where 1.0.1 read them as snapshots.
- `unspecified_datetime` (Info) is no longer reported for a zoneless value at midnight in a temporal key of the first row whose semantic type is a calendar type: `flint-chart` 1.1.0 reads it as its date. A value of such a field with a time of day is still reported, and the message now says that the field's midnights are read as dates.
- Validation keeps a chart property value that a template's `accepts` predicate of `flint-chart` 1.1.x takes beside its options, as upstream does (`normalizeChartProperties`): on Vega-Lite a boundary file in `boundaries` (`{ url | values, feature?, ids?, key?, disputed?, attribution? }`) and a map style of the chart's own in `mapStyle` (`{ base?, sea?, land?, coast?, border?, noData?, graticule?, disputed? }`) of a Map or Choropleth are no longer reported as `invalid_option_value`, nor without a backend or as `FLINT112` of `flint-cs to-csharp` and `Graspea.Flint.Generators`. An object the predicate rejects (a blank `url`, both `url` and `values`, `ids` outside the five id kinds, an empty map style, a member that is neither `base` nor one of the style's colours) is still reported, and the message ends, as upstream's warning, with `, or <what the property accepts>`. The Plotly Map and Choropleth declare neither property ([docs/validation-codes.md](docs/validation-codes.md)).
- With `flint-chart` 1.1.1 (since 1.1.0), Excel and Image-Charts combine several rows on one category and series of a category chart (such as a Bar, Line, Area, Pie or Donut Chart; not a Scatter Plot) by the measure encoding's `aggregate` (`sum`, `count`, `average` or `mean`); without one, by the semantic type's default (a sum for an additive type such as `Amount`, `Count`, `Quantity` or `Profit`, the mean for an intensive one such as `Price` or `Percentage`), else by the mean. `flint-chart` 1.0.1 ignored the `aggregate` there and summed every measure without a mean default. So an untyped numeric field and a `SemanticType.Number` measure, which is no longer additive since 1.1.0, are now averaged where 1.0.1 summed them (use `Amount`, `Count`, `Quantity` or `Profit` for totals); a declared `count`, `average` or `mean` now applies, and a declared `sum` on an intensive type sums. An `aggregate` outside those four falls back to the default without a warning. `count` counts the rows with a numeric measure (on Excel a null counts too). This changes the values of the Excel chart and of the Image-Charts URL for the same document, not whether it assembles: no validation outcome changes. Rows aggregated in C# first, one per category and series, give the same output on both versions.
- `SetAnnotationOp` (`set-annotation`) is deprecated upstream: `flint-chart` 1.1.0 still reads it as `annotate-text`, reports it as a `deprecated_op` warning, and 2.0 removes it. The class says so in its remarks but carries no `[Obsolete]`, so it compiles without a warning. Write `AnnotateTextOp`.
- `FlintUpstream.Version` is `1.1.1`.

### Fixed

- A Boxplot over dates with a time of day that keep a step but fill few of its periods (nine hours and a far date, days at 10:00 UTC and a far date, months at 10:00 UTC with gaps between them) is no longer an `excel_unsupported` Error: `flint-chart` 1.1.0 reads them as snapshots, where 1.0.1 read any date off midnight as a run of time.
- Excel validation no longer reports three groups for a Pyramid Chart whose `color` holds one untyped zoneless time in two spellings beside another time (`2024-01-01T10:00`, `2024-01-01 10:00`, `2025-01-01T10:00`), or one `Date` at midnight in two zones beside another date, nor an out-of-order Candlestick Chart whose `Date` midnight 12 hours behind UTC comes before a time of that day: `flint-chart` 1.1.0 reads two groups, and that date followed by the time.
- Excel validation no longer reports an order Error for a Candlestick Chart whose `x` mixes date-times without an offset with dates or zoned times (`2025-01-01T13:00:00Z` before `2025-01-01T12:00:00`): `new Date` reads the zoneless ones in the time zone of the process that runs `flint-chart`, so their order, and whether Excel throws, depends on it. A column of zoneless times alone is still checked.

## [1.0.1.1-preview.2] - 2026-11-09

Tracks `flint-chart` 1.0.1 (npm), as 1.0.1.1-preview.1 does; no upstream sync, so no IR diff. The hand-written surface only grows (no `PublicAPI` removal); the validation outcome changes are listed under Changed and Fixed.

### Added

- `ChartTemplate<TRow>.ToJson()`, the template's stored document (no bound rows) as compact JSON text.
- The `Graspea.Flint.Delivery` namespace for sending fixed charts to a browser: `ChartHandle`, `ChartPart` (materialised and streamed parts), `ChartGroup`, `ChartManifest`, `DataPage`, `DeliveryError`, `ChartRowLimitException` and `DeliveryContract`.
- Five `fixed_*` Info codes that flag what a fixed definition leaves to the rows present, reported by `ChartGroup.Validate` only.
- The README section "Charts in the browser" and [docs/delivery.md](docs/delivery.md); the SDK ships no npm package.
- Delivery contract v1 ([docs/versioning.md](docs/versioning.md#the-delivery-contract)) is stable from this release: additive changes only.
- `ChartEncoding.ColorScheme`, a `ColorScheme`: a scheme name or a list of colour stops, low end first (`ColorScheme = "viridis"` or `ColorScheme = new[] { "#c0392b", "#f2f2f2", "#2e75b6" }`). `FlintJson` now reads an array `scheme`, which threw `JsonException`; `flint-cs to-csharp` and `Graspea.Flint.Generators` write an array scheme typed, which was reported as `FLINT103`.
- `FlintBackend.ImageCharts` (`image-charts`), the Image-Charts backend of `flint-chart` (`assembleImageCharts`), which returns an `https://image-charts.com` image URL instead of a spec. It has ten chart types: Bar, Grouped Bar, Stacked Bar, Line, Area, Pie, Donut and Radar Chart, Sparkline and Scatter Plot. Each declares the channels the assembler reads that the other backends of the template declare, so no builder gains a member. Validation does not report the channels the assembler reads that its template leaves out (`group`, and `x` and `y` on Pie and Donut Chart) as `unsupported_channel`. Loading the image sends the chart's values to that service; the browser delivery flow does not use it ([docs/delivery.md](docs/delivery.md#limits-and-exposure)).
- The Error code `image_charts_unsupported` for what makes the Image-Charts assembler of `flint-chart` 1.0.1 throw: a bound `column` or `row`; no field on `x` or `y` of a Bar, Grouped Bar, Stacked Bar, Line, Area or Radar Chart or a Sparkline; a Pie or Donut Chart without a slice field (`color`, else `x`) or a value field (`size`, else `theta`, else `y`); and a Scatter Plot whose `x` or `y` is missing or not quantitative ([docs/validation-codes.md](docs/validation-codes.md)).

### Changed

- Validation without a backend (`ChartValidator.Validate(input)`, `Validate()` on a builder or a template, and `ChartGroup.Validate()`) now covers Image-Charts for its ten chart types, as it covers Excel: messages name `image-charts` among the backends, Infos such as `theme_ignored_by_backend`, `option_overridden_by_backend` and `data_empty` also report it, and an Image-Charts throw is an Error. A Sparkline, which has no Excel template, is now invalid without a backend when it binds `column` or `row`, or has no field on `x` or `y`: Image-Charts throws there, while Vega-Lite and Plotly assemble it. No other document of the `flint-chart` 1.0.1 fixtures changes its `IsValid`. Pass the backend you render with to check only that one.
- The catalog lists `image-charts`: `catalog/catalog.json` in the package, the README chart catalog and the packed `AGENTS.md`; the generated builder docs say where a channel or property is not declared for it, and name `excel_unsupported` or `image_charts_unsupported` for a `column` or `row` that those backends throw on. The `flint-chart@1.0.1` fixtures record the Image-Charts outcomes and 35 new crafted cases.
- Excel validation now reports every Excel throw that the spec decides on its own also on a template (`ChartTemplate.Validate`, `ChartGroup.Validate`), on streamed rows and without rows. Released versions skipped a rule that reads a field's type until rows were present, and with an empty `data.values` reported it as a `data_empty` Error that blamed the missing rows. The spec decides a channel's type when the channel has an explicit `type` other than `quantitative`, an `aggregate` (quantitative) or no field; for a rule that rejects a continuous `color`, `group` or radar `x`, an explicit `quantitative` `type` decides too; and a Waterfall Chart's final total is decided by an explicit `chartProperties.totals`. So a Line Chart template with a `nominal` `y` or a `temporal` `color`, or a Funnel Chart template without `size`, is now invalid for Excel, as it is once rows are bound. This changes the validation outcome of released versions: a template or a streamed document that passed for Excel, or for every backend, can now fail. Rules that read row values are still skipped without rows. With rows, a Scatter Plot or Connected Scatter Plot now reports one `excel_unsupported` per axis that is not quantitative, on `chart_spec.encodings.x` or `chart_spec.encodings.y`, instead of one on `chart_spec`. Without rows, the `data_empty` Info of Excel and Image-Charts now says that the backend throws whatever the rows when a spec rule fails, where it said that the chart assembles empty.
- The `unsupported_channel` Warning no longer says that a layout backend (Vega-Lite, ECharts, Chart.js, Plotly) "ignores" an undeclared channel: its shared layout can still react to it (legend space, a palette, a legend title naming the field, the category budget). It says the backend does not draw it, though it may still affect the output; without a backend, that no backend draws it. On ECharts, a `column` or `row` with a field and no `count` aggregate on a Funnel Chart, Network Graph or Sankey Diagram is named as faceted with every panel's chart drawn in the same place, and on a Calendar Heatmap as faceted without its calendar and color scale, so that it does not render. Excel and Image-Charts keep "ignores it". Code, severity and path are unchanged.

### Deprecated

- `ChartEncoding.Scheme` (`FLINT0002`, [docs/deprecations.md](docs/deprecations.md#FLINT0002)): use `ChartEncoding.ColorScheme`. It reads the scheme name and returns null when the scheme is a list of colour stops.

### Fixed

- `reserved_semantic_type` is no longer an Error on an Excel target for a field that only a static-series entry binds and that is not a key of the first row: Excel reads an array encoding as an unbound channel and never looks the annotation up. Image-Charts is validated the same way.
- Excel validation of a Candlestick Chart that binds a field to `color`, `group` or `detail` now reports one `excel_unsupported` Error per bound channel, on `chart_spec.encodings.<channel>`, instead of one on `chart_spec`, and on an Excel target no longer also an `unsupported_channel` Warning that said Excel ignores the channel: `flint-chart` throws on any of them.
- Excel validation of a Grouped Bar Chart now reads `color` as the group when no `group` is bound, as `flint-chart` does: a continuous `color` is an `excel_unsupported` Error (reported on `chart_spec.encodings.color`), and the `color` is no longer reported as `unsupported_channel` on an Excel target. With a `group` bound, Excel still ignores `color` and it is still reported.
- Excel validation of a Histogram whose `x` has an empty field (`""`) beside a `y` field now reports the throw of `flint-chart` ("Excel histogram requires finite numeric values.") as an `excel_unsupported` Error on `chart_spec.encodings.x`. `flint-chart` skips an empty `x` field when it picks the channel to check, and checks `y`, but it then bins the empty `x` field, which reads the rows' `""` key, so it finds no finite value. On a template or streamed rows the rule reads row values and is skipped, as before.
- Excel validation now reads row values as `flint-chart` passes them to its Excel templates, after its temporal conversion (`convertTemporalData`). Every value of a temporal key of the first row is a string there: a key with a semantic type such as `Date`, `DateTime`, `YearMonth`, `Year`, `Timestamp` or `Decade`, a key named for a year that holds whole years, or a key whose values read as dates; `202501` of a `YearMonth` is `"2025-01"`, a timestamp an ISO date-time, a `Year` or `Decade` number its whole year (`"2020"`; a two-digit string `"98"` is `"1998"`), any other number `String(n)`, `null` the string `"null"` and a missing value `"undefined"`. So a Histogram over such a key with a `quantitative` `type`, or over an annotated `""` key behind an empty `x` field, now reports "Excel histogram requires finite numeric values." when none of its converted values reads as a number (a date spelling, an ISO date-time, `"null"` and `"undefined"` do not): a `YearMonth`, `Date` or `DateTime` key of spellings, a `Timestamp` key of likely timestamps, or a key of only nulls. A `Year` or `Decade` key of whole years (`"2020"`), and any key with a converted value that still reads as a number (`"5"`, a number below the timestamp range), assembles as before; a Radar Chart whose metrics are spellings of one date reports fewer than three metrics; a Pyramid Chart counts a null or missing date `color` as a group, and two spellings of one date or year as one group; a Waterfall Chart no longer reports a final total that only the unconverted values reconcile; and a Candlestick Chart reports a null date as an invalid date, where it read it as 1 January 1970, and orders month-name dates. Where only V8's `Date.parse` could tell whether such a key is temporal and the conversion would change its values, these rules are skipped. The non-negative rules and the waterfall roles are unchanged, as the conversion never changes what they read. On a template or streamed rows these rules read row values and are skipped, as before.
- `group` is no longer reported as `unsupported_channel` on an Excel target on an Area, Bar, Stacked Bar or Line Chart or a Scatter or Connected Scatter Plot when it has a field, or when a `color` with a field that is not quantitative is bound too: Excel reads it as the series, ahead of `color`, as on a Grouped Bar Chart (a quantitative or field-less `color` is no series candidate, so the `group` is still reported). Without a backend, and as `FLINT111` of `flint-cs to-csharp` and `Graspea.Flint.Generators`, a `group` on a Connected Scatter Plot, and a `group` without a field beside a `color` with a field, are no longer reported either. A Pie or Donut Chart still ignores `group`.
- `strokeDash` with a field is no longer reported as `unsupported_channel` on an Excel target, nor without a backend or as `FLINT111`, on an Area, Bar, Grouped Bar, Stacked Bar, Pie or Donut Chart, where Excel splits the series by it, and on a Scatter or Connected Scatter Plot without a series field (`group`, else `color`), where it shows the legend.
- `size` with a field on a Connected Scatter Plot and `order` with a field on a Scatter Plot are no longer reported as `unsupported_channel` on an Excel target, nor without a backend or as `FLINT111`: Excel reads `size` as the bubble size and sorts each series by `order`. On a Line Chart it reads both when `x` and `y` are quantitative, so they are reported only when the spec or the rows make `x` or `y` another type; on a template or streamed rows an `x` or `y` whose type the rows decide counts as quantitative.
- On an Excel target, `x` and `y` of a Pie or Donut Chart are no longer reported as `unsupported_channel` while Excel reads them as the slice (`x`, with no `color` bound) and the value (`y`, with neither `size` nor `theta` bound). `y` of a Histogram without a field on `x` is no longer reported on an Excel target, without a backend or as `FLINT111`: Excel reads it as the value.
- `column` and `row` with a field and no `count` aggregate are no longer reported as `unsupported_channel` where a layout backend facets the chart by them, one panel per value, though its template leaves them out: on ECharts on a Pyramid Chart and a Ranged Dot Plot, on Plotly on a Funnel Chart, Pyramid Chart, Ranged Dot Plot and Rose Chart, and on Vega-Lite on a Ranged Dot Plot. Without a backend, and as `FLINT111` of `flint-cs to-csharp` and `Graspea.Flint.Generators`, they are no longer reported on a Funnel Chart, Pyramid Chart or Ranged Dot Plot (where Excel has the template, a bound facet is still an `excel_unsupported` Error). On an ECharts Calendar Heatmap, Funnel Chart, Network Graph and Sankey Diagram they are still reported: `flint-chart` facets them, but its faceted option drops the calendar and its color scale, so ECharts does not draw the Calendar Heatmap, and keeps each funnel, graph and sankey where its template placed it on the canvas, so every panel's chart is drawn in the same place. `group` with a field and no `count` aggregate on a Pyramid Chart is no longer reported on an ECharts or Plotly target, without a backend or as `FLINT111`, when `x` and `y` have a field or a `count` aggregate and `color` has neither: those backends split the two sides by it. A `count` aggregate on `column`, `row` or `group` itself, with a field or without, is still reported: `flint-chart` renames the field to `_count`, so the facet is one panel headed by the count and the split is a constant. Every other channel a layout template leaves out is still reported, also where the shared layout reacts to it without drawing its values (a legend title naming the field, legend space, a palette, the category budget).

## [1.0.1.1-preview.1] - 2026-11-08

Tracks `flint-chart` 1.0.1 (npm). `flint-chart` 1.0.0 is an upstream major and so a breaking window ([docs/versioning.md](docs/versioning.md)); this preview covers 1.0.0 and 1.0.1, and no release tracks 1.0.0 alone. 1.0.1 changes no catalog, option or theme member (no IR changes besides the version); its fixes (the Plotly line curve, the MCP server) are in the upstream renderers, not in the document the SDK writes.

<details>
<summary>IR diff, flint-chart 0.5.1 → 1.0.0 (from the sync pull request; BREAKING 28 · behavioural 2 · additive 155 · cosmetic 31)</summary>

**Chart types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.chartTypes[Marginal Plot]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Ridgeline Plot]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Table]` |  | `{…}` | additive |

**Channels**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.chartTypes[Grouped Bar Chart].backends.vegalite.channels[color]` |  | `"color"` | additive |
| added | `catalog.chartTypes[Line Chart].backends.echarts.channels[strokeDash]` |  | `"strokeDash"` | additive |
| added | `catalog.chartTypes[Scatter Plot].backends.vegalite.channels[detail]` |  | `"detail"` | additive |

**Properties**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[level]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[projectionCenter]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Choropleth].backends.vegalite.properties[projection]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Density Plot].backends.vegalite.properties[opacity]` |  | `{…}` | additive |
| added | `catalog.chartTypes[Density Plot].backends.vegalite.properties[stackMode]` |  | `{…}` | additive |
| removed | `catalog.chartTypes[KPI Card].backends.vegalite.properties[includeZero_x]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[KPI Card].backends.vegalite.properties[includeZero_y]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[KPI Card].backends.vegalite.properties[logScale_x]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[KPI Card].backends.vegalite.properties[logScale_y]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[Map].backends.vegalite.properties[includeZero_x]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[Map].backends.vegalite.properties[includeZero_y]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[Map].backends.vegalite.properties[logScale_x]` | `{…}` |  | BREAKING |
| removed | `catalog.chartTypes[Map].backends.vegalite.properties[logScale_y]` | `{…}` |  | BREAKING |
| added | `catalog.chartTypes[Violin Plot].backends.vegalite.properties[widths]` |  | `{…}` | additive |

**Theme presets**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `catalog.themePresets[apple]` |  | `{…}` | additive |
| added | `catalog.themePresets[bbc]` |  | `{…}` | additive |
| changed | `catalog.themePresets[datawrapper].description` | `"Embedded web chart: narrow column, plain headline and deck, a rule under the footer."` | `"Embedded web chart: Roboto, a plain headline and description, values on bars and no value axis."` | cosmetic |
| added | `catalog.themePresets[de-stijl]` |  | `{…}` | additive |
| added | `catalog.themePresets[material]` |  | `{…}` | additive |

**Input types**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| added | `types.ArcGeometry.props[hole]` |  | `{…}` | additive |
| added | `types.ArcGeometry.props[order]` |  | `{…}` | additive |
| added | `types.ArcGeometry.props[startAngle]` |  | `{…}` | additive |
| added | `types.AreaGeometry.props[fill]` |  | `{…}` | additive |
| removed | `types.AssembleOptions.doc` | `"Options for the chart assembly function.\nIncludes layout tuning parameters — all have sensible def…` |  | cosmetic |
| added | `types.AssembleOptions.props[aspectTolerance]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[bandBalance]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[canvasFit]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[canvasRefit]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[canvasTreatment]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[cellGrowth]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[facetGapColumn]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[facetGapRow]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[labelStep]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[liveLayoutSignal]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[minLabelFontSize]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[rowNamesAbove]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[targetAspect]` |  | `{…}` | additive |
| added | `types.AssembleOptions.props[themeDecisions]` |  | `{…}` | additive |
| added | `types.AssistedTargetingOptions` |  | `{…}` | additive |
| added | `types.AxisRole.props[color]` |  | `{…}` | additive |
| changed | `types.AxisRole.props[placement].doc` | `` "`opposite` = the far side of the plot (top for x, right for y)." `` | `` "Which side of the plot the axis sits on (AX1):\n- `opposite` — the far side, whichever way the axis… `` | cosmetic |
| added | `types.AxisRole.props[placement].type.values[bottom]` |  | `"bottom"` | additive |
| added | `types.AxisRole.props[placement].type.values[leading]` |  | `"leading"` | additive |
| added | `types.AxisRole.props[placement].type.values[left]` |  | `"left"` | additive |
| added | `types.AxisRole.props[placement].type.values[right]` |  | `"right"` | additive |
| added | `types.AxisRole.props[placement].type.values[top]` |  | `"top"` | additive |
| added | `types.AxisRole.props[placement].type.values[trailing]` |  | `"trailing"` | additive |
| added | `types.BandGeometry.props[group]` |  | `{…}` | additive |
| added | `types.BandGeometry.props[minLength]` |  | `{…}` | additive |
| added | `types.BandGeometry.props[outlineInk]` |  | `{…}` | additive |
| added | `types.CanvasTreatment` |  | `{…}` | additive |
| added | `types.ChartAssemblyInput.props[chart_spec].type.props[chrome]` |  | `{…}` | additive |
| added | `types.ChartAssemblyInput.props[chart_spec].type.props[label]` |  | `{…}` | additive |
| added | `types.ChartAssemblyInput.props[chart_spec].type.props[source]` |  | `{…}` | additive |
| changed | `types.ChartAssemblyInput.props[chart_spec].type.props[title].doc` | `"The headline — what this chart says, in words.\n\nNot decoration. A chart of bare numbers names not…` | `"The headline — what this chart says, in words.\n\nThemes that omit required axis titles append thei…` | cosmetic |
| added | `types.ChartAssemblyInput.props[interaction_spec]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[bins]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[colors]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[domain]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[mid]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[reverse]` |  | `{…}` | additive |
| added | `types.ChartEncoding.props[scheme].doc` |  | `` "Colour channel: a Vega scheme name (`viridis`, `redblue`), or the stops a ramp or palette runs\nthr… `` | cosmetic |
| changed | `types.ChartEncoding.props[scheme].type.kind` | `"string"` | `"union"` | BREAKING |
| added | `types.ChartEncoding.props[scheme].type.members` |  | `[…]` | additive |
| added | `types.ChartEncoding.props[title]` |  | `{…}` | additive |
| added | `types.ChartSpec.props[chrome]` |  | `{…}` | additive |
| added | `types.ChartSpec.props[label]` |  | `{…}` | additive |
| added | `types.ChartSpec.props[source]` |  | `{…}` | additive |
| changed | `types.ChartSpec.props[title].doc` | `"The headline — what this chart says, in words.\n\nNot decoration. A chart of bare numbers names not…` | `"The headline — what this chart says, in words.\n\nThemes that omit required axis titles append thei…` | cosmetic |
| added | `types.InteractionEntry` |  | `{…}` | additive |
| added | `types.InteractionSpec` |  | `{…}` | additive |
| added | `types.LineGeometry.props[washOpacity]` |  | `{…}` | additive |
| added | `types.LineGeometry.props[wash]` |  | `{…}` | additive |
| added | `types.PointGeometry.props[density]` |  | `{…}` | additive |
| added | `types.PointGeometry.props[halo]` |  | `{…}` | additive |
| added | `types.PointGeometry.props[ink]` |  | `{…}` | additive |
| added | `types.PointGeometry.props[opacity]` |  | `{…}` | additive |
| added | `types.PointGeometry.props[shape]` |  | `{…}` | additive |
| added | `types.SemanticAnnotation.props[colors]` |  | `{…}` | additive |
| added | `types.SemanticAnnotation.props[polarity]` |  | `{…}` | additive |
| added | `types.TargetDetailsOptions` |  | `{…}` | additive |
| changed | `types.ThemeAnnotation.props[axisTitles].doc` | `` "`whenAmbiguous` asks the same question of each axis: `Jan Feb Mar` names\nits own kind and needs no… `` | `` "`whenAmbiguous` asks the same question of each axis: `Jan Feb Mar` names\nits own kind and needs no… `` | cosmetic |
| added | `types.ThemeAnnotation.props[numberFormat].type.props[compact]` |  | `{…}` | additive |
| changed | `types.ThemeChartDefaults.doc` | `"The one block that is allowed to name a chart type.\n\nEverything else at level 1 is a policy the c…` | `"The one block that is allowed to name a chart type.\n\nEverything else at level 1 is a policy the c…` | cosmetic |
| added | `types.ThemeCompileDefaults.props[aspectTolerance]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[bandBalance]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[canvasFit]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[canvasRefit]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[canvasTreatment]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[cellGrowth]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[facetGapColumn]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[facetGapRow]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[labelStep]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[liveLayoutSignal]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[minLabelFontSize]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[rowNamesAbove]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[targetAspect]` |  | `{…}` | additive |
| added | `types.ThemeCompileDefaults.props[themeDecisions]` |  | `{…}` | additive |
| added | `types.ThemeDataLabels.props[anchor]` |  | `{…}` | additive |
| added | `types.ThemeDataLabels.props[fallback]` |  | `{…}` | additive |
| added | `types.ThemeDataLabels.props[minContrast]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[align]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[alt]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[anchor].doc` |  | `` "The earlier corner placement, read by `mastheadTab`, `headerRule` and `footerRule`." `` | cosmetic |
| added | `types.ThemeFurniture.props[at]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[frame]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[height].doc` |  | `"px. A rule's weight, a band's or tab's or image's height."` | cosmetic |
| added | `types.ThemeFurniture.props[href]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[kind].doc` |  | `` "`rule` — a line across its frame; `band` — a filled strip across its frame; `tab` — a short\nblock … `` | cosmetic |
| added | `types.ThemeFurniture.props[kind].type.values[band]` |  | `"band"` | additive |
| added | `types.ThemeFurniture.props[kind].type.values[image]` |  | `"image"` | additive |
| added | `types.ThemeFurniture.props[kind].type.values[rule]` |  | `"rule"` | additive |
| added | `types.ThemeFurniture.props[kind].type.values[tab]` |  | `"tab"` | additive |
| added | `types.ThemeFurniture.props[kind].type.values[text]` |  | `"text"` | additive |
| added | `types.ThemeFurniture.props[src]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[svg]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[text]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[type]` |  | `{…}` | additive |
| added | `types.ThemeFurniture.props[width].doc` |  | `"px. A tab's or image's width; a rule or band spans its frame unless given one."` | cosmetic |
| added | `types.ThemeInk.props[series].type.props[byMark]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[categoricalByCount]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[categoricalText]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[minContrast]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[ordinal]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[repeat]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[roles]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[selection].type.props[ordered]` |  | `{…}` | additive |
| added | `types.ThemeInk.props[series].type.props[selection].type.props[signed].doc` |  | `"How a signed series is coloured. Applies only when the coloured field itself carries\nthe sign: a c…` | cosmetic |
| added | `types.ThemeInteraction` |  | `{…}` | additive |
| added | `types.ThemeLabelFit` |  | `{…}` | additive |
| removed | `types.ThemeLabels.props[angle]` | `{…}` |  | BREAKING |
| added | `types.ThemeLabels.props[fit]` |  | `{…}` | additive |
| added | `types.ThemeLabels.props[overflow]` |  | `{…}` | additive |
| added | `types.ThemeLabels.props[rowNames]` |  | `{…}` | additive |
| changed | `types.ThemeLayout.props[bandStepFit].doc` | `"How strongly category pitch follows the available discrete-axis span.\n  On sparse one-banded axes,…` | `"How strongly category pitch follows the available discrete-axis span.\n  On sparse one-banded axes,…` | cosmetic |
| changed | `types.ThemeLayout.props[density].doc` | `` "Air around the plot. Not the ruler's gradations — those are `tickDensity`." `` | `"Air around the plot: the canvas padding, and a key's gap to the plot (0.8, 1 or 1.4 em of its\nlabe…` | cosmetic |
| added | `types.ThemeLayout.props[titleBlock].type.props[frame]` |  | `{…}` | additive |
| changed | `types.ThemeLayout.props[titleBlock].type.props[gap].doc` | `"The vertical gap between the title block and the chart below it — a\nhouse's whitespace personality…` | `"The vertical gap between the title block and the chart below it — a\nhouse's whitespace personality…` | cosmetic |
| added | `types.ThemeLegend.props[align]` |  | `{…}` | additive |
| added | `types.ThemeLegend.props[arrangement]` |  | `{…}` | additive |
| added | `types.ThemeLegend.props[endValue]` |  | `{…}` | additive |
| added | `types.ThemeLegend.props[gaps]` |  | `{…}` | additive |
| changed | `types.ThemeLegend.props[maxSwatches].doc` | `"The most entries a key to *values* may spend. A legend that names ten\nbubble sizes is a table, not…` | `"The most entries a key to *values* may spend. A legend that names ten\nbubble sizes is a table, not…` | cosmetic |
| added | `types.ThemeLegend.props[swatch].doc` |  | `` "The symbol beside each name in a key to categories: `auto` (default) takes it from the mark —\na sq… `` | cosmetic |
| changed | `types.ThemeLegend.props[swatch].type.kind` | `"literal"` | `"literalUnion"` | BREAKING |
| removed | `types.ThemeLegend.props[swatch].type.value` | `"auto"` |  | BREAKING |
| added | `types.ThemeLegend.props[swatch].type.values` |  | `[…]` | additive |
| added | `types.ThemeLegend.props[titlePosition]` |  | `{…}` | additive |
| changed | `types.ThemeLegend.props[title].doc` | `` "`whenAmbiguous` asks whether the key's labels say what they are: a list\nof names (`Chrome`, `Cairo… `` | `` "Whether a key carries its field's name. `always`; or `whenAmbiguous` (the default), which\nleaves i… `` | cosmetic |
| added | `types.ThemeMarks.props[arc]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[areaEdge]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[barMinLength]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[barOpacity]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[gradient]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[group]` |  | `{…}` | additive |
| changed | `types.ThemeMarks.props[outline].doc` | `"A stroke drawn around every filled mark — a bar, wedge, or point: the\n\"sticker\" / flat-illustrat…` | `` "`series` draws each mark's border in its own series ink, at full strength." `` | cosmetic |
| added | `types.ThemeMarks.props[outline].type.props[source].type.values[series]` |  | `"series"` | additive |
| added | `types.ThemeMarks.props[point].type.props[density]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[point].type.props[halo].doc` |  | `"A ring in the plot's surface colour around each dot, so dots that overlap, or sit on a line,\nstay …` | cosmetic |
| added | `types.ThemeMarks.props[point].type.props[ink]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[point].type.props[opacity]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[point].type.props[shape]` |  | `{…}` | additive |
| added | `types.ThemeMarks.props[texture]` |  | `{…}` | additive |
| added | `types.ThemeSource` |  | `{…}` | additive |
| changed | `types.ThemeSpec.props[interaction].type.kind` | `"object"` | `"ref"` | BREAKING |
| added | `types.ThemeSpec.props[interaction].type.name` |  | `"ThemeInteraction"` | additive |
| removed | `types.ThemeSpec.props[interaction].type.props` | `[…]` |  | BREAKING |
| added | `types.ThemeSpec.props[source]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[axis].type.props[categorical].doc` |  | `"The axis the chart is indexed by, wherever it is drawn."` | cosmetic |
| added | `types.ThemeStructure.props[axis].type.props[floating]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[axis].type.props[measure].doc` |  | `"The axis values are read off, wherever it is drawn."` | cosmetic |
| added | `types.ThemeStructure.props[axis].type.props[x]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[axis].type.props[y]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[baseline].doc` |  | `"The rule the marks stand on (A7): a presence, or one with its own weight, dash and ink."` | cosmetic |
| changed | `types.ThemeStructure.props[baseline].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.ThemeStructure.props[baseline].type.members` |  | `[…]` | additive |
| removed | `types.ThemeStructure.props[baseline].type.values` | `[…]` |  | BREAKING |
| added | `types.ThemeStructure.props[frame].doc` |  | `"The rule round the plot: a presence, or one with its own weight, dash and ink, so a house\nwhose fr…` | cosmetic |
| changed | `types.ThemeStructure.props[frame].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.ThemeStructure.props[frame].type.members` |  | `[…]` | additive |
| removed | `types.ThemeStructure.props[frame].type.values` | `[…]` |  | BREAKING |
| added | `types.ThemeStructure.props[grid].type.props[category].doc` |  | `` "The grid across the axis the chart is indexed by; styled on its own, as `measure`." `` | cosmetic |
| changed | `types.ThemeStructure.props[grid].type.props[category].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.ThemeStructure.props[grid].type.props[category].type.members` |  | `[…]` | additive |
| removed | `types.ThemeStructure.props[grid].type.props[category].type.values` | `[…]` |  | BREAKING |
| added | `types.ThemeStructure.props[grid].type.props[layer]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[grid].type.props[measure].doc` |  | `"The grid across the value axis: a presence, or the presence with its own style, dash, weight and in…` | cosmetic |
| changed | `types.ThemeStructure.props[grid].type.props[measure].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.ThemeStructure.props[grid].type.props[measure].type.members` |  | `[…]` | additive |
| removed | `types.ThemeStructure.props[grid].type.props[measure].type.values` | `[…]` |  | BREAKING |
| added | `types.ThemeStructure.props[grid].type.props[minor]` |  | `{…}` | additive |
| added | `types.ThemeStructure.props[grid].type.props[style].doc` |  | `"The style both grids take unless one states its own."` | cosmetic |
| changed | `types.ThemeStructure.props[grid].type.props[zero].doc` | `` "A separate rule where the value axis crosses zero. `omit` leaves\nzero as an ordinary gridline; any… `` | `` "A separate rule where the value axis crosses zero. `omit` leaves\nzero as an ordinary gridline; any… `` | cosmetic |
| changed | `types.ThemeStructure.props[grid].type.props[zero].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.ThemeStructure.props[grid].type.props[zero].type.members` |  | `[…]` | additive |
| removed | `types.ThemeStructure.props[grid].type.props[zero].type.values` | `[…]` |  | BREAKING |
| added | `types.ThemeType.props[keyTitle]` |  | `{…}` | additive |
| added | `types.ThemeType.props[kicker]` |  | `{…}` | additive |
| changed | `types.ThemeVariant.props[then].type.props[interaction].type.kind` | `"object"` | `"ref"` | BREAKING |
| added | `types.ThemeVariant.props[then].type.props[interaction].type.name` |  | `"ThemeInteraction"` | additive |
| removed | `types.ThemeVariant.props[then].type.props[interaction].type.props` | `[…]` |  | BREAKING |
| added | `types.ThemeVariant.props[then].type.props[source]` |  | `{…}` | additive |
| added | `types.TypeRole.props[case].doc` |  | `` "`upper`, `lower`, `title` (each word capitalised, short joining words kept lower-case) or\n`sentenc… `` | cosmetic |
| added | `types.TypeRole.props[case].type.values[sentence]` |  | `"sentence"` | additive |
| added | `types.TypeRole.props[weight].doc` |  | `` "The full CSS scale: `thin` (100) … `regular` (400) … `black` (900), or the number itself." `` | cosmetic |
| changed | `types.TypeRole.props[weight].type.kind` | `"literalUnion"` | `"union"` | BREAKING |
| added | `types.TypeRole.props[weight].type.members` |  | `[…]` | additive |
| removed | `types.TypeRole.props[weight].type.values` | `[…]` |  | BREAKING |

**Behaviour probes**
| Change | IR path | Before | After | Severity |
|---|---|---|---|---|
| changed | `probes.valueInference.TimeSpan "1.02:03:04"` | `"temporal"` | `"nominal"` | behavioural |
| changed | `probes.valueInference.TimeSpan "2.00:00:00"` | `"temporal"` | `"nominal"` | behavioural |

**Retired (retired.json additions)**
| Entry | Vanished in | Last seen in |
|---|---|---|
| `catalog.chartTypes[KPI Card].backends.vegalite.properties[includeZero_x]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[KPI Card].backends.vegalite.properties[includeZero_y]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[KPI Card].backends.vegalite.properties[logScale_x]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[KPI Card].backends.vegalite.properties[logScale_y]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[Map].backends.vegalite.properties[includeZero_x]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[Map].backends.vegalite.properties[includeZero_y]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[Map].backends.vegalite.properties[logScale_x]` | 1.0.0 | 0.5.1 |
| `catalog.chartTypes[Map].backends.vegalite.properties[logScale_y]` | 1.0.0 | 0.5.1 |

</details>

### Added

- The `flint-chart` 1.0.0 catalog: the chart types Marginal Plot, Ridgeline Plot and Table (`Chart.Marginal`, `Chart.Ridgeline`, `Chart.Table`), and the channels, chart properties, options and theme members the sync pull request lists.
- `ChartAssemblyInput.InteractionSpec` (`interaction_spec`), read by the Vega-Lite interactive surface: the generated `InteractionSpec` and `InteractionEntry`, the hand-written `AssistedTargeting` and `TargetDetails` (each `true`/`false` or an object), and `ChartBuilder.Interaction(...)`.
- Typed options for the 23 interaction presets of `flint-chart/interactive` (`SelectOptions`, `NavigateOptions`, `InspectOptions`, …) and one factory per preset, `InteractionEntry.Navigate(new NavigateOptions { Axes = "x", Pan = false })`; `InteractionEntry.Options` stays the generic map for anything else. `flint-cs to-csharp` and `Graspea.Flint.Generators` write a known preset through its factory.
- `ChartSpec.Label`, `ChartSpec.Source` (`ChartSource`: a string, or text with a link) and `ChartSpec.Chrome` (`ChartChrome`: `ChartChrome.None` or the parts to turn off), with `Label`, `Source` and `Chrome` on the builders.
- `ChartEncoding.Title` (`ChannelTitle`: a name, or `ChannelTitle.None`, written as `null`, for no title), `Reverse`, `Mid`, `Domain`, `Bins` and `Colors`.
- `SemanticAnnotation.Colors` and `SemanticAnnotation.Polarity` (`Polarity.HigherIsBetter`, `Polarity.LowerIsBetter`).
- The validator code `retired_member` (Warning; FLINT117 in the catalog checks of `flint-cs` and `Graspea.Flint.Generators`) for a channel, chart property, option value or semantic type that `flint-chart` removed, naming the version.
- From the next upstream retirement on, a member that `flint-chart` removes is kept under `[Obsolete]` with the diagnostic id FLINT0001 until the next breaking window ([docs/deprecations.md](docs/deprecations.md)).
- `flint-cs to-csharp` and `Graspea.Flint.Generators` write these members typed; `interaction_spec` and `chart_spec.label`, `source` and `chrome` are no longer reported as unknown keys (FLINT140).

### Changed

- Theme members that `flint-chart` 1.0.0 widens from a string to a union now have a typed union: `ThemeStructure.Frame`, `ThemeStructure.Baseline`, `ThemeStructureGrid.Category`, `Measure` and `Zero` are `RuleSpec`, and `TypeRole.Weight` is `TypeWeight`. Both convert implicitly from a string, so `Frame = "quiet"` and `Weight = "bold"` still compile; code that reads the member as a `string` uses `RuleSpec.Presence` or `TypeWeight.Keyword` instead.
- `ThemeSpec.Interaction` and `ThemeVariantThen.Interaction` are `ThemeInteraction` (`TooltipFormat`, and the new `SelectionBoundary`); it replaces `ThemeSpecInteraction` and `ThemeVariantThenInteraction`.
- The validator follows `flint-chart` 1.0.0 ([docs/validation-codes.md](docs/validation-codes.md)): an array value equal entry by entry to an array option is no longer `invalid_option_value`; on Excel, a temporal `group` with at most 12 distinct values is ordinal, so a Grouped Bar Chart grouped by a few dates is no longer `excel_unsupported`; a temporal `x` or `y` on a banded chart type that reads as a few snapshots is ordinal, so Excel's Boxplot rule no longer reports such a date `x`; `timespan_as_string` now says that upstream reads a duration string as a nominal category.
- The validator ports more of `flint-chart` 1.0.0 ([docs/validation-codes.md](docs/validation-codes.md)): `sort_by_invalid` follows the sort repair of the layout backends (`invalid_sort`): an unbound `x`, `y` or `color`, a data field outside Vega-Lite, an invalid JSON array entry and an invalid `sortOrder` are reported, `size` and `group` are Warnings on ECharts too, and Excel is never reported; `YearMonth`, `Date` and `DateTime` values are read in the spellings upstream rewrites (`202501`, `Jan 2025`, `2025/01/15`); dates on a banded `x` or `y` are decided as snapshots or a time scale where their times are known; and a date string is inferred as upstream 1.0.0 infers it (`Jan 2025` and `Stage 1` are nominal).
- `FlintUpstream.Version` is `1.0.1`.

### Removed

- `KpiCardBuilder<TRow>` and `MapBuilder<TRow>`: `IncludeZeroX`, `IncludeZeroY`, `LogScaleX` and `LogScaleY`. `flint-chart` 1.0.0 dropped `includeZero_x/y` and `logScale_x/y` from both templates and ignores the keys; the methods are deleted in this breaking window rather than kept as FLINT0001 ([docs/deprecations.md](docs/deprecations.md)). `Property("includeZero_x", true)` still writes the key, which the validator reports as `retired_member`.
- `ThemeLabels.Angle`, which `flint-chart` 1.0.0 removed.
- `ThemeSpecInteraction` and `ThemeVariantThenInteraction`; see `ThemeInteraction` above.

## [0.5.1.1-preview.1] - 2026-10-18

The first preview, `0.5.1.1-preview.1`, tracking `flint-chart` 0.5.1 (npm).

### Added

- Typed model of the Flint `ChartAssemblyInput` document: `ChartAssemblyInput`, `ChartData`, `ChartSpec`, `ChartEncoding`, `EncodingValue`, `SemanticAnnotation`, `ChartTheme`, `ContinuousMarkCrossSection`, `ChartSize`, and the string-backed constants `ChartType`, `Channel`, `SemanticType`, `ThemePreset`, `EncodingType`, `Aggregate`, `SortOrder` and `SeriesCountAxis`.
- `FlintJson` to write and read documents with System.Text.Json; unknown keys round-trip through `Extensions`, and the output does not depend on the caller's serializer options.
- `ChartData.FromRows` with camelCase keys by default, `RowOptions` and source-generated `JsonTypeInfo` overloads for trimming and Native AOT.
- Generated `AssembleOptions`, the theme classes under `Graspea.Flint.Theming`, and `FlintUpstream.Version`.
- Fluent builders for the 48 chart types of `flint-chart` 0.5.1 (`Chart.Line(rows).X(...).Y(...)`), with per-template enums for discrete chart properties, and `Chart.Of` for any template.
- `ChartValidator` and `Validate(backend)`: Errors where the pinned assemblers throw, Warnings where they silently drop input, Infos otherwise ([docs/validation-codes.md](docs/validation-codes.md)).
- `AGENTS.md` and `catalog/catalog.json` in the package, for AI coding agents.
- Late-bound rows: `ChartAssemblyInput.Data` is optional, so a spec without rows can be built, written and read (`FlintJson.Deserialize` accepts a document without `data`); deferred entries without rows (`Chart.Line<Sale>()`, `Chart.Line(typeInfo)`, `Chart.Of<TRow>(chartType)`); and `ChartTemplate<TRow>` from `ToTemplate()` or `ChartTemplate.Create`, an immutable, thread-safe spec that binds rows per call with `Bind`, `BindAsync` and `BindStream`, and validates without rows.
- Asynchronous and batched rows: `ChartData.FromRowsAsync` and `RowSource.FromBatches`, with cancellation.
- Streamed rows: `ChartData.Stream` and `FlintJson.SerializeAsync`/`FlintJson.Serialize(Stream, …)` write rows from their source to the output through a pooled buffer, with memory that does not grow with the row count and the bytes of the materialised document; `SerializeAsync` never writes synchronously, and it reads a source passed as `IEnumerable<T>` asynchronously when the object also implements `IAsyncEnumerable<T>`, as an Entity Framework Core query does.
- `rows_not_inspected` (Info) on streamed data and templates, where `series_field_missing` is a Warning ([docs/validation-codes.md](docs/validation-codes.md)).
- `Graspea.Flint.Tool`, a .NET tool (`flint-cs to-csharp <file.json | ->`) that converts a `ChartAssemblyInput` JSON document into C# building the same document: the fluent or the model style, with the rows inline, in a sidecar file read by the caller, or supplied later through a template with `Build`, `BuildAsync`, `WriteAsync` and `Validate`. It ships at the library's version and is in preview: its options and output may change in any release until a release declares its contract stable here ([src/Graspea.Flint.Tool/README.md](src/Graspea.Flint.Tool/README.md)).
- `Graspea.Flint.Generators`, a C# source generator: `[FlintChart("spec.flint.json")]` on a `static partial class` generates a `Row` record inferred from a `ChartAssemblyInput` JSON file of the project, `Template`, `Build`, `BuildAsync`, `WriteAsync` and `Validate`; `[FlintChart<TRow>(…)]` binds the spec's fields to an existing row type, by reflection or through a `JsonSerializerContext`. The build reports a spec that does not match the catalog or the row type as FLINT1xx diagnostics at their position in the JSON file. It needs Roslyn 4.14 (.NET SDK 9.0.300, Visual Studio 17.14) and C# 12, ships at the library's version and depends on exactly that `Graspea.Flint`, and is in preview: its attributes and generated members carry `[Experimental("FLINTEXP001")]` until a release declares its contract stable here ([src/Graspea.Flint.Generators/README.md](src/Graspea.Flint.Generators/README.md)).
- Each release publishes `Graspea.Flint`, `Graspea.Flint.Tool` and `Graspea.Flint.Generators` at one version from the same approved release job, with Sigstore build provenance for every package file attached to the GitHub release ([SECURITY.md](SECURITY.md#verifying-a-release)).

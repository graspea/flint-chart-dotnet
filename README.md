# Flint.NET: unofficial .NET SDK for Flint (flint-chart)

[![NuGet](https://img.shields.io/nuget/vpre/Graspea.Flint)](https://www.nuget.org/packages/Graspea.Flint)
<!-- flint:generated:upstream-badge start -->
[![flint-chart](https://img.shields.io/badge/flint--chart-1.2.2-blue)](https://github.com/microsoft/flint-chart/tree/9d795c4aa9eb05796b392ae4af8fbdc12b072788)
[![CI](https://github.com/graspea/flint-chart-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/graspea/flint-chart-dotnet/actions/workflows/ci.yml)
<!-- flint:generated:upstream-badge end -->

Type-safe C# model and fluent builder for [Flint](https://github.com/microsoft/flint-chart) (`flint-chart`),
Microsoft's visualization language for AI agents. Flint.NET builds semantic chart specs in .NET and
emits Flint `ChartAssemblyInput` JSON; `flint-chart` then compiles that JSON to Vega-Lite, ECharts,
Chart.js, Plotly or Excel charts, or to an Image-Charts image URL. This package emits JSON only and does not render charts. It is an
independent project, not affiliated with or endorsed by Microsoft.

    dotnet add package Graspea.Flint --prerelease

<!-- flint:generated:upstream-version start -->
Flint.NET 1.2.2.x tracks flint-chart 1.2.2; the first three version parts always equal the pinned upstream release.
<!-- flint:generated:upstream-version end -->

## When to use it

Your C# code decides which chart to show and with which data; `flint-chart`, a JavaScript library, draws it, usually in the browser. An AI agent that writes Flint specs produces the same JSON, so one front end can show both, once C# has checked what the agent wrote:

```
C# builds the chart -------------------+
                                       +-- Flint JSON --> flint-chart (JavaScript) --> chart
AI agent writes it --> C# validates it +
```

Use it when:

- the server knows its charts in advance, as in dashboards and reports, and a web page shows them: no model is called, and the same rows always give the same spec;
- an AI agent writes the chart and your front end draws it: C# validates the JSON in between, so a faulty chart goes back to the agent instead of to the user ([how](https://github.com/graspea/flint-chart-dotnet#ai-output-before-the-browser-draws-it));
- an agent drafts a chart once and your backend fills it with data from then on: [`flint-cs`](https://github.com/graspea/flint-chart-dotnet#from-a-json-spec-flint-cs) turns the JSON into C#.

Use something else when:

- you want a ready-made Blazor component: Flint.NET has no browser part, so your page loads `flint-chart` and mounts the chart itself ([Charts in the browser](https://github.com/graspea/flint-chart-dotnet#charts-in-the-browser));
- the server has to produce the image without JavaScript, for example for a PDF or an e-mail: that needs a library that draws in .NET.

## What it is / what it is not

It is:

- a typed C# model of the Flint `ChartAssemblyInput` document, plus one generated fluent builder per flint-chart template (`Chart.Line(rows).X(...).Y(...)`);
- a JSON writer and reader on System.Text.Json with no other dependencies, usable with trimming and Native AOT through the `JsonTypeInfo` overloads;
- an explicit validator that reports what the pinned flint-chart version throws on (`Error`), silently drops (`Warning`) or merely flags (`Info`).

It is not:

- a renderer: it does not render charts and produces no image, SVG or HTML;
- a port of flint-chart: it computes no layout and writes no Vega-Lite, ECharts, Chart.js, Plotly or Excel spec and no Image-Charts URL, which flint-chart does from the JSON;
- a Microsoft product: it is an unofficial, independent project.

## Install

```
dotnet add package Graspea.Flint --prerelease
```

Only preview versions exist so far, so the `--prerelease` flag is needed. Versions and release notes: [releases](https://github.com/graspea/flint-chart-dotnet/releases). The package targets `net10.0` and `net11.0` and runs on .NET 10 and later. Projects on .NET 8 or 9 stay on `1.2.2.1-preview.1`, the last version with a `net8.0` build.

## Quick start

A row type:

```csharp
public sealed record Sale(DateOnly Month, string Region, decimal Revenue);
```

Rows in, Flint JSON out:

```csharp
using Graspea.Flint;

Sale[] sales =
[
    new(new DateOnly(2024, 1, 1), "North", 1200.50m),
    new(new DateOnly(2024, 2, 1), "North", 1340.00m),
    new(new DateOnly(2024, 1, 1), "South", 980.25m),
    new(new DateOnly(2024, 2, 1), "South", 1105.75m),
];

var chart = Chart.Line(sales)
    .X(s => s.Month, SemanticType.YearMonth)
    .Y(s => s.Revenue, SemanticType.Amount)
    .Color(s => s.Region)
    .Title("Monthly revenue");

chart.Validate(FlintBackend.VegaLite).ThrowIfInvalid();
string json = chart.ToJson();
```

`json` holds this document (indented here):

```json
{
  "data": {
    "values": [
      { "month": "2024-01-01", "region": "North", "revenue": 1200.50 },
      { "month": "2024-02-01", "region": "North", "revenue": 1340.00 },
      { "month": "2024-01-01", "region": "South", "revenue": 980.25 },
      { "month": "2024-02-01", "region": "South", "revenue": 1105.75 }
    ]
  },
  "semantic_types": { "month": "YearMonth", "revenue": "Amount" },
  "chart_spec": {
    "chartType": "Line Chart",
    "title": "Monthly revenue",
    "encodings": {
      "x": { "field": "month" },
      "y": { "field": "revenue" },
      "color": { "field": "region" }
    }
  }
}
```

Pass it to `flint-chart` (`assembleVegaLite(input)`, `assembleECharts(input)` and so on in JavaScript) or to the `flint-chart-mcp` server, which compile it for the chosen backend. `assembleImageCharts(input)` returns `{ type: 'image-charts', url }` instead of a spec: the values are written into an `https://image-charts.com` URL, so loading that image sends them to the Image-Charts service.

### Row field names

`ChartData.FromRows` and the fluent entries write camelCase keys by default (`RowOptions.Default`). `RowOptions { PropertyNamingPolicy = null }` keeps member names verbatim, and `[JsonPropertyName]` on a row member wins over both. A lambda selector (`r => r.StationId`) resolves to the same key the rows are written with; a string field name (`"station_id"`) is used as it is.

```csharp
using System.Text.Json.Serialization;

public sealed record Reading([property: JsonPropertyName("station_id")] string StationId, double TemperatureC);
```

```csharp
Reading[] readings = [new("ST-01", 21.5), new("ST-02", 19.0)];

var camel = ChartData.FromRows(readings);                                                      // station_id, temperatureC
var verbatim = ChartData.FromRows(readings, new RowOptions { PropertyNamingPolicy = null });   // station_id, TemperatureC
var chart = Chart.Bar(readings).X(r => r.StationId).Y(r => r.TemperatureC).Build();            // fields station_id, temperatureC
```

How each .NET type is written (dates, `decimal`, `TimeSpan`, enums, `NaN`): [docs/row-data.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/row-data.md).

## Late-bound, asynchronous and streamed rows

A deferred entry takes the row type instead of rows (`Chart.Line<Sale>()`, or `Chart.Line(SalesJson.Default.Sale)` for
trimming and Native AOT), and `ToTemplate()` ends the chain with an immutable, thread-safe `ChartTemplate<Sale>`. Build it
once, keep it in a static field and bind rows per call:

```csharp
ChartTemplate<Sale> revenue = Chart.Line<Sale>()
    .X(s => s.Month, SemanticType.YearMonth)
    .Y(s => s.Revenue, SemanticType.Amount)
    .Color(s => s.Region)
    .Title("Monthly revenue")
    .ToTemplate();

ChartAssemblyInput now = revenue.Bind(sales);                                       // rows written now
ChartAssemblyInput later = await revenue.BindAsync(LoadSalesAsync(ct), ct);         // an IAsyncEnumerable<Sale>
await FlintJson.SerializeAsync(stream, revenue.BindStream(LoadSalesAsync(ct)), ct); // rows streamed to the output

ValidationResult checks = revenue.Validate(FlintBackend.VegaLite);                  // no rows read: rows_not_inspected (Info)
```

All three write the quick-start document. `RowSource.FromBatches` turns pages of rows into one asynchronous sequence. A
streamed document holds one row at a time, is written once, and only by `FlintJson.SerializeAsync` (or
`FlintJson.Serialize(stream, …)` for a synchronous source). End a database query with `.AsAsyncEnumerable()` before
binding it, and validate a real sample with every rule, `ChartValidator.Validate(revenue.Bind(sample), backend)`, in
tests or at start-up. A spec without `data`, such as a JSON file, is read by `FlintJson.Deserialize` and becomes a template
with `ChartTemplate.Create(spec, typeInfo)`. Memory bounds, cancellation, ASP.NET Core and the failure modes:
[docs/row-data.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/row-data.md#late-bound-asynchronous-and-streamed-rows).

## Charts in the browser

A dashboard whose chart definitions are fixed and whose rows change per request declares each chart once as a `ChartHandle`; the server sends the `ChartManifest` (every data-free spec) once, then one `DataPage` per group of charts, and the browser merges `data.values` into each spec and draws once, after the last page.

```csharp
using Graspea.Flint.Delivery;

ChartHandle<Sale> revenue = new("revenue-by-month",
    Chart.Line(SalesJson.Default.Sale)
        .X(s => s.Month, SemanticType.YearMonth).Y(s => s.Revenue, SemanticType.Amount).Color(s => s.Region)
        .ToTemplate(),
    maxRows: 10_000);
ChartHandle<Sale> restricted = new("restricted-sales", revenue.Template);
ChartGroup overview = new("overview", revenue, restricted);
ChartManifest manifest = ChartManifest.Create(overview);        // the same bytes for every caller: serve with ETag = the quoted manifest.Hash

DataPage page = new(overview, [revenue.Rows(sales), restricted.Withheld("forbidden")]);   // per request, after authorising
string json = page.ToJson();                                    // or page.WriteAsync(response.Body, ct)
```

`MaxRows` caps one part (the rows of one `Rows`, `RowsAsync` or `Stream` call), not a chart across pages; a host that pages caps the whole chart itself. The browser side is plain JavaScript on top of flint-chart; the SDK ships no npm package:

```js
// The README's browser guidance ("Charts in the browser"); the README block equals this file.
// transport(request, signal) returns a parsed document. request: { kind: 'manifest' } | { kind: 'page', manifest, group, next }
// A WebSocket host sends the manifest's hash in its own envelope.
export const httpTransport = (base) => {
  const tags = new WeakMap();                           // manifest object -> its ETag; pages carry it as `manifest`
  return async (req, signal) => {
    let url;
    if (req.kind === 'manifest') url = `${base}/manifest`;
    else {
      url = `${base}/page?group=${encodeURIComponent(req.group)}`;
      const tag = tags.get(req.manifest);
      if (tag) url += `&manifest=${encodeURIComponent(tag)}`;
      if (req.next) url += `&next=${encodeURIComponent(req.next)}`;
    }
    const res = await fetch(url, { signal, cache: req.kind === 'manifest' ? 'default' : 'no-store' });
    const doc = await res.json();                       // an error document arrives with its status
    if (req.kind === 'manifest' && doc !== null && typeof doc === 'object') tags.set(doc, res.headers.get('etag') ?? undefined);
    return doc;
  };                                                    // an aborted streamed page fails to parse: restart
};

// flint: the flint-chart version the client was built with; undefined skips the check
export async function fetchManifest(transport, signal, flint) {
  const m = await transport({ kind: 'manifest' }, signal);
  if (m.error) throw Object.assign(new Error('delivery'), { code: m.error.code });
  if (m.contract !== 1) throw new Error(`delivery contract ${m.contract}`);
  if (flint !== undefined && m.flint !== flint) throw new Error(`charts for flint-chart ${m.flint}, client built with ${flint}`);
  return m;
}

export async function collectGroup(transport, manifest, group, signal) {
  const rows = Object.create(null), withheld = Object.create(null);   // ids are host-chosen keys
  for (let next; ; ) {
    const page = await transport({ kind: 'page', manifest, group, next }, signal);
    if (page.error) throw Object.assign(new Error('delivery'), { code: page.error.code });   // restart from the manifest
    if (page.contract !== 1 || page.group !== group) throw new Error('unexpected page');
    for (const [id, part] of Object.entries(page.charts)) {
      if (part.withheld !== undefined) { withheld[id] ??= part.withheld; delete rows[id]; }
      else if (!(id in withheld)) rows[id] = (rows[id] ?? []).concat(part.rows);   // in order; never a spread
    }
    next = page.next;
    if (next == null) break;
  }
  return { rows, withheld };                            // memory only; clear on sign-out
}

export const inputFor = (manifest, id, rows) => ({ ...manifest.charts[id].input, data: { values: rows } });
```

Pass the installed flint-chart version, injected at build time (for example a bundler define read from your `package.json`), as `fetchManifest`'s third argument, or omit it when server and client deploy from one commit; flint-chart exports no version. The transport keeps each manifest's `ETag` and sends the tag of the manifest the caller passes to `collectGroup` as the `manifest` query parameter of every page request, so two overlapping manifest loads cannot mix their tags: the host compares it with the ETag it serves for its current manifest (`"\"" + manifest.Hash + "\""`) and answers an error document (the samples use the code `stale`) when they differ, and the caller restarts from `fetchManifest` on any error code. A host that serves the charts cross-origin sends `Access-Control-Expose-Headers: ETag` on the manifest response, or the page cannot read the tag.

| Step | Guidance |
|---|---|
| Draw once | after the last page, show an empty state when `withheld[id]` is set or `rows[id]` is empty; otherwise `mountChart(el, inputFor(manifest, id, rows[id]), { backend, availableSize: { width, height } })` from `flint-chart/interactive`, or `<FlintChart>` from `flint-chart/react` with the merged array passed once. For static or post-processed output use `assembleForBackend(backend, input)` from `flint-chart/validate` |
| Not progressive | a prefix of the rows changes types, sizes, series and categories; do not assemble per page or with `values: []` |
| Post-processing | ECharts: replace `tooltip.formatter` with one that escapes HTML, or set `tooltip.renderMode: 'richText'`. Vega-Lite: `stripPrivateKeys(spec)` before `JSON.stringify`, `structuredClone` or `postMessage`. Take colours from computed CSS after assembly |
| Order | ECharts Line series and Heatmap categories follow row order, not `sortBy`: the server writes rows in the declared order; an explicit `sortBy` lists every category |
| Keys | upstream takes field keys from the first row of the merged array; with typed rows every row has every key, so page order does not matter |
| Caching | `ETag` / `If-None-Match` and a private cache on the manifest; `Cache-Control: no-store` on pages and errors |

The wire contract, host samples for ASP.NET Core and other transports, streamed parts, limits and start-up validation: [docs/delivery.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/delivery.md).

## Two API levels

### Fluent builder

`Chart.<Template>(rows)` returns a builder with one method per channel (`X`, `Y`, `Color`, ...) and per chart property (`Interpolate(LineChartInterpolate.Monotone)`, `ShowPoints(true)`) of that template, generated from flint-chart. The channels and properties are the union over the backends that have the template; `Validate(backend)` reports the ones a backend lacks. Common methods: `Title`, `Subtitle`, `Annotate`, `DisplayName`, `Theme`, `Options`, `BaseSize`, `CanvasSize`, `Encode`, `Encoding`, `Series`, `Property`, and `Build()`, `ToJson()`, `Validate(backend)`. `Chart.Of(chartType, rows)` builds any template, including one the constants do not list.

### Typed model (ChartAssemblyInput)

The builder fills a `ChartAssemblyInput`, which can also be written directly. This writes the same document as the quick start:

```csharp
using Graspea.Flint;
using Graspea.Flint.Serialization;

var input = new ChartAssemblyInput
{
    Data = ChartData.FromRows(sales),
    SemanticTypes = new() { ["month"] = SemanticType.YearMonth, ["revenue"] = SemanticType.Amount },
    ChartSpec = new ChartSpec
    {
        ChartType = ChartType.LineChart,
        Title = "Monthly revenue",
        Encodings = { [Channel.X] = "month", [Channel.Y] = "revenue", [Channel.Color] = "region" },
    },
};

string json = FlintJson.Serialize(input);
```

`FlintJson.Deserialize(json)` reads a document back; keys the model does not know are kept in `Extensions` and written again.

### From a JSON spec (flint-cs)

The `flint-cs` tool (package `Graspea.Flint.Tool`, in preview) turns a `ChartAssemblyInput` JSON document into C# that
builds the same document, in the fluent style or as a typed model, with the rows inline, read from a sidecar file, or
supplied later through a template:

```
dotnet tool install --global Graspea.Flint.Tool --version <the Graspea.Flint version>
flint-cs to-csharp Charts/revenue.flint.json --data parameter --namespace Charts --out RevenueChart.cs
```

A typical agent flow drafts the JSON with `flint-chart-mcp`, checks it there, converts it, and then validates the
C# like any hand-written chart:

```
1. Draft:    flint-chart-mcp list_chart_types / flint://agent-skill  ->  Charts/revenue.flint.json
2. Check:    flint-chart-mcp validate_chart (vegalite, echarts, chartjs), then show (a live card) or render_chart (an image)
3. Convert:  dnx Graspea.Flint.Tool@<version> to-csharp Charts/revenue.flint.json --data parameter --out RevenueChart.cs
3b. Or bind: [FlintChart<Sale>("Charts/revenue.flint.json")] public static partial class RevenueChart;  (build reports FLINT1xx)
4. Verify:   RevenueChart.Validate(backend) in a test
```

The output needs C# 12 or later. Options, data modes, diagnostics and exit codes:
[src/Graspea.Flint.Tool/README.md](https://github.com/graspea/flint-chart-dotnet/blob/main/src/Graspea.Flint.Tool/README.md).

### From a JSON spec at compile time (source generator)

The `Graspea.Flint.Generators` package (in preview) keeps the JSON in the project as the source. On a
`static partial class`, `[FlintChart("Charts/revenue.flint.json")]` generates a `Row` record inferred from the spec,
`Template`, `Build`, `BuildAsync`, `WriteAsync` (streamed) and `Validate`; `[FlintChart<Sale>(…)]` binds the spec's
fields to an existing row type instead, through a `JsonSerializerContext` when one is given. The build reports a spec
that does not match the catalog or the row type as FLINT1xx diagnostics, at their line and column in the JSON file.

```
dotnet add package Graspea.Flint.Generators --version <the Graspea.Flint version>
```

With the generator sample's `Sale(SalesRegion Region, int Units)` and its `JsonSerializerContext` `SalesJson`:

```csharp
[FlintChart<Sale>("Charts/units.flint.json", JsonContext = typeof(SalesJson))]
public static partial class UnitsChart;
```

```csharp
Sale[] rows = [new(SalesRegion.North, 120), new(SalesRegion.South, 80), new(SalesRegion.North, 45)];
ChartAssemblyInput input = UnitsChart.Build(rows);
ValidationResult checks = UnitsChart.Validate(FlintBackend.VegaLite);
```

Every `*.flint.json` file of the project is a spec. The generator needs the compiler of .NET SDK 10.0.100 or Visual
Studio 2026 (Roslyn 5.0) and C# 12, and its attributes and generated members carry `[Experimental("FLINTEXP001")]`
until a release declares its contract stable: add `<NoWarn>$(NoWarn);FLINTEXP001</NoWarn>` to opt in. Modes, members
and diagnostics:
[src/Graspea.Flint.Generators/README.md](https://github.com/graspea/flint-chart-dotnet/blob/main/src/Graspea.Flint.Generators/README.md).

## Chart catalog

<!-- flint:generated:chart-catalog start -->
flint-chart 1.2.2 declares 51 chart types. Backend ids map to `FlintBackend`: `vegalite` = `FlintBackend.VegaLite`, `echarts` = `FlintBackend.ECharts`, `chartjs` = `FlintBackend.ChartJs`, `plotly` = `FlintBackend.Plotly`, `excel` = `FlintBackend.Excel`, `image-charts` = `FlintBackend.ImageCharts`. Channels and properties are wire names, the union over the backends of the template; `Validate(backend)` reports one that the target backend does not declare (`unsupported_channel`, `unknown_chart_property`).

| Chart type | Constant and entry | Backends | Channels | Properties |
|---|---|---|---|---|
| Area Chart | `ChartType.AreaChart`, `Chart.Area` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, color, opacity, column, row | independentYAxis, interpolate, opacity, stackMode, xAxisType, yAxisType |
| Bar Chart | `ChartType.BarChart`, `Chart.Bar` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, color, detail, opacity, column, row | cornerRadius, independentYAxis, showValueLabels, xAxisType, yAxisType |
| Bar Table | `ChartType.BarTable`, `Chart.BarTable` | vegalite, plotly | y, x, color, column, row | independentYAxis, maxRows, showPercent |
| Boxplot | `ChartType.Boxplot`, `Chart.Boxplot` | vegalite, echarts, plotly, excel | x, y, color, opacity, column, row | dodge, includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, showOutliers, showPoints, whiskerMethod, zeroLine_x, zeroLine_y |
| Bubble Chart | `ChartType.BubbleChart`, `Chart.Bubble` | chartjs | x, y, size, color, opacity, column, row | opacity |
| Bullet Chart | `ChartType.BulletChart`, `Chart.Bullet` | vegalite, echarts, plotly | y, x, goal, color, column, row | independentYAxis |
| Bump Chart | `ChartType.BumpChart`, `Chart.Bump` | vegalite, echarts, chartjs, plotly | x, y, color, detail, column, row | includeZero_x, includeZero_y, independentYAxis, interpolate, logScale_x, logScale_y, zeroLine_x, zeroLine_y |
| Calendar Heatmap | `ChartType.CalendarHeatmap`, `Chart.CalendarHeatmap` | vegalite, echarts | x, color | cornerRadius |
| Candlestick Chart | `ChartType.CandlestickChart`, `Chart.Candlestick` | vegalite, echarts, plotly, excel | x, open, high, low, close, column, row | includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, maWindow, showMA, zeroLine_x, zeroLine_y |
| Choropleth | `ChartType.Choropleth`, `Chart.Choropleth` | vegalite, plotly | id, color, detail, text | borderWidth, boundaries, classCount, classes, fit, graticule, keyType, level, mapStyle, projection, projectionCenter, region |
| Combo Chart | `ChartType.ComboChart`, `Chart.Combo` | chartjs | x, y, column, row | cornerRadius |
| Connected Scatter Plot | `ChartType.ConnectedScatterPlot`, `Chart.ConnectedScatter` | vegalite, echarts, chartjs, plotly, excel | x, y, order, color, detail, column, row | includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, zeroLine_x, zeroLine_y |
| Density Contour | `ChartType.DensityContour`, `Chart.DensityContour` | plotly | x, y, column, row | binCount, showPoints |
| Density Plot | `ChartType.DensityPlot`, `Chart.Density` | vegalite, echarts, plotly | x, color, column, row | bandwidth, independentYAxis, opacity, stackMode |
| Donut Chart | `ChartType.DonutChart`, `Chart.Donut` | vegalite, plotly, excel, image-charts | size, color, column, row, theta | independentYAxis, innerRadius, labelType, showValueLabels, sliceNames, sortSlices |
| Doughnut Chart | `ChartType.DoughnutChart`, `Chart.Doughnut` | chartjs | size, color, column, row | innerRadius, sortSlices |
| ECDF Plot | `ChartType.EcdfPlot`, `Chart.Ecdf` | vegalite, echarts, chartjs, plotly | x, color, detail, column, row | includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, showPoints, zeroLine_x, zeroLine_y |
| Funnel Chart | `ChartType.FunnelChart`, `Chart.Funnel` | echarts, plotly, excel | y, size | gap, orient, sort |
| Gantt Chart | `ChartType.GanttChart`, `Chart.Gantt` | vegalite, echarts, chartjs, plotly | y, x, x2, color, detail, column, row | cornerRadius, includeZero_x, includeZero_y, independentYAxis, intervalLabels, logScale_x, logScale_y, taskHeight, zeroLine_x, zeroLine_y |
| Gauge Chart | `ChartType.GaugeChart`, `Chart.Gauge` | echarts, plotly | size, column | max, min, showProgress |
| Grouped Bar Chart | `ChartType.GroupedBarChart`, `Chart.GroupedBar` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, group, color, detail, column, row | dodge, independentYAxis, showValueLabels |
| Heatmap | `ChartType.Heatmap`, `Chart.Heatmap` | vegalite, echarts, plotly | x, y, color, column, row | independentYAxis, showValueLabels, xAxisType, yAxisType |
| Histogram | `ChartType.Histogram`, `Chart.Histogram` | vegalite, echarts, chartjs, plotly, excel | x, color, column, row | binCount, independentYAxis |
| KPI Card | `ChartType.KpiCard`, `Chart.KpiCard` | vegalite, plotly | metric, value, goal | behindThreshold, layout, style |
| Line Chart | `ChartType.LineChart`, `Chart.Line` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, color, strokeDash, detail, opacity, column, row | includeZero_x, includeZero_y, independentYAxis, interpolate, logScale_x, logScale_y, showPoints, xAxisType, yAxisType, zeroLine_x, zeroLine_y |
| Lollipop Chart | `ChartType.LollipopChart`, `Chart.Lollipop` | vegalite, echarts, chartjs, plotly | x, y, color, column, row | dotSize, independentYAxis, showValueLabels, xAxisType, yAxisType |
| Map | `ChartType.Map`, `Chart.Map` | vegalite, plotly | longitude, latitude, color, size, shape, opacity, order, detail, strokeWidth, text | arrows, borderWidth, boundaries, curve, fit, graticule, mapStyle, opacity, projection, projectionCenter, region |
| Marginal Plot | `ChartType.MarginalPlot`, `Chart.Marginal` | vegalite | x, y, color, size, shape, opacity | bandwidth, binCount, equalAxes, includeZero_x, includeZero_y, logScale_x, logScale_y, marginal, opacity, showOutliers, stackMode, whiskerMethod, zeroLine_x, zeroLine_y |
| Network Graph | `ChartType.NetworkGraph`, `Chart.NetworkGraph` | echarts | x, y, size | layout |
| Parallel Coordinates | `ChartType.ParallelCoordinates`, `Chart.ParallelCoordinates` | echarts | color, detail | (none) |
| Pie Chart | `ChartType.PieChart`, `Chart.Pie` | vegalite, echarts, chartjs, plotly, excel, image-charts | size, color, column, row, theta | cornerRadius, independentYAxis, innerRadius, labelType, showValueLabels, sliceNames, sortSlices |
| Pyramid Chart | `ChartType.PyramidChart`, `Chart.Pyramid` | vegalite, echarts, plotly, excel | x, y, color | showValueLabels |
| Radar Chart | `ChartType.RadarChart`, `Chart.Radar` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, color, column, row | fillOpacity, filled, includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, shape, strokeWidth, zeroLine_x, zeroLine_y |
| Range Area Chart | `ChartType.RangeAreaChart`, `Chart.RangeArea` | vegalite, echarts, chartjs, plotly | x, y, y2, color, column, row | independentYAxis, interpolate, opacity |
| Ranged Dot Plot | `ChartType.RangedDotPlot`, `Chart.RangedDot` | vegalite, echarts, plotly | x, y, color | includeZero_x, includeZero_y, logScale_x, logScale_y, zeroLine_x, zeroLine_y |
| Regression | `ChartType.Regression`, `Chart.Regression` | vegalite, echarts, plotly | x, y, size, color, column, row | includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, opacity, polyOrder, regressionMethod, zeroLine_x, zeroLine_y |
| Ridgeline Plot | `ChartType.RidgelinePlot`, `Chart.Ridgeline` | vegalite | x, y, color | bandwidth, colorBy, interpolate, markAt, opacity, order, overlap, perspective, skew, tailCut, tilt, valueMax |
| Rose Chart | `ChartType.RoseChart`, `Chart.Rose` | vegalite, echarts, chartjs, plotly | x, y, color, column, row | alignment, independentYAxis, padAngle, showValueLabels, sortSlices |
| Sankey Diagram | `ChartType.SankeyDiagram`, `Chart.SankeyDiagram` | echarts | x, y, size | nodeGap, nodeWidth, orient |
| Scatter Plot | `ChartType.ScatterPlot`, `Chart.Scatter` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, color, size, shape, detail, opacity, column, row | equalAxes, includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, opacity, zeroLine_x, zeroLine_y |
| Slope Chart | `ChartType.SlopeChart`, `Chart.Slope` | vegalite, echarts, chartjs, plotly | x, y, color, detail, column, row | includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, showPoints, showSeriesInLabel, showText, zeroLine_x, zeroLine_y |
| Sparkline | `ChartType.Sparkline`, `Chart.Sparkline` | vegalite, plotly, image-charts | x, y, color, detail, row, column | baseline, includeZero_x, includeZero_y, interpolate, logScale_x, logScale_y, trendWidth, zeroLine_x, zeroLine_y |
| Stacked Bar Chart | `ChartType.StackedBarChart`, `Chart.StackedBar` | vegalite, echarts, chartjs, plotly, excel, image-charts | x, y, color, detail, column, row | independentYAxis, showValueLabels, stackMode |
| Streamgraph | `ChartType.Streamgraph`, `Chart.Streamgraph` | vegalite, echarts, plotly | x, y, color, column, row | independentYAxis, interpolate |
| Strip Plot | `ChartType.StripPlot`, `Chart.Strip` | vegalite, echarts, chartjs, plotly | x, y, color, size, column, row | includeZero_x, includeZero_y, independentYAxis, logScale_x, logScale_y, opacity, pointSize, stepWidth, zeroLine_x, zeroLine_y |
| Sunburst Chart | `ChartType.SunburstChart`, `Chart.Sunburst` | echarts, excel | color, size, detail, group | innerRadius, labelRotate |
| Table | `ChartType.Table`, `Chart.Table` | vegalite | (none) | (none) |
| Tree | `ChartType.Tree`, `Chart.Tree` | echarts | color, detail, size | orient |
| Treemap | `ChartType.Treemap`, `Chart.Treemap` | echarts, excel | color, size, detail | breadcrumb |
| Violin Plot | `ChartType.ViolinPlot`, `Chart.Violin` | vegalite, plotly | x, y, color, row, column | bandwidth, independentYAxis, medianWidth, showBox, showContour, showMedian, showPoints, widths |
| Waterfall Chart | `ChartType.WaterfallChart`, `Chart.Waterfall` | vegalite, echarts, chartjs, plotly, excel | x, y, color, column, row | cornerRadius, independentYAxis, showTextLabels, showValueLabels, totals |
<!-- flint:generated:chart-catalog end -->

## Semantic types

<!-- flint:generated:semantic-types start -->
flint-chart 1.2.2 registers 45 semantic types. Annotate a field with the `SemanticType` constant of the same name (`SemanticType.YearMonth`); a different constant name is given in brackets.

| Group | Semantic types |
|---|---|
| Categorical / Binned | Range |
| Categorical / Coded | Boolean, Direction, Status |
| Categorical / Entity | Category, Name (`NameType`), Unknown |
| Discrete / Rank | Rank |
| Discrete / Score | Score |
| Geographic / GeoCoordinate | Latitude, Longitude |
| Geographic / GeoPlace | Address, City, Country, Region, State, ZipCode |
| Identifier / ID | ID |
| Measure / Amount | Amount, Price |
| Measure / GenericMeasure | Count, IndexNumber, Number |
| Measure / Physical | Quantity, Temperature |
| Measure / Proportion | Percentage |
| Measure / SignedMeasure | Correlation, PercentageChange, Profit, Sentiment |
| Temporal / DateGranule | Day, Decade, Hour, Month, Quarter, Week, Year, YearMonth, YearQuarter, YearWeek |
| Temporal / DateTime | Date, DateTime, Time, Timestamp |
| Temporal / Duration | Duration |
<!-- flint:generated:semantic-types end -->

## Validate against flint-chart

### In-process pre-flight

`Validate(backend)` on a builder, or `ChartValidator.Validate(input, backend)` on a document, checks the document against the pinned flint-chart version without running it. Nothing validates implicitly: `Build()` and `ToJson()` never do.

```csharp
using Graspea.Flint.Validation;

var doughnut = Chart.Doughnut(sales).Size(s => s.Revenue).Color(s => s.Region);

ValidationResult result = doughnut.Validate(FlintBackend.VegaLite);
foreach (ValidationIssue issue in result.Issues)
{
    Console.WriteLine($"{issue.Severity} {issue.Code} at {issue.Path}");
}
// Error chart_type_not_on_backend at chart_spec.chartType

Console.WriteLine(doughnut.Validate(FlintBackend.ChartJs).IsValid); // True
```

`Error` means that the flint-chart assembler for that backend throws, `Warning` that it silently drops or replaces part of the document, and `Info` anything else worth a look. `IsValid` means "no `Error`"; `ThrowIfInvalid()` throws a `FlintValidationException` that carries every issue. Without a backend, the document is checked for every backend that has its template, Excel and Image-Charts included; pass the backend you render with to check only that one. Every code and the upstream fact behind it: [docs/validation-codes.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/validation-codes.md).

### AI output, before the browser draws it

flint-chart draws many mistakes of an agent without a word: a field that the rows do not have, a semantic type that does not exist, a channel that the chart type lacks. Read the agent's JSON in C#, put your own rows in, and pass it on only when nothing is wrong:

```csharp
using Graspea.Flint;
using Graspea.Flint.Serialization;
using Graspea.Flint.Validation;

ChartAssemblyInput chart = FlintJson.Deserialize(agentJson); // JsonException: not a Flint document
chart.Data = ChartData.FromRows(sales);                      // your rows, not the agent's

List<ValidationIssue> problems = ChartValidator.Validate(chart, FlintBackend.ECharts).Issues
    .Where(issue => issue.Severity >= IssueSeverity.Warning)
    .ToList();

string reply = problems.Count == 0
    ? FlintJson.Serialize(chart)   // to the front end
    : string.Join('\n', problems); // back to the agent, to try again
```

- **Count the warnings.** `IsValid` is false only for an `Error`, and the three mistakes above are `Warning`s.
- **Put your own rows in.** The numbers are then yours, and the agent's field names are checked against real keys. It is also safer: flint-chart's ECharts tooltips print row values as unescaped HTML. If the agent's rows have to stay, escape the tooltip first ("Post-processing" in [Charts in the browser](https://github.com/graspea/flint-chart-dotnet#charts-in-the-browser)).
- **Know the limit.** The validator says whether flint-chart can draw the chart as written, not whether the chart answers the question or its title is true.

### With the upstream MCP server

The authoritative check is upstream's `flint-chart-mcp` server. Its `validate_chart` tool checks the JSON this package writes (on vegalite, echarts and chartjs); `show` draws it in a live card with the same report where the host has a card UI, and `render_chart` renders it to PNG or SVG. From 1.2 the report also says when the theme prints each value on its mark, and when it drops an axis ruler for them (`value-labels-from-theme`). From 1.2.2 an `overflow` warning in it also says how many values there were and how many are drawn (`total`, `shown`) and, on vegalite where it can, the width or height in px that would draw them all (`needed`); on vegalite `color-folded` lists the values a theme folds into its colour key's "Others (N)" entry (`omitted`). This package has no MCP server of its own. Run the server at the version that matches the package, for example from a workspace-root `.mcp.json` (`mcpServers` format; VS Code's `.vscode/mcp.json` uses a top-level `servers` key instead):

<!-- flint:generated:mcp-commands start -->
```json
{
  "mcpServers": {
    "flint-chart": {
      "command": "npx",
      "args": ["-y", "flint-chart-mcp@1.2.2"]
    }
  }
}
```

The hosted endpoint is `https://flint.data-formulator.ai/mcp`. It runs the version upstream has deployed, which can differ from flint-chart 1.2.2.
<!-- flint:generated:mcp-commands end -->

`flint-chart-mcp` depends on `flint-chart` with a caret range, so `npx` installs the newest compatible `flint-chart`, which can be newer than the pin of this package; where the two must match exactly, install both at exact versions in a project and run the server from there.

## For AI agents

This section is also packed as `AGENTS.md` at the root of the NuGet package, next to `catalog/catalog.json`.

### Rules

1. Graspea.Flint produces Flint `ChartAssemblyInput` JSON and never renders. There is no Render, Draw or ToSvg method; pass the JSON to `flint-chart`, which compiles it for Vega-Lite, ECharts, Chart.js, Plotly or Excel, or into an Image-Charts image URL, or to the `flint-chart-mcp` server, which handles Vega-Lite, ECharts and Chart.js.
2. Transform and aggregate the data in C# before building the chart. Style the chart after Flint assembles it, and only for what Flint does not express: notes, shaded regions, emphasis and reference lines are the document's `updates` (`ChartAssemblyInput.Updates`), which only the interactive runtime of `flint-chart` applies (`mountChart`, `<FlintChart>`; Vega-Lite); a static assembly draws the chart without them. From 1.2, a reference line with its text in a gutter past the plot is the `annotate-reference` op (`AnnotateReferenceOp`).
3. Use the constants (`ChartType.LineChart`, `SemanticType.YearMonth`, `Channel.X`, `ThemePreset.Economist`) and the generated enums (`LineChartInterpolate.Monotone`) for known members, never free-form strings.
4. A template that the constants do not list is not unsupported: use `Chart.Of(new ChartType("..."), rows)` or set `ChartSpec.ChartType` directly; `Validate` reports `unknown_chart_type` for the pinned flint-chart version.
5. `Build()` and `ToJson()` never validate. Call `Validate(backend)` explicitly and read the result.
6. The package version `A.B.C.D` mirrors flint-chart `A.B.C`. Validate and render with that flint-chart version.
7. Build a template once and bind rows per request: `Chart.Line(typeInfo)…ToTemplate()`, then `Bind`, `BindAsync` or `BindStream`. Stream large row sets with `BindStream` and `FlintJson.SerializeAsync`, and end database queries with `.AsAsyncEnumerable()` ([docs/row-data.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/row-data.md)).
8. A `ChartAssemblyInput` JSON document, such as one drafted and checked with `flint-chart-mcp`, becomes C# with the `flint-cs` tool (package `Graspea.Flint.Tool`, at the version of `Graspea.Flint`): `flint-cs to-csharp revenue.flint.json --data parameter --out RevenueChart.cs`. The output builds the same document; do not retype the JSON by hand. The tool is in preview ([src/Graspea.Flint.Tool/README.md](https://github.com/graspea/flint-chart-dotnet/blob/main/src/Graspea.Flint.Tool/README.md)). To keep editing the JSON instead, reference `Graspea.Flint.Generators` and mark a `static partial class` with `[FlintChart("revenue.flint.json")]`: the builder is generated at compile time and the build reports FLINT1xx for a spec that does not fit the catalog ([src/Graspea.Flint.Generators/README.md](https://github.com/graspea/flint-chart-dotnet/blob/main/src/Graspea.Flint.Generators/README.md)).
9. Declare charts once as `ChartHandle`s in a `ChartGroup`; serve the `ChartManifest` on mount and one `DataPage` per group; the browser merges `data.values` and draws once after the last page ([docs/delivery.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/delivery.md)).

### Canonical patterns

In the patterns below, `sales` is an `IEnumerable<Sale>` with `record Sale(DateOnly Month, string Region, decimal Revenue)`.

Inline rows, typed model (member names become camelCase keys: `city`, `revenue`):

```csharp
using Graspea.Flint;
using Graspea.Flint.Serialization;

var input = new ChartAssemblyInput
{
    Data = ChartData.FromRows(new[]
    {
        new { City = "Seattle", Revenue = 501479 },
        new { City = "Boston", Revenue = 423117 },
    }),
    ChartSpec = new ChartSpec
    {
        ChartType = ChartType.BarChart,
        Encodings = { [Channel.X] = "city", [Channel.Y] = "revenue" },
    },
};
string json = FlintJson.Serialize(input);
```

Rows from an existing `IEnumerable<T>`, aggregated in C# first, then bound with lambdas (keys are camelCase: `region`, `revenue`) and validated:

```csharp
var byRegion = sales
    .GroupBy(s => s.Region)
    .Select(g => new { Region = g.Key, Revenue = g.Sum(s => s.Revenue) })
    .ToList();

var chart = Chart.Bar(byRegion)
    .X(r => r.Region)
    .Y(r => r.Revenue, SemanticType.Amount);

chart.Validate(FlintBackend.VegaLite).ThrowIfInvalid();
string json = chart.ToJson();
```

A template built once (in a static field) and bound per request, with a real sample validated in a test or at start-up, and rows streamed from an `IAsyncEnumerable<Sale>` to the response:

```csharp
var template = Chart.Bar<Sale>()
    .X(s => s.Region)
    .Y(s => s.Revenue, SemanticType.Amount)
    .ToTemplate();

ChartValidator.Validate(template.Bind(sales), FlintBackend.VegaLite).ThrowIfInvalid();
await FlintJson.SerializeAsync(response, template.BindStream(LoadSalesAsync(ct)), ct);
```

Editing an existing document (keys the model does not know survive in `Extensions`):

```csharp
ChartAssemblyInput spec = FlintJson.Deserialize(json);
spec.ChartSpec.Title = "Revenue by region";
string edited = FlintJson.Serialize(spec);
```

A template that the constants do not list:

```csharp
using Graspea.Flint.Validation;

ChartAssemblyInput input = Chart.Of(new ChartType("Word Cloud"), sales)
    .Encode(Channel.X, s => s.Region)
    .Build();
ValidationResult result = ChartValidator.Validate(input); // unknown_chart_type (Error) for the pinned flint-chart
```

### Anti-patterns

- Building Vega-Lite or ECharts options by hand "because Flint is just JSON".
- Expecting `theme_spec` to apply on ECharts, Chart.js, Excel or Image-Charts; only Vega-Lite and Plotly apply it (`theme_ignored_by_backend`).
- Assembling rows that must not leave your systems with Image-Charts (`assembleImageCharts`): the values are written into an `https://image-charts.com` URL and reach that service when the image loads.
- Aggregating in the chart spec what can be aggregated in C# first.
- Expecting `updates` or `interaction_spec` to change a static assembly (`assembleVegaLite`, `assembleForBackend`, another backend, Excel or Image-Charts): only the interactive runtime of `flint-chart` applies them, on Vega-Lite (for `updates`, the layout backends add the info warning `updates-not-compiled`).
- Writing a note whose text is a bare value the chart already prints: point with the highlight alone (`text: ""` on `annotate-text`) or say what the number cannot (`note_repeats_chart`).
- Pinning `Graspea.Flint` to a version whose first three parts differ from the flint-chart version that renders the JSON.
- Reading `IsValid` as "the chart looks right": the validator checks what the pinned assemblers throw on or drop, not the layout.
- Retyping a `ChartAssemblyInput` JSON document as C# by hand: convert it with `flint-cs`, or keep it as the source with `[FlintChart]`.
- Returning a streamed document through `Results.Json`, `WriteAsJsonAsync` or `JsonSerializer`: an asynchronous source throws there. Write it to the response body with `FlintJson.SerializeAsync`.
- Referencing `Graspea.Flint.Tool` or `Graspea.Flint.Generators` at a version other than the `Graspea.Flint` version (the generator reports FLINT100).

### How to validate

1. In-process pre-flight: `builder.Validate(backend)` or `ChartValidator.Validate(input, backend)`. `Error` = the pinned upstream assembler throws (`invalid_annotation_option` also where Vega-Lite never reads the entry: it judges the options alone), `Warning` = it silently drops part of the input, `Info` = worth a look. Every code: https://github.com/graspea/flint-chart-dotnet/blob/main/docs/validation-codes.md
2. Authoritative check: the upstream MCP tool `validate_chart` on the JSON (vegalite, echarts and chartjs); on the same server, `show` draws it in a live card with the same report where the host has a card UI, and `render_chart` returns a PNG or SVG. From 1.2 the report also says when the theme prints each value on its mark, and when it drops an axis ruler for them (`value-labels-from-theme`); read it before adding notes. From 1.2.2, where an `overflow` warning carries `needed` (vegalite), set that side of the canvas to it and keep the other (`CanvasSize(width, height)`, each side at most 4000 px, else `canvas_too_large`); the host then scrolls the chart. `color-folded` names the values in "Others (N)" (`omitted`). Setup: https://github.com/graspea/flint-chart-dotnet#with-the-upstream-mcp-server

<!-- flint:generated:agent-identifiers start -->
### Identifiers (flint-chart 1.2.2)

- Backends: `FlintBackend.VegaLite`, `FlintBackend.ECharts`, `FlintBackend.ChartJs`, `FlintBackend.Plotly`, `FlintBackend.Excel`, `FlintBackend.ImageCharts`.
- Chart types: 51 `ChartType` constants, each with a fluent entry (`ChartType.LineChart` and `Chart.Line(rows)`); see the chart catalog.
- Channels: `Channel.X`, `Channel.Y`, `Channel.X2`, `Channel.Y2`, `Channel.Id`, `Channel.Color`, `Channel.Opacity`, `Channel.Size`, `Channel.Shape`, `Channel.StrokeDash`, `Channel.Column`, `Channel.Row`, `Channel.Latitude`, `Channel.Longitude`, `Channel.Radius`, `Channel.Detail`, `Channel.Group`, `Channel.Open`, `Channel.High`, `Channel.Low`, `Channel.Close`, `Channel.Angle`, `Channel.Order`, `Channel.Metric`, `Channel.Value`, `Channel.Goal`, `Channel.StrokeWidth`, `Channel.Text`, `Channel.Theta`.
- Semantic types: 45 `SemanticType` constants (`SemanticType.YearMonth`); see the semantic types.
- Theme presets: `ThemePreset.Apple`, `ThemePreset.Bbc`, `ThemePreset.Cartoon`, `ThemePreset.Datawrapper`, `ThemePreset.DeStijl`, `ThemePreset.Economist`, `ThemePreset.Material`, `ThemePreset.Mckinsey`, `ThemePreset.Nature`, `ThemePreset.Nyt`, `ThemePreset.Pop`, `ThemePreset.PowerBi`, `ThemePreset.PowerBiLight`, `ThemePreset.Swiss`.
- Upstream MCP server: `npx -y flint-chart-mcp@1.2.2`, tool `validate_chart` (vegalite, echarts and chartjs).
- Upstream skill for the JSON format: https://github.com/microsoft/flint-chart/blob/9d795c4aa9eb05796b392ae4af8fbdc12b072788/agent-skills/flint-chart-author/SKILL.md
- Machine-readable catalog: `catalog/catalog.json` in the package, generated from the same data.
<!-- flint:generated:agent-identifiers end -->

## Version mapping to flint-chart

- The version `A.B.C.D` mirrors flint-chart: `A.B.C` is the flint-chart version the package was generated from and tested against, and `D` counts this project's releases for it, starting at 1.
- Previews carry `-preview.N` on the same four-part version: `0.5.1.1-preview.1`, `0.5.1.1-preview.2`, then `0.5.1.1`.
- The SDK follows flint-chart releases on npm only. Render with the flint-chart version whose number matches the first three parts.
- flint-chart 1.1.0 is skipped on purpose: no Flint.NET 1.1.0.x is released, and 1.1.1.x follows 1.0.1.x.
- flint-chart 1.2.0 and 1.2.1 are skipped on purpose: no Flint.NET 1.2.0.x or 1.2.1.x is released, and 1.2.2.x follows 1.1.1.x.

Details, including what changes between releases: [docs/versioning.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/versioning.md).

## Regenerate from a new flint-chart release

The constants, options, theme classes, catalog tables, fluent builders, the generated README sections and the package `AGENTS.md` are generated from a committed description of the pinned flint-chart package, so a new upstream release is a regeneration and a test run, not a rewrite. A scheduled workflow opens a pull request for every new flint-chart release on npm; a maintainer reviews it and tags the release. The generator, its inputs and the manual steps: [docs/generator.md](https://github.com/graspea/flint-chart-dotnet/blob/main/docs/generator.md).

## About Flint

- Upstream repository: [microsoft/flint-chart](https://github.com/microsoft/flint-chart)
- Paper: [arXiv 2607.20775](https://arxiv.org/abs/2607.20775)
- Project site: [microsoft.github.io/flint-chart](https://microsoft.github.io/flint-chart/)
- Microsoft Research post: [Flint: A visualization language for the AI era](https://www.microsoft.com/en-us/research/blog/flint-a-visualization-language-for-the-ai-era/)

## Contributing

Issues and pull requests are welcome. Read [CONTRIBUTING.md](https://github.com/graspea/flint-chart-dotnet/blob/main/CONTRIBUTING.md) first; coding agents also read [AGENTS.md](https://github.com/graspea/flint-chart-dotnet/blob/main/AGENTS.md).

## Security

Report a vulnerability privately, as described in [SECURITY.md](https://github.com/graspea/flint-chart-dotnet/blob/main/SECURITY.md); do not open a public issue.

Every release is built by the release workflow from a maintainer-signed tag and carries Sigstore build provenance for each of its packages (`Graspea.Flint`, `Graspea.Flint.Tool`, `Graspea.Flint.Generators`). Verify the `.nupkg` attached to the [GitHub release](https://github.com/graspea/flint-chart-dotnet/releases), and the nuget.org repository signature of the package you restore (shown for `Graspea.Flint`; the same commands work with the other ids):

```
gh attestation verify Graspea.Flint.<version>.nupkg --repo graspea/flint-chart-dotnet \
  --signer-workflow graspea/flint-chart-dotnet/.github/workflows/release.yml \
  --source-ref refs/tags/v<version> --deny-self-hosted-runners
dotnet nuget verify --all --certificate-fingerprint <nuget.org repository certificate SHA-256> Graspea.Flint.<version>.nupkg
```

nuget.org adds its repository signature on upload, which changes the file, so the attestation matches the file on the GitHub release, not the copy downloaded from nuget.org. [SECURITY.md](https://github.com/graspea/flint-chart-dotnet/blob/main/SECURITY.md#verifying-a-release) shows where the nuget.org certificate fingerprints come from.

## Attribution and license

Flint.NET is licensed under the [MIT License](https://github.com/graspea/flint-chart-dotnet/blob/main/LICENSE), Copyright (c) 2026 GRASPEA s.r.o. flint-chart is licensed under the MIT License, Copyright (c) Microsoft Corporation; the generated code, documentation and test fixtures derive from it ([THIRD-PARTY-NOTICES.md](https://github.com/graspea/flint-chart-dotnet/blob/main/THIRD-PARTY-NOTICES.md)).

Flint.NET is an unofficial, independent project. It is not affiliated with or endorsed by Microsoft. Microsoft is named only to identify the upstream project this package works with.

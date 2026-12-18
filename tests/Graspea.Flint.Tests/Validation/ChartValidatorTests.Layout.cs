using Graspea.Flint.Validation;

namespace Graspea.Flint.Tests.Validation;

public sealed partial class ChartValidatorTests
{
    private static ChartAssemblyInput Layout(string chartType, params (string Channel, EncodingValue Value)[] encodings) => Bar(i =>
    {
        i.ChartSpec.ChartType = new ChartType(chartType);
        i.ChartSpec.Encodings = new();
        foreach (var (channel, value) in encodings)
        {
            i.ChartSpec.Encodings[channel] = value;
        }
    });

    private static string[] Unsupported(ChartAssemblyInput input, FlintBackend? backend) =>
        Issues(input, backend, "unsupported_channel").Select(i => i.Path).ToArray();

    // source: flint-chart 1.2.2 src/echarts/assemble.ts:374-384 and src/plotly/assemble.ts:360-374 (a column or row field
    // facets the chart when the template declares x or y; Plotly not where the template lays out its own grid,
    // src/plotly/templates/sparkline.ts:78); src/vegalite/assemble.ts:1411-1415 with src/vegalite/templates/scatter.ts:323-328
    // (the Vega-Lite Ranged Dot Plot writes them on the top-level encoding, which restructureFacets, :1630-1755, makes the
    // facet). Rendered with vega-lite 6.5.0, vega 6.4.0 and echarts 6.1.0: one panel per value, headed by the value, each in
    // its own grid. src/echarts/facet.ts:353-359 and :424-428 (the faceted option keeps grid, axes, series, tooltip, color
    // and legend, and gives each series an axis index): a Calendar Heatmap loses its calendar and visualMap, and echarts
    // 6.1.0 throws "Heatmap must use with visualMap"; the funnel, graph and sankey series keep their canvas position
    // (src/echarts/templates/funnel.ts:140-143, graph.ts:145-148, sankey.ts:152-155), so every panel's chart is drawn in the
    // same place. Those four stay reported.
    [Test]
    public void Layout_ColumnAndRowOnATemplateThatLeavesThemOut_AreReadWhereTheFacetPanelsDraw()
    {
        string[] none = [];
        using (Assert.EnterMultipleScope())
        {
            foreach (var backend in new[] { FlintBackend.VegaLite, FlintBackend.ECharts, FlintBackend.Plotly })
            {
                Assert.That(Unsupported(Layout("Ranged Dot Plot", ("x", "revenue"), ("y", "city"), ("column", "cost")), backend), Is.EqualTo(none), $"ranged dot column, {backend}");
                Assert.That(Unsupported(Layout("Ranged Dot Plot", ("x", "revenue"), ("y", "city"), ("row", "cost")), backend), Is.EqualTo(none), $"ranged dot row, {backend}");
            }

            Assert.That(Unsupported(Layout("Ranged Dot Plot", ("x", "revenue"), ("y", "city"), ("column", "cost")), null), Is.EqualTo(none), "ranged dot, no backend");
            Assert.That(Unsupported(Layout("Funnel Chart", ("y", "city"), ("size", "revenue"), ("row", "cost")), FlintBackend.Plotly), Is.EqualTo(none), "funnel, plotly");
            Assert.That(Unsupported(Layout("Rose Chart", ("x", "city"), ("y", "revenue"), ("column", "cost")), FlintBackend.Plotly), Is.EqualTo(none), "rose, plotly");

            Assert.That(Unsupported(Layout("Ranged Dot Plot", ("x", "revenue"), ("y", "city"), ("column", "")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "an empty field");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("column", new ChartEncoding { Aggregate = Aggregate.Count })), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "a count column: one panel headed \"1\"");
            Assert.That(Unsupported(Layout("Ranged Dot Plot", ("x", "revenue"), ("y", "city"), ("column", new ChartEncoding { Field = "cost", Aggregate = Aggregate.Count })), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "a counted field is the constant _count");
            Assert.That(Unsupported(Layout("Ranged Dot Plot", ("x", "revenue"), ("y", "city"), ("column", new ChartEncoding { Field = "cost", Aggregate = Aggregate.Count })), null), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "a counted field, no backend");
            Assert.That(Unsupported(Layout("Calendar Heatmap", ("x", "city"), ("color", "revenue"), ("column", "cost")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "echarts calendar heatmap: the faceted option drops the calendar and visualMap");
            Assert.That(Unsupported(Layout("Funnel Chart", ("y", "city"), ("size", "revenue"), ("column", "cost")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "echarts funnel: every panel's funnel in the same place");
            Assert.That(Unsupported(Layout("Network Graph", ("x", "city"), ("y", "revenue"), ("column", "cost")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "echarts network graph: every panel's graph in the same place");
            Assert.That(Unsupported(Layout("Sankey Diagram", ("x", "city"), ("y", "revenue"), ("row", "cost")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.row" }), "echarts sankey: every panel's sankey in the same place");
            Assert.That(Unsupported(Layout("Gauge Chart", ("size", "revenue"), ("row", "city")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.row" }), "gauge: no x or y, no facet");
            Assert.That(Unsupported(Layout("Sparkline", ("x", "city"), ("y", "revenue"), ("column", "cost")), FlintBackend.Plotly), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "plotly sparkline lays out its own grid");
            Assert.That(Unsupported(Layout("Map", ("longitude", "revenue"), ("latitude", "cost"), ("column", "city")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "vega-lite map: inside a layer, dropped");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("column", "cost")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.column" }), "vega-lite pyramid: not written");
        }
    }

    // source: flint-chart 1.2.2 src/echarts/templates/pyramid.ts:35 (colorField = color ?? group) and
    // src/plotly/templates/bar.ts:506 (color || group): the first two group values are the two sides while color does not
    // resolve, with x and y resolved (pyramid.ts:30, bar.ts:501 return early without them); a count aggregate resolves, as
    // _count (src/core/resolve-semantics.ts:644-656), but group itself needs a field without one (:700-703);
    // the Vega-Lite Pyramid does not read group
    [Test]
    public void Layout_GroupOfAPyramid_IsTheSplitWithoutAColorField()
    {
        string[] none = [];
        string[] group = ["chart_spec.encodings.group"];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("group", "cost")), FlintBackend.ECharts), Is.EqualTo(none), "echarts");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("group", "cost")), FlintBackend.Plotly), Is.EqualTo(none), "plotly");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("color", ""), ("group", "cost")), FlintBackend.ECharts), Is.EqualTo(none), "an empty color field");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("color", "city"), ("group", "cost")), FlintBackend.ECharts), Is.EqualTo(group), "a color field wins");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("color", new ChartEncoding { Aggregate = Aggregate.Count }), ("group", "cost")), FlintBackend.ECharts), Is.EqualTo(group), "a count color wins");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", new ChartEncoding { Aggregate = Aggregate.Count }), ("y", "city"), ("group", "cost")), FlintBackend.Plotly), Is.EqualTo(none), "a count x");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("group", "")), FlintBackend.Plotly), Is.EqualTo(group), "an empty group field");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("group", new ChartEncoding { Aggregate = Aggregate.Count })), FlintBackend.ECharts), Is.EqualTo(group), "a count group: a constant split, not a field's values");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("group", new ChartEncoding { Field = "cost", Aggregate = Aggregate.Count })), FlintBackend.ECharts), Is.EqualTo(group), "a counted group field is the constant _count");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("x", "revenue"), ("y", "city"), ("group", "cost")), FlintBackend.VegaLite), Is.EqualTo(group), "vega-lite");
            Assert.That(Unsupported(Layout("Pyramid Chart", ("y", "city"), ("group", "cost")), FlintBackend.ECharts), Is.EqualTo(group), "no x field: nothing is drawn (pyramid.ts:30)");
        }
    }

    // source: probes.json channelReads.layoutReads records these three (echarts Waterfall Chart group, vegalite Map row, vegalite
    // Density Plot y) as reads, but rendered with vega-lite 6.5.0, vega 6.4.0 and echarts 6.1.0 the bound field reaches the spec
    // and not the chart's marks, so the warning stays (flint-chart 1.2.2): src/echarts/instantiate-spec.ts:448-452 (a legend
    // title); src/vegalite/templates/map.ts:552-560 and :1099 (the encodings go on the layer pointLayer(spec) returns, whose
    // index depends on the basemap layers) and vega-lite src/encoding.ts initEncoding over UNIT_CHANNELS (a facet inside a
    // layer is dropped); src/core/structure.ts:416-429 (an axis title)
    [Test]
    public void Layout_NameOnlyAndDroppedChannels_StayUnsupported()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Unsupported(Layout("Waterfall Chart", ("x", "city"), ("y", "revenue"), ("group", "cost")), FlintBackend.ECharts), Is.EqualTo(new[] { "chart_spec.encodings.group" }), "echarts waterfall group: legend title only");
            Assert.That(Unsupported(Layout("Map", ("longitude", "revenue"), ("latitude", "cost"), ("row", "city")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.row" }), "vega-lite map row");
            Assert.That(Unsupported(Layout("Density Plot", ("color", "city"), ("y", "revenue")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.y" }), "vega-lite density y");
        }
    }

    // source: probes.json channelReads.layoutReads records x2 and y2 on 18 Vega-Lite templates that leave them out, and y on
    // the Histogram, as reads from flint-chart 1.2.1, but rendered with vega-lite 6.5.0 and vega 6.4.0 the bound field moves
    // only the domain and ticks of the measure axis: src/core/structure.ts:178-181 makes it one of the axis's fields (x2 and
    // y2 as the range end), src/core/measure-domain.ts:76 takes their values into the extent, and the ruler, which 1.2 plans
    // without a theme too (src/core/plan.ts:3218-3221; :2195 of 1.1.1 planned it for a themed chart only), is written as the
    // scale domain and tick values (src/vegalite/instantiate-spec.ts:161-171). No mark encodes the field and every mark
    // keeps its items, so the warning stays
    [Test]
    public void Layout_DomainOnlyReads_StayUnsupported()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Unsupported(Layout("Bar Chart", ("x", "city"), ("y", "revenue"), ("y2", "cost")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.y2" }), "vega-lite bar y2: the y domain only");
            Assert.That(Unsupported(Layout("Scatter Plot", ("x", "revenue"), ("y", "cost"), ("x2", "revenue")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.x2" }), "vega-lite scatter x2: the x domain only");
            Assert.That(Unsupported(Layout("Histogram", ("x", "revenue"), ("y", "cost")), FlintBackend.VegaLite), Is.EqualTo(new[] { "chart_spec.encodings.y" }), "vega-lite histogram y: the count axis only");
        }
    }

    private static string UnsupportedMessage(ChartAssemblyInput input, FlintBackend? backend) =>
        Issues(input, backend, "unsupported_channel").Single().Message;

    // source: the layout backends' shared layout reacts to an undeclared channel (legend space, a palette, a legend title
    // naming the field, the category budget; probes.json channelReads.layoutReads), so "ignores it" is not said of them;
    // Excel and Image-Charts read channels by name (probes.json channelReads) and ignore the rest
    [Test]
    public void Layout_UnsupportedChannelMessage_SaysWhatTheBackendDoes()
    {
        var detail = Layout("Bar Chart", ("x", "city"), ("y", "revenue"), ("goal", "cost"));
        using (Assert.EnterMultipleScope())
        {
            foreach (var (backend, id) in new[] { (FlintBackend.VegaLite, "vegalite"), (FlintBackend.ECharts, "echarts"), (FlintBackend.ChartJs, "chartjs"), (FlintBackend.Plotly, "plotly") })
            {
                Assert.That(UnsupportedMessage(detail, backend),
                    Is.EqualTo($"The {id} template of \"Bar Chart\" does not declare \"goal\"; {id} does not draw it, though it may still affect the output."), id);
            }

            Assert.That(UnsupportedMessage(detail, FlintBackend.Excel),
                Is.EqualTo("The excel template of \"Bar Chart\" does not declare \"goal\"; excel ignores it."), "excel");
            Assert.That(UnsupportedMessage(detail, FlintBackend.ImageCharts),
                Is.EqualTo("The image-charts template of \"Bar Chart\" does not declare \"goal\"; image-charts ignores it."), "image-charts");
            Assert.That(UnsupportedMessage(detail, null),
                Is.EqualTo("No backend's template of \"Bar Chart\" declares \"goal\"; no backend draws it, though it may still affect the output."), "no backend, layout targets");
        }
    }

    // source: src/echarts/facet.ts:353-359, :424-428 (see above): the four ECharts templates facet the field and draw it broken
    [Test]
    public void Layout_UnsupportedChannelMessage_NamesTheBrokenEChartsFacets()
    {
        const string same = "echarts facets it, but draws every panel's chart in the same place";
        string Expect(string chart, string channel, string effect) =>
            $"The echarts template of \"{chart}\" does not declare \"{channel}\"; {effect}.";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(UnsupportedMessage(Layout("Funnel Chart", ("y", "city"), ("size", "revenue"), ("column", "cost")), FlintBackend.ECharts),
                Is.EqualTo(Expect("Funnel Chart", "column", same)), "funnel");
            Assert.That(UnsupportedMessage(Layout("Network Graph", ("x", "city"), ("y", "revenue"), ("row", "cost")), FlintBackend.ECharts),
                Is.EqualTo(Expect("Network Graph", "row", same)), "network");
            Assert.That(UnsupportedMessage(Layout("Sankey Diagram", ("x", "city"), ("y", "revenue"), ("column", "cost")), FlintBackend.ECharts),
                Is.EqualTo(Expect("Sankey Diagram", "column", same)), "sankey");
            Assert.That(UnsupportedMessage(Layout("Calendar Heatmap", ("x", "city"), ("color", "revenue"), ("column", "cost")), FlintBackend.ECharts),
                Is.EqualTo(Expect("Calendar Heatmap", "column", "echarts facets it, but the faceted chart loses its calendar and color scale and does not render")), "calendar");
            Assert.That(UnsupportedMessage(Layout("Funnel Chart", ("y", "city"), ("size", "revenue"), ("column", new ChartEncoding { Aggregate = Aggregate.Count })), FlintBackend.ECharts),
                Is.EqualTo(Expect("Funnel Chart", "column", "echarts does not draw it, though it may still affect the output")), "a count facet keeps the generic text");
            Assert.That(UnsupportedMessage(Layout("Gauge Chart", ("size", "revenue"), ("row", "city")), FlintBackend.ECharts),
                Is.EqualTo(Expect("Gauge Chart", "row", "echarts does not draw it, though it may still affect the output")), "a template echarts does not facet");
        }
    }
}

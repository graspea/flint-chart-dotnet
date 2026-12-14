using System.Text.Json.Nodes;
using Graspea.Flint.CSharp;
using Graspea.Flint.CSharp.Tests.Support;
using Graspea.Flint.Serialization;

namespace Graspea.Flint.CSharp.Tests.Spec;

/// <summary>
/// The catalog checks of design §12.6.7: the validator rules that need no data, under their FLINT ids, with the validator's
/// severity for every target backend (<c>backend == null</c>) and the position of the offending node.
/// </summary>
public sealed class CatalogCheckTests
{
    internal static List<SpecIssue> Check(string json) => CatalogCheck.Run(new SpecDocument(JsonReader.Parse(json)));

    private static string Doc(string chartType, string encodings, string extra = "", string specExtra = "") =>
        $"{{{extra}\"chart_spec\":{{\"chartType\":\"{chartType}\",{specExtra}\"encodings\":{encodings}}}}}";

    private static string Describe(SpecIssue i) => $"{i.Id} {i.Code} {i.Severity} {i.Path} @{i.Start.Line}:{i.Start.Column}";

    // source: docs/validation-codes.md and the validator (ValidationRun.ResolveTemplate): unknown_chart_type is an Error at
    // the chartType value; the other template rules then do not run
    [Test]
    public void Run_UnknownChartType_IsFlint110AtTheChartType()
    {
        var issues = Check("{\"chart_spec\":{\"chartType\":\"Image Chart\",\"encodings\":{\"x\":\"a\"}}}");

        Assert.That(issues.Select(Describe), Is.EqualTo(new[] { "FLINT110 unknown_chart_type Error chart_spec.chartType @1:28" }));
        Assert.That(issues[0].Message, Does.EndWith("(unknown_chart_type)"));
        Assert.That(issues[0].End, Is.EqualTo(40));
    }

    // source: ValidationRun.UnsupportedChannel (a Warning when no backend's template declares the channel)
    [Test]
    public void Run_ChannelNoBackendDeclares_IsFlint111AtTheKey()
    {
        var issues = Check(Doc("Line Chart", "{\"x\":\"a\",\"y\":\"b\",\"goal\":\"c\"}"));

        Assert.That(issues.Select(Describe), Is.EqualTo(new[] { "FLINT111 unsupported_channel Warning chart_spec.encodings.goal @1:70" }));
    }

    // source: ValidationRun.UnsupportedChannel: a Line Chart has layout backends among its templates, which may still react to
    // the channel, so the text does not say it is ignored; the validator's no-backend message is the same
    [Test]
    public void Run_ChannelNoBackendDeclares_SaysNoBackendDrawsIt()
    {
        var json = Doc("Line Chart", "{\"x\":\"a\",\"y\":\"b\",\"goal\":\"c\"}");
        var text = "No backend's template of \"Line Chart\" declares \"goal\"; no backend draws it, though it may still affect the output.";
        Assert.That(Check(json).Single(i => i.Code == "unsupported_channel").Message, Does.Contain(text));
        Assert.That(ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues.Single(i => i.Code == "unsupported_channel").Message, Is.EqualTo(text));
    }

    // source: ValidationRun.UnsupportedChannel and ImageCharts.ReadsUndeclared (Image-Charts reads group with a field as the
    // series, and on a Pie or Donut Chart x without a color field and y without a size or theta field, though its template
    // does not declare them; flint-chart 1.0.1 src/image-charts/assemble.ts:205-210, :265-266), the same as the validator
    [TestCase("Line Chart", "{\"x\":\"a\",\"y\":\"b\",\"group\":\"c\"}", "")]
    [TestCase("Line Chart", "{\"x\":\"a\",\"y\":\"b\",\"group\":{\"type\":\"nominal\"}}", "chart_spec.encodings.group")]
    [TestCase("Pie Chart", "{\"x\":\"a\",\"y\":\"b\"}", "")]
    [TestCase("Pie Chart", "{\"color\":\"a\",\"x\":\"a\",\"size\":\"b\",\"y\":\"b\"}", "chart_spec.encodings.x chart_spec.encodings.y")]
    [TestCase("Donut Chart", "{\"color\":\"\",\"x\":\"a\",\"theta\":\"b\"}", "chart_spec.encodings.x")]
    [TestCase("Pie Chart", "{\"color\":\"a\",\"size\":\"b\",\"group\":\"a\"}", "chart_spec.encodings.group")]
    public void Run_ChannelImageChartsReads_IsNotFlint111(string chartType, string encodings, string expected)
    {
        var json = Doc(chartType, encodings);
        var core = Check(json).Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        var validator = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues.Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        Assert.That(string.Join(" ", core), Is.EqualTo(expected));
        Assert.That(string.Join(" ", validator), Is.EqualTo(expected));
    }

    // source: ValidationRun.UnsupportedChannel and Excel.ReadsUndeclared (Excel reads the color of a Grouped Bar Chart as the group
    // while no group is bound; flint-chart 1.0.1 src/core/static-series.ts:63-73). Another template declares color there, so the
    // core and the validator without a backend never report it; the Excel-only exemption is checked on the validator.
    [TestCase("{\"x\":\"a\",\"y\":\"b\",\"color\":\"c\"}", "")]
    [TestCase("{\"x\":\"a\",\"y\":\"b\",\"color\":\"c\",\"group\":null}", "")]
    [TestCase("{\"x\":\"a\",\"y\":\"b\",\"color\":\"c\",\"group\":\"d\"}", "chart_spec.encodings.color")]
    [TestCase("{\"x\":\"a\",\"y\":\"b\",\"color\":\"c\",\"group\":\"\"}", "chart_spec.encodings.color")]
    public void Run_ExcelGroupedBarColor_IsNotFlint111WithoutAGroup(string encodings, string expected)
    {
        var json = Doc("Grouped Bar Chart", encodings);
        var core = Check(json).Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        var excel = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate(FlintBackend.Excel).Issues.Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        Assert.That(string.Join(" ", excel), Is.EqualTo(expected));
        Assert.That(core, Is.Empty);
    }

    // source: ValidationRun.UnsupportedChannel and Excel.ReadsUndeclared (flint-chart 1.0.1 src/excel/assemble.ts: the
    // series group, :270-275; the dash field, :293; size and order on the XY path, a Line Chart only over quantitative x
    // and y, :294-295, :309-314, and from 1.2.1 over a temporal x (src/excel/assemble.ts:353-364); src/excel/templates/histogram.ts:19, :25, y without an x field), where no other backend's
    // template declares the channel; the core and the validator without a backend agree
    [TestCase("Bar Chart", "{\"x\":\"a\",\"y\":\"b\",\"strokeDash\":\"c\"}", "")]
    [TestCase("Bar Chart", "{\"x\":\"a\",\"y\":\"b\",\"strokeDash\":\"\"}", "chart_spec.encodings.strokeDash")]
    [TestCase("Line Chart", "{\"x\":\"a\",\"y\":\"b\",\"color\":\"c\",\"group\":{\"type\":\"nominal\"}}", "")]
    [TestCase("Bar Chart", "{\"x\":\"a\",\"y\":\"b\",\"color\":{\"field\":\"c\",\"aggregate\":\"sum\"},\"group\":{\"type\":\"nominal\"}}", "chart_spec.encodings.group")]
    [TestCase("Line Chart", "{\"x\":\"a\",\"y\":\"b\",\"order\":\"c\"}", "")]
    [TestCase("Line Chart", "{\"x\":{\"field\":\"a\",\"type\":\"nominal\"},\"y\":\"b\",\"order\":\"c\"}", "chart_spec.encodings.order")]
    [TestCase("Line Chart", "{\"x\":{\"field\":\"a\",\"type\":\"nominal\",\"aggregate\":\"sum\"},\"y\":\"b\",\"order\":\"c\"}", "")]
    [TestCase("Line Chart", "{\"x\":{\"field\":\"t\",\"type\":\"temporal\"},\"y\":\"b\",\"order\":\"c\"}", "")]
    [TestCase("Scatter Plot", "{\"x\":\"a\",\"y\":\"b\",\"order\":\"c\"}", "")]
    [TestCase("Connected Scatter Plot", "{\"x\":\"a\",\"y\":\"b\",\"order\":\"c\",\"size\":\"d\"}", "")]
    [TestCase("Histogram", "{\"y\":\"a\"}", "")]
    [TestCase("Histogram", "{\"x\":\"a\",\"y\":\"b\"}", "chart_spec.encodings.y")]
    public void Run_ChannelExcelReads_IsNotFlint111(string chartType, string encodings, string expected)
    {
        var json = Doc(chartType, encodings);
        var core = Check(json).Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        var validator = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues.Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        Assert.That(string.Join(" ", core), Is.EqualTo(expected));
        Assert.That(string.Join(" ", validator), Is.EqualTo(expected));
    }

    // source: ValidationRun.UnsupportedChannel and LayoutReads.ReadsUndeclared (flint-chart 1.2.1: a column or row field
    // facets the ECharts Pyramid Chart and Ranged Dot Plot, the Plotly Funnel Chart, Pyramid Chart, Ranged Dot Plot and Rose
    // Chart, src/echarts/assemble.ts:374-384, src/plotly/assemble.ts:360-374, and the Vega-Lite Ranged Dot Plot,
    // src/vegalite/templates/scatter.ts:323-328, not the ECharts Calendar Heatmap or Network Graph, src/echarts/facet.ts:353-359,
    // :424-428; group is the split of an ECharts or Plotly Pyramid Chart while color does not resolve and x and y do, a count
    // aggregate resolving, src/echarts/templates/pyramid.ts:30-35, src/plotly/templates/bar.ts:501-506,
    // src/core/resolve-semantics.ts:644-656), where no backend's template declares the channel; the core and the validator agree
    [TestCase("Ranged Dot Plot", "{\"x\":\"a\",\"y\":\"b\",\"column\":\"c\"}", "")]
    [TestCase("Ranged Dot Plot", "{\"x\":\"a\",\"y\":\"b\",\"row\":\"\"}", "chart_spec.encodings.row")]
    [TestCase("Funnel Chart", "{\"y\":\"a\",\"size\":\"b\",\"column\":\"c\"}", "")]
    [TestCase("Network Graph", "{\"x\":\"a\",\"y\":\"b\",\"column\":\"c\"}", "chart_spec.encodings.column")]
    [TestCase("Calendar Heatmap", "{\"x\":\"a\",\"color\":\"b\",\"row\":\"c\"}", "chart_spec.encodings.row")]
    [TestCase("Map", "{\"longitude\":\"a\",\"latitude\":\"b\",\"column\":\"c\"}", "chart_spec.encodings.column")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"group\":\"c\"}", "")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"color\":{\"type\":\"nominal\"},\"group\":\"c\"}", "")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"color\":\"d\",\"group\":\"c\"}", "chart_spec.encodings.group")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"color\":{\"aggregate\":\"count\"},\"group\":\"c\"}", "chart_spec.encodings.group")]
    [TestCase("Pyramid Chart", "{\"x\":{\"aggregate\":\"count\"},\"y\":\"b\",\"group\":\"c\"}", "")]
    [TestCase("Pyramid Chart", "{\"y\":\"b\",\"group\":\"c\"}", "chart_spec.encodings.group")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"column\":\"c\"}", "")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"row\":\"c\"}", "")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"group\":{\"aggregate\":\"count\"}}", "chart_spec.encodings.group")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"column\":{\"aggregate\":\"count\"}}", "chart_spec.encodings.column")]
    [TestCase("Pyramid Chart", "{\"x\":\"a\",\"y\":\"b\",\"group\":{\"field\":\"c\",\"aggregate\":\"count\"}}", "chart_spec.encodings.group")]
    [TestCase("Ranged Dot Plot", "{\"x\":\"a\",\"y\":\"b\",\"column\":{\"field\":\"c\",\"aggregate\":\"count\"}}", "chart_spec.encodings.column")]
    public void Run_ChannelLayoutReads_IsNotFlint111(string chartType, string encodings, string expected)
    {
        var json = Doc(chartType, encodings);
        var core = Check(json).Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        var validator = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues.Where(i => i.Code == "unsupported_channel").Select(i => i.Path);
        Assert.That(string.Join(" ", core), Is.EqualTo(expected));
        Assert.That(string.Join(" ", validator), Is.EqualTo(expected));
    }

    // source: ValidationRun.PropertyChecks and Accepts (normalizeChartProperties: a value equal to an option value, or a
    // label ignoring case and surrounding whitespace)
    [TestCase("\"wobbly\"", 1)]
    [TestCase("\"monotone\"", 0)]
    [TestCase("\" MONOTONE (SMOOTH) \"", 0)]
    public void Run_DiscreteValueOutsideTheOptions_IsFlint112(string value, int expected)
    {
        var issues = Check(Doc("Line Chart", "{\"x\":\"a\",\"y\":\"b\"}", specExtra: $"\"chartProperties\":{{\"interpolate\":{value}}},"));

        Assert.That(issues.Where(i => i.Id == "FLINT112").Select(Describe).ToList(), Has.Count.EqualTo(expected));
        if (expected == 1)
        {
            Assert.That(Describe(issues.Single()), Is.EqualTo("FLINT112 invalid_option_value Warning chart_spec.chartProperties.interpolate @1:74"));
        }
    }

    // source: flint-chart 1.2.1 src/core/normalize-properties.ts:63-65 (a value the def's accepts holds for is kept) with
    // isBoundaryFile (src/chart-types/boundaries.ts:63-80) for boundaries and isCustomMapStyle
    // (src/vegalite/templates/map-style.ts:55, :74, :78-84) for mapStyle, which only the Vega-Lite Map and Choropleth declare;
    // the same cases as the validator's ChartValidatorTests.Warnings_InvalidOptionValue_KeepsWhatAnAcceptsPredicateTakes, and
    // the core and the validator agree
    [TestCase("boundaries", "{\"url\":\"https://example.com/regions.json\"}", true)]
    [TestCase("boundaries", "{\"url\":\"\"}", false)]
    [TestCase("boundaries", "{\"url\":\"  \"}", false)]
    [TestCase("boundaries", "{\"url\":\"\\u00a0\\u2028\\ufeff\"}", false)]
    [TestCase("boundaries", "{\"url\":5}", false)]
    [TestCase("boundaries", "{\"url\":{\"coarse\":\"coarse.json\"}}", true)]
    [TestCase("boundaries", "{\"url\":{\"medium\":\"medium.json\"}}", true)]
    [TestCase("boundaries", "{\"url\":{\"coarse\":\"coarse.json\",\"medium\":\"medium.json\"}}", true)]
    [TestCase("boundaries", "{\"url\":{\"coarse\":\"coarse.json\",\"medium\":5}}", false)]
    [TestCase("boundaries", "{\"url\":{\"coarse\":\"coarse.json\",\"medium\":null}}", false)]
    [TestCase("boundaries", "{\"url\":{\"coarse\":\" \",\"medium\":\"medium.json\"}}", false)]
    [TestCase("boundaries", "{\"url\":{\"fine\":\"fine.json\"}}", false)]
    [TestCase("boundaries", "{\"url\":{}}", false)]
    [TestCase("boundaries", "{\"url\":[\"regions.json\"]}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"values\":{}}", false)]
    [TestCase("boundaries", "{\"values\":{\"type\":\"Topology\",\"objects\":{},\"arcs\":[]},\"feature\":\"countries\"}", true)]
    [TestCase("boundaries", "{\"values\":{}}", true)]
    [TestCase("boundaries", "{\"values\":[]}", false)]
    [TestCase("boundaries", "{\"values\":\"regions\"}", false)]
    [TestCase("boundaries", "{\"values\":null,\"url\":\"regions.json\"}", true)]
    [TestCase("boundaries", "{\"feature\":\"countries\"}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"feature\":null}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"feature\":5}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"feature\":\"\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"iso-numeric\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"iso3\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"iso2\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"fips\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"as-is\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"ISO3\"}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":\"state-codes\"}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"ids\":null}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"key\":\"name\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"key\":\" \"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"key\":\"\"}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"key\":null}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"key\":5}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"disputed\":\"lines\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"disputed\":null}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"disputed\":true}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":\"Regions of the sample\"}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":{\"text\":\"Regions of the sample\"}}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":{\"text\":\"\",\"href\":5}}", true)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":{}}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":{\"text\":5}}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":[]}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"attribution\":null}", false)]
    [TestCase("boundaries", "{\"url\":\"regions.json\",\"projection\":\"mercator\",\"note\":null}", true)]
    [TestCase("boundaries", "[]", false)]
    [TestCase("boundaries", "5", false)]
    [TestCase("mapStyle", "{\"base\":\"dark\",\"sea\":\"#000000\"}", true)]
    [TestCase("mapStyle", "{\"land\":\"#eeeeee\"}", true)]
    [TestCase("mapStyle", "{\"base\":\"minimal\"}", true)]
    [TestCase("mapStyle", "{\"sea\":\"#e0f0ff\",\"land\":\"#f6f6f4\",\"coast\":\"#999999\",\"border\":\"#ffffff\",\"noData\":\"#dddddd\",\"graticule\":\"#eeeeee\",\"disputed\":\"#888888\"}", true)]
    [TestCase("mapStyle", "{}", false)]
    [TestCase("mapStyle", "{\"sea\":\"  \"}", false)]
    [TestCase("mapStyle", "{\"sea\":\"\"}", false)]
    [TestCase("mapStyle", "{\"sea\":5}", false)]
    [TestCase("mapStyle", "{\"sea\":null}", false)]
    [TestCase("mapStyle", "{\"base\":\"nope\"}", false)]
    [TestCase("mapStyle", "{\"base\":\"Dark\"}", false)]
    [TestCase("mapStyle", "{\"base\":null}", false)]
    [TestCase("mapStyle", "{\"base\":\"dark\",\"water\":\"#000000\"}", false)]
    [TestCase("mapStyle", "{\"base\":\"dark\",\"sea\":\"#000000\",\"rim\":\"#111111\"}", false)]
    [TestCase("mapStyle", "[]", false)]
    [TestCase("mapStyle", "[\"dark\"]", false)]
    public void Run_ValueAnAcceptsPredicateTakes_IsNotFlint112(string key, string value, bool kept)
    {
        using (Assert.EnterMultipleScope())
        {
            foreach (var (chartType, encodings) in new[] { ("Map", "{\"longitude\":\"lon\",\"latitude\":\"lat\"}"), ("Choropleth", "{\"id\":\"country\",\"color\":\"revenue\"}") })
            {
                var json = Doc(chartType, encodings, specExtra: $"\"chartProperties\":{{\"{key}\":{value}}},");
                var core = Check(json).Where(i => i.Id == "FLINT112").Select(i => $"{i.Code} {i.Severity} {i.Path}").ToList();
                var validator = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues
                    .Where(i => i.Code == "invalid_option_value").Select(i => $"{i.Code} {i.Severity} {i.Path}").ToList();
                Assert.That(core, kept ? Is.Empty : Is.EqualTo(new[] { $"invalid_option_value Warning chart_spec.chartProperties.{key}" }), $"{chartType}, core");
                Assert.That(validator, Is.EqualTo(core), $"{chartType}, validator");
            }
        }
    }

    // source: flint-chart 1.2.1 src/vegalite/templates/map.ts:244-248 (projectionCenter accepts: an array of exactly two
    // finite numbers, |longitude| <= 180 and |latitude| <= 90); 1.1.1 has no accepts on it, so the predicate is applied to a
    // hand-built row; the same cases as the validator's ChartValidatorTests.Accepts_ProjectionCenter_KeepsAnyLongitudeLatitudePairInRange
    [TestCase("[15,0]", true)]
    [TestCase("[180,-90]", true)]
    [TestCase("[-180,90]", true)]
    [TestCase("[15.5,-0.5]", true)]
    [TestCase("[181,0]", false)]
    [TestCase("[-181,0]", false)]
    [TestCase("[0,91]", false)]
    [TestCase("[0,-90.5]", false)]
    [TestCase("[0,\"1\"]", false)]
    [TestCase("[0,0,0]", false)]
    [TestCase("[0]", false)]
    [TestCase("[]", false)]
    [TestCase("[null,0]", false)]
    [TestCase("[0,true]", false)]
    [TestCase("[1e400,0]", false)]
    [TestCase("[0,-1e400]", false)]
    [TestCase("{\"0\":15,\"1\":0,\"length\":2}", false)]
    [TestCase("\"15,0\"", false)]
    [TestCase("15", false)]
    [TestCase("null", false)]
    public void AcceptsKeeps_ProjectionCenter_KeepsAnyLongitudeLatitudePairInRange(string value, bool kept)
    {
        var withLabel = new CatalogPropertyRow("projectionCenter", CatalogPropertyKind.Discrete, null, null, null, null, "any [longitude, latitude] in degrees");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CatalogCheck.AcceptsKeeps(withLabel, JsonReader.Parse(value)), Is.EqualTo(kept), value);
            Assert.That(CatalogCheck.AcceptsKeeps(withLabel with { AcceptsLabel = null }, JsonReader.Parse(value)), Is.False, "a def without a predicate");
        }
    }

    // source: flint-chart 1.2.1 src/core/normalize-properties.ts:97 (", or <acceptsLabel>" after the options in the
    // invalid-option-value warning) and the acceptsLabel of the Vega-Lite Map boundaries in Catalog.g.cs; the validator's
    // message, as ValidationRun.PropertyChecks writes it
    [Test]
    public void Run_ValueAnAcceptsPredicateRejects_NamesWhatItAccepts()
    {
        var label = Catalog.ChartType("Map")!.Templates.Single(t => t.Backend == "vegalite").Property("boundaries")!.AcceptsLabel;
        var json = Doc("Map", "{\"longitude\":\"lon\",\"latitude\":\"lat\"}", specExtra: "\"chartProperties\":{\"boundaries\":{\"wrong\":1}},");

        Assert.That(label, Is.Not.Null.And.Not.Empty);
        Assert.That(Check(json).Single(i => i.Id == "FLINT112").Message,
            Is.EqualTo($"{{\"wrong\":1}} is not an option of \"boundaries\" on vegalite, or {label}; upstream drops it (invalid-option-value) and uses the default. (invalid_option_value)"));
    }

    // source: ValidationRun.SemanticTypeChecks (unknown_semantic_type, Warning)
    [Test]
    public void Run_UnregisteredSemanticType_IsFlint113()
    {
        var issues = Check(Doc("Line Chart", "{\"x\":\"a\",\"y\":\"b\"}", extra: "\"semantic_types\":{\"a\":\"Revenue\"},"));

        Assert.That(issues.Select(Describe), Is.EqualTo(new[] { "FLINT113 unknown_semantic_type Warning semantic_types.a @1:24" }));
    }

    // source: ValidationRun.ThemeChecks (unknown_theme_preset: an Error where the template is on Vega-Lite or Plotly,
    // which throw, an Info for a template neither has; the object form names its extends)
    [TestCase("Line Chart", "\"theme_spec\":\"neon\",", "FLINT114 unknown_theme_preset Error theme_spec @1:15")]
    [TestCase("Line Chart", "\"theme_spec\":{\"extends\":\"neon\"},", "FLINT114 unknown_theme_preset Error theme_spec.extends @1:26")]
    [TestCase("Line Chart", "\"theme_spec\":\"economist\",", null)]
    [TestCase("Line Chart", "\"theme_spec\":\"toString\",", null)]
    public void Run_UnknownThemePreset_IsFlint114(string chartType, string theme, string? expected)
    {
        var issues = Check(Doc(chartType, "{\"x\":\"a\",\"y\":\"b\"}", extra: theme));

        Assert.That(issues.Select(Describe), Is.EqualTo(expected is null ? Array.Empty<string>() : new[] { expected }));
    }

    // source: ValidationRun.ThemeChecks with a template that only ECharts and Chart.js have: no backend that applies
    // themes, so the unknown preset is an Info
    [Test]
    public void Run_UnknownThemePresetWhereNoBackendAppliesThemes_IsAnInfo()
    {
        var withoutTheme = Catalog.ChartTypes.First(c => c.Templates.All(t => !Catalog.BackendsApplyingTheme.Contains(t.Backend)));
        var encodings = string.Join(",", withoutTheme.Templates[0].Channels.Take(1).Select(c => $"\"{c}\":\"a\""));
        var issues = Check(Doc(withoutTheme.Name, $"{{{encodings}}}", extra: "\"theme_spec\":\"neon\","));

        Assert.That(issues.Where(i => i.Id == "FLINT114").Select(i => i.Severity), Is.EqualTo(new[] { SpecSeverity.Info }));
    }

    // source: ValidationRun.Run (missing_encodings), EncodingChecks (channel_null: an Error on the layout backends, an
    // Info on Excel, reported at the highest), SemanticTypeChecks (reserved_semantic_type for a bound field),
    // StaticSeries.Evaluate (the series rules in upstream's order, the first that holds) and UpdateChecks (update_null: an
    // Error on the layout backends, nothing on Excel and Image-Charts); FLINT115 only, since a null y is also an unbound
    // required channel
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":null}}", "FLINT115 missing_encodings Error chart_spec.encodings @1:53")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":null}}}", "FLINT115 channel_null Error chart_spec.encodings.y @1:66")]
    [TestCase("{\"semantic_types\":{\"a\":\"toString\"},\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}}", "FLINT115 reserved_semantic_type Error semantic_types.a @1:24")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":[\"a\",\"b\"],\"y\":[\"c\",\"d\"]}}}", "FLINT115 series_multiple_channels Error chart_spec.encodings.y @1:68")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":\"b\",\"color\":[\"c\",\"d\"]}}}", "FLINT115 series_channel_not_xy Error chart_spec.encodings.color @1:70")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":[\"b\"]}}}", "FLINT115 series_too_few Error chart_spec.encodings.y @1:62")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":[\"b\",{\"aggregate\":\"count\"}]}}}", "FLINT115 series_field_missing Error chart_spec.encodings.y @1:62")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":[\"b\",\"b\"]}}}", "FLINT115 series_duplicate_field Error chart_spec.encodings.y @1:62")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":[\"b\",{\"field\":\"c\",\"type\":\"nominal\"}]}}}", "FLINT115 series_nominal_entry Error chart_spec.encodings.y @1:62")]
    [TestCase("{\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":[\"b\",\"c\"],\"color\":\"d\"}}}", "FLINT115 series_color_bound Error chart_spec.encodings.color @1:76")]
    [TestCase("{\"updates\":[{},null],\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}}", "FLINT115 update_null Error updates[1] @1:16")]
    public void Run_ThrowClassRule_IsFlint115(string json, string expected)
    {
        Assert.That(Check(json).Where(i => i.Id == "FLINT115").Select(Describe), Is.EqualTo(new[] { expected }));
    }

    private const string BarEncodings = "\"chart_spec\":{\"chartType\":\"Bar Chart\",\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}";

    // source: ValidationRun.AnnotationOptionChecks and AnnotationOptions.Evaluate (invalid_annotation_option: an Error where
    // the template is on Vega-Lite, an Info on a template Vega-Lite does not have; the options' member, or the theme's
    // compile defaults where the options leave it out or null, which the typed model does not write) and
    // src/Graspea.Flint.Generators/README.md (FLINT115: a rule that makes the assemblers throw and needs no data)
    [TestCase("{\"options\":{\"notes\":[null]}," + BarEncodings + "}", "FLINT115 invalid_annotation_option Error options.notes[0] @1:22")]
    [TestCase("{\"theme_spec\":{\"compileDefaults\":{\"regions\":[null]}}," + BarEncodings + "}",
        "FLINT115 invalid_annotation_option Error theme_spec.compileDefaults.regions[0] @1:46")]
    [TestCase("{\"options\":{\"regions\":null},\"theme_spec\":{\"compileDefaults\":{\"regions\":[null]}}," + BarEncodings + "}",
        "FLINT115 invalid_annotation_option Error theme_spec.compileDefaults.regions[0] @1:73")]
    [TestCase("{\"options\":{\"regions\":[{\"text\":\"t\",\"x\":\"ab\",\"placement\":null}]}," + BarEncodings + "}",
        "FLINT115 invalid_annotation_option Error options.regions[0].x @1:40")]
    [TestCase("{\"options\":{\"enclosures\":[{\"targets\":[{\"select\":{\"where\":{\"city\":{\"in\":\"x\"}}}}]}]}," + BarEncodings + "}",
        "FLINT115 invalid_annotation_option Error options.enclosures[0].targets[0].select.where.city.in @1:72")]
    [TestCase("{\"options\":{\"referenceLabels\":[null]}," + BarEncodings + "}",
        "FLINT115 invalid_annotation_option Error options.referenceLabels[0] @1:32")]
    [TestCase("{\"options\":{\"notes\":[{}]},\"chart_spec\":{\"chartType\":\"Funnel Chart\",\"encodings\":{}}}",
        "FLINT115 invalid_annotation_option Info options.notes[0].key @1:22")]
    public void Run_AnnotationOptionVegaLiteThrowsOn_IsFlint115(string json, string expected)
    {
        Assert.That(Check(json).Where(i => i.Code == "invalid_annotation_option").Select(Describe), Is.EqualTo(new[] { expected }));
    }

    // source: design §12.10 (the core's codes equal the validator's data-independent codes with the same severity) over
    // every fault and non-fault form of AnnotationOptions.Evaluate, run as the corpus test runs the validator
    [TestCase("\"notes\":[null,{},{\"key\":null},{\"key\":{}},{\"key\":{\"a\":1}},{\"key\":{\"a\":1},\"text\":\"t\"},{\"key\":{\"a\":1},\"text\":null},{\"key\":{\"a\":1},\"text\":\"\"}]")]
    [TestCase("\"regions\":[null,{},{\"text\":\"t\",\"x\":\"ab\"},{\"text\":\"t\",\"x\":\"ab\",\"placement\":null},{\"text\":\"t\",\"x\":\"ab\",\"placement\":\"top\"},"
        + "{\"text\":\"t\",\"x\":\"ab\",\"placement\":\"bottom\"},{\"text\":\"t\",\"x\":\"ab\",\"y\":[1]},{\"text\":\"t\",\"x\":\"ab\",\"y\":\"\"},{\"text\":\"t\",\"x\":{\"length\":2}},"
        + "{\"text\":\"t\",\"x\":{\"length\":0}},{\"text\":\"\",\"x\":\"ab\"},{\"text\":\"t\",\"x\":[1,2]},{\"text\":\"t\",\"x\":5},{\"text\":\"t\",\"x\":\"ab\",\"y\":{\"length\":\"n\"}}]")]
    [TestCase("\"enclosures\":[null,{},{\"targets\":null},{\"targets\":\"a\"},{\"targets\":5},{\"targets\":{}},{\"targets\":[0,\"\",null,false,[],{}]},{\"targets\":[1]},"
        + "{\"targets\":[true]},{\"targets\":[\"s\"]},{\"targets\":[{\"select\":null}]},{\"targets\":[{\"select\":5}]},{\"targets\":[{\"select\":{}}]},"
        + "{\"targets\":[{\"select\":[]}]},{\"targets\":[{\"select\":{\"key\":null}}]},{\"targets\":[{\"select\":{\"key\":{\"a\":1}}}]},{\"targets\":[{\"select\":{\"key\":\"k\"}}]}]")]
    [TestCase("\"enclosures\":[{\"targets\":[{\"select\":{\"where\":null}}]},{\"targets\":[{\"select\":{\"where\":{\"city\":null}}}]},"
        + "{\"targets\":[{\"select\":{\"where\":{\"city\":5}}}]},{\"targets\":[{\"select\":{\"where\":{\"city\":{\"in\":\"x\"}}}}]},"
        + "{\"targets\":[{\"select\":{\"where\":{\"city\":{\"in\":null}}}}]},{\"targets\":[{\"select\":{\"where\":{\"city\":{\"in\":[\"x\"]}}}}]},"
        + "{\"targets\":[{\"select\":{\"where\":{\"city\":{}}}}]},{\"targets\":[{\"select\":{\"where\":{\"city\":{\"range\":null}}}}]},"
        + "{\"targets\":[{\"select\":{\"where\":{\"city\":{\"range\":[1,2]}}}}]},{\"targets\":[{\"select\":{\"where\":{\"city\":[]}}}]},"
        + "{\"targets\":[{\"select\":{\"where\":\"ab\"}}]},{\"targets\":[{\"select\":{\"where\":\"\"}}]},{\"targets\":[{\"select\":{\"where\":5}}]},"
        + "{\"targets\":[{\"select\":{\"where\":[{\"in\":[]}]}}]},{\"targets\":[{\"select\":{\"where\":{\"a\":{\"in\":[]},\"b\":null}}}]}]")]
    [TestCase("\"referenceLabels\":[null,{},{\"axis\":\"y\"},{\"axis\":\"x\",\"text\":\"t\"},{\"axis\":null}]")]
    public void Run_AnnotationOptionForms_EqualTheValidatorWithoutRows(string members)
    {
        foreach (var json in new[]
        {
            $"{{\"options\":{{{members}}},{BarEncodings}}}",
            $"{{\"theme_spec\":{{\"compileDefaults\":{{{members}}}}},{BarEncodings}}}",
            $"{{\"options\":{{}},\"theme_spec\":{{\"extends\":\"nyt\",\"compileDefaults\":{{{members}}}}},\"chart_spec\":{{\"chartType\":\"Funnel Chart\",\"encodings\":{{}}}}}}",
        })
        {
            var expected = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues
                .Where(i => i.Code == "invalid_annotation_option").Select(i => $"{i.Code} {i.Severity} {i.Path}").ToList();
            var actual = Check(json).Where(i => i.Code == "invalid_annotation_option").Select(i => $"{i.Code} {i.Severity} {i.Path}").ToList();

            Assert.That(expected, Is.Not.Empty, json);
            Assert.That(actual, Is.EqualTo(expected), json);
        }
    }

    // source: ValidationRun.PropertyChecks (unknown_chart_property unless a host-state key, continuous_out_of_range),
    // LiteralChecks (invalid_literal), RequiredChannelChecks (required_channel_missing) and CanvasChecks
    // (canvas_too_large), all Info
    [TestCase("\"chartProperties\":{\"glow\":true},", "FLINT116 unknown_chart_property Info chart_spec.chartProperties.glow")]
    [TestCase("\"chartProperties\":{\"sort\":true},", null)]
    [TestCase("\"chartProperties\":{\"cornerRadius\":99},", "FLINT116 continuous_out_of_range Info chart_spec.chartProperties.cornerRadius")]
    [TestCase("\"baseSize\":{\"width\":5000,\"height\":10},", "FLINT116 canvas_too_large Info chart_spec.baseSize")]
    public void Run_InfoRule_IsFlint116(string specExtra, string? expected)
    {
        var issues = Check(Doc("Bar Chart", "{\"x\":\"a\",\"y\":\"b\"}", specExtra: specExtra));

        Assert.That(issues.Select(i => $"{i.Id} {i.Code} {i.Severity} {i.Path}"), Is.EqualTo(expected is null ? Array.Empty<string>() : new[] { expected }));
    }

    // source: ValidationRun.PropertyChecks (the unknown_chart_property message, passed through and not "no effect": flint-chart 1.2.1 reads some undeclared keys)
    [Test]
    public void Run_UnknownChartProperty_SaysPassedThrough()
    {
        var issue = Check(Doc("Bar Chart", "{\"x\":\"a\",\"y\":\"b\"}", specExtra: "\"chartProperties\":{\"glow\":true},")).Single();

        Assert.That(issue.Message, Does.Contain("not declared by this backend's template; passed through"));
    }

    // source: generator/retired.json (flint-chart 1.0.0 retired includeZero_x of KPI Card on vegalite) and
    // ValidationRun.PropertyChecks (retired_member, Warning, in place of unknown_chart_property), as FLINT117
    [Test]
    public void Run_RetiredProperty_IsFlint117()
    {
        var json = Doc("KPI Card", "{\"metric\":\"a\",\"value\":\"b\"}", specExtra: "\"chartProperties\":{\"includeZero_x\":true},");
        var issues = Check(json);

        Assert.That(issues.Select(i => $"{i.Id} {i.Code} {i.Severity} {i.Path}"), Is.EqualTo(new[] { "FLINT117 retired_member Warning chart_spec.chartProperties.includeZero_x" }));
        Assert.That(issues[0].Message, Does.Contain("flint-chart 1.0.0"));
        var validator = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(json)).Validate().Issues.Where(i => i.Code == "retired_member");
        Assert.That(validator.Select(i => $"{i.Severity} {i.Path}"), Is.EqualTo(new[] { "Warning chart_spec.chartProperties.includeZero_x" }));
    }

    // source: ValidationRun.LiteralChecks (a literal outside the pinned union, on an encoding and in the options) and
    // RequiredChannelChecks (x and y when a template declares both)
    [Test]
    public void Run_InvalidLiteralsAndAMissingChannel_AreFlint116()
    {
        var json = "{\"options\":{\"continuousMarkCrossSection\":{\"x\":1,\"y\":1,\"seriesCountAxis\":\"diagonal\"}},"
            + "\"chart_spec\":{\"chartType\":\"Line Chart\",\"encodings\":{\"x\":{\"field\":\"a\",\"aggregate\":\"median\"}}}}";

        Assert.That(Check(json).Select(i => $"{i.Id} {i.Code} {i.Severity} {i.Path}"), Is.EqualTo(new[]
        {
            "FLINT116 invalid_literal Info chart_spec.encodings.x.aggregate",
            "FLINT116 invalid_literal Info options.continuousMarkCrossSection.seriesCountAxis",
            "FLINT116 required_channel_missing Info chart_spec.encodings.y",
        }));
    }

    // source: ValidationRun.AnnotationChecks (a negative divergingNeutral, and invalid_literal for a polarity or percentScale
    // outside the pinned union, in the annotation's declaration order), all Info
    [Test]
    public void Run_AnnotationValues_AreFlint116()
    {
        var json = "{\"semantic_types\":{\"b\":{\"semanticType\":\"Percentage\",\"percentScale\":\"basis-points\",\"polarity\":\"sideways\",\"divergingNeutral\":-1},"
            + "\"a\":{\"semanticType\":\"Percentage\",\"percentScale\":\"fraction\",\"polarity\":\"lower-is-better\",\"divergingNeutral\":0}},"
            + "\"chart_spec\":{\"chartType\":\"Bar Chart\",\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}}";

        Assert.That(Check(json).Select(Describe), Is.EqualTo(new[]
        {
            "FLINT116 negative_diverging_neutral Info semantic_types.b.divergingNeutral @1:124",
            "FLINT116 invalid_literal Info semantic_types.b.polarity @1:94",
            "FLINT116 invalid_literal Info semantic_types.b.percentScale @1:68",
        }));
    }

    // source: ValidationRun.AnnotationChecks (invalid_literal for a unitPlacement outside title, ticks and none), Info
    [Test]
    public void Run_UnitPlacement_IsFlint116()
    {
        var json = "{\"semantic_types\":{\"b\":{\"semanticType\":\"Amount\",\"unitPlacement\":\"zzz\"},"
            + "\"a\":{\"semanticType\":\"Amount\",\"unitPlacement\":\"ticks\"}},"
            + "\"chart_spec\":{\"chartType\":\"Bar Chart\",\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}}";

        Assert.That(Check(json).Select(i => $"{i.Id} {i.Code} {i.Severity} {i.Path}"), Is.EqualTo(new[]
        {
            "FLINT116 invalid_literal Info semantic_types.b.unitPlacement",
        }));
    }

    // source: design §12.6.7 (FLINT140, Info: unknown keys are passed through Extensions, at each key) and the tool's
    // findings (top-level and chart_spec keys)
    [Test]
    public void Run_UnknownKeys_AreFlint140AtEachKey()
    {
        var issues = Check("{\"annotations_spec\":{},\"chart_spec\":{\"chartType\":\"Line Chart\",\"zoom\":1,\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}}");

        Assert.That(issues.Select(Describe), Is.EqualTo(new[]
        {
            "FLINT140 unknown_key Info annotations_spec @1:2",
            "FLINT140 unknown_key Info chart_spec.zoom @1:63",
        }));
        Assert.That(issues[0].End, Is.EqualTo(19));

        // source: flint-chart 1.0.0 d.ts (interaction_spec; chart_spec label, source and chrome are modelled) and flint-chart
        // 1.2.1 src/core/types.ts:1491 (updates, modelled as ChartAssemblyInput.Updates)
        var modelled = Check("{\"interaction_spec\":{},\"updates\":[],\"chart_spec\":{\"chartType\":\"Line Chart\",\"label\":\"L\",\"source\":\"S\",\"chrome\":false,\"encodings\":{\"x\":\"a\",\"y\":\"b\"}}}");
        Assert.That(modelled.Where(i => i.Code == "unknown_key").Select(Describe), Is.Empty);
    }

    /// <summary>The validator codes the catalog checks mirror (design §12.6.7, FLINT110 to FLINT116).</summary>
    private static readonly HashSet<string> Mirrored = new(StringComparer.Ordinal)
    {
        "unknown_chart_type", "unsupported_channel", "invalid_option_value", "unknown_semantic_type", "unknown_theme_preset",
        "missing_encodings", "channel_null", "reserved_semantic_type", "series_multiple_channels", "series_channel_not_xy",
        "series_too_few", "series_field_missing", "series_duplicate_field", "series_color_bound", "series_nominal_entry",
        "unknown_chart_property", "continuous_out_of_range", "invalid_literal", "semantic_type_without_field", "canvas_too_large",
        "required_channel_missing", "retired_member", "update_null", "negative_diverging_neutral", "invalid_annotation_option",
    };

    // source: design §12.10 (catalog checks: over the fixtures and probe cases, the core's codes equal the validator's
    // data-independent codes with the same severity); the validator runs on a template without row metadata keys
    // (ChartTemplate.Validate with a dynamic row shape), which skips every rule that reads the rows
    [Test]
    [Category("Contract")]
    public void Run_EveryCorpusDocument_EqualsTheValidatorWithoutRows()
    {
        var failures = new List<string>();
        var codes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in SpecCorpus.Accepted)
        {
            var expected = ChartTemplate.Create<JsonObject>(FlintJson.Deserialize(c.Json)).Validate().Issues
                .Where(i => Mirrored.Contains(i.Code))
                .Select(i => $"{i.Code} {i.Severity} {i.Path}")
                .Order(StringComparer.Ordinal)
                .ToList();
            var actual = Check(c.Json).Where(i => Mirrored.Contains(i.Code))
                .Select(i => $"{i.Code} {i.Severity} {i.Path}")
                .Order(StringComparer.Ordinal)
                .ToList();
            codes.UnionWith(expected.Select(e => e.Split(' ')[0]));
            if (!expected.SequenceEqual(actual))
            {
                failures.Add($"{c.Id}: expected [{string.Join("; ", expected)}], got [{string.Join("; ", actual)}]");
            }
        }

        Assert.That(SpecCorpus.Accepted, Has.Count.GreaterThan(900));
        // The corpus reaches every mirrored code except canvas_too_large and retired_member (unit tests above) and
        // semantic_type_without_field, which the validator skips without row keys.
        Assert.That(codes, Is.EquivalentTo(Mirrored.Except(["canvas_too_large", "retired_member", "semantic_type_without_field"])));
        Assert.That(failures, Is.Empty, string.Join("\n", failures.Take(20)));
    }
}

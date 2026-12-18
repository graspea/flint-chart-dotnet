using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Graspea.Flint.Serialization;
using Graspea.Flint.Tests.Support;

namespace Graspea.Flint.Tests.Model;

// D: = the flint-chart 1.0.0 d.ts, dist/types-B9fiOPP4.d.ts.
public sealed class CoreUnionConverterTests
{
    // source: D:2168-2172 (ChartChrome = false | {header?, footer?, logos?})
    [Test]
    public void ChartChrome_FalseAndObject_RoundTrip()
    {
        Assert.That(JsonSerializer.Serialize(ChartChrome.None), Is.EqualTo("false"));
        Assert.That(JsonSerializer.Deserialize<ChartChrome>("false")!.IsNone, Is.True);
        var parts = new ChartChrome { Header = false, Logos = true };
        Assert.That(JsonSerializer.Serialize(parts), Is.EqualTo("""{"header":false,"logos":true}"""));
        var read = JsonSerializer.Deserialize<ChartChrome>("""{"footer":false}""")!;
        Assert.That((read.IsNone, read.Header, read.Footer, read.Logos), Is.EqualTo((false, (bool?)null, (bool?)false, (bool?)null)));
    }

    // source: D:4831-4835 (source?: string | {text: string; href?: string})
    [Test]
    public void ChartSource_TextAndObject_RoundTrip()
    {
        ChartSource text = "Survey of 2024";
        Assert.That(JsonSerializer.Serialize(text), Is.EqualTo("\"Survey of 2024\""));
        var linked = new ChartSource { Text = "Open data", Href = "https://example.com/data" };
        Assert.That(JsonSerializer.Serialize(linked), Is.EqualTo("""{"text":"Open data","href":"https://example.com/data"}"""));
        var read = JsonSerializer.Deserialize<ChartSource>("""{"text":"Open data"}""")!;
        Assert.That((read.Text, read.Href), Is.EqualTo(("Open data", (string?)null)));
        Assert.That(JsonSerializer.Serialize(read), Is.EqualTo("""{"text":"Open data"}"""), "the object form stays an object");
        Assert.That(JsonSerializer.Deserialize<ChartSource>("\"Survey\"")!.Text, Is.EqualTo("Survey"));
    }

    // source: D:3644 (title?: string | null: a name in place of the field's, null prints none, absent keeps the field's)
    [Test]
    public void ChannelTitle_TextAndNone_RoundTrip()
    {
        ChannelTitle named = "Revenue";
        Assert.That(JsonSerializer.Serialize(named), Is.EqualTo("\"Revenue\""));
        Assert.That(JsonSerializer.Serialize(ChannelTitle.None), Is.EqualTo("null"));
        Assert.That(JsonSerializer.Deserialize<ChannelTitle>("\"Revenue\"")!.Text, Is.EqualTo("Revenue"));
        var none = JsonSerializer.Deserialize<ChannelTitle>("null");
        Assert.That(none, Is.Not.Null);
        Assert.That(none!.Text, Is.Null);
    }

    // source: flint-chart 1.2.2 src/core/types.ts (bins?: number | 'auto')
    [Test]
    public void ColorBins_CountAndAuto_RoundTrip()
    {
        Assert.That(JsonSerializer.Serialize((ColorBins)"auto"), Is.EqualTo("\"auto\""));
        Assert.That(JsonSerializer.Serialize((ColorBins)5), Is.EqualTo("5"));
        var count = JsonSerializer.Deserialize<ColorBins>("5")!;
        Assert.That((count.Keyword, count.Count), Is.EqualTo(((string?)null, (double?)5)));
        var auto = JsonSerializer.Deserialize<ColorBins>("\"auto\"")!;
        Assert.That((auto.Keyword, auto.Count), Is.EqualTo(("auto", (double?)null)));
    }

    // source: design §5.1 (a value of another shape is malformed input: JsonException)
    [TestCase("true")]
    [TestCase("{}")]
    public void ColorBins_OtherShapes_ThrowJsonException(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ColorBins>(json));

    // source: flint-chart 1.0.1 src/core/types.ts:58-62 (scheme?: string | string[])
    [Test]
    public void ColorScheme_NameAndStops_RoundTrip()
    {
        const string name = """{"scheme":"viridis"}""";
        const string stops = """{"scheme":["#c0392b","#f2f2f2","#2e75b6"]}""";
        var named = JsonSerializer.Deserialize<ChartEncoding>(name)!;
        Assert.That((named.ColorScheme!.Name, named.ColorScheme.Stops), Is.EqualTo(("viridis", (string[]?)null)));
        Assert.That(JsonSerializer.Serialize(named), Is.EqualTo(name));
        var listed = JsonSerializer.Deserialize<ChartEncoding>(stops)!;
        Assert.That(listed.ColorScheme!.Name, Is.Null);
        Assert.That(listed.ColorScheme.Stops, Is.EqualTo(new[] { "#c0392b", "#f2f2f2", "#2e75b6" }));
        Assert.That(JsonSerializer.Serialize(listed), Is.EqualTo(stops));
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<ChartEncoding>("""{"scheme":[]}""")), Is.EqualTo("""{"scheme":[]}"""));
    }

    // source: ChannelTitle tests pattern above; color-controls.ts:64-65
    [Test]
    public void ChartEncoding_ColorScheme_KeepsAbsentNameAndStops()
    {
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { Field = "a" }), Is.EqualTo("""{"field":"a"}"""));
        Assert.That(JsonSerializer.Deserialize<ChartEncoding>("""{"field":"a"}""")!.ColorScheme, Is.Null);
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { ColorScheme = "blues" }), Is.EqualTo("""{"scheme":"blues"}"""));
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { ColorScheme = new[] { "#000", "#fff" } }), Is.EqualTo("""{"scheme":["#000","#fff"]}"""));
        Assert.That(((ColorScheme)"blues").ToString(), Is.EqualTo("blues"));
        Assert.That(((ColorScheme)new[] { "#000", "#fff" }).ToString(), Is.EqualTo("#000, #fff"));
    }

    // source: types.ts:58-62; the deprecated string bridge of ChartEncoding.ColorScheme (docs/deprecations.md, FLINT0002)
    [Test]
    public void ChartEncoding_SchemeBridge_ReadsNameAndIsNeverWritten()
    {
#pragma warning disable FLINT0002
        var encoding = new ChartEncoding { Scheme = "blues" };
        Assert.That(JsonSerializer.Serialize(encoding), Is.EqualTo("""{"scheme":"blues"}"""));
        Assert.That(encoding.ColorScheme!.Name, Is.EqualTo("blues"));
        Assert.That(encoding.Scheme, Is.EqualTo("blues"));
        encoding.ColorScheme = new[] { "#000", "#fff" };
        Assert.That(encoding.Scheme, Is.Null);
        encoding.Scheme = null;
        Assert.That(encoding.ColorScheme, Is.Null);
        Assert.That(JsonSerializer.Serialize(encoding), Is.EqualTo("{}"));
#pragma warning restore FLINT0002
    }

    // source: flint-chart 1.2.2 src/core/types.ts:74 (bins?: number | 'auto'); docs/deprecations.md FLINT0002
    [Test]
    public void ChartEncoding_BinsBridge_ReadsCountAndIsNeverWritten()
    {
#pragma warning disable FLINT0002
        var encoding = new ChartEncoding { Bins = 5 };
        Assert.That(JsonSerializer.Serialize(encoding), Is.EqualTo("""{"bins":5}"""));
        Assert.That(encoding.BinsValue!.Count, Is.EqualTo(5));
        encoding.BinsValue = "auto";
        Assert.That(encoding.Bins, Is.Null);
        Assert.That(JsonSerializer.Serialize(encoding), Is.EqualTo("""{"bins":"auto"}"""));
        encoding.Bins = null;
        Assert.That(encoding.BinsValue, Is.Null);
        Assert.That(JsonSerializer.Serialize(encoding), Is.EqualTo("{}"));
#pragma warning restore FLINT0002
    }

    // source: System.Text.Json (an ignored property claims its CLR name unless it has an explicit name)
    [Test]
    public void ChartEncoding_UnknownBinsKey_StaysInExtensions()
    {
        const string json = """{"bins":5,"Bins":7}""";
        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
        var read = JsonSerializer.Deserialize<ChartEncoding>(json, options)!;
        Assert.That(read.BinsValue!.Count, Is.EqualTo(5));
        Assert.That(read.Extensions!["Bins"].GetDouble(), Is.EqualTo(7));
        JsonAssert.Equal(json, JsonSerializer.Serialize(read, options));

        const string document = """{"data":{"values":[]},"chart_spec":{"chartType":"Bar Chart","encodings":{"color":{"field":"b","bins":5,"Bins":7}}}}""";
        JsonAssert.Equal(document, FlintJson.Serialize(FlintJson.Deserialize(document)!));
    }

    // source: System.Text.Json (an ignored property claims its CLR name unless it has an explicit name); ChartEncoding.Bins, the same fix
    [Test]
    public void ChartEncoding_UnknownSchemeKey_StaysInExtensions()
    {
        const string json = """{"scheme":"blues","Scheme":"x"}""";
        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
        var read = JsonSerializer.Deserialize<ChartEncoding>(json, options)!;
        Assert.That(read.ColorScheme!.Name, Is.EqualTo("blues"));
        Assert.That(read.Extensions!["Scheme"].GetString(), Is.EqualTo("x"));
        JsonAssert.Equal(json, JsonSerializer.Serialize(read, options));

        const string document = """{"data":{"values":[]},"chart_spec":{"chartType":"Bar Chart","encodings":{"color":{"field":"b","scheme":"blues","Scheme":"x"}}}}""";
        JsonAssert.Equal(document, FlintJson.Serialize(FlintJson.Deserialize(document)!));
    }

    // source: flint-chart 1.2.2 src/core/types.ts:86 (axis?: boolean), :88 (labels?: boolean)
    [Test]
    public void ChartEncoding_AxisAndLabels_RoundTrip()
    {
        const string json = """{"field":"a","axis":false,"labels":false}""";
        var read = JsonSerializer.Deserialize<ChartEncoding>(json)!;
        Assert.That((read.Axis, read.Labels), Is.EqualTo(((bool?)false, (bool?)false)));
        Assert.That(read.Extensions, Is.Null);
        JsonAssert.Equal(json, JsonSerializer.Serialize(read));
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { Field = "a" }), Is.EqualTo("""{"field":"a"}"""));
    }

    // source: D:3644 and design §5.2 (absent members are omitted): an unset title is omitted, ChannelTitle.None is written
    // as null, and both read back as they were
    [Test]
    public void ChartEncoding_Title_KeepsAbsentNullAndText()
    {
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { Field = "a" }), Is.EqualTo("""{"field":"a"}"""));
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { Field = "a", Title = ChannelTitle.None }), Is.EqualTo("""{"field":"a","title":null}"""));
        Assert.That(JsonSerializer.Serialize(new ChartEncoding { Field = "a", Title = "A" }), Is.EqualTo("""{"field":"a","title":"A"}"""));
        Assert.That(JsonSerializer.Deserialize<ChartEncoding>("""{"field":"a"}""")!.Title, Is.Null);
        var none = JsonSerializer.Deserialize<ChartEncoding>("""{"field":"a","title":null}""")!;
        Assert.That(none.Title?.Text, Is.Null);
        Assert.That(none.Title, Is.Not.Null);
        Assert.That(JsonSerializer.Serialize(none), Is.EqualTo("""{"field":"a","title":null}"""));
    }

    // source: D:3228-3231 and D:3239-3246 (assistedTargeting?: boolean | AssistedTargetingOptions; AssistedTargetingOptions
    // extends TargetFeedbackOptions {indicator?, details?} with maxDistance?)
    [Test]
    public void AssistedTargeting_BooleanAndObject_RoundTrip()
    {
        AssistedTargeting off = false;
        Assert.That(JsonSerializer.Serialize(off), Is.EqualTo("false"));
        Assert.That(off.Enabled, Is.False);
        var tuned = new AssistedTargeting { MaxDistance = 24, Indicator = true, Details = new TargetDetails { Fields = ["region"], MaxRows = 3 } };
        JsonAssert.Equal("""{"details":{"fields":["region"],"maxRows":3},"indicator":true,"maxDistance":24}""", JsonSerializer.Serialize(tuned));
        var read = JsonSerializer.Deserialize<AssistedTargeting>("""{"details":true}""")!;
        Assert.That((read.Enabled, read.Details?.Enabled), Is.EqualTo(((bool?)null, (bool?)true)));
        Assert.That(JsonSerializer.Deserialize<AssistedTargeting>("true")!.Enabled, Is.True);
    }

    // source: D:3220-3227 (details?: boolean | TargetDetailsOptions {fields?: readonly string[]; maxRows?: number})
    [Test]
    public void TargetDetails_BooleanAndObject_RoundTrip()
    {
        TargetDetails on = true;
        Assert.That(JsonSerializer.Serialize(on), Is.EqualTo("true"));
        var read = JsonSerializer.Deserialize<TargetDetails>("""{"maxRows":2}""")!;
        Assert.That((read.Enabled, read.MaxRows, read.Fields), Is.EqualTo(((bool?)null, (double?)2, (string[]?)null)));
    }

    // source: D:2842-2849 (SemanticAnnotation.polarity?: 'higher-is-better' | 'lower-is-better') and design §4.1 (string-backed,
    // unknown values written verbatim)
    [Test]
    public void Polarity_IsWrittenAsItsWireString()
    {
        Assert.That(JsonSerializer.Serialize(Polarity.LowerIsBetter), Is.EqualTo("\"lower-is-better\""));
        Assert.That(JsonSerializer.Deserialize<Polarity>("\"higher-is-better\""), Is.EqualTo(Polarity.HigherIsBetter));
        Assert.That(JsonSerializer.Deserialize<Polarity>("\"sideways\"").Name, Is.EqualTo("sideways"));
    }

    // source: flint-chart 1.1.1 d.ts SemanticAnnotation.percentScale ('fraction' | 'percent'), string-backed like Polarity
    // (design §4.1: unknown values written verbatim); the pinned 1.0.1 has no constants, so the values are built by name
    [Test]
    public void PercentScale_IsWrittenAsItsWireString()
    {
        Assert.That(JsonSerializer.Serialize(new PercentScale("fraction")), Is.EqualTo("\"fraction\""));
        Assert.That(JsonSerializer.Deserialize<PercentScale>("\"percent\""), Is.EqualTo(new PercentScale("percent")));
        Assert.That(JsonSerializer.Deserialize<PercentScale>("\"basis-points\"").Name, Is.EqualTo("basis-points"));
        Assert.That(JsonSerializer.Deserialize<PercentScale?>("null"), Is.Null);
    }

    // source: flint-chart 1.2.2 src/core/field-semantics.ts:103 (divergingNeutral?: number | false) and
    // src/core/resolve-semantics.ts:737-739 (a number >= 0 is the half-width; null, like false, is a break, since only
    // `=== undefined` means unset); the maintainer's decision (DivergingNeutral: implicit from double, Break written as false,
    // null read as Break, a negative number kept)
    [Test]
    public void DivergingNeutral_NumberAndBreak_RoundTrip()
    {
        DivergingNeutral band = 0.1;
        Assert.That((band.Width, band.IsBreak), Is.EqualTo(((double?)0.1, false)));
        Assert.That(JsonSerializer.Serialize(band), Is.EqualTo("0.1"));
        Assert.That(JsonSerializer.Serialize(DivergingNeutral.Break), Is.EqualTo("false"));
        Assert.That((DivergingNeutral.Break.Width, DivergingNeutral.Break.IsBreak), Is.EqualTo(((double?)null, true)));
        Assert.That(JsonSerializer.Deserialize<DivergingNeutral>("false")!.IsBreak, Is.True);
        var fromNull = JsonSerializer.Deserialize<DivergingNeutral>("null");
        Assert.That(fromNull, Is.Not.Null);
        Assert.That(fromNull!.IsBreak, Is.True);
        Assert.That(JsonSerializer.Serialize(fromNull), Is.EqualTo("false"));
        Assert.That(JsonSerializer.Deserialize<DivergingNeutral>("0")!.Width, Is.EqualTo(0));
        Assert.That(JsonSerializer.Deserialize<DivergingNeutral>("-0.5")!.Width, Is.EqualTo(-0.5));
        Assert.That(((DivergingNeutral)(-2)).Width, Is.EqualTo(-2), "a negative width is kept; the validator reports it");
        Assert.That((band.ToString(), DivergingNeutral.Break.ToString()), Is.EqualTo(("0.1", "false")));
    }

    // source: flint-chart 1.2.0 src/core/field-semantics.ts UnitPlacement ('title' | 'ticks' | 'none'), string-backed like
    // PercentScale (design §4.1: unknown values written verbatim); the pinned 1.1.1 has no constants, so the values are built by name
    [Test]
    public void UnitPlacement_IsWrittenAsItsWireString()
    {
        Assert.That(JsonSerializer.Serialize(new UnitPlacement("ticks")), Is.EqualTo("\"ticks\""));
        Assert.That(JsonSerializer.Deserialize<UnitPlacement>("\"none\""), Is.EqualTo(new UnitPlacement("none")));
        Assert.That(JsonSerializer.Deserialize<UnitPlacement>("\"axis\"").Name, Is.EqualTo("axis"));
        Assert.That(JsonSerializer.Deserialize<UnitPlacement?>("null"), Is.Null);
    }

    // source: design §5.2 (unknown keys round-trip through Extensions and are written last)
    [Test]
    public void ObjectForms_UnknownKeys_RoundTripAfterKnownMembers()
    {
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<ChartChrome>("""{"future":1,"header":true}""")), Is.EqualTo("""{"header":true,"future":1}"""));
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<ChartSource>("""{"future":1,"text":"t"}""")), Is.EqualTo("""{"text":"t","future":1}"""));
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<AssistedTargeting>("""{"future":1,"indicator":false}""")), Is.EqualTo("""{"indicator":false,"future":1}"""));
        Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<TargetDetails>("""{"future":1,"maxRows":1}""")), Is.EqualTo("""{"maxRows":1,"future":1}"""));
    }

    // source: design §5.1 (host-options guarantee; converters ignore the caller's options)
    [Test]
    public void Serialize_UnderHostileOptions_WritesTheSameDocument()
    {
        object[] values =
        [
            ChartChrome.None, new ChartChrome { Footer = false }, (ChartSource)"s", new ChartSource { Text = "t", Href = "h" },
            (ChannelTitle)"Revenue", ChannelTitle.None, (AssistedTargeting)true, new AssistedTargeting { MaxDistance = 8, Details = false },
            new TargetDetails { Fields = ["a"], MaxRows = 1 }, Polarity.HigherIsBetter, new PercentScale("fraction"), new UnitPlacement("title"),
            (ColorScheme)"viridis", (ColorScheme)new[] { "#000", "#fff" }, (DivergingNeutral)0.25, DivergingNeutral.Break,
        ];
        foreach (var value in values)
        {
            Assert.That(JsonSerializer.Serialize(value, value.GetType(), HostileOptions.Create()), Is.EqualTo(JsonSerializer.Serialize(value, value.GetType())));
        }
    }

    // source: design §5.1 (a value of another shape is malformed input: JsonException); D:2168 (chrome is false or an
    // object, never true), D:4831 (the object form of source requires text); flint-chart 1.1.1
    // src/core/field-semantics.ts:103 (divergingNeutral is a number or false, never true, a string or an object)
    [TestCase(typeof(ChartChrome), "true")]
    [TestCase(typeof(ChartChrome), "\"none\"")]
    [TestCase(typeof(ChartSource), "1")]
    [TestCase(typeof(ChartSource), """{"href":"h"}""")]
    [TestCase(typeof(ChannelTitle), "1")]
    [TestCase(typeof(ColorScheme), "1")]
    [TestCase(typeof(ColorScheme), "[1]")]
    [TestCase(typeof(ColorScheme), """["a",null]""")]
    [TestCase(typeof(ColorScheme), "{}")]
    [TestCase(typeof(AssistedTargeting), "\"off\"")]
    [TestCase(typeof(TargetDetails), "[]")]
    [TestCase(typeof(DivergingNeutral), "true")]
    [TestCase(typeof(DivergingNeutral), "\"0.1\"")]
    [TestCase(typeof(DivergingNeutral), "{}")]
    [TestCase(typeof(DivergingNeutral), "[0.1]")]
    public void Deserialize_OtherShapes_ThrowJsonException(Type type, string json)
    {
        Assert.That((Action)(() => JsonSerializer.Deserialize(json, type)), Throws.InstanceOf<JsonException>());
    }
}

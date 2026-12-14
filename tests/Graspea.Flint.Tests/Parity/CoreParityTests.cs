using System.Text.Json;
using System.Text.Json.Nodes;
using Graspea.Flint.Serialization;
using Graspea.Flint.Theming;
using Graspea.Flint.Tests.Support;

namespace Graspea.Flint.Tests.Parity;

/// <summary>
/// The hand-written core against the committed IR (design §10.3, §10.4 test 15): every member of the core types has a
/// property with the same wire name, written when set and omitted when unset exactly where the IR makes it optional,
/// with the JSON kind the IR type implies. Red whenever the IR gains, loses or retypes a core member (§9.3).
/// </summary>
public sealed class CoreParityTests
{
    private static readonly JsonArray Rows = [new JsonObject { ["month"] = "2024-01", ["revenue"] = 10 }];

    /// <summary>One wire form of a core type: the IR shape it must match and two instances, with only the required members
    /// set and with every member set.</summary>
    public sealed record Form(string Name, Func<JsonNode, JsonNode> IrShape, Func<JsonNode> Minimal, Func<JsonNode> Full);

    private static JsonNode Type(JsonNode types, string name) => types[name]!;

    private static JsonNode UnionMember(JsonNode types, string name, int index) => types[name]!["members"]![index]!;

    private static JsonNode Wire(ChartAssemblyInput input) => FlintJson.SerializeToNode(input);

    private static ChartAssemblyInput Input(ChartSpec? spec = null, ChartData? data = null) => new()
    {
        Data = data ?? ChartData.FromJson(Rows.DeepClone().AsArray()),
        ChartSpec = spec ?? new ChartSpec { ChartType = ChartType.LineChart },
    };

    private static ChartSpec FullSpec() => new()
    {
        ChartType = ChartType.LineChart,
        Title = "t",
        Subtitle = "s",
        Encodings = { ["x"] = "month" },
        BaseSize = new ChartSize(400, 300),
        CanvasSize = new ChartSize(800, 600),
        ChartProperties = new() { ["interpolate"] = "monotone" },
        Label = "Figure 2",
        Source = "Survey",
        Chrome = ChartChrome.None,
    };

    private static ChartEncoding FullEncoding() => new()
    {
        Field = "revenue",
        Type = EncodingType.Quantitative,
        Aggregate = Aggregate.Sum,
        SortOrder = SortOrder.Descending,
        SortBy = "y",
        ColorScheme = new[] { "#c0392b", "#2e75b6" },
        Title = "Revenue",
        Reverse = true,
        Mid = 0,
        Domain = [-10, 10],
        BinsValue = 5,
        Colors = new() { ["Win"] = "#2a9d8f" },
        Axis = false,
        Labels = false,
    };

    private static JsonNode InEncoding(ChartEncoding e)
    {
        var spec = new ChartSpec { ChartType = ChartType.LineChart, Encodings = { ["y"] = e } };
        return Wire(Input(spec))["chart_spec"]!["encodings"]!["y"]!;
    }

    private static JsonNode InAnnotation(SemanticAnnotation a)
    {
        var input = Input();
        input.SemanticTypes = new() { ["revenue"] = a };
        return Wire(input)["semantic_types"]!["revenue"]!;
    }

    private static JsonNode InSpec(ChartChrome chrome)
    {
        var spec = new ChartSpec { ChartType = ChartType.LineChart, Chrome = chrome };
        return Wire(Input(spec))["chart_spec"]!["chrome"]!;
    }

    private static JsonNode InSource(ChartSource source)
    {
        var spec = new ChartSpec { ChartType = ChartType.LineChart, Source = source };
        return Wire(Input(spec))["chart_spec"]!["source"]!;
    }

    private static JsonNode InTargeting(AssistedTargeting targeting)
    {
        var input = Input();
        input.InteractionSpec = new InteractionSpec { Interactions = [], AssistedTargeting = targeting };
        return Wire(input)["interaction_spec"]!["assistedTargeting"]!;
    }

    private static JsonNode InCrossSection(ContinuousMarkCrossSection c)
    {
        var input = Input();
        input.Options = new AssembleOptions { ContinuousMarkCrossSection = c };
        return Wire(input)["options"]!["continuousMarkCrossSection"]!;
    }

    private static JsonNode InOptions(AssembleOptions options, string member)
    {
        var input = Input();
        input.Options = options;
        return Wire(input)["options"]![member]!;
    }

    private static JsonNode InThemeAxis(AxisEnds ends)
    {
        var input = Input();
        input.ThemeSpec = new ThemeSpec { Structure = new() { Axis = new() { Measure = new() { Ends = ends } } } };
        return Wire(input)["theme_spec"]!["structure"]!["axis"]!["measure"]!["ends"]!;
    }

    private static JsonNode InThemeLegend(LegendSwatchSpec swatch)
    {
        var input = Input();
        input.ThemeSpec = new ThemeSpec { Legend = new() { SwatchValue = swatch } };
        return Wire(input)["theme_spec"]!["legend"]!["swatch"]!;
    }

    private static JsonNode InDefaults(InteractionDefaults defaults)
    {
        var input = Input();
        input.InteractionSpec = new InteractionSpec { Interactions = [], Defaults = defaults };
        return Wire(input)["interaction_spec"]!["defaults"]!;
    }

    /// <summary>The type of a member of a named IR type, such as <c>AssembleOptions.sparseFill</c>.</summary>
    private static JsonNode MemberType(JsonNode types, string type, string member) =>
        types[type]!["props"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == member)!["type"]!;

    public static IEnumerable<TestCaseData> Forms()
    {
        Form[] forms =
        [
            new("ChartAssemblyInput", t => Type(t, "ChartAssemblyInput"), () => Wire(Input()), () =>
            {
                var input = Input(FullSpec());
                input.SemanticTypes = new() { ["revenue"] = SemanticType.Amount };
                input.ThemeSpec = ThemePreset.Economist;
                input.Options = new AssembleOptions();
                input.FieldDisplayNames = new() { ["revenue"] = "Revenue" };
                input.InteractionSpec = new InteractionSpec { Interactions = [] };
                input.Updates = [new ChartUpdate { Id = "note", Ops = [] }];
                return Wire(input);
            }),
            new("ChartSpec", t => Type(t, "ChartSpec"), () => Wire(Input())["chart_spec"]!, () => Wire(Input(FullSpec()))["chart_spec"]!),
            new("ChartEncoding", t => Type(t, "ChartEncoding"), () => InEncoding(new ChartEncoding()), () => InEncoding(FullEncoding())),
            new("SemanticAnnotation", t => Type(t, "SemanticAnnotation"), () => InAnnotation(SemanticType.Percentage), () => InAnnotation(new SemanticAnnotation
            {
                Type = SemanticType.Percentage,
                IntrinsicDomain = [0, 100],
                Unit = "%",
                DivergingMidpoint = 50,
                SortOrder = ["low", "high"],
                Colors = new() { ["low"] = "#0793AB" },
                Polarity = Polarity.LowerIsBetter,
                DivergingNeutral = 5,
                PercentScale = PercentScale.Percent,
                UnitPlacement = UnitPlacement.Ticks,
            })),
            new("DivergingNeutral (number)", t => MemberType(t, "SemanticAnnotation", "divergingNeutral")["members"]![0]!,
                () => InAnnotation(new SemanticAnnotation { Type = SemanticType.Correlation, DivergingNeutral = 0.1 })["divergingNeutral"]!,
                () => InAnnotation(new SemanticAnnotation { Type = SemanticType.Correlation, DivergingNeutral = 0.1 })["divergingNeutral"]!),
            new("ChartChrome (object)", t => UnionMember(t["ChartSpec"]!["props"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == "chrome")!, "type", 1),
                () => InSpec(new ChartChrome()), () => InSpec(new ChartChrome { Header = true, Footer = false, Logos = true })),
            new("ChartSource (object)", t => UnionMember(t["ChartSpec"]!["props"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == "source")!, "type", 1),
                () => InSource(new ChartSource { Text = "Survey" }), () => InSource(new ChartSource { Text = "Survey", Href = "https://example.com" })),
            new("AssistedTargetingOptions", t => Type(t, "AssistedTargetingOptions"), () => InTargeting(new AssistedTargeting()),
                () => InTargeting(new AssistedTargeting { Details = new TargetDetails(), Indicator = true, MaxDistance = 8 })),
            new("TargetDetailsOptions", t => Type(t, "TargetDetailsOptions"), () => InTargeting(new AssistedTargeting { Details = new TargetDetails() })["details"]!,
                () => InTargeting(new AssistedTargeting { Details = new TargetDetails { Fields = ["a"], MaxRows = 2 } })["details"]!),
            new("ChartSize", t => Type(t, "ChartSize"), () => Wire(Input(FullSpec()))["chart_spec"]!["baseSize"]!, () => Wire(Input(FullSpec()))["chart_spec"]!["baseSize"]!),
            new("ChartData (values)", t => UnionMember(t, "ChartData", 0), () => Wire(Input())["data"]!, () => Wire(Input())["data"]!),
            new("ChartData (url)", t => UnionMember(t, "ChartData", 1), () => Wire(Input(data: ChartData.FromUrl("https://example.com/rows.json")))["data"]!, () => Wire(Input(data: ChartData.FromUrl("https://example.com/rows.json")))["data"]!),
            new("ContinuousMarkCrossSection (number)", t => UnionMember(t, "ContinuousMarkCrossSection", 0), () => InCrossSection(12.5), () => InCrossSection(12.5)),
            new("SparseFill (object)", t => MemberType(t, "AssembleOptions", "sparseFill")["members"]![1]!,
                () => InOptions(new AssembleOptions { SparseFill = new SparseFill() }, "sparseFill"),
                () => InOptions(new AssembleOptions { SparseFill = new SparseFill { Share = 0.5, BarCap = 12, PointCap = 30 } }, "sparseFill")),
            new("TitleWrap (object)", t => MemberType(t, "AssembleOptions", "titleWrap")["members"]![1]!,
                () => InOptions(new AssembleOptions { TitleWrap = new TitleWrap() }, "titleWrap"),
                () => InOptions(new AssembleOptions { TitleWrap = new TitleWrap { Overhang = 0.1, Floor = 0.6, MinWidth = 240 } }, "titleWrap")),
            new("InteractionDefaults (object)", t => MemberType(t, "InteractionSpec", "defaults")["members"]![1]!,
                () => InDefaults(new InteractionDefaults()), () => InDefaults(new InteractionDefaults { Legend = false, Tooltip = true })),
            new("AxisEnds (object)", t => MemberType(t, "AxisRole", "ends")["members"]![2]!,
                () => InThemeAxis(new AxisEnds()), () => InThemeAxis(new AxisEnds { Bars = "guide", Lines = "data" })),
            new("LegendSwatchSpec (record)", t => MemberType(t, "ThemeLegend", "swatch")["members"]![2]!,
                () => InThemeLegend(new LegendSwatchSpec()), () => InThemeLegend(new LegendSwatchSpec { Line = "square", Area = "auto", Bar = "circle", Point = "line", Arc = "roundedSquare" })),
            new("ContinuousMarkCrossSection (axes)", t => UnionMember(t, "ContinuousMarkCrossSection", 1), () => InCrossSection(ContinuousMarkCrossSection.Axes(1, 2)), () => InCrossSection(ContinuousMarkCrossSection.Axes(1, 2, 0.3, 1.5, SeriesCountAxis.Auto))),
        ];
        return forms.Select(f => new TestCaseData(f).SetName($"HandWrittenCore_MatchesIr({f.Name})"));
    }

    // source: ir/flint-ir.json types (ChartAssemblyInput, ChartData, ChartSpec with its chrome and source unions, ChartEncoding,
    // SemanticAnnotation with the number form of its divergingNeutral union, ChartSize, ContinuousMarkCrossSection, the
    // AssistedTargetingOptions and TargetDetailsOptions that the hand-written AssistedTargeting and TargetDetails model, and the
    // object forms of the AssembleOptions.sparseFill, AssembleOptions.titleWrap and InteractionSpec.defaults unions that the
    // hand-written SparseFill, TitleWrap and InteractionDefaults model, the object form of AxisRole.ends and the record form of
    // ThemeLegend.swatch that the hand-written AxisEnds and LegendSwatchSpec model): wire names, optionality and kinds; a trivial annotation
    // is its string form (design §5.2)
    [TestCaseSource(nameof(Forms))]
    public void HandWrittenCore_MatchesIr(Form form)
    {
        var shape = form.IrShape(CommittedIr.Root["types"]!);
        var minimal = form.Minimal();
        var full = form.Full();

        if (shape["kind"]!.GetValue<string>() == "record" && shape["keys"] is JsonArray recordKeys)
        {
            var keys = recordKeys.Select(k => k!.GetValue<string>()).ToArray();
            Assert.That(Keys(full), Is.EquivalentTo(keys), "keys written when every key is set");
            foreach (var key in keys)
            {
                Assert.That(full[key]!.GetValueKind(), Is.AnyOf(ExpectedKinds(shape["value"]!)), $"JSON kind of {key}");
            }

            return;
        }

        if (shape["kind"]!.GetValue<string>() != "object")
        {
            Assert.That(full.GetValueKind(), Is.AnyOf(ExpectedKinds(shape)), "JSON kind of the whole value");
            return;
        }

        // A member typed `never` marks the other member of a {values} | {url} union; it is never written.
        var props = shape["props"]!.AsArray().Where(p => p!["type"]!["kind"]!.GetValue<string>() != "never").ToArray();
        var all = props.Select(p => p!["name"]!.GetValue<string>()).ToArray();
        var required = props.Where(p => !p!["optional"]!.GetValue<bool>()).Select(p => p!["name"]!.GetValue<string>()).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Keys(full), Is.EquivalentTo(all), "members written when every member is set");
            Assert.That(Keys(minimal), Is.EquivalentTo(required), "members written when only the required ones are set");
            foreach (var p in props)
            {
                var name = p!["name"]!.GetValue<string>();
                var value = full.GetValueKind() == JsonValueKind.Object ? full[name] : null;
                if (value is not null)
                {
                    Assert.That(value.GetValueKind(), Is.AnyOf(ExpectedKinds(p["type"]!)), $"JSON kind of {name}");
                }
            }
        }
    }

    // source: generator/ir/flint-ir.json types.ChartEncoding.props[scheme]: a union of exactly string and string[]
    [Test]
    public void ChartEncodingScheme_IrUnionIsStringAndStringArray_LibraryAcceptsAndWritesBoth()
    {
        var scheme = CommittedIr.Root["types"]!["ChartEncoding"]!["props"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == "scheme")!["type"]!;
        Assert.That(scheme["kind"]!.GetValue<string>(), Is.EqualTo("union"));
        var members = scheme["members"]!.AsArray();
        Assert.That(members.Select(m => m!["kind"]!.GetValue<string>()), Is.EqualTo(new[] { "string", "array" }));
        Assert.That(members[1]!["element"]!["kind"]!.GetValue<string>(), Is.EqualTo("string"));
        foreach (var json in new[] { """{"scheme":"viridis"}""", """{"scheme":["#000","#fff"]}""" })
        {
            Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<ChartEncoding>(json)), Is.EqualTo(json));
        }
    }

    // source: generator/ir/flint-ir.json types.ChartEncoding.props[bins] (number | 'auto', flint-chart 1.2.1 src/core/types.ts:74)
    [Test]
    public void ChartEncodingBins_IrFormsAreNumberOrAuto_LibraryAcceptsAndWritesEach()
    {
        var bins = CommittedIr.Root["types"]!["ChartEncoding"]!["props"]!.AsArray().First(p => p!["name"]!.GetValue<string>() == "bins")!["type"]!;
        var members = bins["kind"]!.GetValue<string>() == "union" ? bins["members"]!.AsArray().Select(m => m!).ToArray() : [bins];
        var forms = new List<string>();
        foreach (var member in members)
        {
            switch (member["kind"]!.GetValue<string>())
            {
                case "number":
                    forms.Add("5");
                    break;
                case "literal" when member["value"]?.ToString() == "auto":
                    forms.Add("\"auto\"");
                    break;
                default:
                    Assert.Fail($"The IR has a bins form the library does not model: {member.ToJsonString()}");
                    break;
            }
        }

        Assert.That(forms, Is.Not.Empty);
        foreach (var form in forms)
        {
            var json = $$"""{"bins":{{form}}}""";
            Assert.That(JsonSerializer.Serialize(JsonSerializer.Deserialize<ChartEncoding>(json)), Is.EqualTo(json));
        }
    }

    /// <summary>The written member names; the string form of an annotation stands for <c>{"semanticType":…}</c>.</summary>
    private static string[] Keys(JsonNode node) =>
        node.GetValueKind() == JsonValueKind.String ? ["semanticType"] : node.AsObject().Select(p => p.Key).ToArray();

    private static object[] ExpectedKinds(JsonNode irType) => irType["kind"]!.GetValue<string>() switch
    {
        "string" or "literalUnion" => [JsonValueKind.String],
        "number" => [JsonValueKind.Number],
        "boolean" => [JsonValueKind.True, JsonValueKind.False],
        "array" or "tuple" => [JsonValueKind.Array],
        "object" or "record" => [JsonValueKind.Object],
        _ => Enum.GetValues<JsonValueKind>().Cast<object>().ToArray(),
    };
}

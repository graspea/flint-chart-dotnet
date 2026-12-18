using Graspea.Flint.CSharp;
using static Graspea.Flint.CSharp.Tests.Writing.FluentWriterTests;

namespace Graspea.Flint.CSharp.Tests.Writing;

public sealed class ModelWriterTests
{
    private static string Model(string json, DataMode mode = DataMode.Inline) => Convert(json, mode, CodeStyle.Model);

    // source: design §12.4.2 (one object initialiser of ChartAssemblyInput in the shape of the §4.1 example: Data from the
    // rows, SemanticTypes, ChartSpec with ChartType, Encodings with the string shorthand, a ChartEncoding initialiser and
    // EncodingValue.Series, ChartProperties as JSON values, ThemeSpec, Options, FieldDisplayNames, Extensions)
    [Test]
    public void Convert_WritesOneInitialiser()
    {
        var code = Model(Doc(
            "Line Chart",
            "{\"x\":\"a\",\"y\":{\"field\":\"b\",\"aggregate\":\"sum\"},\"color\":[\"a\",\"b\"]}",
            extra: "\"semantic_types\":{\"a\":\"Category\"},\"theme_spec\":\"economist\",\"options\":{\"maxStretch\":1.5},\"field_display_names\":{\"a\":\"A\"},\"zz\":[1],",
            specExtra: "\"chartProperties\":{\"interpolate\":\"monotone\",\"n\":4,\"o\":{\"k\":null},\"x\":null},"));

        Assert.That(code, Does.Contain("""
                public static ChartAssemblyInput Build() =>
                    new ChartAssemblyInput
                    {
                        Data = ChartData.FromRows(Rows),
                        SemanticTypes = new()
                        {
                            ["a"] = SemanticType.Category,
                        },
                        ChartSpec = new ChartSpec
                        {
                            ChartType = ChartType.LineChart,
                            ChartProperties = new()
                            {
                                ["interpolate"] = "monotone",
                                ["n"] = 4,
                                ["o"] = JsonNode.Parse(""\"{"k":null}""\"),
                                ["x"] = null,
                            },
                            Encodings =
                            {
                                ["x"] = "a",
                                ["y"] = new ChartEncoding { Field = "b", Aggregate = Aggregate.Sum },
                                ["color"] = EncodingValue.Series(new ChartEncoding { Field = "a" }, new ChartEncoding { Field = "b" }),
                            },
                        },
                        ThemeSpec = ThemePreset.Economist,
                        Options = new AssembleOptions { MaxStretch = 1.5 },
                        FieldDisplayNames = new()
                        {
                            ["a"] = "A",
                        },
                        Extensions = new()
                        {
                            ["zz"] = Json(""\"[1]""\"),
                        },
                    };
            """.Replace("\"\"\\\"", "\"\"\"").Replace("\r\n", "\n")));
    }

    // source: design §12.4.2 (the model style expresses every case directly: a null channel is null!, a null member goes into
    // the owning object's Extensions)
    [Test]
    public void Convert_Nulls()
    {
        var code = Model(Doc("Bar Chart", "{\"x\":{\"field\":null},\"color\":null}", specExtra: "\"title\":null,"));

        Assert.That(code, Does.Contain("[\"x\"] = new ChartEncoding { Extensions = new() { [\"field\"] = Json(\"null\") } },"));
        Assert.That(code, Does.Contain("[\"color\"] = null!,"));
        Assert.That(code, Does.Contain("[\"title\"] = Json(\"null\"),"));
    }

    // source: flint-chart 1.0.0 d.ts (interaction_spec; chart_spec label, source, chrome; ChartEncoding title null prints
    // none) and design §12.4.2 (each member typed where the model writes it exactly, otherwise in Extensions)
    [Test]
    public void Convert_Upstream100CoreMembers()
    {
        var code = Model(Doc(
            "Bar Chart",
            "{\"x\":{\"field\":\"a\",\"title\":null}}",
            extra: "\"interaction_spec\":{\"interactions\":[],\"assistedTargeting\":{\"details\":true}},",
            specExtra: "\"label\":\"Figure 2\",\"source\":\"Survey\",\"chrome\":{\"footer\":false},"));

        Assert.That(code, Does.Contain("Label = \"Figure 2\","));
        Assert.That(code, Does.Contain("Source = \"Survey\","));
        Assert.That(code, Does.Contain("Chrome = new ChartChrome { Footer = false },"));
        Assert.That(code, Does.Contain("[\"x\"] = new ChartEncoding { Field = \"a\", Title = ChannelTitle.None },"));
        Assert.That(code, Does.Contain("InteractionSpec = new InteractionSpec { Interactions = [], AssistedTargeting = new AssistedTargeting { Details = true } },"));

        var untyped = Model(Doc("Bar Chart", "{}", specExtra: "\"source\":{\"text\":null},"));
        Assert.That(untyped, Does.Contain("[\"source\"] = Json(\"\"\"{\"text\":null}\"\"\"),"));
    }

    // source: flint-chart 1.2.2 src/core/field-semantics.ts:73 (unitPlacement): a known literal is a constant, another string is kept
    [Test]
    public void Convert_UnitPlacement()
    {
        var code = Model(Doc(
            "Bar Chart",
            "{\"x\":\"a\",\"y\":\"b\"}",
            extra: "\"semantic_types\":{\"b\":{\"semanticType\":\"Amount\",\"unit\":\"EUR\",\"unitPlacement\":\"ticks\"},\"c\":{\"semanticType\":\"Amount\",\"unitPlacement\":\"zzz\"}},"));

        Assert.That(code, Does.Contain("[\"b\"] = new SemanticAnnotation { Type = SemanticType.Amount, Unit = \"EUR\", UnitPlacement = UnitPlacement.Ticks },"));
        Assert.That(code, Does.Contain("[\"c\"] = new SemanticAnnotation { Type = SemanticType.Amount, UnitPlacement = new UnitPlacement(\"zzz\") },"));
    }

    // source: flint-chart 1.2.2 src/core/types.ts:1504 (updates), src/core/field-semantics.ts:103, :129 (divergingNeutral,
    // percentScale) and design §12.4.2 (each member typed where the model writes it exactly, otherwise in Extensions)
    [Test]
    public void Convert_Upstream111CoreMembers()
    {
        var code = Model(Doc(
            "Bar Chart",
            "{\"x\":\"a\",\"y\":\"b\"}",
            extra: "\"semantic_types\":{\"b\":{\"semanticType\":\"Percentage\",\"percentScale\":\"fraction\",\"divergingNeutral\":0.1},\"c\":{\"semanticType\":\"Profit\",\"divergingNeutral\":false,\"percentScale\":\"basis-points\"}},"
                + "\"interaction_spec\":{\"interactions\":[]},\"updates\":[{\"id\":\"focus\",\"ops\":[{\"op\":\"set-style\",\"targets\":[{\"select\":{\"key\":{\"a\":\"x\"}}}],\"value\":{\"state\":\"emphasized\"}}]},null],"));

        Assert.That(code, Does.Contain("[\"b\"] = new SemanticAnnotation { Type = SemanticType.Percentage, PercentScale = PercentScale.Fraction, DivergingNeutral = 0.1 },"));
        Assert.That(code, Does.Contain("[\"c\"] = new SemanticAnnotation { Type = SemanticType.Profit, DivergingNeutral = DivergingNeutral.Break, PercentScale = new PercentScale(\"basis-points\") },"));
        Assert.That(code, Does.Contain("""
                        InteractionSpec = new InteractionSpec { Interactions = [] },
                        Updates = [new ChartUpdate { Id = "focus", Ops = [new SetStyleOp { Targets = [UpdateTarget.Key(new() { ["a"] = "x" })], Value = new StyleSpec { State = "emphasized" } }] }, null!],
                    };
            """.Replace("\r\n", "\n")));

        var untyped = Model(Doc("Bar Chart", "{}", extra: "\"semantic_types\":{\"b\":{\"semanticType\":\"Profit\",\"divergingNeutral\":null}},\"updates\":null,"));
        Assert.That(untyped, Does.Contain("[\"b\"] = new SemanticAnnotation { Type = SemanticType.Profit, Extensions = new() { [\"divergingNeutral\"] = Json(\"null\") } },"));
        Assert.That(untyped, Does.Contain("[\"updates\"] = Json(\"null\"),"));
    }

    // source: design §12.5.2 and §13.3.3 (parameter: the template from the model, ChartTemplate.Create<Row>(spec))
    [Test]
    public void Convert_Parameter_CreatesTheTemplateFromTheModel()
    {
        var code = Model(Doc("Bar Chart", "{\"x\":\"a\"}"), DataMode.Parameter);

        Assert.That(code, Does.Contain("get => LazyInitializer.EnsureInitialized(ref template, static () =>\n            ChartTemplate.Create<Row>(new ChartAssemblyInput\n            {\n                ChartSpec = new ChartSpec\n"));
        Assert.That(code, Does.Not.Contain("Data ="));
    }

    // source: design §12.3 fidelity rule (data members ChartData does not model are set on the built document's data)
    [Test]
    public void Convert_DataExtensions_CompleteTheDocument()
    {
        var json = Doc("Bar Chart", "{\"x\":\"a\"}").Replace("\"data\":{\"values\":[{\"a\":\"x\",\"b\":1}]}", "\"data\":{\"values\":[{\"a\":\"x\",\"b\":1}],\"format\":\"json\"}");

        Assert.That(Model(json), Does.Contain("    public static ChartAssemblyInput Build()\n    {\n        var input =\n            new ChartAssemblyInput\n"));
        Assert.That(Model(json), Does.Contain("        };\n        input.Data!.Extensions = new() { [\"format\"] = Json(\"\\\"json\\\"\") };\n        return input;\n    }\n"));
        Assert.That(Model(json, DataMode.Parameter), Does.Contain("public static ChartAssemblyInput Build(IEnumerable<Row> rows) => WithData(Template.Bind(rows));"));
        Assert.That(Model(json, DataMode.Parameter), Does.Contain("    private static ChartAssemblyInput WithData(ChartAssemblyInput input)\n    {\n        input.Data!.Extensions = new() { [\"format\"] = Json(\"\\\"json\\\"\") };\n        return input;\n    }\n"));
    }
}

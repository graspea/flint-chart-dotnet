using System.Text.Json;
using Graspea.Flint.CSharp;
using Graspea.Flint.CSharp.Tests.Support;
using Graspea.Flint.Serialization;

namespace Graspea.Flint.CSharp.Tests.Spec;

/// <summary>
/// FLINT103 (design §12.6.7): the JSON is not a <c>ChartAssemblyInput</c>, exactly where <c>FlintJson.Deserialize</c>
/// throws, so the generator refuses what the library refuses and no more.
/// </summary>
public sealed class SpecShapeTests
{
    private const string Valid = """{"data":{"values":[{"a":1}]},"chart_spec":{"chartType":"Bar Chart","encodings":{"x":"a"}}}""";

    private static bool LibraryRejects(string json)
    {
        try
        {
            FlintJson.Deserialize(json);
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    public static IEnumerable<TestCaseData> Shapes() => new[]
    {
        ("{}", true),
        ("{\"chart_spec\":null}", false),
        ("{\"chart_spec\":[]}", true),
        ("{\"chart_spec\":{}}", true),
        ("{\"chart_spec\":{\"chartType\":\"\"}}", true),
        ("{\"chart_spec\":{\"chartType\":1}}", true),
        ("{\"chart_spec\":{\"chartType\":null}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":[]}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":\"x\"}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":1}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":[1]}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":[null]}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":null}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"field\":1}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"type\":\"\"}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"type\":null,\"aggregate\":null}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"sortBy\":[1]}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"anything\":[1]}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"title\":1}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"subtitle\":null}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"baseSize\":\"a\"}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"baseSize\":{\"width\":\"1\"}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"baseSize\":{\"width\":null}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"baseSize\":{\"width\":1,\"depth\":[]}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"canvasSize\":{\"width\":1e400,\"height\":1}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"chartProperties\":[]}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"chartProperties\":{\"a\":{\"b\":[null]}}}}", false),
        ("{\"data\":[],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"data\":null,\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"data\":{\"values\":{}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"data\":{\"values\":[1,null,\"a\"]},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"data\":{\"url\":1},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":[],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":1},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":null},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"semantic_types\":{\"a\":\"\"},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":null}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"unit\":1}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"intrinsicDomain\":[null]}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"sortOrder\":[null,\"b\"]}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"theme_spec\":1,\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"theme_spec\":\"\",\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"theme_spec\":[],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"theme_spec\":{\"extends\":1},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"theme_spec\":{\"ink\":{\"text\":{\"primary\":1}}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"theme_spec\":{\"ink\":{\"unknown\":1}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"options\":[],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"options\":{\"maxStretch\":\"1\"},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"options\":{\"addTooltips\":1},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"options\":{\"continuousMarkCrossSection\":\"a\"},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"options\":{\"continuousMarkCrossSection\":{\"x\":\"1\"}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"options\":{\"continuousMarkCrossSection\":{\"seriesCountAxis\":\"\"}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"options\":{\"continuousMarkCrossSection\":{\"x\":1,\"other\":[]}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"field_display_names\":{\"a\":1},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"field_display_names\":{\"a\":null},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"field_display_names\":[],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"interaction_spec\":[1,{\"a\":null}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"interaction_spec\":{\"interactions\":[{\"type\":1}]},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"interaction_spec\":{\"interactions\":[null,{\"type\":\"navigate\",\"options\":{\"a\":[null]}}],\"keyboardTargeting\":true},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"interaction_spec\":{\"keyboardTargeting\":\"yes\"},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"interaction_spec\":{\"assistedTargeting\":false},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"interaction_spec\":{\"assistedTargeting\":\"off\"},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"interaction_spec\":{\"assistedTargeting\":{\"details\":{\"maxRows\":\"1\"}}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"interaction_spec\":{\"assistedTargeting\":{\"details\":true,\"maxDistance\":2,\"other\":[]}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"label\":1}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"source\":\"s\"}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"source\":1}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"source\":{\"href\":\"h\"}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"source\":{\"text\":null,\"other\":[]}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"source\":{\"text\":\"t\",\"href\":1}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"chrome\":false}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"chrome\":true}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"chrome\":{\"header\":1}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"chrome\":{\"logos\":false,\"other\":1}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"title\":null,\"reverse\":true,\"mid\":0,\"bins\":3,\"domain\":[0,1],\"colors\":{\"a\":\"#000\",\"b\":null}}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"title\":1}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"scheme\":[\"a\",\"b\"]}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"scheme\":[]}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"scheme\":[1]}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"scheme\":1}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"reverse\":1}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"domain\":[null]}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"colors\":{\"a\":1}}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"bins\":\"3\"}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"bins\":\"auto\"}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"bins\":true}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"axis\":false,\"labels\":false}}}}", false),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"axis\":\"no\"}}}}", true),
        ("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":{\"labels\":1}}}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"colors\":{\"a\":1}}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"polarity\":\"\"}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"polarity\":null,\"colors\":{\"a\":\"#000\"}}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"percentScale\":\"\"}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"unitPlacement\":\"ticks\"}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"unitPlacement\":1}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"percentScale\":1}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"percentScale\":null,\"divergingNeutral\":null}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"percentScale\":\"basis-points\",\"divergingNeutral\":-1}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"divergingNeutral\":false}},\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"divergingNeutral\":true}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"divergingNeutral\":\"0.1\"}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"semantic_types\":{\"a\":{\"semanticType\":\"T\",\"divergingNeutral\":[]}},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":null,\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":{},\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":\"abc\",\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[null,{}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[5],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"id\":1}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":{}}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[null]}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[{\"ops\":[{}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":1}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":null}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[\"set-style\"]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"\"},{\"op\":\"zoom\",\"anything\":[1,{\"a\":null}]}]}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-style\",\"targets\":\"a\"}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-style\",\"value\":{\"opacity\":\"1\"}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-style\",\"targets\":[null,{\"select\":{\"key\":{}}}],\"value\":null,\"other\":[]}]}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[{\"ops\":[{\"op\":\"annotate-text\",\"value\":{\"style\":{\"fontWeight\":\"bold\"}}},{\"op\":\"annotate-text\",\"value\":{\"style\":{\"fontWeight\":600}}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[{\"ops\":[{\"op\":\"annotate-text\",\"value\":{\"style\":{\"fontWeight\":true}}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-freeform-overlay\",\"value\":{\"body\":[{\"type\":2}]}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-freeform-overlay\",\"value\":{\"body\":[{\"type\":\"svg\",\"content\":1}]}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-freeform-overlay\",\"value\":{\"body\":[null,{\"type\":\"glow\",\"content\":1}]}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-overlay\",\"value\":{\"style\":{\"strokeDash\":[1,\"2\"]}}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-data\",\"value\":{\"rows\":[{\"a\":[1]},null]}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", false),
        ("{\"updates\":[{\"ops\":[{\"op\":\"set-data\",\"value\":{\"rows\":[1]}}]}],\"chart_spec\":{\"chartType\":\"X\"}}", true),
        ("[]", true),
        ("null", true),
    }.Select(c => new TestCaseData(c.Item1, c.Item2).SetName($"Check_AgreesWithTheLibrary({c.Item1})"));

    // source: FlintJson.Deserialize (System.Text.Json over the typed model: required chart_spec and chartType, string-backed
    // values non-empty strings, numbers strict, unknown keys into Extensions) for each crafted shape; the second argument
    // pins the library's verdict, so a change in the library fails here first
    [TestCaseSource(nameof(Shapes))]
    public void Check_AgreesWithTheLibrary(string json, bool rejected)
    {
        Assert.That(LibraryRejects(json), Is.EqualTo(rejected), "the library's verdict");
        var issue = SpecShape.Check(JsonReader.Parse(json));
        Assert.That(issue is not null, Is.EqualTo(rejected), issue?.Message);
        if (issue is not null)
        {
            Assert.That(issue.Id, Is.EqualTo("FLINT103"));
            Assert.That(issue.Severity, Is.EqualTo(SpecSeverity.Error));
        }
    }

    // source: FlintJson.Deserialize; the shape check names the offending node
    [Test]
    public void Check_WrongKind_PointsAtTheNode()
    {
        var issue = SpecShape.Check(JsonReader.Parse("{\"chart_spec\":{\"chartType\":\"X\",\"encodings\":{\"x\":1}}}"))!;

        Assert.That(issue.Path, Is.EqualTo("chart_spec.encodings.x"));
        Assert.That(issue.Start.Column, Is.EqualTo(49));
        Assert.That(issue.Message, Does.Contain("string, an object or an array"));
    }

    private static readonly string[] Replacements = ["null", "1", "1.5", "\"s\"", "\"\"", "true", "[]", "{}", "[\"s\"]", "[1]"];

    // source: FlintJson.Deserialize, over every node outside data.values of the README quick start and every tenth corpus
    // document, each replaced by every value of Replacements: the shape check rejects exactly what the library rejects
    [Test]
    [Category("Contract")]
    public void Check_EveryMutation_AgreesWithTheLibrary()
    {
        var documents = SpecCorpus.Accepted.Where((_, i) => i % 10 == 0).Select(c => c.Json).Prepend(SpecCorpus.ReadmeQuickStart()).Prepend(Valid);
        var failures = new List<string>();
        var count = 0;
        foreach (var json in documents)
        {
            foreach (var node in Nodes(JsonReader.Parse(json), string.Empty))
            {
                foreach (var replacement in Replacements)
                {
                    var mutated = json[..node.Start.Offset] + replacement + json[node.End..];
                    count++;
                    var expected = LibraryRejects(mutated);
                    var actual = SpecShape.Check(JsonReader.Parse(mutated)) is not null;
                    if (expected != actual)
                    {
                        failures.Add($"{(expected ? "missed" : "false alarm")}: {mutated}");
                    }
                }
            }
        }

        Assert.That(count, Is.GreaterThan(10_000));
        Assert.That(failures, Is.Empty, string.Join("\n", failures.Take(15)));
    }

    /// <summary>Every value of the document except the rows under <c>data.values</c>, which hold any JSON.</summary>
    private static IEnumerable<JsonItem> Nodes(JsonItem item, string path)
    {
        yield return item;
        if (path == "data.values")
        {
            yield break;
        }

        foreach (var member in item.Members)
        {
            foreach (var node in Nodes(member.Value, path.Length == 0 ? member.Key : $"{path}.{member.Key}"))
            {
                yield return node;
            }
        }

        foreach (var element in item.Items)
        {
            foreach (var node in Nodes(element, path + "[]"))
            {
                yield return node;
            }
        }
    }
}

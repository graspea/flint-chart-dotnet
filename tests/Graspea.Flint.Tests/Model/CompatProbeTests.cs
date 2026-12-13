using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Graspea.Flint.Tests.Support;

#pragma warning disable FLINT0001, FLINT0002 // the facades under test

namespace Graspea.Flint.Tests.Model;

[JsonSerializable(typeof(AssembleOptionsCompatProbe))]
[JsonSerializable(typeof(ShippedCompatProbe))]
internal sealed partial class CompatProbeJsonContext : JsonSerializerContext;

/// <summary>The flint-chart 1.1.1 shape of the golden class: every member a plain property under its key.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class ShippedCompatProbe
{
    [JsonPropertyName("barStrength")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? BarStrength { get; set; }

    [JsonPropertyName("rowScale")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? RowScale { get; set; }

    [JsonPropertyName("tickWeight")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TickWeight { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>
/// The golden class of generator/test/golden (a removed generated option member as a hidden backing property and an
/// obsolete facade, and widened members as a union-typed property and an obsolete facade) reads and writes exactly as the shipped member did, under any host options and with either resolver.
/// </summary>
public sealed class CompatProbeTests
{
    public sealed record HostCase(string Name, Func<JsonSerializerOptions> Create)
    {
        public override string ToString() => Name;
    }

    private static HostCase[] BuildHostOptions()
    {
        var sets = new (string Name, Func<JsonSerializerOptions> Create)[]
        {
            ("default", () => new JsonSerializerOptions()),
            ("snake-case", HostileOptions.Create),
            ("web", () => new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            ("case-insensitive", () => new JsonSerializerOptions { PropertyNameCaseInsensitive = true }),
        };
        return sets.SelectMany(s => new[]
        {
            new HostCase($"{s.Name}, reflection", () => With(s.Create(), new DefaultJsonTypeInfoResolver())),
            new HostCase($"{s.Name}, source generation", () => With(s.Create(), CompatProbeJsonContext.Default)),
        }).ToArray();
    }

    private static JsonSerializerOptions With(JsonSerializerOptions options, IJsonTypeInfoResolver resolver)
    {
        options.TypeInfoResolver = resolver;
        return options;
    }

    public static readonly HostCase[] HostOptions = BuildHostOptions();

    public static readonly string[] Documents =
    [
        """{"rowScale":1.5,"other":1}""",
        """{"rowScale":1.50}""",
        """{"rowScale":null}""",
        """{"RowScale":2,"RetainedRowScale":3}""",
        """{"row_scale":4,"retained_row_scale":5}""",
        """{"barStrength":700,"tickWeight":"bold"}""",
        """{"BarStrength":1,"TickWeight":"x","BarStrengthValue":2,"TickWeightValue":"y"}""",
        """{"bar_strength":1,"tick_weight":"x","bar_strength_value":2,"tick_weight_value":"y"}""",
    ];

    private static AssembleOptionsCompatProbe Read(string json) =>
        JsonSerializer.Deserialize(json, CompatProbeJsonContext.Default.AssembleOptionsCompatProbe)!;

    private static string Write(AssembleOptionsCompatProbe probe) =>
        JsonSerializer.Serialize(probe, CompatProbeJsonContext.Default.AssembleOptionsCompatProbe);

    // source: owner decision 2026-12 (a removed generated option member keeps its key and type: a hidden public Retained<Name>
    // property owns the key, and the [Obsolete] FLINT0001 member under the shipped name forwards to it; no *REMOVED* line);
    // docs/versioning.md (wire rules 2 and 3); GeneratedDtoTests (DTOs keep their wire shape under host options)
    [Test]
    public void MatchesTheShippedShape([ValueSource(nameof(HostOptions))] HostCase host, [ValueSource(nameof(Documents))] string json)
    {
        var options = host.Create();
        var kept = JsonSerializer.Serialize(JsonSerializer.Deserialize<AssembleOptionsCompatProbe>(json, options), options);
        var shipped = JsonSerializer.Serialize(JsonSerializer.Deserialize<ShippedCompatProbe>(json, options), options);
        Assert.That(kept, Is.EqualTo(shipped));
    }

    // source: owner decision 2026-12 (kept members keep the shipped bytes); the 1.1.1 member was a plain property under its key
    [Test]
    public void ObjectGraph_WritesTheShippedBytes([ValueSource(nameof(HostOptions))] HostCase host)
    {
        var options = host.Create();
        Assert.That(
            JsonSerializer.Serialize(new AssembleOptionsCompatProbe { BarStrength = 700, RowScale = 1.5, TickWeight = "bold" }, options),
            Is.EqualTo(JsonSerializer.Serialize(new ShippedCompatProbe { BarStrength = 700, RowScale = 1.5, TickWeight = "bold" }, options)));
    }

    // source: owner decision 2026-12 (the obsolete member under the shipped name forwards to the backing property)
    [Test]
    public void Facade_ReadsAndWritesTheShippedForm()
    {
        var probe = Read("""{"rowScale":1.5}""");
        Assert.That(probe.RowScale, Is.EqualTo(1.5));
        Assert.That(probe.RetainedRowScale, Is.EqualTo(1.5));
        probe.RowScale = 2;
        Assert.That(probe.RetainedRowScale, Is.EqualTo(2));
        probe.RowScale = null;
        Assert.That(Write(probe), Is.EqualTo("{}"));
    }

    // source: owner decision 2026-12 (a widened generated member keeps its shipped name and type as an [Obsolete] FLINT0002
    // facade beside the union-typed property)
    [Test]
    public void WidenedFacades_ReadAndWriteTheShippedForms()
    {
        var probe = Read("""{"barStrength":700,"tickWeight":"bold"}""");
        Assert.That((probe.BarStrength, probe.TickWeight), Is.EqualTo((700d, "bold")));
        Assert.That(probe.BarStrengthValue!.Number, Is.EqualTo(700));
        Assert.That(probe.TickWeightValue!.Keyword, Is.EqualTo("bold"));
        probe.BarStrength = 400;
        probe.TickWeight = "light";
        Assert.That(Write(probe), Is.EqualTo("""{"barStrength":400,"tickWeight":"light"}"""));
    }

    // source: owner decision 2026-12 (a widened facade reads "null for a new arm": the form it cannot hold)
    [Test]
    public void WidenedFacade_NewForm_ReadsNull()
    {
        const string json = """{"barStrength":"max","tickWeight":400}""";
        var probe = Read(json);
        Assert.That((probe.BarStrength, probe.TickWeight), Is.EqualTo(((double?)null, (string?)null)));
        JsonAssert.Equal(json, Write(probe));
    }

    // source: owner decision 2026-12 (the facade forwards to the property that owns the key; null clears it)
    [Test]
    public void Facade_Null_ClearsTheProperty()
    {
        var probe = new AssembleOptionsCompatProbe { TickWeightValue = "bold", RetainedRowScale = 1 };
        probe.TickWeight = null;
        probe.RowScale = null;
        Assert.That((probe.TickWeightValue, probe.RetainedRowScale), Is.EqualTo(((Theming.TypeWeight?)null, (double?)null)));
        Assert.That(Write(probe), Is.EqualTo("{}"));
    }
}

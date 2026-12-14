using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Graspea.Flint.Serialization;

/// <summary>Wire form <c>string | SemanticAnnotation</c>. Infrastructure: public only so that a host source-generated
/// <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class SemanticAnnotationConverter : JsonConverter<SemanticAnnotation>
{
    /// <inheritdoc/>
    public override SemanticAnnotation Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return new SemanticAnnotation { Type = StringBacked.Read(ref reader, static name => new SemanticType(name)) };
        }

        var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.SemanticAnnotationDto)!;
        return new SemanticAnnotation
        {
            Type = dto.SemanticType,
            IntrinsicDomain = dto.IntrinsicDomain,
            Unit = dto.Unit,
            UnitPlacement = dto.UnitPlacement,
            DivergingMidpoint = dto.DivergingMidpoint,
            DivergingNeutral = dto.DivergingNeutral,
            SortOrder = dto.SortOrder,
            Colors = dto.Colors,
            Polarity = dto.Polarity,
            PercentScale = dto.PercentScale,
            Extensions = dto.Extensions,
        };
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, SemanticAnnotation value, JsonSerializerOptions options)
    {
        if (value is { IntrinsicDomain: null, Unit: null, UnitPlacement: null, DivergingMidpoint: null, DivergingNeutral: null, SortOrder: null, Colors: null, Polarity: null, PercentScale: null }
            && value.Extensions is not { Count: > 0 })
        {
            StringBacked.Write<SemanticType>(writer, value.Type.Name);
            return;
        }

        var dto = new SemanticAnnotationDto
        {
            SemanticType = value.Type,
            IntrinsicDomain = value.IntrinsicDomain,
            Unit = value.Unit,
            UnitPlacement = value.UnitPlacement,
            DivergingMidpoint = value.DivergingMidpoint,
            DivergingNeutral = value.DivergingNeutral,
            SortOrder = value.SortOrder,
            Colors = value.Colors,
            Polarity = value.Polarity,
            PercentScale = value.PercentScale,
            Extensions = value.Extensions,
        };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.SemanticAnnotationDto);
    }
}

/// <summary>The object form of <see cref="SemanticAnnotation"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class SemanticAnnotationDto
{
    [JsonPropertyName("semanticType")]
    public required SemanticType SemanticType { get; set; }

    [JsonPropertyName("intrinsicDomain")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double[]? IntrinsicDomain { get; set; }

    [JsonPropertyName("unit")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Unit { get; set; }

    [JsonPropertyName("unitPlacement")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public UnitPlacement? UnitPlacement { get; set; }

    [JsonPropertyName("divergingMidpoint")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DivergingMidpoint { get; set; }

    [JsonPropertyName("divergingNeutral")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DivergingNeutral? DivergingNeutral { get; set; }

    [JsonPropertyName("sortOrder")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? SortOrder { get; set; }

    [JsonPropertyName("colors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(VerbatimKeyDictionaryConverter<string>))]
    public Dictionary<string, string>? Colors { get; set; }

    [JsonPropertyName("polarity")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Polarity? Polarity { get; set; }

    [JsonPropertyName("percentScale")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PercentScale? PercentScale { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

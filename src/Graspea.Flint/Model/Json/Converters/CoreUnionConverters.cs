using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Graspea.Flint.Serialization;

/// <summary>Wire form <c>false | {header?, footer?, logos?}</c> of <see cref="ChartChrome"/>. Infrastructure: public only
/// so that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ChartChromeConverter : JsonConverter<ChartChrome>
{
    /// <inheritdoc/>
    public override ChartChrome Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.False:
                return ChartChrome.None;
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.ChartChromeDto)!;
                return new ChartChrome { Header = dto.Header, Footer = dto.Footer, Logos = dto.Logos, Extensions = dto.Extensions };
            default:
                throw new JsonException("chart_spec.chrome must be false or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ChartChrome value, JsonSerializerOptions options)
    {
        if (value.IsNone)
        {
            writer.WriteBooleanValue(false);
            return;
        }

        var dto = new ChartChromeDto { Header = value.Header, Footer = value.Footer, Logos = value.Logos, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.ChartChromeDto);
    }
}

/// <summary>Wire form <c>string | {text, href?}</c> of <see cref="ChartSource"/>. Infrastructure: public only so that a
/// host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ChartSourceConverter : JsonConverter<ChartSource>
{
    /// <inheritdoc/>
    public override ChartSource Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return reader.GetString()!;
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.ChartSourceDto)!;
                return new ChartSource { Text = dto.Text, Href = dto.Href, Extensions = dto.Extensions };
            default:
                throw new JsonException("chart_spec.source must be a string or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ChartSource value, JsonSerializerOptions options)
    {
        if (value.IsTextOnly)
        {
            writer.WriteStringValue(value.Text);
            return;
        }

        var dto = new ChartSourceDto { Text = value.Text, Href = value.Href, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.ChartSourceDto);
    }
}

/// <summary>Wire form <c>string | null</c> of <see cref="ChannelTitle"/>: <c>null</c> reads as
/// <see cref="ChannelTitle.None"/>. Infrastructure: public only so that a host source-generated
/// <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ChannelTitleConverter : JsonConverter<ChannelTitle>
{
    /// <summary>Reads <c>null</c> as <see cref="ChannelTitle.None"/> instead of leaving the member unset.</summary>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override ChannelTitle Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Null => ChannelTitle.None,
            JsonTokenType.String => reader.GetString()!,
            _ => throw new JsonException("An encoding title must be a string or null."),
        };

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ChannelTitle value, JsonSerializerOptions options)
    {
        if (value?.Text is { } text)
        {
            writer.WriteStringValue(text);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}

/// <summary>Wire form <c>number | false</c> of <see cref="DivergingNeutral"/>: <c>null</c> reads as
/// <see cref="DivergingNeutral.Break"/>, as flint-chart reads it; the number is read strictly, whatever the caller's options
/// are. Infrastructure: public only so that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class DivergingNeutralConverter : JsonConverter<DivergingNeutral>
{
    /// <summary>Reads <c>null</c> as <see cref="DivergingNeutral.Break"/> instead of leaving the member unset: flint-chart
    /// tests the member against <c>undefined</c>, so <c>null</c> is a break like <c>false</c>.</summary>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override DivergingNeutral Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Null or JsonTokenType.False => DivergingNeutral.Break,
            JsonTokenType.Number => reader.GetDouble(),
            _ => throw new JsonException("divergingNeutral must be a number or false."),
        };

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, DivergingNeutral value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
        }
        else if (value.Width is { } width)
        {
            writer.WriteNumberValue(width);
        }
        else
        {
            writer.WriteBooleanValue(false);
        }
    }
}

/// <summary>Wire form <c>number | 'auto'</c> of <see cref="ColorBins"/>. Infrastructure: public only so that a host
/// source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ColorBinsConverter : JsonConverter<ColorBins>
{
    /// <inheritdoc/>
    public override ColorBins Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.String => new ColorBins(reader.GetString(), null),
            JsonTokenType.Number => new ColorBins(null, reader.GetDouble()),
            _ => throw new JsonException("Encoding bins must be a number or a string."),
        };

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ColorBins value, JsonSerializerOptions options) =>
        ThemeUnions.WriteStringOrNumber(writer, value.Keyword, value.Count);
}

/// <summary>Wire form <c>string | string[]</c> of <see cref="ColorScheme"/>. Infrastructure: public only so that a host
/// source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ColorSchemeConverter : JsonConverter<ColorScheme>
{
    /// <inheritdoc/>
    public override ColorScheme Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return reader.GetString()!;
            case JsonTokenType.StartArray:
                var stops = new List<string>();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType != JsonTokenType.String)
                    {
                        throw new JsonException("An encoding scheme must be a string or an array of strings.");
                    }

                    stops.Add(reader.GetString()!);
                }

                return stops.ToArray();
            default:
                throw new JsonException("An encoding scheme must be a string or an array of strings.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ColorScheme value, JsonSerializerOptions options)
    {
        if (value.Name is { } name)
        {
            writer.WriteStringValue(name);
            return;
        }

        writer.WriteStartArray();
        foreach (var stop in value.Stops ?? [])
        {
            writer.WriteStringValue(stop);
        }

        writer.WriteEndArray();
    }
}

/// <summary>Wire form <c>string | number[]</c> of <see cref="StrokeDash"/>; the numbers are read strictly, whatever the caller's
/// options are. Infrastructure: public only so that a host source-generated <see cref="JsonSerializerContext"/> can
/// instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class StrokeDashConverter : JsonConverter<StrokeDash>
{
    /// <inheritdoc/>
    public override StrokeDash Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return new StrokeDash(reader.GetString(), null);
            case JsonTokenType.StartArray:
                var lengths = new List<double>();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    lengths.Add(reader.TokenType == JsonTokenType.Number ? reader.GetDouble() : throw new JsonException("The items of strokeDash must be numbers."));
                }

                return new StrokeDash(null, [.. lengths]);
            default:
                throw new JsonException("strokeDash must be a string or an array of numbers.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, StrokeDash value, JsonSerializerOptions options)
    {
        if (value.Keyword is { } keyword)
        {
            writer.WriteStringValue(keyword);
            return;
        }

        writer.WriteStartArray();
        foreach (var length in value.Lengths ?? [])
        {
            writer.WriteNumberValue(length);
        }

        writer.WriteEndArray();
    }
}

/// <summary>Wire form <c>boolean | {details?, indicator?, maxDistance?}</c> of <see cref="AssistedTargeting"/>.
/// Infrastructure: public only so that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class AssistedTargetingConverter : JsonConverter<AssistedTargeting>
{
    /// <inheritdoc/>
    public override AssistedTargeting Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True or JsonTokenType.False:
                return reader.GetBoolean();
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.AssistedTargetingDto)!;
                return new AssistedTargeting { Details = dto.Details, Indicator = dto.Indicator, MaxDistance = dto.MaxDistance, Extensions = dto.Extensions };
            default:
                throw new JsonException("interaction_spec.assistedTargeting must be a boolean or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, AssistedTargeting value, JsonSerializerOptions options)
    {
        if (value.Enabled is { } enabled)
        {
            writer.WriteBooleanValue(enabled);
            return;
        }

        var dto = new AssistedTargetingDto { Details = value.Details, Indicator = value.Indicator, MaxDistance = value.MaxDistance, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.AssistedTargetingDto);
    }
}

/// <summary>Wire form <c>boolean | {fields?, maxRows?}</c> of <see cref="TargetDetails"/>. Infrastructure: public only so
/// that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class TargetDetailsConverter : JsonConverter<TargetDetails>
{
    /// <inheritdoc/>
    public override TargetDetails Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True or JsonTokenType.False:
                return reader.GetBoolean();
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.TargetDetailsDto)!;
                return new TargetDetails { Fields = dto.Fields, MaxRows = dto.MaxRows, Extensions = dto.Extensions };
            default:
                throw new JsonException("assistedTargeting.details must be a boolean or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TargetDetails value, JsonSerializerOptions options)
    {
        if (value.Enabled is { } enabled)
        {
            writer.WriteBooleanValue(enabled);
            return;
        }

        var dto = new TargetDetailsDto { Fields = value.Fields, MaxRows = value.MaxRows, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.TargetDetailsDto);
    }
}

/// <summary>Wire form <c>boolean | {barCap?, pointCap?, share?}</c> of <see cref="SparseFill"/>. Infrastructure: public only
/// so that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class SparseFillConverter : JsonConverter<SparseFill>
{
    /// <inheritdoc/>
    public override SparseFill Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True or JsonTokenType.False:
                return reader.GetBoolean();
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.SparseFillDto)!;
                return new SparseFill { BarCap = dto.BarCap, PointCap = dto.PointCap, Share = dto.Share, Extensions = dto.Extensions };
            default:
                throw new JsonException("sparseFill must be a boolean or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, SparseFill value, JsonSerializerOptions options)
    {
        if (value.Enabled is { } enabled)
        {
            writer.WriteBooleanValue(enabled);
            return;
        }

        var dto = new SparseFillDto { BarCap = value.BarCap, PointCap = value.PointCap, Share = value.Share, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.SparseFillDto);
    }
}

/// <summary>Wire form <c>boolean | {floor?, minWidth?, overhang?}</c> of <see cref="TitleWrap"/>. Infrastructure: public only
/// so that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class TitleWrapConverter : JsonConverter<TitleWrap>
{
    /// <inheritdoc/>
    public override TitleWrap Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True or JsonTokenType.False:
                return reader.GetBoolean();
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.TitleWrapDto)!;
                return new TitleWrap { Floor = dto.Floor, MinWidth = dto.MinWidth, Overhang = dto.Overhang, Extensions = dto.Extensions };
            default:
                throw new JsonException("titleWrap must be a boolean or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TitleWrap value, JsonSerializerOptions options)
    {
        if (value.Enabled is { } enabled)
        {
            writer.WriteBooleanValue(enabled);
            return;
        }

        var dto = new TitleWrapDto { Floor = value.Floor, MinWidth = value.MinWidth, Overhang = value.Overhang, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.TitleWrapDto);
    }
}

/// <summary>Wire form <c>boolean | {legend?, tooltip?}</c> of <see cref="InteractionDefaults"/>. Infrastructure: public only
/// so that a host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class InteractionDefaultsConverter : JsonConverter<InteractionDefaults>
{
    /// <inheritdoc/>
    public override InteractionDefaults Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.True or JsonTokenType.False:
                return reader.GetBoolean();
            case JsonTokenType.StartObject:
                var dto = JsonSerializer.Deserialize(ref reader, FlintJsonContext.Default.InteractionDefaultsDto)!;
                return new InteractionDefaults { Legend = dto.Legend, Tooltip = dto.Tooltip, Extensions = dto.Extensions };
            default:
                throw new JsonException("interaction_spec.defaults must be a boolean or an object.");
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, InteractionDefaults value, JsonSerializerOptions options)
    {
        if (value.Enabled is { } enabled)
        {
            writer.WriteBooleanValue(enabled);
            return;
        }

        var dto = new InteractionDefaultsDto { Legend = value.Legend, Tooltip = value.Tooltip, Extensions = value.Extensions };
        JsonSerializer.Serialize(writer, dto, FlintJsonContext.Default.InteractionDefaultsDto);
    }
}

/// <summary>The object form of <see cref="ChartChrome"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class ChartChromeDto
{
    [JsonPropertyName("header")]
    public bool? Header { get; set; }

    [JsonPropertyName("footer")]
    public bool? Footer { get; set; }

    [JsonPropertyName("logos")]
    public bool? Logos { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>The object form of <see cref="ChartSource"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class ChartSourceDto
{
    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public required string Text { get; set; }

    [JsonPropertyName("href")]
    public string? Href { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>The object form of <see cref="AssistedTargeting"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class AssistedTargetingDto
{
    [JsonPropertyName("details")]
    public TargetDetails? Details { get; set; }

    [JsonPropertyName("indicator")]
    public bool? Indicator { get; set; }

    [JsonPropertyName("maxDistance")]
    public double? MaxDistance { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>The object form of <see cref="TargetDetails"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class TargetDetailsDto
{
    [JsonPropertyName("fields")]
    public string[]? Fields { get; set; }

    [JsonPropertyName("maxRows")]
    public double? MaxRows { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>The object form of <see cref="SparseFill"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class SparseFillDto
{
    [JsonPropertyName("barCap")]
    public double? BarCap { get; set; }

    [JsonPropertyName("pointCap")]
    public double? PointCap { get; set; }

    [JsonPropertyName("share")]
    public double? Share { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>The object form of <see cref="TitleWrap"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class TitleWrapDto
{
    [JsonPropertyName("floor")]
    public double? Floor { get; set; }

    [JsonPropertyName("minWidth")]
    public double? MinWidth { get; set; }

    [JsonPropertyName("overhang")]
    public double? Overhang { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

/// <summary>The object form of <see cref="InteractionDefaults"/>; owns the wire names.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed class InteractionDefaultsDto
{
    [JsonPropertyName("legend")]
    public bool? Legend { get; set; }

    [JsonPropertyName("tooltip")]
    public bool? Tooltip { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}

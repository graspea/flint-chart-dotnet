using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Graspea.Flint.Validation.Rules;

/// <summary>The encoding type upstream resolves for a channel, or <see cref="Unknown"/> where deciding it needs a JavaScript engine.</summary>
internal enum FieldType
{
    /// <summary>No resolvable binding: the channel is unbound, null, a static series, or has no field and no <c>count</c>.</summary>
    Absent,
    Quantitative,
    Nominal,
    Ordinal,
    Temporal,

    /// <summary>Temporal or ordinal: which one depends on V8's <c>Date.parse</c>; never quantitative.</summary>
    TemporalOrOrdinal,

    /// <summary>An explicit <c>type</c> outside the four literals.</summary>
    Other,
    Unknown,
}

/// <summary>
/// The type decision of upstream's <c>resolveChannelSemantics</c> (src/core/field-semantics.ts and decisions.ts of the
/// pinned package): explicit <c>type</c>, then <c>aggregate</c>, the registered or implicit (<c>Year</c>) semantic type
/// with its data guards, and value inference. Every step that would need <c>Date.parse</c> beyond what <see cref="Js.DateParses"/>
/// decides yields <see cref="FieldType.Unknown"/> (or <see cref="FieldType.TemporalOrOrdinal"/>), and a rule that reads
/// such a type skips (design §6: no rule guesses).
/// </summary>
internal sealed partial class FieldTypes
{
    private readonly ChartAssemblyInput input;
    private readonly IReadOnlyList<JsonNode?> rows;
    private readonly Dictionary<string, FieldType> cache = new(StringComparer.Ordinal);

    internal FieldTypes(ChartAssemblyInput input)
    {
        this.input = input;
        rows = input.Data?.Values is { } values ? [.. values] : [];
    }

    internal IReadOnlyList<JsonNode?> Rows => rows;

    /// <summary>The single encoding bound to <paramref name="channel"/>, or null when unbound, null or a static series.</summary>
    internal ChartEncoding? Encoding(string channel) =>
        input.ChartSpec?.Encodings is { } encodings && encodings.TryGetValue(channel, out var value) && value is { IsSeries: false }
            ? value.Encodings[0]
            : null;

    /// <summary><c>encodings[ch]?.field</c> as the Excel and Image-Charts assemblers read it (null and empty are both "no
    /// field").</summary>
    internal string? FieldOf(string channel) => Encoding(channel)?.Field is { Length: > 0 } field ? field : null;

    /// <summary>
    /// Whether the spec alone decides <see cref="Of"/> for <paramref name="channel"/>, so that no rows can change it: no
    /// usable field (<see cref="FieldType.Absent"/>, or quantitative for a <c>count</c>), an <c>aggregate</c>
    /// (quantitative), or an explicit <c>type</c> other than <c>quantitative</c>. Upstream an explicit type replaces the
    /// decision of the semantic type and the values, and the ISO date hack turns only quantitative into temporal
    /// (resolve-semantics.ts:566-583 of flint-chart 1.2.2); an aggregate makes the channel quantitative (:602-608, :700-707).
    /// Left to the rows: a field without type or aggregate, and an explicit quantitative type.
    /// </summary>
    internal bool SpecDecided(string channel)
    {
        if (Encoding(channel) is not { Field.Length: > 0 } e)
        {
            return true;
        }

        return e.Aggregate is { Name.Length: > 0 } || e.Type?.Name is { Length: > 0 } and not "quantitative";
    }

    /// <summary>Whether the spec alone decides <see cref="Tri.IsContinuous"/> of the channel: as <see cref="SpecDecided"/>, and
    /// an explicit quantitative type, which ISO date-time values can only turn temporal, continuous too.</summary>
    internal bool ContinuityDecided(string channel) => SpecDecided(channel) || Encoding(channel)?.Type?.Name == "quantitative";

    /// <summary><c>sem[ch]?.type</c>.</summary>
    internal FieldType Of(string channel)
    {
        if (!cache.TryGetValue(channel, out var type))
        {
            type = Resolve(channel);
            cache[channel] = type;
        }

        return type;
    }

    internal (JsonNode? Value, bool Present)[] Values(string field) =>
        rows.Select(r => (Js.Get(r, field, out var present), present)).ToArray();

    /// <summary>The supplied semantic type name of a field (<c>""</c> when none).</summary>
    internal string SuppliedSemanticType(string field) =>
        input.SemanticTypes is { } types && types.TryGetValue(field, out var annotation) && annotation?.Type.Name is { } name ? name : string.Empty;

    private FieldType Resolve(string channel)
    {
        if (Encoding(channel) is not { } e)
        {
            return FieldType.Absent;
        }

        if (string.IsNullOrEmpty(e.Field))
        {
            return e.Aggregate?.Name == "count" ? FieldType.Quantitative : FieldType.Absent;
        }

        var field = e.Field;
        var values = Values(field);
        var supplied = SuppliedSemanticType(field);
        var semanticType = supplied.Length > 0 ? supplied : ImplicitYear(field, values);
        // Upstream decides on the values as the chart holds them: a YearMonth 202501 is "2025-01" (parseTemporalByType).
        if (TemporalParse.HasParsers(semanticType))
        {
            values = [.. values.Select(v => TemporalParse.Parse(v.Value, semanticType) is { } parsed ? (JsonValue.Create(parsed), true) : v)];
        }

        var resolved = ResolveEncodingType(semanticType, values, channel);

        if (e.Type?.Name is { Length: > 0 } explicitType)
        {
            resolved = explicitType switch
            {
                "quantitative" => FieldType.Quantitative,
                "nominal" => FieldType.Nominal,
                "ordinal" => FieldType.Ordinal,
                "temporal" => FieldType.Temporal,
                _ => FieldType.Other,
            };
        }
        else if (channel is "column" or "row" && resolved is not (FieldType.Nominal or FieldType.Ordinal))
        {
            // Upstream keeps nominal and ordinal and makes everything else nominal; both are categorical, which is all a
            // rule distinguishes, so an unknown type is categorical here too.
            resolved = FieldType.Nominal;
        }

        if (resolved == FieldType.Quantitative && LooksLikeIsoDateTimes(field))
        {
            resolved = FieldType.Temporal;
        }

        if (e.Aggregate is { Name.Length: > 0 })
        {
            resolved = FieldType.Quantitative;
        }

        return resolved;
    }

    /// <summary>The first 15 rows' defined values all look like ISO date-times (upstream turns quantitative into temporal).</summary>
    private bool LooksLikeIsoDateTimes(string field)
    {
        var sample = rows.Take(15).Select(r => Js.Get(r, field, out var present) is var v && !Js.IsNullish(v, present) ? Js.ToJsString(v) : null)
            .Where(v => v is not null).ToArray();
        return sample.Length > 0 && sample.All(v => IsoDateTime().IsMatch(Js.Trim(v!)));
    }

    private FieldType ResolveEncodingType(string semanticType, (JsonNode? Value, bool Present)[] values, string channel)
    {
        // A registered type without candidates has no registry category, as upstream's visEncodings[0] ?? null.
        if (semanticType.Length > 0 && CatalogTables.SemanticTypes.TryGetValue(semanticType, out var candidates) && candidates.Length > 0)
        {
            if (candidates.Length > 1)
            {
                return Disambiguate(candidates, channel, values);
            }

            switch (candidates[0])
            {
                case "quantitative":
                    var nonNull = values.Where(v => !Js.IsNullish(v.Value, v.Present)).ToArray();
                    var allNumeric = nonNull.Length > 0 && nonNull.All(v => Js.Kind(v.Value) == JsonValueKind.Number
                        || (Js.Kind(v.Value) == JsonValueKind.String && !double.IsNaN(Js.ToNumber(v.Value)) && Js.Trim(v.Value!.GetValue<string>()).Length > 0));
                    return allNumeric ? FieldType.Quantitative : FromCategory(InferVisCategory(values));
                case "temporal":
                    return TemporalEncoding(channel, values, fromRegistry: true);
                case "ordinal":
                    return OrdinalGuards(channel, values, fromRegistry: true);
                default:
                    return FromCategory(candidates[0]);
            }
        }

        return InferVisCategory(values) switch
        {
            "temporal" => TemporalEncoding(channel, values, fromRegistry: false),
            "quantitative" => FieldType.Quantitative,
            "nominal" => FieldType.Nominal,
            _ => FieldType.Unknown,
        };
    }

    /// <summary><c>visCategoryToVLType</c>; null (undecided) is unknown.</summary>
    private static FieldType FromCategory(string? category) => category switch
    {
        "quantitative" or "geographic" => FieldType.Quantitative,
        "ordinal" => FieldType.Ordinal,
        "temporal" => FieldType.Temporal,
        null => FieldType.Unknown,
        _ => FieldType.Nominal,
    };

    private FieldType Disambiguate(string[] candidates, string channel, (JsonNode? Value, bool Present)[] values)
    {
        bool Has(string c) => candidates.Contains(c);
        if (Has("temporal") && Has("ordinal"))
        {
            return TemporalEncoding(channel, values, fromRegistry: true);
        }

        if (Has("quantitative") && Has("ordinal"))
        {
            return channel switch
            {
                "color" or "group" => DistinctCount(values) <= 12 ? FieldType.Ordinal : FieldType.Quantitative,
                "column" or "row" => FieldType.Ordinal,
                _ => FieldType.Quantitative,
            };
        }

        if (Has("quantitative") && Has("geographic"))
        {
            return FieldType.Quantitative;
        }

        if (Has("ordinal") && Has("nominal"))
        {
            return channel is "color" or "group" ? FieldType.Nominal : FieldType.Ordinal;
        }

        return FromCategory(candidates[0]);
    }

    /// <summary>
    /// Whether <c>convertTemporalData</c> finds a temporal key among <paramref name="keys"/> (the keys of the first row): a
    /// supplied or implicit semantic type whose registry category is temporal, <c>Decade</c>, or values that infer as
    /// temporal. Null when only <c>Date.parse</c> could decide.
    /// </summary>
    internal bool? HasTemporalKey(IEnumerable<string> keys)
    {
        var undecided = false;
        foreach (var key in keys)
        {
            switch (IsTemporalKey(key))
            {
                case true:
                    return true;
                case null:
                    undecided = true;
                    break;
            }
        }

        return undecided ? null : false;
    }

    /// <summary>The <c>temporalKeys</c> test of <c>convertTemporalData</c> (src/core/resolve-semantics.ts:453-458 of
    /// flint-chart 1.2.2) for one key: its semantic type (<see cref="EffectiveSemanticType"/>) has the registry category
    /// temporal or is <c>Decade</c>, or its values infer as temporal. Null when only <c>Date.parse</c> could decide.</summary>
    private bool? IsTemporalKey(string key)
    {
        var semanticType = EffectiveSemanticType(key);
        if (semanticType == "Decade"
            || (CatalogTables.SemanticTypes.TryGetValue(semanticType, out var candidates) && candidates is ["temporal", ..]))
        {
            return true;
        }

        return InferVisCategory(Values(key)) switch
        {
            "temporal" => true,
            null => null,
            _ => false,
        };
    }

    /// <summary><c>toTypeString(semanticTypes[key]) || inferImplicitSemanticType(key, values)</c> (src/core/resolve-semantics.ts:449-452
    /// of flint-chart 1.2.2).</summary>
    private string EffectiveSemanticType(string key) =>
        SuppliedSemanticType(key) is { Length: > 0 } supplied ? supplied : ImplicitYear(key, Values(key));

    private readonly Dictionary<string, (JsonNode? Value, bool Present)[]?> table = new(StringComparer.Ordinal);

    /// <summary>
    /// <c>row[field]</c> of every row of the table that <c>assembleExcel</c> passes to its templates (src/excel/assemble.ts:228,
    /// :243, :251-260 (call :252) of flint-chart 1.2.2): <c>convertTemporalData</c> (src/core/resolve-semantics.ts:441-502) writes each value of
    /// a temporal key of the first row as a string (<see cref="TemporalParse.Converted"/>: since flint-chart 1.1.0 an ISO
    /// timestamp at midnight is its date under a calendar grain whatever its zone, and a zoneless one is written with seconds
    /// and <c>T</c>), into every row, and leaves every other key as given. Null when only <c>Date.parse</c> could tell whether
    /// <paramref name="field"/> is temporal and the conversion would change one of its values.
    /// </summary>
    internal (JsonNode? Value, bool Present)[]? TableValues(string field)
    {
        if (!table.TryGetValue(field, out var column))
        {
            column = rows is [JsonObject first, ..] && first.ContainsKey(field) ? Converted(field) : Values(field);
            table[field] = column;
        }

        return column;
    }

    private (JsonNode? Value, bool Present)[]? Converted(string field)
    {
        var values = Values(field);
        var temporal = IsTemporalKey(field);
        if (temporal == false)
        {
            return values;
        }

        var semanticType = EffectiveSemanticType(field);
        var converted = values.Select(v => TemporalParse.Converted(v.Value, v.Present, semanticType)).ToArray();
        if (temporal == true)
        {
            return [.. converted.Select(s => ((JsonNode?)JsonValue.Create(s), true))];
        }

        // Undecided: the answer does not matter when the conversion leaves every value as it is (a string of its own).
        return values.Select((v, i) => v.Present && Js.Kind(v.Value) == JsonValueKind.String && v.Value!.GetValue<string>() == converted[i]).All(same => same)
            ? values
            : null;
    }

    /// <summary>
    /// The calendar grain <c>convertTemporalData</c> reads <paramref name="field"/> under (src/core/resolve-semantics.ts:467
    /// of flint-chart 1.2.2, since 1.1.0), so that an ISO timestamp of it at midnight is its date whatever its zone: its
    /// effective semantic type when that is a calendar grain (<see cref="TemporalParse.IsCalendarGrain"/>) and the field is
    /// a temporal key of the first row. Null otherwise, and where only <c>Date.parse</c> could tell whether the key is
    /// temporal.
    /// </summary>
    internal string? CalendarGrain(string field) =>
        rows is [JsonObject first, ..] && first.ContainsKey(field) && EffectiveSemanticType(field) is var semanticType
        && TemporalParse.IsCalendarGrain(semanticType) && IsTemporalKey(field) == true
            ? semanticType
            : null;

    /// <summary><c>new Set(data.map(r => r[field])).size</c>.</summary>
    internal int DistinctCount(string field) => DistinctCount(Values(field));

    private static int DistinctCount((JsonNode? Value, bool Present)[] values) => values.Select(v => Js.SetKey(v.Value, v.Present)).Distinct().Count();

    private FieldType TemporalEncoding(string channel, (JsonNode? Value, bool Present)[] values, bool fromRegistry)
    {
        if (channel is "size" or "column" or "row")
        {
            return FieldType.Ordinal;
        }

        if (channel is "color" or "group" && DistinctCount(values) <= 12)
        {
            return FieldType.Ordinal;
        }

        var parses = ValidateTemporalParsing(values, fromRegistry);
        if (parses == false)
        {
            return FieldType.Ordinal;
        }

        // A few dates along a row of bands are snapshots: ordinal (readsAsSnapshots).
        var snapshots = channel is "x" or "y" && BandedChartTypes.Contains(input.ChartSpec?.ChartType.Name ?? string.Empty)
            ? Snapshots.ReadAs(values.Where(v => v.Present).Select(v => v.Value))
            : false;
        return (parses, snapshots) switch
        {
            (true, true) => FieldType.Ordinal,
            (true, false) => FieldType.Temporal,
            _ => FieldType.TemporalOrOrdinal,
        };
    }

    /// <summary><c>BANDED_CHART_TYPES</c> (src/core/decisions.ts:66-69 of flint-chart 1.2.2).</summary>
    private static readonly HashSet<string> BandedChartTypes = new(StringComparer.Ordinal)
    {
        "Bar Chart", "Stacked Bar Chart", "Grouped Bar Chart", "Lollipop Chart", "Bar Table", "Waterfall Chart", "Pyramid Chart",
        "Heatmap", "Boxplot", "Violin Plot", "Strip Plot", "Ranged Dot Plot",
    };

    /// <summary><c>validateTemporalParsing</c>: up to 15 distinct defined values, enough of which look temporal.</summary>
    private static bool? ValidateTemporalParsing((JsonNode? Value, bool Present)[] values, bool fromRegistry)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var sample = new List<JsonNode?>();
        foreach (var (value, present) in values)
        {
            if (Js.IsNullish(value, present))
            {
                continue;
            }

            var key = (Js.Kind(value) switch
            {
                JsonValueKind.Number => "number:",
                JsonValueKind.String => "string:",
                JsonValueKind.True or JsonValueKind.False => "boolean:",
                _ => "object:",
            }) + Js.ToJsString(value);
            if (!seen.Add(key))
            {
                continue;
            }

            sample.Add(value);
            if (sample.Count >= 15)
            {
                break;
            }
        }

        if (sample.Count <= 1)
        {
            return false;
        }

        var looks = sample.Select(LooksTemporal).ToArray();
        var minimum = fromRegistry ? 0.3 : 0.5;
        var sure = looks.Count(l => l == true);
        var possible = sure + looks.Count(l => l is null);
        if ((double)sure / looks.Length >= minimum)
        {
            return true;
        }

        return (double)possible / looks.Length < minimum ? false : null;
    }

    private static bool? LooksTemporal(JsonNode? value)
    {
        switch (Js.Kind(value))
        {
            case JsonValueKind.Number:
                var n = Js.NumberOf(value!);
                return (n is >= 1500 and <= 2200 && n % 1 == 0) || n is > 864e5 and < 42e11;
            case JsonValueKind.String:
                var s = Js.Trim(value!.GetValue<string>());
                if (s.Length == 0)
                {
                    return false;
                }

                return FourDigits().IsMatch(s) ? true : Js.DateParses(s);
            default:
                return false;
        }
    }

    private FieldType OrdinalGuards(string channel, (JsonNode? Value, bool Present)[] values, bool fromRegistry)
    {
        var numeric = values.Where(v => !Js.IsNullish(v.Value, v.Present) && !double.IsNaN(Js.ToNumber(v.Value))).Select(v => Js.ToNumber(v.Value)).ToArray();
        if (numeric.Length > 0)
        {
            var unique = numeric.Select(d => d == 0 ? 0d : d).Distinct().Count();
            var hasFractions = numeric.Any(d => d % 1 != 0);
            if (!fromRegistry && hasFractions && unique > 20)
            {
                return FieldType.Quantitative;
            }

            if (!hasFractions && unique > 12 && channel is "color" or "group" or "x" or "y")
            {
                return FieldType.Quantitative;
            }
        }

        return FieldType.Ordinal;
    }

    /// <summary>
    /// <c>inferVisCategory</c>: <c>"nominal"</c>, <c>"quantitative"</c> or <c>"temporal"</c>, or null when only
    /// <c>Date.parse</c> could decide between temporal and nominal.
    /// </summary>
    internal static string? InferVisCategory((JsonNode? Value, bool Present)[] values)
    {
        if (values.Length == 0)
        {
            return "nominal";
        }

        var nonNull = values.Where(v => !Js.IsNullish(v.Value, v.Present)).Select(v => v.Value).ToArray();
        if (nonNull.Length == 0 || nonNull.All(v => Js.Kind(v) is JsonValueKind.True or JsonValueKind.False))
        {
            return "nominal";
        }

        if (nonNull.All(v => !double.IsNaN(Js.ToNumber(v))))
        {
            return "quantitative";
        }

        var dates = nonNull.Select(IsDate).ToArray();
        if (dates.Any(d => d == false))
        {
            return "nominal";
        }

        return dates.All(d => d == true) ? "temporal" : null;
    }

    /// <summary>The <c>isDate</c> of <c>inferVisCategory</c> (src/core/semantic-types.ts:280-284 of flint-chart 1.2.2, as of
    /// 1.0.0); a string is a date when <c>isUnambiguousDateString</c> holds: an <c>ISO_DATE</c> or US slash date that
    /// <c>Date.parse</c> reads, or a full date <c>parseTemporalByType</c> reads.</summary>
    private static bool? IsDate(JsonNode? value)
    {
        if (Js.Kind(value) == JsonValueKind.String)
        {
            var s = Js.Trim(value!.GetValue<string>());
            return Js.WideIsoDate().IsMatch(s) || UsSlashDate().IsMatch(s) ? Js.DateParses(s) : TemporalParse.IsDate(s);
        }

        // Date.parse(String(v)): V8 reads many bare numbers as dates, so a number is undecided.
        return Js.Kind(value) == JsonValueKind.Number ? null : Js.DateParses(Js.ToJsString(value));
    }

    /// <summary><c>inferImplicitSemanticType</c>: a field named with the token <c>year</c> whose values are distinct integer years.</summary>
    internal static string ImplicitYear(string field, (JsonNode? Value, bool Present)[] values)
    {
        var tokens = NonAlphanumeric().Split(CamelBoundary().Replace(field, "$1 $2").ToLowerInvariant()).Where(t => t.Length > 0);
        if (!tokens.Contains("year"))
        {
            return string.Empty;
        }

        var observed = values.Where(v => !Js.IsNullish(v.Value, v.Present) && !(Js.Kind(v.Value) == JsonValueKind.String && v.Value!.GetValue<string>().Length == 0)).ToArray();
        if (observed.Select(v => Js.ToJsString(v.Value)).Distinct(StringComparer.Ordinal).Count() <= 1)
        {
            return string.Empty;
        }

        return observed.All(v => Js.ToNumber(v.Value) is var n && n % 1 == 0 && n is >= 1500 and <= 2200) ? "Year" : string.Empty;
    }

    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]+)?(Z|[+-][0-9]{2}:[0-9]{2})?$", RegexOptions.CultureInvariant)]
    private static partial Regex IsoDateTime();

    [GeneratedRegex("^[0-9]{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex FourDigits();

    [GeneratedRegex(@"^[0-9]{1,2}/[0-9]{1,2}/[0-9]{4}\z", RegexOptions.CultureInvariant)]
    private static partial Regex UsSlashDate();

    [GeneratedRegex("([a-z0-9])([A-Z])", RegexOptions.CultureInvariant)]
    private static partial Regex CamelBoundary();

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonAlphanumeric();
}

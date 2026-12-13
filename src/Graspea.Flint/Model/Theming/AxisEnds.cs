using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint.Theming;

/// <summary>
/// Where a measure ruler's free ends fall (flint-chart 1.2): <c>guide</c> or <c>data</c> for every mark, assigned as a
/// string (<c>"data"</c>), or per mark kind (<c>new AxisEnds { Bars = "guide", Lines = "data" }</c>). The converter
/// owns the wire shape.
/// </summary>
[JsonConverter(typeof(AxisEndsConverter))]
public sealed class AxisEnds
{
    /// <summary>The object form; set its members with an object initializer.</summary>
    public AxisEnds()
    {
    }

    private AxisEnds(string keyword) => Keyword = keyword;

    /// <summary>The string form, <c>guide</c> or <c>data</c> for every mark; null in the object form.</summary>
    public string? Keyword { get; }

    /// <summary>The <c>bars</c> member: marks that stand on a baseline (bars, columns, areas).</summary>
    public string? Bars { get; init; }

    /// <summary>The <c>lines</c> member: lines and dots.</summary>
    public string? Lines { get; init; }

    /// <summary>Members of the object form this version does not model; written after the known members.</summary>
    public Dictionary<string, JsonElement>? Extensions { get; set; }

    /// <summary>The string form; null for a null string.</summary>
    /// <param name="keyword"><c>guide</c> or <c>data</c>.</param>
    [return: NotNullIfNotNull(nameof(keyword))]
    public static implicit operator AxisEnds?(string? keyword) => keyword is null ? null : new(keyword);
}

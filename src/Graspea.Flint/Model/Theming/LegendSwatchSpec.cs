using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint.Theming;

/// <summary>
/// The symbol beside each name in a key to categories (flint-chart 1.2): one symbol for every mark (<c>auto</c>,
/// <c>square</c>, <c>roundedSquare</c>, <c>circle</c>, <c>line</c>), assigned as a string (<c>"circle"</c>), or
/// a symbol or <c>auto</c> per mark family (<c>new LegendSwatchSpec { Line = "square" }</c>). The converter owns the wire shape.
/// </summary>
[JsonConverter(typeof(LegendSwatchSpecConverter))]
public sealed class LegendSwatchSpec
{
    /// <summary>The object form; set its members with an object initializer.</summary>
    public LegendSwatchSpec()
    {
    }

    private LegendSwatchSpec(string symbol) => Symbol = symbol;

    /// <summary>The string form: one symbol for every mark; null in the object form.</summary>
    public string? Symbol { get; }

    /// <summary>The <c>arc</c> member: the symbol of pie and donut slices.</summary>
    public string? Arc { get; init; }

    /// <summary>The <c>area</c> member: the symbol of area series.</summary>
    public string? Area { get; init; }

    /// <summary>The <c>bar</c> member: the symbol of bars and columns.</summary>
    public string? Bar { get; init; }

    /// <summary>The <c>line</c> member: the symbol of line series.</summary>
    public string? Line { get; init; }

    /// <summary>The <c>point</c> member: the symbol of dots.</summary>
    public string? Point { get; init; }

    /// <summary>Members of the object form this version does not model; written after the known members.</summary>
    public Dictionary<string, JsonElement>? Extensions { get; set; }

    /// <summary>The string form; null for a null string.</summary>
    /// <param name="symbol">The symbol, such as <c>circle</c>.</param>
    [return: NotNullIfNotNull(nameof(symbol))]
    public static implicit operator LegendSwatchSpec?(string? symbol) => symbol is null ? null : new(symbol);
}

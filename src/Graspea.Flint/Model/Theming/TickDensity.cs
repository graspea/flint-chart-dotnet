using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint.Theming;

/// <summary>
/// How finely a measure ruler is graduated (flint-chart 1.2): a keyword (<c>sparse</c>, <c>normal</c>, <c>dense</c>;
/// <see cref="Keyword"/>) or a fixed gap in px (<see cref="Number"/>). Assign either form directly, as a string
/// (<c>"dense"</c>) or a number (<c>40</c>). The converter owns the wire shape.
/// </summary>
[JsonConverter(typeof(TickDensityConverter))]
public sealed class TickDensity
{
    internal TickDensity(string? keyword, double? number)
    {
        Keyword = keyword;
        Number = number;
    }

    /// <summary>The keyword form; null when the number form is used.</summary>
    public string? Keyword { get; }

    /// <summary>The number form, a gap in px; null when the keyword form is used.</summary>
    public double? Number { get; }

    /// <summary>The keyword form; null for a null string.</summary>
    /// <param name="keyword">The keyword, such as <c>dense</c>.</param>
    [return: NotNullIfNotNull(nameof(keyword))]
    public static implicit operator TickDensity?(string? keyword) => keyword is null ? null : new(keyword, null);

    /// <summary>The number form.</summary>
    /// <param name="number">The gap between ticks in px.</param>
    public static implicit operator TickDensity(double number) => new(null, number);
}

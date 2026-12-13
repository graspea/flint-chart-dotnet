using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint;

/// <summary>
/// The <c>bins</c> of a colour encoding: a count of classes (<see cref="Count"/>; <c>0</c> keeps the ramp continuous) or
/// <c>auto</c> (<see cref="Keyword"/>), with which flint-chart 1.2 and later choose; flint-chart 1.1 ignores <c>auto</c>.
/// Assign either form directly, as a number (<c>5</c>) or a string (<c>"auto"</c>). The converter owns the wire shape.
/// </summary>
[JsonConverter(typeof(ColorBinsConverter))]
public sealed class ColorBins
{
    internal ColorBins(string? keyword, double? count)
    {
        Keyword = keyword;
        Count = count;
    }

    /// <summary>The keyword form, <c>auto</c>; null when the count form is used.</summary>
    public string? Keyword { get; }

    /// <summary>The count form; null when the keyword form is used.</summary>
    public double? Count { get; }

    /// <summary>The keyword form; null for a null string.</summary>
    /// <param name="keyword">The keyword, <c>auto</c>.</param>
    [return: NotNullIfNotNull(nameof(keyword))]
    public static implicit operator ColorBins?(string? keyword) => keyword is null ? null : new(keyword, null);

    /// <summary>The count form.</summary>
    /// <param name="count">The number of classes; <c>0</c> keeps the ramp continuous.</param>
    public static implicit operator ColorBins(double count) => new(null, count);
}

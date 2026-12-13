using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint;

/// <summary>A semantic annotation <c>unitPlacement</c> literal (flint-chart 1.2.0+): where a field's unit is written,
/// <c>title</c> (the default: in the axis title, the ticks carrying it only where no title is drawn), <c>ticks</c> (on the
/// axis labels) or <c>none</c> (nowhere). Any non-empty string is accepted and written verbatim, so values newer than this
/// library round-trip.</summary>
[JsonConverter(typeof(UnitPlacementConverter))]
public readonly partial record struct UnitPlacement
{
    /// <summary>Creates a value from its wire string.</summary>
    /// <param name="name">The literal.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
    public UnitPlacement(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
    }

    /// <summary>The wire string; null only for <c>default(UnitPlacement)</c>, which cannot be serialised.</summary>
    public string Name { get; }

    /// <summary>The wire string.</summary>
    /// <returns><see cref="Name"/>, or an empty string for <c>default(UnitPlacement)</c>.</returns>
    public override string ToString() => Name ?? string.Empty;
}

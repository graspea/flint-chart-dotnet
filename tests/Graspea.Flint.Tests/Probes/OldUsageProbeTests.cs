using Graspea.Flint.Tests.Support;

namespace Graspea.Flint.Tests.Probes;

public sealed class OldUsageProbeTests
{
    private const string Consumer = """
        using Graspea.Flint;
        using Graspea.Flint.Theming;

        public static class OldConsumer
        {
            public static object?[] Use()
            {
                var role = new AxisRole { TickDensity = "dense" };
                string? tickDensity = role.TickDensity;
                var legend = new ThemeLegend { Swatch = "circle" };
                string? swatch = legend.Swatch;
                var rows = new AssembleOptionsRowNamesAbove { Scale = 1.5 };
                double? rowsScale = rows.Scale;
                var theme = new ThemeCompileDefaultsRowNamesAbove { Scale = 1.5 };
                double? themeScale = theme.Scale;
                return new object?[] { tickDensity, swatch, rowsScale, themeScale };
            }
        }
        """;

    private const string BinsConsumer = """
        using Graspea.Flint;

        public static class OldBinsConsumer
        {
            public static double? Use()
            {
                var encoding = new ChartEncoding { Bins = 5 };
                double? bins = encoding.Bins;
                return bins;
            }
        }
        """;

    // source: docs/deprecations.md FLINT0002 (ChartEncoding.Bins keeps its shipped name and type beside ChartEncoding.BinsValue)
    [Test]
    public void OldBinsUsage_CompilesWithFlint0002Only()
    {
        var diagnostics = CompileProbe.Diagnostics(CompileProbe.LibraryLanguageVersion(), BinsConsumer);
        Assert.That(diagnostics.Select(d => d.Id), Is.EqualTo(new[] { "FLINT0002", "FLINT0002" }));
        Assert.That(diagnostics[0].GetMessage(), Does.Contain("Use ChartEncoding.BinsValue"));
    }

    // source: owner decision 2026-12 (a widened or removed generated option member keeps its shipped name and type, so old
    // usages compile with the deprecation warnings only); docs/versioning.md (signature changes only in a breaking window);
    // docs/deprecations.md. Typed locals: a changed type fails to compile even where an implicit conversion would accept it.
    [Test]
    public void OldGeneratedUsages_CompileWithDeprecationWarningsOnly()
    {
        var ids = CompileProbe.Diagnostics(CompileProbe.LibraryLanguageVersion(), Consumer).Select(d => d.Id).ToArray();
        Assert.That(ids.Distinct(), Is.SubsetOf(new[] { "FLINT0001", "FLINT0002" }));
    }
}

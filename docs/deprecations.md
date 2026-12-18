# Deprecations

Deprecated members compile with a warning and keep working. Each warning has a diagnostic id whose help link points to a section of this page: `[Obsolete(..., DiagnosticId = "FLINT0001", UrlFormat = "https://github.com/graspea/flint-chart-dotnet/blob/main/docs/deprecations.md#{0}")]` opens `deprecations.md#FLINT0001`. The policy is in [versioning.md](versioning.md) and [part 3 §8.4](design/03-sdk-versioning-runbook-tests-risks.md).

Anchor scheme:
- one section per diagnostic id, with the id as its heading and an explicit `<a id>` of the same id, so `#FLINT0001` and `#flint0001` both resolve;
- one table row per deprecated member, keyed by its C# name and, for generated members, the IR path from `generator/retired.json` or `generator/overrides.json`.

Both diagnostics are warnings, never errors. To silence one for a member you still need, use `#pragma warning disable FLINT0001` around the call or `<NoWarn>FLINT0001</NoWarn>` in the project.

<a id="FLINT0001"></a>

## FLINT0001

**The upstream flint-chart release removed the member.** flint-chart ignores the key, channel or value from that release on. The validator warns about a removed template property, channel, option value or semantic type ([validation-codes.md](validation-codes.md)); a removed option key that a generated options or theming class keeps is not reported. A removed template or theme preset makes the assembler throw, which the validator reports as an Error. The member stays until the next breaking window (an upstream minor before 1.0, an upstream major after it) and never less than one upstream minor line. The message names the version that removed it and, where upstream renamed it, the replacement.

| Member | IR path | Removed in flint-chart | Replacement | Deleted in |
|---|---|---|---|---|
| `AssembleOptionsRowNamesAbove.Scale` | `types.AssembleOptions.props[rowNamesAbove].type.props[scale]` | 1.2.0 | none: `Room` adds px where `scale` multiplied the band step | the next breaking window (flint-chart 2.0) |
| `Theming.ThemeCompileDefaultsRowNamesAbove.Scale` | `types.ThemeCompileDefaults.props[rowNamesAbove].type.props[scale]` | 1.2.0 | none: as above | the next breaking window (flint-chart 2.0) |

The generator emits the attribute from `generator/retired.json` ([generator.md](generator.md#retired-members)): a member upstream retires is kept under FLINT0001 while the pin is in the breaking line that retired it, and removed when the pin enters the next one. The sync pull request lists each retired member and what the SDK does with it under "Retired members"; the maintainer adds a row here for each one it keeps.

No member is deprecated under FLINT0001 in the flint-chart 0.5.1 and 1.0.0 lines. flint-chart 1.0.0, an upstream major, retired the `includeZero_x/y` and `logScale_x/y` properties of KPI Card and Map; their builder methods were deleted in that breaking window instead of kept under FLINT0001 (maintainer decision), and their `generator/retired.json` entries record it with `deletedIn: "1.0.0"`. The validator reports a key set through `Property(...)` as `retired_member`. The `CHANGELOG.md` entry lists them.

<a id="FLINT0002"></a>

## FLINT0002

**This package deprecated the member**: a hand-written member replaced by a better shape, a generated member upstream widened whose shipped name and type are kept beside the new property (`generator/overrides.json` `widened`, [generator.md](generator.md#widened-members)), or a generated name changed through `generator/overrides.json` after it shipped (the old name is kept when the rename sets `keepObsolete`). The message names the replacement.

| Member | Replacement | Deprecated in | Deleted in |
|---|---|---|---|
| `ChartEncoding.Scheme` | `ChartEncoding.ColorScheme` | `1.0.1.1-preview.2` | the release after it |
| `ChartEncoding.Bins` | `ChartEncoding.BinsValue` | `1.2.2.1-preview.1` | the release after it |
| `Theming.AxisRole.TickDensity` | `Theming.AxisRole.TickDensityValue` | `1.2.2.1-preview.1` | the release after it |
| `Theming.ThemeLegend.Swatch` | `Theming.ThemeLegend.SwatchValue` | `1.2.2.1-preview.1` | the release after it |

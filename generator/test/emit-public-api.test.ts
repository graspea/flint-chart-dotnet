import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { declaredPublicTypes, unshippedText } from '../src/emit/public-api.ts';
import { emptyResult } from '../src/emit/common.ts';
import { emitOptions } from '../src/emit/options.ts';
import { emptyOverrides } from '../src/overrides.ts';
import { syntheticIr } from './support/synthetic-ir.ts';

describe('emit/public-api', () => {
  const generated = () => {
    const r = emptyResult();
    r.apiLines = [
      'Graspea.Flint.AssembleOptions',
      'Graspea.Flint.AssembleOptions.AddTooltips.get -> bool?',
      'static readonly Graspea.Flint.ChartType.LineChart -> Graspea.Flint.ChartType',
      'const Graspea.Flint.FlintUpstream.Version = "0.5.1" -> string!',
    ];
    r.ownedTypes = ['Graspea.Flint.AssembleOptions', 'Graspea.Flint.FlintUpstream'];
    r.ownedConstantStructs = ['Graspea.Flint.ChartType'];
    return r;
  };

  // source: design §7.4 (public-api: writes only generated symbols not yet shipped; both files start with #nullable enable)
  it('adds the generated symbols that are not shipped, sorted ordinally, after #nullable enable', () => {
    const shipped = '#nullable enable\nGraspea.Flint.AssembleOptions\n';
    assert.equal(
      unshippedText(shipped, '#nullable enable\n', generated()),
      '#nullable enable\n' +
        'Graspea.Flint.AssembleOptions.AddTooltips.get -> bool?\n' +
        'const Graspea.Flint.FlintUpstream.Version = "0.5.1" -> string!\n' +
        'static readonly Graspea.Flint.ChartType.LineChart -> Graspea.Flint.ChartType\n',
    );
  });

  // source: design §3 (PublicAPI files list hand-written and generated symbols; the generator owns only its own lines)
  it('keeps hand-written lines and drops generated lines that vanished', () => {
    const unshipped =
      '#nullable enable\n' +
      'Graspea.Flint.ChartType.Name.get -> string!\n' +
      'static readonly Graspea.Flint.ChartType.GoneChart -> Graspea.Flint.ChartType\n' +
      'Graspea.Flint.AssembleOptions.Gone.get -> double?\n' +
      '~override Graspea.Flint.ChartType.Equals(object obj) -> bool\n';
    const text = unshippedText('#nullable enable\n', unshipped, generated());
    assert.ok(text.includes('Graspea.Flint.ChartType.Name.get -> string!\n'));
    assert.ok(text.includes('~override Graspea.Flint.ChartType.Equals(object obj) -> bool\n'));
    assert.ok(!text.includes('GoneChart'));
    assert.ok(!text.includes('AssembleOptions.Gone'));
  });

  // source: design §8.2 (the Chart.<Name> entries are generated members of the hand-written Chart class): the generator owns
  // every overload of an entry it emits, and the hand-written Chart.Of lines stay
  it('owns the overloads of generated members of hand-written types', () => {
    const result = emptyResult();
    result.apiLines = ['static Graspea.Flint.Chart.Line(Graspea.Flint.ChartData! data) -> Graspea.Flint.LineChartBuilder<object!>!'];
    result.ownedMembers = ['Graspea.Flint.Chart.Line', 'Graspea.Flint.Chart.Gone'];
    const unshipped =
      '#nullable enable\n' +
      'static Graspea.Flint.Chart.Gone<TRow>(System.Collections.Generic.IEnumerable<TRow>! rows) -> Graspea.Flint.GoneBuilder<TRow>!\n' +
      'static Graspea.Flint.Chart.Line(string! url) -> Graspea.Flint.LineChartBuilder<object!>!\n' +
      'static Graspea.Flint.Chart.Of(Graspea.Flint.ChartType chartType, Graspea.Flint.ChartData! data) -> Graspea.Flint.GenericChartBuilder<object!>!\n' +
      'static Graspea.Flint.Chart.LineX(string! url) -> Graspea.Flint.LineChartBuilder<object!>!\n';
    assert.equal(
      unshippedText('#nullable enable\n', unshipped, result),
      '#nullable enable\n' +
        'static Graspea.Flint.Chart.Line(Graspea.Flint.ChartData! data) -> Graspea.Flint.LineChartBuilder<object!>!\n' +
        'static Graspea.Flint.Chart.LineX(string! url) -> Graspea.Flint.LineChartBuilder<object!>!\n' +
        'static Graspea.Flint.Chart.Of(Graspea.Flint.ChartType chartType, Graspea.Flint.ChartData! data) -> Graspea.Flint.GenericChartBuilder<object!>!\n',
    );
  });

  // source: Microsoft.CodeAnalysis.PublicApiAnalyzers PublicApiAnalyzers.Help.md ("*REMOVED*" + the shipped line marks a
  // shipped symbol removed in this release) and docs/generator.md "Removed public API" (the generator writes the line for a
  // generated symbol it no longer emits or emits with another signature; a hand-written shipped symbol is not its line)
  it('writes a *REMOVED* line for each shipped generated line a fresh run no longer emits', () => {
    const shipped =
      '#nullable enable\n' +
      'Graspea.Flint.AssembleOptions\n' +
      'Graspea.Flint.AssembleOptions.AddTooltips.get -> bool?\n' +
      'Graspea.Flint.AssembleOptions.Gone.get -> double?\n' +
      'Graspea.Flint.AssembleOptions.Mode.get -> string?\n' +
      'Graspea.Flint.ChartType.Name.get -> string!\n' +
      'const Graspea.Flint.FlintUpstream.Version = "0.4.0" -> string!\n' +
      'static readonly Graspea.Flint.ChartType.GoneChart -> Graspea.Flint.ChartType\n';
    const result = generated();
    result.apiLines.push('Graspea.Flint.AssembleOptions.Mode.get -> Graspea.Flint.Mode?');
    assert.equal(
      unshippedText(shipped, '#nullable enable\n', result),
      '#nullable enable\n' +
        '*REMOVED*Graspea.Flint.AssembleOptions.Gone.get -> double?\n' +
        '*REMOVED*Graspea.Flint.AssembleOptions.Mode.get -> string?\n' +
        '*REMOVED*const Graspea.Flint.FlintUpstream.Version = "0.4.0" -> string!\n' +
        '*REMOVED*static readonly Graspea.Flint.ChartType.GoneChart -> Graspea.Flint.ChartType\n' +
        'Graspea.Flint.AssembleOptions.Mode.get -> Graspea.Flint.Mode?\n' +
        'const Graspea.Flint.FlintUpstream.Version = "0.5.1" -> string!\n' +
        'static readonly Graspea.Flint.ChartType.LineChart -> Graspea.Flint.ChartType\n',
    );
  });

  // source: docs/generator.md "Removed public API" (a *REMOVED* line of a generated symbol is the generator's: it goes when
  // the symbol is emitted again; one the generator cannot attribute, hand-written or of a type whose file is already gone,
  // stays, so a second run keeps what the first one wrote)
  it('drops its stale *REMOVED* lines and keeps the others', () => {
    const shipped =
      '#nullable enable\n' +
      'Graspea.Flint.AssembleOptions\n' +
      'Graspea.Flint.AssembleOptions.AddTooltips.get -> bool?\n' +
      'Graspea.Flint.ChartType.Old.get -> string!\n' +
      'Graspea.Flint.Theming.GoneType\n';
    const unshipped =
      '#nullable enable\n' +
      '*REMOVED*Graspea.Flint.AssembleOptions.AddTooltips.get -> bool?\n' +
      '*REMOVED*Graspea.Flint.ChartType.Old.get -> string!\n' +
      '*REMOVED*Graspea.Flint.Theming.GoneType\n';
    assert.equal(
      unshippedText(shipped, unshipped, generated()),
      '#nullable enable\n' +
        '*REMOVED*Graspea.Flint.ChartType.Old.get -> string!\n' +
        '*REMOVED*Graspea.Flint.Theming.GoneType\n' +
        'const Graspea.Flint.FlintUpstream.Version = "0.5.1" -> string!\n' +
        'static readonly Graspea.Flint.ChartType.LineChart -> Graspea.Flint.ChartType\n',
    );
  });

  // source: design §7.2 (each step is idempotent)
  it('is idempotent', () => {
    const once = unshippedText('#nullable enable\n', '#nullable enable\nGraspea.Flint.Channel\n', generated());
    assert.equal(unshippedText('#nullable enable\n', once, generated()), once);
  });

  // source: design §7.4 (the generator owns its generated lines): when a generated file is removed (an enum renamed through
  // overrides.json, a template retired upstream), the public types it declared are owned too, so their lines leave
  // PublicAPI.Unshipped.txt instead of staying behind as RS0017 errors
  it('reads the public types a generated file declares', () => {
    const content =
      '// <auto-generated/> flint-chart 0.5.1\n#nullable enable\n\nnamespace Graspea.Flint;\n\n' +
      '/// <summary>x</summary>\npublic enum RegressionRegressionMethod\n{\n    Default = 0,\n}\n\n' +
      'internal static class RegressionRegressionMethodValues\n{\n}\n\n' +
      'public sealed partial class RegressionBuilder<TRow> : ChartBuilder<RegressionBuilder<TRow>, TRow>\n{\n}\n';
    assert.deepEqual(declaredPublicTypes(content), ['Graspea.Flint.RegressionRegressionMethod', 'Graspea.Flint.RegressionBuilder<TRow>']);
    assert.deepEqual(declaredPublicTypes('namespace Graspea.Flint;\n\npublic static partial class Chart\n{\n}\n'), []);
    // source: the options emitter's open literal union files (a struct, and its converter)
    assert.deepEqual(declaredPublicTypes('namespace Graspea.Flint.Theming;\n\npublic readonly partial record struct PointInk\n{\n}\n'), ['Graspea.Flint.Theming.PointInk']);
    assert.deepEqual(
      declaredPublicTypes('namespace Graspea.Flint.Serialization;\n\npublic sealed class PointInkConverter : JsonConverter<PointInk>\n{\n}\n'),
      ['Graspea.Flint.Serialization.PointInkConverter'],
    );
    // source: the options emitter's discriminated union files (the abstract base and a derived class)
    assert.deepEqual(declaredPublicTypes('namespace Graspea.Flint;\n\npublic abstract partial class ChartUpdateOp\n{\n}\n'), ['Graspea.Flint.ChartUpdateOp']);
    assert.deepEqual(
      declaredPublicTypes('namespace Graspea.Flint;\n\npublic sealed partial class SetStyleOp : ChartUpdateOp\n{\n}\n'),
      ['Graspea.Flint.SetStyleOp'],
    );
  });

  // source: owner decision 2026-12 (a removed generated option member keeps its key and type: the facade pushes the shipped
  // lines, so no *REMOVED* line results); docs/generator.md "Retired members"
  it('writes no *REMOVED* line for a kept option member', () => {
    const ir = syntheticIr();
    ir.upstream.version = '1.2.1';
    ir.types = { AssembleOptions: { kind: 'object', props: [{ name: 'compatProbe', optional: true, type: { kind: 'object', props: [] } }] } };
    ir.retired = [
      {
        path: 'types.AssembleOptions.props[compatProbe].type.props[rowScale]',
        lastSeenIn: '1.1.1',
        retiredIn: '1.2.0',
        was: { name: 'rowScale', optional: true, type: { kind: 'number' } },
      },
    ];
    const shipped =
      '#nullable enable\n' +
      'Graspea.Flint.AssembleOptionsCompatProbe\n' +
      'Graspea.Flint.AssembleOptionsCompatProbe.RowScale.get -> double?\n' +
      'Graspea.Flint.AssembleOptionsCompatProbe.RowScale.set -> void\n';
    const text = unshippedText(shipped, '#nullable enable\n', emitOptions(ir, emptyOverrides()));
    assert.ok(!text.includes('*REMOVED*'));
    assert.ok(text.includes('Graspea.Flint.AssembleOptionsCompatProbe.RetainedRowScale.get -> double?\n'));
  });

  // source: owner decision 2026-12 (a widened generated member keeps its shipped name and type: the facade pushes the shipped
  // lines, so no *REMOVED* line results); docs/generator.md "Widened members"
  it('writes no *REMOVED* line for a widened member', () => {
    const ir = syntheticIr();
    ir.upstream.version = '1.2.1';
    ir.types = {
      AssembleOptions: {
        kind: 'object',
        props: [
          {
            name: 'compatProbe',
            optional: true,
            type: {
              kind: 'object',
              props: [
                { name: 'barStrength', optional: true, type: { kind: 'union', members: [{ kind: 'number' }, { kind: 'literal', value: 'max' }] } },
                { name: 'tickWeight', optional: true, type: { kind: 'union', members: [{ kind: 'literal', value: 'bold' }, { kind: 'number' }] } },
              ],
            },
          },
        ],
      },
    };
    const widened = (name: string, read: string, was: 'string' | 'double') => ({ name, read, was, widenedIn: '1.2.0' });
    const o = {
      ...emptyOverrides(),
      unions: { 'AssembleOptions.compatProbe.barStrength': 'Graspea.Flint.Theming.TypeWeight', 'AssembleOptions.compatProbe.tickWeight': 'Graspea.Flint.Theming.TypeWeight' },
      widened: {
        'AssembleOptions.compatProbe.barStrength': widened('BarStrengthValue', 'Number', 'double'),
        'AssembleOptions.compatProbe.tickWeight': widened('TickWeightValue', 'Keyword', 'string'),
      },
    };
    const shipped =
      '#nullable enable\n' +
      'Graspea.Flint.AssembleOptionsCompatProbe\n' +
      'Graspea.Flint.AssembleOptionsCompatProbe.TickWeight.get -> string?\n' +
      'Graspea.Flint.AssembleOptionsCompatProbe.BarStrength.get -> double?\n';
    const text = unshippedText(shipped, '#nullable enable\n', emitOptions(ir, o));
    assert.ok(!text.includes('*REMOVED*'));
    assert.ok(text.includes('Graspea.Flint.AssembleOptionsCompatProbe.TickWeightValue.get -> Graspea.Flint.Theming.TypeWeight?\n'));
  });
});

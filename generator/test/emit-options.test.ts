import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { emitOptions, optionClasses, retainedPaths } from '../src/emit/options.ts';
import { checkPropertyKinds } from '../src/emit/property-kinds.ts';
import { emptyOverrides, loadOverrides, parseOverrides, type Overrides } from '../src/overrides.ts';
import type { Ir, IrNamedType, IrProp, IrType } from '../src/ir.ts';
import type { RetiredEntry } from '../src/retired.ts';
import { syntheticIr } from './support/synthetic-ir.ts';

const crossSection: IrNamedType = {
  kind: 'union',
  members: [
    { kind: 'number' },
    { kind: 'object', props: [{ name: 'x', optional: false, type: { kind: 'number' } }] },
  ],
};

function irWith(types: Record<string, IrNamedType>): Ir {
  const ir = syntheticIr();
  ir.types = types;
  return ir;
}

function overrides(partial: Partial<Overrides>): Overrides {
  return { ...emptyOverrides(), ...partial };
}

/** The content of one emitted file, by its path under Generated/. */
const fileContent = (result: { files: { path: string; content: string }[] }, path: string): string => {
  const file = result.files.find((f) => f.path === path);
  assert.ok(file, `${path} was not emitted`);
  return file.content;
};

const options = (props: Extract<IrNamedType, { kind: 'object' }>['props'], doc?: string): IrNamedType =>
  doc ? { kind: 'object', doc, props } : { kind: 'object', props };

const GOLDEN = new URL('./golden/AssembleOptionsCompatProbe.g.cs', import.meta.url);
/** Compares with the golden file; UPDATE_GOLDEN=1 rewrites it first (review the diff, then commit it). */
const assertGolden = (actual: string) => {
  if (process.env.UPDATE_GOLDEN) writeFileSync(GOLDEN, actual);
  assert.equal(actual, readFileSync(GOLDEN, 'utf8'));
};
const PROBE = 'Graspea.Flint.AssembleOptionsCompatProbe';
const rowScaleEntry = (extra: Partial<RetiredEntry> = {}): RetiredEntry => ({
  path: 'types.AssembleOptions.props[compatProbe].type.props[rowScale]',
  lastSeenIn: '1.1.1',
  retiredIn: '1.2.0',
  was: { name: 'rowScale', optional: true, doc: 'A removed member.', type: { kind: 'number' } },
  ...extra,
});
const compatIr = (props: IrProp[], version = '1.2.1', retired: RetiredEntry[] = [rowScaleEntry()]): Ir => {
  const ir = irWith({ AssembleOptions: options([{ name: 'compatProbe', optional: true, type: { kind: 'object', props } }]) });
  ir.upstream.version = version;
  ir.retired = retired;
  return ir;
};
const widenedProps: IrProp[] = [
  { name: 'barStrength', optional: true, doc: 'A widened number member.', type: { kind: 'union', members: [{ kind: 'number' }, { kind: 'literal', value: 'max' }] } },
  { name: 'tickWeight', optional: true, doc: 'A widened string member.', type: { kind: 'union', members: [{ kind: 'literal', value: 'bold' }, { kind: 'number' }] } },
];
const compatOverrides = (extra: Partial<Overrides> = {}) =>
  overrides({
    unions: { 'AssembleOptions.compatProbe.barStrength': 'Graspea.Flint.Theming.TypeWeight', 'AssembleOptions.compatProbe.tickWeight': 'Graspea.Flint.Theming.TypeWeight' },
    widened: {
      'AssembleOptions.compatProbe.barStrength': { name: 'BarStrengthValue', read: 'Number', was: 'double', widenedIn: '1.2.0' },
      'AssembleOptions.compatProbe.tickWeight': { name: 'TickWeightValue', read: 'Keyword', was: 'string', widenedIn: '1.2.0' },
    },
    ...extra,
  });
const probeFile = (ir: Ir, o: Overrides) => fileContent(emitOptions(ir, o), 'Options/AssembleOptionsCompatProbe.g.cs');

describe('emit/options', () => {
  // source: design §7.4 (unions fail generation with the IR path unless overrides.json maps them) and §10.4 test 5a
  it('fails on continuousMarkCrossSection without an override, naming the IR path', () => {
    const ir = irWith({
      AssembleOptions: options([{ name: 'continuousMarkCrossSection', optional: true, type: crossSection }]),
    });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /AssembleOptions\.continuousMarkCrossSection/);
  });

  // source: design §7.4 type mapping and §4.1 member shape (JsonPropertyName, WhenWritingNull, Strict number handling,
  // closed-generic VerbatimKeyDictionaryConverter<T>, trailing Dictionary<string, JsonElement>? Extensions) and §10.4 test 5b
  it('emits the class with the override type, attributes and a trailing Extensions member', () => {
    const ir = irWith({
      AssembleOptions: options(
        [
          { name: 'addTooltips', optional: true, type: { kind: 'boolean' }, doc: 'Whether to add tooltips (default: false)' },
          { name: 'continuousMarkCrossSection', optional: true, type: crossSection },
          { name: 'labels', optional: true, type: { kind: 'record', value: { kind: 'string' } } },
          { name: 'mode', optional: true, type: { kind: 'literalUnion', values: ['fit', 'fill'] } },
        ],
        'Options for the assemblers.',
      ),
    });
    const result = emitOptions(
      ir,
      overrides({ unions: { 'AssembleOptions.continuousMarkCrossSection': 'Graspea.Flint.ContinuousMarkCrossSection' } }),
    );
    assert.deepEqual(result.files.map((f) => f.path), ['Json/FlintMapJsonContext.g.cs', 'Options/AssembleOptions.g.cs']);
    assert.equal(
      fileContent(result, 'Options/AssembleOptions.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint;

/// <summary>Options for the assemblers.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed partial class AssembleOptions
{
    /// <summary>Whether to add tooltips (default: false)</summary>
    [JsonPropertyName("addTooltips")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AddTooltips { get; set; }

    /// <summary>The <c>continuousMarkCrossSection</c> member.</summary>
    [JsonPropertyName("continuousMarkCrossSection")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Graspea.Flint.ContinuousMarkCrossSection? ContinuousMarkCrossSection { get; set; }

    /// <summary>The <c>labels</c> member.</summary>
    [JsonPropertyName("labels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(VerbatimKeyDictionaryConverter<string>))]
    public Dictionary<string, string>? Labels { get; set; }

    /// <summary>The <c>mode</c> member.</summary>
    /// <remarks>One of: <c>fit</c>, <c>fill</c>.</remarks>
    [JsonPropertyName("mode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Mode { get; set; }

    /// <summary>Members this version does not model, kept for round-trips; written after the known members.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}
`,
    );
    assert.deepEqual(result.apiLines, [
      'Graspea.Flint.AssembleOptions',
      'Graspea.Flint.AssembleOptions.AssembleOptions() -> void',
      'Graspea.Flint.AssembleOptions.AddTooltips.get -> bool?',
      'Graspea.Flint.AssembleOptions.AddTooltips.set -> void',
      'Graspea.Flint.AssembleOptions.ContinuousMarkCrossSection.get -> Graspea.Flint.ContinuousMarkCrossSection?',
      'Graspea.Flint.AssembleOptions.ContinuousMarkCrossSection.set -> void',
      'Graspea.Flint.AssembleOptions.Labels.get -> System.Collections.Generic.Dictionary<string!, string!>?',
      'Graspea.Flint.AssembleOptions.Labels.set -> void',
      'Graspea.Flint.AssembleOptions.Mode.get -> string?',
      'Graspea.Flint.AssembleOptions.Mode.set -> void',
      'Graspea.Flint.AssembleOptions.Extensions.get -> System.Collections.Generic.Dictionary<string!, System.Text.Json.JsonElement>?',
      'Graspea.Flint.AssembleOptions.Extensions.set -> void',
    ]);
  });

  // source: design §7.6 rule 6 and §10.4 test 5c (two members colliding after Pascal fail with both paths)
  it('fails with both IR paths when two members collide after Pascal', () => {
    const ir = irWith({
      AssembleOptions: options([
        { name: 'log_scale', optional: true, type: { kind: 'boolean' } },
        { name: 'logScale', optional: true, type: { kind: 'boolean' } },
      ]),
    });
    assert.throws(
      () => emitOptions(ir, emptyOverrides()),
      (e: Error) => e.message.includes('AssembleOptions.log_scale') && e.message.includes('AssembleOptions.logScale'),
    );
  });

  // source: design §7.4 (any/unknown fail generation unless overrides.json maps them) and §10.4 test 5d
  it('fails on an any member without an override and maps it to JsonNode with one', () => {
    const ir = irWith({ AssembleOptions: options([{ name: 'extra', optional: true, type: { kind: 'any' } }]) });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /AssembleOptions\.extra/);
    const content = fileContent(emitOptions(ir, overrides({ unions: { 'AssembleOptions.extra': 'JsonNode' } })), 'Options/AssembleOptions.g.cs');
    // source: design §5.1 table (pass-through values are written with WriteTo, never with the caller's options)
    assert.match(content, /\[JsonConverter\(typeof\(JsonNodePassThroughConverter\)\)\]\n    public JsonNode\? Extra \{ get; set; \}/);
  });

  // source: design §7.4 property kind rule and §10.4 test 5e
  it('fails with both IR paths on a key that is binary on one backend and discrete on another', () => {
    const ir = syntheticIr();
    ir.catalog.chartTypes[0].backends.excel.properties = [
      { key: 'showPoints', label: 'Points', type: 'discrete', options: [{ label: 'Yes', value: true }] },
    ];
    assert.throws(
      () => checkPropertyKinds(ir, emptyOverrides()),
      (e: Error) =>
        e.message.includes('catalog.chartTypes[Line Chart].backends.vegalite.properties[showPoints]') &&
        e.message.includes('catalog.chartTypes[Line Chart].backends.excel.properties[showPoints]'),
    );
    assert.doesNotThrow(() => checkPropertyKinds(ir, overrides({ unions: { 'Line Chart/property/showPoints': 'JsonNode' } })));
  });

  // source: design §7.4 (nested object literal -> nested class <Parent><Prop>; refs to named types; T[] -> T[]?)
  it('emits nested object literals as <Parent><Prop> classes and arrays of named types', () => {
    const ir = irWith({
      ThemeSpec: options([
        { name: 'furniture', optional: true, type: { kind: 'array', element: { kind: 'ref', name: 'ThemeFurniture' } } },
        {
          name: 'interaction',
          optional: true,
          type: { kind: 'object', props: [{ name: 'tooltipFormat', optional: true, type: { kind: 'string' } }] },
        },
        { name: 'sizeRange', optional: true, type: { kind: 'tuple', elements: [{ kind: 'number' }, { kind: 'number' }] } },
      ]),
      ThemeFurniture: options([{ name: 'kind', optional: false, type: { kind: 'literalUnion', values: ['mastheadTab'] } }]),
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.deepEqual(result.files.map((f) => f.path), [
      'Json/FlintMapJsonContext.g.cs',
      'Theming/ThemeFurniture.g.cs',
      'Theming/ThemeSpec.g.cs',
      'Theming/ThemeSpecInteraction.g.cs',
    ]);
    const spec = fileContent(result, 'Theming/ThemeSpec.g.cs');
    assert.match(spec, /^namespace Graspea\.Flint\.Theming;$/m);
    assert.match(spec, /public ThemeFurniture\[\]\? Furniture \{ get; set; \}/);
    assert.match(spec, /public ThemeSpecInteraction\? Interaction \{ get; set; \}/);
    assert.match(spec, /public double\[\]\? SizeRange \{ get; set; \}/);
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeSpec.Furniture.get -> Graspea.Flint.Theming.ThemeFurniture![]?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeSpecInteraction.TooltipFormat.get -> string?'));
    assert.deepEqual(result.ownedTypes, [
      'Graspea.Flint.Theming.ThemeFurniture',
      'Graspea.Flint.Theming.ThemeSpec',
      'Graspea.Flint.Theming.ThemeSpecInteraction',
    ]);
  });

  // source: design §7.4 (one class per named type) and PublicAPI.txt (a member's type is written in the namespace its class
  // is declared in); flint-chart 1.0.0 d.ts AssembleOptions.canvasTreatment and ThemeCompileDefaults (extends
  // Partial<AssembleOptions>) reach one interface from both roots
  it('writes a named type reached from both roots with the namespace of its one class', () => {
    const ir = irWith({
      AssembleOptions: options([{ name: 'shared', optional: true, type: { kind: 'ref', name: 'Shared' } }]),
      ThemeSpec: options([{ name: 'compileDefaults', optional: true, type: { kind: 'ref', name: 'ThemeCompileDefaults' } }]),
      ThemeCompileDefaults: options([{ name: 'shared', optional: true, type: { kind: 'ref', name: 'Shared' } }]),
      Shared: options([{ name: 'on', optional: true, type: { kind: 'boolean' } }]),
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.ok(result.files.some((f) => f.path === 'Options/Shared.g.cs'));
    assert.ok(result.apiLines.includes('Graspea.Flint.AssembleOptions.Shared.get -> Graspea.Flint.Shared?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeCompileDefaults.Shared.get -> Graspea.Flint.Shared?'));
  });

  // source: docs/generator.md "Namespaces" (a named type reached from both roots goes to Graspea.Flint, like the
  // hand-written ContinuousMarkCrossSection, whichever root reaches it first; one reached from one root keeps its namespace)
  it('puts a named type reached from both roots into Graspea.Flint, independent of traversal order', () => {
    const obj = (name: string, type: IrType): IrProp => ({ name, optional: true, type });
    const ir = irWith({
      // Options reaches Shared at depth two, theming at depth one: the theming root plans it first.
      AssembleOptions: options([obj('inner', { kind: 'ref', name: 'OptionsInner' })]),
      OptionsInner: options([obj('shared', { kind: 'ref', name: 'Shared' })]),
      ThemeSpec: options([obj('shared', { kind: 'ref', name: 'Shared' }), obj('ink', { kind: 'ref', name: 'ThemeInk' })]),
      ThemeInk: options([obj('color', { kind: 'string' })]),
      Shared: options([
        obj('names', { kind: 'object', props: [obj('width', { kind: 'number' })] }),
        obj('mark', { kind: 'ref', name: 'SharedMark' }),
      ]),
      SharedMark: options([obj('size', { kind: 'number' })]),
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.deepEqual(result.files.map((f) => f.path), [
      'Json/FlintMapJsonContext.g.cs',
      'Options/AssembleOptions.g.cs',
      'Options/OptionsInner.g.cs',
      'Options/Shared.g.cs',
      'Options/SharedMark.g.cs',
      'Options/SharedNames.g.cs',
      'Theming/ThemeInk.g.cs',
      'Theming/ThemeSpec.g.cs',
    ]);
    assert.match(fileContent(result, 'Options/Shared.g.cs'), /^namespace Graspea\.Flint;$/m);
    assert.match(fileContent(result, 'Options/SharedNames.g.cs'), /^namespace Graspea\.Flint;$/m);
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeSpec.Shared.get -> Graspea.Flint.Shared?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.OptionsInner.Shared.get -> Graspea.Flint.Shared?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.Shared.Mark.get -> Graspea.Flint.SharedMark?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeSpec.Ink.get -> Graspea.Flint.Theming.ThemeInk?'));
    assert.deepEqual(result.ownedTypes, [
      'Graspea.Flint.AssembleOptions',
      'Graspea.Flint.OptionsInner',
      'Graspea.Flint.Shared',
      'Graspea.Flint.SharedMark',
      'Graspea.Flint.SharedNames',
      'Graspea.Flint.Theming.ThemeInk',
      'Graspea.Flint.Theming.ThemeSpec',
    ]);
  });

  // source: flint-chart 1.0.0 d.ts ChartAssemblyInput.interaction_spec (InteractionSpec { interactions: readonly
  // InteractionEntry[]; assistedTargeting?: boolean | AssistedTargetingOptions; … }) and docs/generator.md "Namespaces"
  // (the third root, Graspea.Flint in Generated/Interaction; its bool | object union through a unions override, so the
  // object member's interface is never planned)
  it('emits the InteractionSpec root into Graspea.Flint under Interaction/', () => {
    const obj = (name: string, type: IrType, optional = true): IrProp => ({ name, optional, type });
    const ir = irWith({
      InteractionSpec: options([
        obj('assistedTargeting', { kind: 'union', members: [{ kind: 'boolean' }, { kind: 'ref', name: 'AssistedTargetingOptions' }] }),
        obj('interactions', { kind: 'array', element: { kind: 'ref', name: 'InteractionEntry' } }, false),
      ]),
      InteractionEntry: options([obj('type', { kind: 'literalUnion', values: ['brush-x', 'select'] }, false)]),
      AssistedTargetingOptions: options([obj('maxDistance', { kind: 'number' })]),
    });
    const result = emitOptions(ir, overrides({ unions: { 'InteractionSpec.assistedTargeting': 'Graspea.Flint.AssistedTargeting' } }));
    assert.deepEqual(result.files.map((f) => f.path), [
      'Interaction/InteractionEntry.g.cs',
      'Interaction/InteractionSpec.g.cs',
      'Json/FlintMapJsonContext.g.cs',
    ]);
    assert.match(fileContent(result, 'Interaction/InteractionSpec.g.cs'), /^namespace Graspea\.Flint;$/m);
    assert.ok(result.apiLines.includes('Graspea.Flint.InteractionSpec.AssistedTargeting.get -> Graspea.Flint.AssistedTargeting?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.InteractionSpec.Interactions.get -> Graspea.Flint.InteractionEntry![]?'));
    assert.ok(result.apiLines.includes('Graspea.Flint.InteractionEntry.Type.get -> string?'));
  });

  // source: design §7.4 (structurally identical {width,height} -> ChartSize via overrides.json)
  it('maps a dedup path to ChartSize and refuses a dedup path of another shape', () => {
    const size = {
      kind: 'object' as const,
      props: [
        { name: 'height', optional: false, type: { kind: 'number' as const } },
        { name: 'width', optional: false, type: { kind: 'number' as const } },
      ],
    };
    const ir = irWith({ AssembleOptions: options([{ name: 'facetFixedPadding', optional: true, type: size }]) });
    const dedup = overrides({ dedup: { 'Graspea.Flint.ChartSize': ['AssembleOptions.facetFixedPadding'] } });
    assert.match(fileContent(emitOptions(ir, dedup), 'Options/AssembleOptions.g.cs'), /public Graspea\.Flint\.ChartSize\? FacetFixedPadding \{ get; set; \}/);
    size.props.pop();
    assert.throws(() => emitOptions(ir, dedup), /AssembleOptions\.facetFixedPadding/);
  });

  // source: design §7.4 (Partial<X> -> X; mapped types fail unless overrides.json accepts them, here as a flattened class)
  it('flattens an accepted mapped type into <Parent><Prop> and fails without the override', () => {
    const ir = irWith({
      ThemeSpec: options([
        { name: 'label', optional: true, type: { kind: 'string' } },
        { name: 'variants', optional: true, type: { kind: 'array', element: { kind: 'ref', name: 'ThemeVariant' } } },
      ]),
      ThemeVariant: options([
        {
          name: 'then',
          optional: false,
          type: { kind: 'mapped', text: 'Partial<Omit<ThemeSpec, "label">>', props: [{ name: 'marks', optional: true, type: { kind: 'string' } }] },
        },
        { name: 'base', optional: true, type: { kind: 'partial', of: { kind: 'ref', name: 'ThemeSpec' } } },
      ]),
    });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /ThemeVariant\.then/);
    const result = emitOptions(ir, overrides({ flatten: ['ThemeVariant.then'] }));
    assert.deepEqual(result.files.map((f) => f.path), [
      'Json/FlintMapJsonContext.g.cs',
      'Theming/ThemeSpec.g.cs',
      'Theming/ThemeVariant.g.cs',
      'Theming/ThemeVariantThen.g.cs',
    ]);
    const variant = fileContent(result, 'Theming/ThemeVariant.g.cs');
    assert.match(variant, /public ThemeVariantThen\? Then \{ get; set; \}/);
    assert.match(variant, /public ThemeSpec\? Base \{ get; set; \}/);
  });

  // source: design §7.4 (a record of unknown values needs an explicit JsonNode mapping; map members get the converter)
  it('emits nested records with the closed-generic converter of the value type', () => {
    const ir = irWith({
      ThemeSpec: options([{ name: 'chartDefaults', optional: true, type: { kind: 'ref', name: 'ThemeChartDefaults' } }]),
      ThemeChartDefaults: { kind: 'record', value: { kind: 'record', value: { kind: 'unknown' } } },
    });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /ThemeChartDefaults\{\*\}\{\*\}/);
    const content = fileContent(emitOptions(ir, overrides({ unions: { 'ThemeChartDefaults{*}{*}': 'JsonNode' } })), 'Theming/ThemeSpec.g.cs');
    assert.match(content, /\[JsonConverter\(typeof\(VerbatimKeyDictionaryConverter<Dictionary<string, JsonNode\?>>\)\)\]/);
    assert.match(content, /public Dictionary<string, Dictionary<string, JsonNode\?>>\? ChartDefaults \{ get; set; \}/);
  });

  // source: design §5.1 (map values are serialised through the library's own source-generated metadata, so every
  // converter argument must be registered in a library context; the emitter that writes the converter owns the
  // registration, in its own context because System.Text.Json reads [JsonSerializable] from one declaration only)
  it('registers every map value type of the generated members in FlintMapJsonContext', () => {
    const ir = irWith({
      ThemeSpec: options([
        { name: 'chartDefaults', optional: true, type: { kind: 'ref', name: 'ThemeChartDefaults' } },
        { name: 'foos', optional: true, type: { kind: 'record', value: { kind: 'ref', name: 'ThemeFoo' } } },
        { name: 'labels', optional: true, type: { kind: 'record', value: { kind: 'string' } } },
      ]),
      ThemeChartDefaults: { kind: 'record', value: { kind: 'record', value: { kind: 'unknown' } } },
      ThemeFoo: options([{ name: 'bars', optional: true, type: { kind: 'record', value: { kind: 'string' } } }]),
    });
    const result = emitOptions(ir, overrides({ unions: { 'ThemeChartDefaults{*}{*}': 'JsonNode' } }));
    assert.equal(
      fileContent(result, 'Json/FlintMapJsonContext.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.Text.Json.Serialization;

namespace Graspea.Flint.Serialization;

/// <summary>Map value types of the generated members, resolved by <see cref="VerbatimKeyDictionaryConverter{T}"/>.</summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, NumberHandling = JsonNumberHandling.Strict)]
[JsonSerializable(typeof(Graspea.Flint.Theming.ThemeFoo))]
[JsonSerializable(typeof(System.Collections.Generic.Dictionary<string, System.Text.Json.Nodes.JsonNode?>))]
[JsonSerializable(typeof(string))]
internal sealed partial class FlintMapJsonContext : JsonSerializerContext;
`,
    );
    assert.ok(!result.apiLines.some((l) => l.includes('FlintMapJsonContext')));
  });

  // source: flint-chart 1.0.0 d.ts ThemeInk.series.categoricalByCount (`Record<number, string[]>`); maintainer decision on
  // the flint-chart 1.0.0 sync: a number-keyed record is Dictionary<int, T>, its keys written as JSON strings
  it('emits a number-keyed record as an int-keyed map with the int-key converter', () => {
    const ir = irWith({
      ThemeSpec: options([{ name: 'byCount', optional: true, type: { kind: 'record', key: 'number', value: { kind: 'array', element: { kind: 'string' } } } }]),
    });
    const result = emitOptions(ir, emptyOverrides());
    const spec = fileContent(result, 'Theming/ThemeSpec.g.cs');
    assert.match(spec, /\[JsonConverter\(typeof\(IntKeyDictionaryConverter<string\[\]>\)\)\]\n    public Dictionary<int, string\[\]>\? ByCount \{ get; set; \}/);
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeSpec.ByCount.get -> System.Collections.Generic.Dictionary<int, string![]!>?'));
    assert.match(fileContent(result, 'Json/FlintMapJsonContext.g.cs'), /\[JsonSerializable\(typeof\(string\[\]\)\)\]/);
  });

  // source: flint-chart 1.0.0 d.ts ThemeInk.series.byMark (`Partial<Record<SeriesMarkFamily, {single?; categorical?}>>`);
  // maintainer decision on the flint-chart 1.0.0 sync: one property per key, all of one shared value type, the upstream doc
  // kept on the member, unknown keys in Extensions
  it('emits a literal-keyed record as a class with one member per key and one shared value class', () => {
    const value: IrNamedType = { kind: 'object', props: [{ name: 'single', optional: true, type: { kind: 'string' } }] };
    const ir = irWith({
      ThemeSpec: options([{ name: 'byMark', optional: true, doc: 'Inks per mark family.', type: { kind: 'record', keys: ['line', 'step-area'], value } }]),
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.deepEqual(result.files.map((f) => f.path), [
      'Json/FlintMapJsonContext.g.cs',
      'Theming/ThemeSpec.g.cs',
      'Theming/ThemeSpecByMark.g.cs',
      'Theming/ThemeSpecByMarkValue.g.cs',
    ]);
    assert.match(fileContent(result, 'Theming/ThemeSpec.g.cs'), /\/\/\/ <summary>Inks per mark family\.<\/summary>\n(    \[.*\n)+    public ThemeSpecByMark\? ByMark \{ get; set; \}/);
    const byMark = fileContent(result, 'Theming/ThemeSpecByMark.g.cs');
    assert.match(byMark, /\[JsonPropertyName\("line"\)\]\n.*\n    public ThemeSpecByMarkValue\? Line \{ get; set; \}/);
    assert.match(byMark, /\[JsonPropertyName\("step-area"\)\]\n.*\n    public ThemeSpecByMarkValue\? StepArea \{ get; set; \}/);
    assert.match(byMark, /\[JsonExtensionData\]\n    public Dictionary<string, JsonElement>\? Extensions/);
    assert.match(fileContent(result, 'Theming/ThemeSpecByMarkValue.g.cs'), /public string\? Single \{ get; set; \}/);
    assert.ok(result.apiLines.includes('Graspea.Flint.Theming.ThemeSpecByMark.StepArea.get -> Graspea.Flint.Theming.ThemeSpecByMarkValue?'));
    assert.deepEqual(result.ownedTypes, ['Graspea.Flint.Theming.ThemeSpec', 'Graspea.Flint.Theming.ThemeSpecByMark', 'Graspea.Flint.Theming.ThemeSpecByMarkValue']);
  });

  // source: as above; a value of a named or scalar type needs no value class, and renames apply to the key members
  it('emits a literal-keyed record of a scalar value without a value class and renames a key member', () => {
    const ir = irWith({ ThemeSpec: options([{ name: 'gaps', optional: true, type: { kind: 'record', keys: ['bar', 'arc'], value: { kind: 'number' } } }]) });
    const result = emitOptions(ir, overrides({ renames: { 'ThemeSpec.gaps.arc': 'Slice' } }));
    assert.deepEqual(result.files.map((f) => f.path), ['Json/FlintMapJsonContext.g.cs', 'Theming/ThemeSpec.g.cs', 'Theming/ThemeSpecGaps.g.cs']);
    const gaps = fileContent(result, 'Theming/ThemeSpecGaps.g.cs');
    assert.match(gaps, /public double\? Bar \{ get; set; \}/);
    assert.match(gaps, /\[JsonPropertyName\("arc"\)\]\n.*\n    public double\? Slice \{ get; set; \}/);
  });

  // source: flint-chart 1.0.0 d.ts PointGeometry.ink and ThemeMarks.point.ink (both `'series' | 'text' | string`);
  // maintainer decision on the flint-chart 1.0.0 sync: an extensible string struct with a static readonly field per literal (like the constant structs),
  // an implicit conversion from string (null stays null) and a converter writing the plain string; identical literal sets
  // share one struct, named from the member and its owner's last path segment, the shortest name winning
  it('emits identical open literal unions as one string-backed struct named from the shortest owner and member', () => {
    const ink: IrNamedType = { kind: 'literalUnion', values: ['series', 'text'], open: true };
    const ir = irWith({
      ThemeSpec: options([
        { name: 'geometry', optional: true, type: { kind: 'ref', name: 'PointGeometry' } },
        { name: 'marks', optional: true, type: { kind: 'object', props: [{ name: 'point', optional: true, type: { kind: 'object', props: [{ name: 'ink', optional: true, doc: 'The ink of a dot.', type: ink }] } }] } },
      ]),
      PointGeometry: options([{ name: 'ink', optional: true, type: ink }]),
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.deepEqual(result.files.map((f) => f.path), [
      'Json/FlintMapJsonContext.g.cs',
      'Json/PointInkConverter.g.cs',
      'Theming/PointGeometry.g.cs',
      'Theming/PointInk.g.cs',
      'Theming/ThemeSpec.g.cs',
      'Theming/ThemeSpecMarks.g.cs',
      'Theming/ThemeSpecMarksPoint.g.cs',
    ]);
    assert.match(fileContent(result, 'Theming/PointGeometry.g.cs'), /\n    \[JsonPropertyName\("ink"\)\]\n.*\n    public PointInk\? Ink \{ get; set; \}/);
    assert.match(fileContent(result, 'Theming/ThemeSpecMarksPoint.g.cs'), /\/\/\/ <summary>The ink of a dot\.<\/summary>\n    \/\/\/ <remarks><c>series<\/c> \(<c>PointInk\.Series<\/c>\), <c>text<\/c> \(<c>PointInk\.Text<\/c>\) or any other string\.<\/remarks>\n(    \[.*\n)+    public PointInk\? Ink \{ get; set; \}/);
    const struct = fileContent(result, 'Theming/PointInk.g.cs');
    assert.match(struct, /^namespace Graspea\.Flint\.Theming;$/m);
    assert.match(struct, /\[JsonConverter\(typeof\(PointInkConverter\)\)\]\npublic readonly partial record struct PointInk\n/);
    assert.match(struct, /public static readonly PointInk Series = new\("series"\);/);
    assert.match(struct, /public static readonly PointInk Text = new\("text"\);/);
    assert.match(struct, /public static implicit operator PointInk\(string value\) => new\(value\);/);
    // a bare `null` here would bind to the string operator and throw (CS8625 under nullable)
    assert.match(struct, /public static implicit operator PointInk\?\(string\? value\) => value is null \? default\(PointInk\?\) : new PointInk\(value\);/);
    assert.match(struct, /public override string ToString\(\) => Value \?\? string\.Empty;/);
    const converter = fileContent(result, 'Json/PointInkConverter.g.cs');
    assert.match(converter, /^namespace Graspea\.Flint\.Serialization;$/m);
    assert.match(converter, /public sealed class PointInkConverter : JsonConverter<PointInk>/);
    for (const line of [
      'Graspea.Flint.Theming.PointGeometry.Ink.get -> Graspea.Flint.Theming.PointInk?',
      'Graspea.Flint.Theming.ThemeSpecMarksPoint.Ink.get -> Graspea.Flint.Theming.PointInk?',
      'Graspea.Flint.Theming.PointInk',
      'Graspea.Flint.Theming.PointInk.PointInk(string! value) -> void',
      'static readonly Graspea.Flint.Theming.PointInk.Series -> Graspea.Flint.Theming.PointInk',
      'static Graspea.Flint.Theming.PointInk.implicit operator Graspea.Flint.Theming.PointInk(string! value) -> Graspea.Flint.Theming.PointInk',
      'static Graspea.Flint.Theming.PointInk.implicit operator Graspea.Flint.Theming.PointInk?(string? value) -> Graspea.Flint.Theming.PointInk?',
      'Graspea.Flint.Serialization.PointInkConverter',
    ]) {
      assert.ok(result.apiLines.includes(line), line);
    }
    assert.ok(result.ownedTypes.includes('Graspea.Flint.Theming.PointInk') && result.ownedTypes.includes('Graspea.Flint.Serialization.PointInkConverter'));
  });

  // source: design §7.6 failure policy (two generated type names that coincide fail generation, naming both paths)
  it('fails when an open literal union struct takes the name of a generated class', () => {
    const ir = irWith({
      ThemeSpec: options([
        { name: 'ink', optional: true, type: { kind: 'literalUnion', values: ['series'], open: true } },
        { name: 'other', optional: true, type: { kind: 'ref', name: 'ThemeSpecInk' } },
      ]),
      ThemeSpecInk: options([]),
    });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /"ThemeSpecInk": ThemeSpecInk and ThemeSpec\.ink/);
  });

  // source: C# identifiers (a literal whose Pascal name is empty, or a member name the struct declares, cannot be a property)
  it('fails on an open literal union literal that gives no usable member name', () => {
    const ir = (values: string[]) => irWith({ ThemeSpec: options([{ name: 'ink', optional: true, type: { kind: 'literalUnion', values, open: true } }]) });
    assert.throws(() => emitOptions(ir(['#']), emptyOverrides()), /ThemeSpec\.ink/);
    assert.throws(() => emitOptions(ir(['value']), emptyOverrides()), /ThemeSpec\.ink.*Value/);
  });

  // source: design §5.1 (the converter always compiles against the context, so it exists without map members)
  it('emits FlintMapJsonContext with string alone when no member is a map', () => {
    const ir = irWith({ AssembleOptions: options([{ name: 'addTooltips', optional: true, type: { kind: 'boolean' } }]) });
    assert.match(fileContent(emitOptions(ir, emptyOverrides()), 'Json/FlintMapJsonContext.g.cs'), /\]\n\[JsonSerializable\(typeof\(string\)\)\]\ninternal sealed partial class FlintMapJsonContext/);
  });

  // source: design §7.5 (options overwritten by backends are documented) and §7.4 (ThemeCompileDefaults is
  // Partial<AssembleOptions> flattened, so its members are the same options and are overwritten the same way)
  it('remarks the ignored options on AssembleOptions and on ThemeCompileDefaults', () => {
    const member = { name: 'maxStretchX', optional: true, type: { kind: 'number' as const } };
    const ir = irWith({
      AssembleOptions: options([member]),
      ThemeSpec: options([{ name: 'compileDefaults', optional: true, type: { kind: 'ref', name: 'ThemeCompileDefaults' } }]),
      ThemeCompileDefaults: options([member]),
    });
    ir.catalog.ignoredOptions = { maxStretchX: ['vegalite', 'echarts'] };
    const remark = /\/\/\/ <remarks>Overwritten by the vegalite and echarts backends\.<\/remarks>\n    \[JsonPropertyName\("maxStretchX"\)\]/;
    const result = emitOptions(ir, emptyOverrides());
    assert.match(fileContent(result, 'Options/AssembleOptions.g.cs'), remark);
    assert.match(fileContent(result, 'Theming/ThemeCompileDefaults.g.cs'), remark);
  });

  // source: design §7.5 (docs overrides add facts the d.ts gets wrong)
  it('appends a docs override as a remark', () => {
    const ir = irWith({ AssembleOptions: options([{ name: 'maxStretch', optional: true, type: { kind: 'number' }, doc: 'Cap (default: 2)' }]) });
    const content = fileContent(emitOptions(ir, overrides({ docs: { 'AssembleOptions.maxStretch': 'The real default is 1.5.' } })), 'Options/AssembleOptions.g.cs');
    assert.match(content, /\/\/\/ <remarks>The real default is 1\.5\.<\/remarks>\n    \[JsonPropertyName\("maxStretch"\)\]/);
  });

  // source: design §7.4 (overrides are reviewed lines; one that matches nothing is a stale review)
  it('fails on an override path that matches no member', () => {
    const ir = irWith({ AssembleOptions: options([{ name: 'addTooltips', optional: true, type: { kind: 'boolean' } }]) });
    assert.throws(() => emitOptions(ir, overrides({ unions: { 'AssembleOptions.gone': 'JsonNode' } })), /AssembleOptions\.gone/);
  });

  // source: overrides.schema.json "pending" (entries written ahead for a flint-chart version not pinned yet may match
  // nothing; once the pin has the path they apply like any other entry)
  it('accepts a pending override path that matches nothing and applies it once the path exists', () => {
    const pending = overrides({ unions: { 'AssembleOptions.later': 'Graspea.Flint.ContinuousMarkCrossSection' }, pending: ['AssembleOptions.later'] });
    const without = irWith({ AssembleOptions: options([{ name: 'addTooltips', optional: true, type: { kind: 'boolean' } }]) });
    assert.doesNotThrow(() => emitOptions(without, pending));
    const withIt = irWith({ AssembleOptions: options([{ name: 'later', optional: true, type: crossSection }]) });
    assert.match(fileContent(emitOptions(withIt, pending), 'Options/AssembleOptions.g.cs'), /public Graspea\.Flint\.ContinuousMarkCrossSection\? Later/);
  });

  // source: overrides.schema.json "unions" (a C# type for a construct the type mapping cannot map): a member the mapping
  // maps keeps its type, and the entry matches nothing
  it('applies a unions override only to a member the type mapping cannot map', () => {
    const ir = irWith({ AssembleOptions: options([{ name: 'weight', optional: true, type: { kind: 'literalUnion', values: ['regular', 'bold'] } }]) });
    const entry = { unions: { 'AssembleOptions.weight': 'Graspea.Flint.Theming.TypeWeight' } };
    assert.throws(() => emitOptions(ir, overrides(entry)), /unions:AssembleOptions\.weight/);
    const content = fileContent(emitOptions(ir, overrides({ ...entry, pending: ['AssembleOptions.weight'] })), 'Options/AssembleOptions.g.cs');
    assert.match(content, /public string\? Weight \{ get; set; \}/);
  });
});

describe('emit/options: interaction presets', () => {
  const str = (name: string, optional = true): IrProp => ({ name, optional, type: { kind: 'string' } });
  const presetIr = () =>
    irWith({
      InteractionPresetOptions: options([
        { name: 'brush-x', optional: false, type: { kind: 'ref', name: 'SelectOptions' } },
        { name: 'group-focus', optional: false, type: { kind: 'ref', name: 'GroupFocusOptions' } },
        { name: 'lasso-select', optional: false, type: { kind: 'mapped', text: "Omit<SelectOptions, 'mode'>", props: [str('id'), str('match')] } },
      ]),
      SelectOptions: options([str('id'), str('match'), str('mode')]),
      GroupFocusOptions: options([str('groupBy', false), str('id')]),
    });
  const result = () => emitOptions(presetIr(), overrides({ flatten: ['InteractionPresetOptions.lasso-select'] }));

  // source: flint-chart 1.0.0 dist/interactive (InteractionPresetOptions maps each preset type to the options its factory
  // takes; InteractionPresetSpec omits id from them, and upstream rejects options.id; LassoSelectOptions =
  // Omit<SelectOptions, 'mode'>), docs/generator.md "Interaction presets"
  it('emits one options class per preset without id, and no class for the preset map', () => {
    const r = result();
    assert.ok(!r.files.some((f) => f.path === 'Interaction/InteractionPresetOptions.g.cs'));
    assert.ok(!fileContent(r, 'Interaction/SelectOptions.g.cs').includes('"id"'));
    assert.ok(fileContent(r, 'Interaction/LassoSelectOptions.g.cs').includes('public string? Match { get; set; }'));
    assert.ok(!fileContent(r, 'Interaction/LassoSelectOptions.g.cs').includes('"id"'));
    assert.ok(!r.ownedTypes.includes('Graspea.Flint.InteractionPresetOptions'));
  });

  // source: docs/generator.md "Interaction presets" (one InteractionEntry factory per preset, through a source-generated
  // context so trimming and AOT stay safe; a preset with a required option takes its options)
  it('emits one InteractionEntry factory per preset and the context they serialise through', () => {
    const r = result();
    const entry = fileContent(r, 'Interaction/InteractionEntry.Presets.g.cs');
    assert.ok(entry.includes(
      '    public static InteractionEntry BrushX(SelectOptions? options = null, string? id = null) =>\n' +
        '        Preset("brush-x", id, options is null ? null : JsonSerializer.SerializeToNode(options, InteractionPresetJsonContext.Default.SelectOptions));\n',
    ), entry);
    assert.ok(entry.includes('    public static InteractionEntry GroupFocus(GroupFocusOptions options, string? id = null) =>\n'));
    assert.ok(entry.includes('    public static InteractionEntry LassoSelect(LassoSelectOptions? options = null, string? id = null) =>\n'));
    assert.ok(r.apiLines.includes('static Graspea.Flint.InteractionEntry.GroupFocus(Graspea.Flint.GroupFocusOptions! options, string? id = null) -> Graspea.Flint.InteractionEntry!'));
    const context = fileContent(r, 'Json/InteractionPresetJsonContext.g.cs');
    assert.ok(context.includes('[JsonSerializable(typeof(Graspea.Flint.GroupFocusOptions))]\n[JsonSerializable(typeof(Graspea.Flint.LassoSelectOptions))]\n[JsonSerializable(typeof(Graspea.Flint.SelectOptions))]\n'));
  });

  // source: flint-chart 1.0.0 dist/interactive FilterControlsOptions.fields (`readonly (string | FilterFieldOptions)[]`):
  // no element type maps, so overrides.json maps the array as a whole
  it('maps an array of an unmappable union as a whole through unions', () => {
    const ir = irWith({
      InteractionPresetOptions: options([{ name: 'filter', optional: false, type: { kind: 'ref', name: 'FilterOptions' } }]),
      FilterOptions: options([{ name: 'fields', optional: true, type: { kind: 'array', element: { kind: 'union', members: [{ kind: 'string' }, { kind: 'number' }] } } }]),
    });
    assert.throws(() => emitOptions(ir, overrides({})), /FilterOptions\.fields\[\]: union/);
    const r = emitOptions(ir, overrides({ unions: { 'FilterOptions.fields': 'JsonNode' } }));
    assert.ok(fileContent(r, 'Interaction/FilterOptions.g.cs').includes('public JsonNode? Fields { get; set; }'));
  });
});

describe('emit/options: discriminated unions', () => {
  const lit = (value: string): IrType => ({ kind: 'literal', value });
  const req = (name: string, type: IrType, extra: Partial<IrProp> = {}): IrProp => ({ name, optional: false, type, ...extra });
  const opt = (name: string, type: IrType): IrProp => ({ name, optional: true, type });
  const str: IrType = { kind: 'string' };
  /** flint-chart 1.1.1 d.ts ChartUpdate { id; ops: readonly ChartUpdateOp[] }, two of the ChartUpdateOp members, shortened. */
  const updateIr = (extra: Record<string, IrNamedType> = {}) =>
    irWith({
      ChartUpdate: options([req('id', str), req('ops', { kind: 'array', element: { kind: 'ref', name: 'ChartUpdateOp' } })]),
      ChartUpdateOp: {
        kind: 'union',
        doc: 'One change to a chart.',
        members: [
          { kind: 'object', props: [req('op', lit('set-style')), req('value', { kind: 'ref', name: 'StyleSpec' })] },
          {
            kind: 'object',
            props: [
              req('name', str),
              req('op', lit('annotate-region'), { doc: 'A shaded stretch of the plot.' }),
              req('value', { kind: 'object', props: [opt('text', str)] }, { nullable: true }),
            ],
          },
        ],
      },
      StyleSpec: options([opt('opacity', { kind: 'number' })]),
      ...extra,
    });

  // source: docs/generator.md "Discriminated unions" (abstract base with a private protected
  // constructor, the abstract discriminator and the converter; one sealed derived class per member, named Pascal(literal)
  // + the alias's last word, the discriminator override first; Unknown<Alias>; both discriminator overrides with
  // JsonIgnoreCondition.Never, which IgnoreReadOnlyProperties cannot drop; the converter in Graspea.Flint.Serialization
  // and FlintUnionJsonContext with one entry per derived class); the ChartUpdate root goes to Graspea.Flint, Updates/
  it('emits a discriminated union as an abstract base, sealed derived classes, an unknown class and a converter', () => {
    const result = emitOptions(updateIr(), emptyOverrides());
    assert.deepEqual(result.files.map((f) => f.path), [
      'Json/ChartUpdateOpConverter.g.cs',
      'Json/FlintMapJsonContext.g.cs',
      'Json/FlintUnionJsonContext.g.cs',
      'Updates/AnnotateRegionOp.g.cs',
      'Updates/AnnotateRegionOpValue.g.cs',
      'Updates/ChartUpdate.g.cs',
      'Updates/ChartUpdateOp.g.cs',
      'Updates/SetStyleOp.g.cs',
      'Updates/StyleSpec.g.cs',
      'Updates/UnknownChartUpdateOp.g.cs',
    ]);
    assert.equal(
      fileContent(result, 'Updates/ChartUpdateOp.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint;

/// <summary>One change to a chart.</summary>
/// <remarks>
/// One of the classes told apart by <c>op</c>: <c>SetStyleOp</c> (<c>set-style</c>) and <c>AnnotateRegionOp</c> (<c>annotate-region</c>).
/// <c>UnknownChartUpdateOp</c> holds an <c>op</c> this version does not know.
/// </remarks>
[JsonConverter(typeof(ChartUpdateOpConverter))]
public abstract partial class ChartUpdateOp
{
    /// <summary>Only the generated classes derive from this class.</summary>
    private protected ChartUpdateOp()
    {
    }

    /// <summary>The <c>op</c> member, which names the class.</summary>
    [JsonPropertyName("op")]
    public abstract string Op { get; }
}
`,
    );
    assert.equal(
      fileContent(result, 'Updates/AnnotateRegionOp.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Graspea.Flint.Serialization;

namespace Graspea.Flint;

/// <summary>A shaded stretch of the plot.</summary>
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed partial class AnnotateRegionOp : ChartUpdateOp
{
    /// <summary>Always <c>annotate-region</c>.</summary>
    [JsonPropertyName("op")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public override string Op => "annotate-region";

    /// <summary>The <c>name</c> member.</summary>
    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }

    /// <summary>The <c>value</c> member.</summary>
    /// <remarks>Required upstream, where <c>null</c> is a value: an unset member is written as <c>null</c>.</remarks>
    [JsonPropertyName("value")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public AnnotateRegionOpValue? Value { get; set; }

    /// <summary>Members this version does not model, kept for round-trips; written after the known members.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}
`,
    );
    assert.match(fileContent(result, 'Updates/SetStyleOp.g.cs'), /\/\/\/ <summary>The <c>set-style<\/c> member of <c>ChartUpdateOp<\/c>\.<\/summary>\n\[JsonNumberHandling\(JsonNumberHandling\.Strict\)\]\npublic sealed partial class SetStyleOp : ChartUpdateOp\n/);
    assert.equal(
      fileContent(result, 'Updates/UnknownChartUpdateOp.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Graspea.Flint;

/// <summary>A <c>ChartUpdateOp</c> whose <c>op</c> this version does not know, kept for round-trips.</summary>
public sealed partial class UnknownChartUpdateOp : ChartUpdateOp
{
    /// <summary>Creates a value with the given <c>op</c>.</summary>
    /// <param name="op">The <c>op</c> string, written verbatim.</param>
    /// <exception cref="ArgumentNullException"><paramref name="op"/> is null.</exception>
    public UnknownChartUpdateOp(string op)
    {
        ArgumentNullException.ThrowIfNull(op);
        Op = op;
    }

    /// <summary>The <c>op</c> string, written verbatim.</summary>
    [JsonPropertyName("op")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public override string Op { get; }

    /// <summary>The other members, written after <c>op</c>.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extensions { get; set; }
}
`,
    );
    assert.equal(
      fileContent(result, 'Json/ChartUpdateOpConverter.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Graspea.Flint;

namespace Graspea.Flint.Serialization;

/// <summary>Reads and writes <see cref="ChartUpdateOp"/> by its <c>op</c> member. Infrastructure: public only so that a
/// host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ChartUpdateOpConverter : JsonConverter<ChartUpdateOp>
{
    /// <inheritdoc/>
    public override ChartUpdateOp Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        DiscriminatedUnion.Read<ChartUpdateOp>(ref reader, "op", static value => value switch
        {
            "set-style" => FlintUnionJsonContext.Default.SetStyleOp,
            "annotate-region" => FlintUnionJsonContext.Default.AnnotateRegionOp,
            _ => null,
        }, static (value, extensions) => new UnknownChartUpdateOp(value) { Extensions = extensions });

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ChartUpdateOp value, JsonSerializerOptions options)
    {
        if (value is UnknownChartUpdateOp unknown)
        {
            DiscriminatedUnion.WriteUnknown(writer, "op", unknown.Op, unknown.Extensions);
        }
        else
        {
            DiscriminatedUnion.Write(writer, value, FlintUnionJsonContext.Default);
        }
    }
}
`,
    );
    assert.equal(
      fileContent(result, 'Json/FlintUnionJsonContext.g.cs'),
      `// <auto-generated/> flint-chart 0.5.1
#nullable enable

using System.Text.Json.Serialization;

namespace Graspea.Flint.Serialization;

/// <summary>The derived classes of the generated discriminated unions, which their converters read and write through.</summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, NumberHandling = JsonNumberHandling.Strict)]
[JsonSerializable(typeof(Graspea.Flint.AnnotateRegionOp))]
[JsonSerializable(typeof(Graspea.Flint.SetStyleOp))]
internal sealed partial class FlintUnionJsonContext : JsonSerializerContext;
`,
    );
    for (const line of [
      'Graspea.Flint.ChartUpdate.Ops.get -> Graspea.Flint.ChartUpdateOp![]?',
      'Graspea.Flint.ChartUpdateOp',
      'abstract Graspea.Flint.ChartUpdateOp.Op.get -> string!',
      'Graspea.Flint.SetStyleOp',
      'Graspea.Flint.SetStyleOp.SetStyleOp() -> void',
      'override Graspea.Flint.SetStyleOp.Op.get -> string!',
      'Graspea.Flint.SetStyleOp.Value.get -> Graspea.Flint.StyleSpec?',
      'Graspea.Flint.AnnotateRegionOp.Value.get -> Graspea.Flint.AnnotateRegionOpValue?',
      'Graspea.Flint.UnknownChartUpdateOp',
      'Graspea.Flint.UnknownChartUpdateOp.UnknownChartUpdateOp(string! op) -> void',
      'override Graspea.Flint.UnknownChartUpdateOp.Op.get -> string!',
      'Graspea.Flint.UnknownChartUpdateOp.Extensions.get -> System.Collections.Generic.Dictionary<string!, System.Text.Json.JsonElement>?',
      'Graspea.Flint.UnknownChartUpdateOp.Extensions.set -> void',
      'Graspea.Flint.Serialization.ChartUpdateOpConverter',
      'Graspea.Flint.Serialization.ChartUpdateOpConverter.ChartUpdateOpConverter() -> void',
      'override Graspea.Flint.Serialization.ChartUpdateOpConverter.Read(ref System.Text.Json.Utf8JsonReader reader, System.Type! typeToConvert, System.Text.Json.JsonSerializerOptions! options) -> Graspea.Flint.ChartUpdateOp!',
      'override Graspea.Flint.Serialization.ChartUpdateOpConverter.Write(System.Text.Json.Utf8JsonWriter! writer, Graspea.Flint.ChartUpdateOp! value, System.Text.Json.JsonSerializerOptions! options) -> void',
    ]) {
      assert.ok(result.apiLines.includes(line), line);
    }
    assert.ok(!result.apiLines.some((l) => l.includes('SetStyleOp.Op.set') || l.includes('ChartUpdateOp.ChartUpdateOp()')));
    assert.deepEqual(result.ownedTypes, [
      'Graspea.Flint.AnnotateRegionOp',
      'Graspea.Flint.AnnotateRegionOpValue',
      'Graspea.Flint.ChartUpdate',
      'Graspea.Flint.ChartUpdateOp',
      'Graspea.Flint.Serialization.ChartUpdateOpConverter',
      'Graspea.Flint.SetStyleOp',
      'Graspea.Flint.StyleSpec',
      'Graspea.Flint.UnknownChartUpdateOp',
    ]);
  });

  // source: flint-chart 1.1.1 d.ts FreeformOverlayBody (`FreeformSvgBody | FreeformCloneBody`, told apart by `type`);
  // docs/generator.md "Discriminated unions" (a ref member keeps the interface's name, an inline one is Pascal(literal) +
  // the alias's last Pascal word unless renames["<Alias>[<literal>]"] names it)
  it('keeps the interface name of a ref member and names an inline member from the literal and the alias', () => {
    const ir = irWith({
      ChartUpdate: options([opt('body', { kind: 'array', element: { kind: 'ref', name: 'OverlayBody' } })]),
      OverlayBody: {
        kind: 'union',
        members: [{ kind: 'ref', name: 'SvgBody' }, { kind: 'object', props: [req('type', lit('text-box'))] }, { kind: 'ref', name: 'CloneBody' }],
      },
      SvgBody: options([req('content', str), req('type', lit('svg'))], 'SVG markup.'),
      CloneBody: options([opt('opacity', { kind: 'number' }), req('type', lit('clone'))]),
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.match(fileContent(result, 'Updates/SvgBody.g.cs'), /\/\/\/ <summary>SVG markup\.<\/summary>\n\[JsonNumberHandling\(JsonNumberHandling\.Strict\)\]\npublic sealed partial class SvgBody : OverlayBody\n\{\n    \/\/\/ <summary>Always <c>svg<\/c>\.<\/summary>\n    \[JsonPropertyName\("type"\)\]\n    \[JsonIgnore\(Condition = JsonIgnoreCondition\.Never\)\]\n    public override string Type => "svg";\n\n    \/\/\/ <summary>The <c>content<\/c> member\.<\/summary>\n/);
    assert.ok(fileContent(result, 'Updates/TextBoxBody.g.cs').includes('public sealed partial class TextBoxBody : OverlayBody\n'));
    assert.ok(fileContent(result, 'Updates/CloneBody.g.cs').includes('public sealed partial class CloneBody : OverlayBody\n'));
    assert.ok(fileContent(result, 'Json/OverlayBodyConverter.g.cs').includes('            "svg" => FlintUnionJsonContext.Default.SvgBody,\n            "text-box" => FlintUnionJsonContext.Default.TextBoxBody,\n            "clone" => FlintUnionJsonContext.Default.CloneBody,\n'));
    assert.ok(fileContent(result, 'Updates/UnknownOverlayBody.g.cs').includes('    public UnknownOverlayBody(string type)\n'));
    const renamed = emitOptions(ir, overrides({ renames: { 'OverlayBody[text-box]': 'TextBox' } }));
    assert.ok(fileContent(renamed, 'Updates/TextBox.g.cs').includes('public sealed partial class TextBox : OverlayBody\n'));
    assert.ok(!renamed.files.some((f) => f.path === 'Updates/TextBoxBody.g.cs'));
    assert.throws(() => emitOptions(ir, overrides({ renames: { 'OverlayBody[svg]': 'Svg' } })), /renames:OverlayBody\[svg\]/);
  });

  // source: overrides.schema.json "docs" (IR path of a type or type member -> remark text) and docs/generator.md
  // "Discriminated unions" (the base's path is the alias, an inline member's is <Alias>[<literal>]); an entry that
  // matches nothing fails generation
  it('appends a docs override on the union and on an inline member as a remark', () => {
    const result = emitOptions(
      updateIr(),
      overrides({ docs: { ChartUpdateOp: 'One operation of a chart update.', 'ChartUpdateOp[set-style]': 'Write it before the notes.' } }),
    );
    assert.ok(
      fileContent(result, 'Updates/ChartUpdateOp.g.cs').includes(
        '/// <remarks>\n/// One of the classes told apart by <c>op</c>: <c>SetStyleOp</c> (<c>set-style</c>) and <c>AnnotateRegionOp</c> (<c>annotate-region</c>).\n' +
          '/// <c>UnknownChartUpdateOp</c> holds an <c>op</c> this version does not know.\n///\n/// One operation of a chart update.\n/// </remarks>\n' +
          '[JsonConverter(typeof(ChartUpdateOpConverter))]\n',
      ),
    );
    assert.ok(
      fileContent(result, 'Updates/SetStyleOp.g.cs').includes(
        '/// <remarks>Write it before the notes.</remarks>\n[JsonNumberHandling(JsonNumberHandling.Strict)]\npublic sealed partial class SetStyleOp : ChartUpdateOp\n',
      ),
    );
    assert.throws(() => emitOptions(updateIr(), overrides({ docs: { OtherOp: 'Gone.' } })), /docs:OtherOp/);
  });

  // source: docs/generator.md "Discriminated unions" (a discriminated union: every member an object that declares one member
  // name as required with a string literal type, the literals distinct; any other named union fails with the unions message)
  it('fails on a named union that is not discriminated and maps it through unions', () => {
    const cases: Array<[string, IrNamedType]> = [
      ['no shared literal member', { kind: 'union', members: [{ kind: 'object', props: [req('op', lit('a'))] }, { kind: 'object', props: [req('kind', lit('b'))] }] }],
      ['a repeated literal', { kind: 'union', members: [{ kind: 'object', props: [req('op', lit('a'))] }, { kind: 'object', props: [req('op', lit('a')), opt('x', str)] }] }],
      ['an optional discriminator', { kind: 'union', members: [{ kind: 'object', props: [req('op', lit('a'))] }, { kind: 'object', props: [opt('op', lit('b'))] }] }],
      ['a member that is a union', { kind: 'union', members: [{ kind: 'object', props: [req('op', lit('a'))] }, { kind: 'ref', name: 'Inner' }] }],
      ['two discriminators', { kind: 'union', members: [{ kind: 'object', props: [req('op', lit('a')), req('kind', lit('x'))] }, { kind: 'object', props: [req('op', lit('b')), req('kind', lit('y'))] }] }],
    ];
    for (const [what, union] of cases) {
      const ir = irWith({
        AssembleOptions: options([opt('target', { kind: 'ref', name: 'Target' }), opt('targets', { kind: 'array', element: { kind: 'ref', name: 'Target' } })]),
        Target: union,
        Inner: { kind: 'union', members: [{ kind: 'object', props: [req('op', lit('c'))] }, { kind: 'object', props: [req('op', lit('d'))] }] },
      });
      assert.throws(() => emitOptions(ir, emptyOverrides()), /AssembleOptions\.target: ref Target, a union that is not discriminated: .*\(map it in overrides\.json "unions"\)/, what);
      const content = fileContent(emitOptions(ir, overrides({ unions: { 'AssembleOptions.target': 'JsonNode', 'AssembleOptions.targets': 'JsonNode' } })), 'Options/AssembleOptions.g.cs');
      assert.match(content, /public JsonNode\? Target \{ get; set; \}/, what);
      assert.match(content, /public JsonNode\? Targets \{ get; set; \}/, what);
    }
  });

  // source: docs/generator.md "Discriminated unions" (a derived class is the interface's class; one interface cannot also be
  // a plain class elsewhere)
  it('fails when a member interface of a discriminated union is also referenced directly', () => {
    const ir = irWith({
      ChartUpdate: options([opt('body', { kind: 'ref', name: 'OverlayBody' }), opt('svg', { kind: 'ref', name: 'SvgBody' })]),
      OverlayBody: { kind: 'union', members: [{ kind: 'ref', name: 'SvgBody' }, { kind: 'object', props: [req('type', lit('clone'))] }] },
      SvgBody: options([req('type', lit('svg'))]),
    });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /SvgBody is a member of the discriminated union OverlayBody and also referenced directly/);
  });

  // source: docs/generator.md "Extracted shapes" (a named union may refer to itself) and "Discriminated unions" (a member
  // typed as the union is the abstract base, as anywhere else)
  it('emits a discriminated union whose member refers to the union', () => {
    const ir = irWith({
      ChartUpdate: options([opt('tree', { kind: 'ref', name: 'Tree' })]),
      Tree: {
        kind: 'union',
        members: [
          { kind: 'object', props: [req('kind', lit('leaf'))] },
          { kind: 'object', props: [req('children', { kind: 'array', element: { kind: 'ref', name: 'Tree' } }), req('kind', lit('node'))] },
        ],
      },
    });
    const result = emitOptions(ir, emptyOverrides());
    assert.ok(fileContent(result, 'Updates/NodeTree.g.cs').includes('    public Tree[]? Children { get; set; }\n'));
    assert.ok(fileContent(result, 'Json/TreeConverter.g.cs').includes('            "leaf" => FlintUnionJsonContext.Default.LeafTree,\n            "node" => FlintUnionJsonContext.Default.NodeTree,\n'));
  });

  // source: docs/generator.md "Namespaces" (placement follows refs into named unions: a type reached through the union from
  // ChartUpdate and directly from AssembleOptions is shared; one reached only through the union stays in Updates/)
  it('places the types a discriminated union reaches by the roots that reach them', () => {
    const ir = updateIr({ AssembleOptions: options([opt('style', { kind: 'ref', name: 'StyleSpec' })]) });
    const result = emitOptions(ir, emptyOverrides());
    assert.ok(result.files.some((f) => f.path === 'Options/StyleSpec.g.cs'));
    assert.ok(result.files.some((f) => f.path === 'Updates/SetStyleOp.g.cs'));
    assert.ok(result.apiLines.includes('Graspea.Flint.SetStyleOp.Value.get -> Graspea.Flint.StyleSpec?'));
  });

  // source: docs/generator.md "Required nullable members" (a required nullable member is written as null when unset; an
  // optional nullable one keeps WhenWritingNull) and flint-chart 1.1.1 d.ts ChartUpdateOp (`value: AnnotationSpec | null`)
  it('writes a required nullable member of any class with JsonIgnoreCondition.Never', () => {
    const ir = irWith({ AssembleOptions: options([req('title', str, { nullable: true }), { name: 'label', optional: true, nullable: true, type: str }]) });
    const content = fileContent(emitOptions(ir, emptyOverrides()), 'Options/AssembleOptions.g.cs');
    assert.ok(content.includes(
      '    /// <summary>The <c>title</c> member.</summary>\n' +
        '    /// <remarks>Required upstream, where <c>null</c> is a value: an unset member is written as <c>null</c>.</remarks>\n' +
        '    [JsonPropertyName("title")]\n    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]\n    public string? Title { get; set; }\n',
    ), content);
    assert.ok(content.includes('    [JsonPropertyName("label")]\n    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]\n    public string? Label { get; set; }\n'));
  });

  // source: flint-chart 1.1.1 d.ts UpdateDomain (`readonly [unknown, unknown]`, ChartUpdateOp `set-viewport` value.x): a
  // tuple of other than numbers maps only through unions, as any construct the mapping cannot map
  it('maps a tuple with non-number elements through unions', () => {
    const ir = irWith({ AssembleOptions: options([opt('domain', { kind: 'tuple', elements: [{ kind: 'unknown' }, { kind: 'unknown' }] })]) });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /AssembleOptions\.domain: tuple with non-number elements \(map it in overrides\.json "unions"\)/);
    const content = fileContent(emitOptions(ir, overrides({ unions: { 'AssembleOptions.domain': 'JsonNode' } })), 'Options/AssembleOptions.g.cs');
    assert.match(content, /public JsonNode\? Domain \{ get; set; \}/);
  });

  // source: flint-chart 1.1.1 d.ts RegionAnnotationSpec.x (`readonly unknown[]`) and ChartUpdateOp `set-order` values;
  // docs/generator.md "Type mapping of the 0.5.1 d.ts" (an array of unknown maps as a whole when unions names the array's path)
  it('maps an array of unknown as a whole through unions', () => {
    const ir = irWith({ AssembleOptions: options([opt('values', { kind: 'array', element: { kind: 'unknown' } })]) });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /AssembleOptions\.values\[\]: unknown/);
    const content = fileContent(emitOptions(ir, overrides({ unions: { 'AssembleOptions.values': 'JsonNode' } })), 'Options/AssembleOptions.g.cs');
    assert.match(content, /public JsonNode\? Values \{ get; set; \}/);
  });

  // source: flint-chart 1.2.2 d.ts AssembleOptions.scaleRows (`readonly any[]`)
  it('maps an array of any as a whole through unions', () => {
    const ir = irWith({ AssembleOptions: options([opt('scaleRows', { kind: 'array', element: { kind: 'any' } })]) });
    assert.throws(() => emitOptions(ir, emptyOverrides()), /AssembleOptions\.scaleRows\[\]: any/);
    const content = fileContent(emitOptions(ir, overrides({ unions: { 'AssembleOptions.scaleRows': 'JsonNode' } })), 'Options/AssembleOptions.g.cs');
    assert.match(content, /public JsonNode\? ScaleRows \{ get; set; \}/);
  });
});

describe('overrides', () => {
  // source: design §7.2 (overrides.json validated against overrides.schema.json)
  it('rejects an unknown top-level key', () => {
    assert.throws(() => parseOverrides({ unionz: {} }), /unionz/);
  });

  // source: overrides.schema.json "pending" (an array of IR paths)
  it('accepts pending paths and rejects a pending entry that is not a string', () => {
    assert.deepEqual(parseOverrides({ pending: ['ThemeLabels.overflow'] }).pending, ['ThemeLabels.overflow']);
    assert.throws(() => parseOverrides({ pending: [1] }), /pending/);
  });

  // source: overrides.schema.json "widened" (name, was, read and widenedIn are required; was is string or double)
  it('accepts a widened entry and rejects one with a missing field or an unknown was', () => {
    const entry = { name: 'TickDensityValue', read: 'Keyword', was: 'string', widenedIn: '1.2.0' };
    assert.deepEqual(parseOverrides({ widened: { 'AxisRole.tickDensity': entry } }).widened, { 'AxisRole.tickDensity': entry });
    const { read: _read, ...noRead } = entry;
    assert.throws(() => parseOverrides({ widened: { 'AxisRole.tickDensity': noRead } }), /widened/);
    assert.throws(() => parseOverrides({ widened: { 'AxisRole.tickDensity': { ...entry, was: 'bool' } } }), /widened/);
  });

  it('fills absent sections with empty values', () => {
    assert.deepEqual(parseOverrides({}), emptyOverrides());
  });

  // source: overrides.schema.json "imageChartsSource" (per file one reviewed sha256, or a non-empty list of them of which
  // any is accepted)
  it('accepts one sha256 or a list of them per Image-Charts source file', () => {
    const sha = 'a'.repeat(64);
    const both = { 'src/image-charts/assemble.ts': [sha, 'b'.repeat(64)], 'src/image-charts/chart-types.ts': sha };
    assert.deepEqual(parseOverrides({ imageChartsSource: both }).imageChartsSource, both);
    assert.throws(() => parseOverrides({ imageChartsSource: { ...both, 'src/image-charts/assemble.ts': [] } }), /imageChartsSource/);
    assert.throws(() => parseOverrides({ imageChartsSource: { ...both, 'src/image-charts/assemble.ts': ['xyz'] } }), /imageChartsSource/);
    assert.throws(() => parseOverrides({ imageChartsSource: { ...both, 'src/image-charts/assemble.ts': [sha, sha] } }), /imageChartsSource/);
  });

  // source: overrides.schema.json "acceptsSource" (property key -> package-relative file -> one reviewed sha256 or a non-empty
  // list of them; at least one file per key)
  it('accepts per accepting property the reviewed sha256 of each predicate file', () => {
    const sha = 'a'.repeat(64);
    const entry = { boundaries: { 'src/chart-types/boundaries.ts': sha }, mapStyle: { 'src/vegalite/templates/map-style.ts': [sha, 'b'.repeat(64)] } };
    assert.deepEqual(parseOverrides({ acceptsSource: entry }).acceptsSource, entry);
    assert.deepEqual(emptyOverrides().acceptsSource, {});
    assert.throws(() => parseOverrides({ acceptsSource: { boundaries: {} } }), /acceptsSource/);
    assert.throws(() => parseOverrides({ acceptsSource: { boundaries: { 'src/chart-types/boundaries.ts': 'xyz' } } }), /acceptsSource/);
    assert.throws(() => parseOverrides({ acceptsSource: { boundaries: { 'src/chart-types/boundaries.ts': [] } } }), /acceptsSource/);
    assert.throws(() => parseOverrides({ acceptsSource: { boundaries: sha } }), /acceptsSource/);
    for (const file of ['/src/a.ts', 'src/../../a.ts', 'dist/index.js', 'src/a\\b.ts']) {
      assert.throws(() => parseOverrides({ acceptsSource: { boundaries: { [file]: sha } } }), /acceptsSource/, file);
    }
  });

  // source: owner decision 2026-12 (a removed generated option member keeps its key and type: a hidden public Retained<Name>
  // property owns the key, and the [Obsolete] FLINT0001 member under the shipped name forwards to it; no *REMOVED* line);
  // System.Text.Json's source generator suppresses only CS0612 and CS0618, and an ignored property still claims its name
  it('re-emits a removed option member as a hidden backing property and a FLINT0001 facade', () => {
    const ir = compatIr([]);
    const o = overrides({});
    const api = emitOptions(ir, o).apiLines;
    for (const m of ['RetainedRowScale.get -> double?', 'RetainedRowScale.set -> void', 'RowScale.get -> double?', 'RowScale.set -> void']) assert.ok(api.includes(`${PROBE}.${m}`), m);
    const file = probeFile(ir, o);
    assert.match(file, /\[System\.ComponentModel\.EditorBrowsable\(System\.ComponentModel\.EditorBrowsableState\.Never\)\]\n    \[JsonPropertyName\("rowScale"\)\]\n    \[JsonIgnore\(Condition = JsonIgnoreCondition\.WhenWritingNull\)\]\n    public double\? RetainedRowScale \{ get; set; \}/);
    assert.match(file, /    \[JsonPropertyName\("rowScale"\)\]\n    \[JsonIgnore\]\n    \[Obsolete\("Removed in flint-chart 1\.2\.0;[^\n]*DiagnosticId = "FLINT0001"[^\n]*\n    public double\? RowScale\n    \{\n        get => RetainedRowScale;\n        set => RetainedRowScale = value;\n/);
  });

  // source: owner decision 2026-12 (the name tables list the backing property, so generated C# never uses an obsolete member)
  it('lists the backing property, not the facade, in the name tables', () => {
    const probe = optionClasses(compatIr([]), overrides({})).find((c) => c.name === PROBE);
    assert.deepEqual(probe?.members, [{ wire: 'rowScale', name: 'RetainedRowScale', type: 'double' }]);
  });

  // source: owner decision 2026-12 (a widened generated member keeps its shipped name and type as an [Obsolete] FLINT0002
  // facade beside the union-typed property); the ChartEncoding.Scheme precedent (src/Graspea.Flint/Model/ChartEncoding.cs)
  it('emits a widened member as its union property and keeps the shipped name as a FLINT0002 facade', () => {
    const ir = compatIr(widenedProps);
    const o = compatOverrides();
    const api = emitOptions(ir, o).apiLines;
    for (const m of ['TickWeight.get -> string?', 'BarStrength.get -> double?', 'TickWeightValue.get -> Graspea.Flint.Theming.TypeWeight?', 'BarStrengthValue.get -> Graspea.Flint.Theming.TypeWeight?']) {
      assert.ok(api.includes(`${PROBE}.${m}`), m);
    }
    const file = probeFile(ir, o);
    for (const [wire, name] of [['tickWeight', 'TickWeight'], ['barStrength', 'BarStrength']]) {
      assert.match(file, new RegExp(`    \\[JsonPropertyName\\("${wire}"\\)\\]\\n    \\[JsonIgnore\\]\\n    \\[Obsolete\\("Use AssembleOptionsCompatProbe\\.${name}Value,[^\\n]*DiagnosticId = "FLINT0002"`));
    }
    assertGolden(file);
  });

  // source: overrides.schema.json "pending"; docs/generator.md "pending" (an entry written ahead stays inert until the pin uses it)
  it('leaves a pending widened entry inert while the member maps to its shipped type', () => {
    const props: IrProp[] = [
      { name: 'barStrength', optional: true, type: { kind: 'number' } },
      { name: 'tickWeight', optional: true, type: { kind: 'literalUnion', values: ['bold', 'regular'] } },
    ];
    const ir = compatIr(props, '1.1.1', []);
    assert.throws(() => emitOptions(ir, compatOverrides()), /unions:AssembleOptions\.compatProbe\.tickWeight/);
    assert.throws(() => emitOptions(ir, compatOverrides()), /widened:AssembleOptions\.compatProbe\.tickWeight/);
    const file = probeFile(ir, compatOverrides({ pending: ['AssembleOptions.compatProbe.barStrength', 'AssembleOptions.compatProbe.tickWeight'] }));
    assert.ok(file.includes('public string? TickWeight { get; set; }'));
    assert.ok(!file.includes('TickWeightValue'));
  });

  // source: overrides.schema.json "widened" (a widened entry names the union it widens to through a unions entry)
  it('fails on a widened entry without a unions entry', () => {
    // pending keeps the unused-entry check from answering first
    const o = compatOverrides({ unions: {}, pending: ['AssembleOptions.compatProbe.barStrength', 'AssembleOptions.compatProbe.tickWeight'] });
    assert.throws(() => emitOptions(compatIr(widenedProps), o), /widened:AssembleOptions\.compatProbe\.tickWeight needs a unions entry/);
  });

  // source: docs/generator.md "Widened members" (the facade lives while the pin is in the breaking line of widenedIn)
  it('drops the facade once the pin leaves the breaking line of widenedIn', () => {
    const file = probeFile(compatIr(widenedProps, '2.0.0', []), compatOverrides());
    assert.ok(file.includes('public Graspea.Flint.Theming.TypeWeight? TickWeightValue { get; set; }'));
    assert.ok(!file.includes('public string? TickWeight'));
    assert.ok(!file.includes('Replaces <c>TickWeight</c>'));
  });

  // source: src/emit/options.ts claim (two members of one class never share a C# name)
  it('fails when the new name of a widened member collides', () => {
    const o = compatOverrides();
    o.widened['AssembleOptions.compatProbe.tickWeight'] = { name: 'BarStrength', read: 'Keyword', was: 'string', widenedIn: '1.2.0' };
    assert.throws(() => emitOptions(compatIr(widenedProps), o), /member name collision "BarStrength"/);
  });

  // source: generator/overrides.json "widened" (written ahead for flint-chart 1.2); src/Graspea.Flint/PublicAPI.Shipped.txt
  // (the shipped lines of AxisRole.TickDensity and ThemeLegend.Swatch)
  it('keeps the shipped lines of AxisRole.TickDensity and ThemeLegend.Swatch with the committed entries', () => {
    const committed = loadOverrides(fileURLToPath(new URL('../overrides.json', import.meta.url)));
    const paths = ['AxisRole.tickDensity', 'ThemeLegend.swatch'];
    const pick = <T>(m: Record<string, T>) => Object.fromEntries(paths.map((p) => [p, m[p]]));
    const o = overrides({ unions: pick(committed.unions), widened: pick(committed.widened) });
    const ir = irWith({
      AssembleOptions: options([]),
      ThemeSpec: options([
        { name: 'axis', optional: true, type: { kind: 'ref', name: 'AxisRole' } },
        { name: 'legend', optional: true, type: { kind: 'ref', name: 'ThemeLegend' } },
      ]),
      AxisRole: options([{ name: 'tickDensity', optional: true, type: { kind: 'union', members: [{ kind: 'literal', value: 'dense' }, { kind: 'number' }] } }]),
      ThemeLegend: options([{ name: 'swatch', optional: true, type: { kind: 'union', members: [{ kind: 'literal', value: 'auto' }, { kind: 'object', props: [] }] } }]),
    });
    ir.upstream.version = '1.2.1';
    const api = emitOptions(ir, o).apiLines;
    const shipped = readFileSync(new URL('../../src/Graspea.Flint/PublicAPI.Shipped.txt', import.meta.url), 'utf8')
      .split('\n')
      .filter((l) => /^Graspea\.Flint\.Theming\.(AxisRole\.TickDensity|ThemeLegend\.Swatch)\./.test(l));
    assert.equal(shipped.length, 4);
    const added = ['Graspea.Flint.Theming.AxisRole.TickDensityValue.get -> Graspea.Flint.Theming.TickDensity?', 'Graspea.Flint.Theming.ThemeLegend.SwatchValue.get -> Graspea.Flint.Theming.LegendSwatchSpec?'];
    for (const line of [...shipped, ...added]) assert.ok(api.includes(line), line);
  });

  // source: owner decision 2026-12 (the name tables list the union-typed property, so generated C# never uses an obsolete member)
  it('writes the new property into the name tables', () => {
    const probe = optionClasses(compatIr(widenedProps), compatOverrides()).find((c) => c.name === PROBE);
    assert.ok(probe?.members.some((m) => m.wire === 'tickWeight' && m.name === 'TickWeightValue' && m.type === 'Graspea.Flint.Theming.TypeWeight'));
    for (const name of ['TickWeight', 'BarStrength', 'RowScale']) assert.ok(!probe?.members.some((m) => m.name === name), name);
  });

  // source: src/emit/options.ts (a required member that takes null is written as null, JsonIgnoreCondition.Never), kept as shipped
  it('keeps the shipped ignore condition of a required member that takes null', () => {
    const was: IrProp = { name: 'rowScale', optional: false, nullable: true, type: { kind: 'number' } };
    const file = probeFile(compatIr([], '1.2.1', [rowScaleEntry({ was })]), overrides({}));
    assert.match(file, /\[JsonIgnore\(Condition = JsonIgnoreCondition\.Never\)\]\n    public double\? RetainedRowScale/);
  });

  // source: src/retired.ts retirementStatus (a member is kept until deletedIn or the next breaking line)
  it('drops a kept member at the end of its lifetime', () => {
    for (const ir of [compatIr([], '1.2.1', [rowScaleEntry({ deletedIn: '1.2.0' })]), compatIr([], '2.0.0')]) {
      assert.ok(!probeFile(ir, overrides({})).includes('RowScale'));
      assert.deepEqual(retainedPaths(ir, overrides({})), []);
    }
  });

  // source: docs/generator.md "Retired members", option-members bullet (an entry whose class is not emitted is skipped)
  it('skips a kept member whose class is not emitted', () => {
    const number = { kind: 'number' } as const;
    const gone = rowScaleEntry({ path: 'types.AssembleOptions.props[gone].type.props[rowScale]' });
    const core = rowScaleEntry({ path: 'types.ChartEncoding.props[x]', was: { name: 'x', optional: true, type: number } });
    const ir = compatIr([], '1.2.1', [gone, core]);
    const result = emitOptions(ir, overrides({}));
    assert.ok(result.files.every((f) => !f.content.includes('Retained')));
    assert.deepEqual(retainedPaths(ir, overrides({})), []);
    assert.deepEqual(retainedPaths(compatIr([], '1.2.1', [gone, core, rowScaleEntry()]), overrides({})), [rowScaleEntry().path]);
  });

  // source: docs/generator.md "Retired members" (an entry whose path is in the IR again is ignored); src/retired.ts facadeCatalog
  it('emits the upstream member, not the kept one, when upstream restores it', () => {
    const file = probeFile(compatIr([{ name: 'rowScale', optional: true, type: { kind: 'string' } }]), overrides({}));
    assert.ok(file.includes('public string? RowScale { get; set; }'));
    assert.ok(!file.includes('Retained'));
  });

  // source: owner decision 2026-12 (kept members); docs/generator.md "Retired members" (docs and renames apply to the facade)
  it('applies the docs and renames entries at a kept member path to the facade', () => {
    const path = 'AssembleOptions.compatProbe.rowScale';
    const file = probeFile(compatIr([]), overrides({ docs: { [path]: 'Kept.' }, renames: { [path]: 'OldScale' } }));
    assert.ok(file.includes('public double? RetainedOldScale { get; set; }'));
    assert.ok(file.includes('public double? OldScale\n'));
    assert.match(file, /\/\/\/ Kept\.\n    \/\/\/ <\/remarks>\n    \[JsonPropertyName\("rowScale"\)\]\n    \[JsonIgnore\]\n/);
  });

  // source: generator/src/overrides.ts assertAllUsed (an entry that matches nothing fails unless `pending` lists its path);
  // docs/generator.md "Retired members" (the cleanup when the retention ends)
  it('fails on overrides entries at a kept path once the member is not emitted, unless pending lists it', () => {
    const path = 'AssembleOptions.compatProbe.rowScale';
    const entries = { docs: { [path]: 'Kept.' }, renames: { [path]: 'OldScale' } };
    const expired = compatIr([], '2.0.0');
    const absent = irWith({ AssembleOptions: options([{ name: 'other', optional: true, type: { kind: 'number' } }]) });
    absent.upstream.version = '1.2.1';
    absent.retired = [rowScaleEntry()];
    for (const ir of [expired, absent]) {
      assert.throws(() => emitOptions(ir, overrides(entries)), (e: Error) => e.message.includes(`docs:${path}`) && e.message.includes(`renames:${path}`));
      assert.doesNotThrow(() => emitOptions(ir, overrides({ ...entries, pending: [path] })));
    }
    const file = probeFile(compatIr([]), overrides({ ...entries, pending: [path] }));
    assert.ok(file.includes('RetainedOldScale') && file.includes('Kept.'));
  });
});

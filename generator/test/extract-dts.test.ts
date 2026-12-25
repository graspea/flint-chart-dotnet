import { before, describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { extractTypes } from '../src/extract/dts.ts';
import { flintPackageDir } from '../src/extract/package.ts';
import type { Ir, IrNamedType, IrProp, IrType } from '../src/ir.ts';

// Runs against the d.ts of the installed flint-chart. T: = dist/types-BWc1W3v4.d.ts of 0.5.1, which the cited facts hold
// for; a value that changes between upstream versions (a member count, a member list) is read from the committed IR of
// the pinned version, ir/flint-ir.json, and pinned on a synthetic d.ts below where the rule behind it matters.
describe('extract/dts', () => {
  let types: Record<string, IrNamedType>;
  const committed = (JSON.parse(readFileSync(new URL('../ir/flint-ir.json', import.meta.url), 'utf8')) as Ir).types;
  const propsOf = (all: Record<string, IrNamedType>, name: string): IrProp[] => {
    const t = all[name];
    assert.equal(t?.kind, 'object', name);
    return (t as { props: IrProp[] }).props;
  };
  const props = (name: string): IrProp[] => propsOf(types, name);
  const committedNames = (name: string) => propsOf(committed, name).map((p) => `${p.name}${p.optional ? '?' : ''}`);
  const prop = (name: string, member: string): IrProp => props(name).find((p) => p.name === member)!;

  // The AssembleOptions keys the installed d.ts leaves out of ThemeCompileDefaults: none on 1.1.1 (`extends
  // Partial<AssembleOptions>`), `locale` on 1.2 (`extends Partial<Omit<AssembleOptions, 'locale'>>`).
  const upstreamOmittedFromCompileDefaults = (): string[] => {
    const dir = join(flintPackageDir(), 'dist');
    for (const f of readdirSync(dir).filter((n) => n.endsWith('.d.ts'))) {
      const m = /interface ThemeCompileDefaults extends Partial<(?:Omit<AssembleOptions,\s*([^>]+)>|AssembleOptions)>/.exec(readFileSync(join(dir, f), 'utf8'));
      if (m) return [...(m[1] ?? '').matchAll(/'([^']+)'/g)].map((x) => x[1]);
    }
    throw new Error('ThemeCompileDefaults heritage not found in the installed d.ts');
  };

  before(() => {
    types = extractTypes(flintPackageDir());
  });

  // source: T:3032-3300 and design §2 (every AssembleOptions member is optional; 27 on 0.5.1) and ir/flint-ir.json
  // types.AssembleOptions (the members of the pinned version)
  it('extracts the AssembleOptions members of the committed IR, all optional, sorted by wire name', () => {
    const members = props('AssembleOptions');
    assert.deepEqual(members.map((p) => `${p.name}${p.optional ? '?' : ''}`), committedNames('AssembleOptions'));
    assert.ok(members.every((p) => p.optional));
    const names = members.map((p) => p.name);
    assert.deepEqual(names, [...names].sort((a, b) => (a < b ? -1 : a > b ? 1 : 0)));
  });

  // source: T:3233-3254 (continuousMarkCrossSection is number | {x, y, elasticity?, maxStretch?, seriesCountAxis?})
  it('records continuousMarkCrossSection as a union of number and an object', () => {
    const t = prop('AssembleOptions', 'continuousMarkCrossSection').type;
    assert.equal(t.kind, 'union');
    const members = (t as { members: IrType[] }).members;
    assert.deepEqual(members[0], { kind: 'number' });
    const obj = members[1] as { kind: string; props: IrProp[] };
    assert.equal(obj.kind, 'object');
    assert.deepEqual(obj.props.map((p) => `${p.name}${p.optional ? '?' : ''}`), ['elasticity?', 'maxStretch?', 'seriesCountAxis?', 'x', 'y']);
    assert.deepEqual(obj.props.find((p) => p.name === 'seriesCountAxis')!.type, { kind: 'literalUnion', values: ['x', 'y', 'auto'] });
  });

  // source: T:3089-3092 (facetFixedPadding: {width, height})
  it('records facetFixedPadding as an inline object with required width and height', () => {
    assert.deepEqual(prop('AssembleOptions', 'facetFixedPadding').type, {
      kind: 'object',
      props: [
        { name: 'height', optional: false, type: { kind: 'number' } },
        { name: 'width', optional: false, type: { kind: 'number' } },
      ],
    });
  });

  // source: T:1994-2001 (ChartEncoding literal unions)
  it('records the ChartEncoding literal unions', () => {
    assert.deepEqual(prop('ChartEncoding', 'aggregate').type, { kind: 'literalUnion', values: ['count', 'sum', 'average', 'mean'] });
    assert.deepEqual(prop('ChartEncoding', 'type').type, { kind: 'literalUnion', values: ['quantitative', 'nominal', 'ordinal', 'temporal'] });
    assert.deepEqual(prop('ChartEncoding', 'sortOrder').type, { kind: 'literalUnion', values: ['ascending', 'descending'] });
  });

  // source: T:2916-3027 (data and chart_spec required, options a reference to AssembleOptions; six keys on 0.5.1) and
  // ir/flint-ir.json types.ChartAssemblyInput (the keys of the pinned version)
  it('extracts the ChartAssemblyInput keys of the committed IR, with data and chart_spec required', () => {
    const keys = props('ChartAssemblyInput').map((p) => `${p.name}${p.optional ? '?' : ''}`);
    assert.deepEqual(keys, committedNames('ChartAssemblyInput'));
    assert.ok(keys.includes('chart_spec') && keys.includes('data'));
    assert.deepEqual(prop('ChartAssemblyInput', 'options').type, { kind: 'ref', name: 'AssembleOptions' });
  });

  // source: T:612-644 (SemanticAnnotation)
  it('extracts SemanticAnnotation with a required semanticType and a number tuple domain', () => {
    assert.deepEqual(prop('SemanticAnnotation', 'semanticType').optional, false);
    assert.deepEqual(prop('SemanticAnnotation', 'intrinsicDomain').type, {
      kind: 'tuple',
      elements: [{ kind: 'number' }, { kind: 'number' }],
    });
  });

  // source: design §7.1 (core types without an upstream name are extracted for the parity test) and ir/flint-ir.json
  // types.ChartSpec (the chart_spec members of the pinned version; seven on 0.5.1)
  it('adds the anonymous core types under their SDK names', () => {
    assert.deepEqual(props('ChartSpec').map((p) => `${p.name}${p.optional ? '?' : ''}`), committedNames('ChartSpec'));
    assert.ok(props('ChartSpec').some((p) => p.name === 'chartType'));
    assert.deepEqual(props('ChartSize').map((p) => p.name), ['height', 'width']);
    assert.equal(types.ContinuousMarkCrossSection.kind, 'union');
    assert.equal(types.ChartData.kind, 'union');
  });

  // source: design §7.4 (compileDefaults is accepted as a flattened class, 29 members on 0.5.1; upstream names it
  // ThemeCompileDefaults) and ir/flint-ir.json types.ThemeCompileDefaults; the rule is pinned on a synthetic d.ts below
  it('flattens ThemeCompileDefaults extends Partial<AssembleOptions> into every AssembleOptions member and its own', () => {
    assert.deepEqual(prop('ThemeSpec', 'compileDefaults').type, { kind: 'ref', name: 'ThemeCompileDefaults' });
    const names = props('ThemeCompileDefaults').map((p) => p.name);
    assert.deepEqual(names, propsOf(committed, 'ThemeCompileDefaults').map((p) => p.name));
    const omitted = upstreamOmittedFromCompileDefaults();
    for (const p of props('AssembleOptions')) assert.equal(names.includes(p.name), !omitted.includes(p.name), p.name);
    assert.ok(names.length > props('AssembleOptions').length - omitted.length);
  });

  // source: T:1425-1431 (ThemeVariant.then: Partial<Omit<ThemeSpec, ...>> is a mapped type)
  it('records ThemeVariant.then as a mapped type with its resolved members', () => {
    const then = prop('ThemeVariant', 'then').type as { kind: string; props: IrProp[] };
    assert.equal(then.kind, 'mapped');
    assert.ok(!then.props.some((p) => ['extends', 'id', 'label', 'ink', 'type', 'variants'].includes(p.name)));
    assert.ok(then.props.some((p) => p.name === 'marks'));
    assert.deepEqual(prop('ThemeVariant', 'when').type, { kind: 'ref', name: 'ThemeGuard' });
  });

  // source: T:1534-1536 (ThemeChartDefaults { [chartType: string]: Record<string, unknown> })
  it('records ThemeChartDefaults as a record of records of unknown', () => {
    const t = types.ThemeChartDefaults;
    assert.equal(t.kind, 'record');
    assert.deepEqual((t as { value: IrType }).value, { kind: 'record', value: { kind: 'unknown' } });
  });

  // source: T:963-971 (SizeToken = string | number, used by TypeRole.size)
  it('inlines type aliases such as SizeToken', () => {
    assert.deepEqual(prop('TypeRole', 'size').type, { kind: 'union', members: [{ kind: 'string' }, { kind: 'number' }] });
    assert.deepEqual(prop('AxisRole', 'line').type, {
      kind: 'literalUnion',
      values: ['omit', 'hairline', 'quiet', 'full', 'emphasised'],
    });
  });

  // source: the interface declarations reachable from ThemeSpec in the d.ts (on 0.5.1: ArcGeometry T:1480, AreaGeometry
  // T:1464, AxisRole T:973, BandGeometry T:1471, CellGeometry T:1487, LineGeometry T:1442, NumericGuard T:1418,
  // PointGeometry T:1449, Ramp T:1005, ThemeAnnotation T:1326, ThemeCompileDefaults T:1546, ThemeDataLabels T:1321,
  // ThemeFacets T:1366, ThemeFurniture T:1359, ThemeGeometry T:1511, ThemeGuard T:1406, ThemeInk T:1015,
  // ThemeLabels T:1293, ThemeLayout T:1378, ThemeLegend T:1299, ThemeMarks T:1136, ThemeSpec T:1566,
  // ThemeStructure T:1100, ThemeType T:1087, ThemeVariant T:1425, TypeRole T:964; with the index-signature-only
  // ThemeChartDefaults T:1534, a record, the 27 named types of design §7.4), as ir/flint-ir.json records them for the
  // pinned version
  it('collects the named object types of the ThemeSpec tree', () => {
    const treeOf = (all: Record<string, IrNamedType>): string[] => {
      const reachable = new Set<string>();
      const visit = (t: IrType) => {
        switch (t.kind) {
          case 'ref':
            if (!reachable.has(t.name)) {
              reachable.add(t.name);
              visit(all[t.name]);
            }
            break;
          case 'object':
          case 'mapped':
            t.props.forEach((p) => visit(p.type));
            break;
          case 'array':
            visit(t.element);
            break;
          case 'record':
            visit(t.value);
            break;
          case 'union':
          case 'intersection':
            t.members.forEach(visit);
            break;
          case 'partial':
            visit(t.of);
            break;
          default:
            break;
        }
      };
      visit({ kind: 'ref', name: 'ThemeSpec' });
      return [...reachable].filter((n) => all[n].kind === 'object').sort();
    };
    const objects = treeOf(types);
    assert.deepEqual(objects, treeOf(committed));
    for (const name of ['ThemeCompileDefaults', 'ThemeInk', 'ThemeSpec', 'ThemeVariant']) assert.ok(objects.includes(name), name);
  });

  // source: JSDoc on AssembleOptions.addTooltips (T:3034)
  it('keeps JSDoc text', () => {
    assert.equal(prop('AssembleOptions', 'addTooltips').doc, 'Whether to add tooltips to the chart (default: false)');
  });

  // source: review D2-7 (the IR keys named types by name, so two interfaces with one name from different declaration
  // source: flint-chart 1.0.0 dist/interactive (registry InteractionPresetOptions: one member per preset, keyed by the
  // INTERACTION_PRESET_TYPES literals, "so the JSON shape and the code shape cannot drift apart") and ir/flint-ir.json
  // InteractionEntry.type (those literals)
  it('extracts the options of every interaction preset from the flint-chart/interactive entry point', () => {
    const presetTypes = (prop('InteractionEntry', 'type').type as { values: string[] }).values;
    assert.deepEqual(props('InteractionPresetOptions').map((p) => p.name), [...presetTypes].sort((a, b) => (a < b ? -1 : a > b ? 1 : 0)));
    assert.deepEqual(prop('InteractionPresetOptions', 'navigate').type, { kind: 'ref', name: 'NavigateOptions' });
    assert.equal(prop('InteractionPresetOptions', 'lasso-select').type.kind, 'mapped');
  });

  // files would collapse into the first one's shape)
  it('fails when two different interfaces share a name', () => {
    const dir = mkdtempSync(join(tmpdir(), 'flint-dts-'));
    try {
      writeFileSync(join(dir, 'package.json'), JSON.stringify({ name: 'fake', version: '0.0.0', types: 'index.d.ts' }));
      writeFileSync(join(dir, 'a.d.ts'), 'export interface Options { a?: number; }\n');
      writeFileSync(join(dir, 'b.d.ts'), 'export interface Options { b?: string; }\n');
      writeFileSync(
        join(dir, 'index.d.ts'),
        [
          "import type { Options as A } from './a';",
          "import type { Options as B } from './b';",
          'export interface AssembleOptions { a?: A; }',
          'export interface ThemeSpec { b?: B; }',
          'export interface ChartAssemblyInput { x?: number; }',
          'export interface ChartEncoding { x?: number; }',
          'export interface SemanticAnnotation { x?: number; }',
        ].join('\n'),
      );
      assert.throws(() => extractTypes(dir), /Options is declared twice: a\.d\.ts and b\.d\.ts/);
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  });
});

describe('extract/dts on a synthetic d.ts', () => {
  /** Extracts a package whose index.d.ts declares the roots and core aliases plus `ThemeSpec { <members> }`. */
  const extractTheme = (members: string, ...declarations: string[]): Record<string, IrNamedType> => {
    const dir = mkdtempSync(join(tmpdir(), 'flint-dts-'));
    try {
      writeFileSync(join(dir, 'package.json'), JSON.stringify({ name: 'fake', version: '0.0.0', types: 'index.d.ts' }));
      writeFileSync(
        join(dir, 'index.d.ts'),
        [
          'export interface AssembleOptions { continuousMarkCrossSection?: number; }',
          `export interface ThemeSpec { ${members} }`,
          'export interface ChartAssemblyInput { data?: number; chart_spec?: { baseSize?: number }; }',
          'export interface ChartEncoding { x?: number; }',
          'export interface SemanticAnnotation { x?: number; }',
          ...declarations,
        ].join('\n'),
      );
      return extractTypes(dir);
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  };
  const member = (types: Record<string, IrNamedType>, name: string) =>
    (types.ThemeSpec as { props: IrProp[] }).props.find((p) => p.name === name)!.type;

  // source: flint-chart 1.0.0 d.ts ThemeInk.series.categoricalByCount (`Record<number, string[]>`); the key kind is kept
  // so the map can be integer-keyed in C# (JSON keys stay strings on the wire)
  it('records a number-keyed Record as a record with number keys', () => {
    const types = extractTheme('byCount?: Record<number, string[]>;');
    assert.deepEqual(member(types, 'byCount'), { kind: 'record', key: 'number', value: { kind: 'array', element: { kind: 'string' } } });
  });

  // source: flint-chart 1.0.0 d.ts ThemeInk.series.byMark (`Partial<Record<SeriesMarkFamily, {...}>>`, SeriesMarkFamily a
  // string literal union): a map whose keys are a subset of the literals, kept in declaration order
  it('records a Partial Record keyed by string literals as a record with its keys', () => {
    const types = extractTheme("byMark?: Partial<Record<'line' | 'bar', { single?: string }>>;");
    assert.deepEqual(member(types, 'byMark'), {
      kind: 'record',
      keys: ['line', 'bar'],
      value: { kind: 'object', props: [{ name: 'single', optional: true, type: { kind: 'string' } }] },
    });
  });

  // source: TypeScript handbook, Record<Keys, Type> (a single literal is a one-key set)
  it('records a Record keyed by one string literal as a record with that key', () => {
    const types = extractTheme("only?: Record<'line', number>;");
    assert.deepEqual(member(types, 'only'), { kind: 'record', keys: ['line'], value: { kind: 'number' } });
  });

  // source: design §7.4 (ThemeCompileDefaults extends Partial<AssembleOptions> is extracted as one flattened object: the
  // inherited members and its own, sorted by wire name)
  it('flattens an interface that extends Partial<AssembleOptions> into the inherited and own members', () => {
    const types = extractTheme('compileDefaults?: ThemeCompileDefaults;', 'export interface ThemeCompileDefaults extends Partial<AssembleOptions> { baseSize?: number; }');
    assert.deepEqual(member(types, 'compileDefaults'), { kind: 'ref', name: 'ThemeCompileDefaults' });
    assert.deepEqual((types.ThemeCompileDefaults as { props: IrProp[] }).props.map((p) => `${p.name}${p.optional ? '?' : ''}`), [
      'baseSize?',
      'continuousMarkCrossSection?',
    ]);
  });

  // source: flint-chart 1.2.0 d.ts ThemeCompileDefaults (`extends Partial<Omit<AssembleOptions, 'locale'>>`): the omitted
  // key is not a member of the flattened object, the others and the own members are
  it('flattens an interface that extends Partial<Omit<..>> without the omitted key', () => {
    const types = extractTheme(
      'compileDefaults?: ThemeCompileDefaults;',
      'export interface Wide { locale?: string; keep?: number; }',
      "export interface ThemeCompileDefaults extends Partial<Omit<Wide, 'locale'>> { baseSize?: number; }",
    );
    assert.deepEqual((types.ThemeCompileDefaults as { props: IrProp[] }).props.map((p) => `${p.name}${p.optional ? '?' : ''}`), [
      'baseSize?',
      'keep?',
    ]);
  });

  // source: flint-chart 1.0.0 d.ts PointGeometry.ink (`'series' | 'text' | string`): any string is accepted, the literals
  // are the documented values, kept in declaration order
  it('records a union of string literals and string as an open literal union', () => {
    const types = extractTheme("ink?: 'series' | 'text' | string;");
    assert.deepEqual(member(types, 'ink'), { kind: 'literalUnion', values: ['series', 'text'], open: true });
  });

  // source: flint-chart 1.0.0 d.ts InteractionEntry.type (`InteractionPresetType = (typeof INTERACTION_PRESET_TYPES)[number]`,
  // a `readonly [...]` tuple of string literals): the checker resolves it to those literals, a closed set in tuple order
  it('records an indexed access of a readonly string tuple as a closed literal union', () => {
    const types = extractTheme(
      'preset?: Preset;',
      "declare const PRESETS: readonly ['select', 'brush-x', 'pan'];",
      'type Preset = (typeof PRESETS)[number];',
    );
    // tuple order, not alphabetical: TypeScript 7 sorts the members of the union the checker builds from the tuple
    assert.deepEqual(member(types, 'preset'), { kind: 'literalUnion', values: ['select', 'brush-x', 'pan'] });
  });

  // source: TypeScript indexed access types (`T[0]` is one element, `T[0 | 2]` two): the tuple gives the order, not the set
  it('takes only the accessed elements of a readonly string tuple', () => {
    const types = extractTheme(
      'first?: (typeof PRESETS)[0]; ends?: (typeof PRESETS)[0 | 2];',
      "declare const PRESETS: readonly ['select', 'brush-x', 'pan'];",
    );
    assert.deepEqual(member(types, 'first'), { kind: 'unsupported', text: '(typeof PRESETS)[0]' });
    assert.deepEqual(member(types, 'ends'), { kind: 'literalUnion', values: ['select', 'pan'] });
  });

  const docOfMember = (types: Record<string, IrNamedType>, name: string) =>
    (types.ThemeSpec as { props: IrProp[] }).props.find((p) => p.name === name)!.doc;

  // source: flint-chart 1.2.2 d.ts categoricalExtended (`{@link categorical}`), which emit/common.ts xmlText turns into
  // `<c>categorical</c>`; TypeScript 7's own doc text flattens a link to its bare name
  it('keeps {@link} in a doc as written', () => {
    const types = extractTheme('\n/** Falls back to {@link missing} (see {@link ThemeSpec}). */\nfill?: number;\n');
    assert.equal(docOfMember(types, 'fill'), 'Falls back to {@link missing} (see {@link ThemeSpec}).');
  });

  // source: TypeScript 5.9 getDocumentationComment (the doc blocks of all declarations of a symbol, one per line, a repeated
  // one once)
  it('joins the docs of the declarations of one interface with a newline', () => {
    const types = extractTheme(
      'part?: Part;',
      '/** One {@link Part} */\nexport interface Part { a?: number; }',
      '/** Two */\nexport interface Part { b?: number; }',
      '/** One {@link Part} */\nexport interface Part { c?: number; }',
    );
    assert.equal(types.Part.doc, 'One {@link Part}\nTwo');
  });

  // source: TypeScript getDocumentationComment (a member without a doc takes the doc of the same member of its base interface)
  it('gives a member that redeclares a documented base member the base doc', () => {
    const types = extractTheme(
      'narrow?: Narrow;',
      'export interface Wide {\n  /** The wide side. */\n  w?: number;\n}',
      'export interface Narrow extends Wide {\n  w?: number;\n}',
    );
    assert.equal((types.Narrow as { props: IrProp[] }).props.find((p) => p.name === 'w')!.doc, 'The wide side.');
  });

  // source: extract/dts mapNode (a construct it cannot map is recorded with its text, so emit fails naming the path)
  it('keeps an indexed access that is not a set of string literals unsupported', () => {
    const types = extractTheme('size?: Sizes[number];', 'type Sizes = readonly [1, 2];');
    assert.deepEqual(member(types, 'size'), { kind: 'unsupported', text: 'Sizes[number]' });
  });

  // source: flint-chart 1.0.0 dist/interactive NavigateOptions.axes (`NavigationAxes | 'available'`, an alias of string
  // literals widened by one more): one closed set; a union with other members keeps its members
  it('records a literal alias widened by more literals as one closed literal union', () => {
    const types = extractTheme("axes?: Axes | 'available'; frame?: Axes | { x: number };", "type Axes = 'x' | 'y';");
    assert.deepEqual(member(types, 'axes'), { kind: 'literalUnion', values: ['x', 'y', 'available'] });
    assert.equal(member(types, 'frame').kind, 'union');
  });

  // source: flint-chart 1.0.0 dist/interactive FilterControlsOptions.initial (`Readonly<Record<string, FilterValue>>`):
  // a read-only map has the JSON shape of the map
  it('records a Readonly Record as the record', () => {
    const types = extractTheme('initial?: Readonly<Record<string, number>>;');
    assert.deepEqual(member(types, 'initial'), { kind: 'record', value: { kind: 'number' } });
  });

  const prop = (types: Record<string, IrNamedType>, name: string) => (types.ThemeSpec as { props: IrProp[] }).props.find((p) => p.name === name)!;

  // source: flint-chart 1.1.1 d.ts ChartUpdateOp `annotate-text` (`value: AnnotationSpec | null`, which upstream reads as
  // clearing the note) and 1.0.1 ChartEncoding.title (`title?: string | null`); docs/generator.md "Extracted shapes" (only the member's
  // declared type node counts, looked through parentheses; null stays out of the type)
  it('flags a member declared as a union with null as nullable and keeps null out of its type', () => {
    const types = extractTheme(
      'note: Note | null; wrapped?: (string | null); title?: string | null; plain?: string; viaAlias?: MaybeNote; inner?: Record<string, string | null>;',
      'export interface Note { text?: string; }',
      'type MaybeNote = Note | null;',
    );
    assert.deepEqual(prop(types, 'note'), { name: 'note', optional: false, nullable: true, type: { kind: 'ref', name: 'Note' } });
    assert.deepEqual(prop(types, 'wrapped'), { name: 'wrapped', optional: true, nullable: true, type: { kind: 'string' } });
    assert.deepEqual(prop(types, 'title'), { name: 'title', optional: true, nullable: true, type: { kind: 'string' } });
    for (const name of ['plain', 'viaAlias', 'inner']) assert.equal('nullable' in prop(types, name), false, name);
    assert.deepEqual(prop(types, 'inner').type, { kind: 'record', value: { kind: 'string' } });
  });

  // source: flint-chart 1.1.1 d.ts ChartUpdateOp (a union of inline objects told apart by `op`), FreeformOverlayBody
  // (`FreeformSvgBody | FreeformCloneBody`), UpdateTarget (`SemanticTargetRef | SemanticTargetSelector`, the second a union
  // of inline objects); docs/generator.md "Extracted shapes" (such an alias is a named union, with its JSDoc, referenced by name)
  it('records a non-generic alias of a union of objects as a named union and references it by name', () => {
    const types = extractTheme(
      'op?: Op; body?: Body; target?: Target;',
      "/** One change. */\nexport type Op = { op: 'set'; value: number } | { op: 'clear' } | null;",
      "export interface Svg { type: 'svg'; content: string; }",
      "export interface Clone { type: 'clone'; opacity?: number; }",
      'type Body = Svg | Clone;',
      'interface Ref { elements: string[]; }',
      'type Selector = { select: { key: string } } | { select: { where: string } };',
      'type Target = Ref | Selector;',
    );
    assert.deepEqual(member(types, 'op'), { kind: 'ref', name: 'Op' });
    assert.deepEqual(types.Op, {
      kind: 'union',
      doc: 'One change.',
      members: [
        {
          kind: 'object',
          props: [
            { name: 'op', optional: false, type: { kind: 'literal', value: 'set' } },
            { name: 'value', optional: false, type: { kind: 'number' } },
          ],
        },
        { kind: 'object', props: [{ name: 'op', optional: false, type: { kind: 'literal', value: 'clear' } }] },
      ],
    });
    assert.deepEqual(member(types, 'body'), { kind: 'ref', name: 'Body' });
    assert.deepEqual(types.Body, { kind: 'union', members: [{ kind: 'ref', name: 'Svg' }, { kind: 'ref', name: 'Clone' }] });
    assert.equal(types.Svg.kind, 'object');
    assert.deepEqual(types.Target, { kind: 'union', members: [{ kind: 'ref', name: 'Ref' }, { kind: 'ref', name: 'Selector' }] });
    assert.equal(types.Selector.kind, 'union');
  });

  // source: TypeScript 3.7 release notes, recursive type aliases (an alias may refer to itself inside an object member);
  // docs/generator.md "Extracted shapes" (a named union is referenced by name, so one that refers to itself, directly or
  // through another named union, holds a ref to itself, as a recursive interface does)
  it('records a named union that refers to itself with a ref to itself', () => {
    const types = extractTheme(
      'tree?: Tree; a?: A;',
      "type Tree = { kind: 'leaf' } | { kind: 'node'; children: Tree[] };",
      "type A = { k: 'a'; b?: B } | { k: 'x' };",
      "type B = { k: 'b'; a?: A } | { k: 'y' };",
    );
    assert.deepEqual(member(types, 'tree'), { kind: 'ref', name: 'Tree' });
    assert.deepEqual(types.Tree, {
      kind: 'union',
      members: [
        { kind: 'object', props: [{ name: 'kind', optional: false, type: { kind: 'literal', value: 'leaf' } }] },
        {
          kind: 'object',
          props: [
            { name: 'children', optional: false, type: { kind: 'array', element: { kind: 'ref', name: 'Tree' } } },
            { name: 'kind', optional: false, type: { kind: 'literal', value: 'node' } },
          ],
        },
      ],
    });
    assert.deepEqual(member(types, 'a'), { kind: 'ref', name: 'A' });
    assert.deepEqual((types.A as { members: IrType[] }).members[0], {
      kind: 'object',
      props: [
        { name: 'b', optional: true, type: { kind: 'ref', name: 'B' } },
        { name: 'k', optional: false, type: { kind: 'literal', value: 'a' } },
      ],
    });
    assert.deepEqual((types.B as { members: IrType[] }).members[0], {
      kind: 'object',
      props: [
        { name: 'a', optional: true, type: { kind: 'ref', name: 'A' } },
        { name: 'k', optional: false, type: { kind: 'literal', value: 'b' } },
      ],
    });
  });

  // source: docs/generator.md "Extracted shapes" (any alias other than a named union is inlined, which cannot hold one that
  // refers to itself: extraction fails naming it instead of overflowing the stack)
  it('fails naming an alias that refers to itself and is not a named union', () => {
    assert.throws(() => extractTheme('json?: Json;', 'type Json = string | { items: Json[] };'), /Json refers to itself/);
    assert.throws(() => extractTheme('list?: List;', 'type List = { next?: List };'), /List refers to itself/);
  });

  // source: flint-chart 1.0.1 d.ts ChartChrome (`false | {...}`), SizeToken (`string | number`); docs/generator.md "Extracted shapes" (only
  // a union of at least two objects, object interfaces or such named unions is named; a generic alias stays unsupported)
  it('keeps inlining an alias that is not a union of objects', () => {
    const types = extractTheme(
      'chrome?: Chrome; size?: Size; dict?: DictOrObject; one?: One; gen?: Gen<number>;',
      'type Chrome = false | { header?: boolean };',
      'type Size = string | number;',
      'interface Dict { [key: string]: number; }',
      'type DictOrObject = Dict | { a: number };',
      'type One = { a: number } | null;',
      'type Gen<T> = { a: T } | { b: T };',
    );
    assert.equal(member(types, 'chrome').kind, 'union');
    assert.deepEqual(member(types, 'size'), { kind: 'union', members: [{ kind: 'string' }, { kind: 'number' }] });
    assert.deepEqual(member(types, 'dict'), {
      kind: 'union',
      members: [{ kind: 'ref', name: 'Dict' }, { kind: 'object', props: [{ name: 'a', optional: false, type: { kind: 'number' } }] }],
    });
    assert.deepEqual(member(types, 'one'), { kind: 'object', props: [{ name: 'a', optional: false, type: { kind: 'number' } }] });
    assert.equal(member(types, 'gen').kind, 'unsupported');
    for (const name of ['Chrome', 'Size', 'DictOrObject', 'One', 'Gen']) assert.equal(name in types, false, name);
  });

  // source: flint-chart 1.1.1 d.ts SemanticTargetRef.visual (`SemanticTarget['visual']`, an inline object member of the
  // interface SemanticTarget); docs/generator.md "Extracted shapes" (an indexed access the checker resolves to one object type maps to its
  // members; one that resolves to something else stays unsupported)
  it('maps an indexed access that resolves to one object type to that object', () => {
    const types = extractTheme(
      "visual?: Target['visual']; kind?: Target['visual']['kind']; items?: Target['items'];",
      "interface Target {\n  visual: {\n    kind: 'mark' | 'path';\n    /** The role. */\n    role: string;\n  };\n  items: string[];\n}",
    );
    assert.deepEqual(member(types, 'visual'), {
      kind: 'object',
      props: [
        { name: 'kind', optional: false, type: { kind: 'literalUnion', values: ['mark', 'path'] } },
        { name: 'role', optional: false, type: { kind: 'string' }, doc: 'The role.' },
      ],
    });
    assert.deepEqual(member(types, 'kind'), { kind: 'literalUnion', values: ['mark', 'path'] });
    assert.deepEqual(member(types, 'items'), { kind: 'unsupported', text: "Target['items']" });
  });

  // source: review D2-7 (the IR keys named types by name; a named union is a named type, so a second declaration under its
  // name fails as two interfaces do)
  it('fails when a named union shares its name with another declaration', () => {
    const dir = mkdtempSync(join(tmpdir(), 'flint-dts-'));
    try {
      writeFileSync(join(dir, 'package.json'), JSON.stringify({ name: 'fake', version: '0.0.0', types: 'index.d.ts' }));
      writeFileSync(join(dir, 'a.d.ts'), 'export type Body = { a: number } | { b: number };\n');
      writeFileSync(join(dir, 'b.d.ts'), 'export interface Body { c?: string; }\n');
      writeFileSync(
        join(dir, 'index.d.ts'),
        [
          "import type { Body as A } from './a';",
          "import type { Body as B } from './b';",
          'export interface AssembleOptions { a?: A; }',
          'export interface ThemeSpec { b?: B; }',
          'export interface ChartAssemblyInput { x?: number; }',
          'export interface ChartEncoding { x?: number; }',
          'export interface SemanticAnnotation { x?: number; }',
        ].join('\n'),
      );
      assert.throws(() => extractTypes(dir), /Body is declared twice: a\.d\.ts and b\.d\.ts/);
    } finally {
      rmSync(dir, { recursive: true, force: true });
    }
  });
});

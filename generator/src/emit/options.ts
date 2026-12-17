// options / theming emitter (design §7.4): one sealed partial DTO class per IR object type, members in IR order,
// [JsonPropertyName], WhenWritingNull, [JsonNumberHandling(Strict)], closed-generic VerbatimKeyDictionaryConverter<T>
// (IntKeyDictionaryConverter<T> for number keys) on map members, and a trailing [JsonExtensionData] Extensions. A record
// keyed by string literals is a class with one member per key; an open literal union (`'a' | string`) is a string-backed
// struct with its converter, one per literal set. Unmapped constructs fail with their IR path.
// A named union whose members one string literal member tells apart is a discriminated union: an abstract base, one
// sealed derived class per member, an Unknown<Alias> class and a converter (docs/generator.md "Discriminated unions").
// Also writes FlintMapJsonContext, which registers the map value types those converters resolve (design §5.1); it is a
// context of its own because System.Text.Json reads [JsonSerializable] from one partial declaration only. The derived
// classes are registered in FlintUnionJsonContext, through which their converters read and write.
import { ordinal, type Ir, type IrProp, type IrType } from '../ir.ts';
import { pascal } from '../naming.ts';
import { OverrideUse, type Overrides } from '../overrides.ts';
import { breakingLine, obsoleteAttribute, retainedMembers, type KeptMember } from '../retired.ts';
import { csString, docComment, emptyResult, header, type EmitResult } from './common.ts';

/** Emission roots: every class reachable from one root only is emitted into that root's namespace and folder. */
const ROOTS = [
  { type: 'AssembleOptions', namespace: 'Graspea.Flint', folder: 'Options' },
  { type: 'ThemeSpec', namespace: 'Graspea.Flint.Theming', folder: 'Theming' },
  { type: 'InteractionSpec', namespace: 'Graspea.Flint', folder: 'Interaction' },
  { type: 'InteractionPresetOptions', namespace: 'Graspea.Flint', folder: 'Interaction' },
  { type: 'ChartUpdate', namespace: 'Graspea.Flint', folder: 'Updates' },
] as const;

/**
 * `flint-chart/interactive` `InteractionPresetOptions`: preset type -> its options. It is not emitted itself; each member
 * type is a preset's options class (a mapped member is `<Preset>Options`, such as `LassoSelectOptions`), without `id`,
 * which lives on the entry (`InteractionPresetSpec` omits it, and upstream rejects `options.id`). `InteractionEntry`
 * gets one factory per preset.
 */
const PRESETS = 'InteractionPresetOptions';

/** On a get-only discriminator override, so that a derived class serialized as its own type under host options with
 * `IgnoreReadOnlyProperties = true` still writes it (docs/generator.md "Discriminated unions"). */
const NEVER = '    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]\n';

/** On the backing property of a kept option member: public only so that source-generated contexts and the name tables
 * reach its key without an obsolete member. Fully qualified, because the class header has no System.ComponentModel using. */
const EDITOR_HIDDEN = '[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]';

/** How the doc comment of a widened member's facade names the form it keeps. */
const WAS_FORM = { string: 'string', double: 'number' } as const;

/** A named type reached from more than one root: shared, like the hand-written ContinuousMarkCrossSection. */
const SHARED = { namespace: 'Graspea.Flint', folder: 'Options' } as const;

/**
 * The namespace and folder of every named type reachable from a root: its root's, or SHARED when more than one root
 * reaches it. Decided from reachability alone, so it does not depend on the order the emitter meets the types.
 */
function placeNamedTypes(ir: Ir): Map<string, { namespace: string; folder: string }> {
  const reachedBy = new Map<string, Set<(typeof ROOTS)[number]>>();
  const refs = (node: unknown, out: string[]): void => {
    if (node === null || typeof node !== 'object') return;
    const n = node as { kind?: unknown; name?: unknown };
    if (n.kind === 'ref' && typeof n.name === 'string') out.push(n.name);
    for (const v of Object.values(node)) refs(v, out);
  };
  for (const root of ROOTS) {
    const queue: string[] = [root.type];
    const seen = new Set(queue);
    while (queue.length > 0) {
      const name = queue.shift()!;
      if (!reachedBy.has(name)) reachedBy.set(name, new Set());
      reachedBy.get(name)!.add(root);
      const next: string[] = [];
      refs(ir.types[name], next);
      for (const r of next) {
        // Another root keeps its own namespace and does not pass this root on.
        if (seen.has(r) || ROOTS.some((o) => o.type === r)) continue;
        seen.add(r);
        queue.push(r);
      }
    }
  }
  return new Map([...reachedBy].map(([name, roots]) => [name, roots.size === 1 ? [...roots][0] : SHARED]));
}

/** Classes whose members are assembler options (ThemeCompileDefaults extends Partial<AssembleOptions>). */
const OPTION_CLASSES: ReadonlySet<string> = new Set(['AssembleOptions', 'ThemeCompileDefaults']);

/** Hand-written value types that overrides may name (they take no `!` in PublicAPI lines). */
const VALUE_TYPES = new Set(['Graspea.Flint.ChartSize']);

/** A mapped C# type: `cs` as written in source, `api` as PublicAPI.txt writes it, both without nullability. */
interface CsType {
  cs: string;
  api: string;
  value: boolean;
  /** JsonNode: nullable even as an element, because JSON null is a value. */
  node?: boolean;
  /** For maps: the converter and its closed generic argument. */
  converter?: 'VerbatimKeyDictionaryConverter' | 'IntKeyDictionaryConverter';
  converterArg?: string;
  remark?: string;
}

interface ClassPlan {
  name: string;
  namespace: string;
  folder: string;
  path: string;
  doc?: string;
  /** `mapped`: the member type, already mapped (the keys of a literal-keyed record share one value type). */
  props: Array<IrProp & { mapped?: CsType }>;
  /** Set on the derived class of a discriminated union member: the union, whose discriminator the class overrides. */
  base?: UnionPlan;
}

/** A discriminated union: its abstract base, the discriminator, one derived class per member and the unknown class. */
interface UnionPlan {
  name: string;
  namespace: string;
  folder: string;
  doc?: string;
  /** The discriminator's wire name and C# property. */
  disc: string;
  discName: string;
  /** Per union member, in IR order: its literal and its derived class. */
  members: Array<{ literal: string; cls: string }>;
  unknown: string;
}

/** A named union's members as objects told apart by `disc`, or why it is not discriminated. */
type Discrimination =
  | { disc: string; members: Array<{ literal: string; props: IrProp[]; ref?: string; doc?: string }> }
  | { reason: string };

/**
 * A named union is discriminated when every member is an object (inline or a ref to an object interface) and exactly one
 * member name is required with a string literal type in every member, the literals distinct.
 */
function discriminate(ir: Ir, name: string): Discrimination {
  const union = ir.types[name];
  if (union?.kind !== 'union') return { reason: `${name} is not a named union` };
  const members: Array<{ props: IrProp[]; ref?: string; doc?: string }> = [];
  for (const m of union.members) {
    const target = m.kind === 'ref' ? ir.types[m.name] : undefined;
    if (m.kind === 'object') members.push({ props: m.props });
    else if (m.kind === 'ref' && target?.kind === 'object') members.push({ props: target.props, ref: m.name, doc: target.doc });
    else return { reason: `the member ${m.kind === 'ref' ? m.name : m.kind} is not an object` };
  }
  const literal = (props: IrProp[], key: string) => {
    const p = props.find((x) => x.name === key);
    return p && !p.optional && p.type.kind === 'literal' && typeof p.type.value === 'string' ? p.type.value : undefined;
  };
  const candidates = members[0].props
    .map((p) => p.name)
    .filter((key) => members.every((m) => literal(m.props, key) !== undefined) && new Set(members.map((m) => literal(m.props, key))).size === members.length);
  if (candidates.length !== 1) {
    return {
      reason:
        candidates.length === 0
          ? 'no member name is required with a string literal in every member, the literals distinct'
          : `${andList(candidates)} each tell the members apart`,
    };
  }
  const [disc] = candidates;
  return { disc, members: members.map((m) => ({ ...m, literal: literal(m.props, disc)! })) };
}

/** The last Pascal word of a name: `ChartUpdateOp` -> `Op`, `FreeformOverlayBody` -> `Body`. */
const lastWord = (name: string) => name.split(/(?<=[a-z0-9])(?=[A-Z])/).at(-1)!;

/** An open literal union (`'a' | 'b' | string`) and the members typed by it; identical literal sets share one struct. */
interface OpenUnion {
  values: string[];
  /** Per member: its IR path, the name it proposes (owner's last path segment + member) and the owner's namespace and folder. */
  uses: Array<{ path: string; name: string; namespace: string; folder: string }>;
}

/** The struct of an open literal union: its name, namespace and folder. */
type OpenName = { name: string; namespace: string; folder: string };

/** Members a string-backed struct declares itself, so no literal may take them. */
const STRUCT_MEMBERS = new Set(['Value', 'ToString', 'Equals', 'GetHashCode', 'GetType', 'EqualityContract']);

const JSON_NODE: CsType = { cs: 'JsonNode', api: 'System.Text.Json.Nodes.JsonNode', value: false, node: true };

/** Element position: JsonNode stays nullable, other reference types are non-null. */
const inner = (t: CsType) => ({ cs: t.node ? `${t.cs}?` : t.cs, api: t.node || t.value ? `${t.api}${t.node ? '?' : ''}` : `${t.api}!` });

function andList(items: string[]): string {
  return items.length <= 1 ? items.join('') : `${items.slice(0, -1).join(', ')} and ${items.at(-1)}`;
}

/** A generated options or theming class as the spec-to-C# name tables see it (design §12.7). */
export interface OptionClass {
  /** Namespace-qualified name, such as `Graspea.Flint.Theming.ThemeInk`. */
  name: string;
  /** Members in IR order: wire name, C# property and the C# type as the generated class declares it, without `?`. */
  members: Array<{ wire: string; name: string; type: string }>;
}

/** A generated open literal union struct as the spec-to-C# name tables see it: its literals and their properties. */
export interface OpenStruct {
  /** Namespace-qualified name, such as `Graspea.Flint.Theming.PointInk`. */
  name: string;
  literals: Array<{ wire: string; member: string }>;
}

export function emitOptions(ir: Ir, overrides: Overrides): EmitResult {
  return buildOptions(ir, overrides).result;
}

/** Every generated options and theming class with its members, in the order the classes are emitted. */
export function optionClasses(ir: Ir, overrides: Overrides): OptionClass[] {
  return buildOptions(ir, overrides).classes;
}

/** The generator/retired.json paths of the removed option members the emitter put back (docs/generator.md "Retired members"). */
export function retainedPaths(ir: Ir, overrides: Overrides): string[] {
  return buildOptions(ir, overrides).kept;
}

/** The interaction presets with their `InteractionEntry` factory and namespace-qualified options class, in emission order. */
export function interactionPresets(ir: Ir, overrides: Overrides): Array<{ type: string; method: string; options: string }> {
  return buildOptions(ir, overrides).presets.map((p) => ({ type: p.type, method: pascal(p.type), options: `Graspea.Flint.${p.cls}` }));
}

/** Every generated open literal union struct, by name. */
export function openStructs(ir: Ir, overrides: Overrides): OpenStruct[] {
  return buildOptions(ir, overrides).structs;
}

/** A generated discriminated union as the spec-to-C# name tables see it (names namespace-qualified). */
export interface DiscriminatedUnion {
  name: string;
  /** The discriminator's wire name. */
  discriminator: string;
  /** Per member: its literal and derived class. */
  members: Array<{ literal: string; cls: string }>;
  unknown: string;
}

/** Every generated discriminated union, by name. */
export function discriminatedUnions(ir: Ir, overrides: Overrides): DiscriminatedUnion[] {
  return buildOptions(ir, overrides).unions;
}

/** Two passes: the first finds every member of each open literal union, so the struct name can be chosen from all of them. */
type Built = {
  result: EmitResult;
  classes: OptionClass[];
  structs: OpenStruct[];
  unions: DiscriminatedUnion[];
  presets: Array<{ type: string; cls: string; required: boolean }>;
  kept: string[];
};

function buildOptions(ir: Ir, overrides: Overrides): Built {
  const opens = new Map<string, OpenUnion>();
  buildPass(ir, overrides, opens, undefined);
  const names = new Map<string, OpenName>();
  for (const [key, u] of opens) {
    const best = [...u.uses].sort((a, b) => a.name.length - b.name.length || ordinal(a.name, b.name))[0];
    names.set(key, { name: best.name, namespace: best.namespace, folder: best.folder });
  }
  return buildPass(ir, overrides, new Map(), names);
}

const openKey = (values: string[]) => values.join('\n');

/** The last segment of an IR path, without `{*}` and `[]`: `ThemeMarks.point` -> `point`. */
const lastSegment = (path: string) => path.split('.').at(-1)!.replace(/\{\*\}|\[\d*\]/g, '');

function buildPass(
  ir: Ir,
  overrides: Overrides,
  opens: Map<string, OpenUnion>,
  openNames: Map<string, OpenName> | undefined,
): Built {
  const use = new OverrideUse(overrides);
  const errors: string[] = [];
  const classes = new Map<string, ClassPlan>();
  const queue: ClassPlan[] = [];
  /** Map value types (typeof form) that VerbatimKeyDictionaryConverter<T> resolves from FlintMapJsonContext. */
  const contextTypes = new Set<string>();
  const placed = placeNamedTypes(ir);

  const unions = new Map<string, UnionPlan>();
  for (const path of Object.keys(overrides.widened)) {
    const union = overrides.unions[path];
    if (union === undefined || union === 'JsonNode') errors.push(`widened:${path} needs a unions entry naming the type it widens to`);
  }
  /** Kept option members (generator/retired.json) by the overrides path of their class (docs/generator.md "Retired members"). */
  const retained = retainedMembers(ir);
  /** The ledger paths of the kept members put back, for retainedPaths. */
  const kept: string[] = [];

  const plan = (p: ClassPlan) => {
    const existing = classes.get(p.name);
    if (existing) {
      if (existing.path !== p.path) errors.push(`class name collision "${p.name}": ${existing.path} and ${p.path}`);
      else if (existing.base !== p.base) {
        errors.push(`${p.name} is a member of the discriminated union ${(existing.base ?? p.base)!.name} and also referenced directly`);
      }
      return;
    }
    classes.set(p.name, p);
    queue.push(p);
  };

  /** The C# type of a `unions` entry at the path, or undefined without one. */
  const overrideType = (path: string): CsType | undefined => {
    const union = use.union(path);
    if (union === undefined) return undefined;
    return union === 'JsonNode' ? JSON_NODE : { cs: union, api: union, value: VALUE_TYPES.has(union) };
  };

  const undiscriminated = (t: IrType) => t.kind === 'ref' && ir.types[t.name]?.kind === 'union' && !('disc' in discriminate(ir, t.name));

  /** Plans the base, one derived class per member and the unknown class of a discriminated union, once. */
  function planUnion(name: string, d: Extract<Discrimination, { disc: string }>, owner: ClassPlan): CsType {
    let u = unions.get(name);
    if (!u) {
      const place = placed.get(name) ?? owner;
      u = { name, namespace: place.namespace, folder: place.folder, doc: ir.types[name].doc, disc: d.disc, discName: pascal(d.disc), members: [], unknown: `Unknown${name}` };
      unions.set(name, u);
      for (const m of d.members) {
        const path = m.ref ?? `${name}[${m.literal}]`;
        const cls = m.ref ?? use.rename(path) ?? pascal(m.literal) + lastWord(name);
        u.members.push({ literal: m.literal, cls });
        const doc = m.doc ?? m.props.find((p) => p.name === d.disc)?.doc ?? `The \`${m.literal}\` member of \`${name}\`.`;
        plan({ name: cls, namespace: u.namespace, folder: u.folder, path, doc, props: m.props, base: u });
      }
    }
    return { cs: name, api: `${u.namespace}.${name}`, value: false };
  }

  const fail = (path: string, what: string): CsType => {
    errors.push(`${path}: ${what}`);
    return { cs: 'object', api: 'object', value: false };
  };

  function mapType(t: IrType, path: string, owner: ClassPlan, propName: string): CsType {
    const dedup = use.dedup(path);
    if (dedup !== undefined) {
      const shape = t.kind === 'object' ? t.props.map((p) => `${p.name}${p.optional ? '?' : ''}:${p.type.kind}`).join(',') : t.kind;
      if (shape !== 'height:number,width:number') return fail(path, `dedup to ${dedup} needs {width: number, height: number}, found ${shape}`);
      return { cs: dedup, api: dedup, value: VALUE_TYPES.has(dedup) };
    }
    const nested = (props: IrProp[], doc?: string): CsType => {
      const name = owner.name === PRESETS ? `${pascal(propName)}Options` : owner.name + pascal(propName);
      plan({ name, namespace: owner.namespace, folder: owner.folder, path, doc, props });
      return { cs: name, api: `${owner.namespace}.${name}`, value: false };
    };

    switch (t.kind) {
      case 'string':
        return { cs: 'string', api: 'string', value: false };
      case 'number':
        return { cs: 'double', api: 'double', value: true };
      case 'boolean':
        return { cs: 'bool', api: 'bool', value: true };
      case 'literal':
        if (typeof t.value === 'string') return { cs: 'string', api: 'string', value: false, remark: `Value: \`${t.value}\`.` };
        return fail(path, `non-string literal ${JSON.stringify(t.value)}`);
      case 'literalUnion': {
        if (!t.open) return { cs: 'string', api: 'string', value: false, remark: `One of: ${t.values.map((v) => `\`${v}\``).join(', ')}.` };
        const key = openKey(t.values);
        const u = opens.get(key) ?? { values: t.values, uses: [] };
        opens.set(key, u);
        u.uses.push({ path, name: pascal(lastSegment(owner.path)) + pascal(propName), namespace: owner.namespace, folder: owner.folder });
        const named = openNames?.get(key);
        if (!named) return { cs: 'string', api: 'string', value: false }; // first pass
        const known = t.values.map((v) => `\`${v}\` (\`${named.name}.${literalMember(v) ?? '?'}\`)`);
        return {
          cs: named.name,
          api: `${named.namespace}.${named.name}`,
          value: true,
          remark: `${known.length > 1 ? `${known.slice(0, -1).join(', ')}, ${known.at(-1)}` : known[0]} or any other string.`,
        };
      }
      case 'array': {
        // An array of a union no element type maps (`(string | FilterFieldOptions)[]`, a named union that is not
        // discriminated) or of `unknown` or `any` maps as a whole.
        const whole = t.element.kind === 'union' || t.element.kind === 'unsupported' || t.element.kind === 'unknown' || t.element.kind === 'any' || undiscriminated(t.element);
        if (whole && use.union(path) === 'JsonNode') return JSON_NODE;
        const el = mapType(t.element, `${path}[]`, owner, propName);
        if (el.node) return fail(`${path}[]`, 'JsonNode array elements would be written with the caller\'s options');
        const i = inner(el);
        return { cs: `${i.cs}[]`, api: `${i.api}[]`, value: false, remark: el.remark && `Each item: ${el.remark.charAt(0).toLowerCase()}${el.remark.slice(1)}` };
      }
      case 'tuple':
        if (t.elements.every((e) => e.kind === 'number')) return { cs: 'double[]', api: 'double[]', value: false };
        return overrideType(path) ?? fail(path, 'tuple with non-number elements (map it in overrides.json "unions")');
      case 'record': {
        if (t.keys) {
          // One member per key, all of one value type, mapped once (so an object value is one class, `<Record>Value`).
          const keyed: ClassPlan = { name: owner.name + pascal(propName), namespace: owner.namespace, folder: owner.folder, path, props: [] };
          const v = mapType(t.value, `${path}{*}`, keyed, 'value');
          keyed.props = t.keys.map((k) => ({ name: k, optional: true, doc: `The entry for the \`${k}\` key.`, type: t.value, mapped: v }));
          plan(keyed);
          return { cs: keyed.name, api: `${keyed.namespace}.${keyed.name}`, value: false };
        }
        const v = mapType(t.value, `${path}{*}`, owner, propName);
        const i = inner(v);
        // JsonNode values are written with WriteTo and never resolved from the context.
        if (!v.node) contextTypes.add(i.api.replace(/!/g, '').replace(/\?$/, ''));
        const [key, keyApi] = t.key === 'number' ? ['int', 'int'] : ['string', 'string!'];
        return {
          cs: `Dictionary<${key}, ${i.cs}>`,
          api: `System.Collections.Generic.Dictionary<${keyApi}, ${i.api}>`,
          value: false,
          converter: t.key === 'number' ? 'IntKeyDictionaryConverter' : 'VerbatimKeyDictionaryConverter',
          converterArg: i.cs,
        };
      }
      case 'object':
        return nested(t.props);
      case 'ref': {
        const target = ir.types[t.name];
        if (!target) return fail(path, `reference to ${t.name}, which the IR does not contain`);
        if (target.kind === 'record') return mapType(target, t.name, owner, propName);
        if (target.kind === 'union') {
          const d = discriminate(ir, t.name);
          if ('disc' in d) return planUnion(t.name, d, owner);
          return overrideType(path) ?? fail(path, `ref ${t.name}, a union that is not discriminated: ${d.reason} (map it in overrides.json "unions")`);
        }
        if (target.kind !== 'object') return fail(t.name, `named type of kind ${target.kind}`);
        const place = placed.get(t.name) ?? owner;
        plan({ name: t.name, namespace: place.namespace, folder: place.folder, path: t.name, doc: target.doc, props: target.props });
        return { cs: t.name, api: `${place.namespace}.${t.name}`, value: false };
      }
      case 'partial':
        return mapType(t.of, path, owner, propName);
      case 'mapped':
        if (use.flatten(path)) return nested(t.props);
        return fail(path, `mapped type ${t.text} (accept it with overrides.json "flatten")`);
      case 'intersection': {
        const props: IrProp[] = [];
        for (const m of t.members) {
          const resolved = m.kind === 'partial' ? m.of : m;
          const obj = resolved.kind === 'ref' ? ir.types[resolved.name] : resolved;
          if (obj?.kind !== 'object') return fail(path, 'intersection with a non-object member');
          props.push(...obj.props);
        }
        return nested(props.sort((a, b) => ordinal(a.name, b.name)));
      }
      default: {
        // Only here: a member the mapping maps keeps its type, so an entry written ahead for a wider upstream type
        // (a pending path) leaves the pinned version's member as it is.
        return overrideType(path) ?? fail(path, `${t.kind}${'text' in t ? ` ${t.text}` : ''} (map it in overrides.json "unions")`);
      }
    }
  }

  for (const root of ROOTS) {
    const t = ir.types[root.type];
    if (t?.kind === 'object') plan({ name: root.type, namespace: root.namespace, folder: root.folder, path: root.type, doc: t.doc, props: t.props });
  }

  const rendered = new Map<string, { content: string; api: string[] }>();
  const shapes: OptionClass[] = [];
  /** Preset type -> its options class and whether a member is required. */
  const presets: Array<{ type: string; cls: string; required: boolean }> = [];
  while (queue.length > 0) {
    const c = queue.shift()!;
    if (c.name === PRESETS) {
      for (const p of c.props) presets.push({ type: p.name, cls: mapType(p.type, `${c.path}.${p.name}`, c, p.name).cs, required: false });
      continue;
    }
    const preset = presets.filter((x) => x.cls === c.name);
    if (preset.length > 0) {
      c.props = c.props.filter((p) => p.name !== 'id');
      for (const x of preset) x.required = c.props.some((p) => !p.optional);
    }
    const full = `${c.namespace}.${c.name}`;
    const api = [full, `${full}.${c.name}() -> void`];
    const members: string[] = [];
    const shape: OptionClass = { name: full, members: [] };
    shapes.push(shape);
    const names = new Map<string, string>([['Extensions', `${c.path} (Extensions)`], [c.name, `${c.path} (class name)`]]);
    const base = c.base;
    if (base) {
      // The discriminator comes first: the override that names the class.
      const literal = base.members.find((m) => m.cls === c.name)!.literal;
      names.set(base.discName, `${c.path}.${base.disc} (discriminator)`);
      members.push(
        docComment('    ', `Always \`${literal}\`.`) + `    [JsonPropertyName("${base.disc}")]\n${NEVER}    public override string ${base.discName} => ${csString(literal)};\n`,
      );
      api.push(`override ${full}.${base.discName}.get -> string!`);
    }
    const claim = (n: string, path: string) => {
      const clash = names.get(n);
      if (clash !== undefined) {
        errors.push(`member name collision "${n}": ${clash} and ${path}`);
        return false;
      }
      names.set(n, path);
      return true;
    };
    // A kept member goes in at its ordinal place, unless upstream restored the member: then the IR's member wins.
    const props: Array<IrProp & { mapped?: CsType; retained?: KeptMember }> = [...c.props];
    for (const r of retained.get(c.path) ?? []) {
      if (props.some((p) => p.name === r.prop.name)) continue;
      const at = props.findIndex((p) => ordinal(p.name, r.prop.name) > 0);
      props.splice(at < 0 ? props.length : at, 0, { ...r.prop, retained: r });
    }
    for (const p of props) {
      if (base && p.name === base.disc) continue;
      const path = `${c.path}.${p.name}`;
      const name = use.rename(path) ?? pascal(p.name);
      const t = p.mapped ?? mapType(p.type, path, c, p.name);
      // Only where the unions entry applied (t.api is the entry's type): on a pin that does not widen the member the
      // entry matches nothing and stays pending.
      const widening = !p.retained && overrides.widened[path] !== undefined && t.api === overrides.unions[path] ? use.widen(path) : undefined;
      const facade = widening !== undefined && breakingLine(widening.widenedIn) === breakingLine(ir.upstream.version) ? widening : undefined;
      // The property that owns the JSON key: the member itself, a widened member's union-typed property, or a kept
      // member's backing property. A facade keeps the shipped name beside it.
      const prop = p.retained ? `Retained${name}` : (widening?.name ?? name);
      if (!claim(prop, path) || ((p.retained || facade) && !claim(name, path))) continue;
      if (p.retained) kept.push(p.retained.path);
      shape.members.push({ wire: p.name, name: prop, type: t.cs });
      const ignoredBy = OPTION_CLASSES.has(c.name) ? ir.catalog.ignoredOptions[p.name] : undefined;
      // A required member that takes null: unset is written as null (upstream reads `value: null` on an update op as
      // "clear"), not left out.
      const writesNull = p.nullable === true && !p.optional;
      const remarks = [
        t.remark,
        writesNull && 'Required upstream, where `null` is a value: an unset member is written as `null`.',
        ignoredBy && `Overwritten by the ${andList(ignoredBy)} ${ignoredBy.length === 1 ? 'backend' : 'backends'}.`,
        facade && `Replaces \`${name}\`, which reads only the ${WAS_FORM[facade.was]} form and is obsolete (FLINT0002).`,
        p.retained &&
          `Backs the obsolete \`${name}\` (FLINT0001): flint-chart ${p.retained.retiredIn} removed the key and ignores it. Public, and not obsolete, so that source-generated contexts and \`flint-cs to-csharp\` reach the key without a warning; deleted with \`${name}\` in the next breaking window.`,
        p.retained ? undefined : use.docs(path),
      ].filter((r): r is string => !!r);
      const attrs = [`[JsonPropertyName("${p.name}")]`, `[JsonIgnore(Condition = JsonIgnoreCondition.${writesNull ? 'Never' : 'WhenWritingNull'})]`];
      if (p.retained) attrs.unshift(EDITOR_HIDDEN);
      if (t.converterArg) attrs.push(`[JsonConverter(typeof(${t.converter}<${t.converterArg}>))]`);
      if (t.node) attrs.push('[JsonConverter(typeof(JsonNodePassThroughConverter))]');
      members.push(
        docComment('    ', p.doc ?? `The \`${p.name}\` member.`, remarks.join('\n\n') || undefined) +
          attrs.map((a) => `    ${a}\n`).join('') +
          `    public ${t.cs}? ${prop} { get; set; }\n`,
      );
      api.push(`${full}.${prop}.get -> ${t.api}?`, `${full}.${prop}.set -> void`);
      if (facade) {
        // As ChartEncoding.Scheme: the string form assigns through the union's implicit conversion; double? has no lifted one.
        const set = facade.was === 'string' ? 'value' : `value is null ? null : (${t.cs})value.Value`;
        members.push(
          facadeMember(
            `The ${WAS_FORM[facade.was]} form of \`${prop}\`; null when it holds another form. Never written as a member of its own.`,
            undefined,
            p.name,
            name,
            facade.was,
            `    [Obsolete("Use ${c.name}.${prop}, which also holds the forms flint-chart ${facade.widenedIn} added to ${p.name}; this member reads null for them.", ` +
              'DiagnosticId = "FLINT0002", UrlFormat = "https://github.com/graspea/flint-chart-dotnet/blob/main/docs/deprecations.md#{0}")]\n',
            `${prop}?.${facade.read}`,
            `${prop} = ${set}`,
          ),
        );
        api.push(`${full}.${name}.get -> ${facade.was}?`, `${full}.${name}.set -> void`);
      }
      if (p.retained) {
        const keptRemarks = [
          `Removed in flint-chart ${p.retained.retiredIn}, which ignores the key; kept until the next breaking window. Reads and writes \`${prop}\`, which owns the key; never written as a member of its own.`,
          use.docs(path),
        ].filter((r): r is string => !!r);
        members.push(facadeMember(p.doc ?? `The \`${p.name}\` member.`, keptRemarks.join('\n\n'), p.name, name, t.cs, obsoleteAttribute('    ', p.retained.retiredIn), prop, `${prop} = value`));
        api.push(`${full}.${name}.get -> ${t.api}?`, `${full}.${name}.set -> void`);
      }
    }
    members.push(
      docComment('    ', 'Members this version does not model, kept for round-trips; written after the known members.') +
        '    [JsonExtensionData]\n    public Dictionary<string, JsonElement>? Extensions { get; set; }\n',
    );
    api.push(
      `${full}.Extensions.get -> System.Collections.Generic.Dictionary<string!, System.Text.Json.JsonElement>?`,
      `${full}.Extensions.set -> void`,
    );
    const content =
      `${header(ir)}\n` +
      'using System.Collections.Generic;\nusing System.Text.Json;\nusing System.Text.Json.Nodes;\nusing System.Text.Json.Serialization;\n' +
      'using Graspea.Flint.Serialization;\n\n' +
      `namespace ${c.namespace};\n\n` +
      docComment('', c.doc ?? `The \`${c.path}\` object.`, use.docs(c.path)) +
      '[JsonNumberHandling(JsonNumberHandling.Strict)]\n' +
      `public sealed partial class ${c.name}${base ? ` : ${base.name}` : ''}\n{\n${members.join('\n')}}\n`;
    rendered.set(`${c.folder}/${c.name}.g.cs`, { content, api });
  }

  const unionShapes: DiscriminatedUnion[] = [];
  for (const u of unions.values()) {
    for (const name of [u.name, u.unknown]) {
      const clash = classes.get(name);
      if (clash) errors.push(`type name collision "${name}": ${clash.path} and the discriminated union ${u.name}`);
    }
    if (u.discName === u.name || u.discName === 'Extensions') errors.push(`${u.name}: the discriminator ${u.disc} gives the member name ${u.discName}, which the class declares`);
    const qualified = (cls: string) => `${u.namespace}.${cls}`;
    unionShapes.push({ name: qualified(u.name), discriminator: u.disc, members: u.members.map((m) => ({ literal: m.literal, cls: qualified(m.cls) })), unknown: qualified(u.unknown) });
    const files = unionFiles(ir, u, use.docs(u.name));
    rendered.set(`${u.folder}/${u.name}.g.cs`, files.base);
    rendered.set(`${u.folder}/${u.unknown}.g.cs`, files.unknown);
    rendered.set(`Json/${u.name}Converter.g.cs`, files.converter);
  }
  if (unions.size > 0) {
    const derived = [...unions.values()].flatMap((u) => u.members.map((m) => `${u.namespace}.${m.cls}`)).sort(ordinal);
    rendered.set('Json/FlintUnionJsonContext.g.cs', {
      content:
        `${header(ir)}\nusing System.Text.Json.Serialization;\n\nnamespace Graspea.Flint.Serialization;\n\n` +
        '/// <summary>The derived classes of the generated discriminated unions, which their converters read and write through.</summary>\n' +
        '[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, NumberHandling = JsonNumberHandling.Strict)]\n' +
        derived.map((t) => `[JsonSerializable(typeof(${t}))]\n`).join('') +
        'internal sealed partial class FlintUnionJsonContext : JsonSerializerContext;\n',
      api: [],
    });
  }

  const structs: string[] = [];
  const structShapes: OpenStruct[] = [];
  for (const [key, named] of openNames ?? []) {
    const u = opens.get(key);
    if (!u) continue;
    const full = `${named.namespace}.${named.name}`;
    const paths = [...new Set(u.uses.map((x) => x.path))];
    const clash =
      classes.get(named.name)?.path ??
      (unions.has(named.name) ? `the discriminated union ${named.name}` : undefined) ??
      (structs.includes(full) ? '(another open literal union)' : undefined);
    if (clash !== undefined) {
      errors.push(`type name collision "${named.name}": ${clash} and ${paths.join(', ')}`);
      continue;
    }
    const members = new Map<string, string>();
    for (const v of u.values) {
      const member = literalMember(v);
      if (member === undefined) {
        errors.push(`${paths[0]}: literal "${v}" gives no C# member name`);
        continue;
      }
      if (STRUCT_MEMBERS.has(member) || member === named.name || members.has(member)) {
        errors.push(`${paths[0]}: literal "${v}" gives the member name ${member}, which ${members.has(member) ? `"${members.get(member)}" also gives` : `the struct ${named.name} declares`}`);
        continue;
      }
      members.set(member, v);
    }
    structs.push(full);
    structShapes.push({ name: full, literals: [...members].map(([member, wire]) => ({ wire, member })) });
    const struct = openStruct(ir, named, paths, members);
    rendered.set(`${named.folder}/${named.name}.g.cs`, struct.type);
    rendered.set(`Json/${named.name}Converter.g.cs`, struct.converter);
  }

  if (presets.length > 0) {
    const factories = presetFactories(ir, presets);
    rendered.set('Interaction/InteractionEntry.Presets.g.cs', factories.entry);
    rendered.set('Json/InteractionPresetJsonContext.g.cs', factories.context);
  }

  // string keeps the context non-empty (the converter compiles against it) and is the commonest map value.
  contextTypes.add('string');
  rendered.set('Json/FlintMapJsonContext.g.cs', {
    content:
      `${header(ir)}\nusing System.Text.Json.Serialization;\n\nnamespace Graspea.Flint.Serialization;\n\n` +
      '/// <summary>Map value types of the generated members, resolved by <see cref="VerbatimKeyDictionaryConverter{T}"/>.</summary>\n' +
      '[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, NumberHandling = JsonNumberHandling.Strict)]\n' +
      [...contextTypes].sort(ordinal).map((t) => `[JsonSerializable(typeof(${t}))]\n`).join('') +
      'internal sealed partial class FlintMapJsonContext : JsonSerializerContext;\n',
    api: [],
  });

  use.assertAllUsed((key) => !key.includes('/') && !key.startsWith('catalog.'));
  if (errors.length > 0) throw new Error(`Cannot map these IR constructs:\n  ${errors.join('\n  ')}`);

  const result = emptyResult();
  for (const path of [...rendered.keys()].sort(ordinal)) {
    const { content, api } = rendered.get(path)!;
    result.files.push({ path, content });
    result.apiLines.push(...api);
  }
  result.ownedTypes = [
    ...[...classes.values()].filter((c) => c.name !== PRESETS).map((c) => `${c.namespace}.${c.name}`),
    ...structs,
    ...structs.map((t) => `Graspea.Flint.Serialization.${t.slice(t.lastIndexOf('.') + 1)}Converter`),
    ...[...unions.values()].flatMap((u) => [`${u.namespace}.${u.name}`, `${u.namespace}.${u.unknown}`, `Graspea.Flint.Serialization.${u.name}Converter`]),
  ].sort(ordinal);
  return {
    result,
    classes: shapes.sort((a, b) => ordinal(a.name, b.name)),
    structs: structShapes.sort((a, b) => ordinal(a.name, b.name)),
    unions: unionShapes.sort((a, b) => ordinal(a.name, b.name)),
    presets,
    kept,
  };
}

/**
 * An [Obsolete] member that keeps a shipped name and type beside the property that owns its JSON key, and forwards to it.
 * [JsonIgnore]: System.Text.Json's source generator suppresses only CS0612 and CS0618, so a serialised FLINT000x member
 * would fail every source-generated context over its class. The key's own [JsonPropertyName]: an ignored member still
 * claims a name (its CLR name, or the host naming policy's form of it), and an unknown key of that name would be dropped
 * instead of reaching Extensions; the property that owns the key wins the shared name.
 */
function facadeMember(doc: string, remarks: string | undefined, wire: string, name: string, type: string, obsolete: string, get: string, set: string): string {
  return (
    docComment('    ', doc, remarks) +
    `    [JsonPropertyName("${wire}")]\n` +
    '    [JsonIgnore]\n' +
    obsolete +
    `    public ${type}? ${name}\n` +
    '    {\n' +
    `        get => ${get};\n` +
    `        set => ${set};\n` +
    '    }\n'
  );
}

/**
 * The files of a discriminated union besides its derived classes: the abstract base, which only the generated classes
 * can derive from (docs/versioning.md), the class for a discriminator this version does not know, and the converter,
 * whose logic is the hand-written DiscriminatedUnion helper. A `docs` entry for the alias is a remark of the base, after
 * the list of classes.
 */
function unionFiles(ir: Ir, u: UnionPlan, docs: string | undefined): Record<'base' | 'unknown' | 'converter', { content: string; api: string[] }> {
  const full = `${u.namespace}.${u.name}`;
  const unknownFull = `${u.namespace}.${u.unknown}`;
  const disc = `\`${u.disc}\``;
  const listed = andList(u.members.map((m) => `\`${m.cls}\` (\`${m.literal}\`)`));
  const base =
    `${header(ir)}\nusing System.Text.Json.Serialization;\nusing Graspea.Flint.Serialization;\n\nnamespace ${u.namespace};\n\n` +
    docComment(
      '',
      u.doc ?? `The \`${u.name}\` union.`,
      [`One of the classes told apart by ${disc}: ${listed}.\n\`${u.unknown}\` holds an ${disc} this version does not know.`, docs]
        .filter((r): r is string => !!r)
        .join('\n\n'),
    ) +
    `[JsonConverter(typeof(${u.name}Converter))]\npublic abstract partial class ${u.name}\n{\n` +
    docComment('    ', 'Only the generated classes derive from this class.') +
    `    private protected ${u.name}()\n    {\n    }\n\n` +
    docComment('    ', `The ${disc} member, which names the class.`) +
    `    [JsonPropertyName("${u.disc}")]\n    public abstract string ${u.discName} { get; }\n}\n`;
  // The parameter is named after the discriminator (`op`, `type`); a C# keyword there would fail the build, not this emitter.
  const param = u.discName[0].toLowerCase() + u.discName.slice(1);
  const unknown =
    `${header(ir)}\nusing System.Collections.Generic;\nusing System.Text.Json;\nusing System.Text.Json.Serialization;\n\nnamespace ${u.namespace};\n\n` +
    docComment('', `A \`${u.name}\` whose ${disc} this version does not know, kept for round-trips.`) +
    `public sealed partial class ${u.unknown} : ${u.name}\n{\n` +
    docComment('    ', `Creates a value with the given ${disc}.`) +
    `    /// <param name="${param}">The <c>${u.disc}</c> string, written verbatim.</param>\n` +
    `    /// <exception cref="ArgumentNullException"><paramref name="${param}"/> is null.</exception>\n` +
    `    public ${u.unknown}(string ${param})\n    {\n        ArgumentNullException.ThrowIfNull(${param});\n        ${u.discName} = ${param};\n    }\n\n` +
    docComment('    ', `The ${disc} string, written verbatim.`) +
    `    [JsonPropertyName("${u.disc}")]\n${NEVER}    public override string ${u.discName} { get; }\n\n` +
    docComment('    ', `The other members, written after ${disc}.`) +
    '    [JsonExtensionData]\n    public Dictionary<string, JsonElement>? Extensions { get; set; }\n}\n';
  const conv = `Graspea.Flint.Serialization.${u.name}Converter`;
  const converter =
    `${header(ir)}\nusing System.ComponentModel;\nusing System.Text.Json;\nusing System.Text.Json.Serialization;\nusing ${u.namespace};\n\n` +
    'namespace Graspea.Flint.Serialization;\n\n' +
    `/// <summary>Reads and writes <see cref="${u.name}"/> by its <c>${u.disc}</c> member. Infrastructure: public only so that a\n` +
    '/// host source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>\n' +
    `[EditorBrowsable(EditorBrowsableState.Never)]\npublic sealed class ${u.name}Converter : JsonConverter<${u.name}>\n{\n` +
    '    /// <inheritdoc/>\n' +
    `    public override ${u.name} Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>\n` +
    `        DiscriminatedUnion.Read<${u.name}>(ref reader, ${csString(u.disc)}, static value => value switch\n        {\n` +
    u.members.map((m) => `            ${csString(m.literal)} => FlintUnionJsonContext.Default.${m.cls},\n`).join('') +
    '            _ => null,\n' +
    `        }, static (value, extensions) => new ${u.unknown}(value) { Extensions = extensions });\n\n` +
    '    /// <inheritdoc/>\n' +
    `    public override void Write(Utf8JsonWriter writer, ${u.name} value, JsonSerializerOptions options)\n    {\n` +
    `        if (value is ${u.unknown} unknown)\n        {\n` +
    `            DiscriminatedUnion.WriteUnknown(writer, ${csString(u.disc)}, unknown.${u.discName}, unknown.Extensions);\n        }\n` +
    '        else\n        {\n            DiscriminatedUnion.Write(writer, value, FlintUnionJsonContext.Default);\n        }\n    }\n}\n';
  return {
    base: { content: base, api: [full, `abstract ${full}.${u.discName}.get -> string!`] },
    unknown: {
      content: unknown,
      api: [
        unknownFull,
        `${unknownFull}.${u.unknown}(string! ${param}) -> void`,
        `override ${unknownFull}.${u.discName}.get -> string!`,
        `${unknownFull}.Extensions.get -> System.Collections.Generic.Dictionary<string!, System.Text.Json.JsonElement>?`,
        `${unknownFull}.Extensions.set -> void`,
      ],
    },
    converter: {
      content: converter,
      api: [
        conv,
        `${conv}.${u.name}Converter() -> void`,
        `override ${conv}.Read(ref System.Text.Json.Utf8JsonReader reader, System.Type! typeToConvert, System.Text.Json.JsonSerializerOptions! options) -> ${full}!`,
        `override ${conv}.Write(System.Text.Json.Utf8JsonWriter! writer, ${full}! value, System.Text.Json.JsonSerializerOptions! options) -> void`,
      ],
    },
  };
}

/**
 * One `InteractionEntry` factory per preset (`InteractionEntry.Navigate(options, id)`), which writes the typed options
 * into the generic `Options` map through a source-generated context, so it stays trimming- and AOT-safe. A preset with a
 * required option takes its options; the others default to none.
 */
function presetFactories(ir: Ir, presets: Array<{ type: string; cls: string; required: boolean }>) {
  const methods = presets.map(({ type, cls, required }) => {
    const name = pascal(type);
    const parameter = required ? `${cls} options` : `${cls}? options = null`;
    return {
      code:
        docComment('    ', `An entry of the \`${type}\` preset.`) +
        `    /// <param name="options">The preset's options${required ? '; it has a required member' : '; null writes none'}.</param>\n` +
        '    /// <param name="id">The entry\'s id; null lets upstream use the type.</param>\n' +
        '    /// <returns>The entry.</returns>\n' +
        `    public static InteractionEntry ${name}(${parameter}, string? id = null) =>\n` +
        `        Preset(${csString(type)}, id, options is null ? null : JsonSerializer.SerializeToNode(options, InteractionPresetJsonContext.Default.${cls}));\n`,
      api: `static Graspea.Flint.InteractionEntry.${name}(Graspea.Flint.${cls}${required ? '!' : '?'} options${required ? '' : ' = null'}, string? id = null) -> Graspea.Flint.InteractionEntry!`,
    };
  });
  const entry =
    `${header(ir)}\nusing System.Text.Json;\nusing Graspea.Flint.Serialization;\n\nnamespace Graspea.Flint;\n\n` +
    `public sealed partial class InteractionEntry\n{\n${methods.map((m) => m.code).join('\n')}}\n`;
  const classes = [...new Set(presets.map((x) => x.cls))].sort(ordinal);
  const context =
    `${header(ir)}\nusing System.Text.Json.Serialization;\n\nnamespace Graspea.Flint.Serialization;\n\n` +
    '/// <summary>The interaction preset options classes, which the <c>InteractionEntry</c> factories write into <c>Options</c>.</summary>\n' +
    '[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, NumberHandling = JsonNumberHandling.Strict)]\n' +
    classes.map((c) => `[JsonSerializable(typeof(Graspea.Flint.${c}))]\n`).join('') +
    'internal sealed partial class InteractionPresetJsonContext : JsonSerializerContext;\n';
  return { entry: { content: entry, api: methods.map((m) => m.api) }, context: { content: context, api: [] } };
}

/** The C# member of an open union literal: Pascal(literal), or undefined when the literal gives no name. */
function literalMember(value: string): string | undefined {
  try {
    return pascal(value);
  } catch {
    return undefined;
  }
}

/** The string-backed struct of an open literal union and its converter (the pattern of the constant structs, design §4.1). */
function openStruct(
  ir: Ir,
  named: OpenName,
  paths: string[],
  members: Map<string, string>,
): { type: { content: string; api: string[] }; converter: { content: string; api: string[] } } {
  const { name, namespace } = named;
  const full = `${namespace}.${name}`;
  const statics = [...members].map(
    ([member, value]) => `${docComment('    ', `The \`${value}\` value.`)}    public static readonly ${name} ${member} = new(${csString(value)});\n`,
  );
  const type =
    `${header(ir)}\nusing System.Text.Json.Serialization;\nusing Graspea.Flint.Serialization;\n\nnamespace ${namespace};\n\n` +
    docComment(
      '',
      `A value of ${andList(paths.map((p) => `\`${p}\``))}: one of the values below or any other string, written verbatim.`,
      'Any string converts implicitly; a null string gives null.',
    ) +
    `[JsonConverter(typeof(${name}Converter))]\npublic readonly partial record struct ${name}\n{\n` +
    docComment('    ', 'Creates a value from its wire string.') +
    `    /// <param name="value">The string, written verbatim.</param>\n` +
    `    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>\n` +
    `    public ${name}(string value)\n    {\n        ArgumentNullException.ThrowIfNull(value);\n        Value = value;\n    }\n\n` +
    statics.join('\n') +
    '\n' +
    docComment('    ', `The wire string; null only for \`default(${name})\`, which cannot be serialised.`) +
    '    public string Value { get; }\n\n' +
    docComment('    ', 'A value from its wire string.') +
    '    /// <param name="value">The string, written verbatim.</param>\n' +
    `    public static implicit operator ${name}(string value) => new(value);\n\n` +
    docComment('    ', 'A value from its wire string; null for a null string.') +
    '    /// <param name="value">The string, written verbatim, or null.</param>\n' +
    `    public static implicit operator ${name}?(string? value) => value is null ? default(${name}?) : new ${name}(value);\n\n` +
    docComment('    ', 'The wire string.') +
    `    /// <returns><see cref="Value"/>, or an empty string for <c>default(${name})</c>.</returns>\n` +
    '    public override string ToString() => Value ?? string.Empty;\n}\n';
  const typeApi = [
    full,
    `${full}.${name}() -> void`,
    `${full}.${name}(string! value) -> void`,
    `${full}.Equals(${full} other) -> bool`,
    `${full}.Value.get -> string!`,
    `override ${full}.GetHashCode() -> int`,
    `override ${full}.ToString() -> string!`,
    `static ${full}.operator !=(${full} left, ${full} right) -> bool`,
    `static ${full}.operator ==(${full} left, ${full} right) -> bool`,
    `static ${full}.implicit operator ${full}(string! value) -> ${full}`,
    `static ${full}.implicit operator ${full}?(string? value) -> ${full}?`,
    ...[...members.keys()].map((m) => `static readonly ${full}.${m} -> ${full}`),
    `~override ${full}.Equals(object obj) -> bool`,
  ];
  const conv = `Graspea.Flint.Serialization.${name}Converter`;
  const converter =
    `${header(ir)}\nusing System.ComponentModel;\nusing System.Text.Json;\nusing System.Text.Json.Serialization;\nusing ${namespace};\n\n` +
    'namespace Graspea.Flint.Serialization;\n\n' +
    `/// <summary>Writes <see cref="${name}"/> as its string, verbatim. Infrastructure: public only so that a host\n` +
    '/// source-generated <see cref="JsonSerializerContext"/> can instantiate it.</summary>\n' +
    `[EditorBrowsable(EditorBrowsableState.Never)]\npublic sealed class ${name}Converter : JsonConverter<${name}>\n{\n` +
    '    /// <inheritdoc/>\n' +
    `    public override ${name} Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>\n` +
    `        StringBacked.Read(ref reader, static value => new ${name}(value));\n\n` +
    '    /// <inheritdoc/>\n' +
    `    public override void Write(Utf8JsonWriter writer, ${name} value, JsonSerializerOptions options) =>\n` +
    `        StringBacked.Write<${name}>(writer, value.Value);\n}\n`;
  const converterApi = [
    conv,
    `${conv}.${name}Converter() -> void`,
    `override ${conv}.Read(ref System.Text.Json.Utf8JsonReader reader, System.Type! typeToConvert, System.Text.Json.JsonSerializerOptions! options) -> ${full}`,
    `override ${conv}.Write(System.Text.Json.Utf8JsonWriter! writer, ${full} value, System.Text.Json.JsonSerializerOptions! options) -> void`,
  ];
  return { type: { content: type, api: typeApi }, converter: { content: converter, api: converterApi } };
}

import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { diffIr, retiredEntries } from '../src/diff.ts';
import type { Ir } from '../src/ir.ts';
import { breakingLine, facadeCatalog, keepable, memberPath, mergeLedger, obsoleteIn, retainedMembers, retirementStatus, type RetiredEntry } from '../src/retired.ts';
import { syntheticIr } from './support/synthetic-ir.ts';

const entry = (retiredIn: string, extra: Partial<RetiredEntry> = {}): RetiredEntry => ({ path: 'catalog.channels[angle]', lastSeenIn: '0.0.1', retiredIn, was: 'angle', ...extra });

const at = (version: string, channels: string[]) => {
  const ir = syntheticIr();
  ir.upstream.version = version;
  ir.catalog.channels = channels;
  return ir;
};
const removal = (from: Ir, to: Ir) => retiredEntries(diffIr(from, to), from.upstream.version, to.upstream.version, from);

describe('retired', () => {
  // source: part 3 §8.4 (breaking windows: pre-1.0 upstream minors, post-1.0 upstream majors)
  it('names the breaking line of a version', () => {
    assert.deepEqual(['0.5.1', '0.6.0', '1.0.0', '1.9.3', '2.0.0'].map(breakingLine), ['0.5', '0.6', '1', '1', '2']);
  });

  // source: part 3 §8.4 (kept until the next breaking window, never shorter than one upstream minor line) and the
  // maintainer decision recorded in docs/deprecations.md (members deleted in a breaking window carry deletedIn)
  it('keeps a member obsolete within its breaking line and removes it after it or when deleted', () => {
    assert.equal(retirementStatus(entry('0.5.2'), '0.5.9'), 'obsolete');
    assert.equal(retirementStatus(entry('0.5.2'), '0.6.0'), 'removed');
    assert.equal(retirementStatus(entry('1.2.0'), '1.9.0'), 'obsolete');
    assert.equal(retirementStatus(entry('1.9.5'), '2.0.0'), 'removed');
    assert.equal(retirementStatus(entry('2.0.0'), '2.0.0'), 'obsolete');
    assert.equal(retirementStatus(entry('1.0.0', { deletedIn: '1.0.0' }), '1.0.0'), 'removed');
  });

  // source: docs/generator.md "Retired members" (the facades put back catalog nodes only; an option-member entry has no catalog path)
  it('leaves option-member entries out of the facade catalog', () => {
    const ir = syntheticIr();
    ir.upstream.version = '1.2.1';
    ir.retired = [
      { path: 'types.AssembleOptions.props[rowNamesAbove].type.props[scale]', lastSeenIn: '1.1.1', retiredIn: '1.2.0', was: { name: 'scale', optional: false, type: { kind: 'number' } } },
    ];
    assert.doesNotThrow(() => facadeCatalog(ir));
    const { catalog, obsolete } = facadeCatalog(ir);
    assert.equal(obsolete.size, 0);
    assert.equal(catalog, ir.catalog);
  });

  // source: design §7.8 (emitters keep emitting retired members; the ledger keys them by template and backend)
  it('puts obsolete members back into the facade catalog and records where', () => {
    const ir = syntheticIr();
    const base = 'catalog.chartTypes[Line Chart].backends.vegalite';
    ir.retired = [
      { path: `${base}.channels[size]`, lastSeenIn: '0.5.0', retiredIn: '0.5.1', was: 'size' },
      { path: `${base}.properties[smooth]`, lastSeenIn: '0.5.0', retiredIn: '0.5.1', was: { key: 'smooth', label: 'Smooth', type: 'binary' } },
      { path: `${base}.properties[interpolate].options[="step"]`, lastSeenIn: '0.5.0', retiredIn: '0.5.1', was: { label: 'Step', value: 'step' } },
      { path: 'catalog.themePresets[dark]', lastSeenIn: '0.5.0', retiredIn: '0.5.1', was: { id: 'dark', label: 'Dark', description: 'Night.' } },
      { path: `${base}.properties[gone]`, lastSeenIn: '0.4.0', retiredIn: '0.4.1', was: { key: 'gone', label: 'Gone', type: 'binary' } },
    ];
    const { catalog, obsolete } = facadeCatalog(ir);
    const vegalite = catalog.chartTypes[0].backends.vegalite;
    assert.deepEqual(vegalite.channels, ['x', 'y', 'color', 'size']);
    assert.deepEqual(vegalite.properties.map((p) => p.key), ['interpolate', 'showPoints', 'strokeWidth', 'smooth']);
    assert.deepEqual(vegalite.properties[0].options?.map((o) => o.label), ['Default', 'Monotone', 'Step']);
    assert.deepEqual(catalog.themePresets.map((p) => p.id), ['powerbi-light', 'dark']);
    assert.equal(ir.catalog.chartTypes[0].backends.vegalite.channels.length, 3);
    assert.equal(obsoleteIn(obsolete, `${base}.properties[smooth]`), '0.5.1');
    assert.equal(obsoleteIn(obsolete, `${base}.properties[gone]`), undefined);
    assert.equal(obsoleteIn(obsolete, `${base}.properties[showPoints]`), undefined);
  });

  // source: design §7.8 (a retired template keeps everything it declared)
  it('reads a member of an obsolete template or backend as obsolete', () => {
    const obsolete = new Map([['catalog.chartTypes[Pie].backends.excel', '0.5.1']]);
    assert.equal(obsoleteIn(obsolete, 'catalog.chartTypes[Pie].backends.excel.properties[k].options[="a"]'), '0.5.1');
    assert.equal(obsoleteIn(obsolete, 'catalog.chartTypes[Pie].backends.vegalite.channels[x]'), undefined);
    // A backend id with a hyphen (image-charts) is a backend path too.
    const hyphen = new Map([['catalog.chartTypes[Pie].backends.image-charts', '1.0.1']]);
    assert.equal(obsoleteIn(hyphen, 'catalog.chartTypes[Pie].backends.image-charts.channels[color]'), '1.0.1');
  });

  // source: design §7.8 (an entry within its lifetime is emitted from its snapshot)
  it('fails on an obsolete entry without a snapshot', () => {
    const ir = syntheticIr();
    ir.retired = [{ path: 'catalog.channels[angle]', lastSeenIn: '0.5.0', retiredIn: '0.5.1' }];
    assert.throws(() => facadeCatalog(ir), /catalog\.channels\[angle\] is within its lifetime but has no "was" snapshot/);
  });

  // source: generator/src/cli.ts `extract` (the ledger records the removals between the committed IR and the new one);
  // part 3 §8.4 (a retired member is kept until the next breaking window); docs/generator.md "Retired members"
  it('replaces the entry of a member upstream removes again, also across a major', () => {
    const with1 = at('1.1.1', ['angle', 'x', 'y']);
    const without1 = at('1.2.0', ['x', 'y']);
    const with2 = at('1.3.0', ['angle', 'x', 'y']);
    const without2 = at('1.4.0', ['x', 'y']);
    let ledger = mergeLedger([], removal(with1, without1));
    assert.deepEqual(mergeLedger(ledger, removal(without1, with2)), ledger);
    ledger = mergeLedger(ledger, removal(with2, without2));
    assert.deepEqual(ledger, [{ path: 'catalog.channels[angle]', lastSeenIn: '1.3.0', retiredIn: '1.4.0', was: 'angle' }]);

    const stale: RetiredEntry = { path: 'catalog.channels[angle]', lastSeenIn: '1.1.1', retiredIn: '1.2.0', was: 'angle', deletedIn: '2.0.0' };
    const v200 = at('2.0.0', ['angle', 'x', 'y']);
    const v210 = at('2.1.0', ['x', 'y']);
    assert.equal(retirementStatus(stale, '2.1.0'), 'removed');
    const merged = mergeLedger([stale], removal(v200, v210));
    assert.deepEqual(merged, [{ path: 'catalog.channels[angle]', lastSeenIn: '2.0.0', retiredIn: '2.1.0', was: 'angle' }]);
    assert.equal(retirementStatus(merged[0], '2.1.0'), 'obsolete');
  });

  // source: generator/src/cli.ts `extract` (the ledger is written only when something was removed); docs/generator.md
  // "Retired members" (a maintainer corrects retiredIn or sets deletedIn by hand)
  it('keeps the ledger as it is when nothing was removed', () => {
    const corrected = [entry('1.2.1', { retiredIn: '1.2.0' })];
    assert.deepEqual(mergeLedger(corrected, []), corrected);
    const other = entry('1.2.1', { path: 'catalog.channels[size]' });
    assert.deepEqual(mergeLedger(corrected, [other]), [...corrected, other]);
  });

  // source: docs/generator.md "Retired members" (the overrides.json path of a member is its type, then its keys, without props[] and type)
  it('maps a type-member ledger path to its overrides path', () => {
    assert.equal(memberPath('types.A.props[b].type.props[c]'), 'A.b.c');
    assert.equal(memberPath('types.A.props[b]'), 'A.b');
  });

  // source: docs/generator.md "Retired members", option-members bullet (only a number member is kept so far)
  it('keeps only number snapshots', () => {
    for (const optional of [true, false]) for (const nullable of [true, false]) assert.equal(keepable({ name: 'a', optional, nullable, type: { kind: 'number' } }), true);
    for (const kind of ['string', 'boolean', 'object']) assert.equal(keepable({ name: 'a', optional: true, type: { kind } }), false, kind);
    assert.equal(keepable(undefined), false);
  });

  const KEPT = 'types.AssembleOptions.props[compatProbe].type.props[rowScale]';
  const number = { name: 'rowScale', optional: true, type: { kind: 'number' } };

  // source: docs/generator.md "Retired members", option-members bullet (the options emitter keeps obsolete number members, by class)
  it('lists obsolete keepable option members by class', () => {
    const ir = syntheticIr();
    ir.upstream.version = '1.2.1';
    ir.retired = [
      { path: KEPT, lastSeenIn: '1.1.1', retiredIn: '1.2.0', was: number },
      { path: 'types.AssembleOptions.props[compatProbe].type.props[ended]', lastSeenIn: '1.1.1', retiredIn: '1.2.0', deletedIn: '1.2.0', was: { ...number, name: 'ended' } },
      { path: 'types.AssembleOptions.props[compatProbe].type.props[text]', lastSeenIn: '1.1.1', retiredIn: '1.2.0', was: { name: 'text', optional: true, type: { kind: 'string' } } },
      entry('1.2.0'),
    ];
    const kept = retainedMembers(ir);
    assert.deepEqual([...kept.keys()], ['AssembleOptions.compatProbe']);
    assert.equal(kept.get('AssembleOptions.compatProbe')!.length, 1);
    const [member] = kept.get('AssembleOptions.compatProbe')!;
    assert.equal(member.prop.name, 'rowScale');
    assert.equal(member.retiredIn, '1.2.0');
    assert.equal(member.path, KEPT);
  });

  // source: src/retired.ts facadeCatalog (an obsolete entry without its snapshot cannot be emitted)
  it('fails on an obsolete option member without a snapshot', () => {
    const ir = syntheticIr();
    ir.upstream.version = '1.2.1';
    ir.retired = [{ path: KEPT, lastSeenIn: '1.1.1', retiredIn: '1.2.0' }];
    assert.throws(() => retainedMembers(ir), /has no "was" snapshot/);
  });
});

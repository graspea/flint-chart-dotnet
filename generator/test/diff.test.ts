import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import { diffIr, diffMarkdown, retiredEntries } from '../src/diff.ts';
import type { Ir, IrProp } from '../src/ir.ts';
import { syntheticIr } from './support/synthetic-ir.ts';

describe('diff', () => {
  const pair = () => {
    const before = syntheticIr();
    const after = syntheticIr();
    after.upstream.version = '0.6.0';
    return { before, after };
  };

  // source: design §7.2 (ir-diff: added / removed / changed, with IR paths)
  it('reports the root-most added and removed nodes and changed values by IR path', () => {
    const { before, after } = pair();
    after.catalog.chartTypes[0].backends.vegalite.channels = ['x', 'y'];
    after.catalog.chartTypes[0].backends.vegalite.properties[0].label = 'Interpolation';
    after.catalog.themePresets.push({ id: 'nyt', label: 'New York Times', description: 'News.' });
    assert.deepEqual(diffIr(before, after), [
      {
        change: 'removed',
        path: 'catalog.chartTypes[Line Chart].backends.vegalite.channels[color]',
        before: '"color"',
      },
      {
        change: 'changed',
        path: 'catalog.chartTypes[Line Chart].backends.vegalite.properties[interpolate].label',
        before: '"Curve"',
        after: '"Interpolation"',
      },
      { change: 'added', path: 'catalog.themePresets[nyt]', after: '{…}' },
      { change: 'changed', path: 'upstream.version', before: '"0.5.1"', after: '"0.6.0"' },
    ]);
  });

  // source: design §7.2 (the table feeds the sync PR body)
  it('renders a markdown table and a no-change line', () => {
    const { before, after } = pair();
    assert.equal(
      diffMarkdown(diffIr(before, after)),
      '| Change | IR path | Before | After |\n|---|---|---|---|\n| changed | `upstream.version` | `"0.5.1"` | `"0.6.0"` |\n',
    );
    assert.equal(diffMarkdown([]), 'No IR changes.\n');
  });

  it('escapes backslashes before pipes so a cell cannot split the row', () => {
    const row = diffMarkdown([{ change: 'changed', path: 'p', before: 'a\\|b', after: 'c\\' }]).split('\n')[2];
    assert.equal(row, '| changed | `p` | `a\\\\\\|b` | `c\\\\` |');
  });

  // source: design §7.8 (vanished chart types, channels, properties, option values, semantic types, presets are retired,
  // keyed by template and backend, with the version in which they vanished)
  it('turns catalog removals into retirement entries and ignores metadata', () => {
    const { before, after } = pair();
    after.catalog.chartTypes[0].backends.vegalite.properties[0].options!.pop();
    delete after.catalog.chartTypes[0].backends.vegalite.category;
    after.catalog.semanticTypes = [];
    assert.deepEqual(retiredEntries(diffIr(before, after), '0.5.1', '0.6.0'), [
      {
        path: 'catalog.chartTypes[Line Chart].backends.vegalite.properties[interpolate].options[="monotone"]',
        lastSeenIn: '0.5.1',
        retiredIn: '0.6.0',
      },
      { path: 'catalog.semanticTypes[YearMonth]', lastSeenIn: '0.5.1', retiredIn: '0.6.0' },
    ]);
  });

  // source: design §7.8 (emitters keep emitting retired members, so the ledger keeps what they need)
  it('keeps the removed node as the snapshot when given the IR it diffed from', () => {
    const { before, after } = pair();
    after.catalog.chartTypes[0].backends.vegalite.properties.splice(1, 1);
    assert.deepEqual(retiredEntries(diffIr(before, after), '0.5.1', '0.6.0', before), [
      {
        path: 'catalog.chartTypes[Line Chart].backends.vegalite.properties[showPoints]',
        lastSeenIn: '0.5.1',
        retiredIn: '0.6.0',
        was: { key: 'showPoints', label: 'Points', type: 'binary' },
      },
    ]);
  });

  // source: design §7.8 and part 9 §14.8.1 (a backend id may contain a hyphen: image-charts)
  it('retires a template and a channel of a backend whose id has a hyphen', () => {
    const { before, after } = pair();
    before.catalog.chartTypes[0].backends['image-charts'] = { channels: ['x', 'y', 'color'], properties: [] };
    after.catalog.chartTypes[0].backends['image-charts'] = { channels: ['x', 'y'], properties: [] };
    assert.deepEqual(retiredEntries(diffIr(before, after), '0.5.1', '0.6.0'), [
      { path: 'catalog.chartTypes[Line Chart].backends.image-charts.channels[color]', lastSeenIn: '0.5.1', retiredIn: '0.6.0' },
    ]);
    delete after.catalog.chartTypes[0].backends['image-charts'];
    assert.deepEqual(retiredEntries(diffIr(before, after), '0.5.1', '0.6.0'), [
      { path: 'catalog.chartTypes[Line Chart].backends.image-charts', lastSeenIn: '0.5.1', retiredIn: '0.6.0' },
    ]);
  });

  const owner = (props: IrProp[]): Ir['types'] => ({
    AssembleOptions: { kind: 'object', props: [{ name: 'rowNamesAbove', optional: true, type: { kind: 'object', props } }] },
  });
  const minStep: IrProp = { name: 'minStep', optional: true, type: { kind: 'number' } };
  const scale: IrProp = { name: 'scale', optional: false, type: { kind: 'number' } };
  const SCALE_PATH = 'types.AssembleOptions.props[rowNamesAbove].type.props[scale]';

  // source: docs/generator.md "Retired members", option-members bullet (a removed number option member is recorded with its snapshot)
  it('records a removed number option member with its snapshot', () => {
    const { before, after } = pair();
    before.types = owner([minStep, scale]);
    after.types = owner([minStep, { name: 'room', optional: true, type: { kind: 'number' } }]);
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1', before), [{ path: SCALE_PATH, lastSeenIn: '1.1.1', retiredIn: '1.2.1', was: scale }]);
    const clear: IrProp = { name: 'clear', optional: false, nullable: true, type: { kind: 'number' } };
    before.types = owner([minStep, clear]);
    after.types = owner([minStep]);
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1', before), [
      { path: 'types.AssembleOptions.props[rowNamesAbove].type.props[clear]', lastSeenIn: '1.1.1', retiredIn: '1.2.1', was: clear },
    ]);
  });

  // source: docs/generator.md "Retired members", option-members bullet (only a member the options emitter can keep is recorded)
  it('records no option member it cannot keep', () => {
    const { before, after } = pair();
    before.types = owner([minStep, { name: 'label', optional: true, type: { kind: 'string' } }]);
    after.types = owner([minStep]);
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1', before), [], 'a string member');
    before.types = owner([minStep, scale]);
    after.types = { AssembleOptions: { kind: 'object', props: [] } };
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1', before), [], 'the whole object');
    after.types = owner([minStep]);
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1'), [], 'without before');
    const num = { kind: 'number' } as const;
    before.types = { ChartUpdateOp: { kind: 'union', members: [{ kind: 'object', props: [{ name: 'axes', optional: true, type: num }, { name: 'kept', optional: true, type: num }] }] } };
    after.types = { ChartUpdateOp: { kind: 'union', members: [{ kind: 'object', props: [{ name: 'kept', optional: true, type: num }] }] } };
    assert.ok(diffIr(before, after).some((r) => r.path === 'types.ChartUpdateOp.members[0].props[axes]'));
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1', before), [], 'a member of a union member');
    before.types = { A: { kind: 'object', props: [{ name: 'list', optional: true, type: { kind: 'array', element: { kind: 'object', props: [{ name: 'c', optional: true, type: num }] } } }] } };
    after.types = { A: { kind: 'object', props: [{ name: 'list', optional: true, type: { kind: 'array', element: { kind: 'object', props: [] } } }] } };
    assert.ok(diffIr(before, after).some((r) => r.path === 'types.A.props[list].type.element.props[c]'));
    assert.deepEqual(retiredEntries(diffIr(before, after), '1.1.1', '1.2.1', before), [], 'a prop of an array element');
  });
});

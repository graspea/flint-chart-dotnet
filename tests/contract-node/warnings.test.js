import assert from 'node:assert/strict';
import { test } from 'node:test';
import { warningLines } from './flint.js';

const url = 'https://image-charts.com/chart?cht=lc';

// source: flint-chart 1.2.1 src/image-charts/assemble.ts:44-45 (`_warnings?: ChartWarning[]` on the artifact) and :263
// (returned only when non-empty).
test('reads the _warnings of an Image-Charts artifact', () => {
  const artifact = { type: 'image-charts', url, _warnings: [{ code: 'unknown-locale', message: 'No names for "xx".' }] };
  assert.deepEqual(warningLines('image-charts', artifact), ['unknown-locale: No names for "xx".']);
});

// source: flint-chart 1.1.1 src/image-charts/assemble.ts (artifact { type, url } without warnings) and 1.2.0 :263.
test('an Image-Charts artifact without _warnings has none', () => {
  assert.deepEqual(warningLines('image-charts', { type: 'image-charts', url }), []);
});

// source: the Excel artifact's top-level `warnings` array (flint-chart excel assemble), unchanged by 1.2.0.
test('reads the top-level warnings of an Excel artifact and _warnings elsewhere', () => {
  assert.deepEqual(warningLines('excel', { warnings: [{ code: 'a', message: 'b' }] }), ['a: b']);
  assert.deepEqual(warningLines('vegalite', { _warnings: [{ code: 'c', message: 'd' }] }), ['c: d']);
});

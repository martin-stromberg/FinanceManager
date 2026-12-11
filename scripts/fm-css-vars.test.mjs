// Dependency-free validation unit tests for the whitelisted CSSOM bridge
// FinanceManager.Web/wwwroot/js/fm-css-vars.js (Issue #672, plan section 11.1).
// Covers valid percent/pixel values, clamping, negative/overlong values, NaN,
// non-numeric input, hex colors, invalid colors, tokens and the registry shape.
// Browser-level apply/cleanup/idempotency behavior is covered by cssom-gate.js.
//
// Run with: node --test scripts/fm-css-vars.test.mjs

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const here = path.dirname(fileURLToPath(import.meta.url));
const bridge = require(path.resolve(here, '..', 'FinanceManager.Web', 'wwwroot', 'js', 'fm-css-vars.js'));
const { validateNumber, validateColor, REGISTRY, COLOR_TOKENS } = bridge.internals;

test('registry contains exactly the nine whitelisted attributes', () => {
  const expected = [
    'data-fm-width-percent',
    'data-fm-left-percent',
    'data-fm-height-percent',
    'data-fm-height-px',
    'data-fm-progress-percent',
    'data-fm-color',
    'data-fm-bar-color',
    'data-fm-positive-color',
    'data-fm-negative-color',
  ];
  assert.deepEqual(Object.keys(REGISTRY).sort(), expected.sort());
});

test('registry maps every attribute to exactly one --fm- custom property', () => {
  for (const [attr, entry] of Object.entries(REGISTRY)) {
    assert.match(entry.prop, /^--fm-[a-z-]+$/, `${attr} must map to a --fm- property`);
  }
  const props = Object.values(REGISTRY).map(e => e.prop);
  assert.equal(new Set(props).size, props.length, 'properties must be unique per attribute');
});

test('valid percent values pass through invariant-culture decimals', () => {
  assert.equal(validateNumber('0', 'percent'), '0');
  assert.equal(validateNumber('42', 'percent'), '42');
  assert.equal(validateNumber('42.5', 'percent'), '42.5');
  assert.equal(validateNumber('100', 'percent'), '100');
  assert.equal(validateNumber(' 42 ', 'percent'), '42');
});

test('out-of-range finite values are clamped into range', () => {
  assert.equal(validateNumber('120', 'percent'), '100');
  assert.equal(validateNumber('-5', 'percent'), '0');
  assert.equal(validateNumber('2000', 'px1000'), '1000');
  assert.equal(validateNumber('-0.5', 'px1000'), '0');
});

test('NaN, Infinity and non-numeric input are rejected', () => {
  assert.equal(validateNumber('NaN', 'percent'), null);
  assert.equal(validateNumber('Infinity', 'percent'), null);
  assert.equal(validateNumber('abc', 'percent'), null);
  assert.equal(validateNumber('', 'percent'), null);
  assert.equal(validateNumber('12abc', 'percent'), null);
  assert.equal(validateNumber('42%', 'percent'), null);
  assert.equal(validateNumber('1,5', 'percent'), null); // no comma decimal separator
  assert.equal(validateNumber('1e3', 'percent'), null); // no scientific notation
  assert.equal(validateNumber(null, 'percent'), null);
  assert.equal(validateNumber(undefined, 'percent'), null);
});

test('valid strict hex colors are accepted and normalized', () => {
  assert.equal(validateColor('#a1b2c3', false), '#a1b2c3');
  assert.equal(validateColor('#A1B2C3', false), '#a1b2c3');
  assert.equal(validateColor('#a1b2c3d4', false), '#a1b2c3d4');
  assert.equal(validateColor('  #a1b2c3  ', false), '#a1b2c3');
});

test('invalid colors and CSS function syntax are rejected', () => {
  assert.equal(validateColor('url(evil)', false), null);
  assert.equal(validateColor('expression(alert(1))', false), null);
  assert.equal(validateColor('rgb(1,2,3)', false), null);
  assert.equal(validateColor('hsl(1,2%,3%)', false), null);
  assert.equal(validateColor('red', false), null);
  assert.equal(validateColor('#fff', false), null); // short hex not allowed
  assert.equal(validateColor('#12345', false), null);
  assert.equal(validateColor('#1234567', false), null);
  assert.equal(validateColor('var(--chart-1)', false), null); // raw var() never accepted
  assert.equal(validateColor('', false), null);
  assert.equal(validateColor(null, false), null);
});

test('registered tokens resolve only when tokens are allowed', () => {
  assert.equal(validateColor('chart-1', true), 'var(--chart-1)');
  assert.equal(validateColor('chart-8', true), 'var(--chart-8)');
  assert.equal(validateColor('chart-muted', true), 'var(--chart-muted, var(--muted))');
  assert.equal(validateColor('chart-1', false), null);
  assert.equal(validateColor('chart-9', true), null);
  assert.equal(validateColor('nonexistent-token', true), null);
  // hex colors still pass when tokens are allowed
  assert.equal(validateColor('#a1b2c3', true), '#a1b2c3');
});

test('color token registry is capped at the eight-entry chart palette plus muted', () => {
  const keys = Object.keys(COLOR_TOKENS);
  assert.equal(keys.filter(k => /^chart-\d$/.test(k)).length, 8);
  assert.ok(keys.includes('chart-muted'));
});

test('token-allowing attributes are exactly the three segment/bar color attributes', () => {
  // data-fm-color must stay strict hex-only; the three palette-aware attributes allow tokens.
  assert.equal(REGISTRY['data-fm-color'].validate('chart-1'), null);
  assert.equal(REGISTRY['data-fm-bar-color'].validate('chart-1'), 'var(--chart-1)');
  assert.equal(REGISTRY['data-fm-positive-color'].validate('chart-2'), 'var(--chart-2)');
  assert.equal(REGISTRY['data-fm-negative-color'].validate('chart-3'), 'var(--chart-3)');
});

test('module exposes the browser api surface', () => {
  assert.equal(typeof bridge.api.apply, 'function');
  assert.equal(typeof bridge.api.clear, 'function');
  assert.equal(bridge.api.registeredAttributes.length, 9);
});

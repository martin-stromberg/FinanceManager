// Dependency-free DOM-simulation tests for the drag-over behavior of
// FinanceManager.Web/wwwroot/js/attachments.js (Issue #672, package 6).
// Verifies that the drag state is rendered exclusively via the .is-drag-over
// class and that no direct inline-style writes (el.style.*) remain.
//
// attachments.js is an ES module loaded by Blazor via dynamic import; because
// the repository package.json has no "type": "module", the source is copied to
// a temporary .mjs file so Node can import it unmodified.
//
// Run with: node --test scripts/attachments-dragover.test.mjs

import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const sourcePath = path.resolve(here, '..', 'FinanceManager.Web', 'wwwroot', 'js', 'attachments.js');

let tmpFile;
let mod;

function createFakeElement() {
  const listeners = [];
  const classes = new Set();
  const styleWrites = [];
  const styleTarget = {};
  const el = {
    listeners,
    classList: {
      add: (c) => classes.add(c),
      remove: (c) => classes.delete(c),
      contains: (c) => classes.has(c),
    },
    classes,
    styleWrites,
    // Proxy records every direct style property write; the migration requires none.
    style: new Proxy(styleTarget, {
      set(target, prop, value) {
        styleWrites.push({ prop: String(prop), value });
        target[prop] = value;
        return true;
      },
    }),
    attrs: {},
    getAttribute(name) { return this.attrs[name] ?? null; },
    setAttribute(name, value) { this.attrs[name] = String(value); },
    removeAttribute(name) { delete this.attrs[name]; },
    addEventListener(ev, fn) { listeners.push({ ev, fn }); },
    removeEventListener(ev, fn) {
      const i = listeners.findIndex(l => l.ev === ev && l.fn === fn);
      if (i >= 0) listeners.splice(i, 1);
    },
    dispatch(ev, event = {}) {
      const e = { preventDefault() {}, stopPropagation() {}, ...event };
      for (const l of listeners.filter(l => l.ev === ev)) { l.fn(e); }
    },
  };
  return el;
}

let fakeEl;

before(async () => {
  fakeEl = createFakeElement();
  globalThis.document = {
    getElementById: (id) => (id === 'drop-x' ? fakeEl : null),
    querySelector: () => null,
  };
  const source = fs.readFileSync(sourcePath, 'utf8');
  tmpFile = path.join(fs.mkdtempSync(path.join(os.tmpdir(), 'apjs-')), 'attachments.mjs');
  fs.writeFileSync(tmpFile, source);
  mod = await import(pathToFileURL(tmpFile).href);
});

after(() => {
  delete globalThis.document;
  if (tmpFile) {
    try { fs.rmSync(path.dirname(tmpFile), { recursive: true, force: true }); } catch { }
  }
});

test('source contains no direct inline-style writes', () => {
  const source = fs.readFileSync(sourcePath, 'utf8');
  assert.equal(/\.style\.[a-zA-Z][\w$]*\s*=[^=]/.test(source), false, 'no el.style.<prop> = assignments');
  assert.equal(/\.style\s*\[/.test(source), false, 'no el.style[...] assignments');
  assert.equal(/\.style\.setProperty/.test(source), false, 'no style.setProperty');
  assert.equal(/cssText/.test(source), false, 'no cssText');
  assert.equal(/setAttribute\(\s*['"]style['"]/.test(source), false, "no setAttribute('style')");
});

test('dragenter/dragover add is-drag-over, dragleave/drop remove it', () => {
  mod.registerDropArea('drop-x', 'api/attachments/1/00000000-0000-0000-0000-000000000000', null);

  assert.equal(fakeEl.classList.contains('is-drag-over'), false);
  fakeEl.dispatch('dragenter');
  assert.equal(fakeEl.classList.contains('is-drag-over'), true, 'dragenter highlights');
  fakeEl.dispatch('dragleave');
  assert.equal(fakeEl.classList.contains('is-drag-over'), false, 'dragleave unhighlights');
  fakeEl.dispatch('dragover');
  assert.equal(fakeEl.classList.contains('is-drag-over'), true, 'dragover highlights');
  fakeEl.dispatch('drop', { dataTransfer: { files: [] } });
  assert.equal(fakeEl.classList.contains('is-drag-over'), false, 'drop unhighlights');

  assert.deepEqual(fakeEl.styleWrites, [], 'no direct style writes during drag lifecycle');
  mod.unregisterDropArea('drop-x');
});

test('drop zone colors are defined in app.Attachments.css with exact preserved values', () => {
  const cssPath = path.resolve(here, '..', 'FinanceManager.Web', 'wwwroot', 'css', 'app.Attachments.css');
  const css = fs.readFileSync(cssPath, 'utf8');
  const restBlock = css.match(/\.drop-upload\s*\{([^}]*)\}/);
  const overBlock = css.match(/\.drop-upload\.is-drag-over\s*\{([^}]*)\}/);
  assert.ok(restBlock, '.drop-upload rule exists');
  assert.ok(overBlock, '.drop-upload.is-drag-over rule exists');
  assert.match(restBlock[1], /background:\s*#1c1c1c/, 'resting background preserved');
  assert.match(restBlock[1], /border:\s*1px dashed #555/, 'resting border preserved');
  assert.match(overBlock[1], /background:\s*#222/, 'drag-over background preserved');
  assert.match(overBlock[1], /border-color:\s*#777/, 'drag-over border color preserved');
});

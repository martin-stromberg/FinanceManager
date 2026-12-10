// Dependency-free validation unit tests for financeManager.copyText in
// FinanceManager.Web/wwwroot/js/financeManager.js (Issue #672 usability follow-up).
// Runs against a minimal hand-rolled DOM shim because a real browser clipboard is
// permission-gated; the shim asserts the logic of both copy paths (async clipboard API
// and the fm-offscreen textarea/execCommand fallback), not a real clipboard write.
//
// Run with: node --test scripts/fm-copy-text.test.mjs

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const here = path.dirname(fileURLToPath(import.meta.url));
const fmPath = path.resolve(here, '..', 'FinanceManager.Web', 'wwwroot', 'js', 'financeManager.js');

function makeElement(tag) {
  return {
    tagName: tag,
    value: '',
    classes: new Set(),
    attrs: {},
    selected: false,
    removed: false,
    classList: {
      add(cls) { this.owner.classes.add(cls); },
      remove(cls) { this.owner.classes.delete(cls); },
      contains(cls) { return this.owner.classes.has(cls); },
      toggle(cls, force) { if (force) { this.owner.classes.add(cls); } else { this.owner.classes.delete(cls); } }
    },
    setAttribute(name, value) { this.attrs[name] = value; },
    getAttribute(name) { return this.attrs[name] ?? null; },
    select() { this.selected = true; },
    click() { },
    focus() { }
  };
}

function makeDocument() {
  const doc = {
    readyState: 'complete',
    documentElement: makeElement('html'),
    body: {
      children: [],
      appendChild(el) { this.children.push(el); },
      removeChild(el) {
        const i = this.children.indexOf(el);
        if (i >= 0) { this.children.splice(i, 1); }
        el.removed = true;
      }
    },
    created: [],
    createElement(tag) {
      const el = makeElement(tag);
      el.classList.owner = el;
      this.created.push(el);
      return el;
    },
    querySelector() { return null; },
    addEventListener() { },
    removeEventListener() { },
    execCommandCalls: [],
    execCommandResult: true,
    execCommand(command) {
      this.execCommandCalls.push(command);
      return this.execCommandResult;
    }
  };
  doc.documentElement.classList.owner = doc.documentElement;
  return doc;
}

function loadFinanceManager({ navigatorValue, documentValue }) {
  const fakeWindow = {
    addEventListener() { },
    removeEventListener() { },
    setTimeout(fn) { return 0; },
    clearTimeout() { },
    localStorage: {
      getItem() { return null; },
      setItem() { },
      removeItem() { }
    }
  };

  const saved = {
    window: globalThis.window,
    document: globalThis.document,
    navigator: globalThis.navigator,
    MutationObserver: globalThis.MutationObserver
  };

  Object.defineProperty(globalThis, 'window', { value: fakeWindow, configurable: true, writable: true });
  Object.defineProperty(globalThis, 'document', { value: documentValue, configurable: true, writable: true });
  Object.defineProperty(globalThis, 'navigator', { value: navigatorValue, configurable: true, writable: true });
  Object.defineProperty(globalThis, 'MutationObserver', {
    value: function MutationObserver() { this.observe = function () { }; },
    configurable: true,
    writable: true
  });

  delete require.cache[fmPath];
  require(fmPath);
  const fm = fakeWindow.financeManager;

  const restore = () => {
    for (const [key, value] of Object.entries(saved)) {
      if (value === undefined) {
        delete globalThis[key];
      } else {
        Object.defineProperty(globalThis, key, { value, configurable: true, writable: true });
      }
    }
  };

  return { fm, restore };
}

test('copyText uses the async clipboard API when available', async (t) => {
  const written = [];
  const doc = makeDocument();
  const { fm, restore } = loadFinanceManager({
    navigatorValue: { clipboard: { writeText: (text) => { written.push(text); return Promise.resolve(); } } },
    documentValue: doc
  });
  t.after(restore);

  const result = await fm.copyText('token-123');
  assert.equal(result, true);
  assert.deepEqual(written, ['token-123']);
  assert.equal(doc.created.length, 0, 'no textarea fallback must be created when the async API works');
});

test('copyText falls back to an fm-offscreen textarea and execCommand without the async API', async (t) => {
  const doc = makeDocument();
  const { fm, restore } = loadFinanceManager({
    navigatorValue: {},
    documentValue: doc
  });
  t.after(restore);

  const result = await fm.copyText('token-abc');
  assert.equal(result, true);

  assert.equal(doc.created.length, 1);
  const textarea = doc.created[0];
  assert.equal(textarea.tagName, 'textarea');
  assert.equal(textarea.value, 'token-abc');
  assert.equal(textarea.classes.has('fm-offscreen'), true, 'fallback textarea must carry the fm-offscreen class');
  assert.equal(textarea.attrs.readonly, '');
  assert.equal(textarea.selected, true, 'textarea content must be selected before execCommand copy');
  assert.deepEqual(doc.execCommandCalls, ['copy']);
  assert.equal(textarea.removed, true, 'fallback textarea must be removed from the DOM afterwards');
  assert.equal(doc.body.children.length, 0);
});

test('copyText fallback reports failure when execCommand copy fails', async (t) => {
  const doc = makeDocument();
  doc.execCommandResult = false;
  const { fm, restore } = loadFinanceManager({
    navigatorValue: {},
    documentValue: doc
  });
  t.after(restore);

  const result = await fm.copyText('x');
  assert.equal(result, false);
});

test('copyText reports failure when the async clipboard API rejects', async (t) => {
  const doc = makeDocument();
  const { fm, restore } = loadFinanceManager({
    navigatorValue: { clipboard: { writeText: () => Promise.reject(new Error('denied')) } },
    documentValue: doc
  });
  t.after(restore);

  const result = await fm.copyText('x');
  assert.equal(result, false);
  assert.equal(doc.created.length, 0, 'a rejected async write is reported without entering the fallback');
});

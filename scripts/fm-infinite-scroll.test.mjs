// Dependency-free functional tests for the fmInfinite observer lifecycle in
// FinanceManager.Web/wwwroot/js/scroll.js. The browser IntersectionObserver is stubbed
// so attach, refresh and disconnect semantics are asserted directly.
// Run with: node --test scripts/fm-infinite-scroll.test.mjs

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const here = path.dirname(fileURLToPath(import.meta.url));
const scrollPath = path.resolve(here, '..', 'FinanceManager.Web', 'wwwroot', 'js', 'scroll.js');

class FakeIntersectionObserver {
  static instances = [];

  constructor(callback, options) {
    this.callback = callback;
    this.options = options;
    this.observed = [];
    this.disconnectCount = 0;
    FakeIntersectionObserver.instances.push(this);
  }

  observe(element) {
    this.observed.push(element);
  }

  unobserve(element) {
    const index = this.observed.indexOf(element);
    if (index >= 0) {
      this.observed.splice(index, 1);
    }
  }

  disconnect() {
    this.disconnectCount++;
    this.observed.length = 0;
  }
}

function loadInfiniteScroll(t) {
  const fakeWindow = {};
  const saved = {
    window: globalThis.window,
    document: globalThis.document,
    IntersectionObserver: globalThis.IntersectionObserver
  };

  Object.defineProperty(globalThis, 'window', { value: fakeWindow, configurable: true, writable: true });
  Object.defineProperty(globalThis, 'document', { value: { querySelector: () => null }, configurable: true, writable: true });
  Object.defineProperty(globalThis, 'IntersectionObserver', { value: FakeIntersectionObserver, configurable: true, writable: true });
  FakeIntersectionObserver.instances = [];

  delete require.cache[scrollPath];
  require(scrollPath);

  t.after(() => {
    for (const [key, value] of Object.entries(saved)) {
      if (value === undefined) {
        delete globalThis[key];
      } else {
        Object.defineProperty(globalThis, key, { value, configurable: true, writable: true });
      }
    }
  });

  return fakeWindow.fmInfinite;
}

test('fmInfinite observe attaches a sentinel callback and re-observation replaces the old observer', async (t) => {
  const fmInfinite = loadInfiniteScroll(t);
  const sentinel = {};
  const calls = [];
  const dotNetRef = { invokeMethodAsync: async (name) => { calls.push(name); } };

  fmInfinite.observe(sentinel, dotNetRef, null);
  assert.equal(FakeIntersectionObserver.instances.length, 1);
  const first = FakeIntersectionObserver.instances[0];
  assert.deepEqual(first.observed, [sentinel]);

  first.callback([{ isIntersecting: true }]);
  await new Promise(resolve => setImmediate(resolve));
  assert.deepEqual(calls, ['LoadMoreFromJs']);

  fmInfinite.observe(sentinel, dotNetRef, null);
  assert.equal(first.disconnectCount, 1, 're-attaching must disconnect the previous observer');
  assert.equal(FakeIntersectionObserver.instances.length, 2);
});

test('fmInfinite disconnect removes the active observer and disables refresh', (t) => {
  const fmInfinite = loadInfiniteScroll(t);
  const sentinel = {};
  const dotNetRef = { invokeMethodAsync: async () => { } };

  fmInfinite.observe(sentinel, dotNetRef, null);
  const observer = FakeIntersectionObserver.instances[0];
  fmInfinite.refresh();
  assert.deepEqual(observer.observed, [sentinel], 'refresh re-observes the current sentinel while connected');

  fmInfinite.disconnect();
  assert.equal(observer.disconnectCount, 1);
  assert.deepEqual(observer.observed, []);

  fmInfinite.refresh();
  assert.deepEqual(observer.observed, [], 'refresh after disconnect must not resurrect a stale sentinel');
});

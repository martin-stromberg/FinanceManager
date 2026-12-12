// Dependency-free validation unit tests for the reconnect modal wiring
// FinanceManager.Web/wwwroot/js/fm-reconnect-modal.js (Issue #672, Paket 10).
// Covers state resolution from framework classes, state-block matching, idempotent wiring
// and the reconnect-state-active toggling against a minimal fake DOM.
//
// Run with: node --test scripts/fm-reconnect-modal.test.mjs

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const here = path.dirname(fileURLToPath(import.meta.url));
const wiring = require(path.resolve(here, '..', 'FinanceManager.Web', 'wwwroot', 'js', 'fm-reconnect-modal.js'));
const { stateFromClasses, matchesState, applyState, wire, STATES } = wiring.internals;

function makeClassList(initial = []) {
  const set = new Set(initial);
  return {
    contains: (cls) => set.has(cls),
    add: (cls) => set.add(cls),
    toggle: (cls, force) => {
      if (force) { set.add(cls); } else { set.delete(cls); }
    },
    _set: set
  };
}

function makeBlock(stateAttr) {
  return {
    attrs: { 'data-reconnect-state': stateAttr },
    classList: makeClassList(),
    getAttribute(name) { return this.attrs[name] ?? null; },
    focused: false,
    focus() { this.focused = true; },
    querySelector() { return null; }
  };
}

function makeModal(blocks, initialClasses = ['components-reconnect-hide']) {
  return {
    classList: makeClassList(initialClasses),
    attrs: {},
    listeners: {},
    blocks,
    getAttribute(name) { return this.attrs[name] ?? null; },
    setAttribute(name, value) { this.attrs[name] = value; },
    addEventListener(name, fn) { this.listeners[name] = fn; },
    querySelectorAll(selector) {
      return selector === '[data-reconnect-state]' ? this.blocks : [];
    },
    contains() { return true; }
  };
}

test('state list covers exactly the seven framework states', () => {
  assert.deepEqual(STATES.slice().sort(), ['failed', 'hide', 'paused', 'rejected', 'resume-failed', 'retrying', 'show'].sort());
});

test('stateFromClasses resolves each framework state class', () => {
  for (const state of STATES) {
    assert.equal(stateFromClasses(makeClassList([`components-reconnect-${state}`])), state);
  }
});

test('stateFromClasses falls back to hide when no state class exists', () => {
  assert.equal(stateFromClasses(makeClassList([])), 'hide');
  assert.equal(stateFromClasses(makeClassList(['unrelated'])), 'hide');
});

test('matchesState matches whitespace-separated token lists exactly', () => {
  assert.equal(matchesState('show', 'show'), true);
  assert.equal(matchesState('show retrying', 'retrying'), true);
  assert.equal(matchesState('show retrying', 'show'), true);
  assert.equal(matchesState('show retrying', 'failed'), false);
  assert.equal(matchesState('showing', 'show'), false);
  assert.equal(matchesState(null, 'show'), false);
});

test('applyState activates exactly the matching blocks and never activates on hide', () => {
  const showBlock = makeBlock('show');
  const retryingBlock = makeBlock('retrying');
  const failedBlock = makeBlock('failed');
  const modal = makeModal([showBlock, retryingBlock, failedBlock]);

  const active = applyState(modal, 'retrying');
  assert.equal(active, retryingBlock);
  assert.equal(showBlock.classList.contains('reconnect-state-active'), false);
  assert.equal(retryingBlock.classList.contains('reconnect-state-active'), true);
  assert.equal(failedBlock.classList.contains('reconnect-state-active'), false);

  const hiddenActive = applyState(modal, 'hide');
  assert.equal(hiddenActive, null);
  assert.equal(retryingBlock.classList.contains('reconnect-state-active'), false);
});

test('wire is idempotent against repeated execution', () => {
  const modal = makeModal([makeBlock('show')]);
  const doc = { addEventListener() { }, removeEventListener() { } };

  assert.equal(wire(modal, doc), true);
  assert.equal(modal.getAttribute('data-fm-reconnect-wired'), 'true');
  assert.equal(wire(modal, doc), false, 'second wiring attempt must be a no-op');
  assert.equal(typeof modal.listeners['components-reconnect-state-changed'], 'function');
  assert.equal(typeof modal.listeners['click'], 'function');
});

test('wire synchronizes inner blocks with the current framework state on attach', () => {
  const showBlock = makeBlock('show');
  const modal = makeModal([showBlock], ['components-reconnect-show']);
  wire(modal, { addEventListener() { }, removeEventListener() { } });
  assert.equal(showBlock.classList.contains('reconnect-state-active'), true);
});

test('state-changed event activates the matching block using event detail state', () => {
  const showBlock = makeBlock('show');
  const failedBlock = makeBlock('failed');
  const modal = makeModal([showBlock, failedBlock]);
  wire(modal, { addEventListener() { }, removeEventListener() { } });

  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'failed' } });
  assert.equal(failedBlock.classList.contains('reconnect-state-active'), true);
  assert.equal(showBlock.classList.contains('reconnect-state-active'), false);

  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'hide' } });
  assert.equal(failedBlock.classList.contains('reconnect-state-active'), false);
});

// ---------------------------------------------------------------------------
// Focus/inert behavior (usability review B2/B3): focus moves only in blocking
// states, the application shell becomes inert while blocking, and focus returns
// to the pre-dialog element on hide.
// ---------------------------------------------------------------------------

function makeFocusable(name) {
  return {
    name,
    focused: false,
    attrs: {},
    focus() { this.focused = true; },
    setAttribute(n, v) { this.attrs[n] = v; },
    removeAttribute(n) { delete this.attrs[n]; },
    hasAttribute(n) { n in this.attrs ? true : false; },
    getAttribute(n) { return this.attrs[n] ?? null; }
  };
}

function makeBlockWithAction(stateAttr, action) {
  const button = makeFocusable(`${stateAttr}-${action}`);
  const block = makeBlock(stateAttr);
  block.actionButton = button;
  block.querySelector = (selector) => selector === '[data-reconnect-action]' ? button : null;
  return block;
}

function makeRichDoc({ shell, main, activeElement }) {
  return {
    activeElement: activeElement ?? null,
    body: makeFocusable('body'),
    addEventListener() { },
    removeEventListener() { },
    contains() { return true; },
    querySelector(selector) {
      if (selector === '.app-shell') { return shell ?? null; }
      if (selector === 'main.content, main') { return main ?? null; }
      return null;
    }
  };
}

test('blocking state focuses the primary action and makes the app shell inert', () => {
  const failedBlock = makeBlockWithAction('failed', 'reload');
  const modal = makeModal([failedBlock]);
  const shell = makeFocusable('shell');
  const previous = makeFocusable('previous-input');
  const doc = makeRichDoc({ shell, activeElement: previous });

  wire(modal, doc);
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'failed' } });

  assert.equal(failedBlock.actionButton.focused, true, 'primary action must receive focus in blocking state');
  assert.equal(shell.attrs['inert'], '', 'app shell must be inert while blocking');
});

test('non-blocking states neither steal focus nor apply inert', () => {
  const showBlock = makeBlock('show');
  const retryingBlock = makeBlock('retrying');
  const modal = makeModal([showBlock, retryingBlock]);
  const shell = makeFocusable('shell');
  const doc = makeRichDoc({ shell, activeElement: makeFocusable('user-input') });

  wire(modal, doc);
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'show' } });
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'retrying' } });

  assert.equal(shell.attrs['inert'], undefined, 'app shell must stay interactive in non-blocking states');
  assert.equal(doc.activeElement.focused, false, 'focus must never move for show/retrying');
});

test('hide removes inert and restores focus to the pre-dialog element', () => {
  const failedBlock = makeBlockWithAction('failed', 'reload');
  const modal = makeModal([failedBlock]);
  modal.contains = (el) => el === failedBlock.actionButton;
  const shell = makeFocusable('shell');
  const previous = makeFocusable('previous-input');
  const doc = makeRichDoc({ shell, activeElement: previous });

  wire(modal, doc);
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'failed' } });
  assert.equal(shell.attrs['inert'], '');
  previous.focused = false;

  // While the dialog is blocking, focus lives inside the modal.
  doc.activeElement = failedBlock.actionButton;
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'hide' } });

  assert.equal(shell.attrs['inert'], undefined, 'inert must be removed when leaving the blocking state');
  assert.equal(previous.focused, true, 'focus must return to the pre-dialog element on hide');
});

test('hide falls back to the main content when no pre-dialog focus was saved', () => {
  const failedBlock = makeBlockWithAction('failed', 'reload');
  const modal = makeModal([failedBlock]);
  const shell = makeFocusable('shell');
  const main = makeFocusable('main');
  const doc = makeRichDoc({ shell, main, activeElement: null });

  wire(modal, doc);
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'failed' } });
  doc.activeElement = failedBlock.actionButton;
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'hide' } });

  assert.equal(main.focused, true, 'focus must fall back to the main content area');
  assert.equal(main.attrs['tabindex'], '-1', 'main content receives tabindex -1 so it can be focused');
});

test('hide does not steal focus back when the user already moved outside the modal', () => {
  const failedBlock = makeBlockWithAction('failed', 'reload');
  const modal = makeModal([failedBlock]);
  modal.contains = () => false;
  const shell = makeFocusable('shell');
  const previous = makeFocusable('previous-input');
  const elsewhere = makeFocusable('elsewhere');
  const doc = makeRichDoc({ shell, activeElement: previous });

  wire(modal, doc);
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'failed' } });
  previous.focused = false;

  doc.activeElement = elsewhere;
  modal.listeners['components-reconnect-state-changed']({ detail: { state: 'hide' } });

  assert.equal(previous.focused, false, 'focus must not be forced back when the user already left the modal');
});

test('stateFromClasses prioritizes retrying over a stale show class', () => {
  assert.equal(stateFromClasses(makeClassList(['components-reconnect-show', 'components-reconnect-retrying'])), 'retrying');
});

test('runManualOperation joins an already running operation instead of starting another', async () => {
  let starts = 0;
  let release;
  const gate = new Promise((resolve) => { release = resolve; });
  const first = wiring.internals.runManualOperation(() => {
    starts++;
    return gate.then(() => 'done');
  });
  const second = wiring.internals.runManualOperation(() => {
    starts++;
    return 'parallel';
  });

  assert.strictEqual(second, first);
  release();
  assert.equal(await first, 'done');
  assert.equal(await second, 'done');
  assert.equal(starts, 1);
});

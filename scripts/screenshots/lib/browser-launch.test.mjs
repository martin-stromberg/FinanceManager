// Static regression guard + behavioral unit tests for issue #705: every Chromium browser start
// in the scripts/ tree must go through the single central module
// scripts/screenshots/lib/browser-launch.js, which passes --disable-custom-jumplist and
// --test-type so Windows runs no longer flood
// %AppData%\Microsoft\Windows\Recent\CustomDestinations with jumplist artifacts of temporary
// browser profiles.
//
// Scan rule: direct chromium launch expressions are forbidden in every scripts/**/*.js|mjs|cjs
// file except exactly two whitelisted files (the central module and this guard itself, which
// carries the patterns in test fixtures). The scan is regex-based (not a plain literal
// includes) and covers three syntactic vectors:
//   * dot form, whitespace-tolerant:        chromium.launch(  /  chromium .launch(
//   * bracket form:                         chromium['launch'](  /  chromium["launch"](
//   * simple destructuring:                 const { launch } = chromium / let{launch as x}=chromium
// The dot form intentionally also covers "chromium.launchPersistentContext" (the regex matches
// the "launch" prefix) while NOT matching the legitimate firefox.launch(/webkit.launch( engine
// branches — those stay chromium-arg-free by design.
// Excluded from the scan: node_modules/, .git/, bin/, obj/ (generated/vendored content —
// scripts/screenshots/node_modules/ alone contains thousands of legitimate hits inside the
// playwright sources and would be permanently false-positive).
//
// Accepted residual coverage — deliberately not scanned: a pure regex scan cannot perform
// data-flow analysis, so more complex alias indirections such as
//   const bt = playwright.chromium; bt.launch(...)
// or alias chains through helper variables, object spreads, computed member names built at
// runtime (e.g. chromium['lau' + 'nch']) or indirect requires remain undetectable without a
// full AST/data-flow analysis (same trade-off as documented for RazorRootAbsolutePathTests).
// The behavioral launchChromium tests below cover the central wiring itself; the destructuring
// heuristic covers the most likely single-statement bypass. Browser starts outside scripts/
// (e.g. tools/) are out of scope; none exist at implementation time (repository-wide
// inventory).
//
// Behavioral tests: launchChromium is exercised with a mocked playwright module (no real
// browser is started). The mock is installed through createRequire + require.resolve and a
// controlled require.cache entry, without any new dependency; the cache is restored after
// every test so other tests are unaffected.

import assert from "node:assert/strict";
import { readdirSync, readFileSync, statSync } from "node:fs";
import { createRequire } from "node:module";
import path from "node:path";
import { fileURLToPath } from "node:url";
import test from "node:test";

const repositoryRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..", "..", "..");
const scriptsRoot = path.join(repositoryRoot, "scripts");

const JUMPLIST_SWITCH = "--disable-custom-jumplist";
const TEST_TYPE_SWITCH = "--test-type";
const WHITELIST = new Set([
  "scripts/screenshots/lib/browser-launch.js",
  "scripts/screenshots/lib/browser-launch.test.mjs"
]);
const EXCLUDED_SEGMENTS = new Set(["node_modules", ".git", "bin", "obj"]);

// Whitespace-tolerant dot form: chromium.launch( / chromium .launch( — deliberately without a
// trailing word boundary so it also covers chromium.launchPersistentContext(; any direct
// chromium.*launch* member access is forbidden outside the central module regardless of which
// launch flavor it is.
const DOT_FORM_PATTERN = /chromium\s*\.\s*launch/;
// Bracket form: chromium['launch']( / chromium["launch"]( / chromium [ 'launch' ](
const BRACKET_FORM_PATTERN = /chromium\s*\[\s*['"]launch['"]\s*\]/;
// Simple destructuring heuristic: const { launch } = chromium / let{launch as x}=chromium —
// single-statement form only; multi-step aliases are a documented residual gap (see header).
const DESTRUCTURING_PATTERN = /\b(?:const|let|var)\s*\{[^}]*\blaunch\b[^}]*\}\s*=\s*chromium\b/;

const FORBIDDEN_PATTERNS = [DOT_FORM_PATTERN, BRACKET_FORM_PATTERN, DESTRUCTURING_PATTERN];

function enumerateScriptFiles(directory) {
  const files = [];
  for (const entry of readdirSync(directory)) {
    if (EXCLUDED_SEGMENTS.has(entry)) {
      continue;
    }

    const fullPath = path.join(directory, entry);
    if (statSync(fullPath).isDirectory()) {
      files.push(...enumerateScriptFiles(fullPath));
    } else if (/\.(js|mjs|cjs)$/.test(entry)) {
      files.push(fullPath);
    }
  }

  return files;
}

function lineMatchesForbidden(line) {
  return FORBIDDEN_PATTERNS.some((pattern) => pattern.test(line));
}

function scanViolations() {
  const violations = [];
  for (const file of enumerateScriptFiles(scriptsRoot)) {
    const relativePath = path.relative(repositoryRoot, file).replaceAll(path.sep, "/");
    if (WHITELIST.has(relativePath)) {
      continue;
    }

    const lines = readFileSync(file, "utf8").split(/\r?\n/);
    lines.forEach((line, index) => {
      if (lineMatchesForbidden(line)) {
        violations.push(`${relativePath}:${index + 1}: ${line.trim()}`);
      }
    });
  }

  return violations;
}

// Installs a stub for the playwright module in the shared require cache, invokes the callback
// and restores the previous cache state in a finally block — no real browser is ever started
// and no other test is affected, even when the callback throws.
async function withMockedPlaywright(chromiumStub, callback) {
  const require = createRequire(import.meta.url);
  const resolved = require.resolve("playwright");
  const hadOriginal = Object.prototype.hasOwnProperty.call(require.cache, resolved);
  const originalEntry = require.cache[resolved];
  require.cache[resolved] = {
    id: resolved,
    filename: resolved,
    loaded: true,
    exports: { chromium: chromiumStub }
  };
  try {
    return await callback();
  } finally {
    if (hadOriginal) {
      require.cache[resolved] = originalEntry;
    } else {
      delete require.cache[resolved];
    }
  }
}

// Loads browser-launch.js fresh (bypassing the module cache) so every behavioral test sees the
// real current module code while its lazy require("playwright") hits the cache stub.
function loadFreshBrowserLaunchModule() {
  const require = createRequire(import.meta.url);
  const modulePath = require.resolve("./browser-launch.js");
  const hadOriginal = Object.prototype.hasOwnProperty.call(require.cache, modulePath);
  const originalEntry = require.cache[modulePath];
  delete require.cache[modulePath];
  try {
    return require("./browser-launch.js");
  } finally {
    if (hadOriginal) {
      require.cache[modulePath] = originalEntry;
    }
  }
}

function createLaunchRecorder({ throwOnFirstCall = false } = {}) {
  const calls = [];
  const browser = { isMockBrowser: true };
  const chromium = {
    async launch(options) {
      calls.push({ ...options, args: [...options.args] });
      if (throwOnFirstCall && calls.length === 1) {
        throw new Error("simulated channel launch failure");
      }

      return browser;
    }
  };

  return { chromium, calls, browser };
}

test("no direct chromium launch outside the central browser-launch module", () => {
  const violations = scanViolations();
  assert.deepEqual(
    violations,
    [],
    "Direct Chromium launches are forbidden outside scripts/screenshots/lib/browser-launch.js " +
    "(issue #705 — every Chromium start must carry --disable-custom-jumplist; use launchChromium() instead):\n" +
    violations.join("\n")
  );
});

test("central browser-launch module exists and carries both central chromium switches", () => {
  const modulePath = path.join(scriptsRoot, "screenshots", "lib", "browser-launch.js");
  const content = readFileSync(modulePath, "utf8");
  assert.ok(
    content.includes(JUMPLIST_SWITCH),
    `The central browser-launch module must contain the literal ${JUMPLIST_SWITCH}.`
  );
  assert.ok(
    content.includes(TEST_TYPE_SWITCH),
    `The central browser-launch module must contain the literal ${TEST_TYPE_SWITCH} — in ` +
    "Chromium HEAD the Windows jumplist updater is source-proven to be gated on " +
    "switches::kTestType (chrome/browser/jumplist_updater_win.cc), so " +
    `${JUMPLIST_SWITCH} alone no longer suppresses the CustomDestinations artifacts there.`
  );
});

test("launchChromium without fallback calls chromium.launch exactly once with merged args in pinned order", async () => {
  const { chromium, calls, browser } = createLaunchRecorder();
  await withMockedPlaywright(chromium, async () => {
    const { launchChromium } = loadFreshBrowserLaunchModule();
    const result = await launchChromium({
      extraArgs: [
        "--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests",
        "--allow-insecure-localhost"
      ]
    });
    assert.equal(result, browser, "launchChromium must return the browser instance from chromium.launch");
  });

  assert.equal(calls.length, 1, "chromium.launch must be called exactly once without channelFallback");
  assert.deepEqual(
    calls[0].args,
    [
      JUMPLIST_SWITCH,
      TEST_TYPE_SWITCH,
      "--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests",
      "--allow-insecure-localhost"
    ],
    "options.args must equal the merged order: --disable-custom-jumplist, --test-type, then script-specific args"
  );
  assert.equal(calls[0].channel, undefined, "no channel may be set without channelFallback");
});

test("launchChromium sets headless only when defined", async () => {
  const { chromium, calls } = createLaunchRecorder();
  await withMockedPlaywright(chromium, async () => {
    const { launchChromium } = loadFreshBrowserLaunchModule();
    await launchChromium({});
    await launchChromium({ headless: false });
    await launchChromium({ headless: true });
  });

  assert.equal(calls.length, 3);
  assert.ok(
    !Object.prototype.hasOwnProperty.call(calls[0], "headless"),
    "headless must not be present in the options when undefined (playwright default applies)"
  );
  assert.equal(calls[1].headless, false, "headless: false must be passed through");
  assert.equal(calls[2].headless, true, "headless: true must be passed through");
});

test("launchChromium with channelFallback retries without channel after a failure, both attempts carrying the same args", async () => {
  const { chromium, calls, browser } = createLaunchRecorder({ throwOnFirstCall: true });
  const scriptArgs = ["--allow-insecure-localhost"];
  await withMockedPlaywright(chromium, async () => {
    const { launchChromium } = loadFreshBrowserLaunchModule();
    const result = await launchChromium({ headless: true, extraArgs: scriptArgs, channelFallback: true });
    assert.equal(result, browser, "the retry result must be returned to the caller");
  });

  assert.equal(calls.length, 2, "the fallback path must attempt exactly two launches");
  const expectedArgs = [JUMPLIST_SWITCH, TEST_TYPE_SWITCH, "--allow-insecure-localhost"];
  assert.deepEqual(calls[0].args, expectedArgs, "the first (msedge channel) attempt must carry the merged args");
  assert.equal(calls[0].channel, "msedge", "the first attempt must use channel msedge");
  assert.deepEqual(calls[1].args, expectedArgs, "the retry must carry the same merged args");
  assert.ok(
    !Object.prototype.hasOwnProperty.call(calls[1], "channel"),
    "the retry must not carry a channel"
  );
  assert.equal(calls[1].headless, true, "the retry must keep the remaining options");
});

test("launchChromium with channelFallback does not retry after a successful channel launch", async () => {
  const { chromium, calls } = createLaunchRecorder();
  await withMockedPlaywright(chromium, async () => {
    const { launchChromium } = loadFreshBrowserLaunchModule();
    await launchChromium({ channelFallback: true });
  });

  assert.equal(calls.length, 1, "a successful first attempt must not trigger a second launch");
  assert.equal(calls[0].channel, "msedge");
});

test("mergeChromiumArgs keeps base switch first and preserves script-specific args", () => {
  const require = createRequire(import.meta.url);
  const { BASE_CHROMIUM_ARGS, mergeChromiumArgs } = require("./browser-launch.js");

  // Base order is pinned: --disable-custom-jumplist stays first (issue contract), --test-type
  // follows centrally, script-specific args come after both.
  assert.deepEqual([...BASE_CHROMIUM_ARGS], [JUMPLIST_SWITCH, TEST_TYPE_SWITCH]);

  const merged = mergeChromiumArgs([
    "--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests",
    "--allow-insecure-localhost"
  ]);
  assert.equal(merged[0], JUMPLIST_SWITCH);
  assert.equal(merged[1], TEST_TYPE_SWITCH);
  assert.ok(merged.includes("--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests"));
  assert.ok(merged.includes("--allow-insecure-localhost"));
  assert.equal(merged.length, 4);

  // No extra args: exactly the base array content.
  assert.deepEqual(mergeChromiumArgs(), [...BASE_CHROMIUM_ARGS]);
  assert.deepEqual(mergeChromiumArgs([]), [...BASE_CHROMIUM_ARGS]);

  // Duplicates of either base switch or of extras are collapsed (first occurrence wins,
  // base always first) — documented dedupe semantics of the central module.
  const deduped = mergeChromiumArgs([JUMPLIST_SWITCH, TEST_TYPE_SWITCH, "--allow-insecure-localhost", "--allow-insecure-localhost"]);
  assert.deepEqual(deduped, [JUMPLIST_SWITCH, TEST_TYPE_SWITCH, "--allow-insecure-localhost"]);

  // The base array itself must not be mutated by merging.
  assert.deepEqual([...BASE_CHROMIUM_ARGS], [JUMPLIST_SWITCH, TEST_TYPE_SWITCH]);
});

test("guard scan fixture: dot/bracket/destructuring bypass vectors match, allowed constructs do not", () => {
  const violations = [
    // classic dot form
    "const browser = await chromium.launch({ headless: true });",
    "return await chromium.launch({ headless: true, channel: 'msedge' });",
    "const ctx = await chromium.launchPersistentContext(dir, {});",
    // whitespace-tolerant dot form
    "const browser = await chromium .launch({ headless: true });",
    "const browser = await chromium  .  launch({ headless: true });",
    // bracket form
    "const browser = await chromium['launch']({ headless: true });",
    'const browser = await chromium["launch"]({ headless: true });',
    "const browser = await chromium [ 'launch' ] ({ headless: true });",
    // simple destructuring form
    "const { launch } = chromium;",
    "let{launch as x}=chromium;",
    "var { launch: start } = chromium;"
  ];
  for (const violation of violations) {
    assert.ok(lineMatchesForbidden(violation), `fixture should match: ${violation}`);
  }

  const allowed = [
    "const browser = await launchChromium({ headless: true });",
    "return await firefox.launch({ headless: true });",
    "return await webkit.launch({ headless: true });",
    "const { chromium } = require('playwright');",
    "const launcher = chromiumLauncher;"
  ];
  for (const line of allowed) {
    assert.ok(!lineMatchesForbidden(line), `allowed construct must not match: ${line}`);
  }
});

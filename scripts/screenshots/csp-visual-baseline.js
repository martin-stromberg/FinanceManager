// Engine-aware visual baseline capture for the style-src migration (Issue #672,
// plan section 6). Successor of csp-visual-evidence.js with three additions:
//
//   1. Engine dimension: every route/viewport combination is captured per engine
//      (chromium via msedge channel, firefox, webkit). Comparisons must only ever
//      be same-engine; the manifest records `engine` as a mandatory dimension.
//   2. LoadingBar determinism: a controlled crypto.getRandomValues stub is injected
//      via addInitScript so the random loading-bar color is pinned to palette
//      index 0 (#4dabf7) in baseline and post-migration captures alike. No masking
//      or color tolerance is used. The stub only exists in this capture context.
//   3. measurements.json records bounding boxes and computed styles for the
//      representative elements of plan section 6.3 per route.
//
// Usage:
//   node csp-visual-baseline.js --output <dir> [--engines chromium,firefox,webkit]
//
// Requires: dotnet publish FinanceManager.Web -c Release beforehand (app-harness).

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { execFileSync } = require('child_process');
const { chromium, firefox, webkit } = require('playwright');
const {
  startApp,
  registerFirstUser,
  login,
  waitFor,
  waitForDemoData
} = require('./lib/app-harness');

const DESKTOP = { width: 1440, height: 1000 };
const MOBILE = { width: 390, height: 844 };

// Route catalog (plan section 6.2). `mobile: true` marks responsive-relevant routes.
const ROUTES = [
  { name: 'login', path: '/login', auth: false, mobile: true, wait: '#login-user' },
  { name: 'home', path: '/', auth: true, mobile: true, wait: 'main.content' },
  { name: 'list-accounts', path: '/list/accounts', auth: true, mobile: true, wait: 'main.content' },
  { name: 'card-accounts-new', path: '/card/accounts/new', auth: true, mobile: false, wait: 'main.content' },
  { name: 'reports-dashboard-edit', path: '/reports/dashboard?edit=true', auth: true, mobile: true, wait: 'main.content' },
  { name: 'reports-budget', path: '/reports/budget', auth: true, mobile: true, wait: 'main.content' },
  { name: 'card-setup', path: '/card/setup', auth: true, mobile: false, wait: 'main.content' },
];

// Representative measurement selectors (plan section 6.3). Missing elements are
// recorded as null; the comparison only evaluates entries present in both captures.
const MEASURE_SELECTORS = {
  mainContent: 'main.content',
  ribbon: '.fm-ribbon',
  kpiTile: '.kpi-tile, .report-kpi-tile, [class*="kpi"]',
  chart: '.mini-chart, .allocation-chart, .pie-chart, .chart',
  tableHeader: 'table thead th',
  numericCell: 'table td.numeric, table td.right, .fm-table td',
  overlayDialog: '.split-dialog',
  dropzone: '[data-category], .dropzone, .attachments-dropzone',
  loadingBar: '[data-mst-loading-bar], #fm-loading-bar',
};

function parseArgs(argv) {
  const args = { output: null, engines: ['chromium', 'firefox', 'webkit'] };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--output' && i + 1 < argv.length) {
      args.output = argv[++i];
    } else if (argv[i].startsWith('--output=')) {
      args.output = argv[i].slice('--output='.length);
    } else if (argv[i] === '--engines' && i + 1 < argv.length) {
      args.engines = argv[++i].split(',').map(e => e.trim()).filter(Boolean);
    } else if (argv[i].startsWith('--engines=')) {
      args.engines = argv[i].slice('--engines='.length).split(',').map(e => e.trim()).filter(Boolean);
    }
  }
  if (!args.output) {
    throw new Error('Usage: node csp-visual-baseline.js --output <directory> [--engines chromium,firefox,webkit]');
  }
  return args;
}

function getCommit() {
  try {
    return execFileSync('git', ['rev-parse', 'HEAD'], {
      cwd: path.resolve(__dirname, '..', '..'),
      encoding: 'utf8'
    }).trim();
  } catch {
    return null;
  }
}

// The deterministic loading-bar stub (plan section 6.1b): crypto.getRandomValues
// returns 0 for the Uint32Array(1) call so randomColor picks colors[0] = #4dabf7
// in every capture. All other array types/lengths behave normally.
const LOADING_BAR_DETERMINISM_STUB = `(() => {
  const original = window.crypto && window.crypto.getRandomValues
    ? window.crypto.getRandomValues.bind(window.crypto)
    : null;
  if (!original) { return; }
  window.crypto.getRandomValues = function (array) {
    if (array instanceof Uint32Array && array.length === 1) {
      array[0] = 0;
      return array;
    }
    return original(array);
  };
})();`;

async function launchEngine(engine) {
  if (engine === 'chromium') {
    try {
      return await chromium.launch({ headless: true, channel: 'msedge' });
    } catch {
      return await chromium.launch({ headless: true });
    }
  }
  if (engine === 'firefox') {
    return await firefox.launch({ headless: true });
  }
  if (engine === 'webkit') {
    return await webkit.launch({ headless: true });
  }
  throw new Error(`unknown engine: ${engine}`);
}

async function waitForInteractiveShell(page) {
  await page.waitForLoadState('networkidle');
  await waitFor(async () => await page.evaluate(() => {
    const blazorReady = !document.querySelector('#blazor-error-ui') ||
      getComputedStyle(document.querySelector('#blazor-error-ui')).display === 'none';
    const fontsReady = document.fonts ? document.fonts.status === 'loaded' : true;
    return blazorReady && fontsReady;
  }), 30000, 250, 'interactive shell and fonts');
}

async function measure(page, selectors) {
  return await page.evaluate((selectorMap) => {
    const result = {};
    for (const [name, selector] of Object.entries(selectorMap)) {
      const element = document.querySelector(selector);
      if (!element) {
        result[name] = null;
        continue;
      }
      const box = element.getBoundingClientRect();
      const computed = getComputedStyle(element);
      result[name] = {
        x: Math.round(box.x * 100) / 100,
        y: Math.round(box.y * 100) / 100,
        width: Math.round(box.width * 100) / 100,
        height: Math.round(box.height * 100) / 100,
        textAlign: computed.textAlign,
        zIndex: computed.zIndex,
        opacity: computed.opacity,
      };
    }
    return result;
  }, selectors);
}

function hashFile(filePath) {
  return crypto.createHash('sha256').update(fs.readFileSync(filePath)).digest('hex');
}

// One-time application setup shared by all engines: registers the first user
// (with demo data) using the first available engine, then waits for the demo-data
// seeding task. The register form only exists for the very first user, so this
// must not run per engine.
async function setupAppUser(app, engines, username, password) {
  for (const engine of engines) {
    let browser;
    try {
      browser = await launchEngine(engine);
    } catch {
      continue;
    }
    try {
      const context = await browser.newContext({ locale: 'de-DE', viewport: DESKTOP, ignoreHTTPSErrors: true });
      await context.addInitScript(LOADING_BAR_DETERMINISM_STUB);
      const page = await context.newPage();
      await registerFirstUser(page, app.baseUrl, { username, password, createDemoData: true });
      const token = await login(page, context, app.baseUrl, { username, password });
      await waitForDemoData(app.baseUrl, token);
      await context.close();
      console.log(`[setup] user registered and demo data seeded via ${engine}`);
      return;
    } finally {
      await browser.close().catch(() => {});
    }
  }
  throw new Error('no engine available for the one-time user registration');
}


async function captureEngine(engine, app, outputDir, manifest, username, password) {
  const engineDir = path.join(outputDir, engine);
  fs.mkdirSync(engineDir, { recursive: true });

  const measurements = {
    commit: getCommit(),
    engine,
    capturedAt: new Date().toISOString(),
    loadingBarDeterminism: 'crypto.getRandomValues stubbed to 0 for Uint32Array(1) -> palette index 0 (#4dabf7)',
    application: {
      baseUrl: app.baseUrl,
      database: 'fresh temporary SQLite database',
      demoData: true,
    },
    routes: {},
  };

  let browser;
  try {
    browser = await launchEngine(engine);
  } catch (error) {
    console.log(`[${engine}] engine unavailable, skipping: ${error.message.split('\n')[0]}`);
    manifest.engines[engine] = { available: false, error: error.message.split('\n')[0] };
    return;
  }

  const consoleMessages = [];
  try {
    // Desktop pass
    for (const viewport of [DESKTOP, MOBILE]) {
      const viewportName = viewport === DESKTOP ? 'desktop' : 'mobile';
      const context = await browser.newContext({
        locale: 'de-DE',
        viewport,
        ignoreHTTPSErrors: true,
      });
      await context.addInitScript(LOADING_BAR_DETERMINISM_STUB);
      const page = await context.newPage();
      page.on('console', msg => consoleMessages.push({
        engine, viewport: viewportName, type: msg.type(), text: msg.text(),
      }));

      await login(page, context, app.baseUrl, { username, password });

      for (const route of ROUTES) {
        if (viewportName === 'mobile' && !route.mobile) {
          continue;
        }
        const key = `${route.name}-${viewportName}`;
        try {
          await page.goto(`${app.baseUrl}${route.path}`, { waitUntil: 'load' });
          await page.waitForSelector(route.wait, { timeout: 30000 });
          await waitForInteractiveShell(page);
          const screenshotFile = `${key}.png`;
          await page.screenshot({ path: path.join(engineDir, screenshotFile), fullPage: true });
          measurements.routes[key] = {
            path: route.path,
            viewport,
            screenshot: screenshotFile,
            screenshotSha256: hashFile(path.join(engineDir, screenshotFile)),
            measurements: await measure(page, MEASURE_SELECTORS),
          };
        } catch (error) {
          measurements.routes[key] = {
            path: route.path,
            viewport,
            error: String(error && error.message || error),
          };
        }
      }

      // LoadingBar controlled capture: start the bar deterministically and measure
      // its geometry before stopping (desktop and mobile).
      try {
        await page.goto(`${app.baseUrl}/`, { waitUntil: 'load' });
        await waitForInteractiveShell(page);
        await page.evaluate(() => window.financeManager && window.financeManager.loadingBar && window.financeManager.loadingBar.start());
        await page.waitForSelector('[data-mst-loading-bar].is-visible, #fm-loading-bar.is-visible', { timeout: 10000 });
        const key = `loading-bar-${viewportName}`;
        const screenshotFile = `${key}.png`;
        await page.screenshot({ path: path.join(engineDir, screenshotFile), fullPage: false });
        measurements.routes[key] = {
          viewport,
          screenshot: screenshotFile,
          screenshotSha256: hashFile(path.join(engineDir, screenshotFile)),
          measurements: await measure(page, {
            loadingBar: '[data-mst-loading-bar], #fm-loading-bar',
          }),
          loadingBarColorIndex: 0,
        };
        await page.evaluate(() => window.financeManager && window.financeManager.loadingBar && window.financeManager.loadingBar.stop());
      } catch (error) {
        measurements.routes[`loading-bar-${viewportName}`] = { viewport, error: String(error && error.message || error) };
      }

      await context.close();
    }

    measurements.completedAt = new Date().toISOString();
    fs.writeFileSync(
      path.join(engineDir, 'measurements.json'),
      JSON.stringify(measurements, null, 2) + '\n',
      'utf8'
    );
    manifest.engines[engine] = {
      available: true,
      measurementsFile: `${engine}/measurements.json`,
      routes: Object.keys(measurements.routes),
    };
    console.log(`[${engine}] baseline captured (${Object.keys(measurements.routes).length} route captures)`);
  } catch (error) {
    manifest.engines[engine] = { available: true, error: String(error && error.message || error) };
    console.error(`[${engine}] capture failed:`, error.message);
  } finally {
    if (browser) { await browser.close().catch(() => {}); }
    manifest.consoleMessages = (manifest.consoleMessages || []).concat(consoleMessages);
  }
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  const outputDir = path.resolve(process.cwd(), args.output);
  fs.mkdirSync(outputDir, { recursive: true });

  const app = await startApp({ tempPrefix: 'financemanager-csp-baseline-' });
  const manifest = {
    commit: getCommit(),
    capturedAt: new Date().toISOString(),
    purpose: 'engine-aware pre-migration visual baseline for Issue #672 (same-engine comparison only)',
    engines: {},
  };

  try {
    // One shared user for all engines: registration only works for the first
    // user, so it happens once before the engine loop. Captures are sequential
    // to keep the SQLite-backed demo data deterministic.
    const setupUsername = 'csp-baseline';
    const setupPassword = 'Csp-Baseline-123!';
    await setupAppUser(app, args.engines, setupUsername, setupPassword);
    for (const engine of args.engines) {
      await captureEngine(engine, app, outputDir, manifest, setupUsername, setupPassword);
    }

    manifest.completedAt = new Date().toISOString();
    fs.writeFileSync(
      path.join(outputDir, 'baseline-manifest.json'),
      JSON.stringify(manifest, null, 2) + '\n',
      'utf8'
    );
    console.log(`Baseline manifest written to ${path.join(outputDir, 'baseline-manifest.json')}`);
  } finally {
    app.stop();
    if (app.appProcess && app.appProcess.exitCode === null && app.appProcess.signalCode === null) {
      await new Promise(resolve => {
        const timeout = setTimeout(resolve, 10000);
        app.appProcess.once('exit', () => {
          clearTimeout(timeout);
          resolve();
        });
      });
    }
    await new Promise(resolve => setTimeout(resolve, 500));
    app.cleanupTempDir();
  }
}

main().catch(error => {
  console.error(error);
  process.exitCode = 1;
});

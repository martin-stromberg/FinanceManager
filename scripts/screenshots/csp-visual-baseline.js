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
// Additional capabilities (plan-review iteration):
//   - Dynamic route placeholders `{api:<path>}` resolved once per run against the
//     seeded database via resolveFirstId (same mechanism as generate-inventory.js).
//   - Generic per-route actions (click + waitAfter selector + settle) so overlay
//     states (filter dialog, attachments overlay) are captured without any
//     inline-style or page manipulation.
//   - One-time MCP seeding: MCP is enabled and an individually configured access
//     with one persisted scope row is created before the captures, so
//     /card/mcp-accesses/{id} renders a real record.
//   - --app-dll <path> allows capturing a build published in a SEPARATE worktree
//     (e.g. the pre-migration app) with the same up-to-date harness.
//   - --routes name1,name2 restricts the capture to a subset so missing baselines
//     can be added incrementally (merge with merge-baselines.js).
//
// Usage:
//   node csp-visual-baseline.js --output <dir> [--engines chromium,firefox,webkit]
//                               [--app-dll <path-to-FinanceManager.Web.dll>]
//                               [--routes name1,name2]
//
// Requires: dotnet publish FinanceManager.Web -c Release beforehand (app-harness),
//           unless --app-dll points at an existing publish output.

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
  waitForDemoData,
  resolveFirstId,
  apiSend
} = require('./lib/app-harness');

const DESKTOP = { width: 1440, height: 1000 };
const MOBILE = { width: 390, height: 844 };

// Route catalog (plan section 6.2 + plan-review additions). `mobile: true` marks
// responsive-relevant routes. `actions` are executed after the page reached its
// interactive shell, before measurement and screenshot. Actions are pure user
// interactions (ribbon clicks) — no inline styles, no DOM manipulation.
const ROUTES = [
  { name: 'login', path: '/login', auth: false, mobile: true, wait: '#login-user' },
  { name: 'home', path: '/', auth: true, mobile: true, wait: 'main.content' },
  { name: 'list-accounts', path: '/list/accounts', auth: true, mobile: true, wait: 'main.content' },
  { name: 'card-accounts-new', path: '/card/accounts/new', auth: true, mobile: false, wait: 'main.content' },
  {
    name: 'card-account-existing',
    path: '/card/accounts/{api:api/accounts}',
    auth: true, mobile: true, wait: 'main.content',
    notes: 'First demo-data account resolved dynamically via api/accounts.',
  },
  { name: 'reports-dashboard-edit', path: '/reports/dashboard?edit=true', auth: true, mobile: true, wait: 'main.content' },
  {
    name: 'reports-dashboard-overlay',
    path: '/reports/dashboard?edit=true',
    auth: true, mobile: false, wait: 'main.content',
    actions: [{ click: '#FiltersOpen', waitAfter: '.filter-modal', settleMs: 600 }],
    notes: 'Dashboard edit mode with the filter overlay opened via the FiltersOpen ribbon action.',
  },
  { name: 'reports-budget', path: '/reports/budget', auth: true, mobile: true, wait: 'main.content' },
  { name: 'card-setup', path: '/card/setup', auth: true, mobile: false, wait: 'main.content' },
  {
    name: 'card-mcp-access',
    path: '/card/mcp-accesses/{api:api/mcp-accesses}',
    auth: true, mobile: false, wait: 'main.content',
    notes: 'Seeded individual MCP access (level Individuell, approval mode Granular, one persisted ' +
      'Postings/Read scope row); MCP enabled once per capture run. LIMITATION: no real pending ' +
      'approval request is seeded — creating one would require driving an actual MCP client ' +
      'operation into the approval queue. The card therefore shows the seeded access state ' +
      'without a pending-approval banner; pending-specific visuals are not covered by this capture.',
  },
  {
    name: 'card-account-attachments-overlay',
    path: '/card/accounts/{api:api/accounts}',
    auth: true, mobile: false, wait: 'main.content',
    actions: [{ click: '#OpenAttachments', waitAfter: '.split-dialog', settleMs: 800 }],
    notes: 'Existing account with the attachments/upload overlay opened via the OpenAttachments ribbon action.',
  },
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
  filterModal: '.filter-modal',
  dropzone: '[data-category], .dropzone, .attachments-dropzone, .drop-upload',
  loadingBar: '[data-fm-loading-bar], [data-mst-loading-bar], #fm-loading-bar',
};

function parseArgs(argv) {
  const args = { output: null, engines: ['chromium', 'firefox', 'webkit'], appDll: null, routes: null };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--output' && i + 1 < argv.length) {
      args.output = argv[++i];
    } else if (argv[i].startsWith('--output=')) {
      args.output = argv[i].slice('--output='.length);
    } else if (argv[i] === '--engines' && i + 1 < argv.length) {
      args.engines = argv[++i].split(',').map(e => e.trim()).filter(Boolean);
    } else if (argv[i].startsWith('--engines=')) {
      args.engines = argv[i].slice('--engines='.length).split(',').map(e => e.trim()).filter(Boolean);
    } else if (argv[i] === '--app-dll' && i + 1 < argv.length) {
      args.appDll = argv[++i];
    } else if (argv[i].startsWith('--app-dll=')) {
      args.appDll = argv[i].slice('--app-dll='.length);
    } else if (argv[i] === '--routes' && i + 1 < argv.length) {
      args.routes = argv[++i].split(',').map(e => e.trim()).filter(Boolean);
    } else if (argv[i].startsWith('--routes=')) {
      args.routes = argv[i].slice('--routes='.length).split(',').map(e => e.trim()).filter(Boolean);
    }
  }
  if (!args.output) {
    throw new Error('Usage: node csp-visual-baseline.js --output <directory> [--engines chromium,firefox,webkit] [--app-dll <path>] [--routes name1,name2]');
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

// Clicks a ribbon/page action. On the mobile viewport the desktop ribbon buttons
// are hidden; the mobile variants carry "-mobile-shortcut" / "-mobile" id
// suffixes behind the accordion group toggles (same behavior as the inventory
// capture in generate-inventory.js).
async function smartClick(page, selector, isMobile) {
  const target = page.locator(selector).first();
  if (await target.count() > 0 && await target.isVisible().catch(() => false)) {
    await target.click();
    return;
  }
  if (!isMobile) {
    await target.click({ timeout: 5000 });
    return;
  }
  const shortcut = page.locator(`${selector}-mobile-shortcut`).first();
  if (await shortcut.count() > 0 && await shortcut.isVisible().catch(() => false)) {
    await shortcut.click();
    return;
  }
  const toggles = page.locator('.fm-ribbon-mobile-group-toggle');
  const toggleCount = await toggles.count();
  for (let i = 0; i < toggleCount; i++) {
    await toggles.nth(i).click().catch(() => {});
    await page.waitForTimeout(150);
    const mobileItem = page.locator(`${selector}-mobile`).first();
    if (await mobileItem.count() > 0 && await mobileItem.isVisible().catch(() => false)) {
      await mobileItem.click();
      return;
    }
  }
  await page.locator(`${selector}-mobile`).first().click({ timeout: 5000 });
}

// Executes the declarative action list of a route: click a ribbon/page control,
// wait for the resulting UI state selector, then settle briefly so animations
// and asynchronous loads finish before measurement/screenshot.
async function runRouteActions(page, route, viewportName) {
  for (const action of route.actions || []) {
    await smartClick(page, action.click, viewportName === 'mobile');
    if (action.waitAfter) {
      await page.waitForSelector(action.waitAfter, { state: 'visible', timeout: 15000 });
    }
    await page.waitForTimeout(action.settleMs != null ? action.settleMs : 400);
  }
}

// One-time application setup shared by all engines: registers the first user
// (with demo data) using the first available engine, then waits for the demo-data
// seeding task. The register form only exists for the very first user, so this
// must not run per engine. Returns the bearer token of the registered user.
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
      return token;
    } finally {
      await browser.close().catch(() => {});
    }
  }
  throw new Error('no engine available for the one-time user registration');
}

// One-time MCP seeding (same DTO shape as the pending-model E2E tests in
// McpAccessCardPendingPlaywrightTests): enables MCP and creates one individually
// configured access with a single persisted Postings/Read scope row so the
// /card/mcp-accesses/{id} capture renders a real record. No pending approval
// request is created — see the route notes in the manifest.
async function seedMcpAccess(baseUrl, token) {
  const settings = await apiSend(baseUrl, token, 'PUT', 'api/mcp-audit/settings', {
    enabled: true,
    writeAccessEnabled: true,
  });
  if (!settings.ok) {
    console.log(`[setup] MCP settings update failed (${settings.status}) — mcp routes may capture an empty/disabled state`);
    return;
  }
  const emptyGuid = '00000000-0000-0000-0000-000000000000';
  const scope = {
    id: emptyGuid,
    dataType: 4, // McpDataType.Postings
    right: 0,    // McpRightKind.Read
    accountTypesCsv: null,
    contactCategoryIdsCsv: null,
    securityCategoryIdsCsv: null,
    savingsPlanCategoryIdsCsv: null,
    attachmentCategoryIdsCsv: null,
  };
  const created = await apiSend(baseUrl, token, 'POST', 'api/mcp-accesses', {
    name: 'csp-visual-baseline-access',
    description: 'Seeded by csp-visual-baseline.js for the Issue #672 visual evidence capture.',
    level: 4,        // McpAccessLevel.Individuell
    approvalMode: 2, // McpApprovalMode.Granular
    expiresUtc: null,
    allowedIpRanges: null,
    scopes: [scope],
  });
  if (!created.ok) {
    console.log(`[setup] MCP access creation failed (${created.status}) — mcp routes may capture a fallback state`);
    return;
  }
  console.log('[setup] MCP enabled and individual access seeded');
}

// Resolves `{api:<path>}` placeholders in route paths once per run against the
// seeded database. Routes whose placeholder cannot be resolved are kept with an
// error marker so the capture records the failure instead of navigating to a
// literal template URL.
async function resolveRoutePaths(routes, baseUrl, token) {
  const cache = new Map();
  return await Promise.all(routes.map(async route => {
    const match = route.path.match(/\{api:([^}]+)\}/);
    if (!match) {
      return { ...route, resolvedPath: route.path };
    }
    const apiPath = match[1];
    if (!cache.has(apiPath)) {
      cache.set(apiPath, await resolveFirstId(baseUrl, token, apiPath));
    }
    const id = cache.get(apiPath);
    if (!id) {
      return { ...route, resolvedPath: null, resolutionError: `no entity id resolvable via ${apiPath}` };
    }
    return { ...route, resolvedPath: route.path.replace(match[0], id) };
  }));
}

async function captureEngine(engine, app, outputDir, manifest, username, password, routes) {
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
  let consoleSeq = 0;
  // Route attribution for console messages: updated before each navigation so
  // every message is tied to the route whose capture was active when it fired.
  let currentRoute = '(startup)';
  try {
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
        seq: ++consoleSeq,
        at: new Date().toISOString(),
        engine, viewport: viewportName, route: currentRoute, type: msg.type(), text: msg.text(),
      }));

      currentRoute = '(login)';
      await login(page, context, app.baseUrl, { username, password });

      for (const route of routes) {
        if (viewportName === 'mobile' && !route.mobile) {
          continue;
        }
        const key = `${route.name}-${viewportName}`;
        currentRoute = key;
        if (!route.resolvedPath) {
          measurements.routes[key] = {
            path: route.path,
            viewport,
            error: route.resolutionError || 'route path could not be resolved',
          };
          continue;
        }
        try {
          await page.goto(`${app.baseUrl}${route.resolvedPath}`, { waitUntil: 'load' });
          await page.waitForSelector(route.wait, { timeout: 30000 });
          await waitForInteractiveShell(page);
          await runRouteActions(page, route, viewportName);
          const screenshotFile = `${key}.png`;
          await page.screenshot({ path: path.join(engineDir, screenshotFile), fullPage: true });
          measurements.routes[key] = {
            path: route.resolvedPath,
            pathTemplate: route.path !== route.resolvedPath ? route.path : undefined,
            viewport,
            actions: (route.actions || []).map(a => ({ click: a.click, waitAfter: a.waitAfter || null })),
            notes: route.notes,
            screenshot: screenshotFile,
            screenshotSha256: hashFile(path.join(engineDir, screenshotFile)),
            measurements: await measure(page, MEASURE_SELECTORS),
          };
        } catch (error) {
          measurements.routes[key] = {
            path: route.resolvedPath,
            viewport,
            error: String(error && error.message || error),
          };
        }
      }

      // LoadingBar controlled capture: start the bar deterministically and measure
      // its geometry before stopping (desktop and mobile).
      const loadingBarKey = `loading-bar-${viewportName}`;
      currentRoute = loadingBarKey;
      try {
        await page.goto(`${app.baseUrl}/`, { waitUntil: 'load' });
        await waitForInteractiveShell(page);
        await page.evaluate(() => window.financeManager && window.financeManager.loadingBar && window.financeManager.loadingBar.start());
        await page.waitForSelector('[data-fm-loading-bar].is-visible, [data-mst-loading-bar].is-visible, #fm-loading-bar.is-visible', { timeout: 10000 });
        const screenshotFile = `${loadingBarKey}.png`;
        await page.screenshot({ path: path.join(engineDir, screenshotFile), fullPage: false });
        measurements.routes[loadingBarKey] = {
          viewport,
          screenshot: screenshotFile,
          screenshotSha256: hashFile(path.join(engineDir, screenshotFile)),
          measurements: await measure(page, {
            loadingBar: '[data-fm-loading-bar], [data-mst-loading-bar], #fm-loading-bar',
          }),
          loadingBarColorIndex: 0,
        };
        await page.evaluate(() => window.financeManager && window.financeManager.loadingBar && window.financeManager.loadingBar.stop());
      } catch (error) {
        measurements.routes[loadingBarKey] = { viewport, error: String(error && error.message || error) };
      }

      currentRoute = '(teardown)';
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

  let routes = ROUTES;
  if (args.routes) {
    const wanted = new Set(args.routes);
    const unknown = args.routes.filter(name => !ROUTES.some(r => r.name === name));
    if (unknown.length) {
      throw new Error(`unknown route name(s): ${unknown.join(', ')}. Known: ${ROUTES.map(r => r.name).join(', ')}`);
    }
    routes = ROUTES.filter(r => wanted.has(r.name));
    console.log(`--routes active: ${routes.map(r => r.name).join(', ')}`);
  }

  const app = await startApp({ tempPrefix: 'financemanager-csp-baseline-', appDllPath: args.appDll });
  const manifest = {
    commit: getCommit(),
    capturedAt: new Date().toISOString(),
    purpose: 'engine-aware pre-migration visual baseline for Issue #672 (same-engine comparison only)',
    appDll: args.appDll ? path.resolve(process.cwd(), args.appDll) : '(repo default publish output)',
    routeFilter: args.routes,
    engines: {},
  };

  try {
    // One shared user for all engines: registration only works for the first
    // user, so it happens once before the engine loop. Captures are sequential
    // to keep the SQLite-backed demo data deterministic.
    const setupUsername = 'csp-baseline';
    const setupPassword = 'Csp-Baseline-123!';
    const token = await setupAppUser(app, args.engines, setupUsername, setupPassword);

    // Seed MCP once (settings + one individual access) before resolving route
    // placeholders so api/mcp-accesses contains the seeded record.
    if (routes.some(r => r.path.includes('mcp-accesses'))) {
      await seedMcpAccess(app.baseUrl, token);
    }

    const resolvedRoutes = await resolveRoutePaths(routes, app.baseUrl, token);
    for (const route of resolvedRoutes) {
      if (route.resolutionError) {
        console.log(`[setup] route ${route.name}: ${route.resolutionError}`);
      }
    }

    for (const engine of args.engines) {
      await captureEngine(engine, app, outputDir, manifest, setupUsername, setupPassword, resolvedRoutes);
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

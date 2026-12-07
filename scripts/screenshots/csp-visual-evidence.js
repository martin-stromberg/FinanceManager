// Captures reproducible before/after visual evidence for the CSP hardening.
// The script deliberately relies on the import map rendered by the application itself;
// it must never reintroduce the removed tooling-side importmap injection.

const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');
const { chromium } = require('playwright');
const {
  startApp,
  registerFirstUser,
  login,
  waitFor
} = require('./lib/app-harness');

function parseArgs(argv) {
  const args = { output: null };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--output' && i + 1 < argv.length) {
      args.output = argv[++i];
    } else if (argv[i].startsWith('--output=')) {
      args.output = argv[i].slice('--output='.length);
    }
  }
  if (!args.output) {
    throw new Error('Usage: node csp-visual-evidence.js --output <directory>');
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
      result[name] = {
        x: Math.round(box.x * 100) / 100,
        y: Math.round(box.y * 100) / 100,
        width: Math.round(box.width * 100) / 100,
        height: Math.round(box.height * 100) / 100
      };
    }
    return result;
  }, selectors);
}

async function launchBrowser() {
  try {
    return await chromium.launch({ headless: true, channel: 'msedge' });
  } catch {
    return await chromium.launch({ headless: true });
  }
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

async function main() {
  const { output } = parseArgs(process.argv.slice(2));
  const outputDir = path.resolve(process.cwd(), output);
  fs.mkdirSync(outputDir, { recursive: true });

  const consoleMessages = [];
  const pageErrors = [];
  const failedRequests = [];
  const username = 'csp-visual';
  const password = 'Csp-Visual-123!';
  const viewport = { width: 1440, height: 1000 };
  const startedAt = new Date().toISOString();
  const app = await startApp({ tempPrefix: 'financemanager-csp-visual-' });
  let browser;

  try {
    browser = await launchBrowser();
    const context = await browser.newContext({
      locale: 'de-DE',
      viewport,
      ignoreHTTPSErrors: true
    });
    const page = await context.newPage();
    page.on('console', message => consoleMessages.push({
      type: message.type(),
      text: message.text(),
      location: message.location()
    }));
    page.on('pageerror', error => pageErrors.push(String(error)));
    page.on('requestfailed', request => failedRequests.push({
      url: request.url(),
      resourceType: request.resourceType(),
      failure: request.failure()?.errorText || null
    }));

    await registerFirstUser(page, app.baseUrl, { username, password, createDemoData: false });

    await page.goto(`${app.baseUrl}/login`, { waitUntil: 'load' });
    await page.waitForSelector('#login-user', { timeout: 30000 });
    await waitForInteractiveShell(page);
    await page.screenshot({ path: path.join(outputDir, 'login-desktop.png'), fullPage: true });
    const loginMeasurements = await measure(page, {
      body: 'body',
      navigation: 'nav.sidebar',
      mainContent: 'main.content',
      ribbon: '.fm-ribbon',
      loginForm: 'form'
    });

    await login(page, context, app.baseUrl, { username, password });
    await page.goto(`${app.baseUrl}/`, { waitUntil: 'load' });
    await page.waitForSelector('main.content .card-page-content', { timeout: 30000 });
    await waitForInteractiveShell(page);
    await page.screenshot({ path: path.join(outputDir, 'home-desktop.png'), fullPage: true });
    const homeMeasurements = await measure(page, {
      body: 'body',
      navigation: 'nav.sidebar',
      mainContent: 'main.content',
      ribbon: '.fm-ribbon',
      loginForm: 'form'
    });

    const measurements = {
      commit: getCommit(),
      capturedAt: startedAt,
      completedAt: new Date().toISOString(),
      browser: {
        name: browser.browserType().name(),
        version: browser.version(),
        playwrightVersion: require('playwright/package.json').version
      },
      viewport,
      locale: 'de-DE',
      user: username,
      application: {
        baseUrl: app.baseUrl,
        mode: 'Release publish via scripts/screenshots/lib/app-harness.js',
        database: 'fresh temporary SQLite database',
        demoData: false
      },
      pages: {
        login: loginMeasurements,
        home: homeMeasurements
      },
      consoleMessages,
      pageErrors,
      failedRequests
    };

    fs.writeFileSync(
      path.join(outputDir, 'measurements.json'),
      JSON.stringify(measurements, null, 2) + '\n',
      'utf8'
    );
    console.log(`CSP visual evidence written to ${outputDir}`);
  } finally {
    if (browser) {
      await browser.close().catch(() => {});
    }
    app.stop();
    // Wait for the server process to actually exit before removing the temp directory.
    // The previous unref()'d timer did not keep the event loop alive, so Node could terminate
    // before the cleanup ran and leak the directory; awaiting a referenced timer/exit listener
    // keeps the process alive until the cleanup has finished.
    if (app.appProcess && app.appProcess.exitCode === null && app.appProcess.signalCode === null) {
      await new Promise(resolve => {
        const timeout = setTimeout(resolve, 10000);
        app.appProcess.once('exit', () => {
          clearTimeout(timeout);
          resolve();
        });
      });
    }
    // Brief settle time so the OS releases the SQLite file handles of the exiting process.
    await new Promise(resolve => setTimeout(resolve, 500));
    app.cleanupTempDir();
  }
}

main().catch(error => {
  console.error(error);
  process.exitCode = 1;
});

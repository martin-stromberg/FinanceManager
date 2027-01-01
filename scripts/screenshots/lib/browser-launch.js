// Central Chromium launch module (issue #705): every Chromium browser start in the scripts/ tree
// must go through this module so the --disable-custom-jumplist and --test-type switches are never
// forgotten. The switches keep Windows test/screenshot runs from flooding
// %AppData%\Microsoft\Windows\Recent\CustomDestinations with jumplist artifacts of temporary
// browser profiles.
//
// Evidence for --test-type, kept deliberately precise:
//   * Chromium (source-proven): in Chromium HEAD, JumpListUpdater::IsEnabled() in
//     chrome/browser/jumplist_updater_win.cc is suppressed by switches::kTestType — see
//     https://chromium.googlesource.com/chromium/chromium/+/HEAD/chrome/browser/jumplist_updater_win.cc
//   * msedge (proprietary, empirical only): Edge cannot be source-verified; the suppression is a
//     local controlled observation that must be re-evidenced with Edge version and date in the
//     final test-results.md of the issue #705 verification. Do not treat it as version-spanning
//     proof.
//   * Accepted side effects: --test-type changes other test-oriented behavior in Chromium
//     (among others it suppresses test infobars and influences shutdown behavior). This is
//     consciously accepted here because this module exclusively serves
//     test/screenshot/diagnostic browser automation — it never launches a production browser.
// --disable-custom-jumplist is kept for the issue contract and older chromium paths. Both
// switches are chromium-internal; they are not rendered into page output, but they are not
// behavior-neutral either (see the accepted side effects above).
//
// playwright is required lazily inside the launch function (not top-level) so the scan guard and
// the pure mergeChromiumArgs tests can load this module without a resolvable playwright install.
//
// Firefox/WebKit are deliberately NOT handled here: they must stay free of chromium args; the
// engine branches in cssom-gate.js / csp-visual-baseline.js keep their direct
// firefox.launch(/webkit.launch( calls, which the scan guard explicitly allows.

const BASE_CHROMIUM_ARGS = Object.freeze(['--disable-custom-jumplist', '--test-type']);

// Merges the mandatory base args with script-specific extra args. Order: base first, then extras
// in caller order. Duplicates are collapsed by exact string equality (first occurrence wins);
// the base array is never mutated.
function mergeChromiumArgs(extraArgs) {
  const merged = [...BASE_CHROMIUM_ARGS];
  const seen = new Set(merged);
  for (const arg of Array.isArray(extraArgs) ? extraArgs : []) {
    if (!seen.has(arg)) {
      seen.add(arg);
      merged.push(arg);
    }
  }

  return merged;
}

// Central chromium launch helper.
//   headless:        passed through to playwright only when defined; when undefined the
//                    playwright default applies (preserves prior per-script behavior exactly).
//   extraArgs:       script-specific args merged after the mandatory base args.
//   channelFallback: when true, the first launch attempt uses channel 'msedge' and, on failure,
//                    the launch is retried without a channel (the pattern previously copy-pasted
//                    in cssom-gate.js, csp-visual-evidence.js and csp-visual-baseline.js). Both
//                    attempts carry the same merged args. When false, a single channel-less
//                    launch is performed (preserves the prior behavior of scripts that never
//                    used a channel).
async function launchChromium({ headless, extraArgs, channelFallback = false } = {}) {
  const { chromium } = require('playwright');
  const args = mergeChromiumArgs(extraArgs);
  const options = { args };
  if (headless !== undefined) {
    options.headless = headless;
  }

  if (!channelFallback) {
    return await chromium.launch(options);
  }

  try {
    return await chromium.launch({ ...options, channel: 'msedge' });
  } catch {
    return await chromium.launch(options);
  }
}

module.exports = { BASE_CHROMIUM_ARGS, mergeChromiumArgs, launchChromium };

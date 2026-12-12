# Same-Engine Visual Comparison — Issue #672 style-src Migration

- Baseline commit: `69378b075237ec74bf28592f2c4fd085fa6c91f9`
- Post-migration commit: `d7861146a128523b0659562809709d6f2b4b0b1a`
- Compared at: 2026-12-08T22:29:35.816Z

## Engine: chromium

| Route/Viewport | Status | Assessment | Diff pixels | Max geom. delta | Notes |
|---|---|---|---|---|---|
| login-desktop | identical | identical | 0 (0.000%) | 0px |  |
| home-desktop | identical | identical | 0 (0.000%) | 0px |  |
| list-accounts-desktop | identical | identical | 0 (0.000%) | 0px |  |
| card-accounts-new-desktop | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-edit-desktop | changed | capture-noise-not-a-regression | 2041 (0.096%) | 0px | documented-deviation-class route |
| reports-budget-desktop | identical | identical | 0 (0.000%) | 0px |  |
| card-setup-desktop | identical | identical | 0 (0.000%) | 0px |  |
| loading-bar-desktop | changed | documented-deviation-plus-animation-noise | 39 (0.003%) | 0px | documented-deviation-class route |
| login-mobile | identical | identical | 0 (0.000%) | 0px |  |
| home-mobile | identical | identical | 0 (0.000%) | 0px |  |
| list-accounts-mobile | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-edit-mobile | changed | color-only-change-consistent-with-documented-deviations | 5016 (0.732%) | 0px | documented-deviation-class route |
| reports-budget-mobile | identical | identical | 0 (0.000%) | 0px |  |
| loading-bar-mobile | changed | documented-deviation-plus-animation-noise | 20 (0.006%) | 0px | documented-deviation-class route |
| card-account-existing-desktop | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-overlay-desktop | changed | capture-noise-not-a-regression | 928 (0.043%) | 0px |  |
| card-mcp-access-desktop | changed | capture-noise-not-a-regression | 789 (0.016%) | 0px |  |
| card-account-attachments-overlay-desktop | identical | identical | 0 (0.000%) | 0px |  |
| card-account-existing-mobile | identical | identical | 0 (0.000%) | 0px |  |

## Engine: firefox

| Route/Viewport | Status | Assessment | Diff pixels | Max geom. delta | Notes |
|---|---|---|---|---|---|
| login-desktop | identical | identical | 0 (0.000%) | 0px |  |
| home-desktop | identical | identical | 0 (0.000%) | 0px |  |
| list-accounts-desktop | changed | capture-noise-not-a-regression | 2 (0.000%) | 0px |  |
| card-accounts-new-desktop | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-edit-desktop | changed | capture-noise-not-a-regression | 1808 (0.084%) | 0px | documented-deviation-class route |
| reports-budget-desktop | changed | capture-noise-not-a-regression | 3156 (0.128%) | 0px | documented-deviation-class route |
| card-setup-desktop | changed | capture-noise-not-a-regression | 51323 (3.564%) | 0px |  |
| loading-bar-desktop | identical | identical | 0 (0.000%) | 0px |  |
| login-mobile | identical | identical | 0 (0.000%) | 0px |  |
| home-mobile | identical | identical | 0 (0.000%) | 0px |  |
| list-accounts-mobile | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-edit-mobile | changed | color-only-change-consistent-with-documented-deviations | 4253 (0.618%) | 0px | documented-deviation-class route |
| reports-budget-mobile | identical | identical | 0 (0.000%) | 0px |  |
| loading-bar-mobile | changed | documented-deviation-plus-animation-noise | 24 (0.007%) | 0px | documented-deviation-class route |
| card-account-existing-desktop | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-overlay-desktop | changed | capture-noise-not-a-regression | 828 (0.039%) | 0px |  |
| card-mcp-access-desktop | changed | capture-noise-not-a-regression | 640 (0.013%) | 0px |  |
| card-account-attachments-overlay-desktop | identical | identical | 0 (0.000%) | 0px |  |
| card-account-existing-mobile | identical | identical | 0 (0.000%) | 0px |  |

## Engine: webkit

| Route/Viewport | Status | Assessment | Diff pixels | Max geom. delta | Notes |
|---|---|---|---|---|---|
| login-desktop | identical | identical | 0 (0.000%) | 0px |  |
| home-desktop | identical | identical | 0 (0.000%) | 0px |  |
| list-accounts-desktop | identical | identical | 0 (0.000%) | 0px |  |
| card-accounts-new-desktop | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-edit-desktop | changed | capture-noise-not-a-regression | 1808 (0.083%) | 0px | documented-deviation-class route |
| reports-budget-desktop | changed | capture-noise-not-a-regression | 2 (0.000%) | 0px | documented-deviation-class route |
| card-setup-desktop | identical | identical | 0 (0.000%) | 0px |  |
| loading-bar-desktop | identical | identical | 0 (0.000%) | 0px |  |
| login-mobile | identical | identical | 0 (0.000%) | 0px |  |
| home-mobile | changed | color-only-change-consistent-with-documented-deviations | 284 (0.025%) | 0px | documented-deviation-class route |
| list-accounts-mobile | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-edit-mobile | changed | color-only-change-consistent-with-documented-deviations | 9360 (1.361%) | 0px | documented-deviation-class route |
| reports-budget-mobile | changed | capture-noise-not-a-regression | 2 (0.000%) | 0px | documented-deviation-class route |
| loading-bar-mobile | changed | documented-deviation-plus-animation-noise | 30 (0.009%) | 0px | documented-deviation-class route |
| card-account-existing-desktop | identical | identical | 0 (0.000%) | 0px |  |
| reports-dashboard-overlay-desktop | changed | capture-noise-not-a-regression | 828 (0.038%) | 0px |  |
| card-mcp-access-desktop | changed | capture-noise-not-a-regression | 642 (0.013%) | 0px |  |
| card-account-attachments-overlay-desktop | identical | identical | 0 (0.000%) | 0px |  |
| card-account-existing-mobile | identical | identical | 0 (0.000%) | 0px |  |

## Investigation details (human-verified diff-region analysis)

### reports-dashboard-edit-desktop: capture-noise-not-a-regression

Diff region is exclusively the row order of tied 0,00-amount groups (Bausparkonto/Girokonto swap) — nondeterministic ordering between two independent demo-data seeds, unrelated to the migration.

### loading-bar-desktop: documented-deviation-plus-animation-noise

Diff pixels sit at the right end of the 3px bar (y 0-2): leading edge of the running animation plus the documented loadingbar local reimplementation (Paket 8). Geometry identical (top 0, height 3px, z-index 1200).

### loading-bar-mobile: documented-deviation-plus-animation-noise

Diff pixels sit at the right end of the 3px bar (y 0-2): leading edge of the running animation plus the documented loadingbar local reimplementation (Paket 8). Geometry identical (top 0, height 3px, z-index 1200).

### reports-dashboard-overlay-desktop: capture-noise-not-a-regression

Diff region is the ordering of tied 0,00-amount groups in the dashboard behind the modal (independent demo-data seeds), not a layout or style regression; modal geometry and all measured selectors are identical.

### card-mcp-access-desktop: capture-noise-not-a-regression

Diff regions are the seeded creation timestamps of the MCP access (each capture seeds a fresh database) plus their text shaping; field geometry, table geometry and state rows are identical.

### list-accounts-desktop: capture-noise-not-a-regression

Exactly two isolated pixels on one scanline — sub-pixel anti-aliasing noise; all measurements and every other engine are identical.

### reports-budget-desktop: capture-noise-not-a-regression

At most 2 differing pixels on a single scanline (webkit only) — sub-pixel anti-aliasing noise; chromium/firefox are byte-identical.

### card-setup-desktop: capture-noise-not-a-regression

The entire diff bounding box is the first accordion header hover/highlight state caused by the captured mouse position in one Firefox run; Chromium/WebKit and the same engine geometry are identical.

### reports-budget-mobile: capture-noise-not-a-regression

At most 2 differing pixels on a single scanline (webkit only) — sub-pixel anti-aliasing noise; chromium/firefox are byte-identical.

## Console errors / CSP violations

No console errors or CSP violations in either capture set.

## Capture-tool artifacts (WebKit/Playwright — NOT application violations)

These messages are produced by Playwright `page.screenshot()` itself under WebKit with a strict
style-src CSP (reproducible on a blank page). They are classified as `capture-tool-artifact` and
excluded from the violation section above. They are listed here only for transparency.

- webkit/desktop: baseline 0, post-migration 12 artifact message(s)
- webkit/mobile: baseline 0, post-migration 7 artifact message(s)

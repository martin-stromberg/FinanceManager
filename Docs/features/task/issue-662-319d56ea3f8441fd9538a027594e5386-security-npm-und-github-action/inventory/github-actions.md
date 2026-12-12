# Bestand: GitHub-Actions-Workflows und externe `uses:`-Referenzen

Stand der Analyse: Branch `task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action`, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` plus uncommittete Lifecycle-Artefakte im Feature-Verzeichnis.

## Gesamtüberblick

- `.github/workflows/` enthält 10 Workflow-Dateien; `.github/actions/` enthält 2 Composite Actions.
- In diesen Dateien gibt es 38 `uses:`-Vorkommen:
  - 33 externe Action-Referenzen, alle mit mutablen Major-Tags (`@v6`/`@v7`), keine SHA-Pins.
  - 5 lokale Composite-Action-Referenzen (`uses: ./.github/actions/...`).
- Externe Actions sind nur vier verschiedene Repositories: `actions/checkout`, `actions/setup-dotnet`, `actions/setup-node`, `actions/upload-artifact`.
- Die Workflows `monthly-architecture-security-review.yml`, `weekly-nuget-review.yml`, `yearly-compliance-review.yml` und `verify-pr-source.yml` enthalten keine `uses:`-Referenz; sie bestehen aus Shell-/GitHub-CLI-Schritten.

## Externe Referenzen nach Action

| Externe Action | Anzahl | Alle Verwendungsstellen |
|---|---:|---|
| `actions/checkout@v7` | 12 | `.github/workflows/pr-staging-ci.yml:34`, `:73`, `:117`; `.github/workflows/release.yml:28`; `.github/workflows/security-scan.yml:26`; `.github/workflows/staging-ci.yml:31`, `:67`, `:107`, `:233`, `:326`; `.github/workflows/staging-to-main-promotion.yml:34`; `.github/workflows/sync-staging-with-main.yml:32` |
| `actions/setup-dotnet@v6` | 7 | `.github/actions/build-and-package/action.yml:34`; `.github/workflows/pr-staging-ci.yml:76`, `:120`; `.github/workflows/release.yml:40`; `.github/workflows/security-scan.yml:29`; `.github/workflows/staging-ci.yml:70`, `:110` |
| `actions/setup-node@v7` | 5 | `.github/workflows/pr-staging-ci.yml:128`; `.github/workflows/release.yml:34`; `.github/workflows/staging-ci.yml:118`, `:239`, `:333` |
| `actions/upload-artifact@v7` | 9 | `.github/actions/security-scan/action.yml:38`; `.github/workflows/pr-staging-ci.yml:211`, `:219`, `:229`, `:240`; `.github/workflows/staging-ci.yml:185`, `:193`, `:203`, `:214` |

Die beiden Vorkommen innerhalb lokaler Composite Actions sind relevant, weil sie bei jedem Aufruf der lokalen Action indirekt externe Action-Versionen ausführen: `actions/setup-dotnet@v6` in `build-and-package` und `actions/upload-artifact@v7` in `security-scan`.

## Lokale Composite-Action-Referenzen

| Lokale Action | Anzahl | Verwendungsstellen |
|---|---:|---|
| `./.github/actions/security-scan` | 3 | `.github/workflows/pr-staging-ci.yml:95`; `.github/workflows/security-scan.yml:38`; `.github/workflows/staging-ci.yml:88` |
| `./.github/actions/build-and-package` | 2 | `.github/workflows/release.yml:118`; `.github/workflows/staging-ci.yml:356` |

## Auflösung der aktuell referenzierten Tags

Die Tags sind mutable Major-Tags. Zur Dokumentation des Ist-Stands wurden sie am 2026-12-11 (lokal +0100) per `git ls-remote` aufgelöst; Nachweis: [action-tag-sha-resolution.log](test-results/action-tag-sha-resolution.log).

| Action | aktueller Tag | zum Ermittlungszeitpunkt aufgelöster Commit-SHA |
|---|---|---|
| `actions/checkout` | `v7` | `3d3c42e5aac5ba805825da76410c181273ba90b1` |
| `actions/setup-dotnet` | `v6` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` |
| `actions/setup-node` | `v7` | `8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce` |
| `actions/upload-artifact` | `v7` | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` |

Diese Auflösung ist eine Momentaufnahme. Gerade wegen der Mutabilität der Tags ist sie nicht als dauerhafte Pinning-Entscheidung zu verstehen.

## Workflow-Dateien im Einzelnen

| Datei | Zweck/Trigger im Bestand | Externe `uses:` | Bemerkungen |
|---|---|---|---|
| `.github/workflows/security-scan.yml` | Wöchentlicher Security-Scan, montags 04:00 UTC, plus `workflow_dispatch` (Zeilen 8-13); Windows-Runner | `actions/checkout@v7` (Zeile 26), `actions/setup-dotnet@v6` (Zeile 29) | Ruft lokal `./.github/actions/security-scan` auf (Zeile 38). Kein Node-Setup, kein `npm ci`, kein `npm audit`. Kommentar in Zeilen 3-7 beschreibt NuGet-Scan und einmalige Scanlogik nach `ci-target-schema.md` Abschnitt 4.9. |
| `.github/workflows/pr-staging-ci.yml` | PR-CI gegen `staging` | `checkout` Zeilen 34/73/117, `setup-dotnet` Zeilen 76/120, `setup-node` Zeile 128, `upload-artifact` Zeilen 211/219/229/240 | Ruft lokal `security-scan` als Gate 2 auf (Zeilen 93-99). Installiert mit `npm ci` (Zeile 134) und Browsern mit `npx playwright@1.64.1 install --with-deps` (Zeile 137). |
| `.github/workflows/staging-ci.yml` | Pre-Release bei Push auf `staging` | `checkout` Zeilen 31/67/107/233/326, `setup-dotnet` Zeilen 70/110, `setup-node` Zeilen 118/239/333, `upload-artifact` Zeilen 185/193/203/214 | Ruft lokal `security-scan` auf (Zeilen 87-92), nutzt denselben ad-hoc-Playwright-Bezug `npx playwright@1.64.1 install --with-deps` (Zeile 127) und lokal `build-and-package` (Zeile 356). |
| `.github/workflows/release.yml` | Release bei Push auf `main` und Tags `v*.*.*` | `checkout` Zeile 28, `setup-node` Zeile 34, `setup-dotnet` Zeile 40 | Führt `npm ci` aus (Zeile 45) und nutzt lokal `build-and-package` (Zeile 118). |
| `.github/workflows/staging-to-main-promotion.yml` | Erstellt Draft-PR `staging` → `main` | `checkout` Zeile 34 | Weitere Schritte sind Git-/GitHub-CLI-Aufrufe. |
| `.github/workflows/sync-staging-with-main.yml` | Erstellt Backmerge-PR `main` → `staging` | `checkout` Zeile 32 | Weitere Schritte sind Git-/GitHub-CLI-Aufrufe. |
| `.github/workflows/monthly-architecture-security-review.yml` | Erstellt monatlich ein Review-Issue | keine | Reine `gh issue`-Automatisierung. |
| `.github/workflows/weekly-nuget-review.yml` | Erstellt wöchentlich ein NuGet-Review-Issue | keine | Reine `gh issue`-Automatisierung. |
| `.github/workflows/yearly-compliance-review.yml` | Erstellt jährlich ein Compliance-Issue | keine | Reine `gh issue`-Automatisierung. |
| `.github/workflows/verify-pr-source.yml` | Lässt PRs gegen `main` nur von `staging` zu | keine | Reiner Shell-Check. |

## Composite Actions im Einzelnen

### `.github/actions/security-scan/action.yml`

- Composite Action mit zwei Inputs (`solution-path`, `artifact-name`) und zwei Steps.
- Enthält selbst eine externe Referenz: `actions/upload-artifact@v7` in Zeile 38.
- Details und Aufrufbeziehungen: [security-scan.md](security-scan.md).

### `.github/actions/build-and-package/action.yml`

- Composite Action für Restore, Publish, ZIP-Packaging und `update.json`-Erzeugung.
- Enthält selbst eine externe Referenz: `actions/setup-dotnet@v6` in Zeile 34.
- Wird von `release.yml` und `staging-ci.yml` lokal eingebunden.
- Der abschließende Manifest-Schritt ruft `node scripts/generate-update-manifest.mjs` auf, enthält aber selbst kein `actions/setup-node`; der Kommentar in Zeilen 126-129 verweist darauf, dass die aufrufenden Workflows Node bereits einrichten.

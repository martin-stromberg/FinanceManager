# Querschnitt: projektweite Verwendung mutabler GitHub-Actions-Tags

Die Anforderung ändert eine projektweite CI-Konvention: Externe GitHub-Actions sollen nicht länger über mutable Tags referenziert werden. Deshalb wurden alle `uses:`-Vorkommen unter `.github/workflows/` und `.github/actions/` erfasst, unabhängig davon, ob der jeweilige Workflow sonst von npm/Playwright betroffen ist.

Die vollständige Tabelle mit Gruppierung, Tag-SHA-Momentaufnahme und Workflow-Kontext steht in [github-actions.md](github-actions.md). Nachfolgend sind alle Fundstellen einzeln aufgeführt.

## Externe `uses:`-Fundstellen

| Datei:Zeile | aktuelle Umsetzung | zugehörige Funktion |
|---|---|---|
| `.github/actions/build-and-package/action.yml:34` | `uses: actions/setup-dotnet@v6` | .NET SDK in der lokalen Build-/Package-Composite-Action bereitstellen |
| `.github/actions/security-scan/action.yml:38` | `uses: actions/upload-artifact@v7` | NuGet-Scanlog als Artefakt hochladen |
| `.github/workflows/pr-staging-ci.yml:34` | `uses: actions/checkout@v7` | Checkout im Job `detect-backmerge` |
| `.github/workflows/pr-staging-ci.yml:73` | `uses: actions/checkout@v7` | Checkout im Job `static-checks` |
| `.github/workflows/pr-staging-ci.yml:76` | `uses: actions/setup-dotnet@v6` | .NET SDK für Format-/Security-/Static-Analysis-Gates |
| `.github/workflows/pr-staging-ci.yml:117` | `uses: actions/checkout@v7` | Checkout im Job `build-and-test` |
| `.github/workflows/pr-staging-ci.yml:120` | `uses: actions/setup-dotnet@v6` | .NET SDK für Builds und Tests |
| `.github/workflows/pr-staging-ci.yml:128` | `uses: actions/setup-node@v7` | Node 26/npm für `npm ci` und Playwright-Browserinstallation |
| `.github/workflows/pr-staging-ci.yml:211` | `uses: actions/upload-artifact@v7` | Coverage-Report hochladen |
| `.github/workflows/pr-staging-ci.yml:219` | `uses: actions/upload-artifact@v7` | reguläre Testergebnisse hochladen |
| `.github/workflows/pr-staging-ci.yml:229` | `uses: actions/upload-artifact@v7` | E2E-Testergebnisse hochladen |
| `.github/workflows/pr-staging-ci.yml:240` | `uses: actions/upload-artifact@v7` | Playwright-Traces hochladen |
| `.github/workflows/release.yml:28` | `uses: actions/checkout@v7` | Release-Checkout inklusive Tags |
| `.github/workflows/release.yml:34` | `uses: actions/setup-node@v7` | Node/npm für semantic-release |
| `.github/workflows/release.yml:40` | `uses: actions/setup-dotnet@v6` | .NET SDK für Release-Gate und Packaging |
| `.github/workflows/security-scan.yml:26` | `uses: actions/checkout@v7` | Checkout des Wochenscans |
| `.github/workflows/security-scan.yml:29` | `uses: actions/setup-dotnet@v6` | .NET SDK für NuGet-Scan |
| `.github/workflows/staging-ci.yml:31` | `uses: actions/checkout@v7` | Checkout im Job `detect-backmerge` |
| `.github/workflows/staging-ci.yml:67` | `uses: actions/checkout@v7` | Checkout im Job `static-checks` |
| `.github/workflows/staging-ci.yml:70` | `uses: actions/setup-dotnet@v6` | .NET SDK für Format-/Security-/Static-Analysis-Gates |
| `.github/workflows/staging-ci.yml:107` | `uses: actions/checkout@v7` | Checkout im Job `build-and-test` |
| `.github/workflows/staging-ci.yml:110` | `uses: actions/setup-dotnet@v6` | .NET SDK für Builds und Tests |
| `.github/workflows/staging-ci.yml:118` | `uses: actions/setup-node@v7` | Node 26/npm für `npm ci` und Playwright-Browserinstallation |
| `.github/workflows/staging-ci.yml:185` | `uses: actions/upload-artifact@v7` | Coverage-Report hochladen |
| `.github/workflows/staging-ci.yml:193` | `uses: actions/upload-artifact@v7` | reguläre Testergebnisse hochladen |
| `.github/workflows/staging-ci.yml:203` | `uses: actions/upload-artifact@v7` | E2E-Testergebnisse hochladen |
| `.github/workflows/staging-ci.yml:214` | `uses: actions/upload-artifact@v7` | Playwright-Traces hochladen |
| `.github/workflows/staging-ci.yml:233` | `uses: actions/checkout@v7` | Checkout im Job `version` |
| `.github/workflows/staging-ci.yml:239` | `uses: actions/setup-node@v7` | Node/npm für semantic-release-Dry-Run |
| `.github/workflows/staging-ci.yml:326` | `uses: actions/checkout@v7` | Checkout im Job `prerelease` |
| `.github/workflows/staging-ci.yml:333` | `uses: actions/setup-node@v7` | Node für Update-Manifest-Generierung |
| `.github/workflows/staging-to-main-promotion.yml:34` | `uses: actions/checkout@v7` | Checkout für Promotion-Diff/PR-Erzeugung |
| `.github/workflows/sync-staging-with-main.yml:32` | `uses: actions/checkout@v7` | Checkout für Backmerge-Diff/PR-Erzeugung |

## Lokale `uses:`-Fundstellen

Lokale Composite Actions werden ohne externe Versionsreferenz eingebunden:

| Datei:Zeile | aktuelle Umsetzung | zugehörige Funktion |
|---|---|---|
| `.github/workflows/pr-staging-ci.yml:95` | `uses: ./.github/actions/security-scan` | NuGet-Security-Gate in der PR-CI |
| `.github/workflows/security-scan.yml:38` | `uses: ./.github/actions/security-scan` | NuGet-Security-Gate im Wochenscan |
| `.github/workflows/staging-ci.yml:88` | `uses: ./.github/actions/security-scan` | NuGet-Security-Gate in der Staging-CI |
| `.github/workflows/release.yml:118` | `uses: ./.github/actions/build-and-package` | Release-Packaging |
| `.github/workflows/staging-ci.yml:356` | `uses: ./.github/actions/build-and-package` | Prerelease-Packaging |

## Weitere projektweit relevante npm-/CI-Muster

- `npm ci` wird in `.github/workflows/pr-staging-ci.yml:134`, `.github/workflows/staging-ci.yml:124`, `.github/workflows/staging-ci.yml:245` und `.github/workflows/release.yml:45` ausgeführt.
- Der ad-hoc-Playwright-Bezug `npx playwright@1.64.1 install --with-deps` existiert genau zweimal: `.github/workflows/pr-staging-ci.yml:137` und `.github/workflows/staging-ci.yml:127`.
- `security-scan.yml` enthält aktuell kein npm-Setup und keinen npm-Scan.
- Die reine Existenz von `package-lock.json` in Unterverzeichnissen (`scripts/screenshots`, `scripts/stitch`) ist ein weiteres npm-Ökosystem-Muster, das von Root-`npm ci`/`npm audit` nicht erfasst wird; Details in [npm-playwright.md](npm-playwright.md).

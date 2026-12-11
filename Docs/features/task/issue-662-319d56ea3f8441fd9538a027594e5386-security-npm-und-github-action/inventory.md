# Bestandsaufnahme: npm- und GitHub-Actions-Ökosysteme im Security-Gate (Issue #662)

## 1. Ziel und Einordnung

Diese Bestandsaufnahme analysiert den aktuellen CI-/Abhängigkeitsbestand für die Anforderung, das bislang NuGet-zentrische Security-Gate um ein npm-Audit-Gate im wöchentlichen Workflow zu erweitern, den Playwright-Bezug in `package.json`/`package-lock.json` zu überführen und externe GitHub-Actions-Referenzen auf Commit-SHA-Pinning umzustellen.

Untersuchter Stand:

- Branch: `task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action`
- Commit: `527aaaf781d61a88420700bb7c82b80b93d5a912` („Backmerge from main to staging (#647)", 2026-12-06 07:38:28 +0100)
- Analyse-/Testzeitraum: 2026-12-11 ca. 06:00-06:35 +0100
- Arbeitsbaum: keine Produktcode-, Workflow- oder npm-Manifeständerungen; nur Lifecycle-Artefakte in diesem Feature-Verzeichnis sind untracked.

Die übersetzte Anforderung steht in [requirement.md](requirement.md). Diese Bestandsaufnahme trifft keine Implementierungsentscheidung und ändert keine produktiven Dateien.

## 2. Kurzfazit

1. **Das Security-Gate ist aktuell nur ein NuGet-Gate.** `.github/actions/security-scan/action.yml` führt ausschließlich `dotnet list package --vulnerable --include-transitive` aus. Der Wochenscan `security-scan.yml` enthält kein Node-Setup, kein `npm ci` und kein `npm audit`.
2. **Ein npm-Gate ab Severity `high` wäre auf dem Ist-Stand sofort rot.** `npm audit --audit-level=high` gegen die Root-`package-lock.json` endete mit Exit-Code 1 und 19 Befunden: 14 moderate, 3 high, 2 critical.
3. **Playwright wird in der CI ad hoc über `npx playwright@1.64.1` bezogen.** Es fehlt in der Root-`package.json` und Root-`package-lock.json`. Die .NET-E2E-Tests verwenden NuGet `Microsoft.Playwright` 1.65.1; ein separates Screenshot-Tooling nutzt npm `playwright` 1.62.0. Die drei Versionsstände sind uneinheitlich.
4. **Alle 33 externen `uses:`-Referenzen nutzen mutable Tags.** Es gibt keinen SHA-Pin. Die Referenzen konzentrieren sich auf vier Actions (`checkout`, `setup-dotnet`, `setup-node`, `upload-artifact`) in sechs Workflow-Dateien und zwei Composite Actions. Fünf weitere `uses:`-Vorkommen sind lokale Composite Actions.
5. **Dependabot ist für NuGet, npm und GitHub Actions bereits aktiv.** Die Konfiguration zielt wöchentlich auf `staging`. Externe Dependabot-Dokumentation und Dependabot-Core-Historie bestätigen grundsätzlich die Aktualisierung SHA-gepinnter Actions mit Tag-Kommentar.
6. **Die geforderte Referenzdatei aus PR #648 ist nicht Teil dieses Branches.** Sie wurde lesend aus `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` ausgewertet. PR #648 ist geschlossen, aber nicht gemergt.
7. **Die CI-Konvention `ci-target-schema.md` ist nicht auflösbar.** Mehrere Workflows und Scripts verweisen darauf, aber die Datei existiert weder im Repository noch in der lokalen Historie/dem lokalen Arbeitsbereich.
8. **Reguläre .NET-Tests, Integrationstests und Node-Release-Tests sind grün.** Die vollständige E2E-Suite wurde versucht, aber wegen ihrer seriellen, sehr langlaufenden Struktur nicht abgeschlossen; ein gezielter Playwright-Smoke-Test ist grün. Details und Lücken stehen in [inventory/tests.md](inventory/tests.md).

## 3. Befundmatrix zur Anforderung

| Anforderungsaspekt | Ist-Befund |
|---|---|
| npm-Gate nur im Wochenscan | Es existiert aktuell **kein** npm-Gate — weder im Wochenscan noch in PR-/Staging-CI. Die bestehende Composite Action wird zwar an drei Stellen verwendet, scannt aber nur NuGet. |
| Schwellwert `high` per `npm audit --audit-level=high` | Der direkte Baseline-Lauf ist technisch möglich und endet bereits jetzt mit Exit-Code 1. Es gibt noch keinen Workflow-Schritt, kein Scanlog-Artefakt und keine Auswertung/Ausnahme-Liste. |
| Playwright in `package.json` pinnen | Nicht umgesetzt: Root-Manifest/Lock enthalten kein Playwright. Workflows installieren Browser mit `npx playwright@1.64.1 install --with-deps` an zwei Stellen. |
| Alle externen Actions auf Commit-SHA pinnen | Nicht umgesetzt: 33 externe Verwendungen mit `@v6`/`@v7`; keine SHA-Referenz. |
| Dependabot soll kompatibel bleiben | Dependabot für `github-actions` ist bereits konfiguriert; externe Dokumentation bestätigt SHA-Pin-Updates mit Versionskommentar grundsätzlich. |
| Ausnahmemechanismus für npm-Advisories | Nicht vorhanden. `npm audit` selbst hat keine Ignore-Liste; eine JSON-Nachfilterung oder ein manuelles Verfahren müsste neu geschaffen und dokumentiert werden. |
| Dokumentation von Gate/Schwellwert/Ausnahmen/Actions-Umfang | Keine bestehende Betreiberdokumentation dazu in `Docs/maintenance/`. Die Referenz aus PR #648 benennt die Lücke, ist aber nicht im Branch verfügbar. |
| Keine GHSA-Prüfung von Actions | Entspricht dem Ist: Es gibt keinerlei Advisory-Scan der Actions. Die Anforderung beschränkt den Actions-Umfang bewusst auf Pinning. |

## 4. Verwendete Quellen und Befunde

- Lokale Repository-Dateien: `.github/workflows/`, `.github/actions/`, `.github/dependabot.yml`, `package.json`, `package-lock.json`, Testprojekte und CI-/Entwicklungsdokumentation.
- Ausgeführte Baseline-Kommandos und Testnachweise unter [inventory/test-results/](inventory/test-results/).
- Referenzreview `Docs/maintenance/architecture-security-review-2026-12.md` aus dem unmerged Branch `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` (Branch-Spitze `4bf73a5b47ccbd435cb5b94fd64a38e61534690a`, Blob `df528f34b6a4cfa67a3b87e213cd8a5f98aff3e9`).
- GitHub-/Dependabot-Dokumentation zu Action-Updates und Secure-Use-Guidance; Details in [inventory/dependabot.md](inventory/dependabot.md).

## 5. Betroffene Komponenten

| Komponente | Rolle im Ist |
|---|---|
| `.github/workflows/security-scan.yml` | Eigenständiger Wochenscan und manueller `workflow_dispatch`; aktuell nur NuGet. |
| `.github/actions/security-scan/action.yml` | Zentrale, nicht duplizierte NuGet-Scanlogik mit Textauswertung und Artefakt-Upload. |
| `.github/workflows/pr-staging-ci.yml` | PR-CI; nutzt die NuGet-Composite Action und installiert Playwright ad hoc. |
| `.github/workflows/staging-ci.yml` | Staging-CI; nutzt dieselbe NuGet-Composite Action und denselben ad-hoc-Playwright-Bezug. |
| `.github/workflows/release.yml` | Release-Workflow; nutzt npm/semantic-release und eine lokale Build-/Package-Action. |
| `.github/workflows/staging-to-main-promotion.yml`, `sync-staging-with-main.yml` | Reine Branch-/PR-Automatisierung mit je einer externen Checkout-Referenz. |
| `.github/workflows/monthly-architecture-security-review.yml`, `weekly-nuget-review.yml`, `yearly-compliance-review.yml`, `verify-pr-source.yml` | Workflow-Automatisierung ohne `uses:`-Referenzen. |
| `.github/actions/build-and-package/action.yml` | Lokale Packaging-Composite Action mit eigener externer `setup-dotnet`-Referenz. |
| `package.json` / `package-lock.json` | Root-npm-Manifest/Lock für die semantic-release-Kette; kein Playwright-Eintrag. |
| `scripts/screenshots/package*.json`, `scripts/stitch/package*.json` | Zwei separate npm-Abhängigkeitsbäume außerhalb der Root-Lock-Datei. |
| `.github/dependabot.yml` | Wöchentliche Update-Konfiguration für NuGet/npm/GitHub Actions gegen `staging`. |
| `FinanceManager.Tests.E2E` | .NET-/xUnit-E2E-Suite mit NuGet `Microsoft.Playwright`; Browserinstallation in CI über npm-CLI. |
| `Docs/maintenance/` | Vorhandener Betreiberdokumentationsordner ohne bestehende Security-Gate-Dokumentation. |

## 6. Ist-Architektur und Verhalten

### 6.1 Bestehender wöchentlicher Security-Scan

Aktueller Ablauf in `.github/workflows/security-scan.yml`:

1. Schedule montags 04:00 UTC oder manueller `workflow_dispatch`.
2. `actions/checkout@v7`.
3. `actions/setup-dotnet@v6` mit `10.0.x`.
4. `dotnet restore` ohne expliziten Solutionsparameter (Zeile 34).
5. Lokale Composite Action `./.github/actions/security-scan` mit `solution-path: FinanceManager.sln` und Artefaktname `vulnerable-packages-scan`.

Die Composite Action führt den NuGet-Scan aus, schreibt `vulnerable-packages-scan.log` und scheitert bei bestimmten englischen Textmarkern. Das Log wird mit `actions/upload-artifact@v7` auch im Fehlerfall hochgeladen. Es gibt keinen npm-/Node-Schritt.

Details: [inventory/security-scan.md](inventory/security-scan.md).

### 6.2 Einbindung in PR- und Staging-CI

`pr-staging-ci.yml` und `staging-ci.yml` rufen dieselbe Composite Action als Gate 2 in ihren `static-checks`-Jobs auf. Dadurch existiert die NuGet-Scanlogik nur einmal. Da die Anforderung das npm-Gate ausdrücklich nur im Wochenscan vorsieht, ist diese geteilte Composite Action eine zentrale strukturelle Stelle: Eine Änderung dort kann sich unbeabsichtigt auf PR-/Staging-CI auswirken, wenn sie nicht optional gestaltet wird.

### 6.3 npm-/Playwright-Ablauf in der CI

In PR- und Staging-CI richtet der spätere `build-and-test`-Job Node 26 ein, führt `npm ci` aus und installiert Browser anschließend mit `npx playwright@1.64.1 install --with-deps`. Die Version ist zwar im Kommando exakt genannt, die CLI wird aber weiterhin ad hoc über `npx` und damit außerhalb der Root-Lock-Datei mit deren repositoryseitiger Integritäts-/Konsistenzprüfung bezogen. Die eigentlichen E2E-Tests sind .NET-Tests und verwenden `Microsoft.Playwright` 1.65.1 aus NuGet.

Details: [inventory/npm-playwright.md](inventory/npm-playwright.md).

### 6.4 Actions-Referenzierung

Externe Action-Versionen werden über mutable Major-Tags referenziert. Weil dieselben vier Actions in mehreren Workflows wiederkehren, ist das eine projektweite CI-Konvention und keine isolierte Stelle. Die vollständige, positionsgenaue Liste steht in [inventory/github-actions.md](inventory/github-actions.md) und der Querschnittsbewertung in [inventory/querschnitt.md](inventory/querschnitt.md).

## 7. Daten-, Konfigurations- und Abhängigkeitsbestand

### 7.1 npm

- Root-`package.json` enthält fünf exakt gepinnte devDependencies der semantic-release-Kette und die Engine `node >=26.13`.
- Root-`package-lock.json` ist lockfileVersion 3 mit 463 `packages`-Einträgen inklusive Root.
- Das Root-Lockfile enthält transitive Pakete mit aktuellen high/critical-Auditbefunden, insbesondere `cross-spawn` 7.0.6, `handlebars` 4.7.9 und `undici` 7.28.0.
- Zwei nested npm-Bäume existieren zusätzlich, werden aber weder vom Root-Lockfile noch von der Dependabot-Konfiguration mit `directory: /` direkt als eigene Ziele erfasst.

### 7.2 NuGet

- Der direkte NuGet-Vulnerability-Scan zeigte zum Inventurzeitpunkt Befunde, obwohl der Prozess selbst Exit-Code 0 zurückgab. Das Verhalten der Composite Action beruht auf Textauswertung.
- Unter den Befunden sind high-Severity-Meldungen für `Microsoft.AspNetCore.Mvc.Core` 2.3.14, `Microsoft.Bcl.Cryptography` 10.0.2 und `Microsoft.Extensions.Validation` 10.0.13.
- Diese Befunde unterscheiden sich von der zeitlich älteren PR-#648-Referenz, die zum 2026-12-06 keine NuGet-CVE-Befunde meldete. Die Differenz ist zeit-/datenbankabhängig und wurde deshalb getrennt dokumentiert.

### 7.3 Dependabot

- NuGet, npm und GitHub Actions sind wöchentlich gegen `staging` konfiguriert.
- npm und GitHub Actions haben gruppierte minor/patch-Updates.
- NuGet hat mehrere Gruppen; `msTools.*` ist von der Third-Party-Gruppe ausgeschlossen.
- Es gibt keine nested npm-Directories für `scripts/screenshots` oder `scripts/stitch`.

Details: [inventory/dependabot.md](inventory/dependabot.md).

### 7.4 Dokumentation

- `Docs/maintenance/` existiert, enthält aber keine Dokumentation zum Security-Gate.
- `ci-target-schema.md` wird als Konventionsquelle zitiert, fehlt jedoch.
- Die Referenz aus PR #648 liefert den direkten fachlichen Befund E-1 und die Empfehlung M-9, ist aber nicht im Branch enthalten.

Details: [inventory/documentation.md](inventory/documentation.md).

## 8. Test- und Validierungszugang

Kurzüberblick; vollständige Befehle, Zeiten, Exit-Codes und Artefakte in [inventory/tests.md](inventory/tests.md):

| Bereich | Ergebnis |
|---|---|
| `dotnet restore FinanceManager.sln` | Exit-Code 0, mit NuGet-Sicherheitswarnungen |
| Build der drei Testprojekte (Debug, `--no-restore`) | erfolgreich, 0 Fehler, 27 Warnungen |
| `FinanceManager.Tests` | 3156/3156 bestanden |
| `FinanceManager.Tests.Integration` | 203/203 bestanden |
| `FinanceManager.Tests.E2E` | vollständige Suite nicht abgeschlossen; Discovery 261 Testfälle; Browser-Smoke-Test 1/1 bestanden |
| `npm run test:release-version` | 26/26 bestanden |
| Workflow-YAML-Syntax | 12/12 Dateien parsebar, aber nur Syntax-, keine Actions-Semantikprüfung |
| `npm audit --audit-level=high` | Exit-Code 1, 19 Befunde |
| NuGet-Vulnerability-Scan | Befunde vorhanden; direkter Befehl selbst Exit-Code 0 |

Validierungsgrenzen und mögliche Prüfwege für die spätere Implementierung stehen in [inventory/validation.md](inventory/validation.md).

## 9. Offene Punkte, Risiken und Annahmen

### 9.1 Offene fachliche/technische Punkte

1. **Platzierung der npm-Scanlogik:** Die Composite Action wird in drei Workflows genutzt. Wird sie erweitert, muss das npm-Gate optional bleiben; alternativ kann der Wochenscan eine eigene Logik erhalten. Beides hat Auswirkungen auf das beschriebene No-Duplication-Prinzip.
2. **Format der npm-Ausnahme-Liste:** Es existiert kein Format, keine Datei und keine Filterlogik. Ohne diese Entscheidung würde ein hartes Gate auf dem aktuellen Stand dauerhaft scheitern.
3. **Playwright-Version:** Die Anforderung nennt den bisherigen CI-Stand 1.64.1. Das .NET-Testprojekt nutzt bereits `Microsoft.Playwright` 1.65.1, das Screenshot-Tooling npm `playwright` 1.62.0. Ob exakt 1.64.1 oder eine harmonisierte Version gewählt wird, ist offen.
4. **Umfang des npm-Scans:** Die Anforderung zielt auf die Root-`package-lock.json`/semantic-release-Kette. Die nested Lockfiles in `scripts/screenshots` und `scripts/stitch` sind vorhanden, aber nicht eindeutig vom Scope erfasst.
5. **Dokumentationsziel:** `Docs/maintenance/` ist ein naheliegender vorhandener Ort, aber die Anforderung erwähnt auch das fehlende `ci-target-schema.md`. Die Referenzdatei aus PR #648 ist nicht verfügbar gemergt; Übernahme versus reine Referenzierung ist organisatorisch offen.
6. **Issue-Status:** Issue #662 ist auf GitHub geschlossen, obwohl die Aufgabe umgesetzt werden soll. Das blockiert die Bestandsaufnahme nicht, ist aber für die spätere Delivery/Traceability relevant.

### 9.2 Risiken

- **Sofort rotes npm-Gate:** Die Root-Lock-Datei hat aktuell high/critical-Befunde. Ein Gate ohne vorherige Bereinigung oder Ausnahmen blockiert den Wochenscan.
- **NuGet-Baseline ebenfalls nicht sauber:** Der aktuelle NuGet-Scan zeigt Befunde. Selbst ohne npm-Erweiterung kann das bestehende Gate in CI bereits scheitern, sofern die Textauswertung auf dem Runner greift.
- **Locale-abhängige Textauswertung:** Der NuGet-Scan prüft englische Textmarker; die lokale Ausgabe war deutsch. Das ist ein Robustheitsrisiko der bestehenden Composite Action.
- **Mutable Tags:** Die aufgelösten SHAs in dieser Inventory sind nur Momentaufnahmen. Bis zur Implementierung können sich die Major-Tags bereits bewegt haben.
- **Node-Versionsunterschied:** Lokal ist Node 24, die Root-Engine verlangt >=26.13 und CI installiert Node 26. Lokale npm-Validierungen können daher von CI abweichen.
- **Vollständige E2E-Suite nicht belegt:** Der Browserzugang ist per Smoke-Test grün, aber die Gesamtsuite bleibt wegen Laufzeit/Serialisierung eine Testlücke.
- **Workflow-Semantik lokal nicht vollständig prüfbar:** `actionlint` ist nicht verfügbar; PyYAML prüft nur Syntax.
- **Dependabot-Gruppenverhalten bei SHA-Kommentaren nicht empirisch belegt:** Die grundsätzliche Unterstützung ist dokumentiert, aber im Repository gibt es noch keinen konkreten SHA-gepinnten Dependabot-PR als Beobachtung.

### 9.3 Annahmen, die aus dem Bestand abgeleitet werden können

- Lokale Composite Actions (`uses: ./.github/actions/...`) benötigen kein SHA-Pinning, weil sie zum selben Repository-Checkout gehören; das Pinning betrifft externe Actions.
- Für den Browserinstallationsbefehl ist das npm-Paket `playwright` der passende Bezug, weil es die verwendete CLI bereitstellt. `@playwright/test` wird im vorhandenen .NET-E2E-Setup nicht verwendet.
- `npm audit` arbeitet auch ohne vorher installiertes `node_modules` gegen die Lock-Datei; der Baseline-Lauf bestätigt das.

## 10. Relevante Dateien

| Pfad | Relevanz |
|---|---|
| `.github/workflows/security-scan.yml` | Wochenscan, zentraler Änderungsort für das geforderte npm-Gate |
| `.github/actions/security-scan/action.yml` | bestehende NuGet-Scanlogik und Artefakt-Upload |
| `.github/workflows/pr-staging-ci.yml` | PR-CI; NuGet-Gate-Aufruf und ad-hoc-Playwright-Installation |
| `.github/workflows/staging-ci.yml` | Staging-CI; NuGet-Gate-Aufruf und ad-hoc-Playwright-Installation |
| `.github/workflows/release.yml` | Release-/semantic-release-Kontext der Root-npm-Abhängigkeiten |
| `.github/actions/build-and-package/action.yml` | lokale Packaging-Action mit eigener externer Action-Referenz |
| `.github/dependabot.yml` | Update-Konfiguration für NuGet/npm/GitHub Actions |
| `package.json` / `package-lock.json` | Root-npm-Manifest und Lockfile |
| `scripts/screenshots/package.json` / `scripts/screenshots/package-lock.json` | separater npm-Baum mit `playwright` 1.62.0 |
| `scripts/stitch/package.json` / `scripts/stitch/package-lock.json` | separater npm-Baum mit `@google/stitch-sdk` |
| `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` | NuGet-Bezug `Microsoft.Playwright` 1.65.1 |
| `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` | Start der .NET-Playwright-API und Browser-Fallback |
| `FinanceManager.Tests.E2E/Infrastructure/PlaywrightTestOptions.cs` | Browserkanal `msedge`, Trace-/Artifact-Umgebungsvariablen |
| `Docs/development.md` | dokumentierte Testzugänge und Entwicklungsvoraussetzungen |
| `Docs/maintenance/` | vorhandener Betreiberdokumentationsort |
| `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview:Docs/maintenance/architecture-security-review-2026-12.md` | externe Git-Evidenz für Befund E-1/Empfehlung M-9 |

## 11. Detailverzeichnis

- [inventory/github-actions.md](inventory/github-actions.md) — vollständige Action-/Workflow-Referenzen, Tag-Auflösung und Workflow-Übersicht.
- [inventory/security-scan.md](inventory/security-scan.md) — Composite Action, Einbindungen, Exit-/Artefaktverhalten und NuGet-Baseline.
- [inventory/npm-playwright.md](inventory/npm-playwright.md) — npm-Manifeste/Lockfiles, Auditbefund, Playwright-Versionen und tatsächliches Test-Setup.
- [inventory/dependabot.md](inventory/dependabot.md) — Dependabot-Bestand und Kompatibilität mit SHA-Pinning.
- [inventory/querschnitt.md](inventory/querschnitt.md) — projektweite Liste aller `uses:`-Fundstellen als Querschnittsanforderung.
- [inventory/documentation.md](inventory/documentation.md) — Dokumentationskonventionen, fehlendes CI-Zielschema und PR-#648-Referenz.
- [inventory/validation.md](inventory/validation.md) — verfügbare und fehlende lokale Validierungsmöglichkeiten.
- [inventory/tests.md](inventory/tests.md) — verpflichtender Testausgangszustand mit Zeitpunkt, Umgebung, Kommandos, Exit-Codes, TRX/Log-Nachweisen und Testlücken.
- [inventory/test-results/](inventory/test-results/) — Logs, Exit-Codes, Audit-JSON und TRX-Artefakte.

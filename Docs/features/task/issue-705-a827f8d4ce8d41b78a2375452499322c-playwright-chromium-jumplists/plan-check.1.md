# Planprüfung: `--disable-custom-jumplist` für alle Playwright-Chromium-Starts

**Status: Plan lückenhaft**

**Issue:** #705 · **Branch:** `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` · **Geprüft:** 2026-12-20
**Prüfumfang:** requirement.md, inventory.md + Detaildokumente, plan.md; unabhängige Stichproben im Code (repoweite Greps, csproj-Referenzen, package.json, CI-Workflows, Zeilenverifikation C1/C2/J3/J4/J7).

## Zusammenfassung

Der Plan ist in weiten Teilen exzellent: Die Querschnittsliste wurde stichprobenartig verifiziert und ist nachweislich vollständig, die Akzeptanzkriterien 1–5 sind grundsätzlich abgedeckt, der Fehlerbericht-Prozess (rot → grün → Nachweis) ist korrekt, und der CustomDestinations-Nachweis ist read-only konzipiert. Vier konkrete Lücken verhindern jedoch die Freigabe: (1) der geforderte direkte Unit-Test der C#-Fabrik ist mit den bestehenden Projektreferenzen nicht umsetzbar, (2) die Scan-Regel des C#-Guards ist als Regex nicht operationalisierbar wie beschrieben, (3) widersprüchliche Scan-Globs für den JS-Guard, (4) eine unbestätigte Scope-Entscheidung zur CI-Wirksamkeit des JS-Guards, die der Anwender treffen sollte.

## Verifizierte Stärken (mit eigener Prüfung belegt)

1. **Querschnittsliste ist vollständig.** Eigener repoweiter Grep nach `chromium\.launch|LaunchAsync|BrowserTypeLaunchOptions|LaunchPersistentContextAsync` über das gesamte Repository liefert exakt die 11 Dateien der Querschnittsliste (plus Dokumentationsdateien). Keine weiteren Startpunkte in `tools/`, `.githooks/`, `scripts/stitch/`. Eigener Grep nach `puppeteer|connectOverCDP|launchPersistentContext|LaunchPersistentContext` in `scripts/`, `tools/`, `FinanceManager.Tests.E2E/`: **kein Treffer** — die negative Aussage des Inventars ist korrekt.
2. **Zeilenangaben und Symbole stimmen.** Verifiziert: `PlaywrightWebAppFixture.cs` Z. 318–353 (`LaunchBrowserAsync`, Launchs Z. 340/348, gemeinsames `opts`-Objekt im Fallback Z. 347–348, Engine-Switch mit Firefox/WebKit Z. 325–331); `BlazorServerSyncPlaywrightTests.cs` Z. 184 (eigenständiger Launch nur mit `Headless = true` — Neubefund C2 korrekt); `generate-screenshots.js` Z. 22 und `mcp-granular-shots.js` Z. 55 (beide mit den zwei eigenen Args — Merge-Pflicht korrekt); `cssom-gate.js` Z. 117/119 (msedge-Fallback dupliziert).
3. **npm-Script-Aufzählung korrekt erkannt.** Root-`package.json` `test:release-version` zählt explizit nur 4 der 8 vorhandenen `.test.mjs`-Dateien auf (`resolve-release-version`, `generate-update-manifest`, `audit-npm-security`, `workflow-security`); die Aufnahme des neuen Guards ist tatsächlich Pflicht (Schritt 1.3).
4. **Ablageorte regelkonform.** `scripts/screenshots/lib/` existiert mit `app-harness.js` (eigenes `ls` verifiziert); `browser-launch.js` (kebab-case) und `browser-launch.test.mjs` beim Skript entsprechen der AGENTS.md-Konvention „Skripte und Skripttests". `FinanceManager.Tests/Architecture/` für den C#-Guard entspricht „Querschnittsguards". Kein Widerspruch zu AGENTS.md; Backup-/Persistenz-, UI-Ressourcen- und EnumCoverage-Regeln sind zutreffend als nicht betroffen deklariert.
5. **Akzeptanzszenarien vollständig.** Happy Path vom Auslöser (E2E-Test/Skript) bis zur Wirkung (keine neue Datei) in AS1; Channel-Fallback in Scope-Tabelle und Schritt 2/3 explizit; Nicht-Chromium-Engines engine-selektiv behandelt (zutreffend, da C1/J7/J9 auch Firefox/WebKit starten — verifiziert); Windows-CustomDestinations-Nachweis mit positivem Kalibrator (Kontrolllauf ohne Schalter) ist methodisch sauber und löst/verändert keine Benutzerdateien.
6. **Fehlerbericht-Prozess korrekt.** Schritt 1 schreibt zuerst fehlschlagende Guards (dokumentierte Reproduktion), dann erst den Fix; AS3 verlangt zusätzlich eine Mutationsprobe — übererfüllt die Anforderung.

## Lücken und erforderliche Korrekturen

### L1 — Direkter Unit-Test der C#-Fabrik ist ohne neue Projektreferenz nicht möglich (blockierend für Schritt 1.1)

Schritt 1.1 fordert eine „Verhaltens-nahe Assertion: die zentrale Fabrik-Methode liefert für Chromium ein Args-Array mit dem Schalter […] (direkter Unit-Test der Fabrik)". Die Fabrik soll jedoch in `FinanceManager.Tests.E2E/Infrastructure/` liegen, der Guard-Test in `FinanceManager.Tests`. **Beleg:** `FinanceManager.Tests/FinanceManager.Tests.csproj` referenziert nur `FinanceManager.Application`, `FinanceManager.Infrastructure`, `FinanceManager.Domain`, `FinanceManager.Web`, `FinanceManager.Shared` — **keine** Referenz auf `FinanceManager.Tests.E2E` (eigene Prüfung der csproj). Eine Referenz von einem Testprojekt auf ein anderes Testprojekt wäre zudem ein unüblicher, architekturprüfungswürdiger Eingriff, den der Plan nicht erwähnt.

**Korrektur:** Eine der drei Optionen im Plan festlegen: (a) Fabrik-Unit-Test im E2E-Projekt selbst ansiedeln (`FinanceManager.Tests.E2E` hat eigenes `Microsoft.NET.Test.Sdk`, csproj verifiziert — xunit dort vorhanden), der Scan-Guard bleibt in `FinanceManager.Tests`; (b) Fabrik als internen Typ mit `InternalsVisibleTo` bzw. neue Projektreferenz — begründungspflichtig; (c) auf den direkten Fabrik-Test verzichten und stattdessen den Scan-Guard inhaltlich verstärken (Fabrikdatei muss den String `--disable-custom-jumplist` enthalten). Option (a) liegt nahe, ist aber zu entscheiden und in Schritt 1/2 konkret zu verorten.

### L2 — C#-Scan-Regel ist als Dateiscan nicht operationalisierbar wie beschrieben (blockierend für AK3/C#)

Schritt 1.1 operationalisiert: „`LaunchAsync(` darf in E2E-Code nur mit einem Optionsobjekt erfolgen, das aus der zentralen Fabrik stammt". Ein Regex-/Textscan kann **keinen Datenfluss** prüfen — ob das übergebene Optionsobjekt aus der Fabrik stammt, ist statisch per Dateimuster nicht entscheidbar. Nach dem Plan-Schritt 2.2/2.3 rufen die Fixtures weiterhin selbst `browserType.LaunchAsync(opts)` auf; ein Scan, der `LaunchAsync(` außerhalb der Fabrik ablehnt, würde dann die legitimen Fixtures selbst rot werden lassen (Zirkularität), ein Scan, der sie erlaubt, ist zahnlos.

**Korrektur:** Die Fabrik so umbauen, dass sie den **Launch selbst** durchführt (z. B. `BrowserLaunchHelper.LaunchAsync(playwright, engine, options)` als einzige Stelle mit `LaunchAsync(` inklusive Channel-/Fallback-Logik); der Scan lehnt dann `LaunchAsync(` in allen anderen `*.cs` unter `FinanceManager.Tests.E2E/` ab — das ist eine echte, implementierbare Scan-Regel und zentralisiert den Fallback gleich mit. Alternativ eine Whitelist der zwei Fixture-Dateien dokumentieren (schwächer). Der Plan muss die konkrete Scan-Regel samt Erlaubnisliste festlegen.

### L3 — Widersprüchliche Scan-Globs für den JS-Guard

Schritt 1.2 scannt „alle `scripts/screenshots/**/*.js` außerhalb von `lib/browser-launch.js`"; die Risiko-Mitigation (plan.md Z. 137) sagt dagegen „JS-Guard über ganz `scripts/` (nicht nur `scripts/screenshots/`)". Beides steht unvermittelt nebeneinander.

**Korrektur:** Auf **ganz `scripts/`** festlegen (mit Ausnahme `lib/browser-launch.js` und des Test-/Modulfiles selbst) — das erfasst künftige Bereiche wie `scripts/stitch/` und ist die im Risikoabschnitt bereits begründete Variante; Schritt 1.2 entsprechend angleichen. Hinweis: Der Guard muss `.cjs`/`.mjs` neben `.js` mit abdecken, da `scripts/` auch `.mjs`- und `.cjs`-Dateien enthält (z. B. `verify-release-version.cjs`, `scripts/stitch/*.mjs`) — das benennt der Plan gar nicht.

### L4 — CI-Wirkungslosigkeit des JS-Guards ist eine unbestätigte Scope-Entscheidung (Anwenderentscheidung nötig)

Eigene Prüfung bestätigt den Inventory-Befund verschärft: **kein** Workflow unter `.github/workflows/` enthält `node --test`, `npm test` oder `npm run test` (Grep ohne Treffer); zugleich laufen .NET-Tests sehr wohl in CI (`pr-staging-ci.yml`, `staging-ci.yml`, `release.yml` enthalten `dotnet test`). Damit gilt: Der C#-Guard wird in CI wirksam, der JS-Guard **niemals** — er schützt nur dort, wo Entwickler das npm-Script freiwillig lokal ausführen. Genau die JS-Skripte sind aber der Hauptverursacher des gemeldeten Problems (9 von 11 Startpunkten). AK3 („verhindert Regressionen") ist für JS damit nur auf dem Papier erfüllt. Der Plan deklariert den Workflow-Ausbau eigenständig als „scope-fremd" (Schritt 6) — das ist eine inhaltliche Scope-Entscheidung, die weder in der Anforderung steht noch vom Anwender bestätigt wurde.

**Korrektur:** Dem Anwender vor Implementierung zur Entscheidung vorlegen: (a) minimale CI-Einbindung des `test:release-version`-Scripts (ein zusätzlicher Schritt in einem bestehenden Workflow, vermutlich < 10 Zeilen YAML) in den Scope aufnehmen, oder (b) bewusst nur lokaler Schutz mit dokumentiertem Folge-Issue — dann ist AK3 für JS eingeschränkt und das im Abnahmeprotokoll transparent zu machen. Diese Entscheidung nicht eigenmächtig im Plan vorwegnehmen.

## Kleinere Anmerkungen (nicht blockierend)

- Schritt 5.3 („Nachher-Snapshot zurücksetzen") ist missverständlich formuliert — gemeint ist eine neue Baseline-Inventur, kein Zurücksetzen von Dateien; bei der Implementierung präzisieren, um nicht versehentlich doch schreibend zu wirken.
- Der C#-Guard-Glob über `FinanceManager.Tests.E2E` erfasst zukünftige Launchs in anderen Projekten (z. B. `tools/`) nicht. Da repoweit nur das E2E-Projekt Playwright nutzt (verifiziert), ist das vertretbar, sollte aber als dokumentierter Residualbereich im Guard selbst stehen (Muster: `RazorRootAbsolutePathTests` dokumentiert seine Residualbereiche vorbildlich).
- Versionsdrift playwright 1.62.0 (`scripts/screenshots/package.json`) vs. 1.66.0 (Root): korrekt als nicht-scope dokumentiert.

## Bewertung je Prüffrage

| Prüffrage | Ergebnis |
|---|---|
| Jedes Akzeptanzkriterium nachvollziehbar abgedeckt? | AK1/AK2/AK4/AK5: ja. AK3: konzeptionell ja, aber C#-Guard-Operationalisierung (L2) und JS-CI-Wirksamkeit (L4) ungeklärt |
| Akzeptanzszenarien vollständig (Happy Path, Fallback, Nicht-Chromium, Windows-Nachweis)? | Ja — AS1–AS5 inhaltlich vollständig und mit korrekter no-UI-Begründung |
| Fehlerbericht-Prozess (erst fehlschlagender Test, dann Fix)? | Ja, korrekt umgesetzt |
| Querschnittsliste/Guard-Globs repoweit ausreichend? | Liste: ja (eigenverifiziert). Globs: nein — Widerspruch und fehlende `.mjs`/`.cjs`-Abdeckung (L3), C#-Scan-Regel nicht implementierbar (L2) |
| Dateipfade/Symbole/Strukturregeln korrekt? | Ja, stichprobenartig verifiziert; kein AGENTS.md-Widerspruch |
| Testbefehle realistisch? | Teilweise — `dotnet test` und `node --test` realistisch, aber Fabrik-Unit-Test ohne Projektreferenz nicht möglich (L1); CustomDestinations-Nachweis sauber read-only |
| Unbestätigte Scope-Ausschlüsse/versteckte Annahmen? | Ja — CI-Einbindung des JS-Guards eigenmächtig ausgeschlossen (L4); Anwenderentscheidung erforderlich |

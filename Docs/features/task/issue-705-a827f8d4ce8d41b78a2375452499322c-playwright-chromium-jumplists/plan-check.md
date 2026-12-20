Status: Plan vollständig

# Planprüfung (4. Runde): `--disable-custom-jumplist` für alle Playwright-Chromium-Starts

**Issue:** #705 · **Branch:** `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` · **Geprüft:** 2026-12-20  
**Prüfumfang:** `requirement.md`, `inventory.md` mit den Detaildokumenten `inventory/querschnitt.md`, `inventory/playwright-konfiguration.md`, `inventory/test-infrastruktur.md`, die aktuelle `plan.md` sowie `plan-check.1.md` bis `plan-check.3.md`. Die Tatsachenannahmen wurden unabhängig an Quellcode, csproj-Dateien, package-Dateien, Workflows und repoweiten Suchläufen verifiziert.

## Eigenverifikation des Ist-Stands

| ID | Suchraum / Muster | Ergebnis |
|---|---|---|
| S1 | Code-Scan über `*.cs`, `*.js`, `*.mjs`, `*.cjs`, `*.ps1`, `*.psm1`, `*.sh`, `*.py`, `*.ts`, `*.tsx`, `*.razor`, jeweils ohne `.git/`, `bin/`, `obj/`, `node_modules/`; Muster `chromium\.launch` | 12 Vorkommen in genau den 9 JS-Dateien der Querschnittsliste: `csp-visual-baseline.js:171/173`, `csp-visual-evidence.js:65/67`, `cssom-gate.js:117/119`, `fm-verify-iter5.js:39`, `generate-inventory.js:544`, `generate-screenshots.js:22`, `mcp-granular-shots.js:55`, `probe-circuit-auth.js:9`, `render-proposals.js:27` |
| S2 | gleicher Suchraum; Muster `LaunchAsync\(` | 3 Vorkommen in genau den beiden C#-Dateien der Querschnittsliste: `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs:340/348`, `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs:184` |
| S3 | gleicher Suchraum; Muster `LaunchPersistentContext` und `launchPersistentContext` | kein Treffer |
| S4 | gleicher Suchraum; Muster `puppeteer` (case-insensitiv) und `connectOverCDP` | kein Treffer |

Damit ist die Querschnittsliste in `plan.md:45-61` bezüglich der betroffenen Dateien und Zeilen vollständig; die unterschiedliche Zählweise von Launch-Ausdrücken und Startpunkten ist unten als redaktioneller Hinweis aufgeführt, aber nicht implementierungsrelevant.

## Verifikation der geschlossenen Vorprüfbefunde

| Befund | Ergebnis der Nachprüfung |
|---|---|
| **K1 — C#-Persistent-Context fehlte in Regel A** | **Geschlossen.** Regel A erfasst jetzt beide Literale `LaunchAsync(` und `LaunchPersistentContextAsync(` mit unveränderter Ein-Datei-Whitelist (`plan.md:70`). Die Erweiterung ist konsistent in AS3 (`plan.md:34`), Schritt 2.1 (`plan.md:92`) und der Teststrategie (`plan.md:148`) nachgezogen. Die Zeichenkettenlogik stimmt: `LaunchPersistentContextAsync(` enthält `LaunchAsync(` nicht und muss daher separat erfasst werden; umgekehrt enthält `chromium.launchPersistentContext` das JS-Literal `chromium.launch` und wird dort bereits abgedeckt (`plan.md:75`). Dass aktuell kein Persistent-Context-Aufruf existiert, ist durch S3 belegt. |
| **N1 — Teilstring-Selbstkollision des C#-Helfers** | **Geschlossen.** Die Helfer-Methode heißt verbindlich `LaunchBrowserAsync` (`plan.md:93`). `BrowserLaunchHelper.LaunchBrowserAsync(` enthält weder `LaunchAsync(` noch `LaunchPersistentContextAsync(` als zusammenhängenden Teilstring, weil auf `Launch` jeweils `Browser` folgt. Die Regel bleibt dadurch ein reiner Literalscan. |
| **N2 — falsch-positive `node_modules`-Treffer** | **Geschlossen.** Der JS-Scan schließt `node_modules/`, `.git/`, `bin/` und `obj/` verbindlich aus (`plan.md:74`); der C#-Scan schließt `bin/` und `obj/` aus (`plan.md:69`). Die Notwendigkeit ist real: `scripts/screenshots/package.json:5-9` deklariert eigene Abhängigkeiten und `scripts/screenshots/package-lock.json` existiert. |
| **N3 — unklares JS-Scanmuster** | **Geschlossen.** Das verbindliche Muster ist nur das Literal `chromium.launch` (`plan.md:75`). Die legitimen Nicht-Chromium-Aufrufe sind tatsächlich `firefox.launch` und `webkit.launch` (`scripts/screenshots/cssom-gate.js:123/126`, `scripts/screenshots/csp-visual-baseline.js:177/180`) und enthalten dieses Literal nicht. Die Alias-Umgehung ist bewusst als Residualbereich dokumentiert (`plan.md:76`) und wird hier nicht erneut als Lücke gewertet. |
| **L1 — verhaltensnahe Tests ohne neue Projektreferenz** | **Geschlossen.** `FinanceManager.Tests.E2E.csproj:16-20` enthält eigenes `Microsoft.NET.Test.Sdk`, `xunit.v3` und Runner; `BrowserLaunchHelperTests` kann daher im E2E-Projekt selbst liegen (`plan.md:96-100`). `FinanceManager.Tests.csproj:43-49` referenziert das E2E-Projekt zutreffend nicht, und der Plan führt keine solche Referenz ein. |
| **L2 — zirkulärer/datenflussabhängiger C#-Scan** | **Geschlossen.** Der Helfer kapselt Optionserzeugung und Launch inklusive Fallback (`plan.md:90-94`). Danach ist die Exklusivitätsregel eine echte Datei-Exklusivitätsregel ohne Datenflussannahmen. |
| **L3 — widersprüchliche JS-Scan-Globs** | **Geschlossen.** Der Scan ist einheitlich auf `scripts/**/*.js`, `scripts/**/*.mjs` und `scripts/**/*.cjs` festgelegt, mit exakt zwei Whitelist-Dateien (`plan.md:73-78`). |
| **L4 — CI-Wirksamkeit des JS-Guards** | **Geschlossen.** Der Plan verankert `npm run test:release-version` in beiden bestehenden `build & test`-Jobs (`plan.md:80-85`). Die Vorbedingungen sind verifiziert: `pr-staging-ci.yml:132-142` und `staging-ci.yml:119-129` enthalten jeweils `Setup Node.js` und `npm ci`; beide Jobs laufen auf `windows-latest` (`pr-staging-ci.yml:116`, `staging-ci.yml:105`). |

## Prüfung der Scan-Regeln in ihrer endgültigen Form

### C#-Guard

Die Regeln in `plan.md:69-72` sind implementierbar:

- der Scanraum ist konkret (`*.cs` unter `FinanceManager.Tests.E2E/`),
- generierte Ausgaben sind ausgeschlossen (`bin/`, `obj/`),
- die Whitelist ist genau eine Datei (`Infrastructure/BrowserLaunchHelper.cs`),
- die beiden verbotenen Literale sind exakt benannt,
- die Inhaltsregel auf `--disable-custom-jumplist` ist ebenfalls ein einfacher Literaltest.

Nach dem geplanten Fix ist die Regel erfüllbar: Die Ist-Treffer aus S2 liegen nur in den beiden Fixtures, die beide auf den Helfer umgestellt werden (`plan.md:101-102`), und der Helfer selbst ist die einzige whitelistingete Datei. Eine unvermeidbare Teilstring-Selbstkollision existiert nicht. Der dokumentierte Residualbereich für Browser-Starts außerhalb des E2E-Projekts (`plan.md:72`) ist angesichts S1/S2 aktuell sachlich zutreffend und bewusst entschieden.

### JS-Guard

Die Regeln in `plan.md:73-78` sind ebenfalls implementierbar:

- der Scanraum umfasst ganz `scripts/` und alle drei relevanten Erweiterungen,
- die Ausschlüsse verhindern die realen `node_modules`-Falsch-Positive,
- die Whitelist ist auf das Zentralmodul und den sich selbst scannenden Guard begrenzt,
- das Literal trifft Chromium inklusive `launchPersistentContext`/`launchServer`-Präfixformen, aber nicht die belegten Firefox-/WebKit-Aufrufe,
- die Inhaltsregel prüft das Zentralmodul auf `--disable-custom-jumplist`.

Die verbleibende Alias-Umgehung ist ausdrücklich als Residualbereich deklariert (`plan.md:76`) und entspricht dem Vorbild des bestehenden Architektur-Guards; sie ist keine neue offene Lücke.

## Abdeckung der Akzeptanzkriterien und des Fehlerbericht-Prozesses

| Akzeptanzkriterium aus `requirement.md:50-56` | Abdeckung im Plan |
|---|---|
| **AK1:** jeder Chromium-Start verwendet den Schalter | Alle durch S1/S2 verifizierten Startdateien sind in der Querschnittsliste enthalten (`plan.md:45-61`) und werden entweder auf den C#-Helfer (`plan.md:101-102`) oder das zentrale JS-Modul (`plan.md:113-116`) umgestellt. |
| **AK2:** zentrale Konfiguration je Technologie | C#: `BrowserLaunchHelper` als einzige Launch-Komponente (`plan.md:29`, `88-103`). JS: `scripts/screenshots/lib/browser-launch.js` mit Basis-Args und Merge-Funktion (`plan.md:30`, `107-117`). |
| **AK3:** Regressionsschutz | Zwei konkret spezifizierte Scan-Guards plus verhaltensnahe Helfer-Tests, Mutationsprobe und CI-Ausführung (`plan.md:32-35`, `67-86`, `122-125`, `147-151`). |
| **AK4:** repräsentativer Chromium-Lauf | Verbindlich ein E2E-Lauf und ein reales Screenshot-/Diagnoseskript (`plan.md:37-39`, `122-124`); ein rein statischer Nachweis ist ausdrücklich nicht ausreichend (`plan.md:43`). |
| **AK5:** keine neue Windows-`CustomDestinations`-Datei | Read-only-Vorher/Nachher-Differenz mit neuer Baseline und optionalem positivem Kalibrator ohne Schalter (`plan.md:127-135`). Bestehende Benutzerdateien werden nicht verändert; das entspricht dem Out-of-scope in `requirement.md:63-67`. |

Der Fehlerbericht-Prozess ist korrekt: Schritt 1 schreibt zuerst fehlschlagende Guards als dokumentierte Reproduktion (`plan.md:65-86`), erst danach folgen C#- und JS-Fix (`plan.md:88-118`), anschließend funktionale Verifikation und Windows-Wirkungsnachweis (`plan.md:120-135`).

## CI-, Projekt-, Package- und Implementierungshinweise

- **CI-Annahmen korrekt:** Die genannten Node-/npm-Schritte existieren in beiden Zielworkflows (`pr-staging-ci.yml:132-142`, `staging-ci.yml:119-129`). Der geplante einzelne Run-Schritt ist tatsächlich ein minimaler Eingriff und kein Workflow-Umbau.
- **package.json-Annahme korrekt:** `package.json:7-10` zählt im Script `test:release-version` vier Testdateien explizit auf; die Pflicht zur Ergänzung des neuen Guards ist real.
- **Projektannahmen korrekt:** `FinanceManager.Tests.E2E.csproj:16-20` bestätigt eigene Testinfrastruktur; `FinanceManager.Tests.csproj:43-49` bestätigt das Fehlen einer E2E-Projektreferenz.
- **XML-Doku-Hinweis korrekt:** `FinanceManager.Tests.E2E.csproj:37-43` setzt `CS1591` in `WarningsAsErrors`; der Plan verlangt XML-Dokumentation für Helfer und Helfer-Tests (`plan.md:95`). Ergänzend gilt dieselbe Warnstufe auch für `FinanceManager.Tests` (`FinanceManager.Tests.csproj:60-65`). Das ist keine Planlücke, weil der Architektur-Guard ohnehin einen dokumentierten XML-Residualbereich erhalten soll (`plan.md:72`); bei der Implementierung müssen lediglich auch die öffentlichen Testmethoden des Guards dokumentiert werden.
- **Lazy-require-Hinweis korrekt:** `require('playwright')` innerhalb der Launch-Funktion statt top-level (`plan.md:111`) hält den Merge-/Scan-Test unabhängig davon, ob der nested Screenshot-Baum installiert ist. Die zwei relevanten npm-Bäume sind belegt: Root-`playwright` 1.66.0 (`package.json:16`) und Screenshot-`playwright` 1.62.0 (`scripts/screenshots/package.json:6`). Die Versionsdrift wird zutreffend nicht im Scope geändert (`plan.md:16`).
- **Keine neuen Drittabhängigkeiten:** Der Plan nutzt vorhandene Playwright- und Testinfrastruktur (`plan.md:167-169`).

## AGENTS.md und Scope

- Die Ablage des Querschnitts-Guards unter `FinanceManager.Tests/Architecture/` folgt der Regel für Querschnittsguards (`AGENTS.md:65`).
- Die E2E-Testklasse liegt unter `FinanceManager.Tests.E2E/Tests/Infrastructure/`; Browser-Start/Helfercode ist hier als Host-/Fixture-Infrastruktur eingeordnet, wofür `AGENTS.md:66` `Infrastructure/` vorsieht. Diese Einordnung wurde bereits in `plan-check.3.md` geprüft und ist konsistent zur bestehenden Fixture-Struktur.
- Das JS-Modul `scripts/screenshots/lib/browser-launch.js` und der Test `browser-launch.test.mjs` folgen dem etablierten Skriptbereich; `lib/app-harness.js` belegt den vorhandenen Gemeinsam-Modulort (`scripts/screenshots/lib/app-harness.js:1-5`) und die kebab-case-Benennung passt zu `AGENTS.md:67`.
- Backup-/Persistenz-, UI-/resx- und Enum-Regeln sind zutreffend als nicht betroffen deklariert (`plan.md:139`).
- Die CI-Einbindung ist nicht mehr implizit ausgeschlossen, sondern transparent als Teil des Regressionsschutzes entschieden (`plan.md:15`, `80-85`, `180`). Die offenen Fragen der Anforderung sind beantwortet (`plan.md:171-185`). Eine unentschiedene Scope-Frage ist nicht erkennbar.

## Nicht statuswirksame Präzisierungen

1. **J6 ist faktisch nicht „headed“ per Playwright-Default.** `scripts/screenshots/fm-verify-iter5.js:39` ruft `chromium.launch()` ohne Optionen auf. In Playwright 1.62.0 gilt `headless = true` als Default (`packages/playwright-core/src/server/browserType.ts`, v1.62.0, Zeilen 300-302; die Inspector-Ausnahme ändert das nur im Debug-Modus). Die Formulierung „headed-Default beibehalten“ in `plan.md:115` sollte redaktionell zu „das bestehende implizite Playwright-Defaultverhalten beibehalten, nur Args ergänzen“ präzisiert werden. Nicht statuswirksam ist das, weil die operative Vorgabe in derselben Zeile eindeutig „nur Args ergänzen“ lautet und keine explizite `headless:false`-Umstellung verlangt.
2. **Zählweise der JS-Launch-Ausdrücke ist redaktionell inkonsistent.** `inventory.md:30` spricht von 10 direkten `chromium.launch(...)`-Aufrufen; der eigene Scan S1 findet 12 textuelle Vorkommen in denselben 9 Dateien, weil die drei Fallback-Skripte jeweils zwei Aufrufe enthalten. Die Querschnittsliste nennt alle betroffenen Dateien und Zeilen, daher entsteht keine Abdeckungslücke.
3. **Fallback-Test ohne Scan-Kollision implementieren.** Würde `BrowserLaunchHelperTests` einen Fake von `IBrowserType` mit einer Methode `LaunchAsync(` implementieren, läge das verbotene Literal erneut außerhalb des whitelistingeten Helfers. Der Plan verlangt aber bereits reine Options-Inspektion ohne Browser-Start (`plan.md:96-100`); dafür sollte die Fallback-Optionserzeugung als reine interne Seam getestet werden. Das ist eine Implementierungspräzisierung, keine zusätzliche Plananforderung.
4. **Dateiverweis im Überarbeitungsvermerk.** `plan.md:3` und `plan.md:173` verweisen auf „die aktuelle `plan-check.md`“; gemeint ist erkennbar `plan-check.3.md`. Redaktionell, ohne Einfluss auf Umsetzbarkeit oder Abdeckung.

## Ergebnis

Der Plan ist vollständig, intern konsistent und implementierbar. K1 ist geschlossen; die Scan-Regeln haben konkret implementierbare Muster, sinnvolle Whitelists/Exklusionen und keine unauflösbaren Teilstring-Selbstkollisionen. Alle fünf Akzeptanzkriterien, der Fehlerbericht-Prozess, die CI-Verankerung, die Projekt-/Package-Annahmen sowie die lazy-require- und XML-Doku-Hinweise sind abgedeckt bzw. verifiziert. Es bestehen keine unentschiedenen Scope-Fragen und kein Widerspruch zu den einschlägigen Ablage- und Prozessregeln in `AGENTS.md`.

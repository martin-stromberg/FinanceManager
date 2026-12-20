# Umsetzungsplan: `--disable-custom-jumplist` für alle Playwright-Chromium-Starts erzwingen

**Issue:** #705 · **Branch:** `task/issue-705-a827f8d4ce8d41b78a2375452499322c-playwright-chromium-jumplists` · **Erstellt:** 2026-12-20 · **Überarbeitet:** 2026-12-20 (Lücken L1–L4 aus `plan-check.1.md` sowie Befunde N1–N3 und die Namespace-Ungenauigkeit aus `plan-check.md` geschlossen; in der dritten Überarbeitung Lücke K1 aus der aktuellen `plan-check.md` geschlossen — C#-Regel A um `LaunchPersistentContextAsync(` erweitert — sowie die Hinweise zu lazy `require('playwright')` und XML-Doku wegen `CS1591` eingearbeitet)
**Anforderungstyp:** Fehlerbericht — daher zuerst fehlschlagender Guard-/Verhaltens-Test (Reproduktion), dann Fix, dann Verifikation.

## 1. Scope-Klärung

| Frage | Entscheidung (durch Inventory belegt) |
|---|---|
| **Verarbeitungseinheit** | Jeder einzelne Browser-Start (Chromium-Launch) im Repository — unabhängig davon, ob Headless/Headed, primär oder Channel-Fallback. |
| **Auslösende Ereignisse** | (a) E2E-Fixture `PlaywrightWebAppFixture.LaunchBrowserAsync` (Start aller E2E-Tests der `PlaywrightCollection`); (b) synchroner Playwright-Test `BlazorServerSyncPlaywrightTests` (eigenes Fixture, **Neubefund**, im Scope); (c) alle Screenshot-/Diagnoseskripte unter `scripts/screenshots/` (J1–J9). |
| **Erwartete Wirkung** | Jedem Chromium-Prozess wird `--disable-custom-jumplist` als Launch-Argument übergeben; unter Windows entstehen dadurch keine neuen Dateien in `%AppData%\Microsoft\Windows\Recent\CustomDestinations` für temporäre Testprofile. Keine Verhaltensänderung der Tests/Skripte selbst. |
| **Nicht-Chromium-Engines** | Firefox/WebKit laufen in C1 über denselben Optionspfad und in J7/J9 über dieselben `launchEngine`-Funktionen — der Schalter darf **nur für die Chromium-Engine** gesetzt werden (Engine-Bedingung in C#, engine-selektive Hilfsfunktion in JS). |
| **Edge-/Chrome-Channel-Fallback** | Args werden bei Channel-Starts (`msedge`/`chrome`) ebenfalls an die Binary durchgereicht — der Schalter wirkt auch dort (wichtig, da `msedge` der Default-Channel ist). Die zentrale C#-Hilfskomponente kapselt Primär- und Fallback-Launch gemeinsam (beide mit demselben Optionsobjekt inkl. Args). In JS umfasst der zentrale Helfer beide Launch-Versuche (primär + Fallback). |
| **CI-Regressionsschutz des JS-Guards** | **Im Scope** (Teil des Regressionsschutzes dieses Issues, AK3): Die Workflows `pr-staging-ci.yml` und `staging-ci.yml` führen im `build & test`-Job bereits `Setup Node.js` + `npm ci` aus (verifiziert) — die Ergänzung ist ein einzelner zusätzlicher Run-Schritt `npm run test:release-version` (< 6 Zeilen YAML je Workflow), kein Workflow-Umbau. Damit entfällt jede Scope-Ausnahme. |
| **Out of Scope** (aus requirement.md übernommen) | Bereinigung bestehender Jumplist-Dateien; Playwright-Versions- oder Channel-Änderungen; Aufräumlogik temporärer Profile. Die notierte Playwright-Versionsdrift (1.62.0 vs. 1.66.0) wird nicht angefasst. |

## 2. Akzeptanzszenarien

### AS1 — Happy Path: Automatisierter Chromium-Lauf mit nachweisbarer Wirkung (vollständig)

1. **Start:** Auf einem Windows-Entwicklungsrechner wird ein automatisierter Chromium-Browser über den zentralen Pfad gestartet (E2E-Test der `PlaywrightCollection` bzw. repräsentativer Einzeltest).
2. **Inspektion:** Die tatsächlich an den Browser-Prozess übergebenen Argumente enthalten `--disable-custom-jumplist` — nachweisbar über die Launch-Options-Konfiguration im Code und/oder die Prozesskommandozeile des gestarteten Chromium/Edge-Prozesses.
3. **Wirkung:** Der Test läuft funktional unverändert durch (keine Regression).
4. **Windows-Nachweis:** Vorher/Nachher-Vergleich von `%AppData%\Microsoft\Windows\Recent\CustomDestinations` (Dateiliste/Zeitstempel-Snapshot vor dem Lauf, Snapshot nach dem Lauf) zeigt: **keine neue Datei** für das temporäre Testprofil entstanden. Zum Gegenbeweis (Reproduktion des Fehlers) zeigt ein Kontrolllauf ohne den Schalter (alter Code-Stand bzw. Schalter temporär entfernt), dass eine neue Datei entsteht.

### AS2 — Zentrale Konfiguration je Technologie

- **C#:** Der Chromium-Launch inkl. `--disable-custom-jumplist` erfolgt ausschließlich über die zentrale Hilfskomponente `BrowserLaunchHelper` (engine-bedingte Args nur für Chromium); `PlaywrightWebAppFixture` und `BlazorServerSyncBrowserFixture` rufen beide nur noch diesen Helfer auf (keine zweite, divergierende Konfiguration, kein direkter `LaunchAsync` mehr in den Fixtures).
- **JS:** Alle Skripte J1–J9 starten Chromium ausschließlich über das neue zentrale Modul `scripts/screenshots/lib/browser-launch.js`; skriptspezifische Args (`--disable-features=…`, `--allow-insecure-localhost` in J3/J4) bleiben vollständig erhalten (Merge).

### AS3 — Regressionsschutz greift

- Guard-Test(s) schlagen fehl, wenn (a) in JS ein direkter `chromium.launch(`-Aufruf außerhalb des zentralen Moduls eingeführt wird, oder (b) in C# ein `LaunchAsync(` bzw. `LaunchPersistentContextAsync(` außerhalb der zentralen Hilfskomponente erfolgt oder der Schalter dort fehlt. Nachweis: Mutationsprobe — ein absichtlich eingefügter direkter `chromium.launch`-Aufruf in einem Dummy-Skript lässt den JS-Guard rot werden, ein temporärer direkter `LaunchAsync`-Aufruf in einer E2E-Datei lässt den C#-Guard rot werden; danach Rückbau. (Die erweiterte Regel A erfasst nebenbei auch `LaunchPersistentContextAsync(`; eine eigene Mutationsprobe dafür ist wegen der identischen Scan-Mechanik nicht erforderlich.)
- Beide Guards laufen in CI: der C#-Guard über den vorhandenen `dotnet test`-Schritt, der JS-Guard über den neuen `npm run test:release-version`-Schritt (Schritt 1.4).

### AS4 — Repräsentative Suite-Ausführung

Mindestens ein repräsentativer Chromium-Lauf pro Technologie wurde mit der Änderung erfolgreich ausgeführt: ein E2E-Test (C#) sowie mindestens ein Screenshot-Skript gegen die laufende App (JS), jeweils ohne funktionale Regression.

### AS5 — End-to-End-Abnahme ohne UI-Änderung

Diese Anforderung ändert **keine UI** — der Schalter ist chromium-intern und für den gerenderten Output unsichtbar. Eine Screenshot-Sichtprüfung ist daher **nicht anwendbar** (dokumentierte Begründung: es gibt keinen visuellen Unterschied, den ein Screenshot zeigen könnte). Stattdessen ist ein **realer Chromium-Lauf Pflicht**: Die Abnahme erfolgt über AS1 (Prozess-Argumente + CustomDestinations-Vorher/Nachher) und AS4 (funktionale Läufe), nicht über Bildvergleich.

## 3. Querschnittsliste aller betroffenen Startpunkte

Vollständig aus `inventory/querschnitt.md` übernommen (repoweiter Suchraum; negative Aussagen dort belegt — keine weiteren Startpunkte in `scripts/stitch/`, `tools/`, `.githooks/`, kein Puppeteer/CDP/PersistentContext):

| # | Datei | Symbol / Zeilen | Technologie | Besonderheiten |
|---|---|---|---|---|
| C1 | `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs` | `LaunchBrowserAsync` Z. 318–353; Launchs Z. 340 + 348 | C# | Quasi-zentraler Pfad für alle 7 spezialisierten Fixtures; msedge-Channel-Default; Fallback mit demselben Optionsobjekt; **Achtung: auch Firefox/WebKit laufen hierüber** |
| C2 | `FinanceManager.Tests.E2E/Tests/Infrastructure/BlazorServerSyncPlaywrightTests.cs` | `BlazorServerSyncBrowserFixture.InitializeAsync` Z. 181–185 | C# | Eigenständiger Launch ohne Channel/Fallback; **Neubefund, im Issue nicht genannt** |
| J1 | `scripts/screenshots/render-proposals.js` | Z. 27 | JS | `{ headless: true }`, keine args |
| J2 | `scripts/screenshots/probe-circuit-auth.js` | Z. 9 | JS | `{ headless: true }`, keine args |
| J3 | `scripts/screenshots/mcp-granular-shots.js` | Z. 55 | JS | eigene args: `--disable-features=LocalNetworkAccessChecks,BlockInsecurePrivateNetworkRequests`, `--allow-insecure-localhost` — **Merge-Pflicht** |
| J4 | `scripts/screenshots/generate-screenshots.js` | Z. 22 | JS | dieselben zwei eigenen args wie J3 — **Merge-Pflicht** |
| J5 | `scripts/screenshots/generate-inventory.js` | Z. 544 | JS | `{ headless: true }`, keine args |
| J6 | `scripts/screenshots/fm-verify-iter5.js` | Z. 39 | JS | `chromium.launch()` ganz ohne Optionen (headed) |
| J7 | `scripts/screenshots/cssom-gate.js` | Z. 117 + 119 | JS | msedge-Channel-Fallback, zwei Launch-Literale; startet auch Firefox/WebKit (Z. 123/126) |
| J8 | `scripts/screenshots/csp-visual-evidence.js` | Z. 65 + 67 | JS | msedge-Channel-Fallback (`launchBrowser` Z. 63–69) |
| J9 | `scripts/screenshots/csp-visual-baseline.js` | Z. 171 + 173 | JS | msedge-Channel-Fallback (`launchEngine` Z. 168–175); startet auch Firefox/WebKit (Z. 177/180) |

## 4. Umsetzungsschritte

**Reihenfolge gemäß Fehlerbericht-Prozess: erst rot (Reproduktion/Guards), dann grün (Fix), dann Nachweis.**

### Schritt 1 — Fehlschlagende Guard-Tests schreiben (Reproduktion, rot)

1. **C#-Scan-Guard:** Neue Testklasse `FinanceManager.Tests/Architecture/ChromiumLaunchGuardTests.cs` (Muster-Vorbild: `RazorRootAbsolutePathTests.cs`). Hinweis zur Ablage: Das Vorbild liegt zwar physisch in `FinanceManager.Tests/Architecture/`, deklariert aber den Namespace `FinanceManager.Tests.Web` — für die neue Klasse werden Ordner und Namespace konsistent gewählt: `FinanceManager.Tests.Architecture`. Der Guard ist ein reiner **Datei-Scan ohne Datenfluss-Annahmen** und operationalisiert zwei konkret prüfbare Regeln über alle `*.cs` unter `FinanceManager.Tests.E2E/`, **wobei `bin/`- und `obj/`-Verzeichnisse vom Scan ausgeschlossen werden** (generierte Dateien, Standard beim Muster-Vorbild):
   - **Regel A (Exklusivität):** Die verbotenen Literale **`LaunchAsync(` und `LaunchPersistentContextAsync(`** dürfen ausschließlich in der einen zentralen Datei `Infrastructure/BrowserLaunchHelper.cs` vorkommen (Whitelist = genau diese eine Datei, unverändert). Jeder weitere Fund — auch in neuen/zukünftigen Dateien — lässt den Test fehlschlagen. `LaunchPersistentContextAsync(` wird bewusst miterfasst (schließt Prüfbefund K1), weil ein direkter Persistent-Context-Start einen vollwertigen Chromium-Prozess mit Profil startet und damit exakt dieselbe Jumplist-Artefakt-Klasse erzeugt — die JS-Seite desselben Plans erfasst den äquivalenten Pfad `chromium.launchPersistentContext` bereits als Teilstring; die Erweiterung beseitigt diese unbegründete Asymmetrie. Aktuell existiert repoweit kein einziger `LaunchPersistentContext`-Aufruf in `*.cs` (Grep ohne `bin/`/`obj/`: kein Treffer — eigenverifiziert), sodass die Erweiterung keine zusätzlichen Fundstellen erzeugt, sondern rein der Endgültigkeit des Regressionsschutzes dient. Die Regel ist nicht zirkulär und auch textuell widerspruchsfrei, weil die öffentliche Helfer-Methode **`LaunchBrowserAsync`** heißt (siehe Schritt 2.1): Der Aufruf `BrowserLaunchHelper.LaunchBrowserAsync(` in den Fixtures enthält keines der beiden verbotenen Literale (`LaunchAsync(` nicht, weil auf `Launch` `Browser` folgt; `LaunchPersistentContextAsync(` ebenso nicht) — die Literale stehen nach dem Fix ausschließlich in tatsächlichen Playwright-Instanzaufrufen innerhalb des Helfers.
   - **Regel B (Inhalt):** `Infrastructure/BrowserLaunchHelper.cs` muss den String `--disable-custom-jumplist` enthalten.
   - **Dokumentierter Residualbereich** (XML-Kommentar im Guard, Muster: `RazorRootAbsolutePathTests`): Browser-Starts außerhalb von `FinanceManager.Tests.E2E` (z. B. künftig in `tools/`) werden nicht erfasst — aktuell nachweislich nicht vorhanden (repoweiter Grep im Inventar); bei Einführung von Playwright in weiteren Projekten ist der Scan-Bereich zu erweitern.
2. **JS-Guard:** Neuer dateiscannender Guard `scripts/screenshots/browser-launch.test.mjs` (node:test, Muster-Vorbild `workflow-security.test.mjs`). Konkrete Scan-Regel:
   - **Scan-Reichweite:** alle Dateien `scripts/**/*.js`, `scripts/**/*.mjs` und `scripts/**/*.cjs` — bewusst ganz `scripts/` (nicht nur `scripts/screenshots/`), damit künftige Bereiche wie `scripts/stitch/` miterfasst werden; `.mjs`/`.cjs` sind einbezogen, weil unter `scripts/` bereits solche Dateien existieren (z. B. `verify-release-version.cjs`, `scripts/stitch/*.mjs`) und dort Browser-Startmuster möglich sind. **Verbindliche Ausschlüsse:** Alle Pfade mit den Segmenten `node_modules/`, `.git/`, `bin/`, `obj/` sowie generierte/Lock-nahe Verzeichnisse werden nicht gescannt — insbesondere `scripts/screenshots/node_modules/`, das bei lokaler Installation der Screenshot-Abhängigkeiten (`playwright` u. a.) tausende `.js`-Dateien mit legitimen `chromium.launch`-Vorkommen in den Playwright-Quellen enthält und den Guard sonst permanent falsch-positiv machen würde.
   - **Muster (verbindlich):** das **Literal `chromium.launch`** außerhalb der Whitelist ist verboten. Das Literal erfasst nebenbei auch `chromium.launchPersistentContext` (Teilstring) und trifft bewusst **nicht** die legitimen Firefox/WebKit-Direktaufrufe in J7/J9 (`firefox.launch(`/`webkit.launch(` enthalten `chromium.launch` nicht) — diese Zweige bleiben nach dem Fix chromium-arg-frei bestehen und dürfen den Guard nicht auslösen. Ein generelles `.launch(`-Verbot ist ausdrücklich **nicht** das Muster (würde Firefox/WebKit falsch-positiv treffen und ist ohne Datenfluss nicht entscheidbar).
   - **Dokumentierter Residualbereich (im Guard-Kommentar):** Alias-Umgehungen wie `const bt = playwright.chromium; bt.launch(...)` werden vom Literalscan nicht erfasst. Das ist analog zur Residualbereichs-Dokumentation in `RazorRootAbsolutePathTests` akzeptiert, weil die Mutationsprobe (Schritt 4.4) die Primärform abdeckt und eine statisch sichere Alias-Auflösung ohne Datenflussanalyse nicht implementierbar ist. Eine einfache Zusatzheuristik wird **nicht** verlangt; falls sie bei der Implementierung trivial umsetzbar ist (z. B. zusätzlich das Muster `= playwright.chromium` bzw. `= require('playwright').chromium` verbieten), darf sie ergänzt werden — sie ist jedoch nicht Teil der Akzeptanz.
   - **Whitelist (exakt zwei Dateien):** `scripts/screenshots/lib/browser-launch.js` (das zentrale Modul) und `scripts/screenshots/browser-launch.test.mjs` (der Guard selbst, der das Muster im Testcode/Dummy-Daten enthält).
   - **Inhaltsregel:** `lib/browser-launch.js` muss den String `--disable-custom-jumplist` enthalten.
3. **Root-`package.json`:** Guard-Test in die explizit aufgezählte Liste des Scripts `test:release-version` aufnehmen (Pflicht laut Inventory — sonst läuft er nicht mit).
4. **CI-Einbindung des JS-Guards (Teil des Regressionsschutzes dieses Issues):** In `pr-staging-ci.yml` und `staging-ci.yml` jeweils im `build & test`-Job — dort existieren bereits die Schritte `Setup Node.js` und `npm ci` (verifiziert) — einen einzelnen zusätzlichen Run-Schritt ergänzen:
   ```yaml
   - name: Node guard tests
     run: npm run test:release-version
   ```
   Platzierung nach `npm ci`, vor oder nach den `dotnet test`-Schritten. Kein neuer Workflow, kein neuer Job, kein Umbau — < 6 Zeilen YAML je Workflow. Damit läuft der JS-Guard auf jedem PR gegen staging und auf staging selbst.
5. Ergebnis zu diesem Zeitpunkt: beide Guards **rot** (Scan findet die bestehenden direkten Launchs in C1/C2/J1–J9) → dokumentierte Reproduktion des Fehlerzustands.

### Schritt 2 — Zentrale Lösung C# (Fix): Hilfskomponente kapselt Optionserzeugung **und** Launch

1. Neue zentrale Komponente `FinanceManager.Tests.E2E/Infrastructure/BrowserLaunchHelper.cs` (eigene Datei gemäß Ablagekonvention), die **beides** kapselt:
   - **Optionserzeugung:** Erzeugt `BrowserTypeLaunchOptions` und setzt **nur bei Chromium** `Args = ["--disable-custom-jumplist"]` (engine-selektiv; Firefox/WebKit erhalten keine Args).
   - **Launch inkl. msedge-Fallback:** Einzige Stelle im E2E-Projekt mit `LaunchAsync(` (und, falls künftig benötigt, `LaunchPersistentContextAsync(`) — führt den Primär-Launch (mit Channel `msedge`/`chrome` wie bisher konfiguriert) und im Fehlerfall den Fallback-Launch ohne Channel durch, beide mit demselben Optionsobjekt inkl. Args (bisherige Fallback-Semantik aus `PlaywrightWebAppFixture` Z. 340–348 wird übernommen, nicht verändert). Engine-Auswahl (Chromium/Firefox/WebKit) bleibt wie bisher parametrisiert; für Nicht-Chromium-Engines erfolgt der Launch über dieselbe zentrale Methode ohne Jumplist-Args.
   - **Benennung (verbindlich, schließt Prüfbefund N1):** Die öffentliche zentrale Methode heißt **`LaunchBrowserAsync`** — nicht `LaunchAsync`. Dadurch enthält kein Aufruf des Helfers (`BrowserLaunchHelper.LaunchBrowserAsync(`) den verbotenen Teilstring `LaunchAsync(`, und die Exklusivitätsregel A bleibt exakt wie spezifiziert als reiner Zeichenkettenscan implementierbar. Das Literal `LaunchAsync(` steht nach dem Fix ausschließlich im internen Playwright-Instanzaufruf (`browserType.LaunchAsync(options)`) innerhalb der einen whitelistingeten Datei.
   - Damit ist der Scan-Guard (Schritt 1.1) einfach und nicht zirkulär: `LaunchAsync(` existiert per Konstruktion nur hier.
   - **XML-Dokumentation verpflichtend (Hinweis aus Planprüfung):** `FinanceManager.Tests.E2E.csproj` (Z. 38/42) setzt `CS1591` in `WarningsAsErrors` — der neue Helfer **und** die neue Testklasse `BrowserLaunchHelperTests` (Schritt 2.2) erhalten vollständige XML-Dokumentationskommentare für alle öffentlichen/internen sichtbaren Member, sonst schlägt der Build fehl.
2. **Verhaltensnahe Tests der Hilfskomponente im E2E-Projekt selbst** — Entscheidung gemäß Planprüfung (Option a): `FinanceManager.Tests.E2E` hat eigenes `Microsoft.NET.Test.Sdk` und xunit (csproj verifiziert); `FinanceManager.Tests` referenziert das E2E-Projekt nicht und soll es auch nicht (keine neue Projektreferenz, kein `InternalsVisibleTo`). Neue Testklasse `FinanceManager.Tests.E2E/Tests/Infrastructure/BrowserLaunchHelperTests.cs` assertiert **ohne Browser-Start** (reine Options-Inspektion, keine Launch-Kosten):
   - Für Chromium erzeugte Options enthalten `--disable-custom-jumplist` in `Args`.
   - Für Firefox/WebKit erzeugte Options enthalten den Schalter **nicht**.
   - Channel-/Fallback-Konfiguration: das Optionsobjekt für den Fallback ist dasselbe bzw. gleich konfiguriert (Args gehen nicht verloren).
   - Die Optionserzeugung wird dazu als intern sichtbarer, separat aufrufbarer Teil des Helfers ausgeführt (z. B. `internal static BrowserTypeLaunchOptions CreateOptions(engine, headless, channel)`), sodass der Test keinen echten Browser starten muss.
3. `PlaywrightWebAppFixture.LaunchBrowserAsync` (C1) auf den Helfer umstellen — die Fixture ruft nur noch `BrowserLaunchHelper.LaunchBrowserAsync(...)` auf; eigene Launch-/Fallback-Logik entfällt dort. (Namensgleichheit Fixture-Methode/Helfer-Methode ist bewusst gewählt und unproblematisch: Der Scan prüft das Literal `LaunchAsync(`, das in `LaunchBrowserAsync(` nicht enthalten ist.)
4. `BlazorServerSyncBrowserFixture` (C2) auf denselben Helfer umstellen (ohne Channel, wie bisher) — schließt die Scope-Lücke.
5. Erwartung: C#-Scan-Guard und E2E-interne Helfer-Tests werden grün.

### Schritt 3 — Zentrales JS-Modul (Fix)

1. Neues CommonJS-Modul `scripts/screenshots/lib/browser-launch.js` (Ablageort durch Inventory belegt, `lib/` ist etabliert):
   - Konstante `BASE_CHROMIUM_ARGS` mit `--disable-custom-jumplist`.
   - `mergeChromiumArgs(extraArgs)` — Basis-Array + skriptspezifische Args (Reihenfolge: Basis zuerst; Duplikatbehandlung definiert und dokumentiert).
   - `launchChromium({ headless, extraArgs, channelFallback })` — zentrale Launch-Hilfe inkl. des bislang dreifach kopierten msedge-Fallback-Musters (primär `channel: 'msedge'`, im `catch` erneut ohne Channel, beide Male mit gemergten Args).
   - **Lazy-Require von Playwright (Hinweis aus Planprüfung):** `require('playwright')` erfolgt **nicht** top-level beim Modul-Laden, sondern innerhalb der Launch-Funktion. Begründung: Der Positiv-Test von `mergeChromiumArgs` (Schritt 3.3) und der Scan-Guard importieren das Modul rein zur Merge-/Scan-Prüfung — bei top-level `require` hinge bereits das Laden von der Playwright-Auflösbarkeit ab (in CI unproblematisch, aber lokal bei Teilinstallationen fragil). Lazy-Require hält den reinen Scan-/Merge-Test unabhängig von der Playwright-Installation.
   - Firefox/WebKit bleiben außerhalb des Helfers bzw. erhalten eine engine-neutrale Variante ohne Chromium-Args.
2. Alle 9 Skripte (J1–J9) auf das Modul umstellen; dabei:
   - J3/J4: bestehende zwei Args über `extraArgs` übergeben — **nichts geht verloren** (Diff-Prüfung je Skript).
   - J6: headed-Default beibehalten, nur Args ergänzen.
   - J7–J9: duplizierte Fallback-Logik durch den zentralen Helfer ersetzen (beseitigt nebenbei die dokumentierte Drift); Firefox/WebKit-Zweige unverändert chromium-arg-frei.
3. Positiv-Test der Merge-Funktion in `browser-launch.test.mjs` ergänzen (`mergeChromiumArgs` erhält Skript-Args, Reihenfolge/Duplikate wie dokumentiert).
4. Erwartung: JS-Guard wird grün.

### Schritt 4 — Funktionale Verifikation

1. `dotnet test FinanceManager.Tests` (Scan-Guard), `dotnet test FinanceManager.Tests.E2E --filter` für die Helfer-Tests sowie `npm run test:release-version` (JS-Guard, inkl. neuer Datei in der Aufzählung) ausführen.
2. Repräsentativer E2E-Lauf: mindestens ein Test der `PlaywrightCollection` (Chromium/msedge-Channel, Default-Konfiguration) — muss grün bleiben. **Realer Chromium-Lauf ist Pflicht** (kein rein statischer Nachweis).
3. Repräsentativer JS-Lauf: mindestens ein Screenshot-Skript gegen die laufende App ausführen (z. B. `generate-screenshots.js` oder kleineres Diagnoseskript) — Output unverändert, Args gemergt.
4. Mutationsprobe der Guards (AS3): temporärer direkter `chromium.launch`-Aufruf in einem Dummy-Skript → JS-Guard rot → Rückbau; temporärer `LaunchAsync(`-Aufruf in einer E2E-Datei außerhalb des Helfers → C#-Guard rot → Rückbau.

### Schritt 5 — Kontrollierter Windows-Nachweis CustomDestinations (AS1)

Kontrollierter, temporärer Playwright-Lauf auf einem Windows-Rechner, **ohne** bestehende Benutzerdateien anzufassen (durchgehend read-only gegenüber `CustomDestinations`):

1. **Vorher-Snapshot:** reine Lese-Inventur von `%AppData%\Microsoft\Windows\Recent\CustomDestinations` (Dateinamen + `LastWriteTime`) in eine temp-Datei außerhalb des Verzeichnisses — kein Löschen, kein Verändern, keine vorhandenen Dateien werden bereinigt.
2. **Kontrolllauf (alt/ohne Schalter, optional aber empfohlen als Fehler-Reproduktion):** Chromium-Start ohne den Schalter → erneute Lese-Inventur → Differenz zeigt neue Datei (beweist, dass der Nachweis prinzipiell greift = positiver Kalibrator).
3. **Neue Baseline-Inventur:** eine weitere reine Lese-Inventur als Ausgangsbestand für den Testlauf (gemeint ist eine **neue Baseline-Messung**, kein Zurücksetzen/Verändern von Dateien — das Verzeichnis bleibt unangetastet).
4. **Testlauf mit Fix:** repräsentativer Chromium-Lauf über den zentralen Pfad (E2E-Test, msedge-Channel-Default) → erneute Lese-Inventur → Differenz zur Baseline muss **leer** sein.
5. Hilfsmittel: kleines einmaliges PowerShell-/Node-Vergleichssnippet (read-only); falls es als Skript versioniert wird, Ablage `scripts/screenshots/` bzw. `scripts/` gemäß Konvention — andernfalls als dokumentierte manuelle Prozedur im PR/Akzeptanzprotokoll. Ergebnis (Vorher/Nachher-Listen) im PR bzw. Feature-Beleg dokumentieren.

### Schritt 6 — Dokumentation & Abschluss

- Backup-/Persistenzregeln: nicht betroffen (keine neuen Felder/Entitäten). UI-Ressourcen: nicht betroffen (keine UI-Änderung). EnumCoverage: nicht betroffen.
- Die CI-Einbindung des JS-Guards (Schritt 1.4) ist Teil dieses Issues — im PR als gelöster Regressionsschutz beschreiben (kein Folge-Issue nötig).
- Ergebnisprotokoll der Akzeptanzszenarien AS1–AS5 im Feature-Ordner bzw. PR beschreiben.

## 5. Teststrategie

| Ebene | Test | Zweck |
|---|---|---|
| Reproduktion (rot-zuerst) | `ChromiumLaunchGuardTests` (C#, in `FinanceManager.Tests`) + `browser-launch.test.mjs` (JS) vor dem Fix geschrieben | Weisen den Fehlerzustand nach (fehlschlagend), werden nach dem Fix grün |
| Scan-Guard .NET | Regel A: `LaunchAsync(` und `LaunchPersistentContextAsync(` nur in `BrowserLaunchHelper.cs`; Regel B: Helfer enthält `--disable-custom-jumplist` — keine Datenfluss-Regexe, reine implementierbare Dateiscan-Regeln | Verhindert C#-Regression strukturell und nicht zirkulär; erfasst auch künftige Persistent-Context-Umgehungen (K1) |
| Verhaltensnahe Unit-Tests .NET | `BrowserLaunchHelperTests` in `FinanceManager.Tests.E2E` (eigenes Test-Sdk/xunit verifiziert — keine neue Projektreferenz nötig): Chromium → Schalter enthalten; Firefox/WebKit → nicht enthalten; Fallback-Options identisch | Engine-selektive Korrektheit der zentralen Komponente |
| Scan-Guard Node | Scan über `scripts/**/*.js` + `**/*.mjs` + `**/*.cjs`; Whitelist exakt `lib/browser-launch.js` und der Guard selbst; Inhaltsregel auf das zentrale Modul; Positiv-Test von `mergeChromiumArgs` | Verhindert JS-Regression und Merge-Verluste |
| Ausführungsintegration | Root-`package.json` `test:release-version` um neuen Guard ergänzt; **CI:** `npm run test:release-version`-Schritt in `pr-staging-ci.yml` + `staging-ci.yml` (Node/npm ci dort bereits vorhanden) | Guard läuft lokal **und in CI** tatsächlich mit (AK3) |
| E2E-Verhaltensnachweis | Repräsentativer E2E-Test (`PlaywrightCollection`) + ein reales Screenshot-Skript | Keine funktionale Regression, realer Chromium-Lauf (Pflicht, da keine UI-Abnahme möglich) |
| Windows-Wirkungsnachweis | CustomDestinations-Vorher/Nachher-Differenz im kontrollierten Lauf (read-only gegenüber Benutzerdateien), positiver Kalibrator ohne Schalter | AS1/AK5 — keine neue Jumplist-Datei |

## 6. Risiken und Mitigations

| Risiko | Mitigation |
|---|---|
| Skriptspezifische Args (J3/J4) gehen bei der Zentralisierung verloren | Merge-Funktion mit eigenem Positiv-Test; Diff-Review je Skript; funktionaler JS-Lauf in Schritt 4 |
| Schalter landet versehentlich bei Firefox/WebKit (C1, J7, J9) und bricht deren Start | Engine-Bedingung in der C#-Hilfskomponente + verhaltensnaher Test im E2E-Projekt; engine-selektiver JS-Helfer; Repräsentativlauf |
| Channel-Fallback (msedge nicht installiert) verliert Args | C#: Helfer kapselt beide Versuche mit demselben Optionsobjekt; JS: Helfer kapselt beide Versuche mit denselben gemergten Args — expliziter Review-Punkt |
| Guard wird nicht ausgeführt, weil npm-Script explizit aufzählt | Ergänzung in `test:release-version` ist verbindlicher Schritt 1.3; CI-Schritt (1.4) macht die Ausführung erzwingbar statt freiwillig |
| Neue direkte Launchs in zukünftigen Dateien außerhalb der Scan-Globs | Scan-Globs bewusst weit gefasst: C#-Guard über ganz `FinanceManager.Tests.E2E`, JS-Guard über ganz `scripts/` inkl. `.js`/`.mjs`/`.cjs`; Residualbereich (andere Projekte wie `tools/`) ist im Guard dokumentiert |
| Scan-Guard erlaubt legitime Fixture-Launchs nicht / ist zirkulär | Nicht zirkulär per Konstruktion: die zentrale Hilfskomponente führt den Launch selbst durch; Fixtures enthalten nach dem Fix kein `LaunchAsync` mehr — die Exklusivitätsregel ist damit eine echte, einfache Dateiscan-Regel |
| CustomDestinations-Nachweis durch parallel laufende Browser/Explorer-Aktivität verrauscht | Kontrollierter Lauf mit möglichst wenig Parallelbetrieb; Differenzbewertung auf neue Dateien mit temporären Playwright-Profilbezug; Kontrolllauf ohne Schalter als positiver Kalibrator |

## 7. Drittanbieter-Abhängigkeiten

Keine neuen Abhängigkeiten erforderlich — Lösung nutzt ausschließlich vorhandene Playwright-Mechanismen (`Args`) und die bestehende node:test-/.NET-Testinfrastruktur. **Kein Lizenzprüfbedarf.**

## 8. Offene Punkte

Keine. Die beiden offenen Fragen der Anforderung sind durch die Inventory-Recherche beantwortet, die vier Prüflücken L1–L4 aus `plan-check.1.md` sowie die Befunde N1–N3 und die Namespace-Ungenauigkeit aus `plan-check.md` sind im Plan geschlossen:

1. *Zentrales Node-Modul vorhanden?* → Nein, Neuanlage `scripts/screenshots/lib/browser-launch.js` (`lib/` ist der etablierte Ablageort, `app-harness.js` startet keine Browser).
2. *Weitere Browser-Startpunkte?* → Repoweite Suche abgeschlossen: genau die 11 Startpunkte der Querschnittsliste (inkl. Neubefund C2); keine Starts in `scripts/stitch/`, `tools/`, `.githooks/`; keine alternativen Launcher (Puppeteer/CDP/PersistentContext).
3. *L1 (Fabrik-Test ohne Projektreferenz):* → Verhaltensnahe Tests liegen im E2E-Projekt selbst (`BrowserLaunchHelperTests`), das eigenes Test-Sdk/xunit hat; keine neue Projektreferenz, kein `InternalsVisibleTo` (Schritt 2.2).
4. *L2 (Datenfluss-Scan nicht operationalisierbar):* → Hilfskomponente kapselt den Launch selbst inkl. msedge-Fallback; Scan-Regel ist eine einfache, nicht zirkuläre Exklusivitätsregel (Schritte 1.1, 2.1).
5. *L3 (Scan-Glob-Widerspruch):* → Vereinheitlicht auf ganz `scripts/` mit `.js` + `.mjs` + `.cjs`; Whitelist exakt zwei Dateien; Regel konkret operationalisiert (Schritt 1.2).
6. *L4 (CI-Wirksamkeit JS-Guard):* → Minimaler `npm run test:release-version`-Schritt in den vorhandenen `build & test`-Jobs von `pr-staging-ci.yml` und `staging-ci.yml` (Node-Setup/`npm ci` bereits vorhanden, verifiziert) — Teil des Regressionsschutzes dieses Issues, keine Scope-Ausnahme (Schritt 1.4).
7. *N1 (Teilstring-Widerspruch Regel A):* → Helfer-Methode heißt verbindlich `LaunchBrowserAsync` — kein Aufruf des Helfers enthält das verbotene Literal `LaunchAsync(`; die Exklusivitätsregel bleibt ein reiner Zeichenkettenscan ohne Empfänger-Heuristiken (Schritte 1.1, 2.1, 2.3).
8. *N2 (Falsch-Positive durch `node_modules`):* → Verbindliche Ausschlüsse `node_modules/`, `.git/`, `bin/`, `obj/` im JS-Scan sowie `bin/`/`obj` im C#-Scan festgelegt (Schritte 1.1, 1.2).
9. *N3 (Mehrdeutigkeit Scan-Muster):* → Verbindliches JS-Muster ist das Literal `chromium.launch`; legitime Firefox/WebKit-Launches bleiben erlaubt; Alias-Umgehung als dokumentierter Residualbereich im Guard benannt, keine Pflicht-Zusatzheuristik (Schritt 1.2).
10. *Namespace-Ungenauigkeit:* → `RazorRootAbsolutePathTests` deklariert abweichend vom Ordner den Namespace `FinanceManager.Tests.Web`; für die neue Guard-Klasse werden Ordner und Namespace konsistent als `FinanceManager.Tests.Architecture` gewählt (Schritt 1.1).
11. *K1 (C#-Regel A ohne Persistent-Context):* → Regel A in Schritt 1.1 um das zweite verbotene Literal `LaunchPersistentContextAsync(` erweitert (Variante 1 der Prüfung — deckt sich mit der JS-Intention, whitelist unverändert); konsistent nachgezogen in AS3, Schritt 2.1 und der Teststrategie. Hinweise der Prüfung eingearbeitet: lazy `require('playwright')` im zentralen JS-Modul (Schritt 3.1) und XML-Dokumentation wegen `CS1591` in der E2E-csproj (Schritt 2.1/2.2).

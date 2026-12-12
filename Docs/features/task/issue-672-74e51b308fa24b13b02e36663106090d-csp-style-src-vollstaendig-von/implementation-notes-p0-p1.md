# Implementation Notes — Teilauftrag Pakete 0 und 1

Stand: Implementierung auf Branch `task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von` (ungecommitteter Arbeitsstand). Diese Datei dokumentiert den exakt ausgeführten und den blockierten Teil sowie begründete Abweichungen vom Plan. Die Planungsartefakte wurden nicht inhaltlich verändert.

## 1. Paket 0 — Ergebnis

### 1.1 Baseline-Verifikation (erledigt)

`csp-inline-style-baseline.json` wurde gegen den aktuellen Branch-Stand reproduziert: **838 Treffer in 67 Dateien**, identisch zur Inventur (`67 838 67 838 True` mit dem in `inventory/guard-und-baseline.md` dokumentierten Reproduktionsskript).

### 1.2 Guard-Präzisierung (erledigt)

`FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs` implementiert Abschnitt 7 vollständig:

- **Keine heuristische `.cs`-Ausnahme** — `.razor` und `.cs` bleiben vollständig im Scan.
- **Exakte OpenXML-Ausnahmen:** die vier inventarisierten Zeilen (Inventurzeilen 184/517/688/774) in `BudgetReportExportService.cs` sind über den SHA-256-Hash der vollständigen physischen UTF-8-Zeile (Zeilenende entfernt, Einrückung enthalten) registriert. Treffer auf diesen Zeilen werden bei der Ratchet-Zählung subtrahiert; jede Änderung, Verschiebung oder jeder zusätzliche Treffer in derselben Datei schlägt fehl. Die Datei wurde aus der Baseline entfernt (effektiver Zähler 0); die Baseline verzeichnet damit 833 Treffer in 66 Dateien.
- **Positive-Control (transitional):** `PositiveControl_SavingsPlansListViewModel_HitIsStillDetected` assertiert, dass der reale produktive SVG-Treffer in `SavingsPlansListViewModel.cs` weiterhin erkannt wird.
- **Positive-Control (permanent):** `PositiveControlFixture_SavingsPlansSvgTemplate_MatchesStylePattern` mit dem SVG-Kontext (`<svg ... style='vertical-align:middle;' ...>`).
- **Negative-Controls:** `NegativeControl_OpenXmlExceptionLines_AreExactAndComplete` (jeder registrierte Hash kommt exakt einmal in der Datei vor; effektiver Zähler null) und `NegativeControl_ModifiedOpenXmlLine_IsNotExempted` (leicht veränderte Zeile ist nicht ausgenommen).
- **Neue Erkennungsvektoren:** `setAttribute('style')`, `cssText`, dynamische `<style>`-Erzeugung (`createElement('style')`) und `insertRule`/`addRule` sind in `.razor`/`.cs` harte Verstöße ohne Baseline (`ServerSources_ShouldNotContainStyleInjectionVectors`).

### 1.3 JS-Guard-Scope (erledigt, mit dokumentierter Abweichung — siehe 3.1)

Der Guard scannt alle produktiven `FinanceManager.Web/wwwroot/js/**/*.js` ohne Dateiausnahme (`attachments.js`, `financeManager.js`, `profile.js`, `fm-css-vars.js` — Scanabdeckung selbst getestet). Positive-/Negative-Controls für alle sechs Mustergruppen gemäß Plan 7.3.1 (`JavaScriptGuardPatterns_MatchPositiveAndNegativeControls`), Matcher-Reihenfolge bevorzugt die spezifischere `cssText`-Klassifikation. Die zwei planmäßigen Ausnahmen sind zeilenhash-registriert:

- `financeManager.js`: `el.style.setProperty("--mst-loading-bar-color", randomColor(el));` — **Hinweis:** aktuell noch `--mst-`-Präfix, weil die LoadingBar-Migration (Paket 8) nicht Teil dieses Teilauftrags ist; bei der Umbenennung auf `--fm-loading-bar-color` ist der Hash im selben Commit zu aktualisieren (im Guard-Quelltext dokumentiert).
- `fm-css-vars.js`: die Bridge-interne `setProperty`-Zeile.

`JavaScriptExceptionLines_ArePresentExactlyOnce` erzwingt, dass beide Zeilen exakt einmal existieren.

### 1.4 MainLayout-Kommentar (erledigt)

Der Kommentartreffer in `MainLayout.razor` wurde ohne visuelle Auswirkung normalisiert („an inline max-width override attribute" statt des wörtlichen `style="max-width:none"`). Der Baseline-Eintrag von `MainLayout.razor` wurde entsprechend von 2 auf 1 reduziert (verbleibend: der echte Inline-Style in Zeile 135, Migration in Paket 2).

### 1.5 Visuelle Baseline-Infrastruktur (erledigt; Ausführungsstand siehe 4)

Neues Nachfolge-Skript `scripts/screenshots/csp-visual-baseline.js` (das #653-Evidence-Skript bleibt unverändert):

- **Enginebezogen:** chromium (msedge-Kanal, Fallback plain chromium), firefox, webkit; jede Route/Viewport-Kombination je Engine unter `<output>/<engine>/`; Manifest `baseline-manifest.json` mit verbindlicher `engine`-Dimension, Commit, Datenkontext und SHA-256-Dateihashes je Screenshot.
- **LoadingBar-Deterministik:** kontrollierter `crypto.getRandomValues`-Stub per `addInitScript` (nur `Uint32Array(1)` → 0, Palettenindex 0 = `#4dabf7`), wirkt ausschließlich im Capture-Kontext; keine Maskierung/Toleranz.
- **Routen:** `/login`, `/`, `/list/accounts`, `/card/accounts/new`, `/reports/dashboard?edit=true`, `/reports/budget`, `/card/setup` (Desktop; Mobile für responsive-relevante Routen) plus kontrolliert gestartete LoadingBar (`financeManager.loadingBar.start()`/`.stop()`).
- **Messungen:** Bounding-Boxen plus computed styles (u. a. textAlign, z-index, opacity) für Hauptinhalt, Ribbon, KPI, Charts, Tabellenzellen, Overlay-Dialog, Dropzone und LoadingBar.
- **Abweichung zur ursprünglichen Skriptfassung:** die erste Implementierung registrierte den Benutzer pro Engine erneut und scheiterte in firefox/webkit, weil die Registrierung nur für den allerersten Benutzer existiert. Korrigiert: einmaliges Setup (`setupAppUser`) vor der Engine-Schleife über die erste verfügbare Engine — dokumentiert gemäß Auftrag hier statt still im Plan.

### 1.6 CSSOM-Spike/Gate (erledigt — Ergebnis: **GO in allen drei Engines**)

`scripts/screenshots/cssom-gate.js` implementiert das Gate aus Plan 5.5 als autarke Testfixture (lokaler HTTP-Server mit finaler Policy `style-src 'self'` ohne `'unsafe-inline'`, externe CSS/JS, kein Produktivcode). Ausführung: `node scripts/screenshots/cssom-gate.js` — Ergebnis **PASS für chromium (msedge), firefox und webkit**; Artefakt `evidence/cssom-gate-result.json`:

1. Response-HTML ohne `<style>`-Element und ohne `style`-Attribut im produktiven Prüfpfad; ✔ alle Engines
2. computed width der per `element.style.setProperty('--fm-probe-percent','42')` gesetzten Probe = 84 px (42 % von 200 px); ✔ alle Engines
3. Live-DOM-Serialisierung enthält ausschließlich `--fm-probe-percent` (Engine-Wortlaute des Attributs dokumentiert: `--fm-probe-percent: 42;`); ✔ alle Engines
4. Kontrollprobe: ein echtes Inline-`style`-Attribut **wird blockiert** — zweifach nachgewiesen über Konsolen-CSP-Meldung und nicht angewendete Breite (externe 200 px statt inline 50 %); ✔ alle Engines
5. Zusätzlich produktive Bridge-End-to-End-Prüfung in allen Engines: gültige Anwendung, Invalid-Value-Rejection, Farbtoken/Hexvalidierung, Stale-Cleanup nach Attribut-Entfernung, Idempotenz, ausschließlich `--fm-*`-Properties in der Serialisierung; ✔ alle Engines

**Befund zu den Engine-Wortlauten:** Firefox meldet CSP-Verletzungen als `Content-Security-Policy: ...` (bindestrichiert, ohne die Abkürzung „CSP"); Chromium meldet `Applying inline style violates the following Content Security Policy directive ...`; WebKit meldet `Refused to apply a stylesheet because its hash ... in the style-src directive ...`. Der Matcher im Gate und künftig `CspViolationAssert` (Paket 9) müssen alle drei Varianten abdecken — im Gate umgesetzt.

**Gate-Entscheidung: GO** — die Bridge darf gemäß Plan in Paket 1 produktiv eingeführt werden.

### 1.7 Width-Inventar (erledigt)

`width-token-inventory.md` im Feature-Verzeichnis: 91 `ListColumn(...)`-Aufrufe, 24 distinkte Breitenwerte (17 Prozent-, 7 Pixelwerte), 18 leere Füllspalten-Breiten, 5 Aufrufe ohne/`null`-Breite; `OverlayMaxWidth` exakt ein Aufruferwert (`min(60rem, 95vw)`) plus Fallback `90vH`. Kein realer Aufrufer benötigt eine bewusste Abweichung.

**Korrektur zur Planinventur:** neben den positional übergebenen Breiten existieren benannte `Width:`-Argumente mit den zusätzlichen Werten `5%`, `7%` und `22%` — das naive Positional-Scanning der Vorab-Inventur unterschlug sie. Token-Mapping und CSS decken alle 24 Werte ab.

### 1.8 SVG-Umstellbarkeitsprüfung (Aufgabe 8, vorläufig dokumentiert)

Die kontinuierlichen Visualisierungen werden erst in den Paketen 3/4 migriert; die verbindliche Prüfung, welche vollständig auf SVG/native Elemente umstellbar sind, ist dort fällig. Vorläufige Einordnung auf Basis der Inventur: Donut/Mini-Charts sind SVG-nativ (Präsentationsattribute), horizontale Balken in `ReportDashboard`/`BudgetReport` sind div-basiert und bleiben Bridge-Fälle (`data-fm-width-percent`), Fortschrittsanzeigen (`UploadStatus`, `BackgroundTaskStatusPanel`) sind Kandidaten für natives `<progress>` oder `--fm-progress-percent`.

## 2. Paket 1 — Ergebnis

- **`fm-css-vars.js`** (`FinanceManager.Web/wwwroot/js/`): zentrale Whitelist-Bridge mit den neun Registereinträgen aus Plan 5.2, strenger Validierung (invariant-culture Dezimalzahlen, Range-Clamping 0–100 bzw. 0–1000, `NaN`/`Infinity`/nicht-numerisch verworfen; Farben nur `#rrggbb`/`#rrggbbaa` oder registrierte Tokens `chart-1..8`/`chart-muted`; keine CSS-Funktionen), Stale-Cleanup über das verwaltete Marker-Attribut `data-fm-css-vars-managed` (findet Elemente wieder, deren Datenattribut per Blazor-Diffing entfernt wurde), Idempotenz, `apply`/`clear`. **Designentscheidung im Rahmen des Plans:** finite Werte außerhalb der Range werden geclamped statt verworfen (der Plan erlaubt beides); `NaN`/nicht-numerisch wird verworfen.
- **`FmCssVarsInterop`** (`FinanceManager.Web/Services/`): zentraler C#-Wrapper (`ApplyAsync`/`ClearAsync` mit `ElementReference`), scoped-DI in `CoreServicesExtensions`; behandelt `JSDisconnectedException` und die Prerender-/Circuit-`InvalidOperationException` kontrolliert, alle anderen Ausnahmen propagieren.
- **Externe Script-Einbindung:** `<script src="js/fm-css-vars.js"></script>` in `App.razor` — relativ (kein root-absoluter Pfad, `RazorRootAbsolutePathTests` grün), kein Inline-Script.
- **Shared Utilities** nach Duplikatprüfung (keine Bestandstreffer für `.fm-muted`/`.fm-offscreen`): `.fm-offscreen` exakt gemäß Plan (position/left/top/size/opacity) und `.fm-muted` in `app.css`.
- **Chart-Palettenklassen:** `.fm-chart-color-1..8` und `.fm-chart-bg-1..8` konsumieren `var(--chart-N)`; Obergrenzentest `ChartPaletteClasses_AreCappedAtEightAndContiguous` + `ChartPaletteCap_NoAdditionalEntriesBeyondEight`.
- **Width-Token-Mapping:** `FinanceManager.Web/ViewModels/Common/FmWidthTokens.cs` — alle 24 inventarisierten Spaltenbreiten plus Overlay-Tokens (`fm-overlay-default` reproduziert exakt den bisherigen `90vH`-Fallback, `fm-overlay-xl` für `min(60rem, 95vw)`); dokumentiertes Fallback: unbekannte Spaltenbreiten erhalten keine Klasse (natürliche Breite, niemals Inline-Style), unbekannte Overlay-Breiten fallen auf den Default zurück. CSS-Klassen in `app.css`. Tests inklusive Inventarabgleich und CSS-Existenz.
- **Registry-Guard:** `DataFmAttributes_AreAllRegistered` verhindert unregistrierte `data-fm-*`-Attribute (Whitelist: 9 Bridge-Attribute, Marker, vorhandenes `data-fm-quickedit-keepalive`).
- **Entwicklerdoku-Gerüst:** `Docs/maintenance/csp-style-migration-guide.md` mit den vier Migrationswegen, Verboten, Schutzmechanismen und Reconnect-Platzhalter.

## 3. Dokumentierte Abweichungen und Befunde

### 3.1 JS-Ratchet für vorhandene Verstöße (Interpretationsabweichung)

Der Plan verlangt den vollständigen JS-Guard mit nur zwei gehashten Ausnahmen, legt die Download-/Clipboard-Migration (`a.style.display`, `ta.style.position/left`) aber in Paket 5a und die `attachments.js`-Drag-over-Migration in Paket 6. Ohne Übergangsmechanismus wäre der Guard bis dahin rot. Umsetzung: zeilenhash-pinende Ratchet-Baseline `FinanceManager.Tests/Web/Security/csp-inline-js-baseline.json` (5 gehashte Zeilen: 3 in `financeManager.js`, 2 in `attachments.js`). Jede neue oder veränderte Verstoßzeile schlägt fehl; Entfernen ist erlaubt und erwünscht. Damit bleibt der Schutz sofort voll wirksam, ohne Paketinhalte vorzuziehen. **Vorschlag:** diesen Mechanismus in den Plan als Übergangs-Ratchet aufnehmen (analog der `.razor`-Baseline).

### 3.2 Scope-Hinweis `auth.js`/`scroll.js`

Der planverbindliche JS-Guard-Scope `wwwroot/js/**/*.js` erfasst `auth.js` und `scroll.js` nicht, weil sie direkt unter `wwwroot/` liegen. Beide enthalten aktuell keinerlei Style-Artefakte (geprüft). **Vorschlag:** den Scope im Plan um diese beiden Dateien erweitern oder sie nach `wwwroot/js/` verschieben; bis dahin dokumentiert ohne Guard-Abdeckung.

### 3.3 Keine Produktivmigration

Gemäß Auftrag wurden keine Inline-Styles der Pakete 2–7 migriert, keine Policy-Änderung, keine LoadingBar-/Reconnect-Produktivimplementierung. Der `crypto.getRandomValues`-Stub existiert ausschließlich im Baseline-Capture-Kontext. Die einzige produktive Verhaltensänderung ist das Vorhandensein von `window.fmCssVars` (inert ohne Komponentenaufruf) und die neuen ungenutzten CSS-Klassen — keine visuelle Abweichung.

## 4. Ausgeführte vs. blockierte Nachweise

Ausgeführt (vollständig, ohne Einschränkung):

- `dotnet build` der Projektmappe (0 Fehler),
- vollständiger `dotnet test FinanceManager.Tests`: **3235/3235 grün** (enthält die 12 Guard-Tests, 8 Interop-Tests, 9 Width-/Paletten-Tests, `RazorRootAbsolutePathTests` und die Budget-Export-Regressionstests),
- Node-Validierungstests `scripts/fm-css-vars.test.mjs`: **11/11 grün** (`node --test`),
- CSSOM-Gate: **GO in chromium (msedge), firefox und webkit** — alle zwölf Checks je Engine (`evidence/cssom-gate-result.json`),
- visuelle Baseline: **vollständig in allen drei Engines erfasst** — jeweils 14 Captures (7 Routen Desktop, 5 Routen Mobile, LoadingBar Desktop+Mobile) ohne einzelnen Fehler, unter `evidence/baseline/<engine>/` mit `measurements.json` und Screenshot-SHA-256-Hashes sowie `baseline-manifest.json` mit `engine`-Dimension; LoadingBar-Geometrie engineübergreifend verifiziert (top 0, Höhe 3 px, z-index 1200, opacity 1 im gestarteten Zustand, Farbe deterministisch Palettenindex 0).

Blockiert/eingeschränkt in dieser Umgebung:

- **Nichts blockiert.** Hinweis zur Ablage: die Baseline-Referenzartefakte (Screenshots, ca. 6 MB) liegen unter `docs/features/task/.../evidence/baseline/`. Gemäß Plan 6.4 werden große Binärdateien nicht dauerhaft eingecheckt; das Manifest mit Hashliste ist der versionierbare Nachweis. Vor dem ersten Commit dieses Branches ist zu entscheiden, ob die PNGs eingecheckt, als CI-/PR-Artefakt abgelegt oder per `.gitignore` ausgenommen werden — dieser Teilauftrag committet nichts.

## 5. Akzeptanzkriterien der Pakete 0/1 — Einordnung

- „Baseline-Artefakte existieren vor der ersten produktiven UI-Migration": erfüllt (drei Engines, vor jeder Migration).
- „CSSOM ist als Go oder No-Go entschieden": erfüllt — **GO** in allen drei Engines.
- „Guard schützt `.cs`-Markup weiterhin nachweisbar": erfüllt (Positive-Control am realen `SavingsPlansListViewModel`-Treffer plus permanenter Fixture-Control).
- „Kein Inventar- oder Baseline-Treffer wurde erhöht": erfüllt — Baseline sinkt von 838/67 auf 833/66 (4 OpenXML-Fehltritte hash-ausgenommen, 1 Kommentar normalisiert).
- Paket 1: „Bridge vollständig getestet" (Node-Validierung 11/11, Browser-End-to-End im Gate in drei Engines, Interop-Unit-Tests 8/8), „keine produktive Komponente musste migriert sein", „keine neue visuelle Abweichung" (nur inerte Infrastruktur).

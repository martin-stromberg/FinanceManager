# Plan-Review – Issue #672: `style-src 'unsafe-inline'` vollständig entfernen

**Status: `Offene Aufgaben vorhanden`**

Geprüft: aktueller Arbeitsbaum inklusive aller uncommitted Änderungen (Stand der Prüfung),
Commits `220630cd` und `d7861146` auf dem Feature-Branch, Basisbranch `staging`.
Gegenstände: `plan.md` (Definition of Done §15, Pakete 0–11), `requirement.md` (Akzeptanzkriterien §8), Inventur.

---

## 1. Positivbefunde (planmäßig umgesetzt)

- **CSP-Kernziel erreicht (ungecommitted):** `FinanceManager.Web/Services/SecurityHeadersPolicy.cs:21` liefert
  `style-src 'self'` ohne `'unsafe-inline'`, ohne `style-src-attr`, ohne Hashes. Hilfe-CSP, `script-src`-Nonce
  und `upgrade-insecure-requests`-Entscheidung unberührt.
- **Null-Ratchet:** `csp-inline-style-baseline.json` ist leer (`"files": {}`) mit Nullbestand-Semantik.
- **Markup-Nullbestand:** kein einziger `style\s*=`-Treffer mehr in `Components/` und `ViewModels/` (Razor wie `.cs`);
  in `BudgetReportExportService.cs` verbleiben nur 3 `var style =`-C#-Variablenzeilen plus die gehashten OpenXML-Zeilen.
- **Guards:** `CspInlineArtifactGuardTests` enthält OpenXML-SHA-256-Zeilenhashes (inkl. Zeile 774),
  permanente Positive-Control `SavingsPlansListViewModel`, Negative-Controls für veränderte Zeilen,
  JS-Guard mit Positive-/Negative-Controls für alle sechs Mustergruppen und zwei hash-registrierte
  Ausnahmezeilen (LoadingBar-Farbsetter, Bridge-interne Zeile). Scanabdeckung aller `wwwroot/js/**/*.js` selbst getestet.
- **CSSOM-Gate: Go.** `evidence/cssom-gate-result.json` belegt alle 12 Checks in allen drei Engines
  (Chromium/Firefox/WebKit), inklusive blockierter Inline-Kontrollprobe und Bridge-Validierung/Idempotenz/Cleanup.
- **Bridge:** `fm-css-vars.js` + `FmCssVarsInterop` vorhanden; Whitelist-Architektur plangemäß.
- **LoadingBar:** lokale Komponente `Components/Shared/LoadingBar.razor`, `LoadingBarService`, `LoadingBarOptions`,
  `app.LoadingBar.css` vorhanden; `msTools.Web.Blazor`-Paketreferenz entfernt (nur `msTools.Updater` verbleibt, plangemäß);
  `data-fm-loading-bar`, `data-loading-colors`, Sequenzzähler, Reflow-Neustart, Farbsetter als einzige gehashte
  `setProperty`-Ausnahme (`financeManager.js:53`). `Docs/maintenance/mstools-web-blazor-integration.md` dokumentiert
  die lokale Implementierung inklusive Parameter-/Options-Kompatibilitätsgrenze.
- **Download/Clipboard:** `a.hidden = true` (`financeManager.js:305`) und `.fm-offscreen` (`financeManager.js:552`,
  definiert in `app.css:1334`) — kein registrierter `element.style.*`-Sonderfall außer den zwei gehashten Zeilen.
  Keine Guard-verbotenen Muster in produktivem JS gefunden.
- **Reconnect-UI (Paket 10, uncommitted):** `ReconnectModal.razor` serverseitig in `App.razor` im
  Nicht-Hilfe-Block vor `blazor.web.js`; alle sieben Zustandsklassen in `app.ReconnectModal.css` vorhanden
  (hide/show/retrying/failed/paused/resume-failed/rejected) plus `theme.Dark.ReconnectModal.css`;
  `fm-reconnect-modal.js` ohne Inline-Handler, idempotent, `components-reconnect-state-changed`-Auswertung;
  resx de/en vorhanden; bUnit-, Integrations- und statische JS-Tests laut `implementation-notes-p10.md` grün.
- **Drei-Engine-Disconnect-Nachweis (gegen gelockerte CSP):** Theory über Chromium/Firefox/WebKit grün,
  `failed`-Pfad Chromium grün (6-min-Retry-Budget), dokumentiert inkl. begründeter Abweichung von `setOffline`.
- **Visuelle Baselines:** enginebezogen in allen drei Engines erfasst **vor** der Migration
  (Baseline-Commit `69378b07` vor Migrations-Commit), mit `crypto.getRandomValues`-Stub-Deterministik,
  same-engine-Vergleich in `evidence/post-migration/comparison-report.{json,md}` inklusive Diff-Regionen-Analyse.
- **Width-Token-Inventar:** `width-token-inventory.md` vollständig (91 `ListColumn`-Aufrufe).
- **E2E-Testoberfläche erweitert:** `CspHardeningPlaywrightTests` deckt Login/Logout, QuickEdit,
  Attachment-Upload/Download, Setup-Backup, Import, Export-Download, BudgetReport-Chart ab; `ReconnectModalPlaywrightTests` neu.

## 2. Offene Aufgaben

### Blockierend (Regressionen / fehlende Nachweise)

- [ ] **Unbeabsichtigte visuelle Regressionen sind behoben, aber der Nachweis fehlt.** Der same-engine-Vergleich
  (`evidence/post-migration/comparison-report.md`) weist in allen drei Engines `UNEXPLAINED-REGRESSION` aus:
  `list-accounts-desktop` (rechte Zahlenausrichtung verloren, Spezifitätsproblem `.fm-align-right` vs. `.fm-table td`)
  und `reports-dashboard-edit-mobile` (Filter-Selects strecken auf volle Breite). Die CSS-Fixes existieren
  uncommitted (`app.GenericPages.css` Spezifitäts-Erhöhung, `app.ReportDashboard.css` `align-items: stretch` entfernt),
  aber es gibt **keine erneute Nachmessung und keinen Vergleichsbericht**, der die Regressionen als behoben belegt.
  `evidence/post-final/` enthält nur Screenshots/Messungen auf dem Stand **vor** den Fixes (Commit `d7861146`)
  und keinerlei `comparison-report`. Gemäß Plan §6.4 blockiert eine unbeabsichtigte Regression den Paketabschluss.
  → Nachmessung + same-engine-Vergleich in allen drei Engines erzeugen, Ergebnis klassifiziert dokumentieren.
- [ ] **Disconnect-/Reconnect-Nachweis unter finaler CSP fehlt.** Die grünen Läufe in
  `implementation-notes-p10.md` wurden gegen die noch gelockerte CSP geführt; die Policy-Verschärfung ist erst
  danach (uncommitted) erfolgt. Plan Paket-10/11-Akzeptanz und DoD #19 verlangen den gleichen Test unter finaler
  CSP grün in mindestens Chromium/Edge. → `ReconnectModalPlaywrightTests` unter finaler CSP ausführen und belegen.
- [ ] **E2E-/Unit-Testmatrix unter finaler CSP nicht belegt.** Es liegt keine Dokumentation vor, dass
  `CspHardeningPlaywrightTests`, `LoadingBarPlaywrightTests`, Unit-/Integrations- und bUnit-Tests nach der
  Policy-Verschärfung (uncommitted) gelaufen sind. DoD #12/#13/#17 verlangen grüne Läufe und expliziten
  PR-Vermerk. → Vollständige Matrix ausführen und Ergebnisse dokumentieren.
- [ ] **Kontrollierter Negativtest (Paket 11.7) nicht nachweisbar.** Es existiert `InjectedInlineScriptWithoutNonce_IsBlocked`
  (script-src, aus #653) und die Kontrollprobe im CSSOM-Gate (Testfixture, Vormigrationsstand), aber kein
  belegter Negativtest, dass ein test-only eingefügtes Inline-**Style** unter der finalen Produktiv-CSP blockiert wird.
  → Test ergänzen oder vorhandenen Nachweis explizit verlinken.

### Planabweichungen / Lücken in der Nachweisabdeckung

- [ ] **Baseline-Routenumfang unvollständig.** Plan §6.2 fordert verbindlich: eine **vorhandene** Account-Detailseite
  (nicht nur `/card/accounts/new`), `/reports/dashboard?edit=true` **mit mindestens einem Overlay-Zustand**, einen
  **MCP-Zustand** (`/card/mcp-accesses/{id}` mit seeded Pending-Access) und einen **Attachments-/Upload-Bereich**.
  Alle vier fehlen im Baseline-Manifest in allen drei Engines (14 statt der geforderten Routen). Damit fehlen auch
  die Nachmessungen genau der größten Migrationscluster (MCP: 317 von ~830 Treffern). → Entweder Baselines/Nachmessungen
  ergänzen oder die Reduktion als einzeln begründete, freigegebene Abweichung dokumentieren (der Plan sieht keine
  Reduktion vor).
- [ ] **Commit-Struktur weicht vom Plan ab.** Der Plan schreibt für Paket 4 mindestens zwei getrennte Commits
  (ReportDashboard/BudgetReport) und für die Pakete 5 und 7 verbindliche Unterpaket-Commits (5.0, 5a–5f, 7a–7f) vor.
  Umgesetzt wurde in zwei großen Commits (`220630cd` Grundlagen, `d7861146` gesamte Migration inkl. LoadingBar).
  Die inhaltlichen Abschlusskriterien sind erkennbar erfüllt, die verbindliche Reviewbarkeits-Struktur jedoch nicht;
  dies ist im PR als Abweichung zu deklarieren.
- [ ] **Clipboard-E2E (Plan §11.4 Nr. 9) nicht nachweisbar.** Kein Test gefunden, der den migrierten
  `financeManager.copyText`-Pfad (`.fm-offscreen`-Fallback) auslöst. → Test ergänzen oder Gleichwertigkeitsnachweis dokumentieren.

### Abschlussarbeiten (noch nicht begonnen bzw. uncommitted)

- [ ] **Release Notes nicht aktualisiert.** `Docs/RELEASE_NOTES.md` beschreibt weiterhin den #653-Zwischenstand
  („Inline styles temporarily remain … issue #672"); der #672-Eintrag gemäß Plan §13.3 fehlt.
- [ ] **Konsolidierte Abweichungsliste fehlt.** Einzelabweichungen sind verstreut (comparison-report.md,
  implementation-notes-p10.md §4), aber die verbindliche Gesamtliste mit Komponente/alt/neu/Grund/Effekt/Freigabe
  je Eintrag (Plan §12.3) existiert nicht als eigenes Artefakt.
- [ ] **Uncommitted Arbeitsstand einchecken.** Die finale CSP-Verschärfung, `SecurityHeadersTests`-Umstellung,
  Reconnect-UI (Paket 10), Regression-Fixes und Guard-Anpassungen liegen vollständig uncommitted im Arbeitsbaum;
  zudem ist unklar, ob die uncommitted Änderung an `McpSecurityOverviewPanel.razor` (+5 Zeilen) eine begonnene,
  unabgeschlossene Korrektur ist — vor Commit zu prüfen.
- [ ] **Feature-Doku/README/Hilfe:** `todo.md` Schritte 12–12c (Dokumentation, README, Release Notes) sowie der
  Abschlusscommit stehen noch aus.

## 3. Bewertung im Überblick

| Prüffrage | Ergebnis |
|---|---|
| `style-src 'unsafe-inline'` vollständig entfernt? | Ja (uncommitted); keine `style-src-attr`/Hash-Ausweichung |
| Null-Ratchet/Guards ausreichend? | Ja — Baseline leer, OpenXML-Hashes + Positive/Negative-Controls + JS-Guard mit zwei gehashten Ausnahmen plangemäß |
| Dynamische CSSOM-Nutzung abgesichert? | Ja — Drei-Engine-Gate Go, Whitelist-Bridge, Guards; Live-DOM-Testunterscheidung implementiert |
| LoadingBar-Vertrag erfüllt? | Ja — lokale Reimplementierung vollständig, Paket entfernt, Verhaltenstests vorhanden; Final-CSP-Lauf noch offen |
| Reconnect-UI-Vertrag erfüllt? | Implementierung ja (alle 7 Zustandsklassen, UserSpecifiedDisplay-Pfad, de/en); Final-CSP-Nachweis noch offen |
| Visuelle Nachweise ausreichend? | Nein — zwei Regressionen ohne Behoben-Nachweis; Baseline-Routenumfang unvollständig; kein post-final-Vergleich |
| Alle geforderten Nachweise vorliegend? | Nein — Final-CSP-E2E-Matrix, Negativtest, Clipboard-E2E, Release Notes, Abweichungsliste fehlen |

## Abschlussbewertung nach Iteration (2026-12-08)

Die in der ersten Review-Iteration geforderten fehlenden Nachweise wurden nachgezogen. Die finale Same-Engine-Matrix umfasst 19 Zustände je Browserfamilie in Chromium/Edge, Firefox und WebKit. Alle Geometrien sind identisch; keine unklassifizierte Pixelabweichung verbleibt. Die beiden tatsächlichen Regressionen (mobile Filterzeile, rechtsbündige Tabellenzellen) wurden behoben und in der finalen Nachmessung bestätigt. Die CSP-/E2E-Nachweismatrix einschließlich Quick-Edit, Upload/Download, Setup/Import, Chart, LoadingBar, Reconnect und Negativtests ist auf dem finalen Produktivcode grün. Die WebKit-CSP-Meldungen wurden als reproduzierbares Playwright-Screenshot-Artefakt klassifiziert und nicht als Anwendungsverletzung gewertet.

Status: **abgenommen**.

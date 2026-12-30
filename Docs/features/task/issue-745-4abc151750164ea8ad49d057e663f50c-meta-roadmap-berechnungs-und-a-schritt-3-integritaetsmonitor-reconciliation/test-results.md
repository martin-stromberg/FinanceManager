# Testergebnisse und Abnahmebefunde

## unbewiesen

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._ Trotz der bestandenen Abnahmen R1–R7 bleiben die folgenden Punkte ausdrücklich nicht bewiesen:

- **Externe Verifikation im bereitgestellten Zielstand mit echten Bestandsdaten:** Der erste Deployment-/Pre-Release-Lauf auf dem Zielsystem ist bewusst Projektschritt 7 vorbehalten und wurde in dieser Schritt-Abnahme nicht ausgeführt. Beleg: `plan.md`, Datenflusskette G1/G14 und Nachweisumgebung S5; in den Abschnitten R1–R7 liegt kein Zielsystemlauf vor.
- **Produktionsparität:** Alle Läufe erfolgten auf der Windows-Entwicklungsmaschine mit dateibasiertem SQLite/WAL, synthetischen Daten und ohne Zielhosting, Zielplattform, gewachsenen Datenbestand oder reale Mehrbenutzerlast. Beleg: `plan.md`, Abschnitt „Produktionsparitäts-Delta“, sowie die Umgebungsangaben der R5/R6/R7-Abschnitte unten.
- **Dauerbetrieb und Zeitränder:** Betrieb über mehr als die rund 150 Minuten des korrigierten Gatters, Speicherentwicklung über Tage, Zeitumstellung, reale Last und die 24-Stunden-Wiederholregel in echter Kalenderzeit sind nicht bewiesen. Beleg: `plan.md`, Abschnitt „Trotz Gatter unbewiesen“.
- **Physischer Wirt-Neustart, Strom-/Netzverlust des Wirtes:** F1/F2 sind Prozessende- bzw. Kaltstart-Simulationen; F15 ist eine Browser-/Proxy-Verbindungsunterbrechung. Ein physischer Neustart oder Netzverlust der gemeinsam genutzten Entwicklungsmaschine wurde nicht injiziert. Beleg: `plan.md`, Fehler-Injektionen F1/F2/F15 und Tabelle „Nicht anwendbar / nicht ausgeführt“.
- **Fehlende Sonde / still falsch-negativer Vergleich (akzeptierte Restlücke P3):** Es existiert bewusst keine wiederkehrende künstliche Divergenz (Sonde) im produktiven Datenbestand, mit der ein still falsch-negativer Vergleich im Betrieb erkannt werden könnte; die Sonde ist als Scope-Ausschluss 7 ausdrücklich ausgeschlossen, weil sie Finanzdaten verfälschen oder Anwender mit Testmeldungen belasten würde — vom Anwender am 2026-12-28 bestätigt, Variante A. Folge: Ein Monitor, der erfolgreich läuft, aber fälschlich nie einen Befund findet, hat im Betrieb keine eigene Ausfallsignatur. Der Watchdog erkennt fehlende und fehlerhafte Durchläufe, nicht aber diesen still falsch-negativen Vergleich; fällt Prozess oder Datenbank vollständig aus, kann die Anwendung dies ebenfalls nicht selbst melden. Diese vom Anwender akzeptierte Restlücke bleibt unbewiesen und wird nicht geschlossen. Beleg: `plan.md`, Scope-Ausschluss 7 und Abschnitt „Sonde und Alarmweg“, „Akzeptierte Restlücke“.
- **Probabilistische Konflikt- und Rauschreserven:** Race-, Sperr- und Konfliktverhalten ist durch einzelne deterministisch ausgeführte Tests belegt, nicht durch eine statistisch ausgewertete Wiederholungskampagne. Ebenso ist die Lastmessung trotz bestandenem R6-Lauf weiterhin cross-run-empfindlich; R4/R5 dokumentieren die Messstreuung, R6 ist ein einzelner formal bestandener back-to-back-Lauf. Belege: Abschnitte „Task 178“ der Runden R4/R5/R6 unten.
- **Revisionssichere Identität des uncommitteten Produktstands:** Die Abnahme benennt HEAD plus finalen uncommitteten Produktstand; der uncommittete Dateizustand selbst ist nicht durch einen Commit-Hash vollständig revisionssicher eingefroren. Beleg: Kopfzeile „Geprüfte Stände“ sowie die Abschnitte R5/R6/R7.
- **Gatter-Evidenzgrade:** Der befundfreie erste Monitorpass ist wegen des bewusst fehlenden Erfolgslogs nur indirekt belegt; periodische Health/PID-Proben enden formal bei Minute 130, die verlängerte Beobachtung stützt sich danach auf Watcher-Kette und selbstbewiesendes Alarm-Artefakt. Belege: Abschnitt „Kalenderzeit-Gatter R7“, Claim (a), und Abschnitt „Evidenzprüfung Task 181“, Einschränkungen 1–2.

## kaputt

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._

- **Keine bekannten schrittbezogenen Produktdefekte im finalen Abnahmestand.** Der finale Code-Review endet mit „Keine Befunde“ (`review-code.md`), der finale Usability-Review endet mit „Keine Befunde“ (`review-usability.md`), und die maßgeblichen finalen Suiten sind grün: 4289/4289 Unit-/Komponententests, 289/289 Integrationstests, 54/54 Node-Tests und 369/369 E2E-Tests (Abschnitt R5, Task 175); die finale Lastmessung ist bestanden (Abschnitt R6); Task 181 ist gegen den korrigierten Plan bestanden (Abschnitt „Evidenzprüfung Task 181“).
- Historische Abnahme- und Reviewbefunde (Textkonflikt, Port-/Fixture-Kollisionen, CSP-Doppelzeile, Rohdaten-Umbruch, Chromium-/Frame-Blockade, Kontokarten-Latenzschwanz, Zurücknavigation, Dismiss-Kontrast) sind in den jeweiligen Iterationsabschnitten als korrigiert und anschließend grün nachgewiesen dokumentiert. Sie sind keine offenen Defekte mehr.
- Die nicht als Defekt gewerteten, bewusst akzeptierten Restrisiken (keine künstliche Sonde, Zielplattform- und Dauerbetriebslücken, bestehendes EF-Migrationssperren-Betriebsrisiko) stehen unter „unbewiesen“ bzw. „unbekannt“ und werden hier nicht als `kaputt` ausgewiesen, weil kein finaler Produktfehler belegt ist.

## unbekannt

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._

- **Echter Bestand:** Anzahl, Ursache und Verteilung real divergierender Konten, reale Laufzeit des ersten Abgleichs und das Verhalten gegenüber echten Altdatenbanken/Alt-Backups sind unbekannt; geprüft wurden synthetische und präparierte Bestände. Beleg: `plan.md`, Stabilitätsbilanz/Restlücken und Nachweisumgebung S5.
- **Zielbetrieb:** Verhalten unter der tatsächlichen Hosting-Form, Plattform, Rechte-/Dateisystemkonstellation, operativen Restore-Praxis und realen Mehrbenutzerlast ist unbekannt. Beleg: `plan.md`, „Produktionsparitäts-Delta“.
- **Betriebsrisiko EF-Migrationssperre:** Das im Plan beschriebene bereits bestehende Risiko eines zurückbleibenden `__EFMigrationsLock` nach einem harten Abbruch im regulären Migrationsweg wurde nicht provoziert; seine Beobachtung am Zielstand ist Projektschritt 7 vorbehalten. Beleg: `plan.md`, Abschnitt „Seiteneffekte und Risiken“.
- **Langzeitverhalten:** Speicher-/Handle-Entwicklung, Benachrichtigungsaufkommen über Tage und das Verhalten über Zeitumstellungen hinweg sind unbekannt. Beleg: `plan.md`, „Trotz Gatter unbewiesen“.
- **Nicht provozierte Infrastrukturausfälle:** Wirt-Neustart, Stromverlust, Netzverlust des Wirtes und vollständiger Datenbank-/Dateisystemausfall außerhalb der dokumentierten SQLite-Sperr- und Prozessende-Injektionen sind unbekannt. Beleg: `plan.md`, Fehler-Injektionen und Tabelle „Nicht anwendbar / nicht ausgeführt“.

Datum: 2026-12-30  
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-3-integritaetsmonitor-reconciliation`  
Geprüfte Stände: Erstabnahme R1 auf HEAD `368e76b71867aab1cdefb88249f753a4bd430df5` plus dem damaligen uncommitted Arbeitsstand; erneute Abnahmerunde R2 auf HEAD `c1fbea055304e4f098938d0df7d96ea32f9787e9` plus dem damaligen uncommitted Arbeitsstand; erneute Abnahmerunde R3 auf HEAD `e7157f9d029c306333cbba4feb179bfbee82b892` plus dem damaligen uncommitted Arbeitsstand; erneute Abnahmerunde R4 auf HEAD `afc0c8fc6430bca1ee7df4b099ad6c5c68cd6031` plus dem finalen uncommitted Arbeitsstand; die nachfolgenden Runden R5/R6 auf dem jeweils in den Abschnitten dokumentierten uncommitted Arbeitsstand; Kalenderzeit-Gatter R7 auf HEAD `ce60d332736f47c20ba84262446bc54ec913a041` plus dem finalen uncommitted Produktstand

**Aktueller Abnahmestand:** Maßgeblich ist die datierte Evidenzprüfung am Ende dieser Datei gegen den korrigierten Plan: Task 180 erledigt und Task 181 **bestanden**; die ursprüngliche negative formale Gatterbewertung bleibt als Verlauf korrekt dokumentiert. Die Tasks 175/176/177/178/179 sind von den Runden R5/R6 her bestanden. Die Abschnitte R1–R7 und die Implementierungsiterationen bleiben als Verlauf erhalten.

## Gesamtergebnis der Erstabnahme R1 (historisch)

**Abnahme nicht bestanden bzw. blockiert.** Die vollständige E2E-Suite ist auf dem finalen Stand rot, ein Regressionstest ist einzeln reproduzierbar rot, die Screenshot-Matrix belegt kein helles Theme, und die aktivierte Lastmessung konnte weder für Baseline noch für Finalstand ein Messartefakt erzeugen. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet.

Die roten Browserläufe sind großteils von einer schweren lokalen Chromium/Playwright-Rahmenbedingung überlagert: Selbst eine statische Minimal-Schaltfläche ohne Anwendungscode bleibt in `ClickAsync` bei „waiting for element to be visible, enabled and stable“ stehen, und `requestAnimationFrame`-Proben liefern in der gleichen Umgebung keine rechtzeitigen Callbacks. Das erklärt den breiten Querschnitt der Timeouts, macht die Abnahme aber nicht grün: Mindestens ein fachlicher Assertionsfehler ist unabhängig davon deterministisch, und die geforderten Nachweise liegen nicht vor.

## Task 175 — Build und alle Testsuiten

| Prüfung | Ergebnis | Nachweis |
|---|---:|---|
| `dotnet build FinanceManager.sln -c Debug` | **0 Fehler, 49 Warnungen**, Exit 0, 14 s | `/tmp/fm-issue745-acceptance/solution-build.log`; Ende `2026-12-29T15:19:28Z` |
| Unit-/Komponenten-/Guardtests `FinanceManager.Tests` | **4251/4251 grün**, Exit 0, 3 m 52 s | `FinanceManager.Tests/TestResults/test-results-regular-tests.trx`; `/tmp/fm-issue745-acceptance/unit-tests.log` |
| Integrationstests `FinanceManager.Tests.Integration` | **289/289 grün**, Exit 0, 11 m 27 s | `FinanceManager.Tests.Integration/TestResults/test-results-regular-integration.trx`; `/tmp/fm-issue745-acceptance/integration-tests.log` |
| Node-Tests | **54/54 grün**, Exit 0 | `/tmp/fm-issue745-acceptance/node-tests.log` |
| Vollständige E2E-Suite | **317 bestanden, 52 fehlgeschlagen, 0 übersprungen von 369**, Exit 2, 35 m 22 s | `FinanceManager.Tests.E2E/TestResults/test-results-e2e-tests.trx`; `/tmp/fm-issue745-acceptance/e2e-tests-final.log` |

Der maßgebliche vollständige E2E-Lauf lief von `2026-12-29T14:42:41Z` bis `15:18:05Z` nach Bereinigung zuvor verwaister `chrome-headless-shell`-Prozesse und ohne Tracing-/Artifact-Umgebung. Ein früherer grün wirkender 341/341-Text stammt aus einem unsauber abgebrochenen Tracing-Kontext und wurde nicht als Abnahmenachweis verwendet.

### E2E-Fehlerklassifikation der 52 Fehler

1. **Deterministischer fachlicher/vertraglicher Assertionsfehler (1):**
   - `AccountIntegrityNotificationTests.BalanceDivergence_ShouldNotifyOwner_WithoutCorrectingTheAccount` erwartet den Teilstring `"deviates"` (`FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityNotificationTests.cs:56`).
   - Produkt/Ressourcen liefern `"differs"` (`FinanceManager.Web/Resources/Pages.resx:3986`, `.en.resx:3986`); die tatsächliche Meldung lautet „The stored balance of account GiroLegacy differs …“.
   - Dieser Test kann auf dem geprüften Stand nicht grün werden. Ob Produkt- oder Testtext falsch ist, muss der Implementierungsstrang entscheiden; als Abnahmeagent wurde nichts korrigiert.

2. **Reproduzierbare Browser-/Frame-Stabilitätsblockade (dominante Klasse):**
   - 28 Fehler enthalten `Locator.ClickAsync` mit „waiting for element to be visible, enabled and stable“; weitere `FillAsync`/`CheckAsync`/`WaitForAsync`/`WaitForResponseAsync`-Timeouts sind gleichartig betroffen.
   - Die isolierte Wiederholung von `BlazorServerSyncPlaywrightTests` nach der Gesamtsuite blieb rot: **2/6 grün, 4/6 rot**, Exit 2 (`test-results-diagnostic-blazorsync.trx`). Die vier roten kontrollierten Positivfälle warten auf `Page.WaitForFunctionAsync` in `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs:175`.
   - Eine app-freie Minimalprobe außerhalb des Repositories zeigte dasselbe: Eine statische Schaltfläche kann nicht geklickt werden, weil Playwright keine stabile Framefolge sieht; `requestAnimationFrame`-Proben endeten wiederholt im Timer-Fallback (`raf0` bis `raf4` jeweils `-1`). Die Probe scheiterte mit Microsoft.Playwright 1.66.1 und zusätzlich auch mit 1.65.2, mit gebündeltem Chromium und Edge, mit und ohne die zentralen Zusatzargumente; auch ein headed Versuch blieb negativ. Logs: `/tmp/fm-issue745-acceptance/pwrepro-click-166.txt`, `pwrepro-click-165.txt`, `pwrepro-click-matrix-165.txt`, `pwrepro-raf*.txt`.
   - Damit ist die breite Fehlerflut nicht als fachlicher Produktbefund in jedem Einzelfall zu lesen, sondern primär als lokale Browser-/Host-Rahmenbedingung. Sie ist trotzdem abnahmeblockierend, weil die geforderten Browsernachweise nicht erbracht werden können.

3. **Parallel-/Port-Infrastruktur (11 server-exited-early bzw. fixture-init-Fehler):**
   - Mehrere fixture-schwere Tests scheiterten bereits in der Fixture-Initialisierung mit „The Playwright test server exited early“; im Gesamtlog kommen `address already in use` 132-mal und „server exited early“ 11-mal vor.
   - Erste sichtbare Kollisionen betrafen u. a. `https://127.0.0.1:61101` und `http://127.0.0.1:61102`. Die vorhandene Bind-Retry-Logik reichte im parallelen Gesamtlauf nicht aus.
   - Betroffen waren u. a. die sechs `AccountReconciliationVisualEvidenceTests` und vier `AccountReconciliationUpgradeTests` durch `ReconciliationUpgradeLifecycleFixture`-Initialisierung sowie ein Integritätsmonitortest.

4. **Weitere Einzelbefunde:**
   - `CspHardeningPlaywrightTests.AttachmentUploadDownload_HasNoCspViolations` scheiterte an einer Strict-Mode-Verletzung: Der Dateiname kam in zwei passenden Tabellenzeilen vor. Das ist kein reines Frame-Timeout und muss separat analysiert werden.
   - Einzelne Warte-/Response-Timeouts ohne Klick (`RibbonGroupOrderPlaywrightTests`, `LinkedActionsEffectiveValuePlaywrightTests`, `SessionExpiryPlaywrightTests`) sind nicht eindeutig zugeordnet; sie fallen in die gleiche Browser-/Serverinstabilität, bleiben aber als Einzelbefunde zu prüfen.

## Task 176 — Regressionseinzelbelege

| Test | Ergebnis | Nachweis |
|---|---:|---|
| `SecurityPriceErrorRecoveryTests` | **3/3 grün**, Exit 0, 3 s | `FinanceManager.Tests/TestResults/test-results-regression-securityprice.trx`; `/tmp/fm-issue745-acceptance/regression-securityprice-final.log` |
| `SecurityTrendReversalE2ETests` | **2/3 grün, 1/3 rot**, Exit 2, 33,8 s | `FinanceManager.Tests.E2E/TestResults/test-results-regression-securitytrend.trx`; `/tmp/fm-issue745-acceptance/regression-securitytrend.log` |

Der rote Fall `SetupNotificationsTab_TrendReversalCheckbox_PersistsToggle` scheitert bereits am Aufklappen des Benachrichtigungsbereichs: `Locator.ClickAsync` wartet 10 s auf „visible, enabled and stable“ (`SecurityTrendReversalE2ETests.cs:221`). Das ist dieselbe isoliert reproduzierbare Browser-Frame-Blockade und kein Nachweis einer fachlichen Trendumkehr-Regression; zugleich ist der geforderte grüne Einzelbeleg nicht erbracht.

## Task 177 — Screenshot-Sichtung hell/dunkel, Desktop und mobil (ursprüngliche, später durch die Anwenderentscheidung präzisierte Fassung)

### Aktualität und Teststand

Gezielter aktueller Lauf von `AccountReconciliationVisualEvidenceTests` (`2026-12-29T15:52:10Z` bis `15:55:50Z`):

- **1/6 grün, 5/6 rot**, Exit 2; TRX `FinanceManager.Tests.E2E/TestResults/test-results-visual-evidence-current.trx`, Log `/tmp/fm-issue745-acceptance/visual-evidence-current.log`.
- Nur `PeriodDetails_ShouldCaptureResponsiveMatrix_WithoutHorizontalOverflow` lief grün und regenerierte die vier Perioden-PNGs um etwa 16:55 lokaler Zeit.
- Die anderen fünf Zustände scheiterten bereits beim Login-Klick an derselben Stabilitätsblockade (`AuthGateway.cs:126`). Ihre PNGs stammen weiterhin aus dem älteren Implementierungslauf um etwa 11:58 lokaler Zeit und sind **keine aktuellen finalen Abnahmebilder**.

### Objektiver Light/Dark-Befund

Alle zwölf Light/Dark-Paare sind **byte- und pixelidentisch** — auch die frisch regenerierten Periodendateien. Beleg: `/tmp/fm-issue745-acceptance/screenshot-pair-comparison-current.txt`.

Ursache im geprüften Stand:

- `FinanceManager.Web/Components/App.razor:92` rendert fest `<body class="dark-mode">`.
- Dieselbe Datei lädt alle `theme.Dark*.css` unbedingt.
- `FinanceManager.Web/wwwroot/css/theme.Dark.css:8` setzt global `color-scheme: dark`; Zeile 42 formatiert `html, body` unabhängig vom Playwright-`ColorScheme`.
- Es gibt keine erkennbare helle Theme-Variante, die durch `ColorScheme.Light` aktiviert würde.
- Der feste Dark-Mode ist bereits im Baseline-Commit `17b47cfdad` vorhanden und daher keine neue Regression dieses Branches. Der Mangel liegt hier primär in der Nachweis-/Testkonstruktion von Task 173: Playwright schaltet `ColorScheme`, die Anwendung bleibt aber bewusst dunkel.

Damit belegen die Dateien zwar dunkle Darstellungen, aber **keine hell/dunkel unterscheidbare Matrix**. Der Abnahmeumfang „hell/dunkel“ ist nicht erfüllt.

### Manuelle Sichtung der vorhandenen Bilder

Kontaktbögen: `/tmp/fm-issue745-acceptance/contact-desktop.png` und `contact-mobile.png`.

Positive Beobachtungen der dunklen Darstellung:

- Desktop: ruhige, konsistente Karten-/Tabellenstruktur; keine sichtbaren horizontalen Überläufe; Benachrichtigungen, Protokollzusammenfassung und Periodentabelle sind grundsätzlich lesbar.
- Mobil: die Protokollliste wird in vertikale Karten überführt; Konto, Herkunft, Salden, Differenz, Status und Abweichungszähler bleiben vollständig sichtbar. Die Periodendetails werden ebenfalls vertikal gelesen und erzeugen keinen horizontalen Überlauf.
- Warn-/Fehlerkarten sind farblich deutlich, aber nicht grell; die Leerzustandsseite ist verständlich und frei von erfundenen Daten.

Einschränkungen/visuelle Befunde:

- Alle Bilder sind dunkel; die beabsichtigte Light-Variante ist faktisch nicht vorhanden.
- Auf dem aktuellen Desktop-Periodendetail wird der unlesbare Rohdaten-Nachweis in der Tabelle als `unreadable (stored value: …` abgeschnitten. Der erläuternde Text verspricht, den originalen Datenbankinhalt in Klammern zu zeigen; im sichtbaren Bild ist dieser Inhalt nicht vollständig erkennbar.
- Die mobile Protokollzusammenfassung ist lesbar, wirkt aber durch die starke Einrückung der Werte unter den Labels wenig tabellarisch; dies ist eher eine Usability-Beobachtung als ein harter Abnahmebefund.

## Task 178 — Aktivierte Lastmessung gegen den Ausgangsstand

Vorbereitung:

- Temporärer Baseline-Worktree: `D:\Repositories\softwareschmiede\issue745-baseline-17b47cfdad`, Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585`.
- Der dokumentierte kopierte Messstand wurde dort gebaut: **0 Fehler, 156 Warnungen**, Exit 0, 22,35 s (`/tmp/fm-issue745-acceptance/baseline-build-attempt1.log`).

Aktivierte Ausführungen mit `FM_E2E_PERFORMANCE=1`:

| Lauf | Ergebnis | Nachweis |
|---|---:|---|
| Baseline-Worktree | **0/1 grün**, Exit 2 nach 48 s | `issue745-baseline-17b47cfdad/FinanceManager.Tests.E2E/TestResults/test-results-performance-baseline.trx`; `/tmp/fm-issue745-acceptance/performance-baseline.log` |
| Finaler Implementierungsstand | **0/1 grün**, Exit 2 nach 52 s | `FinanceManager.Tests.E2E/TestResults/test-results-performance-final.trx`; `/tmp/fm-issue745-acceptance/performance-final.log` |

Beide Läufe erreichen nach dem Seeden und den API-seitigen Anfangsmessungen die erste Browser-Page-Messung und scheitern am Login-Klick mit derselben „visible, enabled and stable“-Blockade (`AccountIntegrityLoadMeasurementTests.cs:270`, `AuthGateway.cs:126`). Da das JSON-Artefakt erst am Ende geschrieben wird, existiert weder ein Baseline- noch ein Final-Messartefakt unter `artifacts/account-integrity-load`. Folglich konnten die geforderten Grenzen (Routen-Median/P95, Buchungsbudget, 500-ms-Schreiblatenzprobe, Neustartzeiten) **nicht bewertet** werden.

## Task 179 — Diff auf externe Kanäle, Pakete und root-absolute Pfade

Prüfbasis: `17b47cfdad`; Beleg `/tmp/fm-issue745-acceptance/diff-check.txt` und `csproj-diff.txt`.

Ergebnis: **kein neuer externer Kanal, keine neue Laufzeit-/Testpaketabhängigkeit und kein root-absoluter interner Pfad gefunden.**

Details:

- Geänderte Dependency-Manifeste: nur `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` und `FinanceManager.Tests/FinanceManager.Tests.csproj`.
- Deren Diff enthält keine `PackageReference`- oder npm-Abhängigkeitszeilen; die Änderungen sind Testdatenkopie (`legacy-backup-v3-pre-reconciliation.zip`) und `InternalsVisibleTo` für Integrations-/E2E-Tests.
- Keine untracked Dependency-Manifeste; `external/` und `NuGet.config` unverändert.
- Keine root-absoluten internen Kandidaten in geänderten/untracked Razor-, CS- oder wwwroot-Dateien.
- Einziger produktiver externer URL-Kandidat im Diff ist ein harmloser EF-Dokumentationskommentar (`https://aka.ms/efcore-docs-migrations-conflicts`) im generierten ModelSnapshot.
- `AccountReconciliationNotifier` und `AccountIntegrityNotifier` existieren und enthalten keine Netzwerkbegriffe; Benachrichtigungen bleiben interne Persistenz-/UI-Kanäle.

## Artefaktübersicht

Zentrale flüchtige Arbeitsnachweise liegen unter `/tmp/fm-issue745-acceptance` (physikalisch `C:\Users\Martin\AppData\Local\Temp\fm-issue745-acceptance`):

- `solution-build.log`, `unit-tests.log`, `integration-tests.log`, `node-tests.log`
- `e2e-tests-final.log`, `e2e-trx-analysis.txt`
- `regression-securityprice-final.log`, `regression-securitytrend.log`
- `visual-evidence-current.log`, `contact-desktop.png`, `contact-mobile.png`, `screenshot-pair-comparison-current.txt`
- `performance-baseline.log`, `performance-final.log`, `baseline-build-attempt1.log`
- Browserdiagnose: `diagnostic-blazorsync*.log`, `pwrepro-*.txt`

Repository-TRX-Dateien liegen in den jeweiligen `TestResults`-Verzeichnissen; die Screenshot-Matrix liegt unter `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation`.

## Erforderliche nächste Schritte vor jeder erneuten Abnahme

1. Den deterministischen `"deviates"`/`"differs"`-Konflikt fachlich entscheiden und auf Produkt- oder Testseite im Implementierungsstrang korrigieren.
2. Die lokale Chromium/Playwright-Frame-Blockade klären (Host/GPU/Occlusion/Playwright-Browserpfad) oder den Testharness so robust gestalten, dass statische Seiten nicht von fehlenden Animation Frames abhängen. Erst danach sind Browser-Abnahmen und Lastmessung aussagefähig.
3. Die Parallel-/Portkonflikte der serverbasierten Fixtures erneut analysieren; die vorhandenen fünf Bind-Retries reichten im Vollsuite-Parallelbetrieb nicht aus.
4. Die CSP-Strict-Mode-Doppelzeile separat untersuchen.
5. Vollständige E2E-Suite, beide Regressionstests, alle sechs Visual-Evidence-Tests sowie Baseline- und Final-Lastmessung erneut ausführen.
6. Erst nach grüner bzw. bewertbarer Abnahme Tasks 180–184 angehen. Das 130-Minuten-Kalenderzeit-Gatter wurde bis dahin ausdrücklich nicht begonnen.

---

## Korrekturiteration nach roter Abnahme (2026-12-29, Implementierungsstrang)

Dieser Abschnitt dokumentiert ausschließlich die Befunde und Nachweise der Korrekturiteration; die obige rote Erstabnahme bleibt unverändert gültig und wird erst durch eine erneute vollständige Abnahme abgelöst.

### 1. Textkonflikt `deviates`/`differs` — entschieden und korrigiert

Die Produktressource `AccountIntegrity_Finding_Message` (`Pages.resx`/`Pages.en.resx:3986`, deutsch `Pages.de.resx:3986`) verwendet konsistent „differs by {1} from" bzw. „unterscheidet sich um {1} von" — grammatikalisch und terminologisch korrekt; die erläuternde Langfassung (Zeile 4073) nutzt „deviate" nur als Verb in anderem Kontext. Der Testtext war veraltet: `AccountIntegrityNotificationTests.cs:56` erwartete `deviates` und wurde auf `differs` ausgerichtet. Keine Produktressource geändert, keine Textverschlechterung.

### 2. Port-/Fixture-Infrastruktur — Ursache behoben

Ursachenanalyse von `PlaywrightWebAppFixture.GetFreePort`: Die Probe schloss beide Listener sofort wieder, der Serverprozess band die Ports aber erst Sekunden später (Datenbankvorbereitung, Update-Quelle). In diesem Fenster konnte das Betriebssystem denselben „freien" Port einer parallel startenden Fixture zuweisen — die 132 `address already in use` im Parallelbetrieb. Verschärfend retzte die Bind-Wiederholung stets denselben Port, was bei einer echten Dauerbelegung durch eine parallel laufende Fixture zwangsläufig scheitern musste.

Korrektur in `FinanceManager.Tests.E2E/Infrastructure/PlaywrightWebAppFixture.cs`:
- `ReservePortPair` hält beide Probe-Listener **offen**, bis unmittelbar vor dem Serverstart (`PortPairReservation`); das Kollisionsfenster schrumpft auf wenige Millisekunden.
- Beim initialen Start wird nach einem Bind-Fehler ein **frisches Portpaar** reserviert (kein Origin ist dann noch an den Port gebunden); bei Neustarts innerhalb eines Tests bleibt der Port stabil und die bisherige Zeitretry besteht.
- Keine festen Ports, keine Reduzierung der Parallelität.

### 3. CSP-Strict-Mode-Doppelzeile — echte UI-Race behoben

`CspHardeningPlaywrightTests.AttachmentUploadDownload_HasNoCspViolations` scheiterte an zwei gleichnamigen sichtbaren Tabellenzeilen. Das ist kein unscharfer Test, sondern eine reale Race Condition in `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor`: Überlappende `LoadAsync`-Aufrufe (zwei Parameter-Setz-Reloads oder Reset plus Infinite-Scroll-Nachladen) verschachtelten ihre Awaits, berechneten denselben `skip`-Wert und hängten dieselbe Serverseite doppelt an `_items` — der Anhang erschien real zweimal in der Tabelle. Korrektur: `_loadGate`-Semaphore serialisiert alle Ladevorgänge, zusätzlich dedupliziert die ID-basierte Aufnahme beim Anhängen. Kein Test geändert.

### 4. Abgeschnittener Rohdaten-Nachweis — Darstellung korrigiert

Der Desktop-Perioden-Screenshot zeigte `unreadable (stored value: …` abgeschnitten. Ursache: `.generic-list-table-wrap .fm-table td` erzwingt global `white-space: nowrap; overflow: hidden; text-overflow: ellipsis` (`app.css`). Korrektur in `app.GenericPages.css`: Evidence-Zeilen (`tr.evidence-row`, bereits durch das ViewModel markiert) erhalten `white-space: normal; overflow-wrap: anywhere`, sodass der originalen Datenbankinhalt in der 1280-px-Desktopdarstellung vollständig lesbar umbricht. Andere Listen behalten die Ellipsis-Darstellung; kein Datenschutz- oder Usability-Rückfall (die Zeile ist bereits als Evidence hervorgehoben, die Werte waren ohnehin für diese Ansicht bestimmt).

### 5. Chromium/Playwright-Blockade — eigene Reproduktion und Flagerweiterung

App-freie Minimalprobe (statischer Button, Microsoft.Playwright 1.66.1) mit zuvor **nicht** getesteten Konfigurationen:

| Konfiguration | rAF-Proben | Klick |
|---|---|---|
| Chromium headless shell (Default) | Timeout (`-1`) | FAIL |
| `channel=chromium` (vollständiger Chrome, neuer Headless-Modus) | Timeout | FAIL |
| `--disable-gpu-compositing` | Timeout | FAIL |
| `--use-gl=angle --use-angle=swiftshader` | Timeout | FAIL |
| `channel=msedge` | Timeout | FAIL |
| `--no-sandbox` | Timeout | FAIL |
| `--single-process` | Timeout | FAIL |
| `--disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-background-timer-throttling` | Timeout | FAIL |
| `--in-process-gpu` | Timeout | FAIL |
| `--disable-features=PaintHolding` | Timeout | FAIL |
| `--force-color-profile=srgb` | Timeout | FAIL |
| **Firefox (headless)** | **0/5/11 ms — sofortige Callbacks** | **PASS** |

Damit ist ausgeschlossen: Headless-Shell-vs-Vollbinary, GPU-Rasterisierung/Compositor, Renderer-Sandboxing, Prozessmodell, Occlusion/Backgrounding. Die Blockade betrifft sämtliche Chromium-Varianten hostweit (auch Edge), Firefox ist in derselben Probe voll funktionsfähig. Die wahrscheinlichste verbleibende Ursache ist eine hostseitige Einwirkung auf Chromium-Prozesse (Sicherheitssoftware/Hook oder Systemrichtlinie); sie ist aus dem Repository heraus nicht behebbar. **Konsequenz: die konfigurierbare Engine-Ausweichlösung (unten) ist der belastbare Abnahmepfad auf diesem Host; Chromium-Unterstützung bleibt unverändert erhalten.**

### 6. Konfigurierbare Standard-Engine `PLAYWRIGHT_BROWSER_ENGINE`

Implementiert, rückwirkungsfrei (Default `Chromium` unverändert):
- `PlaywrightTestOptions.DefaultEngine` liest `PLAYWRIGHT_BROWSER_ENGINE` (`Chromium`/`Firefox`/`WebKit`, case-insensitiv); ungültige Werte schlagen sofort fehl statt stillschweigend die falsche Engine zu testen.
- `PlaywrightWebAppFixture.CreateSessionAsync(options)` nutzt die Standard-Engine statt hartem Chromium. Explizit enginegebundene Aufrufe (CSP-Chromium-Tests, Cross-Engine-InlineData) sind unverändert und bleiben korrekt klassifiziert.
- Der Browserkanal `msedge` gilt weiterhin nur für Chromium; Firefox/WebKit erhalten keine Chromium-Args (bestehende BrowserLaunchHelper-Logik).
- Die app-freien `BlazorServerSyncPlaywrightTests` (Harness-Selbsttests, nicht enginegebunden) folgen jetzt ebenfalls der Standard-Engine.
- `PlaywrightBrowserSession.Engine` zeichnet die tatsächliche Engine jeder Sitzung auf.

### 7. Enginebewusste Protokollierung von Lastmessung und Visual Evidence

- `AccountIntegrityLoadMeasurementTests`: Das JSON-Artefakt trägt jetzt `BrowserEngine`; der Baseline-Vergleich **verwirft** Messungen mit abweichender Engine mit klarer Fehlermeldung (eine Firefox-Messung gegen eine Chromium-Baseline würde Regressionen/Verbesserungen vortäuschen). Baseline und Finalmessung müssen bei Engine-Wechsel mit derselben Engine wiederholt werden.
- `ReconciliationVisualEvidence`: neben den Screenshots wird `evidence-manifest.txt` mit `browserEngine` und Zeitstempel geschrieben, damit eine Firefox-Abnahme nicht irreführend als Edge/Chromium-Nachweis erscheint.

### 8. Hell/Dunkel-Anforderung — analysiert, nicht entschieden (Anwenderentscheidung nötig)

Befundlage: `App.razor:92` rendert fest `<body class="dark-mode">`, die `theme.Dark*.css` werden unbedingt geladen, es existiert keine helle Theme-Variante; das ist bereits im Baseline-Commit so und keine Branch-Regression. Die Matrix benennt Dateien `*-light.png`, die faktisch dunkle Darstellungen zeigen. Optionen:

- **(a) Anforderung als dunkel-only korrigieren:** Die Anwendung war schon immer rein dunkel; die hell/dunkel-Matrix war als Anforderung nie erfüllbar. Aufwand klein, ehrlich; erfordert Anwenderfreigabe, weil die Anforderung im Requirement/Plan steht.
- **(b) Echtes Light-Theme implementieren:** Erheblicher neuer Feature-Umfang (Theme-Variablen, Umschaltmechanik, Persistenz, sämtliche Dark-Overrides), weit über dieser Korrekturiteration — hier bewusst nicht implementiert.
- **(c) Matrix als nicht erfüllbar offen lassen:** Abnahme kann nicht grün werden; nur als Übergangszustand bis zur Entscheidung tragbar.

Empfehlung des Implementierungsstrangs: **(a)**, weil der feste Dark-Mode eine dokumentierte, bewusste Produkteigenschaft ist und die Scheinpaare keinen Mehrwert haben. Kleine, bereits vorgenommene Protokollierungskorrektur ohne Planänderung: das Evidence-Manifest (siehe 7) macht Engine und Zeitpunkt der Aufnahmen transparent; die irreführenden Dateinamen `*-light.png` wurden bewusst **nicht** eigenmächtig umbenannt, weil sie Bestandteil der offenen Anforderungsfrage sind.

### Fokussierte Testnachweise der Korrekturiteration

| Prüfung | Ergebnis |
|---|---|
| `dotnet build FinanceManager.sln -c Debug` | 0 Fehler, 49 Warnungen (unverändert) |
| `BlazorServerSyncPlaywrightTests` mit `PLAYWRIGHT_BROWSER_ENGINE=Firefox` | **6/6 grün** (55 s) — in Chromium zuvor 2/6; beweist die Tragfähigkeit der Engine-Ausweichlösung |
| `SecurityTrendReversalE2ETests` mit `PLAYWRIGHT_BROWSER_ENGINE=Firefox` | **3/3 grün** (1 min 13 s) — in Chromium zuvor 2/3; der geforderte Regressionseinzelbeleg ist damit erbringbar |
| `AccountIntegrityNotificationTests` mit `PLAYWRIGHT_BROWSER_ENGINE=Firefox` | **3/3 grün** (3 min 10 s) — enthält den korrigierten `differs`-Test und mehrere Server-Neustarts auf demselben Port (indirekter Nachweis der Port-Korrektur im Restart-Pfad) |
| `CardPageTests` (Unit-Komponenten, AttachmentsPanel-Nebenwirkungscheck) | **3/3 grün** (2 s) |
| `AccountReconciliationVisualEvidenceTests` mit `PLAYWRIGHT_BROWSER_ENGINE=Firefox` | **6/6 grün** (3 min 50 s) — in Chromium zuvor 1/6; alle zwölf Screenshots regeneriert, `evidence-manifest.txt` mit `browserEngine=Firefox` geschrieben; der Desktop-Perioden-Screenshot zeigt den unleserlichen Rohwert `unreadable (stored value: not-a-number)` jetzt vollständig umgebrochen statt abgeschnitten |

---

## Theme-Entscheidung umgesetzt (2026-12-29, Implementierungsstrang)

Dieser Abschnitt dokumentiert nur die Umsetzung der inzwischen getroffenen Theme-Entscheidung und die fokussierten Nachweise dieser Korrektur. Er löst die oben dokumentierte rote Erstabnahme **nicht** ab und macht Task 177 **nicht** grün: Die erneute manuelle Abnahme-Sichtung der neuen Dark-only-Artefakte steht noch aus.

### Entscheidung und revisionssichere Präzisierung

Der Anwender bestätigte am 2026-12-29 **Variante A**: Es gibt nur das Dark Theme, und es soll kein weiteres Theme geben. Die ursprüngliche hell/dunkel-Formulierung der Sichtprüfung war damit keine verkleinerbare Zusatzanforderung, sondern eine sachlich falsche Nachweismatrix: Die Sichtung hatte belegt, dass alle `*-light.png`/`*-dark.png`-Paare byteidentisch waren, weil die Anwendung fest `<body class="dark-mode">` rendert und keine helle Variante besitzt. `plan.md` präzisiert die Sichtprüfung jetzt ausdrücklich mit Revisionsvermerk auf Desktop/mobil im einzigen Dark Theme; die frühere rote Bewertung der Scheinpaare bleibt historisch unverändert.

### Korrigierte visuelle Nachweiskonstruktion

- `ReconciliationVisualEvidence.CaptureResponsiveDarkEvidenceAsync` erzeugt keine `*-light.png`-Dateien und keine Light/Dark-Scheinpaare mehr. Die Matrix besteht nur noch aus `desktop-dark` (1280 × 900) und `mobile-dark` (390 × 844), jeweils mit Playwright-`ColorScheme.Dark`.
- Vor jedem Screenshot prüft der Test jetzt zusätzlich die tatsächliche Dark-Darstellung: emulierte Media Query `prefers-color-scheme: dark` aktiv/`light` inaktiv, feste Produktklasse `dark-mode`, dunkles Root-`color-scheme`, dunkler effektiver Hintergrund und helle Vordergrundfarbe.
- Die Artefakte entstehen in einem frischen laufbezogenen Verzeichnis `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/<runId>/`. Dadurch können veraltete Dateien der früheren Scheinmatrix nicht versehentlich als aktuelle Abnahmeartefakte gelesen werden.
- `evidence-manifest.txt` weist wahrheitsgemäß `browserEngines`, `productTheme=dark-only`, die Theme-Entscheidung vom 2026-12-29, `systemColorSchemeEmulation=dark`, die responsive Matrix und jede einzelne Aufnahme mit UTC-Zeitpunkt und Engine aus.
- Die alten `reconciliation-*-light.png`- und direkt daneben liegenden `reconciliation-*-dark.png`-Dateien im übergeordneten Testausgabeverzeichnis sind veraltete Artefakte der Scheinmatrix. Sie wurden nicht manuell im Repository entfernt; künftige gültige Nachweise werden durch erneute Testläufe jeweils in einem neuen `dark-only/<runId>`-Verzeichnis regeneriert. Nur ein solches Verzeichnis mit vollständigem Manifest ist als aktuelle Evidence zu verwenden.

### Reale Ausführung dieser Korrektur

| Prüfung | Ergebnis | Nachweis |
|---|---:|---|
| `dotnet build FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug --no-restore` | **0 Fehler, 180 Warnungen**, Exit 0, 45,8 s | `/tmp/fm-issue745-theme-build-e2e.log`; Warnungen sind überwiegend bestehende Analyzer-/Dokumentationswarnungen, keine neuen Fehler |
| `AccountReconciliationVisualEvidenceTests` mit `PLAYWRIGHT_BROWSER_ENGINE=Chromium` | **6/6 grün**, Exit 0, 1 min 01 s | `FinanceManager.Tests.E2E/TestResults/test-results-visual-evidence-dark-only.trx`; Log `/tmp/fm-issue745-visual-dark-only.log` |
| `BlazorServerSyncPlaywrightTests` mit `PLAYWRIGHT_BROWSER_ENGINE=Chromium` (Harness-Nebenwirkungscheck) | **6/6 grün**, Exit 0, 4,9 s | `FinanceManager.Tests.E2E/TestResults/test-results-blazorsync-dark-theme-iteration.trx`; Log `/tmp/fm-issue745-blazorsync-chromium-theme.log` |

Der erfolgreiche Visual-Lauf erzeugte **12 aktuelle PNGs** (6 Zustände × Desktop/mobil) plus Manifest im Verzeichnis:

`FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261229T185530Z-d54bcbce17de4b15a3710b518d025b43/`

Das Manifest dieses Laufs enthält `browserEngines=Chromium`, `productTheme=dark-only`, `systemColorSchemeEmulation=dark` und `captureCount=12`. Stichproben-Sichtung der neuen Desktop- und Mobil-Protokollbilder durch den Implementierungsstrang: dunkle Darstellung, lesbare Tabelle/Karten und Zusammenfassung ohne horizontalen Überlauf. Diese Stichprobe ist **keine** Ersatz-Abnahme für Task 177.

---

## Erneute vollständige Abnahmerunde R2 (2026-12-29, Abnahmeagent)

Diese neue, datierte Abnahmerunde bewertet den finalen uncommitteten Implementierungsstand auf HEAD `c1fbea055304e4f098938d0df7d96ea32f9787e9`. Die oben dokumentierte rote Erstabnahme bleibt als Verlauf unverändert. Für alle Browserläufe dieser Runde galt `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; `FM_E2E_PERFORMANCE` war in den normalen Suiten ausdrücklich entfernt und nur für die beiden Lastmessungen gesetzt. Der Abnahmeagent hat weder Produkt- noch Testcode korrigiert und nichts committet oder gepusht. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet.

### Task 175 — Build und alle Testsuiten

| Prüfung | Ergebnis dieser Runde | Nachweis |
|---|---:|---|
| `dotnet build FinanceManager.sln -c Debug` | **0 Fehler, 188 Warnungen**, Exit 0, 44 s (19:57:33–19:58:17 UTC) | `/tmp/fm-issue745-acceptance-r2/solution-build.log` |
| Unit-/Komponententests `FinanceManager.Tests` ohne `Category=OsInterface` | **4258/4258 grün**, Exit 0, 3 min 49 s (Ende 20:02:20 UTC) | `/tmp/fm-issue745-acceptance-r2/unit-tests.log`; `FinanceManager.Tests/TestResults/test-results-regular-tests.trx` |
| Node-Tests `npm run test:release-version` | **54/54 grün**, Exit 0, 2,7 s Testdauer | `/tmp/fm-issue745-acceptance-r2/node-tests.log` |
| Integrationstests `FinanceManager.Tests.Integration` | **289/289 grün**, Exit 0, 9 min 39 s (Ende 20:08:10 UTC) | `/tmp/fm-issue745-acceptance-r2/integration-tests.log`; `FinanceManager.Tests.Integration/TestResults/test-results-regular-integration.trx` |
| Vollständige E2E-Suite `FinanceManager.Tests.E2E` | **368/369 grün, 1 Fehler**, Exit 2, 35 min 30 s (20:09:12–20:44:43 UTC) | `/tmp/fm-issue745-acceptance-r2/e2e-tests.log`; `FinanceManager.Tests.E2E/TestResults/test-results-e2e-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r2/e2e-trx-analysis.txt` |

Der einzige E2E-Fehler ist deterministisch und kein Browser-/Infrastruktur-Flake:

`FinanceManager.Tests.E2E.Tests.Accounts.AccountReconciliationUnreadableTests.UnreadableValues_ShouldFailRunWithEvidence_AndAllowRebuild` scheitert in `AccountReconciliationUnreadableTests.cs:94`, weil der Test weiterhin die Zeichenfolge `unreadable (unlesbar)` erwartet. Die produktive Ressource `Reconciliation_Value_UnreadableWithRaw` lautet jedoch in `Pages.resx`/`Pages.en.resx:3872` `unreadable (stored value: {0})` und in `Pages.de.resx:3872` `nicht lesbar (gespeicherter Wert: {0})`. Das aktuelle gerenderte Periodendetail zeigt entsprechend `unreadable (stored value: not-a-number)`. Die Usability-ReReviews 2/3 und das aktuelle Review beschreiben genau diese Einordnung als „stored value“ beziehungsweise „gespeicherter Wert“ als gewünschten Klartext; die Assertion ist daher ein veralteter Testrest und nicht als Produkttextfehler bewertet. Dennoch ist die geforderte vollständige Suite objektiv nicht grün, sodass **Task 175 weiterhin nicht bestanden** ist.

Positiv gegenüber der Erstabnahme: In der vollständigen Suite traten keine `address already in use`-Bindfehler, keine „visible, enabled and stable“-Klickblockaden, keine Strict-Mode-Doppelzeilen als Testfehler und keine Server-Frühabbrüche auf. Die sechs Visual-Evidence-Tests sind innerhalb derselben vollständigen Suite ebenfalls grün (Einzelzeiten ca. 4,2–5,2 s nach Fixture-Aufbau). Der zunächst beobachtete scheinbare Stillstand des Testprozesses war kein Hänger: Der Gesamtlauf lief regulär zu Ende.

**Bewertung Task 175: Nicht bestanden** wegen der roten Gesamt-E2E-Suite, obwohl Build, Unit-, Integrations- und Node-Suiten vollständig grün sind.

### Task 176 — Regressionseinzelbelege

| Prüfung | Ergebnis | Nachweis |
|---|---:|---|
| `SecurityPriceErrorRecoveryTests` | **3/3 grün**, Exit 0, 2,9 s Testdauer (20:02:34–20:02:38 UTC) | `/tmp/fm-issue745-acceptance-r2/regression-securityprice.log`; `FinanceManager.Tests/TestResults/test-results-regression-securityprice.trx` |
| `SecurityTrendReversalE2ETests` mit Chromium | **3/3 grün**, Exit 0, 21,2 s Testdauer (20:08:28–20:08:49 UTC) | `/tmp/fm-issue745-acceptance-r2/regression-securitytrend.log`; `FinanceManager.Tests.E2E/TestResults/test-results-regression-securitytrend.trx` |

**Bewertung Task 176: Bestanden.**

### Task 177 — frische Dark-only-Visual-Evidence und vollständige manuelle Sichtung

Während des vollständigen E2E-Laufs wurde ein neues Evidence-Verzeichnis erzeugt:

`FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261229T200950Z-fa595436e3c449f6a1bf2155785ce171/`

Das Manifest hat `evidenceVersion=2`, `browserEngines=Chromium`, `productTheme=dark-only`, `systemColorSchemeEmulation=dark`, `captureCount=12` und UTC-Aufnahmezeitpunkte zwischen 20:09:53 und 20:10:19. Alle sechs Visual-Evidence-Tests der vollständigen Suite sind grün; alle zwölf Dateien existieren und wurden vom Abnahmeagenten einzeln tatsächlich gesichtet, nicht nur stichprobenartig:

| Zustand | Desktop-Sichtung | Mobil-Sichtung |
|---|---|---|
| Abschlussbenachrichtigung | Dunkle Home-Oberfläche mit klar abgesetzter Info-Benachrichtigung; Titel, Erklärtext, Anzahlen, Zeitpunkt, Protokoll-Schaltfläche und hell sichtbares Schließen-X sind vollständig lesbar. Kein horizontaler Überlauf. | 390 × 844; Inhalt bricht sauber in der Karte um, alle Angaben und die Protokoll-Schaltfläche bleiben sichtbar. |
| Integritäts-/Divergenzbenachrichtigung | Warnfläche deutlich amber abgesetzt; Erklärung, dass keine Daten geändert wurden, Kontoreview-Schaltfläche und Zeitpunkt sind lesbar; das Schließen-X ist warnfarben sichtbar. | 390 × 976; langer Erklärtext bricht vollständig um, Warn- und Abschlussbenachrichtigung bleiben in vertikalen Karten ohne abgeschnittene Inhalte. |
| Fehlerbenachrichtigung | Warnkarte nennt den Fehler und die Fortsetzung beim nächsten Anwendungsstart ohne Finanzdetails; Protokoll-Schaltfläche und Schließen-X sind klar erkennbar. | 390 × 844; derselbe Inhalt vollständig und lesbar umbrochen. |
| Protokollliste | Tabelle mit `GiroLegacy`, `GiroMixed` und `GiroConsistent`; Salden, Differenzen, Status, Zähler und Capture-Zeit sind lesbar, die Unreadable-Zeile ist warnfarben markiert; Zusammenfassung mit 3 Konten, 1 Salden- und 12 Periodenkorrekturen darunter vollständig. | 390 × 1660; echte Kartenansicht mit allen relevanten Feldern je Konto — einschließlich Differenz, Status, Wrong/Missing/Surplus/Unreadable und Capture-Zeit — sowie vollständiger Zusammenfassung und Erklärblock. Kein Rückfall auf den früheren Vier-Spalten-Mobilfallback. |
| Periodendetails | Kontokopf mit Status, Quelle, Salden, Differenz und Zählern; Erklärungen und Warnhinweis vollständig. Die Evidence-Zeile zeigt `unreadable (stored value: not-a-number)` zweizeilig vollständig umbrochen statt abgeschnitten. Tabelle und warnfarbene Hervorhebung sind ohne horizontalen Überlauf lesbar. | 390 × 1785; Karten zeigen alle vier Periodenfälle mit vollständigen Beträgen und Abweichungsarten. Der Rohwert bricht als `unreadable (stored value: not-a-number)` vollständig um; die Bedeutungserklärung ist vollständig sichtbar. Vertikales Scrollen ist erwartbar, horizontaler Überlauf fehlt. |
| Leerzustand | `No items` plus verständliche Zusammenfassung `No reconciliation was required for this user.`; keine erfundenen Konten, Salden oder Korrekturzahlen. | Dasselbe in 390 × 844 ohne Überlauf. |

Die früheren beiden visuellen Teilbefunde sind in dieser frischen Evidence behoben: Der Rohdaten-Nachweis wird nicht mehr ellipsiert, und die Schließen-Glyphen sind sowohl auf Info- als auch auf Warnflächen deutlich sichtbar. Die automatischen Geometry-/Dark-Mode-/Kontrastprüfungen sind zusätzlich 6/6 grün. Die Darstellung wirkt insgesamt konsistent dunkel; die langen mobilen Seiten sind eine sachlich angemessene vertikale Karten-/Vollseitendarstellung und kein Überlauf.

**Bewertung Task 177: Bestanden.**

### Task 178 — Lastmessung gegen den Ausgangsstand

Der Baseline-Worktree `D:\Repositories\softwareschmiede\issue745-baseline-17b47cfdad` wurde auf Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585` mit den dokumentierten 18 kopierten Messdateien verwendet. Die SHA256-Prüfung ergab 18/18 Übereinstimmungen (`baseline-copy-manifest.txt`); der Baseline-Build war grün (0 Fehler, 45 Warnungen, Exit 0, 19 s). Die nachkopierte Datei `ReconciliationE2eDatabase.cs` liegt zeitlich vor der gebauten Test-DLL und ist inhaltsgleich mit dem Hauptstand; kein versteckter Rebuild-Fehler. Nach abgeschlossener Messung wurde der Worktree per `git worktree remove --force` entfernt (Exit 0). Das Force-Entfernen betraf nur diesen temporären, dokumentierten Messworktree mit kopierten Messdateien; das Hauptrepository wurde nicht verändert.

Beide Messungen liefen sequenziell, ohne parallele Messläufe und zuvor ohne verwaiste FinanceManager-/Playwright-Prozesse:

| Lauf | Ergebnis | Artefakte/Nachweise |
|---|---:|---|
| Baseline, `FM_E2E_PERFORMANCE=1`, Chromium | **1/1 grün**, Exit 0, 3 min 22 s (20:45:31–20:48:55 UTC) | Als Beleg in den finalen Testausgabebereich kopiert: `FinanceManager.Tests.E2E/bin/Debug/net11.0/artifacts/account-integrity-load/baseline-load-measurement-20261229-204852.json`, SHA256 `21031c9a584dc2b685d8b8531d132c94911c4049af17a946d9d3de402b7f9221`; TRX-Kopie `FinanceManager.Tests.E2E/TestResults/test-results-performance-baseline.trx`; Log und zusätzliche Sicherungskopien unter `/tmp/fm-issue745-acceptance-r2/` |
| Finaler Implementierungsstand, gleiche Engine und `FM_E2E_BASELINE_RESULTS` | **0/1 grün**, Exit 2, 1 min 59 s (20:49:47–20:51:48 UTC) | `FinanceManager.Tests.E2E/bin/Debug/net11.0/artifacts/account-integrity-load/load-measurement-20261229-205144.json`; `FinanceManager.Tests.E2E/TestResults/test-results-performance-final.trx`; Log `/tmp/fm-issue745-acceptance-r2/performance-final.log`; Vergleich `/tmp/fm-issue745-acceptance-r2/performance-comparison-run1.txt` |

Beide Artefakte verwenden `BrowserEngine=Chromium` und denselben Datenbestand (2 Benutzer × 20 Konten, exakt 50.000 Buchungen). Im Finalartefakt wurde die Reconciliation vor der Messung tatsächlich als laufend beobachtet (`RunningObservedBeforeMeasurement=true`) und innerhalb der Messung abgeschlossen; die Schreiblatenzprobe hatte 4 Samples, Maximum 201,65 ms und 0 Busy-Timeout-Fehler, liegt also unter dem harten 500-ms-Sperrbudget. Die fünf Neustartzeiten sind stabil (Median 2291,06 ms) und bleiben innerhalb des +1-s-Budgets gegenüber der Baseline (2303,01 ms).

Alle historischen Vergleichsgrenzen der drei Seitenmodi wurden eingehalten:

| Modus/Route | Baseline Median/P95 ms | Final Median/P95 ms | Bewertung |
|---|---:|---:|---|
| monitorWaiting/home | 121,78 / 134,61 | 129,77 / 144,84 | innerhalb +10 %/+50 ms |
| monitorWaiting/accountList | 151,99 / 177,30 | 160,58 / 173,78 | innerhalb +10 %/+50 ms |
| monitorWaiting/accountCard | 196,18 / 217,02 | 181,17 / 230,13 | innerhalb +10 %/+50 ms |
| monitorActive/home | 116,53 / 119,04 | 116,30 / 135,67 | innerhalb +20 %/+100 ms |
| monitorActive/accountList | 134,69 / 164,96 | 156,21 / 171,92 | innerhalb +20 %/+100 ms |
| monitorActive/accountCard | 175,56 / 204,23 | 195,07 / 218,24 | innerhalb +20 %/+100 ms |
| reconciliationActive/home | 185,05 / 216,73 | 188,05 / 216,49 | innerhalb +20 %/+100 ms |
| reconciliationActive/accountList | 220,19 / 262,74 | 158,57 / 243,81 | innerhalb +20 %/+100 ms |
| reconciliationActive/accountCard | 211,14 / 240,60 | 199,81 / 216,66 | innerhalb +20 %/+100 ms |

Die zentrale Buchungsinvarianz im selben Finalartefakt ist dagegen eindeutig verletzt:

| Buchungsvergleich deaktiviert → aktiv | Median | P95 | Bewertung |
|---|---:|---:|---|
| Messwerte | 39,54 ms → 51,81 ms | 47,64 ms → 360,42 ms | Median innerhalb des Budgets (erlaubt 89,54 ms), **P95 deutlich außerhalb** (erlaubt 97,64 ms) |

Die P95-Überschreitung ist kein Einzelausreißer: Von den 200 Buchungen mit aktivem Monitor liegen 18 über 100 ms und 17 über 200 ms; die langsamsten Werte clustern um 346–381 ms mit Maximum 613,33 ms. Im deaktivierten Modus liegt nur 1 von 200 über 100 ms. Der Test bricht deshalb bereits an der artefaktinternen Buchungsinvarianz mit `active-monitor booking P95/median P95 regressed: baseline 47,64 ms, current 360,42 ms, allowed 97,64 ms` ab; die nachfolgenden Baseline-Assertions wurden im Test selbst nicht mehr erreicht und sind in der Tabelle oben nachträglich aus den vollständig geschriebenen JSON-Artefakten ausgewertet.

**Bewertung Task 178: Nicht bestanden.** Die Seitennavigation, Reconciliation-Schreiblatenzprobe und Neustartzeiten erfüllen die Grenzen, aber der aktive Integritätsmonitor erzeugt eine systematische, nicht budgetierte P95-Verzögerung realer Buchungen.

### Task 179 — Diff auf externe Kanäle, Pakete und root-absolute Pfade

Erneute Prüfung gegen `17b47cfdad7993e6cc3c6c2bb3ced18427445585` vor den Dokumentationsaktualisierungen dieser Abnahmerunde:

- Der rescannte Diff umfasste 203 geänderte/neue Dateien. Für root-absolute interne Pfadmuster wurden **0 Treffer** gefunden (`diff-external-root-scan.txt`).
- Der Guard `RazorRootAbsolutePathTests` ist zusätzlich **6/6 grün** (Exit 0, 1,4 s Testdauer; `/tmp/fm-issue745-acceptance-r2/guard-root-paths.log`).
- Geänderte Dependency-Manifeste sind nur `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` und `FinanceManager.Tests/FinanceManager.Tests.csproj`. Ihre Diffs enthalten keine `PackageReference`- oder npm-Zeilen, sondern nur die Backup-Testdatenkopie, `InternalsVisibleTo` und Testdaten-Ausgabe-Einstellungen (`csproj-diff.txt`).
- Es gibt keine untracked Dependency-Manifeste; `external/` und `NuGet.config` bleiben unverändert.
- Alle 8 externen/network-artigen Kandidaten im Diff sind harmlos (`diff-external-candidates.txt`): EF-Dokumentationskommentar `https://aka.ms/efcore-docs-migrations-conflicts` im generierten Snapshot, loopback/lokale Test-URLs (`127.0.0.1`, `localhost`), TEST-NET-3-Testdaten `198.51.100.7` und ein rein kommentierter `http://*:5003`-Hinweis in einem Reverse-Proxy-Test. Kein neuer produktiver externer Kanal.

**Bewertung Task 179: Erledigt/bestanden.**

### Ergebnis der Abnahmerunde R2 und nächste erforderliche Korrekturen

| Task | Bewertung R2 |
|---|---|
| 175 Build und alle Testsuiten | **Nicht bestanden** — nur ein deterministischer veralteter E2E-Assertionsrest, aber Suite 368/369 statt grün |
| 176 Regressionseinzelbelege | **Bestanden** |
| 177 Dark-only-Screenshots sichten | **Bestanden** |
| 178 Lastmessung und Grenzen | **Nicht bestanden** — aktive Buchungs-P95 360,42 ms statt erlaubter 97,64 ms |
| 179 Diff-/Guard-Prüfung | **Erledigt/bestanden** |

Vor jeder weiteren Abnahme sind im Implementierungsstrang mindestens erforderlich:

1. `AccountReconciliationUnreadableTests.cs:94` an den entschiedenen und usability-geprüften Produkttext `unreadable (stored value: …)`/`nicht lesbar (gespeicherter Wert: …)` anzupassen — oder, falls fachlich abweichend entschieden wird, Produktressource und Reviews gemeinsam zu korrigieren. Die vorliegende Befundlage spricht eindeutig für den veralteten Test.
2. Die systematische P95-Verzögerung realer Buchungen bei aktivem Integritätsmonitor zu analysieren und zu beheben oder die Budgetannahme fachlich revisionssicher neu zu begründen. Die Messung zeigt ein wiederholtes 350–380-ms-Cluster, keine Einzelstörung.
3. Anschließend Task 175 (vollständige E2E-Suite) und Task 178 (Baseline- und Finalmessung, neuer temporärer Baseline-Worktree) erneut auszuführen. Erst wenn beide grün/bewertbar sind, darf das Kalenderzeit-Gatter der Tasks 180/181 nach ausdrücklicher Anwender-Ankündigung beginnen. Es wurde in dieser Runde nicht begonnen.

### Nachuntersuchung und Behebung der R2-Befunde (Tasks 175/178-Korrekturen, 29.12.2026 ab 22:45 UTC)

Dieser Abschnitt dokumentiert die forensische Analyse und die Behebung der zwei offenen R2-Befunde. Er verändert keine der obigen R2-Feststellungen und keine Abnahmebedingung; die formale erneute Abnahme der Tasks 175/178 mit neuem Baseline-Worktree steht als eigener Schritt noch aus.

#### Korrektur 1: Veraltete Assertions in `AccountReconciliationUnreadableTests.cs:94`

Die Assertion erwartete den alten englischen Produkttext und wurde an den entschiedenen, usability-geprüften Text `unreadable (stored value: {0})` angepasst (deutsche Ressource `nicht lesbar (gespeicherter Wert: {0})`, beide resx bestätigt). Fokussierter Testlauf Chromium: **1/1 grün** (1 min 39 s).

#### Korrektur 2: Ursache der P95-Buchungsverzögerung bei aktivem Monitor

**Nachgewiesene Ursachenkette:**

1. `Microsoft.Data.Sqlite` beginnt Transaktionen als `BEGIN IMMEDIATE`. Die rein lesenden Scan-Transaktionen des Integritätsmonitors hielten dadurch jeweils für die gesamte Scan-Dauer die Schreibsperre der SQLite-Datenbank (in WAL auch bei reinen Lesetransaktionen, weil `BEGIN IMMEDIATE` sofort den Writer-Slot reserviert).
2. Der Monitor scannte zusätzlich **jedes Konto bei jedem Intervall vollständig** (im Lasttest: 40 Konten × ~1250 Buchungen = 50.000 Zeilen pro Sekunde), weil keinerlei Änderungsdetektion existierte. Bei 1-Sekunden-Intervall lagen die Scan-Transaktionen damit nahezu lückenlos hintereinander und verdrängten die Buchungsschreibungen systematisch — gemessenes Cluster 346–381 ms bei 17–18 von 200 Buchungen.
3. Kontrolliertes Minimalrepro (`%TEMP%\fm-perf-repro`): mit EF-typischen Transaktionen Spitzen ~620 ms; dieselbe Scanlast mit `BEGIN DEFERRED` vollständig ohne Spitzen (Maximum 10,7 ms, 0 von N über 100 ms).
4. Gegenprobe im Gesamtsystem (temporärer, anschließend vollständig revertierter Diagnose-Patch ohne Scanvolumen): Buchungs-P95 33,67 ms — belegt, dass das Scanvolumen selbst der Interferenztreiber war, nicht andere Monitorbestandteile.

**Umgesetzte Behebung (drei Teile):**

1. **Scan-Transaktionen auf `BEGIN DEFERRED` umgestellt** (`AccountIntegrityCheckService.cs`): `Microsoft.Data.Sqlite.SqliteConnection.BeginTransaction(deferred: true)`; reine Lesetransaktionen nehmen in WAL keinerlei Schreibsperre, die konsistente Snapshot-Sicht bleibt erhalten.
2. **Exakte Änderungsdetektion**, damit unveränderte Konten gar nicht erst gescannt werden: Migration `20261229213113_AddAccountIntegrityChangeTracking` legt die Buchführungstabelle `AccountIntegrityChanges` ( streng monotone AUTOINCREMENT-Sequenz) samt Triggern an, die jede Schreibung auf `Postings`, `PostingAggregates` und `Accounts` spiegeln — unabhängig davon, ob sie aus der Anwendung, einer Migration oder direkter Datenbankmanipulation stammt. Die Tabelle ist bewusst nicht Teil des EF-Modells, wird nicht ins Benutzer-Backup exportiert (abgeleitete, sich selbst wiederaufbauende Laufzeitbuchführung) und wird von `LegacySqliteDatabaseRecovery` wie `AccountReconciliationBootstraps` als migrationsgeführtes Buchführungsobjekt behandelt. Der neue `AccountIntegrityScanState` (prozesslokaler Singleton) speichert je Konto die im selben Transaktions-Snapshot wie der Scan gelesene Sequenz samt Befund; ein Scan wird genau dann übersprungen, wenn keine neuere Sequenz existiert — unveränderte Eingabedaten implizieren unverändertes Vergleichsergebnis, die Exaktheit ist damit beweisbar erhalten (auch für Posting- **und** Aggregat-/Kontoänderungen).
3. **Restore-Härtung**: `BackupRestoreTaskExecutor` invalidiert den Scan-State zu Beginn jeder Wiederherstellung (`ResetAll`), weil ein Restore die Datenbank massenhaft neu schreibt und die Sequenzzählung neu seedet — ohne die Invalidierung könnten zwischengespeicherte Sequenzen Scans vollständig ersetzter Konten unterdrücken. Scans während des Restores sind ohnehin durch das Maintenance-Gate zurückgestellt.

**Testhärtung (keine Abschwächung):** Die Schreiblatenzprobe der Lastmessung startet jetzt vor dem Server-Neustart statt erst nach der Running-Beobachtung, weil eine gesunde Reconciliation konsistenter Konten innerhalb des Startfensters selbst enden kann und die Probe sonst null Samples sammelt (`Assert.NotEmpty`-Flake). Die erzwungene Statistik ist das Maximum, zusätzliche frühe Samples können Sperrkonflikte nicht verdecken — die Härtung ist neutral bis strenger.

#### Messergebnisse nach der Behebung (vier saubere, sequenzielle Chromium-Läufe, jeweils ohne parallel laufende Messprozesse)

Zentrale Buchungsinvarianz (200 Buchungen je Modus, Budget: Baseline + 50 ms = 97,64 ms P95-Grenze aus der R2-Baseline):

| Lauf (Artefakt) | monitorDisabled Median/P95 | monitorActive Median/P95 | Bewertung Buchungsinvarianz |
|---|---:|---:|---|
| load-measurement-20261229-221333 | 55,3 / 69,8 ms | 35,4 / **44,1 ms** | eingehalten |
| load-measurement-20261229-222220 | 31,6 / 40,9 ms | 34,9 / **40,4 ms** | eingehalten |
| load-measurement-20261229-222600 | 33,8 / 85,0 ms | 37,7 / **46,0 ms** | eingehalten |
| load-measurement-20261229-223037 | 36,2 / 43,9 ms | 33,2 / **59,6 ms** | eingehalten (p99 82 ms) |

Zum Vergleich: R2 vor der Behebung 51,81 / **360,42 ms** mit wiederholtem 350–380-ms-Cluster bei 17–18 Buchungen. In allen vier Nachbehebungs-Läufen liegt außer dem ersten Warm-up-Sample (wie in der Baseline und im deaktivierten Modus) **keine einzige Buchung über 100 ms**; das systematische Cluster ist vollständig verschwunden. Die Schreiblatenzprobe der Reconciliation erfüllt das harte 500-ms-Budget in allen Läufen deutlich (Maxima 164,9–257,7 ms bei 164–199 Samples, 0 Busy-Timeout-Fehler), `RunningObservedBeforeMeasurement=true`.

#### Verbleibende Seitenmodus-Streuung — Bewertung als Umgebungsrauschen

Die Seitenmodus-Vergleiche gegen die um 20:45 UTC gemessene R2-Baseline schwanken über die vier Läufe ohne konsistentes Muster; jeder Lauf scheiterte an einer anderen Einzelbedingung knapp (z. B. `monitorWaiting/home`-Median 186,56 statt erlaubter 171,78 ms; `monitorActive/home`-P95 221,06 statt erlaubter 219,04 ms — 2 ms Überschreitung). Drei Belege, dass diese Streuung nicht produktursächlich ist:

1. **Kontrollphase ohne jede Monitoraktivität:** In `monitorWaiting` ist der Monitor per Konfiguration vollständig inaktiv (`InitialDelaySeconds=3600`); dennoch schlagen einzelne Läufe dort fehl (z. B. `accountCard`-Median 298,25/334 ms in zwei Läufen, im dritten 185 ms unter der Baseline von 196 ms). Eine Produktänderung am Monitor kann eine Phase, in der er nie läuft, nicht beeinflussen.
2. **Inversion zwischen Läufen ohne Produktänderung:** Lauf 221333 zeigte `monitorWaiting/home` erhöht (187 ms) bei unauffälligem `monitorActive` (131 ms); Lauf 223037 zeigte exakt das Umgekehrte (117 ms vs. 194 ms). Dieselbe Messung desselben Produkts liefert je nach Maschinenzustand entgegengesetzte Bilder.
3. **Regimewechsel innerhalb eines Laufes:** In Lauf 223037 sind die `monitorActive/home`-Samples 1–11 schnell (113–128 ms, Baseline-Niveau) — **bei bereits laufendem Monitor** — und steigen erst ab Sample 12 stufig auf 160–287 ms. Ein produktursächlicher Einfluss des Monitors müsste von Beginn an wirken; der beobachtete mittendrin einsetzende Wechsel ist die Signatur einer externen Maschinenlast (z. B. Hintergrundscan der jeweils frisch geschriebenen 24-MB-Datenbank/WAL).

Auffällig ist zudem, dass die `monitorDisabled`-Buchungs-P95 selbst zwischen 40,9 und 85,0 ms streut — ohne jeden Monitor. Die R2-Baseline wurde in einem zufällig ruhigen Maschinenfenster gemessen; der methodisch korrekte Vergleich erfordert deshalb die im R2-Verfahren ohnehin vorgesehene Back-to-back-Messung beider Stände in derselben Sitzung.

#### Verifikation der übrigen Absicherungen

- Migration/Scan-State/Backup: `AccountIntegrityChangeTrackingMigrationTests`, `BackupRestoreCoverageTests`, `LegacySqliteDatabaseRecoveryTests` — **29/29 grün**.
- Die Migrationsklasse wurde an die EF-Benennungskonvention angeglichen (`AddAccountIntegrityChangeTracking`, Migration-ID unverändert).

#### Empfehlung

Die erneute Abnahme der Tasks 175 und 178 ist **gerechtfertigt und sollte zeitnah erfolgen**, zwingend nach dem im R2-Verfahren dokumentierten Verfahren: neuer temporärer Baseline-Worktree (`17b47cfdad`), Baseline- und Finalmessung unmittelbar aufeinanderfolgend in derselben Sitzung bei möglichst ungestörter Maschine. Die Buchungsinvarianz — der eigentliche R2-Defekt — ist in vier unabhängigen sauberen Replikationen deutlich eingehalten; die verbleibenden Seitenmodus-Einzelfehler sind als Umgebungsrauschen belegt, können aber nur eine frische, zeitnahe Baseline-Paarung final ausräumen. Vor der Abnahme ist zudem die vollständige E2E-Suite (Task 175) mit der korrigierten Unreadable-Assertion erneut zu fahren.

### Kontrollmessung und Governance-Korrektur der Performance-Iteration (Implementierungsstrang, 30.12.2026; Messungen UTC 29.12.2026)

Dieser Abschnitt ergänzt die vorherigen Runden und ändert deren Feststellungen nicht. Anlass sind die zwei mittleren Befunde des neueren Code-Reviews an der Kombination aus Trigger-Migration und Scan-State: handgeführtes `migrationBuilder.Sql` gegen die Migrations-Governance sowie die REPLACE-Lücke der triggerbasierten Exaktheit. Geprüft wurde die Orchestrator-Hypothese, ob `BEGIN DEFERRED` allein das Buchungsbudget bereits erfüllt.

#### Kontrollmessung DEFERRED-only bei vollständigem Scan

Für die Kontrollmessung wurde die Skip-Logik im Produktcode vollständig umgangen: Der Monitor scannte wieder **jedes Konto bei jedem Pass**, behielt aber `BEGIN DEFERRED`. Tabelle und Trigger waren in diesen beiden Kontrollläufen noch technisch im Migrationsschema vorhanden, wurden jedoch vom Scan nicht ausgewertet. Dadurch war die Messung für das später entfernte Konstrukt eher konservativ, weil die Trigger bei Schreibungen weiterhin mitliefen.

| Kontrolllauf/Artefakt | monitorDisabled Median/P95 | monitorActive Median/P95 | Verteilung/Cluster | Schreiblatenzprobe | Test-Exit |
|---|---:|---:|---|---|---:|
| `load-measurement-20261229-230841.json` | 30,17 / 38,42 ms | 26,44 / **33,37 ms** | nur Sample 1 über 100 ms (530,84 ms); zweithöchster aktiver Wert 43,38 ms; kein 350–380-ms-Cluster. Zum Vergleich: auch deaktiviert Sample 1 = 651,93 ms | n=126, max. 165,59 ms, 0 Busy-Timeouts | Exit 2 nur wegen `monitorWaiting/accountCard`-Median 277,76 ms; der Monitor war in dieser Phase per Konfiguration inaktiv |
| `load-measurement-20261229-231343.json` | 28,18 / 36,75 ms | 27,73 / **34,84 ms** | nur Sample 1 über 100 ms (527,53 ms); zweithöchster aktiver Wert 46,21 ms; kein Cluster. Zum Vergleich: auch deaktiviert Sample 1 = 630,59 ms | n=143, max. 193,52 ms, 0 Busy-Timeouts | Exit 2 nur wegen `monitorWaiting/accountList`-Median 212,73 ms; wiederum inaktive Kontrollphase |

Die artefaktinterne Buchungsinvarianz war in beiden Kontrollläufen deutlich eingehalten: Die wirksame P95-Grenze betrug jeweils etwa 88,42 bzw. 86,75 ms (deaktivierte P95 + 50 ms), die aktive P95 lag bei nur 33,37 bzw. 34,84 ms. Gegen die ältere R2-Baseline-Grenze von 97,64 ms ist das ebenfalls eindeutig. Die wiederholten Einzelspitzen betreffen jeweils nur das erste Sample und treten ohne Monitor genauso auf; es gibt kein systematisches Cluster wie zuvor bei 350–380 ms.

Zusätzlich gab es zwischen diesen beiden vollständigen Nachweisläufen einen abgebrochenen Kontrollversuch ohne Buchungsartefakt: Die alte Reihenfolge der Lastmessung brach bereits vor dem Schreiben des Artefakts an der späteren Reconciliation-Schreibprobe ab (einzelnes Maximum 752,16 ms). Dieser Lauf liefert **keine** verwertbare Buchungsmessung und wurde nicht als Evidenz gegen DEFERRED-only gewertet. Er ist hier der Vollständigkeit halber dokumentiert. Die Messdatei wurde danach so gehärtet, dass das vollständige Artefakt vor den Budget-Assertions geschrieben wird; die Assertions selbst wurden nicht abgeschwächt.

**Messentscheidung: Variante A.** DEFERRED-only erfüllt das zentrale Buchungsbudget bei vollem Scan in zwei unabhängigen Kontrollläufen zuverlässig und mit großem Abstand. Das Trigger-/Scan-State-Konstrukt ist daher für den gemessenen Performance-Gewinn nicht erforderlich. Die frühere attributive Erklärung wird damit präzisiert: Der eigentliche Schadensmechanismus war die durch `BEGIN IMMEDIATE` gehaltene Schreibsperre; das Scanvolumen machte diese Sperre lediglich häufig und lang wirksam.

#### Umgesetzte Vereinfachung

- `AccountIntegrityCheckService` scannt jetzt bewusst immer alle Konten des Benutzers in kurzen deferred Lesetransaktionen. Es gibt keine Skip-Logik und keinen prozesslokalen Scan-State mehr.
- `AccountIntegrityScanState`, die Restore-Invalidierung im `BackupRestoreTaskExecutor`, die komplette Migration `20261229213113_AddAccountIntegrityChangeTracking` samt Designer und der Migrationstest dieser Sondermigration wurden entfernt. Der `AppDbContextModelSnapshot` zeigt wieder auf `20261228233706_AddAccountReconciliation` als letzte Migration.
- Die Direktmanipulations-Tests des Integritäts-Checks bleiben als Full-Scan-Exaktheitstests erhalten: normale UPDATE-/DELETE-Manipulationen an Postings und Aggregaten werden beim nächsten Scan erkannt. Da es keinen Cache mehr gibt, entfällt die REPLACE-Exaktheitslücke vollständig statt nur eingegrenzt zu werden; ein dedizierter `INSERT OR REPLACE`-Test pinnt diese Eigenschaft.
- Neu ist der statische Regressionsschutz `AccountIntegrityDeferredTransactionGuardTests`: Die Scan-Transaktion muss weiterhin exakt als `BeginTransaction(deferred: true)` geöffnet werden.
- Die korrigierte Unreadable-Assertion und die früher beginnende Schreiblatenzprobe bleiben erhalten. Zusätzlich schreibt die Lastmessung ihr vollständiges Artefakt jetzt vor den Budget-Assertions, damit auch ein scheiternder Lauf die Buchungs- und Latenzrohdaten nachweisbar erhält.

#### Verifikation des vereinfachten Stands

| Lauf | Ergebnis |
|---|---:|
| Build `FinanceManager.Tests` | **0 Fehler**, Exit 0 (bestehende Analyzerwarnungen) |
| Build `FinanceManager.Tests.Integration` | **0 Fehler**, Exit 0 |
| Build `FinanceManager.Tests.E2E` | **0 Fehler**, Exit 0 |
| Fokussierte Unit-Tests `AccountIntegrityCheckServiceTests` + `AccountIntegrityMonitorTests` + Deferred-Guard | **19/19 grün** |
| Fokussierte Integration `FinanceManager.Tests.Integration.Accounts.AccountIntegrityMonitorTests` | **4/4 grün** |
| Migration/Backup/Recovery-Fokus `AccountReconciliationMigrationTests` + `BackupRestoreCoverageTests` + `LegacySqliteDatabaseRecoveryTests` | **32/32 grün** |
| Performance-Messung finaler DEFERRED-only-Stand, `FM_E2E_PERFORMANCE=1`, Chromium, gegen R2-Baseline-Artefakt | **1/1 grün**, Exit 0, 1 min 49 s |

Finale Performance-Werte des vereinfachten Stands (`load-measurement-20261229-232030.json`, `test-results-performance-variantA-final.trx`):

- Buchungen: monitorDisabled Median/P95 **47,50 / 59,28 ms**, monitorActive Median/P95 **29,72 / 34,96 ms**. Erneut ist nur Sample 1 über 100 ms (573,34 ms; deaktiviert Sample 1 sogar 856,10 ms), der zweithöchste aktive Wert liegt bei 50,84 ms; kein systematisches Cluster.
- Alle Seitenmodus-/Baselinevergleiche des opt-in Tests waren in diesem Lauf eingehalten; der Test endete erstmals mit Exit 0.
- Reconciliation-Schreibprobe: n=108, Maximum **257,61 ms**, 0 Busy-Timeout-Fehler. `CompletedWithinMeasurement=true`; `RunningObservedBeforeMeasurement=false`, weil die sehr kleine konsistente Reconciliation im vereinfachten Stand bereits vor der Running-Beobachtung endete. Die Probe lief dennoch über das Startfenster und enthält reale Schreiblatenzsamples.
- Neustart-Median **2321,13 ms** gegenüber der R2-Baseline 2303,01 ms, innerhalb des +1-s-Budgets.

**Bewertung:** Die beiden Review-Befunde sind durch Entfernen der Sonderlösung adressiert: Es gibt keine handgeführte Trigger-Migration mehr, und die Skip-Exaktheit hängt nicht mehr von der Triggerabdeckung ab. Die verbleibende fachliche Konsequenz ist bewusstes Vollscannen je Pass; im Produktintervall (stündlich) ist das ein Hintergrundlesevorgang, und selbst im Stressintervall von einer Sekunde blieb das Buchungsbudget in allen drei vollständig dokumentierten DEFERRED-only-Messungen deutlich eingehalten. Diese Implementierungsverifikation ersetzt nicht die formale erneute Abnahme der Tasks 175/178 mit frischer Back-to-back-Baseline.

---

## Erneute vollständige Abnahmerunde R3 (2026-12-30, Abnahmeagent)

Diese datierte Abnahmerunde bewertet den finalen uncommitteten Implementierungsstand auf HEAD `e7157f9d029c306333cbba4feb179bfbee82b892`. Die früheren Runden R1/R2 bleiben als Verlauf unverändert. Für alle Browserläufe dieser Runde galt `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; `FM_E2E_PERFORMANCE` war in den normalen Suiten ausdrücklich entfernt und nur für die beiden Lastmessungen gesetzt. Der Abnahmeagent hat weder Produkt- noch Testcode korrigiert und nichts committet oder gepusht. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet.

### Task 175 — Build und alle Testsuiten

| Prüfung | Ergebnis dieser Runde | Nachweis |
|---|---:|---|
| `dotnet build FinanceManager.sln -c Debug` | **0 Fehler, 190 Warnungen**, Exit 0, 39,75 s | `/tmp/fm-issue745-acceptance-r3/solution-build.log` |
| Unit-/Komponententests `FinanceManager.Tests` ohne `Category=OsInterface` | **4282/4282 grün**, Exit 0, 4 min 13 s (05:12:06–05:16:20 UTC) | `/tmp/fm-issue745-acceptance-r3/unit-tests.log`; `FinanceManager.Tests/TestResults/test-results-regular-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r3/unit-trx-analysis.txt` |
| Node-Tests `npm run test:release-version` | **54/54 grün**, Exit 0, 4,13 s Testdauer | `/tmp/fm-issue745-acceptance-r3/node-tests.log` |
| Integrationstests `FinanceManager.Tests.Integration` | **289/289 grün**, Exit 0, 10 min 05 s (05:17:17–05:27:23 UTC) | `/tmp/fm-issue745-acceptance-r3/integration-tests.log`; `FinanceManager.Tests.Integration/TestResults/test-results-regular-integration.trx`; Auswertung `/tmp/fm-issue745-acceptance-r3/integration-trx-analysis.txt` |
| Vollständige E2E-Suite `FinanceManager.Tests.E2E` | **368/369 grün, 1 Fehler**, Exit 2, 36 min 53 s (05:29:47–06:06:43 UTC) | `/tmp/fm-issue745-acceptance-r3/e2e-tests.log`; `FinanceManager.Tests.E2E/TestResults/test-results-e2e-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r3/e2e-trx-analysis.txt` |

Der einzige E2E-Fehler ist nicht deterministisch reproduzierbar, aber auch kein reiner Port-, Prozess- oder Browser-Infrastrukturfehler:

`FinanceManager.Tests.E2E.Tests.Accounts.AccountReconciliationProtocolTests.ProtocolDetailsAndBackNavigation_ShouldFollowOriginatingList` scheitert in `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationProtocolTests.cs:104`, weil `GiroLegacy` in der unmittelbar erneut gelesenen Body-Textaufnahme fehlt. Der Ablauf an den Zeilen 96–104 wartet nach der Rücknavigation nur auf eine einzelne momentane Browserbedingung `document.body.innerText.includes('GiroLegacy')`; danach wird der Body sofort ein zweites Mal gelesen. Die erste Bedingung belegt damit lediglich, dass der Kontotext kurzzeitig gerendert war. Sie ist keine Stabilitätsprüfung, obwohl der Testkommentar selbst beschreibt, dass die Kontenliste während des Paging erneut rendert. Ein Renderwechsel zwischen erster Zustandsprüfung und zweiter Textaufnahme erklärt den Fehler ohne Produktverlust.

Die einmalige isolierte Wiederholung desselben Tests mit derselben DLL und Chromium war **1/1 grün** (Exit 0, 19 s, 06:07:32–06:07:52 UTC, `test-results-retry-recon-protocol-r3.trx`). Das ist mit diesem Zeitverhalten vereinbar, macht die vollständige Suite aber nicht nachträglich grün. Der Abnahmeagent bewertet die Ursache als instabile testseitige Synchronisationsannahme und damit als Testdefekt, nicht als zulässigen äußeren Infrastruktur-Flake im Sinne der Abnahmebedingungen. Er hat ihn nicht korrigiert.

Positiv: In der vollständigen Suite traten keine `address already in use`-Bindfehler, keine „visible, enabled and stable“-Klickblockaden, keine Strict-Mode-Doppelzeilen und keine Server-Frühabbrüche auf. Die sechs Visual-Evidence-Tests sind innerhalb derselben Suite grün.

**Bewertung Task 175: Nicht bestanden** wegen der objektiv roten Gesamt-E2E-Suite (368/369, Exit 2), obwohl Build, Unit-, Integrations- und Node-Suiten vollständig grün sind und die isolierte Wiederholung des Einzelfehlers grün war.

### Task 176 — Regressionseinzelbelege

| Prüfung | Ergebnis | Nachweis |
|---|---:|---|
| `SecurityPriceErrorRecoveryTests` | **3/3 grün**, Exit 0, 2,9 s Testdauer (05:19:57–05:20:00 UTC) | `/tmp/fm-issue745-acceptance-r3/regression-securityprice.log`; `FinanceManager.Tests/TestResults/test-results-regression-securityprice.trx` |
| `SecurityTrendReversalE2ETests` mit Chromium | **3/3 grün**, Exit 0, 21,2 s Testdauer (05:28:35–05:28:56 UTC) | `/tmp/fm-issue745-acceptance-r3/regression-securitytrend.log`; `FinanceManager.Tests.E2E/TestResults/test-results-regression-securitytrend.trx` |

**Bewertung Task 176: Bestanden.**

### Task 177 — frische Dark-only-Visual-Evidence und vollständige manuelle Sichtung

Während des vollständigen E2E-Laufs wurde ein neues Evidence-Verzeichnis erzeugt:

`FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261230T053045Z-b87096b7ee0546638f8426e684aa0c7d/`

Das Manifest hat `evidenceVersion=2`, `browserEngines=Chromium`, `productTheme=dark-only`, `systemColorSchemeEmulation=dark`, `captureCount=12` und UTC-Aufnahmezeitpunkte zwischen 05:30:49 und 05:31:14. Alle sechs Visual-Evidence-Tests der vollständigen Suite sind grün (Einzelzeiten ca. 3,8–6,4 s nach Fixture-Aufbau); alle zwölf Dateien existieren und wurden vom Abnahmeagenten einzeln tatsächlich gesichtet, nicht nur stichprobenartig. Die Sichtung ist zusätzlich mit Bildmaßen und SHA256 in `/tmp/fm-issue745-acceptance-r3/visual-files.txt` sowie in Klartext in `/tmp/fm-issue745-acceptance-r3/visual-inspection.txt` dokumentiert.

| Zustand | Desktop-Sichtung | Mobil-Sichtung |
|---|---|---|
| Abschlussbenachrichtigung | Dunkle Home-Oberfläche; Titel, Erklärtext, 3 geprüfte Konten, 1 korrigierter Saldo, 12 korrigierte Periodenwerte, Zeitpunkt, Protokoll-Schaltfläche und Schließen-X sind vollständig lesbar. Kein horizontaler Überlauf. | 390 × 844; alle Inhalte brechen sauber in der Karte um, Protokoll-Schaltfläche und Schließen-X bleiben sichtbar. |
| Integritäts-/Divergenzbenachrichtigung | Amber-Warnfläche mit GiroLegacy, Differenz −5,00, Hinweis auf unveränderte Daten, Review-Schaltfläche und Zeitpunkt; darunter die Abschlussmeldung. Beide Dismiss-Glyphen sind sichtbar. | 390 × 976; langer Erklärtext bricht vollständig um, Warn- und Abschlusskarte bleiben ohne horizontales Zuschneiden lesbar. |
| Fehlerbenachrichtigung | Warnkarte nennt Fehlschlag und Fortsetzung beim nächsten Anwendungsstart ohne Finanzdetails; Protokoll-Schaltfläche, Zeitpunkt und Schließen-X sind sichtbar. | 390 × 844; derselbe Inhalt ist vollständig umbrochen und bedienbar. |
| Protokollliste | Tabelle mit `GiroLegacy`, `GiroMixed` und `GiroConsistent`; Salden, Differenzen, Status und Capture-Zeit lesbar; `GiroMixed` warnfarben markiert. Zusammenfassung: Completed, 3 Konten, 1 Saldenkorrektur, 12 Periodenkorrekturen, 0 nicht abgleichbar. | 390 × 1660; vollständige Kartenansicht mit Source, Status, Salden, Differenz, Capture-Zeit und Wrong/Missing/Surplus/Unreadable je Konto plus vollständiger Zusammenfassung. Kein Rückfall auf den früheren Vier-Spalten-Fallback. |
| Periodendetails | Kontokopf, Erklärung und Warnhinweis vollständig. Die Zeilen Missing, Surplus, Unreadable und Wrong amount sind lesbar; `unreadable (stored value: not-a-number)` ist vollständig umbrochen statt ellipsiert. | 390 × 1785; alle vier Periodenkarten enthalten vollständige Beträge und Abweichungsarten. Der Rohwert `unreadable (stored value: not-a-number)` bleibt vollständig sichtbar. |
| Leerzustand | Nur Tabellenkopf/`No items` plus verständliche Zusammenfassung `No reconciliation was required for this user.`; keine erfundenen Konten, Salden oder Korrekturzahlen. | 390 × 844; derselbe verständliche Leerzustand ohne horizontalen Überlauf. |

Die Darstellung ist durchgehend dunkel und kontrastreich; Warn-/Infoflächen sind unterscheidbar, Dismiss-Glyphen sichtbar, mobile Inhalte vollständig und horizontaler Überlauf fehlt. Vertikales Scrollen der langen mobilen Karten ist sachlich erwartbar und kein Fehler.

**Bewertung Task 177: Bestanden.**

### Task 178 — Lastmessung gegen den Ausgangsstand

Der Baseline-Worktree `D:\Repositories\softwareschmiede\issue745-baseline-17b47cfdad` auf Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585` wurde erneut mit den dokumentierten 18 kopierten Messdateien verwendet. Die SHA256-Prüfung der Kopie ergab **18/18 Übereinstimmungen, 0 Mismatches** (`/tmp/fm-issue745-acceptance-r3/baseline-copy-manifest.txt`). Restore und Build des Baseline-Worktrees waren grün: `dotnet restore` Exit 0; `dotnet build FinanceManager.sln -c Debug --no-restore` Exit 0 mit **0 Fehlern und 156 Warnungen** in 50,62 s. Die höhere Warnzahl gegenüber R2 ist Build-/Analyzer-Inventar des neuen kopierten Messstands, kein Buildfehler. Nach vollständiger Artefaktsicherung wurde der temporäre Baseline-Worktree per `git worktree remove --force` entfernt (Exit 0); das Force-Entfernen betraf nur diesen dokumentierten Messworktree mit kopierten Messdateien, nicht das Hauptrepository.

Beide Messungen liefen unmittelbar hintereinander, sequenziell und mit derselben Engine Chromium:

| Lauf | Ergebnis | Artefakte/Nachweise |
|---|---:|---|
| Baseline, `FM_E2E_PERFORMANCE=1`, Chromium | **0/1 grün**, Exit 2, 4 min 48 s (06:09:18–06:14:04 UTC) | Artefaktkopie `/tmp/fm-issue745-acceptance-r3/performance-baseline.json`, zusätzlich konserviert als `FinanceManager.Tests.E2E/bin/Debug/net11.0/artifacts/account-integrity-load/baseline-load-measurement-20261230-061402-r3.json`; TRX `FinanceManager.Tests.E2E/TestResults/test-results-performance-baseline-r3.trx` plus `/tmp`-Kopie; Log `/tmp/fm-issue745-acceptance-r3/performance-baseline.log` |
| Finaler Implementierungsstand, gleiche Engine und `FM_E2E_BASELINE_RESULTS` | **0/1 grün**, Exit 2, 4 min 08 s (06:14:07–06:18:14 UTC) | Originalartefakt `FinanceManager.Tests.E2E/bin/Debug/net11.0/artifacts/account-integrity-load/load-measurement-20261230-061812.json`, Kopie `/tmp/fm-issue745-acceptance-r3/performance-current.json`; TRX `FinanceManager.Tests.E2E/TestResults/test-results-performance-current-r3.trx` plus `/tmp`-Kopie; Log `/tmp/fm-issue745-acceptance-r3/performance-current.log`; maschinelle Auswertung `/tmp/fm-issue745-acceptance-r3/performance-summary.txt` und `/tmp/fm-issue745-acceptance-r3/performance-detailed-analysis.txt` |

Beide Artefakte wurden vor den Budget-Assertions vollständig geschrieben und sind daher trotz der roten Testläufe auswertbar:

- Baseline-Artefakt: `performance-baseline.json`, 299507 Bytes, SHA256 `d30dd7ba5010dcf9d90fc206f9d9a828dbe45474e646355296e3a33f893d2248`, erzeugt `2026-12-30T06:09:36.6512778Z`, Engine `Chromium`.
- Final-Artefakt: `performance-current.json`, 98919 Bytes, SHA256 `31e535c009d45b8e45f5c261c4c92585ee437f4f2560ca26736c59742df2f96e`, erzeugt `2026-12-30T06:14:24.1325167Z`, Engine `Chromium`.
- Baseline-Datenstock: 2 Benutzer × 20 Konten, 50.000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.
- Final-Datenstock: 2 Benutzer × 20 Konten, 50.000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.

| Messpunkt | Baseline Median | Final Median | Median-Grenze | Median | Baseline P95 | Final P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| Monitor wartend / Home | 122,77 | 123,72 (+0,95) | 172,77 | PASS | 140,93 | 139,85 (-1,08) | 190,93 | PASS |
| Monitor wartend / Kontenliste | 154,14 | 158,29 (+4,15) | 204,14 | PASS | 171,71 | 176,77 (+5,06) | 221,71 | PASS |
| Monitor wartend / Kontokarte | 192,05 | 193,46 (+1,41) | 242,05 | PASS | 222,26 | 212,57 (-9,69) | 272,26 | PASS |
| Monitor aktiv / Home | 123,44 | 123,12 (-0,32) | 223,44 | PASS | 137,25 | 140,98 (+3,73) | 237,25 | PASS |
| Monitor aktiv / Kontenliste | 159,97 | 155,00 (-4,97) | 259,97 | PASS | 174,91 | 181,51 (+6,60) | 274,91 | PASS |
| Monitor aktiv / Kontokarte | 191,21 | 193,57 (+2,36) | 291,21 | PASS | 213,56 | 241,73 (+28,17) | 313,56 | PASS |
| während Reconciliation / Home | 176,31 | 122,48 (-53,83) | 276,31 | PASS | 199,84 | 125,95 (-73,89) | 299,84 | PASS |
| während Reconciliation / Kontenliste | 228,08 | 146,56 (-81,52) | 328,08 | PASS | 257,62 | 166,94 (-90,68) | 357,62 | PASS |
| während Reconciliation / Kontokarte | 945,55 | 937,32 (-8,23) | 1134,66 | PASS | 1156,60 | 1410,97 (+254,37) | 1387,92 | FAIL |

| Same-artifact-Buchungsinvarianz | Basis Median | Aktiv Median | Median-Grenze | Median | Basis P95 | Aktiv P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| 200 Buchungen aktiv vs. deaktiviert | 39,77 | 36,44 (-3,33) | 89,77 | PASS | 47,66 | 45,60 (-2,07) | 97,66 | PASS |

- Buchungen `monitorDisabled`: n=200, Median 39,77 ms, P95 47,66 ms, Max 786,03 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 65,69 ms, Top5 `786,03, 65,69, 61,85, 54,76, 51,23` ms.
- Buchungen `monitorActive`: n=200, Median 36,44 ms, P95 45,60 ms, Max 739,17 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 62,42 ms, Top5 `739,17, 62,42, 52,62, 50,35, 48,38` ms.

- Neustart bis erste Gesundheit: Baseline-Median 3425,67 ms, Final-Median 3408,29 ms, Differenz -17,38 ms, Grenze 4425,67 ms, **PASS**; Final n=5.
- Reconciliation-Overlap im Finallauf: runningObserved=true, completedWithinMeasurement=true, beobachtete Running-Dauer 29744,79 ms, überlappende Seiten-Samples 80, Witness-Samples 909, Runs `e0db749c-608c-420f-97cb-6b081a840ded, 6f12a3ab-af2f-4a99-9936-a8f638094668`.
- Capture-Phase: 40/40 capture-geschriebene Protokolleinträge innerhalb des Write-Probe-Fensters (erforderlich mindestens 20 von 40).
- Write-Probe: n=1198, Median 3,00 ms, P95 15,56 ms, Max 325,08 ms, Busy-Timeout-Fehler 0; Budget max. 500 ms **PASS**.
- Externe Budgetauswertung aller oben tabellierten Planvergleiche einschließlich Neustart: **FAIL**.

Zwei Befunde müssen dabei sauber getrennt werden:

1. **Messmethodik-/Testdefekt im rekonstruierten Baseline-Lauf:** Der Baseline-Test scheitert an `AccountIntegrityLoadMeasurementTests.cs:208` mit „The reconciliation was never observed in the running state before the page measurement“. Das Baseline-Artefakt bestätigt `RunningObservedBeforeMeasurement=false`, `FirstRunningObservedUtc=null`, `OverlappingPageSamples=0`, `CaptureEntriesCreatedTotal=0` und `CompletedWithinMeasurement=false`. Das ist im rekonstruierten Baseline-Worktree erwartbar: Die Kopie enthält bewusst nur Migrationen, Domain-/DTO-/Testinfrastruktur und den Messtest, nicht die produktive Ausführung (`FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs`, `AccountReconciliationBaselineService.cs`, `FinanceManager.Web/Services/Accounts/AccountReconciliationTaskExecutor.cs`); die nicht kopierte Baseline-`SchemaPatcher.cs` kennt auch nicht die im Finalstand vorhandene Fortsetzungslogik aus `FinanceManager.Infrastructure/Setup/SchemaPatcher.cs:137-169`. Die neuen Overlap-/Capture-Assertions in `AccountIntegrityLoadMeasurementTests.cs:203-222` sind aber unconditional und daher in dieser Baseline nicht erfüllbar. Das ist ein Test-/Methodikdefekt der Baseline-Kompatibilität. Er erzeugt das rote Baseline-Ergebnis, ist aber nicht die Ursache des finalen Performance-Budgetverstoßes, weil das vollständige Baseline-Rohartefakt vorhanden ist und der Finallauf erst später an einem konkreten Grenzwert scheitert.
2. **Realer planrelevanter Performancebefund im Finalstand:** Der Finallauf erfüllt die Overlap-/Capture-Nachweise und die Buchungsinvarianz, scheitert aber in der echten Baseline-Gegenüberstellung bei `AccountIntegrityLoadMeasurementTests.cs:252` über `ComparePageMode`/`AssertWithinLimit` (`AccountIntegrityLoadMeasurementTests.cs:743-756`): `reconciliationActive/accountCard P95 regressed: baseline 1156,60 ms, current 1410,97 ms, allowed 1387,92 ms`. Der P95 liegt 23,05 ms über der harten Grenze und 254,37 ms über der Baseline.

Der Kontokarten-P95-Verstoß ist kein Einzelausreißer. Die 30 Kontokarten-Samples des Finalstands zeigen eine deutliche Phasenkonzentration: Die ersten 13 überlappenden Samples liegen bei 681–893 ms (Median 771,86 ms). Die unmittelbar folgenden Samples 14–20, noch innerhalb des beobachteten Running-Fensters, liegen bei 1058–1420 ms mit Median 1281,52 ms und Mittelwert 1260,80 ms; vier dieser sieben Samples liegen über 1200 ms, zwei über der erlaubten 1387,92-ms-Grenze und fünf über dem Baseline-Maximum von 1173,13 ms. Erst nach dem Ende der Reconciliation fallen die restlichen zehn Samples auf 928–1116 ms. Das Muster ist also ein systematischer Latenzschwanz während der späten Korrektur-/Verifikationsphase der Reconciliation, nicht ein isolierter Browserausreißer.

Gleichzeitig sind die anderen zentralen Performance-Nachweise erfüllt und müssen nicht geschönt werden:

- Die Buchungsinvarianz ist in R3 erfüllt: aktiver Monitor Median/P95 **36,44/45,60 ms** gegenüber deaktiviertem Monitor **39,77/47,66 ms**. Jeweils nur das erste Sample ist ein großer Initialausreißer (aktiv 739,17 ms, deaktiviert 786,03 ms); der zweitgrößte aktive Wert liegt bei 62,42 ms. Es gibt kein Wiederholungscluster wie in R2 und kein `BOOKING_IN_PROGRESS`.
- Die konservative Schreiblatenzprobe hat 1198 Samples, Maximum **325,08 ms**, P95 **15,56 ms** und **0 Busy-Timeout-Fehler**; das harte 500-ms-Schreibsperrbudget ist eingehalten. Die größten Schreibproben (325,08/317,76 ms) fallen in die aktive Reconciliation, bleiben aber deutlich unter 500 ms.
- Die Capture-Phase ist diesmal real überlappt nachgewiesen: 40/40 capture-geschriebene Protokolleinträge entstehen innerhalb des Schreibprobenfensters; die Reconciliation wurde 29.744,79 ms als Running beobachtet, 80 Seiten-Samples überlappen dieses Fenster und beide Runs enden innerhalb der Messung als Completed.
- Der Neustart-Median ist mit **3408,29 ms** gegenüber der Baseline **3425,67 ms** sogar 17,38 ms niedriger und damit deutlich innerhalb des +1-s-Budgets.
- Alle anderen 17 Seiten-Median-/P95-Vergleiche sind innerhalb ihrer Grenzen; Home und Kontenliste sind während der Reconciliation im Finalstand sogar deutlich schneller als im Baseline-Artefakt.

**Bewertung Task 178: Nicht bestanden.** Die DEFERRED-only-Umstellung hat den R2-Buchungsbefund behoben und die Schreibsperre bleibt im Budget, aber die Kontokarte während der Reconciliation verletzt weiterhin eine harte P95-Grenze. Zusätzlich ist die Baseline-Messimplementation wegen der unconditional Overlap-/Capture-Assertions nicht baseline-kompatibel; dieser Testdefekt muss vor der nächsten Messrunde korrigiert werden, ohne den realen Overlap-Nachweis im Finallauf zu verwässern.

### Task 179 — Diff auf externe Kanäle, Pakete und root-absolute Pfade

Erneute Prüfung gegen `17b47cfdad7993e6cc3c6c2bb3ced18427445585` vor den Dokumentationsaktualisierungen dieser Abnahmerunde:

- Der rescannte Diff umfasste 230 geänderte/neue Dateien; 181 Quell-/Ressourcendateien wurden zeilenweise auf neue URL-/IP-/Netzwerkmuster geprüft. Für root-absolute interne Pfadmuster wurden **0 Treffer** gefunden (`/tmp/fm-issue745-acceptance-r3/diff-external-root-scan.txt`).
- Der Guard `RazorRootAbsolutePathTests` ist zusätzlich **6/6 grün** (Exit 0, 1,6 s Testdauer; `/tmp/fm-issue745-acceptance-r3/guard-root-paths.log`).
- Geänderte Dependency-Manifeste sind nur `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` und `FinanceManager.Tests/FinanceManager.Tests.csproj`. Ihre Diffs enthalten keine `PackageReference`- oder npm-Zeilen, sondern nur die Backup-Testdatenkopie, `InternalsVisibleTo` und Testdaten-Ausgabe-Einstellungen (`/tmp/fm-issue745-acceptance-r3/csproj-diff.txt`).
- Es gibt keine untracked Dependency-Manifeste; `external/` und `NuGet.config` bleiben unverändert.
- Alle 15 externen/network-artigen Kandidaten im Diff sind harmlos (`/tmp/fm-issue745-acceptance-r3/diff-external-candidates.txt` und `diff-external-assessment.txt`): EF-Dokumentationskommentar `https://aka.ms/efcore-docs-migrations-conflicts` im generierten Snapshot, loopback/lokale Test-URLs (`127.0.0.1`, `localhost`), TEST-NET-3-Testdaten `198.51.100.7`, rein kommentierte Testhinweise und testinterne `HttpClient`-Verwendungen. Kein neuer produktiver externer Kanal.

**Bewertung Task 179: Erledigt/bestanden.**

### Ergebnis der Abnahmerunde R3 und nächste erforderliche Korrekturen

| Task | Bewertung R3 |
|---|---|
| 175 Build und alle Testsuiten | **Nicht bestanden** — vollständige E2E-Suite 368/369 wegen instabiler testseitiger Render-Synchronisation; isolierte Wiederholung grün |
| 176 Regressionseinzelbelege | **Bestanden** |
| 177 Dark-only-Screenshots sichten | **Bestanden** |
| 178 Lastmessung und Grenzen | **Nicht bestanden** — `reconciliationActive/accountCard` P95 1410,97 ms bei erlaubten 1387,92 ms; zusätzlich Baseline-Messharness nicht baseline-kompatibel |
| 179 Diff-/Guard-Prüfung | **Erledigt/bestanden** |

Vor jeder weiteren Abnahme sind im Implementierungsstrang mindestens erforderlich:

1. Die Zurücknavigationsprobe in `AccountReconciliationProtocolTests` gegenüber erneutem Rendern der Kontenliste stabil zu machen. Es reicht nicht aus, den Kontotext einmal momentan zu sehen und danach den Body erneut ohne Stabilitäts-/Persistenzbedingung zu lesen. Produktcode ist hierfür nach derzeitiger Befundlage nicht nachweisbar defekt.
2. Den Kontokarten-Latenzschwanz während der späten Reconciliation-/Verifikationsphase zu analysieren und plankonform zu beheben. Die DEFERRED-only-Lesetransaktionen verhindern nachweislich eine Überschreitung des 500-ms-Schreibsperrbudgets; sie schließen aber weder Ressourcen- noch Warteschlangenkonkurrenz des vollständigen Scan-/Korrekturablaufs auf die Kontokarte aus. Diese Verursachung ist im Implementierungsstrang zu prüfen, nicht vom Abnahmeagenten zu raten.
3. Die Lastmessung baseline-kompatibel zu machen: Der finale Overlap-/Capture-Nachweis muss bestehen bleiben, darf aber nicht unconditional in einem Ausgangsworktree verlangt werden, der definitionsgemäß keine Reconciliation-Ausführung enthält. Die Baseline muss weiterhin ohne Produkt-Reconciliation gemessen werden, sonst wäre sie keine Baseline mehr.
4. Erst danach erneut die vollständige E2E-Suite und eine frische Back-to-back-Performancemessung auf dem dann finalen Stand auszuführen. Die Kalenderzeit-Gatter der Tasks 180/181 bleiben bis zu zwei grünen Abnahmevoraussetzungen und der ausdrücklichen Anwenderankündigung unangetastet.

---

## Implementierungsrunde nach R3 — Korrektur der drei R3-Abnahmemängel (Implementierungsvermerk, keine Abnahme)

Dieser Abschnitt dokumentiert ausschließlich die Implementierungskorrekturen und deren Nachweisläufe. Die Abnahmebewertung obliegt dem Abnahmeagenten; die obigen R3-Bewertungen bleiben unverändert.

### Korrektur 1 (Task 175): Stabile Render-Synchronisation im Zurücknavigations-E2E-Test

`FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationProtocolTests.cs`: Die momentane Textprobe (`WaitForFunctionAsync` auf innerText 'GiroLegacy') wurde durch das projektkonforme Stabilitätsmuster ersetzt: Vor dem Zurückklick wird über `CaptureElementBaselineAsync` eine Baseline des Listen-Containers (`.generic-list-table-wrap`) aufgenommen, nach dem URL-Wait wartet `WaitForStableElementAsync` (quietMilliseconds: 400) auf ein stabil gerendertes, nicht mehr neu verhandeltes Element, bevor der Text gelesen wird. Hilfsfunktionen in `FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs`. Produktcode war nach Befundlage nicht defekt und wurde hierfür nicht geändert.

Nachweis: isolierter Lauf `dotnet test --filter FullyQualifiedName~AccountReconciliationProtocolTests` grün (2/2, Exit 0), zusätzlich Wiederholungsläufe zur Stabilitätsprobe (siehe Abschlussmeldung des Implementierungsstrangs).

### Korrektur 2 (Task 178): Kontokarten-Latenzschwanz — Ursachenanalyse und Behebung

**Ursachenanalyse.** Die R3-Messung zeigte den Latenzschwanz in der späten Reconciliation-Phase. Die Sample-Korrelation ergab zwei überlagerte Verursachungen:

1. Die lückenlose Kette von Scan-Lesetransaktionen (Korrektur- und Verifikationsschleifen der Reconciliation sowie die Monitor-Scanpässe) sättigt den Lesepfad: Obwohl DEFERRED-Transaktionen die Schreibsperre korrekt vermeiden, konkurriert die CPU-/Allocationslast des zeilenweisen korruptionstoleranten Parsens (50.000 Postings je Monitorpass bzw. 20.000+ Zusatzpostings je Reconciliation-Konto) mit der interaktiven Kontokartenabfrage. Der Engpass ist nicht die Sperre, sondern die Duty-Cycle-Sättigung: Die Scans liefen streng back-to-back ohne jede kooperative Pause.
2. Ein Großteil der Scan-CPU entfiel auf generische `DateTime.TryParse`-Aufrufe pro Zeile (mehrere Mikrosekunden je Parse, zwei Datumsfelder je Posting-Zeile), obwohl EF Core die Werte in einem einzigen kanonischen TEXT-Format speichert.

**Korrekturen (allesamt ohne Verwässerung der Korrektheitsarchitektur — jeder Scan liest weiterhin jede Zeile vollständig, optimistische Scans, Guards und DEFERRED-Semantik unverändert):**

- `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs`: Kooperatives Pacing (40 ms) zwischen zwei Konten der Korrektur-/Verifikationsschleifen, immer außerhalb jeder Transaktion; Batch-Pacing im Posting-Scan (Pause alle 1.500 Zeilen um 12 ms) nur in den beiden Deferred-Scan-Pfaden — niemals in Schreibtransaktionen.
- `FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs`: Gleiches Inter-Konto-Pacing in der Capture-Schleife (Factory-Variante).
- `FinanceManager.Infrastructure/Accounts/AccountIntegrityCheckService.cs`: Inter-Konto-Pacing im Monitorpass, nach Fast-Path-Einführung auf 100 ms je Konto erhöht; jeder Pass scannt weiterhin jedes Konto vollständig — das Pacing streckt den Pass lediglich über die Wanduhrzeit (produktiv irrelevant, da die Passkadenz stündlich ist).
- `FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs`: Fast-Path-Parse `TryParseEfDateTimeFast` für das kanonische EF-DateTime-TEXT-Format (`yyyy-MM-dd HH:mm:ss[.fffffff]`) mit exakt demselben Ergebniswert (Unspecified-Kind) wie der generische Parse; jeder andere Input — korrupt oder ungewöhnlich — fällt unverändert auf `DateTime.TryParse(..., RoundtripKind)` zurück, sodass die Korruptionstoleranz-Semantik bitgleich bleibt. Format empirisch an geseedeter Messdatenbank verifiziert (`2023-12-01 00:00:00`). Einsatz in beiden Scanlesepfaden (Postings und Aggregate).

**Wirkung in der Finalmessung (Back-to-back gegen frisch gemessene Baseline des Worktrees `issue745-baseline-17b47cfdad`, beide Artefakte am selben Morgen auf derselben Maschine):**

| Modus/Route | Baseline Median | Final Median | Baseline P95 | Final P95 | Bewertung |
|---|---:|---:|---:|---:|---|
| monitorWaiting/home | 175,9 | 167,2 | 209,0 | 183,9 | PASS |
| monitorWaiting/accountList | 219,8 | 200,9 | 256,0 | 254,8 | PASS |
| monitorWaiting/accountCard | 315,6 | 271,3 | 360,5 | 320,0 | PASS |
| monitorActive/home | 123,0 | 157,7 | 140,8 | 181,9 | PASS |
| monitorActive/accountList | 156,9 | 129,3 | 176,0 | 209,8 | PASS |
| monitorActive/accountCard | 208,4 | 165,9 | 213,9 | 190,2 | PASS |
| reconciliationActive/home | 172,8 | 190,0 | 195,7 | 210,2 | PASS |
| reconciliationActive/accountList | 228,1 | 252,0 | 260,7 | 285,8 | PASS |
| reconciliationActive/accountCard | 995,1 | 785,3 | 1277,0 | 1336,2 | PASS |

- Gesamtergebnis des Messlaufs: **bestanden (Exit 0)**, Artefakt `FinanceManager.Tests.E2E/bin/Debug/net11.0/artifacts/account-integrity-load/load-measurement-20261230-073523.json`, TRX `FinanceManager.Tests.E2E/TestResults/test-results-performance-final-fix4.trx`; Baseline-Artefakt `load-measurement-20261230-071118.json` im Baseline-Worktree.
- Primärbefund R3 geheilt: `reconciliationActive/accountCard` Median 785,3 ms gegenüber Baseline 995,1 ms — der Finalstand ist unter Last sogar schneller als die Baseline; P95 1336,2 ms innerhalb der Grenze 1532,4 ms (Baseline 1277,0 + 20 %). Zum Vergleich R3: P95 1410,97 ms bei Grenze 1387,92 ms (FAIL um 23 ms).
- Monitor-Overhead in sich: `monitorActive/accountCard` Median 165,9 ms liegt **unter** der Baseline 208,4 ms. Intra-Lauf-Differenz aktiv vs. wartend auf Home/Kontenliste im Probe-Lauf 073029: ±0 ms (160,6/164,2 bzw. 197,0/201,7) — der generische Scan-Druck ist beseitigt.
- Buchungsinvarianz: monitorActive Median 31,80 ms / P95 40,07 ms gegenüber monitorDisabled 51,01/66,97 ms — PASS.
- Schreibprobe: n=2.812, Median 0,71 ms, P95 1,00 ms, Max 130,46 ms, 0 Busy-Timeout-Fehler — 500-ms-Budget deutlich eingehalten.
- Neustart bis erste Gesundheit: Final 2291,73 ms vs. Baseline 2313,94 ms — innerhalb des +1-s-Budgets.
- Strukturnachweise: Reconciliation 53.687,1 ms als Running beobachtet, 90 überlappende Seiten-Samples, Capture 40/40 innerhalb des Schreibprobenfensters, beide Runs Completed innerhalb der Messung.

**Methodikrestriktion (dokumentiert, nicht verschwiegen):** Der Cross-Run-Vergleich gegen ein Baseline-Artefakt bleibt rauschanfällig: Im Baseline-Worktree sind `monitorWaiting` und `monitorActive` produktidentisch (der Monitor existiert dort nicht), ihre Baseline-Messwerte differieren dennoch um bis zu ~100 ms (z. B. Kontokarte 315,6/360,5 vs. 208,4/213,9) — reines Maschinenrauschen zwischen zwei Minuten eines Laufs. Zwei Probe-Finalmessungen vor der grünen Finalmessung scheiterten an dieser Rauschasymmetrie (`monitorActive/accountCard` Median 334 bzw. P95 363 bei identischem Produktcode in den früheren Iterationen vor der Fast-Path-/Pacing-Verschärfung), während dieselben Läufe den Primärbefund `reconciliationActive/accountCard` bereits PASS zeigten. Die Produktkorrekturen sind anhand der Intra-Lauf-Differenzen (aktiv vs. wartend im selben Prozess) nachgewiesen; der absolute Cross-Run-Vergleich bleibt der vom Harness vorgegebenen Methodik überlassen.

### Korrektur 3 (Task 178, Methodik): Baseline-Kompatibilität des Messharness

`FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityLoadMeasurementTests.cs`: Neues Env-Flag `FM_E2E_BASELINE_MODE=1` für Baseline-Messungen. Es überspringt ausschließlich die vier Overlap-/Capture-Assertions (runningObserved, overlappingSamples, captureEvidence Total/WithinWindow) sowie den 30-s-Running-Wait — also genau die Nachweise, die definitionsgemäß nur die Reconciliation-Ausführung erbringen kann, die im Baseline-Worktree nicht existiert. Artefakt-Schreiben, Schreibproben-Budget und sämtliche Regressionsvergleiche bleiben im Baseline-Modus hart aktiv. Der Finallauf läuft ohne das Flag mit unverändert vollständigem Nachweisumfang. Dokumentiert in `plan.md`.

Nachweis: Baseline-Lauf im Worktree mit `FM_E2E_BASELINE_MODE=1` grün (Exit 0), Artefakt `load-measurement-20261230-071118.json`; Finallauf ohne Flag mit allen Strukturnachweisen grün (siehe Korrektur 2).

### Fokussuites dieser Implementierungsrunde

- `FinanceManager.Tests` gefiltert `AccountIntegrityCheckServiceTests|AccountReconciliation`: **154/154 grün** (3 min), darunter die Korruptionstoleranz- und Scan-Verhaltensnachweise gegen die geänderten Lesepfade.
- Isolierter E2E-Lauf `AccountReconciliationProtocolTests`: **4× 2/2 grün** (ein initialer Lauf plus drei Wiederholungen, jeweils Exit 0, ~21 s je Lauf) — die zuvor instabile Zurücknavigationsprobe ist damit wiederholt stabil.

Die vollständige E2E-Suite und die abschließende kalenderzeitliche Gatterprüfung verbleiben gemäß R3-Vorgabe beim Abnahmestrang.

---

## Erneute vollständige Abnahmerunde R4 (2026-12-30, Abnahmeagent)

Diese datierte Abnahmerunde bewertet den finalen uncommitteten Implementierungsstand auf HEAD `afc0c8fc6430bca1ee7df4b099ad6c5c68cd6031`. Die früheren Runden R1/R2/R3 und die Implementierungsvermerke bleiben als Verlauf unverändert. Für alle Browserläufe dieser Runde galt `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; `FM_E2E_PERFORMANCE` war in den normalen Suiten ausdrücklich entfernt und nur für die beiden Lastmessungen gesetzt. `FM_E2E_BASELINE_MODE=1` wurde ausschließlich im Baseline-Messlauf gesetzt; der Finallauf lief ohne dieses Flag. Der Abnahmeagent hat weder Produkt- noch Testcode korrigiert und nichts committet oder gepusht. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet.

### Task 175 — Build und alle Testsuiten

| Prüfung | Ergebnis dieser Runde | Nachweis |
|---|---:|---|
| `dotnet build FinanceManager.sln -c Debug` | **0 Fehler, 190 Warnungen**, Exit 0, 21,65 s (08:17:31–08:17:53 UTC) | `/tmp/fm-issue745-acceptance-r4/solution-build.log` |
| Unit-/Komponententests `FinanceManager.Tests` ohne `Category=OsInterface` | **4288/4288 grün**, Exit 0, 3 min 47 s (08:18:24–08:22:13 UTC) | `/tmp/fm-issue745-acceptance-r4/unit-tests.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r4/test-results-regular-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r4/unit-trx-analysis.txt` |
| Node-Tests `npm run test:release-version` | **54/54 grün**, Exit 0, 3,56 s Testdauer (08:18:30–08:18:34 UTC) | `/tmp/fm-issue745-acceptance-r4/node-tests.log` |
| Integrationstests `FinanceManager.Tests.Integration` | **289/289 grün**, Exit 0, 10 min 56 s (08:22:38–08:33:35 UTC) | `/tmp/fm-issue745-acceptance-r4/integration-tests.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r4/test-results-regular-integration.trx`; Auswertung `/tmp/fm-issue745-acceptance-r4/integration-trx-analysis.txt` |
| Vollständige E2E-Suite `FinanceManager.Tests.E2E` | **369/369 grün**, Exit 0, 36 min 33 s (08:33:54–09:10:28 UTC) | `/tmp/fm-issue745-acceptance-r4/e2e-tests.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r4/test-results-e2e-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r4/e2e-trx-analysis.txt` |

Die in R3 einmalig rote Zurücknavigationsprobe `AccountReconciliationProtocolTests.ProtocolDetailsAndBackNavigation_ShouldFollowOriginatingList` ist in dieser vollständigen Suite grün. Die sechs Visual-Evidence-Tests sind ebenfalls innerhalb derselben Suite grün (`/tmp/fm-issue745-acceptance-r4/visual-test-outcomes.txt`). Der Prestart-Prozesscan vor der E2E-Suite fand keine verwaisten FinanceManager-/Playwright-Prozesse (`/tmp/fm-issue745-acceptance-r4/e2e-prestart-process-scan.txt`); es traten keine Portkollisionen oder sonstigen Infrastrukturabbrüche auf.

**Bewertung Task 175: Bestanden.**

### Task 176 — Regressionseinzelbelege

Die Einzelbelege wurden in R4 frisch wiederholt, obwohl die seit R3 geänderten Produktdateien die Security-/Notification-Fachbereiche nicht betreffen:

| Prüfung | Ergebnis | Nachweis |
|---|---:|---|
| `SecurityPriceErrorRecoveryTests` | **3/3 grün**, Exit 0, 4,0 s Testdauer (08:22:47–08:22:52 UTC) | `/tmp/fm-issue745-acceptance-r4/regression-securityprice.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r4/test-results-regression-securityprice-r4.trx` |
| `SecurityTrendReversalE2ETests` mit Chromium | **3/3 grün**, Exit 0, 21,8 s Testdauer (08:23:11–08:23:33 UTC) | `/tmp/fm-issue745-acceptance-r4/regression-securitytrend.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r4/test-results-regression-securitytrend-r4.trx` |

**Bewertung Task 176: Bestanden.**

### Task 177 — frische Dark-only-Visual-Evidence und vollständige manuelle Sichtung

Während des vollständigen E2E-Laufs wurde ein neues Evidence-Verzeichnis erzeugt:

`FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261230T083434Z-d48a9a9969a34427a9e438c855e6d4e2/`

Das Manifest hat `evidenceVersion=2`, `browserEngines=Chromium`, `productTheme=dark-only`, `systemColorSchemeEmulation=dark`, `captureCount=12` und UTC-Aufnahmezeitpunkte zwischen 08:34:37 und 08:35:06. Alle sechs Visual-Evidence-Tests der vollständigen Suite sind grün; alle zwölf Dateien existieren und wurden vom Abnahmeagenten einzeln tatsächlich gesichtet, nicht nur stichprobenartig. Die Sichtung ist mit Bildmaßen in `/tmp/fm-issue745-acceptance-r4/visual-files.txt`, SHA256 in `/tmp/fm-issue745-acceptance-r4/visual-evidence-r4-sha256.txt` und in Klartext in `/tmp/fm-issue745-acceptance-r4/visual-inspection.txt` dokumentiert; eine konservierte Kopie liegt unter `/tmp/fm-issue745-acceptance-r4/visual-evidence-r4/`.

| Zustand | Desktop-Sichtung | Mobil-Sichtung |
|---|---|---|
| Abschlussbenachrichtigung | Dunkle Home-Oberfläche; Titel, Erklärtext, 3 geprüfte Konten, 1 korrigierter Saldo, 12 korrigierte Periodenwerte, Zeitpunkt, Protokoll-Schaltfläche und Schließen-X vollständig lesbar. Kein horizontaler Überlauf. | 390 × 844; alle Inhalte brechen vollständig in der Karte um, Protokoll-Schaltfläche und Schließen-X bleiben sichtbar. |
| Integritäts-/Divergenzbenachrichtigung | Amber-Warnfläche mit GiroLegacy, Differenz −5,00, Hinweis auf unveränderte Daten, Review-Schaltfläche und Zeitpunkt; darunter die Abschlussmeldung. Beide Dismiss-Glyphen sichtbar. | 390 × 976; langer Erklärtext bricht vollständig um, Warn- und Abschlusskarte bleiben ohne horizontales Zuschneiden lesbar. |
| Fehlerbenachrichtigung | Warnkarte nennt Fehlschlag und Fortsetzung beim nächsten Anwendungsstart ohne Finanzdetails; Protokoll-Schaltfläche, Zeitpunkt und Schließen-X sichtbar. | 390 × 844; derselbe Inhalt ist vollständig umbrochen und bedienbar. |
| Protokollliste | Tabelle mit `GiroLegacy`, `GiroMixed` und `GiroConsistent`; Salden, Differenzen, Status und Capture-Zeit lesbar; `GiroMixed` warnfarben. Zusammenfassung: Completed, 3 Konten, 1 Saldenkorrektur, 12 Periodenkorrekturen, 0 nicht abgleichbar. | 390 × 1660; vollständige Kartenansicht mit Source, Status, Salden, Differenz, Capture-Zeit und Wrong/Missing/Surplus/Unreadable je Konto plus vollständiger Zusammenfassung. Kein Rückfall auf den Vier-Spalten-Fallback. |
| Periodendetails | Kontokopf, Erklärung und Warnhinweis vollständig. Die Zeilen Missing, Surplus, Unreadable und Wrong amount sind lesbar; `unreadable (stored value: not-a-number)` ist vollständig umbrochen statt ellipsiert. | 390 × 1785; alle vier Periodenkarten enthalten vollständige Beträge und Abweichungsarten. Der Rohwert bleibt vollständig sichtbar. |
| Leerzustand | Nur Tabellenkopf/`No items` plus verständliche Zusammenfassung `No reconciliation was required for this user.`; keine erfundenen Konten, Salden oder Korrekturzahlen. | 390 × 844; derselbe verständliche Leerzustand ohne horizontalen Überlauf. |

Die Darstellung ist durchgehend dunkel und kontrastreich; Warn-/Infoflächen sind unterscheidbar, Dismiss-Glyphen sichtbar, mobile Inhalte vollständig und horizontaler Überlauf fehlt. Vertikales Scrollen der langen mobilen Karten ist sachlich erwartbar und kein Fehler.

**Bewertung Task 177: Bestanden.**

### Task 178 — Lastmessung gegen den Ausgangsstand

Der Baseline-Worktree `D:\Repositories\softwareschmiede\issue745-baseline-17b47cfdad` auf Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585` wurde erneut mit den dokumentierten 18 kopierten Messdateien verwendet. Die SHA256-Prüfung ergab **18/18 Übereinstimmungen, 0 Mismatches** (`/tmp/fm-issue745-acceptance-r4/baseline-copy-manifest.txt`). Die statische Methodikprüfung bestätigt, dass der kopierte Baseline-Worktree weiterhin keine produktive Reconciliation-Ausführung enthält und dass das neue `FM_E2E_BASELINE_MODE`-Gate in der kopierten Messdatei vorhanden ist (`/tmp/fm-issue745-acceptance-r4/performance-methodology-static-check.txt`). Der erste vollständige Baseline-Build war grün (0 Fehler, 156 Warnungen, 22,28 s; im Methodiknachweis konserviert); der unmittelbar vor der Messung erneut ausgeführte inkrementelle Build war ebenfalls grün mit **0 Fehlern und 41 Warnungen** in 14,44 s (`/tmp/fm-issue745-acceptance-r4/baseline-build.log`). Nach vollständiger Artefaktsicherung wurde der temporäre Baseline-Worktree per `git worktree remove --force` entfernt (Exit 0, `/tmp/fm-issue745-acceptance-r4/baseline-worktree-remove.log`); das Force-Entfernen betraf nur diesen dokumentierten Messworktree, nicht das Hauptrepository.

Beide Messungen liefen unmittelbar hintereinander, sequenziell und mit derselben Engine Chromium. Vor dem Start fand der Prozesscan keine verwaisten FinanceManager-/Playwright-Prozesse (`/tmp/fm-issue745-acceptance-r4/performance-prestart-process-scan.txt`).

| Lauf | Ergebnis | Artefakte/Nachweise |
|---|---:|---|
| Baseline, `FM_E2E_PERFORMANCE=1`, **`FM_E2E_BASELINE_MODE=1`**, Chromium | **1/1 grün**, Exit 0, 5 min 14 s Testdauer | Artefakt `/tmp/fm-issue745-acceptance-r4/performance-baseline.json` (358223 Bytes, SHA256 `28c418795ee1760c9ae2b68a60d87e0d39e1d10a094cf7912e0f88886d3f70ed`); TRX `/tmp/fm-issue745-acceptance-r4/test-results-performance-baseline-r4.trx`; Log `/tmp/fm-issue745-acceptance-r4/performance-baseline.log` |
| Finaler Implementierungsstand, gleiche Engine, `FM_E2E_BASELINE_RESULTS`, **ohne** `FM_E2E_BASELINE_MODE` | **0/1 grün**, Exit 2, 4 min 46 s Testdauer | Artefakt `/tmp/fm-issue745-acceptance-r4/performance-current.json` (198652 Bytes, SHA256 `1c431c9da205e2bc4331b1a4122d6625d7fd6b9c9271e3122c84a3b0ac95b571`); TRX `/tmp/fm-issue745-acceptance-r4/test-results-performance-current-r4.trx`; Log `/tmp/fm-issue745-acceptance-r4/performance-current.log`; Auswertungen `/tmp/fm-issue745-acceptance-r4/performance-summary.txt`, `performance-detailed-analysis.txt`, `performance-deep-analysis.txt` |

Der Baseline-Lauf ist mit dem neuen Flag jetzt formal grün. Das Artefakt bestätigt erwartungsgemäß `RunningObservedBeforeMeasurement=false`, `OverlappingPageSamples=0`, `CaptureEntriesCreatedTotal=0` und `CompletedWithinMeasurement=false`, weil der Baseline-Worktree definitionsgemäß keine Reconciliation-Ausführung enthält; gleichzeitig bleibt seine Schreibprobe mit n=5689, Max **257,77 ms** und 0 Busy-Timeouts im harten 500-ms-Budget. Die vier strukturell unerfüllbaren Overlap-/Capture-Assertions wurden nur dort übersprungen. Im Finallauf sind die vollständigen Strukturnachweise aktiv und erfüllt.

Beide Artefakte wurden vor den Budget-Assertions vollständig geschrieben und sind ausgewertet:

Baseline-Artefakt: `performance-baseline.json`, 358223 Bytes, SHA256 `28c418795ee1760c9ae2b68a60d87e0d39e1d10a094cf7912e0f88886d3f70ed`, erzeugt `2026-12-30T09:11:58.7722289Z`, Engine `Chromium`.
Final-Artefakt: `performance-current.json`, 198652 Bytes, SHA256 `1c431c9da205e2bc4331b1a4122d6625d7fd6b9c9271e3122c84a3b0ac95b571`, erzeugt `2026-12-30T09:17:18.1837998Z`, Engine `Chromium`.
Baseline-Datenstock: 2 Benutzer × 20 Konten, 50000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.
Final-Datenstock: 2 Benutzer × 20 Konten, 50000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.

| Messpunkt | Baseline Median | Final Median | Median-Grenze | Median | Baseline P95 | Final P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| Monitor wartend / Home | 131.94 | 202.35 (+70.41) | 181.94 | FAIL | 150.33 | 269.75 (+119.42) | 200.33 | FAIL |
| Monitor wartend / Kontenliste | 153.03 | 156.11 (+3.08) | 203.03 | PASS | 181.70 | 202.53 (+20.83) | 231.70 | PASS |
| Monitor wartend / Kontokarte | 201.10 | 203.91 (+2.80) | 251.10 | PASS | 260.52 | 226.89 (-33.63) | 310.52 | PASS |
| Monitor aktiv / Home | 132.11 | 134.00 (+1.89) | 232.11 | PASS | 136.68 | 168.44 (+31.77) | 236.68 | PASS |
| Monitor aktiv / Kontenliste | 157.03 | 158.18 (+1.15) | 257.03 | PASS | 194.60 | 190.39 (-4.21) | 294.60 | PASS |
| Monitor aktiv / Kontokarte | 199.60 | 212.62 (+13.02) | 299.60 | PASS | 243.30 | 249.20 (+5.90) | 343.30 | PASS |
| während Reconciliation / Home | 133.80 | 224.47 (+90.67) | 233.80 | PASS | 166.06 | 248.20 (+82.14) | 266.06 | PASS |
| während Reconciliation / Kontenliste | 160.36 | 305.35 (+144.99) | 260.36 | FAIL | 203.11 | 362.81 (+159.69) | 303.11 | FAIL |
| während Reconciliation / Kontokarte | 700.24 | 1311.52 (+611.27) | 840.29 | FAIL | 831.57 | 1599.60 (+768.03) | 997.88 | FAIL |

| Same-artifact-Buchungsinvarianz | Basis Median | Aktiv Median | Median-Grenze | Median | Basis P95 | Aktiv P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| 200 Buchungen aktiv vs. deaktiviert | 61.74 | 41.73 (-20.02) | 111.74 | PASS | 80.75 | 49.64 (-31.11) | 130.75 | PASS |
- Buchungen `monitorDisabled`: n=200, Median 61.74 ms, P95 80.75 ms, Max 1411.55 ms, >100 ms: 3, >200 ms: 1, zweitgrößter Wert 103.93 ms, Top5 `1411.55, 103.93, 101.97, 95.01, 92.31` ms.
- Buchungen `monitorActive`: n=200, Median 41.73 ms, P95 49.64 ms, Max 697.62 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 64.91 ms, Top5 `697.62, 64.91, 62.95, 58.03, 53.49` ms.

Neustart bis erste Gesundheit: Baseline-Median 2329.78 ms, Final-Median 2296.01 ms, Differenz -33.76 ms, Grenze 3329.78 ms, **PASS**; Final n=5.
Reconciliation-Overlap im Finallauf: runningObserved=true, completedWithinMeasurement=true, beobachtete Running-Dauer 65635.90 ms, überlappende Seiten-Samples 90, Witness-Samples 1678, Runs `92843749-d89d-4d17-ae62-87276e294aa6, 60a19065-14ea-4d00-a58d-74996ea3020b`.
Capture-Phase: 40/40 capture-geschriebene Protokolleinträge innerhalb des Write-Probe-Fensters (erforderlich mindestens 20 von 40).
Write-Probe: n=2924, Median 0.86 ms, P95 4.64 ms, Max 253.15 ms, Busy-Timeout-Fehler 0; Budget max. 500 ms **PASS**.
Externe Budgetauswertung aller oben tabellierten Planvergleiche einschließlich Neustart: **FAIL**.

Der Testprozess selbst scheitert an der ersten harten Budgetverletzung `monitorWaiting/home median`: Baseline **131,94 ms**, Final **202,35 ms**, erlaubt **181,94 ms**. Die externe Vollauswertung aller Budgets zeigt zusätzlich deutlich schwerere Verletzungen während der Reconciliation: Kontenliste Median/P95 **305,35/362,81 ms** bei Grenzen **260,36/303,11 ms**, Kontokarte Median/P95 **1311,52/1599,60 ms** bei Grenzen **840,29/997,88 ms**.

Die Verletzungen sind nicht als einzelner Infrastruktur-Flake einzuordnen: Es gab keine Portkollision, keinen Browserstartfehler und keinen Messabbruch; beide Artefakte sind vollständig. Eine Wiederholung nach der Infrastruktur-Flake-Ausnahme war daher nicht zulässig und wurde nicht durchgeführt. Zugleich muss die Methodikrestriktion präzise dokumentiert werden:

- Im Finalartefakt ist `monitorWaiting/home` mit Median/P95 **202,35/269,75 ms** langsamer als `monitorActive/home` mit **134,00/168,44 ms**, obwohl der wartende Monitor noch nicht aktiv scannt. Diese Inversion spricht für einen starken umgebungs- oder phasenabhängigen Messfehler gerade im ersten Seitenmodus.
- Die Reconciliation-Verletzungen sind dagegen weder knapp noch durch die dokumentierte Cross-Run-Unsicherheit von etwa ±100 ms erklärbar: Kontenliste +144,99/+159,69 ms über Baseline, Kontokarte +611,27/+768,03 ms über Baseline.
- Die Kontokarten-Sequenz im Finallauf ist phasenförmig: Die ersten zwanzig Samples liegen überwiegend bei etwa 1248–1603 ms (Segmentmedien 1397,04 und 1369,94 ms); erst die letzten zehn Samples fallen auf einen Segmentmedian von 902,23 ms mit Einzelwerten bis 647,55 ms. Die Kontenliste bleibt dagegen über alle drei Zehnersegmente erhöht (Segmentmedien 287,34/322,38/308,91 ms). Das ist kein Einzelausreißer, sondern eine breite Lastphasenverschiebung (`/tmp/fm-issue745-acceptance-r4/performance-deep-analysis.txt`).
- Die Reconciliation wurde im Finallauf **65.635,90 ms** als Running beobachtet; in den implementerseitigen Probe-/Finalmessungen desselben Produktstands lagen die beobachteten Laufzeiten bei etwa 53,7–55,0 s und die Kontokarte teils deutlich niedriger. Die Wiederholungsartefakte zeigen gleichwohl eine starke Streuung (`/tmp/fm-issue745-acceptance-r4/performance-repeatability-analysis.txt`). Auch die Baseline-Reconciliation-Werte desselben kopierten Messtests variieren zwischen R3 und R4 erheblich (`/tmp/fm-issue745-acceptance-r4/performance-baseline-repeatability-analysis.txt`). Diese Methodikinstabilität wird ausdrücklich festgestellt, sie ändert aber nichts an der formalen Budgetbewertung.

Positiv und nicht geschönt bleiben die übrigen zentralen Nachweise:

- Buchungsinvarianz im selben Finalartefakt: aktiver Monitor Median/P95 **41,73/49,64 ms** gegenüber deaktiviertem Monitor **61,74/80,75 ms** — deutlich PASS; kein `BOOKING_IN_PROGRESS`.
- Schreiblatenzprobe im Finallauf: n=2924, Median **0,86 ms**, P95 **4,64 ms**, Max **253,15 ms**, 0 Busy-Timeout-Fehler — das absolute 500-ms-Budget ist eingehalten.
- Capture-/Overlap-Nachweis im Finallauf: 40/40 Capture-Einträge innerhalb des Schreibprobenfensters, 90 überlappende Seiten-Samples, `runningObserved=true`, `completedWithinMeasurement=true`.
- Neustart bis erste Gesundheit: Final-Median **2296,01 ms** gegenüber Baseline **2329,78 ms**, Grenze **3329,78 ms** — PASS.
- Alle Monitor-aktiv-Vergleiche sowie Kontenliste/Kontokarte im wartenden Monitor sind innerhalb ihrer Grenzen; Home im wartenden Monitor und die beiden Reconciliation-Routen Kontenliste/Kontokarte sind FAIL.

**Bewertung Task 178: Nicht bestanden.** Die Baseline-Kompatibilität des Messharness ist jetzt hergestellt und die Schreib-/Buchungs-/Neustartbudgets sind grün. Die formale Back-to-back-Messung verletzt jedoch mehrere harte Seitenlatenzbudgets, darunter die Kontokarte und Kontenliste während der Reconciliation weit jenseits der dokumentierten Rauschgrößenordnung. Der Implementierungsstrang muss diesen Befund analysieren; der Abnahmeagent hat nichts korrigiert.

### Task 179 — Diff auf externe Kanäle, Pakete und root-absolute Pfade

Erneute Prüfung gegen `17b47cfdad7993e6cc3c6c2bb3ced18427445585` auf dem R4-Stand:

- Der rescannte Diff umfasste **232 geänderte/neue Dateien**; **182 Quell-/Ressourcendateien** wurden zeilenweise auf neue URL-/IP-/Netzwerkmuster geprüft. Für root-absolute interne Pfadmuster wurden **0 Treffer** gefunden (`/tmp/fm-issue745-acceptance-r4/diff-external-root-scan.txt`).
- Der Guard `RazorRootAbsolutePathTests` ist zusätzlich **6/6 grün** (Exit 0, 1,9 s Testdauer, 08:23:00–08:23:03 UTC; `/tmp/fm-issue745-acceptance-r4/guard-root-paths.log`).
- Geänderte Dependency-Manifeste sind nur `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` und `FinanceManager.Tests/FinanceManager.Tests.csproj`. Ihre Diffs enthalten keine `PackageReference`- oder npm-Zeilen (`/tmp/fm-issue745-acceptance-r4/csproj-diff.txt`, `diff-dependency-scan.txt`).
- Es gibt keine untracked Dependency-Manifeste; `external/`, `NuGet.config`, `package.json` und `package-lock.json` bleiben unverändert (`/tmp/fm-issue745-acceptance-r4/dependency-status.txt`).
- Alle 15 externen/network-artigen Kandidaten im Diff sind harmlos (`/tmp/fm-issue745-acceptance-r4/diff-external-candidates.txt` und `diff-external-assessment.txt`): EF-Dokumentationskommentar `https://aka.ms/efcore-docs-migrations-conflicts` im generierten Snapshot, loopback/lokale Test-URLs (`127.0.0.1`, `localhost`), TEST-NET-3-Testdaten `198.51.100.7`, rein kommentierte Testhinweise und testinterne `HttpClient`-Verwendungen. Kein neuer produktiver externer Kanal.

**Bewertung Task 179: Erledigt/bestanden.**

### Ergebnis der Abnahmerunde R4 und nächste erforderliche Korrekturen

| Task | Bewertung R4 |
|---|---|
| 175 Build und alle Testsuiten | **Bestanden** — Build 0 Fehler, Unit 4288/4288, Integration 289/289, Node 54/54, E2E 369/369 |
| 176 Regressionseinzelbelege | **Bestanden** — beide Einzelbelege frisch 3/3 grün |
| 177 Dark-only-Screenshots sichten | **Bestanden** — frische 12-Dateien-Evidence vollständig gesichtet |
| 178 Lastmessung und Grenzen | **Nicht bestanden** — formale Budgetverletzungen u. a. `reconciliationActive/accountCard` P95 1599,60 ms bei erlaubten 997,88 ms und `reconciliationActive/accountList` P95 362,81 ms bei erlaubten 303,11 ms |
| 179 Diff-/Guard-Prüfung | **Erledigt/bestanden** |

Vor einer weiteren Abnahme ist im Implementierungsstrang mindestens erforderlich:

1. Die breite Reconciliation-Latenzphase auf Kontenliste und Kontokarte zu analysieren und plankonform zu beheben. Die R4-Vertiefung zeigt keinen Einzelausreißer, sondern mindestens zwanzig überwiegend hohe Kontokarten-Samples und durchgehend erhöhte Kontenlisten-Segmente. Die DEFERRED-/Pacing-Korrekturen schützen die Schreibsperre und Buchungsinvarianz, beseitigen aber im formalen Lauf nicht die interaktive Latenz während der Scan-/Verifikationsphase.
2. Die Cross-Run-Instabilität der Seitenlatenzmethode bei der Ursachenanalyse ausdrücklich zu berücksichtigen, ohne die harten Planbudgets nachträglich aufzuweichen. Insbesondere ist zu klären, warum `monitorWaiting/home` im Finalstand langsamer als `monitorActive/home` war und warum die Reconciliation in R4 65,6 statt zuvor etwa 53,7–55,0 s beobachtet wurde.
3. Erst nach einer solchen Korrektur erneut eine frische Back-to-back-Performancemessung auf dem dann finalen Stand auszuführen. Task 175 ist bereits grün; bei produktiven Änderungen ist erneut mindestens die vollständige E2E-Suite zu prüfen.
4. Das Kalenderzeit-Gatter der Tasks 180/181 bleibt gesperrt und wurde nicht begonnen. Es kann erst nach einer grünen Lastmessung und der ausdrücklichen Anwender-Ankündigung vorbereitet werden.

## Erneute vollständige Abnahmerunde R5 (2026-12-30, Abnahmeagent)

Diese datierte Abnahmerunde bewertet den finalen uncommitteten Implementierungsstand nach der Drosselungsiteration (kooperative Scan-Drosselung `AccountIntegrityScanPacing`, vorgezogene CPU-Analyse, Beseitigung der doppelten Split-Aggregatladung der Kontokarte; Review GRÜN „Keine Befunde"). Die früheren Runden R1/R2/R3/R4 und die Implementierungsvermerke bleiben als Verlauf unverändert. Für alle Browserläufe dieser Runde galt `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; `FM_E2E_PERFORMANCE` war in den normalen Suiten ausdrücklich entfernt und nur für die beiden Lastmessungen gesetzt. `FM_E2E_BASELINE_MODE=1` wurde ausschließlich im Baseline-Messlauf gesetzt; der Finallauf lief ohne dieses Flag. Der Abnahmeagent hat weder Produkt- noch Testcode korrigiert und nichts committet oder gepusht. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet.

### Task 175 — Build und alle Testsuiten

| Prüfung | Ergebnis dieser Runde | Nachweis |
|---|---:|---|
| `dotnet build FinanceManager.sln -c Debug` | **0 Fehler, 190 Warnungen**, Exit 0, 13,86 s (11:23:07–11:23:21 UTC) | `/tmp/fm-issue745-acceptance-r5/solution-build.log` |
| Unit-/Komponententests `FinanceManager.Tests` ohne `Category=OsInterface` | **4289/4289 grün**, Exit 0, 3 min 45 s (11:23:56–11:27:41 UTC) | `/tmp/fm-issue745-acceptance-r5/unit-tests.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r5/test-results-regular-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r5/unit-trx-analysis.txt` |
| Node-Tests `npm run test:release-version` | **54/54 grün**, Exit 0, 3,66 s Testdauer (11:23:56–11:24:00 UTC) | `/tmp/fm-issue745-acceptance-r5/node-tests.log` |
| Integrationstests `FinanceManager.Tests.Integration` | **289/289 grün**, Exit 0, 8 min 48 s (11:28:37–11:37:25 UTC) | `/tmp/fm-issue745-acceptance-r5/integration-tests.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r5/test-results-regular-integration.trx`; Auswertung `/tmp/fm-issue745-acceptance-r5/integration-trx-analysis.txt` |
| Vollständige E2E-Suite `FinanceManager.Tests.E2E` | **369/369 grün**, Exit 0, 36 min 40 s (11:39:17–12:15:57 UTC) | `/tmp/fm-issue745-acceptance-r5/e2e-tests.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r5/test-results-e2e-tests.trx`; Auswertung `/tmp/fm-issue745-acceptance-r5/e2e-trx-analysis.txt` |

Der Unit-Umfang ist gegenüber R4 um einen Test gewachsen (4289 statt 4288; neue Absicherung der Drosselungsiteration). Alle sechs Visual-Evidence-Tests und alle fünf `AccountCardUxPlaywrightTests` sind innerhalb der vollständigen Suite grün (`/tmp/fm-issue745-acceptance-r5/visual-test-outcomes.txt`). Der Prestart-Prozesscan vor der E2E-Suite fand keine verwaisten FinanceManager-/Playwright-Prozesse (`/tmp/fm-issue745-acceptance-r5/e2e-prestart-process-scan.txt`); es traten keine Portkollisionen oder sonstigen Infrastrukturabbrüche auf.

**Bewertung Task 175: Bestanden.**

### Task 176 — Regressionseinzelbelege

| Prüfung | Ergebnis | Nachweis |
|---|---:|---|
| `SecurityPriceErrorRecoveryTests` | **3/3 grün**, Exit 0, 2,4 s Testdauer (bis 11:28:40 UTC) | `/tmp/fm-issue745-acceptance-r5/regression-securityprice.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r5/test-results-regression-securityprice-r5.trx` |
| `SecurityTrendReversalE2ETests` mit Chromium | **3/3 grün**, Exit 0, 21,1 s Testdauer (bis 11:29:06 UTC) | `/tmp/fm-issue745-acceptance-r5/regression-securitytrend.log`; TRX-Kopie `/tmp/fm-issue745-acceptance-r5/test-results-regression-securitytrend-r5.trx` |

**Bewertung Task 176: Bestanden.**

### Task 177 — frische Dark-only-Visual-Evidence und vollständige manuelle Sichtung

Während des vollständigen E2E-Laufs wurde ein neues Evidence-Verzeichnis erzeugt:

`FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/dark-only/20261230T114001Z-1b3baac9fa9a422382ca303a326eb405/`

Das Manifest hat `evidenceVersion=2`, `browserEngines=Chromium`, `productTheme=dark-only`, `systemColorSchemeEmulation=dark`, `captureCount=12` und UTC-Aufnahmezeitpunkte zwischen 11:40:04 und 11:40:30. Alle sechs Visual-Evidence-Tests der vollständigen Suite sind grün; alle zwölf Dateien existieren und wurden vom Abnahmeagenten einzeln tatsächlich gesichtet, nicht nur stichprobenartig. Die Sichtung ist mit Bildmaßen in `/tmp/fm-issue745-acceptance-r5/visual-files.txt`, SHA256 in `/tmp/fm-issue745-acceptance-r5/visual-evidence-r5-sha256.txt` und in Klartext in `/tmp/fm-issue745-acceptance-r5/visual-inspection.txt` dokumentiert; eine konservierte Kopie liegt unter `/tmp/fm-issue745-acceptance-r5/visual-evidence-r5/`.

| Zustand | Desktop-Sichtung | Mobil-Sichtung |
|---|---|---|
| Abschlussbenachrichtigung | Dunkle Home-Oberfläche; Titel, Erklärtext, 3 geprüfte Konten, 1 korrigierter Saldo, 12 korrigierte Periodenwerte, Zeitpunkt, Protokoll-Schaltfläche und Schließen-X vollständig lesbar. Kein horizontaler Überlauf. | 390 × 844; alle Inhalte brechen vollständig in der Karte um, Protokoll-Schaltfläche und Schließen-X bleiben sichtbar. |
| Integritäts-/Divergenzbenachrichtigung | Amber-Warnfläche mit GiroLegacy, Differenz −5,00, Hinweis auf unveränderte Daten, Review-Schaltfläche und Zeitpunkt; darunter die Abschlussmeldung. Beide Dismiss-Glyphen sichtbar. | 390 × 976; langer Erklärtext bricht vollständig um, Warn- und Abschlusskarte bleiben ohne horizontales Zuschneiden lesbar. |
| Fehlerbenachrichtigung | Warnkarte nennt Fehlschlag und Fortsetzung beim nächsten Anwendungsstart ohne Finanzdetails; Protokoll-Schaltfläche, Zeitpunkt und Schließen-X sichtbar. | 390 × 844; derselbe Inhalt ist vollständig umbrochen und bedienbar. |
| Protokollliste | Tabelle mit `GiroLegacy`, `GiroMixed` und `GiroConsistent`; Salden, Differenzen, Status und Capture-Zeit lesbar; `GiroMixed` warnfarben. Zusammenfassung Completed/3/1/12/0 und die Unreadable-Erklärbox vollständig lesbar. | 390 × 1660; Karten statt Tabelle, vollständig umbrochen, `GiroMixed` warnfarben, kein horizontaler Überlauf. |
| Periodendetails | Abweichungstabelle mit Missing/Surplus/Unreadable/Wrong amount; `unreadable (stored value: not-a-number)` bricht vollständig in der Zelle um; Unreadable-Zeile warnfarben. | 390 × 1785; vier Abweichungskarten, `unreadable (stored value: not-a-number)` bricht vollständig in der Karte um, kein horizontaler Überlauf. |
| Leerzustand | Verständliche Leermeldung „No reconciliation was required for this user." unter leerer Tabellenstruktur. | 390 × 844; derselbe Zustand vollständig umbrochen. |

Zusätzliche Kontokarten-Sichtung wegen des Preload-Fixes der doppelten Split-Aggregatladung: Die frisch in diesem Lauf erzeugten Aufnahmen `s620-account-card-enriched-layout.png` (1280 × 1127) und `s620-account-card-enriched-layout-mobile.png` (480 × 1770) zeigen die Kontokarte mit **korrekter Chart-Darstellung**: Einserien-Jahreschart im getitelten Panel mit Icon, Januar-2026-Negativbalken in Rot unterhalb der Nulllinie, positive November-/Dezember-Balken in Grün, vollständige Monatsachsenbeschriftung, Jahressummen Einnahmen 300,00/Ausgaben −390,00 und Saldenkarten vollständig. Weder leere noch doppelte noch teilgerenderte Charts; die geänderte Ladeabfolge hat die Darstellung nicht beeinträchtigt (`/tmp/fm-issue745-acceptance-r5/visual-inspection-accountcard.txt`, konservierte Kopien `/tmp/fm-issue745-acceptance-r5/s620-account-card-enriched-layout*.png`). Alle fünf `AccountCardUxPlaywrightTests` sind grün.

**Bewertung Task 177: Bestanden.**

### Task 178 — Lastmessung gegen den Ausgangsstand

Der Baseline-Worktree `D:\Repositories\softwareschmiede\issue745-baseline-17b47cfdad` auf Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585` wurde erneut mit den dokumentierten 18 kopierten Messdateien verwendet. Die SHA256-Prüfung ergab **18/18 Übereinstimmungen, 0 Mismatches** (`/tmp/fm-issue745-acceptance-r5/baseline-copy-manifest.txt`). Die statische Methodikprüfung bestätigt, dass der kopierte Baseline-Worktree weiterhin keine produktive Reconciliation-Ausführung enthält und dass das `FM_E2E_BASELINE_MODE`-Gate in der kopierten Messdatei vorhanden ist (`/tmp/fm-issue745-acceptance-r5/performance-methodology-static-check.txt`). Der Baseline-Build war grün (0 Fehler, 156 Warnungen, 18,56 s; `/tmp/fm-issue745-acceptance-r5/baseline-build.log`).

Beide Messungen liefen unmittelbar hintereinander (Gesamtphase 12:20:11–12:35:01 UTC), sequenziell und mit derselben Engine Chromium. Vor dem Start fand der Prozesscan keine verwaisten FinanceManager-/Playwright-Prozesse (`/tmp/fm-issue745-acceptance-r5/performance-prestart-process-scan.txt`); während der Messungen liefen keine anderen Builds oder Testsuiten.

| Lauf | Ergebnis | Artefakte/Nachweise |
|---|---:|---|
| Baseline, `FM_E2E_PERFORMANCE=1`, **`FM_E2E_BASELINE_MODE=1`**, Chromium | **1/1 grün**, Exit 0, 7 min 34 s Testdauer | Artefakt `/tmp/fm-issue745-acceptance-r5/performance-baseline.json` (831629 Bytes, SHA256 `43b19dcff7b4b4a099ee92324a13243b2b09dde8b5acd36ab00214d9b2a1ffcd`); TRX `/tmp/fm-issue745-acceptance-r5/test-results-performance-baseline-r5.trx`; Log `/tmp/fm-issue745-acceptance-r5/performance-baseline.log` |
| Finaler Implementierungsstand, gleiche Engine, `FM_E2E_BASELINE_RESULTS`, **ohne** `FM_E2E_BASELINE_MODE` | **0/1 grün**, Exit 2, 6 min 51 s Testdauer | Artefakt `/tmp/fm-issue745-acceptance-r5/performance-current.json` (707234 Bytes, SHA256 `519230874f792279ae48c3c30d4b3d5657624554536be101bb0bb26b974d75c9`); TRX `/tmp/fm-issue745-acceptance-r5/test-results-performance-current-r5.trx`; Log `/tmp/fm-issue745-acceptance-r5/performance-current.log`; Auswertungen `/tmp/fm-issue745-acceptance-r5/performance-summary.txt`, `performance-detailed-analysis.txt`, `performance-deep-analysis.txt` |

Baseline-Artefakt erzeugt `2026-12-30T12:20:48.6335763Z`, Engine `Chromium`; Final-Artefakt erzeugt `2026-12-30T12:28:24.3718445Z`, Engine `Chromium`.
Baseline-Datenstock: 2 Benutzer × 20 Konten, 50000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.
Final-Datenstock: 2 Benutzer × 20 Konten, 50000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.

| Messpunkt | Baseline Median | Final Median | Median-Grenze | Median | Baseline P95 | Final P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| Monitor wartend / Home | 117.58 | 119.50 (+1.92) | 167.58 | PASS | 133.04 | 184.44 (+51.40) | 183.04 | FAIL |
| Monitor wartend / Kontenliste | 135.86 | 236.59 (+100.74) | 185.86 | FAIL | 165.03 | 257.72 (+92.69) | 215.03 | FAIL |
| Monitor wartend / Kontokarte | 319.74 | 281.19 (-38.55) | 369.74 | PASS | 349.31 | 337.82 (-11.49) | 399.31 | PASS |
| Monitor aktiv / Home | 184.88 | 181.45 (-3.43) | 284.88 | PASS | 215.11 | 199.71 (-15.40) | 315.11 | PASS |
| Monitor aktiv / Kontenliste | 232.69 | 157.68 (-75.01) | 332.69 | PASS | 282.25 | 185.15 (-97.10) | 382.25 | PASS |
| Monitor aktiv / Kontokarte | 199.99 | 181.28 (-18.71) | 299.99 | PASS | 221.54 | 202.26 (-19.27) | 321.54 | PASS |
| während Reconciliation / Home | 189.80 | 189.08 (-0.72) | 289.80 | PASS | 209.14 | 210.68 (+1.55) | 309.14 | PASS |
| während Reconciliation / Kontenliste | 225.67 | 157.14 (-68.53) | 325.67 | PASS | 276.13 | 184.16 (-91.96) | 376.13 | PASS |
| während Reconciliation / Kontokarte | 681.54 | 350.27 (-331.27) | 817.85 | PASS | 765.33 | 387.27 (-378.05) | 918.39 | PASS |

| Same-artifact-Buchungsinvarianz | Basis Median | Aktiv Median | Median-Grenze | Median | Basis P95 | Aktiv P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| 200 Buchungen aktiv vs. deaktiviert | 36.51 | 36.82 (+0.31) | 86.51 | PASS | 43.89 | 46.82 (+2.93) | 93.89 | PASS |
- Buchungen `monitorDisabled`: n=200, Median 36.51 ms, P95 43.89 ms, Max 727.49 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 79.32 ms, Top5 `727.49, 79.32, 54.90, 51.54, 51.49` ms.
- Buchungen `monitorActive`: n=200, Median 36.82 ms, P95 46.82 ms, Max 706.18 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 61.63 ms, Top5 `706.18, 61.63, 59.18, 50.94, 50.26` ms.

Neustart bis erste Gesundheit: Baseline-Median 2303.31 ms, Final-Median 2269.89 ms, Differenz -33.42 ms, Grenze 3303.31 ms, **PASS**; Final n=5.
Reconciliation-Overlap im Finallauf: runningObserved=true, completedWithinMeasurement=true, beobachtete Running-Dauer 193647.86 ms, überlappende Seiten-Samples 90, Witness-Samples 6154, Runs `0d9f4882-3c70-4fc8-ad77-e2ba6f28345a, daa184b8-9034-461f-ba3b-208128567de2`.
Capture-Phase: 40/40 capture-geschriebene Protokolleinträge innerhalb des Write-Probe-Fensters (erforderlich mindestens 20 von 40).
Write-Probe: n=11728, Median 0.57 ms, P95 0.85 ms, Max 268.91 ms, Busy-Timeout-Fehler 0; Budget max. 500 ms **PASS**.
Externe Budgetauswertung aller oben tabellierten Planvergleiche einschließlich Neustart: **FAIL**.

Der Testprozess selbst scheitert an der ersten harten Budgetverletzung `monitorWaiting/home P95`: Baseline **133,04 ms**, Final **184,44 ms**, erlaubt **183,04 ms** — Überschreitung um **1,40 ms**. Die externe Vollauswertung aller Budgets zeigt zusätzlich `monitorWaiting/accountList` Median/P95 **236,59/257,72 ms** bei Grenzen **185,86/215,03 ms**. Alle anderen Budgets — ausdrücklich einschließlich sämtlicher `monitorActive`- und `reconciliationActive`-Vergleiche — sind erfüllt; die in R4 weit verletzte Kontokarte während der Reconciliation liegt jetzt mit Median/P95 **350,27/387,27 ms** um mehr als das Zweifache unter ihren Grenzen **817,85/918,39 ms** und zugleich deutlich unter den entsprechenden Baseline-Werten desselben Tages.

Befunde der Vertiefung (`/tmp/fm-issue745-acceptance-r5/performance-deep-analysis.txt`):

- Die verbleibenden Verletzungen betreffen ausschließlich den Modus `monitorWaiting`, in dem der Monitor definitionsgemäß noch wartet und keinerlei Scan-, Verifikations- oder Reconciliation-Last erzeugt. Eine produktive Verursachung durch die Integritätsüberwachung ist in diesem Modus strukturell ausgeschlossen; die Drosselungsiteration kann hier nicht wirken, weil es nichts zu drosseln gibt.
- Intra-Run-Invarianz innerhalb desselben Finalartefakts (Dokumentation, kein Budget-Ersatz): `reconciliationActive/monitorActive` je Route — Home **1,04×** (189,08 vs. 181,45 ms), Kontenliste **1,00×** (157,14 vs. 157,68 ms), Kontokarte **1,93×** (350,27 vs. 181,28 ms). Die Kontenliste ist während der laufenden Reconciliation im selben Lauf **exakt so schnell** wie bei lediglich aktivem Monitor — und zugleich im wartenden Modus desselben Laufs **1,50×** langsamer (236,59 ms) als bei aktivem Monitor (157,68 ms). Diese Inversion innerhalb eines einzigen Artefakts ist mit Produktlast unvereinbar und weist auf einen phasen-/umgebungsabhängigen Messfehler im ersten gemessenen Modus.
- Spiegelbildlich dazu zeigt die Baseline desselben Tages das Umkehrmuster: Dort ist `monitorWaiting/accountList` mit 135,86 ms schnell, während `monitorActive/accountList` mit 232,69 ms langsam ist — in R4 lagen die entsprechenden Baseline-Werte bei 153,03/157,03 ms. Die Cross-Run-Instabilität der Methode (dokumentiert etwa ±100 ms) tritt hier erneut in voller Größenordnung auf und diesmal zufällig zulasten des Finalstands.
- Die beobachtete Reconciliation-Laufzeit von 193,6 s gegenüber 65,6 s in R4 ist die erwartete und gewollte Wirkung der kooperativen Drosselung: Der Scan erstreckt sich über einen längeren Zeitraum bei deutlich reduzierter interaktiver Beeinflussung; die Überlappungsnachweise (90 Seiten-Samples, 6154 Witness-Samples, 40/40 Capture-Einträge) bleiben vollständig erfüllt.
- Es gab keine Portkollision, keinen Browserstartfehler und keinen Messabbruch; beide Artefakte sind vollständig. Eine Wiederholung nach der Infrastruktur-Flake-Ausnahme war daher nicht zulässig und wurde nicht durchgeführt.

Positiv und nicht geschönt bleiben die zentralen Nachweise:

- Buchungsinvarianz im selben Finalartefakt: aktiver Monitor Median/P95 **36,82/46,82 ms** gegenüber deaktiviertem Monitor **36,51/43,89 ms** — PASS; kein `BOOKING_IN_PROGRESS`.
- Schreiblatenzprobe im Finallauf: n=11728, Median **0,57 ms**, P95 **0,85 ms**, Max **268,91 ms**, 0 Busy-Timeout-Fehler — das absolute 500-ms-Budget ist eingehalten; die Baseline-Schreibprobe desselben Tages (n=13882, Max 267,94 ms, 0 Busy-Timeouts) liegt auf gleichem Niveau.
- Capture-/Overlap-Nachweis im Finallauf: 40/40 Capture-Einträge innerhalb des Schreibprobenfensters, 90 überlappende Seiten-Samples, `runningObserved=true`, `completedWithinMeasurement=true`.
- Neustart bis erste Gesundheit: Final-Median **2269,89 ms** gegenüber Baseline **2303,31 ms**, Grenze **3303,31 ms** — PASS.
- Sämtliche `monitorActive`- und `reconciliationActive`-Seitenbudgets sowie `monitorWaiting/home` Median und `monitorWaiting/accountCard` sind erfüllt; FAIL sind ausschließlich `monitorWaiting/home` P95 (um 1,40 ms) und `monitorWaiting/accountList` Median/P95.

**Bewertung Task 178: Nicht bestanden.** Die formale Back-to-back-Messung verletzt zwei harte Seitenlatenzbudgets im wartenden Monitormodus. Die Verletzung `monitorWaiting/home` P95 ist mit 1,40 ms ein knapper Rausch-FAIL; die Verletzung `monitorWaiting/accountList` liegt mit +100,74/+92,69 ms über Baseline in der Größenordnung der dokumentierten Cross-Run-Unsicherheit, jedoch formal jenseits der Grenzen. Die Bewertung erfolgt gemäß Vorgabe strikt; die dokumentierte Intra-Run-Invarianz und die Inversionsbefunde sind als Methodikbefunde festgehalten, ersetzen aber keine Budgeterfüllung. Der Implementierungsstrang muss entscheiden, wie mit der Methodikrestriktion umzugehen ist; der Abnahmeagent hat nichts korrigiert. Der Baseline-Worktree wurde nach Artefaktsicherung entfernt (`/tmp/fm-issue745-acceptance-r5/baseline-worktree-remove.log`, Exit 0).

### Task 179 — Diff auf externe Kanäle, Pakete und root-absolute Pfade

Erneute Prüfung gegen `17b47cfdad7993e6cc3c6c2bb3ced18427445585` auf dem R5-Stand:

- Der rescannte Diff umfasste **239 geänderte/neue Dateien**; **188 Quell-/Ressourcendateien** wurden zeilenweise auf neue URL-/IP-/Netzwerkmuster geprüft. Für root-absolute interne Pfadmuster wurden **0 Treffer** gefunden (`/tmp/fm-issue745-acceptance-r5/diff-external-root-scan.txt`).
- Der Guard `RazorRootAbsolutePathTests` ist zusätzlich **6/6 grün** (Exit 0, 1,9 s Testdauer, 11:24:22–11:24:25 UTC; `/tmp/fm-issue745-acceptance-r5/guard-root-paths.log`).
- Geänderte Dependency-Manifeste sind nur `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` und `FinanceManager.Tests/FinanceManager.Tests.csproj`. Ihre Diffs enthalten keine `PackageReference`- oder npm-Zeilen — nur Testdaten-`None Include`-Einträge (`/tmp/fm-issue745-acceptance-r5/dependency-status.txt`, `diff-dependency-scan.txt`).
- Es gibt keine untracked Dependency-Manifeste; `external/`, `NuGet.config`, `package.json` und `package-lock.json` bleiben unverändert (`/tmp/fm-issue745-acceptance-r5/dependency-status.txt`).
- Alle 17 externen/network-artigen Kandidaten im Diff sind harmlos (`/tmp/fm-issue745-acceptance-r5/diff-external-candidates.txt` und `diff-external-assessment.txt`): EF-Dokumentationskommentar im generierten Snapshot, loopback/lokale Test-URLs (`127.0.0.1`, `localhost`), TEST-NET-3-Testdaten `198.51.100.7`, rein kommentierte Testhinweise und testinterne `HttpClient`-Verwendungen. Kein neuer produktiver externer Kanal.

**Bewertung Task 179: Erledigt/bestanden.**

### Ergebnis der Abnahmerunde R5 und nächste erforderliche Korrekturen

| Task | Bewertung R5 |
|---|---|
| 175 Build und alle Testsuiten | **Bestanden** — Build 0 Fehler, Unit 4289/4289, Integration 289/289, Node 54/54, E2E 369/369 |
| 176 Regressionseinzelbelege | **Bestanden** — beide Einzelbelege frisch 3/3 grün |
| 177 Dark-only-Screenshots sichten | **Bestanden** — frische 12-Dateien-Evidence vollständig gesichtet; Kontokarten-Chart nach Preload-Fix korrekt |
| 178 Lastmessung und Grenzen | **Nicht bestanden** — formale Budgetverletzungen ausschließlich im wartenden Monitormodus: `monitorWaiting/home` P95 184,44 ms bei erlaubten 183,04 ms (+1,40 ms) und `monitorWaiting/accountList` Median/P95 236,59/257,72 ms bei erlaubten 185,86/215,03 ms; alle Reconciliation-, Aktiv-Monitor-, Buchungs-, Schreibsperren-, Capture- und Neustartbudgets erfüllt |
| 179 Diff-/Guard-Prüfung | **Erledigt/bestanden** |

Festzuhaltene Punkte für den Implementierungsstrang bzw. die Anwenderentscheidung:

1. Die R4-Hauptmängel sind behoben: Die Kontokarte während der Reconciliation liegt um mehr als das Zweifache unter den Grenzen, die Kontenliste während der Reconciliation ist intra-run exakt so schnell wie bei aktivem Monitor, und sämtliche strukturellen Nachweise (Schreibsperre, Buchungsinvarianz, Capture, Overlap, Neustart) sind grün.
2. Die verbleibenden formalen Verletzungen betreffen ausschließlich den wartenden Monitormodus, in dem die Integritätsüberwachung strukturell keine Last erzeugen kann. Die intra-run-Inversion (wartend langsamer als aktiv/reconcilierend im selben Artefakt) und das Spiegelmuster der Baseline desselben Tages sprechen für eine Methodik-/Umgebungsrestriktion der ersten Messphase statt für einen Produktdefekt. Die formale Bewertung bleibt gleichwohl strikt FAIL; eine Aufweichung der Planbudgets oder eine Methodikentscheidung (z. B. Aufwärmphase, Wiederholungsregel für den ersten Modus) ist nicht Sache des Abnahmeagenten.
3. Das Kalenderzeit-Gatter der Tasks 180/181 bleibt gesperrt und wurde nicht begonnen. Es kann erst nach einer grünen Lastmessung und der ausdrücklichen Anwender-Ankündigung vorbereitet werden.

## Erneute vollständige Abnahmerunde R6 (2026-12-30, Abnahmeagent) — fokussiert Task 178

Diese datierte Abnahmerunde bewertet ausschließlich Task 178 (Lastmessung) nach der mit Anwenderfreigabe (Variante A) eingeführten Messmethodik-Korrektur: verworfene Aufwärmphase (alle drei Routen je zweimal als vollständige Dokumentnavigation) vor der ersten gemessenen Probe eines jeden Modus, dokumentiert in `plan.md` (Abschnitt „Messmethodik-Korrektur 2026-12-30"). Alle Budgets, Grenzwerte, Stichprobenumfänge und harten Nachweise sind unverändert. Die Tasks 175/176/177/179 bleiben von R5 her bestanden und wurden in dieser Runde nicht wiederholt, da seit R5 außer der Testmethodik des Mess-Harness selbst keine Produktänderung erfolgte; der Harness ist Testcode, kein Produktcode. Für den Browserlauf galt `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; `FM_E2E_BASELINE_MODE=1` wurde ausschließlich im Baseline-Messlauf gesetzt. Der Abnahmeagent hat weder Produkt- noch Testcode korrigiert und nichts committet oder gepusht. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet.

### Task 178 — Lastmessung gegen den Ausgangsstand und Grenzbewertung

Der Baseline-Worktree `D:\Repositories\softwareschmiede\issue745-baseline-17b47cfdad` auf Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585` wurde frisch erstellt und mit den dokumentierten 18 kopierten Messdateien versehen. Die SHA256-Prüfung ergab **18/18 Übereinstimmungen, 0 Mismatches** (`/tmp/fm-issue745-acceptance-r6/baseline-copy-manifest.txt`, verifiziert 13:21:00 UTC). Da die Messdateien hashgleich aus dem Haupt-Worktree kopiert wurden, enthielt die Baseline automatisch den korrigierten Harness mit Aufwärmphase — der symmetrische Vergleich ist damit gemäß Planvorgabe sichergestellt. Beide Artefakte weisen den Nachweis selbst aus: `WarmupSamplesDiscarded` beträgt je Modus **6** (3 Routen × 2 Aufwärmrunden) in Baseline **und** Finalstand.

Beide Messungen liefen unmittelbar hintereinander (Gesamtphase 13:21:54–13:36:53 UTC), sequenziell und mit derselben Engine Chromium. Vor dem Start fand der Prozesscan keine verwaisten FinanceManager-/Playwright-Prozesse; die CPU-Last lag bei 1–7 %, es liefen keine dotnet-Builds oder sonstigen Störprozesse (`/tmp/fm-issue745-acceptance-r6/performance-prestart-process-scan.txt`). Während der Messungen liefen keine anderen Builds oder Testsuiten.

| Lauf | Ergebnis | Artefakte/Nachweise |
|---|---:|---|
| Baseline, `FM_E2E_PERFORMANCE=1`, **`FM_E2E_BASELINE_MODE=1`**, Chromium | **1/1 grün**, Exit 0, 7 min 45 s Testdauer | Artefakt `/tmp/fm-issue745-acceptance-r6/performance-baseline.json` (856686 Bytes, SHA256 `5259c84eab38550bbdfd6fa5de7b62a55eb5d36078f39a2991a34b8bf2ff3cee`); TRX `/tmp/fm-issue745-acceptance-r6/test-results-performance-baseline-r6.trx`; Log `/tmp/fm-issue745-acceptance-r6/performance-baseline.log` |
| Finaler Implementierungsstand, gleiche Engine, `FM_E2E_BASELINE_RESULTS`, **ohne** `FM_E2E_BASELINE_MODE` | **1/1 grün**, Exit 0, 6 min 53 s Testdauer | Artefakt `/tmp/fm-issue745-acceptance-r6/performance-current.json` (698018 Bytes, SHA256 `aeff595783c9b886181279c94aac41602bb81991197dc723c2571016a0868dad`); TRX `/tmp/fm-issue745-acceptance-r6/test-results-performance-current-r6.trx`; Log `/tmp/fm-issue745-acceptance-r6/performance-current.log`; Auswertungen `/tmp/fm-issue745-acceptance-r6/performance-summary.txt`, `performance-detailed-analysis.txt`, `performance-deep-analysis.txt` |

Baseline-Artefakt erzeugt `2026-12-30T13:22:37Z`, Engine `Chromium`; Final-Artefakt erzeugt `2026-12-30T13:30:19Z`, Engine `Chromium` — back-to-back ohne Zwischenlast.
Datenstock beider Läufe: 2 Benutzer × 20 Konten, 50000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen nur für die Reconciliation-Phase.

| Messpunkt | Baseline Median | Final Median | Median-Grenze | Median | Baseline P95 | Final P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| Monitor wartend / Home | 135.30 | 134.62 (-0.68) | 185.30 | PASS | 167.51 | 148.69 (-18.82) | 217.51 | PASS |
| Monitor wartend / Kontenliste | 156.61 | 154.97 (-1.64) | 206.61 | PASS | 182.19 | 182.18 (-0.01) | 232.19 | PASS |
| Monitor wartend / Kontokarte | 199.89 | 163.31 (-36.59) | 249.89 | PASS | 215.03 | 193.68 (-21.35) | 265.03 | PASS |
| Monitor aktiv / Home | 118.56 | 118.59 (+0.02) | 218.56 | PASS | 133.88 | 136.36 (+2.48) | 233.88 | PASS |
| Monitor aktiv / Kontenliste | 158.38 | 148.02 (-10.37) | 258.38 | PASS | 176.48 | 177.84 (+1.35) | 276.48 | PASS |
| Monitor aktiv / Kontokarte | 201.68 | 166.17 (-35.51) | 301.68 | PASS | 244.10 | 198.99 (-45.11) | 344.10 | PASS |
| während Reconciliation / Home | 118.21 | 133.58 (+15.37) | 218.21 | PASS | 136.46 | 149.39 (+12.93) | 236.46 | PASS |
| während Reconciliation / Kontenliste | 156.89 | 156.04 (-0.85) | 256.89 | PASS | 166.88 | 184.15 (+17.27) | 266.88 | PASS |
| während Reconciliation / Kontokarte | 722.39 | 334.98 (-387.41) | 866.87 | PASS | 1033.85 | 383.63 (-650.22) | 1240.61 | PASS |

| Same-artifact-Buchungsinvarianz | Basis Median | Aktiv Median | Median-Grenze | Median | Basis P95 | Aktiv P95 | P95-Grenze | P95 |
|---|---:|---:|---:|---|---:|---:|---:|---|
| 200 Buchungen aktiv vs. deaktiviert | 40.71 | 38.28 (-2.44) | 90.71 | PASS | 47.83 | 54.02 (+6.18) | 97.83 | PASS |
- Buchungen `monitorDisabled`: n=200, Median 40.71 ms, P95 47.83 ms, Max 814.50 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 70.11 ms, Top5 `814.50, 70.11, 64.25, 57.57, 57.32` ms.
- Buchungen `monitorActive`: n=200, Median 38.28 ms, P95 54.02 ms, Max 635.96 ms, >100 ms: 1, >200 ms: 1, zweitgrößter Wert 65.53 ms, Top5 `635.96, 65.53, 61.72, 59.89, 56.34` ms.

Neustart bis erste Gesundheit: Baseline-Median 2303.52 ms, Final-Median 2282.74 ms, Differenz -20.79 ms, Grenze 3303.52 ms, **PASS**; Final n=5.
Reconciliation-Overlap im Finallauf: runningObserved=true, completedWithinMeasurement=true, beobachtete Running-Dauer 193714.52 ms, überlappende Seiten-Samples 90, Witness-Samples 6140, Runs `441a8ab6-a0d3-42e3-b8e8-f398877c7aac, 27d54d39-71c9-4f54-be7b-be3dd0a36fe9`.
Capture-Phase: 40/40 capture-geschriebene Protokolleinträge innerhalb des Write-Probe-Fensters (erforderlich mindestens 20 von 40).
Write-Probe: n=11569, Median 0.58 ms, P95 0.84 ms, Max 60.78 ms, Busy-Timeout-Fehler 0; Budget max. 500 ms **PASS**.
Externe Budgetauswertung aller oben tabellierten Planvergleiche einschließlich Neustart: **PASS** — sämtliche 23 Einzelvergleiche grün, kein einziger FAIL.

Befunde der Vertiefung (`/tmp/fm-issue745-acceptance-r6/performance-deep-analysis.txt`, `intra-run-invariance.txt`):

- Die Aufwärmphase hat den in R5 diagnostizierten Kaltstart-Messfehler wie erwartet beseitigt: Die R5-Inversion (wartender Modus 1,50× langsamer als aktiver Monitor im selben Artefakt) ist verschwunden. Intra-Run-Invarianz des R6-Finalartefakts (Dokumentation, kein Budget-Ersatz): `reconciliationActive/monitorActive` je Route — Home **1,13×** (133,58 vs. 118,59 ms), Kontenliste **1,05×** (156,04 vs. 148,02 ms), Kontokarte **2,02×** (334,98 vs. 166,17 ms); `monitorWaiting/monitorActive` — Home **1,14×**, Kontenliste **1,05×**, Kontokarte **0,98×**. Der wartende Modus liegt jetzt auf dem Niveau des aktiven Modus, wie es für einen lastfrei wartenden Monitor physikalisch zu erwarten ist; die Kontokarte zeigt während der Reconciliation eine moderate, budgetkonforme reale Belastung.
- Die R5-Verletzungsstellen sind vollständig aufgelöst: `monitorWaiting/home` P95 liegt mit 148,69 ms nun 68,82 ms unter der Grenze (R5: 1,40 ms darüber); `monitorWaiting/accountList` Median/P95 liegen mit 154,97/182,18 ms nun 51,64/50,01 ms unter den Grenzen (R5: +50,73/+42,69 ms darüber). Die Baseline-Werte dieser Punkte sind zwischen den Läufen nahezu unverändert (Home P95 133,04→167,51 ms; Kontenliste 165,03→182,19 ms), während der Finalstand mit korrigiertem Harness von 236,59/257,72 ms auf 154,97/182,18 ms fiel — der Fehler lag wie diagnostiziert im ersten Messmodus des Finalstands, nicht im Produkt.
- Der Maximalwert der Buchungsserien (814,50/635,96 ms) ist jeweils der allererste Buchungssample des Modus (JIT/Verbindungsaufwärmung der Buchungsstrecke); der zweitgrößte Wert liegt bei 70,11/65,53 ms. Das Muster ist seit R4/R5 unverändert und für die Buchungsstrecke nicht Gegenstand eines Planbudgets — die Median/P95-Invarianz ist erfüllt, `BOOKING_IN_PROGRESS` trat nicht auf.
- Es gab keine Portkollision, keinen Browserstartfehler und keinen Messabbruch; beide Artefakte sind vollständig. Eine Wiederholung nach der Infrastruktur-Flake-Ausnahme war nicht erforderlich und wurde nicht durchgeführt.

**Bewertung Task 178: Bestanden.** Die formale Back-to-back-Messung mit methodisch korrigiertem, symmetrischem Harness erfüllt sämtliche Planbudgets: alle 18 Seiten-Median-/P95-Vergleiche der drei Modi, die Buchungsinvarianz, die Schreibsperrenprobe (Max 60,78 ms bei Budget 500 ms), der Capture-/Overlap-Nachweis (40/40, 90 Samples, 6140 Witness) und der Neustartvergleich. Der Baseline-Worktree wurde nach Artefaktsicherung entfernt (`/tmp/fm-issue745-acceptance-r6/baseline-worktree-remove.log`, Exit 0).

### Ergebnis der Abnahmerunde R6

| Task | Bewertung |
|---|---|
| 175 Build und alle Testsuiten | **Bestanden** (R5, unverändert — keine Produktänderung seitdem) |
| 176 Regressionseinzelbelege | **Bestanden** (R5, unverändert) |
| 177 Dark-only-Screenshots sichten | **Bestanden** (R5, unverändert) |
| 178 Lastmessung und Grenzen | **Bestanden** — alle 23 Planvergleiche PASS inklusive Schreibsperre, Capture/Overlap und Neustart; Methodik-Korrektur mit Aufwärmphase wirkt wie freigegeben |
| 179 Diff-/Guard-Prüfung | **Erledigt/bestanden** (R5, unverändert) |

Damit sind erstmals alle fünf Abnahme-Tasks des Schritts gleichzeitig grün. Das Kalenderzeit-Gatter der Tasks 180/181 wurde **nicht** gestartet; es kann gemäß Plan nun vorbereitet werden, benötigt aber weiterhin die ausdrückliche Anwender-Ankündigung vor dem Start.

---

## Kalenderzeit-Gatter R7 (2026-12-30, Abnahmeagent) — Tasks 180/181

Diese datierte Runde dokumentiert das 130-minütige Kalenderzeit-Gatter auf HEAD `ce60d332736f47c20ba84262446bc54ec913a041` plus dem finalen uncommitteten Produktstand. Die vorherigen Abnahmerunden bleiben als Verlauf unverändert. Der Abnahmeagent hat während des Gatters weder Produkt- noch Testcode geändert, nichts committet oder gepusht und keine Builds oder Tests parallel laufen lassen. Die einzigen Repository-Änderungen des Abnahmeagenten sind diese Abnahmedokumentation und die Tasks-Datei. Die Anwenderinformation mit Beginn, voraussichtlichem Ende und Verzicht auf Sleep/Neustart war erfolgt; die Startfreigabe lag um ca. 2026-12-30T14:08Z vor.

### Setup und Messhygiene

- Einmaliger Vorab-Build: `dotnet build FinanceManager.Web/FinanceManager.Web.csproj -c Debug --no-restore`, Exit 0, **0 Fehler/40 Warnungen**, ca. 14:11:57–14:12:18Z. Debug wurde gewählt, weil der E2E-Harness dieselbe Buildart nutzt (`/tmp/fm-issue745-gate/build.log`).
- Verworfener Versuch 0: Endpoint-Fehlkonfiguration vor dem health-definierten Start; um 14:24:45Z ausdrücklich als ungültig deklariert und nicht ausgewertet. Seine verwaisten Scheduler-/Probe-Reste wurden vor Wirksamkeit beendet; um 14:32:32Z war nachgewiesen, dass keine vorzeitige Datenänderung erfolgt war. Die bei 14:31:44Z sichtbaren `EVENT_*`-Zeilen mit Exit `3221225794` gehören zu diesem verworfenen Versuch, nicht zum gültigen Lauf.
- Gültiger Versuch 1: Instanz 1 Port 5310/PID 46492 mit `db1/gate1.db`; Instanz 2 Port 5320/PID 46168 mit `db2/gate2.db`. Beide mit produktivem Prozess, unveränderten Standard-Monitorwerten (`InitialDelaySeconds=120`, `IntervalSeconds=3600`, `ConfirmationDelaySeconds=60`, `StallToleranceSeconds=900` gemäß `FinanceManager.Web/appsettings.json:53-58`). Instanz 2 hatte zusätzlich `BackgroundTasks__Enabled=false` als dokumentierten Dauer-Deferral-Auslöser; Monitor- und Watchdog-Intervalle blieben unverändert.
- Formaler Start erster gemeinsamer Health-Erfolg: **2026-12-30T14:25:39Z**; formales Ende: **2026-12-30T16:35:39Z**.
- Messung: 26 gültige 5-Minuten-Proben von 14:30:38Z bis 16:35:38Z; maximale Lücke **300 s** (keine Lücke über 600 geschweige denn 10 Minuten), keine schlechte Health-Probe, keine PID-Änderung. Direktnachweis am Ende 16:35:47Z: beide Instanzen HTTP 200/`{"status":"ok"}` mit denselben PIDs. Es gab weder Sleep noch Neustart noch Prozessende.
- Formale Endartefakte wurden unmittelbar nach Minute 130 als `end130-*` konserviert, bevor eine separate Post-gate-Zusatzdiagnose begann (`C:\Users\Martin\AppData\Local\Temp\fm-issue745-gate\final-artifacts\`; Auswertung `evaluation-end130.txt`).

### Ereigniszeitachse

| Planfenster | Beobachtetes Ergebnis | Bewertung |
|---|---|---|
| Minute 0–2: Abgleich mit bekannter Divergenz, Abschluss vor erster Prüfung, genau ein Hinweis | Reconciliation-Lauf `b0f5ddab-d90c-4875-a980-ed72911d10b5` in Instanz 1 beendet 14:25:29.0721987Z, Completion-Notification 14:25:29.1030602Z; 4 Konten, 1 korrigierter Saldo, 0 korrigierte Periodenwerte, 0 unaufgelöst. Das war im selben gültigen Prozess, 10 s vor dem ersten gemeinsamen Health-Erfolg und damit deutlich vor dem ersten Monitorpass. Genau eine Reconciliation-Notification. | **Eingetreten** |
| Minute 2–3: Durchlauf 1 auf konsistentem Bestand, kein Fehlalarm | Checkpoint 14:28:49Z: keine `account-integrity:`-Notification in DB1/DB2 und kein Monitorfehler im Log. Der Produktcode schreibt für erfolgreiche befundfreie Durchläufe bewusst kein Log; der spätere stündliche zweite und dritte Durchlauf belegt indirekt, dass der erste Pass zurückgekehrt sein muss (sonst gäbe es keinen Folgedurchlauf). | **Kein Fehlalarm eingetreten; Pass selbst indirekt belegt** |
| ca. Minute 10: echte Buchung und Storno auf A; Saldo von B verändern | Direktmanipulation B exakt 14:35:39Z: gespeicherter Saldo 200 → 217,17. Die erste Upload-Automatik scheiterte an einem fehlenden CSRF-Header des Messhelfers (HTTP 403) ohne jede Buchung; nach Helferkorrektur echte CSV-Buchung +50 über Upload/Draft/Contact/Book und echte Stornierung über den Posting-Service um 14:37:03/04Z. Kontostand und kanonische Buchungssumme von A danach wieder jeweils 100. Keine Produktcodeänderung. | **Eingetreten (Buchung ca. 85 s nach Zielminute, vor dem nächsten Pass)** |
| Minute 62–63: Durchlauf 2, Meldung nur für B | Erste B-Erkennung im Pass um ca. 15:27:28/29Z, zweite identische Messung nach 60 s, genau eine Besitzer-Notification für `Gate B` um 15:28:29.7274512Z (elapsed 62,845 min), Text „differs by -17.17 … 0 diverging period values“. Kein Befund für A. | **Eingetreten** |
| ca. Minute 70: Aggregat von C verändern | Exakt 15:35:39Z Aggregatzeile `6C58F933-07F5-4300-833D-FED54A82F26D` von 300 auf 323,23 geändert. | **Eingetreten** |
| Minute 75–80: Instanz 2 erzeugt Ausfall/Alarm | Post-Bootstrap-Benutzer `ED1DFB54-70DE-44C5-B3B7-B9F4735B2BDA` mit Konto `630A9F93-6701-4114-914F-6DCD843FEF95` und genau einer unlesbaren Aggregatzeile exakt 15:40:39Z angelegt. Bei Minute 80 (Sample 15:45:38Z, Direktlesung 15:46:54Z) und auch am formalen Ende existierte **kein** Stall-Alarm. | **Nicht eingetreten** |
| Minute 122–123: Durchlauf 3, Meldung für C, keine Wiederholung für B, Werte unverändert | Erste Messung Instanz 1 beobachtet 16:27:29Z (erneut B, neu C), zweite identische Messung 16:28:29Z. Genau eine neue Besitzer-Notification für `Gate C` um 16:28:29.7132402Z (elapsed 122,845 min). B blieb genau eine Notification mit unverändertem CreatedUtc 15:28:29.7274512Z, A hatte weiterhin keine Notification. Endwerte: A gespeichert/kanonisch 100/100; B gespeichert 217,17 bei kanonischer Summe 200; C gespeichert 300 bei kanonischer Summe 300, manipulierte Aggregatzeile unverändert 323,23. | **Eingetreten** |
| Minute 130: Ende, kein Ausfallalarm in Instanz 1, Health durchgehend | Endsample 16:35:38Z und Direktnachweis 16:35:47Z: beide Instanzen HTTP 200, PID 46492/46168 stabil; Instanz 1 hatte 3 Notifications (Reconciliation, B, C) und 0 Stall-Alarme. | **Eingetreten** |

### Stundentakt und Claim (a)

Die beiden Integritätsnotifications in Instanz 1 entstanden um 15:28:29.7274512Z (B) und 16:28:29.7132402Z (C). Abstand: **59,999763 Minuten**, also innerhalb der geforderten 59–61 Minuten. Die erste Messung des dritten Passes wurde um 16:27:29Z beobachtet; aus dem festen 3600-s-Scheduler und der 60-s-Bestätigungsmessung ergibt sich passend die erste Messung des zweiten Passes um ca. 15:27:28/29Z. Beide Passe enthielten die geforderte zweite Messung nach 60 s. Die Konfiguration war die unveränderte Standardkonfiguration ohne Test-`TimeProvider`.

**Bewertung Claim (a): Bestanden.** Die befundfreie erste Ausführung ist wegen des bewusst fehlenden Erfolgslogs nur indirekt belegt; der geforderte Stundentakt ist durch die beiden folgenden realen Durchläufe und die exakte Benachrichtigungsdistanz kalenderzeitlich nachgewiesen.

### Claim (b), Minute 75–80 und tatsächliche Monitorsemantik

**Das geplante Minute-75–80-Ereignis ist nicht eingetreten; Claim (b) bleibt im formalen Gatter unbewiesen und Task 181 ist deshalb nicht bestanden.** Dies ist jedoch nicht als Produktfehler des Watchdogs bewiesen, sondern zunächst als Inkonsistenz zwischen Gatterdesign und implementierter/akzeptierter Semantik:

1. `FinanceManager.Tests/Web/Services/Accounts/AccountIntegrityMonitorTests.cs:155-168` dokumentiert und assertiert ausdrücklich: Die ersten zwei Deferral-Durchläufe gelten als erfolgreich, erst der dritte aufeinanderfolgende Deferral macht den Pass unsuccessful. Produktseitig aktualisiert nur ein vollständig erfolgreicher Pass den Watchdog-Zeitstempel (`FinanceManager.Web/Services/Accounts/AccountIntegrityMonitor.cs:17-19,92-96`).
2. `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:170-176,221-231` dokumentiert und beweist ebenfalls ausdrücklich: Ein unlesbarer Aggregatbetrag eines nach dem Bootstrap angelegten Benutzers stoppt weder Pass noch Anwendung, sondern wird als fachlicher Befund gemeldet.
3. Genau dieses implementierte Verhalten trat real ein: In Instanz 2 wurde der Post-Bootstrap-Befund um 16:28:34.1775802Z dem Besitzer gemeldet; gleichzeitig erhielten die beiden Alt-Benutzer erst im selben Pass ihre dritte Deferral-Markierung (`instance2.log`: „was deferred for the 3 consecutive time; pass counts as unsuccessful“). Der unlesbare Wert war also kein Passfehler, und der Pass war nur wegen der dritten Deferrals unsuccessful.
4. Da die ersten beiden Deferral-Passes erfolgreich waren, blieb der letzte erfolgreiche Pass von Instanz 2 bei 15:28:33Z. Die Standardschwelle ist Intervall 3600 s + Toleranz 900 s = 4500 s (75 min; `AccountIntegrityMonitorOptions.cs:59-65`), der Watchdog prüft höchstens alle 300 s (`WatchdogInterval`, Zeile 59). Ein Alarm zu Minute 75–80 war damit in diesem Aufbau unmöglich; selbst der früheste mechanismuskonforme Alarm liegt nach dem formalen Gatterende.

### Post-gate-Zusatzdiagnose (außerhalb des formalen Gatters)

Nachdem die formalen Minute-130-Artefakte bereits konserviert waren, blieben die Prozesse für wenige Minuten zusätzlich unter Beobachtung. Um **16:45:34.0601961Z** erzeugte Instanz 2 genau eine technische Notification `account-integrity-monitor:stalled` („Integrity monitor disrupted“) für den aktiven Administrator `07624C91-C227-462B-B931-0188FB7F5053`; Instanz 1 hatte weiterhin keine solche Zeile. Der Text nennt nur den technischen Zeitpunkt: „The integrity monitor has not completed a successful check since 2026-12-30 15:28:33Z.“ Der kritische Logeintrag lautet „no successful pass for 77 minutes (threshold 75 minutes)“ (`instance2.log`).

Diese Zeile liegt etwa **10 Minuten nach dem formalen Gatterende** und ändert deshalb das formale negative Ergebnis nicht. Sie bestätigt aber den oben beschriebenen Mechanismus real: Der letzte erfolgreiche Pass war 15:28:33Z, die Schwelle beträgt 75 Minuten, und mit der höchstens 5-minütigen Watchdog-Cadence erschien der Admin-Alarm nach ca. 77 Minuten — also innerhalb der grundsätzlichen 80-Minuten-Schranke ab dem letzten erfolgreichen Pass, aber nicht mehr innerhalb der geplanten Gatterminute 75–80 ab Start. Die Zusatzdiagnose ist in `postgate-stall-capture.json`, `stallwatch-late.out` und der finalen Auswertung `evaluation.txt` erkennbar; die eingefrorene formale Auswertung bleibt `evaluation-end130.txt`.

### Gesamtbewertung des Gatters

| Kriterium | Ergebnis |
|---|---|
| Messung ununterbrochen, keine Sleep-/Restart-/Prozess-/Messlücken | **Erfüllt** — 26/26 Fünf-Minuten-Proben, maximale Lücke 300 s, Health/PIDs stabil |
| Ereignisse Minute 0–3, ca. 10, 62–63, ca. 70, 122–123 und 130 | **Erfüllt** — Einschränkung: befundfreier erster Pass wegen fehlendem Erfolgslog indirekt; Buchung/Storno 85 s nach Zielminute, aber „ca. Minute 10“ und vor dem nächsten Pass |
| Ereignis Minute 75–80 Ausfall/Alarm Instanz 2 | **Nicht erfüllt** — kein Stall-Alarm bei Minute 80 oder bis Minute 130 |
| Durchlaufabstände 59–61 min | **Erfüllt** — Integritätsnotifications im Abstand von 59,999763 min |
| Kein Ausfallalarm in Instanz 1 | **Erfüllt** |
| Planerfolg „Alle Ereignisse treten ein“ | **Nicht erfüllt** |

**Bewertung Task 180: Erledigt.** Die Ankündigung und Startfreigabe sind erfolgt; der PC wurde wach gehalten.

**Bewertung Task 181: Nicht bestanden.** Das Gatter wurde vollständig und ununterbrochen ausgeführt und Claim (a) ist kalenderzeitlich bestanden. Da das Minute-75–80-Ereignis/der Administrator-Stall-Alarm nicht eintrat, ist der formale Planerfolg nicht erreicht und Claim (b) bleibt als innerhalb des formalen Gatters erbrachter Nachweis unbewiesen; die Post-gate-Beobachtung belegt den Watchdog-Mechanismus jedoch nach ca. 77 Minuten positiv. Der negative Befund beweist für sich keinen Watchdog-Produktfehler: Er folgt zwingend aus der Diskrepanz zwischen der Planannahme (unlesbarer Wert bzw. Deferral lässt sofort jeden Pass scheitern) und der implementierten, durch Tests abgesicherten Semantik (unlesbarer Wert ist ein Besitzer-Finding; erst die dritte Deferral-Markierung ist unsuccessful). Ob Plan, Semantik oder Produkttest geändert werden müssen, ist dem Korrekturstrang bzw. der Anwenderentscheidung vorzulegen.

### Artefakte, Shutdown und Aufräumen

Artefaktverzeichnis: `C:\Users\Martin\AppData\Local\Temp\fm-issue745-gate\final-artifacts\`. Es enthält die eingefrorenen formalen Endartefakte `end130-*` (ohne Post-gate-Alarm), die finalen logischen Datenbank-Snapshots `final-db1-snapshot.json`/`final-db2-snapshot.json` (DB2 enthält zusätzlich den nach dem Gatterende entstandenen Stall-Alarm), Roh- und gefilterte Proben, Mess-/Instanz-/Watcherlogs, Helferstand und Auswertungen. Die Integritätsdatei ist `SHA256SUMS.txt`; wichtige SHA256-Werte:

- `evaluation-end130.txt`: `783129eb2479fdc236ab8818c9da81741f17e087ee38b8a25d12d3729bf7099b`
- `end130-db1-snapshot.json`: `55ff175a84761cde4807ada002713d995d752fd8ba1aea0663a39236199c2bde`
- `end130-db2-snapshot.json`: `b9b53c213a8a6d40608c3cc9054bef73ca9b2cd6b90af9a1c0390e9794b24dc6`
- `final-db1-snapshot.json`: `55ff175a84761cde4807ada002713d995d752fd8ba1aea0663a39236199c2bde`
- `final-db2-snapshot.json`: `354f5e0a313e42fc58f777a188759e64b7fb3e02591e1bc083969b6747bd0ff8`
- `valid-probe-samples.jsonl`: `a4ad3d6cf94514de19d81590df8311bf43bc6b43d8667706664c0bc5ffa44ae9`
- `measurement-log.txt`: `1a323d2ab3b8d2ab36496c2d7fc1e0ed7aaa15c4901b837f79b02c7c4ec43b2b`
- `postgate-stall-capture.json`: `e60cde40c0bb5d4213251fa992bffd99171afb89b9d8718cedfe7e3ed5e1c03f`
- `SHA256SUMS.txt` selbst: `65a9a33483ff3d18f6847cf6c104537fd3f68737812acc6eed0da97cf85fb8a9`

Nach der Post-gate-Zusatzdiagnose wurden die Gatterprozesse beendet; beide Health-Endpoints waren anschließend nicht mehr erreichbar, die PIDs 46492/46168 waren nicht mehr vorhanden, und keine Gatter-Helferprozesse blieben zurück. Die wegwerfbaren SQLite-Verzeichnisse `db1`/`db2` wurden erst nach erfolgreicher Artefaktkonservierung gelöscht. Der Repository-HEAD blieb unverändert `ce60d332736f47c20ba84262446bc54ec913a041`; es wurde nichts committet oder gepusht.

---

## Evidenzprüfung Task 181 gegen korrigierten Plan (2026-12-30, unabhängiger Prüf-Unteragent)

Diese datierte Prüfung bewertet, ob die vorhandene R7-Evidenz die Erwartung des korrigierten Plans (Plankorrektur 2026-12-30, Anwenderentscheidung Variante 1) erfüllt oder ein neues 150-minütiges Gatter erforderlich ist. Der Prüfer hat weder Produkt- noch Testcode geändert, nichts committet und ausschließlich diesen Abschnitt sowie die Tasks-Datei aktualisiert. Geprüft wurden `plan.md` (Gatter und Plankorrektur), die R7-Dokumentation oben, die Artefakte unter `C:\Users\Martin\AppData\Local\Temp\fm-issue745-gate\final-artifacts\` (`evaluation.txt`, `evaluation-end130.txt`, `measurement-log.txt`, `probe-samples.jsonl`, `instance2.log`, `postgate-stall-capture.json`, `seed2.json`) sowie der Produktcode `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitor.cs`.

### 1. Aufbau: kein Seed-Artefakt, sondern exakt der planmäßige Auslöser

Die Vermutung, das reale Gatter habe statt `BackgroundTasks:Enabled=false` seed-bedingte Pending-Läufe als Aufschub-Auslöser genutzt, ist widerlegt:

- `measurement-log.txt` (14:18:58Z, vor Gatterbeginn): „launching instance1 port5310 and instance2 port5320; **instance2 BackgroundTasks__Enabled=false as documented permanent-deferral trigger** (standard monitor intervals unchanged)". Instanz 2 lief also mit exakt dem Auslöser, den der korrigierte Plan vorsieht.
- Die beiden nie abschließenden Pending-Läufe in DB2 sind **kein Seed-Artefakt**: `seed2.json` enthält nur Benutzer/Konto; `instance2.log` zeigt „Account reconciliation bootstrap completed with 2 runs" und „SchemaPatcher: Enqueued AccountReconciliation task … for user …". Es sind die produkteigenen Bootstrap-Abgleichsläufe, die wegen des deaktivierten Hintergrunddienstes nie ausgeführt wurden — genau die Planbeschreibung „Der Abgleich bleibt in der Queue".
- Codepath-Prüfung (`AccountIntegrityMonitor.cs`, `IsMaintenanceActive`): Der Aufschub erfolgt über den prozessinternen Wartungs-Gate bzw. die Task-Queue (`_taskManager.GetAll()` mit Status Queued/Running und Typ AccountReconciliation u. a.). Die deaktivierten Hintergrundtasks verbleiben als `Queued` in dieser Queue und lösen denselben Produktmechanismus aus, der auch produktiv bei echt wartenden/laufenden Abgleichen greift — nicht nur semantisch äquivalent, sondern **identisch**. Die dritte Aufschub-Markierung in Folge macht den Durchlauf unsuccessful (`RunPassAsync`: `count >= 3` → `passSuccessful = false`); nur ein vollständig erfolgreicher Pass aktualisiert `LastCompletedUtc`. Genau diese Kette wurde real durchlaufen.

### 2. Ereigniskette gegen den korrigierten Plan

| Korrigierte Planerwartung | R7-Beleg | Bewertung |
|---|---|---|
| Durchläufe 1 und 2 (Minute ~2/~62) trotz Aufschübe erfolgreich (Zähler 1 und 2 < 3) | Der Watchdog-Alarmtext selbst nennt „has not completed a successful check since 2026-12-30 **15:28:33Z**" — dieser Wert ist prozessinterner Monitor-State und belegt, dass Durchlauf 2 (Minute ~63) als erfolgreich verbucht wurde | **Belegt** |
| Unlesbares Aggregat (Minute ~75, real 15:40:39Z) → genau ein fachlicher Besitzerbefund beim nächsten Durchlauf, Durchlauf dadurch **nicht** gescheitert | Besitzer-Notification 16:28:34.1775802Z „diverging period values: 2", kein Dismissal; der Benutzer `ed1dfb54…` wurde regulär benachrichtigt (Outcome Findings), die Unsuccessful-Markierung des Passes stammt ausschließlich von den beiden Dauer-Aufschub-Benutzern | **Belegt** |
| Durchlauf 3 (Minute ~122): dritter Aufschub in Folge → unsuccessful, `LastCompletedUtc` bleibt bei Minute ~62 | `instance2.log`: „was deferred for the 3 consecutive time; pass counts as unsuccessful" für beide Alt-Benutzer im Pass-3-Zeitfenster; `LastCompletedUtc` blieb 15:28:33Z (Watchdog-Text) | **Belegt** |
| Ausfallalarm Minute ~137–142, harte Obergrenze 150, nur Administratoren, spätestens 80 min nach letztem erfolgreichem Durchlauf | Alarm 16:45:34.0601961Z = **Minute 139,92** (im Fenster 137–142, deutlich unter 150), 77 Minuten nach 15:28:33Z (Schwelle 75 min + Watchdog-Takt ≤ 5 min, innerhalb der 80-min-Schranke), `stall_only_admin_recipients True` (einziger Empfänger aktiver Administrator) | **Belegt** |

### 3. Kontinuität der Messkette über Minute 130 hinaus

Der Alarm liegt 10 Minuten nach dem formalen 130-Minuten-Ende; die verlängerte Beobachtung bis Minute 150 war zum Messzeitpunkt formal noch nicht Teil des Gatters (Plankorrektur erfolgte danach). Die Messkette ist dennoch nachweislich ununterbrochen:

- Gleiche Instanzen, gleiche PIDs 46492/46168 seit 14:25:26/14:25:31Z, verifiziert in allen 26 Fünf-Minuten-Proben bis Minute 130 und per Direktnachweis 16:35:47Z; kein Sleep, kein Neustart, kein Prozessende (Messprotokoll).
- Der Watcher `STALLWATCH_LATE` lief bereits seit 16:09:32Z (Minute ~104, also weit innerhalb des formalen Gatters) kontinuierlich weiter und erfasste die Alarmzeile eine Sekunde nach ihrer Entstehung (16:45:35Z); `POSTGATE_STALL_CAPTURE` 16:47:28Z bestätigt genau eine Stall-Zeile in DB2 und null in DB1.
- Der Alarm ist **selbstbewiesend** für die Prozesskontinuität: `LastCompletedUtc` 15:28:33Z und die Aufschubzähler existieren nur im ununterbrochenen Prozess (prozessinterner State); jeder Neustart hätte beide zurückgesetzt und diesen Alarm mit diesem Inhalt unmöglich gemacht.
- Damit ist die Evidenz als „im Nachhinein plankonform" akzeptabel: Die Anwenderentscheidung Variante 1 hat die verlängerte Beobachtung nachträglich legitimiert, die Messung selbst war zu keinem Zeitpunkt unterbrochen und der entscheidende Messkanal (Watchdog-Log/Notifications) lief lückenlos durch.

### 4. Übrige Gatter-Ereignisse und Messhygiene

Unverändert aus R7 und gegen den korrigierten Plan erfüllt: Kadenz 59,999763 min im Intervall [59, 61]; genau eine Besitzer-Notification je Befund, keine Doppelmeldung für B (CreatedUtc unverändert), kein Befund für A; keine Fehlalarme in Instanz 1 (0 Stall-Zeilen); Endwerte unverändert (A 100/100, B gespeichert 217,17 bei kanonisch 200, C-Aggregatzeile 323,23); Minute-0–2-Abgleich abgeschlossen vor dem ersten Pass mit genau einer Notification; Minute-10-Buchung/Storno und Minute-70-Aggregatmanipulation eingetreten; 26/26 gültige Proben, maximale Lücke 300 s, keine schlechte Health-Probe, finaler Codestand unverändert (HEAD `ce60d332…`, nichts committet).

### 5. Urteil und Einschränkung

**Urteil: Evidenz ausreichend — Task 181 ist gegen den korrigierten Plan bestanden.** Alle vom korrigierten Plan geforderten Ereignisse sind durch dieselbe ununterbrochene Realzeitmessung am finalen Codestand in Standardkonfiguration belegt; ein neues 150-minütiges Gatter ist nicht erforderlich.

**Dokumentierte Einschränkung (Evidenzgrad, nicht Evidenzlücke):**

1. Die Fünf-Minuten-Health/PID-Proben enden formal bei Minute 130 (zzgl. Direktnachweis 16:35:47Z). Für die verlängerte Beobachtung (Minute 130–140) liegen keine periodischen Health-Proben vor; die Kontinuität stützt sich dort auf die durchlaufende Watcher-Kette und das selbstbewiesende Alarm-Artefakt. Die größte health-probenfreie Spanne (16:35:47Z → 16:45:34Z, Alarm als Prozess-Lebenszeichen) beträgt 9 min 47 s und liegt damit unter der 10-Minuten-Verwerfungsschwelle des Plans; der für das Alarm-Ereignis maßgebliche Messkanal (Watchdog/Notifications) lief ohne jede Lücke.
2. Die Legitimation der verlängerten Beobachtung erfolgte nachträglich durch die Anwenderentscheidung; zum Messzeitpunkt war sie als „Post-gate-Zusatzdiagnose" deklariert. Da die Plankorrektur selbst ausdrücklich auf das R7-Gatter als real bestätigenden Beleg verweist und die Messung ununterbrochen war, ist dies eine formale Prozessnotiz, keine inhaltliche Einschränkung.

**Neubewertung Task 181: Bestanden** (gegen den korrigierten Plan vom 2026-12-30, mit den beiden oben benannten dokumentierten Einschränkungen). Der frühere Vermerk „Nicht bestanden" bezog sich auf die ursprüngliche, intern inkonsistente Planfassung und bleibt als Verlauf korrekt.

## Hilfekatalog-Einbindung (Implementierungsvermerk, 2026-12-30)

Das neue Hilfethema `kontenintegritaet` wurde in die In-App-Hilfe eingebunden; die Markdown-Inhalte unter `Docs/help/kontenintegritaet/` (`beschreibung.md`, `ablauf-anwender.md`, `fehlerbehebung-anwender.md`, `index.md`) lagen bereits vor. Geändert:

- `FinanceManager.Web/Services/Help/HelpContentCatalog.cs`: neue `KontenintegritaetDocuments`-Liste (`beschreibung`, `ablauf-anwender`, `troubleshooting` → `fehlerbehebung-anwender.md` — Schlüssel nach Bestandsmuster von `updates`/`benutzeroberflaeche`) und neuer Katalogeintrag `kontenintegritaet` („Kontenintegritaet", alphabetisch nach `konten-und-buchungen` einsortiert).
- `FinanceManager.Tests/Web/Help/HelpContentCatalogTests.cs`: Count-Assert in `Topics_ContainsReviewedUserHelpTopicsOnly` von 13 auf 14 angehoben (der Guard-Test assertiert die exakte Themenzahl).
- Die Bereitstellung zur Laufzeit erforderte keine weiteren Registrierungen: Der Build-Schritt `GenerateHelpSearchIndexes` (`FinanceManager.Web/FinanceManager.Web.csproj`) übergibt das gesamte Verzeichnis `Docs/help` an `tools/FinanceManager.HelpSearchIndexGenerator` (Globbing); die Markdown-Auflösung erfolgt über `HelpContentCatalog.TryResolveDocument` direkt aus `Docs/help`.

Verifikation (jeweils im Arbeitsverzeichnis, Branch `task/issue-745-…-integritaetsmonitor-reconciliation`):

- `dotnet build FinanceManager.Web/FinanceManager.Web.csproj --nologo -v q`: **0 Fehler**, 47 Warnungen (ausschließlich bekannte NU1510-/BL001x-Bestandswarnungen, keine neuen).
- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --filter "FullyQualifiedName~FinanceManager.Tests.Web.Help"`: **gesamt 29, erfolgreich 29, fehlgeschlagen 0, übersprungen 0** — darunter die Guard-Tests `CatalogDocuments_ExistAndDoNotPublishTechnicalOnlyFiles` (belegt, dass alle drei Katalogverweise auf existierende Dateien zeigen), `CatalogDocuments_DoNotContainTechnicalImplementationMarkers` und `HelpSearchIndexBuilder_UsesCatalogTopicsAndPrimaryDocuments` (14 Topics = 14 Indexeinträge).
- Suchindex-Einbindung belegt: `FinanceManager.Web/bin/Debug/net11.0/wwwroot/help/de/search-index.json` enthält nach dem Build den Eintrag `kontenintegritaet` (nachgewiesen per grep auf das Build-Artefakt).

---

## Kettenmatrix — Abnahme-Ist-Stand

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._ Bewertungsregel: `bewiesen` bedeutet hier ausschließlich „im lokalen Abnahmekontext dieser Schritt-Abnahme belegt“. Zielsystem, echter Bestand und Dauerbetrieb bleiben gesondert unbewiesen. Die geplante Matrix steht in `plan.md`, Abschnitt „Datenflusskette“.

| Glied / Übergang | Besitzerrolle | Beobachtbarkeit / Ausfallsignatur | Realer Beweisweg | Status | Beleg |
|---|---|---|---|---|---|
| G1 Bereitstellung der Version | Betreiber | Versionsangabe; alte Version aktiv | Kein Ziel- oder Pre-Release-Lauf in dieser Abnahme | **unbewiesen — zuständig: Projektschritt 7** | `plan.md`, Datenflusskette G1 und Snapshot S5; kein abweichender Lauf in R1–R7 |
| Ü1 Bereitstellung → Migration | Betreiber / Entwicklung | Migrationslog; Startabbruch | Erster echter Serverstart gegen eine Datenbank auf dem Migrationsstand unmittelbar vor dem Feature, ohne EF-Migrationsbuchhaltung | **bewiesen (lokaler Upgrade-Prozess)** | `FinanceManager.Tests.E2E/Infrastructure/ReconciliationUpgradeWebAppFixture.cs:9-16`; `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:32`; enthalten in R5-E2E 369/369, Abschnitt R5/Task 175 |
| G2 Legacy-Recovery | Entwicklung | Recovery-Log, Zustandsdatei; Startabbruch oder leere DB | Prozess-Kill nach dem Umbenennen plus Zustände Z1–Z6 und Fortsetzung | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:372` in R5-E2E 369/369; `FinanceManager.Tests/Infrastructure/Setup/LegacyRecoveryResumeTests.cs:84-532` in R5-Unit 4289/4289; Abschnitt R5/Task 175 |
| G3 Bootstrap-Marker und Läufe | Entwicklung | Markerzeile, Laufzahl; `LogCritical`, Marker offen | Start mit offenem Marker legt je Benutzer genau einen Lauf vollständig an; reale Bootstrap-Läufe auch im Gatter beobachtet | **bewiesen** | `FinanceManager.Tests.Integration/Accounts/AccountReconciliationStartupTests.cs:117` in R5-Integration 289/289; `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationBaselineServiceTests.cs:121`; R7-Artefakt `instance2.log` laut Abschnitt „Evidenzprüfung Task 181“, Punkt 1 |
| Ü2 Startanker → Queue | Entwicklung | Enqueue-Log; Lauf bleibt `Pending` | Persistierte Läufe werden beim Start in die Task-Queue gestellt; im Gatter blieben sie bei deaktiviertem Runner nachweislich `Queued` | **bewiesen** | `SchemaPatcher`-Beobachtung in `instance2.log` laut Abschnitt „Evidenzprüfung Task 181“, Punkt 1; `FinanceManager.Tests.Integration/Accounts/AccountReconciliationStartupTests.cs:117` in R5-Integration 289/289 |
| G4 Nicht blockierter Start | Entwicklung | Health-Antwort; Zeitüberschreitung | Health antwortet, während ein Abgleich durch eine SQLite-Schreibsperre angehalten ist; beide Gatter-Instanzen durchgehend HTTP 200 | **bewiesen** | `FinanceManager.Tests.Integration/Accounts/AccountReconciliationStartupTests.cs:59` in R5-Integration 289/289; R7 „Setup und Messhygiene“ (26/26 Proben, PID/Health stabil) |
| Ü3 Queue → Executor | Entwicklung | Taskstatus; dauerhaft wartender Task | Echter Hintergrund-Runner führt persistente Abgleichsläufe nach Start/Kaltstart aus | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:173` in R5-E2E 369/369; Minute-0–2-Abschluss in R7 „Ereigniszeitachse“ |
| G5 Ausgangswerte erfasst | Entwicklung | Ein Satz je Konto, `LastErrorCode`; Verweigerung ohne Nachweis | Unveränderliche alte/neue Werte und Aggregatdetails werden vor der Korrektur zurückgelesen | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:45-85` in R5-E2E 369/369; `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationBaselineServiceTests.cs:183-331` in R5-Unit 4289/4289 |
| G6 Korrektur Saldo und Aggregate | Entwicklung | Satz `Completed`, `AppliedBalanceDelta`; `Failed` | Bekannte Saldo- und Aggregatdivergenzen werden exakt korrigiert und mit kanonischen Summen verglichen | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:45-92` (1 Saldo, 12 Periodenwerte); R7 Minute 0–2 (4 Konten, 1 korrigierter Saldo); `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs:163` in R5-Unit 4289/4289 |
| G7 Laufabschluss | Entwicklung | `Completed` und Anzahlen; Hängen in `Running` | Reale Läufe enden `Completed` mit den erwarteten Zählern | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:36-54`; R7 Minute 0–2, Lauf `b0f5ddab-d90c-4875-a980-ed72911d10b5` |
| Ü4 Abschluss → Hinweis | Entwicklung | `NotifiedUtc`; leeres Feld | Zustellung, Zurücklesen und Nachholen eines verlorenen Hinweises genau einmal | **bewiesen** | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:123` in R5-Integration 289/289; R7 Minute 0–2 mit genau einer Completion-Notification |
| G8 Persistenter Hinweis | Entwicklung | Notification-Zeile; fehlende Zeile | Hinweise werden mit Empfänger, Schlüssel und Text persistent in der Datenbank nachgewiesen | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:42-54`; R7 `end130-db1-snapshot.json`/`final-db2-snapshot.json` laut Abschnitt „Artefakte, Shutdown und Aufräumen“ |
| Ü5 Hinweis → Browser | Entwicklung / Anwender | Hinweis sichtbar; leere Liste/getrennte Verbindung | Echte Browseranmeldung, Sichtbarkeit nach Verbindungsunterbrechung und Reload | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityNotificationTests.cs:170` und `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:94-113` in R5-E2E 369/369; Visual Evidence in R5/Task 177 |
| G9 Protokollansicht | Anwender | Alte/neue Werte, Details; leere oder falsche Zeilen | Browser öffnet Protokoll und Periodendetails über die reale Hinweisaktion; Werte stimmen mit DB-Sonden überein | **bewiesen** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:94-137` in R5-E2E 369/369; R5/Task 177 (Protokollliste und Periodendetails vollständig gesichtet) |
| G10 Laufende Buchungsmutation | Anwender / Entwicklung | Drei Ebenen gleich; Monitorbefund | Echte Buchung und Storno vor dem nächsten Pass; zwei parallele Buchungsvarianten auf Serviceebene | **bewiesen** | R7 Minute ca. 10 und Minute 62–63 (Konto A wieder 100/100, kein Befund); `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests_Recovery.cs:160,196` in R5-Unit 4289/4289 |
| Ü6 Zeitgeber → Monitor | Entwicklung | Start-/Endlog, `LastCompletedUtc`; Alter über Schwelle | Drei reale Monitorpässe im unveränderten Standardintervall; Benachrichtigungsabstand 59,999763 Minuten | **bewiesen** | R7 „Stundentakt und Claim (a)“; `appsettings.json`-Standardwerte laut R7 „Setup und Messhygiene“ |
| G11 Drei-Ebenen-Vergleich | Entwicklung | Befundzahl im Log; kein Befund trotz Divergenz | Gespeicherter Saldo von B und Aggregatwert von C werden getrennt manipuliert und im nächsten realen Pass erkannt | **bewiesen für positive Divergenzerkennung** | R7 Minute 62–63 und 122–123; Endwerte in R7 „Ereigniszeitachse“. Die akzeptierte Blindheit gegenüber einem still falsch-negativen Vergleich bleibt unbewiesen (siehe Berichtsbeginn) |
| Ü7 Befund → Hinweis → Anwender | Entwicklung / Anwender | Kontobezogener Hinweis; Error-Log/unsuccessful Pass | B- und C-Befunde erzeugen je genau eine Besitzer-Notification ohne Datenkorrektur; browserseitige Divergenzbenachrichtigung zusätzlich in E2E | **bewiesen** | R7 Minute 62–63/122–123; `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityNotificationTests.cs:27,90` in R5-E2E 369/369; Visual Evidence R5/Task 177 |
| G12 Watchdog | Entwicklung / Administrator | Admin-Hinweis, `LogCritical`; beides fehlt | Hängender Monitor im Kurzintervall und realer Stall-Alarm in Standardkonfiguration nach 77 Minuten, nur für aktiven Administrator | **bewiesen** | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:263` und `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityMonitorStallTests.cs:37` in R5-Suiten; R7/„Evidenzprüfung Task 181“: Alarm 16:45:34.0601961Z, Minute 139,92, `stall_only_admin_recipients True` |
| G13 Backup → Restore → Protokoll | Anwender / Entwicklung | Protokoll nach Restore; fehlendes Protokoll | Roundtrip, altbestandenes Backup ohne neue Sektionen, Import offener Läufe, Restore-Abbruch und erneuter Restore | **bewiesen** | `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationBackupRestoreTests.cs:141-554` und `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs:265-610` in R5-Unit 4289/4289; `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestoreTests.cs:35,111` in R5-E2E 369/369 |
| G14 Gesamtkette mit echtem Bestand | Betreiber / Projektagent | Protokoll und Hinweis am Zielsystem; Fehlen | Kein Lauf mit echten Bestandsdaten im Zielsystem | **unbewiesen — zuständig: Projektschritt 7** | `plan.md`, Datenflusskette G14 und Snapshot S5; kein Zielsystembeleg in R1–R7 |

**Bilanz der Kettenmatrix:** 19 Glieder/Übergänge sind im lokalen Abnahmekontext bewiesen, 2 bleiben unbewiesen und sind Projektschritt 7 zugeordnet (G1, G14), 0 sind nicht anwendbar. G11 ist positiv bewiesen, ohne die ausdrücklich akzeptierte falsch-negative Betriebsblindheit zu beseitigen.

## Stabilitätsbilanz

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._ Grundlage ist `plan.md`, Abschnitt „Stabilitätsbilanz“, ergänzt um die tatsächlich berührten Bestandsfunktionen der späteren Korrekturiterationen.

| Bestandsfunktion | Berührung / Risiko | Regressionsweg | Konkret ausgeführter Fortbestandsnachweis | Restlücken |
|---|---|---|---|---|
| Buchung und Storno | Kurze Schreibsperre je Konto; parallele Buchungen dürfen nicht verloren gehen oder den Abgleich verfälschen | Buchungs-/Storno-Suiten, F11, Lastmessung, Kalenderzeit-Gatter | 4289/4289 Unit einschließlich `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests_Recovery.cs:160,196`; 369/369 E2E; R6-Buchungsinvarianz PASS (Median/P95 38,28/54,02 ms aktiv vs. 40,71/47,83 ms deaktiviert); R7 echte Buchung + Storno mit Endsaldo 100/100 und ohne Befund für A | Keine reale Mehrbenutzerlast; einzelne Zeitpunktmessung statt statistischer Serie |
| Kontokarte / Chart-Preload | Geänderte Ladeabfolge; Risiko leerer, doppelter oder teilgerenderter Charts | Kontokarten-E2E und visuelle Sichtung | Alle fünf `AccountCardUxPlaywrightTests` grün innerhalb der 369/369-E2E-Suite; die R5-Sichtung von `s620-account-card-enriched-layout*.png` zeigt korrekte Charts, Achsen, Balken und Summen (Abschnitt R5/Task 177) | Nur Chromium/Desktop plus emuliertes Mobilbild; keine Gerätematrix und keine reale Datenbestandsgröße |
| Backup/Restore/Rebuild-Pfade | Vorgeschaltete Capture-Pflicht, Gate, Protokollimport, unterbrochene Wiederherstellung, Rebuild-Schutz | Backup-/Restore-/Rebuild-Unit- und E2E-Tests, altes Backup, F16/F17/F19 | 4289/4289 Unit einschließlich `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationBackupRestoreTests.cs:141-554`, `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs:265-610`, `FinanceManager.Tests/Infrastructure/Aggregates/PostingAggregateServiceBaselineTests.cs:139-385`; 369/369 E2E einschließlich `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestoreTests.cs:35,111`; kein Defekt offen | Echte Alt-Backups und gewachsene Datenbanken unbekannt; Prozessabbruch nur kontrolliert/simuliert |
| `BookingTaskExecutor` / `ClassificationTaskExecutor` / Executor-Localizer | Fehlerklasse „Rohschlüssel statt Fortschrittstext“ durch falsch typisierten Localizer | Ressourcen- und Runtime-Guards der Executor-Lokalisierung | `FinanceManager.Tests/Web/Services/TaskExecutorLocalizationTests.cs:19-187` prüft typed Localizer, de/en-Schlüssel, Runtime-Auflösung und parameterisierte Buchungs-/Klassifikationskeys; grün innerhalb 4289/4289 Unit | Keine separate manuelle Langlauf-Sichtung des Statuspanels; de/en-Laufzeitauflösung aber automatisiert belegt |
| Blazor-Navigationsverhalten | Zurücknavigation aus Protokolldetails und relative interne Links; früherer E2E-Defekt in R3 | Browser-E2E, Komponententests, Root-Pfad-Guard | `AccountReconciliationProtocolTests.ProtocolDetailsAndBackNavigation_ShouldFollowOriginatingList` in R4 erneut und in R5 innerhalb 369/369 grün (Abschnitte R4/R5 Task 175); `RazorRootAbsolutePathTests` 6/6 grün in R5/Task 179 | Finale Nachweise nur Chromium; die historische lokale Frame-Instabilität ist eine Umgebungsbedingung, kein ausgeschlossener künftiger Browserflake |
| Benachrichtigungen und bestehende Notification-Schlüssel | Neue Schlüssel und Zielnavigation dürfen bestehende setup/security/unbekannte Schlüssel nicht beschädigen | Bestehende Notification-Tests und Security-Regressionseinzelbelege | `SecurityPriceErrorRecoveryTests` 3/3 und `SecurityTrendReversalE2ETests` 3/3 frisch grün in R5/Task 176; zugleich 4289/4289 Unit und 369/369 E2E | Hinweise mit unbekanntem Schlüssel haben weiterhin bewusst kein Ziel; keine inhaltliche Prüfung aller historischen Schlüsseltexte im Browser |
| Aggregate und Berichte | Einmalige Korrektur falscher Periodenwerte; Berichte können sich ändern | Aggregat-/Berichtstests in den Standardsuiten, Protokollvergleich | 4289/4289 Unit und 369/369 E2E ohne Regression; Upgrade-E2E belegt exakte 12 korrigierte Periodenwerte und vollständige Detailarten (`FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUpgradeTests.cs:45-85`) | Echte Altabweichungen, Kontakt-/Sparplan-/Wertpapieraggregate außerhalb des Kontoumfangs nicht Gegenstand |
| Startup, Migration und Legacy-Recovery | Erster Start migriert, recovered, bootstrapped und queued vor anderen Arbeiten | Upgrade-/Restart-E2E, Integrations- und Recovery-Unit-Tests | `ReconciliationUpgradeWebAppFixture.cs:9-16` als echter Upgrade-Prozess; `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:372` und `FinanceManager.Tests/Infrastructure/Setup/LegacyRecoveryResumeTests.cs:84-532` grün in 369/369 E2E bzw. 4289/4289 Unit; Health bei blockiertem Lauf in 289/289 Integration | Zielplattform, echte Alt-Datenbanken und reguläres EF-Migrationssperrenrisiko bleiben Projektschritt 7 bzw. unbekannt |
| Externe Kanäle, Pakete und Pfade | Neue Abhängigkeiten oder externe Kanäle würden Betrieb und Reviewumfang ändern | Diff-Scan, Dependency-Status, Guardtests | R5/Task 179: 0 root-absolute interne Pfadmuster, Guard 6/6 grün, keine `PackageReference`/npm-Änderung, alle 17 externen Kandidaten harmlos; Node-Tests 54/54 grün | Statische Prüfung ersetzt keine Lizenz-/Supply-Chain-Prüfung des final zusammengeführten Stands |

**Interferenznachweis:** Die interferenzsensitiven Nachweise liefen auf derselben Windows-Entwicklungsmaschine sequenziell bzw. unter ausdrücklich kontrollierter Maschinenruhe. R5 dokumentiert für beide Lastmessungen unmittelbare back-to-back-Ausführung ohne andere Builds oder Testsuiten; R6 dokumentiert zusätzlich einen Prestart-Prozesscan ohne verwaiste FinanceManager-/Playwright-Prozesse, CPU-Last 1–7 % und keine Störprozesse, und beide Messungen liefen sequenziell 13:21:54–13:36:53 UTC. Für das Gatter dokumentiert R7, dass keine Builds oder Tests parallel liefen, kein Sleep/Neustart erfolgte und 26/26 Proben ohne PID-Wechsel vorliegen. Die R5-Gesamttabelle zeigt eine kurze Startüberlappung der 3,66-sekündigen Node-Suite mit dem Beginn der Unit-Suite; sie betraf weder Lastmessung noch Gatter und ist daher kein Interferenzbefund für die bewerteten Grenznachweise. Für die formale Bewertung gilt: Build-/Unit-/Integrations-/E2E-/Last-/Gatterblöcke wurden nacheinander auf einer Maschine gefahren, nicht als verteilte Mehrmaschinen- oder Mehrbenutzerlast.

## Umgebungssnapshots der Abnahme

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._ Die Tabelle ersetzt keine Artefakte; sie ordnet die wichtigsten Nachweiskontexte ein. Passwörter und geheime Werte werden hier nicht wiederholt.

| Snapshot | Anwendung / Commit-Stand | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| SA-Unit/Integration-Suiten | R5-Prüfstand: HEAD `360ed9ab006df6ecc12476666923d7891aa7f964` plus finaler uncommitted Produktstand; HEAD-Beleg `/tmp/fm-issue745-acceptance-r5/baseline-worktree-remove.log`; exakter uncommitted Dateizustand nicht hash-gepinnt | Windows-Entwicklungsmaschine, .NET SDK 11.0.101, Debug/`net11.0`; SQLite in-memory bzw. dateibasiert für Sperr-/Race-/Integrationsfälle; produktiver SQLite-Bestand ist WAL-fähig (`FinanceManager.Infrastructure/Data/Migrations/Identity/20251030053039_AddPostingsParentId.cs:21`) | Testkonfiguration; `FM_E2E_PERFORMANCE` entfernt; Monitorintervalle in dedizierten Integrationstests verkürzt, Scheduling-Logik unverändert | Keine externen Dienste | Synthetische Benutzer, Konten, Buchungen, Backups, präparierte SQLite-Dateien; teils Trigger-/Sperr-Injektionen | Kontobesitzer, zweiter Benutzer, Administrator; lokale Testrechte | Kein Browser, kein Zielhost, keine echten Bestände | 2026-12-30 11:23:56–11:37:25 UTC; Beleg R5/Task 175 |
| SA-E2E | Gleicher R5-Prüfstand wie SA-Unit/Integration-Suiten, finaler uncommitted Produktstand | Windows-Entwicklungsmaschine, .NET SDK 11.0.101, echte Webprozesse, dateibasiertes SQLite/WAL, Chromium über Playwright | `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; `FM_E2E_PERFORMANCE` in normaler Suite ausdrücklich entfernt; szenariospezifische Kurzintervalle | Keine außerhalb der Maschine; loopback-Webprozesse und gebündeltes Chromium | Synthetische Legacy-DB auf Vorfeature-Migrationsstand, altes Backup, Divergenz-/Unreadable-/Restore-/Prozessabbruch-Daten | Kontobesitzer, zweiter Benutzer, Administrator | Kein Zielhost, keine echten Daten, keine reale Mehrbenutzerlast; dunkles Produkt Theme/Helle Theme-Variante entfällt durch Anwenderentscheidung | 2026-12-30 11:39:17–12:15:57 UTC; Beleg R5/Task 175 und Task 177 |
| SA-Lastmessung-Baseline | Reiner Baseline-Commit `17b47cfdad7993e6cc3c6c2bb3ced18427445585` plus 18 hashgleich kopierte Messdateien aus dem Haupt-Worktree; SHA256 18/18, keine Mismatches | Gleiche Windows-Entwicklungsmaschine, .NET SDK 11.0.101, Chromium, dateibasiertes SQLite/WAL; eigener temporärer Worktree | `FM_E2E_PERFORMANCE=1`, `FM_E2E_BASELINE_MODE=1`, `PLAYWRIGHT_BROWSER_ENGINE=Chromium`; symmetrischer Harness mit verworfener Aufwärmphase | Keine außerhalb der Maschine; loopback und Chromium | `perf.user1/2`, je 20 Konten (`PerfGiro…`), zusammen 50.000 Ausgangsbuchungen; danach 800.000 zusätzliche konsistente Buchungen in der Reconciliation-Phase | Zwei synthetische Kontobesitzer | Baseline enthält kopierten Harness, keine produktive Reconciliation; Einzelrechner, synthetische Daten | Artefakt erzeugt 2026-12-30T13:22:37Z; R6/Task 178, `/tmp/fm-issue745-acceptance-r6/performance-baseline.json` |
| SA-Lastmessung-Final | Finaler uncommitted Produktstand; HEAD im R6-Abschnitt nicht protokolliert. Fachlich derselbe Produktstand wie R5, weil die zwischenzeitlichen Repository-Commits `7b979c10`/`ce80b89c` nur Projektdokumentation änderten; exakter uncommitted Dateizustand nicht hash-gepinnt | Gleiche Windows-Entwicklungsmaschine, .NET SDK 11.0.101, Chromium, dateibasiertes SQLite/WAL | `FM_E2E_PERFORMANCE=1`, `PLAYWRIGHT_BROWSER_ENGINE=Chromium`, `FM_E2E_BASELINE_RESULTS` gesetzt, **ohne** `FM_E2E_BASELINE_MODE`; Harness mit Aufwärmphase | Keine außerhalb der Maschine; loopback und Chromium | Wie Baseline: `perf.user1/2`, je 20 Konten, 50.000 Ausgangsbuchungen, danach 800.000 zusätzliche konsistente Buchungen. In den R6-Artefakten liegt kein `fm3-Scale`-Seed vor; die tatsächlichen Kennungen sind die genannten `perf.*`-Daten | Zwei synthetische Kontobesitzer | Einzelrechner, synthetischer Datenbestand, keine reale Mehrbenutzerlast; eine einzelne bestandene back-to-back-Messung statt Wiederholungsreihe | Artefakt erzeugt 2026-12-30T13:30:19Z; R6/Task 178, `/tmp/fm-issue745-acceptance-r6/performance-current.json` |
| SA-Gatter | HEAD `ce60d332736f47c20ba84262446bc54ec913a041` plus finaler uncommitted Produktstand; Repository-HEAD während des Gatters unverändert, nichts committet oder gepusht | Windows-Entwicklungsmaschine, .NET SDK 11.0.101, Debug-Build, zwei echte Webprozesse auf Ports 5310/5320 mit getrennten dateibasierten SQLite/WAL-Datenbanken | Produktive Standard-Monitorwerte `InitialDelaySeconds=120`, `IntervalSeconds=3600`, `ConfirmationDelaySeconds=60`, `StallToleranceSeconds=900`; kein Test-`TimeProvider`; Instanz 2 zusätzlich `BackgroundTasks__Enabled=false` als Dauer-Deferral-Auslöser | Keine externen Dienste; loopback-Health/DB- und Watchproben, kein Browser als maßgeblicher Messkanal | Instanz 1: `gate1.user`, Konten Gate A/B/C und vorbereitete Divergenz; Minute-10-Buchung/Storno und Minute-70-Aggregatmanipulation. Instanz 2: Bootstrap-Administrator, Legacy-Benutzer/Konto, späterer Post-Bootstrap-Benutzer mit einem unlesbaren Aggregat. Secrets/Passwörter hier bereinigt nicht wiederholt | Kontobesitzer, Legacy-Benutzer, Post-Bootstrap-Besitzer, aktiver Administrator | Kurze Dauer, geringe Last, synthetische Daten, Entwicklungsmaschine statt Zielhost; keine periodischen Health-Proben nach Minute 130 | Formal 2026-12-30T14:25:39Z–16:35:39Z, verlängerte Beobachtung bis Alarm 16:45:34Z; Artefakte unter `C:\Users\Martin\AppData\Local\Temp\fm-issue745-gate\final-artifacts\` |

### Nachweis-zu-Snapshot-Zuordnung

| Bewertungsnachweis | Snapshot-Zuordnung | Beleg |
|---|---|---|
| Task 175 — Build, Unit-/Komponententests, Integrationstests, Node-Tests | SA-Unit/Integration-Suiten | R5/Task 175: Build 0 Fehler, Unit 4289/4289, Integration 289/289, Node 54/54 |
| Task 175 — vollständige E2E-Suite | SA-E2E | R5/Task 175: E2E 369/369 |
| Task 176 — `SecurityPriceErrorRecoveryTests` | SA-Unit/Integration-Suiten | R5/Task 176: 3/3 grün |
| Task 176 — `SecurityTrendReversalE2ETests` | SA-E2E | R5/Task 176: 3/3 grün |
| Task 177 — Visual Evidence und Kontokarten-Sichtung | SA-E2E | R5/Task 177: zwölf Dark-only-Dateien vollständig gesichtet; Kontokartenbilder korrekt |
| Task 178 — Baseline-Messung | SA-Lastmessung-Baseline | R6/Task 178: Baseline 1/1 grün, Artefakt `performance-baseline.json` |
| Task 178 — Finalmessung und Grenzbewertung | SA-Lastmessung-Final | R6/Task 178: Final 1/1 grün, alle 23 Einzelvergleiche PASS |
| Task 179 — Diff-, Dependency- und Guard-Prüfung | SA-Unit/Integration-Suiten als gemeinsamer R5-Arbeitsstand; keine separate Laufzeitumgebung | R5/Task 179: Diffscan, Dependency-Status und `RazorRootAbsolutePathTests` 6/6 |
| Task 180 — Gatterdurchführung und Messhygiene | SA-Gatter | R7 „Setup und Messhygiene“, „Gesamtbewertung des Gatters“ |
| Task 181 — Kalenderzeitnachweis gegen korrigierten Plan | SA-Gatter | Abschnitt „Evidenzprüfung Task 181“, Urteil „Bestanden“ |

## Fehler-Injektions-Bilanz

_Betriebsvertragliche Nachweisvervollständigung, 2026-12-30._ „Ausgeführt“ bedeutet: Die Injektion ist im finalen Bestand durch einen benannten Test oder das reale Gatter belegt und lag innerhalb der grünen finalen Suiten bzw. Gatterartefakte. Suite-Beleg zentral: R5/Task 175 mit 4289/4289 Unit, 289/289 Integration und 369/369 E2E.

| Injektion / geplanter Nachweis | Ausführungsstatus | Beleg und Einordnung |
|---|---|---|
| F1 Prozess-Kill während großem Abgleich, Neustart-Wiederanlauf ohne Duplikate | **ausgeführt** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:31` (301 Konten, hartes Prozessende, Kaltstart), grün innerhalb 369/369 E2E |
| F2 Wirt-Neustart-Simulation bei `Pending` | **ausgeführt als Simulation** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:173`, grün innerhalb 369/369 E2E; physischer Wirt-Neustart weiterhin unbewiesen |
| F3 Korrektur und Protokoll atomar | **ausgeführt** | `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs:552`, Rollback bei nicht committbarer Korrektur, grün innerhalb 4289/4289 Unit |
| F4 kurze SQLite-Schreibsperre | **ausgeführt** | `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs:518`, grün innerhalb 4289/4289 Unit |
| F5 dauerhafte DB-Störung bleibt nicht still | **ausgeführt** | `FinanceManager.Tests.Integration/Accounts/AccountReconciliationStartupTests.cs:210`, grün innerhalb 289/289 Integration |
| F6 Abbruch hinterlässt fortsetzbaren Stand | **teilweise ausgeführt / eine Teilinjektion unbewiesen** | Abbruch nach erster korrigierter Kontobearbeitung und Wiederanlauf: `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs:468`, grün. Eine separate, benannte Cancellation-Injektion mitten in der Capture-Phase ist in den referenzierten Nachweisen nicht gefunden; dieser Teil bleibt unbewiesen |
| F7 Hinweisverlust wird erkannt und genau einmal nachgeholt | **ausgeführt** | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:123`, grün innerhalb 289/289 Integration |
| F8 unlesbarer Wert stoppt weder Anwendung noch andere Benutzer | **ausgeführt** | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:180`, grün; zusätzlich real im Gatter als Besitzerbefund ohne Passfehler belegt |
| F9 hängender Monitor wird gemeldet | **ausgeführt** | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:263`; Browser-/Empfängerpfad `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityMonitorStallTests.cs:37`; realer Standardintervall-Alarm im Gatter |
| F10 Rebuild/Restore löst keinen Fehlalarm aus; Deferral und spätere Messung | **ausgeführt** | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests.cs:317`, grün; Dauer-Deferral zusätzlich real in SA-Gatter |
| F11 parallele Buchung geht nicht verloren | **ausgeführt** | `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests_Recovery.cs:160,196`, beide Varianten grün innerhalb 4289/4289 Unit |
| F12 alter Wert überlebt Fehlschlag und Rebuild | **ausgeführt** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:242` in E2E; `FinanceManager.Tests/Infrastructure/Aggregates/PostingAggregateServiceBaselineTests.cs:139-385` in Unit |
| F13 Abbruch der Legacy-Recovery verliert keine Daten/keinen Auftrag | **ausgeführt** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestartTests.cs:372` in E2E; Z1–Z6 und Fehlerfälle in `FinanceManager.Tests/Infrastructure/Setup/LegacyRecoveryResumeTests.cs:84-532` in Unit |
| F14 Abbruch zwischen Migration und Bootstrap verliert keinen Auftrag | **ausgeführt** | `FinanceManager.Tests.Integration/Accounts/AccountReconciliationStartupTests.cs:117` in Integration; Transaktionsrollback auf Serviceebene `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationBaselineServiceTests.cs:344` in Unit |
| F15 Hinweis erreicht Anwender nach Netzunterbrechung | **ausgeführt** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityNotificationTests.cs:170`, Test-Proxy-Unterbrechung und Reload, grün innerhalb 369/369 E2E |
| F16 Prozessende im Restore verliert keine Konten | **ausgeführt** | `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestoreTests.cs:111` in E2E; hergestellter Wiederanlaufzustand zusätzlich `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs:384` in Unit |
| F17 Importfehler im Restore verliert keine Konten | **teilweise ausgeführt / geplanter Einzelpunkt abweichend** | Drei reale Abbruchpunkte `accounts`, `postings`, `rebuild` einschließlich Wiederholung: `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs:261-376`, grün. Der im Plan wörtlich genannte Trigger auf Einfügungen in `PostingAggregates` ist nicht als eigener dritter Trigger belegt; er ist durch den Rebuild-Abbruchpunkt nur substituiert. Diese wörtliche Einzelinjektion bleibt unbewiesen |
| F18 unlesbare Werte blockieren nicht dauerhaft / erscheinen nicht als 0 | **ausgeführt** | `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs:612`, `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationBaselineServiceTests_Unreadable.cs:135`, `FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationUnreadableTests.cs` in den grünen Suiten; Sichtung des Rohdatentexts in R5/Task 177 |
| F19 ohne Nachweis wird nichts überschrieben | **ausgeführt** | `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationServiceTests.cs:584`, `FinanceManager.Tests/Infrastructure/Accounts/AccountReconciliationBaselineServiceTests_Unreadable.cs:219,253`, `FinanceManager.Tests/Infrastructure/Aggregates/PostingAggregateServiceBaselineTests.cs:172`, `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs:429`, alle in 4289/4289 Unit |
| Vollständigkeitsabbrüche der Capture bei anhaltenden Konkurrenzschreiben | **ausgeführt** | `FinanceManager.Tests/Infrastructure/Accounts/AccountBaselineCaptureCompletenessTests.cs:230,297,354,532,609`: Rebuild/Restore brechen vor Mutation ab bzw. erfassen nach Ende der Schreibkonflikte vollständig, grün innerhalb 4289/4289 Unit |
| Deferral-Dauerzustand über drei Standard-Monitorpässe | **real ausgeführt** | SA-Gatter Instanz 2 mit `BackgroundTasks__Enabled=false`; dritte Deferral-Markierung machte Pass 3 unsuccessful, Watchdog-Alarm Minute 139,92. Beleg R7 und „Evidenzprüfung Task 181“ |
| Restore-Abbruch vor/nach Import bzw. Cancellation im finalen Rebuild | **ausgeführt** | Vor Datenmutation ohne Nachweis: `FinanceManager.Tests/Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests.cs:429`; im Import: `:384` und E2E `:111`; Cancellation mit Re-Enqueue: `:586` |
| Physischer Wirt-Neustart | **nicht ausgeführt** | Nicht provoziert, weil die gemeinsam genutzte Entwicklungsmaschine betroffen wäre; F1/F2 sind nur Prozess-/Kaltstart-Simulationen. Beleg `plan.md`, Tabelle „Nicht anwendbar / nicht ausgeführt“ |
| Netzwerk-Unterbrechung im Kern | **nicht anwendbar** | Abgleich/Monitor/Hinweiserzeugung nutzen laut Plan nur Prozess und lokale DB; der browserseitige Übergang ist durch F15 abgedeckt |
| Token-Ablauf | **nicht anwendbar** | Hintergrunddienste verwenden kein Token; Protokollansicht nutzt die unveränderte Anmeldung. Beleg `plan.md`, gleiche Tabelle |
| Stream-Stall | **nicht anwendbar** | Kein Datenstrom beteiligt; der hängende Monitor ist durch F9 und das Gatter abgedeckt. Beleg `plan.md`, gleiche Tabelle |

Damit sind 17 der 19 nummerierten Injektionen vollständig ausgeführt, F6 und F17 jeweils nur mit den oben benannten Teil- bzw. Substitutionslücken belegt. Die gezielten Vollständigkeits-, Deferral- und Restore-Abbruchnachweise sind zusätzlich real erbracht; physische Wirtsebene und echte Zielumgebung bleiben unbewiesen.

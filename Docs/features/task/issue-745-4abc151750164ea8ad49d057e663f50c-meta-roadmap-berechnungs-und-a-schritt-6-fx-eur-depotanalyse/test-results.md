# Testergebnisse — Schritt 6 (FX-/EUR-Depotanalyse, Issue #741)

Datum: 2026-12-31
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-6-fx-eur-depotanalyse`
Arbeitsstand: finaler Feature-Stand oberhalb des Planungscommits `38639d5b`

## Gesamtergebnis

**Die für Schritt 6 relevanten Unit-, Integrations- und Browser-Nachweise sind grün.** Die vollständige Unit-Suite (4337/4337), die vollständige Integrationssuite (308/308), die FX-/Backup-Fokustests, die korrigierten Help-/Reversal-/Manual-FX-E2E-Tests sowie das CI-nahe Build-/Format-/NuGet-Profil sind erfolgreich.

Die vollständig durchgelaufene E2E-Suite erreichte 368/370 grüne Fälle. Die beiden verbleibenden Fehler waren keine Produktdefekte, sondern ein überholter statischer Hilfethema-Zähler (erwartet 13, tatsächlich 14), verursacht durch das bereits in Schritt 3 eingeführte Hilfethema `kontenintegritaet`. Nach dieser reinen Testkorrektur sind alle 5 HelpHub-E2E-Tests auf dem finalen Build grün. Nach dem abgeschlossenen Vollsuite-Lauf wurde kein Produktivcode mehr geändert; die späteren Änderungen betrafen ausschließlich Testerwartungen/Assertions und Dokumentation.

## Automatisierte Suites

| Suite / Lauf | Ergebnis | Artefakte | Einordnung |
|---|---:|---|---|
| Unit-/Komponenten-/Guardtests vollständig | **4337/4337 grün**, Exit 0, 3m36s | `inventory/test-results/unit-final.log`, `inventory/test-results/final/final-unit.trx` | Endgültig grün |
| Integrationstests vollständig | **308/308 grün**, Exit 0, 7m26s | `inventory/test-results/integration-final.log`, `inventory/test-results/final/final-integration.trx` | Endgültig grün |
| E2E vollständig, abgeschlossener Lauf | 368/370 grün, Exit 2, 37m36s | `inventory/test-results/e2e-final2.log`, `inventory/test-results/e2e-final2/final-e2e.trx` | Beide Fehler nur HelpHub-Zähler 13 statt 14; Produktcode danach unverändert |
| HelpHub-Fokus nach Zählerkorrektur | **5/5 grün**, Exit 0 | `inventory/test-results/e2e-focus/help-focused.log/.trx` | Belegt die korrigierte Themenzahl auf finalem Build |
| Manueller FX-E2E, finaler Build | **1/1 grün**, Exit 0 | `inventory/test-results/e2e-focus/manualfx-finalbinary.log/.trx` | Happy Path: fehlende Währung → manuellen Kurs speichern → Qualitätsanzeige aktualisiert |
| Manueller FX-E2E inklusive Panel-Geometrie | **1/1 grün**, Exit 0 | `inventory/test-results/e2e-focus/manualfx-geometry.log/.trx` | Zusätzlich assertiert: Formular und Tabellen-Viewport bleiben geometrisch innerhalb des manuellen FX-Panels |
| Reversal-Report-Fokus | **2/2 grün**, Exit 0 | `inventory/test-results/e2e-focus/reversal-focused.log/.trx` | Belegt die Strict-Mode-sicheren Selektoren neben der neuen FX-Qualitätsnotice |
| Manuelle FX-Backup-/Restore-Fokustests | **5/5 grün**, Exit 0 | `inventory/test-results/unit-focus/manual-fx-backup.trx`, `unit-focus-manual-fx.log` | Export, optionaler Import alter Backups, Merge-/Replace-Semantik und Benutzerdaten-Löschung |
| Node-/Workflow-/Playwright-Guards | **54/54 grün**, Exit 0 | `inventory/test-results/npm-guard-tests.log` | Unverändert grün |

## Triage der im Verlauf beobachteten E2E-Fehler

| Fehler | Ursache / Korrektur | Endstatus |
|---|---|---|
| `ManualFxRateScenario_ShouldSaveRateAndRefreshFxQuality` timeoutete ursprünglich in `WaitForResponseAsync` | Testdesignfehler: Blazor Server führt den API-Aufruf serverseitig aus; im Browser gibt es keine passende HTTP-Response. Der Test assertiert jetzt die persistierte Zeile und die aktualisierte Qualitätsanzeige. | `manualfx-finalbinary.trx` und `manualfx-geometry.trx` je 1/1 grün |
| Zwei `PortfolioReversalReportPlaywrightTests` strict-mode-/Mehrfachzeilenfehler | Die neue FX-Qualitätsnotice nutzt bewusst dieselben Data-Quality-Basisklassen. Die alten Selektoren wurden auf `:not(.portfolio-fx-quality-notice)` beziehungsweise `.First` präzisiert. | `reversal-focused.trx` 2/2 grün |
| `HelpHub_ShouldShowDocumentationContent` und `HelpHub_GuestShowsGuestChrome` im abgeschlossenen Vollsuite-Lauf | Statische Themenzahl 13 war durch das Schritt-3-Thema `kontenintegritaet` überholt; tatsächlich sind 14 Themen vorhanden. Reine Testerwartungskorrektur. | `help-focused.trx` 5/5 grün |
| `AccountReconciliationRestartTests` mit SQLite `disk I/O error` im ersten, vor den Korrekturen gestarteten Lauf | Nur im nicht als Endnachweis gewerteten Frühlauf beobachtet und im abgeschlossenen Lauf nicht mehr aufgetreten; kein Schritt-6-Bezug erkennbar. | Nicht mehr reproduziert in `e2e-final2` |
| `UpdateSetupPlaywrightTests.Admin_SavesSettings_PersistsAcrossReload` im ersten, vor den Korrekturen gestarteten Lauf | Nur im nicht als Endnachweis gewerteten Frühlauf beobachtet und im abgeschlossenen Lauf nicht mehr aufgetreten; kein Schritt-6-Bezug erkennbar. | Nicht mehr reproduziert in `e2e-final2` |

Der erste E2E-Lauf (`inventory/test-results/e2e-final.log`, Exit 1) wurde nicht als Endnachweis gewertet. Er diente der Triage der oben genannten, damals noch offenen Testprobleme. Der zweite Lauf (`e2e-final2`) ist der abgeschlossene Vollsuite-Beleg.

## CI-Profil lokal repliziert

| Prüfung | Ergebnis | Artefakt |
|---|---|---|
| Restore | Exit 0 | `inventory/test-results/restore-final.log` |
| Static analysis / warnings-as-errors mit exakt der `pr-staging-ci.yml`-Ausnahmeliste (`xUnit2000;2009;2012;2013;2029;2031;1031`, `NU1510`, `BL0005;BL0012;BL0014;BL0016`) | **Exit 0, 0 Fehler**; nur bekannte freigegebene Warnungen (`BL0012/14/16`, `NU1510`, `xUnit2013/2031`) | `inventory/test-results/build-ci-final.log`, `build-ci-final.exit` |
| `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error` | **Exit 0** | `inventory/test-results/format-final.log`, `format-final.exit` |
| NuGet-Sicherheitsscan `--vulnerable --include-transitive` | **Exit 0, keine vulnerable Package-Einträge** | `inventory/test-results/nuget-vulnerability-scan.json`, `nuget-scan.exit` |
| Release-Publish `win-x64` | **Exit 0**, 758 Dateien | `inventory/test-results/iis-publish.log`, `iis-publish.exit` |

## Lokale IIS-Prüfung und Migration

Die Release-Dateien wurden nach `D:\temp\FinanceManager\publish-step6-win-x64` publiziert und anschließend in die lokale IIS-Installation `D:\Repositories\FinanceManager\IIS\` kopiert. Vor der Migration wurde die lokale Datenbank nach `D:\temp\FinanceManager\iis-state-step6-20261231-1945\financemanager.db` gesichert.

Nachweise:

- `http://localhost:86/health` liefert HTTP 200. Port 80 ist auf diesem Rechner durch eine andere lokale Site belegt; die FinanceManager-IIS-Site läuft auf Port 86.
- Die EF-Migration `20261231171354_AddManualCurrencyExchangeRates` ist in `__EFMigrationsHistory` eingetragen.
- Die Tabelle `ManualCurrencyExchangeRates` existiert mit dem eindeutigen zusammengesetzten Index `(OwnerUserId, CurrencyCode, Date)`.
- `release-metadata.json` der lokalen Prüfinstallation: `1.40.0-rc.14-local.2`.

## Reale Browser-Sichtprüfung auf der lokalen IIS-Installation

Für die Sichtprüfung wurde ein nicht-administrativer synthetischer Prüfbenutzer mit zwei ebenfalls synthetischen Wertpapierpositionen angelegt. Es wurden keine echten Benutzerdaten verändert:

- `SYN FX USD`: 10 Stück zu 100 USD = 1.000 USD; gespeicherter objektiver Ersatzkurs `1,25 USD je EUR` vom 30.12.2026 → erwarteter EUR-Wert **800,00**, Fallback-Alter **1 Tag**.
- `SYN FX XTS`: 5 Stück zu 40 XTS = 200 XTS; `XTS` ist providerseitig unbekannt → anfangs fehlende Bewertung und Ausschluss.
- Anschließend wurde im echten Browser-UI ein manueller Kurs `XTS = 2,000000 je EUR` zum 31.12.2026 gespeichert → erwarteter EUR-Wert **100,00** und Gesamtmarktwert **900,00**.

Der Browserabnahmelauf endete mit **42/42 bestandenen Assertions** und ohne Browser-Konsolenfehler:

- Artefakt: `inventory/test-results/fx-ui-acceptance.log`, Exit 0 (`fx-ui-acceptance.exit`).
- Desktop, unvollständiger Ausgangszustand: `Docs/screenshots/2026-12-31-step6-fx-quality-incomplete.png`.
- Desktop nach manuellem Kurs: `Docs/screenshots/2026-12-31-step6-fx-quality-complete.png`.
- Mobiler Viewport 390 px: `Docs/screenshots/2026-12-31-step6-fx-mobile.png`.

Dabei wurden zusätzlich zur fachlichen Berechnung geometrische Panel-Assertions geprüft: Das Eingabeformular und der horizontale Tabellen-Viewport bleiben auf Desktop und Mobile innerhalb des manuellen FX-Panels. Die breiten Qualitätstabellen sind auf Mobile bewusst horizontal scrollbar statt das Panel zu sprengen. Die manuelle Sichtprüfung der drei Screenshots zeigte keine Überlappung, keinen Textverlust außerhalb der Scrollcontainer und keine kontrast- oder layoutbedingte Unleserlichkeit.

## Bewusste Nachweisgrenzen

- Die abgeschlossene E2E-Vollsuite lief vor den beiden reinen Testkorrekturen am Hilfethema-Zähler und vor der später zusätzlich eingeführten Panel-Geometrieassertion. Da danach kein Produktivcode geändert wurde, bleibt ihr Produktverhalten-Nachweis gültig; die geänderten Testfälle selbst sind auf dem finalen Build fokussiert grün.
- Der Frankfurter-Provider lieferte für die absichtlich unbekannte Prüfwährung `XTS` erwartungsgemäß keinen Kurs. Die fehlende Abdeckung wurde daher ohne Mock im echten lokalen System geprüft; der USD-Ersatzkurs stammte aus dem gespeicherten Kursbestand.
- Die synthetischen IIS-Prüfdaten sind lokale QA-Daten und nicht Teil des Repositories beziehungsweise der Auslieferung.

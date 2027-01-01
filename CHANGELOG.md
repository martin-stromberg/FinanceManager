# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/).

---

## [Unreleased]

### Added

- **Hilfeseiten ins Anwendungslayout integriert (Issue #628)**

- **Einheitliche Ribbon-Gruppe „Ansicht" auf Übersichtslisten:** Die Übersichten Sparplankategorien, Benutzer, KI-Zugänge (MCP), Sparpläne und Wertpapiere bieten jetzt einheitlich die Aktionen „Neu laden" (groß; Mobilkurzbefehl außer auf der KI-Zugänge-Übersicht) und „Suche zurücksetzen" (klein, nur aktiv bei gesetztem Suchbegriff) — „Neu laden" behält den Suchbegriff, „Suche zurücksetzen" leert ihn und lädt die volle Liste (Issues #594/#595/#596/#598).

- **Aktive Session-Erneuerung:** Authentifizierte Browser-Nutzung hält die JWT-Session jetzt per stillem Keepalive aufrecht. Navigation, Interaktion und das Verlassen von Eingabefeldern im Kontoauszugs-Schnellbearbeitungsmodus lösen bei Bedarf einen gedrosselten Refresh-Ping aus; nicht erneuerbare Sessions bleiben beim normalen Login-Redirect mit Return-URL.

- **Posting Reversal (Stornierung):** Erroneous postings can now be cancelled (reversed) via the API and UI (feature branch `140-buchung-rückgängig-machen`).
  - New endpoint `POST /api/postings/{id}/reverse` — creates a counter-posting with negated amount, reversing the original posting (and all postings in the same booking group). Returns a `ReversalResultDto` with the IDs of reversed and newly created postings plus the reconciliation import ID.
  - New endpoint `GET /api/postings/{id}/validate-reversal` — validates whether a posting can be reversed without performing the operation. Returns a `ReversalValidationDto` (`isValid`, `errors[]`). Use this to pre-validate before showing a confirmation UI.
  - New database columns on the Posting entity:
    - `ReversedByPostingId` (`Guid?`) — ID of the counter-posting that reversed this posting.
    - `ReversalForPostingId` (`Guid?`) — ID of the original posting this posting reverses.
    - `ReversedByUserId` (`string?`) — User ID of the user who performed the reversal.
    - `ReversedAtUtc` (`DateTime?`) — UTC timestamp of the reversal.
  - Computed properties on the Posting entity:
    - `IsReversed` (`bool`) — `true` when `ReversedByPostingId` is set.
    - `IsReversal` (`bool`) — `true` when `ReversalForPostingId` is set.
  - `PostingServiceDto` extended with `IsReversed`, `IsReversal`, `ReversedByPostingId`, `ReversalForPostingId` fields.
  - Action button "Stornieren" (Cancel/Reverse) added to posting detail pages in the web UI.
  - "Storno" indicator column added to posting list views.

- **Self-update extracted into `SoftwareSchmiede.AutoUpdate` library:** The self-update system previously built into `FinanceManager.Web` has been extracted into a standalone, hosting-independent NuGet-ready library (feature branch `230-programmupdate-als-komponenten`).
  - New project `SoftwareSchmiede.AutoUpdate` — activated via a single `builder.UseAutoUpdate(cfg => ...)` call on any `IHostApplicationBuilder` (web, worker or console host).
  - Fluent configuration via `AutoUpdateBuilder`: `EnableAutomaticDownload`, `EnableAutomaticInstallation`, `UseSource`/`UseGithubSource`/`UseLocalFolderSource`, `WithSourceCheck`, `BindConfiguration`, `DisableHostedServices`.
  - Pluggable update sources via `IAutoUpdateSource`: built-in `AutoUpdateGithubSource` (GitHub Releases) and `AutoUpdateLocalFolderSource` (local directory, the new default).
  - Cancellable lifecycle events via `IAutoUpdateEventAggregator`: `BeforeCheckSource`, `BeforeDownload`, `BeforeInstall`, `BeforeStartUpdateScript`, `AfterStartUpdateScript`, `ErrorOccurred`.
  - Thread-safe status tracking via `AutoUpdateStatusService`/`IAutoUpdateStatusProvider`, persisted across restarts, and manual control via `AutoUpdateCommandService`/`IAutoUpdateCommandHandler`.
  - Background services `AutoUpdateCheckerService` (periodic source check, honoring configured time windows) and `AutoUpdateSchedulerService` (scheduled installation).
  - New project `SoftwareSchmiede.AutoUpdate.Tests` with unit test coverage for the library.
  - `FinanceManager.Web` now consumes the library through a new `UpdateOrchestratorAdapter`; the public REST API (`/api/setup/update/*`), `ApiClient`, `SetupUpdateViewModel` and `SetupUpdateTab.razor` are unchanged.
  - New `Updates` configuration entries: `SourceType` (`Github`/`LocalFolder`), `LocalFolderPath`, `EnableAutomaticDownload`, `EnableAutomaticInstallation`, `SourceCheck:Interval`/`SourceCheck:TimeRanges`, `StopHostAfterScriptStart`. Existing installations keep their previous behavior unchanged.
  - macOS is not supported (unchanged from before); documented as a known limitation of the library.

### Changed

- **msTools.Updater auf 1.0.0-rc.1 aktualisiert:** `FinanceManager.Web`, `FinanceManager.Tests` und `FinanceManager.Tests.Integration` referenzieren jetzt einheitlich das lokale NuGet-Paket `msTools.Updater 1.0.0-rc.1`. Das Upstream-Paket targetiert `net11.0` und folgt damit der im Zuge der .NET-11-Migration gewählten Plattformlinie; die Prüfsumme der vendored Paketdatei wurde gegen den GitHub-Release-Digest verifiziert. Die bisherige Paketdatei `0.11.0-rc.8` unter `external/msTools.Updater/` ist entfernt.

- **Migration auf .NET 11 (Issue #655):** Alle neun Projekte der Solution targeten jetzt `net11.0` (bisher `net10.0`). Alle Pakete der .NET-Versionslinie (`Microsoft.AspNetCore.*` im .NET-Takt, `Microsoft.EntityFrameworkCore.*`, `Microsoft.Extensions.*`, `System.Security.Cryptography.Xml`) folgen einheitlich der `11.x`-Linie auf dem Patch-Stand `11.0.1` — die zuvor uneinheitlich auf `11.0.0` stehenden Ausreißer (`Microsoft.AspNetCore.Cryptography.KeyDerivation`, `Microsoft.Extensions.Caching.Memory`, `Microsoft.Extensions.Hosting.Abstractions`) sind damit mit der übrigen Familie auf denselben Stand gebracht. Eigenständig versionierte Pakete (`Microsoft.IdentityModel.Tokens`/`System.IdentityModel.Tokens.Jwt` 8.x, `Microsoft.NET.Test.Sdk`/`Microsoft.Testing.*` 18.x, `Microsoft.Playwright`, `Microsoft.AspNetCore.Identity`/`Mvc.Core` 2.3.x) bleiben bewusst außerhalb der Linie. CI-Workflows, die Composite-Action `build-and-package` und die Screenshot-/Test-Tooling-Pfade referenzieren durchgehend .NET 11 bzw. `net11.0`. **Begründung der Versionslinien-Entscheidung:** Per Issue-Kommentar (2026-12-06) wurde entschieden, die Anwendung vollständig auf .NET 11 anzuheben; damit löst sich die zuvor durch ungruppierte Dependabot-Major-Einzel-PRs entstandene Versionsmischung als Nebeneffekt auf und transitive Auflösung, Patchverhalten und CVE-Einordnung folgen wieder einer einheitlichen Linie.

- **msTools.Updater auf 0.11.0-rc.8 aktualisiert:** `FinanceManager.Web`, `FinanceManager.Tests` und `FinanceManager.Tests.Integration` referenzieren jetzt das lokale NuGet-Paket `msTools.Updater 0.11.0-rc.8`. Damit wird der Upstream-Fix aus `martin-stromberg/msTools.Updater#85` wirksam: Eine geplante Update-Installation, deren Zeitpunkt verstrichen ist, während das Paket bereitstand oder der Prozess nicht lief, wird unmittelbar nachgeholt statt auf das nächste konfigurierte Zeitfenster zu warten — nach dem Upgrade kann eine zuvor versäumte Installation daher unmittelbar starten. Die bisherigen Paketdateien `0.10.1` und `0.10.0-rc.1` unter `external/msTools.Updater/` wurden entfernt.

- **msTools.Updater auf 0.10.0-rc.1 aktualisiert:** `FinanceManager.Web`, `FinanceManager.Tests` und `FinanceManager.Tests.Integration` referenzieren jetzt das lokale NuGet-Paket `msTools.Updater 0.10.0-rc.1`. Die alte `0.8.0-rc.1`-Paketdatei in `external/msTools.Updater/` wurde entfernt.

- **Schnellbearbeitung im Kontoauszug:** `Strg`+`Pfeil hoch` bzw. `Strg`+`Pfeil runter` navigiert im Schnellbearbeitungsmodus in derselben Feldspalte zur vorherigen bzw. nächsten sichtbaren editierbaren Zeile.

- **Budgetbericht objektorientiert neu strukturiert:** Die Berechnungslogik des Budgetberichts wurde von einer prozeduralen `BudgetReportService`-Implementierung auf ein objektorientiertes Domänenmodell umgestellt (`Budgetbericht`, `MonthlyBudgetResult`, `MonthlyBudgetExpectationGroup`, `MonthlyBudgetExpectation`, `MonthlyBudgetExpectationPosting` in `FinanceManager.Domain.Budget.ReportCalculation`); `BudgetReportService` bleibt als schlanker Adapter bestehen.
  - Neue Zeilenreihenfolge im Detailbericht: Kategorie-/Zweckzeilen → Zwischensumme → Unbudgetiert → Zwischensumme → Kostenneutral → Endsumme.
  - Buchungen mit `GroupId` (Self-Kontakt, kostenneutrale Transfers) werden jetzt als eigene Zeilenart „Kostenneutral" ausgewiesen statt unter „Unbudgetiert".
  - Neue virtuelle Kategorie „Ohne Kategorie" für Budgetzwecke ohne zugeordnete Kategorie; wird ausgeblendet, wenn sie die einzige Kategoriezeile ist.
  - Mehrere Gesamtbudget-Erwartungen am selben Zweck/derselben Kategorie werden sequenziell nach `BudgetRule.StartDate` (aufsteigend), dann Erstellungsreihenfolge befüllt.
  - Neue DTOs: `BudgetReportEntry` (Detailzeile, `BudgetReportEntryRowKind`), `BudgetReportCumulativeEntry` (Intervall-Zusammenfassung), `MonthlyBudgetRealization` (Eingabe-DTO für Buchungsposten).
- **Self-update library moved to external release artifact:** `FinanceManager.Web` now references the vendored `msTools.Updater` `v0.2.0` release under `external/msTools.Updater/v0.2.0/` instead of the local `SoftwareSchmiede.AutoUpdate` project. The ZIP is kept with a SHA256 checksum and the extracted `msTools.Updater.dll` is copied locally for build and publish.

### Removed

- Removed the local `SoftwareSchmiede.AutoUpdate` and `SoftwareSchmiede.AutoUpdate.Tests` projects from the solution. Updater library tests belong to the external updater repository; this repository keeps only the FinanceManager integration tests.
- Removed obsolete `msTools.Updater` `v0.2.0` (under `external/msTools.Updater/v0.2.0/`) after successful migration to `v0.3.0`, which is now the only vendored version and referenced by `FinanceManager.Web.csproj`.

### Fixed

- **Hinweislink auf vorläufige Buchungen im Kontoauszug:** Der Link wird jetzt anwendungsrelativ erzeugt/normalisiert statt gegen die Domain-Wurzel und funktioniert dadurch hinter einem Reverse-Proxy mit `PathBase` (z. B. `/finance`) sowie weiterhin bei Root-Hosting; die fachliche Buchungs-/Stornierungslogik ist unverändert (Issue #702).
- **Ersatzzeichen (U+FFFD) in Quelldateien:** Ein früherer Encoding-Roundtrip hatte nicht-ASCII-Zeichen literal als U+FFFD-Ersatzzeichen in 37 Quelldateien hinterlassen (Umlaute in Kommentaren/Doku/Testdaten, `€` hinter Währungsbeträgen, `–`/`·`/`—` als Trennzeichen). Alle Vorkommen wurden kontextuell rekonstruiert; die Budget-Kachel zeigt wieder `€` und die Berichtsübersicht das Trennzeichen `·`. Neuer blockierender Pre-Commit-/Pre-Push-Check `.githooks/no-replacement-char-check.py` verhindert die Wiedereinführung (Issue #533).
- **ING-CSV-Kontoauszugimport:** Das neue ING-Exportlayout mit zusätzlicher Spalte `Referenz` (zwischen `Verwendungszweck` und `Saldo`) wird wieder importiert; ältere Exporte mit 9 Spalten bleiben über das bisherige Template lesbar.
- **Massenimport-Prüfdialog:** Nicht importierbare Dateien werden jetzt sichtbar mit ihrem Grund angezeigt (lokalisierte Meldung statt englischem Server-Text für unbekannte Dateitypen). Die Warnung „Die Aktion kann nicht rückgängig gemacht werden." erscheint nur noch, wenn mindestens eine Datei tatsächlich importiert wird.
- **Symbolbild-Upload auf der Wertpapierkategorie-Karte:** Die Auswahl einer Symbolbild-Datei gilt jetzt als ungespeicherte Änderung (Speichern/Zurücksetzen werden aktiv, Vorschau zeigt das Bild) und wird beim Speichern als Kategoriesymbol hochgeladen und zugeordnet — auch bei neu angelegten Kategorien, wo die Zuordnung bisher still fehlschlug (Issue #625).

---

### Known Issues

- **Bug:** `GetRelatedPostingsAsync` with `GroupId == Guid.Empty` returns all ungrouped postings instead of an empty result. Integration test `L21` is skipped as a workaround. This is a pre-existing issue unrelated to the reversal feature.
- **UX:** No confirmation dialog is shown before executing a reversal. The action is irreversible and currently triggers immediately on button click.
- **Tests:** 13 pre-existing test failures exist in the test suite. These failures are not caused by the reversal feature and were present before this branch was created.
- **Tests:** 3 `UpdateSetupPlaywrightTests` E2E tests fail (Admin/Update-Setup UI, timeouts and a strict-mode selector match). Pre-existing, unrelated to the Budgetbericht refactor.
- **Bug:** `BudgetReportEntry.BudgetedAmount` is a net amount per purpose; purposes with both an income and an expense rule active in the same month have the smaller side netted away, skewing `PlannedIncome`/`PlannedExpenseAbs`/`ExpectedExpenseAbs`. Pre-existing, out of scope for the Budgetbericht restructuring — tracked as follow-up.

---

[Unreleased]: https://github.com/Muesli84/FinanceManager/compare/main...140-buchung-rückgängig-machen

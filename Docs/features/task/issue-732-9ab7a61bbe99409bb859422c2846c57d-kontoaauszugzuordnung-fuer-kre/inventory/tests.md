# Tests und Testumgebung

## Ausgangszustand

- Zeitpunkt: 2026-12-21 18:54:49 +01:00 (Europe/Berlin).
- Branch: `task/issue-732-9ab7a61bbe99409bb859422c2846c57d-kontoaauszugzuordnung-fuer-kre`.
- Commit: `007cad7b33207cf18bd8bbc705eb885dcaaf378e`.
- Uncommittet: ausschließlich neue Lifecycle-Belege unter `Docs/features/task/`; kein Produktiv-/Testcode geändert.
- Windows 10.0.26300, win-x64, SDK 11.0.101, .NET/ASP.NET 11.0.1. `global.json` verlangt SDK 11.0.100 mit latestFeature und Microsoft.Testing.Platform.
- Quellen: `.github/workflows/pr-staging-ci.yml` Zeilen 175–195; `staging-ci.yml` 153–167; `Docs/development.md` und Projektdateien.

## Läufe (Arbeitsverzeichnis jeweils Repositoryroot)

| Lauf | Befehl | Exit | Bestanden / Fehler / übersprungen | Nachweis |
|---|---|---|---|---|
| Unit Sandbox | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- --filter-not-trait 'Category=OsInterface'` | 1 | unbekannt / unbekannt / unbekannt | `artifacts/issue-732/baseline/unit.log` |
| Integration Sandbox | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj` | 1 | unbekannt / unbekannt / unbekannt | `artifacts/issue-732/baseline/integration.log` |
| E2E Sandbox | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj` | 1 | unbekannt / unbekannt / unbekannt | `artifacts/issue-732/baseline/e2e.log` |
| Unit genehmigt eskaliert | wie Unit Sandbox | 0 | 3600 / 0 / 0 | `artifacts/issue-732/baseline/unit-escalated.log` |

Sandbox-Läufe scheiterten vor Teststart beim Restore: `Access to the path C:\Users\Martin\AppData\Roaming\NuGet\NuGet.Config is denied`. Dies ist ein Setupfehler, kein fehlgeschlagener Test und kein Nachweis bereits bestehender fachlicher Fehler. Die Eskalation für die Unit-Baseline wurde genehmigt. Integration/E2E wurden nicht zusätzlich eskaliert; deren funktionaler Ausgangszustand bleibt unbekannt. Rohlogs liegen auf Wunsch des Orchestrators im ignorierten artifacts-Verzeichnis, nicht versioniert unter Docs.

## Bestehende Tests

- `FinanceManager.Tests/ViewModels/StatementDraftEntryCardViewModelTests.cs`: DI/Moq-Hilfe `CreateLoadedEntryCardAsync`, `DummyLocalizer`, `FindLinkedAction` zur Ribbon-Auslösung. Vorhandene Tests fokussieren verknüpfte Informationen und Kontaktkandidaten; noch kein dokumentierter Reproduktionstest für Kreditkarten-Auswahl.
- `FinanceManager.Tests/Statements/StatementDraftSplitLinkTests.cs`: SQLite-InMemory mit `StubAccountService`, `StatementDraftService`, `PostingAggregateService`; `SetEntrySplitDraftAsync_ShouldLink_WhenChildHasCreditCardAccount`, `...ShouldThrow_WhenChildHasNonCardAccount`, `ValidateAsync_ShouldFail_WhenCreditCardDraftHasNoParent`, `BookAsync_ShouldFail_WhenCreditCardDraftBookedStandalone`, Uploadgruppenregeln und Parent-Buchungsdaten.
- `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs`: Split-Buchung und fehlende Kontakte, direkte Domain-Seeds über `AssignSplitDraft` möglich.
- `FinanceManager.Tests.Integration/ApiClient/ApiClientStatementDraftValidationTests.cs`: echte HTTP/DTO-Validierung via `TestWebApplicationFactory`; Userregistrierung und isolierte DB-Seeds. `ApiClientStatementDraftsTests.cs` ist weiterer vorhandener API-Einstieg.

## E2E-Infrastruktur

`FinanceManager.Tests.E2E/Tests/StatementDrafts/PreliminaryStatementDraftE2ETests.cs` zeigt Register/Login, `AuthGateway`, `TestUserSeeder`, `AccountsApiSeedHelper`, `BrowserApiHelper`, Navigation und Buchung. Weitere verwandte Flüsse: `StatementDraftContactAmbiguityPlaywrightTests` und QuickEdit-Tests.

`PlaywrightWebAppFixture` startet echte Web-DLL in Development, temporäre SQLite-DB, HTTP/HTTPS-Ports und isolierte Browserkontexte. `PlaywrightTestOptions` nutzt standardmäßig installiertes `msedge` headless; `PLAYWRIGHT_BROWSER_CHANNEL` überschreibt Kanal, `PLAYWRIGHT_ARTIFACTS=1` aktiviert Screenshots/HTML/Browserlog, `PLAYWRIGHT_TRACE=1` Trace. Browserinstallation und lokale Prozess-/Netzwerkfreigaben sind Laufzeitvoraussetzungen; ihre Funktionsfähigkeit wurde wegen des vorherigen Restorefehlers noch nicht nachgewiesen. `PLAYWRIGHT_HEADED=true` öffnet sichtbare Fenster und ist für automatisierte Läufe nicht nötig.

Passende gezielte Befehle nach Build: `dotnet test <Projekt.csproj> --no-build -- --filter-class '*StatementDraft*'`. CI verwendet für TRX zusätzlich `--report-xunit-trx --report-xunit-trx-filename <name>.trx`; bei .NET 11 sind MTP-Filter nach `--` erforderlich. Die konkrete neue Testklasse steht erst mit der Implementierung fest.


Genehmigter Unit-Lauf abgeschlossen: Exit 0, gesamt 3600, erfolgreich 3600, fehlgeschlagen 0, übersprungen 0; Dauer 56s 577ms. Session 82164 beendet. Keine fachlichen Testfehler in diesem ausgeführten Umfang nachgewiesen.

# Tests — Bestandsaufnahme

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-11-29, Nachmittag, W. Europe Standard Time (UTC+1)
- Branch und Commit-ID: `task/issue-626-f1b0d7306f804f03ac3507b36d0c09dd-kreditkartenkonto-dokumentiere`, Commit `3ca9e7b782392d7eaa6eca946e208127930bf9c1` (Basis: `staging`)
- Uncommittete Änderungen im getesteten Stand: nur die neuen, ungetrackten Inventur-Artefakte unter `Docs/features/task/issue-626-f1b0d7306f804f03ac3507b36d0c09dd-kreditkartenkonto-dokumentiere/` — keine Änderungen an Produktivcode, Tests oder Konfiguration
- Testumgebung und Runtime-/SDK-Versionen: Windows, aktives .NET SDK `11.0.100` (installiert: `10.0.404`, `11.0.100`); alle Testprojekte targeten `net10.0` (vgl. `bin\Debug\net10.0`-Ausgabepfade); lokaler Arbeitsstand, Debug-Build
- Ermittelte Testsuiten und Quellen der Testbefehle: Lösung enthält drei Testprojekte — `FinanceManager.Tests` (Unit-Tests), `FinanceManager.Tests.Integration` (Integrations-/API-Tests), `FinanceManager.Tests.E2E` (Playwright-End-to-End-Tests, startet eigenen Server + SQLite pro Fixture). Befehlsschema `dotnet test <Projekt>` jeweils aus dem Repository-Root; Build-Nachweis vorab via `dotnet build` (Log: [build-console.log](test-results/build-console.log), Warnungen NU1510, Build erfolgreich)

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit-Tests | `dotnet test FinanceManager.Tests --logger "trx;LogFileName=test-results-unit.trx"` | Repository-Root | 0 | 2728 | 0 | 0 | [Log](test-results/unit/console.log) / [TRX](test-results/unit/test-results-unit.trx) |
| Integrations-Tests | `dotnet test FinanceManager.Tests.Integration --logger "trx;LogFileName=test-results-integration.trx"` | Repository-Root | 0 | 183 | 0 | 0 | [Log](test-results/integration/console.log) / [TRX](test-results/integration/test-results-integration.trx) |
| E2E-Tests | `dotnet test FinanceManager.Tests.E2E --logger "trx;LogFileName=test-results-e2e.trx"` | Repository-Root | 0 | 225 | 0 | 0 | [Log](test-results/e2e/console.log) / [TRX](test-results/e2e/test-results-e2e.trx) |

### Nachgewiesene bestehende Testfehler

Keine — in allen drei Testläufen (Unit, Integration, E2E) wurden keine fehlgeschlagenen Tests nachgewiesen (0 fehlgeschlagen, 0 übersprungen).

### Testlücken und Ausführungsprobleme

- Alle drei projektweiten Testsuiten wurden ausgeführt; keine abgebrochenen, deaktivierten oder übersprungenen Tests bekannt.
- Hinweis zur Dauer: Der E2E-Lauf benötigte ~25 Minuten (Playwright, eigener Server + SQLite pro Fixture); der Integrationslauf ~10 Minuten.

## Testklassen (bereichsbezogen: Split-Mechanismus / `AccountType.CreditCard`)

### `StatementDraftSplitLinkTests`
Datei: `FinanceManager.Tests/Statements/StatementDraftSplitLinkTests.cs`

- `SetEntrySplitDraftAsync_ShouldLink_WhenUploadGroupIdDiffers` (Zeile 286) — Split-Verknüpfung gelingt bei unterschiedlicher `UploadGroupId`
- `SetEntrySplitDraftAsync_ShouldThrow_WhenUploadGroupIdSame` (Zeile 324) — gleiche `UploadGroupId` wird abgelehnt
- `SetEntrySplitDraftAsync_ShouldLink_WhenChildHasCreditCardAccount` (Zeile 358) — Kind-Entwurf mit `CreditCard`-Kontozuordnung darf verlinkt werden (Ausnahme)
- `SetEntrySplitDraftAsync_ShouldThrow_WhenChildHasNonCardAccount` (Zeile 401) — Kind-Entwurf mit Nicht-`CreditCard`-Konto wird abgelehnt
- Weitere Tests (Zeilen 102, 182, 254): Link/Validate/Book-Szenarien — `ValidateAsync` schlägt für `CreditCard`-Entwurf ohne Eltern-Link fehl (`CARD_REQUIRES_PARENT`), `BookAsync` verweigert das direkte Buchen eines Kind-Entwurfs

### `StatementDraftUploadGroupSplitTests`
Datei: `FinanceManager.Tests/Statements/StatementDraftUploadGroupSplitTests.cs`

- Tests zur Split-Gruppenbildung über gemeinsame `UploadGroupId` (mehrteilige Uploads): Buchung der Gruppe über die Eltern-Zeile, `SPLIT_AMOUNT_MISMATCH` bei Über- und Unterdeckung (3 Tests, Header-Kommentar Zeile 17)

### `StatementDraftBookingTests`
Datei: `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs` (Split-/Intermediär-Fälle ca. Zeilen 418–668)

- Buchung von Split-Strukturen inkl. `IsPaymentIntermediary`-Kontakten, Betrags-0-Posten der Eltern-Zeile und Eltern-Referenzen der Kind-Postings

### `StatementDraftsControllerTests`
Datei: `FinanceManager.Tests/Controllers/StatementDraftsControllerTests.cs`

- `GetEntryAsync_ShouldReturnSplitSumAcrossUploadGroup` (Aufrufkontext Zeile 165–207) — `SplitSum` aggregiert über die gesamte `UploadGroupId`-Gruppe

### `SavingsPlanAccountLinkServiceTests_SavingsOnly`
Datei: `FinanceManager.Tests/…` (SavingsPlan-Link-Tests)

- `AddLinkAsync_CreditCardAccount_ThrowsArgumentException` — serverseitiger Ausschluss von `CreditCard`-Konten von der Sparplan-Verknüpfung

### MCP-Tests (`FinanceManager.Tests/Mcp/`)

- `McpReadOnlyToolsTests` (Zeilen 579–643) — Validate-Tool-Findings `MCP_*` für Split/Kreditkarte
- `McpSuggestionToolsTests` (Zeilen 672, 820) — `requiresParentEntry`/Analyze-Flags
- `McpStatementWriteToolsTests` (Zeilen 537–1029) — `SetEntrySplitDraftAsync`-Aufrufe und Fehlerfälle über `fm_statement_draft_complete`/`edit`
- `McpFinalToolsAndDelegatesTests` (Zeilen 176–230) — `Err_StatementDraft_CardRequiresParent` beim Buchen

### `EnumCoverageTests`
Datei: `FinanceManager.Tests/…` (vollständige Enum-Memberliste; `AccountType` mit `Giro`/`Savings`/`CreditCard` bereits abgedeckt — Guard für neue Enum-Member laut `AGENT.md`)

### `BackupRestoreCoverageTests`
Datei: `FinanceManager.Tests/Infrastructure/BackupRestoreCoverageTests.cs` (Zeile 925: `SplitDraftId` im Backup-DTO-Kontext) — `SplitDraftId`/`UploadGroupId` sind backup-fähig und werden beim Restore gemappt (`SetupImportService.cs:894,1457`)

## Hilfsmethoden

Keine neuen nennenswerten Split-spezifischen Hilfsmethoden identifiziert — die Testklassen bauen Entwürfe/Einträge direkt über `StatementDraftService`-Aufrufe (`AddEntryAsync`, `SetEntryContactAsync`, `SetAccountAsync`, `SetEntrySplitDraftAsync`) und Domain-Konstruktoren auf.

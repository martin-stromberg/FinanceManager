# Tests – Bestandsaufnahme

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-14, Lauf begann ca. 22:35 Uhr und endete ca. 23:30 Uhr (UTC+01:00)
- Branch und Commit-ID: `task/issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post`, Commit `f3b477e5cb5138400ce5ec84728f976800c64c13` (entspricht dem Stand von `main`/`staging` zu diesem Zeitpunkt; auf dem Branch liegen keine Commits über diesem Stand)
- Uncommittete Änderungen im getesteten Stand: keine — zum Zeitpunkt des Testlaufs enthielt das Arbeitsverzeichnis nur die untracked-Dateien des Feature-Ordners `Docs/features/task-issue-584-…` (`requirement.md`, `todo.md`), keinerlei Codeänderungen
- Testumgebung und Runtime-/SDK-Versionen: .NET SDK `11.0.101`, Zielframework `net11.0`, Windows 11 (lokale Entwicklungsmaschine), xUnit v3 mit Microsoft.Testing.Platform
- Ermittelte Testsuiten und Quellen der Testbefehle: CI-Workflow `.github/workflows/pr-staging-ci.yml` (Zeilen 159–189) definiert drei dotnet-Test-Suiten: `FinanceManager.Tests` (Unit), `FinanceManager.Tests.Integration` (Integration, enthält u. a. `ApiClient/ApiClientPostingsReversalTests`), `FinanceManager.Tests.E2E` (Playwright). Der Baseline-Lauf fasste alle drei Suiten über die Solution zusammen. Hinweis: Die CI filtert bei Unit-Tests zusätzlich `--filter-not-trait "Category=OsInterface"`; der Baseline-Lauf lief ohne diesen Filter.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Baseline (alle Suiten) | `dotnet test FinanceManager.sln --nologo` | Repository-Wurzel | 2 | 3971 gesamt (Unit: 3423, Integration: 245, E2E: 303) | 5 gesamt (alle in E2E) | 0 | [dotnet-test-sln-baseline-console.log](test-results/dotnet-test-sln-baseline-console.log) |

Maschinenlesbare TRX-Reports wurden nicht erzeugt (kein `--report-xunit-trx`-Argument); Nachweis ist der vollständige Konsolen-Mitschnitt. Zusammenfassung im Log: `gesamt: 3976, fehlgeschlagen: 5, erfolgreich: 3971, übersprungen: 0`. Einzelergebnisse je Projekt: `FinanceManager.Tests.dll erfolgreich [+3423/x0/?0] (51s)`, `FinanceManager.Tests.Integration.dll erfolgreich [+245/x0/?0] (7m 27s)`, `FinanceManager.Tests.E2E.dll fehlerhaft mit 5 Fehler(n) [+303/x5/?0] (34m 57s)`.

### Nachgewiesene bestehende Testfehler

Alle 5 Fehlschläge liegen in der E2E-Suite (Playwright, Browser-Tests) und stehen in keinem fachlichen Zusammenhang mit dem Storno-/Posting-Bereich dieser Anforderung:

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|-----------------------|------------------|---------------------------|-------------------|
| `FinanceManager.Tests.E2E.ListTableLayoutPlaywrightTests.AccountsList_DesktopViewports_NoTableHorizontalOverflow` | `FinanceManager.Tests.E2E/Tests/Lists/ListTableLayoutPlaywrightTests.cs:43` | `Assert.False() Failure` — "no .generic-list-table-wrap element found" | Baseline, Konsolen-Log |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_ExistingRow_InputWithoutBlurSurvivesExpiry` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs:110` | `System.TimeoutException`: No server API request for `/api/statement-drafts/…/entries/batch-update` nach Sequenz 122 (3m 29s Laufzeit) | Baseline, Konsolen-Log |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_SaveAndReopen_PreservesLiveInputValues(newRow: False)` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs:110` | `System.TimeoutException` wie oben (Sequenz 168) | Baseline, Konsolen-Log |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_SaveAndReopen_PreservesLiveInputValues(newRow: True)` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs:110` | `System.TimeoutException` wie oben (Sequenz 212) | Baseline, Konsolen-Log |
| `FinanceManager.Tests.E2E.QuickEditSessionExpiryPlaywrightTests.QuickEdit_NewPlaceholderRow_InputWithoutBlurSurvivesExpiry` | `FinanceManager.Tests.E2E/Tests/StatementDrafts/QuickEditSessionExpiryPlaywrightTests.cs:110` | `System.TimeoutException` wie oben (Sequenz 354, 3m 28s Laufzeit) | Baseline, Konsolen-Log |

Für die Unit- und Integrationssuite wurden **keine** Testfehler nachgewiesen (3423/3423 bzw. 245/245 erfolgreich) — insbesondere laufen alle bestehenden `PostingReversalServiceTests` und `ApiClientPostingsReversalTests` grün.

### Testlücken und Ausführungsprobleme

- **Fachliche Testlücke (Kern des Issues):** Kein bestehender Test legt Postings in produktionsnahem Shape an (Security-/Contact-/SavingsPlan-Posting **ohne** `AccountId`). Alle Security-/Contact-/SavingsPlan-Postings in `PostingReversalServiceTests` werden mit `account.Id` im ersten Konstruktorargument erzeugt — ein Shape, den der Produktivcode (`StatementDraftService`, `SavingsPlanService`) so niemals erzeugt. Der Fehlerpfad wird allein von `CanReverseAsync_ShouldThrow_WhenPostingHasNoAccount` (L17) abgedeckt, der das aktuelle Fehlverhalten sogar als erwartetes Verhalten zementiert.
- **Kontraproduktiv dokumentiertes Statusmapping:** Der Integrationstest `ReversePosting_ShouldReturn400_WhenUserIsNotOwner` erwartet explizit HTTP 400 bei Fremd-Besitz — laut Anforderung/Issue ist dort 403 dokumentiert und erwartet. Dieser Test wird bei der Korrektur zwangsläufig angepasst werden müssen.
- E2E-Suite: 5 Fehlschläge (siehe oben); es sind keine Skip-/Deaktivierungsmarker im Konsolen-Log erkennbar, 0 übersprungene Tests. Keine Build- oder Infrastrukturfehler.
- Die Node-basierten Skript-Tests (`npm run test:release-version` für `scripts/*.test.mjs` u. a.) wurden im Baseline-Lauf nicht ausgeführt — sie sind nicht Teil der .NET-Testbefehle der CI-Testjobs im engeren Sinne; Ausführungsstand unbekannt.
- Es existieren E2E-Test-Artefakte unter `TestResults/E2E/` (Session-API-Logs der Playwright-Läufe), die nicht in die Inventory kopiert wurden; sie enthalten keine geheimen Daten, liegen aber unverändert im Arbeitsverzeichnis.

## Testklassen

### `PostingReversalServiceTests`
Datei: `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs` (988 Zeilen, xUnit, EF Core InMemory pro Test frisch)

- `ReversePostingAsync_ShouldCreateReversalPosting_WhenCalledByOwner` — Happy Path: Reversal mit negiertem Betrag, `REVERSAL:`-Präfix, `ReversalForPostingId`, Markierung des Originals
- `ReversePostingAsync_ShouldReverseEntireGroup_WhenPostingBelongsToGroup` — All-or-nothing über die `GroupId`
- `ReversePostingAsync_ShouldThrow_WhenPostingAlreadyReversed` — Doppelstorno-Schutz
- `ReversePostingAsync_ShouldThrow_WhenUserIsNotOwner` — Fremd-Besitz → `InvalidOperationException` (kein `UnauthorizedAccessException`!)
- `ReversePostingAsync_ShouldThrow_WhenPostingIsReversal` — Storno eines Stornos verboten
- `ReversePostingAsync_ShouldThrow_WhenGroupIsPartiallyReversed` — teilstornierte Gruppe
- `ReversePostingAsync_ShouldThrow_WhenPostingNotFound` — nicht gefunden
- `CanReverseAsync_ShouldReturnValid_WhenOwnerAndReversible` — positive Validierung
- `CanReverseAsync_ShouldReturnInvalid_WhenPostingNotFound` / `_WhenUserIsNotOwner` / `_WhenAlreadyReversed` / `_WhenPostingIsReversal` / `_WhenGroupIsPartiallyReversed` (L07–L11) — negative Validierungspfade als DTO
- `CanReverseAsync_ShouldThrow_WhenPostingHasNoAccount` (L17) — **dokumentiert das aktuelle Fehlverhalten als Erwartung**: Posting ohne `AccountId` (mit Contact-Referenz) wirft `InvalidOperationException` mit "account" in der Nachricht. Genau dieser Test kollidiert mit der Anforderung.
- `ReversePostingAsync_ShouldCreateReversalWithNegatedAmount` (L12), `_ShouldMarkOriginalPostingAsReversed` (L13), `_ShouldSetReversalForPostingId_OnReversalPosting`, `_ShouldCreateStatementDraft`, `_StatementDraftEntry_ShouldMirrorOriginalPosting`, `_ShouldReturnReversedPostingIds_InResult`
- `ReversePostingAsync_ShouldAssignSharedGroupId_ToAllReversalPostings` (L18), `_ShouldBookReversalIntoSameAccount`, `_ShouldReverseExactlyOnePosting_WhenPostingHasNoGroup`
- `GetRelatedPostingsAsync_ShouldReturnGroupMembers_ExcludingQueriedPosting`, `_ShouldReturnEmpty_WhenPostingHasGroupIdEmpty`
- `ReversePostingAsync_StatementDraftEntry_ShouldAssignContact_FromContactPosting` — **Achtung: legt das Contact-Posting testweise mit `account.Id` an** (`PostingKind.Contact, account.Id, contactId, …`), nicht produktionsnah
- `PostingReversal_DerivedContact_IsAutomatic` — dto. Kontakt-Ableitung
- `ReversePostingAsync_StatementDraftEntry_ShouldAssignSavingsPlan_FromSavingsPlanPosting` — SavingsPlan-Posting ebenfalls mit `account.Id` angelegt
- `ReversePostingAsync_StatementDraftEntry_ShouldAssignSecurity_WithFeesAndTaxes` — Security-/Fee-/Tax-Postings **alle mit `account.Id` im Konstruktor** (`PostingKind.Security, account.Id, null, null, securityId, …`) — deckt den Issue-Fehler nicht ab
- `ReversePostingAsync_ShouldInvalidatePortfolioCache_WhenReversalIncludesSecurityPosting` / `_ShouldNotInvalidatePortfolioCache_WhenReversalHasNoSecurityPosting` / `_ShouldNotThrow_WhenPortfolioCacheServiceIsNull` — Cache-Verhalten

### `ApiClientPostingsReversalTests`
Datei: `FinanceManager.Tests.Integration/ApiClient/ApiClientPostingsReversalTests.cs` (WebApplicationFactory, voller HTTP-Stack, alle Tests im Baseline-Lauf grün)

- `ReversePosting_ShouldReturn200_WithReversalResult_ForOwner` — End-to-End über echten Statement-Import (ING-CSV) mit Bank-Posting
- `ReversePosting_ShouldReturn409_WhenAlreadyReversed` — Konflikt-Status
- `ReversePosting_ShouldReturn400_WhenUserIsNotOwner` — **erwartet 400 statt dokumentiertem 403** (konträr zur Anforderung)
- `ReversePosting_ShouldReturn400_WhenPostingNotFound` — nicht gefunden → 400
- `ValidateReversal_ShouldReturn200WithIsValidTrue_ForReversiblePosting` — Validierungs-Endpunkt positiv
- `ReversePosting_ShouldReturn401_WhenNotAuthenticated` — unauthentifiziert → 401
- Es existiert **kein** Integrationstest, der Security-Postings ohne `AccountId` über die Buchungs-Pipeline erzeugt und storniert (Testlücke).

### MCP-Tests (Kontext)
- `FinanceManager.Tests/Mcp/McpFinalToolsAndDelegatesTests.cs` — u. a. `fm_posting_reverse`-Dispatch (Zeilen 338–400)
- `FinanceManager.Tests/Mcp/McpApprovalServiceTests.cs`, `McpApprovalDispatcherTests.cs`, `McpApprovalResourceTests.cs` — Approval-Queue-Verhalten
- Diese testen den MCP-Pfad mit Standard-Account-Postings; kein kontoloses Shape.

## Hilfsmethoden

### `PostingReversalServiceTests` (lokal)
- `CreateContext()` — frische InMemory-`AppDbContext`-Instanz pro Test (ignoriert `TransactionIgnoredWarning`; d. h. Transaktionen werden im Test nicht real ausgeführt — der Rollback-Pfad ist damit nur eingeschränkt testbar)
- `CreateService(context, aggregateService?, portfolioCache?)` — Service mit `Mock.Of<IPostingAggregateService>()` und `NullLogger`
- `CreateAccount(ownerId)` — Test-`Account` (Giro)
- `CreatePosting(accountId, amount, subject)` — Bank-Posting **mit** `AccountId` und eigener `GroupId`

### `TestAssert`
Datei: `FinanceManager.Tests/TestHelpers/TestAssert.cs`
- `WithContext`/`WithContextAsync`/`WithContext<T>` — Assertion mit Kontextanreicherung
- `GreaterThan`/`GreaterThanOrEqualTo`/`LessThan`/`LessThanOrEqualTo` — Vergleichsasserts
- `ContainsWildcardMatch` — Wildcard-Matching auf Fehlerlisten (in den CanReverse-Tests genutzt)

### `TestWebApplicationFactory`
Datei: `FinanceManager.Tests.Integration/TestWebApplicationFactory.cs`
- `WebApplicationFactory<Program>` für vollständige HTTP-Integrationstests (InMemory-SQLite/Auth-Bootstrap); `ApiClientPostingsReversalTests` erzeugt darüber typisierte `ApiClient`-Instanzen plus rohe `HttpClient`s für Statuscode-Prüfungen.

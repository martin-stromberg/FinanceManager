# Tests – Bestand und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-12, Testversuche um ca. 20:34 Uhr +0100 (CET)
- Branch und Commit-ID: `task/issue-682-b992db9af18a455196da51c3d1443398-feat-kontierung-bei-mehrdeutig`, HEAD `f17b67a0c4bccaf81b47fb24ba452757444796c5` („fix: interne API-Aufrufe hinter Reverse-Proxys direkt adressieren (#681)")
- Uncommittete Änderungen im getesteten Stand: keine geänderten getrackten Dateien; untracked ist ausschließlich der Lifecycle-Arbeitsordner `Docs/features/task/issue-682-.../` mit Anforderungs- und Inventory-Artefakten. Produktiv- und Testcode sind unverändert.
- Testumgebung: Windows, Repository-Root `D:\Repositories\softwareschmiede\b992db9a-f18a-4551-96da-51c3d1443398`.
- .NET-Auflösung: `global.json` fordert SDK `10.0.100` mit `"rollForward": "latestFeature"` und `"allowPrerelease": false` sowie Microsoft.Testing.Platform als Testrunner. Installiert ist nur `11.0.101 [C:\Program Files\dotnet\sdk]`. `latestFeature` rollt nicht über die Major-Grenze von 10 auf 11; daher bricht bereits die SDK-Auflösung ab.
- Quelle der Testbefehle: `.github/workflows/staging-ci.yml`, Build-Schritt Zeilen 136-141 und Testschritte Zeilen 143-159. Die CI definiert drei Suiten: `FinanceManager.Tests` (Unit, mit `--filter-not-trait "Category=OsInterface"`), `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E` (Playwright).

### Infrastrukturblocker

Alle drei Standard-Testläufe wurden mit den CI-äquivalenten `dotnet test`-Kommandos gestartet. Kein Lauf erreichte Build oder Testausführung; jeder endete mit Exit-Code 155:

```text
A compatible .NET SDK was not found.
Requested SDK version: 10.0.100
Installed SDKs:
11.0.101 [C:\Program Files\dotnet\sdk]
```

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory <inventory>/test-results -- --filter-not-trait "Category=OsInterface" --report-xunit-trx --report-xunit-trx-filename baseline-unit-tests.trx` | Repo-Root | 155 | — | — | — | [unit-test.log](test-results/unit-test.log) |
| Integration | `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug --results-directory <inventory>/test-results -- --report-xunit-trx --report-xunit-trx-filename baseline-integration-tests.trx` | Repo-Root | 155 | — | — | — | [integration-test.log](test-results/integration-test.log) |
| E2E | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory <inventory>/test-results -- --report-xunit-trx --report-xunit-trx-filename baseline-e2e-tests.trx` | Repo-Root | 155 | — | — | — | [e2e-test.log](test-results/e2e-test.log) |

Es liegen keine TRX-Dateien und keine Pass/Fail-Zähler vor, weil der Fehler vor der Projektverarbeitung auftritt. Das ist ein reines Umgebungs-/Infrastrukturproblem, kein nachgewiesener fachlicher Testfehler. Eine Baseline kann erst nach Installation eines kompatiblen .NET-10-SDKs oder einer bewussten `global.json`-Anpassung außerhalb dieser Bestandsaufnahme ermittelt werden.

## Direkt relevante Unit-Tests

### `StatementDraftClassificationTests`
Datei: `FinanceManager.Tests/Statements/StatementDraftClassificationTests.cs` (553 Zeilen)

Testaufbau:

- SQLite In-Memory (`SqliteConnection("DataSource=:memory:")`) plus `AppDbContext.EnsureCreated()` (Zeilen 44-52).
- Owner und Self-Kontakt „Ich" werden immer angelegt (Zeilen 53-59).
- `StubKnownContactCatalog` steuert Known-Contact-Matches ohne Datei (Zeilen 22-35).
- `AddContact` legt optional mehrere Alias-Patterns an (Zeilen 93-104) — gut geeignet, um künftig kollidierende Alias-Muster zu testen.

Relevante vorhandene Tests:

| Test | Zeile | Abgedecktes Ist-Verhalten |
|------|-------|---------------------------|
| `Entry_ContactAssigned_NotBankOrSelf` | 248 | Einzelner normaler Kontakt-Treffer wird zugeordnet. |
| `Entry_BankContact_MatchesAccountBankContact` | 271 | Treffer des eigenen Bankkontakts bleibt Bankkontakt. |
| `Entry_NoRecipientName_BankContactAssigned_IfRecognized` | 294 | Empty-Recipient-Bank-Fallback. |
| `Entry_BankContact_NotMatchingAccountBankContact_SelfContactAssigned` | 317 | Fremdbank wird auf Self umgebogen und kostenneutral gesetzt. |
| `Entry_PaymentIntermediary_ContactFoundBySubject` | 343 | Payment-Intermediary-Zweitphase über Alias im Subject. |
| `Entry_PaymentIntermediary_ContactNotFoundBySubject` | 368 | Fallback auf den Intermediary selbst. |
| `Entry_KnownContact_IsCreatedAndAssigned_WhenNoExistingContactMatches` | 393 | Auto-Create aus Known-Contact-Katalog inklusive Aliasen. |
| `Entry_KnownContact_IsIgnored_WhenUserSettingDisabled` | 420 | User-Opt-out verhindert Auto-Create. |
| `Entry_ExistingContact_HasPriorityOverKnownContactCatalog` | 446 | Existierender Alias-Treffer hat Vorrang vor Katalog-Neuanlage. |
| `Entry_PostingType_*` | 469-538 | Posting-Type-Regeln und Sign-Fallback, indirekt relevant wegen gemeinsamer Reklassifikation. |

Diese Tests decken ausschließlich Eindeutigkeits-/Happy-Path-Szenarien und Sonderregeln ab. Sie assertieren nicht, dass bei mehreren distinkten Treffern keine automatische Kontierung erfolgt.

### `StatementDraftSecurityClassificationTests`
Datei: `FinanceManager.Tests/Statements/StatementDraftSecurityClassificationTests.cs`

Sicherheitstest-Kontext zur Klassifikationspipeline. Relevant, weil Kontaktbelegung und Bankkontakt beeinflussen, ob Security-Matching ausgeführt wird. Nicht direkt ein Kontakt-Mehrdeutigkeitstest.

### Weitere Statement-Draft-Service-Tests

Dateien unter `FinanceManager.Tests/Statements/`:

- `StatementDraftBookingTests.cs` — Buchung und Buchungsvorbedingungen.
- `StatementDraftSplitLinkTests.cs` — Split-Verknüpfungen.
- `StatementDraftUploadGroupSplitTests.cs` — Upload-Gruppen/Split-Drafts.
- `StatementDraftServiceTests.cs`, `StatementDraftPersistenceTests.cs`, `StatementDraftLinkingTests.cs`, `StatementDraftSavingsPlanLinkedAccountTests.cs`, `StatementDraftImportSplitTests.cs` — Service-/Persistenzverhalten.

Diese Tests können indirekt betroffen sein, wenn Einträge nach automatischer Klassifikation künftig seltener `Accounted` sind. Sie enthalten jedoch keine gezielte Kandidaten- oder Mehrdeutigkeitsabsicherung.

### `KnownContactCatalogTests`
Datei: `FinanceManager.Tests/Contacts/KnownContactCatalogTests.cs`

| Test | Zeile | Bedeutung |
|------|-------|-----------|
| `FindMatchAsync_LoadsJsonStringEnumAndMatchesAlias` | 15 | Katalog-Matching inklusive Alias und Enum-Deserialisierung. |
| `FindMatchAsync_ReturnsNull_WhenMultipleDefinitionsMatch` | 49 | Belegt das bereits vorhandene Mehrdeutigkeitsverhalten des Known-Contact-Katalogs. |

Dieser zweite Test ist das beste fachliche Muster für die neue Kontakt-Mehrdeutigkeit, betrifft aber nur den externen Katalog, nicht die Benutzer-Kontakte.

## MCP-Tests

### `McpSuggestionToolsTests`
Datei: `FinanceManager.Tests/Mcp/McpSuggestionToolsTests.cs`

Relevante Tests:

| Test | Zeile | Bedeutung |
|------|-------|-----------|
| `DraftAnalyze_SuggestsContactViaAlias_WithoutPersisting` | 542 | Kernabsicherung der heutigen MCP-First-Match-Replik und der EP-04-Invariante, dass `ClassifyAsync`/Persistenz nicht aufgerufen werden. |
| `DraftAnalyze_AlreadyBookedEntry_ReportsFlag_WithoutSuggestions` | 611 | Already-booked-Skip. |
| `DraftAnalyze_RecordFilteredDraft_IsInvisible` | 641 | Record-Scope-Sichtbarkeit. |
| `ContactsSuggest_ResolutionMode_ResolvesViaAlias_AndWrapsUntrusted` | 201 | Alias-Auflösung im Contacts-Suggest-Tool. |
| `ContactsSuggest_ResolutionMode_KnownCatalogYieldsNewContactSuggestion` | 227 | Known-Catalog-Vorschlag. |

`DraftAnalyze_SuggestsContactViaAlias_WithoutPersisting` ist besonders kritisch: Er erwartet heute genau einen vorgeschlagenen Kontakt. Bei Kandidatenlogik muss entschieden werden, ob MCP bei Mehrdeutigkeit keinen Kontaktvorschlag, eine Kandidatenliste oder einen anderen `matchBasis` liefert; in jedem Fall muss die read-only-Replik zur Pipeline passen.

## ViewModel-/Component-Tests

### `StatementDraftEntryCardViewModelTests`
Datei: `FinanceManager.Tests/ViewModels/StatementDraftEntryCardViewModelTests.cs` (294 Zeilen)

Vorhandene Tests:

| Test | Zeile | Bedeutung |
|------|-------|-----------|
| `OpenContact_UsesEffectiveId_FromPendingLookup` | 126 | Ungespeicherte Lookup-Auswahl schlägt persistierte ContactId für Ribbon-Navigation. |
| `OpenSavingsPlan_UsesEffectiveId_FromPendingLookup` | 153 | Analog für Sparplan. |
| `OpenSecurity_UsesEffectiveId_FromPendingLookup` | 212 | Analog für Security. |
| `LinkedActions_Disabled_WhenNoEffectiveValue` | 270 | Disabled-Zustand ohne Verknüpfung. |
| `LinkedActions_Enabled_WithPersistedLinks` | 283 | Enabled-Zustand mit persistierten Verknüpfungen. |

Der Testaufbau mockt `StatementDrafts_GetEntryAsync` und erzeugt `StatementDraftEntryDetailDto` positional (Zeilen 74-85). Eine DTO-Erweiterung ohne Default-/init-only-Kompatibilität würde diese Tests und weitere Konstruktionen (`CardPageBackNavigationTests`, `StatementDraftCardViewModelTests`) brechen.

Es gibt **keinen** Test, der `QueryLookupAsync` für das Kontakt-Feld der Entry-Card aufruft oder das Empty-Query-Verhalten prüft.

### `StatementDraftCardViewModelTests` und Listen-ViewModel-Tests

Dateien:

- `FinanceManager.Tests/ViewModels/StatementDraftCardViewModelTests.cs`
- `FinanceManager.Tests/ViewModels/StatementDraftEntriesListStatusTextTests.cs`
- `FinanceManager.Tests/ViewModels/StatementDraftEntriesListViewModelTests.cs`
- `FinanceManager.Tests/ViewModels/StatementDraftsViewModelTests.cs`

Sie decken Entwurfskarte, Quick-Edit/Listen und Statusdarstellung ab. Für diese Anforderung relevant, falls Mehrdeutigkeit zusätzlich außerhalb der Detailkarte sichtbar werden sollte (offene Frage 9). Für den MVP-Scope „Detailkarten-Lookup" sind sie nur indirekt betroffen.

### `CardPageTests` und weitere bUnit-Tests

`FinanceManager.Tests/Components/CardPageTests.cs` testet die generische CardPage anhand von Contacts: Edit/Save, Attachments-Overlay und vollständige Feldanzeige. Es existiert kein Lookup-Fokus-/Empty-Query-Test. `CardPageBackNavigationTests` mockt `StatementDrafts_GetEntryAsync` und ist daher bei DTO-Vertragsänderungen relevant.

## Integrationstests

### `ApiClientStatementDraftsTests`
Datei: `FinanceManager.Tests.Integration/ApiClient/ApiClientStatementDraftsTests.cs`

Vorhandene Tests:

| Test | Zeile | Bedeutung |
|------|-------|-----------|
| `StatementDrafts_ProcessMassImport_ShouldSupportAnalysisAndConfirmationFlow` | 48 | Massenimportfluss. |
| `StatementDrafts_Flow_Upload_List_Get_SetAccount_AddEntry_Validate_Book_DeleteAll` | 112 | End-to-end-Servicefluss inklusive `SetAccount` und `AddEntry` — beides Reklassifikationspfade. |
| `StatementDrafts_Upload_And_DeleteAll_Works` | 236 | Upload/Löschen. |
| `StatementDrafts_Book*` / `StatementDrafts_BookEntry*` | 291-673 | Buchung und Budget-Impact. |
| `StatementDrafts_ExportCsv/Xlsx/Export404` | 737-791 | Export und Fremdzugriff. |

Diese Tests verwenden `TestWebApplicationFactory` mit SQLite In-Memory und bootstrapptem Admin. Es gibt keinen Integrationstest, der das Entry-Detail-GET auf kontaktbezogene Zusatzdaten prüft. Ein künftiger Kandidaten-Transport im `StatementDraftEntryDetailDto` sollte hier minimal als Deserialisierungs-/Payload-Test abgesichert werden.

## E2E-Tests

Relevante Playwright-Suiten:

| Datei / Bereich | Relevante Tests / Nutzung |
|-----------------|---------------------------|
| `FinanceManager.Tests.E2E/Tests/Accounts/AccountPostingRulesPlaywrightTests.cs` | `ClassifiedEntry_CardShowsRuleBasedPostingType` (241), `ManualPostingTypeChange_PersistsAfterReclassify` (290), `BookDraft_TransfersPostingTypeToPosting` (344), `EntryWithoutRules_ShowsSignBasedPostingType` (451). Nutzt `classify` und `classify-entry` sowie den Kontakt-Endpunkt beim Buchen. |
| `FinanceManager.Tests.E2E/Tests/Navigation/LinkedActionsEffectiveValuePlaywrightTests.cs` | `StatementDraftEntryCard_OpenContact_UsesUnsavedContact` (105): füllt das Kontakt-Lookup per `FillAsync` und wählt `.lookup-item` (Hilfsmethode Zeilen 147-166). Testet getippte Suche, nicht Empty-Query-Fokus. |
| `FinanceManager.Tests.E2E/Tests/Navigation/ListNavigationPlaywrightTests.cs` | `CreateContact_FromStatementEntryPage_ShouldAssignContactDirectly` (176): Kontaktneuanlage aus dem Entry-Lookup. Muss vom Empty-Query-Kandidatenfall unbeeinflusst bleiben. |
| `FinanceManager.Tests.E2E/Tests/Import/*` | Sparkasse CSV/MT940/CAMT-ZIP, Collection-Account, Home-Mass-Import: nutzen Import, Klassifikation, Kontakt-Endpunkte und Buchen als Happy Paths. |
| `FinanceManager.Tests.E2E/Tests/StatementDrafts/*` | Preliminary drafts und Statusspalte; prüfen Statusdarstellung offener/kontierter Entries. |

Die E2E-Landschaft enthält keinen Test, der das Kontakt-Lookup ohne Eingabe nur fokussiert und die angezeigte Liste assertiert. Für die Anforderung wäre ein neuer Browser-Test sinnvoll: Mehrdeutig seeden → Entry-Card öffnen → Kontaktinput fokussieren → genau die Kandidaten statt der generischen ersten Kontaktliste erwarten → tippen → normale Freitextsuche.

## Benannte Testlücken für diese Anforderung

1. **Zwei Contains-Namens-Treffer:** z. B. Kontakte `Otto` und `Otto.de` bzw. das im Issue genannte Otto.de/Westlotto-Muster; erwartet künftig keine automatische Kontaktzuordnung.
2. **Kollidierende Alias-Patterns:** zwei Kontakte mit unterschiedlichen, aber auf denselben Buchungstext passenden Wildcards.
3. **Name-plus-Alias desselben Kontakts:** derselbe Kontakt darf nur einmal als Kandidat zählen und soll bei sonst keinem weiteren Treffer eindeutig bleiben.
4. **Name-plus-Alias unterschiedlicher Kontakte:** abhängig von offener Frage 1, ob Stufen priorisiert bleiben oder gemeinsam Mehrdeutigkeit erzeugen.
5. **Payment-Intermediary-Mehrdeutigkeit:** getrennte Klärung für Recipient- und Subject-Matches (offene Frage 2).
6. **Bank-Fallback:** leerer Recipient darf nicht fälschlich als Mehrdeutigkeit behandelt werden, wenn gar keine Namen-/Alias-Kandidaten existieren.
7. **Detail-DTO/Endpoint:** Kandidaten werden beim Entry-Detail-GET transportiert bzw. ein separater Endpunkt liefert sie.
8. **Empty-Query-Lookup:** Fokus zeigt Kandidaten; getippter Text verwendet weiterhin die generische Freitextsuche.
9. **Fallback ohne Kandidaten:** generische alphabetische Kontaktliste bleibt unverändert.
10. **Reklassifikation manuell gesetzter Kontakte:** aktuell unscharfes Verhalten; Test hängt von offener Frage 6 ab.
11. **MCP-Parität:** Mehrdeutigkeit darf nicht als einzelner hochkonfidenter Kontaktvorschlag ausgegeben werden; Pipeline und Analyzer müssen gleich entscheiden.
12. **Backup/Restore:** nur falls Kandidaten persistiert werden; dann Default-/Altbackup-Tests nach AGENT.md.

## Hilfsmethoden und wiederverwendbare Testmuster

### `StatementDraftClassificationTests`

- `Create(...)` — vollständiger Service-Testaufbau mit SQLite In-Memory.
- `AddBankAccountAsync(db, bankContact?)` — Konto mit eigenem oder übergebenem Bankkontakt.
- `CreateStatementDraftAsync(db, account, callback)` — Draft mit Entries erzeugen.
- `AddContact(db, owner, name, ..., params string[] aliasNames)` — Kontakt plus beliebig viele Alias-Patterns; ideal für Kandidaten-/Kollisionstests.

### `StatementDraftEntryCardViewModelTests`

- `Entry(...)` — parametrisierbares `StatementDraftEntryDto`.
- `CreateLoadedEntryCardAsync(...)` — mockt `StatementDrafts_GetEntryAsync` und lädt das ViewModel.
- `CardFieldOf(vm, "Card_Caption_StatementDrafts_Contact")` — direkter Zugriff auf das Kontakt-`CardField`; kann für `QueryLookupAsync`-Tests wiederverwendet werden.
- `DummyLocalizer`/`DummyGenericLocalizer` — schlüsseltransparente Lokalisierung.

### Playwright-Hilfen

- `BrowserApiHelper` — POST/GET über Browser-Fetch mit Antiforgery-Kontext; wird in den Import- und Draft-E2E-Tests für API-Seeding genutzt.
- `SelectInLookupRowAsync` in `LinkedActionsEffectiveValuePlaywrightTests.cs:147-166` — zeigt den stabilen Zugriff auf `input.card-input` und `.lookup-item`; für einen neuen Focus-Test müsste statt `FillAsync` ein `FocusAsync`/Klick ohne Eingabe ergänzt werden.

## Erwartete Testauswirkungen der Umsetzung

- Bestehende Eindeutigkeits- und Sonderfalltests in `StatementDraftClassificationTests` sollten unverändert grün bleiben, weil genau ein distinkter Kandidat weiter automatisch kontiert wird.
- E2E-/Integrationstests, die implizit auf automatischer Kontaktbelegung beruhen, können bei zufällig mehrdeutigen Seed-Daten empfindlich werden; sie müssen dann eindeutigere Kontaktnamen verwenden oder den Kontakt explizit setzen.
- Wenn die Kandidatenanzeige im Detail-DTO erweitert wird, müssen alle positionalen `new StatementDraftEntryDetailDto(...)`-Testkonstruktionen weiter kompilieren; das ist ein früher Compile-Schutz für die gewählte DTO-Form.
- Wegen des SDK-Blockers kann auf diesem Rechner vor der Implementierung keine grüne Baseline nachgewiesen werden. Der Implementierungsauftrag muss die Teststrategie daher entweder auf einer angepassten Umgebung ausführen oder den Blocker erneut explizit dokumentieren.

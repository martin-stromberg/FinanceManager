# Test-Ergebnisse

## Ergebnis

**Status:** Keine Fehler

Volltestlauf nach Iteration 3 (Änderungen: `AccountUpdateRequest.Type` → `AccountType?`, `ConfirmationRequest.MessageArgs`, Kennzahlen-Infobox mit `MainValueLabel` + `decimal?`-Leerzuständen, „Bild hochladen" als `<button>` mit transparentem `InputFile`-Overlay, Sicherheitsabfrage-Texte mit Typnamen-Platzhaltern, Test-Seed-Flakiness behoben). Alle Suiten sind gegen den aktuellen Working-Tree-Stand gelaufen: Solution-Build 0 Fehler (4 vorhandene NU1510-Warnungen), Unit 2.790/2.790, Integration 202/202, E2E komplett 247/247. Die `s620-*`-Abnahme-Screenshots wurden mit dem geänderten Markup/den geänderten Texten neu erzeugt und einzeln sichtgeprüft — keine Defekte.

## Fehlgeschlagene Tests

Keine.

## E2E-Abdeckung

Alle 8 Pflichtszenarien aus `plan.md` existieren in `AccountCardUxPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Accounts/AccountCardUxPlaywrightTests.cs`) und wurden im Vollauf der E2E-Suite gegen die real gestartete Anwendung (Kestrel-Prozess + SQLite) ausgeführt. Zusätzlicher gezielter Vorlauf der fünf betroffenen Account-/Card-Klassen: 21/21 bestanden (`test-results/test-results-e2e-targeted.trx`).

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Angereicherte Kontodetailseite (Panel-Rows, Icons, Infoboxen, Multi-Chart mit Legende/Jahressummen) | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` | Bestanden |
| Typwechsel Giro→CreditCard: Sicherheitsabfrage → Bestätigen → persistiert | `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists` | Bestanden |
| Typwechsel Giro→CreditCard: Abbrechen → kein Update | `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToCreditCard_Cancel_SkipsSave` | Bestanden |
| Typwechsel Giro→Savings: keine Abfrage, direkte Persistenz | `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToSavings_NoConfirmation` | Bestanden |
| Symbol-Kontextmenü: „Standardbild wählen" → Picker → Katalog-GUID | `AccountCardUxPlaywrightTests.AccountCard_StandardSymbol_AssignsCatalogId` | Bestanden |
| Symbol-Kontextmenü: „Anzeigen" (Preview-Overlay) + „Bild hochladen" | `AccountCardUxPlaywrightTests.AccountCard_SymbolMenu_ViewAndUpload` | Bestanden |
| Neuanlage: keine Infoboxen, Speichern mit gewähltem Typ | `AccountCardUxPlaywrightTests.AccountCard_New_NoInfoBoxes_SavesType` | Bestanden |
| Konto ohne Buchungsdaten: definierte Leerzustände | `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates` | Bestanden |
| Serverseitige Absicherung REST (PUT ohne Flag → 400) | `ApiClientAccountsTypeChangeTests` (Integration) | Bestanden |
| MCP `fm_accounts_manage` Typwechsel via `tools/call` (mit/ohne `confirmAccountTypeChange`) | `McpAccountsManageTypeChangeTests` (Integration, 3 echte Protokolltests) | Bestanden |
| Regression: übrige Card-Seiten / `HomeKpiGrid` unverändert | `OtherCards_And_HomePage_UnaffectedByCardRedesign` + komplette E2E-Suite (Card-/Ribbon-/Home-Suiten) | Bestanden |

Gezielt im Account-/Card-Bereich ausgeführte Klassen (21 Tests, alle grün): `AccountCardUxPlaywrightTests` (9), `CollectionAccountPlaywrightTests`, `LinkedActionsEffectiveValuePlaywrightTests`, `CardResetPlaywrightTests`, `SecurityCategoryCardSymbolPlaywrightTests`.

## Reale End-to-End-Abnahme

Die Playwright-E2E-Tests fahren die echte Anwendung (`PlaywrightWebAppFixture` startet `dotnet FinanceManager.Web.dll` als eigenen Kestrel-Prozess mit echter SQLite-Datenbank, HTTPS und Browser) — das gilt als reale Ausführung. Die Akzeptanzszenarien aus `plan.md` wurden vom Auslöser (Navigation, Feldwahl, Klick) bis zur sichtbaren Wirkung (gerendertes Panel/Boxen/Diagramm, persistierter Typ, zugewiesenes Symbol) durchgespielt; die sichtbare Wirkung ist durch Nachweis-Screenshots belegt (s. nächster Abschnitt). Die MCP-Abnahme erfolgte über echte `tools/call`-Aufrufe gegen die laufende Anwendung (`McpIntegrationTestBase` + `TestWebApplicationFactory`).

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| 1 Happy Path: `card/accounts/{id}` zeigt Zeilen-Panel (8 Zellen, Icons), Kennzahl-Box (Saldo mit `MainValueLabel` „Aktueller Saldo", Vormonats-Δ mit %), Symbol-Box, Monatschart mit Legende + Jahressummen | Playwright-E2E gegen real gestartete App (`AccountCard_ShowsEnrichedLayout`) | Bestanden |
| 2 Typwechsel zu regelgebundenem Typ mit Bestätigung (Dialog mit Typnamen-Platzhaltern via `MessageArgs`) | Playwright-E2E (`..._ConfirmsAndPersists`, inkl. API-Nachprüfung des persistierten Typs) | Bestanden |
| 3 Typwechsel ohne Regelbeteiligung | Playwright-E2E (`..._NoConfirmation`) | Bestanden |
| 4 Abbruch der Sicherheitsabfrage | Playwright-E2E (`..._Cancel_SkipsSave`, API-Nachprüfung: Typ bleibt `Giro`, Save bleibt aktiv) | Bestanden |
| 5 Symbol-Interaktionen (Kontextmenü als `<button>`-Liste, Preview-Overlay, Upload über transparentes `InputFile`-Overlay, Standardbild-Picker → Katalog-GUID via `api/attachments/{guid}/download`) | Playwright-E2E (`..._SymbolMenu_ViewAndUpload`, `..._StandardSymbol_AssignsCatalogId`, jeweils mit Overlay-Geometrie-Assertions und API-Nachprüfung) | Bestanden |
| 6 Neuanlage ohne Infoboxen, Speichern erzeugt Konto mit gewähltem Typ | Playwright-E2E (`..._New_NoInfoBoxes_SavesType`, API-Nachprüfung `Type == Savings`) | Bestanden |
| 7 Konto ohne Buchungsdaten: Saldo + „Keine Vergleichsdaten" statt Prozent, fehlende Monatswerte als `–`, `nodata`-Chart | Playwright-E2E (`..._NoPostings_ShowsDefinedEmptyStates`) | Bestanden |
| 8 Rückwärtskompatibilität (Kontaktkarte, `HomeKpiGrid`, übrige Card-Seiten) | Vollständige E2E-Suite (247 Tests, alle Card-/Ribbon-/Home-Suiten grün) | Bestanden |
| 9 Serverseitige Absicherung: REST-PUT ohne Flag → 400 `Err_AccountTypeChangeRequiresConfirmation` (`Type` jetzt `AccountType?` im Request); MCP `tools/call` ohne `confirmAccountTypeChange` → `isError`/`Err_Mcp_InvalidArguments`, mit Flag → `applied`, DB-Nachprüfung | `ApiClientAccountsTypeChangeTests`, `McpAccountsManageTypeChangeTests` (echte Protokollaufrufe, beide Richtungen Giro↔CreditCard + ungebundener Wechsel) | Bestanden |

## Sichtprüfung der Abnahme-Screenshots

**Status:** Alle geprüft, keine Defekte

Alle 11 `s620-*`-Screenshots wurden mit dem Iteration-3-Stand neu erzeugt (gezielter Lauf der `AccountCardUxPlaywrightTests` sowie erneut im E2E-Volllauf; Ablage `FinanceManager.Tests.E2E/bin/Debug/net10.0/acceptance-shots/`). Die seit Iteration 1 geänderten Bereiche — Kennzahlen-Infobox (`MainValueLabel`, geänderte Texte/`–`-Leerzustände), Symbol-Kontextmenü (`label`→`<button>` mit `InputFile`-Overlay), Sicherheitsabfrage-Dialog (Typnamen-Platzhalter-Texte) — sind in den neuen Shots enthalten und wurden einzeln gesichtet.

| Screenshot | Szenario | Ergebnis |
|------------|----------|----------|
| `s620-account-card-enriched-layout.png` | 1 Desktop-Layout: 4 Panel-Zeilen à 2 Zellen mit Sprite-Icons; Kennzahlen-Box („Aktueller Saldo" 1.234,56, „Buchungssaldo -90,00 (-60,0 %) gg. Vormonat", Monats-Einträge November/Oktober); Symbol-Box mit Platzhalter; Chart mit Legende, gegenläufigen Balken, Jahressummen 2026 | Unauffällig |
| `s620-account-card-enriched-layout-mobile.png` | 1 schmaler Viewport (480 px): Ribbon als Akkordeon, Felder gestapelt, Infoboxen umbrechen unter das Panel, Chart darunter | Unauffällig |
| `s620-account-card-confirm-dialog.png` | 2 Sicherheitsabfrage mit neuen Platzhalter-Texten („…wird von „Girokonto" zu „Kreditkartenkonto" geändert…Fortfahren?"), Abbrechen/Bestätigen; Dialog vollständig im Viewport | Unauffällig |
| `s620-account-card-type-creditcard-confirmed.png` | 2 nach Bestätigung: Typ „Kreditkartenkonto" + Regel-InfoText; Kennzahlen-Box mit „Keine Vergleichsdaten" und `–`-Leerzustand | Unauffällig |
| `s620-account-card-symbol-menu.png` | 5 geöffnetes Symbol-Kontextmenü (neues `<button>`-Markup: „Bild hochladen", „Standardbild wählen"; ohne Symbol kein „Anzeigen") | Unauffällig |
| `s620-account-card-standard-picker.png` | 5 Standardbild-Picker (6 Katalog-Kacheln Bank/Kreditkarte/Sparschwein/Geldbörse/Münzen/Tresor im Dialog) | Unauffällig |
| `s620-account-card-standard-symbol.png` | 5 Katalogsymbol (Bank) in der Symbol-Box | Unauffällig |
| `s620-account-card-symbol-preview.png` | 5 Preview-Overlay mit Großansicht des Katalogsymbols, Schließen-Button | Unauffällig |
| `s620-account-card-symbol-uploaded.png` | 5 Symbol-Box nach Upload (1×1-Transparent-PNG wirkt leer — Testdaten-Artefakt, `src` auf neue Attachment-GUID verifiziert) | Unauffällig |
| `s620-account-card-new-saved.png` | 6 Konto nach Neuanlage gespeichert (Typ „Sparkonto"); Bestandskarte zeigt beide Infoboxen | Unauffällig |
| `s620-account-card-empty-state.png` | 7 Leerzustände: Saldo 250,00, „Keine Vergleichsdaten", „Buchungen Oktober –", `nodata`-Chart „Keine Daten" | Unauffällig |

## Zusammenfassung

| Suite | Gesamt | Bestanden | Fehlgeschlagen | Übersprungen |
|-------|--------|-----------|----------------|--------------|
| Unit (`FinanceManager.Tests`, ohne `Category=OsInterface`) | 2.790 | 2.790 | 0 | 0 |
| Integration (`FinanceManager.Tests.Integration`) | 202 | 202 | 0 | 0 |
| E2E gezielt (5 Account-/Card-Klassen) | 21 | 21 | 0 | 0 |
| E2E (`FinanceManager.Tests.E2E`, komplette Suite) | 247 | 247 | 0 | 0 |
| **Gesamt (Unit + Integration + E2E-Volllauf)** | **3.239** | **3.239** | **0** | **0** |

(Vorheriger Vollauf: Unit 2.779, Integration 201, E2E 246 — die Erhöhungen entsprechen den in Iteration 3 neu hinzugekommenen Tests, u. a. `StandardSymbolPickerPanelTests`.)

## Testabdeckung

**Abdeckung:** 73,2 % (Zeilenabdeckung, gemergte Unit-+Integration-Läufe, `Microsoft.Testing.Extensions.CodeCoverage`, Cobertura; E2E-Lauf nicht instrumentiert)

Geänderte/neue Dateien dieses Features (nur Werte < 80 % bzw. ohne Messwert):

| Datei | Abdeckung |
|-------|-----------|
| `FinanceManager.Web/Mcp/Tools/FmAccountsManageTool.cs` | 76,9 % |
| `FinanceManager.Infrastructure/Reports/PostingTimeSeriesService.cs` | 71,1 % |
| `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` | 57,9 % |
| `FinanceManager.Web/Controllers/AttachmentsController.cs` | 55,8 % |
| `FinanceManager.Shared/ApiClient.Accounts.cs` | 54,1 % |
| `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs` | 53,3 % |
| `FinanceManager.Web/Components/Pages/CardPage.razor` | 51,6 % |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor` | 45,7 % |
| `FinanceManager.Web/Controllers/AccountsController.cs` | 35,8 % |
| `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` | 73,2 % |
| `FinanceManager.Web/Controllers/PostingsController.cs` | 27,9 % |
| `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor` | n. v. (reines Markup, keine instrumentierbaren Zeilen; E2E-abgedeckt) |

Nicht gelistet (≥ 80 %): `RuleBoundAccountTypes.cs`, `AggregateSplitPointDto.cs`, `AggregateSplitSeriesDto.cs`, `StandardSymbolCatalog.cs`, `StandardSymbolEntry.cs`, `CardInfoBox.cs`, `ChartContract.cs`, `ListRendering.cs`, `Account.cs`, `AccountUpdateRequest.cs`, `ConfirmationRequest.cs`, `StandardSymbolPickerPanel.razor` (alle 100 %), `AccountService.cs` (94,6 %), `McpWriteAudit.cs` (94,6 %), `CardInfoBoxes.razor` (86,0 %), `AggregateBarChartViewModel.cs` (86,4 %), `ConfirmDialog.razor` (84,0 %).

Hinweis: Die Coverage-Messung umfasst nur Unit- und Integrationstests. Rendering-Pfade, die ausschließlich im realen Browser laufen (Preview-Overlay, Chart-Markup, Symbol-Menü), werden von den Playwright-E2E-Tests abgedeckt, erscheinen aber nicht in der Metrik.

## Fehlende Tests

Quelle: `Coverage-Daten`

- `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor` — nicht in der Coverage (reines Markup ohne instrumentierbare Zeilen); ausschließlich über den Playwright-E2E `AccountCard_SymbolMenu_ViewAndUpload` (realer Render-Stack, Geometrie-Assertion) abgedeckt.

Der in der Vorversion dieser Datei gemeldete fehlende bUnit-Test für `StandardSymbolPickerPanel` existiert inzwischen (`FinanceManager.Tests/Components/StandardSymbolPickerPanelTests.cs`); die Datei erreicht 100 % Zeilenabdeckung im Unit-Lauf.

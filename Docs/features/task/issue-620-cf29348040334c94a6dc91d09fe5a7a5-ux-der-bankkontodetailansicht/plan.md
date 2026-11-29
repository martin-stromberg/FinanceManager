# Umsetzungsplan: UX der Bankkontodetailansicht (Issue #620)

## Übersicht

Die generische Detailansicht (`CardPage.razor` / `GenericCardPage.razor`) wird um ein viewmodel-gesteuertes Stammdatenpanel mit Zeilenstruktur (1/2 Attribute je Zeile, Feld-Icons, Zusatztexte), typisierte System-Infoboxen („Kennzahl", „Symbol") und einen erweiterten Diagrammvertrag (Mehrfachwerte, Legende, Kurz-/Langtexte, Summenwerte, feste Monatszeitleiste) erweitert. Erste Ausprägung ist `BankAccountCardViewModel`; alle anderen Card-ViewModels und `HomeKpiGrid` laufen auf der erweiterten Infrastruktur unverändert weiter. Zusätzlich wird `AccountType` bei Bestandskonten änderbar — mit Sicherheitsabfrage bei regelgebundenen Typen (`CreditCard`) und serverseitiger Absicherung des Update-Pfads.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Detailansicht eines einzelnen Bankkontos (`card/accounts/{id}`); die generische Infrastruktur (Panel-Zeilenmodell, Infobox-Typen, Diagrammvertrag) gehört zum Scope, wird aber vorerst nur vom Bankkonto-ViewModel befüllt |
| Auslösende Ereignisse | Aufruf der Kontodetailseite; Bearbeiten/Speichern von Feldern (insb. `AccountType`-Wechsel mit Sicherheitsabfrage); Klick auf das Symbolbild (Kontextmenü: „Anzeigen", „Bild hochladen", „Standardbild wählen"); Mouse-Over auf Diagrammbalken (Langtext mit Einzelwerten) |
| Erwartete Wirkung | Kontodetailseite zeigt Stammdatenpanel mit Zeilenstruktur/Icons/Zusatztexten, Infobox „Kennzahl" (Saldo, Vormonats-Veränderung, Buchungssummen lfd./Vormonat), Infobox „Symbol" (Bild/Platzhalter + Kontextmenü) und ein Monatsdiagramm Einnahmen/Ausgaben mit Legende und Jahressummen; `AccountType`-Wechsel wird persistiert; übrige Card-Seiten und `HomeKpiGrid` unverändert |
| Umgang mit fehlenden Objekten | Kein Symbol gesetzt → Platzhalter (`icons/sprite.svg#image`) in der Symbol-Infobox, kein Objekt wird erzeugt; Auswahl erst auf Nutzeraktion (Upload → bestehender Anhangsfluss; Standardbild → Katalog-GUID wird als `SymbolAttachmentId` gespeichert). Fehlende Monatsdaten → Kennzahl-Infobox zeigt definierte Leerzustände (kein Vergleichstext statt falscher Prozente), Diagramm den bestehenden `nodata`-Zustand. Neuanlage (`Id == Guid.Empty`) → Symbol-Infobox wird nicht gerendert (Upload ist ohnehin verboten), Kennzahl-Infobox wird nicht gerendert (keine Buchungsdaten möglich) |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Umgestaltung der übrigen Detailseiten (Kontakte, Sparpläne, Wertpapiere, Auszugsentwürfe usw.) — sie nutzen weiterhin das flache `Fields`-Modell | Anforderung nennt nur die Bankkonto-Ansicht als erste Ausprägung; neue Modelle sind opt-in | bestätigt (2026-11-29, direkt aus Anforderung abgeleitet; Anwender per Issue-Kommentar #620 informiert) |
| 2 | Keine Umsetzung der im Designentwurf sichtbaren Beispielangaben („Verfügbarer Betrag", „Dispositionskredit", „Monatsüberschuss") | Explizit als nicht relevante Beispiele aus dem Scope genommen | bestätigt (2026-11-29, direkt aus Anforderung abgeleitet; Anwender per Issue-Kommentar #620 informiert) |
| 3 | Keine Intervall-Auswahl am Konto-Diagramm (feste Monatszeitleiste); `HomeKpiGrid` bleibt unberührt | Anforderung; `HideIntervalSelector` existiert bereits | bestätigt (2026-11-29, direkt aus Anforderung abgeleitet; Anwender per Issue-Kommentar #620 informiert) |
| 4 | Keine eigene Mobile-Gestaltung — Panels und Stammdatenfelder werden untereinander gelistet | Anforderung; Umsetzung über `flex-wrap`-Layout ohne separates Mobile-Markup | bestätigt (2026-11-29, direkt aus Anforderung abgeleitet; Anwender per Issue-Kommentar #620 informiert) |
| 5 | Keine Benutzer-Konfigurierbarkeit des Layouts | Zeilenstruktur kommt ausschließlich vom ViewModel | bestätigt (2026-11-29, direkt aus Anforderung abgeleitet; Anwender per Issue-Kommentar #620 informiert) |

## Getroffene Arbeitsannahmen

Die offenen Fragen des Issues werden für diesen Lauf wie folgt geschlossen (Anwender wird per Issue-Kommentar informiert):

1. **Regelgebundene Kontotypen:** Die Menge ist `{ AccountType.CreditCard }` und wird zentral als `RuleBoundAccountTypes` in `FinanceManager.Shared` definiert — einzige Quelle für UI-Abfrage, Server-Guard und MCP-Schematext (ersetzt langfristig die ~10 hartkodierten `== AccountType.CreditCard`-Vergleiche; die vorhandenen Stellen werden in diesem Lauf **nicht** umgestellt, nur die neue zentrale Definition genutzt). **Serverseitige Absicherung:** `IAccountService.UpdateAsync` erhält den Typ und ein `confirmRuleBoundTypeChange`-Flag; ein Typwechsel, bei dem Quell- oder Zieltyp regelgebunden ist, wird ohne `true` mit `InvalidOperationException` abgelehnt (Controller → HTTP 400 `Err_AccountTypeChangeRequiresConfirmation`). **Keine harte Konfliktsperre** bei offenen Auszugsentwürfen: bestehende Entwürfe/Postings bleiben unverändert (kein persistentes Invariant wird verletzt — die `CARD_REQUIRES_PARENT`-Regeln greifen jeweils zum Buchungs-/Validierungszeitpunkt auf Basis des dann aktuellen Typs); die Sicherheitsabfrage erklärt die Konsequenz (offene Entwürfe auf einem Konto, das `CreditCard` wird, scheitern danach an der Eltern-Split-Pflicht).
2. **Kennzahl-Infobox:** „Summen der Buchungen" = **Betragssummen** (nicht Anzahl): je ein Schlüsselwertpaar „Buchungen {laufender Monat}" und „Buchungen {Vormonat}" mit der Netto-Monatssumme (`Income + Expense`) aus den Monatsdaten des neuen Split-Endpunkts. **Veränderung zum Vormonat** = Differenz der Netto-Monatsbeträge (laufender Monat − Vormonat); Prozentanteil = Differenz ÷ |Vormonatsbetrag| × 100, auf eine Nachkommastelle gerundet. Randfälle: kein Vormonatsdatensatz (`PreviousMonth*` = `null`) → Infotext zeigt nur die Differenz ohne Prozent bzw. definierten Leerzustand; Vormonatsbetrag = 0 → Prozentanzeige wird ausgeblendet (keine Division durch 0), Differenz wird weiterhin gezeigt.
3. **Infobox „Symbol":** „Anzeigen" öffnet das Symbol in voller Größe als Overlay (`SymbolPreviewPanel` via `UiOverlaySpec`/`OverlayHost`). **Standardsymbole** sind ein eingebetteter, benutzerübergreifender Katalog statischer Assets (`StandardSymbolCatalog` in Shared: feste GUID ↔ Asset-Datei ↔ Titel-Resource-Key); die Auswahl speichert die Katalog-GUID direkt als `SymbolAttachmentId` — `AttachmentsController.DownloadAsync` liefert für Katalog-GUIDs die statische Datei, sodass **alle** bestehenden Renderpfade (`api/attachments/{id}/download` in Karte, Listen, Home) unverändert funktionieren und **keine Anhangs-Kopien** entstehen. Die Symbol-Infobox **ersetzt** das bisherige `Card_Caption_Account_Symbol`-Stammdatenfeld (generisch gehalten); bei Neuanlage wird die Box ausgeblendet.
4. **Diagramm:** Mehrfachwerte pro Zeitpunkt werden **gegenläufig** dargestellt (Einnahmen als Balken oberhalb, Ausgaben als Balken unterhalb der Nulllinie) — weder gestapelt noch nebeneinander gruppiert. Begründung: Der bestehende Renderer besitzt bereits eine pos/neg-Zeilenstruktur um eine Nulllinie; die beiden Serien sind vorzeichengetrennt (`Income ≥ 0`, `Expense ≤ 0`), sodass keine Stapelversatz- oder Spaltenteilungslogik nötig ist — einfachste korrekte Umsetzung im vorhandenen Renderer. Zeitleiste: fest monatsweise, `HideIntervalSelector = true`, `take = 36` (bisheriger Server-Default) — unveränderter Umfang. Jahressummen beziehen sich auf das **laufende Kalenderjahr** (serverseitiges YTD); da der sichtbare Zeitraum 36 Monate umfasst, ist das laufende Jahr stets abgedeckt. Monate ohne Buchungen erzeugen wie bisher keinen Zeitpunkt (kein Gap-Filling — entspricht dem bisherigen Verhalten).

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Panel-Zeilenmodell | `CardRecord` erhält zusätzlich `Rows` (`IReadOnlyList<CardRow>` mit je 1–2 `CardField`-Referenzen, dieselben Objekte wie in `Fields`); `Fields` bleibt flache Quellliste | Additiv/opt-in: `ApplyPendingValues`, `BuildDto`, Enum-Übersetzung und alle 17 übrigen ViewModels arbeiten unverändert auf `Fields`; `GenericCardPage` rendert `Rows` nur wenn gesetzt |
| Feld-Icon/Zusatztext | `CardField` erhält `Icon` (Sprite-Symbol-Id) und `InfoText` (Kurztext innerhalb der Feldzelle unter dem Wert); `Hint` bleibt die vollbreite Zeile unterhalb | Getrennte Semantik: `InfoText` gehört zum Feldwert, `Hint` ist eine eigenständige Tabellenzeile; beide Koexistieren ohne Bruch |
| Infobox-Modelle | Geschlossene Hierarchie `CardInfoBox` (abstrakt, `Kind`-Diskriminator `CardInfoBoxKind`) mit `KeyValueInfoBox` und `SymbolInfoBox`; Interaktionen als Callback-Properties im Modell | „Vollständig viewmodel-gesteuert": das VM befüllt Daten und Verhalten; die Komponente rendert generisch nach `Kind` ohne Entitätsspezifika; `RaiseUiActionRequested`/`AssignNewSymbolAsync` sind `protected` — Callbacks umgehen das sauber |
| Symbol-Interaktionen | `SymbolInfoBox` trägt `OnViewRequested`/`OnUploadAsync`/`OnChooseStandardRequested`-Callbacks; Upload läuft über den vorhandenen öffentlichen `ValidateSymbolAsync`-Fluss | Wiederverwendung des `ISymbolAssignableCard`-Upload-Pfads (Attachment-Role `Symbol`, 10 MB, Content-Policy) statt eines zweiten Upload-Kanals |
| Standardsymbol-Katalog | `StandardSymbolCatalog` (Shared, statisch): feste GUIDs ↔ `wwwroot`-Assets ↔ Titel-Keys; `AttachmentsController.DownloadAsync` prüft Katalog-GUIDs vor dem Attachment-Service und liefert die statische Datei | Erfüllt „keine Anhangs-Kopien" ohne neue Persistenz/Migration: `SymbolAttachmentId` bleibt ein `Guid?`, Backup (`AccountBackupDto.SymbolAttachmentId`) funktioniert über den alten Wert weiter; benutzerübergreifender Pool ist genau ein definierter, dokumentierter Katalog (AGENT.md-Doku-Pflicht erfüllt über XML-Doku + `Docs/`-Eintrag) |
| Diagrammvertrag | `AggregateBarChartViewModel` bleibt versiegelt und wird um opt-in-Member erweitert: `DataKind` (`ChartDataKind`), `Legend`, `Totals`, `TimeSeriesPoint.Amounts`/`ShortLabel`/`LongText`; `LoadAsync` deserialisiert im Multi-Modus die Split-Response | Additiv: `HomeKpiGrid` (3 direkte Instanzen) und Kontakt-/Sparplan-/Wertpapier-Charts verhalten sich bei Defaults exakt wie bisher; kein zweiter Chart-Stack nötig |
| Serien-Darstellung | Gegenläufige pos/neg-Balken (s. Arbeitsannahme 4) | Siehe oben |
| Datenquelle Einnahmen/Ausgaben | Neue Methode `IPostingTimeSeriesService.GetMonthlySplitAsync` + Endpunkt `GET api/accounts/{id}/aggregates/split`, implementiert auf `_db.Postings` (Gruppierung `BookingDate`-Monat, Vorzeichensplit) | `PostingAggregates` enthält nur Nettosummen — ein Vorzeichensplit ist daraus nicht rekonstruierbar; die `Postings`-Tabelle liefert zusätzlich Vormonats-/YTD-Werte in derselben Query-Runde; E2E-Seeding (`SeededPosting`) schreibt direkt `Postings` und braucht keinen Aggregat-Rebuild |
| Typwechsel-Guard | `IAccountService.UpdateAsync` erhält `type` + `confirmRuleBoundTypeChange` (atomar mit den übrigen Updates statt separater `SetTypeAsync` → kein teilweise geschriebenes Update); Guard nutzt `RuleBoundAccountTypes`; `AccountUpdateRequest` erhält `ConfirmRuleBoundTypeChange` (optional, Default `false`) | Signaturbruch ist intern (3 Aufrufer + Stub + Tests) und liefert Atomarität + eine einzige fachliche Stelle für die Regel; DTO-Erweiterung ist abwärtskompatibel (fehlender JSON-Wert = `false` = Verweigerung bei Regelbeteiligung) |
| Sicherheitsabfrage | `IConfirmationService.ConfirmAsync` in `BankAccountCardViewModel.SavePendingAsync` vor dem Update-Call, `ConfirmationSeverity.Warning`, fallbezogene Message-Keys (Richtung zu/aus regelgebundenem Typ) | `ConfirmationRequest` unterstützt keine Platzhalter → je Fall ein Resource-Key; Muster identisch zu `DeleteAsync` |

## Programmabläufe

### Anzeige der Kontodetailseite

1. `CardPage.OnParametersSetAsync` → `CardViewModelResolver.Resolve("accounts")` → `BankAccountCardViewModel` → `InitializeAsync(Id)`.
2. `LoadAsync`: `GetAccountAsync` → `LoadPostingRulesAsync` → `Accounts_GetAggregateSplitAsync(Id)` (neuer `IApiClient`-Aufruf) → `BuildCardRecordsAsync` (liefert `CardRecord` mit `Fields` **und** `Rows`, ohne das bisherige Symbol-Feld) → `InfoBoxes` befüllen: `KeyValueInfoBox` (Hauptwert `CurrentBalance` formatiert, Infotext Vormonats-Veränderung, Schlüsselwertpaare Monatssummen) + `SymbolInfoBox` (nur bei `Id != Guid.Empty`, `SymbolAttachmentId` = Attachment- oder Katalog-GUID, Callbacks verdrahtet).
3. `CardPage` rendert: `Ribbon`, `ConfirmationDialogHost`, Flex-Container mit `GenericCardPage` (links, rendert `Rows` mit Icons/`InfoText`) und `CardInfoBoxes` (rechts; bricht auf Mobile unter das Panel um); darunter `AggregateBarChart` mit `_vm.ChartViewModel` (`DataKind = MultiSeries`, `HideIntervalSelector`, `InitialPeriod = "Month"`, `take = 36`).
4. `AggregateBarChart.LoadAsync` → `GET api/accounts/{id}/aggregates/split?take=36` → Punkte mit `Amounts = [Income, Expense]`, Legende (Einnahmen/Ausgaben, Farben), Summenwerte (Jahressummen mit Jahr im Titel), Kurz-/Langtexte; Mouse-Over zeigt `LongText` mit beiden Einzelwerten.

Beteiligte Klassen/Komponenten: `CardPage.razor`, `GenericCardPage.razor`, `CardInfoBoxes.razor`, `AggregateBarChart.razor`, `BankAccountCardViewModel`, `AggregateBarChartViewModel`, `ApiClient`, `PostingsController`, `IPostingTimeSeriesService`.

### Kontotyp-Wechsel an einem Bestandskonto

1. Nutzer wählt im (nun immer editierbaren) Enum-Select `Card_Caption_Account_Type` einen neuen Typ → `ValidateFieldValue` merkt Pending-Wert; `HasPendingChanges` aktiviert Speichern.
2. `SavePendingAsync` → `BuildDto` parst den effektiven Typ → Vergleich mit `Account.Type`.
3. Nur wenn geändert **und** `RuleBoundAccountTypes.IsRuleBound(alt) || IsRuleBound(neu)`: `ConfirmationService.ConfirmAsync` mit `Confirmation_AccountTypeChange_Title` + richtungsabhängiger Message (`_ToRuleBound_Message` / `_FromRuleBound_Message`), `Severity = Warning`. Abbruch → Speichern endet ohne API-Call (Pending-Werte bleiben, Nutzer kann Zurücksetzen).
4. Bestätigt → `AccountUpdateRequest` mit `Type` + `ConfirmRuleBoundTypeChange = true` → `PUT api/accounts/{id}` → `AccountsController.UpdateAsync` → `IAccountService.UpdateAsync` → Guard (Regelbeteiligung ohne Flag → `InvalidOperationException`) → `Account.SetType(type)` → `SaveChangesAsync` → `Ok(updated)` → Karte neu aufgebaut, `Saved`-Action.
5. Ablehnung serverseitig (Flag fehlt bei API-/MCP-Aufruf) → HTTP 400 `{ error: "Err_AccountTypeChangeRequiresConfirmation" }` → Client zeigt `LastError`.

Beteiligte Klassen/Komponenten: `BankAccountCardViewModel`, `IConfirmationService`, `ConfirmationDialogHost`, `AccountUpdateRequest`, `AccountsController`, `IAccountService`, `AccountService`, `Account.SetType`, `RuleBoundAccountTypes`, `FmAccountsManageTool`.

### Symbol-Infobox: Kontextmenü-Aktionen

1. Klick auf das Symbolbild (oder Platzhalter) in der Symbol-Infobox → `CardInfoBoxes` öffnet ein Popover-Menü mit „Anzeigen" (nur wenn `SymbolAttachmentId` gesetzt), „Bild hochladen", „Standardbild wählen" — Sichtbarkeit/Aktivierung über Flags der `SymbolInfoBox`.
2. „Anzeigen" → `OnViewRequested`-Callback → VM raist `UiOverlaySpec(typeof(SymbolPreviewPanel), { SymbolAttachmentId })` → `OverlayHost` rendert das Bild groß (`api/attachments/{id}/download`).
3. „Bild hochladen" → `InputFile` → `OnUploadAsync`-Callback → `ValidateSymbolAsync` (bestehender Fluss: `Attachments_UploadFileAsync` mit `AttachmentRole.Symbol` → `AssignNewSymbolAsync` → `SetAccountSymbolAsync` + `InitializeAsync`) → Karte/Infobox aktualisiert.
4. „Standardbild wählen" → `OnChooseStandardRequested`-Callback → VM raist `UiOverlaySpec(typeof(StandardSymbolPickerPanel), { Entries = StandardSymbolCatalog.Entries, OnSelected })` → Nutzer wählt Katalog-Eintrag → `SetAccountSymbolAsync(id, katalogGuid)` → `InitializeAsync` → `SymbolAttachmentId` = Katalog-GUID; `api/attachments/{katalogGuid}/download` liefert das statische Asset.

Beteiligte Klassen/Komponenten: `CardInfoBoxes.razor`, `SymbolInfoBox`, `BankAccountCardViewModel`, `SymbolPreviewPanel.razor`, `StandardSymbolPickerPanel.razor`, `OverlayHost`, `StandardSymbolCatalog`, `AttachmentsController`, `IApiClient.SetAccountSymbolAsync`.

### Diagramm-Datenbeschaffung (Split-Endpunkt)

1. `AggregateBarChartViewModel.LoadAsync` im `MultiSeries`-Modus → `GET api/accounts/{id}/aggregates/split?period=Month&take=36`.
2. `PostingsController` → `IPostingTimeSeriesService.GetMonthlySplitAsync(userId, PostingKind.Bank, accountId, take, maxYearsBack)` → Owner-Check (Konto gehört User, sonst 404) → Gruppierung `_db.Postings` (`Kind == Bank`, `AccountId == id`) nach `BookingDate`-Monat: `Income = Σ Amount>0`, `Expense = Σ Amount<0`; `take` jüngste Monate aufsteigend; zusätzlich laufender/Vormonat (UTC-Kalendermonat) und YTD-Summen des laufenden Kalenderjahrs.
3. Response `AggregateSplitSeriesDto` → VM mappt auf `TimeSeriesPoint(PeriodStart, Amount: Income+Expense, Amounts: [Income, Expense], ShortLabel, LongText)`; Legende aus `Legend`-Konfiguration (Default: `Chart_Legend_Income`/`Chart_Legend_Expense`, Farben `PositiveColor`/`NegativeColor`); `Totals` aus `YearToDate*` + Jahreszahl.

Beteiligte Klassen/Komponenten: `AggregateBarChartViewModel`, `PostingsController`, `PostingTimeSeriesService`, `AggregateSplitSeriesDto`, `AggregateSplitPointDto`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `RuleBoundAccountTypes` | statische Klasse (`FinanceManager.Shared/Dtos/Accounts/`) | Zentrale, erweiterbare Menge regelgebundener `AccountType`s (`All`, `IsRuleBound(AccountType)`); aktuell `{ CreditCard }` |
| `AggregateSplitPointDto` | Datenmodell-Record (`FinanceManager.Shared/Dtos/Common/`) | `(DateTime PeriodStart, decimal Income, decimal Expense)` — `Income ≥ 0` (Summe positiver Beträge), `Expense ≤ 0` (Summe negativer Beträge, Vorzeichen bleibt wie `Amount`-Konvention) |
| `AggregateSplitSeriesDto` | Datenmodell-Record (`FinanceManager.Shared/Dtos/Common/`) | Antwort des Split-Endpunkts: `Points`, `CurrentMonthIncome/Expense`, `PreviousMonthIncome/Expense` (`decimal?` — `null` = kein Vormonatsdatensatz), `YearToDateIncome/Expense`, `Year` |
| `StandardSymbolCatalog` | statische Klasse (`FinanceManager.Shared`) | Benutzerübergreifender Katalog: `Entries` (je `StandardSymbolEntry`), `TryGetEntry(Guid id)`; dokumentiert als globaler Pool (AGENT.md) |
| `StandardSymbolEntry` | Datenmodell-Record (`FinanceManager.Shared`) | `(Guid Id, string Key, string AssetPath, string TitleResourceKey)` — `Id` fest kodiert, `AssetPath` relativ unter `wwwroot/icons/symbols/` |
| `CardRow` | Datenmodell-Record (`FinanceManager.Web/ViewModels/Common/`) | Zeile des Stammdatenpanels: `IReadOnlyList<CardField> Fields` (1–2 Referenzen auf `CardRecord.Fields`-Objekte) |
| `CardInfoBox` | abstrakte Basisklasse (`FinanceManager.Web/ViewModels/Common/`) | Gemeinsame Basis der System-Infoboxen: `CardInfoBoxKind Kind`, `TitleResourceKey` |
| `CardInfoBoxKind` | Enum (`FinanceManager.Web/ViewModels/Common/`) | `KeyValue`, `Symbol` — Rendering-Diskriminator (in `EnumCoverageTests` zu ergänzen) |
| `InfoValueTone` | Enum (`FinanceManager.Web/ViewModels/Common/`) | `Neutral`, `Positive`, `Negative` — semantische Farbgebung für Hauptwert/Infotext/Einträge (in `EnumCoverageTests` zu ergänzen) |
| `InfoBoxEntry` | Datenmodell-Record (`FinanceManager.Web/ViewModels/Common/`) | Schlüsselwertpaar der Kennzahl-Box: `(string Label, string Value, InfoValueTone Tone)` — `Label` bereits aufgelöst (dynamische Monatsnamen) |
| `KeyValueInfoBox` | Datenmodell-Klasse (`FinanceManager.Web/ViewModels/Common/`) | `Kind = KeyValue`; `MainValue`, `MainValueTone`, `InfoText`, `InfoTextTone`, `IReadOnlyList<InfoBoxEntry> Entries` |
| `SymbolInfoBox` | Datenmodell-Klasse (`FinanceManager.Web/ViewModels/Common/`) | `Kind = Symbol`; `SymbolAttachmentId` (`Guid?`), `ShowView`/`AllowUpload`/`AllowStandard`-Flags, `OnViewRequested`/`OnUploadAsync`/`OnChooseStandardRequested`-Callbacks, `PlaceholderSymbol` (Sprite-Id) |
| `ChartDataKind` | Enum (`FinanceManager.Web/ViewModels/Common/`) | `SingleSeries` (Default/Bestand), `MultiSeries` — Diagrammtyp-Diskriminator (in `EnumCoverageTests` zu ergänzen) |
| `ChartLegendItem` | Datenmodell-Record (`FinanceManager.Web/ViewModels/Common/`) | `(string Title, string Color)` — Legendeneintrag; Reihenfolge = Serienreihenfolge in `TimeSeriesPoint.Amounts` |
| `ChartTotalItem` | Datenmodell-Record (`FinanceManager.Web/ViewModels/Common/`) | `(string Title, string? IconSymbol, string Value, InfoValueTone ValueTone, string? InfoText)` — Summenwert unter dem Diagramm |
| `CardInfoBoxes.razor` | Blazor-Komponente (`FinanceManager.Web/Components/Shared/`) | Rendert `Provider.InfoBoxes` generisch per `Kind`-Switch; hostet Symbol-Popover-Menü und `InputFile`; Parameter `Provider`, `Localizer` |
| `SymbolPreviewPanel.razor` | Blazor-Komponente (`FinanceManager.Web/Components/Shared/`) | Overlay: Symbol groß anzeigen (`api/attachments/{SymbolAttachmentId}/download`, relative URL); Parameter `SymbolAttachmentId`, `OverlayTitle` |
| `StandardSymbolPickerPanel.razor` | Blazor-Komponente (`FinanceManager.Web/Components/Shared/`) | Overlay: Raster der `StandardSymbolCatalog.Entries` (Vorschau über `api/attachments/{catalogId}/download`); Parameter `Entries`, `OnSelected`-Callback |

## Änderungen an bestehende Klassen

### `CardField` (`FinanceManager.Web/ViewModels/Common/ListRendering.cs`)

- **Neue Eigenschaften:** `Icon` (`string?`) — Sprite-Symbol-Id (z. B. `"bank"`, `"key"`), gerendert als `<use href="icons/sprite.svg#{Icon}">` neben dem Label; `InfoText` (`string?`) — kurzer Zusatztext innerhalb der Feldzelle unter dem Wert (Abgrenzung zu `Hint`: volldbreite Zeile, bleibt unverändert).
- Beide optional, Default `null` → bestehende Felder unverändert.

### `CardRecord` (`ListRendering.cs`)

- **Neue Eigenschaften:** `Rows` (`IReadOnlyList<CardRow>?`, optionaler Ctor-Parameter) — Zeilenstruktur; `null` → bisheriges flaches Rendering.

### `BaseCardViewModel<TKeyValue>` (`FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs`)

- **Neue Eigenschaften:** `InfoBoxes` (`IReadOnlyList<CardInfoBox>`, `protected set`, Default leer) — typisierte System-Infoboxen neben dem Panel.
- `CardRecord`, `EmbeddedList`, `ChartViewModel`, Pending-/Symbol-Fluss bleiben unverändert.

### `AggregateBarChartViewModel` (`FinanceManager.Web/ViewModels/Common/AggregateBarChartViewModel.cs`)

- **Neue Eigenschaften:** `DataKind` (`ChartDataKind`, Default `SingleSeries`); `Legend` (`IReadOnlyList<ChartLegendItem>?`); `Totals` (`IReadOnlyList<ChartTotalItem>?`).
- **Geänderte Typen:** `TimeSeriesPoint` — neue optionale Member `Amounts` (`IReadOnlyList<decimal>?`), `ShortLabel` (`string?`), `LongText` (`string?`); `(PeriodStart, Amount)` bleibt positional nutzbar.
- **Geänderte Methoden:** `LoadAsync(period)` — im `MultiSeries`-Modus deserialisiert er `AggregateSplitSeriesDto` statt `List<TimeSeriesResponse>`, mappt Punkte auf `Amounts`, setzt `Legend`/`Totals` aus Response + konfigurierbaren Titel-Resource-Keys (`SeriesTitleResourceKeys`, `TotalDefinitions` — optional, Defaults „Einnahmen/Ausgaben"/„Jahressumme …").
- `sealed` bleibt — keine Ableitung nötig.

### `AggregateBarChart.razor` (`FinanceManager.Web/Components/Shared/`)

- Multi-Pfad: Rendert je Zeitpunkt alle `Amounts`-Werte — positive in der `bar-row pos`, negative in `bar-row neg` (gegenläufig, Farbe aus `Legend[i].Color` mit Fallback `PositiveColor`/`NegativeColor`); Legendenzeile über dem Chart; Summenwert-Zeile unter dem Chart; Tooltip aus `LongText` bzw. zusammengesetztem Serien-Werte-Text; Achsenlabel aus `ShortLabel` bzw. `FormatLabel`.
- Legacy-Pfad (`Amounts == null`) unverändert; `HideIntervalSelector`, `Compact`, `BarsHeightPx` wirken in beiden Pfaden.
- Neue Texte über die bestehende `AggregateBarChart`-resx.

### `GenericCardPage.razor` (`FinanceManager.Web/Components/Pages/`)

- Rendert `CardRecord.Rows` (1–2 Attributzellen je Zeile; Zelle = Icon + Label + `RenderEditableField` + `InfoText`) wenn gesetzt — sonst unverändert die `<table>` über `Fields`. Keine entitätsspezifischen Sonderfälle; Mobile = Zellen untereinander (CSS, kein eigenes Markup).

### `CardPage.razor` (`FinanceManager.Web/Components/Pages/`)

- Flex-Container um `GenericCardPage` (Hauptspalte) + `CardInfoBoxes` (Seitenspalte, nur wenn `InfoBoxes.Count > 0`); `flex-wrap` lässt die Seitenspalte auf schmalen Viewports unter das Panel umbrechen. Bestehende Sonderfälle (`LinkedIbansPanel`, Securities-Widgets usw.) unverändert.

### `BankAccountCardViewModel` (`FinanceManager.Web/ViewModels/Accounts/`)

- `Card_Caption_Account_Type`: `editable` immer `true` (statt `a.Id == Guid.Empty`); `InfoText` bei regelgebundenem Typ (resx-Hinweis).
- `Card_Caption_Account_Symbol`-Feld entfällt aus `Fields` (durch Symbol-Infobox ersetzt); `BuildDto` behält `Account?.SymbolAttachmentId`-Fallback (bereits vorhanden).
- `BuildCardRecordsAsync` liefert zusätzlich `Rows` (Zeilen mit 1/2 Attributen + `Icon`/`InfoText`).
- `LoadAsync` lädt zusätzlich `AggregateSplitSeriesDto` via `IApiClient` und befüllt `InfoBoxes` (`KeyValueInfoBox` + `SymbolInfoBox`, letztere nur `Id != Guid.Empty`, Callbacks → `ValidateSymbolAsync`, `UiOverlaySpec`-Raisers für Preview/Picker).
- `ChartViewModel`: `DataKind = MultiSeries`, `HideIntervalSelector = true`, `take = 36`, Split-Endpunkt.
- `SavePendingAsync`: Typwechsel-Prüfung + `ConfirmAsync` (s. Ablauf); `AccountUpdateRequest` mit `ConfirmRuleBoundTypeChange`.

### `AccountUpdateRequest` (`FinanceManager.Shared/Dtos/Accounts/`)

- **Neue Eigenschaften:** `ConfirmRuleBoundTypeChange` (`bool`, Default `false`, am Record-Ende angehängt) — explizite Bestätigung des regelgebundenen Typwechsels; abwärtskompatibel für alte Clients/Backups.

### `IAccountService` / `AccountService` (`FinanceManager.Application`/`FinanceManager.Infrastructure`)

- **Geänderte Methoden:** `UpdateAsync` — neue Parameter `AccountType type`, `bool confirmRuleBoundTypeChange`; ruft `account.SetType(type)` bei Änderung; Guard: `IsRuleBound(alt) || IsRuleBound(neu)` && geändert && `!confirm` → `InvalidOperationException` (Meldung nennt die Regel).

### `AccountsController` (`FinanceManager.Web/Controllers/`)

- `UpdateAsync` reicht `req.Type` und `req.ConfirmRuleBoundTypeChange` durch; neuer Catch `InvalidOperationException` → `BadRequest({ error = "Err_AccountTypeChangeRequiresConfirmation", message })`.

### `IPostingTimeSeriesService` / `PostingTimeSeriesService` (`FinanceManager.Application`/`FinanceManager.Infrastructure`)

- **Neue Methoden:** `GetMonthlySplitAsync(ownerUserId, kind, entityId, take, maxYearsBack, ct)` → `Task<AggregateSplitSeriesDto?>` (`null` bei Fremdbesitz); Implementierung auf `_db.Postings` mit `BookingDate`-Monatsgruppierung und Vorzeichensplit (s. Programmablauf); `take`/`maxYearsBack` über die bestehenden Clamp-/MinDate-Helfer.

### `PostingsController` (`FinanceManager.Web/Controllers/`)

- **Neue Endpunkte:** `GET api/accounts/{accountId:guid}/aggregates/split` (`take` Default 36, `maxYearsBack` optional; `period` wird ignoriert/auf `Month` fixiert) → `AggregateSplitSeriesDto`; 404 bei Fremdbesitz (wie `HandleEntityAsync`).

### `AttachmentsController` (`FinanceManager.Web/Controllers/`)

- `DownloadAsync`: vor User-/Token-Prüfung `StandardSymbolCatalog.TryGetEntry(id)` → statische Datei aus `IWebHostEnvironment.WebRootPath` liefern (Content-Type aus Dateiendung, `AllowAnonymous`-fähig); Katalog-Symbole brauchen keine Authentifizierung (statische, nicht nutzerspezifische Assets). `download-token`-Endpunkt unverändert (Katalog-Ids brauchen keinen Token).

### `FmAccountsManageTool` (`FinanceManager.Web/Mcp/Tools/`)

- Descriptor: `accountType`-Beschreibung „cannot be changed afterwards" → änderbar; neuer optionaler Parameter `confirmAccountTypeChange` (bool); Schematext erklärt Regelbeteiligung über `RuleBoundAccountTypes`.
- `FmAccountsManageHandler.UpdateAsync`: liest `accountType` (optional, Default `existing.Type`) + `confirmAccountTypeChange` → reicht an `IAccountService.UpdateAsync`; `AccountType`-Änderung in `McpAuditFieldChange`-Liste; Fehler `Err_AccountTypeChangeRequiresConfirmation` → `Err_Mcp_InvalidArguments` (bestehender Catch-Filter greift `InvalidOperationException` bereits).

### `IApiClient` / `ApiClient` (`FinanceManager.Shared/`)

- **Neue Methoden:** `Accounts_GetAggregateSplitAsync(Guid accountId, int take = 36, int? maxYearsBack = null, CancellationToken ct = default)` → `Task<AggregateSplitSeriesDto?>`; Implementierung in `ApiClient.Accounts.cs` (GET `api/accounts/{id}/aggregates/split?...`, `EnsureSuccessOrSetErrorAsync`-Muster; 404 → `null`).

### `StubAccountService` (`FinanceManager.Tests/TestHelpers/`)

- `UpdateAsync`-Signatur nachziehen (`type`, `confirmRuleBoundTypeChange`).

### Ressourcen (`FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`)

Neue Schlüssel (Auswahl): `Card_InfoBox_KeyFigures_Title`, `Card_InfoBox_Symbol_Title`, `Card_InfoBox_Symbol_View`, `Card_InfoBox_Symbol_Upload`, `Card_InfoBox_Symbol_ChooseStandard`, `Card_InfoBox_Symbol_NoImage`, `Card_InfoBox_NoComparison`, `Card_InfoBox_MonthSum_Label` (mit `{0}`-Monatsname), `SymbolPicker_Title`, `SymbolPreview_Title`, `Confirmation_AccountTypeChange_Title`, `Confirmation_AccountTypeChange_ToRuleBound_Message`, `Confirmation_AccountTypeChange_FromRuleBound_Message`, `Card_FieldInfo_AccountType_RuleBound`, `Chart_Legend_Income`, `Chart_Legend_Expense`, `Chart_Total_YearIncome`, `Chart_Total_YearExpense` (mit `{0}`-Jahr); Diagramm-Texte ggf. in der `AggregateBarChart`-resx. Icons aus `icons/sprite.svg` (`bank`, `key`, `account`, `accounts`, `tag`, `layers`, `security`, `groups`, `image`, `eye`, `upload`, `chart`); relative Pfade.

## Datenbankmigrationen

Keine. (`Account.Type`/`SymbolAttachmentId` existieren; Katalog-GUIDs nutzen das bestehende Feld; `AccountBackupDto` enthält beide bereits.)

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `AccountUpdateRequest.ConfirmRuleBoundTypeChange` | Bei Typwechsel mit `IsRuleBound(alt) \|\| IsRuleBound(neu)` muss `true` gesetzt sein (Domain-Guard in `AccountService`, nicht am DTO) | `InvalidOperationException` → HTTP 400 `Err_AccountTypeChangeRequiresConfirmation` |
| `accountType` (MCP `fm_accounts_manage`) | Wie oben — MCP liefert `confirmAccountTypeChange`; Enum-Parsing via `McpToolArguments.OptionalEnum` | `Err_Mcp_InvalidArguments` |
| `take` / `maxYearsBack` (Split-Endpunkt) | Wie bisherige Aggregate-Endpunkte: Clamp 1–200 bzw. 1–10 | Clamping, kein Fehler |
| Symbol-Upload (`InputFile`) | Unverändert: `image/*`, 10 MB-Clientlimit, serverseitige Content-Policy (`AttachmentsController`) | Upload schlägt fehl → bestehender Fehlerkanal |
| `SymbolInfoBox`-Interaktionen | „Anzeigen" nur bei gesetztem `SymbolAttachmentId`; Upload/Standardwahl nur wenn `IsSymbolUploadAllowed()` | Menüeintrag nicht sichtbar bzw. deaktiviert — keine wirkungslose Aktion |
| `AggregateSplitSeriesDto` | `Points` aufsteigend, `Income ≥ 0`, `Expense ≤ 0`, `PreviousMonth*` `null` ohne Vormonatsdaten | `null`-Semantik steuert definierte Leerzustände in der Kennzahl-Box |

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `RuleBoundAccountTypes.All` | statische Definition (Code) | `{ AccountType.CreditCard }` | Zentrale Menge regelgebundener Kontotypen — interne „Konfiguration", gemeinsame Quelle für UI-Abfrage, Server-Guard und MCP-Schema |

## Seiteneffekte und Risiken

- **`IAccountService.UpdateAsync`-Signaturbruch:** Alle Aufrufer müssen angepasst werden — `AccountsController`, `FmAccountsManageHandler`, `StubAccountService`, `AccountServiceTests`-Aufrufe, `McpMasterDataWriteToolsTests`-Mocks (Z. 576). Interner Vertrag, kein API-Bruch.
- **`AccountUpdateRequest`-Erweiterung:** Nur zwei Konstruktor-Aufrufstellen (`BankAccountCardViewModel`, `ListNavigationPlaywrightTests`); angehängter optionaler Parameter bleibt kompatibel.
- **Symbol-Feld entfällt am Konto:** UI-Tests/E2E, die auf der Kontokarte `input.card-input-file` in der Tabelle suchen (analog `SecurityCategoryCardSymbolPlaywrightTests`), wären betroffen — der Upload wandert in die Symbol-Infobox (anderes Markup). Bestehender Test betrifft nur die Security-Category-Karte → unverändert; für die Kontokarte ist ein neuer E2E geplant.
- **Diagrammdatenbasis wechselt von `PostingAggregates` zu `Postings` (BookingDate):** Werte können von der alten Netto-Anzeige abweichen, wenn `BookingDate != ValutaDate` (der alte `GetAsync` filtert nicht auf `DateKind` und summiert ggf. beide DateKind-Zeilen — als bestehende Beobachtung dokumentiert, kein Fix in diesem Scope).
- **Katalog-GUIDs in `SymbolAttachmentId`:** `AttachmentsPanel`/„Symbole"-Kategorie listen keine Katalog-Symbole (kein Attachment-Record); `DeleteAsync` des Kontos löscht nichts für Katalog-GUIDs (kein Attachment) — kein Aufräumen nötig. `SetSymbolAttachmentAsync` prüft keine Existenz → Verhalten unverändert.
- **Neue Razor-Markups** (Infoboxen, Picker, Preview): `RazorRootAbsolutePathTests` prüft automatisch auf root-absolute `href`/`src` — alle URLs relativ (`api/attachments/...`, `icons/sprite.svg#...`).
- **Globaler Symbol-Pool:** AGENT.md verlangt Doku in Entität + `Docs/` → XML-Doku an `StandardSymbolCatalog`/`Account.SymbolAttachmentId` + Abschnitt in `Docs/development.md`.

## Umsetzungsreihenfolge

1. **Shared-Bausteine:** `RuleBoundAccountTypes`, `AggregateSplitPointDto`, `AggregateSplitSeriesDto`, `StandardSymbolCatalog`/`StandardSymbolEntry`, `AccountUpdateRequest.ConfirmRuleBoundTypeChange`, `IApiClient.Accounts_GetAggregateSplitAsync` + `ApiClient`-Implementierung.
   - Voraussetzungen: Keine.
2. **Split-Endpunkt:** `IPostingTimeSeriesService.GetMonthlySplitAsync`, Implementierung in `PostingTimeSeriesService`, `PostingsController`-Endpunkt `api/accounts/{id}/aggregates/split`.
   - Voraussetzungen: Schritt 1 (DTOs).
3. **Typwechsel-Serverpfad:** `IAccountService.UpdateAsync`-Signatur, `AccountService`-Guard + `SetType`, `AccountsController` Durchreichung + 400-Mapping, `FmAccountsManageTool` (Schema + Handler), `StubAccountService` und betroffene Test-Mocks nachziehen.
   - Voraussetzungen: Schritt 1 (`RuleBoundAccountTypes`, Request-Feld).
4. **Standard-Symbolkatalog:** `wwwroot/icons/symbols/` Assets anlegen, `AttachmentsController.DownloadAsync` Katalog-Short-Circuit.
   - Voraussetzungen: Schritt 1 (`StandardSymbolCatalog`).
5. **Darstellungsmodelle:** `CardRow`, `CardField.Icon`/`InfoText`, `CardRecord.Rows`, `CardInfoBoxKind`, `InfoValueTone`, `InfoBoxEntry`, `CardInfoBox`/`KeyValueInfoBox`/`SymbolInfoBox`, `ChartDataKind`, `ChartLegendItem`, `ChartTotalItem`; `EnumCoverageTests` ergänzen.
   - Voraussetzungen: Keine.
6. **Diagramm-Erweiterung:** `AggregateBarChartViewModel` (`DataKind`, `Legend`, `Totals`, `TimeSeriesPoint`-Member, `LoadAsync`-Multi-Pfad) + `AggregateBarChart.razor` (Multi-Rendering, Legende, Summenwerte, resx).
   - Voraussetzungen: Schritte 2, 5.
7. **Infobox-/Panel-Rendering:** `BaseCardViewModel.InfoBoxes`, `GenericCardPage.razor` (`Rows`/Icons/`InfoText`), `CardPage.razor` (Flex-Layout), `CardInfoBoxes.razor`, `SymbolPreviewPanel.razor`, `StandardSymbolPickerPanel.razor`.
   - Voraussetzungen: Schritte 4, 5.
8. **`BankAccountCardViewModel`:** Rows/Icons/InfoText, `AccountType` editierbar, Symbol-Feld entfernen, `InfoBoxes` befüllen (Split-Daten via `IApiClient`), `ChartViewModel` auf Multi-Modus, Sicherheitsabfrage in `SavePendingAsync`, `ConfirmRuleBoundTypeChange` senden.
   - Voraussetzungen: Schritte 3, 6, 7.
9. **Ressourcen:** Neue Keys in `Pages.resx`/`Pages.de.resx`/`Pages.en.resx` (+ `AggregateBarChart`-resx); `Docs/development.md`-Abschnitt zum Katalog + XML-Doku.
   - Voraussetzungen: Schritte 5–8 (Key-Namen feststehend).
10. **Unit-/bUnit-/Integrationstests** gemäß Testabschnitt.
    - Voraussetzungen: Schritte 1–9.
11. **E2E-Tests** gemäß Testabschnitt.
    - Voraussetzungen: Schritte 1–10.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `UpdateAsync_ShouldApplyType_WhenUnbound` | `AccountServiceTests` | Giro→Savings ohne Flag persistiert Typ (`Account.SetType` aufgerufen) |
| `UpdateAsync_ShouldRejectRuleBoundTypeChange_WithoutConfirmation` | `AccountServiceTests` | Giro→CreditCard ohne Flag → `InvalidOperationException`; CreditCard→Giro ebenso |
| `UpdateAsync_ShouldApplyRuleBoundTypeChange_WithConfirmation` | `AccountServiceTests` | Wechsel mit `confirmRuleBoundTypeChange: true` persistiert |
| `RuleBoundAccountTypes_IsRuleBound` | neue Klasse (z. B. `Accounts/RuleBoundAccountTypesTests`) | `CreditCard` = true, `Giro`/`Savings` = false |
| `GetMonthlySplitAsync_ShouldSplitBySign_AndComputeMonthAndYtd` | `PostingTimeSeriesServiceTests` | Income/Expense je Monat, laufender/Vormonat, YTD, `PreviousMonth* = null` ohne Daten |
| `GetMonthlySplitAsync_ShouldReturnNull_WhenForeignOwned` | `PostingTimeSeriesServiceTests` | Owner-Check |
| `SplitEndpoint_ShouldReturnSummary` / `_404_ForeignAccount` | `FinanceManager.Tests.Integration` (ApiClient-Tests) | Endpunkt liefert DTO; Fremdkonto → 404 |
| `UpdateAccount_ShouldPassType_AndRejectUnconfirmedRuleBound` | `FinanceManager.Tests.Integration` | PUT mit Typ + Flag → 200/persistiert; ohne Flag bei Regelbeteiligung → 400 `Err_AccountTypeChangeRequiresConfirmation` |
| `Download_ShouldServeStandardSymbol_ForCatalogId` | `FinanceManager.Tests`/`Integration` (AttachmentsController) | Katalog-GUID → 200 + Asset-Bytes; normale GUIDs unverändert |
| `Save_TypeChangeToCreditCard_ShowsConfirmation` / `_Cancelled_SkipsUpdate` / `_ToSavings_NoConfirmation` | `AccountDetailViewModelTests` | `IConfirmationService`-Mock: Dialog nur bei Regelbeteiligung; Abbruch → kein `UpdateAccountAsync`; `ConfirmRuleBoundTypeChange` im Request |
| `Load_ShouldBuildRowsAndInfoBoxes` | `AccountDetailViewModelTests` | `CardRecord.Rows` (1/2-Attribut-Zeilen, Icons); `InfoBoxes` = Kennzahl + Symbol (Bestand), keine Symbol-Box bei Neuanlage |
| `KeyValueInfoBox_ComputesMonthDelta` | `AccountDetailViewModelTests` | Differenz/Prozent aus Split-Daten; Vormonat `null` → kein Prozent; Vormonat 0 → kein Prozent |
| `CardFieldKind_...` / `CardInfoBoxKind_Values` / `InfoValueTone_Values` / `ChartDataKind_Values` | `EnumCoverageTests` | Neue Enum-Memberlisten |
| `GenericCardPage_RendersRows_WithIconsAndInfoText` | `CardPageTests` (bUnit) | Zeilenstruktur, Icon-`<use>`, `InfoText`; `Rows == null` → Tabelle wie bisher |
| `CardInfoBoxes_RendersKeyValueAndSymbol` / `_SymbolMenu_Actions` | neue bUnit-Klasse | Rendering je `Kind`; Menü sichtbar/nicht sichtbar je Flags; Upload ruft `OnUploadAsync` |
| `AggregateBarChart_MultiSeries_RendersLegendAndTotals` | `AggregateBarChartTests` (bUnit, neu) | Legende, zwei Balken/Punkt (pos/neg), Summenwerte, `LongText`-Tooltip |
| `McpAccountsManage_Update_PassesTypeAndConfirm` | `McpMasterDataWriteToolsTests` | `accountType`+`confirmAccountTypeChange` werden durchgereicht, Audit-Feld |
| `Update_RuleBoundTypeChange_WithConfirmation_Applies` | `McpAccountsManageTypeChangeTests` (neu, `FinanceManager.Tests.Integration`, erbt `McpIntegrationTestBase`) | Reale Protokollabnahme per `tools/call` auf `fm_accounts_manage`: `update` eines Giro-Kontos mit `accountType: "CreditCard"` + `confirmAccountTypeChange: true` → `structuredContent.applied == true`, `changedFields` enthält `AccountType`, `account.accountType == "CreditCard"` (Setup: `Auth_RegisterAsync` + `CreateAccountAsync`, PAT `level: 3`/`approvalMode: 1` wie `McpSavingsPlanLinkTests`) |
| `Update_RuleBoundTypeChange_WithoutConfirmation_ReturnsToolError` | `McpAccountsManageTypeChangeTests` | `tools/call` `update` Giro→CreditCard ohne Flag → `result.isError == true` (ToolError `Err_Mcp_InvalidArguments`, Meldung nennt Bestätigungspflicht; `CallToolAsync` wirft nicht, da Tool-Fehler als `isError`-Result kommen — Assertion auf `isError` + `content[0].text`); anschließend CreditCard→Giro ohne Flag → ebenso `isError`; beide Male bleibt `Account.Type` unverändert (DB-Nachprüfung) |
| `Update_UnboundTypeChange_WithoutConfirmation_Applies` | `McpAccountsManageTypeChangeTests` | `tools/call` `update` Giro→Savings ohne Flag → `applied == true` — Flag nur bei Regelbeteiligung erforderlich |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `AccountServiceTests` (Update-Aufrufe) | `UpdateAsync`-Signatur (+`type`, +`confirmRuleBoundTypeChange`) |
| `StubAccountService` | Signatur `IAccountService.UpdateAsync` |
| `McpMasterDataWriteToolsTests` (Z. 576 u. a.) | `UpdateAsync`-Mock-Signatur |
| `AccountDetailViewModelTests` | Symbol-Feld entfällt aus `Fields`; `AccountType` nun editierbar; `ChartViewModel`-Konfiguration (MultiSeries/take) |
| `PostingTimeSeriesServiceTests` | ggf. neue Aufrufe/Konstruktor — Erweiterung additiv, Anpassung nur falls Setup geteilt |
| `ListNavigationPlaywrightTests` (Z. 277) | `AccountUpdateRequest` mit neuem Member — nur falls positionale Argumente betroffen (append-only → keine Anpassung nötig, verifizieren) |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Kontodetailseite zeigt Panel mit Zeilenstruktur/Icons, Kennzahl- und Symbol-Infobox sowie Monatsdiagramm mit Legende und Jahressummen | `AccountCardUxPlaywrightTests.AccountCard_ShowsEnrichedLayout` | Akzeptanzszenario 1 | Gesamter Render-Stack (VM→Component→Serverdaten) nur e2e prüfbar |
| Pflicht | Typwechsel Giro→CreditCard: Sicherheitsabfrage → Bestätigen → Typ persistiert | `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToCreditCard_ConfirmsAndPersists` | Szenario 2 | Dialogfluss + Server-Durchreichung über echte UI |
| Pflicht | Typwechsel Giro→CreditCard: Abbrechen → kein Update, Typ unverändert | `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToCreditCard_Cancel_SkipsSave` | Szenario 4 | Negativpfad der Bestätigung |
| Pflicht | Typwechsel Giro→Savings: keine Abfrage, direkte Persistenz | `AccountCardUxPlaywrightTests.AccountCard_TypeChangeToSavings_NoConfirmation` | Szenario 3 | Regelbeteiligung korrekt eingegrenzt |
| Pflicht | Symbol-Kontextmenü: „Standardbild wählen" → Picker → Katalog-GUID als `SymbolAttachmentId`, Bild rendert | `AccountCardUxPlaywrightTests.AccountCard_StandardSymbol_AssignsCatalogId` | Szenario 5 | Katalog-Endpunkt + Picker-Overlay (geometrische Assertion: Inhalt innerhalb Dialog) |
| Pflicht | Symbol-Kontextmenü: „Anzeigen" → Preview-Overlay mit Bild; „Bild hochladen" → Upload persistiert | `AccountCardUxPlaywrightTests.AccountCard_SymbolMenu_ViewAndUpload` | Szenario 5 | Overlay-Geometrie + Upload-Fluss (Referenz `PostingRulesOverlay_OpensAndCloses_ViaRibbon`, `SecurityCategoryCardSymbolPlaywrightTests`) |
| Pflicht | Neuanlage: keine Symbol-/Kennzahl-Infobox; Speichern erzeugt Konto mit gewähltem Typ | `AccountCardUxPlaywrightTests.AccountCard_New_NoInfoBoxes_SavesType` | Szenario 6 | Fehlende-Objekte-Festlegung |
| Pflicht | Bestandskonto ohne Buchungsdaten (`AccountsApiSeedHelper.CreateAccountWithBalanceAsync` ohne `SeededPosting`): Kennzahl-Box zeigt Saldo + definierten Leerzustand statt Prozent, Diagramm den `nodata`-Zustand | `AccountCardUxPlaywrightTests.AccountCard_NoPostings_ShowsDefinedEmptyStates` | Szenario 7 | UI-sichtbarer Leerzustand (`null`-Semantik → gerendertes „keine Vergleichsdaten" + `nodata`) nur über den echten Render-Stack prüfbar |
| Pflicht | API: PUT Typwechsel zu CreditCard ohne `ConfirmRuleBoundTypeChange` → 400 `Err_AccountTypeChangeRequiresConfirmation`; MCP: `tools/call` Typwechsel ohne `confirmAccountTypeChange` → `isError`/`Err_Mcp_InvalidArguments` | `AccountCardUxPlaywrightTests`/`Integration` (`UpdateAccount_ShouldPassType_AndRejectUnconfirmedRuleBound`, `McpAccountsManageTypeChangeTests`) | Szenario 9 | Serverseitige Absicherung ohne UI |
| Empfohlen | Regression: Kontakt-Detailseite und `HomeKpiGrid` unverändert | bestehende `CardResetPlaywrightTests`/Home-Tests + Kurz-Assertion in `AccountCardUxPlaywrightTests` | Szenario 8 | Rückwärtskompatibilität des Vertrags |

Bestehende E2E-Tests, die angepasst werden müssen: Keine — betroffene Suites werden vorab auf Bruch geprüft (`CollectionAccountPlaywrightTests`, `AccountsOverviewStatisticsPlaywrightTests` rendern die Karte ggf. implizit und bleiben kompatibel, da `Fields` weiter existiert).

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: angereicherte Kontodetailseite | Nutzer öffnet `card/accounts/{id}` | Konto existiert; Buchungen im laufenden und Vormonat sowie YTD | Seite lädt VM → Panel-Rows, Infoboxen, Split-Endpunkt | Stammdatenpanel mit 1/2-Attribut-Zeilen + Icons; Kennzahl-Box mit Saldo, Vormonats-Änderung (Betrag + %, 1 Dezimalstelle), Monatssummen; Symbol-Box (Bild oder Platzhalter); Monatsdiagramm Einnahmen/Ausgaben mit Legende + Jahressummen (lfd. Kalenderjahr) | E2E `AccountCard_ShowsEnrichedLayout` |
| 2 | Typwechsel auf regelgebundenen Typ | Nutzer ändert `AccountType` Giro→CreditCard, klickt Speichern | Bestandskonto, Typ `Giro` | Pending → `SavePendingAsync` → `ConfirmAsync` (Warning, fallbezogener Text) → Bestätigen → `UpdateAccountRequest` mit `ConfirmRuleBoundTypeChange` → `Account.SetType` | Sicherheitsdialog mit Erklärung der Split-Pflicht; nach Bestätigung gespeichert, Karte zeigt neuen Typ | E2E `..._ConfirmsAndPersists`; Unit/BUnit-Mock-Tests |
| 3 | Typwechsel ohne Regelbeteiligung | Nutzer ändert Giro→Savings, speichert | Bestandskonto, Typ `Giro` | Speichern → direkter Update-Call (kein Dialog) | Typ persistiert ohne Unterbrechung | E2E `..._NoConfirmation` |
| 4 | Abbruch der Sicherheitsabfrage | Nutzer ändert Typ auf CreditCard, speichert, klickt Abbrechen | Bestandskonto, Typ `Giro` | Dialog → `false` → kein API-Call | Kein Update; Pending-Werte bleiben (Save bleibt aktiv, Zurücksetzen möglich) | E2E `..._Cancel_SkipsSave`; Unit-Test |
| 5 | Symbol-Interaktionen | Nutzer klickt Symbolbild in der Infobox | Bestandskonto mit/ohne Symbol | Kontextmenü → „Anzeigen" (Preview-Overlay, groß), „Standardbild wählen" (Picker → Katalog-GUID → `SetAccountSymbolAsync`), „Bild hochladen" (`ValidateSymbolAsync`-Fluss) | Overlay öffnet in voller Größe; Katalogsymbol erscheint in Box und über `api/attachments/{guid}/download`; Upload ersetzt Symbol | E2E `..._StandardSymbol_AssignsCatalogId`, `..._SymbolMenu_ViewAndUpload` (geometrische Assertions) |
| 6 | Neuanlage | Nutzer öffnet `card/accounts/new` | Kein Konto-Objekt (`Id == Guid.Empty`) | Karte lädt leere Felder | Panel editierbar; **keine** Symbol- und Kennzahl-Infobox; Speichern legt Konto mit gewähltem Typ an | E2E `..._New_NoInfoBoxes_SavesType` |
| 7 | Konto ohne Buchungsdaten | Konto ohne Postings (neu angelegt) | Bestandskonto, keine `Postings` | Seite lädt → Split-Endpunkt liefert leere `Points`, `PreviousMonth* = null` | Kennzahl-Box zeigt Saldo, „keine Vergleichsdaten" statt Prozent; Diagramm zeigt `nodata`-Zustand | Unit-Test + E2E `AccountCard_NoPostings_ShowsDefinedEmptyStates` |
| 8 | Rückwärtskompatibilität | Nutzer öffnet `card/contacts/{id}` bzw. Home | andere Card-VMs/`HomeKpiGrid` | Rendering ohne `Rows`/`InfoBoxes`/`MultiSeries` | Unverändertes altes Layout/Diagramm | Bestehende bUnit/E2E + Kurz-Assertion |
| 9 | Serverseitige Absicherung | API/MCP-Client sendet PUT Typwechsel zu/aus `CreditCard` ohne Flag | Bestandskonto | Guard in `AccountService.UpdateAsync` → `InvalidOperationException` | HTTP 400 `Err_AccountTypeChangeRequiresConfirmation`; MCP → `Err_Mcp_InvalidArguments` | Integration `UpdateAccount_ShouldPassType_AndRejectUnconfirmedRuleBound` (REST-PUT) + `McpAccountsManageTypeChangeTests` (echte `tools/call`-Aufrufe) |

## Offene Punkte

Keine. Die offenen Fragen des Issues wurden als „Getroffene Arbeitsannahmen" (s. o.) geschlossen; eine synchrone Klärung war nicht möglich — Entscheidungen folgen den Issue-Annahmen und werden dem Anwender per Issue-Kommentar gemeldet.

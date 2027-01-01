← [Zurück zur Übersicht](index.md)

# Konten und Buchungen — Technischer Ablauf

## Übersicht

Die Bankkonto-Karte (`card/accounts/{id}`, `BankAccountCardViewModel`) nutzt die erweiterte generische Karteninfrastruktur: `CardRecord.Rows` strukturiert das Stammdatenpanel (Feld-Icons als Leading-Icons innerhalb der Eingabefeld-Box), `BaseCardViewModel.InfoBoxes` trägt die typisierten Info-Boxen — die titellose Kennzahl-Box (`KeyValueInfoBox` mit `TitleResourceKey = string.Empty`) und „Symbol" (`SymbolInfoBox`, zentriert) —, und der `AggregateBarChartViewModel` läuft im `ChartDataKind.SingleSeriesFromSplit`-Modus gegen den Split-Aggregat-Endpunkt (zwölf-Monats-Jahresfenster mit Netto-Balken, Panel-Darstellung, Summen-Kacheln, mobile Balkenausdünnung ohne Scrollbalken). Hinzu kommt der änderbare `AccountType` mit UI-Sicherheitsabfrage und serverseitigem Guard. Alle Erweiterungen sind opt-in — die übrigen Karten-ViewModels bleiben auf dem `SingleSeries`-/Flachlayout-Vertrag; `MultiSeries` bleibt im Vertrag, wird derzeit aber nicht verwendet.

Unabhängig davon zentralisiert `PostingReversalService` die Stornierung vollständiger Buchungsgruppen für UI, REST-API und MCP. Er löst den Besitzer über alle vorhandenen Referenzen der Gruppe auf, validiert die Bankbuchung als Grundlage des Abstimmungsentwurfs und sichert die endgültige Zustandsänderung atomar gegen gleichzeitige Doppelstornos ab.

## Ablauf

### 1. Anzeige der Kontodetailseite

`CardPage` löst die Route über den `CardViewModelResolver` zu `BankAccountCardViewModel` auf und ruft `LoadAsync(id)`.

Beteiligte Komponenten:
- `BankAccountCardViewModel.LoadAsync` — lädt das Konto (`IApiClient.GetAccountAsync`), die Kontierungsregeln (`LoadPostingRulesAsync`) und fehlertolerant die Split-Aggregate (`IApiClient.Accounts_GetAggregateSplitAsync`); bei `Guid.Empty` (Neuanlage) wird ein Platzhalter-`AccountDto` ohne Info-Boxen aufgebaut.
- `BankAccountCardViewModel.BuildInfoBoxes` — befüllt `InfoBoxes`: `KeyValueInfoBox` mit leerem `TitleResourceKey` (titellos; Hauptwert `Account.CurrentBalance`, `InfoText` mit Monatsdelta, `Entries` mit den Monatsnettowerten) und — nur bei `Id != Guid.Empty` — die `SymbolInfoBox` mit `SymbolAttachmentId` und den Callbacks `OnViewRequested`/`OnUploadAsync`/`OnUploadFailedAsync`/`OnChooseStandardRequested`.
- `BankAccountCardViewModel.BuildCardRecordsAsync` — liefert `CardRecord` mit flacher `Fields`-Liste **und** `Rows` (sieben Felder in fünf Zeilen: `[Name, Typ]`, `[IBAN]`, `[Bankkontakt]`, `[Sparplanangabe]`, `[Wertpapierabwicklung, Sammelkonto]`; kein Saldo-Feld — der Saldo lebt ausschließlich in der Kennzahl-Box). `CardField.Icon` = Sprite-Id, `CardField.InfoText` = Zusatztext/Resource-Key: `Card_FieldInfo_AccountType_RuleBound` bei regelgebundenem Typ, `Contact.Description` als Rohtext am Bankkontakt-Feld (nur `Name` und `Description` des Kontakts werden ausgewertet). Ein Pending-Wert auf einen anderen Kontakt setzt den `InfoText` auf `null` (stillSameContact-Regel gegen `_loadedBankContactName`/`_loadedBankContactDescription`, in `BuildCardRecordsAsync`, `ValidateFieldValue` und `ValidateLookupField`).
- `CardPage.razor` — Flex-Container: `GenericCardPage` (Hauptspalte) + `CardInfoBoxes` (Seitenspalte nur bei `InfoBoxes.Count > 0`); `flex-wrap` bricht die Seitenspalte auf schmalen Viewports unter das Panel.
- `GenericCardPage.razor` — rendert `CardRecord.Rows` (1–2 Zellen je Zeile; `.card-cell-label` = Label-Text ohne Icon; `.card-cell-value` umschließt `RenderEditableField` in `.card-field-wrap` mit `svg.card-field-icon` vor `.card-field-control`, danach `InfoText`); bei `Rows == null` unverändert die `<table>` über `Fields`. Styling von `.card-field-wrap` in `app.css` (Rahmen/Hintergrund der Feld-Box, Descendant-Reset der enthaltenen `input`/`select`, Fokus-Ring via `:focus-within`).
- `CardInfoBoxes.razor` — generischer `Kind`-Switch über `CardInfoBox` (`KeyValue`/`Symbol`); der `<h5>`-Titel wird nur bei nicht-leerem `TitleResourceKey` gerendert, der Hauptwert läuft mit 1.6 rem, `.card-infobox-entries` trägt den dunklen Eintragsblock (`--bg-alt`), das Symbol ist zentriert (`margin:0 auto`); hostet das Symbol-Kontextmenü inkl. `InputFile` (10-MB-Clientlimit).

### 2. Diagramm-Datenbeschaffung (Split-Endpunkt, Jahresfenster)

`BankAccountCardViewModel.ChartViewModel` erzeugt einen `AggregateBarChartViewModel` auf `api/accounts/{id}/aggregates/split` mit `DataKind = SingleSeriesFromSplit`, `HideIntervalSelector = true`, `take = 36`, `RenderAsPanel = true`, `TitleIcon = "chart"`, `ThinBarsOnNarrow = true`, `TotalIconSymbols = ["download", "upload"]` und den Farben `PositiveColor = #34d399` / `NegativeColor = #f87171`.

- `AggregateBarChartViewModel.LoadAsync` — ruft `GET {endpoint}?period=Month&take=36` und verzweigt bei `DataKind == SingleSeriesFromSplit` in `LoadSingleSeriesFromSplitAsync`.
- `AggregateBarChartViewModel.LoadSingleSeriesFromSplitAsync` — deserialisiert `AggregateSplitSeriesDto` und bildet ein festes Zwölf-Monats-Kalenderjahr-Fenster: Referenzdatum aus der Zeit-Seam `UtcNowProvider()` (Default `DateTime.UtcNow`, für Tests ersetzbar); `referenceYear = now.Year`, bei `now.Month == 1` das Vorjahr. Pro Monat ein `TimeSeriesPoint` mit `Amount = Income + Expense` (Netto; fehlende/zukünftige Monate = 0), `Amounts = null` (Einzelbalken-Rendering), `ShortLabel` = abgekürzter Monatsname (Januar mit Jahreskürzel ` yy`), `LongText` = Tooltip mit Datum und beiden Einzelwerten. `Legend` bleibt `null` — keine Legende.
- `Totals` — zwei `ChartTotalItem`s: Titel aus `TotalTitleResourceKeys` (`Chart_Total_YearIncome`/`Chart_Total_YearExpense`) mit `{0}` = `referenceYear`, `Value` = Σ der zwölf Fenster-Monate (Einnahmen/Ausgaben), `ValueTone` Positive/Negative, `IconSymbol` aus `TotalIconSymbols`. `InfoText` = prozentuale Veränderung gegen das Vorjahr (Format `TotalInfoResourceKey`, Default `Chart_Total_Info_VsPriorYear`), berechnet aus den zwölf Monaten vor dem Fenster in derselben Response; `null` — und damit kein `.total-info`-Element — bei fehlenden Vorjahrespunkten oder Vorjahressumme `0` (kein Prozentwert auf Basis 0).
- `PostingsController.GetAccountAggregateSplit` — `GET api/accounts/{accountId:guid}/aggregates/split` (`take` Default 36, Clamp 1–200; `maxYearsBack` Clamp 1–10) → `IPostingTimeSeriesService.GetMonthlySplitAsync`; `404` bei Fremdbesitz.
- `PostingTimeSeriesService.GetMonthlySplitAsync` — Besitzerprüfung (`IsOwnedAsync`), dann `GroupByMonth` auf `_db.Postings` (`Kind`, `AccountId`), gruppiert nach `BookingDate`-UTC-Monat: `Income = Σ Amount > 0`, `Expense = Σ Amount < 0`; die `take` jüngsten Monate aufsteigend plus Summen des laufenden/vorangegangenen UTC-Kalendermonats und YTD des laufenden Kalenderjahres (Fenster bis `DateTime.UtcNow`; `PreviousMonth*` = `null` ohne Vormonatsdaten). `take = 36` deckt Fenster- und Vorjahresmonate ab.
- `AggregateBarChart.razor` — im Panel-Modus (`RenderAsPanel`) umschließt `.chart-panel` den Inhalt mit `.chart-panel-header` (`svg`-Icon `icons/sprite.svg#{TitleIcon}` + `h4.chart-title`). Einzelbalken (`Amounts == null`) rendern je Vorzeichen in `.bar-row pos`/`neg` ober-/unterhalb der Nulllinie; Tooltip aus `LongText`, Achsenlabel aus `ShortLabel`. `.chart-totals` liegt unterhalb des Panels; jeder `.chart-total` ist eine eigene Karte mit `.total-icon` (falls `IconSymbol`) + `.total-body` (`.total-title`, `.total-value`, optional `.total-info`). Bei `ThinBarsOnNarrow` trägt der Wrapper die Klasse `thin-bars`, der Track rendert ohne `.bars-scroll`/`min-width` in `.bars-track-outer`, und `@container`-Stufen in `app.AggregateBarChart.css` blenden `.bar-cell`-/`.lbl`-Positionen aus (< 30 rem jede zweite außer der letzten → sieben Monate, < 18 rem jede dritte plus letzte → vier Monate); Charts ohne Opt-in behalten `.bars-scroll` + `GetBarTrackMinWidth()` als horizontalen Scroll-Fallback. `HomeKpiGrid.razor` setzt `ThinBarsOnNarrow = true` auf seinen drei `AggregateBarChartViewModel`-Instanzen (bewusste Änderung: Ausdünnung statt Scrollbalken).

### 3. Kontotyp-Wechsel an einem Bestandskonto

1. Nutzer ändert das Feld `Card_Caption_Account_Type` → `ValidateFieldValue` merkt den Pending-Wert und setzt `InfoText` live (regelgebunden ja/nein).
2. `SavePendingAsync` → `BuildDto` parst den effektiven Typ über `TryParseAccountType` (Enum-Name oder lokalisierte Bezeichnung `EnumType_AccountType_*`).
3. Nur bei geändertem Typ **und** `RuleBoundAccountTypes.IsRuleBound(alt) || IsRuleBound(neu)`: `IConfirmationService.ConfirmAsync` mit `Confirmation_AccountTypeChange_Title` und richtungsabhängiger Message (`_ToRuleBound_Message`/`_FromRuleBound_Message`), `ConfirmationSeverity.Warning`, `MessageArgs` = lokalisierte Typnamen. Abbruch → Rücksprung ohne API-Call (Pending-Werte bleiben erhalten).
4. Bestätigt → `AccountUpdateRequest(..., Type, ..., ConfirmRuleBoundTypeChange: true)` → `PUT api/accounts/{id}` → `AccountsController.UpdateAsync` → `IAccountService.UpdateAsync` → Guard → `Account.SetType(type)` → `SaveChangesAsync`.
5. `RuleBoundAccountTypes` (`FinanceManager.Shared/Dtos/Accounts/`) ist die zentrale Menge regelgebundener Typen (aktuell `{ CreditCard }`) — gemeinsame Quelle für UI-Abfrage, Server-Guard und MCP-Schematext.

```mermaid
flowchart TD
    A[Typ geändert + Speichern] --> B{Typ != gespeicherter Typ?}
    B -- Nein --> C[Update ohne Flag]
    B -- Ja --> D{Quell- oder Zieltyp regelgebunden?}
    D -- Nein --> C
    D -- Ja --> E[ConfirmAsync: Sicherheitsabfrage]
    E -- Abbrechen --> F[Abbruch, Pending-Werte bleiben]
    E -- Bestätigen --> G[PUT mit ConfirmRuleBoundTypeChange=true]
    C --> H[AccountService.UpdateAsync]
    G --> H
    H --> I{Regelbeteiligung und kein Flag?}
    I -- Ja --> J[InvalidOperationException → HTTP 400 Err_AccountTypeChangeRequiresConfirmation]
    I -- Nein --> K[Account.SetType + SaveChanges]
```

### 4. Symbol-Infobox: Kontextmenü-Aktionen

1. Klick auf das Symbolbild (oder den Sprite-Platzhalter `PlaceholderSymbol = "image"`) → `CardInfoBoxes` öffnet das Popover-Menü; Sichtbarkeit der Einträge über `ShowView`/`AllowUpload`/`AllowStandard`.
2. „Anzeigen" → `OnViewRequested` → `RaiseUiActionRequested("ViewSymbol", UiOverlaySpec)` → `OverlayHost` rendert `SymbolPreviewPanel.razor` (große Ansicht über `api/attachments/{id}/download`).
3. „Bild hochladen" → `InputFile` → `OnUploadAsync` → `ValidateSymbolAsync` (bestehender `ISymbolAssignableCard`-Fluss: `Attachments_UploadFileAsync` mit `AttachmentRole.Symbol` → `AssignNewSymbolAsync` → `SetAccountSymbolAsync`/`ClearAccountSymbolAsync` → `InitializeAsync`).
4. „Standardbild wählen" → `OnChooseStandardRequested` → `UiOverlaySpec` für `StandardSymbolPickerPanel.razor` (Raster aus `StandardSymbolCatalog.Entries`) → `OnPickAsync` → `AssignNewSymbolAsync(katalogGuid)` → `SetAccountSymbolAsync` speichert die Katalog-GUID als `SymbolAttachmentId`.
5. `AttachmentsController.DownloadAsync` prüft vor jeder Benutzer-/Token-Logik `StandardSymbolCatalog.TryGetEntry(id)` und liefert bei Katalog-IDs die statische Datei aus `IWebHostEnvironment.WebRootPath` (`PhysicalFile`, Content-Type aus der Dateiendung) — anonym, ohne Attachment-Datensatz.

### 5. MCP-Pfad (`fm_accounts_manage`, Operation `update`)

`FmAccountsManageHandler.UpdateAsync` liest `accountType` (optional, Default = gespeicherter Typ) und `confirmAccountTypeChange` (Default `false`). Ändert sich der Typ, wird zusätzlich das Schreibrecht des **Ziel**-Scopes geprüft (`RequireRecordWritableAsync` mit `McpRecordContext.AccountTypeValue = neuer Typ`). Der Handler reicht Typ und Flag an `IAccountService.UpdateAsync`; die Änderung landet als `AccountType`-Eintrag in der `McpAuditFieldChange`-Liste. Eine abgelehnte Regeländerung (`InvalidOperationException`) wird als `Err_Mcp_InvalidArguments` beantwortet.

### 6. Stornierung einer vollständigen Buchungsgruppe

Der Storno-Pfad wird über die Ribbon-Aktion `Reverse`/`Stornieren` in `PostingsCardViewModel`, über `POST /api/postings/{id}/reverse` oder über das genehmigungspflichtige MCP-Werkzeug `fm_posting_reverse` ausgelöst. Alle drei Einstiege benutzen denselben `IPostingReversalService`; die eigentliche Fachlogik liegt ausschließlich in `PostingReversalService`.

#### 6.1 UI-Einstieg: Klickzeit-Validierung, Bestätigung und transienter Kontoauszug-Link

1. `PostingsCardViewModel.GetRibbonRegisterDefinition` hält die Ribbon-Aktion `Reverse`/`Stornieren` in allen fachlichen Dauerzuständen sichtbar und aktiv — auch bei bereits stornierten Buchungen, Gegenbuchungen und fachlich nicht stornierbaren Buchungen. `actionsDisabled` bleibt auf die transienten Zustände `Posting == null` und laufender Gesamtvorgang (`_reverseInProgress`) beschränkt; die Tooltips `Ribbon_Reverse_Tooltip_Loading` und `Ribbon_Reverse_Tooltip_InProgress` erklären ausschließlich diese vorübergehenden Zustände.
2. Nach dem `Posting == null`-Guard setzt `ReverseAsync` die `Interlocked`-Reentrancy-Sperre. Dadurch enden parallele Ribbon-Aufrufe bereits während der Validierung inert und erzeugen weder eine zweite Validierung noch einen zweiten Dialog oder Reverse-Aufruf. Erst danach ruft `ValidateReversalForUiAsync` `IApiClient.Postings_ValidateReversalAsync(Id)` auf; es gibt keine Validierung beim Laden der Karte. Der `finally`-Block gibt die Sperre in jedem Abschluss frei und aktualisiert das Ribbon erneut, sodass die Aktion nach einer negativen oder fehlerhaften Validierung wieder aktiv ist.
3. Liefert die Validierung `IsValid == false`, bildet `MapReversalValidationErrorKey` den ersten `ErrorKinds`-Eintrag auf einen lokalisierten Karten-Fehler-Key ab: kind-spezifisch für `AlreadyReversed`, `IsReversal`, `PartiallyReversedGroup` und `NoBankDraftSource`, generisch für Existenz-/Besitzklassen, unbekannte Werte, unklassifizierte Ergebnisse und nicht nutzbare Antworten. `SetError` zeigt die lokalisierte Rückmeldung sofort auf der Karte; es folgen weder `ConfirmAsync` noch `Postings_ReverseAsync`. Der rohe Server-Fehlertext wird bewusst nicht angezeigt.
4. Transport-, HTTP-, Abbruch- und JSON-Fehler des Validierungsaufrufs (`HttpRequestException`, `TaskCanceledException`, `JsonException`) sowie ein `null`-Ergebnis degradieren auf dieselbe generische lokalisierte Rückmeldung. Die Spezialisierung `ApiAuthenticationRequiredException` wird nicht gefangen, damit der bestehende Login-Umleitungsmechanismus unverändert greift.
5. Nur bei `IsValid == true` ruft `ReverseAsync` `IConfirmationService.ConfirmAsync` mit `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message` und `ConfirmationSeverity.Warning` auf. Der lokalisierte Dialogtext erklärt die Unwiderruflichkeit, den neu entstehenden offenen Kontoauszug mit den Möglichkeiten „verwerfen“ oder „neu zuordnen und erneut buchen“ sowie den späteren Weg über die Schaltfläche `Kontoauszug`/`Statement draft`. `false` (Abbrechen, Schließen oder Backdrop) beendet den Ablauf zustandsneutral ohne Reverse-API-Aufruf; bei deaktivierter Benutzeroption `ShowConfirmations` liefert der zentrale Dienst sofort `true`.
6. Erst nach dieser positiven Bestätigung ruft `ExecuteConfirmedReverseAsync` `IApiClient.Postings_ReverseAsync(Id)` auf. Bei Erfolg navigiert dieser Ausführungspfad über das UI-Ereignis `NavigateToPosting` zur ersten Id aus `CreatedReversalIds` und hängt `StatementDraftId` als Query-Parameter `statementDraft` an. Bleibt `CreatedReversalIds` leer, wird stattdessen die aktuelle Karte neu geladen.
7. `CardPage` liest den Query-Parameter `statementDraft` und übernimmt ihn nur bei erfolgreichem `Guid.TryParse` und ungleich `Guid.Empty` in `PostingsCardViewModel.ReversalStatementDraftId` — das ist eine syntaktische Validierung des transienten Bezugs, keine erneute serverseitige Existenz- oder Besitzprüfung. Die Linked-Aktion `OpenStatementDraft`/`Kontoauszug` ist ohne diesen syntaktisch gültigen transienten Bezug vollständig verborgen (`UiRibbonAction.Hidden`); mit Bezug öffnet sie anwendungsrelativ `card/statement-drafts/{id}` und hängt die aktuelle Adresse als Rücksprungziel an. Der Parameter überlebt ein erneutes Laden derselben URL, ist aber keine dauerhafte serverseitige Referenz der Gegenbuchung.

#### 6.2 Validierung und Besitzerauflösung

1. `CanReverseAsync` lädt den angefragten `Posting`-Datensatz. Fehlt er, liefert die Methode `ReversalValidationDto(false, …)` mit `ReversalValidationErrorKind.NotFound` statt einer Ausnahme.
2. `GetRelatedPostingsAsync` ergänzt alle Datensätze mit derselben nicht-leeren `GroupId`. Ein Datensatz mit `GroupId == Guid.Empty` bleibt eine einelementige Gruppe.
3. `ResolveGroupOwnersAsync` sammelt die `OwnerUserId` aller `Account`-, `Security`-, `Contact`- und `SavingsPlan`-Entitäten, die vom angefragten Posten oder einem Gruppenmitglied referenziert werden — fail-closed: Jede nicht-leere Referenz muss auf eine existierende Zielentität auflösbar sein; eine nicht mehr vorhandene Zielentität setzt `HasUnresolvableReferences`, statt still übersprungen zu werden. Vorhandene archivierte/inaktive Entitäten liefern weiterhin ihren Besitzer.
4. Nicht vollständig auflösbare Referenzen oder gar kein auflösbarer Besitzer erzeugen `OwnerNotResolvable`; mehrere distinkte auflösbare Besitzer erzeugen `InconsistentOwners`; ein eindeutiger fremder Besitzer erzeugt `NotAuthorized`. Dadurch können kontolose Security-, Contact- und SavingsPlan-Postings validiert werden, ohne dass ihr fehlender `AccountId`-Wert eine Ausnahme auslöst, und eine nicht vollständig prüfbare Gruppe kann niemals die Mutation aller ihrer Mitglieder autorisieren.
5. Danach prüft `CanReverseAsync` den Storno-Zustand (`AlreadyReversed`, `IsReversal`, `PartiallyReversedGroup`). `ResolveReversalStatementDraftSource` muss abschließend ein `PostingKind.Bank` mit `AccountId` in der Originalgruppe finden; sonst lautet die Fehlerart `NoBankDraftSource`.
6. Jede negative Rückgabe enthält aktuell genau eine menschenlesbare Meldung und die indexgleiche Art in `ErrorKinds`. `PostingsController.ValidateReversal` gibt das DTO als HTTP `200` zurück, sodass fachliche Fälle nicht als Serverfehler erscheinen — normalisiert dabei aber die existenz- und besitzklassifizierten Ergebnisse (`NotFound`/`NotAuthorized`/`OwnerNotResolvable`/`InconsistentOwners`) zu einer einheitlichen negativen Antwort mit generischem Text und `ErrorKinds = [NotFound]`, damit keine Existenz-, Besitz- oder Integritätsdetails erprobbar sind; nur fachliche Validierungsfehler eines verifizierbar eigenen Postens behalten ihr Detail.

#### 6.3 Ausführung und atomare Beanspruchung

1. `ReversePostingAsync` lädt zunächst den Posten und dessen Gruppe zur Berechtigungsvorprüfung. Genau ein auflösbarer, aber abweichender Besitzer führt unmittelbar zu `PostingReversalTargetNotVerifiableException`; gemischte Besitzer werden absichtlich der Validierung überlassen und dort fail-closed mit derselben Ausnahme abgelehnt — Existenz und Besitz teilen bewusst eine ununterscheidbare Fehlerrepräsentation.
2. Anschließend läuft dieselbe `CanReverseAsync`-Prüfung. `AlreadyReversed` wird als typsichere `PostingAlreadyReversedException` weitergegeben, alle übrigen Validierungsfehler als `InvalidOperationException`.
3. Erst nach erfolgreicher Validierung beginnt eine Transaktion mit `IsolationLevel.ReadCommitted`. Die dort erneut abgefragten Entitäten kommen wegen der EF-Core-Identity-Map aus demselben Tracking-Kontext; ihre Zustandsprüfungen sind defensive Assertions und keine frische Concurrency-Kontrolle.
4. Für jedes Original erzeugt `CreateReversalPosting` eine Gegenbuchung mit negiertem `Amount`, negierter `Quantity`, denselben Referenzen und `REVERSAL:`-Betreff. Alle Gegenbuchungen teilen eine neue `GroupId` und werden über `SetReversalFor` mit ihrem Original verbunden.
5. `ClaimOriginalPostingForReversalAsync` markiert die Originalposten in deterministischer ID-Reihenfolge. Bei relationalen Providern führt es zusätzlich ein guardiertes `ExecuteUpdateAsync` mit `ReversedByPostingId == null` aus. Nur die Transaktion, die die Zeile zuerst von „nicht storniert“ auf „storniert“ ändert, erhält eine aktualisierte Zeile; der Verlierer eines gleichzeitigen Rennens löst `PostingAlreadyReversedException` aus und wird vollständig zurückgerollt.
6. `ResolveReversalStatementDraftSource` wählt danach die Bankbuchung der Originalgruppe. `CreateReversalStatementDraftAsync` spiegelt deren Konto, Betrag, Datum, Betreff, Empfänger und Beschreibung und übernimmt gruppenbasiert Contact-, SavingsPlan- und Security-Zuordnungen inklusive absoluter Fee-/Tax-Summen.
7. Aus den Bank-Gegenbuchungen bildet der Service signed `AccountBalanceDelta`-Einträge und wendet sie über `AccountBalanceDeltaApplier.ApplyAsync` auf die betroffenen Konten an. Der Helfer nettet mehrere Buchungen desselben Kontos, lädt alle nicht-null verbleibenden Konten zunächst vollständig und führt erst danach je Konto genau eine `AdjustBalance`-Mutation aus; fehlt ein Konto, schlägt der Vorgang vor jeder Saldenänderung fehl. Danach folgen `SaveChangesAsync`, Abstimmungsentwurf und die Aggregatfortschreibung jeder Gegenbuchung über `IPostingAggregateService.UpsertForPostingAsync` sowie ein weiteres `SaveChangesAsync` — alles weiterhin innerhalb derselben Transaktion.
8. Bei mindestens einem Security-Posting invalidiert der Service anschließend den datenbankgestützten Portfolio-Analyse-Cache des Ausführers über `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync` **vor** dem Commit innerhalb derselben Transaktion — ein Cache-Fehler oder Abbruch rollt damit die gesamte Storno-Transaktion zurück, statt ein dauerhaftes Storno mit Fehlerstatus zu hinterlassen. Der Commit ist bewusst die letzte Operation des Transaktionsblocks.
9. Vor der Transaktion wurde ein `UnitOfWorkSnapshot` des Kontexts erfasst. Jeder Fehler im Transaktionsblock führt zum Datenbank-Rollback ohne Abbruchtoken und danach garantiert zu `RestoreAfterRollback`, damit verworfene Posting-, Salden-, Entwurfs- oder Aggregatmutationen nicht im geteilten scoped EF-Kontext verbleiben. SQLite-Lock-Contention beim Transaktionsstart oder in der Ausführung wird danach als `DatabaseConcurrencyConflictException` weitergegeben. Der speicherbasierte Return-Analysis-Cache betroffener Wertpapiere ist kein Teil der Datenbanktransaktion und wird erst nach erfolgreichem Commit invalidiert.

```mermaid
flowchart TD
    A[Reverse angefragt] --> B[Berechtigungsvorprüfung]
    B --> C{Besitzerlage}
    C -- Eindeutig fremd --> X[PostingReversalTargetNotVerifiableException]
    C -- Sonst --> D[CanReverseAsync]
    D --> E{Fachlich zulässig?}
    E -- Nein --> F[ReversalValidationDto mit ErrorKinds]
    E -- Ja --> G[Transaktion beginnen]
    G --> H[Gegenbuchungen erzeugen]
    H --> I[Guardierte Original-Claims]
    I --> J{Alle Claims erfolgreich?}
    J -- Nein --> K[Rollback als AlreadyReversed]
    J -- Ja --> L[Salden-Deltas, Draft und Aggregate schreiben]
    L --> M[Cache invalidieren, dann Commit — beides in derselben Transaktion]
    M -.Fehler.-> N[Rollback plus Tracker-Reset]
    M -.Commit ok.-> O[Return-Cache nach Commit invalidieren]
```

#### 6.4 REST- und MCP-Abbildung

- `PostingsController.ReversePosting` bildet `PostingReversalTargetNotVerifiableException` auf HTTP `404` (Existenznormalisierung: fehlende, fremde und nicht vollständig verifizierbare Posten sind ununterscheidbar), `PostingAlreadyReversedException` auf HTTP `409` und übrige `InvalidOperationException` auf HTTP `400` ab. Die Erkennung erfolgt typsicher über den Ausnahmetyp — nicht über Textbestandteile der frei umformulierbaren Meldung —, sodass Umformulierungen oder Lokalisierung der Meldung die Statusabbildung nicht verändern können. `ValidateReversal` dampft die existenz- und besitzklassifizierten Ergebnisse (`NotFound`/`NotAuthorized`/`OwnerNotResolvable`/`InconsistentOwners`) auf eine einheitliche negative Antwort mit `errorKinds: [NotFound]` ein.
- `PostingsCardViewModel.ReverseAsync` ruft `IApiClient.Postings_ReverseAsync` niemals direkt und ungeprüft auf: Die Methode orchestriert zuerst `Postings_ValidateReversalAsync` und danach die zentrale `IConfirmationService`-Bestätigung wie in Abschnitt 6.1 beschrieben. Nur `ExecuteConfirmedReverseAsync` führt nach erfolgreicher Validierung und positiver Bestätigung den eigentlichen Reverse-Aufruf aus. Bei einer `null`-Reverse-Antwort wird `LastErrorCode`/`LastError` auf der Karte angezeigt, bei einer Ausnahme deren Meldung; in beiden Fällen bleibt die ursprüngliche Karte geöffnet.
- `FmPostingReverseHandler` führt `CanReverseAsync` sowohl beim Einreihen der Genehmigung (`ValidateRequestAsync`) als auch erneut bei der Ausführung aus. Die Klassifikation der Validierung nutzt ausschließlich `ErrorKinds`: `NotFound`/`NotAuthorized`/`OwnerNotResolvable`/`InconsistentOwners` → `Err_TargetGone`, `AlreadyReversed` → `Err_AlreadyReversed`; nur fachliche Validierungsfehler eines verifizierbar eigenen Postens (z. B. `NoBankDraftSource`) → `Err_ValidationFailed`.
- Während einer genehmigten MCP-Ausführung werden gestufte Audit-Daten bei jeder Fehlerausnahme verworfen. Eine nachträglich auftretende `PostingReversalTargetNotVerifiableException` wird als `Err_TargetGone` klassifiziert; eine `PostingAlreadyReversedException` als `Err_AlreadyReversed`, unabhängig davon, ob der Zustand bereits bei der Vorprüfung oder erst durch ein Concurrency-Rennen erkannt wird.

## Fehlerbehandlung

| Fehlerfall | Behandlung |
|------------|------------|
| Typwechsel mit Regelbeteiligung ohne Bestätigungsflag | `AccountService.UpdateAsync` wirft `InvalidOperationException(RuleBoundAccountTypes.TypeChangeRequiresConfirmationErrorCode)` → `AccountsController` mappt auf HTTP 400 `{ error = "Err_AccountTypeChangeRequiresConfirmation" }`; MCP → `Err_Mcp_InvalidArguments` |
| `type` mit undefiniertem Enum-Wert | `ArgumentException("Unknown account type")` → HTTP 400 `Err_Invalid_type` |
| `type = null` im Update-Request | gespeicherter Typ bleibt unverändert (kein Reset auf den Enum-Default) |
| Split-Endpunkt nicht erreichbar/Fremdkonto | `GetMonthlySplitAsync` → `null` → HTTP 404; der ViewModel-Aufruf ist fehlertolerant — die Kennzahlen-Box zeigt definierte Leerzustände („–" / „Keine Vergleichsdaten") statt falscher Werte |
| Vormonat ohne Daten oder Summe 0 | `PreviousMonth*` = `null` → kein Vergleichstext; Vormonatsbetrag 0 → Differenz ohne Prozentangabe (keine Division durch 0) |
| Symbol-Upload scheitert (Größe, Content-Policy, Netzwerk) | `OnUploadFailedAsync` bzw. Fehler aus `ValidateSymbolAsync` → `SetError("Err_Symbol_UploadFailed", …)` auf der Karten-Fehlerzeile; `AssignNewSymbolAsync`-Fehler → `Err_Symbol_AssignFailed` |
| Kontotypwechsel bei deaktivierten Bestätigungsdialogen | `ConfirmAsync` liefert sofort `true`; das Kontotyp-Bestätigungsflag wird trotzdem gesetzt — die serverseitige Regel bleibt erfüllt |
| UI-Storno: Buchung nicht stornierbar oder Validierung technisch unbrauchbar | `ValidateReversalForUiAsync` zeigt sofort die lokalisierte kind-spezifische oder generische Kartenrückmeldung; `ConfirmAsync` und `Postings_ReverseAsync` werden nicht aufgerufen und es entsteht keine Zustandsänderung. `ApiAuthenticationRequiredException` bleibt für den Login-Umleitungsmechanismus unverschluckt |
| UI-Storno: Bestätigung abgebrochen | `ReverseAsync` endet nach `ConfirmAsync == false` ohne Reverse-API-Aufruf und ohne Zustandsänderung; bei deaktiviertem `ShowConfirmations` gilt die Aktion dagegen als sofort bestätigt |
| Kontoauszug-Link fehlt oder ist ungültig | Ein fehlender, fehlerhaft formatierter oder leerer (`Guid.Empty`) `statementDraft`-Parameter wird ignoriert; `OpenStatementDraft` bleibt vollständig verborgen statt einen Fehler zu erzeugen |
| Storno: kein/uneindeutiger Besitzer | `CanReverseAsync` liefert `IsValid=false` mit `OwnerNotResolvable`/`InconsistentOwners`; die Ausführung bricht vor der Transaktion ohne Datenänderung ab. REST bildet diese Existenz-/Besitzklassen wie fehlende oder fremde Postings einheitlich auf HTTP 404 ab (Existenznormalisierung), MCP auf `Err_TargetGone` |
| Storno: fehlende Bankbuchung | `CanReverseAsync` liefert `IsValid=false` mit `NoBankDraftSource`; die Ausführung bricht vor der Transaktion ohne Datenänderung ab und wird als HTTP 400 gemappt (fachliche Validierungsablehnung eines verifizierbar eigenen Postens) |
| Storno durch eindeutig fremden Besitzer | Berechtigungsvorprüfung wirft `PostingReversalTargetNotVerifiableException` → HTTP 404 beim REST-Aufruf (Existenznormalisierung); im MCP-Ausführungspfad werden gestufte Audit-Daten verworfen und `Err_TargetGone` gemeldet |
| Storno eines bereits stornierten Postens | Validierung meldet `AlreadyReversed`; Ausführung wirft `PostingAlreadyReversedException`. REST bildet den bereits-stornierten Zustand auf HTTP 409 ab, MCP auf `Err_AlreadyReversed` |
| Gleichzeitige Stornos desselben Postens | Das guardierte `ExecuteUpdateAsync` kann die Zeile nur einmal beanspruchen; der Verlierer erhält `PostingAlreadyReversedException`, seine Transaktion wird vollständig zurückgerollt |
| Bankbuchung verschwindet oder Gruppe ändert sich nach der Validierung | `CreateReversalStatementDraftAsync` behält eine defensive `InvalidOperationException`; die Ausführung wird zurückgerollt und erzeugt keinen Teilstorno |

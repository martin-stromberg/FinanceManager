# Bestandsaufnahme: UX der Bankkontodetailansicht (Issue #620)

Analysiert wurden die generische Detailansicht (`CardPage.razor` / `GenericCardPage.razor` mit `BaseCardViewModel` und `CardRecord`/`CardField`), das Balkendiagramm (`AggregateBarChartViewModel`/`AggregateBarChart`, `HomeKpiGrid`), der Symbol-/Anhangsmechanismus sowie der serverseitige Update-Pfad für `AccountType` inklusive der `CreditCard`-Regeln — bezogen auf die Anforderung in `requirement.md`.

## Zusammenfassung

**Vorhanden:**

- Generisches Kartenmodell: `CardRecord` (flache `Fields`-Liste) + `CardField` (mit `LabelKey`, `CardFieldKind`, `Editable`, `LookupType`/`LookupFilter`, `Hint`, `SymbolId`, `ValueId` u. a.) in `FinanceManager.Web/ViewModels/Common/ListRendering.cs`; gerendert als `<table>` mit zwei Spalten (Label/Wert) in `GenericCardPage.razor`. Kein Zeilenmodell (1/2 Attribute je Zeile), keine Feld-Icons — `Hint` ist eine eigene Vollbreite-Tabellenzeile unterhalb des Felds.
- `BaseCardViewModel<TKeyValue>` stellt `CardRecord`, `EmbeddedList`, `ChartViewModel` (Standard `null`), Pending-Field-Mechanik (`_pendingFieldValues`, `ApplyPendingValues`, `ValidateFieldValue`/`ValidateLookupField`) und den Symbol-Upload-Fluss (`ValidateSymbolAsync` → `Attachments_UploadFileAsync` mit `AttachmentRole.Symbol` → `AssignNewSymbolAsync`) bereit. Keine Infobox-Liste, kein erweiterter Diagrammvertrag — diese Modelle existieren noch nicht (Suchbegriff „InfoBox“ ohne Treffer im Code).
- `AggregateBarChartViewModel`: lädt `List<TimeSeriesResponse>` (`PeriodStart`, `Amount`) per `HttpClient` von einem Endpunkt mit `period`/`take`/`maxYearsBack`; genau **ein Wert pro Zeitpunkt**. Kein Mehrfachwert-/Legenden-/Summenwert-Konzept. `HomeKpiGrid.razor` instanziiert das ViewModel direkt (3×: `api/accounts/aggregates`, `api/savings-plans/aggregates` mit `take=7`, `api/securities/dividends`) und setzt `HideIntervalSelector`, `InitialPeriod`, `Compact`, `BarsHeightPx`, Farben — rückwärtskompatibel zu halten.
- `AccountType`-Feld existiert im Bankkonto-ViewModel als Enum-Lookup, ist aber nur bei Neuanlage editierbar (`editable: (a.Id == Guid.Empty)`, `BankAccountCardViewModel.cs` Z. 197). Der Client sendet `Type` bereits in `AccountUpdateRequest`, doch `AccountsController.UpdateAsync` ignoriert `req.Type` und `IAccountService.UpdateAsync`/`AccountService.UpdateAsync` haben keinen Type-Parameter. `Account.SetType(AccountType)` existiert in der Domain und wird bereits von `AssignBackupDto` genutzt. `FmAccountsManageTool` deklariert den Typ explizit als unveränderbar („the type cannot be changed afterwards“).
- `CreditCard`-Regel ist in `StatementDraftService` (Commit-Verbot Z. 1436, `CARD_REQUIRES_PARENT`-Validierung Z. 1870, Split-Ausnahmen Z. 1539/1674/1933) und vier MCP-Tools implementiert. Es gibt **keine zentrale Definition** „regelgebundener Kontotypen“ — die Vergleiche `Type == AccountType.CreditCard` sind an ~10 Stellen hartkodiert.
- Salden sind ein Einzelwert (`Account.CurrentBalance`); Zeitreihen nur als vorberechnete Monatssummen aus `PostingAggregates` via `IPostingTimeSeriesService` (`AggregatePointDto(PeriodStart, Amount)` — ein Betrag pro Punkt, keine Ein-/Ausgangs-Trennung). Keine Saldenhistorie.
- `AccountBackupDto` enthält `Type` und `SymbolAttachmentId` bereits — ein `AccountType`-Wechsel erfordert keine Backup-Erweiterung.
- Symbol-Infrastruktur: `AttachmentRole.Symbol`, Upload über `api/attachments/{entityKind}/{entityId}` (legt automatisch die Systemkategorie „Symbole“ an), Anzeige über relative URL `api/attachments/{id}/download`, Setzen/Leeren via `api/accounts/{id}/symbol`-Endpunkte bzw. `SetAccountSymbolAsync`/`ClearAccountSymbolAsync` im `IApiClient`. **Kein Standardsymbol-Katalog** vorhanden — „Standardbild wählen“ hat keine vorhandene Datenbasis. Platzhalter existiert bereits als `icons/sprite.svg#image` im Editier-Rendering.
- `IConfirmationService.ConfirmAsync` mit `ConfirmationRequest` (Resource-Keys + `ConfirmationSeverity`) wird bereits für Delete verwendet; `ConfirmationDialogHost` ist auf der `CardPage` eingebunden — Sicherheitsabfrage-Infrastruktur vorhanden.
- Ressourcen: `Pages.resx` (neutral/englisch), `Pages.de.resx`, `Pages.en.resx` mit `Card_Caption_Account_*`-, `EnumType_AccountType_*`- und `Confirmation_*`-Schlüsseln; `icons/sprite.svg` mit 48 Symbol-IDs.

**Fehlt / offensichtliche Lücken:**

- Zeilenstruktur des Stammdatenpanels (1/2 Felder je Zeile), Feld-Icons und Zusatztexte — kein Modell vorhanden.
- Typisierte Infoboxen („Kennzahl“, „Symbol“ mit Kontextmenü) — komplett neu.
- Mehrfachwerte pro Zeitpunkt, Legende, Kurz-/Langtexte, Summenwerte, feste Monatszeitleiste — der bisherige Diagrammvertrag kennt nur einen Betrag pro Punkt; Server liefert nur Gesamtsumme pro Periode (Einnahmen/Ausgaben getrennt existiert nicht).
- Typdurchreichung im Update-Pfad (`AccountsController` → `IAccountService.UpdateAsync` → `Account.SetType`) sowie MCP-Schema-Anpassung.
- Kontextmenü am Symbolbild und „Anzeigen“-Aktion — keine generische Kontextmenü-Komponente an der Card gefunden.

**Test-Ausgangszustand:** Alle drei Testsuiten wurden ausgeführt und sind vollständig grün — Unit (`FinanceManager.Tests`): **2750/2750** (~1 min), Integration (`FinanceManager.Tests.Integration`): **188/188** (~12,7 min), E2E (`FinanceManager.Tests.E2E`, Playwright): **238/238** (~24,6 min). 0 Fehlschläge, 0 übersprungen; Nachweis in [Tests](inventory/tests.md) mit trx-Reports.

## Details

- [Datenmodell](inventory/models.md) — `Account`, `AccountDto`, Request-DTOs, `CardRecord`/`CardField`, `PostingAggregate`, `Attachment`, `AccountBackupDto`, List-Rendering-Modelle
- [Logik](inventory/logic.md) — `BaseCardViewModel`, `BankAccountCardViewModel`, `GenericCardPage`, `CardPage`, Diagramm-Stack, `AccountService`/`AccountsController`, `FmAccountsManageTool`, `StatementDraftService`, Anhangsinfrastruktur, Bestätigungsdienst
- [Enums](inventory/enums.md) — `AccountType`, `CardFieldKind`, `AggregatePeriod`, `AttachmentRole`/`AttachmentEntityKind`, `ConfirmationSeverity` u. a.
- [Interfaces](inventory/interfaces.md) — `IAccountService`, `IPostingTimeSeriesService`, `IConfirmationService`, `ISymbolAssignableCard`, `ICardInitializable`, `IDeletableViewModel`, `IRibbonProvider`, `IApiClient` (relevante Member)
- [Tests](inventory/tests.md) — Test-Ausgangszustand mit Läufen/Nachweisen, relevante Testklassen und Hilfsmethoden

# Bestandsaufnahme Lesepfade `Account.CurrentBalance`

Stand: 26.12.2026. Diese Datei dokumentiert ausschließlich den im Repository vorgefundenen Ist-Zustand der Lesepfade für `Account.CurrentBalance`.

## Persistierte Ausgangsdaten

- `FinanceManager.Domain/Accounts/Account.cs` enthält die Entität `Account` mit `public decimal CurrentBalance { get; private set; }` in Zeile 51.
- `Account.AdjustBalance(decimal delta)` verändert den Wert durch `CurrentBalance += delta` in den Zeilen 129-133.
- `FinanceManager.Infrastructure/AppDbContext.cs` stellt `DbSet<Account> Accounts` in Zeile 44 bereit; die Entity-Konfiguration für `Account` steht in den Zeilen 475-492. `CurrentBalance` ist dort nicht explizit konfiguriert und wird durch EF-Core-Konvention als Entitätsproperty verwendet.

## Datenfluss DB/Service → REST/API-Client → ViewModel → Razor

### Server-Service: `FinanceManager.Infrastructure/Accounts/AccountService.cs`

| Methode / Property | Zeilen | Datenherkunft und Mapping | Persistiertes `CurrentBalance` oder eigenständige Summe/Buchung |
|---|---:|---|---|
| `ListAsync(Guid ownerUserId, int skip, int take, Guid? bankContactId, string? q, CancellationToken ct)` | 249-279 | Lädt über `LoadAccountScopeAsync` Account-Zeilen, sortiert/seiteniert sie und mappt mit `AccountScopeRow.ToDto()` auf `AccountDto`. | Verwendet denselben aus der Account-Entität gelesenen `CurrentBalance`. Es erfolgt keine Summierung aus Postings und keine Buchung. |
| `LoadAccountScopeAsync(...)` | 562-595 | Projiziert `a.CurrentBalance` aus `_db.Accounts.AsNoTracking()` in `AccountScopeRow` (Auswahl besonders Zeilen 575-581). | Direkte Projektion des persistierten Account-Feldes. |
| `AccountScopeRow.CurrentBalance` | 635-647 | Interne Hilfszeile mit `decimal CurrentBalance` in Zeile 640. | Transportiert den projizierten persistierten Wert. |
| `AccountScopeRow.ToDto()` | 649-662 | Übergibt `CurrentBalance` positional an `AccountDto` in Zeile 655. | Unveränderte Weitergabe des persistierten Wertes. |
| `GetAsync(Guid id, Guid ownerUserId, CancellationToken ct)` | 342-378 | Projiziert im LINQ-Select `a.CurrentBalance` in Zeile 356 direkt in `AccountDto`. | Verwendet denselben persistierten Wert; keine Posting-Summe und keine Buchung. |
| `Get(Guid id, Guid ownerUserId)` | 386-421 | Synchrone Variante; projiziert `a.CurrentBalance` in Zeile 400 direkt in `AccountDto`. | Verwendet denselben persistierten Wert; keine Posting-Summe und keine Buchung. |
| `GetStatisticsAsync(Guid ownerUserId, string? q, CancellationToken ct)` | 282-333 | Lädt ebenfalls `LoadAccountScopeAsync`; berechnet `totalBalance` mit `scopedAccounts.Sum(a => a.CurrentBalance)` in Zeile 322. Zusätzlich summiert es `yearToDate` und `monthToDate` aus `_db.Postings` über `SumAsync(p => (decimal?)p.Amount)` in den Zeilen 294-310. | `TotalBalance` ist eine Summe der persistierten Account-Salden, nicht der Postings. `YearToDateChange` und `MonthToDateChange` sind eigenständige Summen aus Posting-Beträgen. Keine Buchung. |
| `BuildGroups(...)` | 608-633 | Summiert positive persistierte Salden in Zeile 617, negative persistierte Salden als Absolutwerte in Zeile 618 und bildet `positive - negative` als `NetBalance` in Zeile 623. | Gruppenwerte werden aus den persistierten `CurrentBalance`-Werten der bereits geladenen Account-Zeilen aggregiert. Keine Posting-Summe und keine Buchung. |
| `CreateAsync(...)` / `UpdateAsync(...)` | 68-105 / 124-182 | Beide geben nach dem Speichern ein `AccountDto` mit `account.CurrentBalance` zurück (Zeilen 100 bzw. 177). | Rückgabe des persistierten Entity-Wertes; für diese Bestandsaufnahme sind dies keine eigenständigen Lesepfade der Übersicht/Detailanzeige. |

`IAccountService` deklariert die entsprechenden Methoden in `FinanceManager.Application/Accounts/IAccountService.cs`: `ListAsync` Zeile 60, `GetStatisticsAsync` Zeile 69, `GetAsync` Zeile 78 und `Get` Zeile 86.

### REST-Controller: `FinanceManager.Web/Controllers/AccountsController.cs`

Der Controller ist mit `[Route("api/accounts")]` in Zeile 16 und JWT-Autorisierung in Zeile 18 deklariert.

| Endpoint / Methode | Zeilen | Datenfluss | Persistiertes `CurrentBalance` oder eigenständige Summe/Buchung |
|---|---:|---|---|
| `GET api/accounts` → `ListAsync(...)` | 59-79 | Ruft `_accounts.ListAsync(_current.UserId, skip, take, bankContactId, q, ct)` in Zeile 67 auf und gibt die Liste unverändert mit `Ok(list)` in Zeile 68 zurück. | Die Balancedaten stammen aus dem Service-Mapping des persistierten `Account.CurrentBalance`. Der Controller summiert oder bucht nicht. |
| `GET api/accounts/statistics` → `StatisticsAsync(...)` | 89-107 | Ruft `_accounts.GetStatisticsAsync(_current.UserId, q, ct)` in Zeile 96 auf und gibt das DTO unverändert zurück. | `TotalBalance` basiert service-seitig auf persistierten Account-Salden; `YearToDateChange`/`MonthToDateChange` sind service-seitige Posting-Summen. Der Controller rechnet nicht selbst. |
| `GET api/accounts/{id}` → `GetAsync(Guid id, ...)` | 120-135 | Ruft `_accounts.GetAsync(id, _current.UserId, ct)` in Zeile 127 auf und gibt das gefundene DTO mit `Ok(dto)` in Zeile 128 zurück. | Weitergabe des service-seitig aus dem persistierten Account-Feld projizierten Wertes. Keine Summierung oder Buchung im Controller. |

Der zugehörige Monats-Split-Endpunkt liegt nicht in `AccountsController.cs`, sondern in `FinanceManager.Web/Controllers/PostingsController.cs`: `GET ~/api/accounts/{accountId:guid}/aggregates/split` in den Zeilen 591-600 ruft `_series.GetMonthlySplitAsync(...)` in Zeile 598 auf.

### Shared-DTOs und API-Client

| Datei / Typ / Methode | Zeilen | Datenfluss | Persistiertes `CurrentBalance` oder eigenständige Summe/Buchung |
|---|---:|---|---|
| `FinanceManager.Shared/Dtos/Accounts/AccountDto.cs` → `AccountDto` | 16-25 | Enthält den positionalen Parameter `decimal CurrentBalance` in Zeile 21. | Reiner Transport des vom Server gelieferten Wertes. |
| `FinanceManager.Shared/Dtos/Accounts/AccountStatisticsDto.cs` → `AccountStatisticsDto` | 14-21 | Enthält `TotalBalance` in Zeile 16 sowie `YearToDateChange` und `MonthToDateChange` in den Zeilen 17-18. | Reiner Transport; die Berechnung liegt im Service. |
| `FinanceManager.Shared/Dtos/Accounts/AccountBalanceGroupDto.cs` → `AccountBalanceGroupDto` | 15-23 | Enthält `NetBalance`, `PositiveBalance`, `NegativeBalanceMagnitude`, `GrossMagnitude` in den Zeilen 18-21. | Reiner Transport der service-seitig aus Account-Salden aggregierten Gruppenwerte. |
| `AccountCreateRequest` / `AccountUpdateRequest` | `AccountCreateRequest.cs` 18-27; `AccountUpdateRequest.cs` 20-31 | Die Request-Records enthalten kein `CurrentBalance`-Feld. | UI-/Client-Updates dieser Requests setzen den Saldo nicht. |
| `IApiClient.GetAccountsAsync` | `IApiClient.cs` 46 | Deklariert den Listenabruf. | Transportvertrag für `AccountDto` einschließlich serverseitigem `CurrentBalance`. |
| `IApiClient.GetAccountStatisticsAsync` | `IApiClient.cs` 54 | Deklariert den Statistikabruf. | Transportvertrag für serverseitig berechnete Statistikwerte. |
| `IApiClient.GetAccountAsync` | `IApiClient.cs` 62 | Deklariert den Einzelabruf. | Transportvertrag für `AccountDto` einschließlich serverseitigem `CurrentBalance`. |
| `ApiClient.GetAccountsAsync` | `ApiClient.Accounts.cs` 18-31 | Ruft `api/accounts?...` in den Zeilen 27-30 auf und deserialisiert `IReadOnlyList<AccountDto>`. | Keine clientseitige Berechnung; Weitergabe der REST-Daten. |
| `ApiClient.GetAccountStatisticsAsync` | `ApiClient.Accounts.cs` 39-47 | Ruft `api/accounts/statistics` in den Zeilen 43-46 auf und deserialisiert `AccountStatisticsDto`. | Keine clientseitige Berechnung; Weitergabe der REST-Daten. |
| `ApiClient.GetAccountAsync` | `ApiClient.Accounts.cs` 55-61 | Ruft `api/accounts/{id}` in Zeile 57 auf und deserialisiert `AccountDto` in Zeile 60. | Keine clientseitige Berechnung; Weitergabe der REST-Daten. |
| `ApiClient.Accounts_GetAggregateSplitAsync` | `ApiClient.Accounts.cs` 72-80 | Ruft `api/accounts/{accountId}/aggregates/split` in den Zeilen 74-79 auf. | Liefert Monats-/Jahres-Splitdaten, nicht `Account.CurrentBalance`. |

### UI-Kontenübersicht `/list/accounts`

Die Razor-Route ist generisch: `FinanceManager.Web/Components/Pages/ListPage.razor` deklariert `@page "/list/{Kind}/{SubKind?}/{Id?}"` in Zeile 1. Für `/list/accounts` ist `Kind == "accounts"`.

| Komponente / Methode / Property | Zeilen | Datenfluss | Persistiertes `CurrentBalance` oder eigenständige Summe/Buchung |
|---|---:|---|---|
| `ListPage.OnParametersSetAsync()` | 142-166 | Erzeugt über `ListViewModelFactory.Create(Kind, SubKind, Id)` den Provider in den Zeilen 144-153 und initialisiert ihn in Zeile 165. | Keine eigene Berechnung in der Razor-Seite. |
| `ListViewModelFactory.Create(...)` | 72-78 | Erzeugt bei `case "accounts"` ein `BankAccountListViewModel` in Zeile 77. | Keine eigene Berechnung in der Factory. |
| `ListPage` → `GenericListPage` | 39-48 | Übergibt den Provider an die generische Listenkomponente. | Keine eigene Berechnung in der Razor-Seite. |
| `ListPage` → `EmbeddedPanelHost` | 50 | Rendert eingebettete Panels nach der Liste; für das Account-ViewModel ist dies die Statistik-Kachel. | Keine eigene Berechnung in der Razor-Seite. |
| `BankAccountListViewModel.LoadPageAsync(bool resetPaging)` | 66-91 | Ruft `api.GetAccountsAsync(_skip, PageSize, null, q)` in Zeile 78 auf und mappt jedes `AccountDto` in Zeile 80 auf `AccountListItem(..., a.CurrentBalance, ...)`. | Verwendet den per REST gelieferten, serverseitig persistierten `CurrentBalance`; keine clientseitige Summierung und keine Buchung. |
| `AccountListItem` | `AccountListItem.cs` 15 | Record mit `decimal CurrentBalance` als fünftem positionalen Parameter. | Reiner UI-Transport des gelieferten Wertes. |
| `AccountListItem.GetNavigateUrl()` | `AccountListItem.cs` 21 | Liefert `card/accounts/{Id}` für die Detailnavigation. | Navigation, keine Berechnung. |
| `BankAccountListViewModel.BuildRecords()` | 105-126 | Erzeugt die Spalte `List_Th_Account_Balance` in Zeile 114 und die Zelle `new ListCell(ListCellKind.Currency, Amount: i.CurrentBalance)` in Zeile 123. | Verwendet den bereits im Listenelement enthaltenen Wert unverändert. |
| `GenericListPage` Tabellenrendering | 104-106 | Rendert `ListCellKind.Currency` mit `(cell.Amount ?? 0m).ToString("C", CurrentCulture)`. | Reine Formatierung. |
| `GenericListPage` mobiles Rendering | 174-176, 221-223, 270-272 | Rendert Currency-Zellen mit derselben Formatierung. | Reine Formatierung. |
| `BankAccountListViewModel.StartStatisticsLoad(...)` / `LoadStatisticsAsync(...)` | 171-197 bzw. 186-223 | Startet beim Zurücksetzen der Paging-Daten den Statistikabruf und ruft `api.GetAccountStatisticsAsync(q, ct)` in Zeile 191 auf. | Übernimmt serverseitige Statistikwerte; keine clientseitige Summierung. |
| `BankAccountListViewModel.GetEmbeddedPanelSpecs(...)` | 155-169 | Bindet `AccountsStatisticsTile` mit diesem ViewModel in den Zeilen 164-167 ein. | Keine eigene Berechnung. |
| `AccountsStatisticsTile` KPIs | 38-51 | Rendert `statistics.TotalBalance` in den Zeilen 40-43 sowie `YearToDateChange` und `MonthToDateChange` in den Zeilen 44-50. | `TotalBalance` ist der serverseitig aus persistierten Account-Salden summierte Wert; die Zeitwerte sind serverseitige Posting-Summen. Die Razor-Komponente summiert nicht selbst. |
| `AccountsStatisticsTile` Diagramme | 63-84, 103-119 | Nutzt `statistics.ByAccountType` und `statistics.ByBankContact`; zeigt `statistics.TotalBalance` als Center-Value und `g.NetBalance`/Saldenbestandteile in Legenden/Details. | Reine Darstellung der serverseitig gelieferten Gruppenwerte. |

Die Navigation aus der Übersicht in die Detailkarte erfolgt in `ListPage.OnItemClick` in den Zeilen 169-176 über `IListItemNavigation.GetNavigateUrl()`.

### UI-Kontodetail `/card/accounts/{id}`

Die Razor-Route ist ebenfalls generisch: `FinanceManager.Web/Components/Pages/CardPage.razor` deklariert die Routen in den Zeilen 1-5; `/card/accounts/{id}` wird durch `@page "/card/{Kind}/{Id:guid}"` in Zeile 2 abgedeckt.

| Komponente / Methode / Property | Zeilen | Datenfluss | Persistiertes `CurrentBalance` oder eigenständige Summe/Buchung |
|---|---:|---|---|
| `CardPage.OnParametersSetAsync()` | 439-464 | Normalisiert `Kind`, ruft `CardViewModelResolver.Resolve(kind, sub)` in Zeile 445 auf, erzeugt das ViewModel in Zeile 448 und initialisiert es mit `init.InitializeAsync(Id)` in Zeile 463. | Keine eigene Berechnung in der Razor-Seite. |
| `BankAccountCardViewModel` Routenattribut | 15-16 | `[CardRoute("accounts")]` ordnet das ViewModel der Kind-Route `accounts` zu. | Routing-/Auflösungsmetadatum, keine Berechnung. |
| `CardViewModelResolver.Resolve(...)` | `CardViewModelResolver.cs` 65-69 | Findet cached einen Typ mit passendem `CardRouteAttribute`; die eigentliche Suche steht in den Zeilen 30-53. | Keine Berechnung. |
| `CardPage` Rendering | 43-52 | Rendert `GenericCardPage` in Zeile 45 und bei vorhandenen Infoboxen `CardInfoBoxes` in den Zeilen 47-51. | Die sichtbare Saldoanzeige stammt aus den Infoboxen, nicht aus den editierbaren Stammdatenfeldern. |
| `BankAccountCardViewModel.LoadAsync(Guid id)` | 108-152 | Ruft `api.GetAccountAsync(id)` in Zeile 123 auf, setzt `Account`, lädt optional `api.Accounts_GetAggregateSplitAsync(id)` in Zeile 136 und erzeugt mit `BuildInfoBoxes(Account, split)` in Zeile 142 die Infoboxen. | Der Hauptsaldo wird aus dem REST-`AccountDto` übernommen. Die Monatswerte kommen aus einem separaten Aggregate-Split-Abruf. Keine clientseitige Neuberechnung des Kontosaldos. |
| `BankAccountCardViewModel.BuildInfoBoxes(AccountDto a, AggregateSplitSeriesDto? split)` | 214-340 | Setzt `MainValue = a.CurrentBalance.ToString("C", culture)` in Zeile 232 und die Tonalität anhand von `a.CurrentBalance` in Zeile 233. Berechnet `currentNet`/`previousNet` aus den Split-Werten in den Zeilen 221-225, die Veränderung gegenüber dem Vormonat in den Zeilen 238-250 und Monats-Einträge in den Zeilen 263-277. | Der Hauptwert ist derselbe gelieferte `CurrentBalance`. Die Vergleichs-/Monatswerte sind eigenständige Netto-Buchungssummen aus dem Split-Endpunkt und kein Kontosaldo. |
| `BankAccountCardViewModel.BuildCardRecordsAsync(AccountDto a)` | 342-419 | Die Felder `nameField`, `ibanField`, `typeField`, `contactField`, `expectationField`, `securityField`, `collectionField` werden in den Zeilen 390-398 erzeugt. Der Kommentar in Zeile 401 besagt, dass der aktuelle Saldo kein Stammdatenfeld ist und in der Kennzahlenbox liegt; die Feldliste in den Zeilen 402-405 enthält kein Saldenfeld. | `CurrentBalance` ist im Detail nicht editierbar und nicht Teil der Card-Stammdatenfelder. |
| `BankAccountCardViewModel.BuildDto(CardRecord? record)` | 493-551 | Übernimmt beim Zusammenbauen des DTO `Account?.CurrentBalance ?? 0m` positional in Zeile 539 und erneut im Objektinitializer in Zeile 549. | Der Wert wird clientseitig aus dem zuvor geladenen Account übernommen, nicht neu summiert. |
| `CardInfoBoxes` Rendering | 21-29 | Rendert `kv.MainValueLabel` und `kv.MainValue`; Einträge werden in den Zeilen 34-45 dargestellt. | Reine Formatierung/Darstellung der vom ViewModel gesetzten Texte. |
| `PostingsController.GetAccountAggregateSplit` | 591-600 | Ruft `_series.GetMonthlySplitAsync(_current.UserId, PostingKind.Bank, accountId, take, years, ct)` in Zeile 598 auf. | Separater Nebenpfad für Monatsdaten, kein `Account.CurrentBalance`-Lesepfad. |
| `PostingTimeSeriesService.GetMonthlySplitAsync` | `PostingTimeSeriesService.cs` 189-256 | Nutzt `_db.Postings.AsNoTracking()` in Zeile 202, gruppiert und summiert positive/negative `Posting.Amount`-Werte in `GroupByMonth` in den Zeilen 268-279 und bildet aktuelle/vorige Monats- sowie YTD-Summen in den Zeilen 247-255. | Eigenständige Summierung aus Postings für die Split-/Vergleichswerte. Diese Werte sind nicht der aktuelle Kontosaldo und ersetzen im ViewModel nicht `a.CurrentBalance`. |

## Datenfluss DB/Service → MCP `fm_accounts_overview`

Die MCP-Implementierung liegt vollständig in `FinanceManager.Web/Mcp/Tools/FmAccountsOverviewTool.cs`.

| Typ / Methode / Property | Zeilen | Datenfluss | Persistiertes `CurrentBalance` oder eigenständige Summe/Buchung |
|---|---:|---|---|
| `FmAccountsOverviewDescriptor` | 14-40 | Beschreibt Tool `fm_accounts_overview` mit Inputschema in Zeile 21; `accountId` ist optional, sonst wird eine seitenweise Liste abgerufen. | Vertragsmetadaten, keine Berechnung. |
| `FmAccountsOverviewHandler.InvokeAsync(...)` | 65-88 | Liest Argumente in den Zeilen 67-74. Bei gesetztem `accountId` ruft er `_accounts.GetAsync(accountId.Value, owner, ct)` in Zeile 79 auf; sonst `_accounts.ListAsync(owner, skip, take, bankContactId, q, ct)` in Zeile 87. | Verwendet dieselben `IAccountService`-Lesepfade wie REST. Dadurch stammt `CurrentBalance` aus dem persistierten Account-Feld. Keine eigene Summierung oder Buchung im Handler. |
| Record-Filter | 90-94 | Filtert die bereits geladenen `AccountDto`-Werte über `_recordFilter.ApplyAsync(...)`. | Sichtbarkeitsfilterung; keine Neuberechnung des Saldos. |
| Ausgabe einzelner Konten | 96-121 | Emitiert `currentBalance = a.CurrentBalance` in Zeile 108. Benutzerbezogene Textfelder stehen unter `untrusted_data` in den Zeilen 114-119. | Direkte Weitergabe desselben DTO-Wertes. |
| Linked-IBAN-Nachladung | 99-103 | Lädt bei Bedarf `GetLinkedIbansAsync` nach, wenn `includeLinkedIbans` gesetzt ist und ein Collection Account keine Liste mitliefert. | Kein Bezug zu `CurrentBalance`. |
| Statistikabruf | 123-157 | Bei `includeStatistics` ruft er `_accounts.GetStatisticsAsync(owner, q, ct)` in Zeile 126 auf. Er emitiert `totalBalance = stats.TotalBalance` in Zeile 130 sowie `yearToDateChange`, `monthToDateChange` und Gruppenwerte in den Zeilen 131-155. | `totalBalance` und Gruppenwerte basieren service-seitig auf den persistierten Account-Salden; `yearToDateChange` und `monthToDateChange` sind service-seitige Posting-Summen. Der MCP-Handler summiert nicht selbst. |
| Rückgabeobjekt | 159 | Gibt `new { accounts = result, statistics }` zurück. | Reine Aggregation der zuvor erzeugten Ausgabedaten. |

## Zusammengeführte Ist-Wege ohne Bewertung

1. **Kontenliste:** `_db.Accounts` → `AccountService.LoadAccountScopeAsync` projiziert `a.CurrentBalance` → `AccountScopeRow.ToDto()` → `AccountsController.ListAsync` → `ApiClient.GetAccountsAsync` → `BankAccountListViewModel.LoadPageAsync` → `AccountListItem.CurrentBalance` → `ListCellKind.Currency` → `GenericListPage`.
2. **Kontodetail-Hauptsaldo:** `_db.Accounts` → `AccountService.GetAsync` projiziert `a.CurrentBalance` → `AccountsController.GetAsync` → `ApiClient.GetAccountAsync` → `BankAccountCardViewModel.Account` → `BuildInfoBoxes` → `KeyValueInfoBox.MainValue` → `CardInfoBoxes`.
3. **Kontenstatistik:** `_db.Accounts` → `LoadAccountScopeAsync` → `Sum(a.CurrentBalance)` bzw. Gruppensummen in `BuildGroups` → `AccountsController.StatisticsAsync` → `ApiClient.GetAccountStatisticsAsync` → `BankAccountListViewModel.Statistics` → `AccountsStatisticsTile`. Zusätzlich werden `YearToDateChange` und `MonthToDateChange` im selben Service direkt aus `_db.Postings` summiert.
4. **MCP-Kontensicht:** `_db.Accounts` → dieselben `AccountService.GetAsync`/`ListAsync`-Methoden → `FmAccountsOverviewHandler` → JSON-artige Tool-Ausgabe mit `currentBalance`. Bei `includeStatistics` wird derselbe `GetStatisticsAsync`-Pfad wie in der UI verwendet.
5. **Detail-Monatsvergleich und Chartdaten:** `_db.Postings` → `PostingTimeSeriesService.GetMonthlySplitAsync` mit eigenständigen Vorzeichen-Summen → `PostingsController.GetAccountAggregateSplit` → `ApiClient.Accounts_GetAggregateSplitAsync` → `BankAccountCardViewModel.BuildInfoBoxes`/Chart. Dieser Nebenpfad liefert Buchungsverlaufs-/Vergleichswerte und nicht den Hauptwert des Kontosaldos.

In keinem der untersuchten Lesepfade wird beim Lesen in `Account.CurrentBalance` geschrieben oder eine Buchung erzeugt.

# Umsetzungsplan: Status-Spalte der Kontoauszug-Eintragstabelle (Issue #641)

## Übersicht

Die Spalte „Status“ der Eintragstabelle eines Kontoauszug-Entwurfs zeigt auf dem Desktop den rohen Enum-Namen von `StatementDraftEntryStatus` (z. B. `AlreadyBooked`). Das betrifft **zwei Desktop-Darstellungen derselben Tabelle**: die normale Listenansicht (`StatementDraftEntriesListViewModel.BuildRecords()`, Zeile 615, gerendert durch `GenericListPage`) und den Quick-Edit-Modus (`QuickEditTable.razor`, Zeile 486, gerendert statt `GenericListPage`, sobald `IsQuickEditActive` gilt, siehe `GenericCardPage.razor` Zeile 113–116). Beide Stellen werden auf die vorhandene, lokalisierende Methode `BuildStatusText(...)` umgestellt. Im Quick-Edit geschieht das über einen neuen öffentlichen Accessor `GetStatusText(StatementDraftEntryItem)`, analog zur dort bereits lokalisierten Postenart-Spalte (`GetPostingTypeText`). Abgesichert wird das durch ViewModel-Tests mit dem echten Ressourcen-Localizer (`PagesStringLocalizer`, Deutsch und Englisch) und durch E2E-Tests für beide Desktop-Darstellungen in beiden Sprachen. Die mobile Statuszeile bleibt fachlich unverändert auf `Open` beschränkt (Scope-Ausschluss 1).

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine Eintragszeile (`StatementDraftEntryItem`) der eingebetteten Eintragstabelle (`StatementDraftEntriesListViewModel`) in der Detailansicht eines Kontoauszug-Entwurfs (`StatementDraftCardViewModel.EmbeddedList`). Das gilt in beiden Desktop-Darstellungen: normale Listenansicht (`GenericListPage`) und Quick-Edit-Tabelle (`QuickEditTable`). |
| Auslösende Ereignisse | Der Anwender öffnet die Detailansicht eines Kontoauszug-Entwurfs. Dabei laufen `LoadPageAsync` und `BuildRecords()` (auch nach „Mehr laden“, Quick-Edit-Ende, Validierung und Neuladen). Oder der Anwender aktiviert den Quick-Edit-Modus (Ribbon-Aktion oder URL-Parameter `?quickEdit=true`). Dann rendert `QuickEditTable` die Zeilen direkt aus `vm.Items`. Es ist kein zusätzlicher Nutzereingriff nötig. |
| Erwartete Wirkung | Die Desktop-Spalte „Status“ zeigt in **beiden** Darstellungen für jeden Eintrag den lokalisierten Text aus `EnumType_StatementDraftEntryStatus_*`. Deutsch: „Offen“, „Angekündigt“, „Kontiert“, „Bereits gebucht“. Englisch bzw. Standard: „Open“, „Announced“, „Accounted“, „Already booked“. Das gilt für alle vier Werte. Die gedämpfte Darstellung (`muted-row`) der Zeile bei `AlreadyBooked` bleibt in beiden Darstellungen erhalten. |
| Umgang mit fehlenden Objekten | Keine fachlichen Objekte werden erzeugt, aktiviert oder verworfen. **Fehlende Ressource für einen Statuswert:** Es wird die vorhandene Fallback-Logik in `EnumDisplayTexts.GetText` wiederverwendet. Sie zeigt den Enum-Namen, also das bisherige Verhalten, und wirft keinen Fehler. Alle vier Schlüssel sind in `Pages.resx`, `Pages.de.resx` und `Pages.en.resx` vorhanden (Zeilen 1308–1318, verifiziert). **Leerer Entwurf (keine Einträge):** Es gibt keine Zeilen und daher keine Statuszellen. Das Verhalten bleibt unverändert. **Platzhalterzeile im Quick-Edit (`IsPlaceholder`):** Sie bekommt denselben Accessor. Ihr Status wird lokalisiert angezeigt wie jeder andere Status. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Die **mobile Statuszeile** in `BuildMobileRows` wird weiterhin **nur für `Open`** angezeigt. Für `Announced`, `Accounted` und `AlreadyBooked` kommt keine Statuszeile hinzu. Die Zeile ist schon lokalisiert, weil sie `BuildStatusText` nutzt. | Die Einschränkung geht auf eine ausdrückliche frühere Kundenanforderung zurück: Issue #193, Commit `526a0216`, Akzeptanzpunkt „Der Status soll in der mobilen Ansicht nur gezeigt werden, wenn er ‚Offen‘ ist.“ Der bestehende Test `EntriesList_BuildsMobileRows_ForStatementDraftInformation` dokumentiert sie. Auf der mobilen Karte zeigt die Dämpfung den Zustand `AlreadyBooked` bereits an. Issue #641 nennt als Fehler nur die Desktop-Spalte. Die mobile Ansicht ist dort nur „zu prüfen“. Die Prüfung ergibt: Es gibt keinen Lokalisierungsfehler, und die Einschränkung ist bewusst so gewollt. | bestätigt (2026-12-05) |
| 2 | Keine Änderung an Statuswerten, ihrer Ermittlung, Persistenz oder an der Reihenfolge der Einträge. `LoadPageAsync` (Zeile 520) ordnet weiter nach einem eigenen Rang: `AlreadyBooked` = 2, `Announced` = 1, alle anderen (`Open`, `Accounted`) = 0. Danach folgen Eintragsnummer, Buchungsdatum, Buchungstext und Empfänger. | So legt es `requirement.md` fest. Der Rang wird aus dem Statuswert berechnet, nicht aus dem Anzeigetext. Die Lokalisierung ändert die Reihenfolge also nicht. *Formulierung am 2026-12-05 nach der Plan-Prüfung präzisiert. Inhaltlich hat sich nichts geändert.* | bestätigt (2026-12-05) |
| 3 | Keine Änderung an der Postenart-Spalte, an anderen Spalten, an den Ressourcenschlüsseln oder an der Status-Darstellung der Eintragskarte (`StatementDraftEntryCardViewModel`, Zeile 84–85, eigene Lokalisierungslogik). Der CSV-/Excel-Export und die maschinenlesbaren Statuswerte der MCP-Werkzeuge (`FmStatementDraftAnalyzeTool`, `FmStatementDraftEditTool`) bleiben ebenfalls unverändert. Die Status-Spalte der Quick-Edit-Tabelle ist **keine** „andere Spalte“ im Sinne dieses Ausschlusses. Sie ist dieselbe Spalte „Status“ (`List_Th_Status`) in der zweiten Desktop-Darstellung und gehört zum Scope (siehe Designentscheidungen). | So legt es `requirement.md` fest. Die Eintragskarte zeigt den Status bereits lokalisiert. Eine Vereinheitlichung auf `EnumDisplayTexts` wäre ein Refactoring ohne fachlichen Bedarf. Die MCP-Werkzeuge liefern bewusst Enum-Namen als Vertragswerte an KI-Clients und keine Anzeigetexte. | bestätigt (2026-12-05) |

Die Aufnahme des Quick-Edit-Modus in den Scope ist **kein** Ausschluss, sondern eine Korrektur gegenüber dem vorherigen Planstand. Dort war Quick-Edit fälschlich als „nicht betroffen“ beschrieben. Der Anwender soll die Korrektur zur Kenntnis nehmen und bestätigen (siehe Offene Punkte, Nr. 1).

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Quick-Edit-Statusspalte | **Aufnahme in den Scope.** In `StatementDraftEntriesListViewModel` wird ein neuer öffentlicher Accessor `GetStatusText(StatementDraftEntryItem item)` angelegt, der an `BuildStatusText(item.Status, _localizer)` delegiert. Das folgt exakt dem Muster von `GetPostingTypeText`. `QuickEditTable.razor` Zeile 486 ruft `vm.GetStatusText(item)` auf statt `item.Status.ToString()`. | Es ist dieselbe Spalte mit derselben Überschrift (`List_Th_Status`) in derselben Detailansicht, nur in der zweiten Desktop-Darstellung. Die Postenart-Spalte direkt daneben ist im Quick-Edit bereits über `vm.GetPostingTypeText(item)` lokalisiert. Ohne die Änderung sähe der Anwender in der Normalansicht „Bereits gebucht“ und nach dem Wechsel in den Quick-Edit wieder `AlreadyBooked`. Diese Inkonsistenz wäre nicht nachvollziehbar und widerspräche dem Ziel aus Issue #641. Ein Accessor im ViewModel hält die Lokalisierungslogik aus dem Razor-Markup heraus und ist per ViewModel-Test prüfbar. |
| Stabiler Selektor für die Quick-Edit-Statuszelle | Die `<td>` der Statusspalte in `QuickEditTable.razor` bekommt die CSS-Klasse `qe-status`, analog zu `qe-posting-type` der Postenart-Zelle. Für die Klasse gibt es keine Styles. | Der E2E-Test braucht einen eindeutigen Selektor, der nicht von der Spaltenposition abhängt. Das Muster `qe-posting-type` ist im selben Markup bereits etabliert. Ohne CSS-Regel ändert sich die Darstellung nicht. |
| Lokalisierung der Desktop-Zelle (Normalansicht) | Die vorhandene Methode `BuildStatusText(i.Status, L)` wird in der Status-Zelle von `BuildRecords()` aufgerufen. Die Sichtbarkeit bleibt `private static`. | Es gilt dasselbe Muster wie bei der Postenart-Zelle (`BuildPostingTypeText(i.PostingType, L)`) direkt darüber. Normalansicht, Quick-Edit und Mobilansicht nutzen dann eine gemeinsame Quelle für den Statustext. |
| Testebene des Regressionstests | ViewModel-Test auf Ebene der erzeugten `ListRecord`-Zellen (`IListProvider.Records`, Zelle über die Spalte mit Schlüssel `status`) **und** auf Ebene des Accessors `GetStatusText` für die geladenen `Items`. Dazu kommen E2E-Tests als primärer Funktionsnachweis. | Der Fehler liegt in der Verdrahtung der Zelle bzw. des Markups, nicht im Helper. Der Record-Test bildet genau ab, was `GenericListPage` als `cell.Text` ausgibt. Der Accessor-Test bildet ab, was `QuickEditTable` ausgibt. Das Markup selbst und die echten Ressourcen im laufenden Server prüft nur der E2E-Test. |
| Test-Localizer | Für die Haupt-Theory der echte Produktions-Localizer `PagesStringLocalizer` (`FinanceManager.Web/Services/PagesStringLocalizer.cs`). Er liest die echten `Pages*.resx` über `ResourceManager` für die aktuelle `CultureInfo.CurrentUICulture`. Die Kultur wird je Testfall explizit gesetzt (`de-DE`, `en-US`) und im `finally` zurückgesetzt, nach dem Muster `WithCulture` in `LoginStatusTests`. Nur für den Fallback-Test wird ein privater Map-Localizer ohne Statusschlüssel verwendet (unbekannte Schlüssel melden `ResourceNotFound`). | Map-Werte, die man von Hand pflegt, prüfen nicht die echten Ressourcendateien. Mit `PagesStringLocalizer` fallen Tippfehler oder fehlende Schlüssel in `Pages.de.resx` bzw. `Pages.en.resx` bereits im Unit-Test auf. Gleichzeitig ist damit Englisch auf Unit-Ebene nachgewiesen. Die feste Kultur ist nötig, weil sich die Umgebungskultur zwischen lokalen Rechnern (de) und CI (en-US) unterscheidet. Der bestehende `TestStringLocalizer<T>` gibt den Schlüssel zurück und erzwingt damit den Fallback. Er ist ungeeignet. |
| Ablage der neuen ViewModel-Tests | Neue, fokussierte Testklasse `StatementDraftEntriesListStatusTextTests` in `FinanceManager.Tests/ViewModels/` mit eigenen privaten Hilfsmethoden (Skill `test-class-structure`). | `StatementDraftsViewModelTests` hat 553 Zeilen und deckt mehrere Themen ab. Das Thema „Statusdarstellung der Eintragstabelle“ (Desktop-Zelle, Quick-Edit-Accessor, mobile Statuszeile) bekommt eine eigene Klasse. |
| Ablage und Seeding der E2E-Tests | Neue Testklasse `StatementDraftEntriesStatusColumnE2ETests` in `FinanceManager.Tests.E2E/Tests/StatementDrafts/`. Sie hat eine private Seeding-Hilfsmethode, die einen Entwurf mit genau je einem Eintrag pro Statuswert anlegt. Das geschieht ausschließlich über vorhandene öffentliche APIs: ING-CSV-Upload, Kontaktzuordnung und Batch-Update (Details siehe Programmabläufe). Vor der UI-Prüfung prüft der Test die erreichten Statuswerte per API. | Nur so entstehen alle vier Werte realistisch. `Announced` lässt sich **nicht** per Batch-Update setzen, weil `Status = Announced` dort `ResetOpen()` aufruft und nur bei `IsAnnounced` zu `Announced` führt. Es entsteht aber beim Import eines Umsatzes mit Buchungsdatum in der Zukunft (`TemplateStatementFileParser` setzt `IsPreview`, `StatementDraft.AddEntry(..., isAnnounced: true)`). `Accounted` entsteht über `SetEntryContactAsync` (`MarkAccounted`), `AlreadyBooked` über das Batch-Update (`MarkAlreadyBooked`). Die Vorbedingungsprüfung trennt Seeding-Fehler klar von UI-Fehlern. |

## Programmabläufe

### Aufbau der Desktop-Status-Zelle in der Normalansicht (geändert)

1. Der Anwender öffnet die Detailansicht eines Kontoauszug-Entwurfs. `StatementDraftCardViewModel.LoadAsync` legt `StatementDraftEntriesListViewModel` an und ruft `InitializeAsync()` auf.
2. `LoadPageAsync` lädt die Einträge über `IApiClient.StatementDrafts_GetAsync(...)`, ordnet sie nach dem Statusrang (siehe Scope-Ausschluss 2) und den weiteren Kriterien und ruft `BuildRecords()` auf.
3. `BuildRecords()` holt `L` (`IStringLocalizer<Pages>`) aus dem `ServiceProvider` und baut `Columns` (unverändert, letzte Spalte `status` mit Überschrift `List_Th_Status`).
4. Pro Eintrag wird `isMuted` berechnet (unverändert, `AlreadyBooked` gibt `true`).
5. **Neu:** Die Status-Zelle wird als `ListCell(ListCellKind.Text, Text: BuildStatusText(i.Status, L), Muted: isMuted)` erzeugt. Bisher stand dort `i.Status.ToString()`.
6. `BuildStatusText` delegiert an `EnumDisplayTexts.GetText(status, localizer)`. Das liefert den Wert zum Schlüssel `EnumType_StatementDraftEntryStatus_{Member}`. Fehlt die Ressource, ist sie leer oder gibt sie den Schlüssel zurück, wird der Enum-Name verwendet.
7. `GenericListPage` gibt `cell.Text` unverändert in der Desktop-Tabelle aus. Die Zeile bekommt `muted-row`, wenn eine Zelle `Muted` ist (unverändert).

Beteiligte Klassen/Komponenten: `StatementDraftCardViewModel`, `StatementDraftEntriesListViewModel`, `EnumDisplayTexts`, `GenericListPage`, Ressourcen `Pages*.resx`.

### Aufbau der Status-Zelle im Quick-Edit-Modus (geändert)

1. Der Anwender aktiviert in der Detailansicht den Quick-Edit, über die Ribbon-Aktion oder über `?quickEdit=true`. Im zweiten Fall ruft `StatementDraftCardViewModel.LoadAsync` nach `InitializeAsync()` die Methode `BeginQuickEditAsync()` auf.
2. `GenericCardPage` erkennt `sd.IsQuickEditActive` und rendert `QuickEditTable` statt `GenericListPage` (Zeile 113–116, unverändert).
3. `QuickEditTable` iteriert über `vm.Items`. Pro Zeile berechnet es `isMuted` (`AlreadyBooked`) und setzt die Zeilenklasse `muted-row` (Zeile 364–366, unverändert).
4. **Neu:** Die Statuszelle (`<td class="qe-status">`) gibt `vm.GetStatusText(item)` aus. Bisher stand dort `item.Status.ToString()`.
5. **Neu:** `StatementDraftEntriesListViewModel.GetStatusText(item)` delegiert an `BuildStatusText(item.Status, _localizer)`. `_localizer` ist der im Konstruktor aufgelöste `IStringLocalizer<Pages>`, wie bei `GetPostingTypeText`. Von dort läuft es weiter wie Schritt 6 der Normalansicht.

Beteiligte Klassen/Komponenten: `StatementDraftCardViewModel`, `GenericCardPage`, `QuickEditTable`, `StatementDraftEntriesListViewModel`, `EnumDisplayTexts`, Ressourcen `Pages*.resx`.

### Mobile Statuszeile (unverändert, nur zur Abgrenzung)

1. `BuildMobileRows(...)` fügt nur bei `item.Status == StatementDraftEntryStatus.Open` eine Zeile mit Label `List_Th_Status` und Text `BuildStatusText(item.Status, localizer)` hinzu.
2. Für alle anderen Werte gibt es keine Statuszeile (Scope-Ausschluss 1). Ein neuer Test sichert dieses Verhalten ab.

### E2E-Seeding: Entwurf mit allen vier Statuswerten (neu, nur Testcode)

1. Benutzer anlegen und anmelden (`TestUserSeeder.EnsureUserAsync`, `AuthGateway.LoginAsync`). Den Eigenkontakt anlegen (`TestUserSeeder.EnsureSelfContactAsync`). Die Browser-Sprache kommt aus `PlaywrightSessionOptions.Locale`. Der Seeder-Benutzer hat keine explizite Sprachpräferenz, deshalb gilt die Browser-Sprache (wie in `AccountsOverviewStatisticsPlaywrightTests`).
2. Konto mit eindeutiger IBAN anlegen (`AccountsApiSeedHelper.CreateAccountAsync`).
3. ING-CSV im Layout aus `HomeMassImportPlaywrightTests` (Zeile 77–90) mit vier Umsätzen bauen, je mit eindeutigem, nicht existierendem Empfänger und Verwendungszweck (GUID-Anteil), damit keine automatische Kontaktzuordnung greift. Drei Umsätze bekommen ein Buchungsdatum in der Vergangenheit, einer ein Buchungsdatum in der Zukunft (z. B. `DateTime.Today.AddDays(10)`). Der Upload läuft über `BrowserApiHelper.PostMultipartAsync<StatementDraftUploadResult>(page, "/api/statement-drafts/upload", ...)`.
4. Den Entwurf per `GET /api/statement-drafts/{draftId}?headerOnly=false` laden und die Einträge über den Empfänger zuordnen.
5. **`Accounted`:** Kontakt anlegen (`POST /api/contacts`, `ContactCreateRequest`) und einem der vergangenen Einträge zuordnen (`POST /api/statement-drafts/{draftId}/entries/{entryId}/contact`, `StatementDraftSetContactRequest`). Muster: `AccountPostingRulesPlaywrightTests` Zeile 357–365.
6. **`AlreadyBooked`:** Einen weiteren vergangenen Eintrag per `POST /api/statement-drafts/{draftId}/entries/batch-update` mit `["Status"] = "AlreadyBooked"` markieren. Muster: `StatementDraftQuickEditValueTakeoverE2ETests` Zeile 685–700.
7. **Vorbedingung prüfen:** Den Entwurf erneut laden und für jeden Eintrag den erwarteten Status per API prüfen: `Open`, `Announced` (zukünftiger Eintrag), `Accounted`, `AlreadyBooked`. Weicht ein Wert ab, schlägt der Test mit einer klaren Meldung zur Vorbedingung fehl und nicht erst bei der UI-Assertion.
8. Die Rückgabe ist die Entwurfs-Id plus je Statuswert Eintrags-Id und Empfängertext (für die Zeilenzuordnung im Test).

Beteiligte Komponenten: `TestUserSeeder`, `AuthGateway`, `AccountsApiSeedHelper`, `BrowserApiHelper`, `StatementDraftsController` (Upload, Kontakt, Batch-Update), `TemplateStatementFileParser` bzw. `ING_CSV_StatementFileParser`, `StatementDraftService` (Klassifizierung, `SetEntryContactAsync`, Batch-Update).

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `StatementDraftEntriesListStatusTextTests` | Testklasse (xUnit, `FinanceManager.Tests/ViewModels/`) | Regressionstests für die lokalisierte Statusdarstellung der Eintragstabelle: Desktop-Zelle und Quick-Edit-Accessor für alle vier Werte in Deutsch und Englisch mit echten Ressourcen, Dämpfung, Fallback, mobile Statuszeile nur für `Open`. Enthält private Hilfsmethoden und einen privaten Map-Localizer (nur für den Fallback-Test). |
| `StatementDraftEntriesStatusColumnE2ETests` | Testklasse (xUnit/Playwright, `FinanceManager.Tests.E2E/Tests/StatementDrafts/`, `[Collection(PlaywrightCollection.CollectionName)]`) | E2E-Nachweis der lokalisierten Spalte „Status“ in der Normalansicht und im Quick-Edit, jeweils für `de-DE` und `en-US`, inklusive `muted-row` bei „Bereits gebucht“ bzw. „Already booked“. Enthält die private Seeding-Hilfsmethode. |

Keine neuen Produktivklassen.

## Änderungen an bestehenden Klassen

### `StatementDraftEntriesListViewModel` (ViewModel, `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntriesListViewModel.cs`)

- **Neue Methoden:** `GetStatusText(StatementDraftEntryItem item)`: `public`, gibt `string` zurück. Liefert den lokalisierten Anzeigetext des Status des Eintrags über `BuildStatusText(item.Status, _localizer)`. Bei fehlender Ressource liefert die Methode den Enum-Namen. Sie bekommt einen XML-Doc-Kommentar nach dem Vorbild von `GetPostingTypeText` und wird direkt unter `GetPostingTypeText` (Zeile 48–51) platziert. Zweck: Quelle für die Statuszelle der Quick-Edit-Tabelle.
- **Geänderte Methoden:** `BuildRecords()`: Die Status-Zelle (Zeile 615) bekommt ihren Text aus `BuildStatusText(i.Status, L)` statt aus `i.Status.ToString()`. `Muted: isMuted` bleibt. Grund: Der Anwender soll statt des Enum-Namens einen lokalisierten Text sehen.
- **Dokumentation:** XML-Doc-Kommentar an `BuildStatusText` nach dem Vorbild von `BuildPostingTypeText` (Zweck, Schlüssel `EnumType_StatementDraftEntryStatus_*`, Fallback auf den Enum-Namen). Signatur und Sichtbarkeit (`private static`) bleiben.
- Keine neuen Eigenschaften, Events oder Event-Handler.

### `QuickEditTable` (Razor-Komponente, `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor`)

- **Geändertes Markup:** Die Statuszelle (Zeile 485–487) wird zu `<td class="qe-status" style="vertical-align:middle;"><span>@vm.GetStatusText(item)</span></td>`. Bisher stand dort `<td style="vertical-align:middle;"><span>@item.Status.ToString()</span></td>`. Grund: Lokalisierung wie in der Normalansicht und ein stabiler Selektor für den E2E-Test. Kopfzeile, Zeilenklasse `muted-row` und alle übrigen Zellen bleiben unverändert.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine.

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Desktop-Tabelle in Englisch/Standardkultur:** Für `Open`, `Announced` und `Accounted` ist der lokalisierte Text identisch mit dem Enum-Namen. Sichtbar ändert sich nur `AlreadyBooked`, aus dem „Already booked“ wird. In Deutsch ändern sich alle vier Werte. Das gilt in Normalansicht und Quick-Edit gleichermaßen und ist beabsichtigt.
- **Reihenfolge der Einträge:** Sie ist unberührt, weil `LoadPageAsync` nach einem aus dem Statuswert berechneten Rang ordnet und nicht nach dem Zelltext. Eine Spaltensortierung nach Zelltext gibt es weder in `GenericListPage` noch in `QuickEditTable`.
- **Quick-Edit-Modus:** Er ist betroffen und wird mit umgestellt (siehe Designentscheidungen). Der Status ist dort nicht editierbar und auch nicht in den editierbaren Feldern enthalten. Die Änderung betrifft nur die Anzeige. Die neue CSS-Klasse `qe-status` hat keine Style-Regel und ändert das Layout nicht. Die Navigation per Strg+Pfeil und F8 arbeitet über Eingabefeld-Ids (`qe_*`) und ist nicht betroffen.
- **Bestehende Tests:** Kein Test prüft bisher den Text der Desktop-Status-Zelle oder der Quick-Edit-Statuszelle. Der bestehende `TestStringLocalizer<T>` führt über den Fallback weiter zum Enum-Namen. Bestehende Assertions wie `StatementDraftsViewModelTests` Zeile 462 bleiben also gültig.
- **Bestehende E2E-Tests:** Sie lesen den Status nur über die API (`StatementDraftEntryStatus` im DTO) und nicht über den Zelltext. Die Quick-Edit-Tests in `StatementDraftQuickEditValueTakeoverE2ETests` arbeiten mit `input[id^='qe_']` und `.quick-edit-delete-button` und nicht mit der Statuszelle. Laut Suche nach `"AlreadyBooked"`, `"Open"` und `List_Th_Status` in `FinanceManager.Tests.E2E` sind sie nicht betroffen.
- **E2E-Seeding für `Announced`:** Es stützt sich auf die Regel in `TemplateStatementFileParser` (Zeile 725–726: Buchungsdatum in der Zukunft ergibt `IsPreview`). Ändert sich diese Regel, schlägt die Vorbedingungsprüfung des E2E-Tests mit klarer Meldung fehl. Ausweichweg, falls der Upload-Weg in der Umsetzung wider Erwarten keinen `Announced`-Eintrag liefert: Den Eintrag über einen EF-Core-Zugriff auf die Fixture-Datenbank (`_fixture.DatabasePath`) direkt als angekündigt seeden. Das entspricht dem vorhandenen SQLite-Zugriff in `AccountsApiSeedHelper` (Konstruktor mit `databasePath`, Zeile 38 und 213). `Announced` ersatzlos wegzulassen ist nicht zulässig.
- **E2E-Laufumgebung:** Laut Bestandsaufnahme hatte die volle E2E-Suite lokal keinen abgeschlossenen Lauf (`e2e-run1` ohne Exit-Code). In CI läuft die E2E-Suite mit `continue-on-error: true`. Der gezielte Lauf der neuen Klasse (Umsetzungsschritt 7) ist deshalb ausdrücklich vorgesehen. Ein nicht ausführbarer Lauf ist mit Ursache zu dokumentieren und gilt nicht als bestanden.
- **MCP-Werkzeuge und Export:** Sie liefern den Status weiterhin als Enum-Namen (Vertragswerte, Scope-Ausschluss 3) und sind von der Änderung nicht betroffen.
- **Hilfedokumentation:** `Docs/help/kontoauszuege-und-import/` beschreibt die Desktop-Statusspalte bisher nicht. Ob ein Hinweis nötig ist, entscheidet der Dokumentationsschritt. Für die Umsetzung ist das keine Voraussetzung.

Querschnittsliste: Nicht zutreffend, `inventory/querschnitt.md` existiert nicht (keine projektweite Konventionsänderung).

## Umsetzungsreihenfolge

1. **ViewModel-Regressionstests anlegen (zunächst rot bzw. nicht kompilierend)**
   - Voraussetzungen: `InternalsVisibleTo("FinanceManager.Tests")` in `FinanceManager.Web/Properties/AssemblyInfo.cs` ist vorhanden. `ApiClient`, `StatementDraftCardViewModel`, `StatementDraftEntriesListViewModel` (internal), `IListProvider`, `ListRecord`, `PagesStringLocalizer` (public, `FinanceManager.Web/Services/`), `TestStringLocalizer<T>` (public, in `StatementDraftsViewModelTests.cs`) und xUnit sind im Testprojekt verfügbar. Die Ressourcenschlüssel `EnumType_StatementDraftEntryStatus_*` sind in `Pages*.resx` vorhanden (verifiziert).
   - Beschreibung: Testklasse `StatementDraftEntriesListStatusTextTests` anlegen. Private Hilfsmethoden:
     - Fake-`HttpMessageHandler`
     - `Entry(...)`: Builder für `StatementDraftEntryDto` mit wählbarem Status
     - `DraftDetail(...)`: Builder für `StatementDraftDetailDto`
     - `CreateServiceProvider(IStringLocalizer<Pages> pagesLocalizer)`: registriert `ICurrentUserService`, `NavigationManager`, `IApiClient`, den übergebenen Localizer für `IStringLocalizer<Pages>` und `TestStringLocalizer<>` für alle übrigen Typen
     - `WithCultureAsync(string culture, Func<Task> body)`: setzt `CultureInfo.CurrentUICulture` und `CurrentCulture` und stellt beide im `finally` wieder her
     - `LoadAsync(...)`: führt `StatementDraftCardViewModel.LoadAsync` aus und liefert `Records`, `Columns` und das eingebettete `StatementDraftEntriesListViewModel`
     - `StatusCell(...)`: findet die Zelle über den Index der Spalte `status`
     - private Klasse `MapLocalizer<T>`

     Dann die Tests aus Abschnitt „Neue Tests“ schreiben. Erwartung vor dem Fix: Die Desktop-Theory schlägt für alle Werte fehl, deren lokalisierter Text vom Enum-Namen abweicht (de: alle vier; en: `AlreadyBooked`). Die Accessor-Tests kompilieren noch nicht, weil `GetStatusText` fehlt. Die mobilen Tests sind grün.
2. **Desktop-Status-Zelle der Normalansicht umstellen**
   - Voraussetzungen: Schritt 1. `BuildStatusText` ist in `StatementDraftEntriesListViewModel` vorhanden.
   - Beschreibung: In `BuildRecords()` den Text der Status-Zelle auf `BuildStatusText(i.Status, L)` umstellen. XML-Doc-Kommentar an `BuildStatusText` ergänzen.
3. **Accessor `GetStatusText` anlegen**
   - Voraussetzungen: Schritt 2 (gemeinsame Quelle `BuildStatusText`). Das Feld `_localizer` ist in `StatementDraftEntriesListViewModel` vorhanden (Zeile 21, 58).
   - Beschreibung: Öffentliche Methode `GetStatusText(StatementDraftEntryItem item)` mit XML-Doc-Kommentar direkt unter `GetPostingTypeText` anlegen. Sie delegiert an `BuildStatusText(item.Status, _localizer)`.
4. **Quick-Edit-Statuszelle umstellen**
   - Voraussetzungen: Schritt 3 (`GetStatusText` existiert).
   - Beschreibung: In `QuickEditTable.razor` (Zeile 485–487) der `<td>` die Klasse `qe-status` geben und `@item.Status.ToString()` durch `@vm.GetStatusText(item)` ersetzen.
5. **ViewModel-Testläufe**
   - Voraussetzungen: Schritte 1–4.
   - Beschreibung: Die neue Testklasse ausführen (`dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj -- --filter-class "*StatementDraftEntriesListStatusTextTests"`). Danach die Unit-Suite `FinanceManager.Tests` mit dem CI-Filter `--filter-not-trait "Category=OsInterface"` ausführen. Erwartung: Alle neuen Tests sind grün, die Suite hat keine neuen Fehlschläge (Ausgangszustand: 3126 bestanden).
6. **E2E-Tests anlegen**
   - Voraussetzungen: Schritte 2 und 4 (sonst sind die E2E-Tests rot). Im E2E-Projekt sind vorhanden: `PlaywrightWebAppFixture` mit `PlaywrightSessionOptions.Locale`, `PlaywrightCollection`, `TestUserSeeder` (inkl. `EnsureSelfContactAsync`), `AuthGateway`, `AccountsApiSeedHelper`, `BrowserApiHelper` (`PostMultipartAsync`, `PostJsonAsync`, `GetJsonAsync`), DTOs `StatementDraftUploadResult`, `StatementDraftDetailDto`, `ContactCreateRequest`, `ContactDto`, `StatementDraftSetContactRequest` (alle in bestehenden E2E-Tests verwendet).
   - Beschreibung: Testklasse `StatementDraftEntriesStatusColumnE2ETests` mit der Seeding-Hilfsmethode `CreateDraftWithAllStatusesAsync(...)` (Ablauf siehe Programmabläufe) und den E2E-Tests aus Abschnitt „E2E-Tests“ anlegen. Desktop-Viewport: Standard-Session ohne Mobil-Optionen.
7. **E2E-Testlauf (gezielt)**
   - Voraussetzungen: Schritt 6. Playwright-Browser sind installiert.
   - Beschreibung: Die neue Klasse gezielt ausführen: `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug -- --filter-class "FinanceManager.Tests.E2E.StatementDraftEntriesStatusColumnE2ETests" --report-xunit-trx --report-xunit-trx-filename status-column-e2e.trx`. Zusätzlich `StatementDraftQuickEditValueTakeoverE2ETests` als Regressionslauf für die geänderte `QuickEditTable` ausführen. Erwartung: Alle Tests sind grün. Lässt sich der Lauf in der Umgebung nicht abschließen, Ursache und Protokoll dokumentieren. Das gilt nicht als bestanden.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `DesktopStatusCell_ShowsLocalizedText_ForEveryStatus` (Theory, `MemberData` über alle Paare aus Kultur und Status: `de-DE` → „Offen“, „Angekündigt“, „Kontiert“, „Bereits gebucht“; `en-US` → „Open“, „Announced“, „Accounted“, „Already booked“) | `StatementDraftEntriesListStatusTextTests` | Mit `PagesStringLocalizer` und fester Kultur enthält die Zelle unter der Spalte `status` genau den lokalisierten Text aus den echten `Pages*.resx`. Wo Text und Enum-Name abweichen, steht **nicht** der Enum-Name in der Zelle. Das ist der Regressionstest für Issue #641 (Normalansicht) und der Unit-Nachweis für Englisch. |
| `QuickEditStatusText_ShowsLocalizedText_ForEveryStatus` (Theory, dieselben `MemberData`) | `StatementDraftEntriesListStatusTextTests` | `GetStatusText(item)` für das geladene Item liefert mit `PagesStringLocalizer` und fester Kultur denselben lokalisierten Text. Das ist die Quelle der Quick-Edit-Statuszelle. |
| `StatusTestData_CoversAllEnumMembers` | `StatementDraftEntriesListStatusTextTests` | Wächtertest: Für jede Kultur enthält die Erwartungs-Map genau die Werte aus `Enum.GetValues<StatementDraftEntryStatus>()`. Ein neuer Enum-Wert ohne Testfall wird damit erkannt. |
| `DesktopStatusCell_AlreadyBooked_StaysMuted` | `StatementDraftEntriesListStatusTextTests` | Die Status-Zelle eines `AlreadyBooked`-Eintrags hat `Muted == true` und zeigt unter `de-DE` „Bereits gebucht“. Ein `Open`-Eintrag ist nicht gedämpft. |
| `DesktopStatusCell_And_QuickEditStatusText_FallBackToEnumName_WhenResourceMissing` | `StatementDraftEntriesListStatusTextTests` | Mit einem Map-Localizer ohne Statusschlüssel (`ResourceNotFound`) zeigen Zelle und `GetStatusText` den Enum-Namen. Es gibt keinen Fehler. |
| `MobileStatusRow_Open_ShowsLocalizedText` | `StatementDraftEntriesListStatusTextTests` | Unter `de-DE` mit `PagesStringLocalizer` enthält die mobile Karte eines `Open`-Eintrags eine Zelle mit dem Label der Statusspalte und dem Text „Offen“. |
| `MobileStatusRow_NotShown_ForNonOpenStatus` (Theory: `Announced`, `Accounted`, `AlreadyBooked`) | `StatementDraftEntriesListStatusTextTests` | Die mobile Karte enthält keine Statuszeile, also weder den lokalisierten Text noch den Enum-Namen. Das sichert Scope-Ausschluss 1 ab. |
| Private Hilfsmethoden: `CreateServiceProvider(...)`, `WithCultureAsync(...)`, `Entry(...)`, `DraftDetail(...)`, `LoadAsync(...)`, `StatusCell(...)`, private Klasse `MapLocalizer<T>`, statische Erwartungs-Map je Kultur | `StatementDraftEntriesListStatusTextTests` | Stellen die Testinfrastruktur bereit (siehe Umsetzungsreihenfolge, Schritt 1). |
| E2E-Tests (siehe nächster Abschnitt) und private Hilfsmethoden `CreateDraftWithAllStatusesAsync(...)` (Seeding plus API-Vorbedingungsprüfung), `BuildIngCsv(...)`, `CreateUniqueIban()`, `DesktopStatusCell(page, recipient)` (Zeile der eingebetteten Tabelle `.card-embedded-list table.fm-table tbody tr` mit dem Empfängertext, letzte Zelle), `QuickEditStatusCell(page, entryId)` (`#qe_row_{entryId} td.qe-status`) | `StatementDraftEntriesStatusColumnE2ETests` | Seeding eines Entwurfs mit je einem Eintrag `Open`, `Announced`, `Accounted`, `AlreadyBooked` über öffentliche APIs. Stabile Lokatoren für die Statuszellen beider Darstellungen. |

### Betroffene bestehende Tests

Keine. `EntriesList_BuildsMobileRows_ForStatementDraftInformation` prüft nur mobile Texte und die Dämpfung. Beides bleibt unverändert. Der Text der Desktop-Status-Zelle und der Quick-Edit-Statuszelle wird von keinem bestehenden Test geprüft. Für `QuickEditTable` gibt es keine bUnit-Assertion auf den Statustext.

### E2E-Tests (primärer Funktionsnachweis)

Das Akzeptanzkriterium ist nur in der UI beobachtbar: Detailansicht öffnen und die Spalte „Status“ lesen. Das ist exakt der Reproduktionsweg aus Issue #641. Nur der E2E-Test prüft die echten Ressourcen im laufenden Server, die Kulturermittlung aus der Browser-Sprache und beide Render-Pfade (`GenericListPage` und `QuickEditTable`). Geometrische Assertions entfallen, weil kein Dialog, kein Overlay und kein Panel geändert wird.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts` (Theory: `de-DE` → „Offen“, „Angekündigt“, „Kontiert“, „Bereits gebucht“; `en-US` → „Open“, „Announced“, „Accounted“, „Already booked“). Session mit `Locale` und Desktop-Viewport, Seeding per `CreateDraftWithAllStatusesAsync`, Navigation zu `/card/statement-drafts/{draftId}`. Warten, bis die eingebettete Tabelle vier Datenzeilen hat. Prüfen, dass die letzte Kopfzelle „Status“ lautet. Je Statuswert prüfen, dass die Statuszelle der Zeile mit dem zugehörigen Empfänger **exakt** den erwarteten Text zeigt. Prüfen, dass keine Statuszelle `AlreadyBooked` enthält (unter `de-DE` zusätzlich weder `Open` noch `Announced` noch `Accounted`). Prüfen, dass die Zeile „Bereits gebucht“ bzw. „Already booked“ die Klasse `muted-row` trägt und die anderen drei Zeilen nicht. | `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftEntriesStatusColumnE2ETests.cs` / `StatementDraftEntriesStatusColumnE2ETests` | Desktop-Spalte lokalisiert in der Normalansicht, alle vier Werte; Englisch; Dämpfung bei `AlreadyBooked` erhalten | Nur über die UI sichtbar. Prüft die echten `Pages.de.resx`/`Pages.en.resx` im laufenden Server, die Browser-Sprache und den Render-Pfad `GenericListPage` inklusive `muted-row`. |
| Pflicht | `QuickEdit_StatusColumn_ShowsLocalizedStatusTexts` (Theory: dieselben Daten). Seeding wie oben, Navigation zu `/card/statement-drafts/{draftId}?quickEdit=true`. Warten, bis `tr[id^='qe_row_']` für alle vier Einträge sichtbar ist. Je Statuswert prüfen, dass `#qe_row_{entryId} td.qe-status` exakt den erwarteten Text zeigt und kein Enum-Name (wie oben) vorkommt. Prüfen, dass `#qe_row_{alreadyBookedId}` die Klasse `muted-row` trägt. | `FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftEntriesStatusColumnE2ETests.cs` / `StatementDraftEntriesStatusColumnE2ETests` | Spalte „Status“ bleibt im Quick-Edit lokalisiert (Konsistenz Normalansicht und Quick-Edit); Englisch; Dämpfung | `QuickEditTable` rendert die Spalte am ViewModel-Record vorbei direkt im Razor-Markup. Nur ein E2E-Test (bzw. Render-Test) beweist, dass das Markup den Accessor tatsächlich nutzt. |

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine. `StatementDraftQuickEditValueTakeoverE2ETests` wird nur als Regressionslauf mit ausgeführt (Umsetzungsschritt 7), weil `QuickEditTable` geändert wird.

Nicht als E2E geplant (begründet):
- **Mobile Karte, Statuszeile nur bei „Offen“:** Das Verhalten bleibt unverändert (Scope-Ausschluss 1). Die neuen ViewModel-Tests sichern es ab.
- **Fehlende Ressource (Fallback):** Der Fall ist über die UI nicht auslösbar, weil alle Ressourcen vorhanden sind. Der ViewModel-Test deckt ihn ab.
- **Leerer Entwurf:** Das Verhalten bleibt unverändert, und es entstehen keine Statuszellen.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Desktop-Status lokalisiert, Normalansicht (Deutsch) | Der Anwender öffnet die Detailansicht eines Kontoauszug-Entwurfs auf einem Desktop-Viewport. | Der Anwender ist angemeldet, die Sprache ist Deutsch. Es gibt einen Entwurf mit je einem Eintrag `Open`, `Announced`, `Accounted` und `AlreadyBooked`, z. B. nach Import mit einem vorgemerkten (zukünftigen) Umsatz, Kontaktzuordnung und Duplikat. Fehlende Objekte: keine (nur Anzeige). | 1. Kontoauszüge öffnen. 2. Entwurf anklicken. 3. Die Eintragstabelle wird geladen (`LoadPageAsync` → `BuildRecords`). 4. Spalte „Status“ betrachten. | Die Spalte „Status“ zeigt „Offen“, „Kontiert“, „Angekündigt“ und „Bereits gebucht“. Kein Enum-Name wie `AlreadyBooked` ist zu sehen. Die Zeile „Bereits gebucht“ ist gedämpft (`muted-row`). Die Reihenfolge ist unverändert: offene und kontierte Einträge zuerst, dann angekündigte, dann bereits gebuchte. | E2E `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts("de-DE", …)`; Unit `DesktopStatusCell_ShowsLocalizedText_ForEveryStatus` (de-DE), `DesktopStatusCell_AlreadyBooked_StaysMuted` |
| 2 | Desktop-Status in Englisch, Normalansicht | Wie Szenario 1 | Wie Szenario 1, aber Browser-Sprache Englisch (`en-US`) und keine explizite Sprachpräferenz des Benutzers | Wie Szenario 1 | Die Spalte zeigt „Open“, „Accounted“, „Announced“ und „Already booked“ (mit Leerzeichen, nicht `AlreadyBooked`). Die Zeile „Already booked“ ist gedämpft. | E2E `EntriesTable_StatusColumn_ShowsLocalizedStatusTexts("en-US", …)`; Unit `DesktopStatusCell_ShowsLocalizedText_ForEveryStatus` (en-US, echte `Pages.en.resx`) |
| 3 | Quick-Edit aktiv: Status bleibt lokalisiert (Deutsch und Englisch) | Der Anwender aktiviert in der Detailansicht den Quick-Edit (Ribbon oder `?quickEdit=true`). | Wie Szenario 1 bzw. 2. Der Entwurf ist bearbeitbar. | 1. Entwurf öffnen. 2. Quick-Edit aktivieren. 3. `QuickEditTable` wird statt der Normalansicht gerendert. 4. Spalte „Status“ betrachten. | Die Spalte zeigt dieselben lokalisierten Texte wie in der Normalansicht (de: „Offen“, „Kontiert“, „Angekündigt“, „Bereits gebucht“; en: „Open“, „Accounted“, „Announced“, „Already booked“). Beim Wechsel zwischen Normalansicht und Quick-Edit ändert sich der Statustext nicht. Die Zeile des bereits gebuchten Eintrags ist gedämpft. | E2E `QuickEdit_StatusColumn_ShowsLocalizedStatusTexts` (de-DE, en-US); Unit `QuickEditStatusText_ShowsLocalizedText_ForEveryStatus` |
| 4 | Mobile Karte: Statuszeile nur bei „Offen“ | Der Anwender öffnet dieselbe Detailansicht auf einem mobilen Viewport. | Wie Szenario 1 | 1. Entwurf öffnen. 2. Karten der Einträge betrachten. | Nur die Karte des offenen Eintrags zeigt die Zeile „Status: Offen“. Die Karten für angekündigt, kontiert und bereits gebucht zeigen keine Statuszeile. Die Karte für bereits gebucht ist gedämpft. Das Verhalten ist unverändert (Scope-Ausschluss 1). | Unit `MobileStatusRow_Open_ShowsLocalizedText`, `MobileStatusRow_NotShown_ForNonOpenStatus` |
| 5 | Fehlende Ressource für einen Statuswert | Die Tabelle wird aufgebaut bzw. der Quick-Edit gerendert. | Für einen Statuswert fehlt der Ressourceneintrag, ist leer oder liefert den Schlüssel zurück (Beispiel: künftiger Enum-Wert ohne Übersetzung). | Die Tabelle wird geladen. | Die Zelle zeigt in beiden Darstellungen den Enum-Namen als Fallback. Es gibt keinen Fehler und keine leere Zelle. | Unit `DesktopStatusCell_And_QuickEditStatusText_FallBackToEnumName_WhenResourceMissing`; Wächter `StatusTestData_CoversAllEnumMembers` |
| 6 | Leerer Entwurf | Der Anwender öffnet einen Entwurf ohne Einträge. | Der Entwurf existiert, hat aber keine Einträge. | Die Detailansicht wird geöffnet. | Die Tabelle hat keine Zeilen. Das Verhalten ist unverändert, es gibt keinen Fehler. | Bestehendes Verhalten, kein neuer Test nötig (es werden keine Statuszellen erzeugt) |

## Offene Punkte

Keine. Der zuvor offene Punkt (Bestätigung der Scope-Korrektur „Quick-Edit") wurde am 2026-12-05 vom Anwender bestätigt: Der Quick-Edit-Modus wird wie geplant in den Scope aufgenommen (neuer Accessor `GetStatusText`, Umstellung der Quick-Edit-Statuszelle, eigene Unit- und E2E-Tests). Die Scope-Ausschlüsse 1–3 bleiben inhaltlich unverändert bestätigt.

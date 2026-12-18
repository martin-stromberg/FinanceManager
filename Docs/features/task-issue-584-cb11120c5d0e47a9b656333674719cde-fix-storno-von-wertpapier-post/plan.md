# Umsetzungsplan: Bestätigungsdialog für die Stornierung einer Buchung mit Kontoauszug-Hinweis und Kontoauszug-Link

> Aktualisiert am 2026-12-18 für den erweiterten Umfang gemäß `correction-request.md` (freigegeben 2026-12-18). Die zentrale Storno-Bestätigung inklusive Review-Nacharbeiten zu Reentrancy, Modalitäts-Hosting und Ressourcen ist **bereits implementiert** (uncommitted) und durch Unit-, Komponenten- und E2E-Tests belegt (siehe `test-results.md`: 3505/3505 reguläre Tests, 249/249 Integrationstests, 312/312 E2E-Tests). Dieser Plan beschreibt den verbleibenden Zielzustand und die verbleibenden Aufgaben — er beginnt nicht bei null.

## Übersicht

Die bereits implementierte zentrale Bestätigung der Posting-Stornierung (`PostingsCardViewModel.ReverseAsync` → `IConfirmationService.ConfirmAsync`, Severity `Warning`, Abbruch zustandsneutral) wird um drei verbleibende Bausteine ergänzt: (1) einen verständlicheren Dialogtext ohne Modelljargon „Buchungsgruppe" und mit Hinweis auf den entstehenden offenen Kontoauszug, (2) einen Link zum Kontoauszug (`StatementDraft`) in der nach der Stornierung angezeigten Stornobuchung — realisiert über Übergabe der `ReversalResultDto.StatementDraftId` als Query-Parameter der Navigations-URL gemäß bestehendem Muster — sowie (3) die zentrale Auslagerung der duplizierten E2E-Stabilitätswarte in `BlazorServerSync`. Datenmodell, API-Vertrag, EF-Schema, MCP-Tool und serverseitige `PostingReversalService`-Fachlogik bleiben unverändert.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine einzelne Stornierung einer bereits geladenen, nicht stornierten Originalbuchung (`Posting`) aus ihrer Detailkarte `/card/postings/{id}`, inklusive der sichtbaren Folgeinformationen (Kontoauszug-Hinweis im Dialog, Kontoauszug-Link in der Stornobuchung). Gruppenmitglieder werden weiterhin ausschließlich serverseitig verarbeitet. |
| Auslösende Ereignisse | Nutzerklick auf die Ribbon-Aktion `Reverse` in der Gruppe `Ribbon_Group_Actions`; Bestätigen/Abbrechen/Schließen/Backdrop-Klick im Dialog; Nutzerklick auf die Linked-Ribbon-Aktion `OpenStatementDraft` in der Stornobuchung. |
| Erwartete Wirkung | Bei aktivierter Option `ShowConfirmations` erscheint der modale Dialog mit verständlichem Text, der den offenen Kontoauszug und dessen Verwendung (verwerfen oder erneut kontieren und buchen) benennt. Erst nach Bestätigen läuft `Postings_ReverseAsync`; die Navigation zur ersten Storno-Buchung trägt die `StatementDraftId` als Query-Parameter. In der Stornobuchung ist die Linked-Aktion `OpenStatementDraft` aktiviert und navigiert anwendungsrelativ zur Kontoauszug-Karte. Bei Abbruch kein API-Aufruf und keine Zustandsänderung; bei deaktivierter Option sofortige Ausführung ohne Dialog. |
| Umgang mit fehlenden Objekten | Benutzeroption `ShowConfirmations`: vorhanden, Fallback auf aktivierte Dialoge bleibt. Offener Kontoauszug: wird serverseitig durch den bestehenden Storno-Prozess garantiert erzeugt (`CanReverseAsync` lehnt Gruppen ohne Bankbuchung ab; erfolgreicher Storno erzeugt immer genau einen Entwurf) — die UI erzeugt ihn nicht. Fehlender/ungültiger `statementDraft`-Query-Parameter (direktes Öffnen einer Storno-Buchung ohne Storno-Navigation): die Linked-Aktion bleibt deaktiviert statt einen Fehler zu erzeugen. Kein verknüpfbarer Kontoauszug in Sonderfällen: Link entfällt. `Posting == null`: `ReverseAsync` bleibt wirkungslos. Bereits stornierte Buchungen/Storno-Buchungen: Ribbon-Aktion `Reverse` bleibt deaktiviert. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Umstellung anderer destruktiver oder hochwirksamer Bestandsaktionen außerhalb der Posting-Stornoaktion | Die Inventur zeigt bereits 44 zentrale `ConfirmAsync`-Verwendungen; die neue Projektregel gilt verbindlich für künftige Implementierungen. | bestätigt (2026-12-16) |
| 2 | Keine serverseitige Bestätigungspflicht und kein Confirm-Flag an `POST api/postings/{id}/reverse` | Die Anforderung verlangt ausschließlich UI-seitige Bestätigung über `IConfirmationService`. | bestätigt (2026-12-16) |
| 3 | Keine Änderung am MCP-Tool `fm_posting_reverse` | Das Tool besitzt bereits einen eigenen persistenten Approval-Queue-Mechanismus. | bestätigt (2026-12-16) |
| 4 | Keine Änderung an `PostingReversalService`, erzeugten Gegenbuchungen, Auszugsentwürfen oder Cache-Invalidierung | Der fachliche Storno-Prozess ist implementiert und abgesichert; der Kontoauszug-Bezug wird nur sichtbar gemacht, nicht fachlich verändert. | bestätigt (2026-12-16) |
| 5 | Kein nativer Browser-`confirm()` und keine unumgängliche Abfrage bei deaktivierter Option | Die Benutzeroption `ShowConfirmations` darf nur über den zentralen Dienst wirken. | bestätigt (2026-12-16) |
| 6 | Der Kontoauszug-Link ist nur nach einer Storno-Navigation in derselben Kartenansicht verfügbar — beim direkten/ späteren Öffnen einer Storno-Buchung ohne `statementDraft`-Query-Parameter entfällt er | Eine serverseitige Umkehrauflösung ist im Ist-Stand unmöglich (`StatementDraftEntry` hat keine Posting-Referenz; `OriginalFileName` verweist auf die ursprüngliche Bankbuchung, nicht auf die Storno-Buchung). Eine Vertragserweiterung mit nicht zuverlässig ableitbarem Wert wäre invasiver und fehleranfälliger als der Nutzen. Der Query-Parameter überlebt Reloads derselben URL, sodass der praktische Hauptfall abgedeckt ist. | bestätigt (2026-12-18) |
| 7 | Keine Anzeige der konkreten Anzahl betroffener Gruppenbuchungen im Dialogtext | Die Gruppengröße ist clientseitig vor dem Storno nicht ermittelbar (`validate-reversal` liefert keine Anzahl; Gruppenmitglieder sind nicht abrufbar). Die Verständlichkeit wird stattdessen über jargonfreie Formulierung hergestellt. | bestätigt (2026-12-18) |
| 8 | Die Zentralisierung der E2E-Stabilitätslogik beschränkt sich auf die beiden im Review identifizierten Duplikate (`ListPageGateway.WaitForStableInteractiveListAsync`, `PostingReversalPlaywrightTests.WaitForPostingCardLoadedAsync`) | Die Freigabe der Nacharbeitsiteration ist ausdrücklich auf die zwei dokumentierten Review-Befunde begrenzt; eine projektweite Migration aller E2E-Wartehelfer ist nicht Teil des Vorhabens. | bestätigt (2026-12-18) |

**Bestätigungsevidenz zu den Ausschlüssen 6–8:** Der Anwender hat die drei neu eingeführten Scope-Ausschlüsse 6–8 am 2026-12-18 in der laufenden Orchestrierung wörtlich bestätigt: „Die drei Ausschlüsse sind bestätigt." Die Bestätigung bezieht sich ausdrücklich auf alle drei Ausschlüsse (Kontoauszug-Link nur nach Storno-Navigation, Verzicht auf die konkrete Gruppenanzahl im Dialogtext, Begrenzung der E2E-Zentralisierung auf die zwei Duplikate) und ist zusätzlich zur Fortsetzungsbestätigung der Korrekturanforderung in `correction-request.md` erfolgt. Damit ist der Status `bestätigt (2026-12-18)` für alle drei Zeilen belegt.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Transport der `StatementDraftId` zur neu aufgebauten Stornobuchungs-Karte | **Query-Parameter `statementDraft` in der Navigations-URL** gemäß vorhandenem Muster: `ReverseAsync` erweitert das `NavigateToPosting`-Payload um `?statementDraft={id}`; `CardPage` liest den Parameter über `[SupplyParameterFromQuery]` (Präzedenz: `back`, `prefill`), validiert ihn als GUID und übergibt ihn an das neu erzeugte `PostingsCardViewModel` | Der Wert ist nach dem API-Aufruf garantiert vorhanden (`ReversalResultDto.StatementDraftId`, nicht-nullable), geht aber durch den vollständigen ViewModel-Neuaufbau in `OnParametersSetAsync` verloren. Query-Parameter sind das etablierte projektweite Transportmittel (`quickEdit` in `BankAccountCardViewModel`:616, `back`/`prefill`/`draftId`). Minimal invasiv: keine Vertrags-, keine Server-, keine Migrationsänderung. Zusatznutzen: Der Link überlebt einen Reload derselben URL. |
| Verworfene Alternative: Vertragserweiterung `PostingServiceDto.StatementDraftId` | Nicht gewählt | Serverseitig nicht zuverlässig ableitbar: `StatementDraftEntry` besitzt keine Posting-Rückreferenz; `StatementDraft.OriginalFileName` (`REVERSAL_{bankPostingId}`) verweist auf die ursprüngliche Bankbuchung der Gruppe, nicht auf die angezeigte Storno-Buchung. Eine Vertragserweiterung müsste entweder eine neue Persistenz oder eine fragile String-Ableitung einführen — beides verletzt die Scope-Ausschlüsse und die Minimal-Invasivität. |
| Risiko des Query-Parameter-Ansatzes | Akzeptiert und abgemildert | Ein manipulierter/veralteter Parameter zeigt bestenfalls auf einen fremden oder nicht existierenden Entwurf; die Kontoauszug-Karte erzwingt Besitz und Existenz serverseitig wie bei jedem direkten Aufruf. Es entsteht keine neue Angriffsfläche, weil das Linkziel ohnehin eine normale, autorisiert geprüfte Kartenroute ist. GUID-Formatvalidierung verhindert malformed URLs. |
| Darstellung des Kontoauszug-Links | **Linked-Ribbon-Aktion `OpenStatementDraft`** in der Gruppe `Ribbon_Group_Linked` des `PostingsCardViewModel` — gleiche Gruppe und Größe (`Small`, Icon `external`) wie `OpenAccount`/`OpenContact`/`OpenSecurity`; Callback nutzt `RequestOpenLinkedCard("statement-drafts", id)` inklusive automatischem `back`-Parameter | Die Ribbon-Konvention (AGENT.md) ordnet Aufrufe verknüpfter Informationen verbindlich der Gruppe `Ribbon_Group_Linked` zu. `RequestOpenLinkedCard` ist der vorhandene, einheitliche Mechanismus inklusive Back-Navigation; die Route `card/statement-drafts/{id}` existiert (`[CardRoute("statement-drafts")]`). Ein zusätzlicher inhaltlicher Karten-Link (`alert-link`-Muster aus `Home.razor`) würde die Ribbon-Konvention umgehen und ist nicht erforderlich. Verworfen: `RaiseUiActionRequested("OpenStatementDraft", url)` — der Handler navigiert ungeprüft, während `OpenPostings`/`RequestOpenLinkedCard` das etablierte Linked-Muster mit `back` ist. |
| Aktivierung der Linked-Aktion | Enabled genau dann, wenn der Karte eine validierte `StatementDraftId` übergeben wurde (`ReversalStatementDraftId != null`); unabhängig von `IsReversal`-Flag, aber faktisch nur nach Storno-Navigation befüllt | Folgt dem Enabled/Disabled-Muster der übrigen Linked-Aktionen (`Posting?.AccountId == null` u. ä.). Eine scheinbar aktive, aber wirkungslose Aktion ist unzulässig — daher deaktiviert statt ausgeblendet, konsistent mit den Bestandsaktionen. |
| Dialogtext-Verständlichkeit | **Jargonfreie Umformulierung ohne `MessageArgs`**: Der Modellbegriff „Buchungsgruppe" wird durch eine alltagsnahe Umschreibung („alle mit ihr zusammengehörigen Buchungen desselben Vorgangs") ersetzt; ergänzt wird der geforderte Hinweis, dass für die Originalbuchung ein offener Kontoauszug erstellt wird, in dem sie verworfen oder erneut kontiert und gebucht werden kann | Die vom Usability-Review empfohlene konkrete Anzahl (`MessageArgs`-Platzhalter) ist nicht umsetzbar, weil die Gruppengröße clientseitig nicht verfügbar ist (Inventur-Feststellung; Scope-Ausschluss 7). Die alternative Empfehlung desselben Reviews — das Konzept im Text erklären statt den Modellbegriff unkommentiert zu verwenden — ist ohne Infrastrukturänderung umsetzbar. |
| E2E-Stabilitätslogik | **Zentrale Methode `BlazorServerSync.WaitForStableElementAsync(IPage, selector, stateKey, description, quietMilliseconds = 400, timeoutMilliseconds = 30_000)`**; `ListPageGateway` und `PostingReversalPlaywrightTests` rufen sie parametrisiert auf, die JS-Zustandsmaschine (`window.__e2eStable*`, Elementidentität, Quiet-Intervall) existiert nur noch einmal | Exakt die Empfehlung des Code-Reviews. `BlazorServerSync` ist die vorhandene zentrale Synchronisations-Hilfsklasse und wurde im Zuge dieses Tasks bereits um `WaitForBlazorInteractivityAsync` erweitert — der Ort ist etabliert. Selektorspezifische Fehlermeldungen bleiben als Parameter erhalten. |
| Position der Query-Parameter-Übergabe in `CardPage` | Pattern-Match `instance is PostingsCardViewModel` in `OnParametersSetAsync` vor `InitializeAsync` — keine Erweiterung von `ICardInitializable` | Eine neue Interface-Methode würde alle Kartentypen berühren, obwohl nur einer den Wert benötigt. Der Cast-Stil entspricht den vorhandenen Spezialfällen in `CardPage` (z. B. `StatementDraftCardViewModel` bei `Prev`/`Next`). |

## Programmabläufe

Die vier bereits implementierten Abläufe (Storno mit Bestätigung, Abbruch, deaktivierte Dialoge, serverseitiger Fehler) aus der Vorversion des Plans bleiben unverändert gültig; hier nur die geänderten bzw. neuen Abschnitte.

### Storno mit Bestätigung und Kontoauszug-Übergabe (Happy Path)

1.–8. wie bisher: Ribbon-Callback → `ReverseAsync` → Reentrancy-Sperre → `ConfirmAsync` mit `Confirmation_ReversePosting_Title`/`_Message` (**neuer, verständlicherer Text inkl. Kontoauszug-Hinweis**) → Dialog wartet modal → Nutzer bestätigt.
9. `ReverseAsync` ruft `Postings_ReverseAsync(Id)` auf und wertet nun neben `CreatedReversalIds` auch `result.StatementDraftId` aus.
10. Bei vorhandener Storno-ID wird `RaiseUiActionRequested("NavigateToPosting", $"{reversalId}?statementDraft={result.StatementDraftId}")` ausgelöst; der unveränderte Handler in `CardPage.razor` navigiert zu `card/postings/{reversalId}?statementDraft={draftId}` (String-Verkettung — das Payload trägt den Query-Teil bereits, Präzedenz: `OpenCategory`-Payloads mit eigenem `back=`).
11. `OnParametersSetAsync` erzeugt die neue ViewModel-Instanz, parst `statementDraft` über `[SupplyParameterFromQuery]`, validiert das GUID-Format und setzt bei gültigem Wert `PostingsCardViewModel.ReversalStatementDraftId` vor `InitializeAsync`.
12. Die Detailkarte der Storno-Buchung rendert die Linked-Ribbon-Gruppe mit aktivierter Aktion `OpenStatementDraft` (Label aus neuem resx-Key `Ribbon_OpenStatementDraft`).
13. Klick auf `OpenStatementDraft` ruft `RequestOpenLinkedCard("statement-drafts", ReversalStatementDraftId)`; das ViewModel löst `OpenPostings` mit `card/statement-drafts/{draftId}?back={aktuelleKarte}` aus; der vorhandene Handler navigiert anwendungsrelativ zur Kontoauszug-Karte, in der die Originalbuchung verworfen oder erneut kontiert und gebucht werden kann.

Beteiligte Klassen/Komponenten: `PostingsCardViewModel`, `CardPage.razor`, `BaseViewModel.RequestOpenLinkedCard`, `IConfirmationService`, `ConfirmationDialogHost.razor`, `ConfirmDialog.razor`, `IApiClient`, `ReversalResultDto`.

### Direktes Öffnen einer Storno-Buchung ohne Query-Parameter

1. Der Nutzer öffnet eine Storno-Buchung über Liste, Suche oder Lesezeichen ohne `statementDraft`-Parameter (oder mit malformed Wert).
2. `ReversalStatementDraftId` bleibt `null`; die Aktion `OpenStatementDraft` ist deaktiviert — konsistent mit den übrigen Linked-Aktionen bei fehlender Referenz. Es entsteht kein Fehler und keine wirkungslose scheinbar aktive Aktion.

### Zentrale E2E-Stabilitätswarte

1. `BlazorServerSync.WaitForStableElementAsync` implementiert die JS-Zustandsmaschine einmalig: Element per Selektor suchen; bei fehlendem Element `window[stateKey]` zurücksetzen; bei Elementwechsel oder erster Sichtung `{ el, since: performance.now() }` neu setzen; `true` erst wenn dasselbe Element mindestens `quietMilliseconds` unverändert stabil ist.
2. `ListPageGateway.WaitForStableInteractiveListAsync` wird zur parametrisierten Hülle (Selektor `.generic-list-table-wrap`, State-Key `__e2eStableWrap`, listenbezogene Fehlerbeschreibung).
3. `PostingReversalPlaywrightTests.WaitForPostingCardLoadedAsync` wird zur parametrisierten Hülle (Selektor `.card-view`, State-Key `__e2eStableCard`, kartenbezogene Fehlerbeschreibung); der bestehende Blazor-Interaktivitätswarte-Schritt bleibt unverändert erhalten.
4. Aufrufverhalten, Timeouts und Fehlertexte der Tests bleiben beobachtbar gleich; keine Migration weiterer E2E-Hilfen.

## Neue Klassen

Keine neuen Produktivklassen. Es entstehen keine Datenmodellklassen, Enums, Interfaces oder DTOs. Neue Testmethoden sind im Abschnitt „Tests" geführt.

## Änderungen an bestehenden Klassen

### `PostingsCardViewModel` (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`, ViewModel) — Restarbeiten

- **Neue Eigenschaften:** `ReversalStatementDraftId` (`Guid?`, public setter) — von `CardPage` aus dem validierten Query-Parameter gesetzt; steuert die Enabled-Markierung der Linked-Aktion.
- **Geänderte Methoden:** `ReverseAsync()` — das `NavigateToPosting`-Payload wird bei vorhandener Storno-ID um `?statementDraft={result.StatementDraftId}` ergänzt; Bestätigungslogik, Reentrancy-Sperre und Fehlerpfad bleiben unverändert.
- **Geänderte Methoden:** `GetRibbonRegisterDefinition(...)` — die Linked-Gruppe erhält die zusätzliche Aktion `OpenStatementDraft` (Label-Key `Ribbon_OpenStatementDraft`, Icon `icons/sprite.svg#external`, Größe `Small`, disabled bei `ReversalStatementDraftId == null`, Callback `RequestOpenLinkedCard("statement-drafts", ReversalStatementDraftId)`). Gruppenreihenfolge Navigation → Actions → Linked bleibt; `MobileShortcut` bleibt ausschließlich bei `Back`.
- **Unverändert:** alle bereits implementierten Bestätigungs-/Abbruch-/Deaktiviert-Pfade.

### `CardPage.razor` (`FinanceManager.Web/Components/Pages/CardPage.razor`)

- **Neue Parameter:** `[SupplyParameterFromQuery(Name = "statementDraft")] StatementDraft` (`string?`).
- **Geänderte Methoden:** `OnParametersSetAsync()` — bei aufgelöstem `PostingsCardViewModel` und gültigem GUID-Format wird `ReversalStatementDraftId` vor `InitializeAsync` gesetzt; ungültige/fehlende Werte werden ignoriert (kein Fehler).
- **Unverändert:** `NavigateToPosting`-Handler (die String-Verkettung transportiert das Query-Suffix ohne Handleränderung), `back`-Validierung, Host-Verlegung des `ConfirmationDialogHost`.

### `Pages.de.resx`, `Pages.en.resx`, `Pages.resx` (Ressourcen)

- **Geänderte Keys:** `Confirmation_ReversePosting_Message` — neuer verständlicher Text ohne „Buchungsgruppe". Zieltext Deutsch/neutral sinngemäß: „Die Buchung und alle mit ihr zusammengehörigen Buchungen desselben Vorgangs werden storniert. Dabei werden Gegenbuchungen erzeugt; die ursprünglichen Buchungen bleiben als storniert erhalten. Für die ursprüngliche Buchung wird ein offener Kontoauszug erstellt, in dem sie verworfen oder erneut kontiert und gebucht werden kann. Dieser Vorgang kann nicht rückgängig gemacht werden. Fortfahren?" Englisch analog („…An open bank statement draft will be created for the original posting, where it can be discarded or re-assigned and booked…"). `Confirmation_ReversePosting_Title` bleibt unverändert.
- **Neue Keys:** `Ribbon_OpenStatementDraft` in allen drei Dateien (de: „Kontoauszug", en/neutral: „Statement draft" — neutraler Key folgt der jeweils benachbarten Praxis des `Ribbon_*`-Blocks).
- Keine neuen resx-Pakete, keine hartkodierten UI-Strings.

### `BlazorServerSync` (`FinanceManager.Tests.E2E/Helpers/BlazorServerSync.cs`, Test-Hilfsklasse)

- **Neue Methoden:** `WaitForStableElementAsync(IPage page, string selector, string stateKey, string description, int quietMilliseconds = 400, int timeoutMilliseconds = 30_000)` — zentrale Element-Stabilitätswarte mit parametrisiertem State-Key und beschreibender Timeout-Fehlermeldung.

### `ListPageGateway` (`FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`, Test-Hilfsklasse)

- **Geänderte Methoden:** `WaitForStableInteractiveListAsync` — delegiert an `BlazorServerSync.WaitForStableElementAsync` mit Selektor `.generic-list-table-wrap` und State-Key `__e2eStableWrap`; die lokale JS-Implementierung entfällt.

### `PostingReversalPlaywrightTests` (`FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`, E2E-Testklasse) — Restarbeiten

- **Geänderte Hilfsmethoden:** `WaitForPostingCardLoadedAsync` — delegiert die Stabilitätswarte an `BlazorServerSync.WaitForStableElementAsync` (Selektor `.card-view`, State-Key `__e2eStableCard`).
- **Neue/erweiterte Tests:** Dialogtext-Inhalt, Kontoauszug-Link-Navigation und Screenshots gemäß Abschnitt „E2E-Tests".

### `PostingsCardViewModelReversalTests` / `PostingsCardViewModelLinkedTests` (Testklassen)

- **Neue Tests:** Query-Parameter im Navigations-Payload, Enabled/Disabled und URL der Linked-Aktion gemäß Abschnitt „Tests".

## Datenbankmigrationen

Keine. Es entstehen keine neuen persistierten Felder oder Entitäten; `dotnet ef migrations add` darf für diese Anforderung nicht ausgeführt werden. Backup/Restore ist unberührt.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| Query-Parameter `statementDraft` (`CardPage`) | Muss als GUID parsebar sein, um als `ReversalStatementDraftId` übernommen zu werden | Ungültiges oder fehlendes Format: Parameter wird ignoriert, Linked-Aktion bleibt deaktiviert — kein Fehler, keine Blockade der Karte |

Keine weiteren Validierungen: keine neuen Benutzereingaben, keine externen Schnittstellenänderungen.

## Konfigurationsänderungen

Keine. Die bestehende Option `ShowConfirmations` wird wiederverwendet; keine neuen `appsettings`-Einträge, Feature-Flags, NuGet-/npm-Pakete oder Versionsänderungen.

## Seiteneffekte und Risiken

- **Bestehende Unit-Tests des Navigations-Payloads:** Tests, die das exakte `NavigateToPosting`-Payload (nackte GUID) pinnen, müssen auf das Query-Suffix ausgerichtet werden — Anpassung ist Teil dieses Plans.
- **Veralteter `statementDraft`-Parameter in gespeicherten URLs:** Lesezeichen/Reloads zeigen den Link weiterhin; das ist gewünscht. Verweist die ID auf einen inzwischen gebuchten/gelöschten Entwurf, greifen die bestehenden Fehler-/Leerzustände der Kontoauszug-Karte — kein neuer Fehlerpfad.
- **Dialogtextlänge:** Der erweiterte Erklärungstext wird länger; die vorhandenen geometrischen E2E-Assertions (BoundingBox) bleiben der CI-erzwungene Nachweis gegen Layout-Überlauf und werden im Happy-Path-Test weiter ausgeführt.
- **E2E-Zentralisierung:** Die Umstellung der beiden Hüllen muss verhaltensgleich bleiben; der gezielte Lauf der betroffenen Testklassen (PostingReversal plus mindestens eine listenbasierte Klasse, die `ListPageGateway` nutzt) ist der Nachweis.
- **API und MCP:** bleiben ohne zusätzliche UI-Bestätigung (bestätigte Scope-Ausschlüsse).
- **Drittanbieter-Lizenzen:** keine neuen oder geänderten Pakete, kein neues Lizenzrisiko.

### Querschnittsliste

| Fundstelle | Entscheidung | Begründung |
|------------|-------------|------------|
| `AGENT.md`:34–42 | Migriert (erledigt) | Die Bestätigungsregel ist bereits als erster Punkt der „Weiteren projektspezifischen Regeln" eingetragen. |
| `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:198–230 | Migriert (erledigt) / erneut betroffen | Die zentrale Bestätigung ist implementiert; im Restumfang werden Navigations-Payload und Linked-Gruppe erweitert. |
| `FinanceManager.Web` – Suche nach nativem Browser-`confirm()` | Bewusst unverändert | Keine Bestandsvorkommen; die Regel verbietet die Einführung weiterhin. |
| `FinanceManager.Web/Extensions/HttpClientExtensions.cs`:157–158 | Bewusst unverändert | `IConfirmationService` ist korrekt scoped registriert. |
| `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`:151–164 | Bewusst unverändert | Lazy-Zugriff mit Fallback existiert; `RequestOpenLinkedCard` wird unverändert wiederverwendet. |
| `FinanceManager.Web/ViewModels/ViewModelBase.cs`:71–79 | Bewusst unverändert | Paralleler Basistyp ist konform und wird von der Posting-Karte nicht benötigt. |
| `FinanceManager.Web/Services/NullConfirmationService.cs`:37–39 | Bewusst unverändert | No-op-Fallback bleibt für headless Tests erforderlich. |
| `FinanceManager.Web/Components/Pages/CardPage.razor`:41 | Migriert (erledigt) / erneut betroffen | Host-Verlegung ist implementiert; im Restumfang kommen der `statementDraft`-Query-Parameter und dessen Übergabe an das ViewModel hinzu. |
| `FinanceManager.Web/Components/Pages/CardPage.razor`:102–103 (bestehende `[SupplyParameterFromQuery]`-Parameter `back`/`prefill`) | Migriert (erweitert) | Genau diese Stelle wird erweitert: Der neue `statementDraft`-Parameter wird als dritter `[SupplyParameterFromQuery]`-Parameter nach demselben Muster ergänzt; `back` (inklusive `IsSameOriginUri`-Validierung) und `prefill` bleiben unverändert. |
| Guard und Präzedenzfall für anwendungsrelative Pfade (`FinanceManager.Tests/Web/RazorRootAbsolutePathTests`, Merge `f3b477e5`, Issue #702/PR #703) | Bewusst unverändert | Der Guard selbst bleibt unverändert, prüft aber nur root-absolute `href`/`src`-Literale in `*.razor`. Der neue Kontoauszug-Link entsteht dagegen in ViewModel-/Navigationscode (`OpenPostings`-Payload aus `RequestOpenLinkedCard`) und liegt damit außerhalb der Reichweite des Guards. Die Konformität zur Konvention anwendungsrelative Pfade wird daher bewusst auf anderem Weg erzwungen: URL-Pinning im Unit-Test `..._Enabled_AndRaisesOpenPostingsUrl` (Payload beginnt mit `card/statement-drafts/…` ohne führenden Slash) sowie die URL-Assertion im E2E-Linknavigations-Test. Zusätzlich folgt der Link dem Präzedenzfall `f3b477e5` in der Substanz: GUID-Normalisierung/-Validierung des Parameters, kein aktiver Link bei fehlendem oder malformed Ziel. |
| `FinanceManager.Web/Components/Pages/ListPage.razor`:57, `Home.razor`:90, `ReportDashboard.razor`:31 | Bewusst unverändert | Host-Einbindungen vorhanden und nicht betroffen. |
| `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`:5–24 | Bewusst unverändert | Generischer Host benötigt keine Änderung. |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`:5–21, 44–50 | Bewusst unverändert | Dialog unterstützt Resource-Keys, Severity und alle Abbruchwege bereits. |
| `FinanceManager.Web/wwwroot/css/app.css`:799–822 und 1211–1218 | Bewusst unverändert | Dialoggeometrie existiert; Einhaltung wird per E2E-Assertion nachgewiesen. |
| `FinanceManager.Web/Resources/Pages.de.resx`:3055–3068 und 3544–3546 | Migriert (erledigt) / erneut betroffen | Storno-Keys existieren; der Message-Text wird umformuliert und `Ribbon_OpenStatementDraft` ergänzt. |
| `FinanceManager.Web/Resources/Pages.en.resx`:3055–3068 und 3544–3546 | Migriert (erledigt) / erneut betroffen | Wie deutsche Datei. |
| `FinanceManager.Web/Resources/Pages.resx`:3055–3068 und 3548–3550 | Migriert (erledigt) / erneut betroffen | Neutrale Fallbacks werden analog aktualisiert; Key-Gleichstand bleibt Pflicht. |
| `FinanceManager.Web/Resources/Pages.de.resx`:2247–2249, `Pages.en.resx`:2247–2249, `Pages.resx`:2247–2249 | Bewusst unverändert | `Ribbon_Reverse` ist bereits lokalisiert und korrekt. |
| `FinanceManager.Web/Components/Shared/Ribbon.razor`:70–76 und 100–128 | Bewusst unverändert | Linked-Aktionen werden generisch als `#OpenStatementDraft` adressierbar gerendert; keine Strukturänderung. |
| `FinanceManager.Web/wwwroot/icons/sprite.svg`:41 | Bewusst unverändert | `undo` und `external` existieren. |
| Alle 44 produktiven `ConfirmAsync`-Verwendungen (`ContactDetail.razor`:140 bis `StatementDraftsListViewModel.cs`:576, vollständig in `inventory/querschnitt.md` gelistet) | Bewusst unverändert | Bereits konform; Bestandsnachrüstung ist ausdrücklich ausgeschlossen (Scope-Ausschluss 1). |
| `FinanceManager.Web/Controllers/PostingsController.cs`:173–200 | Bewusst unverändert | API-Endpunkt außerhalb des UI-Bestätigungsumfangs. |
| `FinanceManager.Web/Mcp/Tools/FmPostingReverseTool.cs`:9–17 | Bewusst unverändert | MCP-Tool mit eigenem Approval-Mechanismus; gibt `statementDraftId` bereits im Ergebnis aus. |
| `FinanceManager.Web/Components/Pages/Home.razor`:52 | Bewusst unverändert | Das `alert-link`-Muster wird nicht übernommen — der Link folgt der verbindlichen Ribbon-Konvention statt eines inhaltlichen Karten-Links. |
| `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`:616–617 | Bewusst unverändert | Präzedenzfall für Query-Parameter-Transport (`quickEdit`); die Funktion selbst ist nicht betroffen. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:61, `StatementDraftEntryItem.cs`:31, `NavigationManagerExtensions.cs`:78 | Bewusst unverändert | Bestehende anwendungsrelative Kontoauszug-Routen werden wiederverwendet, nicht geändert. |
| `FinanceManager.Web/Components/Pages/CardPage.razor`:234–236 (`OpenStatementDraft`-Handler) | Bewusst unverändert | Der Link nutzt `OpenPostings`/`RequestOpenLinkedCard` statt dieses ungeprüften Handlers; eine Änderung des Bestands-Handlers ist nicht Teil des Vorhabens. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs`:13 / `StatementDraftEntryCardViewModel.cs`:25 | Bewusst unverändert | Vorhandene Card-Routen werden als Linkziel wiederverwendet. |
| `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`:236–251 | Migriert | Erste Kopie der duplizierten Stabilitätswarte; wird auf die zentrale Methode delegiert. |
| `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`:477–503 | Migriert | Zweite Kopie der duplizierten Stabilitätswarte; wird auf die zentrale Methode delegiert. |

## Umsetzungsreihenfolge

1. **Dialogtexte umformulieren (de/en/neutral)**
   - Voraussetzungen: vorhandene resx-Dateien und `PagesStringLocalizer`; Keys existieren bereits.
   - Beschreibung: `Confirmation_ReversePosting_Message` in allen drei Dateien jargonfrei umformulieren und den Kontoauszug-Hinweis aufnehmen; Key-Gleichstand wahren. `PostingReversalConfirmationResourceTests` läuft unverändert weiter (prüft nur Vorhandensein), zusätzlich wird eine inhaltliche Pinning-Ergänzung gemäß Testabschnitt geplant.

2. **`Ribbon_OpenStatementDraft`-Ressourcen ergänzen**
   - Voraussetzungen: Schritt 1 (gleiche Dateien, ein Translation-Lauf).
   - Beschreibung: Key in `Pages.de.resx`, `Pages.en.resx` und `Pages.resx` eintragen.

3. **Query-Parameter-Übergabe und Linked-Aktion implementieren**
   - Voraussetzungen: Schritt 2 (Label); vorhandene Infrastruktur `[SupplyParameterFromQuery]`, `RequestOpenLinkedCard`, Route `card/statement-drafts/{id}` — alles im Repo vorhanden.
   - Beschreibung: `ReversalStatementDraftId`-Eigenschaft am `PostingsCardViewModel`; `NavigateToPosting`-Payload mit Query-Suffix; `statementDraft`-Parameter in `CardPage.razor` lesen, validieren und vor `InitializeAsync` übergeben; Linked-Aktion `OpenStatementDraft` ergänzen.

4. **Unit-Tests für Link und Navigation schreiben/anpassen**
   - Voraussetzungen: Schritt 3; vorhandene Testinfrastruktur `PostingsCardViewModelReversalTests`/`PostingsCardViewModelLinkedTests`.
   - Beschreibung: Neu- und Anpassungstests gemäß Testabschnitt; bestehende Payload-Pinning-Tests auf das Query-Suffix ausrichten.

5. **Zentrale E2E-Stabilitätswarte auslagern**
   - Voraussetzungen: `BlazorServerSync` vorhanden (bereits um `WaitForBlazorInteractivityAsync` erweitert).
   - Beschreibung: `WaitForStableElementAsync` implementieren; beide Duplikat-Stellen auf parametrisierte Hüllen umstellen; keine Verhaltensänderung.

6. **E2E-Tests für Dialogtext und Kontoauszug-Link erweitern**
   - Voraussetzungen: Schritte 1–5; vorhandene `PlaywrightWebAppFixture`, Seeds und Hilfsmethoden.
   - Beschreibung: Exakter Benutzerfluss gemäß E2E-Abschnitt inklusive Dialogtext-Assertion, Linknavigation bis zur Kontoauszug-Ansicht, geometrische Assertions und Abnahme-Screenshots.

7. **Verifikation und Gesamttests**
   - Voraussetzungen: Schritte 1–6.
   - Beschreibung: Gezielte `PostingReversalPlaywrightTests` sowie eine listenbasierte E2E-Klasse mit `ListPageGateway`-Nutzung ausführen; Screenshots sichtprüfen und in `test-results.md` dokumentieren; reguläre Tests, Integrationstests und E2E-Suite mit den bestehenden CI-artigen Befehlen ausführen. Keine Migration, keine Paketinstallation.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| ~~`ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi`~~ (bereits implementiert) | `PostingsCardViewModelReversalTests` | Reproduzierender Regressionstest der ursprünglichen Anforderung — erledigt, bleibt bestehen. |
| `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam` | `PostingsCardViewModelReversalTests` | Das `NavigateToPosting`-Payload hat die Form `{reversalId}?statementDraft={draftId}` mit der vom API-Ergebnis gelieferten `StatementDraftId`; bei leerer Storno-ID erfolgt weiterhin Reload ohne Navigation. |
| `GetRibbonRegisters_OpenStatementDraft_Disabled_WhenNoStatementDraftId` | `PostingsCardViewModelLinkedTests` (oder Reversal-Tests, nach vorhandenem Muster) | Ohne gesetzte `ReversalStatementDraftId` ist die Aktion vorhanden, aber deaktiviert. |
| `GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl` | `PostingsCardViewModelLinkedTests` | Mit gesetzter `ReversalStatementDraftId` ist die Aktion aktiviert; der Callback löst `OpenPostings` mit einem URL-Payload aus, das mit `card/statement-drafts/{draftId}` beginnt (ohne führenden Slash — Guard-Konvention) und keinen absoluten Pfad enthält. |
| `CardPage_MalformedStatementDraftQueryParam_IsIgnored` (Negativtest) | `FinanceManager.Tests/Components/CardPageBackNavigationTests` (bUnit, bestehende Query-Parameter-Infrastruktur mit `NavigateTo("card/postings/{id}?statementDraft=…")`) | Ein nicht als GUID parsebarer `statementDraft`-Wert (z. B. `not-a-guid`) wird ignoriert: Die Karte rendert ohne Fehler, `ReversalStatementDraftId` bleibt ungesetzt/`null` und die Linked-Aktion `OpenStatementDraft` bleibt deaktiviert. Kleinste belastbare Stufe: bUnit, weil die GUID-Validierung in `CardPage.OnParametersSetAsync` liegt und `CardPageTests`/`CardPageBackNavigationTests` bereits dieselbe bUnit-Infrastruktur für Query-Parameter-Fälle (`?back=…`) nutzen — ein E2E-Test wäre für diesen reinen Parsing-Pfad nicht erforderlich; der fehlende-Parameter-Pfad bleibt zusätzlich E2E-abgedeckt. |
| `GetRibbonRegisters_GroupOrder_PlacesLinkedLast_WithOpenStatementDraft` | `PostingsCardViewModelReversalTests` (Anpassung des bestehenden Gruppenreihenfolge-Tests) | Die Gruppenreihenfolge Navigation → Actions → Linked bleibt mit der zusätzlichen Aktion eingehalten. |
| `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn` | `PostingReversalConfirmationResourceTests` (Erweiterung) | Der deutsche Message-Text enthält „Kontoauszug" und sinngemäß „verworfen"/„erneut kontiert", der englische „statement draft" und „discard"/„re-assign"; der Text enthält nicht mehr den Modellbegriff „Buchungsgruppe" bzw. „posting group". |
| `ReversePostingRibbonResources_Exist_DeAndEn` | `PostingReversalConfirmationResourceTests` | `Ribbon_OpenStatementDraft` ist in de/en vorhanden, nicht leer und nicht gleich dem Key. |
| `BlazorServerSync.WaitForStableElementAsync` | Hilfsmethode (E2E-Infrastruktur) | Stellt die zentrale parametrisierte Element-Stabilitätswarte bereit; Verhaltensgleichheit wird durch die unverändert grünen bestehenden E2E-Tests belegt. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` (`PostingsCardViewModelReversalTests`) | Das erwartete Payload erhält das `statementDraft`-Query-Suffix; der Test wird auf die neue Payload-Form ausgerichtet bzw. durch den neuen dedizierten Test ersetzt. |
| `ConfirmDialog_RendersReversePostingRequest_WithWarningSeverity` (`ConfirmDialogTests`) | Keine fachliche Änderung nötig (Resource-Keys unverändert); allenfalls Referenztexte der Passthrough-Localizer-Erwartungen prüfen. |
| `PostingReversalPlaywrightTests` (alle vier bestehenden Tests) | Keine Verhaltensänderung der Abläufe, aber `WaitForPostingCardLoadedAsync` wird auf die zentrale Hülle umgestellt; der Happy-Path-Test wird um Link- und Textassertions erweitert. |
| Listenbasierte E2E-Tests, die `ListPageGateway` nutzen | Keine Teständerung nötig; sie laufen implizit über die zentralisierte Hülle und belegen deren Verhaltensgleichheit. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Happy Path komplett: Security-Buchung öffnen → `#Reverse` → Dialog erscheint mit neuem Text (Assertion auf den Kontoauszug-Hinweis in der Sprache des Testbenutzers) → geometrische Assertions → Bestätigen → Navigation zur Storno-Buchung mit `statementDraft` in der URL → Linked-Aktion `#OpenStatementDraft` aktiviert → Screenshot `posting-reversal-confirmed-card.png` | `PostingReversalPlaywrightTests.ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` (Erweiterung) | Dialogtext verständlich inkl. Kontoauszug-Hinweis; Link wird nach Stornierung angeboten | Nur der reale Browserfluss belegt Dialogtext, Navigation mit Query-Parameter und Ribbon-Zustand in der neu aufgebauten Karte |
| Pflicht | Linknavigation: Von der Storno-Buchung `#OpenStatementDraft` klicken → URL wird `card/statement-drafts/{draftId}` (anwendungsrelativ, kein Root-Pfad) → Kontoauszug-Karte lädt stabil (`.card-view` über zentrale Hülle) und zeigt den Entwurf → Datenbank-Gegenprobe: Der angezeigte Entwurf ist der serverseitig zum Storno erzeugte (`OriginalFileName` `REVERSAL_…`) → Screenshot `posting-reversal-statement-draft.png` | `PostingReversalPlaywrightTests` (neuer Test, z. B. `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft`) | Klick auf den Link navigiert zur Kontoauszug-Ansicht | Der Zusammenhang „Query-Parameter → neue ViewModel-Instanz → aktivierter Link → Zielkarte" ist nur ende-zu-ende prüfbar; Unit-Tests decken die CardPage-Parameterübergabe nicht ab |
| Pflicht | Abbrechen bleibt unverändert zustandsneutral (bestehender Test, weiterlaufen lassen) | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | Abbruch ohne API-/Datenbankwirkung | Regressionsschutz des Bestätigungsdialogs |
| Pflicht | Deaktivierte Dialoge (bestehender Test, weiterlaufen lassen) | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` | Sofortige Ausführung ohne Dialog | Regressionsschutz der Benutzeroption |
| Pflicht | Direktaufruf ohne Query-Parameter: Storno-Buchung über die Liste/direkte URL ohne `statementDraft` öffnen → `#OpenStatementDraft` ist deaktiviert, kein Fehler | `PostingReversalPlaywrightTests` (neuer Test oder in bestehende Klasse integriert) | Kein wirkungsloser/aktiver Link ohne bekannten Kontoauszug | Sichtbarkeitsregel ist nur im gerenderten Ribbon prüfbar |
| Pflicht | Verhaltensgleichheit der zentralisierten Stabilitätswarte: mindestens eine listenbasierte E2E-Klasse, die `ListPageGateway` nutzt, läuft unverändert grün | Bestehende Listen-E2E-Tests (z. B. Postings-Listenklasse) — gezielter Lauf, keine neuen Tests | Zentrale Auslagerung ohne Regression | Die fragile Synchronisation trägt zentrale Aussagen; Verhaltensgleichheit muss im realen Browserlauf belegt sein |
| Pflicht | Abnahme-Screenshots: Dialog mit neuem Text, Storno-Karte mit aktiviertem Link, Kontoauszug-Ansicht | `CaptureAsync`-Aufrufe in den erweiterten/neuen Tests, Ablage in `acceptance-shots/` | Sichtprüfung der Texte und des Links durch den Anwender | Reale Abnahme erfordert prüfbare visuelle Artefakte |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Erweiterung um Dialogtext-Assertion (Kontoauszug-Hinweis), URL-Query-Assertion, Enabled-Nachweis des Links und zusätzliche Screenshots. |
| `WaitForPostingCardLoadedAsync`-Nutzungen in `PostingReversalPlaywrightTests` | Umstellung auf die zentrale Hülle (interne Implementierung, keine Szenarioänderung). |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Storno mit Dialog, Hinweis und Kontoauszug-Link | Nutzerklick auf „Stornieren" in der Posting-Detailkarte | Nicht stornierte Security-Buchung in einer Gruppe mit Bankbuchung; `ShowConfirmations` aktiviert; noch kein Kontoauszug vorhanden (wird serverseitig erzeugt) | Reverse → Dialog mit verständlichem Text inkl. Kontoauszug-Hinweis → Bestätigen → Navigation zur Storno-Buchung (URL enthält `statementDraft`) → Linked-Aktion aktiviert → Klick → Kontoauszug-Karte | Dialog zeigt den neuen Text; Storno-Buchung wird angezeigt; Kontoauszug-Karte mit dem Entwurf der Originalbuchung öffnet sich; dort kann verworfen oder erneut kontiert und gebucht werden | E2E-Tests gemäß Tabelle plus Screenshots (`posting-reversal-confirmation-dialog.png`, `posting-reversal-confirmed-card.png`, `posting-reversal-statement-draft.png`) |
| 2 | Abbruch | Nutzerklick auf „Stornieren", dann Abbrechen/X/Backdrop | Wie #1 | Dialog öffnet → Abbruch | Kein API-Aufruf, keine Änderung, Karte unverändert | E2E `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` |
| 3 | Deaktivierte Dialoge | Nutzer mit `ShowConfirmations == false` klickt „Stornieren" | Benutzeroption vor dem ersten Aufruf persistiert deaktiviert | Reverse → kein Dialog → sofortige Ausführung inkl. Navigation mit Query-Parameter | Storno erfolgt ohne Abfrage; Link ist dennoch verfügbar | E2E `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` (um Link-Assertion ergänzt) |
| 4 | Direktaufruf ohne Kontoauszug-Bezug (fehlender oder malformed Parameter) | Nutzer öffnet eine Storno-Buchung über die Posting-Liste bzw. mit ungültigem `statementDraft`-Wert in der URL | Storno-Buchung existiert; kein oder kein GUID-förmiger `statementDraft`-Parameter in der URL | Karte öffnen | Linked-Aktion `OpenStatementDraft` ist deaktiviert; kein Fehler, keine wirkungslose scheinbar aktive Aktion | E2E Direktaufruf-Test (fehlender Parameter); bUnit `CardPage_MalformedStatementDraftQueryParam_IsIgnored` (malformed Parameter) |
| 5 | Warte-/Unterbrechungsfall während des Dialogs | Dialog offen, Nutzer lädt die Seite neu / Circuit bricht ab | Wie #1, Dialog wartet auf Entscheidung | Unterbrechung → erneutes Öffnen der Karte | Buchung unverändert (kein mutierender Aufruf vor der Entscheidung); Nutzer muss „Stornieren" erneut auslösen — es gibt keinen fortzusetzenden Hintergrundprozess | Durch bestehenden Aufbau des zentralen Bestätigungsmechanismus abgesichert (unit-testbar), kein neuer E2E-Test erforderlich |
| 6 | Serverseitiger Fehler nach Bestätigung | Nutzer bestätigt, Server lehnt ab | Buchung ohne stornierbare Gruppenkonstellation | Bestätigen → API-Fehler | Fehlermeldung auf der Karte, keine Navigation, keine Teilstornierung | E2E `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` (bestehend) |

## Offene Punkte

Keine. Die bisherigen Klärungen sind in den Scope-Ausschlüssen und Designentscheidungen eingearbeitet; die Scope-Ausschlüsse 6–8 sind durch die ausdrückliche Anwenderbestätigung vom 2026-12-18 („Die drei Ausschlüsse sind bestätigt.") bestätigt — die Evidenz ist im Abschnitt „Scope-Ausschlüsse" dokumentiert.

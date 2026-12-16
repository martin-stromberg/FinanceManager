# Umsetzungsplan: Bestätigungsdialog für die Stornierung einer Buchung

## Übersicht

Die Ribbon-Aktion `Reverse` auf der Posting-Detailkarte wird vor dem bisher direkten Aufruf von `IApiClient.Postings_ReverseAsync` an den zentralen `IConfirmationService` angebunden. Dabei werden die vorhandene Benutzeroption `ShowConfirmations`, der bereits auf `/card/postings/{id}` eingebundene `ConfirmationDialogHost` und lokalisierte resx-Texte für Deutsch und Englisch wiederverwendet; Datenmodell, API, MCP-Storno und serverseitige `PostingReversalService`-Fachlogik bleiben unverändert. Ergänzend wird in `AGENT.md` eine dauerhafte Projektregel verankert, die zentrale Bestätigungen für künftige destruktive oder hochwirksame UI-Aktionen verbindlich macht.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine einzelne Stornierung einer bereits geladenen, nicht stornierten Originalbuchung (`Posting`), ausgelöst aus ihrer Detailkarte `/card/postings/{id}`; Gruppenmitglieder werden weiterhin ausschließlich serverseitig durch die vorhandene All-or-nothing-Fachlogik verarbeitet. |
| Auslösende Ereignisse | Nutzerklick auf die sichtbare, nicht deaktivierte Ribbon-Aktion `Reverse` (Label `Ribbon_Reverse`) in der Gruppe `Ribbon_Group_Actions`; zusätzlich sind Abbrechen, Schließen oder Backdrop-Klick im geöffneten Bestätigungsdialog relevante Benutzerereignisse. |
| Erwartete Wirkung | Bei aktivierter Benutzeroption `ShowConfirmations` erscheint vor jeder Ausführung der modale zentrale Bestätigungsdialog. Erst nach Bestätigen wird `Postings_ReverseAsync` aufgerufen; danach bleibt das bisherige Verhalten unverändert (Navigation zur ersten `CreatedReversalIds`-ID, Reload bei fehlender ID, Fehleranzeige bei API-Fehlschlag). Bei Abbruch erfolgt kein API-Aufruf und keine Zustandsänderung. Bei deaktivierter Benutzeroption läuft die Aktion ohne Dialog sofort durch. |
| Umgang mit fehlenden Objekten | Benutzeroption `ShowConfirmations`: bereits vorhanden, wird wiederverwendet; bei fehlendem/unlesbarem Profil gilt der vorhandene Fallback des `ConfirmationService` auf aktivierte Bestätigungen. `IConfirmationService`: bereits scoped registriert und über `BaseViewModel.ConfirmationService` verfügbar, wird wiederverwendet. `ConfirmationDialogHost`: bereits auf `CardPage.razor` eingebunden, wird wiederverwendet. `Posting == null`: `ReverseAsync` bleibt ohne Bestätigung und ohne API-Aufruf wirkungslos. Bereits stornierte Buchungen oder Storno-Buchungen: vorhandene Deaktivierung der Ribbon-Aktion bleibt bestehen; es wird keine Aktion aktiviert oder erzeugt. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Umstellung anderer destruktiver oder hochwirksamer Bestandsaktionen außerhalb der Posting-Stornoaktion | Die Inventur zeigt bereits 44 zentrale `ConfirmAsync`-Verwendungen; eine erneute fachliche Bewertung oder Nachrüstung weiterer Aktionen ist ausdrücklich nicht Teil dieses Fehlerberichts. Die neue Projektregel gilt verbindlich für künftige Implementierungen. | bestätigt (2026-12-16) |
| 2 | Keine serverseitige Bestätigungspflicht und kein Confirm-Flag an `POST api/postings/{id}/reverse` | Die Anforderung verlangt ausschließlich UI-seitige Bestätigung über `IConfirmationService`; der API-Endpunkt ist kein UI-Auslöser und bleibt für autorisierte API-Clients unverändert. | bestätigt (2026-12-16) |
| 3 | Keine Änderung am MCP-Tool `fm_posting_reverse` | Das Tool besitzt bereits einen eigenen persistenten Approval-Queue-Mechanismus und ist keine synchrone UI-Aktion. | bestätigt (2026-12-16) |
| 4 | Keine Änderung an `PostingReversalService`, erzeugten Gegenbuchungen, Auszugsentwürfen, Cache-Invalidierung oder der bisherigen Navigationslogik | Der fachliche Storno-Prozess ist bereits implementiert und durch Tests abgesichert; der Fehler betrifft nur die fehlende UI-Rückfrage. | bestätigt (2026-12-16) |
| 5 | Keine native Browser-Abfrage (`confirm()`/`window.confirm`) und keine zusätzliche unumgängliche Abfrage bei deaktivierter Option | Die Benutzeroption `ShowConfirmations` darf nur über den zentralen Dienst wirken; ein fester Browserdialog würde sie umgehen und die einheitliche Dialoginfrastruktur verletzen. | bestätigt (2026-12-16) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Bestätigungsintegration | Vorhandener Service Layer der UI: `BaseViewModel.ConfirmationService` ruft `IConfirmationService.ConfirmAsync` mit einer `ConfirmationRequest` auf; kein eigener Dialog, kein JavaScript und keine neue Infrastruktur | Exakter Präzedenzfall ist `BankAccountCardViewModel.SavePendingAsync`; außerdem sind Host, Geometrie, Lokalisierung, Fokusverhalten und `ShowConfirmations`-Caching bereits implementiert und getestet. |
| Position der Prüfung in `ReverseAsync` | Die Bestätigung erfolgt nach dem Guard `Posting == null`, aber vor `Loading = true`, vor Fehlerreset und vor dem API-Aufruf | Nur so ist der geforderte Abbruchpfad wirklich zustandsneutral: Weder API-Aufruf noch sichtbarer Lade-/Fehlerzustand werden begonnen. Die Option `ShowConfirmations == false` kostet nur den vorhandenen lazy Profilaufruf des zentralen Dienstes. |
| Severity | `ConfirmationSeverity.Warning` | Die Stornierung ist hochwirksam, löscht aber keine Datensätze: Originale bleiben als storniert erhalten und Gegenbuchungen werden ergänzt. Damit entspricht sie eher Archivieren/Verbuchen/Kontotypwechsel (`Warning`) als permanenten Löschungen (`Critical`). |
| Dialogtexte | Spezifische Keys `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` ohne `MessageArgs`; `ContextId = $"ReversePosting:{Id}"`; Standardschaltflächen `Btn_Cancel`/`Btn_Confirm` bleiben unverändert | Spezifische Texte können die Gruppenwirkung verständlich erklären. Entitätsdaten wie Betreff oder Betrag sind für die Entscheidung nicht erforderlich und würden Übersetzung, Länge und Dialoggeometrie unnötig belasten. Die `ContextId` folgt dem Diagnosemuster aus `SavingsPlanCardViewModel.RemoveAccountLinkAsync`. |
| Neutralressource `Pages.resx` | Die neuen Keys werden zusätzlich zur verpflichtenden de/en-Pflege in `Pages.resx` eingetragen; die neutralen Texte folgen den benachbarten bestehenden `Confirmation_*`-Fallbacks und damit der deutschen Formulierung | Der Pre-Commit-Translation-Check verlangt Key-Gleichstand innerhalb eines resx-Pakets. Die nächstliegende bestehende Praxis im `Confirmation_*`-Block ist deutsch neutral, auch wenn die Datei historisch uneinheitlich ist. |
| Projektregel | Ergänzung als eigener erster Bullet im bestehenden Abschnitt `Weitere projektspezifische Regeln` von `AGENT.md` | Dort stehen bereits verbindliche UI-/Prozessregeln; ein eigener neuer Abschnitt würde die Regel weniger sichtbar von gleichartigen Vorgaben trennen. |
| E2E-Platzierung | Bestehende `PostingReversalPlaywrightTests` erweitern statt eine parallel seedende neue Testklasse zu erzeugen | Die Klasse besitzt bereits produktionsnahe Security-/SavingsPlan-Seeds, Blazor-Interaktivitätswarten und Datenbank-Gegenproben. Die neuen Dialogschritte sind dieselbe Benutzerfunktion und sollen die bestehenden Direktausführungs-Erwartungen ersetzen. |

## Programmabläufe

### Storno mit aktivierten Bestätigungsdialogen und Bestätigen

1. `Ribbon.razor` ruft bei aktivierter Aktion `Reverse` deren `Callback` auf; der Callback ruft unverändert `ReverseAsync()` im `PostingsCardViewModel`.
2. `ReverseAsync` bricht bei `Posting == null` weiterhin sofort ab.
3. `ReverseAsync` erzeugt eine `ConfirmationRequest` mit `TitleResourceKey = "Confirmation_ReversePosting_Title"`, `MessageResourceKey = "Confirmation_ReversePosting_Message"`, `ContextId = $"ReversePosting:{Id}"` und `Severity = ConfirmationSeverity.Warning` und ruft `await ConfirmationService.ConfirmAsync(request)` auf.
4. `ConfirmationService.ConfirmAsync` liest `ShowConfirmations` lazy über `IApiClient.UserSettings_GetProfileAsync` und nutzt den vorhandenen scoped Cache; bei unlesbarem/fehlendem Profil gilt der vorhandene Fallback `true` für aktivierte Dialoge.
5. Bei aktivierten Dialogen speichert der Service die Anfrage als `CurrentRequest` und löst `OnShow`/`OnChanged` aus.
6. Der auf `CardPage.razor` bereits eingebundene `ConfirmationDialogHost` rendert `ConfirmDialog`; dieser zeigt die lokalisierten Texte, fokussiert initial Abbrechen und liegt als `.split-center.confirm-dialog-layer` modal über der Karte.
7. Während des Wartens ist der interne Zustand: `ReverseAsync` wartet auf die `TaskCompletionSource`, `CurrentRequest` ist gesetzt, kein API-Aufruf wurde gestartet, `Loading` bleibt unverändert. Der Nutzer sieht den modalen Dialog als eindeutige Blockade und kann nur bestätigen oder abbrechen.
8. Klickt der Nutzer die Nicht-`.secondary`-Schaltfläche in `.confirm-dialog-actions`, ruft `ConfirmDialog.OnConfirm` `ConfirmationService.SetResult(true)`; der Dialog wird entfernt und `ConfirmAsync` liefert `true`.
9. Erst jetzt setzt `ReverseAsync` `Loading = true`, löscht den vorherigen Fehlerzustand und ruft `IApiClient.Postings_ReverseAsync(Id)` auf.
10. Bei Erfolg bleibt der bestehende Ablauf unverändert: erste `CreatedReversalIds`-ID löst `RaiseUiActionRequested("NavigateToPosting", reversalId.ToString())` aus; ohne erzeugte ID wird `ReloadAsync()` aufgerufen. Fehler und Ausnahmen laufen weiterhin über `SetError` und das `finally` mit `Loading = false`.

Beteiligte Klassen/Komponenten: `PostingsCardViewModel`, `Ribbon.razor`, `BaseViewModel`, `IConfirmationService`, `ConfirmationService`, `ConfirmationRequest`, `ConfirmationDialogHost.razor`, `ConfirmDialog.razor`, `IApiClient`, `CardPage.razor`.

### Abbruch der Stornierung

1. Die Schritte 1–7 des Bestätigungsablaufs werden ausgeführt; der modale Dialog wartet auf eine Entscheidung.
2. Der Nutzer klickt Abbrechen (`.confirm-dialog-actions button.secondary`), das Schließen-Symbol oder den Backdrop (`.split-center.confirm-dialog-layer`).
3. `ConfirmDialog.OnCancel` bzw. `OnBackdropClick` ruft `ConfirmationService.Cancel()`; `ConfirmAsync` liefert `false`.
4. `ReverseAsync` verlässt die Methode unmittelbar vor dem Lade-/API-Block. Es finden kein `Postings_ReverseAsync`-Aufruf, keine Navigation, kein Reload, kein `SetError` und keine persistente oder sichtbare Zustandsänderung statt; die Detailansicht bleibt auf derselben Buchung.

Beteiligte Klassen/Komponenten: `PostingsCardViewModel`, `IConfirmationService`, `ConfirmationService`, `ConfirmationDialogHost.razor`, `ConfirmDialog.razor`.

Wiederaufnahme nach Unterbrechung des Wartens: Aktualisiert der Nutzer die Seite, schließt er den Browser oder reißt die Blazor-Server-Circuit-Verbindung während des Dialogs ab, endet der scoped `ConfirmationService` samt wartendem Aufruf, ohne dass der API-Aufruf begonnen wurde. Nach erneutem Öffnen der Karte ist die Buchung unverändert; der Nutzer muss `Reverse` erneut auslösen. Es existiert kein fortzusetzender Hintergrundprozess und keine halb ausgeführte Stornierung, weil der mutierende Aufruf erst nach der Entscheidung beginnt.

### Storno bei deaktivierten Bestätigungsdialogen

1. Die Ribbon-Aktion ruft `ReverseAsync` wie im Bestätigungsablauf auf.
2. `ConfirmationService.ConfirmAsync` liest `ShowConfirmations == false` aus dem Benutzerprofil (oder dem scoped Cache) und liefert sofort `true`, ohne `CurrentRequest`, `OnShow` oder sichtbaren Dialog zu erzeugen.
3. `ReverseAsync` setzt direkt mit dem bisherigen Lade-/API-Ablauf fort. Es gibt keine zusätzliche Abfrage und keinen Browser-`confirm()`.

Beteiligte Klassen/Komponenten: `PostingsCardViewModel`, `ConfirmationService`, `IApiClient`, `User`/`UserProfileSettingsDto` (nur bestehender Leseweg).

### Serverseitiger Fehler nach Bestätigung

1. Der Nutzer bestätigt den Dialog.
2. `Postings_ReverseAsync` schlägt fehl oder liefert `null` (z. B. weil serverseitig keine zulässige Bankbuchung als Entwurfsquelle existiert).
3. Der unveränderte Fehlerpfad setzt `SetError(api.LastErrorCode, api.LastError ?? "Reversal failed")`; es erfolgt keine Navigation. Bereits vorhandene Datenbank-Gegenproben in den E2E-Tests zeigen, dass keine Teilstornierung entsteht.

Beteiligte Klassen/Komponenten: `PostingsCardViewModel`, `IApiClient`, `PostingsController`, `PostingReversalService` (unverändert).

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `PostingReversalConfirmationResourceTests` | Testklasse | Pinnt das Vorhandensein und die nicht-leeren de/en-Übersetzungen der neuen `Confirmation_ReversePosting_*`-Keys über den realen `PagesStringLocalizer`. |

Es entstehen keine Produktivklassen, keine Datenmodellklassen, keine Enums und keine Interfaces.

## Änderungen an bestehenden Klassen

### `PostingsCardViewModel` (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`, ViewModel)

- **Neue Eigenschaften:** Keine.
- **Neue Methoden:** Keine.
- **Geänderte Methoden:** `ReverseAsync()` — ergänzt nach dem Guard `Posting == null` und vor `Loading = true` den zentralen `ConfirmationService.ConfirmAsync`-Aufruf mit `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message`, `ContextId = $"ReversePosting:{Id}"` und `ConfirmationSeverity.Warning`; bei Rückgabewert `false` erfolgt ein sofortiger Return ohne API-Aufruf, Ladezustand, Fehlerzustand, Reload oder Navigation. Der anschließende API-/Navigations-/Fehlerpfad bleibt unverändert.
- **Neue Events:** Keine.
- **Neue Event-Handler:** Keine.
- **Unverändert:** Ribbon-Definition, Gruppenreihenfolge, Labels, Icons, Deaktivierung für `IsReversed`/`IsReversal` und `MobileShortcut`-Verhalten.

### `AGENT.md` (Projektregelwerk)

- **Änderung:** Im Abschnitt `Weitere projektspezifische Regeln` wird ein neuer erster Bullet eingefügt. Inhaltliche Zielvorgabe: Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter dürfen aus der UI erst nach zentraler Bestätigung über `IConfirmationService.ConfirmAsync` ausgeführt werden; direkte API-Aufrufe solcher Aktionen aus Razor-/ViewModel-Code ohne diese Prüfung sowie native Browser-`confirm()`-Dialoge sind unzulässig. Die globale Option `ShowConfirmations` darf nicht durch Aufrufer umgangen werden; explizit dokumentierte Nicht-UI-Freigabemechanismen wie MCP-Approvals bleiben zulässig.

### `Pages.de.resx`, `Pages.en.resx`, `Pages.resx` (Ressourcen)

- **Neue Keys:** `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` in allen drei Dateien.
- **Geplante Texte:** Deutsch/neutral: Titel `Stornierung bestätigen`; Nachricht sinngemäß „Die Buchung und alle Buchungen ihrer Buchungsgruppe werden storniert. Dabei werden Gegenbuchungen erzeugt; die ursprünglichen Buchungen bleiben als storniert erhalten. Dieser Vorgang kann nicht rückgängig gemacht werden. Fortfahren?“ Englisch: Titel `Confirm reversal`; Nachricht sinngemäß „The posting and all postings in its posting group will be reversed. Reversal postings will be created, and the original postings will remain marked as reversed. This action cannot be undone. Continue?“ Die endgültige Interpunktion folgt dem Stil benachbarter `Confirmation_*`-Texte; es werden keine hartkodierten UI-Strings verwendet.

### `PostingsCardViewModelReversalTests` (Testklasse)

- **Geänderte Hilfsmethoden:** `CreateVm` erhält einen optionalen `Mock<IConfirmationService>`-Parameter bzw. eine vergleichbare Registrierungsmöglichkeit im ServiceProvider; ohne Registrierung bleibt der vorhandene `NullConfirmationService`-Fallback erhalten.
- **Neue Tests:** Abbrechen, Bestätigen inklusive Request-Vertrag und deaktivierte Bestätigungen gemäß Abschnitt „Tests“.
- **Angepasste Tests:** Die bisherigen Erfolgs-/Fehlerpfadtests werden so registriert bzw. dokumentiert, dass sie bewusst den bestätigten Pfad ausführen und nicht versehentlich nur den No-op-Fallback messen.

### `ConfirmDialogTests` (bUnit-Testklasse)

- **Neue Tests:** Rendering einer storno-spezifischen `ConfirmationRequest` inklusive Resource-Keys und Severity-CSS-Klasse; die bestehenden generischen Bestätigen-/Abbrechen-Tests bleiben unverändert.

### `PostingReversalPlaywrightTests` (E2E-Testklasse)

- **Neue Hilfsmethoden:** `OpenReverseConfirmationAsync` bzw. ein klar benannter Helper für Interaktivitätswarten, Klick auf `#Reverse` und Warten auf `.confirm-dialog`; `AssertConfirmationDialogGeometryAsync` für BoundingBox-Assertions; `CaptureAsync` für Abnahme-Screenshots; `SetShowConfirmationsAsync(Guid userId, bool enabled)` zum direkten Persistieren der Benutzeroption in der SQLite-Testdatenbank vor dem ersten bestätigungspflichtigen Aufruf.
- **Geänderte Tests:** Die beiden bestehenden Direktausführungs-E2E-Tests erhalten den erforderlichen Bestätigungsschritt.
- **Neue Tests:** Abbrechen-, deaktivierte-Dialoge- und Dialoggeometrie-Nachweis gemäß Abschnitt „E2E-Tests“.

## Datenbankmigrationen

Keine. Es entstehen keine neuen persistierten Felder oder Entitäten; `ShowConfirmations` und die Storno-Felder existieren bereits. `dotnet ef migrations add` darf für diese Anforderung nicht ausgeführt werden.

## Validierungsregeln

Keine. Es werden keine neuen Benutzereingaben oder externen Schnittstellenfelder eingeführt. Die vorhandene UI-Deaktivierung für `IsReversed`/`IsReversal` sowie die serverseitige Validierung in `PostingReversalService.CanReverseAsync` bleiben unverändert; die UI-Bestätigung ist keine semantische Wertebereichsprüfung.

## Konfigurationsänderungen

Keine. Die bestehende benutzerspezifische Option `ShowConfirmations` wird ausschließlich wiederverwendet. Es werden keine `appsettings`-Einträge, Feature-Flags, NuGet-/npm-/PyPI-Pakete oder sonstigen externen Abhängigkeiten hinzugefügt oder versionsverändert.

## Seiteneffekte und Risiken

- **Bestehende E2E-Stornotests:** Sie modellieren aktuell Direktausführung und brechen nach der Änderung erwartbar, bis der Bestätigungsschritt eingebaut ist; die Anpassung ist Teil dieses Plans.
- **ViewModel-Tests ohne `IConfirmationService`:** Der `NullConfirmationService` liefert weiterhin `true`; solche Tests beweisen nicht den sichtbaren Dialog. Daher werden dedizierte Mock-/Real-Service-Tests ergänzt und die bisherigen Tests eindeutig eingeordnet.
- **Dialogtextlänge:** Die gruppenbezogene Erklärung ist länger als generische Löschtexte. Das geometrische E2E-Assertion-Muster verhindert unbemerkten Layout-Überlauf.
- **Wartezustand bei geöffnetem Dialog:** Bis zur Entscheidung startet kein API-Aufruf; ein Browser-/Circuit-Abbruch verwirft den wartenden Callback zustandsneutral. Es entsteht kein wiederaufzunehmender Hintergrundprozess.
- **Scoped Profilcache:** `ConfirmationService` cached `ShowConfirmations` pro Circuit/Scope. Tests, die die Option direkt in der Datenbank ändern, müssen dies vor dem ersten bestätigungspflichtigen Aufruf des Nutzers tun; das ist in den E2E-Schritten festgelegt.
- **API und MCP:** Direkte API-Aufrufe und das approval-pflichtige MCP-Tool bleiben bewusst ohne zusätzliche UI-Bestätigung. Das ist ein akzeptierter Scope-Ausschluss, keine versehentliche Schutzlücke dieser Änderung.
- **Backup/Restore:** Unberührt, weil keine persistierten Felder entstehen; bestehende Backup-Tests bleiben Bestandsschutz.
- **Drittanbieter-Lizenzen:** Keine neuen oder geänderten Pakete, daher kein neues Lizenzrisiko.

### Querschnittsliste

| Fundstelle | Entscheidung | Begründung |
|------------|-------------|------------|
| `AGENT.md`:34–42 | Migriert | Hier fehlt die geforderte allgemeine Regel; der Abschnitt erhält die neue verbindliche Bestätigungsregel. |
| `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`:198–230 | Migriert | Dies ist der fehlerhafte Direktaufruf der Storno-API; `ReverseAsync` erhält die zentrale Bestätigungsprüfung. |
| `FinanceManager.Web` – Suche nach nativem Browser-`confirm()` | Bewusst unverändert | Es gibt keine Bestandsvorkommen; durch die neue Regel bleibt die Einführung solcher Dialoge verboten, eine Codemigration ist nicht erforderlich. |
| `FinanceManager.Web/Extensions/HttpClientExtensions.cs`:157–158 | Bewusst unverändert | `IConfirmationService` ist bereits korrekt scoped registriert; die Stornoaktion kann ihn ohne Registrierungsänderung nutzen. |
| `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`:151–164 | Bewusst unverändert | Der benötigte lazy Zugriff mit `NullConfirmationService`-Fallback existiert bereits im Vererbungszweig der Posting-Karte. |
| `FinanceManager.Web/ViewModels/ViewModelBase.cs`:71–79 | Bewusst unverändert | Der parallele ältere Basistyp ist bereits konform und wird von `PostingsCardViewModel` nicht benötigt; eine Angleichung ist nicht Teil des Fehlers. |
| `FinanceManager.Web/Services/NullConfirmationService.cs`:37–39 | Bewusst unverändert | Der No-op-Fallback ist für headless/Tests weiterhin erforderlich und ersetzt in Produktion nicht den registrierten zentralen Dienst. |
| `FinanceManager.Web/Components/Pages/CardPage.razor`:41 | Bewusst unverändert | `/card/postings/{id}` besitzt hier bereits den erforderlichen `ConfirmationDialogHost`. |
| `FinanceManager.Web/Components/Pages/ListPage.razor`:57, `Home.razor`:90, `ReportDashboard.razor`:31 | Bewusst unverändert | Diese übrigen Host-Einbindungen sind bereits vorhanden und von der Posting-Kartenaktion nicht betroffen. |
| `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`:5–24 | Bewusst unverändert | Der Host rendert `CurrentRequest` generisch und benötigt keine storno-spezifische Logik. |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`:5–21, 44–50 | Bewusst unverändert | Der Dialog unterstützt Resource-Keys, Severity, Bestätigen, Abbrechen, Schließen und Backdrop bereits vollständig. |
| `FinanceManager.Web/wwwroot/css/app.css`:799–822 und 1211–1218 | Bewusst unverändert | Overlay-Schichtung und Begrenzung der Dialoggeometrie existieren; die Einhaltung wird durch E2E-Geometrie-Assertions nachgewiesen statt CSS zu ändern. |
| `FinanceManager.Web/Resources/Pages.de.resx`:3055–3068 und 3544–3546 | Migriert | Die deutschen storno-spezifischen `Confirmation_ReversePosting_*`-Texte fehlen und werden ergänzt. |
| `FinanceManager.Web/Resources/Pages.en.resx`:3055–3068 und 3544–3546 | Migriert | Die englischen storno-spezifischen `Confirmation_ReversePosting_*`-Texte fehlen und werden ergänzt. |
| `FinanceManager.Web/Resources/Pages.resx`:3055–3068 und 3548–3550 | Migriert | Der Translation-Check verlangt Key-Gleichstand; die neutralen Fallbacks werden passend zum benachbarten `Confirmation_*`-Block ergänzt. |
| `FinanceManager.Web/Resources/Pages.de.resx`:2247–2249, `Pages.en.resx`:2247–2249, `Pages.resx`:2247–2249 | Bewusst unverändert | Das vorhandene Ribbon-Label `Ribbon_Reverse` ist bereits lokalisiert und fachlich korrekt. |
| `FinanceManager.Web/Components/Shared/Ribbon.razor`:70–76 und 100–128 | Bewusst unverändert | Die Stornoaktion ist bereits als `#Reverse` adressierbar; keine Ribbon-Struktur- oder Renderingänderung nötig. |
| `FinanceManager.Web/wwwroot/icons/sprite.svg`:41 | Bewusst unverändert | Das verwendete `undo`-Symbol existiert bereits. |
| `FinanceManager.Web/Components/Pages/ContactDetail.razor`:140 | Bewusst unverändert | Alias-Löschen nutzt bereits zentrale Bestätigung mit `Critical`; die fachliche Operation wird nicht verändert. |
| `FinanceManager.Web/Components/Pages/ReportDashboard.razor`:1458 | Bewusst unverändert | Favoriten-Löschen nutzt bereits zentrale Bestätigung mit `Critical`; keine Beziehung zum Posting-Storno. |
| `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor`:149 | Bewusst unverändert | Update-Installation nutzt bereits zentrale Bestätigung mit `Warning`; keine Beziehung zum Posting-Storno. |
| `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor`:403 | Bewusst unverändert | Anhang-Löschen nutzt bereits zentrale Bestätigung mit `Critical`; die Anforderung schließt Bestandsnachrüstung aus. |
| `FinanceManager.Web/Components/Shared/ContactMergePanel.razor`:108 | Bewusst unverändert | Kontakt-Merge nutzt bereits zentrale Bestätigung mit `Warning`; keine Beziehung zum Posting-Storno. |
| `FinanceManager.Web/Components/Shared/HomeKpiGrid.razor`:272 | Bewusst unverändert | KPI-Löschen nutzt bereits zentrale Bestätigung mit `Critical`; keine Beziehung zum Posting-Storno. |
| `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`:163 | Bewusst unverändert | Konto-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs`:713 | Bewusst unverändert | Der Kontotypwechsel ist bereits der konforme Präzedenzfall für `Warning` mit lokalisierten Argumenten. |
| `FinanceManager.Web/ViewModels/Budget/BudgetCategoryCardViewModel.cs`:199 | Bewusst unverändert | Budgetkategorie-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Budget/BudgetPurposeCardViewModel.cs`:648 | Bewusst unverändert | Budgetzweck-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Budget/BudgetRuleCardViewModel.cs`:305 | Bewusst unverändert | Budgetregel-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Contacts/ContactCardViewModel.cs`:228 | Bewusst unverändert | Kontakt-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Contacts/Groups/ContactGroupCardViewModel.cs`:165 | Bewusst unverändert | Kontaktgruppen-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Home/HomeViewModel.cs`:125 | Bewusst unverändert | Massenimport-Finalisierung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:692 | Bewusst unverändert | MCP-Level-Herabstufung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:702 | Bewusst unverändert | MCP-Rechteerweiterung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:715 | Bewusst unverändert | Administrative MCP-Schreibfreigabe nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:724 | Bewusst unverändert | MCP-Schreibfreigabe nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:769 | Bewusst unverändert | MCP-Vorabgenehmigung nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1144 | Bewusst unverändert | Token-Rotation nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1189 | Bewusst unverändert | MCP-Aktivierung nutzt bereits zentrale Bestätigung; eine nachträgliche Severity-Bewertung ist nicht Teil dieses Fehlerberichts. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1208 | Bewusst unverändert | MCP-Deaktivierung nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`:1252 | Bewusst unverändert | MCP-Widerruf nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpApprovalCenterViewModel.cs`:258 | Bewusst unverändert | Einzelgenehmigung im Approval-Center nutzt bereits den zentralen Mechanismus und destructive Fälle bereits `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpApprovalCenterViewModel.cs`:308 | Bewusst unverändert | Batch-Genehmigung nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Mcp/McpSecurityOverviewViewModel.cs`:106 | Bewusst unverändert | MCP-Schreibzugriff nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/SavingsPlans/Categories/SavingsPlanCategoryCardViewModel.cs`:167 | Bewusst unverändert | Sparplankategorie-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`:292 | Bewusst unverändert | Kontoverknüpfung lösen ist bereits ein konformer `Warning`-Präzedenzfall mit Abbruch ohne API-Aufruf. |
| `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`:549 | Bewusst unverändert | Sparplan-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/SavingsPlans/SavingsPlanCardViewModel.cs`:944 | Bewusst unverändert | Sparplan-Archivierung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs`:213 | Bewusst unverändert | Wertpapierkategorie-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`:434 | Bewusst unverändert | Wertpapier-Archivierung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs`:463 | Bewusst unverändert | Wertpapier-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Setup/SetupAttachmentCategoriesViewModel.cs`:198 | Bewusst unverändert | Anhangskategorie-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Setup/SetupBackupsViewModel.cs`:160 | Bewusst unverändert | Backup-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Setup/SetupMcpViewModel.cs`:169 | Bewusst unverändert | MCP-Schreibzugriff in den Einstellungen nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Setup/SetupSecurityViewModel.cs`:187 | Bewusst unverändert | Zurücksetzen der Sicherheitszähler nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/Setup/SetupSecurityViewModel.cs`:208 | Bewusst unverändert | IP-Block-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/Setup/UserCardViewModel.cs`:196 | Bewusst unverändert | Benutzer-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs`:299 | Bewusst unverändert | Auszugsentwurf-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftEntryCardViewModel.cs`:1346 | Bewusst unverändert | Auszugsentwurf-Eintrag-Löschen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:374 | Bewusst unverändert | Massenlöschung von Auszugsentwürfen nutzt bereits zentrale Bestätigung mit `Critical`. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:459 | Bewusst unverändert | Massenverbuchung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftsListViewModel.cs`:576 | Bewusst unverändert | Abbruch einer laufenden Verbuchung nutzt bereits zentrale Bestätigung mit `Warning`. |
| `FinanceManager.Web/Controllers/PostingsController.cs`:173–200 | Bewusst unverändert | Der API-Endpunkt ist kein UI-Auslöser; ein serverseitiges Confirm-Flag ist explizit ausgeschlossen. |
| `FinanceManager.Web/Mcp/Tools/FmPostingReverseTool.cs`:9–17 | Bewusst unverändert | Das MCP-Tool nutzt den separaten approval-pflichtigen Queue-Mechanismus und ist explizit ausgeschlossen. |

## Umsetzungsreihenfolge

1. **Reproduzierenden Regressionstest für den Abbruchpfad schreiben und rot nachweisen**
   - Voraussetzungen: Bestehende xUnit-/Moq-Infrastruktur, `PostingsCardViewModelReversalTests`, `IConfirmationService` und `NullConfirmationService` sind im Repo vorhanden; keine Produktivänderung erforderlich.
   - Beschreibung: `CreateVm` optional um Registrierung eines `IConfirmationService`-Mocks erweitern und den Test `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` hinzufügen. Vor dem Fix muss der Test fehlschlagen, weil die aktuelle Implementierung die API trotz `ConfirmAsync == false` niemals befragt und direkt ausführt.

2. **Lokalisierte Ressourcen ergänzen**
   - Voraussetzungen: Bestehende resx-Dateien, `PagesStringLocalizer`, Pre-Commit-Translation-Check; keine neuen Pakete.
   - Beschreibung: `Confirmation_ReversePosting_Title` und `Confirmation_ReversePosting_Message` in `Pages.de.resx`, `Pages.en.resx` und `Pages.resx` eintragen; anschließend den Resource-Test gemäß Testabschnitt ergänzen.

3. **Projektregel in `AGENT.md` verankern**
   - Voraussetzungen: Keine.
   - Beschreibung: Den geplanten verbindlichen Bullet im Abschnitt `Weitere projektspezifische Regeln` ergänzen, ohne bestehende Regeln abzuschwächen.

4. **`ReverseAsync` an den zentralen Bestätigungsdienst anschließen**
   - Voraussetzungen: Schritt 1 als roter Regressionstest; Schritt 2 für verwendete Resource-Keys; vorhandene `BaseViewModel.ConfirmationService`-Infrastruktur.
   - Beschreibung: In `PostingsCardViewModel.ReverseAsync` die `ConfirmationRequest` vor dem Lade-/API-Block prüfen und bei `false` zustandsneutral zurückkehren; keine weiteren Produktivpfade ändern. Danach muss der Regressionstest grün werden.

5. **Unit- und Komponententests vervollständigen**
   - Voraussetzungen: Schritte 1–4; vorhandene Testmuster aus `SavingsPlanCardLinkTests`, `AccountDetailViewModelTests`, `ConfirmDialogTests` und `McpApprovalResourceTests`.
   - Beschreibung: Bestätigten Pfad inklusive Request-Vertrag, deaktivierte Dialoge mit echtem `ConfirmationService`, Komponentenrendering der storno-spezifischen Anfrage und de/en-Ressourcenvertrag testen; bestehende Erfolgs-/Fehlerpfadtests eindeutig auf den bestätigten Pfad ausrichten.

6. **E2E-Tests und Abnahme-Artefakte erweitern**
   - Voraussetzungen: Schritte 1–5; vorhandene `PlaywrightWebAppFixture`, `TestUserSeeder`, `AuthGateway`, SQLite-Seeds und Hilfsmethoden von `PostingReversalPlaywrightTests`; keine externe Abhängigkeit.
   - Beschreibung: Bestehende Storno-E2E-Tests um den Bestätigungsklick anpassen; neue Abbrechen- und Deaktiviert-Szenarien sowie BoundingBox-Geometrie-Assertions nach dem Muster von `PostingRulesOverlay_OpensAndCloses_ViaRibbon` ergänzen; Abnahme-Screenshots des Dialogs, des Abbruchzustands und der Zielbuchung erzeugen.

7. **Reale End-to-End-Verifikation und Gesamttests ausführen**
   - Voraussetzungen: Schritte 1–6.
   - Beschreibung: Gezielte `PostingReversalPlaywrightTests` ausführen, dabei erzeugte Screenshots und Playwright-Artefakte sichtprüfen und in `test-results.md` dokumentieren; anschließend reguläre Tests, Integrationstests und E2E-Suite mit den bestehenden CI-artigen Befehlen ausführen. Es gibt keine Migration und keine Paketinstallation.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` | `PostingsCardViewModelReversalTests` | **Reproduzierender Regressionstest (vor dem Fix rot):** `IConfirmationService.ConfirmAsync` liefert `false`; nach Auslösen des `Reverse`-Ribbon-Callbacks darf `Postings_ReverseAsync` nie aufgerufen werden, keine `NavigateToPosting`-Aktion ausgelöst werden und `LastError` leer bleiben. |
| `ReverseAsync_ConfirmedConfirmation_CallsReverseApiAndNavigates` | `PostingsCardViewModelReversalTests` | `ConfirmAsync` wird genau einmal mit `Confirmation_ReversePosting_Title`, `Confirmation_ReversePosting_Message`, `ConfirmationSeverity.Warning` und `ContextId == $"ReversePosting:{postingId}"` aufgerufen; bei `true` folgen genau ein API-Aufruf und die vorhandene Navigation zur ersten Storno-ID. |
| `ReverseAsync_ConfirmationsDisabled_ExecutesImmediatelyWithoutPendingRequest` | `PostingsCardViewModelReversalTests` | Mit echtem `ConfirmationService` und gemocktem Profil `ShowConfirmations == false` wird kein `OnShow` ausgelöst, `CurrentRequest` bleibt `null` und der API-Aufruf erfolgt sofort. |
| `ReverseAsync_WhenPostingIsNotLoaded_DoesNotRequestConfirmation` | `PostingsCardViewModelReversalTests` | Bei `Posting == null` wird weder `ConfirmAsync` noch die API aufgerufen; der bestehende Guard bleibt zustandsneutral. |
| `CreateVm(..., Mock<IConfirmationService>? confirmations = null)` | Hilfsmethode in `PostingsCardViewModelReversalTests` | Registriert optional einen Confirmation-Mock im ServiceProvider, Muster `SavingsPlanCardLinkTests.CreateVm`; ohne Parameter bleibt der bisherige No-op-Fallback erhalten. |
| `CreateVmWithRealConfirmationService(...)` | Hilfsmethode in `PostingsCardViewModelReversalTests` | Registriert den echten `ConfirmationService` mit gemocktem `IApiClient`/Logger für den Deaktiviert-Pfad; keine neue externe Testinfrastruktur. |
| `ConfirmDialog_RendersReversePostingRequest_WithWarningSeverity` | `ConfirmDialogTests` | bUnit-Komponententest: Eine `ConfirmationRequest` mit den neuen Keys rendert Titel-/Nachrichtenplatzhalter über den Passthrough-Localizer und die Klasse `confirm-severity-warning`; Bestätigen-/Abbrechen-Verhalten bleibt durch vorhandene Komponententests abgesichert. |
| `ReversePostingConfirmationResources_Exist_DeAndEn` | `PostingReversalConfirmationResourceTests` | Realer `PagesStringLocalizer` unter `de`/`de-DE` und `en`/`en-US`: Beide Keys sind vorhanden, nicht leer und nicht gleich dem technischen Key; dadurch ist die de/en-Lokalisierung belegt. |
| `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | `PostingReversalPlaywrightTests` | E2E-Abbruchpfad: Dialog öffnet, Abbrechen schließt ihn, URL/Karte bleiben unverändert, keine Originalbuchung ist storniert und keine Gegenbuchung entsteht. |
| `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` | `PostingReversalPlaywrightTests` | E2E-Deaktiviert-Pfad: `ShowConfirmations` wird vor dem ersten Storno direkt am Testbenutzer auf `false` gesetzt; nach `#Reverse` erscheint kein `.confirm-dialog` und die bekannte Navigation/Storno-Wirkung tritt ein. |
| `OpenReverseConfirmationAsync` | Hilfsmethode in `PostingReversalPlaywrightTests` | Wartet auf Blazor-Interaktivität, klickt `#Reverse` genau einmal und wartet auf den sichtbaren `.confirm-dialog`; vermeidet Mehrfachmutationen durch Klick-Wiederholungen. |
| `ConfirmReverseDialogAsync` / `CancelReverseDialogAsync` | Hilfsmethoden in `PostingReversalPlaywrightTests` | Klicken die etablierten Selektoren `.confirm-dialog-actions button:not(.secondary)` bzw. `.secondary` und warten auf das Verschwinden des Dialogs. |
| `AssertConfirmationDialogGeometryAsync` | Hilfsmethode in `PostingReversalPlaywrightTests` | Prüft per BoundingBox, dass `.confirm-dialog` vollständig im Viewport liegt und `#confirm-title`, `#confirm-message` sowie `.confirm-dialog-actions` mit beiden Buttons innerhalb der Dialoggrenzen bleiben (Toleranz 1–2 px); Referenzmuster `PostingRulesOverlay_OpensAndCloses_ViaRibbon`. |
| `CaptureAsync` | Hilfsmethode in `PostingReversalPlaywrightTests` | Erzeugt Full-Page-Screenshots im vorhandenen `acceptance-shots`-Ausgabemuster für die reale Abnahme: geöffneter Dialog, Zustand nach Abbruch und Zielbuchung nach Bestätigung. |
| `SetShowConfirmationsAsync(Guid userId, bool enabled)` | Hilfsmethode in `PostingReversalPlaywrightTests` | Lädt den Testbenutzer über den vorhandenen SQLite-`AppDbContext`, ruft `User.SetShowConfirmations(enabled)` und speichert vor Login bzw. vor dem ersten bestätigungspflichtigen Aufruf; verhindert falsche Cache-/Persistenzannahmen im Deaktiviert-E2E-Test. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PostingsCardViewModelReversalTests.ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` | Muss explizit einen bestätigten `IConfirmationService` verwenden oder als reiner Fallback-Test umbenannt/eingeordnet werden, damit der produktive Bestätigungspfad nicht implizit ungetestet bleibt. |
| `PostingsCardViewModelReversalTests.ReverseAsync_ShouldSetLastError_WhenApiFails` | Muss denselben bestätigten Ausgangszustand herstellen, weil der API-Fehler erst nach Bestätigung erreicht werden soll. |
| `PostingReversalPlaywrightTests.ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Der Nutzerstandard ist `ShowConfirmations == true`; nach dem Klick auf `#Reverse` muss der Test den Dialog geometrisch prüfen und bestätigen, bevor Navigation und Datenbankwirkung erwartet werden. |
| `PostingReversalPlaywrightTests.ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Der Validierungsfehler entsteht erst nach Bestätigung; der Test muss den Dialogschritt einfügen. |
| `ConfirmationServiceTests` | Keine inhaltliche Änderung erforderlich; die vorhandenen Tests für `ShowConfirmations`, Cache und Fallback sind unveränderte Bestandsschutz-Grundlage und werden nur referenziert. |
| `ConfirmDialogTests` / `ConfirmationDialogHostTests` | Keine bestehenden Assertions ändern sich; `ConfirmDialogTests` wird lediglich um den storno-spezifischen Renderfall erweitert. |
| Integrations-, API-, MCP- und `PostingReversalServiceTests` | Keine Anpassung: API-Vertrag, Approval-Mechanismus und serverseitige Fachlogik bleiben unverändert. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Bestätigen-Happy-Path: Nutzer öffnet eine kontolose Security-Buchung, klickt `#Reverse`, sieht den modalen lokalisierten Dialog, bestätigt und landet auf der erzeugten Storno-Buchung; Datenbank enthält vollständige Gruppen-Gegenbuchungen | `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs`, angepasster Test `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Bei aktivierten Dialogen erfolgt die Stornierung erst nach Bestätigung und die bisherige Navigation/Wirkung bleibt intakt | Nur der echte Browserpfad Ribbon → Blazor-Event → scoped `ConfirmationService` → `ConfirmationDialogHost` → Klick → API → Navigation beweist den vollständigen Benutzerfluss. |
| Pflicht | Dialoggeometrie im Bestätigen-Happy-Path: `.confirm-dialog` liegt vollständig im Viewport; `#confirm-title`, `#confirm-message`, `.confirm-dialog-actions` sowie Abbrechen-/Bestätigen-Buttons liegen per BoundingBox vollständig innerhalb der Dialoggrenzen; zusätzlich wird ein Abnahme-Screenshot erzeugt | `PostingReversalPlaywrightTests.AssertConfirmationDialogGeometryAsync` innerhalb desselben Tests | Kein Layout-Überlauf des neuen längeren Stornotexts; Dialog bleibt bedienbar | Layoutfehler sind nur im gerenderten Browser sichtbar; Unit-/bUnit-Tests prüfen keine CSS-Geometrie. |
| Pflicht | Abbrechen-Pfad: Nutzer klickt `#Reverse`, sieht denselben Dialog, klickt `.confirm-dialog-actions button.secondary`; Dialog verschwindet, URL und Karteninhalt bleiben, keine Buchung ist storniert und keine Gegenbuchung entsteht | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | Abbruch löst keinen API-Aufruf und keine Zustandsänderung aus | Die Abwesenheit der serverseitigen Wirkung muss real über UI und Datenbank belegt werden; ein ViewModel-Mock allein beweist nicht den modalen Browserfluss. |
| Pflicht | Deaktivierte Option: Testbenutzer mit `ShowConfirmations == false` klickt `#Reverse`; es erscheint kein Dialog, die Stornierung läuft direkt und navigiert wie bisher | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` | Globale Benutzeroption wird respektiert; keine unumgängliche Abfrage | Der scoped Profilcache und die reale Profil-API wirken nur im Gesamtsystem zusammen; dies ist ein sichtbarer Benutzerfluss. |
| Pflicht | Serverseitiger Fehler nach Bestätigung: Ungroupierte SavingsPlan-Istmeldung wird bestätigt, danach erscheint die verständliche Fehlermeldung und keine Teilstornierung wird persistiert | angepasster Test `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Bestätigung ist keine Erfolgsgarantie; bestehender Fehlerpfad bleibt unverändert | Prüft die korrekte Reihenfolge Dialog zuerst, serverseitige Validierung danach, ohne die bestehende Fehlerbehandlung zu überdecken. |
| Empfohlen | Abbruch über Schließen/Backdrop bleibt generisch abgesichert | bestehende `ConfirmationDialogE2ETests` | Zentrale Abbruchwege bleiben funktionsfähig | Bereits vorhandene E2E-Abdeckung des unveränderten Dialogs; kein neuer storno-spezifischer Test nötig, weil `ReverseAsync` nur auf `false` reagiert. |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PostingReversalPlaywrightTests.ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Fügt Dialoganzeige, Geometrie-Assertion, Screenshot und Bestätigungsklick vor den bisherigen Navigations-/Persistenzasserts ein. |
| `PostingReversalPlaywrightTests.ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Fügt den Bestätigungsklick vor der erwarteten Validierungsfehleranzeige ein. |
| `ConfirmationDialogE2ETests` | Keine Anpassung; bestehende generische Dialogtests bleiben unverändert lauffähig. |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path mit Bestätigung | Nutzer klickt `Reverse` | Authentifizierter Besitzer; neue Benutzeroption `ShowConfirmations` ist standardmäßig `true`; produktionsnahe Security-Buchungsgruppe mit Bankbuchung existiert; Posting-Karte ist interaktiv geladen; `ConfirmationDialogHost` ist bereits auf der Kartenseite vorhanden | `#Reverse` → `ReverseAsync` → `ConfirmAsync` → Dialog mit de/en lokalisiertem Titel/Text → BoundingBox-Geometrie gültig → Klick Bestätigen → API-Storno → Navigation zur ersten erzeugten Storno-Buchung | Modaler Dialog erscheint vor der Mutation; nach Bestätigen wird die Storno-Buchungskarte angezeigt, keine Fehlermeldung erscheint, Originale sind storniert und Gegenbuchungen persistiert | E2E `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates`; reale End-to-End-Abnahme durch Ausführung der Playwright-Session, DB-Gegenprobe und Sichtprüfung der Screenshots `posting-reversal-confirmation-dialog.png` sowie `posting-reversal-confirmed-card.png` in `test-results.md` |
| 2 | Abbrechen bleibt zustandsneutral | Nutzer klickt `Reverse` und danach Abbrechen | Wie Szenario 1, jedoch keine Vorentscheidung; der Dialog wartet auf Nutzeraktion | `#Reverse` → Dialog sichtbar → Klick `.secondary` → Dialog verschwindet → keine API-Ausführung | Detailansicht und URL bleiben unverändert; keine Fehlermeldung; Datenbank zeigt keine Storno-Marker und keine Gegenbuchungen | E2E `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged`; Sichtprüfung `posting-reversal-cancelled-card.png`; Unit-Regressionstest `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` |
| 3 | Deaktivierte Bestätigungen | Nutzer mit bereits gespeicherter Option `ShowConfirmations == false` klickt `Reverse` | Option wurde vor dem ersten bestätigungspflichtigen Aufruf im scoped Circuit gesetzt bzw. direkt am Testbenutzer persistiert; gleiche stornierbare Buchungsgruppe wie Szenario 1 | `#Reverse` → `ConfirmationService` liest `false` → kein `CurrentRequest` → sofortiger API-Aufruf → Navigation | Kein Dialog erscheint; die Stornierung läuft wie bisher ohne zusätzliche Abfrage durch | E2E `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog`; ergänzender ViewModel-Test mit echtem `ConfirmationService` |
| 4 | Serverseitige Ablehnung nach Bestätigung | Nutzer bestätigt den Dialog bei einer ungroupierten SavingsPlan-Istmeldung | Buchung ohne `AccountId` und ohne Bankbuchung als Entwurfsquelle; Dialoge aktiviert | `#Reverse` → Dialog → Bestätigen → API → serverseitige Validierung lehnt ab → `SetError` | Die Karte bleibt auf der Originalbuchung und zeigt eine verständliche Fehlermeldung; keine Teilstornierung entsteht | E2E `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` |
| 5 | Unterbrechung während des Dialogs | Browser-Refresh, Navigation weg oder Circuit-Abbruch während der Dialog offen ist | Dialog wurde geöffnet, aber weder bestätigt noch abgebrochen; API-Aufruf noch nicht gestartet | Wartender `ReverseAsync`-Aufruf endet mit dem scoped Circuit ohne Fortsetzung; Nutzer öffnet die Buchung später erneut | Keine Stornierung und keine Zustandsänderung; die Aktion kann bewusst erneut gestartet werden. Es gibt keinen versteckten Hintergrundprozess oder Wiederaufnahmezustand | Durch Design in `ReverseAsync` (Bestätigung vor API) abgesichert; Unit-Abbruchtest plus Code-Review der Warteplatzierung; kein separater wiederholter E2E-Abbruchtest erforderlich |
| 6 | Bereits stornierte oder Storno-Buchung | Nutzer öffnet eine bereits stornierte Buchung oder eine Storno-Buchung | `Posting.IsReversed == true` oder `Posting.IsReversal == true` | Ribbon rendert `Reverse` weiterhin deaktiviert; kein Klick-Callback möglich | Kein Dialog und keine scheinbar aktive wirkungslose Aktion; die Blockade ist durch den deaktivierten Button sichtbar | Bestehende Unit-Tests `GetRibbonRegisters_ReverseAction_ShouldBeDisabled_WhenPostingIsReversed` und `..._WhenPostingIsReversal` bleiben grün |

## Offene Punkte

Keine. Die Anforderung enthält keine offenen Fragen; Severity, Textstrategie, neutrale Ressourcen, Platzierung der Prüfung und Test-/Abnahmemuster sind in diesem Plan entschieden.

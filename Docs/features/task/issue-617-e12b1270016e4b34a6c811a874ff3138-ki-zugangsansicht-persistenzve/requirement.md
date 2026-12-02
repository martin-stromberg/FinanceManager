# Anforderung – KI-Zugangsansicht: Persistenzverhalten vereinheitlichen

## Fachliche Zusammenfassung

Die Kartenansicht eines einzelnen KI-Zugangs (`/card/mcp-accesses/{id}`, `McpAccessCardViewModel`) wird von zwei parallel laufenden Persistenzmodellen auf ein einheitliches Pending-Modell umgestellt. Stammdaten, Scope-Matrix, Filter und Approval-Grants werden als lokale Entwürfe eines gemeinsamen Bearbeitungsstands geführt und ausschließlich über die zentrale Ribbon-Aktion „Speichern" persistiert. „Zurücksetzen" verwirft alle nicht persistierten Entwürfe, Dirty-Badges kennzeichnen ungespeicherte Änderungen je Bereich, und sicherheitsrelevante Bestätigungsdialoge werden zentral beim Speichern ausgelöst.

## Fachlicher Scope

- **Verarbeitungseinheit:** Der lokale Bearbeitungsstand genau eines geladenen `McpAccess` in der Kartenansicht. Dazu gehören die Kartenfelder `Name`, `Description`, `Level`, `ApprovalMode`, `ExpiresUtc` und `AllowedIpRanges`, das Scope-Profil aus `McpAccessScope`-Zeilen, die Filterdimensionen je Scope-Zeile sowie die Approval-Grants aus `McpAccessApprovalGrant`-Zeilen. Nicht zum Scope gehören Listenansichten, andere Zugänge und der Anlage-Wizard.
- **Auslösende Ereignisse:**
  - Bearbeiten eines Kartenfelds, einer Scope-Matrix-Zelle, eines Filterwerts oder einer Grant-Zelle durch den Anwender.
  - Betätigen der Ribbon-Aktionen „Speichern" oder „Zurücksetzen".
  - Betätigen von „Von Vorlage anpassen" (`StartIndividualEditAsync`) als ausdrücklich beibehaltener Sonderfall.
  - Laden bzw. Neuladen der Karte.
- **Erwartete Wirkung:** Änderungen an allen vier editierbaren Bereichen bleiben zunächst lokal und werden durch Dirty-Badges sichtbar. Ein einziges Ribbon-„Speichern" persistiert den Gesamtentwurf über die dafür vorgesehenen Endpunkte; ein einziges Ribbon-„Zurücksetzen" verwirft alle ausstehenden Entwürfe und stellt den zuletzt geladenen/persistierten Stand wieder in der Ansicht her. Der Enabled-Zustand von „Speichern" und „Zurücksetzen" bildet den Gesamt-Pending-Stand ab. Die bestehenden Sicherheitsbestätigungen erscheinen weiterhin, aber ausgelöst durch das zentrale Speichern.
- **Umgang mit fehlenden Objekten:**
  - Ein persistierter, geladener `McpAccess` ist Voraussetzung. Fehlt er oder ist er nicht auffindbar, wird kein neuer Zugang in der Kartenansicht erzeugt; die bestehende Fehleranzeige bleibt maßgeblich.
  - Stufen- und Optionsdaten (`McpAccessLevelDto`, `McpAccessOptionsDto`) werden über die bestehenden Endpunkte geladen und wiederverwendet; die Rechtelogik wird nicht in der UI dupliziert.
  - Für Filteränderungen werden aktuell persistierte `McpAccessScope`-Zeilen bzw. deren IDs vorausgesetzt. Der Umgang mit neu ausgewählten, noch nicht persistierten Scope-Zeilen innerhalb desselben Pending-Zyklus ist nicht entschieden und wird unter „Offene Fragen" geführt.
  - Es werden keine zusätzlichen Benutzer-, Kontakt- oder Kategoriestammdaten erzeugt; vorhandene Auswahlmöglichkeiten aus `McpAccessOptionsDto` werden wiederverwendet.
- **Scope-Ausschlüsse:**
  - Es wird kein Leave-Guard eingeführt; ungespeicherte Änderungen gehen beim Verlassen der Ansicht weiterhin ohne Warnung verloren.
  - „Zurücksetzen" macht keine bereits erfolgreich persistierten Serveränderungen rückgängig und ruft keinen serverseitigen Restore ab. Es stellt nur den zuletzt geladenen/persistierten Anzeige- und Entwurfsstand wieder her.
  - Token-Rotation, Aktivieren, Deaktivieren und Widerrufen bleiben sofort wirksame Einzelaktionen und werden nicht in das Pending-Modell überführt.
  - `StartIndividualEditAsync` bleibt bewusst ein sofort persistierender Sonderfall und übernimmt ausstehende Kartenfeld-Änderungen weiterhin in den Update-Aufruf.
  - Keine Änderung der serverseitigen Scope-Validierung, Besitzerprüfung, Audit-Erfassung oder der fachlichen Bedeutung von `McpAccessLevel`, `McpApprovalMode`, `McpDataType` und `McpRightKind`.
  - Keine neue Auswahl- oder Identifikationsanforderung für fremde Datensätze; die bestehende Auswahl von Filterwerten und Kategorien wird nur in das gemeinsame Pending-Modell überführt.

## Betroffene Klassen und Komponenten

- **Datenmodellklassen / DTOs:**
  - Voraussichtlich keine neue persistente Entität und keine neuen persistenten Felder; damit keine Backup-/Migrationserweiterung.
  - Bestehende DTOs bleiben zentral: `McpAccessDetailDto`, `McpAccessUpdateRequest`, `McpAccessScopeDto`, `McpScopeSetRequest`, `McpFilterSetRequest`, `McpAccessApprovalGrantDto`, `McpApprovalGrantSetRequest`.
  - Falls eine kombinierte Server-API gewählt wird, sind ein neuer Request-/Response-DTO unter `FinanceManager.Shared.Dtos.Mcp` und serverseitige Verarbeitung erforderlich; diese Variante ist noch nicht entschieden.
- **Logikklassen / Services:**
  - `FinanceManager.Web/ViewModels/Mcp/McpAccessCardViewModel.cs`: zentrale Aggregation des Pending-Zustands, Orchestrierung in `SaveAsync`, Erweiterung von `ResetPendingAsync`, Einbeziehung der Unterbereiche in `HasPendingChanges`, zentrale Auslösung der Bestätigungsdialoge sowie unveränderte Sonderbehandlung von `StartIndividualEditAsync`.
  - Bestehende Teil-Speicherpfade `SaveScopesAsync`, `SaveScopeFiltersAsync` und `SaveApprovalGrantsAsync` müssen entweder zu internen Orchestrierungsschritten umgebaut oder durch einen gemeinsamen Speicherpfad ersetzt werden.
  - `McpAccessesController` und die zugehörige Application-/Domain-Verarbeitung nur dann, falls eine kombinierte Server-API ergänzt wird.
- **Interfaces:**
  - `IApiClient` mit `Mcp_UpdateAccessAsync`, `Mcp_SetScopesAsync`, `Mcp_SetFiltersAsync` und `Mcp_SetApprovalGrantsAsync`; bei sequenzieller Orchestrierung unverändert.
  - `IApiClient`-Erweiterung nur bei Entscheidung für eine kombinierte Server-API.
  - `IConfirmationService` wird weiterverwendet.
- **Enums:**
  - Bestehende Enums `McpAccessLevel`, `McpApprovalMode`, `McpAccessStatus`, `McpDataType` und `McpRightKind` werden verwendet; neue Enum-Mitglieder sind aktuell nicht erkennbar.
  - Falls doch Enum-Mitglieder ergänzt werden, ist `EnumCoverageTests` entsprechend zu erweitern.
- **UI-Komponenten / Controller:**
  - `FinanceManager.Web/Components/Shared/McpRightsEditor.razor`: Entwurfsbearbeitung ohne eigene Speichern-/Zurücksetzen-Schaltflächen, State-Sharing mit dem Karten-ViewModel und Dirty-Badges für Matrix, Filter und Grants.
  - `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor`: voraussichtlich Einbindung bzw. Platzierung bereichsbezogener Dirty-Badges.
  - Die Kartenroute `/card/mcp-accesses/{id}` bleibt bestehen; Seitenanforderungen wie explizites `@rendermode InteractiveServer` und Ribbon-Gruppierung nach `AGENT.md` bleiben verbindlich.
  - Neue oder geänderte UI-Texte in `FinanceManager.Web/Resources/Pages.de.resx` und `FinanceManager.Web/Resources/Pages.en.resx` (sowie nach Projektpraxis im neutralen `Pages.resx`, falls dort Fallbacks gepflegt werden); keine hartkodierten Texte.
- **Tests:**
  - `FinanceManager.Tests/ViewModels/McpAccessCardViewModelTests.cs`: Pending-Verhalten der Unterbereiche, Gesamt-`HasPendingChanges`, Reset über alle Bereiche, Speicherorchestrierung, Bestätigungsreihenfolge, Teilerfolg-/Fehlerfälle und unverändertes Verhalten von `StartIndividualEditAsync`.
  - Ergänzende Komponententests für `McpRightsEditor.razor`, sofern das State-Sharing nicht vollständig im ViewModel testbar ist.
  - Controller-/API-Tests nur bei einer neuen kombinierten Server-API.

## Implementierungsansatz

- Die lokalen Entwürfe der Scope-Matrix, Filter und Approval-Grants werden dem `McpAccessCardViewModel` bekannt gemacht. Fachlich ist das ViewModel der zentrale Eigentümer des Gesamt-Pending-Zustands; `McpRightsEditor` bleibt die Eingabe- und Darstellungskomponente. Ob die Entwurfsdaten vollständig in das ViewModel verschoben oder über synchronisierte Editorzustände bzw. Schnittstellen geteilt werden, ist eine interne Implementierungsentscheidung.
- `HasPendingChanges` muss neben den Kartenfeldern auch Matrix-, Filter- und Grant-Entwürfe berücksichtigen. Als vorhandenes Projekt-Muster kann die aggregierte Pending-Sicht des `SetupCardViewModel` herangezogen werden, ohne dessen Fachlogik zu übernehmen.
- Das Ribbon-„Speichern" prüft zunächst alle sicherheitsrelevanten Änderungen auf Basis des resultierenden Gesamtzustands. Das betrifft mindestens Scope-Erweiterungen, Write-/Admin-Grants, Level-Downgrades und den Wechsel nach `PreApproved`; insbesondere muss die `PreApproved`-Prüfung auch pending geänderte Scope-Profile berücksichtigen. Erst danach werden die geänderten Bereiche persistiert.
- Für die Persistierung stehen zwei zulässige technische Varianten im Raum: sequenzielle Nutzung der bestehenden `IApiClient`-Methoden `Mcp_UpdateAccessAsync`, `Mcp_SetScopesAsync`, `Mcp_SetFiltersAsync` je geändertem Scope und `Mcp_SetApprovalGrantsAsync` oder eine neue kombinierte Server-API. Die Auswahl ist noch offen; bei beiden Varianten muss die Teilerfolg-Semantik festgelegt werden.
- Nach einem vollständig erfolgreichen Speichern werden alle lokalen Entwürfe verworfen bzw. als persistiert übernommen und die Karte neu geladen. Nach einem Teilerfolg darf die UI nicht falsch einen vollständig gespeicherten Zustand anzeigen; die konkrete Darstellung und Wiederholungssemantik ist zu klären.
- Das Ribbon-„Zurücksetzen" ruft keine Schreib-APIs auf. Es leert die Karten-Pending-Werte (`ClearPendingChanges`) sowie die Entwürfe der Unterbereiche und baut die Anzeige aus dem zuletzt geladenen `McpAccessDetailDto` wieder auf.
- Die Sektions-„Speichern"- und Sektions-„Zurücksetzen"-Schaltflächen in `McpRightsEditor` entfallen. Die Checkboxen und Filtereingaben bleiben lokal editierbar; Dirty-Badges zeigen je Bereich Karte, Matrix, Filter und Grants ungespeicherte Änderungen.
- `StartIndividualEditAsync` bleibt entgegen der sonst einheitlichen Pending-Regel ein sofort wirksamer Übergang zu `McpAccessLevel.Individuell` und übernimmt ausstehende Kartenfeld-Änderungen weiterhin in denselben Update-Aufruf.
- Serverseitige Validierung und Rechtebegrenzung bleiben die verbindliche Wahrheit; die UI sammelt und visualisiert Entwürfe nur.

## Konfiguration

Es ist keine neue Konfiguration erforderlich. Das Verhalten ist feste Produktspezifikation dieser Ansicht. Die bestehenden fachlichen Einstellungen je Zugang (`Level`, `ApprovalMode`, Ablauf, IP-Bindung) sowie die installationsweiten MCP-Schalter in `McpSettings` bleiben unverändert.

## Offene Fragen

1. Soll das Ribbon-„Speichern" die bestehenden Endpunkte sequenziell aufrufen oder soll eine kombinierte Server-API ergänzt werden? Falls kombiniert: Muss die Serververarbeitung transaktional sein?
2. Wie ist die verbindliche Teilerfolg-Semantik bei sequenzieller Speicherung: In welcher Reihenfolge werden die Bereiche persistiert, welche Entwürfe bleiben nach einem Fehler dirty, wird neu geladen und wie wird der bereits teilweise persistierte Zustand dem Anwender erklärt?
3. In welcher Reihenfolge bzw. in welcher Bündelung werden die Bestätigungsdialoge für Scope-Erweiterung, Write-/Admin-Grants, Level-Downgrade und `PreApproved` angezeigt, wenn mehrere Fälle in einem Speichervorgang gleichzeitig auftreten? Führt die Ablehnung einer einzelnen Bestätigung immer zum Abbruch des gesamten Speichervorgangs?
4. Können Filter für eine neu hinzugefügte, noch nicht persistierte Scope-Zeile bereits vor dem ersten Speichern bearbeitet werden? Falls nein, ist diese Einschränkung sichtbar zu machen; falls ja, muss ihre Darstellung ohne serverseitige Scope-ID geklärt werden.
5. Wie wirken pending geänderte Kartenfelder auf die Sichtbarkeit und Editierbarkeit der Unterbereiche vor dem Speichern — insbesondere `Level = Individuell` für Matrix/Filter und `ApprovalMode = Granular` für Approval-Grants?
6. Wie behandelt `StartIndividualEditAsync` bereits offene Matrix-, Filter- oder Grant-Entwürfe: bleiben sie erhalten, werden sie verworfen oder werden sie im Sonderfall mitpersistiert?
7. Wenn Matrix- und Filteränderungen gemeinsam anstehen, werden Filter weiterhin separat per `Mcp_SetFiltersAsync` gespeichert oder werden die Filterwerte im Zuge von `Mcp_SetScopesAsync` bzw. einer kombinierten API übertragen?

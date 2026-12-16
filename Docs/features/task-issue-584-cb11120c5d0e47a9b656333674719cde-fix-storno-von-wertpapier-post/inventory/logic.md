# Logik und UI-Infrastruktur

## `PostingsCardViewModel`
Datei: `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Configure(Guid id)` | `public` | Setzt die zu ladende Buchungs-ID vor der Initialisierung (Zeilen 35–39). |
| `LoadAsync(Guid id)` | `public override` | Lädt die Buchung über `IApiClient.Postings_GetByIdAsync`, erzeugt den Kartenrecord und behandelt Fehler/Ladezustand (Zeilen 41–81). |
| `BuildCardRecordsAsync(PostingServiceDto p)` | `private` | Erzeugt die sichtbaren Kartenfelder inklusive Enum-Übersetzungen und Markierungen (Zeilen 83–115). |
| `GetRibbonRegisterDefinition(IStringLocalizer localizer)` | `protected override` | Erzeugt die Ribbon-Gruppen `Navigation`, `Actions` und `Linked` in dieser Reihenfolge (Zeilen 117–155). |
| `ReloadAsync()` | `public override` | Lädt die aktuelle Buchung erneut (Zeilen 188–193). |
| `ReverseAsync()` | `private` | Ruft derzeit direkt `IApiClient.Postings_ReverseAsync(Id)` auf, ohne `IConfirmationService` oder Browser-Dialog. Bei Erfolg navigiert das ViewModel über `RaiseUiActionRequested("NavigateToPosting", reversalId)` zur ersten erzeugten Storno-Buchung; ohne erzeugte ID wird neu geladen. Fehler landen in `SetError` (Zeilen 195–230). |

Ribbon-Befund:

- Die Aktion `Reverse` ist in der Gruppe `Ribbon_Group_Actions` definiert, besitzt das Label `Ribbon_Reverse`, das Icon `icons/sprite.svg#undo`, Größe `Large` und ruft im Callback ausschließlich `ReverseAsync()` auf (Zeilen 146–153).
- `Reverse` ist deaktiviert, wenn `Posting?.IsReversed == true` oder `Posting?.IsReversal == true` gilt (Zeile 146).
- Das Register enthält die Tabs in der Reihenfolge Navigation → Actions → Linked (Zeile 154).
- `Reverse` besitzt kein `MobileShortcut = true`; nur `Back` erhält diese Markierung (Zeilen 132–135, 149–152).

Abonnierte Events: keine eigenen externen Events; das ViewModel publiziert über die Basisklasse `StateChanged` und `UiActionRequested`.

## `BaseViewModel`
Datei: `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs`

| Methode / Member | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| `ConfirmationService` | `protected` | Lazy-Zugriff auf `IConfirmationService` aus dem ServiceProvider; Fallback ist `NullConfirmationService.Instance` (Zeilen 151–164). |
| `RaiseUiActionRequested(...)` | `protected` | Publiziert UI-Aktionen, u. a. Navigation und Overlays (Zeilen 285–306). |
| `RequestOpenLinkedCard(...)` | `protected` | Baut relative Karten-URLs für verknüpfte Entitäten inklusive Back-Parameter (Zeilen 354–384). |

`PostingsCardViewModel` erbt von `BaseCardViewModel<(string Key, string Value)>`, das wiederum auf dieser Basisfunktionalität aufsetzt; der `ConfirmationService`-Zugriff ist daher bereits im Vererbungszweig vorhanden, wird aber in `ReverseAsync()` nicht verwendet.

## `ViewModelBase`
Datei: `FinanceManager.Web/ViewModels/ViewModelBase.cs`

| Methode / Member | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| `ConfirmationService` | `protected` | Zweite, parallele Basisklassen-Implementierung desselben Lazy-Zugriffs mit `NullConfirmationService`-Fallback (Zeilen 71–79). |
| `GetRibbonRegisters(...)` / `GetRibbonRegisterDefinition(...)` | `public` / `protected virtual` | Ribbon-Aggregation inklusive Kind-ViewModels (Zeilen 261–298). |

## `ConfirmationService`
Datei: `FinanceManager.Web/Services/ConfirmationService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ConfirmAsync(ConfirmationRequest request, CancellationToken ct = default)` | `public` | Liest zunächst die Benutzeroption. Bei deaktivierten Dialogen wird sofort `true` zurückgegeben. Sonst wird die Anfrage als `CurrentRequest` gespeichert, `OnShow`/`OnChanged` ausgelöst und auf `SetResult`/`Cancel` gewartet (Zeilen 49–94). |
| `SetResult(bool confirmed)` | `public` | Schließt die anstehende `TaskCompletionSource` ab, räumt die Pending-Anfrage ab und löst `OnChanged` aus (Zeilen 96–121). |
| `Cancel()` | `public` | Delegiert an `SetResult(false)` (Zeilen 123–124). |
| `InvalidateCacheAsync()` | `public` | Leert den Lazy-Cache der Benutzeroption (Zeilen 126–135). |
| `GetShowConfirmationsAsync(CancellationToken ct)` | `private` | Ruft `UserSettings_GetProfileAsync` auf, cached `ShowConfirmations` pro Service-Scope und fällt bei Fehlern oder fehlendem Profil auf `true` zurück (Zeilen 137–163). |
| `RaiseOnShow(ConfirmationRequest request)` | `private` | Löst `OnShow` fehlerisoliert und danach `OnChanged` aus (Zeilen 165–177). |

Publizierte Events: `OnShow`, `OnChanged`.
Abonnierte Events: keine.

## `NullConfirmationService`
Datei: `FinanceManager.Web/Services/NullConfirmationService.cs`

| Methode / Member | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| `Instance` | `public static` | Geteilte No-op-Instanz für fehlende Service-Registrierung/headless Tests (Zeilen 14–18). |
| `ConfirmAsync(...)` | `public` | Gibt immer `true` zurück (Zeilen 37–39). |
| `SetResult`, `Cancel`, `InvalidateCacheAsync` | `public` | No-op bzw. sofort abgeschlossen (Zeilen 41–53). |

## `ConfirmationRequest`
Datei: `FinanceManager.Web/Services/ConfirmationRequest.cs`

Record mit Resource-Keys statt hartcodierten Texten:

| Member | Zweck |
|--------|-------|
| `TitleResourceKey` | Resource-Key des Dialogtitels. |
| `MessageResourceKey` | Resource-Key der Dialognachricht. |
| `ContextId` | Optionaler Kontext für Logging/Diagnose. |
| `Severity` | Darstellungsseverity, Default `ConfirmationSeverity.Default`. |
| `ConfirmButtonResourceKey` | Optionaler Resource-Key der Bestätigen-Schaltfläche; Fallback `Btn_Confirm`. |
| `MessageArgs` | Optionale, bereits lokalisierte Formatargumente für Platzhalter. |

## `ConfirmationDialogHost.razor`
Datei: `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`

| Element/Methode | Kurzbeschreibung |
|-----------------|------------------|
| Rendering | Rendert `ConfirmDialog`, sobald `ConfirmationService.CurrentRequest != null` ist (Zeilen 5–8). |
| `OnInitialized()` | Abonniert `ConfirmationService.OnChanged` (Zeilen 10–14). |
| `OnConfirmationChanged(...)` | Fordert über `InvokeAsync(StateHasChanged)` ein Re-Rendering an (Zeilen 16–19). |
| `Dispose()` | Entfernt das Event-Abonnement (Zeilen 21–24). |

Der Host ist auf `CardPage.razor` innerhalb des Seitenmarkups, aber außerhalb des eigentlichen Karteninhalts eingebunden (Zeile 41). Weitere Host-Einbindungen existieren in `ListPage.razor` (Zeile 57), `Home.razor` (Zeile 90) und `ReportDashboard.razor` (Zeile 31).

## `ConfirmDialog.razor`
Datei: `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`

| Element/Methode | Kurzbeschreibung |
|-----------------|------------------|
| Rendering | Rendert eine modale Schicht `.split-center.confirm-dialog-layer` mit Dialog `.split-dialog.confirm-dialog.confirm-severity-{severity}`; Titel und Nachricht kommen über `Localizer` aus den Resource-Keys (Zeilen 5–21). |
| `OnAfterRenderAsync(bool firstRender)` | Fokussiert beim ersten Render die Abbrechen-Schaltfläche; Fokusfehler werden ignoriert (Zeilen 29–42). |
| `OnConfirm()` | Ruft `ConfirmationService.SetResult(true)` (Zeile 44). |
| `OnCancel()` | Ruft `ConfirmationService.Cancel()` (Zeile 46). |
| `OnBackdropClick()` | Backdrop-Klick bricht die Bestätigung ab (Zeile 48). |
| `GetSeverityClass()` | Bildet die Severity auf eine lowercase CSS-Klasse ab (Zeile 50). |

Dialog-Geometrie in CSS (`FinanceManager.Web/wwwroot/css/app.css`): `.split-center` ist `position: fixed`, vollflächig (`inset: 0`), zentriert und hat `z-index: 1000` (Zeilen 799–807); `.split-center.confirm-dialog-layer` erhöht den Bestätigungsdialog auf `z-index: 1100` (Zeilen 809–811); `.confirm-dialog` ist maximal `min(28rem, calc(100% - 2rem))` breit (Zeilen 819–822). Mobile reduziert `.split-center`-Padding und begrenzt `.split-dialog` auf `max-height: 92vh` mit Scrollen (Zeilen 1211–1218).

## `PostingReversalService`
Datei: `FinanceManager.Infrastructure/Postings/PostingReversalService.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePostingAsync(Guid postingId, Guid userId, CancellationToken ct)` | `public` | Führt die fachliche Stornierung aus: Besitzerprüfung, Validierung, transaktionales Erzeugen aller Gegenbuchungen, atomares Claimen der Originale, Erzeugen eines Auszugsentwurfs, Aggregatupdates und Portfolio-Cache-Invalidierung. Bei Fehlern wird rollbackt und der EF-ChangeTracker zurückgesetzt (Zeilen 47–227). |
| `CanReverseAsync(...)` | `public` | Validiert Existenz, Besitzauflösung, Autorisierung, bereits erfolgte Stornos, Storno-Buchungen, teilstornierte Gruppen und das Vorhandensein einer Bankbuchung mit Konto (Zeilen 306–373). |
| `GetRelatedPostingsAsync(...)` | `public` | Liefert Gruppenmitglieder ohne die Ausgangsbuchung; bei `GroupId == Guid.Empty` leer (Zeilen 375–396). |
| `GetPostingGroupAsync(...)` | `public` | Liefert die komplette Gruppe einschließlich Ausgangsbuchung; ungruppierte Buchungen bilden eine Einelement-Gruppe (Zeilen 398–416). |
| `ClaimOriginalPostingForReversalAsync(...)` | `private` | Setzt Storno-Marker und verwendet bei relationalen Providern ein atomares, guardiertes `ExecuteUpdateAsync` als Nebenläufigkeitsschutz (Zeilen 418–450). |
| `CreateReversalPosting(...)` | `private` | Erzeugt die Gegenbuchung mit negiertem Betrag und negierter Menge, gleichen Referenzen/Daten sowie `REVERSAL:`-Präfix (Zeilen 452–483). |
| `CreateReversalStatementDraftAsync(...)` | `private` | Erzeugt einen Auszugsentwurf auf Basis der Bankbuchung und übernimmt Kontakt-, Sparplan- und Wertpapier-Zuordnungen inklusive Gebühren/Steuern (Zeilen 485–572). |
| `ResolveGroupOwnersAsync(...)` | `private` | Löst fail-closed alle Besitzer über Konto, Wertpapier, Kontakt und Sparplan auf (Zeilen 574–650). |
| `ResolveReversalStatementDraftSource(...)` | `private static` | Wählt die Bankbuchung mit Konto als Entwurfsquelle (Zeilen 652–668). |

Die Anforderung schließt Änderungen an dieser Fachlogik explizit aus; sie ist hier nur als bestehender Ausführungspfad der UI-Aktion dokumentiert.

## `PostingsController`
Datei: `FinanceManager.Web/Controllers/PostingsController.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReversePosting(Guid id, CancellationToken ct)` | `public` | HTTP-`POST api/postings/{id}/reverse`; ruft `_reversalService.ReversePostingAsync(id, _current.UserId, ct)` ohne UI- oder Confirm-Flag und bildet Ausnahmen auf 404/409/400 ab (Zeilen 163–200). |
| `ValidateReversal(Guid id, CancellationToken ct)` | `public` | HTTP-`GET api/postings/{id}/validate-reversal`; normalisiert existenz-/besitzklassifizierte Fehler zu einer uniformen negativen Antwort (Zeilen 202–230). |

## `SetupProfileViewModel`
Datei: `FinanceManager.Web/ViewModels/Setup/SetupProfileViewModel.cs`

| Methode / Stelle | Sichtbarkeit | Kurzbeschreibung |
|------------------|-------------|------------------|
| Mapping beim Speichern | intern | Überträgt `Model.ShowConfirmations` in `UserProfileSettingsUpdateRequest` (Zeilen 129–132). |
| Cache-Invalidierung | intern | Ruft nach erfolgreichem Speichern `ConfirmationService.InvalidateCacheAsync()`, wenn sich `ShowConfirmations` geändert hat (Zeilen 137–143). |
| Dirty-Erkennung | intern | Berücksichtigt `ShowConfirmations` als Teil der Profiländerungen (Zeilen 232–235). |

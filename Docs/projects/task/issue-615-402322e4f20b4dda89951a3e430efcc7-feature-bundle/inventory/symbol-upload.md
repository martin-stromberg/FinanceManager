# Detail-Bestandsaufnahme: #625 – Symbolbild-Upload Wertpapierkategorie

Zurück zu [inventory.md](../inventory.md). Bugfix: Bildwahl muss Pending-Changes auslösen und beim Speichern hochgeladen/persistiert werden.

## 1. Beteiligte Dateien

| Datei | Rolle |
|---|---|
| `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs` | Pending-Changes-Machinerie + generischer Symbol-Upload-Vertrag |
| `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` | Konkretes VM: Symbol-Feld, `AssignNewSymbolAsync`, `SaveAsync` |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor` | `InputFile` für `CardFieldKind.Symbol`, `OnInputFileChangeAsync` |
| `FinanceManager.Web/ViewModels/Common/ListRendering.cs` | `CardField`/`CardFieldKind`-Modell |
| `FinanceManager.Tests/ViewModels/SecurityCategoryDetailViewModelTests.cs` | Bestehende VM-Tests (13 Facts, ohne Symbol-Abdeckung) |

## 2. Pending-Changes-Machinerie (`BaseCardViewModel.cs`, 328 Zeilen)

- `public abstract class BaseCardViewModel<TKeyValue> : BaseViewModel, ISymbolAssignableCard, ICardInitializable` (Z. 13).
- `_pendingFieldValues: Dictionary<string, object?>` (Z. 75); `PendingFieldValues` (Z. 88); **`HasPendingChanges => _pendingFieldValues.Count > 0`** (Z. 93).
- `ValidateFieldValue(CardField, object?)` (Z. 105–108): setzt `_pendingFieldValues[field.LabelKey] = newValue` — das ist der Einstieg, der Pending-Changes markiert (Text-/Datumsfelder).
- `ValidateLookupField(CardField, LookupItem?)` (Z. 117–126): analog für Lookups (entfernt/ setzt Pending-Eintrag).
- `ClearPendingChanges()` (Z. 134–135).
- `GetEffectiveFieldGuidValue(labelKey, fallback)` (Z. 148): liest Pending-Guid.
- `ApplyPendingValues(CardRecord)` (Z. 174–206): überträgt Pending-Werte auf die Felder des Records; für `CardFieldKind.Symbol` setzt es `f.SymbolId = g` bzw. `gv` (Z. 192/206) — der Mechanismus für Symbol-Pending-Werte existiert also bereits.
- `CardRecord`-Property (Z. 69), `InitPrefill`/`SetInitValue` (Z. 15–41), `EmbeddedList` (Z. 36).

## 3. Symbol-Upload-Vertrag (aktuelle Implementierung)

`BaseCardViewModel.cs:221–281`:

- Abstrakte Haken: `IsSymbolUploadAllowed()` (Z. 227), `GetSymbolParent()` → `SymbolParentRef` (Z. 234), `AssignNewSymbolAsync(Guid? attachmentId)` (Z. 242).
- `ValidateSymbolAsync(stream, fileName, contentType)` (Z. 257–281) — aktueller Eager-Pfad:
  1. `IsSymbolUploadAllowed()` prüfen,
  2. `GetSymbolParent()` → `(kind, parentId)`,
  3. **`Attachments_UploadFileAsync((short)parent.Kind, parent.ParentId, stream, fileName, contentType, null, (short)AttachmentRole.Symbol)`** (Z. 268) — sofortiger Upload bei Dateiauswahl,
  4. `await AssignNewSymbolAsync(dto.Id)` (Z. 271) — sofortige Zuordnung,
  5. Rückgabe der Attachment-ID.

`ISymbolAssignableCard`-Interface: liefert `ValidateSymbolAsync` (wird in `GenericCardPage` aufgerufen).

## 4. SecurityCategoryCardViewModel (296 Zeilen)

`FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs`:

- `EditModel` (Z. 289–295): `Name`, `SymbolAttachmentId`.
- `LoadAsync(id)` (Z. ~55–87): bei `id == Guid.Empty` Modell aus `InitPrefill`, sonst `SecurityCategories_GetAsync`; danach `BuildCardRecord` + `ClearPendingChanges`.
- `BuildCardRecord(name, symbolId)` (Z. 95–103): Felder `Card_Caption_SecurityCategory_Name` (Text, editable) + `Card_Caption_SecurityCategory_Symbol` (**`CardFieldKind.Symbol`, `symbolId`, editable: true**, Z. 100).
- `SaveAsync()` (Z. 109–169):
  - Snapshot-Baseline `prevName`/`prevSymbolId` (Z. 112–113);
  - übernimmt Feldwerte ins Modell inkl. `Model.SymbolAttachmentId = symField.SymbolId` (Z. 119–120);
  - **Create/Update senden nur `new SecurityCategoryRequest { Name = Model.Name }`** (Z. 127/139) — das Symbol wird per Request nicht persistiert;
  - Fehlerfall: Baseline-Rollback (Z. 130/142/151); danach `LoadAsync(Id)` (Z. 160), `RaiseUiActionRequested("Saved", Id)`, `ClearPendingChanges`.
  - Bei Create setzt `Id = created.Id` und `Model.SymbolAttachmentId = created.SymbolAttachmentId` (Z. 134–135).
- `DeleteAsync` (Z. 175–202) mit `ConfirmationService`; `ReloadAsync` (Z. 207–208).
- Ribbon (Z. 215–232): Nav `Back` `Sort:0`; Manage `Sort:10` mit `Save` (Large, `MobileShortcut`, **`Disabled = !(CardRecord != null && HasPendingChanges)`**, Z. 222–226), `Reset` (Small, `Disabled = !HasPendingChanges`, → `ResetPendingAsync` Z. 234–247), `Delete` (Small, `Disabled` bei `Id == Guid.Empty`).
- `GetSymbolParent()` (Z. 253–254): `new(AttachmentEntityKind.SecurityCategory, Id == Guid.Empty ? Guid.Empty : Id)` — **bei Neuanlage ist die Parent-ID `Guid.Empty`**.
- `IsSymbolUploadAllowed()` (Z. 260): `true`.
- `AssignNewSymbolAsync(attachmentId)` (Z. 266–284): `SecurityCategories_SetSymbolAsync(Id, id)` bzw. `ClearSymbolAsync(Id)` + `LoadAsync(Id)` — gesamter Block in `try/catch` mit **stillem `catch { // ignore }`**: Fehler (u. a. `Id == Guid.Empty` bei Neuanlage) werden verschluckt.

## 5. UI-Pfad (`GenericCardPage.razor`)

- `CardFieldKind.Symbol` rendert `InputFile` (~Z. 318).
- `OnInputFileChangeAsync` (~Z. 351–370): `Provider is ISymbolAssignableCard` → `ValidateSymbolAsync(stream, file.Name, file.ContentType)` → bei Erfolg **`f.SymbolId = newId.Value` direkt am Feld** + `StateHasChanged`.
- Wichtig: Es wird **nicht** `ValidateFieldValue(f, newId)` aufgerufen → `_pendingFieldValues` bleibt leer → `HasPendingChanges` bleibt `false` → `Save` bleibt disabled (Symptom 1 des Bugs).
- Auch wird beim direkten `f.SymbolId`-Setzen die Baseline nicht berührt (Undo/Reset verhält sich konsistent zu Textfeldern, sobald Pending gesetzt würde).

`CardField`-Modell (`ListRendering.cs:116–253`): `CardFieldKind { Text, Date, Boolean, Symbol, Currency }`; `CardField` u. a. `LabelKey`, `Kind`, `Text`, `SymbolId`, `Amount`, `BoolValue`, `Editable`, `ValueId`, `LookupType/Field/Filter`, `Hint`, `AllowAdd`, `RecordCreationNameSuggestion`.

## 6. Vergleichs-VM

`PostingsCardViewModel.cs:157–186`: implementiert den Symbol-Vertrag bewusst als No-op (`IsSymbolUploadAllowed() => false`, `GetSymbolParent` → `(Posting, Guid.Empty)`, `AssignNewSymbolAsync` → `Task.CompletedTask`, `ValidateSymbolAsync` → `null`). Es gibt also **kein zweites funktionierendes Beispiel** für den Eager-Pfad in diesem VM-Typ — andere Karten (z. B. Contact/Security) haben ggf. eigene Symbol-Implementierungen, bei der Planung separat prüfen.

## 7. Bug-Mechanik (Ist-Analyse)

1. **Dateiauswahl markiert nichts**: `OnInputFileChangeAsync` setzt `f.SymbolId` direkt statt über `ValidateFieldValue` → `HasPendingChanges` bleibt `false` → `Save`-Aktion bleibt `Disabled` (Bindung Z. 222–226). Der Nutzer kann die Bildwahl nicht „bestätigen".
2. **Kein Persistieren beim Save**: `SaveAsync` sendet nur `Name` im `SecurityCategoryRequest`; `SymbolAttachmentId` wird lediglich ins lokale Modell kopiert und nach `LoadAsync(Id)` vom Server-Stand überschrieben.
3. **Eager-Upload umgeht Save**: `ValidateSymbolAsync` lädt das Attachment sofort hoch und ruft `AssignNewSymbolAsync` → `SetSymbol`. Für bestehende Kategorien kann das optisch funktionieren (Reload zeigt das Symbol), widerspricht aber dem Pending-/Save-Modell (Save bleibt trotzdem disabled; Reset kann den Upload nicht zurücknehmen; Datei bleibt als Attachment liegen, wenn der Nutzer abbricht).
4. **Neuanlage bricht still**: Bei `Id == Guid.Empty` ist `parent.ParentId == Guid.Empty` (Upload ohne gültigen Parent) und `SetSymbolAsync(Guid.Empty, …)` schlägt fehl — verschluckt vom `catch { // ignore }` in `AssignNewSymbolAsync`.

## 8. Erwartetes Zielbild (aus requirement.md)

- Bildwahl markiert Pending-Changes → `Save` wird aktiv (über `ValidateFieldValue` bzw. pending-Symbol-Eintrag; `ApplyPendingValues` kennt `SymbolId` bereits, Z. 192/206).
- Upload + `SecurityCategories_SetSymbolAsync` erfolgen **beim Speichern** (Attachment-Pfad `AttachmentEntityKind.SecurityCategory`, `AttachmentRole.Symbol`).
- Neuanlage: Symbol kann erst nach `Create` zugeordnet werden (Reihenfolge: Create → `SetSymbol` mit `created.Id`), oder Upload im Save-Pfad.
- Datei-Stream muss bis zum Save verfügbar bleiben — der aktuelle `InputFileChangeEventArgs`-Stream ist nur im Handler gültig; das hat Einfluss auf die Umsetzung (Zwischenspeichern/Pufferung oder Upload-at-selection ohne Assign mit Persistierung des `attachmentId` als Pending-Wert + `SetSymbol` beim Save — beides zulässige Varianten, in der Planung zu entscheiden).
- `Disabled`-Bindung `Save`/`Reset` an `HasPendingChanges` bleibt; `catch`-Verschlucken in `AssignNewSymbolAsync` ggf. sichtbar machen (`SetError`).

## 9. Test-Bestand und -Lücken

`FinanceManager.Tests/ViewModels/SecurityCategoryDetailViewModelTests.cs` (13 Facts): Save-Disabled-Logik (`Ribbon_Disables_Save_When_Name_Short`, nutzt `ValidateFieldValue`), Reset-Reihenfolge/Baseline (`Reset_DiscardsPendingChanges`, `Reset_AfterFailedSave_RestoresPersistedBaseline`, `Save_Success_ReloadFailure_KeepsPersistedBaseline`, `Reset_NewMode_RestoresPrefill`), `FindTab`/`FindAction`-Helper, `Mock<IApiClient>` + `TestLocalizer`.
**Lücke:** Kein Test für `ValidateSymbolAsync`, `AssignNewSymbolAsync`, Pending-Markierung durch Symbolwahl oder Save-Pfad mit Symbol. Mocks vorhanden: `SecurityCategories_Get/Create/Update/DeleteAsync` — `SecurityCategories_SetSymbolAsync`/`Attachments_UploadFileAsync` müssten in neuen Tests ergänzt werden.

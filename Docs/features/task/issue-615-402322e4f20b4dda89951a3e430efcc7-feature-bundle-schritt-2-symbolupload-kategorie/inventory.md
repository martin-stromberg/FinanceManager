# Bestandsaufnahme – Schritt 2: Symbolbild-Upload Wertpapierkategorie (Issue #625)

Bugfix-Scope: In der Wertpapierkategorie-Detailansicht (`/card/securities/categories/{id}`) wird die Auswahl einer neuen Symbolbild-Datei (a) nicht als Änderung erkannt (Speichern bleibt deaktiviert) und (b) beim Speichern nicht persistiert — es wird nur der Name gespeichert.

Die projektweite Bestandsaufnahme des Feature-Bundles liegt unter `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/` (u. a. `inventory/symbol-upload.md` mit Detailanalyse, `project-plan.md` Schritt 2 ab Z. 57). Dieses Dokument verdichtet die schrittbezogene Bestandsaufnahme mit verifizierten Fundstellen.

## 1. Beteiligte Dateien und Klassen

| Datei | Rolle | Zentrale Fundstellen |
|---|---|---|
| `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` | Zu korrigierendes ViewModel (Karte „Wertpapierkategorie") | `CardRoute("securities", "categories")` Z. 13; `LoadAsync` Z. 53–87; `BuildCardRecord` Z. 95–103; `SaveAsync` Z. 109–169; Ribbon Z. 215–232; `ResetPendingAsync` Z. 234–247; `GetSymbolParent` Z. 253–254; `IsSymbolUploadAllowed` Z. 260; `AssignNewSymbolAsync` Z. 266–284; `EditModel` Z. 289–295 |
| `FinanceManager.Web/ViewModels/Common/BaseCardViewModel.cs` | Pending-Changes-Machinerie + generischer Symbol-Upload-Vertrag (Basis) | `_pendingFieldValues` Z. 75; `HasPendingChanges` Z. 93; `ValidateFieldValue` Z. 105–110; `ClearPendingChanges` Z. 134–135; `GetEffectiveFieldGuidValue` Z. 148–166; `ApplyPendingValues` Z. 174–219 (Symbol-Fall Z. 188–207); `ValidateSymbolAsync` Z. 257–281 |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor` | Rendert `CardFieldKind.Symbol` als `InputFile`; Dateiauswahl-Handler | Symbol-Renderfragment Z. 300–324 (`InputFile` Z. 318–322); `OnInputFileChangeAsync` Z. 351–373; `Provider.LastError`-Anzeige Z. 20–23 |
| `FinanceManager.Web/Components/Pages/CardPage.razor` | Host-Seite `/card/{Kind}/{SubKind?}/{Id}` — bindet VM und `GenericCardPage` | `GenericCardPage`-Einbindung Z. 44; `StateChanged`-Abo Z. 116/121; `UiActionRequested`-Dispatch inkl. `"Saved"`-Navigation Z. 352–375 |
| `FinanceManager.Web/ViewModels/Securities/SecurityCardViewModel.cs` | **Referenz** (funktionierend): Wertpapier-Karte | Symbol-Feld Z. 355; `GetSymbolParent` Z. 523–524; `IsSymbolUploadAllowed` Z. 530 (`Id != Guid.Empty`); `AssignNewSymbolAsync` Z. 537–555 |
| `FinanceManager.Web/ViewModels/Common/ISymbolAssignableCard.cs` | Vertrag `ValidateSymbolAsync(stream, fileName, contentType)` → `Task<Guid?>` | Z. 8–25 |
| `FinanceManager.Web/ViewModels/SymbolParentRef.cs` | `(AttachmentEntityKind Kind, Guid ParentId)` | Z. 11 |
| `FinanceManager.Web/ViewModels/Common/ListRendering.cs` | `CardField`/`CardFieldKind`-Modell (u. a. `SymbolId`, `Editable`) | `CardFieldKind.Symbol`; `ApplyPendingValues` kennt `SymbolId` bereits |
| `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` | Präzedenzfall: VM-seitiges Override von `ValidateSymbolAsync` | Z. 185 (bewusster No-op) |
| `FinanceManager.Shared/IApiClient.cs` | API-Client-Vertrag | `Attachments_UploadFileAsync` Z. 373; `SecurityCategories_SetSymbolAsync` Z. 586; `SecurityCategories_ClearSymbolAsync` Z. 591 |
| `FinanceManager.Shared/ApiClient.Attachments.cs` | Upload `POST api/attachments/{kind}/{entityId}?role=` | Z. 46–58 |
| `FinanceManager.Shared/ApiClient.SecurityCategories.cs` | `SecurityCategories_SetSymbolAsync` / `_ClearSymbolAsync` | Z. 110–140 |
| `FinanceManager.Web/Controllers/SecurityCategoriesController.cs` | Server-Endpunkte Symbol setzen/löschen | `SetSymbolAsync` Z. 135–142 (`POST {id}/symbol/{attachmentId}`); `ClearSymbolAsync` Z. 156–163 (`DELETE {id}/symbol`) |
| `FinanceManager.Web/Controllers/AttachmentsController.cs` | Upload-Endpunkt, kind-agnostisch (`Enum.IsDefined`-Check, `SecurityCategory = 11` ist definiert) | `UploadAsync` Z. 127–134; `role` via `[FromQuery]` Z. 132/210 |
| `FinanceManager.Infrastructure/Attachments/AttachmentService.cs` | Persistiert Anhang **ohne** Parent-Existenzprüfung — `entityId = Guid.Empty` wird gespeichert | `UploadAsync` Z. 63–76 |
| `FinanceManager.Infrastructure/Securities/SecurityCategoryService.cs` | `SetSymbolAttachmentAsync` — prüft Owner der Kategorie + Existenz/Owner des Attachments, **kein** EntityId-Match | Z. 110–127 |
| `FinanceManager.Domain/Attachments/AttachmentEntityKind.cs` | `SecurityCategory = 11` vorhanden | Z. 71 |
| `FinanceManager.Tests/ViewModels/SecurityCategoryDetailViewModelTests.cs` | Bestehende VM-Tests (13 Facts: CRUD, Save-Disabled-Logik, Reset/Baseline) | Setup `CreateVm` Z. 24–33 (`Mock<IApiClient>` + `TestLocalizer`); `Ribbon_Disables_Save_When_Name_Short` Z. 197–227; Reset-Tests Z. 262–365 |
| `FinanceManager.Tests.E2E/Tests/Cards/CardResetPlaywrightTests.cs` | E2E-Vorlage für Karten-Ribbon-Assertions (`button#Save`/`button#Reset`) | Z. 33–68; `FieldInput`-Locator Z. 215–216; `LoginNewUserAsync` Z. 218–227 |
| `FinanceManager.Tests.Integration/ApiClient/ApiClientSecurityCategoriesTests.cs` | Integrationstests SetSymbol/ClearSymbol | Z. 72–75 |

## 2. Ist-Ablauf bei Dateiauswahl (Symptompfad)

1. `GenericCardPage.razor` rendert das Symbol-Feld als `<InputFile OnChange="OnInputFileChangeAsync" accept="image/*" class="card-input-file">` (Z. 318–322).
2. `OnInputFileChangeAsync` (Z. 351–373): `Provider is ISymbolAssignableCard` → `assignable.ValidateSymbolAsync(stream, file.Name, file.ContentType)` → bei Rückgabe `f.SymbolId = newId.Value` **direkt am CardField** + `StateHasChanged` (Z. 362–366).
3. `BaseCardViewModel.ValidateSymbolAsync` (Z. 257–281) — Eager-Pfad:
   - `IsSymbolUploadAllowed()` (Kategorie: immer `true`, Z. 260),
   - `GetSymbolParent()` → `(AttachmentEntityKind.SecurityCategory, Id)` (Z. 253–254; bei Neuanlage `ParentId = Guid.Empty`),
   - **`Attachments_UploadFileAsync((short)kind, parentId, stream, fileName, contentType, null, (short)AttachmentRole.Symbol)`** (Z. 268) — sofortiger Upload bei Auswahl,
   - `await AssignNewSymbolAsync(dto.Id)` (Z. 271) → `SecurityCategories_SetSymbolAsync(Id, id)` + `LoadAsync(Id)` (Z. 266–284), gesamter Block in `try/catch` mit stillem `catch { // ignore }` (Z. 280–283).
4. Speichern: `SaveAsync` (Z. 109–169) liest Name + SymbolId aus den Feldern (Z. 115–121), sendet aber **`SecurityCategoryRequest { Name = Model.Name }`** (Z. 127/139) — der Request-Typ enthält kein Symbol; `Model.SymbolAttachmentId` wird nach `LoadAsync(Id)` (Z. 160) ohnehin vom Serverstand überschrieben.
5. `Save`-Disabled-Bindung: `canSave = CardRecord != null && HasPendingChanges` (Z. 222) → `Disabled = !canSave` (Z. 226).

## 3. Ursachenanalyse

### (a) Dateiauswahl löst keine Änderungserkennung aus

`OnInputFileChangeAsync` (`GenericCardPage.razor:362–366`) setzt `f.SymbolId` direkt am Feld und ruft **niemals** `ValidateFieldValue`/`ValidateLookupField` auf. Dadurch bleibt `_pendingFieldValues` leer → `HasPendingChanges == false` (`BaseCardViewModel.cs:93`) → `Save`/`Reset` bleiben `Disabled` (Bindung `SecurityCategoryCardViewModel.cs:222–227`). Die symbolbezogene Pending-Infrastruktur existiert bereits — `ApplyPendingValues` überträgt einen `Guid`-Pending-Wert auf `f.SymbolId` (`BaseCardViewModel.cs:188–207`) und `GetEffectiveFieldGuidValue` löst ihn auf (Z. 148–166) — sie wird vom Auswahlpfad nur nicht benutzt.

### (b) Upload/Zuordnung beim Speichern fehlt

Zwei getrennte Defekte:

1. **`SaveAsync` persistiert das Symbol nie:** Der Update-/Create-Request trägt nur `Name` (`SecurityCategoryCardViewModel.cs:127`/`139`; `SecurityCategoryRequest` hat kein Symbol-Feld — siehe `SecurityCategoriesController.cs:73/98`). Die einzige Zuordnungs-API ist `SecurityCategories_SetSymbolAsync` (`IApiClient.cs:586` → `SecurityCategoriesController.cs:135–142`), die `SaveAsync` **nie aufruft**. Ein am Feld gesetztes `SymbolId` (direkte Mutation durch die Page oder alter Eager-Upload) geht beim Speichern folglich verloren — „nur der Name wird persistiert".
2. **Der Eager-Pfad ist für den Speichern-Fluss falsch verdrahtet und bricht bei Neuanlage still:** `ValidateSymbolAsync` lädt bei Dateiauswahl sofort hoch und ruft `AssignNewSymbolAsync`. Bei `Id == Guid.Empty` (Neuanlage) ist `parent.ParentId == Guid.Empty` (`GetSymbolParent` Z. 253–254) und `SecurityCategories_SetSymbolAsync(Guid.Empty, …)` scheitert (404 — Kategorie existiert nicht); der Fehler wird vom `catch { // ignore }` in `AssignNewSymbolAsync` (Z. 280–283) verschluckt. Bei bestehender Kategorie kann der Eager-Upload optisch funktionieren, erzeugt aber trotzdem keinen Pending-Eintrag (Symptom a bleibt) und umgeht das Kartenmodell (Abbruch/Reset kann die Sofort-Persistierung nicht zurücknehmen).

## 4. Referenzverhalten: Wertpapier-Karte (`SecurityCardViewModel`)

Gleiche UI-Pipeline (`GenericCardPage` → `OnInputFileChangeAsync` → `ValidateSymbolAsync`), aber andere Vorbedingungen:

- `IsSymbolUploadAllowed() => Id != Guid.Empty` (`SecurityCardViewModel.cs:530`) — Dateiauswahl ist **nur** auf bereits gespeicherten Wertpapieren wirksam; das `CardField` ist bei Neuanlage `editable: dto?.Id != Guid.Empty` (Z. 355).
- `GetSymbolParent() => (AttachmentEntityKind.Security, Id)` (Z. 523–524) — Parent ist immer eine existierende Entität.
- `AssignNewSymbolAsync` → `Securities_SetSymbolAsync(Id, id)`/`ClearSymbolAsync` + `LoadAsync` (Z. 537–555): Upload und Zuordnung erfolgen sofort und sind damit persistiert; der Fehlerfall ist begrenzt (Parent existiert immer).

Der funktionale Unterschied: Beim Wertpapier ist der Eager-Upload korrekt (Parent existiert, Sofortzuordnung möglich); bei der Kategorie wurde `IsSymbolUploadAllowed() => true` auch für die Neuanlage freigegeben, wo `AssignNewSymbolAsync` zwangsläufig scheitert — und in keinem Fall entsteht ein Pending-Eintrag. Das Zielbild des Schritts (Pending + Upload/Zuordnung beim Speichern) ist bewusst eine **Abweichung vom Eager-Referenzverhalten**, weil das requirement „Dateiauswahl aktiviert Speichern" nur über das Pending-Modell abbildbar ist; das Eager-Verhalten anderer Karten bleibt Nicht-Ziel und unverändert.

## 5. Test-Bestand und Konventionen

- **VM-Tests:** `SecurityCategoryDetailViewModelTests` (13 Facts) deckt Save-Disabled-Logik über `ValidateFieldValue`, Reset-/Baseline-Verhalten und CRUD-Fehlerpfade ab. Mocks: `Mock<IApiClient>` (`CreateVm` Z. 24–33), `TestLocalizer` (Z. 378–383) als Passthrough (Schlüssel = Wert), Ribbon-Asserts über `GetRibbonRegisters`/`FindTab`/`FindAction` (Z. 367–376). **Lücke:** kein Test für `ValidateSymbolAsync`, `AssignNewSymbolAsync`, Pending-Markierung durch Symbolwahl oder den Save-Pfad mit Symbol; `Attachments_UploadFileAsync`/`SecurityCategories_SetSymbolAsync` sind im Mock noch nicht vorbereitet.
- **E2E-Konventionen:** `FinanceManager.Tests.E2E` mit `PlaywrightWebAppFixture` (hostet die App, Throwaway-SQLite), `AuthGateway` + `TestUserSeeder` für Login; Ribbon-Buttons via `page.Locator("button#Save")`/`button#Reset`; Feld-Locator per Zeilen-Header (`FieldInput`, `CardResetPlaywrightTests.cs:215–216`); Datei-Upload per `SetInputFilesAsync` auf `input[type=file]` (Vorlage `CollectionAccountImportPlaywrightTests.cs:54`, `HomePageGateway.cs:38` — Temp-Datei wird im Test erzeugt); Screenshots als Artefakte (`acceptance-shots`).
- **Projektregeln (AGENT.md):** keine neuen UI-Texte erwartet (Bugfix — bestehende resx-Schlüssel reichen); keine root-absoluten Links im Markup (`RazorRootAbsolutePathTests` — bei diesem Fix wird kein `href`/`src` angefasst); XML-Doc auf neuen/geänderten Membern; kein neues Enum-Mitglied → `EnumCoverageTests` unberührt; keine EF-Migration/kein Backup-Feld (kein Persistenzschema-Eingriff).

## 6. Randfälle, die der Fix adressieren muss

- **Neuanlage** (`Id == Guid.Empty`): Symbolwahl vor dem ersten Speichern — Zuordnung erst möglich nach `Create` mit `created.Id`.
- **Bestehende Kategorie ohne vorheriges Symbol** und **mit vorhandenem Symbol** (Ersetzen).
- **Reset/Abbruch:** Bildwahl verwerfen ohne Symbolzuordnung; ein beim Auswahl-Upload bereits entstandenes Attachment bleibt ggf. unverlinkt (im Projektplan als akzeptabel festgelegt).
- **Fehlerpfade:** Upload-Fehler bei der Auswahl und `SetSymbol`-Fehler beim Speichern müssen via `SetError` sichtbar werden (`Provider.LastError` rendert `GenericCardPage.razor:20–23`), nicht mehr still verschluckt.
- **Name + Symbol gemeinsam** und **unabhängig** speicherbar (Akzeptanzkriterium).
- **Stream-Lebensdauer:** `file.OpenReadStream` ist nur im `OnInputFileChangeAsync`-Handler gültig → „Upload beim Speichern" erfordert entweder gepufferte Datei oder die gewählte Variante „Upload bei Auswahl ohne Zuordnung" (Details im Plan).

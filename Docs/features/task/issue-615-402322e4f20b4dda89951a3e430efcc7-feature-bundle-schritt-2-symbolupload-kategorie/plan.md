# Umsetzungsplan – Schritt 2: Symbolbild-Upload Wertpapierkategorie (Issue #625)

Branch: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie`
(Basis: `task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle`)

Grundlage: `requirement.md` (Issue #625), `inventory.md` (dieser Ordner), Projektplan `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/project-plan.md` Schritt 2 (Z. 57–84).

## Zielbild und Umsetzungsvariante

Zielverhalten: Datei auswählen → Auswahl gilt als Pending-Change (`Save`/`Reset` werden aktiv, Vorschau zeigt das Bild) → `Speichern` ordnet das Bild der Kategorie als Symbol zu (bei Neuanlage erst nach dem `Create`) → Symbol sichtbar und persistiert.

**Festlegung: Variante (b) — Upload bei Auswahl, Zuordnung beim Speichern.** Beide im Projektplan zugelassenen Varianten erfüllen das Ziel; Variante (b) wird gewählt, weil:

- Der `InputFile`-Stream ist nur im Auswahl-Handler gültig — Variante (a) (Datei bis zum Save puffern) müsste `byte[]` + Metadaten im VM halten und könnte die Vorschau vor dem Speichern nicht über `api/attachments/{id}/download` rendern (Zusatzaufwand data-URI oder Preview-Platzhalter).
- Bei (b) ist nach dem Upload sofort eine Attachment-ID vorhanden: die bestehende Vorschau (`img src=api/attachments/{SymbolId}/download`, `GenericCardPage.razor:305–311`) funktioniert unverändert, und der Pending-Wert ist schlicht eine `Guid` — exakt der Fall, den `ApplyPendingValues` (`BaseCardViewModel.cs:188–207`) und `GetEffectiveFieldGuidValue` (Z. 148–166) bereits behandeln.
- Serverseitig unproblematisch: `AttachmentService.UploadAsync` verlangt keine Parent-Existenz (`AttachmentService.cs:63–76`, `entityId = Guid.Empty` wird gespeichert), und `SecurityCategoryService.SetSymbolAttachmentAsync` prüft nur Owner + Attachment-Existenz, **keinen** EntityId-Match (`SecurityCategoryService.cs:110–127`). Damit funktioniert auch „Upload mit `ParentId = Guid.Empty` bei Neuanlage → `SetSymbol(created.Id, attachmentId)` beim Save".
- Trade-off (dokumentiert): Bricht der Nutzer ohne Speichern ab, verbleibt ein unverlinktes Attachment beim Benutzer — im Projektplan (Z. 66) explizit als akzeptabel festgelegt.

## Konkrete Änderungen

### 1. `FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` (einzige Produktivcode-Datei)

#### 1.1 `ValidateSymbolAsync` überschreiben — Upload + Pending-Markierung statt Sofortzuordnung

Neue Methode (Präzedenzfall: `PostingsCardViewModel.cs:185` überschreibt denselben Hook), hinter `AssignNewSymbolAsync` (nach Z. 284) platzieren:

```csharp
/// <summary>
/// Uploads the selected symbol file immediately (without assigning it) and marks the symbol
/// field as pending so the change participates in the card's save/reset flow. The assignment
/// via <see cref="AssignNewSymbolAsync(Guid?)"/> happens in <see cref="SaveAsync"/>.
/// </summary>
/// <param name="stream">Stream containing the file content.</param>
/// <param name="fileName">Original file name.</param>
/// <param name="contentType">MIME content type.</param>
/// <returns>The uploaded attachment id, or <c>null</c> when the upload failed.</returns>
public override async Task<Guid?> ValidateSymbolAsync(System.IO.Stream stream, string fileName, string contentType)
{
    try
    {
        var parent = GetSymbolParent();
        var dto = await ApiClient.Attachments_UploadFileAsync((short)parent.Kind, parent.ParentId, stream, fileName, contentType, null, (short)FinanceManager.Domain.Attachments.AttachmentRole.Symbol);
        if (dto == null)
        {
            SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? "Upload failed");
            return null;
        }
        var symField = CardRecord?.Fields.FirstOrDefault(f => f.LabelKey == "Card_Caption_SecurityCategory_Symbol");
        if (symField != null)
        {
            symField.SymbolId = dto.Id;
            ValidateFieldValue(symField, dto.Id); // markiert pending + RaiseStateChanged
        }
        else
        {
            _pendingFieldValues["Card_Caption_SecurityCategory_Symbol"] = dto.Id;
            RaiseStateChanged();
        }
        return dto.Id;
    }
    catch (Exception ex)
    {
        SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? ex.Message);
        RaiseStateChanged();
        return null;
    }
}
```

Wirkung: `HasPendingChanges` wird `true` → `Save`/`Reset` aktiviert (Bindung Z. 222–227 unverändert); `GenericCardPage.OnInputFileChangeAsync` setzt `f.SymbolId` zusätzlich direkt (Z. 364) — kompatibel, Vorschau zeigt das Bild sofort. Der Base-Eager-Pfad (`AssignNewSymbolAsync` im Upload-Handler) wird für diese Karte **nicht mehr** durchlaufen; andere Karten bleiben unverändert (Nicht-Ziel).

#### 1.2 `AssignNewSymbolAsync` entschärfen — Zuordnung ohne stilles Verschlucken, ohne eigenes Reload

Bestehende Methode Z. 266–284: den `try/catch { // ignore }` entfernen und das interne `LoadAsync` streichen (Reload orchestriert `SaveAsync` bereits, Z. 160). Fehler sollen zum Aufrufer propagieren:

```csharp
protected override async Task AssignNewSymbolAsync(Guid? attachmentId)
{
    if (attachmentId.HasValue)
    {
        await ApiClient.SecurityCategories_SetSymbolAsync(Id, attachmentId.Value);
    }
    else
    {
        await ApiClient.SecurityCategories_ClearSymbolAsync(Id);
    }
}
```

(Bleibt die abstrakte Pflicht-Implementierung; wird jetzt aus `SaveAsync` heraus gerufen. Der Rückgabewert von `SecurityCategories_SetSymbolAsync`/`ClearSymbolAsync` ist `Task<bool>` — im Save-Pfad separat auswerten, siehe 1.3; alternativ `AssignNewSymbolAsync` direkt mit `await` aufrufen und ein `false`-Ergebnis der API über den Rückgabewert prüfen — da die Methode `Task` zurückgibt, wird im Save-Pfad `SecurityCategories_SetSymbolAsync` direkt aufgerufen **oder** `AssignNewSymbolAsync` gibt intern keinen Erfolg zurück. **Festlegung:** `SaveAsync` ruft `ApiClient.SecurityCategories_SetSymbolAsync`/`ClearSymbolAsync` direkt auf und wertet den `bool` aus; `AssignNewSymbolAsync` bleibt als delegierende Pflicht-Implementierung für den Basis-Vertrag.)

#### 1.3 `SaveAsync` — Pending-Symbol nach Create/Update zuordnen

In `SaveAsync` (Z. 109–169):

- Vor dem `try` (nach Baseline-Snapshot Z. 112–113) den gewählten Pending-Symbol-Wert lesen:

```csharp
Guid? pendingSymbolId = null;
if (_pendingFieldValues.TryGetValue("Card_Caption_SecurityCategory_Symbol", out var pendingSymbol) && pendingSymbol is Guid g && g != Guid.Empty)
{
    pendingSymbolId = g;
}
```

- Nach erfolgreichem Create/Update die Zuordnung ausführen — **nicht** innerhalb des Persist-`try`, sondern hinter dem Persist-`try/catch` (Korrektur per `plan-check.md`): `SecurityCategories_SetSymbolAsync` wirft bei Nicht-404-Fehlern via `EnsureSuccessStatusCode()`; läge der Aufruf im Persist-`try`, würde der dortige `catch` die Baseline zurückrollen, obwohl Create/Update bereits persistiert sind. Der Block steht daher nach dem Persist-`try/catch` (bei Create mit gesetztem `Id = created.Id`) in einem eigenen `try/catch`:

```csharp
if (pendingSymbolId.HasValue)
{
    try
    {
        var assigned = await ApiClient.SecurityCategories_SetSymbolAsync(Id, pendingSymbolId.Value);
        if (!assigned)
        {
            // Create/Update des Namens ist bereits persistiert; das Symbol wurde nicht zugeordnet.
            // Pending behalten, damit der Nutzer das Speichern erneut auslösen kann.
            SetError(ApiClient.LastErrorCode ?? null, ApiClient.LastError ?? "Symbol assignment failed");
            return false;
        }
        Model.SymbolAttachmentId = pendingSymbolId;
    }
    catch (Exception ex)
    {
        SetError(ApiClient.LastErrorCode ?? null, ex.Message);
        return false;
    }
}
```

- Fehler beim SetSymbol: `SetError` + `return false`; `_pendingFieldValues` bleibt erhalten (Retry möglich; `Save` bleibt aktiv). Kein Baseline-Rollback von `Model.Name` in diesem Fall — der Name wurde erfolgreich persistiert, konsistent zum Kommentar Z. 156–157 (Reload-/Folgefehler rollen die Persistenz nicht zurück).
- Bestehender Ablauf danach unverändert: `LoadAsync(Id)` (Z. 160) lädt `SymbolAttachmentId` vom Server, `RaiseUiActionRequested("Saved", Id)` (Z. 166), `ClearPendingChanges` (Z. 167).
- `Model.SymbolAttachmentId = symField.SymbolId` (Z. 120) bleibt — durch Pending/`f.SymbolId`-Set ist das konsistent; `BuildCardRecord` auf Wunsch um `ApplyPendingValues`-Anwendung analog `SecurityCardViewModel.cs:359` ergänzen (kleine Konsistenzverbesserung, optional).

#### 1.4 Was bewusst NICHT geändert wird

| Element | Grund |
|---|---|
| `BaseCardViewModel.ValidateSymbolAsync` (Eager-Pfad) | Referenzverhalten anderer Karten (Security, Contact, Account, SavingsPlan) — Nicht-Ziel der Anforderung. |
| `GenericCardPage.razor` | `OnInputFileChangeAsync` ruft `ValidateSymbolAsync` auf — die VM-Override reicht; `f.SymbolId`-Set bleibt harmlos kompatibel (Vorschau). Kein Markup-Eingriff → `RazorRootAbsolutePathTests` unberührt. |
| `SecurityCategoryRequest` / Server-API | Symbolzuordnung läuft bewusst über den separaten `SetSymbol`-Endpunkt (Projektplan Z. 68). |
| `IsSymbolUploadAllowed() => true` / `GetSymbolParent` | Upload bei Auswahl darf auch bei Neuanlage laufen (`ParentId = Guid.Empty` ist serverseitig zulässig). |
| resx/Icons | Keine neuen UI-Texte (Bugfix); Fehlertexte gehen über `SetError`/`LastError` des API-Clients. |

## Test-Plan

### Unit-Tests — `FinanceManager.Tests/ViewModels/SecurityCategoryDetailViewModelTests.cs` erweitern

Setup-Ergänzung: `apiMock.Setup(a => a.Attachments_UploadFileAsync(...))` liefert ein `AttachmentDto { Id = new Guid }`; `apiMock.Setup(a => a.SecurityCategories_SetSymbolAsync(...))` steuerbar `true`/`false`. Neuanlage-Tests benötigen weiterhin `SecurityCategories_CreateAsync` + `SecurityCategories_GetAsync` für den Reload (Muster Z. 80–85).

Neue Facts (Benennung an bestehendem Stil orientiert):

1. `SymbolSelection_MarksPending_AndEnablesSave` — `ValidateSymbolAsync(stream, "s.png", "image/png")` aufrufen → `Assert.True(vm.HasPendingChanges)`, `PendingFieldValues["Card_Caption_SecurityCategory_Symbol"]` ist die Attachment-Guid, Ribbon-`Save`-Aktion `Disabled == false` (Assert-Pfad wie Z. 205–226); `SecurityCategories_SetSymbolAsync` wurde **nicht** aufgerufen (kein Eager-Assign mehr).
2. `SymbolSelection_UploadFailure_SetsError` — Upload liefert `null`/`LastError` → Rückgabe `null`, `vm.LastError` gesetzt, `HasPendingChanges` unverändert `false`.
3. `Save_Edit_AssignsPendingSymbol` — bestehende Kategorie, Pending-Symbol gesetzt, `SaveAsync` → `Verify(SecurityCategories_SetSymbolAsync(id, attachmentId), Times.Once)`; `Model.SymbolAttachmentId == attachmentId`; `ok == true`.
4. `Save_New_AssignsSymbol_AfterCreate` — `InitializeAsync(Guid.Empty)` + Pending-Symbol → `SaveAsync` → `Verify(SecurityCategories_SetSymbolAsync(createdDto.Id, attachmentId), Times.Once)` (Zuordnung mit der frischen `created.Id`, nicht `Guid.Empty`).
5. `Save_SymbolAssignFailure_ReportsError_AndKeepsPending` — `SetSymbolAsync` → `false` → `ok == false`, `LastError` gesetzt, `HasPendingChanges == true` (Retry-Fähigkeit).
6. `Reset_DiscardsPendingSymbol` — Pending-Symbol + Reset-Aktion → `HasPendingChanges == false`; anschließendes `SaveAsync` ruft `SetSymbolAsync` nie (`Times.Never`).
7. Optional: `Save_WithoutSymbolSelection_DoesNotCallSetSymbol` — reine Namensänderung ruft `SetSymbolAsync` nicht auf (Unabhängigkeit Name/Symbol).

Stream für die Tests: `new MemoryStream(new byte[] { 1, 2, 3 })`.

Bestehende 13 Facts müssen unverändert grün bleiben (v. a. `Ribbon_Disables_Save_When_Name_Short`, Reset-/Baseline-Tests).

### E2E — `FinanceManager.Tests.E2E` (Playwright)

Neuer Test, z. B. `FinanceManager.Tests.E2E/Tests/Cards/SecurityCategoryCardSymbolPlaywrightTests.cs` oder Erweiterung von `CardResetPlaywrightTests` — Vorlagen: `CardResetPlaywrightTests.cs` (Login via `AuthGateway`/`TestUserSeeder`, `button#Save`-Asserts, Z. 218–227) und `CollectionAccountImportPlaywrightTests.cs:44–55` (`SetInputFilesAsync` mit Temp-Datei).

Szenario (mindestens der Happy Path):

1. Neuen Benutzer anlegen + einloggen; Kategorie per `BrowserApiHelper.PostJsonAsync<SecurityCategoryRequest, SecurityCategoryDto>(page, "/api/security-categories", new SecurityCategoryRequest { Name = $"Kat {Guid:N}" })` anlegen.
2. `page.GotoAsync($"/card/securities/categories/{cat.Id}")`; `NetworkIdle` abwarten.
3. Temporäre PNG-Datei erzeugen (kleines gültiges PNG, z. B. 1×1-Pixel-Bytes in `Path.GetTempPath()`); `page.Locator("input.card-input-file")` (bzw. `input[type=file]` in der Symbol-Tabellenzeile) → `SetInputFilesAsync(tempFile)`.
4. `Expect(page.Locator("button#Save")).ToBeEnabledAsync()` — Nachweis Symptom (a) behoben.
5. `button#Save` klicken → Symbol-`img` mit `src` enthält `api/attachments/` sichtbar (`Expect(...).ToBeVisibleAsync()`); optional API-Gegenprobe: `GET /api/security-categories/{id}` → `SymbolAttachmentId` gesetzt.
6. Artefakt-Screenshot (Acceptance-Nachweis, `acceptance-shots`-Konvention).

Zweiter Fall (soweit im Fixture abbildbar): Neuanlage `/card/securities/categories/new` — Name eintragen + Datei wählen → Speichern → Symbol sichtbar (deckt den bisherigen stillen `Guid.Empty`-Fehlschlag ab).

### Test-Ausführung

- `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~SecurityCategoryDetailViewModelTests"`
- Vollsuite `FinanceManager.Tests` zur Regression (v. a. `CardResetRibbonConsistencyTests`, `RibbonConfigTests` — kein Ribbon-Umbau, sollten unberührt bleiben).
- E2E: `dotnet test FinanceManager.Tests.E2E --filter "FullyQualifiedName~SecurityCategoryCardSymbol"` (Playwright-Browser lokal vorhanden, `.playwright` unter `bin`).

## Dokumentationspunkte

- `Docs/RELEASE_NOTES.md`: Bugfix-Eintrag mit Issue-Bezug **#625** in beiden Sprachsektionen — en unter „What's New" („Bugfix: selecting a new symbol image on the security category card is now treated as a pending change — Save becomes enabled and the file is uploaded and assigned on save, including for newly created categories" (issue #625)) und de unter „Neuerungen" („Bugfix: die Auswahl eines neuen Symbolbilds auf der Wertpapierkategorie-Karte gilt jetzt als Änderung — Speichern wird aktiv und lädt das Bild hoch und ordnet es zu, auch bei neu angelegten Kategorien" (Issue #625)).
- `CHANGELOG.md`: Eintrag unter `## [Unreleased]` — neuen Abschnitt `### Fixed` ergänzen (aktuell nur `### Added` vorhanden) mit Bugfix-Text und Issue-Bezug #625.
- `Docs/help/*`: prüfen — `Docs/help/wertpapiermanagement/beschreibung.md:141` beschreibt Symbol-Uploads bereits generisch (Größenlimit); das Zielverhalten entspricht dem beschriebenen Soll → voraussichtlich kein Update, Ergebnis im Issue-Kommentar dokumentieren.
- Issue #625: Status-Kommentar mit Umsetzungsvariante (b), Trade-off (unverlinkte Attachments bei Abbruch) und Abnahmenachweis (Bundle-Regel).
- Commit-Message: Closing-Keyword `Closes #625` (Bundle-Regel aus den globalen Regeln).

## Abweichungen und Risiken

- **Abweichung vom Referenzverhalten (bewusst):** Die Wertpapier-Karte lädt+ordnet sofort bei Auswahl zu (Eager); die Kategorie-Karte geht auf „Upload bei Auswahl, Zuordnung beim Speichern". Das ist nötig, weil Symptom (a) — „Dateiauswahl aktiviert Speichern" — nur über Pending-Changes abbildbar ist und das Kartenmodell Abbruch/Reset ohne Seiteneffekt verlangt. Andere Karten bleiben unverändert.
- **Unverlinkte Attachments bei Abbruch:** Bei Variante (b) bleibt nach Abbruch/Reset ein hochgeladenes Attachment ohne Verknüpfung (Owner bleibt der Benutzer, kein sichtbarer Datensatz-Fehler; im Projektplan Z. 66 als akzeptabel beschlossen). Optional wäre `Attachments_DeleteAsync` beim Reset — bewusst nicht Teil dieses Fixes (mehr Komplexität, kein Mehrwert für die Anforderung).
- **Symbol-Entfernen bleibt unverändert nicht abbildbar:** Das Pending-Modell kann „explizit geleert" nicht ausdrücken (`BaseCardViewModel.cs` Doku Z. 140–143); es gibt in der Karte ohnehin kein UI zum Leeren des Symbols — keine Verschlechterung zum Ist-Stand.
- **`SetSymbol`-Fehlschlag nach erfolgreichem Name-Save:** Save meldet `false` mit sichtbarem Fehler und behält Pending (Retry). Teilzustand (Name persistiert, Symbol nicht) ist fachlich korrekt und konsistent zum bestehenden „Reload-Fehler nach erfolgreichem Save"-Kommentar (Z. 156–157).
- **Kein Backup-/Migrations-/Enum-Eingriff:** `SymbolAttachmentId` existiert in Entität und Backup; `AttachmentEntityKind.SecurityCategory` existiert → `EnumCoverageTests`, EF-Migrationen, Backup-Regeln (AGENT.md) unberührt.
- **Gleiches Muster bei `SavingsPlanCategoryCardViewModel`:** Dieselbe Bauart (Symbol-Feld editable + `AssignNewSymbolAsync` mit stillem catch, `SavingsPlanCategoryCardViewModel.cs` Z. 97/238). Außerhalb des Issue-Scope (#625 betrifft nur Wertpapierkategorien) — als Beobachtung im Issue-Kommentar erwähnen, nicht mitfixen (Nicht-Ziel: „Keine Änderung am Symbol-Upload anderer Entitäten").

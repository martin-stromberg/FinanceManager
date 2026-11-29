# Planprüfung – Schritt 2: Symbolbild-Upload Wertpapierkategorie (Issue #625)

Geprüfte Dokumente: `requirement.md`, `inventory.md`, `plan.md` (dieser Ordner) gegen den Stand des ausgecheckten Branch.

## Urteil

**Plan vollständig.** Ursachenanalyse, Fix-Design, Test-Plan und Projektregel-Prüfung sind gegen den Code verifiziert und decken alle Akzeptanzkriterien ab. Es gibt eine konkrete Korrekturauflage für die Umsetzung (Platzierung des `SetSymbol`-Aufrufs) sowie drei geringfügige Anmerkungen — keine fehlenden Arbeitspakete.

## Verifizierte Ursachenanalyse

Alle Kernbehauptungen der `inventory.md` stimmen mit dem Code überein:

- **Symptom (a) bestätigt:** `GenericCardPage.OnInputFileChangeAsync` (`FinanceManager.Web/Components/Pages/GenericCardPage.razor:351-373`) ruft `ValidateSymbolAsync` auf und setzt bei Rückgabe `f.SymbolId = newId.Value` direkt am Feld (Z. 364-365) — es wird **nie** `ValidateFieldValue`/`ValidateLookupField` aufgerufen. `_pendingFieldValues` bleibt leer → `HasPendingChanges == false` (`BaseCardViewModel.cs:93`) → `Save`/`Reset` bleiben deaktiviert (`SecurityCategoryCardViewModel.cs:222-227`).
- **Symptom (b) bestätigt:** `SaveAsync` (`SecurityCategoryCardViewModel.cs:109-169`) ruft ausschließlich `SecurityCategories_CreateAsync`/`_UpdateAsync` mit `SecurityCategoryRequest { Name }` auf (Z. 127/139); `SecurityCategoryRequest` enthält nur `Name` (`SecurityCategoryRequests.cs:8-13`). `SecurityCategories_SetSymbolAsync` wird im gesamten VM nirgends außerhalb von `AssignNewSymbolAsync` aufgerufen.
- **Stiller Fehlschlag bestätigt:** `AssignNewSymbolAsync` (Z. 266-284) hat `catch { // ignore }` (Z. 280-283); `GetSymbolParent` liefert `ParentId = Guid.Empty` bei Neuanlage (Z. 253-254). Serverseitig: `AttachmentsController.UploadAsync` ist kind-agnostisch (`Enum.IsDefined`-Check, Z. 134; `SecurityCategory = 11` definiert, `AttachmentEntityKind.cs:71`), `AttachmentService.UploadAsync` speichert `entityId = Guid.Empty` ohne Parent-Prüfung (Z. 63-76), `SecurityCategories_SetSymbolAsync` liefert bei 404 `false` (`ApiClient.SecurityCategories.cs:110-116`), `SetSymbolAttachmentAsync` prüft nur Owner + Attachment-Existenz, keinen EntityId-Match (`SecurityCategoryService.cs:110-127`).
- **Präzisierung (kein inhaltlicher Fehler):** Bei Neuanlage schlägt der Eager-Pfad nicht per verworfener Exception fehl, sondern weil `SetSymbolAsync` bei 404 schlicht `false` zurückgibt und der Rückgabewert ignoriert wird (das `catch` greift nur bei Nicht-404-Fehlern). Netto-Effekt identisch: Upload entsteht, Zuordnung fehlt, kein Fehler sichtbar.
- **Referenzverhalten Wertpapier bestätigt:** `IsSymbolUploadAllowed() => Id != Guid.Empty` (`SecurityCardViewModel.cs:530`), Symbol-Feld `editable: dto?.Id != Guid.Empty` (Z. 355), Eager-Zuordnung in `AssignNewSymbolAsync` (Z. 537-555). Die geplante Abweichung vom Eager-Modell ist begründet (Dirty-Aktivierung ist nur über Pending abbildbar) und im Plan sowie im Projektplan (Z. 64, Variante (b) explizit zugelassen; Z. 66 unverlinktes Attachment als akzeptabel) dokumentiert.

## Bewertung des geplanten Fixes

- **`ValidateSymbolAsync`-Override (plan.md 1.1):** Korrekt umsetzbar — `public override` passt zur `public virtual`-Basismethode (`BaseCardViewModel.cs:257`), Signatur erfüllt `ISymbolAssignableCard` (Z. 24). `ValidateFieldValue(symField, dto.Id)` speichert eine `Guid` als Pending-Wert; `ApplyPendingValues` behandelt `case Guid g` inkl. `f.SymbolId = g` für `CardFieldKind.Symbol` (`BaseCardViewModel.cs:190-193`). `CardField.SymbolId` ist setzbar (`ListRendering.cs:167`). LabelKey `"Card_Caption_SecurityCategory_Symbol"` stimmt mit `BuildCardRecord` (Z. 100) überein. Fehlerpfad über `SetError` + `Provider.LastError`-Anzeige (`GenericCardPage.razor:20-23`) erfüllt die Fehlersichtbarkeits-Anforderung.
- **`SaveAsync`-Erweiterung (plan.md 1.3):** Konzept korrekt — Zuordnung nach Create/Update mit frischer `created.Id` (Z. 134 setzt `Id`) löst den Neuanlage-Fall; `LoadAsync(Id)` (Z. 160) spiegelt `SymbolAttachmentId` anschließend vom Server; `"Saved"`-Dispatch (`CardPage.razor:352-375`) navigiert/renavigiert, sodass das Symbol danach sichtbar ist.
- **`AssignNewSymbolAsync`-Bereinigung (plan.md 1.2):** Sinnvoll; die Methode bleibt als Vertragserfüllung erhalten (durch den Override faktisch ungenutzt — im Plan transparent begründet, da `Task<bool>` für die Erfolgsauswertung gebraucht wird).
- **Keine Nebenwirkungen auf andere Karten:** `BaseCardViewModel.ValidateSymbolAsync` und `GenericCardPage.razor` bleiben unverändert; Security-/Contact-/Account-/SavingsPlan-Karten behalten ihr Eager-Verhalten. Die gleiche Bauart bei `SavingsPlanCategoryCardViewModel` (Symbol-Feld editable Z. 97, `ParentId = Guid.Empty` Z. 238-239, stiller catch) ist korrekt als Nicht-Ziel erkannt und als Issue-Beobachtung vorgesehen.

## Erforderliche Korrekturauflage (Umsetzung)

1. **`SetSymbol`-Aufruf nicht in den Persist-`try` setzen.** plan.md Z. 106 platziert `SecurityCategories_SetSymbolAsync` „nach Z. 146 innerhalb des try". `ApiClient.SecurityCategories_SetSymbolAsync` gibt nur bei 404 `false` zurück — alle anderen Fehler werfen via `EnsureSuccessStatusCode()` (`ApiClient.SecurityCategories.cs:114`). Eine geworfene Exception läuft in den bestehenden `catch` (`SecurityCategoryCardViewModel.cs:148-154`) und rollt `Model.Name`/`Model.SymbolAttachmentId` auf die Vorsave-Baseline zurück, **obwohl** Create/Update bereits persistiert haben — direkter Widerspruch zu plan.md Z. 123 („Kein Baseline-Rollback … in diesem Fall") und zum Code-Kommentar Z. 156-157. **Nachplanung:** Den SetSymbol-Block nach Z. 154 (außerhalb des Persist-`try`) mit eigenem `try/catch` platzieren oder den Aufruf innerhalb des bestehenden `try` zusätzlich kapseln, sodass `false`-Rückgabe **und** Exception gleichermaßen zu `SetError` + `return false` bei erhaltenem Pending führen, ohne Baseline-Rollback.

## Geringfügige Anmerkungen (keine Blocker)

- Der Override ruft `IsSymbolUploadAllowed()` nicht auf (die Basis prüft es in `BaseCardViewModel.cs:262-263`). Für dieses VM funktional gleichwertig (`=> true`, Z. 260), aber ein bewusster Vertragsbruch gegenüber der Basismethode — im Code-Kommentar festhalten oder den Check übernehmen.
- Neuanlage mit nur Symbol-Pending und leerem Namen: `Save` wird aktiv, `Create` scheitert dann sichtbar am `MinLength(2)`-Constraint (`SecurityCategoryRequests.cs:11`). Fachlich konsistent zum bestehenden Verhalten ungültiger Namen; kein Regressionsrisiko.
- `Attachments_UploadFileAsync` ist `Task<AttachmentDto>` nicht-nullable (`IApiClient.cs:373`) und wirft bei Fehlern statt `null` zu liefern (`ApiClient.Attachments.cs:56`); die `dto == null`-Prüfung im Override ist defensiv korrekt, der `catch` trägt die Hauptlast — für den Unit-Test „UploadFailure" ist ein `null`-Rückgabe-Mock oder `ThrowsAsync` beides darstellbar.

## Akzeptanzkriterien-Abdeckung (requirement.md)

| Kriterium | Abgedeckt durch |
|---|---|
| Dateiauswahl aktiviert Speichern ohne weitere Eingabe | Override setzt Pending via `ValidateFieldValue` → `HasPendingChanges` → Save-Bindung Z. 222-227; E2E-Schritt 4 |
| Speichern persistiert Symbol; Anzeige danach | `SetSymbol` im Save-Pfad + `LoadAsync`-Reload + `"Saved"`-Navigation; E2E-Schritt 5 inkl. `api/attachments/`-img |
| Name/Symbol unabhängig speicherbar | Test 7 (`SetSymbol` nie ohne Pending-Symbol); namensloser Symbol-Save bleibt Update mit unverändertem Namen |
| Unit-Tests Dirty-Flag + Speicherpfad | Tests 1-6 inkl. Neuanlage (`created.Id`), Fehlschlag mit Pending-Erhalt, Reset-Verwerfung |
| E2E-/Abnahmenachweis mit Screenshot | Playwright-Szenario Happy Path + Neuanlage, `acceptance-shots`-Konvention |

## Test-Plan-Verifikation

- `SecurityCategoryDetailViewModelTests` existiert mit exakt 13 Facts; `CreateVm` (Z. 24-33), `TestLocalizer` (Z. 378-383), `FindTab`/`FindAction` (Z. 367-376) wie beschrieben. Mocks für `Attachments_UploadFileAsync`/`SecurityCategories_SetSymbolAsync` (`Task<AttachmentDto>`/`Task<bool>`) sind mit Moq darstellbar.
- E2E-Konventionen verifiziert: `PlaywrightWebAppFixture`, `AuthGateway`, `TestUserSeeder`, `LoginNewUserAsync` (`CardResetPlaywrightTests.cs:218-227`), `button#Save`/`button#Reset`, `FieldInput` (Z. 215-216), `SetInputFilesAsync`-Vorlage (`CollectionAccountImportPlaywrightTests.cs:54`), `BrowserApiHelper.PostJsonAsync` (`BrowserApiHelper.cs:39`), Route `/card/securities/categories/new` existiert (`CardPage.razor:5`), `input.card-input-file` stimmt mit `class="card-input-file"` (`GenericCardPage.razor:321`) überein.

## Projektregeln (AGENT.md)

- Keine neuen UI-Texte/resx nötig (Bugfix; Fehler über `SetError`/`ApiClient.LastError` wie bestehende Fallback-Strings Z. 69/131) — kein Verstoß.
- Kein Markup-Eingriff → `RazorRootAbsolutePathTests` unberührt; keine root-absoluten Pfade eingeführt.
- XML-Doc für den neuen Override im Plan enthalten; kein neues Enum-Mitglied (`EnumCoverageTests` unberührt); kein EF-Migrations-/Backup-Eingriff (`SymbolAttachmentId` existiert in `SecurityCategoryDto` und Entität).
- `CHANGELOG.md` bestätigt: `## [Unreleased]` enthält nur `### Added` (Z. 9-11) — `### Fixed`-Abschnitt neu anzulegen, wie geplant. `Docs/help/wertpapiermanagement/beschreibung.md:141` beschreibt Symbol-Uploads generisch — kein Update erforderlich.
- Commit-Message mit `Closes #625` vorgesehen (globale Regel eingehalten).

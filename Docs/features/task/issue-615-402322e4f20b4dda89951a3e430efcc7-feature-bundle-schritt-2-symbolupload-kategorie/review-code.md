# Code-Review – Schritt 2: Symbolbild-Upload Wertpapierkategorie (Issue #625)

Geprüfter Stand: uncommitted Änderungen im Arbeitsbaum (`git status`/`git diff`, keine Commits) auf Branch
`task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie`.
Ergänzend zur Umsetzungsprüfung in `review.md` (Planabgleich) hier das kritische Code-Review inkl. Testlauf.

## Status: Keine Befunde

> Nachbearbeitung durch den Orchestrierer: Befund B1 wurde behoben — `Model.SymbolAttachmentId = prevSymbolId`
> wird jetzt in beiden Fehlerzweigen des Symbol-Zuordnungsblocks gesetzt (false- und Exception-Pfad).
> Die Hinweise H1–H3 bleiben als dokumentierte Beobachtungen (Mock-only-Pfad, Vertragstreue, Upload-first-Trade-off).

## Befunde

### B1 — [behoben] Baseline-Verletzung: `Model.SymbolAttachmentId` bleibt nach fehlgeschlagener Zuordnung auf dem neuen Wert (niedrig)

`FinanceManager.Web/ViewModels/Securities/Categories/SecurityCategoryCardViewModel.cs` Z. 119–120, Fehlerpfad Z. 172–185.

Im Update-Pfad (`Id != Guid.Empty`) wird `Model.SymbolAttachmentId` in Z. 120 aus `symField.SymbolId`
übernommen — also auf die neu hochgeladene, noch nicht zugeordnete Attachment-Id. Schlägt
`SecurityCategories_SetSymbolAsync` anschließend fehl (`return false` Z. 178 oder Exception Z. 184),
wird `prevSymbolId` in diesem Zweig **nicht** zurückgesetzt (anders als im Create-Pfad, wo Z. 143
`Model.SymbolAttachmentId = created.SymbolAttachmentId` den persistierten Stand wiederherstellt).

Folge: `ResetPendingAsync` (Z. 266–279) baut `CardRecord` aus `Model.SymbolAttachmentId` neu — die Karte
zeigt nach „Zurücksetzen" das nie zugeordnete Symbol als Basiszustand, obwohl der Server noch das alte
Symbol (oder keins) hat. Inkonsistente Anzeige bis zum nächsten `LoadAsync`; der persistierte Name ist
korrekt nicht betroffen.

Empfehlung: in beiden Fehlerzweigen des Symbol-Blocks `Model.SymbolAttachmentId = prevSymbolId` setzen
(der Pending-Wert und `symField.SymbolId` bleiben dabei erhalten — Retry und Pending-Anzeige unverändert).

### H1 — `dto == null`-Zweig produktiv unerreichbar (Hinweis)

`SecurityCategoryCardViewModel.cs` Z. 328–332: `Attachments_UploadFileAsync` wirft bei HTTP-Fehlern via
`EnsureSuccessOrSetErrorAsync` (`FinanceManager.Shared/ApiClient.Attachments.cs` Z. 56) und liefert kein
`null`. Der reale Fehlerpfad läuft korrekt über den `catch`-Zweig (Z. 346–351) mit `SetError`; der
`null`-Check ist nur für den gemockten Test erreichbar. Harmlos/defensiv, kein Handlungsbedarf.

### H2 — `AssignNewSymbolAsync` ist jetzt unerreichbar (Hinweis)

`SecurityCategoryCardViewModel.cs` Z. 300–310: Da `ValidateSymbolAsync` überschrieben ist und `base.` nicht
aufruft, wird die abstrakte Pflicht-Implementierung nie mehr durchlaufen (auch der `null`-/Clear-Zweig war
bereits vorher unerreichbar, da die Basis nur mit nicht-null `dto.Id` aufrief). Vertrag korrekt erfüllt,
im XmlDoc begründet — akzeptabel.

### H3 — Verwaiste Attachments bei Abbruch möglich (Hinweis)

Der Upload erfolgt bereits bei der Dateiauswahl (`ValidateSymbolAsync` Z. 327). Bei Reset oder Verlassen
ohne Speichern bleibt ein `AttachmentRole.Symbol`-Attachment ohne Zuordnung zurück (bei Neuanlage mit
`EntityId = Guid.Empty` — serverseitig zulässig, `AttachmentService.UploadAsync` prüft keine Parent-
Existenz, `AttachmentService.cs` Z. 63–76). Bekanntes Trade-off des Upload-first-Designs; für den
Issue-Kommentar bereits vorgemerkt.

## Verifizierte Kernbehauptungen (kein Befund)

- **Pending-Fluss:** `ValidateSymbolAsync` (Z. 321–352) lädt sofort hoch, setzt `symField.SymbolId` und
  markiert via `ValidateFieldValue` pending (Fallback: direkter `_pendingFieldValues`-Eintrag Z. 341) —
  `HasPendingChanges` aktiviert Save/Reset. Kein Eager-Assign.
- **SaveAsync:** Pending-Symbol wird vor dem Persist-`try` gelesen (Z. 125–129); der SetSymbol-Aufruf liegt
  **hinter** dem Persist-`try/catch` in eigenem `try/catch` (Z. 167–186) — kein Baseline-Rollback des
  persistierten Namens bei Symbol-Fehler. Bei Create wird `Id = created.Id` (Z. 142) vor der Zuordnung
  gesetzt. Fehlerpfad: `SetError` + `return false`, Pending bleibt → Retry-fähig, Save bleibt aktiv.
- **API-Verträge:** `SecurityCategories_SetSymbolAsync` liefert `false` bei 404 und wirft sonst
  (`ApiClient.SecurityCategories.cs` Z. 110–116) — beide Zweige im VM abgedeckt. `IsSymbolUploadAllowed()`
  wird im Override geprüft (Z. 325). `GetSymbolParent()` liefert `Guid.Empty` bei Neuanlage — serverseitig
  unproblematisch (`SetSymbolAttachmentAsync` prüft nur Owner/Existenz, `SecurityCategoryService.cs`
  Z. 110–127).
- **Nebenwirkungen:** `BaseCardViewModel`, `GenericCardPage.razor`, Server-API und resx unverändert
  (`git status`: nur VM, Unit-Tests, E2E-Test, Doku). Andere Karten nutzen weiterhin den Basis-Eager-Pfad.
- **Projektregeln:** resx-Keys `Card_Caption_SecurityCategory_*` vorhanden (`Pages.resx`/`Pages.de.resx`/
  `Pages.en.resx`); keine root-absoluten Pfade eingeführt; XmlDoc an neuen/geänderten Membern vorhanden;
  keine Stubs; kein U+FFFD in allen geänderten Dateien (Encoding geprüft).
- **Unit-Tests:** Die 7 neuen Facts assertieren die Kernbehauptungen (Pending + `Times.Never` auf
  SetSymbol beim Upload, `SetSymbolAsync(createdId, …)` nach Create, Fehlerpfad mit Pending-Erhalt,
  Reset-Discard, Unabhängigkeit Name/Symbol).
- **E2E-Test:** `PlaywrightCollection`-Fixture korrekt; Waits race-frei (auto-retry `Expect`, API-Polling
  nach Save-Klick, `WaitForFunctionAsync` auf URL-Wechsel `new`→Guid). Caption-Selektor `th:text-is("Name")`
  ist lokalensicher („Name" in de+en). Root-absolute `GotoAsync`-Pfade entsprechen der E2E-Konvention.

## Testlauf

`dotnet test FinanceManager.Tests --filter "FullyQualifiedName~SecurityCategoryDetailViewModelTests"`
→ **20/20 bestanden** (0 fehlgeschlagen, 1,3 s). E2E-Tests nicht ausgeführt (Playwright-Umgebung), statisch
geprüft.

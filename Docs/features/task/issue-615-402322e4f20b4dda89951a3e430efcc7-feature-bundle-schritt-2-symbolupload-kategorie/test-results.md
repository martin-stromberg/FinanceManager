# Testergebnisse – Schritt 2 (Symbolbild-Upload Wertpapierkategorie, #625)

## Unit-/Integrationstests

- `dotnet test FinanceManager.Tests` — **2723/2723 grün** (Implementierungslauf)
- `SecurityCategoryDetailViewModelTests` — **20/20 grün**, davon 7 neue Facts:
  - `SymbolSelection_MarksPending_AndEnablesSave` — Dateiauswahl aktiviert Speichern, `SetSymbolAsync` noch nicht aufgerufen
  - Upload-Fehler → `LastError` sichtbar, kein Pending
  - `Save_Edit_AssignsPendingSymbol` — `SetSymbolAsync(id, attachmentId)` einmal
  - `Save_New_AssignsSymbol_AfterCreate` — Zuordnung mit `created.Id` (nicht `Guid.Empty`)
  - `Save_SymbolAssignFailure_ReportsError_AndKeepsPending` — `false` → Fehler + Pending bleibt (Retry)
  - `Reset_DiscardsPendingSymbol` — Pending verworfen, `SetSymbolAsync` nie
  - `Save_WithoutSymbolSelection_DoesNotCallSetSymbol` — Unabhängigkeit Name/Symbol
- Nachbesserungslauf nach Befund-Fixes (Baseline-Rollback `Model.SymbolAttachmentId`, Banner-Löschung): **20/20 grün**

## E2E-Tests (PlaywrightWebAppFixture, echter Browser)

- `SecurityCategoryCardSymbolPlaywrightTests` — **2/2 grün**:
  - Bestehende Kategorie: Datei wählen → Speichern aktiviert → Vorschau sichtbar (`img[src*='api/attachments/']`) → Speichern → `SymbolAttachmentId` per API-Gegenprobe persistiert
  - Neuanlage: gleicher Fluss; Zuordnung nach Create mit neuer Id

## Abnahme-Screenshots

1. `s2-security-category-card-symbol-saved.png` — Karte nach Auswahl+Speichern (bestehende Kategorie)
2. `s2-security-category-card-new-symbol-saved.png` — Karte nach Neuanlage mit Symbol

Hinweis: Symbol-Box wirkt auf den Shots leer — das Test-PNG ist 1×1 transparent; das `img`-Element ist vorhanden und wird vom Test assertiert (Persistierung per API-Gegenprobe belegt).

## Build

- `dotnet build FinanceManager.sln` — 0 Fehler

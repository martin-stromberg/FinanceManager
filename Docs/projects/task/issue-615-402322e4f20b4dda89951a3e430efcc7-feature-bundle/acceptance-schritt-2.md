# Abnahme – Schritt 2: Symbolbild-Upload in der Wertpapierkategorie-Detailansicht (Issue #625)

**Datum:** 28.11.2026
**Schritt-Branch:** `task/issue-615-…-feature-bundle-schritt-2-symbolupload-kategorie`
**Commits:** Planung (`plan:`), Implementierung `2561c2d0`

## Abnahme-Checkliste

- [x] **Planung vollständig geprüft** — `plan-check.md`: „Plan vollständig" (Korrekturauflage: SetSymbol-Block außerhalb des Persist-try/catch — in plan.md eingearbeitet und umgesetzt)
- [x] **Implementierung gemäß Plan** — `review.md`: „Vollständig umgesetzt"
- [x] **Code-Review ohne offene Befunde** — `review-code.md`: „Keine Befunde" (B1 behoben: Baseline-Rollback `Model.SymbolAttachmentId` in beiden Fehlerzweigen)
- [x] **Usability-Review ohne offene Befunde** — `review-usability.md`: „Keine offenen Befunde" (veraltetes Fehlerbanner behoben; 4 Punkte dokumentiert/akzeptiert)
- [x] **Build sauber** — 0 Fehler
- [x] **Unit-Tests grün** — 2723/2723, inkl. 7 neuer Facts (`SecurityCategoryDetailViewModelTests` 20/20)
- [x] **E2E-Tests grün** — `SecurityCategoryCardSymbolPlaywrightTests` 2/2 (Edit + Neuanlage, API-Gegenprobe)
- [x] **UI-Nachweis** — 2 Abnahme-Screenshots sichtgeprüft (`acceptance-shots/s2-security-category-card-{symbol-saved,new-symbol-saved}.png`); Hinweis: Test-PNG ist 1×1 transparent, `img`-Element assertiert
- [x] **Dokumentation** — `Docs/RELEASE_NOTES.md` + `CHANGELOG.md` (Fixed, Issue #625)
- [x] **Projektregeln** — Pre-Commit-Hooks grün (resx, XmlDoc, U+FFFD, Stubs)

## Bekannte/akzeptierte Punkte

- >10 MB-Dateien schlagen in der geteilten `GenericCardPage` weiterhin still fehl (pre-existing, betrifft alle Karten) — Folgepunkt im Issue-Kommentar.
- Kategorie-Karte nutzt jetzt Pending+Speichern-Modell (bewusst gewählt, konsistent zum Kartenmodell); Wertpapier-Karte behält Sofortzuordnung — Nachziehen wäre eigenes Issue.
- Verwaiste Attachments bei Abbruch (Upload-first-Trade-off, wie Referenz).
- Englische Fallback-Fehlertexte folgen der bestehenden VM-Konvention (`ApiClient.LastError ?? "literal"`).
- `SavingsPlanCategoryCardViewModel` hat dasselbe Fehlermuster wie vor dem Fix — außerhalb des Issue-Scope, als Beobachtung dokumentiert.

**Ergebnis:** Schritt 2 **angenommen**.

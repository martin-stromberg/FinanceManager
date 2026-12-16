# Bestandsaufnahme: Bestätigungsdialog für die Stornierung einer Buchung

## Status und Abgrenzung

- Branch: `task/issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post`
- Untersuchter Commit: `4889d33c06d9d3c2005e645ef8ca971c8fa8a41d` (`fix: Storno kontoloser Buchungsposten absichern`, Commit-Zeit 2026-12-16T08:11:16+01:00)
- Zeitpunkt der Testumgebungsaufnahme: 2026-12-16T19:01:43+01:00
- Produktcode, Testcode und Konfiguration wurden für diese Bestandsaufnahme nicht geändert. Uncommitted sind ausschließlich Lifecycle-Artefakte im Feature-Verzeichnis.
- Diese Inventur ist eine Faktensammlung des Ist-Zustands. Sie enthält keine Implementierung und keine Bewertung alternativer Umsetzungen.
- Der ursprüngliche Issue-#584-Kernfehler bei kontolosen Buchungen ist im untersuchten Stand bereits behoben (`PostingReversalService.ResolveGroupOwnersAsync` und zugehörige Tests). Die vorliegende Anforderung betrifft ausschließlich die fehlende UI-Bestätigung vor dem Storno sowie die neue dauerhafte Projektregel.
- Scope-Ausschlüsse der Anforderung sind im Ist-Stand bestätigt: Der API-Endpunkt hat kein Confirm-Flag, und das MCP-Tool `fm_posting_reverse` besitzt einen eigenen Approval-Mechanismus; beide sind keine UI-Bestätigungspfade.

## Detaildokumente

1. [Datenmodell und DTOs](inventory/models.md)
2. [Interfaces](inventory/interfaces.md)
3. [Enums](inventory/enums.md)
4. [Logik und UI-Infrastruktur](inventory/logic.md)
5. [Querschnitt der zentralen Bestätigungsinfrastruktur](inventory/querschnitt.md)
6. [Testausgangszustand und bestehende Tests](inventory/tests.md)

## Zentrale Feststellungen

1. `PostingsCardViewModel.ReverseAsync()` ruft heute nach `Loading = true` direkt `IApiClient.Postings_ReverseAsync(Id)` auf. Es gibt keinen Aufruf von `IConfirmationService.ConfirmAsync` und auch kein natives Browser-`confirm()` (`FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs:198–230`).
2. Die Ribbon-Aktion `Reverse` ist in der Gruppe `Ribbon_Group_Actions` vorhanden, nutzt das vorhandene Label `Ribbon_Reverse` sowie das vorhandene Sprite-Symbol `undo` und ist für bereits stornierte Buchungen sowie für Storno-Buchungen deaktiviert (`PostingsCardViewModel.cs:146–153`).
3. Der zentrale Bestätigungsmechanismus existiert vollständig: `IConfirmationService`, scoped `ConfirmationService`, `ConfirmationRequest`, `ConfirmationSeverity`, `ConfirmationDialogHost` und `ConfirmDialog` sind vorhanden. Der Benutzerprofileintrag `ShowConfirmations` steuert, ob `ConfirmAsync` auf eine UI-Entscheidung wartet oder sofort `true` liefert.
4. `PostingsCardViewModel` benötigt im Ist-Stand keine neue Infrastruktur für den Zugriff: Die Basisklasse stellt bereits `protected IConfirmationService ConfirmationService` lazy bereit; ohne registrierten Service greift der `NullConfirmationService`-Fallback, der immer `true` zurückgibt.
5. Der Dialog-Host ist bereits auf der generischen Kartenseite eingebunden (`CardPage.razor:41`); `/card/postings/{id}` erhält dadurch denselben modalen Dialogmechanismus wie andere Detailkarten.
6. Der Dialog verwendet Resource-Keys, fokussiert initial Abbrechen, unterstützt Abbrechen per Button/Schließen/Backdrop und liegt mit `.confirm-dialog-layer` (`z-index: 1100`) über sonstigen Overlay-Schichten.
7. In den resx-Ressourcen existieren bereits generische und spezifische `Confirmation_*`-Texte sowie `Ribbon_Reverse`; es existiert jedoch noch kein storno-spezifischer Key wie `Confirmation_ReversePosting_Title` oder `Confirmation_ReversePosting_Message`.
8. `AGENT.md` enthält aktuell keine allgemeine Regel, die `IConfirmationService` für Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstige irreversible/hochwirksame UI-Aktionen verbindlich macht.
9. Die serverseitige Storno-Fachlogik ist bereits umfangreich vorhanden: `PostingReversalService` validiert Besitz/Gruppenzustand, erzeugt transaktional alle Gegenbuchungen und einen Auszugsentwurf, markiert Originale und invalidiert Portfolio-Caches. Dieser Pfad ist laut Anforderung nicht zu ändern.
10. Der HTTP-Endpunkt `POST api/postings/{id}/reverse` führt serverseitig ohne UI-Confirm-Flag aus; das MCP-Tool `fm_posting_reverse` ist approval-pflichtig. Beide sind explizit außerhalb des UI-Bestätigungsumfangs.
11. Der produktive Querschnitt zeigt 44 vorhandene zentrale `ConfirmAsync`-Verwendungen: Löschungen überwiegend mit `Critical`, Archivieren/Buchen/Finalisieren/Mergen und Kontotypwechsel überwiegend mit `Warning`. Die Storno-Ribbon-Aktion ist der für diese Anforderung relevante unbestätigte destruktive UI-Pfad.
12. Bestehende Tests decken die fachliche Stornierung, API-Verhalten und bisherige Direktausführung in E2E umfangreich ab. Es gibt jedoch noch keinen Test, der für die Posting-Stornoaktion einen Bestätigungs- oder Abbruchpfad über `IConfirmationService` prüft.

## Testausgangszustand in Kurzform

| Lauf | Ergebnis |
|------|----------|
| Reguläre Tests | 3498 erfolgreich, 0 fehlgeschlagen, 0 übersprungen, Exit-Code 0 |
| Integrationstests | 249 erfolgreich, 0 fehlgeschlagen, 0 übersprungen, Exit-Code 0 |
| E2E-Tests | 310 erfolgreich, 0 fehlgeschlagen, 0 übersprungen, Exit-Code 0 |

Details, Befehle, Umgebung, Nachweise und die Liste relevanter Testklassen/Hilfsmethoden stehen in [tests.md](inventory/tests.md).

## Für die Umsetzung relevante Ist-Fakten

- Neue UI-Texte müssen wegen der bestehenden Projektregel in den resx-Ressourcen für Deutsch und Englisch gepflegt werden; die neutrale `Pages.resx` enthält bereits bestehende `Confirmation_*`-Fallbacks, teilweise mit deutschen Texten.
- `ConfirmationSeverity` kennt nur `Default`, `Warning` und `Critical`; eine fachliche Einordnung ist Teil der Planung, nicht dieser Inventur.
- `ConfirmationRequest` arbeitet mit Resource-Keys statt hartkodierten Texten und unterstützt optional `ContextId`, `ConfirmButtonResourceKey` und lokalisierte `MessageArgs`.
- Die Abbrechen-Schaltfläche ist im DOM die `.secondary`-Schaltfläche; die Bestätigen-Schaltfläche ist die Nicht-`.secondary`-Schaltfläche in `.confirm-dialog-actions`. Das ist für E2E-Tests bereits durch `ConfirmationDialogE2ETests` etabliert.
- Die bestehenden `PostingsCardViewModelReversalTests` erzeugen das ViewModel ohne `IConfirmationService`-Mock. Sie prüfen daher implizit den No-op-Fallback, nicht einen sichtbaren Dialog.
- Die bestehenden E2E-Stornotests klicken `#Reverse` und erwarten aktuell direkt Navigation bzw. Fehleranzeige. Sie enthalten noch keinen Dialogschritt.
- Die Storno-Felder (`ReversedByPostingId`, `ReversalForPostingId`, `ReversedByUserId`, `ReversedAtUtc`) sind bereits Teil von Entität, DTO, Backup und Restore. Diese Anforderung erzeugt nach Ist-Stand keine neuen persistierten Felder.

## Gesondert markierte Unsicherheiten

- Die konkrete Severity und die endgültige Formulierung der Dialogtexte sind Anforderungs-/Planungsentscheidungen. Die Inventur dokumentiert nur vorhandene Präzedenzfälle.
- Die neutrale `Pages.resx` ist historisch nicht konsistent englisch; ob neue neutrale Keys deutsch oder englisch gefüllt werden, muss an der bestehenden Projektpraxis ausgerichtet werden.

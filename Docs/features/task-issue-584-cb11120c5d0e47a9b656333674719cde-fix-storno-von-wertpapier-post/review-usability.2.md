# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### CardPage.razor (Posting-Detailkarte / zentraler Bestätigungsdialog)

- **Erreichbarkeit** — Der Storno-Bestätigungsdialog erscheint zwar nach dem Klick auf „Stornieren“, ist im Laufzeitverhalten aber nicht wirklich modal für die gesamte Anwendung. Der Dialog-Host liegt innerhalb von `.card-page-content` (`FinanceManager.Web/Components/Pages/CardPage.razor:35` und `:41`). Diese Klasse besitzt ein `backdrop-filter` (`FinanceManager.Web/wwwroot/css/app.css:393-396`); dadurch wird das mit `position: fixed; inset: 0` arbeitende Dialog-Overlay (`FinanceManager.Web/wwwroot/css/app.css:799-807`) am Kartenpanel statt am Viewport ausgerichtet. Im vorhandenen E2E-Screenshot `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/posting-reversal-confirmation-dialog.png` sind Sidebar und Kopfzeile sichtbar unabgedunkelt und bleiben daher anklickbar. Eine Anwenderin kann die Seite also verlassen, ohne die Storno-Frage zu bestätigen oder abzubrechen. Die Stornierung wartet dann weiterhin im Hintergrund auf eine Entscheidung; je nach Zielseite kann dieselbe Frage ohne den ursprünglichen Buchungskontext erneut erscheinen oder vorübergehend unsichtbar bleiben. Gerade bei einer irreversiblen Aktion ist nicht mehr eindeutig, worauf sich ein späteres „Bestätigen“ bezieht. Die Ursache liegt in einer bereits bestehenden Host-Platzierung, wird aber durch die neue Storno-Bestätigung für die geforderte Aufgabe unmittelbar wirksam.

  Empfehlung: `ConfirmationDialogHost` auch auf `CardPage.razor` außerhalb von `.card-page-content` rendern — analog zum bereits dokumentierten Muster in `Home.razor` und `ListPage.razor` — oder das Dialog-Overlay anderweitig zuverlässig viewportweit machen, sodass Navigation und übrige App-Oberfläche bis zur Entscheidung blockiert sind. Ergänzend sollte ein E2E-Test nicht nur die Dialoggeometrie, sondern die viewportweite Abdeckung bzw. die Unklickbarkeit der Navigation prüfen; beim Verlassen der Seite sollte eine ausstehende Bestätigung idealerweise eindeutig abgebrochen werden.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Ribbon-Aktion „Stornieren“ auf der Posting-Detailkarte auslösen → Befund vorhanden (Dialog erscheint, blockiert die Anwendung aber nicht vollständig modal)
- Bestätigungsdialog bei aktivierter Benutzeroption lesen und bestätigen → unauffällig (lokalisierter Titel/Text; Bestätigen ist verdrahtet und führt zur Stornierung mit anschließender Navigation)
- Bestätigungsdialog über „Abbrechen“, Schließen oder Klick auf den abgedunkelten Bereich abbrechen → unauffällig (Abbruch beendet die Aktion ohne API-Aufruf und ohne sichtbare Zustandsänderung)
- „Stornieren“ bei deaktivierter Benutzeroption auslösen → unauffällig (kein Dialog, sofortige Ausführung über denselben Bestätigungsdienst)
- Eingabe oder Kenntnis interner Kennungen → unauffällig (keine technische Kennung muss eingegeben oder gekannt werden; die im `ContextId` enthaltene GUID wird nicht angezeigt)

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/Components/Pages/CardPage.razor` (Laufzeitkontext für die geänderte Posting-Aktion)
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` (Laufzeitkontext)
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor` (Laufzeitkontext)
- `FinanceManager.Web/Components/Shared/Ribbon.razor` (Laufzeitkontext)
- `FinanceManager.Web/wwwroot/css/app.css` (Laufzeitkontext)

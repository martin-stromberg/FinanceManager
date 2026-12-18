# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### PostingsCardViewModel.cs / Pages.de.resx / Pages.en.resx (Posting-Detailkarte, Bestätigungsdialog „Stornierung bestätigen")

- **Erreichbarkeit** — (geringfügig) Der Dialogtext warnt: „Die Buchung und alle Buchungen ihrer Buchungsgruppe werden storniert." Der Begriff „Buchungsgruppe" ist ein Datenmodell-Konzept, das sonst nirgendwo in der Oberfläche vorkommt (einziges Vorkommen in den resx-Ressourcen ist dieser neue Dialogtext), und die Posting-Detailkarte zeigt weder die Gruppenzugehörigkeit noch die anderen betroffenen Buchungen an. Eine nicht-technische Anwenderin kann daher vor der Bestätigung nicht einschätzen, wie viele und welche Buchungen tatsächlich mitstorniert werden — sie bestätigt einen irreversiblen Vorgang mit unbekanntem Radius. Die Warnung selbst ist verständlich formuliert und das Abbrechen ist jederzeit möglich, daher ist die geforderte Aufgabe grundsätzlich erledigbar; die fehlende Transparenz über die betroffene Menge ist aber eine vermeidbare Verunsicherung direkt an der kritischen Entscheidungsstelle.

  Empfehlung: Die konkrete Anzahl der betroffenen Buchungen in den Dialogtext aufnehmen — die `ConfirmationRequest`-Infrastruktur unterstützt bereits `MessageArgs` (Platzhalter im resx-Text, z. B. „Die Buchung und {0} weitere Buchungen ihrer Buchungsgruppe werden storniert."), analog zum bestehenden Präzedenzfall. Alternativ oder ergänzend im Text klären, dass es sich um zusammengehörige Buchungen desselben Vorgangs handelt (z. B. Wertpapier-Kauf/Verkauf mit Nebenbuchungen), statt den unerklärten Modellbegriff „Buchungsgruppe" unkommentiert zu verwenden.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Klick auf die Ribbon-Aktion „Stornieren" in der Posting-Detailansicht → Bestätigungsdialog erscheint modal, lokalisiert (de/en), mit verständlichem Titel „Stornierung bestätigen", Schaltflächen „Abbrechen"/„Bestätigen", Schließen-X und Backdrop-Klick als Abbruch; Fokus liegt sicherheitsorientiert auf „Abbrechen" → unauffällig (mit o. g. geringfügigem Befund zum Textverständnis)
- Bestätigen des Dialogs → Stornierung wird ausgeführt (`Postings_ReverseAsync`), anschließend Navigation zur erzeugten Storno-Buchung bzw. Reload → unauffällig
- Abbrechen des Dialogs (Abbrechen-Button, X oder Backdrop-Klick) → kein API-Aufruf, keine Zustandsänderung, Detailansicht bleibt unverändert (`Loading` wird erst nach Bestätigung gesetzt) → unauffällig
- Deaktivierte Benutzeroption „Bestätigungsdialoge anzeigen" → `ConfirmAsync` liefert sofort `true`, Ausführung ohne Dialog; kein Browser-`confirm()` → unauffällig
- Bereits stornierte Buchung bzw. Storno-Buchung → Ribbon-Aktion „Stornieren" ist deaktiviert (`IsReversed`/`IsReversal`), keine scheinbar aktive, aber wirkungslose Aktion → unauffällig
- Mehrfachklick auf „Stornieren" während geöffnetem Dialog → durch modalen Dialog ohnehin nicht erreichbar, zusätzlich Reentrancy-Schutz (`_reverseInProgress`) → unauffällig
- Dialog-Darstellung auf der Kartenansicht → `ConfirmationDialogHost` wurde bewusst aus `.card-page-content` heraus verlegt (backdrop-filter-Containing-Block), der Abdunkelungs-Layer ist viewport-weit wirksam und der Host auf der CardPage vorhanden → unauffällig

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`
- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`

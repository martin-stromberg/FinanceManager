# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### PostingsCardViewModel.cs (Posting-Detailkarte)

- **Wirkungslose Aktion** — Die Ribbon-Aktion „Stornieren“ ist in zwei normal erreichbaren Zuständen sichtbar und scheinbar aktiv, bewirkt dann aber stillschweigend nichts: Erstens wird das ViewModel bereits vor dem asynchronen Laden der Buchung an die Seite gehängt (`CardPage.razor`, Zeilen 462–463); solange `Posting` noch `null` ist, ist die Aktion wegen der Berechnung in Zeile 156 nicht deaktiviert, `ReverseAsync()` kehrt aber sofort ohne Dialog, Fehler oder sonstige Rückmeldung zurück (Zeile 210). Zweitens bleibt die Aktion auch nach dem Bestätigen während des laufenden API-Aufrufs scheinbar aktiv; ein erneuter Klick wird durch den In-Progress-Guard ebenfalls ohne Rückmeldung verworfen (Zeile 211), weil weder `Loading` noch der laufende Storno-Zustand in `Disabled` einfließen. Auf langsamen Verbindungen kann eine Endanwenderin daher wiederholt auf „Stornieren“ klicken und erhält keine Erklärung, warum nichts passiert.

  Empfehlung: „Stornieren“ deaktivieren oder ausblenden, solange die Buchung noch lädt, und zusätzlich während der laufenden Stornierung sperren. Der deaktivierte Zustand sollte durch einen verständlichen, lokalisierten Tooltip bzw. Statustext erklärt werden (z. B. „Buchung wird geladen“ / „Stornierung läuft“), statt die Aktion aktiv aussehen zu lassen.

### CardPage.razor / PostingsCardViewModel.cs (Kontoauszug-Link der Stornobuchung)

- **Erreichbarkeit** — Der Kontoauszug-Link hängt ausschließlich am transienten URL-Parameter `statementDraft` (`CardPage.razor`, Zeilen 454–461; `PostingsCardViewModel.cs`, Zeilen 32–37 und 152). Unmittelbar nach der automatischen Navigation funktioniert das. Öffnet die Anwenderin dieselbe Stornobuchung jedoch später normal über Liste, Suche oder einen Buchungs-Link ohne diesen Parameter, wird die Schaltfläche vollständig ausgeblendet — obwohl der beim Storno erzeugte zugehörige Kontoauszug weiterhin existiert. Die Anforderung spricht von der Detailansicht der Stornobuchung und verlangt nur dann ein Entfallen des Links, wenn kein verknüpfbarer Kontoauszug existiert. Für eine nicht-technische Person gibt es in dieser späteren Detailansicht keinen nachvollziehbaren direkten Weg mehr; sie müsste den richtigen Kontoauszug manuell in der Kontoauszugsliste wiedererkennen.

  Empfehlung: Die Zugehörigkeit zwischen Stornobuchung und Kontoauszug serverseitig ermittelbar bzw. dauerhaft machen (z. B. über eine Referenz im Buchungs-DTO oder einen Lookup beim Laden der Stornobuchung) und den Link daraus aufbauen. Der Query-Parameter kann allenfalls als zusätzlicher unmittelbarer Navigationshinweis dienen, nicht als einzige Wahrheitsquelle.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Ribbon-Aktion „Stornieren“ auf einer vollständig geladenen, noch nicht stornierten Buchung auslösen → unauffällig; der zentrale Bestätigungsdialog wird geöffnet
- Ribbon-Aktion „Stornieren“ während des Ladens oder während einer bereits laufenden Stornierung auslösen → Befund vorhanden (scheinbar aktive, aber wirkungslose Aktion ohne Erklärung)
- Bestätigungsdialog abbrechen → unauffällig; kein API-Aufruf und keine sichtbare Zustandsänderung
- Bestätigungsdialog bestätigen → unauffällig für die eigentliche Bestätigung; die Stornierung wird erst danach ausgeführt
- Stornieren bei deaktivierten Bestätigungsdialogen → unauffällig; die Aktion läuft ohne Dialog weiter
- Kontoauszug-Link unmittelbar auf der nach der Stornierung angezeigten Stornobuchung öffnen → unauffällig; der Link ist vorhanden und führt zur Kontoauszug-Karte
- Kontoauszug später erneut aus der Detailansicht derselben Stornobuchung erreichen → Befund vorhanden (Link entfällt ohne den transienten URL-Parameter, obwohl ein zugehöriger Kontoauszug existiert)
- Verständlichkeit des neu formulierten Bestätigungstextes → unauffällig; der Text erklärt in beiden Sprachen die Unumkehrbarkeit, den offenen Kontoauszug, das Verwerfen/Neuzuordnen und den Weg über die Schaltfläche „Kontoauszug“ bzw. „Statement draft“ ohne interne Kennungen

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`

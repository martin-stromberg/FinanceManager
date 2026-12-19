# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs (Posting-Detailkarte)

- **Wirkungslose Aktion** — Bei Buchungen, die fachlich nicht storniert werden können, wirkt die Ribbon-Aktion „Stornieren“ weiterhin ausführbar: Die Karte prüft nur `Posting == null`, `IsReversed`, `IsReversal` und den laufenden Vorgang (`PostingsCardViewModel.cs`, Zeilen 156–180), nicht aber die übrigen Storno-Voraussetzungen. Betroffen sind etwa eine bereits teilweise stornierte Buchungsgruppe oder eine Gruppe ohne kontoführende Bankbuchung; diese Fälle werden serverseitig explizit als ungültig erkannt (`PostingReversalService.cs`, Zeilen 358–370). Die Anwenderin klickt dennoch auf „Stornieren“, bestätigt sogar einen Dialog, der die Erstellung eines offenen Kontoauszugs zusagt, und erhält erst danach einen nicht lokalisierten Techniktext wie `Bad Request: Cannot reverse posting ...` bzw. `Bad Request: The posting group contains no bank posting ...` als Kartenfehler (`PostingsCardViewModel.cs`, Zeilen 249–253). Für eine nicht-technische Anwenderin ist das eine scheinbar aktive, aber wirkungslose Aktion mit widersprüchlicher und unverständlicher Rückmeldung.

  Empfehlung: Die vorhandene Validierung `Postings_ValidateReversalAsync` bereits beim Laden der Detailkarte auswerten. Bei negativem Ergebnis die Storno-Aktion deaktivieren und den Grund anhand des maschinell lesbaren `ErrorKinds` lokalisiert und in Alltagssprache erklären (z. B. „Diese Buchung kann nicht storniert werden, weil keine Kontobuchung als Abrechnungsgrundlage vorhanden ist.“). Mindestens müssen 400/409-Fehler der Storno-API auf verständliche deutsche/englische resx-Texte abgebildet werden, statt Server-ProblemDetails ungefiltert anzuzeigen.

### FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs (Ribbon-Aktion „Stornieren“)

- **Unerklärte Blockade** — Die Erklärungen für deaktivierte Storno-Zustände werden ausschließlich als `Tooltip` übergeben (`PostingsCardViewModel.cs`, Zeilen 161–180). Das Ribbon rendert diesen Text nur in das `title`-Attribut eines echten HTML-`disabled`-Buttons. In Chromium/Edge zeigen deaktivierte Buttons diesen nativen Tooltip beim Darüberfahren nicht; auf Touch-Geräten gibt es ohnehin keinen Hover, und per Tastatur ist ein deaktivierter Button nicht fokussierbar. Damit sehen gerade bei „Diese Buchung wurde bereits storniert.“ oder „Stornobuchungen können nicht storniert werden.“ viele Anwenderinnen nur eine abgeblendete Aktion ohne erkennbaren Grund. Die Detailkarte zeigt den Stornostatus zusätzlich nicht als sichtbares Feld an.

  Empfehlung: Den Grund nicht ausschließlich über `title` an einem deaktivierten Button vermitteln. Entweder einen kurzen sichtbaren Status-/Hinweistext in der Karte oder an der Aktion ergänzen (z. B. „Bereits storniert“ bzw. „Stornobuchung“), oder die Ribbon-Darstellung so umbauen, dass die Erklärung über einen hover- und fokussierbaren Wrapper bzw. ein Hilfesymbol mit `aria-describedby` zugänglich ist. Bei Letzterem muss die Aktion selbst weiterhin zuverlässig inert bleiben.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Ribbon-Aktion „Stornieren“ in der Posting-Detailansicht auslösen → Befund vorhanden (fachlich nicht stornierbare Buchungen bleiben scheinbar ausführbar und scheitern erst nach Bestätigung mit Techniktext)
- Bestätigungsdialog bei aktivierter Benutzeroption anzeigen und verstehen → unauffällig
- Stornierung im Dialog bestätigen → unauffällig für eine tatsächlich stornierbare Buchung; Befund vorhanden für nicht stornierbare Buchungen
- Stornierung über „Abbrechen“, Schließen oder Backdrop abbrechen → unauffällig (kein API-Aufruf erkennbar, Kartenansicht bleibt unverändert)
- Stornierung bei deaktivierter Benutzeroption ohne Dialog ausführen → unauffällig
- Nach erfolgreicher Stornierung die angezeigte Stornobuchung verwenden → unauffällig
- Kontoauszug-Aktion in der Stornobuchung auswählen → unauffällig (sichtbarer Ribbon-Eintrag „Kontoauszug“/„Statement draft“, verdrahtet mit der Kontoauszug-Karte)
- Kontoauszug-Aktion bei fehlendem oder ungültigem `statementDraft`-Parameter → unauffällig (Aktion entfällt wie vorgesehen)
- Grund einer deaktivierten Storno-Aktion erkennen → Befund vorhanden (Erklärung nur als nicht zuverlässig zugänglicher Tooltip)

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/ChangePassword.razor`
- `FinanceManager.Web/Components/Pages/Login.razor`
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/wwwroot/auth.js`
- `FinanceManager.Web/wwwroot/css/app.css`

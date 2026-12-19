# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs / FinanceManager.Web/Components/Pages/CardPage.razor (Posting-Detailkarte)

- **Unerklärte Blockade** — Der Kontoauszug-Link hängt ausschließlich am flüchtigen URL-Parameter `statementDraft` (`CardPage.razor` Zeilen 104 und 456–460). Unmittelbar nach der Stornierung ist er dadurch zwar erreichbar; dieselbe Stornobuchung verliert den aktiven Zugang aber, wenn sie später auf normalem Weg aus einer Buchungsliste, Suche oder einem Lesezeichen ohne diesen Parameter geöffnet wird. Die Anwenderin sieht dann weiterhin eine Schaltfläche „Kontoauszug“, diese ist jedoch ohne erkennbaren Grund deaktiviert (`PostingsCardViewModel.cs` Zeile 152), obwohl fachlich ein Kontoauszug zur Stornierung existieren kann. Damit ist der versprochene Folgeschritt vom bloßen Navigationsweg abhängig und nicht verlässlich auffindbar. Zudem wird die Schaltfläche auch auf völlig unbeteiligten Buchungen als deaktiviertes Element angezeigt, statt dort zu entfallen.

  Empfehlung: Die Zugehörigkeit zwischen Stornobuchung und Kontoauszug nicht nur als Navigationsparameter transportieren, sondern aus den Buchungsdaten bzw. einer serverseitig exposedten Referenz auflösen. Die Aktion sollte nur bei einer tatsächlich zugehörigen Stornobuchung angeboten werden. Existiert kein (mehr) verknüpfbarer offener Kontoauszug, sollte die Aktion entfallen oder — wenn sie aus Konsistenzgründen sichtbar bleibt — einen verständlichen, lokalisierten Grund als Tooltip/Hinweis nennen.

### FinanceManager.Web/Resources/Pages.de.resx / FinanceManager.Web/Resources/Pages.en.resx (Bestätigungsdialog)

- **Erreichbarkeit** — Der Bestätigungstext (`Pages.de.resx` Zeile 3073, `Pages.en.resx` Zeile 3073) ist für eine nicht-technische Anwenderin zu dicht und teilweise widersprüchlich wirksam: „zusammengehörige Buchungen desselben Vorgangs“, „Gegenbuchungen“ und „erneut kontiert“ setzen Buchhaltungs- bzw. Modellwissen voraus. Unmittelbar nach dem Satz, die Buchung könne im offenen Kontoauszug erneut gebucht werden, folgt „Dieser Vorgang kann nicht rückgängig gemacht werden“; ohne Erläuterung ist nicht klar, ob die Buchung nun wiederherstellbar ist oder nicht. Außerdem sagt der Dialog nicht, wie die Anwenderin nach dem Bestätigen zu diesem Kontoauszug gelangt. Sie kann daher zwar formal bestätigen, aber nicht sicher einschätzen, was gleich passiert und wo sie danach weiterarbeiten soll.

  Empfehlung: Den Text in kurze, alltagssprachliche Sätze oder Aufzählungen gliedern und die beiden Konsequenzen klar trennen: Die Stornierung selbst kann nicht widerrufen werden; die ursprüngliche Buchung kann aber im offenen Kontoauszug verworfen oder neu zugeordnet und erneut gebucht werden. Den nächsten Schritt explizit benennen, etwa: „Nach der Stornierung öffnen Sie den Kontoauszug über die Schaltfläche ‚Kontoauszug‘.“ Fachbegriffe wie „kontiert“ vermeiden oder durch „neu zuordnen“ ersetzen.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:
- Ribbon-Aktion „Stornieren“ in der Posting-Detailansicht öffnen → unauffällig
- Bestätigungsdialog lesen und Tragweite verstehen → Befund vorhanden
- Bestätigungsdialog abbrechen → unauffällig (kein Storno-Aufruf vor Bestätigung erkennbar)
- Bestätigungsdialog bestätigen und Stornierung ausführen → unauffällig im Happy Path
- Ausführung bei deaktivierten Bestätigungsdialogen → unauffällig (zentrale Service-Prüfung kann ohne Dialog durchlaufen)
- Kontoauszug-Link auf der unmittelbar angezeigten Stornobuchung verwenden → unauffällig im Happy Path
- Kontoauszug-Link beim erneuten direkten Öffnen derselben Stornobuchung oder ohne transportierte Referenz verwenden → Befund vorhanden

## Geprüfte Dateien

Liste aller geprüften UI-Dateien:
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`

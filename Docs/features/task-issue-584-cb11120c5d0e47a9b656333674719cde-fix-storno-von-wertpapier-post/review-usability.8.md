# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### PostingsCardViewModel.cs / CardPage.razor (Posting-Detailkarte)

- **Unerklärte Blockade** — Die Storno-Aktion „Stornieren" ist bei einer bereits stornierten Buchung (`IsReversed`) und bei einer Stornobuchung (`IsReversal`) dauerhaft deaktiviert, ohne dass irgendwo in der Oberfläche erklärt oder erkennbar ist, warum. Der Implementierungskommentar in `PostingsCardViewModel.cs` (Zeile ~158/160) behauptet, diese Zustände seien „self-evident from the card content" — das stimmt nicht: Die Kartenfelder (`BuildCardRecordsAsync`) enthalten keinerlei Storno-Status (nur Datum, Valuta, Betrag, Art, Empfänger, Betreff, Beschreibung, ggf. Informal/Sparplan-Subtype). Ein Laie, der eine bereits stornierte Buchung oder — besonders relevant — die Stornobuchung aufruft, auf die er nach der Stornierung automatisch navigiert wird, sieht eine ausgegraute Schaltfläche „Stornieren" ohne jede Begründung: kein Statusfeld, kein Tooltip, kein Hinweis. Die neu eingeführte Tooltip-Logik erklärt ausdrücklich nur die beiden temporären Zustände (Laden, Verarbeitung läuft) und lässt genau die dauerhaften, für den Anwender unverständlichen Zustände unerklärt.

  Empfehlung: Entweder den Storno-Status als sichtbares Kartenfeld ergänzen (z. B. „Storniert"/„Stornobuchung" als CardField, lokalisiert de/en) und/oder für die dauerhaft deaktivierte Aktion ebenfalls einen Tooltip setzen (z. B. „Diese Buchung wurde bereits storniert." / „Stornobuchungen können nicht storniert werden."), analog zu den neuen `Ribbon_Reverse_Tooltip_*`-Keys.

### PostingsCardViewModel.cs (Posting-Detailkarte, Lade-Fehlerzustand)

- **Unerklärte Blockade** — Schlägt das Laden der Buchung fehl (API-Fehler, nicht gefunden), bleibt `Posting` dauerhaft `null`; die Storno-Aktion ist dann dauerhaft deaktiviert und zeigt bei Berührung den Tooltip „Die Buchung wird noch geladen." — obwohl nichts mehr geladen wird und der Ladevorgang bereits fehlgeschlagen ist. Der Tooltip beschreibt in diesem Endzustand eine falsche Ursache; zwar wird eine Fehlermeldung über `SetError` angezeigt, die Erklärung am deaktivierten Element selbst ist aber irreführend.

  Empfehlung: Den Tooltip-Zustand „Loading" nur anzeigen, solange tatsächlich `Loading == true` ist (bzw. nach abgeschlossenem/fehlgeschlagenem Laden auf einen neutralen oder gar keinen Tooltip fallen, wenn ohnehin eine Fehlermeldung sichtbar ist).

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:

- Klick auf Ribbon-Aktion „Stornieren" bei aktivierten Bestätigungsdialogen → zentraler, lokalisierter Bestätigungsdialog über `IConfirmationService.ConfirmAsync` (de/en, verständlicher Kontoauszug-Hinweis inkl. Bedienhinweis auf die spätere „Kontoauszug"-Schaltfläche) → unauffällig
- Abbrechen im Dialog → kein API-Aufruf, Detailansicht unverändert (Rückkehr vor jeder Zustandsänderung, Guard wird im `finally` freigegeben) → unauffällig
- Bestätigen im Dialog → API-Aufruf, anschließend Navigation zur Stornobuchung mit `statementDraft`-URL-Parameter → unauffällig
- Deaktivierte Bestätigungsdialoge → `ConfirmAsync` läuft ohne Dialog durch (bestehender Service-Fallback, keine Browser-`confirm()`-Nutzung) → unauffällig
- Deaktivierung/Tooltip der Storno-Aktion während Laden (`Posting == null` → „Die Buchung wird noch geladen.") → grundsätzlich korrekt verdrahtet (`title`-Attribut wird in `Ribbon.razor` auch für deaktivierte Buttons gerendert), aber im Lade-**Fehler**zustand falsch — siehe Befund 2
- Deaktivierung/Tooltip der Storno-Aktion während laufender Verarbeitung (`_reverseInProgress`-Guard wird synchron vor dem Dialog gesetzt, sofortige Ribbon-Aktualisierung, keine Doppelklick-/Mehrfachauslösung möglich, Freigabe mit explizitem State-Refresh im `finally`) → unauffällig
- Deaktivierung bei bereits stornierter Buchung / Stornobuchung → wirksam, aber unerklärt — siehe Befund 1
- Kontoauszug-Link in der Stornobuchung: sichtbar als „Kontoauszug"-Aktion in der Gruppe `Ribbon_Group_Linked` (alle Gruppen ohne Registerwechsel gleichzeitig sichtbar), nur eingeblendet bei validiertem, nicht-leerem `statementDraft`-GUID-Parameter; Klick navigiert anwendungsrelativ zu `card/statement-drafts/{id}` mit Back-Target → unauffällig
- Fehlende/ungültige `statementDraft`-Parameter (fehlend, malformed, leere GUID) → Link entfällt ohne Fehler, wie gefordert → unauffällig
- Transiente Verfügbarkeit des Links nur unmittelbar nach der Storno-Navigation → bestätigter Scope-Ausschluss, nicht als Befund gewertet
- Dialog-Darstellung: `ConfirmationDialogHost` wurde aus dem `backdrop-filter`-Panel heraus verschoben, Dimmer/Schließen des modalen Dialogs dadurch nicht beschnitten → unauffällig

## Geprüfte Dateien

- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Shared/Ribbon.razor` (Tooltip-/Deaktivierungs-Rendering, Hidden-Filterung — Kontextprüfung)
- `FinanceManager.Web/ViewModels/Common/BaseViewModel.cs` (`RequestOpenLinkedCard` — Kontextprüfung)
- `FinanceManager.Web/ViewModels/Common/RibbonExtensions.cs` (Register→Gruppen-Flachlegung — Kontextprüfung)
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`

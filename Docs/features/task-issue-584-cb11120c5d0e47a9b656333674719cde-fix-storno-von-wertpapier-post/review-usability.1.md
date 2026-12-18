# Usability-Review

## Ergebnis

**Status:** Keine Befunde

## Befunde

Keine.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:

- **Klick auf die Ribbon-Aktion „Reverse" (Storno) in der Posting-Detailansicht** → unauffällig. Die Aktion ist in der Ribbon-Gruppe „Aktionen" sichtbar und verständlich beschriftet (`Ribbon_Reverse`, bestehender lokalisierter Text, Undo-Icon). Sie ist zudem bereits deaktiviert, wenn die Buchung bereits storniert ist oder selbst eine Storno-Buchung ist (`IsReversed`/`IsReversal`) — der Anwender kann die Aktion also nicht in einem Zustand auslösen, in dem sie nicht wirken kann.
- **Bestätigungsdialog erscheint vor der Stornierung (bei aktivierter Benutzeroption)** → unauffällig. `ReverseAsync()` ruft vor jedem API-Aufruf `IConfirmationService.ConfirmAsync` auf; der Dialog wird über den in `CardPage.razor` eingebundenen `ConfirmationDialogHost` modal angezeigt. Titel („Stornierung bestätigen" / „Confirm reversal") und Text sind in `Pages.de.resx`, `Pages.en.resx` und neutralem `Pages.resx` gepflegt. Der Nachrichtentext erklärt in Klartext die Konsequenz (Gegenbuchungen werden erzeugt, Originalbuchungen bleiben als storniert erhalten, Vorgang nicht rückgängig machbar) — kein technisches Vorwissen (Ids, Datenmodell) erforderlich.
- **Abbruch des Dialogs** → unauffällig. Drei eindeutige Abbruchwege (Schaltfläche „Abbrechen", Schließen-X, Klick auf den Dialog-Hintergrund) beenden die Aktion ohne API-Aufruf; der Detailzustand bleibt unverändert. Der initial fokussierte Button ist „Abbrechen" — sichere Voreinstellung bei einer destruktiven Aktion.
- **Bestätigung des Dialogs** → unauffällig. Erst nach „Bestätigen" erfolgt `Postings_ReverseAsync` und die bisherige Navigation zur erzeugten Storno-Buchung; währenddessen greift der vorhandene `Loading`-Zustand, Fehler werden als verständliche Meldung über `SetError` angezeigt statt in einer Sackgasse zu enden.
- **Deaktivierte Benutzeroption „Bestätigungsdialoge anzeigen"** → unauffällig. `ConfirmationService.ConfirmAsync` liefert ohne Dialog sofort `true`; der Ablauf ist identisch zum bisherigen Verhalten. Es wird kein Browser-`confirm()` und keine unumgängliche Abfrage verwendet.
- **Interne/technische Kennungen** → unauffällig. An keiner Stelle muss der Anwender eine Id, einen technischen Schlüssel oder Datenmodellwissen eingeben oder kennen; die Aktion bezieht sich auf die gerade geöffnete Buchung.

## Geprüfte Dateien

Liste aller geprüften UI-Dateien (Diff-Basis: `git diff 60e093e2`, gemäß Prüfauftrag nur Änderungen nach dem Planungscommit):

- `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`

Kontextuell geprüft (unveränderte, wiederverwendete Oberflächenbestandteile des Bestätigungsmechanismus):

- `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`
- `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor`
- `FinanceManager.Web/Services/ConfirmationService.cs`
- `FinanceManager.Web/Components/Pages/CardPage.razor` (Einbindung des Dialog-Hosts)

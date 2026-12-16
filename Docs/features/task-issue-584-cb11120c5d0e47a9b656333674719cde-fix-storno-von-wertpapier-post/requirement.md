# Übersetzte Anforderung: Bestätigungsdialog für die Stornierung einer Buchung

## Anforderungstyp

`Fehlerbericht`

- **Beobachtetes Fehlverhalten:** In der Posting-Detailkarte (`PostingsCardViewModel`) löst die Ribbon-Aktion „Reverse"/Storno die Stornierung sofort und ohne Rückfrage aus: `ReverseAsync()` ruft direkt `IApiClient.Postings_ReverseAsync(Id)` auf. Obwohl die Stornierung eine Aktion mit Löschcharakter ist (die ursprüngliche Buchung wird storniert/markiert und ein oder mehrere Storno-Buchungen erzeugt), erscheint kein Bestätigungsdialog — auch dann nicht, wenn die globale Benutzeroption „Bestätigungsdialoge anzeigen" (`Settings_ShowConfirmations_Label`) aktiviert ist.
- **Erwartetes Verhalten:** Vor Ausführung der Stornierung erscheint zentral über `IConfirmationService.ConfirmAsync` ein lokalisierter Bestätigungsdialog. Bestätigt der Benutzer, wird der API-Aufruf ausgeführt; bricht er ab, geschieht nichts (kein API-Aufruf, keine Zustandsänderung). Bei deaktivierter Benutzeroption läuft die Aktion ohne Dialog durch (`ConfirmAsync` liefert sofort `true`) — es darf weder ein fester Browser-`confirm()` noch eine unumgängliche Abfrage verwendet werden.

## Fachliche Zusammenfassung

Die Storno-Aktion in der Posting-UI wird an den zentralen Bestätigungsmechanismus `IConfirmationService` angebunden, analog zum bestehenden Präzedenzfall des regelgebundenen Kontotypwechsels (`BankAccountCardViewModel.SavePendingAsync`). Ergänzend wird eine dauerhafte Projektregel in `AGENT.md` verankert, die für alle Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter die zentrale Bestätigung über `IConfirmationService` verbindlich macht. Dialogtexte werden in den resx-Ressourcen für Deutsch und Englisch gepflegt; Unit-, Komponenten- und E2E-Tests sichern Abbrechen- und Bestätigen-Pfade ab.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine einzelne Stornierung einer bestehenden Buchung (`Posting`), ausgelöst aus der Posting-Detailkarte. Nicht Teil der Einheit: sonstige Storno-Einstiegspunkte außerhalb der Posting-UI (MCP-Tool `fm_posting_reverse`, API-Endpunkt `PostingsController`) — diese haben eigene Freigabemechanismen bzw. sind keine UI-Aktionen.
- **Auslösende Ereignisse:** Nutzeraktion — Klick auf die Ribbon-Aktion „Reverse" (Storno) in der Posting-Detailansicht.
- **Erwartete Wirkung:**
  - Bei aktivierten Bestätigungsdialogen: modaler Bestätigungsdialog mit lokalisiertem Titel und Text; erst nach Bestätigung erfolgt die Stornierung und die bisherige Navigation zur erzeugten Storno-Buchung (`CreatedReversalIds`).
  - Bei Abbruch: keine Stornierung, kein API-Aufruf, die Detailansicht bleibt unverändert.
  - Bei deaktivierten Bestätigungsdialogen: sofortige Ausführung ohne Dialog — identisch zum heutigen Ablauf.
- **Umgang mit fehlenden Objekten:** Die Benutzereinstellung „Bestätigungsdialoge anzeigen" existiert bereits (`ShowConfirmations` im Benutzerprofil, gelesen und gecacht durch `ConfirmationService`); fehlt sie oder ist sie nicht lesbar, gilt der bestehende Fallback des `ConfirmationService` (Bestätigung aktiviert). Es ist nichts neu zu erzeugen — die Option wird wiederverwendet.
- **Scope-Ausschlüsse:**
  - Keine Umstellung anderer destruktiver Aktionen (Löschen, Archivieren, Massenverarbeitung) in diesem Task — die neue Projektregel gilt verbindlich für künftige Implementierungen; eine Bestandsaufnahme/Nachrüstung weiterer Aktionen ist nicht Teil dieses Vorhabens.
  - Keine serverseitige Bestätigungspflicht (kein Confirm-Flag am API-Endpunkt wie beim Kontotypwechsel): Die Anforderung verlangt ausschließlich die UI-seitige Bestätigung über `IConfirmationService`.
  - Keine Änderung am Storno-Prozess selbst (Fachlogik `PostingReversalService`, erzeugte Storno-Buchungen, Navigation).

## Betroffene Klassen und Komponenten

- **Projektregeln / Dokumentation:**
  - `AGENT.md` — neue dauerhafte Regel: Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter müssen vor Ausführung zentral über `IConfirmationService` bestätigt werden; direkte API-Aufrufe solcher Aktionen aus der UI ohne diese Prüfung sind unzulässig.
- **UI / ViewModels:**
  - `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` — `ReverseAsync()` (Zeilen ~196–235) und die Ribbon-Aktion `Reverse` (Zeilen ~146–151): Einbau der `IConfirmationService.ConfirmAsync`-Prüfung vor `Postings_ReverseAsync`.
- **Interfaces / Services (bestehend, Wiederverwendung):**
  - `IConfirmationService` / `ConfirmationService` (`FinanceManager.Web/Services/`) — unverändert wiederverwendet inkl. `ConfirmationRequest`, `ConfirmationSeverity` und `MessageArgs`.
  - `ConfirmationDialogHost.razor` / `ConfirmDialog.razor` — bestehender Dialog-Host, keine Änderung erwartet.
- **Ressourcen:**
  - `FinanceManager.Web/Resources/Pages.de.resx`, `Pages.en.resx` (und ggf. neutrales `Pages.resx`) — neue Keys nach bestehender Konvention `Confirmation_*` (Präzedenz: `Confirmation_Delete_Title`, `Confirmation_Delete_Message`).
- **Tests:**
  - `FinanceManager.Tests/ViewModels/` — neue/erweiterte ViewModel-Tests für `PostingsCardViewModel`: Abbrechen → kein API-Aufruf; Bestätigen → API-Aufruf und Navigation; deaktivierte Dialoge → sofortige Ausführung (Präzedenz: `AccountDetailViewModelTests`, `SavingsPlanCardLinkTests` mit `IConfirmationService`-Mocks).
  - `FinanceManager.Tests/Components/` — ggf. bUnit-Komponententest des Dialogpfads (Präzedenz: `ConfirmDialogTests`, `ConfirmationDialogHostTests`).
  - `FinanceManager.Tests.E2E/` — E2E-Absicherung der Storno-Aktion mit Bestätigungsdialog (Bestätigen- und Abbrechen-Pfad).

## Implementierungsansatz

- `ReverseAsync()` in `PostingsCardViewModel` ruft vor dem API-Call `IConfirmationService.ConfirmAsync` mit einer `ConfirmationRequest` auf (Titel-/Message-Resource-Keys für die Storno-Bestätigung, voraussichtlich `ConfirmationSeverity.Warning` — Annahme, orientiert am Kontotypwechsel-Präzedenzfall). Liefert `ConfirmAsync` `false` (Abbruch), endet die Methode ohne API-Aufruf; der bestehende `Loading`-/Fehlerbehandlungs-Ablauf bleibt unverändert.
- Der Zugriff auf `IConfirmationService` erfolgt über denselben Mechanismus wie in anderen ViewModels (vgl. `ViewModelBase`/`BaseViewModel`, die den Service bereits bereitstellen, z. B. `SavingsPlanCardViewModel`).
- Neue resx-Keys in Deutsch und Englisch, z. B. `Confirmation_ReversePosting_Title` / `Confirmation_ReversePosting_Message` (konkrete Benennung nach bestehender `Confirmation_*`-Konvention); keine hartkodierten Strings.
- `AGENT.md` erhält im Abschnitt „Weitere projektspezifische Regeln" (oder als eigener Abschnitt) die neue Bestätigungsregel — Formulierung so, dass sie für alle künftigen irreversiblen/hochwirksamen UI-Aktionen gilt.
- Abhängigkeiten: keine neuen Services, keine Datenmodell-, keine API- oder Migrationsänderungen; kein Backup-Bezug, da keine persistierten Felder entstehen.

## Konfiguration

Bestehende benutzerspezifische Option „Bestätigungsdialoge anzeigen" (`ShowConfirmations` im Benutzerprofil, `Settings_ShowConfirmations_Label`) wird respektiert und wiederverwendet — keine neue Konfiguration. Der `ConfirmationService` liest die Option lazy über die API und cached sie pro Scope; deaktivierte Dialoge führen zur sofortigen Ausführung ohne Abfrage.

## Offene Fragen

- Keine. Die Anforderung ist eindeutig; die Dialogtexte selbst werden im Rahmen der Umsetzung formuliert (de/en) und folgen dem Stil der bestehenden `Confirmation_*`-Texte.

# Übersetzte Anforderung: Bestätigungsdialog für die Stornierung einer Buchung mit Kontoauszug-Hinweis

## Anforderungstyp

`Fehlerbericht`

- **Beobachtetes Fehlverhalten:** In der Posting-Detailkarte (`PostingsCardViewModel`) löst die Ribbon-Aktion „Reverse"/Storno die Stornierung sofort und ohne Rückfrage aus: `ReverseAsync()` ruft direkt `IApiClient.Postings_ReverseAsync(Id)` auf. Obwohl die Stornierung eine Aktion mit Löschcharakter ist (die ursprüngliche Buchung wird storniert/markiert und ein oder mehrere Storno-Buchungen erzeugt), erscheint kein Bestätigungsdialog — auch dann nicht, wenn die globale Benutzeroption „Bestätigungsdialoge anzeigen" (`Settings_ShowConfirmations_Label`) aktiviert ist. Zusätzlich ist der Benutzer nach der Stornierung nicht darüber informiert, dass die Originalbuchung in einen offenen Kontoauszug (`StatementDraft`) überführt wird, und hat keinen direkten Weg von der angezeigten Stornobuchung zu diesem Kontoauszug.
- **Erwartetes Verhalten:** Vor Ausführung der Stornierung erscheint zentral über `IConfirmationService.ConfirmAsync` ein lokalisierter Bestätigungsdialog, dessen Erklärungstext verständlich darauf hinweist, dass für die Originalbuchung ein offener Kontoauszug erstellt wird, in dem diese verworfen oder erneut kontiert und gebucht werden kann. Bestätigt der Benutzer, wird der API-Aufruf ausgeführt; bricht er ab, geschieht nichts (kein API-Aufruf, keine Zustandsänderung). Bei deaktivierter Benutzeroption läuft die Aktion ohne Dialog durch (`ConfirmAsync` liefert sofort `true`) — es darf weder ein fester Browser-`confirm()` noch eine unumgängliche Abfrage verwendet werden. In der nach der Stornierung angezeigten Stornobuchung wird ein Link zum zugehörigen Kontoauszug (`StatementDraft`) angeboten, über den der Benutzer direkt dorthin navigieren kann.

## Fachliche Zusammenfassung

Die Storno-Aktion in der Posting-UI wird an den zentralen Bestätigungsmechanismus `IConfirmationService` angebunden, analog zum bestehenden Präzedenzfall des regelgebundenen Kontotypwechsels (`BankAccountCardViewModel.SavePendingAsync`). Der Dialogtext erklärt verständlich (de/en), dass die Stornierung einen offenen Kontoauszug (`StatementDraft`) für die Originalbuchung erzeugt, in dem diese verworfen oder erneut kontiert und gebucht werden kann. Nach erfolgter Stornierung bietet die angezeigte Stornobuchung einen Link zu diesem Kontoauszug. Ergänzend wird eine dauerhafte Projektregel in `AGENT.md` verankert, die für alle Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter die zentrale Bestätigung über `IConfirmationService` verbindlich macht. Als Review-Nacharbeiten werden die Verständlichkeit der Dialogtexte verbessert und doppelte E2E-Stabilitätslogik (z. B. wiederholte Warte-/Retry-Hilfen) in eine zentrale E2E-Hilfskomponente ausgelagert. Unit-, Komponenten- und E2E-Tests sichern Abbrechen- und Bestätigen-Pfade sowie den Kontoauszug-Link ab.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine einzelne Stornierung einer bestehenden Buchung (`Posting`), ausgelöst aus der Posting-Detailkarte, inklusive der unmittelbar sichtbaren Folgeinformationen für den Benutzer (Hinweis auf den entstehenden offenen Kontoauszug im Dialog, Link zum Kontoauszug in der Stornobuchung). Nicht Teil der Einheit: sonstige Storno-Einstiegspunkte außerhalb der Posting-UI (MCP-Tool `fm_posting_reverse`, API-Endpunkt `PostingsController`) — diese haben eigene Freigabemechanismen bzw. sind keine UI-Aktionen.
- **Auslösende Ereignisse:** Nutzeraktion — Klick auf die Ribbon-Aktion „Reverse" (Storno) in der Posting-Detailansicht; ergänzend Nutzeraktion — Klick auf den Kontoauszug-Link in der Stornobuchung.
- **Erwartete Wirkung:**
  - Bei aktivierten Bestätigungsdialogen: modaler Bestätigungsdialog mit lokalisiertem Titel und verständlichem Erklärungstext, der den Hinweis enthält, dass ein offener Kontoauszug für die Originalbuchung erstellt wird und diese dort verworfen oder erneut kontiert und gebucht werden kann; erst nach Bestätigung erfolgt die Stornierung und die bisherige Navigation zur erzeugten Storno-Buchung (`CreatedReversalIds`).
  - Bei Abbruch: keine Stornierung, kein API-Aufruf, die Detailansicht bleibt unverändert.
  - Bei deaktivierten Bestätigungsdialogen: sofortige Ausführung ohne Dialog — identisch zum heutigen Ablauf.
  - In der Detailansicht der Stornobuchung ist ein Link zum zugehörigen Kontoauszug (`StatementDraft`) sichtbar; der Klick navigiert zur Kontoauszug-Ansicht, in der die Originalbuchung verworfen oder erneut kontiert und gebucht werden kann.
  - Die E2E-Tests nutzen zentrale, wiederverwendbare Stabilitäts-Hilfen statt duplizierter lokaler Warte-/Retry-Logik.
- **Umgang mit fehlenden Objekten:** Die Benutzereinstellung „Bestätigungsdialoge anzeigen" existiert bereits (`ShowConfirmations` im Benutzerprofil, gelesen und gecacht durch `ConfirmationService`); fehlt sie oder ist sie nicht lesbar, gilt der bestehende Fallback des `ConfirmationService` (Bestätigung aktiviert). Der offene Kontoauszug (`StatementDraft`) wird serverseitig durch den bestehenden Storno-Prozess erzeugt bzw. wiederverwendet — die UI erzeugt ihn nicht selbst; existiert für eine Stornobuchung kein verknüpfbarer Kontoauszug (z. B. Sonderfälle ohne Konto), entfällt der Link statt einen Fehler zu erzeugen. Es ist keine neue Konfiguration zu erzeugen — die Option wird wiederverwendet.
- **Scope-Ausschlüsse:**
  - Keine Umstellung anderer destruktiver Aktionen (Löschen, Archivieren, Massenverarbeitung) in diesem Task — die neue Projektregel gilt verbindlich für künftige Implementierungen; eine Bestandsaufnahme/Nachrüstung weiterer Aktionen ist nicht Teil dieses Vorhabens.
  - Keine serverseitige Bestätigungspflicht (kein Confirm-Flag am API-Endpunkt wie beim Kontotypwechsel): Die Anforderung verlangt ausschließlich die UI-seitige Bestätigung über `IConfirmationService`.
  - Keine Änderung am Storno-Prozess selbst (Fachlogik `PostingReversalService`, Erzeugung des offenen Kontoauszugs, erzeugte Storno-Buchungen, Navigation) — der Kontoauszug-Bezug wird nur in Dialogtext und Link sichtbar gemacht, nicht fachlich verändert.
  - Die Zentralisierung der E2E-Stabilitätslogik beschränkt sich auf die im Zuge dieses Tasks dupliziert entstandenen Hilfen; eine projektweite Migration aller bestehenden E2E-Tests ist nicht Teil des Vorhabens.

## Betroffene Klassen und Komponenten

- **Projektregeln / Dokumentation:**
  - `AGENT.md` — neue dauerhafte Regel: Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter müssen vor Ausführung zentral über `IConfirmationService` bestätigt werden; direkte API-Aufrufe solcher Aktionen aus der UI ohne diese Prüfung sind unzulässig.
- **UI / ViewModels:**
  - `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` — `ReverseAsync()` (Zeilen ~196–235) und die Ribbon-Aktion `Reverse` (Zeilen ~146–151): Einbau der `IConfirmationService.ConfirmAsync`-Prüfung vor `Postings_ReverseAsync`; Ergänzung des Kontoauszug-Links in der Stornobuchungs-Detailansicht (Auflösung der `StatementDraft`-Referenz aus dem Storno-Ergebnis bzw. den Buchungsdaten).
  - Posting-Detail-Razor-Komponente(n) — Darstellung des Kontoauszug-Links als verknüpfte Information (Gruppe `Ribbon_Group_Linked` bzw. Karten-Link, je nach bestehender UI-Konvention); Linkziel anwendungsrelativ, nicht root-absolut (Projektregel, Guard-Test `RazorRootAbsolutePathTests`).
- **Interfaces / Services (bestehend, Wiederverwendung):**
  - `IConfirmationService` / `ConfirmationService` (`FinanceManager.Web/Services/`) — unverändert wiederverwendet inkl. `ConfirmationRequest`, `ConfirmationSeverity` und `MessageArgs`.
  - `ConfirmationDialogHost.razor` / `ConfirmDialog.razor` — bestehender Dialog-Host, keine Änderung erwartet.
  - `IPostingReversalService` / Storno-API — unverändert; lediglich die vom Storno erzeugte bzw. referenzierte `StatementDraft`-Zuordnung wird für den Link ausgewertet (Annahme: die Zuordnung ist über das Storno-Ergebnis oder die Buchung abrufbar — zu verifizieren bei der Umsetzung).
- **Ressourcen:**
  - `FinanceManager.Web/Resources/Pages.de.resx`, `Pages.en.resx` (und ggf. neutrales `Pages.resx`) — neue Keys nach bestehender Konvention `Confirmation_*` (Präzedenz: `Confirmation_Delete_Title`, `Confirmation_Delete_Message`); der Message-Text enthält den verständlichen Hinweis auf den offenen Kontoauszug (verwerfen oder erneut kontieren und buchen). Weitere Keys für den Kontoauszug-Link bzw. dessen Beschriftung.
- **E2E-Infrastruktur:**
  - `FinanceManager.Tests.E2E/` — zentrale Auslagerung der duplizierten Stabilitätslogik (Warte-/Retry-Hilfen) in eine gemeinsame Hilfsklasse bzw. Erweiterung der bestehenden E2E-Testbasis; die betroffenen Tests verwenden die zentrale Implementierung.
- **Tests:**
  - `FinanceManager.Tests/ViewModels/` — neue/erweiterte ViewModel-Tests für `PostingsCardViewModel`: Abbrechen → kein API-Aufruf; Bestätigen → API-Aufruf und Navigation; deaktivierte Dialoge → sofortige Ausführung; Kontoauszug-Link wird korrekt aufgelöst bzw. entfällt ohne Zuordnung (Präzedenz: `AccountDetailViewModelTests`, `SavingsPlanCardLinkTests` mit `IConfirmationService`-Mocks).
  - `FinanceManager.Tests/Components/` — ggf. bUnit-Komponententest des Dialogpfads und der Link-Darstellung (Präzedenz: `ConfirmDialogTests`, `ConfirmationDialogHostTests`).
  - `FinanceManager.Tests.E2E/` — E2E-Absicherung der Storno-Aktion mit Bestätigungsdialog (Bestätigen- und Abbrechen-Pfad) sowie des Kontoauszug-Links, auf Basis der zentralen Stabilitäts-Hilfen.

## Implementierungsansatz

- `ReverseAsync()` in `PostingsCardViewModel` ruft vor dem API-Call `IConfirmationService.ConfirmAsync` mit einer `ConfirmationRequest` auf (Titel-/Message-Resource-Keys für die Storno-Bestätigung, voraussichtlich `ConfirmationSeverity.Warning` — Annahme, orientiert am Kontotypwechsel-Präzedenzfall). Liefert `ConfirmAsync` `false` (Abbruch), endet die Methode ohne API-Aufruf; der bestehende `Loading`-/Fehlerbehandlungs-Ablauf bleibt unverändert.
- Der Dialogtext wird so formuliert, dass er ohne Fachjargon verständlich ist und explizit benennt, dass die Originalbuchung in einen offenen Kontoauszug überführt wird, wo sie verworfen oder erneut kontiert und gebucht werden kann (Review-Nacharbeit „Dialogtext-Verständlichkeit").
- Für den Kontoauszug-Link wird die `StatementDraft`-Zuordnung der stornierten Originalbuchung ausgewertet (Annahme: über die Storno-Antwort `CreatedReversalIds`/Buchungsdaten oder eine bestehende Entitätsreferenz ermittelbar); der Link navigiert anwendungsrelativ zur Kontoauszug-Ansicht und wird nur angezeigt, wenn eine Zuordnung existiert.
- Der Zugriff auf `IConfirmationService` erfolgt über denselben Mechanismus wie in anderen ViewModels (vgl. `ViewModelBase`/`BaseViewModel`, die den Service bereits bereitstellen, z. B. `SavingsPlanCardViewModel`).
- Neue resx-Keys in Deutsch und Englisch, z. B. `Confirmation_ReversePosting_Title` / `Confirmation_ReversePosting_Message` (konkrete Benennung nach bestehender `Confirmation_*`-Konvention); keine hartkodierten Strings.
- Die duplizierte E2E-Stabilitätslogik wird in eine zentrale Hilfsklasse der E2E-Testinfrastruktur ausgelagert und von den betroffenen Tests gemeinsam genutzt.
- `AGENT.md` erhält im Abschnitt „Weitere projektspezifische Regeln" (oder als eigener Abschnitt) die neue Bestätigungsregel — Formulierung so, dass sie für alle künftigen irreversiblen/hochwirksamen UI-Aktionen gilt.
- Abhängigkeiten: keine neuen Services, keine Datenmodell-, keine API- oder Migrationsänderungen; kein Backup-Bezug, da keine persistierten Felder entstehen.

## Konfiguration

Bestehende benutzerspezifische Option „Bestätigungsdialoge anzeigen" (`ShowConfirmations` im Benutzerprofil, `Settings_ShowConfirmations_Label`) wird respektiert und wiederverwendet — keine neue Konfiguration. Der `ConfirmationService` liest die Option lazy über die API und cached sie pro Scope; deaktivierte Dialoge führen zur sofortigen Ausführung ohne Abfrage.

## Offene Fragen

- Keine. Die Anforderung ist eindeutig; die konkrete Herleitung der `StatementDraft`-Zuordnung für den Link wird bei der Umsetzung anhand des bestehenden Storno-Ergebnisses verifiziert. Die Dialogtexte selbst werden im Rahmen der Umsetzung formuliert (de/en) und folgen dem Stil der bestehenden `Confirmation_*`-Texte.

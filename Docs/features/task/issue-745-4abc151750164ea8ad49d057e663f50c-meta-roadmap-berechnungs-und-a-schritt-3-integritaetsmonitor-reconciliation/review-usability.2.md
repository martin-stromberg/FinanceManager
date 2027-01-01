# Usability-Review

Zweite Bewertung nach der ersten Korrekturiteration. Die erste Bewertung liegt archiviert als `review-usability.1.md` und wurde nur als Regressionscheckliste herangezogen; alle Befunde wurden am aktuellen uncommitteten Stand eigenständig nachgeprüft.

## unbewiesen

- **Visuelle Desktop-Lesbarkeit der korrigierten Protokolltabelle:** Die vorhandenen Browser-Vollbilder unter `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/` stammen vom 2026-12-29 11:58. Die maßgeblichen UI-Dateien wurden danach geändert (u. a. `AccountReconciliationListViewModel.cs` 13:15, `AccountReconciliationEntryContext.razor` 13:19, `HomeNotifications.razor` 13:22, `BackgroundTaskStatusPanel.razor` 13:23, `app.GenericPages.css` 13:24). Diese Screenshots passen damit nicht mehr zum aktuellen UI-Stand und sind als Nachweis **unbewiesen**; sie wurden in dieser Bewertung nicht verwendet. Die Befundschließung beruht auf der strukturellen Prüfung des Codes: sieben Spalten statt elf, alle Breiten aus dem registrierten Tokenbestand (`FmWidthTokens.cs`), Summe exakt 100 % — eine erneute gerenderte Bildschirmaufnahme steht noch aus.
- **Eigene Live-Bedienung (Klickstrecke) in dieser Review-Sitzung:** nicht durchgeführt. Als Mindestnachweis der Erreichbarkeit wurde `dotnet build FinanceManager.Web/FinanceManager.Web.csproj` am 2026-12-29 ausgeführt: erfolgreich, 0 Fehler, 47 Warnungen. Eine laufende Anwendung mit echten Browserflüssen wurde nicht erneut geprüft.
- **Helles Farbschema, großer Kontenbestand oberhalb einer Listenseite, Lauf ohne Konten:** weiterhin ohne aktuelle Bildschirmnachweise; die alten Screenshots sind wie oben unbewiesen.
- **Serverseitige Durchsetzung des Abbruchschutzes:** Aus Endanwendersicht ist die Steuerung in der Oberfläche nicht mehr erreichbar (ausreichend für dieses Review); ob die API den Abbruch zusätzlich serverseitig verweigert, wurde nicht geprüft und ist für die Bedienbarkeit nicht erforderlich.

## kaputt

Keine.

## unbekannt

- Ob sehr lange reale Kontonamen in der 22-%-Kontospalte auf schmalen Desktop-Fenstern noch ausreichend unterscheidbar sind, ist ohne neue gerenderte Bilder unbekannt; die feste Tabellenstruktur mit Ellipsen bleibt grundsätzlich bestehen, die Kontospalte ist aber jetzt die breiteste der Tabelle und die Detailseite zeigt den Kontonamen vollständig im Kopfbereich.
- Der Quellenwert „Unterbrochene Wiederherstellung" (31 Zeichen) kann in der 12-%-Quellenspalte verkürzt werden; das führende Wort „Unterbrochene" bleibt erwartbar lesbar, und der Zustand wird zusätzlich als vollständig ausgeschriebene Warnung in Benachrichtigung und Zusammenfassung erklärt. Ob die verbleibende Verkürzung in der Praxis stört, ist unbekannt.
- Die Integritätsbenachrichtigung enthält weiterhin die Zusatzzeile „Zusätzlich abweichende Periodenwerte: {n}" — bei einem reinen Saldo-Befund mit dem Wert 0. Der Begriff „Periodenwerte" ist für eine Endanwenderin ohne Erklärung im Benachrichtigungstext selbst Fachwort; die Kernbotschaft (Saldo weicht um X von der Buchungssumme ab, keine Daten geändert, Konto öffnen) ist jedoch jetzt vollständig in Klartext vorhanden, und der Integritätshinweis auf der Kontokarte erklärt den Begriff im Kontext. Ob diese Zusatzzeile Anwender irritiert, ist unbekannt — als Restrisiko benannt, nicht als Befund gewertet.

## Ergebnis

**Status:** Keine Befunde

Die Bewertung erfolgte erneut aus Sicht einer nicht-technischen Endanwenderin, ausschließlich auf Basis der Anforderung und des aktuell gebauten UI-/Benachrichtigungsflusses. Alle acht Befunde der ersten Bewertung sind im aktuellen Stand geschlossen (Nachweis je Befund im Abschnitt „Regressionsprüfung"). Die zentralen Aufgaben der Anforderung — Abschluss-/Fehlerbenachrichtigung verstehen, zum Protokoll gelangen, Protokoll je Konto mit altem/neuem Wert und Differenz nachlesen, Sonderzustände einordnen, nächsten Schritt ableiten, Integritäts-Frühwarnung verstehen und weiterverfolgen — sind jetzt über sichtbare, verständlich beschriftete und verdrahtete Bedienelemente ohne Datenmodell-Vorwissen erreichbar. Neue Befunde wurden nicht festgestellt. Verbleibende unbewiesene Nachweislücken (gerenderte Bilder des neuen Stands) sind oben ausgewiesen und betreffen die Beweislage, nicht eine erkannte Bedienbarriere.

## Umgebungssnapshot der Bewertung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| U2 | HEAD `b582e46788c16b3da3aa69042c4ba895590288f6` plus uncommitteter Arbeitsstand dieses Branches nach der ersten Korrekturiteration (UI-Dateien zuletzt 2026-12-29 13:15–13:24 geändert) | Entwicklungsmaschine laut lokaler Umgebungsbeschreibung; statische UI-/Ressourcenprüfung plus erfolgreicher Projektbuild (`dotnet build FinanceManager.Web`, 0 Fehler); keine neue Serverausführung und keine neue Browseraufnahme in dieser Review-Sitzung | Debug-Build; de- und en-Ressourcen gepaart geprüft | keine für diese reine UI-Auswertung | keine neuen; synthetische Bestände der E2E-Fixtures nur aus dem ersten Durchlauf bekannt | normaler Kontobesitzer | keine Produktivkalenderzeit, kein Produktivbestand | Beschreibungsrevision r2, gelesen und gegen bekannte Tatsachen geprüft am 2026-12-29 |

## Regressionsprüfung der acht Befunde aus `review-usability.1.md`

1. **Desktop-Lesbarkeit der Protokollübersicht — geschlossen.** Die Tabelle hat jetzt nur noch sieben Spalten (Konto, Quelle, alter/neuer Saldo, Differenz, Status, Erfassungszeitpunkt; `AccountReconciliationListViewModel.cs:106-115`), deren Breiten (22/12/14/14/14/10/14 %) sich auf exakt 100 % summieren und sämtlich im registrierten Tokenbestand vorhanden sind (`FmWidthTokens.cs:17-41`). Die Aggregatzähler sind in den Kontokontext der Detailseite und in die mehrzeilige mobile Kartenansicht verlagert (`AccountReconciliationListViewModel.cs:136-174`). Die gerenderte Endkontrolle per neuem Screenshot steht aus (siehe unbewiesen), der strukturelle Defekt (elf Spalten, 104 %, ungültiges 16-%-Token) ist beseitigt.
2. **Kontokontext auf der Detailseite — geschlossen.** Die Detailansicht lädt jetzt den zugehörigen Protokollsatz (`AccountReconciliationAggregateListViewModel.cs:56-63`) und blendet davor die neue Komponente `AccountReconciliationEntryContext.razor` ein, die Kontoname, Laufstatus, Quelle, alten/neuen Saldo, Differenz und alle vier Abweichungszähler nennt sowie in Klartext erklärt, warum die Periodenwerte relevant sind (`Pages.de.resx`, `Reconciliation_EntryContext_Intro`).
3. **Muted-Styling der Beweiszeilen — geschlossen.** Keine Zelle der Protokoll- oder Periodenlisten wird mehr als `Muted` markiert; Zeilen mit unleserlichen bzw. nicht berechenbaren Werten erhalten stattdessen die Klasse `evidence-row` (`AccountReconciliationListViewModel.cs:131-175`, `AccountReconciliationAggregateListViewModel.cs:144-183`), die mit voller Deckkraft und Warntönung hervorhebt statt abdunkelt (`app.GenericPages.css:229-248`). Die einzig verbliebene `Muted`-Verwendung ist die leere Platzhalterzeile ohne Beweischarakter.
4. **Verständliche Sonderzustände — geschlossen.** Für „nicht lesbar" und „nicht abgleichbar" gibt es jetzt ausformulierte Klartext-Erklärungen mit Ursache, Folge (Konto unverändert, keine Daten verloren) und nächstem Schritt (Daten sichern, Support mit Protokoll kontaktieren) — sowohl in der Zusammenfassung (`AccountReconciliationSummary.razor:65-98`) als auch im Detailkopf (`AccountReconciliationEntryContext.razor:61-68`; Texte `Reconciliation_Explanation_Unreadable`/`_NotComputable`, de + en). Der Rohwert wird jetzt als „gespeicherter Wert" eingeordnet (`Reconciliation_Value_UnreadableWithRaw`). Der technische Fehlercode steht nicht mehr allein, sondern als Support-Referenz in einem vollständigen Erklärsatz mit Fortsetzungsaussage (`Reconciliation_Summary_LastError`). Die Benachrichtigung sagt bei ungelösten Konten jetzt ausdrücklich, dass diese Konten nicht verändert wurden und verweist auf Ursache und nächsten Schritt im Protokoll (`Reconciliation_UnresolvedPart`).
5. **Wiederherstellungspfad — geschlossen.** Benachrichtigung und Protokoll benennen die unterbrochene Wiederherstellung jetzt als handlungsbedürftige Warnung mit konkreter Handlungsanweisung: Konten prüfen und Wiederherstellung in den Einstellungen im Abschnitt „Sicherung" wiederholen (`Reconciliation_InterruptedRestorePart`, `Reconciliation_Summary_InterruptedRestore`).
6. **Integritätswarnung/Ziel — geschlossen.** Die Meldung erklärt jetzt in Klartext, wogegen der Saldo abweicht („unterscheidet sich um {1} von der Summe der Buchungen dieses Kontos"), dass keine Daten geändert wurden und was zu tun ist (`AccountIntegrity_Finding_Message`/`_UnreadableMessage`). Die Öffnen-Aktion führt zur Kontokarte mit Integritäts-Kontextflag (`HomeNotifications.razor:208-226`), wo die neue Komponente `AccountIntegrityHint.razor` den Befund erneut erklärt und eine beschriftete Aktion „Buchungen des Kontos prüfen" auf die Buchungsliste des Kontos anbietet (`CardPage.razor:45-48`, `AccountIntegrityHint.razor:28-31`). Die Sackgasse ist beseitigt.
7. **Beschriftete Öffnen-Aktion/Metadaten — geschlossen.** Die Öffnen-Schaltfläche trägt jetzt sichtbaren, zielspezifischen Text („Abgleichsprotokoll öffnen", „Konto prüfen", „Wertpapier öffnen", „Einstellungen öffnen") plus `aria-label` (`HomeNotifications.razor:33-43`, `107-118`; Texte in `HomeNotifications.de/en.resx`). Die Komponente nutzt jetzt ihren eigenen Localizer (`HomeNotifications.razor:5`), und die Metadatenzeile zeigt für Systemmeldungen „Gemeldet am" statt des Rohschlüssels `ScheduledOn` (`HomeNotifications.razor:25-32`).
8. **Schutz des Pflicht-Hintergrundlaufs — geschlossen.** Für `BackgroundTaskType.AccountReconciliation` werden Abbrechen- und Entfernen-Schaltflächen nicht mehr gerendert; stattdessen erklärt ein sichtbarer Hinweis, dass dieser Systemlauf die Konten einmalig abgleicht, für die Datenintegrität erforderlich ist, nicht abgebrochen werden kann und automatisch abschließt (`BackgroundTaskStatusPanel.razor:179-182`, `205-212`, `265-271`; Text `Bgt_MandatorySystemTask`, de + en).

## Positive Beobachtungen (aktueller Stand)

- Keine interne Datenbank-ID, GUID oder technischer Schlüssel muss als Nutzereingabe bekannt sein; IDs erscheinen ausschließlich in intern generierten Navigationszielen.
- Benachrichtigungen ohne bekanntes Linkziel erhalten weiterhin keine wirkungslose Öffnen-Schaltfläche (`HomeNotifications.razor:155-230`).
- Der Konten-Ribbon enthält die sichtbare Aktion „Abgleichsprotokoll" (`BankAccountListViewModels.cs:167`), verdrahtet in `ListPage.razor`.
- Die mobilen Kartenansichten bilden weiterhin alle Protokoll- bzw. Detailfelder mit beschrifteten Werten ab; die Beweiszeilen sind auch mobil durch Warnfarbe und Kantenmarkierung hervorgehoben (`app.GenericPages.css:244-248`).
- Fehler- und Unterbrechungsbenachrichtigungen des Laufs erklären die Fortsetzung beim nächsten Anwendungsstart und dass bereits protokollierte Konten nicht erneut verarbeitet werden (`Reconciliation_Failed_Message`, `Reconciliation_Interrupted_Message`) — das deckt sich mit der bestätigten Anforderung und ist für Endanwender nachvollziehbar.
- Alle neuen UI-Texte sind in de und en gepflegt (`Pages.de/en.resx`, `HomeNotifications.de/en.resx`, `BackgroundTaskStatusPanel.de/en.resx`).

## Geprüfte Interaktionen

- Integritätsmonitor erzeugt Divergenz-Benachrichtigung → unauffällig (Klartext, keine Datenschäden suggeriert, nächster Schritt benannt)
- Öffnen einer Integritätsbenachrichtigung → unauffällig (Kontokarte mit Integritätshinweis und beschrifteter Buchungsaktion statt Sackgasse)
- Abschluss-/Fehler-/Unterbrechungsbenachrichtigung des Kontenabgleichs lesen → unauffällig
- Öffnen der Abgleichsbenachrichtigung zum Protokoll → unauffällig (beschriftete Aktion „Abgleichsprotokoll öffnen")
- Kontenliste → Ribbon „Abgleichsprotokoll" öffnen → unauffällig
- Protokollübersicht lesen → unauffällig nach struktureller Prüfung; gerenderte Endkontrolle unbewiesen
- Protokollzeile öffnen und Periodenwerte lesen → unauffällig (Kontokontext im Kopfbereich, Erklärtexte)
- Zurücknavigation Detail → Protokoll → Kontenliste → unauffällig
- Nicht lesbare bzw. nicht abgleichbare Werte verstehen → unauffällig (Erklärblöcke mit Ursache, Folge, nächstem Schritt)
- Nicht abgleichbare Konten identifizieren und nächsten Schritt ableiten → unauffällig (Kontonamen in der Zusammenfassung, Support-Anweisung)
- Unterbrochene Wiederherstellung verstehen und fortsetzen → unauffällig (Warnung mit konkretem Wiederholungspfad)
- Laufenden Kontenabgleich im Hintergrundstatus verfolgen → unauffällig (kein Abbruch-/Entfernen-Angebot, erklärender Systemlauf-Hinweis)
- Mobile Darstellung lesen → unauffällig nach Codeprüfung; gerenderte Endkontrolle unbewiesen
- Leerzustand ohne Abgleichslauf lesen → unauffällig

## Geprüfte Dateien

UI- und präsentationsnahe Dateien (aktueller uncommitteter Stand):

- `FinanceManager.Web/Components/Accounts/AccountIntegrityHint.razor`
- `FinanceManager.Web/Components/Accounts/AccountReconciliationEntryContext.razor`
- `FinanceManager.Web/Components/Accounts/AccountReconciliationSummary.razor`
- `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`
- `FinanceManager.Web/Components/Pages/CardPage.razor`
- `FinanceManager.Web/Components/Pages/GenericListPage.razor`
- `FinanceManager.Web/Components/Pages/ListPage.razor`
- `FinanceManager.Web/Components/Shared/HomeNotifications.razor`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliationAggregateListViewModel.cs`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliationListViewModel.cs`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs`
- `FinanceManager.Web/ViewModels/Common/FmWidthTokens.cs`
- `FinanceManager.Web/Resources/Pages.de.resx` / `Pages.en.resx` (Abschnitte Reconciliation/AccountIntegrity)
- `FinanceManager.Web/Resources/Components/Shared/HomeNotifications.de.resx` / `.en.resx`
- `FinanceManager.Web/Resources/Components/BackgroundTaskStatusPanel.de.resx` / `.en.resx`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityNotifier.cs`
- `FinanceManager.Web/Services/Accounts/AccountReconciliationNotifier.cs`
- `FinanceManager.Web/wwwroot/css/app.GenericPages.css`

# Usability-Review

## unbewiesen

- **Eigene erneute Live-Bedienung in dieser Review-Sitzung:** nicht durchgeführt. Die Bewertung prüft den aktuellen uncommitteten UI-/Benachrichtigungsfluss im Code und zusätzlich die bereits aus diesem Stand erzeugten Browser-Vollbilder unter `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/` vom 2026-12-29 11:58. Die einschlägigen UI-Dateien haben ältere Änderungszeitpunkte als diese Screenshots; eine erneute Klickstrecke wurde in dieser Review-Sitzung aber nicht wiederholt.
- **Helles Farbschema:** unbewiesen. Die selbst geprüften SHA-256-Präfixe der vorhandenen `desktop-light`/`desktop-dark`- und `mobile-light`/`mobile-dark`-Screenshots sind jeweils identisch (Protokollliste: `0e209725efb6`/`cadd699a1b97`; Abschlussbenachrichtigung: `019ce6ee5170`/`376318e57466`). Es liegt damit faktisch nur eine sichtbare Theme-Variante vor.
- **Großer Kontenbestand oberhalb einer Listenseite (50 Einträge), unendliches Nachladen und mehr als wenige nicht abgleichbare Konten:** nicht mit echten Bildschirmflüssen geprüft.
- **Lauf ohne Konten bzw. ohne Postings mit anschließender Abschlussbenachrichtigung:** nicht als eigener sichtbarer Bildschirmzustand geprüft; vorhandene Bilder decken nur den Leerzustand ohne Lauf sowie einen Lauf mit Konten ab.

## kaputt

- **Die Desktop-Protokollübersicht ist im realen Bildschirmfoto fachlich unleserlich:** Kontonamen und Spaltenüberschriften werden bereits bei 1280 px auf `G...`, `A...`, `Previous balan...`, `Unreadab...` und `C...` verkürzt (`reconciliation-protocol-list-desktop-light.png`).
- **Die Benachrichtigungsmetadaten zeigen den technischen Ressourcenschlüssel `ScheduledOn` statt eines verständlichen lokalisierten Textes** (sichtbar in allen geprüften Benachrichtigungsscreenshots; Ursache siehe Befund 7).
- **Die Detailseite der Periodenwerte nennt das betroffene Konto nicht**; im realen Bildschirmfoto stehen nur Datum/Periode/Abweichung/Werte, aber kein Kontoname (`reconciliation-period-details-desktop-light.png`).

## unbekannt

- Wie sich sehr lange reale Kontonamen, Konten mit ähnlichen Namensanfängen oder mehrere gleichzeitig abweichende Konten in der Desktop-Tabelle unterscheiden lassen, ist unbekannt; die bereits sichtbare Verkürzung einfacher Testnamen lässt jedoch ein hohes Risiko erwarten.
- Ob nicht abgleichbare Konten in realen Beständen durch spätere Wiederherstellungen oder manuelle Reparaturen überhaupt benutzerseitig lösbar sind, ist aus der UI allein unbekannt — gerade deshalb muss die Oberfläche den nächsten sinnvollen Schritt erklären.
- Ob Administratoren die Monitor-Störungsmeldung ohne zusätzliche betriebliche Anleitung sicher einordnen können, wurde aus Endanwendersicht nicht weiter bewertet.

## Ergebnis

**Status:** Befunde vorhanden

Das Review wurde bewusst aus Sicht einer nicht-technischen Endanwenderin durchgeführt. Die grundlegende Verdrahtung ist vorhanden: Das Konto-Ribbon öffnet ein Protokoll, Benachrichtigungen mit bekanntem Ziel erhalten eine Öffnen-Aktion, unbekannte Benachrichtigungsziele erhalten keine wirkungslose Öffnen-Schaltfläche, Protokollzeilen öffnen Periodenwerte und Zurück-Navigation ist verdrahtet. Die mobile Kartenansicht zeigt grundsätzlich alle Protokollfelder ohne horizontales Seitenüberlaufen. Es sind jedoch mehrere Verständnis- und Handlungsbarrieren geblieben, insbesondere bei unleserlicher Desktop-Darstellung, unerklärten Sonderzuständen, unterbrochener Wiederherstellung und fehlender nächster sinnvoller Aktion.

## Umgebungssnapshot der Bewertung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| U1 | HEAD `b582e46788c16b3da3aa69042c4ba895590288f6` plus uncommitteter Arbeitsstand dieses Branches; maßgebliche UI-Dateien zuletzt vor 2026-12-29 11:56 geändert | Entwicklungsmaschine laut lokaler Umgebungsbeschreibung; Auswertung der bereits erzeugten E2E-Browserbilder, keine neue Serverausführung in dieser Review-Sitzung | Browserbilder mit Locale `en-US`, Desktop 1280×900/923 und Mobile 390×844/1532; Anwendungsoberfläche überwiegend dunkel dargestellt | keine für diese reine UI-Auswertung | synthetische Legacy-/Testkonten `GiroLegacy`, `GiroMixed`, `GiroConsistent` sowie kontrollierte Abweichungs- und Fehlerfälle der E2E-Fixtures | normaler Kontobesitzer; Administratorenmeldungen nur stichprobenartig im Code betrachtet | Test-SQLite und synthetische Bestände statt Produktivbestand; keine Produktionskalenderzeit | Beschreibungsrevision r2, gelesen und gegen bekannte Tatsachen geprüft am 2026-12-29 |

## Befunde

### 1. `AccountReconciliationListViewModel.cs` / Protokollübersicht auf dem Desktop

- **Erreichbarkeit** — Die für den Abschlussnachweis zentrale Protokolltabelle ist auf einem normalen Desktop-Fenster nicht zuverlässig lesbar. Sie definiert elf Spalten (`FinanceManager.Web/ViewModels/Accounts/AccountReconciliationListViewModel.cs:104-114`). Die verwendeten Prozentbreiten summieren sich auf 104 %, und der verwendete Wert `16%` ist in der verbindlichen Breitentabelle gar nicht registriert (`FinanceManager.Web/ViewModels/Common/FmWidthTokens.cs:17-41`). Gleichzeitig erzwingt die generische Tabelle festes Layout, einzeilige Zellen und Ellipsen (`FinanceManager.Web/wwwroot/css/app.css:1045-1055`). Im geprüften 1280-px-Screenshot werden selbst die kurzen Testkonten nur als `G...` angezeigt; auch wichtige Überschriften erscheinen als `A...`, `Previous balan...`, `Unreadab...` und `C...` (`FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-protocol-list-desktop-light.png`). Eine Endanwenderin kann hier Konten nicht sicher unterscheiden und die Bedeutung der Zahlen nicht vollständig ablesen.

  Empfehlung: Die Desktop-Darstellung so umbauen, dass vollständige Kontonamen und verständliche Spalten ohne Hover sichtbar sind — zum Beispiel gültige Breitentoken mit Gesamtbreite höchstens 100 %, weniger Spalten in der Übersicht und Verlagerung der Aggregatzähler in die Detailansicht oder eine mehrzeilige/kartenbasierte Desktop-Darstellung. Die gute mobile Spezialzeilenlösung (`AccountReconciliationListViewModel.cs:133-168`) kann als fachliches Vorbild dienen.

### 2. `AccountReconciliationAggregateListViewModel.cs` / Detailseite „Periodenwerte des Abgleichs“

- **Erreichbarkeit** — Nach dem Öffnen einer Protokollzeile fehlt jeder Kontext, zu welchem Konto die angezeigten Periodenwerte gehören. Die Zeile navigiert nur über die technische Protokollsatz-ID (`FinanceManager.Web/ViewModels/Accounts/AccountReconciliationListItem.cs:76-77`); die Detailansicht lädt ausschließlich die Aggregatdetails (`AccountReconciliationAggregateListViewModel.cs:45-64`), und deren DTO enthält weder Konto-ID noch Kontoname (`FinanceManager.Shared/Dtos/Accounts/AccountReconciliationAggregateEntryDto.cs:22-32`). Das reale Bildschirmfoto zeigt entsprechend nur „Date kind“, „Period“, „Deviation“ und Beträge, aber keinen Kontonamen (`reconciliation-period-details-desktop-light.png`). Bei einem Fehlklick, mehreren betroffenen Konten oder einem später erneut geöffneten Verweis ist die Seite nicht eindeutig zuzuordnen.

  Empfehlung: Kopfbereich der Detailseite ergänzen: Kontoname, Kontostatus des Laufs, alter/neuer Saldo und Differenz sowie ein erklärender Satz, warum diese Periodenwerte relevant sind. Der Zurückpfad zur Protokollübersicht kann bestehen bleiben.

### 3. Protokoll- und Periodenlisten / abweichende Zeilen wirken deaktiviert

- **Erreichbarkeit** — Gerade die fachlich wichtigen Sonderzeilen werden optisch abgeschwächt. Fehlende oder unleserliche Zahlen werden bereits in den Zellen als `Muted` markiert (`AccountReconciliationListViewModel.cs:123-125`, `AccountReconciliationAggregateListViewModel.cs:122-124`). Die generische Liste macht daraus aber die komplette Zeile bzw. mobile Karte, sobald auch nur eine Zelle gemutet ist (`FinanceManager.Web/Components/Pages/GenericListPage.razor:54-56` und `130-131`), mit 65–68 % Deckkraft (`FinanceManager.Web/wwwroot/css/app.css:793-796` und `993-995`). Im Detail-Screenshot sind dadurch ausgerechnet die Zeilen „Missing“ und „Unreadable“ blasser als normale Zeilen; der korrigierte neue Wert einer fehlenden Zeile wird ebenfalls abgedunkelt. Eine Endanwenderin kann das als irrelevant, deaktiviert oder bereits erledigt missverstehen.

  Empfehlung: Nur tatsächlich nicht vorhandene Platzhalterwerte abschwächen, nicht die ganze Beweiszeile. Abweichungen und unleserliche Werte sollten im Gegenteil sichtbar als Warn-/Evidenzzeilen hervorgehoben werden und dabei ausreichenden Kontrast behalten.

### 4. Protokollansicht und Abschlussbenachrichtigung / „nicht lesbar“, „nicht abgleichbar“ und Fehlercodes ohne verständliche Bedeutung

- **Unerklärte Blockade** — Die zentralen Sonderzustände werden nur als nackte Fachwörter oder technische Codes gezeigt. In der Liste steht wörtlich `nicht lesbar`, `nicht lesbar ({Rohwert})` oder `nicht abgleichbar` (`FinanceManager.Web/Resources/Pages.de.resx:3868-3875`; Ausgabeformatierung in `AccountReconciliationListViewModel.cs:207-241`). Ein Rohwert wie `unreadable (not-a-number)` ist im geprüften Detail-Screenshot sichtbar und für eine Endanwenderin nicht erklärt. Bei einem Laufzusatzfehler zeigt die Zusammenfassung sogar nur `Letzter technischer Fehlercode: {0}` (`AccountReconciliationSummary.razor:60-63`; Text in `Pages.de.resx:3919-3920`). Die Benachrichtigung ergänzt bei ungelösten Konten lediglich die Anzahl (`AccountReconciliationNotifier.cs:232-235`; Text `Pages.de.resx:3958-3959`). Nirgends steht verständlich: Was genau nicht gelesen werden konnte, ob das Konto unverändert blieb, ob Daten verloren sind, ob ein erneuter Start sinnvoll ist und was die Anwenderin jetzt tun soll. Die Aussage „wird beim nächsten Anwendungsstart fortgesetzt“ (`Pages.de.resx:3967-3974`) kann bei einem dauerhaft unleserlichen Wert zudem wie eine Selbstheilung klingen, obwohl die UI keinen Reparatur- oder Eskalationsweg erklärt.

  Empfehlung: Pro Zustand einen kurzen Klartextblock mit Ursache, Folge und nächstem Schritt einführen, z. B. „Der gespeicherte Wert konnte nicht als Zahl gelesen werden. Dieses Konto wurde nicht geändert. Bitte sichern Sie die Daten und wenden Sie sich mit diesem Protokoll an den Support“ bzw. — falls fachlich vorgesehen — einen erklärten Verweis auf das Diagnose-/Reparaturwerkzeug. Technische Fehlercodes dürfen höchstens zusätzlich als Support-Referenz erscheinen, nicht als einzige Erklärung. Rohwerte sollten als „ursprünglicher Datenbankinhalt“ verständlich eingeordnet oder hinter einer Detailaufklappung verborgen werden.

### 5. Unterbrochene Wiederherstellung / kein erkennbarer Wiederherstellungspfad

- **Unerklärte Blockade** — Bei einer unterbrochenen Wiederherstellung sagt die Benachrichtigung nur: „Eine zuvor unterbrochene Wiederherstellung wurde berücksichtigt.“ (`FinanceManager.Web/Resources/Pages.de.resx:3961-3962`; Zusammensetzung in `AccountReconciliationNotifier.cs:187-190` und `236-239`). Die Protokollzusammenfassung sagt lediglich, dass Ausgangswerte gesichert wurden (`AccountReconciliationSummary.razor:94-97`; Text `Pages.de.resx:3931-3932`). Daraus ist für eine Endanwenderin nicht erkennbar, dass die erste Wiederherstellung unvollständig gewesen sein kann, ob aktuell Daten fehlen und ob sie die Wiederherstellung erneut ausführen soll oder muss. Der vorhandene E2E-Fachfluss erwartet genau diese erneute Wiederherstellung als realen Benutzerweg (`FinanceManager.Tests.E2E/Tests/Accounts/AccountReconciliationRestoreTests.cs:235-249`), die Oberfläche führt aber nicht dorthin.

  Empfehlung: In Benachrichtigung und Protokoll eindeutig warnen: „Die Wiederherstellung wurde unterbrochen und ist möglicherweise unvollständig. Bitte prüfen Sie Ihre Konten und wiederholen Sie die Wiederherstellung über Einstellungen → Backup.“ Idealerweise wird genau diese Zielseite direkt als sichtbarer, beschrifteter Link/Button angeboten; bis dahin sollte der Zustand nicht als neutrale Information, sondern als handlungsbedürftige Warnung erscheinen.

### 6. `AccountIntegrityNotifier.cs` / Integritätswarnung führt in eine fachliche Sackgasse

- **Wirkungslose Aktion** — Die Frühwarnung ist zwar sichtbar und die Öffnen-Aktion ist technisch verdrahtet, führt aber nicht zu einer Erklärung oder Bearbeitungsmöglichkeit der gemeldeten Abweichung. Die Meldung sagt nur, dass der Saldo um einen Betrag abweicht und wie viele „Periodenwerte“ abweichen (`AccountIntegrityNotifier.cs:79-90`; Text `Pages.de.resx:3979-3983`). Im realen Screenshot steht sinngemäß „deviates by -5.00“ und zugleich „Diverging period values: 0“, ohne zu erklären, wogegen der Saldo abweicht und was eine Null an dieser Stelle bedeutet (`reconciliation-divergence-notification-desktop-light.png`). Die Öffnen-Aktion navigiert zur normalen Konto-Detailkarte (`HomeNotifications.razor:152-165`). Diese zeigt allgemeine Saldo-/Monatskennzahlen (`BankAccountCardViewModel.cs:228-278`) und normale verknüpfte Aktionen wie Posten öffnen (`BankAccountCardViewModel.cs:580-588`), aber keinen Integritätsbefund, keine Vergleichssumme und keine empfohlene nächste Aktion. Die Frühwarnung endet damit in einer Sackgasse.

  Empfehlung: Die Meldung in Klartext formulieren („Der gespeicherte Kontostand unterscheidet sich um X von der Summe der Buchungen …“) und einen konkreten nächsten Schritt nennen. Die Öffnen-Aktion sollte entweder zu einer erklärenden Integritäts-/Vergleichsansicht oder direkt zur Buchungsliste des Kontos mit passendem Hinweis führen, nicht nur zur unveränderten Bearbeitungskarte.

### 7. `HomeNotifications.razor` / Öffnen-Aktion und Metadaten sind nicht selbstverständlich verständlich

- **Erreichbarkeit** — Die Öffnen-Aktion ist einzig ein kleines extern-symbol ohne sichtbaren Text (`FinanceManager.Web/Components/Shared/HomeNotifications.razor:26-32`). Der erklärende Titel ist nur als Hover-Tooltip vorhanden und auf Touch-Geräten praktisch nicht zugänglich. Dadurch ist nicht erkennbar, ob die Aktion das Abgleichsprotokoll, ein Konto oder etwas anderes öffnet. Zusätzlich wird die Komponente mit dem Localizer der allgemeinen `Pages`-Ressource betrieben (`HomeNotifications.razor:5`), während die vorhandenen benachrichtigungsspezifischen Texte in `Resources/Components/Shared/HomeNotifications.de.resx` bzw. `.en.resx` liegen. Die benötigten Schlüssel fehlen in `Pages.*.resx`; im Screenshot steht daher wörtlich `ScheduledOn:` statt „Fällig am“/„Scheduled on“. In deutscher Sprache bleiben auch Überschrift/Dismiss-Texte bestenfalls englische Schlüssel oder Fallbacks.

  Empfehlung: Sichtbar beschriftete, zielspezifische Aktionen verwenden — z. B. „Abgleichsprotokoll öffnen“ oder „Konto prüfen“ — und zusätzlich ein echtes `aria-label` setzen. Den Localizer bzw. die Ressourcenzuordnung korrigieren und als benutzerfreundliche Metadaten „Gemeldet am“/„Erstellt am“ anzeigen.

### 8. `BackgroundTaskStatusPanel.razor` / automatischer Pflichtlauf kann unerklärt abgebrochen oder entfernt werden

- **Unerklärte Blockade** — Die Protokollansicht blendet den Hintergrundtask `AccountReconciliation` ausdrücklich ein (`AccountReconciliationListViewModel.cs:42`; Aufnahme in `ListPage.razor:36-38`). Das generische Panel bietet für eine laufende Aufgabe eine nur ikonische Abbrechen-Schaltfläche und für eine wartende Aufgabe eine nur ikonische Entfernen-Schaltfläche (`BackgroundTaskStatusPanel.razor:198` und `251`), ohne sichtbare Folgenklärung oder zentrale Bestätigung. Beim Abbruch bleibt der Lauf jedoch offen und wird erst bei der nächsten Ausführung fortgesetzt (`AccountReconciliationTaskExecutor.cs:87-91`). Eine Endanwenderin kann das X leicht als „Panel schließen“ missverstehen und damit den einmaligen, nicht abschaltbar vorgesehenen Kontenabgleich ungewollt bis zum nächsten Anwendungsstart blockieren.

  Empfehlung: Für diesen Systemlauf die Abbrechen-/Entfernen-Steuerung ausblenden oder zumindest sichtbar als solche beschriften, die Folge erklären und über die zentrale Bestätigung absichern. Wenn der Lauf fachlich zwingend ist, sollte er nach nutzerseitigem Abbruch automatisch erneut eingeplant werden statt erst auf einen Anwendungsneustart zu warten.

## Positive Beobachtungen

- Keine interne Datenbank-ID, GUID oder technischer Schlüssel muss als Nutzereingabe bekannt sein. IDs erscheinen nur in intern generierten Navigationszielen.
- Die wirkungslose Öffnen-Schaltfläche bei unbekannten Benachrichtigungszielen wurde tatsächlich unterbunden: `TryGetEventTarget` liefert ohne bekannte Zuordnung kein Ziel (`HomeNotifications.razor:96-109`), und die Schaltfläche wird nur bei vorhandenem Ziel gerendert (`HomeNotifications.razor:26-32`).
- Der Konten-Ribbon enthält eine sichtbare, verständlich benannte Aktion „Abgleichsprotokoll“ (`BankAccountListViewModels.cs:163-168`), die in `ListPage.razor:214-216` zur Protokollroute navigiert.
- Die Protokollzeilen sind lesend und bieten keine Neu-/Speichern-/Löschen-Aktionen; die Detailnavigation ist über die Zeile verdrahtet (`AccountReconciliationListItem.cs:76-77`).
- Die mobile Spezialdarstellung bildet alle elf Protokollfelder bzw. alle sieben Detailfelder mit beschrifteten Werten ab (`AccountReconciliationListViewModel.cs:133-168`, `AccountReconciliationAggregateListViewModel.cs:126-151`). In den geprüften Mobile-Screenshots entsteht kein horizontales Seitenüberlaufen.
- Der Leerzustand ohne erforderlichen Abgleich ist grundsätzlich verständlich („No reconciliation was required for this user“), auch wenn das generische „No items“ redundant wirkt.

## Geprüfte Interaktionen

- Integritätsmonitor erzeugt Divergenz-Benachrichtigung → Befund vorhanden (Befund 6; Meldung und Folgeziel nicht verständlich/handlungsfähig)
- Öffnen einer Integritätsbenachrichtigung → Befund vorhanden (Befund 6; technische Navigation vorhanden, aber fachliche Sackgasse)
- Abschluss-/Fehler-/Unterbrechungsbenachrichtigung des Kontenabgleichs lesen → Befund vorhanden (Befunde 4, 5 und 7)
- Öffnen der Abgleichsbenachrichtigung zum Protokoll → unauffällig bei der Zielverdrahtung; Befunde bei Beschriftung und Ziellesbarkeit (Befunde 1 und 7)
- Kontenliste → Ribbon „Abgleichsprotokoll“ öffnen → unauffällig
- Protokollübersicht lesen → Befund vorhanden (Desktop-Verkürzung, Befund 1; abgeschwächte Sonderzeilen, Befund 3)
- Protokollzeile öffnen und Periodenwerte lesen → Befund vorhanden (fehlender Kontokontext, Befund 2; Terminologie/Sonderzustände, Befund 4)
- Zurücknavigation Detail → Protokoll → unauffällig
- Zurücknavigation Protokoll → Kontenliste bzw. Herkunft → unauffällig
- Nicht lesbare bzw. nicht abgleichbare Werte verstehen → Befund vorhanden (Befund 4)
- Nicht abgleichbare Konten identifizieren und nächsten Schritt ableiten → Befund vorhanden (Befund 4)
- Unterbrochene Wiederherstellung verstehen und fortsetzen → Befund vorhanden (Befund 5)
- Laufenden Kontenabgleich im Hintergrundstatus verfolgen → Befund vorhanden bei Abbrechen/Entfernen (Befund 8); Fortschrittsanzeige selbst unauffällig
- Mobile Darstellung lesen → weitgehend unauffällig; verbleibende Befunde bei abgedunkelten Sonderzeilen und Terminologie (Befunde 3 und 4)
- Leerzustand ohne Abgleichslauf lesen → unauffällig, mit geringfügig redundanter generischer Zeile „No items“

## Geprüfte Dateien

UI- und präsentationsnahe Dateien:

- `FinanceManager.Web/Components/Accounts/AccountReconciliationSummary.razor`
- `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`
- `FinanceManager.Web/Components/Pages/GenericListPage.razor`
- `FinanceManager.Web/Components/Pages/ListPage.razor`
- `FinanceManager.Web/Components/Shared/HomeNotifications.razor`
- `FinanceManager.Web/Controllers/AccountReconciliationController.cs`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliationAggregateListItem.cs`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliationAggregateListViewModel.cs`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliationListItem.cs`
- `FinanceManager.Web/ViewModels/Accounts/AccountReconciliationListViewModel.cs`
- `FinanceManager.Web/ViewModels/Accounts/BankAccountCardViewModel.cs` (Ziel der Integritätsbenachrichtigung)
- `FinanceManager.Web/ViewModels/Accounts/BankAccountListViewModels.cs`
- `FinanceManager.Web/ViewModels/Common/FmWidthTokens.cs`
- `FinanceManager.Web/ViewModels/ListViewModelFactory.cs`
- `FinanceManager.Web/Resources/Components/BackgroundTaskStatusPanel.de.resx`
- `FinanceManager.Web/Resources/Components/BackgroundTaskStatusPanel.en.resx`
- `FinanceManager.Web/Resources/Components/Shared/HomeNotifications.de.resx`
- `FinanceManager.Web/Resources/Components/Shared/HomeNotifications.en.resx`
- `FinanceManager.Web/Resources/Pages.resx`
- `FinanceManager.Web/Resources/Pages.de.resx`
- `FinanceManager.Web/Resources/Pages.en.resx`
- `FinanceManager.Web/wwwroot/css/app.css`
- `FinanceManager.Shared/Dtos/Accounts/AccountReconciliationAggregateEntryDto.cs`

Benutzerfluss- und textbildende Hintergrunddateien:

- `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitor.cs`
- `FinanceManager.Web/Services/Accounts/AccountIntegrityNotifier.cs`
- `FinanceManager.Web/Services/Accounts/AccountReconciliationNotifier.cs`
- `FinanceManager.Web/Services/Accounts/AccountReconciliationTaskExecutor.cs`
- `FinanceManager.Web/Services/Accounts/BackgroundTextFormatter.cs`

Als visuelle Nachweise ausgewertet:

- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-protocol-list-desktop-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-protocol-list-mobile-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-period-details-desktop-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-period-details-mobile-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-empty-state-desktop-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-empty-state-mobile-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-completion-notification-desktop-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-divergence-notification-desktop-light.png`
- `FinanceManager.Tests.E2E/bin/Debug/net11.0/acceptance-shots/reconciliation/reconciliation-failure-notification-mobile-light.png`

# Plan-Gegenprüfung

## unbewiesen

- Die gesamte Umsetzung und alle Kettenglieder. Geprüft wurde nur der Plan, ergänzt durch lesenden Abgleich mit dem Bestandscode. Es wurden keine Tests ausgeführt.
- AK4 bleibt bis zur Prüfung in Projektschritt 7 unbewiesen, auch nach vollständiger lokaler Abnahme.
- Die 24-Stunden-Wiederholregel in echter Zeit, Betrieb über mehr als 130 Minuten, physischer Wirt-Neustart und Verhalten auf der Zielplattform. Der Plan weist dies korrekt aus.
- Bewusst akzeptierte Restlücke (Entscheidung 2A vom 2026-12-28): Ein Monitor, der fälschlich nie etwas findet, kann im Dauerbetrieb unentdeckt bleiben.

## kaputt

- Die geplante Wiederaufnahme der Legacy-Recovery kann den Start dauerhaft blockieren, obwohl die Originaldatenbank unversehrt vorliegt (Lücke L1).
- Nach einem unterbrochenen Restore bei offenem Lauf bleiben wiederhergestellte Konten ohne Protokoll und Korrektur. Der Plan behauptet an anderer Stelle das Gegenteil (Lücke L2).

## unbekannt

- Zahl und Ursache divergierender Konten sowie die Laufzeit auf dem echten Bestand.
- Verhalten des Restores, wenn die vorgeschaltete Erfassung scheitert. Der Plan legt es nicht fest (Lücke L3).

Umgebungsreferenz: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| PC2, gilt für alle Befunde | `53af73a0`; Planartefakte uncommittet | Windows, nur Dateilesezugriff | keine Anwendung gestartet | keine | keine | lokaler Lesezugriff | keine Laufzeitprüfung | r2 / 2026-12-28 |

## Ergebnis

**Status:** Plan lückenhaft

**Offene Lücken:** 4 (1 Testanforderung, 3 Planbestandteile)

Von den 11 Lücken der ersten Gegenprüfung sind 8 geschlossen und 3 teilweise geschlossen (T6, P1, P2).

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| AK1: Divergenzen erkennen und aktiv melden, ohne zu korrigieren | Lesender Vergleich je Periode und Datumsart, zweite Messung, Hinweis an den Besitzer | E2E für Saldo und Aggregat mit Rücklesen; `RunPassAsync_ShouldNeverCallWriteServices_WhenDivergenceExists` | Abgedeckt |
| AK2: Start nicht blockiert; alter Wert, neuer Wert und Differenz persistent | Marker über Migration, Bootstrap, Erfassung vor jeder Änderung, Transaktion je Konto | Upgrade- und Restart-E2E, Startup-Integrationstest, F1 bis F6, F11 bis F14 | Lücke (L1 bis L4) |
| AK3: Benachrichtigung nach Abschluss mit verweisbarem Protokollstand | Notifier mit Rücklesen und Nachzustellung, Protokoll- und Detailansicht | E2E für Upgrade, Benutzer ohne Konten, konsistente Konten, Isolation, Restore, getrennte Verbindung | Abgedeckt |
| AK4: Realer Lauf im ersten bereitgestellten Zielstand | Übergabe an Projektschritt 7 | Extern, ausdrücklich unbewiesen | Abgedeckt als externe Übergabe; Nachweis unbewiesen |
| AK5: Vorhandener Mechanismus, persistent, Verweis auf Differenzen, kein neuer externer Kanal | Ausschließlich `INotificationWriter`; Schlüssel führt zum Protokoll | Upgrade- und Verbindungs-E2E, Diff-Prüfung | Abgedeckt |

### Schließung der ursprünglichen 11 Lücken

| Lücke | Befund | Status |
|---|---|---|
| T1 Aggregatdivergenz bis zum Anwender | E2E mit geänderter und gelöschter Zeile, Hinweis und Rücklesen | Geschlossen |
| T2 Monitor-Ausfall | E2E mit getrennter Prüfung für Administrator und normalen Benutzer | Geschlossen |
| T3 Restore eines alten Backups | E2E ab Upload, mit Neustart und echtem altem Backup | Geschlossen |
| T4 Benutzer ohne Konten | E2E bis zum Hinweis und leeren Protokoll | Geschlossen |
| T5 Getrennte Browserverbindung | F15 mit Frist, Test und unterbrechbarem Proxy | Geschlossen |
| T6 Fixtures für Sperrtests | Datei-SQLite, Freigabe der Helfer und Selbsttest sind geplant. Vorbereitung, Neustart und aktiver Runner fehlen. | Teilweise (L4) |
| P1 Schutz des alten Werts | Fehlschlag mit anschließendem Rebuild ist gelöst. Unterbrochener Restore und dauerhaft scheiternde Erfassung sind offen. | Teilweise (L2, L3) |
| P2 Abbruch bei der Legacy-Recovery | Marker und atomarer Bootstrap lösen den Auftragsverlust. Die Dateizustände sind unvollständig behandelt. | Teilweise (L1) |
| P3 Sonde | Entscheidung 2A als Ausschluss 7 und als akzeptierte Restlücke dokumentiert | Geschlossen |
| P4 Kalenderzeit | Zweite Instanz belegt den Ausfallalarm; 24-Stunden-Regel ausdrücklich unbewiesen | Geschlossen |
| P5 Bestätigte Einschränkungen | Entscheidung 1B und alle Ausschlüsse mit Quelle und Status | Geschlossen |

## Fehlende oder unvollständige Testanforderungen

- [ ] **L4 (AK2, F5, F7 bis F10, F14; Rest von T6), Integrationsfixture:** Die geplanten Erweiterungen reichen für mehrere benannte Tests nicht aus.
  - `TestWebApplicationFactory` ruft vor der Migration `EnsureDeleted()` auf. Eine vorbereitete Datei unter `DatabasePath` würde gelöscht. F14 verlangt aber eine migrierte DB mit Benutzern und offenem Marker sowie einen zweiten Start.
  - Die Factory legt bei jedem Start den Bootstrap-Administrator an und wirft bei einem Fehler. Ein zweiter Start auf derselben Datei schlägt deshalb fehl.
  - Sie entfernt `BackgroundTaskRunner` fest aus den Diensten. `BackgroundTasks:Enabled=true` allein aktiviert ihn nicht. Schritt 2 nennt nur allgemein „gezielt aktive Hintergrunddienste“; in der Aufgabenliste fehlt der Punkt.
  - Nötig sind ein Vorbereitungs-Hook vor dem Hoststart, ein Modus für vorhandene Datenbanken, ein Neustart mit derselben Datei, eine Option für den echten Runner und zugehörige Aufgaben.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Upgrade → Abgleich → Hinweis → Protokoll und Periodendetails (AK2, AK3, AK5) | `AccountReconciliationUpgradeTests` | Abgedeckt |
| Benutzer ohne Konten → „keine Abweichungen“ (AK3) | `AccountReconciliationUpgradeTests` | Abgedeckt |
| Konsistente Konten → „keine Abweichungen“, Differenz 0 (AK2, AK3) | `AccountReconciliationUpgradeTests` | Abgedeckt |
| Fremder Benutzer und Administrator sehen nichts (AK3) | `AccountReconciliationUpgradeTests` und API-Integrationstest | Abgedeckt |
| Prozessende und Kaltstart (AK2, AK3) | `AccountReconciliationRestartTests`, F1 und F2 | Abgedeckt |
| Fehlschlag → manueller Rebuild → Neustart → ursprüngliche Werte (AK2, AK3) | `AccountReconciliationRestartTests`, F12 | Abgedeckt |
| Prozessende während der Legacy-Recovery (AK2) | `AccountReconciliationRestartTests`, F13 nach dem Umbenennen | Abgedeckt für diesen Zeitpunkt; übrige Zustände siehe L1 |
| Falscher Saldo → Hinweis → Konto, ohne Korrektur (AK1, AK5) | `AccountIntegrityNotificationTests` | Abgedeckt |
| Falsches oder fehlendes Aggregat → Hinweis → Konto (AK1, AK5) | `AccountIntegrityNotificationTests` | Abgedeckt |
| Verbindung getrennt → Neuladen → Hinweis genau einmal (AK3, AK5) | `AccountIntegrityNotificationTests`, F15 | Abgedeckt |
| Monitor-Ausfall → Hinweis nur beim Administrator | `AccountIntegrityMonitorStallTests` | Abgedeckt |
| Restore eines alten Backups → Protokoll weiter erreichbar (AK3) | `AccountReconciliationRestoreTests` | Abgedeckt |
| Protokoll ohne Lauf, Details, Zurück-Navigation (AK3) | `AccountReconciliationProtocolTests` | Abgedeckt |
| Hinweise mit und ohne Ziel (Begleitkorrektur) | `HomeNotificationLinksE2ETests` | Abgedeckt |
| Start bei angehaltenem Lauf (AK2) | Keiner; Integrationstest mit Health-Endpunkt | Nicht erforderlich: technischer Zustand; der Nutzerfluss ist durch das Upgrade abgedeckt |
| Realer Zielstand (AK4) | Externe Prüfung | Nicht erforderlich in diesem Schritt: Projektschritt 7 |

## Fehlende oder unvollständige Planbestandteile

- [ ] **L1 (AK2; Rest von P2), Zustandsdatei ohne Altdatei:** Der Plan schreibt die Zustandsdatei vor dem Umbenennen und löscht sie nach der Kopie. Fehlt beim nächsten Start die Altdatei, soll der Start abbrechen. Dieser Zustand entsteht aber auch, wenn das Original unversehrt am ursprünglichen Ort liegt:
  - Prozessende zwischen Schreiben der Zustandsdatei und Umbenennen;
  - Prozessende, nachdem `ResumeInterruptedRecovery` die Altdatei zurückgestellt hat;
  - behandelter Fehler bei Migration oder Kopie: `TryRestoreOriginalFile` stellt das Original schon heute zurück, das Löschen der Zustandsdatei ist dafür nicht geplant.

  Jeder weitere Start würde dann ebenfalls abbrechen. Nötig ist eine Regel, die ein als Legacy-Datenbank erkanntes Original akzeptiert und die Recovery neu beginnt, samt Testfällen für alle drei Wege.
- [ ] **L2 (AK2; Rest von P1), unterbrochener Restore bei offenem Lauf:** Der Import speichert in vielen Einzelschritten ohne umschließende Transaktion. Endet er vorzeitig, sind die alten Konten erfasst und `BaselineCapturedUtc` ist gesetzt. `CaptureRestoredAsync` ist für die neuen Konten aber noch nicht gelaufen. Beim nächsten Start endet `EnsureCapturedAsync` laut Plan sofort. Der Lauf setzt die alten Sätze auf `AccountRemoved` und schließt ab; die wiederhergestellten Konten fehlen im Protokoll. Ein späterer Rebuild überschreibt ihre Salden ohne Nachweis. Die Risikoaussage „Ein offener Abgleich protokolliert dann diesen Stand“ trifft damit nicht zu. Nötig sind ein Wiederaufsetzpunkt für diesen Fall und eine Fehler-Injektion für Prozessende und Importfehler.
- [ ] **L3 (AK2, Wiederaufnahme), dauerhaft scheiternde Erfassung:** Kann ein Konto nie erfasst werden, etwa wegen eines unlesbaren Aggregatbetrags, verweigert der Plan jeden Rebuild. Gerade der Rebuild könnte diese Zeile aber ersetzen. Der Lauf scheitert bei jedem Start erneut, und der Anwender hat keinen beschriebenen Ausweg. Für den Restore ist nicht festgelegt, ob er bei gescheiterter Erfassung abbricht oder fortfährt. Nötig sind eine Regel für beide Fälle, ein wirksamer Wiederaufnahmeweg mit erhaltenem Nachweis und Tests dazu.

## Hinweise

**Tragfähige Teile**

- **Entscheidung 1B:** Saldo und divergierende Aggregate werden einmalig korrigiert und einzeln protokolliert. Der Monitor korrigiert nichts und startet keinen Rebuild.
- **Migration:** `HasData` erzeugt den Marker ohne manuelles SQL. Die Altdatei kennt die neue Tabelle nicht, die Datenkopie lässt den Marker daher unberührt.
- **Rebuild-Schutz:** Alle gefundenen aktiven Rebuild-Wege laufen durch `RebuildForUserAsync`. Die Erfassung an dieser Stelle schützt nach einem fehlgeschlagenen Lauf wirksam.
- **Backup:** Optionale Sektionen, unveränderte Version 3, Besitzer- und Id-Zuordnung sowie die Beibehaltung in `ClearUserDataAsync` sind konkret geplant.
- **Kalenderzeit:** Drei Durchläufe bei etwa Minute 2, 62 und 122 passen in 130 Minuten. Der Alarm nach höchstens 80 Minuten ist rechnerisch schlüssig.
- **UI-Ladezeit:** Vergleich und Korrektur laufen im Hintergrund. Die Lastmessung hat konkrete Grenzen gegen den Ausgangsstand.
- **Datenschutz:** Inhalte sind je Ausgabeort festgelegt. Hinweise an Administratoren enthalten keine Finanz- oder Benutzerdaten.

**Bei der Nachplanung mitklären, keine Lücke**

- **Nachkontrolle:** Sie soll „alle Konten“ prüfen und korrigieren, der Kontenumfang steht aber nach der Erfassung fest. Sie sollte ausdrücklich nur Konten mit Protokollsatz korrigieren.
- **Gate im Restore:** `BackupService` erzeugt `SetupImportService` direkt mit `new`. Der Plan sollte sagen, wie der gemeinsame Gate dorthin gelangt und ob neue Konstruktorparameter optional sind. Sonst sind weitere Backup-Tests anzupassen.
- **Restore eines neueren Backups:** Er ersetzt auch einen offenen Lauf samt erfasster Werte. Das ist begründet, sollte aber in der Hilfe erwähnt werden.
- **F13:** Die Erzeugung einer Legacy-Datenbank für den E2E-Test ist nicht beschrieben. Der Hook zur DB-Vorbereitung ermöglicht sie.

**Möglicher Mehrumfang, keine Lücke**

- Die eigene Detailliste der Periodenwerte geht über die bestätigte kleine Protokollansicht hinaus. Sie macht die Aggregatkorrektur aus Entscheidung 1B nachvollziehbar.
- Die ergänzte Valuta-Prüfung betrifft auch andere Dimensionen. Sie verhindert eine Nebenwirkung des Abgleichs und ist dadurch begründet.
- Der exportierte, aber nie importierte Bootstrap-Marker hat keinen fachlichen Nutzen. Er folgt der Backup-Regel des Projekts.

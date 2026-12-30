# Plan-Gegenprüfung

## unbewiesen

- Die gesamte Umsetzung und alle Kettenglieder. Geprüft wurde nur der Plan, unterstützt durch lesenden Abgleich mit dem Bestandscode. Es wurden keine Tests ausgeführt.
- AK4 bleibt bis zur Prüfung in Projektschritt 7 unbewiesen, auch bei vollständiger lokaler Abnahme.
- Physischer Wirt-Neustart, mehrtägiger Dauerbetrieb und Verhalten auf der Zielplattform. Der Plan weist dies korrekt aus.

## kaputt

- Der Plan schützt den alten Kontosaldo nicht, wenn der Abgleich scheitert und danach ein Rebuild läuft (Lücke P1).
- Der geplante Legacy-Recovery-Pfad verliert den Abgleichsauftrag, wenn der Prozess zwischen Datenkopie und Anlage der Läufe endet (Lücke P2).

## unbekannt

- Zahl und Ursache divergierender Konten sowie die Laufzeit auf dem echten Bestand.
- Ob der Anwender die Planungsentscheidungen zu den sieben offenen Fragen der Anforderung bestätigt hat. Ein Beleg liegt nur für den Benachrichtigungskanal vor.

Umgebungsreferenz: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| PC1, gilt für alle Befunde | Ausgecheckter Schritt-Branch; Planartefakte uncommittet | Windows, nur Dateilesezugriff | keine Anwendung gestartet | keine | keine | lokaler Lesezugriff | keine Laufzeitprüfung | r2 / 2026-12-28 |

## Ergebnis

**Status:** Plan lückenhaft

**Offene Lücken:** 11 (6 Testanforderungen, 5 Planbestandteile)

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| AK1: Divergenzen zwischen Rohpostings, Aggregaten und Saldo erkennen und aktiv melden, ohne zu korrigieren | Lesender Vergleich je Periode und Datumsart, zweite Messung, Hinweis an den Besitzer | Saldo per E2E; Aggregat nur im Vergleichsservice, nicht bis zum Hinweis | Lücke (T1) |
| AK2: Start nicht blockiert; alter Wert, neuer Wert und Differenz persistent | Migration, Start-Enqueue, Transaktion je Konto | Startup-Integrationstest, Upgrade-E2E, F1 bis F6 | Lücke (P1, P2, T6) |
| AK3: Benachrichtigung nach Abschluss mit verweisbarem Protokollstand | Notifier mit Rücklesen und Nachzustellung, Protokollansicht | Upgrade-, Fehler-, Isolations- und Leerzustands-E2E | Lücke (T3, T4) |
| AK4: Realer Lauf im ersten bereitgestellten Zielstand | Übergabe an Projektschritt 7 (G1, G12, Szenario 10, Task 85) | Extern, ausdrücklich unbewiesen | Abgedeckt als externe Übergabe; Nachweis unbewiesen |
| AK5: Vorhandener Mechanismus, persistent, Verweis auf Differenzen, kein neuer externer Kanal | Ausschließlich `INotificationWriter`; Schlüssel führt zur Protokollansicht | Upgrade-E2E und Diff-Prüfung | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T1 (AK1), Aggregatdivergenz bis zum Anwender:** Szenario 3 hat eine sichtbare Wirkung, aber keinen E2E-Test. Der genannte Integrationstest fehlt in der Testliste; die `CheckAsync`-Tests enden beim Befund. Nötig ist ein E2E-Test: Aggregatzeile ändern bzw. löschen, Hinweis sehen, Konto öffnen, unveränderte Aggregate zurücklesen.
- [ ] **T2 (Szenario 8), Monitor-Ausfall:** Der Hinweis erscheint auf der Startseite eines Administrators, ist aber nur als Integrationstest F9 geplant. Nötig ist ein E2E-Test mit sichtbarem Hinweis beim Administrator und ohne Hinweis beim normalen Benutzer. Deaktivierte Hintergrundtasks mit kurzen Intervallen lösen den Fall laut Plan ohne Testcode im Produkt aus.
- [ ] **T3 (AK3, Szenario 9), Restore eines alten Backups:** Der Ablauf beginnt mit einer Benutzeraktion und endet in der Oberfläche, hat aber nur Backup- und Integrationsnachweise. Nötig ist ein E2E-Test: Restore über die Oberfläche, Neustart, Protokoll über das Ribbon öffnen, kein zweiter Lauf.
- [ ] **T4 (AK3, Szenario 4b), Benutzer ohne Konten:** Die Anforderung verlangt auch hier eine Abschlussbenachrichtigung. Der angegebene Integrationstest ist nicht benannt; `RunAsync_ShouldComplete_WhenUserHasNoAccounts` prüft nur den Lauf. Nötig ist ein E2E-Test bis zum sichtbaren Hinweis „keine Abweichungen“.
- [ ] **T5 (Betriebsvertrag, Netzwerk-Unterbrechung):** Der Plan sagt zu, dass der Hinweis nach getrennter Browserverbindung und Neuladen erscheint. Dafür gibt es weder Injektions-ID noch Test, Frist oder Aufgabe.
- [ ] **T6 (AK2, F1/F5), Fixtures für Sperrtests:** `SqliteWriteLock` benötigt eine Datenbankdatei, `TestWebApplicationFactory` nutzt eine In-Memory-Datenbank. Der Helfer ist zudem `internal` und für Integrations- und E2E-Projekt nicht freigegeben. Der Plan muss eine dateibasierte Integrationsfixture und den Zugriff auf den Helfer vorsehen.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Upgrade → Abgleich → Hinweis → Protokoll (AK2, AK3, AK5) | `AccountReconciliationUpgradeTests` mit echtem Prozess und Vorversions-DB | Abgedeckt |
| Prozessende und Wiederanlauf (AK2, AK3) | `AccountReconciliationUpgradeTests`, F1/F2 | Abgedeckt |
| Fehlgeschlagener Lauf → Hinweis → Wiederaufnahme (AK3) | `AccountReconciliationUpgradeTests` | Abgedeckt |
| Falscher Saldo → Hinweis → Konto, ohne Korrektur (AK1, AK5) | `AccountIntegrityNotificationTests` | Abgedeckt |
| Falsches oder fehlendes Aggregat → Hinweis (AK1) | Keiner | Lücke (T1) |
| Monitor-Ausfall → Hinweis beim Administrator | Keiner | Lücke (T2) |
| Restore eines alten Backups → Protokoll weiter erreichbar (AK3) | Keiner | Lücke (T3) |
| Benutzer ohne Konten → Abschlusshinweis (AK3) | Keiner | Lücke (T4) |
| Verbindung getrennt → Neuladen → Hinweis sichtbar | Keiner | Lücke (T5) |
| Benutzerisolation (AK3) | `AccountReconciliationUpgradeTests`, ergänzt durch API-Integrationstest | Abgedeckt |
| Protokoll ohne Lauf über das Ribbon (AK3) | `AccountReconciliationProtocolTests` | Abgedeckt |
| Start während angehaltenem Lauf (AK2) | Keiner; Integrationstest mit Health-Endpunkt | Nicht erforderlich: technischer Zustand; der Nutzerfluss ist durch das Upgrade abgedeckt |
| Realer Zielstand (AK4) | Externe Prüfung | Nicht erforderlich in diesem Schritt: Projektschritt 7 |

## Fehlende oder unvollständige Planbestandteile

- [ ] **P1 (AK2), alter Wert nach fehlgeschlagenem Abgleich:** Die Enqueue-Reihenfolge schützt nur bei Erfolg. Endet der Abgleich `Failed`, kann der bereits wartende `RebuildAggregates`-Task sofort folgen. `RebuildForUserAsync` setzt dann `CurrentBalance` neu, und der nächste Abgleich protokolliert fälschlich Differenz 0. Dasselbe gilt für einen manuell gestarteten Rebuild. Der Plan muss festlegen, wie der alte Wert gesichert oder der Rebuild zurückgehalten wird, und dies testen.
- [ ] **P2 (AK2), Abbruch bei der Legacy-Recovery:** Die Datenkopie wird vor `EnsurePendingRunsAsync` committet. Endet der Prozess dazwischen oder schlägt die Anlage fehl, gilt die Datenbank beim nächsten Start als migriert, und kein Pfad legt die Läufe nach. Nötig sind ein dauerhafter Wiederaufsetzpunkt oder eine atomare Anlage sowie eine Fehler-Injektion.
- [ ] **P3 (Betriebsvertrag, Sonde):** Eine wiederkehrende Sonde bis zur Rückmeldung fehlt; der Plan nennt dies selbst als Restlücke. Der Watchdog prüft nur den letzten erfolgreichen Durchlauf. Ein Vergleich, der fälschlich nie etwas findet, bliebe unbemerkt. Die Begründung schließt nur Eingriffe in echte Finanzdaten und Testmeldungen an Anwender aus, nicht eine isolierte, markierte Sonde. Nötig ist eine solche Sonde oder eine ausdrücklich bestätigte Ausnahme mit Status unbewiesen.
- [ ] **P4 (Betriebsvertrag, Kalenderzeit):** Das 130-Minuten-Gatter belegt nur den Stundentakt. Für die 24-Stunden-Wiederholregel und den Alarm nach höchstens 80 Minuten in Standardkonfiguration gibt es kein reales Gatter; F9 verkürzt die Intervalle. Beide Aussagen brauchen ein eigenes Gatter oder den ausdrücklichen Status unbewiesen.
- [ ] **P5 (Scope-Klärung), nicht bestätigte Einschränkungen:** Der Plan erklärt, keine weiteren Ausschlüsse ergänzt zu haben. Außerhalb der Tabelle schränkt er aber ein, dass der Abgleich divergierende Aggregate nicht korrigiert (offene Frage 1 der Anforderung) und dass keine regelmäßige Sonde den Hinweisweg prüft. Beide Punkte gehören mit Begründung und Status in die Ausschlusstabelle und müssen dem Anwender vorgelegt werden.

## Hinweise

**Tragfähige Teile**

- Systemform und Stufe 1 sind mit allen vier Kriterien begründet. Kettenmatrix, Stabilitätsbilanz und Snapshots sind vorhanden.
- Die Migration als einmaliger Auslöser, die Sofort-Schreibtransaktion und das Zurücklesen der Hinweise passen zum Bestand. `NotificationWriter` verschluckt Fehler tatsächlich.
- Das 130-Minuten-Gatter ist rechnerisch schlüssig: Die drei Durchläufe beginnen etwa bei Minute 2, 62 und 122. Es nutzt reale Zeit und Standardintervalle; die Test-`TimeProvider` ersetzt es nicht.

**Bei der Nachplanung mitklären**

- **Unterbrechungsmeldung:** Für unterbrochene Läufe fehlen Schlüssel und Wiederholregel. Ohne sie droht ein Hinweis je Stunde.
- **Direkter Restore während des Abgleichs:** Er umgeht die Queue. Der Abgleich könnte Zwischenstände protokollieren; der Aufschub gilt bisher nur für den Monitor.
- **Sperrdauer:** Fünf Versuche je Konto addieren sich zum SQLite-Timeout. Die Gesamtfrist für F5 sollte beziffert werden. Der vorhandene `SqliteLockContentionDetector` erkennt neben `SQLITE_BUSY` auch `SQLITE_LOCKED`.
- **Eskalation:** Die Kettenmatrix nennt Signale, aber nicht je Glied den Eskalationsempfänger.
- **Ausschlusstabelle:** „Keine erneute Implementierung des Buchungskerns“ aus der Anforderung fehlt. Die Bestätigungen vom 2026-12-28 nennen keine Quelle; die Klärung Nr. 8 stammt vom 2026-12-26.
- **Bestehende Tests:** `SecurityPriceErrorRecoveryTests` und `SecurityTrendReversalE2ETests` berühren Hinweise bzw. deren Schlüssel und sollten als Regressionstests genannt werden.

**Möglicher Mehrumfang, keine Lücke**

- Die Protokollansicht mit Suche, Paging, eigener API und Ribbon-Aktion geht über den geforderten Verweis hinaus. Sie ist eine mögliche Antwort auf offene Frage 5, sollte aber bestätigt werden.
- Das Ausblenden der Öffnen-Schaltfläche bei bestehenden Hinweisen ohne Ziel ändert Verhalten außerhalb der Anforderung.
- Acht Monitor-Optionen sind mehr als gefordert. Der Watchdog selbst ist durch den Betriebsvertrag gedeckt.

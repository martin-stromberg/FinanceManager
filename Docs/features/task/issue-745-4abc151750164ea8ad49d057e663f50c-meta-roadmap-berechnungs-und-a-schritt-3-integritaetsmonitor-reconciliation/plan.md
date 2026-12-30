# Umsetzungsplan: Integritätsmonitor und nicht blockierender Reconciliationslauf

## unbewiesen

- Alles in diesem Plan Beschriebene ist noch nicht umgesetzt. Jedes Kettenglied und jedes Akzeptanzkriterium ist unbewiesen.
- Ein Prozessende mitten in `Migrate()` außerhalb der Legacy-Recovery ist nicht abgesichert (siehe „Seiteneffekte und Risiken“).
- AK4 (erster Lauf im bereitgestellten Zielstand mit echten Bestandsdaten) bleibt auch nach Abschluss dieses Schritts unbewiesen. Zuständig ist Projektschritt 7.
- Folgende Aussagen bleiben auch nach erfolgreicher lokaler Abnahme unbewiesen: mehrtägiger Dauerbetrieb, die 24-Stunden-Wiederholregel in echter Kalenderzeit, physischer Wirt-Neustart oder Stromausfall und das Verhalten auf der Zielplattform.
- **Bewusst akzeptierte Betriebsrestlücke** (Anwenderantwort vom 2026-12-28): Ein Monitor, der fälschlich nie etwas findet, könnte im Dauerbetrieb unentdeckt bleiben. Die Annahme ist eine Entscheidung, kein Beweis.

## kaputt

- Keine bekannten Testfehler im Ausgangszustand (Bestandsaufnahme: alle Suiten grün).
- Vorgefundene Mängel, die dieser Schritt mitbehebt:
  - `HomeNotifications.razor` zeigt für jeden gesetzten `TriggerEventKey` eine Öffnen-Schaltfläche, auch wenn der Schlüssel kein Ziel hat. Der Textschlüssel `Open` fehlt in den `Pages`-Ressourcen.
  - `LegacySqliteDatabaseRecovery.Recover` ist nicht abbruchsicher. Endet der Prozess nach dem Umbenennen der Altdatei und vor dem Ende der Datenkopie, startet die Anwendung danach mit einer leeren Datenbank. Der Altbestand liegt dann nur noch in der `.legacy-*`-Datei, und mit ihm ginge der Abgleichsauftrag verloren.
  - `IsLegacyDatabase` zählt die von EF angelegte Tabelle `__EFMigrationsLock` als Benutzertabelle. Eine abgebrochene neue Datenbank kann deshalb als Altbestand erscheinen.
  - Beim Restore entstehen Konten zunächst mit Saldo 0. Den Saldo aus dem Backup erhalten sie erst in einem viel späteren Schritt.

## unbekannt

- Anzahl und Ursache divergierender Konten und Aggregate im echten Bestand.
- Laufzeit von Abgleich und Monitor auf dem echten Bestand.

## Übersicht

Ein einmaliger Hintergrundlauf sichert nach Einführung dieser Version zuerst die Ausgangswerte jedes Kontos. Danach korrigiert er `Account.CurrentBalance` und divergierende kontobezogene `PostingAggregate`, protokolliert beides und benachrichtigt den Kontobesitzer. Ein stündlicher, rein lesender Monitor vergleicht danach Rohpostings, Aggregate und Saldo und meldet Divergenzen. Betroffen sind Domain, Persistenz, Startup und Legacy-Recovery, Backup/Restore, Aggregat-Rebuild, Hintergrunddienste, Startseiten-Hinweise und eine kleine Protokollansicht.

## Systemform und Pflichtstufe

Umgebungsreferenz: laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28.

**Systemform:** Dienst mit kleinem Oberflächenanteil.

| Dienstkriterium | Bewertung | Begründung |
|---|---|---|
| 1. Unbeaufsichtigter Dauerbetrieb / eigenständige Ereignisreaktion | **Ja** | Der Monitor läuft stündlich ohne Nutzeraktion, der Abgleich startet selbsttätig. |
| 2. Zeitliche/umgebungsbedingte Korrektheit | **Ja** | Der Monitor soll Drift erkennen, kann selbst hängen und konkurriert mit Rebuild, Restore und Buchungen. |
| 3. Wiederanlauf nach Prozessende | **Ja** | Die Task-Queue liegt nur im Speicher. Der Abgleich muss aus persistentem Stand fortsetzen. |
| 4. Mehrgliedrige Kette über System-/Verantwortungsgrenzen | **Ja** | Bereitstellung → Migration → Queue → Lauf → Protokoll → Hinweis → Browser. |

**Ergebnis: 4 × Ja, Stufe 1.** Alle Dienstpflichten gelten. Der kopflose Kern wird zuerst geliefert, die Oberfläche zuletzt.

## Akzeptanzkriterien

| ID | Kriterium | Art | Nachweis | Status |
|---|---|---|---|---|
| AK1 | Der Monitor erkennt kontrolliert erzeugte Divergenzen zwischen Rohpostings, Aggregaten und `CurrentBalance` und meldet sie aktiv, ohne sie zu korrigieren. | lokal | Szenarien 2 und 3 im Browser; Vorher/Nachher-Vergleich aller Salden und Aggregate | unbewiesen |
| AK2 | Der einmalige Lauf blockiert den Anwendungsstart nicht und protokolliert je Konto alten Wert, neuen Wert und Differenz persistent. | lokal | Szenarien 1, 5, 6, 7, 12, 13; F1 bis F6, F12 bis F14, F16 bis F19 | unbewiesen |
| AK3 | Nach Abschluss entsteht eine nachvollziehbare Benachrichtigung mit verweisbarem Protokollstand. | lokal | Szenarien 1, 4, 9, 11 im Browser | unbewiesen |
| AK4 | Der Lauf ist im ersten bereitgestellten Zielstand real gelaufen, hat den Start nicht blockiert, und Protokoll sowie Benachrichtigung sind am realen Lauf geprüft. | **extern, Projektschritt 7** | Pre-Release nach Merge in `staging` | **unbewiesen, auch nach Abschluss dieses Schritts** |
| AK5 | Die Benachrichtigung nutzt den vorhandenen Mechanismus, ist persistent und verweist auf die Kontodifferenzen; kein neuer externer Kanal. | lokal | Szenarien 1 und 11; Diff-Prüfung: nur `INotificationWriter`, keine neuen Netzaufrufe oder Pakete | unbewiesen |

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein Benutzerkonto mit drei Ebenen: Rohsumme `SUM(Posting.Amount)` über `Kind == Bank`, die `PostingAggregate`-Zeilen mit `Kind == Bank` dieses Kontos und `CurrentBalance`. Die Rohsumme inklusive invertierter Storno-Vorzeichen ist die kanonische Wahrheit. |
| Auslösende Ereignisse | Abgleich: Einführung dieser Version, danach selbsttätig beim Start. Monitor: 2 Minuten nach dem Start, danach alle 60 Minuten vollständig je Benutzer. |
| Erwartete Wirkung | Abgleich: Protokollsatz je Konto, Details je korrigierter Aggregatzeile, ein Hinweis auf der Startseite. Monitor: ein Hinweis je divergierendem Konto; ohne Befund keine Meldung. |
| Umgang mit fehlenden Objekten | siehe folgende Tabelle |

| Objekt | Umgang |
|---|---|
| Bootstrap-Marker | **Erzeugen** durch die Migration als deklarativer Seed (`HasData`). |
| Lauf eines Bestandsbenutzers | **Erzeugen** beim ersten Start mit offenem Marker. |
| Lauf eines Benutzers, der nach abgeschlossenem Bootstrap entsteht | **Nicht erzeugen.** Er hat keinen Altbestand; seine Konten überwacht der Monitor. |
| Benutzer ohne Konten | Der Lauf endet mit 0 Konten und wird mit „keine Abweichungen“ gemeldet. |
| Konto ohne Buchungen | Sollwert 0. Saldo 0 ist keine Abweichung. Ein anderer Saldo wird auf 0 korrigiert, vorhandene Aggregatwerte ungleich 0 werden entfernt. |
| Vollständig konsistentes Konto | Protokollsatz mit Differenz 0; Saldo, Aggregate und `ModifiedUtc` bleiben unverändert. |
| Datenbank ohne Benutzer | Der Bootstrap schließt mit 0 Läufen ab; keine Meldung. |
| Fehlende Aggregatzeile | Als 0 vergleichen. Der Abgleich legt sie bei Abweichung an, der Monitor meldet sie nur. |
| Aggregatzeile mit Wert 0 ohne Buchung | Keine Abweichung. Sie entsteht regulär durch Buchung und Storno. |
| Während des Laufs gelöschtes Konto | Protokollsatz bleibt mit Namens-Snapshot und Ausgangswerten erhalten. Erst die Abschlusstransaktion setzt ihn auf `AccountRemoved`. |
| Während des Laufs umbenanntes Konto | Das Protokoll zeigt den Namen zum Zeitpunkt der Erfassung; der Abgleich läuft über die Id. |
| Während des offenen Laufs neu angelegtes Konto | **Aufnehmen**, bei konsistenten Werten mit Differenz 0. Neu angelegte und wiederhergestellte Konten müssen so nicht unterschieden werden. |
| Nach `Completed` angelegtes Konto | Nicht Teil des Laufs; der Monitor überwacht es. |
| Konto mit neuer Id nach Restore | **Neuer Protokollsatz.** Der Import vergibt immer neue Konto-Ids. Der Satz des alten Kontos bleibt; war er noch offen, wird er beim Abschluss `AccountRemoved`. |
| Konto mit gleicher Id (zusammenführender Import) | **Vorhandenen Satz wiederverwenden.** Seine Ausgangswerte bleiben unverändert. |
| Unlesbarer Saldo oder Aggregatwert | Als „nicht lesbar“ protokollieren, nie als 0. Danach durch den Wert aus den Buchungen ersetzen. |
| Unlesbare Buchung | Kein Sollwert, daher keine Korrektur dieses Kontos. Der Satz bleibt offen und wird als nicht abgleichbar gemeldet. |
| Vorhandener Hinweis | **Wiederverwenden**, kein Duplikat. |
| Keine aktiven Administratoren | `LogCritical`; einen anderen zulässigen Empfänger gibt es nicht. |

### Scope-Ausschlüsse

Quelle aller Bestätigungen ist die Anwenderantwort vom 2026-12-28, dokumentiert in `requirement.md`. Nr. 1 ist zusätzlich durch die Projektklärung Nr. 8 vom 2026-12-26 gedeckt.

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein neuer externer Kommunikationskanal | Der vorhandene Benachrichtigungsmechanismus genügt | bestätigt (2026-12-28) |
| 2 | Der Monitor korrigiert niemals und startet keinen Rebuild | Er ist nur Frühwarnung | bestätigt (2026-12-28) |
| 3 | Rebuild bleibt Diagnose-/Reparaturwerkzeug; einzige Ausnahme ist die einmalige protokollierte Deployment-Reconciliation | Korrekte Salden dürfen nicht von einem manuellen Rebuild abhängen | bestätigt (2026-12-28) |
| 4 | Keine Änderung an Wertpapierpositionen, FX-Bewertung und MCP-Abstimmungsverträgen | Projektschritte 4 bis 6 | bestätigt (2026-12-28) |
| 5 | Erster Lauf mit echten Bestandsdaten nicht in diesem Schritt | Projektschritt 7 | bestätigt (2026-12-28) |
| 6 | Kein erneuter Umbau des Buchungskerns | Projektschritt 2 ist abgeschlossen | bestätigt (2026-12-28) |
| 7 | Keine wiederkehrende künstliche Divergenz im produktiven Datenbestand | Sie würde Finanzdaten verfälschen oder Anwender mit Testmeldungen belasten. Folge ist die oben genannte akzeptierte Restlücke. | bestätigt (2026-12-28), Variante A |

**Korrekturumfang:** Bestätigt am 2026-12-28 ist Variante B. Der einmalige Lauf korrigiert Salden **und** divergierende kontobezogene Aggregate.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Einmaligkeit | Tabelle `AccountReconciliationBootstraps` mit genau einer Zeile (`Id = 1`, `CompletedUtc = null`), angelegt über `HasData`. EF erzeugt daraus `InsertData`. | Kein handgeschriebenes SQL. Die Zeile entsteht in derselben Migration wie die Tabellen. „Benutzer ohne Lauf“ als Auslöser würde auch neue Benutzer erfassen. |
| Bootstrap | `EnsureBootstrapAsync` legt in **einer** Transaktion je vorhandenem Benutzer einen `Pending`-Lauf an und setzt `CompletedUtc`. | Vor dem Commit bleibt der Marker offen, danach existieren alle Läufe. Einen Zwischenzustand gibt es nicht. |
| Legacy-Recovery | Die neue Datenbank erhält den offenen Marker durch die Migration. `CopyData` nimmt die Markertabelle ausdrücklich aus. Der Bootstrap läuft erst nach beiden Recovery-Pfaden. | Ein Sonderpfad für die Läufe entfällt. Ohne die Ausnahme würde eine per `EnsureCreated()` erzeugte Altdatei mit Markerzeile am Primärschlüssel scheitern. |
| Abbruch während der Recovery | `Recover` schreibt vor dem Umbenennen eine Zustandsdatei mit dem geplanten Namen der Altdatei. `ResumeInterruptedRecovery` entscheidet vor jeder anderen Startprüfung anhand des **Inhalts** beider Datenbanken (Zustandstabelle unten). | Die Zustandsdatei allein sagt nicht, ob schon umbenannt oder zurückgestellt wurde. Der Dateiinhalt klärt das und macht jeden Schritt wiederholbar. |
| Schutz der Ausgangswerte | **Erfassen vor Überschreiben:** Je Konto werden Saldo, Sollwert und divergierende Aggregatzeilen unveränderlich gespeichert, bevor etwas korrigiert wird. `RebuildForUserAsync` und der Restore rufen dieselbe Erfassung zuerst auf. Ohne gesicherten Nachweis ändern beide nichts. | Alle Überschreiber laufen durch `RebuildForUserAsync`. Eine Enqueue-Reihenfolge allein schützt nach einem fehlgeschlagenen Lauf nicht. |
| Kontenumfang | Er schließt erst mit dem Lauf: Bis `Completed` nimmt jeder Aufruf der Erfassung Konten ohne Satz auf. Die Abschlusstransaktion prüft, dass keines fehlt. | Ein früher gesetztes Erfassungsende würde Konten eines unterbrochenen Restores ausschließen. |
| Unterbrochener Restore | Kennzeichen `RestoreStartedUtc` am Lauf, vor dem Löschen gespeichert. Später erfasste Konten erhalten die Quelle `InterruptedRestore`. | Eine Transaktion um den gesamten Import würde alle Schreiber der Datenbank während des Restores blockieren. Das Kennzeichen genügt für das Wiederaufsetzen. |
| Nicht erfassbare Werte | Maßstab ist, ob ein Nachweis gespeichert werden kann. Unlesbarer Einzelwert mit gespeichertem Nachweis: fortfahren. Kein Nachweis speicherbar: ohne Änderung abbrechen. | So blockiert ein defekter Wert nicht dauerhaft, und eine Sperre führt nicht zum Verlust des alten Werts. |
| Werte im Protokoll | Alter Wert, neuer Wert und Differenz beziehen sich auf den Zeitpunkt der Erfassung. Die später tatsächlich angewendete Differenz steht getrennt in `AppliedBalanceDelta`. | Buchungen zwischen Erfassung und Korrektur verändern Saldo und Rohsumme gleich. Die Abweichung bleibt dadurch eindeutig, auch wenn ein Rebuild dazwischen lag. |
| Aggregatdetails | Eigene Entität je divergierender Zeile mit Datumsart, Periode, Beginn, altem und neuem Wert und Art der Abweichung. Der Kontosatz führt nur Anzahlen und die größte Differenz. | Reine Anzahlen wären nicht nachvollziehbar. Konsistente Zeilen werden nicht kopiert, die Datenmenge bleibt klein. |
| Aggregatkorrektur | Nur divergierende Zeilen: falschen Wert anpassen, fehlende anlegen, überzählige löschen. | Geringste Schreiblast; konsistente Zeilen bleiben unberührt. |
| Valuta-Prüfung beim Start | Der bestehende Auslöser wird ergänzt: Ein Rebuild wird auch eingestellt, wenn es Nicht-Bank-Buchungen, aber keine Valuta-Aggregate außerhalb von `Bank` gibt. | Heute genügt irgendein Valuta-Aggregat. Der Abgleich legt Bank-Valuta-Zeilen an; bei einem Abbruch danach bliebe der Rebuild für Kontakte, Sparpläne und Wertpapiere dauerhaft aus. |
| Transaktion | Je Konto eine kurze sofortige SQLite-Schreibtransaktion auf eigenem `DbContext` aus `IDbContextFactory`. | Zwischen Rohsumme und Korrektur passt keine Buchung. Andere Schreiber warten nur auf ein Konto. |
| Nachkontrolle | Vor `Completed` werden genau die Konten mit Protokollsatz erneut geprüft. Weicht eines ab oder fehlt einem Konto der Satz, folgt ein weiterer Durchgang, höchstens drei. Danach endet der Lauf `Failed`. | `Account` hat kein Concurrency-Token. Ein `DbContext` mit früher geladenem Konto könnte die Korrektur überschreiben. |
| Konkurrenz mit Restore und Rebuild | Prozessweiter Singleton `IUserMaintenanceGate`: Abgleich, `ImportAsync` und Rebuild-Executor belegen ihn je Benutzer exklusiv. Er ist nicht wiedereintrittsfähig; `EnsureCapturedAsync` und `RebuildForUserAsync` belegen ihn deshalb nicht selbst. Der Monitor prüft nur Belegung und Zähler. | Der direkte Restore über `BackupsController` läuft nicht durch die Queue. Die Queue ist ebenfalls prozesslokal, daher genügt derselbe Gültigkeitsbereich. |
| Ausführung des Abgleichs | `SchemaPatcher` stellt je offenem Lauf einen Task ein; ein `IBackgroundTaskExecutor` führt ihn aus. | Vorhandenes, nicht blockierendes Muster mit Statusanzeige. |
| Wiederholung bei Sperren | Gilt für Erfassung und Korrektur: 5 s je Versuch (`DefaultTimeout` der verwendeten Verbindung), fünf Versuche, Pausen 0,5/1/2/4 s. Danach endet der Vorgang, statt weitere Konten zu versuchen. | Eine SQLite-Sperre betrifft die ganze Datenbank. Die Gesamtdauer ist auf rund 33 s begrenzt. Erkennung über `SqliteLockContentionDetector`. |
| Fehler eines Kontos | Übrige Konten laufen weiter, der Lauf endet `Failed`. Der nächste Start stellt ihn erneut ein; abgeschlossene Konten werden übersprungen. | Bestätigte Regel, keine Endlosschleife. |
| Monitor-Ausführung | Eigener `BackgroundService` mit direktem, rein lesendem Aufruf. | Vorbild `SecurityPriceWorker`. In der Queue könnten lange Kursläufe die Prüfung aufhalten. |
| Vergleich | Exakte `decimal`-Gleichheit je Konto × `DateKind` × `Period` × `PeriodStart`. Abgleich und Monitor nutzen denselben `AccountIntegrityComparer`. | Gesamtsummen übersehen gegenläufige Fehler. Eine zweite Vergleichslogik könnte abweichen. `ValutaDate == MinValue` fällt auf `BookingDate` zurück. |
| Lesestand des Monitors | Je Konto eine kurze verzögerte Lesetransaktion (`deferred`). | Einheitlicher Stand ohne Schreibsperre. Kurze Lesevorgänge halten auch Datenbanken ohne WAL kaum auf. |
| Fehlalarme | Divergenz oder Überlappung wird nach 60 s einmal erneut gemessen, gesammelt für alle betroffenen Benutzer. Nur identische Befunde werden gemeldet. | Rebuild und Restore schreiben in mehreren Commits. |
| Zeitplan | Der nächste Durchlauf beginnt eine Intervalllänge nach dem geplanten Beginn des vorigen; verpasste Termine werden nicht nachgeholt. | Die Dauer eines Durchlaufs verschiebt den Stundentakt nicht. |
| Empfänger | Fachliche Befunde nur an den Kontobesitzer; Monitor-Ausfall an aktive Administratoren. | Bestätigte Regel. |
| Wiederholte Meldungen | Schlüssel aus Konto und Fingerprint; gleicher Befund höchstens alle 24 Stunden, geänderter Befund sofort. | Keine stündliche Flut, aber ein bestehender Fehler kehrt nach dem Ausblenden zurück. |
| Zustellung des Abgleichs | Hinweis schreiben, zurücklesen und `NotifiedUtc` setzen in **einer** Transaktion. | `NotificationWriter` verschluckt Fehler. So gibt es bei Absturz weder Verlust noch Duplikat. |
| Protokollansicht | `list/accounts/reconciliation` und Detailliste `list/accounts/reconciliation/{entryId}` im vorhandenen Listen-Framework, nur lesend, ohne Suche. | Bestätigte kleine Ansicht; keine neue Seite nötig. |
| Restore | Das Protokoll wird bei `ClearUserDataAsync` nicht gelöscht. Ein Lauf im Backup ersetzt den vorhandenen; fehlt die Sektion, bleibt der vorhandene. | Präzedenz `PortfolioKpiConfiguration`. Ein altes Backup darf den Nachweis nicht löschen und keinen zweiten Lauf auslösen. |
| Ausfallerkennung | Getrennter `AccountIntegrityMonitorWatchdog`. | Ein hängender Monitor kann seinen Ausfall nicht selbst melden. |

### Datenschutzgrenzen

| Ort | Erlaubter Inhalt | Nicht erlaubt |
|---|---|---|
| Protokollsatz und Aggregatdetails | Kontoname, Beträge, Perioden, Rohtext unlesbarer Werte; nur für `OwnerUserId` aus dem Auth-Kontext lesbar | Zugriff durch andere Benutzer oder Administratoren, auch nicht über Kontofreigaben |
| Hinweis nach dem Abgleich | Anzahl geprüfter und nicht abgleichbarer Konten, korrigierter Salden und Periodenwerte; Hinweis auf eine unterbrochene Wiederherstellung | Beträge und Kontonamen; sie stehen im Protokoll |
| Hinweis des Monitors an den Besitzer | Kontoname, Saldodifferenz, Zahl abweichender Periodenwerte | Daten anderer Benutzer |
| Hinweis an Administratoren | Zeitpunkt der letzten erfolgreichen Prüfung, technische Störung | Benutzername, Benutzer-Id, Konto, Beträge, Anzahl der Befunde |
| Log, `LastErrorCode`, Task-Fehlertext | Lauf-, Benutzer- und Konto-Id, Anzahlen, Fehlercode | Beträge, Kontonamen, Rohtexte unlesbarer Werte, ungefilterte Ausnahmetexte |

## Programmabläufe

### Einführung und Start

1. `LegacySqliteDatabaseRecovery.ResumeInterruptedRecovery` arbeitet die Zustandstabelle der Legacy-Recovery ab. Ohne Zustandsdatei passiert nichts.
2. `Migrate()` legt die Tabellen und den offenen Marker an, bei Bedarf innerhalb der Legacy-Recovery.
3. `SchemaPatcher` ruft `EnsureBootstrapAsync` auf. Bei gesetztem `CompletedUtc` endet der Aufruf ohne Änderung.
4. `SchemaPatcher` stellt je Lauf mit Status ungleich `Completed` einen Task `AccountReconciliation` mit `allowDuplicate: false` ein, danach folgt die ergänzte Valuta-Prüfung.
5. Fehler in 3 oder 4 werden als `LogCritical` protokolliert und verhindern den Start nicht. Der Marker bleibt offen, und jeder spätere Rebuild oder Restore holt den Bootstrap zuerst nach.
6. Der Webserver startet. Vergleich und Korrektur laufen ausschließlich danach im `BackgroundTaskRunner`.

Beteiligte Klassen/Komponenten: `StartupTaskExtensions`, `LegacySqliteDatabaseRecovery`, `SchemaPatcher`, `IAccountReconciliationBaselineService`, `IBackgroundTaskManager`

| Prozessende | Persistenter Zustand | Fortsetzung beim nächsten Start |
|---|---|---|
| Während der Recovery | Zustandsdatei, Altdatei und/oder neue Datenbank | gemäß Zustandstabelle der Legacy-Recovery |
| Nach der Kopie, vor Löschen der Zustandsdatei | Neue Datenbank mit kopierten Daten | Mit Benutzern: neue Datenbank behalten (Z2); ohne Benutzer: Recovery neu (Z4) |
| Während der regulären Migration | EF-Historie, möglicherweise EF-Migrationssperre | Nicht durch diesen Schritt abgesichert; siehe „Seiteneffekte und Risiken“ |
| Nach Migration bzw. Recovery, vor Bootstrap | Marker offen | Bootstrap |
| Während des Bootstraps | Marker offen, keine Läufe | Bootstrap |
| Nach dem Bootstrap, vor oder während des Tasks | Läufe offen | Erneutes Enqueue |

### Legacy-Recovery fortsetzen

Ablauf in `Recover`:

1. Altdatenbank mit `wal_checkpoint(TRUNCATE)` abschließen, damit die Datei alle Daten enthält und kein `-wal` am alten Namen bleibt. Gelingt das nicht, bricht der Start ohne Änderung ab.
2. Eindeutigen Namen der Altdatei bestimmen und die Zustandsdatei `<Datenbank>.recovery-state` atomar schreiben: temporäre Datei, Flush, Umbenennen.
3. Altdatei umbenennen, neue Datenbank migrieren, Daten kopieren.
4. Zustandsdatei löschen. Scheitert nur das Löschen, wird es geloggt; der nächste Start räumt auf.
5. Bei einem behandelten Fehler stellt `TryRestoreOriginalFile` das Original zurück und löscht danach die Zustandsdatei. Scheitert das Zurückstellen, bleibt die Zustandsdatei erhalten.

`ResumeInterruptedRecovery` ordnet beide Datenbankdateien ein:

- **Legacy:** lesbar, Benutzertabellen, keine nutzbare EF-Historie. `__EFMigrationsLock` zählt nicht als Benutzertabelle.
- **Vollständig:** EF-Historie und mindestens ein Benutzer. `CopyData` ist eine einzige Transaktion; ein vorhandener Benutzer beweist daher, dass die Kopie abgeschlossen ist.
- **Unvollständig:** jede andere lesbare Datenbank, auch ohne Tabellen.
- **Fehlt** oder **nicht lesbar** (gesperrt, beschädigt).

Bei vorhandener Zustandsdatei gilt die erste zutreffende Zeile:

| Nr. | Datenbank am alten Ort | Altdatei laut Zustandsdatei | Entstehung | Aktion |
|---|---|---|---|---|
| Z1 | nicht lesbar | beliebig | Sperre oder Beschädigung | Nichts ändern, Start mit Meldung abbrechen |
| Z2 | vollständig | beliebig | Prozessende nach der Kopie; Zustandsdatei nicht löschbar | Datenbank behalten, Zustandsdatei löschen, normal starten |
| Z3 | Legacy | fehlt | Prozessende vor dem Umbenennen; Prozessende nach dem Zurückstellen; behandelter Fehler, dessen Zustandsdatei blieb | Original akzeptieren, Zustandsdatei löschen, Recovery neu beginnen |
| Z4 | fehlt, unvollständig oder Legacy | Legacy | Prozessende nach dem Umbenennen, während Migration oder Kopie oder beim Zurückstellen | Datenbank am alten Ort samt `-wal`/`-shm` entfernen, Altdatei abschließen und zurückstellen, Zustandsdatei löschen, Recovery neu beginnen |
| Z5 | fehlt oder unvollständig | fehlt | Nur durch äußeren Eingriff | Nichts ändern, Start abbrechen und erwarteten Dateinamen nennen |
| Z6 | fehlt, unvollständig oder Legacy | vorhanden, aber nicht Legacy oder nicht lesbar | Sperre, Beschädigung oder äußerer Eingriff | Nichts ändern, Start mit Meldung abbrechen |

- **Reihenfolge in Z4:** Die Altdatei wird geprüft, bevor etwas entfernt wird. Ein erneutes Prozessende führt nach dem Entfernen wieder zu Z4 und nach dem Zurückstellen zu Z3. Beide Wege sind beliebig oft wiederholbar.
- **Warum die Altdatei in Z4 Vorrang hat:** Sie existiert nur nach dem Umbenennen. Alles, was danach am alten Ort liegt, stammt vom abgebrochenen Versuch.
- **Unlesbare Zustandsdatei:** Ist die Datenbank am alten Ort „vollständig“ oder „Legacy“, wird die Zustandsdatei gelöscht und normal fortgefahren. Sonst bricht der Start ohne Änderung ab.
- **Ausweg bei Z1, Z5 und Z6:** Jeder Start prüft neu und läuft weiter, sobald die Datei lesbar ist oder wieder am genannten Ort liegt. Will der Betreiber bewusst ohne Altbestand beginnen, entfernt er Zustandsdatei und unvollständige Datenbank. Die Meldung beschreibt beide Wege; die Anwendung löscht dort nichts selbst.
- **Ohne Zustandsdatei** bleibt das heutige Verhalten unverändert.

Beteiligte Klassen/Komponenten: `LegacySqliteDatabaseRecovery`, `StartupTaskExtensions`

### Ausgangswerte erfassen

1. `EnsureCapturedAsync(userId, ct)` ruft `EnsureBootstrapAsync` auf und lädt den Lauf. Kein Lauf oder `Completed`: Ende.
2. Je Konto **ohne Protokollsatz**, sortiert nach Id: Schreibtransaktion öffnen, Saldo, Bank-Rohpostings und Bank-Aggregate lesen, vergleichen, Satz `Captured` und Details schreiben, Commit. Das gilt bei jedem Aufruf, bis der Lauf `Completed` ist.
3. Die Quelle ist `Existing`. Ist `RestoreStartedUtc` gesetzt, ist sie `InterruptedRestore`. Aggregatabweichungen werden dann nicht einzeln ausgewiesen, weil ein Restore die Aggregate erst am Ende aufbaut.
4. Ein Abbruch lässt fertige Sätze stehen; der nächste Aufruf ergänzt den Rest. Der eindeutige Index auf `RunId + AccountId` verhindert Duplikate.
5. Das Ergebnis nennt dem Aufrufer Konten mit unlesbarem Saldo und Konten ohne berechenbaren Sollwert.

Beteiligte Klassen/Komponenten: `AccountReconciliationBaselineService`, `AccountIntegrityComparer`

### Nicht erfassbare Werte

Jeder Lesefehler außer Sperr-, Ein-/Ausgabe- und Beschädigungsfehlern der Datenbank löst das Lesen der Einzelwerte als Text aus. Nur so lässt sich der defekte Wert benennen: Derselbe Parserfehler erscheint je nach Abfrage als `FormatException`, `OverflowException` oder `SqliteException`.

| Fall | Nachweis | Abgleich | Rebuild | Restore |
|---|---|---|---|---|
| E1 Sperre, voller Datenträger, Protokoll nicht schreibbar | Keiner möglich; Error-Log und Task-Fehler | Begrenzte Wiederholung bei Sperren, dann `Failed`; nächster Start wiederholt | Bricht vor dem Löschen ab | Bricht **vor** `ClearUserDataAsync` ab |
| E2 Aggregatwert unlesbar | Detail `Unreadable` mit Rohtext und Sollwert | Zeile per Id löschen, richtigen Wert anlegen, Satz `Completed` | Läuft; ersetzt die Zeile | Läuft |
| E3 Kontosaldo unlesbar | Satz mit leerem alten Saldo, Rohtext und Sollwert | Saldo set-basiert auf Sollwert setzen, Satz `Completed` | Läuft; setzt den Saldo set-basiert, bevor Konten geladen werden | Läuft |
| E4 Buchung unlesbar (Betrag oder Datum) | Satz mit altem Saldo, ohne neuen Wert und Differenz | Konto bleibt unverändert, Satz bleibt `Captured`, übrige Konten laufen weiter, Lauf endet `Failed` | Läuft für alle anderen Konten; Aggregate und Saldo dieses Kontos bleiben unverändert, der Task nennt die Anzahl | Läuft; ersetzt die Buchungen und löst damit den Fall |
| E5 Datenbankdatei beschädigt (`SQLITE_CORRUPT`, `SQLITE_NOTADB`) oder Konto-Id unlesbar | Keiner zuverlässig möglich; `LogCritical` | wie E1 | wie E1 | wie E1; Ausweg ist die Wiederherstellung der Datenbankdatei durch den Betreiber |

- Unlesbare Werte erscheinen im Protokoll als „nicht lesbar“, nie als 0. Differenz und `AppliedBalanceDelta` bleiben leer, wenn der alte Saldo fehlt.
- Der Rohtext ist auf 100 Zeichen begrenzt, nur für den Besitzer sichtbar und steht nie im Log.
- Bei unlesbarer Periode oder Datumsart bleiben diese Felder im Detail leer; der Rohtext nennt das defekte Feld.
- **E4 später lesbar:** Der nächste Aufruf ergänzt den Sollwert genau einmal; der alte Saldo bleibt unverändert.
- **E4 dauerhaft:** Jeder Start wiederholt den Lauf und meldet das Ergebnis. Rebuild und Restore bleiben möglich. Der Hinweis nennt die Wiederherstellung eines Backups als Ausweg.

Beteiligte Klassen/Komponenten: `AccountReconciliationBaselineService`, `AccountReconciliationService`, `PostingAggregateService`, `SetupImportService`

### Reconciliationslauf

1. `AccountReconciliationTaskExecutor` ruft `IAccountReconciliationService.RunAsync(userId, progress, ct)` auf. Der Service belegt `IUserMaintenanceGate`.
2. Kein Lauf oder `Completed`: Ende ohne Änderung. Sonst Status `Running` und `AttemptCount + 1`.
3. `EnsureCapturedAsync` für alle Konten.
4. Je Satz `Captured` mit vorhandenem Konto und Sollwert in einer Transaktion: Rohdaten neu lesen, `AdjustBalance(delta)` nur bei Abweichung, divergierende Aggregatzeilen korrigieren, `AppliedBalanceDelta` und `CorrectedUtc` setzen, Satz `Completed`, Commit. Für E2 bis E4 gilt die Tabelle „Nicht erfassbare Werte“.
5. Nachkontrolle der Konten mit Protokollsatz. Die Abschlusstransaktion prüft, dass kein vorhandenes Konto ohne Satz und kein Satz `Captured` eines vorhandenen Kontos übrig ist. Sätze `Captured` nicht mehr vorhandener Konten setzt sie auf `AccountRemoved`. Fehlen Sätze, beginnt der Ablauf wieder bei 3, höchstens dreimal.
6. `Completed` mit Anzahlen aus den Protokollsätzen oder `Failed` mit technischem Fehlercode (`DatabaseLocked`, `ProtocolNotWritable`, `TargetUnreadable`, `DatabaseDamaged`, `Unexpected`).
7. `AccountReconciliationNotifier` stellt den Hinweis in der Sprache des Benutzers zu. Schlüssel: `account-reconciliation:completed:{runId}` bzw. `account-reconciliation:failed:{runId}:{attempt}`.
8. Bei `Failed` wirft der Executor nach der Zustellung eine Ausnahme, die nur den Fehlercode enthält.
9. Bei Abbruch bleibt der Lauf `Running`.

Beteiligte Klassen/Komponenten: `AccountReconciliationTaskExecutor`, `AccountReconciliationService`, `AccountReconciliationNotifier`, `IUserMaintenanceGate`

### Rebuild bei offenem Lauf

1. Ein manueller oder automatischer `RebuildAggregates`-Task belegt den Gate und ruft `RebuildForUserAsync` auf.
2. `RebuildForUserAsync` ruft vor dem Löschen der Aggregate `EnsureCapturedAsync` auf.
3. Kann kein Nachweis gespeichert werden (E1, E5), schlägt der Rebuild mit verständlicher Meldung fehl; Salden und Aggregate bleiben unverändert. Bei E2 bis E4 läuft er gemäß Tabelle weiter.
4. Nach erfolgreichem Rebuild bleibt der Lauf offen. Der nächste Lauf findet konsistente Werte vor und schließt mit den ursprünglich erfassten Werten und `AppliedBalanceDelta = 0` ab.

Beteiligte Klassen/Komponenten: `RebuildAggregatesTaskExecutor`, `PostingAggregateService`, `AccountReconciliationBaselineService`

### Restore

1. `SetupImportService.ImportAsync` belegt den Gate und wartet dabei auf einen laufenden Abgleich.
2. Bei offenem Lauf werden **vor** `ClearUserDataAsync` alle Konten ohne Satz erfasst. Ist kein Nachweis speicherbar (E1, E5), bricht der Restore hier ab: Der Datenbestand ist unverändert, und die Meldung erklärt, dass der Restore wiederholt werden kann. Bei E2 bis E4 läuft er weiter.
3. Danach wird `RestoreStartedUtc` gespeichert, erst dann beginnt das Löschen.
4. Der Import legt jedes Konto bereits mit dem Saldo aus dem Backup an. Ein später abgebrochener Restore täuscht so keinen alten Saldo 0 vor. Die spätere Zuweisung der übrigen Felder bleibt.
5. Die Protokollsektionen werden als letzter Datenschritt in **einer** Transaktion übernommen. Bis dahin bleibt der vorhandene Lauf mit seinen Ausgangswerten bestehen.
6. Ist der Lauf danach offen, erfasst `CaptureRestoredAsync` die Konten ohne Satz mit Quelle `Restored` und leert `RestoreStartedUtc`. Erst dann startet der abschließende Rebuild. Ein Backup enthält keine Aggregate; für diese Sätze werden keine Aggregatabweichungen ausgewiesen.
7. `BackupService.ApplyAsync` stellt den Abgleich bei offenem Lauf nach **jedem** Ende erneut ein, auch nach Importfehler und Abbruch. Bei `Completed` geschieht nichts; ein noch gesetztes `RestoreStartedUtc` wird nach erfolgreichem Restore geleert.

| Unterbrechung (Prozessende oder Importfehler) | Persistenter Zustand | Fortsetzung |
|---|---|---|
| Vor oder während der ersten Erfassung | Daten unverändert, ein Teil der Sätze vorhanden | Erfassung ergänzt den Rest |
| Nach Schritt 3, während Löschen oder Import | Alte Sätze vollständig, `RestoreStartedUtc` gesetzt, ein Teil der neuen Konten | Nächster Lauf oder Rebuild erfasst neue Konten als `InterruptedRestore`; offene alte Sätze werden beim Abschluss `AccountRemoved` |
| Während `CaptureRestoredAsync` | wie oben, Import vollständig | Rest wird vorsichtig als `InterruptedRestore` gekennzeichnet |
| Während des abschließenden Rebuilds | Alle Konten erfasst | Abgleich stellt Salden und Bank-Aggregate her; der Restore selbst gilt als fehlgeschlagen |

Nach einem unterbrochenen Restore schließt der Lauf mit den vorhandenen Daten ab. Hinweis und Protokoll sagen ausdrücklich, dass eine Wiederherstellung unvollständig blieb und wiederholt werden sollte. Der Abgleich ergänzt keine fehlenden Buchungen.

Beteiligte Klassen/Komponenten: `SetupImportService`, `BackupService`, `AccountReconciliationBaselineService`, `IUserMaintenanceGate`

### Integritätsprüfung

1. `AccountIntegrityMonitor` wartet die Startverzögerung ab und startet je Intervall einen Durchlauf mit Zeitlimit.
2. Je Benutzer: Belegung und Zähler des Gates sowie wartende oder laufende Tasks der Typen `AccountReconciliation`, `BackupRestore`, `RebuildAggregates` und `CreateDemoData` prüfen, messen, erneut prüfen. Bei Überlappung wird der Benutzer aufgeschoben.
3. Nach 60 s folgt die zweite Messung für alle Benutzer mit Befund oder Aufschub.
4. `AccountIntegrityNotifier` schreibt je Konto mit bestätigtem Befund einen Hinweis mit Schlüssel `account-integrity:{accountId}:{fingerprint}`.
5. Nicht zugestellte Abgleich-Ergebnisse werden nachgeholt. Ein offener Lauf ohne wartenden oder laufenden Task wird einmal je Versuch als unterbrochen gemeldet: `account-reconciliation:interrupted:{runId}:{attempt}`. Bei `Failed` genügt die bereits zugestellte Fehlermeldung.
6. Auch Konten mit offenem Lauf ohne aktiven Task werden geprüft; ein fehlgeschlagener Lauf macht den Monitor nicht blind.
7. Ein Fehler bei einem Benutzer hält die übrigen nicht auf, macht den Durchlauf aber nicht erfolgreich. Nur ein erfolgreicher Durchlauf aktualisiert `LastCompletedUtc`. Der dritte Aufschub desselben Benutzers in Folge gilt ebenfalls als nicht erfolgreich.
8. Kehrt eine Prüfung trotz Zeitlimit nicht zurück, startet für sie keine zweite; der Durchlauf gilt als nicht erfolgreich.

Beteiligte Klassen/Komponenten: `AccountIntegrityMonitor`, `AccountIntegrityCheckService`, `AccountIntegrityNotifier`, `AccountIntegrityMonitorState`

### Ausbleibender Monitorlauf

1. Der Watchdog prüft alle 5 Minuten das Alter von `LastCompletedUtc`, ersatzweise des Dienststarts.
2. Bei mehr als 75 Minuten schreibt er `LogCritical` und je aktivem Administrator einen Hinweis `account-integrity-monitor:stalled`, höchstens alle 24 Stunden je Ausfall.
3. Der nächste erfolgreiche Durchlauf beendet den Ausfall und wird geloggt.

Beteiligte Klassen/Komponenten: `AccountIntegrityMonitorWatchdog`, `AccountIntegrityMonitorState`, `INotificationWriter`

### Anzeige

1. `HomeNotifications` zeigt den Hinweis. Eine gemeinsame Zielfunktion bestimmt, ob die Öffnen-Schaltfläche erscheint und wohin sie führt.
2. `account-reconciliation:*` öffnet `list/accounts/reconciliation?back=…`, `account-integrity:{accountId}:*` öffnet `card/accounts/{accountId}?back=…`. Beide Ziele sind relativ. Die Watchdog-Meldung und unbekannte Schlüssel haben kein Ziel und keine Schaltfläche.
3. Die Protokollliste zeigt Konto, Quelle, alten Saldo, neuen Saldo, Differenz, Periodenwerte nach Art („falsch“, „fehlend“, „überzählig“, „nicht lesbar“), Status und Zeitpunkt; Konten mit Abweichung stehen zuerst. Eine Zusammenfassung nennt Laufstatus und Anzahlen und erklärt, dass die Werte zum Zeitpunkt der Erfassung gelten. Sie benennt nicht abgleichbare Konten und eine unterbrochene Wiederherstellung.
4. Ein Klick auf eine Zeile öffnet die Detailliste der Periodenwerte. Ohne Korrekturen steht dort „Keine Periodenwerte berichtigt“.
5. Ohne Lauf erklärt die Protokollliste, dass für diesen Benutzer kein Abgleich erforderlich war.
6. Ribbon der Protokollansichten: nur `Navigation` mit Zurück an Position 0. Ribbon der Kontenliste: „Abgleichsprotokoll“ in `Ribbon_Group_Linked` nach den bestehenden Gruppen.

Beteiligte Klassen/Komponenten: `HomeNotifications`, `ListPage`, `AccountReconciliationListViewModel`, `AccountReconciliationAggregateListViewModel`, `AccountReconciliationController`

## Wiederanlauf, Idempotenz und Race-Bedingungen

| Situation | Verhalten | Nachweis |
|---|---|---|
| Buchung während Erfassung oder Korrektur | SQLite serialisiert die Schreiber; die Buchung wartet kurz und bleibt erhalten | F11 |
| Buchung mit früher geladenem Konto | Nachkontrolle korrigiert innerhalb des Laufs; danach würde der Monitor melden | F11, zweite Variante |
| Rebuild nach fehlgeschlagenem Lauf | Ausgangswerte sind erfasst und bleiben unverändert | F12 |
| Rebuild, bevor je ein Lauf begann | Rebuild erfasst selbst zuerst | F12 |
| Direkter Restore während des Abgleichs | Gate serialisiert | F10 |
| Restore bei offenem Lauf unterbrochen | `RestoreStartedUtc` bleibt gesetzt; fehlende Konten werden nachträglich erfasst | F16, F17 |
| Dauerhaft unlesbarer Wert | Nachweis, danach gemäß E2 bis E4 | F18 |
| Protokoll nicht schreibbar | Rebuild und Restore ändern nichts und sind wiederholbar | F19 |
| Mehrfacher Start oder doppelter Task | `allowDuplicate: false`, eindeutiger Lauf je Benutzer, `Completed` ist endgültig | Servicetest, F2 |
| Prozessende vor, während und nach dem Commit | Alles oder nichts je Konto; Fortsetzung bei Konten ohne Satz und Sätzen `Captured` | F1, F3, F6 |
| Prozessende zwischen Abschluss und Hinweis | `NotifiedUtc` leer; der Monitor stellt genau einmal zu | F7 |
| Executor und Monitor stellen gleichzeitig zu | `NotifiedUtc` wird innerhalb der Schreibtransaktion erneut gelesen | Notifier-Test |
| Konto gelöscht, umbenannt oder neu | gemäß Tabelle „Umgang mit fehlenden Objekten“ | Servicetests |
| Benutzer gelöscht | Cascade entfernt Lauf und Sätze; der Task endet ohne Fehler | Servicetest |

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `AccountReconciliationStatus` | Enum, `Shared/Dtos/Accounts/` | `Pending`, `Running`, `Completed`, `Failed` |
| `AccountReconciliationEntryStatus` | Enum, `Shared/Dtos/Accounts/` | `Captured`, `Completed`, `AccountRemoved` |
| `AccountReconciliationBaselineSource` | Enum, `Shared/Dtos/Accounts/` | `Existing`, `Restored`, `InterruptedRestore` |
| `AggregateDeviationKind` | Enum, `Shared/Dtos/Accounts/` | `WrongAmount`, `Missing`, `Surplus`, `Unreadable` |
| `AccountReconciliationBootstrap` | Datenmodellklasse, `Domain/Accounts/` | Installationsweiter Marker: `Id`, `CompletedUtc`, `RunCount`. XML-Dokumentation erklärt den fehlenden Benutzerbezug. |
| `AccountReconciliationRun` | Datenmodellklasse, `Domain/Accounts/` | Lauf je Benutzer: `OwnerUserId`, `Status`, `AttemptCount`, `RestoreStartedUtc`, `StartedUtc`, `FinishedUtc`, `AccountCount`, `BalanceDeviationCount`, `AggregateDeviationCount`, `UnresolvedAccountCount`, `LastErrorCode`, `NotifiedUtc` |
| `AccountReconciliationEntry` | Datenmodellklasse, `Domain/Accounts/` | `OwnerUserId`, `RunId`, `AccountId`, `AccountName`, `PreviousBalance` (null = nicht lesbar), `PreviousBalanceRaw`, `NewBalance` (null = Sollwert nicht lesbar), `Difference`, `WrongAggregateCount`, `MissingAggregateCount`, `SurplusAggregateCount`, `UnreadableAggregateCount`, `LargestAggregateDifference`, `BaselineSource`, `Status`, `CapturedUtc`, `CorrectedUtc`, `AppliedBalanceDelta` |
| `AccountReconciliationAggregateEntry` | Datenmodellklasse, `Domain/Accounts/` | `OwnerUserId`, `EntryId`, `DateKind`, `Period`, `PeriodStart`, `Kind`, `PreviousAmount` (null = Zeile fehlte oder nicht lesbar), `RawValue`, `NewAmount`, `Difference`. `DateKind`, `Period`, `PeriodStart` und `NewAmount` dürfen nur bei `Unreadable` leer sein. |
| `IAccountReconciliationBaselineService` / `AccountReconciliationBaselineService` | Interface `Application/Accounts/`, Klasse `Infrastructure/Accounts/` | `EnsureBootstrapAsync`, `EnsureCapturedAsync`, `CaptureRestoredAsync` |
| `IAccountReconciliationService` / `AccountReconciliationService` | Interface `Application/Accounts/`, Klasse `Infrastructure/Accounts/` | `RunAsync` und owner-gefilterte Leseabfragen |
| `AccountIntegrityComparer` | Interne Klasse, `Infrastructure/Accounts/` | Gemeinsamer Drei-Ebenen-Vergleich |
| `AccountBaselineCaptureResult` | Record, `Application/Accounts/` | Konten mit unlesbarem Saldo und Konten ohne Sollwert |
| `IAccountIntegrityCheckService` / `AccountIntegrityCheckService` | Interface `Application/Accounts/`, Klasse `Infrastructure/Accounts/` | Lesende Prüfung je Benutzer |
| `AccountIntegrityFinding` | Record, `Application/Accounts/` | Befund je Konto mit Fingerprint |
| `IUserMaintenanceGate` / `UserMaintenanceGate` | Interface `Application/`, Klasse `Infrastructure/Common/`, Singleton | Exklusive Belegung je Benutzer, Belegungsstatus und Zähler |
| `AccountReconciliationTaskExecutor` | Klasse, `Web/Services/Accounts/` | Task-Ausführung und Fortschritt |
| `AccountReconciliationNotifier` | Klasse, `Web/Services/Accounts/` | Abschluss-, Fehler- und Unterbrechungsmeldung |
| `AccountIntegrityNotifier` | Klasse, `Web/Services/Accounts/` | Divergenzmeldung mit 24-Stunden-Regel |
| `AccountIntegrityMonitor` | `BackgroundService`, `Web/Services/Accounts/` | Periodischer Durchlauf |
| `AccountIntegrityMonitorState` | Singleton, `Web/Services/Accounts/` | Laufzustand für den Watchdog |
| `AccountIntegrityMonitorWatchdog` | `BackgroundService`, `Web/Services/Accounts/` | Ausfallmeldung |
| `AccountIntegrityMonitorOptions` | Optionsklasse, `Web/Services/Accounts/` | Validierte Konfiguration |
| `AccountReconciliationRunDto`, `AccountReconciliationEntryDto`, `AccountReconciliationAggregateEntryDto` | Records, `Shared/Dtos/Accounts/` | Lesevertrag der Protokollansicht |
| `AccountReconciliationController` | Controller, `Web/Controllers/` | `GET api/accounts/reconciliation`, `…/entries`, `…/entries/{entryId}/aggregates` |
| `AccountReconciliationListViewModel`, `AccountReconciliationListItem` | `Web/ViewModels/Accounts/` | Protokollliste |
| `AccountReconciliationAggregateListViewModel`, `AccountReconciliationAggregateListItem` | `Web/ViewModels/Accounts/` | Detailliste der Periodenwerte |
| `AccountReconciliationSummary` | Razor-Komponente, `Web/Components/Accounts/` | Zusammenfassung als eingebettetes Panel nach der Liste |

## Änderungen an bestehenden Klassen

### `BackgroundTaskType` (Enum)

- **Neue Eigenschaften:** Mitglied `AccountReconciliation`, am Ende angefügt.

### `AppDbContext` (DbContext)

- **Neue Eigenschaften:** `AccountReconciliationBootstraps`, `AccountReconciliationRuns`, `AccountReconciliationEntries`, `AccountReconciliationAggregateEntries`.
- **Geänderte Methoden:** `OnModelCreating`: `HasData` für den Marker; eindeutige Indizes auf `OwnerUserId` (Lauf), `RunId + AccountId` (Satz) und `EntryId + DateKind + Period + PeriodStart` (Detail); Beträge mit Präzision 18,2; Cascade Benutzer → Lauf → Satz → Detail; kein FK auf `Accounts`. `ClearUserDataAsync`: nur begründender Kommentar, Schrittzahl bleibt 28.

### `LegacySqliteDatabaseRecovery` (statische Klasse)

- **Neue Methoden:** `ResumeInterruptedRecovery` — setzt die Zustandstabelle Z1 bis Z6 um. Interne Hilfen: Einordnung einer Datenbankdatei, Abschluss per Checkpoint, Lesen und atomares Schreiben der Zustandsdatei, Entfernen einer Datenbank samt `-wal`/`-shm`.
- **Geänderte Methoden:** `Recover` und `TryRestoreOriginalFile` gemäß „Legacy-Recovery fortsetzen“; `RenameToLegacyFile` trennt Namensbestimmung und Umbenennen, die öffentliche Signatur bleibt. `IsUserTable` nimmt `__EFMigrationsLock` aus. `CopyData` nimmt die Markertabelle aus und loggt dies.

### `StartupTaskExtensions` (statische Klasse)

- **Geänderte Methoden:** `ApplyMigrationsAndSeed` ruft `ResumeInterruptedRecovery` als ersten Datenbankschritt auf.

### `SchemaPatcher` (statische Klasse)

- **Neue Methoden:** `EnqueuePendingReconciliationsAsync`; kein Schema-SQL.
- **Geänderte Methoden:** `RunPostMigrationPatchesAsync` führt Bootstrap und Enqueue vor der Valuta-Prüfung aus und ergänzt deren Bedingung.

### `PostingAggregateService` (Klasse)

- **Geänderte Methoden:** `RebuildForUserAsync` erfasst zuerst die Ausgangswerte. Der neue Konstruktorparameter ist optional; ohne Übergabe wird der Schutz auf demselben `DbContext` erzeugt, damit kein ungeschützter Weg entsteht. Eine bereits offene Transaktion des Aufrufers wird mitbenutzt, weil eine zweite Verbindung sich daran selbst blockieren würde. Bei E4 werden Bank-Buchungen, Aggregate und Saldo des betroffenen Kontos ausgenommen; bei E3 wird der Saldo per `ExecuteUpdateAsync` gesetzt. Der Vergleich nutzt das bereits interne `GetPeriodStart` mit.

### `RebuildAggregatesTaskExecutor` (Klasse)

- **Geänderte Methoden:** `ExecuteAsync` belegt `IUserMaintenanceGate` und meldet die Zahl der wegen unlesbarer Buchungen ausgelassenen Konten.

### `BackupService` / `SetupImportService` (Klassen)

- **Geänderte Methoden:** `BuildBackupDataAsync`, `ApplyAsync`, `ImportAsync` und `ImportVersion3` gemäß „Restore“ und „Backup und Restore“.
- **Konstruktor `SetupImportService`:** Am Ende kommen `IAccountReconciliationBaselineService?` und `IUserMaintenanceGate?` hinzu, beide optional. Bestehende direkte Aufrufe in Tests bleiben übersetzbar. Ohne Übergabe nutzt der Service eine Erfassung auf demselben `DbContext` und einen eigenen Gate. Er erfasst also immer; die prozessweite Serialisierung bietet nur der übergebene Singleton.
- **Produktiver Weg:** `BackupService.ApplyAsync` erzeugt den Importer weiter mit `new`, löst beide Dienste aber mit `GetRequiredService` aus seinem Scope auf und übergibt sie. Der Gate ist als Singleton registriert, also dieselbe Instanz wie bei Abgleich, Rebuild-Executor und Monitor. Fehlt die Registrierung, scheitert der Restore vor jeder Änderung. `ISetupImportService` aus dem Container erhält beide automatisch.
- **Testauswirkung:** Testklassen, die `ApplyAsync` mit eigenem `ServiceProvider` aufrufen, registrieren beide Dienste über die gemeinsame Hilfe `ReconciliationTestServices` (`FinanceManager.Tests/TestHelpers/`).

### `BackgroundTaskExtensions` / `ServiceCollectionExtensions` (statische Klassen)

- **Geänderte Methoden:** `AddBackgroundTasks` registriert den Executor; `AddInfrastructure` registriert die neuen Services als Scoped und den Gate als Singleton.
- **Neue Methoden:** `AddAccountIntegrityServices` registriert Monitor, Watchdog, Zustand, Notifier und Optionen.

### `HomeNotifications` (Razor-Komponente)

- **Geänderte Methoden:** `NavigateToEventAsync` nutzt eine gemeinsame Zielfunktion mit der Schaltfläche; neue Präfixe.

### `ListViewModelFactory`, `ListPage` (Klasse, Razor-Seite)

- **Geänderte Methoden:** `Create` und `GetKindTitle` unterstützen `accounts/reconciliation` mit optionaler Satz-Id.

### `BankAccountListViewModel` (Klasse)

- **Geänderte Methoden:** `GetRibbonRegisterDefinition` ergänzt das Register `LinkedInfo` mit der Aktion „Abgleichsprotokoll“.

### `IApiClient` / `ApiClient` (Interface, partielle Klasse)

- **Neue Methoden:** `AccountReconciliation_GetRunAsync`, `AccountReconciliation_ListEntriesAsync`, `AccountReconciliation_ListAggregatesAsync` in `ApiClient.AccountReconciliation.cs`.

## Datenbankmigrationen

| Migrationsname | Betroffene Tabellen/Spalten | Beschreibung der Änderung |
|----------------|----------------------------|---------------------------|
| `AddAccountReconciliation` | `AccountReconciliationBootstraps`, `AccountReconciliationRuns`, `AccountReconciliationEntries`, `AccountReconciliationAggregateEntries` | Tabellen, Indizes, FKs und die von EF erzeugte Seed-Zeile des Markers |

- Erzeugung ausschließlich mit `dotnet ef migrations add AddAccountReconciliation --project FinanceManager.Infrastructure --startup-project FinanceManager.Web --context AppDbContext --output-dir Migrations`. Vorher `ConnectionStrings__Default` auf eine Wegwerf-Datei setzen. Der Befehl braucht keine vorhandene und keine produktive Datenbank.
- Die generierten Dateien bleiben **unverändert**: kein `migrationBuilder.Sql`, keine Handänderung an Designer oder Snapshot.
- Die Migration ändert keine Salden und Aggregate. Angewendet wird sie beim Start durch das vorhandene `Migrate()`.
- Die Seed-Werte des Markers dürfen später nicht geändert werden. EF würde sonst eine `UpdateData`-Operation erzeugen und den Marker zurücksetzen. Ein Kommentar am Mapping und ein Test sichern das ab.

## Backup und Restore

| Persistiertes Artefakt | Export | Import | Altes Backup ohne Sektion |
|---|---|---|---|
| `AccountReconciliationRun`, alle Felder mit `Id`, `CreatedUtc`, `ModifiedUtc` | `AccountReconciliationRunBackupDto`, Sektion `AccountReconciliationRuns` | `TryGetProperty`-Guard; Besitzer ist immer der importierende Benutzer; `Running`/`Failed` werden `Pending`; bei offenem Lauf gilt `RestoreStartedUtc` des laufenden Restores | Vorhandener Lauf bleibt |
| `AccountReconciliationEntry`, alle Felder wie oben | `AccountReconciliationEntryBackupDto`, Sektion `AccountReconciliationEntries` | Guard; `RunId` auf den importierten Lauf, `AccountId` über `accountMap`; ohne Treffer bleiben Snapshot und alte Id, der Abschluss setzt offene Sätze auf `AccountRemoved` | Vorhandene Sätze bleiben |
| `AccountReconciliationAggregateEntry`, alle Felder wie oben | `AccountReconciliationAggregateEntryBackupDto`, Sektion `AccountReconciliationAggregateEntries` | Guard; `EntryId` auf den importierten Satz, Details ohne Satz werden übersprungen und geloggt | Vorhandene Details bleiben |
| `AccountReconciliationBootstrap` | `AccountReconciliationBootstrapBackupDto`, Sektion `AccountReconciliationBootstrap` | Bewusst **nicht** übernommen: Der Marker gilt installationsweit; ein Benutzer-Backup darf andere Benutzer nicht beeinflussen. Präzedenz: exportierte, nicht importierte MCP-Sektionen | Ohne Wirkung |

- Alle Parameter der Backup-Records außer den Identitätsfeldern erhalten Default-Werte, auch später ergänzte.
- Keine der Sektionen steht in `RequiredDataProperties`. Die Backup-Version bleibt 3, `AllowedBackupVersions` bleibt unverändert. Ältere Backups der Version 3 bleiben einlesbar; nicht erlaubte Versionen werden wie bisher abgelehnt.
- **Ersetzender Restore:** Der Lauf aus dem Backup ersetzt vorhandenen Lauf, Sätze und Details. Das gilt auch, wenn der vorhandene Lauf offen ist: Der Anwender hat dann den gesamten Datenbestand ausgetauscht. Die Anwenderhilfe weist darauf hin.
- **Zusammenführender Import:** Die Sektionen werden nur übernommen, wenn der Benutzer noch keinen Lauf hat. Ein `Completed`-Lauf wird nie wieder geöffnet.
- Bei Id-Kollision mit einem anderen Besitzer wird eine neue Id vergeben; abhängige Verweise folgen ihr.
- Hinweise mit `account-integrity:{accountId}:…` erhalten beim Import die neue Konto-Id. Ohne Zuordnung wird der Schlüssel entfernt, damit keine wirkungslose Schaltfläche entsteht.
- Die Sektionen bilden einen gemeinsamen Importschritt; `Total` in `ImportVersion3` steigt von 43 auf 44.
- Ein Backup des Standes vor diesem Schritt wird mit synthetischen Daten **vor der ersten Modelländerung** erzeugt und als Testdatei versioniert. So prüft der Test ein echtes altes Format und kein nachträglich gekürztes neues.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `OwnerUserId`, `RunId`, `EntryId`, `AccountId` | `Guards.NotEmpty` im Konstruktor | Ausnahme, kein Satz |
| Ausgangswerte eines Satzes | Nach der Anlage unveränderlich. Einzige Ausnahme: Ein fehlender Sollwert wird genau einmal ergänzt. | Domain-Ausnahme bzw. Domaintest |
| Statusübergänge | `Completed` ist bei Lauf und Satz endgültig; `AccountRemoved` ebenso. Ein Lauf mit offenem Satz eines vorhandenen Kontos wird nicht `Completed`. | Domain-Ausnahme |
| `Difference` | Neuer minus alter Wert; null, wenn ein Wert nicht lesbar ist | nicht von außen setzbar |
| `PreviousBalanceRaw`, `RawValue` | Nur bei unlesbarem Wert gesetzt, höchstens 100 Zeichen | Text wird gekürzt |
| `AccountName` | Nicht leer | Ersatztext „Unbenanntes Konto“, damit die Erfassung nicht scheitert |
| Monitor-Optionen | Verzögerung ≥ 0, übrige Werte > 0, `ConfirmationDelaySeconds` kleiner als das abgeleitete Zeitlimit | Start scheitert mit eindeutiger Optionsmeldung |
| Protokollabfragen | `skip >= 0`, `take` 1 bis 200; Benutzer nur aus dem Auth-Kontext | HTTP 400, 401; fremde Satz-Id 404 |

## Konfigurationsänderungen

Abschnitt `Workers:AccountIntegrityMonitor` in `FinanceManager.Web/appsettings.json`:

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `Enabled` | bool | `true` | Monitor und Watchdog; in fachfremden Testhosts aus. `false` wird beim Start als Warnung geloggt. |
| `InitialDelaySeconds` | int | `120` | Erste Prüfung nach dem Start |
| `IntervalSeconds` | int | `3600` | Prüfintervall |
| `ConfirmationDelaySeconds` | int | `60` | Abstand zur zweiten Messung |
| `StallToleranceSeconds` | int | `900` | Zuschlag bis zum Ausfallalarm |

Abgeleitet statt konfigurierbar: Zeitlimit eines Durchlaufs einschließlich zweiter Messung = ⅔ der Toleranz (600 s), Watchdog-Takt = ⅓ der Toleranz, höchstens 300 s. Die 24-Stunden-Regel ist eine Konstante. Sekundenwerte erlauben kurze reale Testläufe.

Der Abgleich hat keinen Schalter. Bei `BackgroundTasks:Enabled=false` bleibt er in der Queue; der Monitor schiebt den Benutzer auf, und nach dem dritten Aufschub in Folge greift der Ausfallalarm.

## Lokalisierung

Alle neuen Texte kommen in `Pages.de.resx` und `Pages.en.resx`, weil Executors, Listen, Ribbon und `HomeNotifications` bereits `IStringLocalizer<Pages>` verwenden:

- Hinweistitel und -texte: Abschluss mit und ohne Abweichung, Fehler, Unterbrechung, Divergenz, Monitor-Ausfall
- Taskname `Bgt_Type_AccountReconciliation`, Fortschrittstexte, Fehlermeldung des verweigerten Rebuilds
- Seitentitel, Spalten, Zusammenfassung, Leerzustände, Ribbon-Aktion
- `EnumType_*`-Texte der vier neuen Enums
- fehlender Bestandsschlüssel `Open`
- Texte für „nicht lesbar“, nicht abgleichbare Konten, unterbrochene Wiederherstellung, abgebrochenen Restore und unbenanntes Konto

Hintergrundtexte verwenden `User.PreferredLanguage`, sonst Deutsch; die Kultur wird danach zurückgesetzt. Beträge und Daten werden in dieser Kultur formatiert. `EnumCoverageTests` erhält `BackgroundTaskType.AccountReconciliation` und alle Werte der vier neuen Enums. Ein Test vergleicht die neuen Schlüssel beider Sprachen.

## Datenflusskette

Alle Zeilen sind bis zur Ausführung **unbewiesen**. Ohne andere Angabe ist die Abnahme dieses Schritts zuständig.

| Glied / Übergang | Besitzerrolle | Beobachtbarkeit | Ausfallsignatur | Eskalationsempfänger | Realer Beweisweg | Status / Zuständigkeit |
|---|---|---|---|---|---|---|
| G1 Bereitstellung der Version | Betreiber | Versionsangabe | Alte Version aktiv | Betreiber | Pre-Release auf dem Zielsystem | unbewiesen / Projektschritt 7 |
| Ü1 Bereitstellung → Migration | Betreiber / Entwicklung | Migrationslog | Start bricht mit Fehler ab | Betreiber | Start mit DB auf vorherigem Migrationsstand | unbewiesen |
| G2 Legacy-Recovery | Entwicklung | Recovery-Log, Zustandsdatei | Startabbruch; leere DB wäre der Fehlerfall | Betreiber | Prozess-Kill während der Recovery und alle Zustände Z1 bis Z6 (F13) | unbewiesen |
| G3 Bootstrap-Marker und Läufe | Entwicklung | Markerzeile, Laufzahl | `LogCritical`, Marker offen | Betreiber über Log | Zeilen nach dem Start zurücklesen; F14 | unbewiesen |
| Ü2 Startanker → Queue | Entwicklung | Enqueue-Log | Lauf bleibt `Pending` | Kontobesitzer: Unterbrechungsmeldung | Task-Id mit Benutzer korrelieren | unbewiesen |
| G4 Nicht blockierter Start | Entwicklung | Health-Antwort | Zeitüberschreitung | Betreiber | Health antwortet bei angehaltenem Lauf | unbewiesen |
| Ü3 Queue → Executor | Entwicklung | Taskstatus | Dauerhaft wartender Task | Administrator: Ausfallalarm | Echter `BackgroundTaskRunner` | unbewiesen |
| G5 Ausgangswerte erfasst | Entwicklung | Ein Satz je Konto, `LastErrorCode`, Zahl nicht abgleichbarer Konten | Rebuild oder Restore verweigert, Error-Log | Kontobesitzer: Task- und Fehlermeldung | F12, F16 bis F19: Werte zurücklesen | unbewiesen |
| G6 Korrektur Saldo und Aggregate | Entwicklung | Satz `Completed`, `AppliedBalanceDelta` | `Failed`, Error-Log | Kontobesitzer: Fehlermeldung | Bekannte Divergenzen exakt zurücklesen; F3 | unbewiesen |
| G7 Laufabschluss | Entwicklung | `Completed` und Anzahlen | Hängt in `Running` | Kontobesitzer: Unterbrechungsmeldung | Laufzeile nach realem Durchlauf | unbewiesen |
| Ü4 Abschluss → Hinweis | Entwicklung | `NotifiedUtc` | Bleibt leer | Betreiber über Log; Monitor stellt nach | F7 | unbewiesen |
| G8 Persistenter Hinweis | Entwicklung | Notification-Zeile | Zeile fehlt | wie Ü4 | Text, Empfänger und Schlüssel zurücklesen | unbewiesen |
| Ü5 Hinweis → Browser | Entwicklung / Anwender | Hinweis sichtbar | Leere Liste, getrennte Verbindung | Anwender an Betreiber | Anmeldung als Besitzer; F15 | unbewiesen |
| G9 Protokollansicht | Anwender | Alte/neue Werte, Details | Leere oder falsche Zeilen | Anwender an Betreiber | Öffnen klicken, Werte mit DB vergleichen | unbewiesen |
| G10 Laufende Buchungsmutation | Anwender / Entwicklung | Drei Ebenen gleich | Monitorbefund | Kontobesitzer | Echte Buchung und Storno, danach Monitorlauf | unbewiesen |
| Ü6 Zeitgeber → Monitor | Entwicklung | Start-/Endlog, `LastCompletedUtc` | Alter > 75 Minuten | Administrator | Drei reale Durchläufe im Standardintervall | unbewiesen |
| G11 Drei-Ebenen-Vergleich | Entwicklung | Befundzahl im Log | Kein Befund trotz Divergenz: **keine Ausfallsignatur im Betrieb** | keiner; akzeptierte Restlücke | Lokal Saldo und Aggregat getrennt verändern | unbewiesen; Restlücke akzeptiert |
| Ü7 Befund → Hinweis → Anwender | Entwicklung / Anwender | Hinweis zum Konto | Error-Log, Durchlauf nicht erfolgreich | Administrator: Ausfallalarm | Manipulation bis zur Browseranzeige | unbewiesen |
| G12 Watchdog | Entwicklung / Administrator | Admin-Hinweis, `LogCritical` | Beides fehlt | Betreiber | Kurzintervall im Browser und Standardintervall im Gatter | unbewiesen |
| G13 Backup → Restore → Protokoll | Anwender / Entwicklung | Protokoll nach Restore | Protokoll fehlt | Kontobesitzer: Restore-Status | Roundtrip, echtes altes Backup, unterbrochener Restore (F16, F17) | unbewiesen |
| G14 Gesamtkette mit echtem Bestand | Betreiber / Projektagent | Protokoll und Hinweis am Zielsystem | Fehlen | Betreiber | Prüfung im Pre-Release | unbewiesen / Projektschritt 7 |

## Fehler-Injektionen

Alle Injektionen laufen in eigenen Testprozessen mit Wegwerf-Datenbank. „Kurzintervall“ bedeutet: Start 1 s, Intervall 5 s, zweite Messung 1 s, Toleranz 9 s.

| ID | Behauptung | Injektion | Erwartung und Frist | Beobachter |
|---|---|---|---|---|
| F1 | Abgleich setzt nach Prozessende fort | 300 Konten; nach dem ersten abgeschlossenen Satz per `SqliteWriteLock` anhalten, Serverprozess hart beenden, Sperre lösen, neu starten. Kommt die Sperre zu spät, wird der Versuch verworfen, höchstens dreimal. | `Completed` binnen 60 s nach Start; frühere Sätze unverändert, je Konto ein Satz, ein Hinweis | Prozess-E2E |
| F2 | Wirt-Neustart verliert keinen Auftrag (Simulation) | Ohne Runner starten, Prozessbaum bei `Pending` beenden, Kaltstart mit Runner | Lauf binnen 60 s abgeschlossen | Prozess-E2E |
| F3 | Korrektur und Protokoll sind atomar | Fehler nach der Korrektur, vor dem Commit | Saldo, Aggregate und Satz unverändert; nächster Lauf korrigiert | Servicetest mit Datei-SQLite |
| F4 | Kurzzeitige DB-Sperre wird überstanden | `SqliteWriteLock` 8 s halten | Lauf endet binnen 30 s `Completed` | Servicetest mit Datei-SQLite |
| F5 | Dauerhafte DB-Störung bleibt nicht still | Sperre 60 s halten, danach lösen; Kurzintervall | Error-Log und Task `Failed` binnen 45 s; Unterbrechungsmeldung binnen 20 s nach dem Lösen | Integrationstest mit Datei-SQLite |
| F6 | Abbruch hinterlässt fortsetzbaren Stand | `CancellationToken` je einmal während Erfassung und Korrektur | Fertige Konten bleiben, Rest folgt im nächsten Lauf | Servicetest |
| F7 | Hinweisverlust wird erkannt | Fehler beim Speichern der Notification; zusätzlich Prozessende-Zustand nach `Completed` | `NotifiedUtc` leer; nächster Durchlauf stellt binnen 20 s genau einmal zu | Integrationstest |
| F8 | Monitorfehler stoppt weder Anwendung noch andere Benutzer | Unlesbarer Aggregatbetrag bei Benutzer A, der nach dem Bootstrap angelegt wurde und keinen Lauf hat | Benutzer B wird im selben Durchlauf geprüft, Health antwortet binnen 2 s | Integrationstest |
| F9 | Hängender Monitor wird gemeldet | Prüfung ignoriert den Abbruch; Kurzintervall | Admin-Hinweis binnen 30 s | Integrationstest |
| F10 | Rebuild und Restore lösen weder Fehlalarm noch Zwischenstandsprotokoll aus | Messung und Abgleich während Rebuild-Task und während direktem Restore | Kein Hinweis; Abgleich wartet auf den Gate; spätere Messung binnen 20 s erfolgreich | Integrationstest |
| F11 | Parallele Buchung geht nicht verloren | Buchung und Abgleich gleichzeitig; zweite Variante mit vorher geladenem Konto | Endsaldo und Aggregate entsprechen den Rohpostings binnen 30 s | Servicetest mit zwei Kontexten |
| F12 | Alter Wert überlebt Fehlschlag und Rebuild | Korrektur schlägt fehl, danach manueller bzw. automatischer Rebuild, danach Neustart; zusätzlich Rebuild vor dem ersten Lauf und fehlschlagende Erfassung | Protokoll zeigt die ursprünglichen Werte; bei fehlschlagender Erfassung bleibt alles unverändert; `Completed` binnen 60 s nach Neustart | Servicetest und E2E |
| F13 | Abbruch der Legacy-Recovery verliert keine Daten und keinen Auftrag | Prozess hart beenden, sobald das Umbenennen geloggt ist; Z1 bis Z6 zusätzlich als hergestellte Dateizustände, je zweimal nacheinander fortgesetzt; behandelte Fehler bei Migration und Kopie | E2E: Nächster Start stellt den Bestand wieder her und schließt den Lauf binnen 120 s ab. Unit: Z2 bis Z4 enden mit vollständigem Bestand; Z1, Z5 und Z6 ändern keine Datei und laufen nach Behebung weiter | Prozess-E2E und Unit-Test |
| F14 | Abbruch zwischen Migration und Bootstrap verliert keinen Auftrag | Vollständig migrierte DB mit Benutzern und offenem Marker starten; zusätzlich Fehler innerhalb der Bootstrap-Transaktion | Keine Teilmenge an Läufen; nächster Start legt alle an, binnen 60 s abgeschlossen | Integrationstest |
| F15 | Hinweis erreicht den Anwender nach Netzunterbrechung | Browserverbindung über den Test-Proxy trennen, währenddessen Divergenz melden lassen, Verbindung wiederherstellen, neu laden | Hinweis während der Trennung binnen 20 s persistent; nach dem Neuladen binnen 15 s genau einmal sichtbar | Browser-E2E |
| F16 | Prozessende im Restore verliert keine Konten | Offener Lauf, Restore eines Backups mit abweichenden Salden; sobald ein Teil der neuen Konten gespeichert ist, per `SqliteWriteLock` anhalten, Prozess hart beenden, Sperre lösen, neu starten. Kommt die Sperre zu spät, neuer Versuch, höchstens drei. | `Completed` binnen 60 s nach Start; alte Sätze mit ursprünglichen Werten, je neuem Konto ein Satz `InterruptedRestore` mit dem Saldo aus dem Backup; Hinweis nennt die unterbrochene Wiederherstellung | Prozess-E2E |
| F17 | Importfehler im Restore verliert keine Konten | Test-Trigger lehnt nacheinander Einfügungen in `Accounts` (zweites Konto), `Postings` und `PostingAggregates` ab | Restore meldet Fehler; Abgleich wird ohne Neustart eingestellt; nach dessen Erfassung hat jedes vorhandene Konto einen Satz; erneuter Restore gelingt | Servicetest mit Datei-SQLite |
| F18 | Unlesbare Werte blockieren nicht dauerhaft | Text „unlesbar“ in Aggregatbetrag, Aggregatperiode, Kontosaldo und Buchungsbetrag; jeweils Abgleich, Rebuild und Restore | Verhalten gemäß E2 bis E4; kein Wert erscheint als 0; bei E4 bleibt das Konto unverändert, ein Restore löst den Fall | Servicetest und E2E |
| F19 | Ohne Nachweis wird nichts überschrieben | Test-Trigger lehnt Protokollsätze ab; zusätzlich Dauersperre; jeweils Abgleich, Rebuild und Restore | Fehler binnen 45 s, alle Finanzdaten unverändert; nach Entfernen der Ursache gelingt derselbe Vorgang | Servicetest mit Datei-SQLite |

| Nicht anwendbar / nicht ausgeführt | Begründung |
|---|---|
| Netzwerk-Unterbrechung im Kern | Nicht anwendbar: Abgleich, Monitor und Hinweiserzeugung nutzen nur Prozess und lokale DB. Für den Übergang zum Browser gilt F15. |
| Token-Ablauf | Nicht anwendbar: Hintergrunddienste verwenden kein Token. Die Protokollansicht nutzt die unveränderte Anmeldung. |
| Stream-Stall | Nicht anwendbar: Kein Datenstrom beteiligt; den hängenden Monitor deckt F9 ab. |
| Physischer Wirt-Neustart | Nicht ausgeführt, weil er den gemeinsam genutzten Arbeitsrechner träfe. F1 und F2 simulieren das Prozessende; der Rest bleibt **unbewiesen**. |

Isolationsbruch wird geprüft: Lauf, Protokoll, Details, API und Hinweise von Benutzer A dürfen weder für Benutzer B noch für einen Administrator sichtbar sein.

## Kalenderzeit-Gatter

**Claims:** (a) Der Monitor läuft mit Standardkonfiguration stündlich. (b) Sein Ausbleiben wird in Standardkonfiguration spätestens 80 Minuten nach dem letzten erfolgreichen Durchlauf gemeldet.

| Feld | Festlegung |
|---|---|
| Zeitpunkt | Pflicht am Ende: nach Build, allen Suiten, Reviews und Lastmessung, am finalen Codestand. Jede spätere Änderung an Produktivcode oder Konfiguration macht das Gatter ungültig. |
| Dauer | 130 Minuten reale Zeit: Durchläufe etwa bei Minute 2, 62 und 122, zuzüglich zweiter Messung und Reserve. Instanz 2 wird darüber hinaus in einer verlängerten Beobachtung weiter verfolgt, bis der Ausfallalarm erscheint (erwartet etwa Minute 137–142, harte Obergrenze Minute 150) — siehe Plankorrektur 2026-12-30 unten |
| Aufbau | Instanz 1 für Claim (a), Instanz 2 für Claim (b); eigene Ports und Datenbanken, unveränderte Standardintervalle, keine Test-`TimeProvider`. Instanz 2 läuft zusätzlich mit `BackgroundTasks:Enabled=false` als dokumentiertem Dauer-Aufschub-Auslöser: Der Abgleich bleibt in der Queue, und der Monitor schiebt die betroffenen Benutzer bei jedem Durchlauf auf (Konfigurationsabschnitt oben); Monitor- und Watchdog-Werte bleiben die unveränderten Standardwerte |
| Start / Ende | Erster Health-Erfolg beider Instanzen / 130 Minuten später, mit UTC-Zeitstempeln. Die verlängerte Beobachtung der Instanz 2 läuft anschließend bis zum Ausfallalarm, spätestens bis Minute 150 |
| Messung | Monitor- und Watchdog-Log; Health und Prozess-Id alle 5 Minuten; Hinweise und Salden aus der DB |
| Unterbrechung | Sleep, Neustart, Prozessende oder Messlücke über 10 Minuten: gesamte Messung verwerfen und neu starten |
| Ankündigung | Vor dem Start teilt der Abnahme-Agent dem Anwender Beginn, voraussichtliches Ende und den nötigen Verzicht auf Sleep/Neustart mit |
| Interferenz | Nicht parallel zu Builds, E2E-Suite oder anderen Gattern |

| Minute | Ereignis | Bewiesen wird |
|---|---|---|
| 0–2 | Abgleich mit bekannter Divergenz (Instanz 1) | Abschluss vor der ersten Prüfung, genau ein Hinweis |
| 2–3 | Durchlauf 1 auf konsistentem Bestand | Startverzögerung, kein Fehlalarm |
| ca. 10 | Echte Buchung und Storno auf Konto A; Saldo von Konto B verändern | – |
| 62–63 | Durchlauf 2 | Stundentakt, Meldung nur für B, kein Befund für A |
| ca. 70 | Aggregat von Konto C verändern | – |
| ca. 75 | Instanz 2: Ein unlesbarer Aggregatbetrag wird bei einem nach dem Bootstrap angelegten Benutzer angelegt | Beim nächsten Durchlauf genau ein fachlicher Besitzerbefund für diesen Benutzer; der Durchlauf gilt **nicht** als gescheitert (Plankorrektur 2026-12-30, siehe unten) |
| 122–123 | Durchlauf 3 | Meldung für C, **keine** stündliche Wiederholung für B, Werte von B und C unverändert. In Instanz 2 derselbe Durchlauf: dritter Aufschub derselben Benutzer in Folge, daher nicht erfolgreich — `LastCompletedUtc` bleibt beim erfolgreichen Durchlauf von Minute ~62 |
| 130 | Ende der formalen Gatterzeit | Kein Ausfallalarm in Instanz 1, Health durchgehend erreichbar; Instanz 2 bleibt anschließend in verlängerter Beobachtung |
| ca. 137–142 (Instanz 2, verlängerte Beobachtung) | Das Alter von `LastCompletedUtc` überschreitet 75 Minuten ab dem letzten erfolgreichen Durchlauf (Minute ~62) | Ausfallmeldung in Standardkonfiguration, nur bei Administratoren, spätestens 80 Minuten nach dem letzten erfolgreichen Durchlauf. Erscheint bis Minute 150 kein Alarm, gilt das Ereignis als nicht eingetreten |

Erfolg: Alle Ereignisse treten ein, und die Abstände der Durchläufe liegen zwischen 59 und 61 Minuten.

**Plankorrektur 2026-12-30 (Anwenderentscheidung Variante 1):** Die ursprüngliche Gatter-Annahme „ein unlesbarer Aggregatbetrag bei einem nach dem Bootstrap angelegten Benutzer lässt ab Beginn jeden Durchlauf scheitern" widersprach der eigenen Durchlauf-Semantik dieses Plans (Integritätsprüfung Punkt 7: nur ein Fehler je Benutzer oder der dritte Aufschub desselben Benutzers in Folge macht einen Durchlauf nicht erfolgreich; Konfigurationsabschnitt: nach dem dritten Aufschub in Folge greift der Ausfallalarm) sowie dem testabgesicherten Produktverhalten (F8 und Integrationstests: ein unlesbarer Aggregatbetrag stoppt weder Durchlauf noch Anwendung, sondern wird als fachlicher Befund dem Besitzer gemeldet). Das Gatter R7 vom 2026-12-30 hat dies real bestätigt: Der unlesbare Wert erzeugte den Besitzerbefund, und der Administrator-Ausfallalarm erschien mechanismuskonform erst über die Aufschub-Semantik nach ca. 77 Minuten ab dem letzten erfolgreichen Durchlauf. Der Anwender hat am 2026-12-30 entschieden (Variante 1): Die implementierte Semantik ist fachlich richtig — unlesbare Werte sind Datenprobleme mit Besitzerbefund, der Watchdog ist dem Betriebsversagen des Monitors vorbehalten. Korrigiert wird daher ausschließlich dieser Plan, nicht das Produkt. Der Ausfallnachweis in Instanz 2 erfolgt über die tatsächliche Aufschub-Semantik: Bei von Beginn an wirksamem Dauer-Aufschub (`BackgroundTasks:Enabled=false`) gelten die Durchläufe 1 und 2 (Minute ~2 und ~62) noch als erfolgreich; Durchlauf 3 (Minute ~122) ist der dritte Aufschub in Folge und damit nicht erfolgreich. Der Watchdog-Alarm ist frühestens 75 Minuten nach dem letzten erfolgreichen Durchlauf (Minute ~62) fällig und muss spätestens nach 80 Minuten erscheinen — erwartet im Fenster Minute ~137–142 und damit nach dem formalen 130-Minuten-Ende. Instanz 2 wird deshalb über Minute 130 hinaus beobachtet; die übrigen formalen Endkriterien (Instanz 1 alarmfrei, Health, keine Wiederholungsmeldungen) bleiben bei Minute 130. Die Schärfe des Nachweises ist unverändert: Der Administrator-Ausfallalarm bleibt verbindlich in Standardkonfiguration nachzuweisen, mechanismustreu ab dem letzten erfolgreichen Durchlauf; korrigiert sind nur die auslösende Semantik und das Zeitfenster.

**Trotz Gatter unbewiesen:** Wiederholung desselben Befunds und des Ausfallalarms nach 24 Stunden (nur mit Test-`TimeProvider` geprüft), Betrieb über mehr als die rund 150 Minuten des Gatters, Speicherentwicklung über Tage, Zeitumstellung und reale Last. Über diese Punkte wird keine Erfolgsaussage getroffen.

Aufwand getrennt:

- **Aktive Arbeit:** rund 28 Minuten reine Schreibzeit des Agenten bei angenommenen 230.000 Token, dazu mindestens 36 Minuten je Lauf der E2E-Suite laut Ausgangslauf. Neue E2E-Fälle, Build, übrige Suiten, Lastmessung und Reviewschleifen sind nicht gemessen und kommen hinzu.
- **Reine Gatter-Zeit:** 130 Minuten, zuzüglich bis zu 20 Minuten verlängerter Beobachtung der Instanz 2 für den Ausfallalarm (Plankorrektur 2026-12-30).
- **Frühestmöglicher Abschluss:** gut 3 Stunden nach Beginn, zuzüglich der nicht gemessenen Anteile.

## Sonde und Alarmweg

| Thema | Festlegung |
|---|---|
| Fachliche Prüfung im Betrieb | Der Monitor prüft echte Buchungsdaten aller Benutzer, nicht nur die Erreichbarkeit einer Komponente. |
| Künstliche Sonde im Betrieb | **Keine**, gemäß Anwenderentscheidung vom 2026-12-28 (Variante A) |
| Kontrolliert positiver Lauf | Lokal: Saldo bzw. Aggregat gezielt ändern, Hinweis im Browser sehen (Szenarien 2 und 3) und im Gatter mit Standardintervallen |
| Kontrolliert sauberer Lauf | Konsistenter Bestand: Durchlauf erfolgreich, kein Hinweis |
| Fehlerhafter / ausbleibender Lauf | F8, F9, Szenario 8 und Instanz 2 des Gatters |
| Abgedeckte Pfade | Buchung, Storno, Ersetzung vorläufiger Buchungen, Import/Restore, Altbestand nach Abgleich; je ein eigener Testfall |
| Alarm bei Divergenz | Besitzer, rund eine Minute nach der ersten Erkennung |
| Alarm bei Ausfall | Administratoren, spätestens 80 Minuten nach dem letzten erfolgreichen Durchlauf: 60 Intervall + 15 Toleranz + 5 Watchdog-Takt. Aufschübe verzögern den Beginn dieser Frist, weil erst der dritte Aufschub desselben Benutzers in Folge den Durchlauf nicht erfolgreich macht; der Ausfallnachweis im Gatter bildet genau diese Semantik ab (Plankorrektur 2026-12-30) |
| Begründung der Toleranz | Der Monitor ist nicht Teil der Buchung; sein Ausfall verfälscht keine Daten. 15 Minuten decken Zeitlimit und zweite Messung ab. |
| Bereinigung | Nur Wegwerf-Datenbanken |

**Akzeptierte Restlücke:** Der Watchdog erkennt fehlende und fehlerhafte Durchläufe, aber keinen Vergleich, der erfolgreich läuft und fälschlich nie etwas findet. Der Anwender hat das am 2026-12-28 akzeptiert. Gemildert wird es durch den gemeinsam mit dem Abgleich genutzten Vergleich, die lokalen positiven Nachweise und die Regressionstests je Release. Der Status bleibt unbewiesen. Fällt Prozess oder Datenbank ganz aus, kann die Anwendung dies ebenfalls nicht selbst melden.

## Stabilitätsbilanz

| Bestandsfunktion | Berührung / Risiko | Regressionsweg und Fortbestandsnachweis | Restlücke |
|---|---|---|---|
| Buchung und Storno | Kurze Schreibsperre je Konto | Bestehende Buchungs-/Stornotests; F11; Lastmessung; Gatter | Last des echten Bestands |
| Aggregate und Berichte | Einmalige Korrektur, zuvor falsche Berichtswerte ändern sich | Aggregat- und Berichtssuiten; konsistente Zeilen vorher/nachher vergleichen | Echte Altabweichungen |
| Rebuild | Erfassung vorgeschaltet, Gate, Ausnahme nicht abgleichbarer Konten | Bestehende Rebuild-Tests; F12, F18, F19; Rebuild nach abgeschlossenem Lauf | Laufzeit bei großem Bestand |
| Saldenanzeige | Werte können sich einmalig ändern | Liste, Karte und MCP-Kontosicht nach dem Abgleich vergleichen | Echte Altabweichungen |
| Notification | Neue Schlüssel; Schaltfläche nur mit Ziel | `HomeNotificationsTests` und E2E für `setup:`-, `security:`- und unbekannte Schlüssel; `ApiClientNotificationsTests`; `SecurityPriceErrorRecoveryTests`; `SecurityTrendReversalE2ETests` | keine bekannte |
| Backup/Restore | Optionale Sektionen, ein Schritt mehr, Gate, Kontosaldo schon bei der Anlage, neuer Abbruchgrund vor dem Löschen | Roundtrip, echtes altes Backup, F16, F17, F19, bestehende Backup-Suiten | Echte Alt-Backups |
| Legacy-Recovery | Zustandsdatei, Checkpoint, geänderte Einordnung, Wiederaufnahme | `LegacySqliteDatabaseRecoveryTests`, F13 | Echte Alt-Datenbanken |
| Hintergrundtasks | Zusätzlicher Task vor anderen Starttasks | Bestehende Executor-/Controller-Tests; Reihenfolgetest | Verzögerung bei großem Bestand |
| Startup | Migration, Bootstrap, Enqueue | Start mit leerer, aktueller, vorheriger und Legacy-DB; Health bei angehaltenem Lauf | Zielplattform |
| Kontenliste / Listenrouting | Neue Ribbon-Aktion und Unterart | Bestehende Listen-/Ribbon-Tests und E2E-Suite | keine bekannte |
| UI-Ladezeit | Konkurrenz um CPU und DB | Lastmessung | Reale Mehrbenutzerlast |

**Lastmessung (Pflicht, vor dem Gatter):** `AccountIntegrityLoadMeasurementTests` läuft nur bei gesetzter Umgebungsvariable `FM_E2E_PERFORMANCE=1`, damit Zeitmessungen die normale Suite nicht instabil machen. Datenbestand: 2 Benutzer mit je 20 Konten und zusammen 50.000 Buchungen. Dieselbe Messung läuft auch in einem temporären Arbeitsbaum des Ausgangsstands `17b47cfdad`. Weil dieser Ausgangsarbeitsbaum definitionsgemäß keine Reconciliation-Ausführung enthält, wird die Baseline-Messung dort zusätzlich mit `FM_E2E_BASELINE_MODE=1` gestartet: Die vier Overlap-/Capture-Nachweise des Reconciliation-Modus entfallen nur in diesem ausdrücklich gesetzten Modus, während Artefakt, Schreibproben-Budget und alle Regressionsvergleiche unverändert bleiben. Die Finalmessung läuft immer ohne dieses Flag und erzwingt den vollständigen Overlap-Nachweis.

| Messung | Vergleich | Grenze |
|---|---|---|
| Je 30 Aufrufe von Startseite, Kontenliste und Kontokarte | Ausgangsstand gegen neuen Stand mit wartendem Monitor | Median und P95 höchstens +10 % oder +50 ms, der größere Wert gilt |
| Dieselben Aufrufe während dauernd wiederholter Monitordurchläufe und während des Abgleichs | gegen Ausgangsstand | höchstens +20 % oder +100 ms |
| 200 Buchungen während dauernder Monitordurchläufe | gegen deaktivierten Monitor | P95 höchstens +20 % oder +50 ms; keine Antwort `BOOKING_IN_PROGRESS` |
| Schreibsperre des Abgleichs je Konto | absolut | höchstens 500 ms |
| Zeit bis zur ersten Health-Antwort beim zweiten Start, je 5 Starts | gegen Ausgangsstand | Median höchstens +1 s |

**Messmethodik-Korrektur 2026-12-30 (Anwenderfreigabe Variante A):** Jeder Messmodus läuft gegen eine eigene, frisch neu gestartete Serverinstanz; der Kaltstartzustand (JIT der Blazor-Komponenten, EF-Modell- und Abfragecache, Browser-Verbindung und Skriptkompilierung, SQLite-Seitencache) ist daher pro Messkontext und nicht global. Vor der ersten gemessenen Probe eines jeden Modus führt die Messung eine verworfene Aufwärmphase durch: Alle drei Routen werden je zweimal als vollständige Dokumentnavigation aufgerufen, ohne dass diese Aufrufe in eine Statistik eingehen; ihre Anzahl steht im Artefakt je Modus im Feld `WarmupSamplesDiscarded`. Begründung: Die Abnahmerunde R5 wies eine intra-run-Inversion nach — im selben Artefakt war der wartende, lastfreie Monitormodus auf der Kontenliste 1,5× langsamer als der Modus mit dauernder Monitorlast, was als Produktlast physikalisch unmöglich ist — sowie das exakte Spiegelmuster in der Baseline desselben Tages. Der erste gemessene Modus trug bis dahin zusätzlich die einmaligen Aufwärmkosten des gesamten Messprozesses. Die Korrektur beseitigt ausschließlich diesen systematischen Kaltstart-Messfehler; sämtliche Budgets, Grenzwerte, Stichprobenumfänge und harten Nachweise (Overlap, Capture, Schreibprobe, Buchungsinvarianz, Neustart) bleiben unverändert. Da Baseline- und Finalmessung mit derselben korrigierten Methodik back-to-back wiederholt werden, bleibt der Vergleich symmetrisch.

Eine überschrittene Grenze ist ein Defekt dieses Schritts. Abschließend laufen Build, Unit-, Integrations-, E2E- und Node-Skripttests vollständig.

## Nachweisumgebung

Die Abnahme ersetzt Platzhalter durch tatsächliche Werte und ordnet jedem Nachweis einen Snapshot zu.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S0 Ausgang | `17b47cfdad` | Windows, .NET SDK 11.0.101 | Testkonfiguration | keine | synthetisch | Testbenutzer | siehe unten | laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28 |
| S1 Service/Integration | finaler Commit, bei Ausführung eintragen | tatsächliche SDK-/OS-Version | je Test genannte Abweichung | keine | synthetisch; für Sperr- und Race-Tests dateibasierte SQLite | zwei Benutzer, ein Administrator | kein Browser | wie S0, Zeit ergänzen |
| S2 Browser-E2E | wie S1 | echter Webprozess und Browser | Runner aktiv, Kurzintervall | keine | DB auf Migrationsstand `20261212225705`, altes Backup, synthetisch | Kontobesitzer, zweiter Benutzer, Administrator | keine echten Daten | wie S0, Zeit ergänzen |
| S3 Last | S0 und S1 im Vergleich | echter Webprozess und Browser | Standard bzw. dauernder Monitor | keine | 50.000 synthetische Buchungen | zwei Benutzer | Einzelrechner | wie S0, Zeit ergänzen |
| S4 Gatter | wie S1, unverändert | zwei echte Webprozesse | Standardintervalle | keine | synthetisch | Kontobesitzer, Administrator | kurze Dauer, geringe Last | wie S0, Start/Ende ergänzen |
| S5 Zielstand | Pre-Release | Zielumgebung | wirksame Werte bereinigt | gemäß Zielbetrieb | echter Bestand, nicht ins Repo | berechtigter Projektagent | keine | unbewiesen, Projektschritt 7 |

**Produktionsparitäts-Delta:** andere Plattform und Hosting-Form, kein gewachsener Datenbestand, keine echte Last und kein Dauerbetrieb.

## Seiteneffekte und Risiken

- **Sichtbare Werte:** Salden und Periodenauswertungen können sich einmalig ändern. Protokoll und Hinweis erklären die Änderung.
- **Veralteter EF-Zustand:** Nach Abschluss des Laufs könnte ein `DbContext` mit früher geladenem Konto den Saldo noch überschreiben. Der Monitor würde dies melden. Eine Änderung am Buchungskern ist ausgeschlossen.
- **Abgebrochener Restore:** Der Datenbestand bleibt wie bisher unvollständig, bis der Anwender den Restore wiederholt. Der offene Abgleich erfasst und korrigiert die vorhandenen Konten und weist darauf hin. Der Restore selbst wird nicht transaktional umgebaut. War der Lauf bereits `Completed`, gilt das bisherige Verhalten ohne neues Protokoll.
- **Prozessende während der regulären Migration:** EF sichert Migrationen auf SQLite über die Tabelle `__EFMigrationsLock`. Bleibt der Sperreintrag nach einem harten Abbruch zurück, kann der nächste `Migrate()`-Aufruf darauf warten. Das betrifft schon heute jede Migration und wird hier nicht geändert. In der Legacy-Recovery ist es unschädlich, weil Z4 die unvollständige Datenbank verwirft. Für den regulären Weg bleibt ein Betriebsrisiko; zuständig für die Beobachtung am Zielstand ist Projektschritt 7.
- **Dauerhaft unlesbare Buchung:** Der Lauf bleibt `Failed` und meldet sich bei jedem Start; der Monitor meldet den Administratoren, dass keine vollständige Prüfung gelingt. Beides endet erst mit der Reparatur oder einem Restore.
- **Viele Befunde:** Je divergierendem Konto entsteht ein Hinweis. Das ist gewollt, weil jeder zum richtigen Konto führt.
- **Hinweise ohne Ziel:** Bestehende Hinweise mit unbekanntem Schlüssel, etwa `mcp-access:` und `security:trend-reversal:`, verlieren ihre bisher wirkungslose Schaltfläche. Neue Ziele für sie sind nicht Teil dieses Schritts.
- **Andere Dimensionen:** Aggregate für Kontakte, Sparpläne und Wertpapiere gehören nicht zur Verarbeitungseinheit „Konto“. Abgleich und Monitor prüfen sie nicht.
- **Abhängigkeiten:** Keine neuen Pakete und keine Versionsänderung; keine kopyleft-pflichtige Lizenz absehbar. `/license-check` läuft trotzdem.
- **Querschnittsliste:** Entfällt; `inventory/querschnitt.md` existiert nicht.

## Umsetzungsreihenfolge

1. **Altes Backup als Testdatei sichern**
   - Voraussetzungen: unveränderter Modellstand
   - Beschreibung: Backup mit synthetischen Daten erzeugen und unter `FinanceManager.Tests/TestData/Backups/` ablegen; E2E- und Unit-Projekt binden es gezielt ein.
2. **Testinfrastruktur**
   - Voraussetzungen: Keine
   - Beschreibung: `TestDatabaseFile` und `LegacyDatabaseBuilder` anlegen, `TestWebApplicationFactory` um die Optionen aus „Testinfrastruktur“ erweitern, Testhelfer freigeben, Selbsttests schreiben. Der Monitor-Schalter wirkt erst ab Schritt 11.
3. **Domänenmodell und Enums**
   - Voraussetzungen: Schritt 1
   - Beschreibung: Entitäten, Enums und `BackgroundTaskType`; `EnumCoverageTests` und Domaintests.
4. **Persistenz und Migration**
   - Voraussetzungen: Schritt 3; vorhandenes `dotnet ef`
   - Beschreibung: DbSets, Mapping und Seed; Migration generieren; Migrationstests.
5. **Vergleich und Erfassung**
   - Voraussetzungen: Schritt 4
   - Beschreibung: Comparer, Bootstrap, Ausgangswerte und Nachweis unlesbarer Werte; F14 auf Serviceebene.
6. **Schutz von Rebuild und Recovery**
   - Voraussetzungen: Schritt 5
   - Beschreibung: Gate, Erfassung in `RebuildForUserAsync`, abbruchsichere Legacy-Recovery; F12, F18 und F19 für den Rebuild auf Serviceebene, F13 als Unit-Test.
7. **Abgleichslogik**
   - Voraussetzungen: Schritte 5 und 6
   - Beschreibung: Korrektur, Wiederholung, Fortsetzung, Nachkontrolle; F3, F4, F6, F11, F18.
8. **Backup und Restore**
   - Voraussetzungen: Schritte 6 und 7
   - Beschreibung: Export, Import, Schlüssel-Zuordnung, unterbrochener Restore, Gate-Übergabe, altes Backup; F16 mit hergestelltem Zustand, F17, F19.
9. **Ressourcen und Zustellung**
   - Voraussetzungen: Schritt 7; `INotificationWriter`
   - Beschreibung: de/en-Texte und beide Notifier; F7.
10. **Abgleich ausführen**
    - Voraussetzungen: Schritt 9; vorhandene Task-Infrastruktur
    - Beschreibung: Executor, Registrierung, Start-Enqueue, ergänzte Valuta-Prüfung; Start- und Reihenfolgetests, F14 mit echtem Host.
11. **Monitor und Watchdog**
    - Voraussetzungen: Schritte 5, 6, 9 und 10
    - Beschreibung: Optionen, Prüfung, Zustand und beide Dienste; F5, F8, F9, F10.
12. **Lese-API**
    - Voraussetzungen: Schritt 7
    - Beschreibung: DTOs, Controller, API-Client und Besitzertests.
13. **Oberfläche**
    - Voraussetzungen: Schritte 9 und 12
    - Beschreibung: Protokoll- und Detailliste, Zusammenfassung, Ribbon, Hinweisnavigation.
14. **E2E-Infrastruktur und Szenarien**
    - Voraussetzungen: Schritte 1, 2, 8, 10, 11 und 13
    - Beschreibung: Upgrade-Fixture, Prozessneustart, unterbrechbarer Proxy, alle Pflichtszenarien.
15. **Technischer Gesamtnachweis**
    - Voraussetzungen: Schritte 1 bis 14 und abgeschlossene Reviews
    - Beschreibung: Alle Suiten, Sichtprüfung und Lastmessung.
16. **Kalenderzeit-Gatter und Abnahmebeleg**
    - Voraussetzungen: Schritt 15, unveränderter finaler Codestand, Ankündigung beim Anwender
    - Beschreibung: 130 Minuten messen zuzüglich verlängerter Beobachtung der Instanz 2 bis zum Ausfallalarm (spätestens Minute 150); Matrix, Bilanz und Snapshots mit echten Befunden füllen; AK4 übergeben.

## Tests

### Testpyramide

| Ebene | Zweck | Datenbank |
|---|---|---|
| Unit/Domain | Übergänge, Unveränderlichkeit, Vergleichsregeln, Wiederholregeln | keine |
| Service/Persistenz | Korrektur, Erfassung, Atomarität, Migration, Backup | SQLite im Speicher; bei Sperren und Races als Datei |
| Integration | Echter Host mit echtem Runner und Monitor | SQLite als Datei |
| Browser-E2E | **Primärer Nachweis jedes Benutzerflusses** | SQLite als Datei, echter Prozess |
| Kalenderzeit | Standardintervalle in echter Zeit | SQLite als Datei, echter Prozess |

### Testinfrastruktur

**`TestDatabaseFile`** (`FinanceManager.Tests.Integration/Infrastructure/`) besitzt einen eindeutigen Temp-Pfad. Nur diese Klasse löscht am Testende Datei, `-wal` und `-shm`, nachdem sie den Pool genau dieser Verbindung geleert hat. Die Datei überlebt dadurch das Beenden einzelner Hosts.

**`TestWebApplicationFactory`** erhält diese Optionen; ohne sie bleibt das heutige In-Memory-Verhalten unverändert:

| Option | Verhalten |
|---|---|
| `DatabaseFile` | Aktiviert den Dateimodus. Die Ankerverbindung wird nach der Vorbereitung geschlossen. `EnsureDeleted` läuft in diesem Modus nie. |
| `UseExistingDatabase` | Datei muss vorhanden sein. Die Factory migriert und befüllt nicht; Migration und Bootstrap übernimmt allein der echte Anwendungsstart. |
| `PrepareDatabase` | Hook mit dem Dateipfad. Läuft im neuen Dateimodus nach Migration und Seed, sonst auf der vorhandenen Datei, immer vor dem Hoststart. |
| `ServiceOverrides` | Hook für gezielt fehlerhafte Dienste, angewendet nach allen übrigen Registrierungen |
| `BackgroundTaskRunnerMode` | `Disabled` (Standard, wie heute), `Automatic` (echter Runner startet mit dem Host), `Manual` (echter Runner startet erst durch `StartBackgroundTaskRunnerAsync`) |
| `EnableIntegrityMonitor` | Setzt `Workers:AccountIntegrityMonitor:Enabled`; Standard aus. Kurzintervalle über `ConfigurationOverrides`. |

- **Runner:** `BackgroundTasks:Enabled` wird schon bei der Dienstregistrierung gelesen; die Test-Overrides greifen dafür zu spät. Der neue Modus steuert deshalb die Registrierung selbst und stellt genau einen Runner sicher.
- **Monitor:** Monitor und Watchdog lesen `Enabled` erst beim Start aus den Optionen. Damit wirken Test-Overrides.
- **Bootstrap-Administrator:** Rolle, Benutzer und Zuordnung werden nur angelegt, wenn sie fehlen, und mit `UseExistingDatabase` gar nicht. Ein zweiter Start scheitert dadurch nicht.
- **Neustart:** Erste Factory beenden, zweite Factory mit derselben `TestDatabaseFile` und `UseExistingDatabase` starten. Das ist ein geordnetes Ende; harte Prozessenden belegen nur die Prozess-E2E-Fälle.
- **Hilfen:** `FinanceManager.Tests.csproj` erhält `InternalsVisibleTo` für Integrations- und E2E-Projekt. `SqliteWriteLock` und `SimulatedSqliteBusyCommitInterceptor` sind damit ohne Kopie nutzbar; die Projektverweise bestehen bereits.
- **Selbsttests:** Die Sperre hält einen Schreibversuch des Hosts auf. Daten überleben den zweiten Start mit genau einem Bootstrap-Administrator. Eine vorbereitete Datei bleibt erhalten. Jeder Runner-Modus verhält sich wie beschrieben.

| Injektion | Umsetzung mit der Fixture |
|---|---|
| F5 | Dateimodus, Runner `Manual`, Monitor aktiv mit Kurzintervall: Host starten, `SqliteWriteLock` halten, Runner starten. So trifft die Sperre den Abgleich und nicht den Anwendungsstart. |
| F7 | Dateimodus, Runner `Automatic`, Monitor aktiv; `ServiceOverrides` ergänzt einen Interceptor, der das erste Speichern einer Notification ablehnt. Der Zustand „`Completed` ohne Hinweis“ entsteht über einen zweiten Start mit `PrepareDatabase`. |
| F8 | Dateimodus, Monitor aktiv; zwei nach dem Start registrierte Benutzer, einer mit unlesbarem Aggregatbetrag |
| F9 | Dateimodus, Monitor aktiv; `ServiceOverrides` ersetzt den Prüfservice durch einen, der den Abbruch ignoriert und den der Test am Ende freigibt |
| F10 | Dateimodus, Runner `Automatic`, Monitor aktiv; `ServiceOverrides` umhüllt `IPostingAggregateService` mit einem vom Test gesteuerten Haltepunkt für Rebuild-Task und direkten Restore über den HTTP-Endpunkt |
| F14 | Start 1 mit Benutzern, geordnet beenden; `PrepareDatabase` löscht die Läufe und öffnet den Marker; Start 2 mit `UseExistingDatabase` und Runner `Automatic`. Der Fehler innerhalb der Transaktion ist ein Servicetest. |

**Legacy-Datenbank für F13:** `LegacyDatabaseBuilder` (`FinanceManager.Tests/TestHelpers/`) migriert eine leere Datei bis `20261212225705`, legt synthetische Benutzer, Konten mit falschem Saldo und Buchungen an und entfernt danach `__EFMigrationsHistory` und `__EFMigrationsLock`. Die Datei hat damit das Schema vor diesem Schritt und wird als Altbestand erkannt. `EnsureCreated()` genügt nicht, weil es die neuen Tabellen samt Marker anlegen würde. Unit-Test und Prozess-E2E nutzen denselben Builder; der E2E-Fall übergibt die Datei über den Hook der `PlaywrightWebAppFixture`.

### Neue Tests

Pfade relativ zu `FinanceManager.Tests/`, sofern nicht anders angegeben.

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `Start_ShouldThrow_WhenRunIsCompleted` | `Domain/Accounts/AccountReconciliationRunTests` | Erlaubte und endgültige Übergänge |
| `Constructor_ShouldCalculateDifference_WhenBalancesDiffer` | `Domain/Accounts/AccountReconciliationEntryTests` | Differenz, Pflichtfelder |
| `Complete_ShouldKeepBaseline_WhenAppliedDeltaDiffers` | dieselbe | Unveränderliche Ausgangswerte |
| `Constructor_ShouldAllowMissingPreviousAmount_WhenKindIsMissing` | `Domain/Accounts/AccountReconciliationAggregateEntryTests` | Detailregeln je Art |
| `Migration_ShouldSeedOpenBootstrap_WhenUpgrading` | `Infrastructure/Migrations/AccountReconciliationMigrationTests` | Genau ein offener Marker; Salden und Aggregate unverändert; leere und bestehende DB |
| `Migration_ShouldContainNoRawSql_WhenGenerated` | dieselbe | Keine `SqlOperation` in dieser Migration |
| `Model_ShouldKeepBootstrapSeedUnchanged` | dieselbe | Schutz vor versehentlichem Zurücksetzen |
| `EnsureBootstrapAsync_ShouldCreateOneRunPerUser_WhenMarkerIsOpen` | `Infrastructure/Accounts/AccountReconciliationBaselineServiceTests` | Vollständig, idempotent, leere DB |
| `EnsureBootstrapAsync_ShouldIgnoreNewUsers_WhenMarkerIsCompleted` | dieselbe | Kein Lauf für neue Benutzer |
| `EnsureBootstrapAsync_ShouldRollBackAllRuns_WhenSaveFails` | dieselbe | F14 |
| `EnsureCapturedAsync_ShouldStoreBalanceAndDivergingAggregates_WhenDataDiverges` | dieselbe | Exakte Werte; konsistente Zeilen fehlen |
| `EnsureCapturedAsync_ShouldKeepExistingBaseline_WhenCalledAgain` | dieselbe | Unveränderlichkeit, Fortsetzung |
| `EnsureCapturedAsync_ShouldAddMissingAccounts_WhenRunIsStillOpen` | dieselbe | Neu angelegtes Konto, neue Id nach Restore, gleiche Id |
| `EnsureCapturedAsync_ShouldMarkInterruptedRestore_WhenRestoreFlagIsSet` | dieselbe | Quelle, keine Aggregatdetails |
| `EnsureCapturedAsync_ShouldStoreUnreadableEvidence_WhenValueIsCorrupt` | `Infrastructure/Accounts/AccountReconciliationBaselineServiceTests_Unreadable` | F18: Theory über Saldo, Aggregatbetrag, Aggregatperiode, Buchung; Rohtext, kein Wert 0 |
| `EnsureCapturedAsync_ShouldResolveTargetOnce_WhenPostingBecomesReadable` | dieselbe | E4 später lesbar |
| `EnsureCapturedAsync_ShouldFailWithoutEvidence_WhenProtocolIsNotWritable` | dieselbe | F19: Trigger und Dauersperre |
| `RunAsync_ShouldCorrectBalanceAndAggregates_WhenDataDiverges` | `Infrastructure/Accounts/AccountReconciliationServiceTests` | Falsche, fehlende und überzählige Zeilen; Storno-Vorzeichen |
| `RunAsync_ShouldLogZeroDifferenceWithoutChanges_WhenAccountIsConsistent` | dieselbe | Vollständiges Protokoll, `ModifiedUtc` unverändert |
| `RunAsync_ShouldUseZeroTarget_WhenAccountHasNoPostings` | dieselbe | Saldo 0 ohne Abweichung; anderer Saldo wird 0 |
| `RunAsync_ShouldComplete_WhenUserHasNoAccounts` | dieselbe | Leerer Bestand |
| `RunAsync_ShouldDoNothing_WhenRunIsCompletedOrMissing` | dieselbe | Einmaligkeit |
| `RunAsync_ShouldHandleAccountChanges_WhenAccountIsRemovedRenamedOrAdded` | dieselbe | Theory über drei Fälle |
| `RunAsync_ShouldContinueOtherAccounts_WhenOneAccountFails` | dieselbe | `Failed`, übrige Konten fertig |
| `RunAsync_ShouldNotComplete_WhenAccountHasNoEntry` | dieselbe | Umfang der Nachkontrolle, höchstens drei Durchgänge |
| `RunAsync_ShouldReplaceUnreadableValues_WhenTargetIsKnown` | `Infrastructure/Accounts/AccountReconciliationServiceTests_Unreadable` | F18: E2 und E3 |
| `RunAsync_ShouldStayFailed_WhenTargetIsUnreadable` | dieselbe | F18: E4, übrige Konten fertig, Konto unverändert |
| `RunAsync_ShouldChangeNothing_WhenEvidenceCannotBeStored` | dieselbe | F19 |
| `RunAsync_ShouldResumeWithoutDuplicates_WhenPreviouslyCancelled` | `Infrastructure/Accounts/AccountReconciliationServiceTests_Recovery` | F6 |
| `RunAsync_ShouldRollBackAccount_WhenCommitFails` | dieselbe | F3 |
| `RunAsync_ShouldRetry_WhenDatabaseIsTemporarilyLocked` | dieselbe | F4 mit Datei-SQLite |
| `RunAsync_ShouldPreserveConcurrentBooking_WhenAccountIsBooked` | dieselbe | F11, beide Varianten |
| `RebuildForUserAsync_ShouldCaptureBaselineFirst_WhenRunIsOpen` | `Infrastructure/Aggregates/PostingAggregateServiceBaselineTests` | F12: vor dem ersten Lauf und nach Fehlschlag |
| `RebuildForUserAsync_ShouldChangeNothing_WhenEvidenceCannotBeStored` | dieselbe | F12, F19; Wiederholung nach Behebung gelingt |
| `RebuildForUserAsync_ShouldSucceed_WhenValuesAreUnreadable` | dieselbe | F18: E2 bis E4 |
| `RebuildForUserAsync_ShouldJoinTransaction_WhenCallerHasOne` | dieselbe | Keine Selbstblockade |
| `RunAsync_ShouldLogOriginalBalance_WhenRebuildRanAfterFailure` | dieselbe | F12 durchgängig |
| `Compare_ShouldReportDeviation_WhenPeriodValueDiverges` | `Infrastructure/Accounts/AccountIntegrityComparerTests` | Theory: vier Perioden × zwei Datumsarten × drei Arten; Nullzeile ohne Befund |
| `Compare_ShouldReportDeviation_WhenPeriodErrorsCancelOut` | dieselbe | Gegenläufige Fehler |
| `Compare_ShouldBeExact_WhenDifferenceIsOneCent` | dieselbe | Keine Toleranz, kein Rundungsfehler |
| `CheckAsync_ShouldReturnNoFindings_WhenBookingPathsAreConsistent` | `Infrastructure/Accounts/AccountIntegrityCheckServiceTests` | Theory: Buchung, Storno, vorläufige Ersetzung, Import, Valuta-Fallback |
| `CheckAsync_ShouldNotModifyData_WhenDivergenceExists` | dieselbe | Rein lesend |
| `AcquireAsync_ShouldSerializePerUser_WhenCalledConcurrently` | `Infrastructure/Common/UserMaintenanceGateTests` | Exklusivität, Zähler, Freigabe bei Abbruch |
| `ResumeInterruptedRecovery_ShouldConverge_WhenStateFileExists` | `Infrastructure/Setup/LegacyRecoveryResumeTests` | F13: Theory über alle Kombinationen Z1 bis Z6, je zweimal ausgeführt |
| `ResumeInterruptedRecovery_ShouldAcceptOriginal_WhenLegacyFileIsMissing` | dieselbe | Z3 über drei Wege: vor dem Umbenennen, nach dem Zurückstellen, nach behandeltem Fehler |
| `ResumeInterruptedRecovery_ShouldContinue_WhenBlockedFileIsRepaired` | dieselbe | Ausweg aus Z1, Z5 und Z6 |
| `ResumeInterruptedRecovery_ShouldKeepDatabase_WhenCopyWasCommitted` | dieselbe | Z2, keine Löschung neuer Benutzerdaten |
| `ResumeInterruptedRecovery_ShouldHandleBrokenStateFile_WhenContentIsInvalid` | dieselbe | Unlesbare Zustandsdatei |
| `Recover_ShouldRemoveStateFile_WhenMigrationOrCopyFails` | dieselbe | Behandelte Fehler, danach erfolgreicher Neustart |
| `Recover_ShouldKeepWalContent_WhenLegacyDatabaseHasOpenWal` | dieselbe | Checkpoint; keine fremde `-wal` am Original |
| `CopyData_ShouldKeepMarkerOpen_WhenLegacyContainsMarkerTable` | dieselbe | Ausnahme der Markertabelle |
| `IsLegacyDatabase_ShouldReturnFalse_WhenOnlyMigrationLockExists` | dieselbe | Abgebrochene neue Datenbank |
| `RunPostMigrationPatches_ShouldEnqueueReconciliationFirst_WhenRebuildIsRequired` | `Infrastructure/Setup/SchemaPatcherReconciliationTests` | Reihenfolge, nur offene Läufe |
| `RunPostMigrationPatches_ShouldEnqueueRebuild_WhenOnlyBankValutaAggregatesExist` | dieselbe | Ergänzte Valuta-Prüfung |
| `Restore_ShouldPreserveProtocol_WhenBackupContainsRun` | `Infrastructure/Backups/AccountReconciliationBackupRestoreTests` | Alle Felder aller Entitäten einschließlich leerer Werte und Rohtexte, Ids, Hinweisziele |
| `Restore_ShouldKeepProtocolAndMarker_WhenBackupIsOld` | dieselbe | Echte alte Testdatei; kein neuer Lauf |
| `Restore_ShouldCaptureOldAndRestoredBalances_WhenRunIsOpen` | dieselbe | Offener Lauf, Quelle `Restored` |
| `Restore_ShouldCaptureRemainingAccounts_WhenImportFails` | `Infrastructure/Backups/AccountReconciliationRestoreInterruptionTests` | F17: Theory über drei Abbruchpunkte; Abgleich wird eingestellt; zweiter Restore gelingt |
| `Restore_ShouldResumeCapture_WhenProcessEndedDuringImport` | dieselbe | F16 als hergestellter Zustand in neuem `DbContext`; Saldo aus dem Backup, nie 0 |
| `Restore_ShouldChangeNothing_WhenEvidenceCannotBeStored` | dieselbe | F19: Abbruch vor dem Löschen, danach Wiederholung |
| `Restore_ShouldProceed_WhenUnreadableEvidenceIsStored` | dieselbe | F18 |
| `ApplyAsync_ShouldWaitForSharedGate_WhenReconciliationIsRunning` | dieselbe | Dieselbe Gate-Instanz im direkt erzeugten Importer |
| `Import_ShouldNotReplaceExistingRun_WhenMerging` | dieselbe | Zusammenführender Import |
| `Import_ShouldUseDefaults_WhenFieldsAreMissing` | dieselbe | DTO-Defaults |
| `Import_ShouldAssignNewIds_WhenIdsBelongToAnotherUser` | dieselbe | Besitzer- und Id-Zuordnung |
| `Validate_ShouldRejectBackup_WhenVersionIsNotAllowed` | dieselbe | Versionsverhalten unverändert |
| `DeliverPendingAsync_ShouldCreateOneNotification_WhenRetriedOrConcurrent` | `Web/Services/Accounts/AccountReconciliationNotifierTests` | Genau einmal, Sprache, Empfänger, keine Beträge |
| `NotifyAsync_ShouldRespectRepeatInterval_WhenFindingIsUnchanged` | `Web/Services/Accounts/AccountIntegrityNotifierTests` | 24-Stunden-Regel mit Test-`TimeProvider` |
| `ExecuteAsync_ShouldReportSanitizedFailure_WhenRunFails` | `Web/Services/Accounts/AccountReconciliationTaskExecutorTests` | Status, Hinweis, keine Finanzdaten im Fehlertext |
| `RunPassAsync_ShouldDeferUser_WhenMaintenanceOverlaps` | `Web/Services/Accounts/AccountIntegrityMonitorTests` | Aufschub, dritter Aufschub, zweite Messung |
| `RunPassAsync_ShouldCheckUser_WhenRunFailedWithoutActiveTask` | dieselbe | Monitor bleibt nach Fehlschlag wirksam |
| `RunPassAsync_ShouldNeverCallWriteServices_WhenDivergenceExists` | dieselbe | Keine Korrektur, kein Rebuild |
| `CheckOnceAsync_ShouldNotifyAdmins_WhenMonitorStalls` | `Web/Services/Accounts/AccountIntegrityMonitorWatchdogTests` | Schwelle, Wiederholregel, Text ohne Finanz- und Benutzerdaten |
| `Validate_ShouldFail_WhenIntervalsAreInvalid` | `Web/Services/Accounts/AccountIntegrityMonitorOptionsTests` | Validierung, Standardwerte aus `appsettings.json` |
| `Render_ShouldShowOpenButton_OnlyWhenKeyHasTarget` | `Web/Components/Shared/HomeNotificationsTests` | `setup:`, `security:golden-cross:`, `security:error:`, neue Schlüssel, ungültige Id, `mcp-access:`, `security:trend-reversal:`, unbekannt |
| `LoadAsync_ShouldShowEntries_WhenRunExists` | `Web/ViewModels/Accounts/AccountReconciliationListViewModelTests` | Laden, Leerzustand, Fehler, Ribbon-Reihenfolge |
| `LoadAsync_ShouldShowPeriodValues_WhenAggregatesWereCorrected` | `Web/ViewModels/Accounts/AccountReconciliationAggregateListViewModelTests` | Details und Leerzustand |
| `Resources_ShouldContainSameKeys_WhenComparingGermanAndEnglish` | `Architecture/AccountReconciliationResourceTests` | Neue Schlüssel in beiden Sprachen |
| `Host_ShouldBeBlockedByWriteLock_WhenFileDatabaseIsUsed` | `FinanceManager.Tests.Integration/Infrastructure/FileDatabaseFactoryTests` | Selbsttest der Sperre |
| `Host_ShouldKeepDataAndSingleAdmin_WhenRestartedWithSameFile` | dieselbe | Neustart, kein `EnsureDeleted`, kein doppelter Administrator |
| `PrepareDatabase_ShouldRunBeforeHostStart_WhenConfigured` | dieselbe | Hook in beiden Dateimodi |
| `BackgroundTaskRunner_ShouldFollowMode_WhenConfigured` | dieselbe | `Disabled`, `Automatic`, `Manual` |
| `Startup_ShouldServeHealth_WhenReconciliationIsBlocked` | `FinanceManager.Tests.Integration/Accounts/AccountReconciliationStartupTests` | AK2; Health binnen 2 s bei angehaltenem Lauf |
| `Startup_ShouldResumeBootstrap_WhenMarkerIsOpen` | dieselbe | F14 |
| `Run_ShouldReportFailure_WhenDatabaseRemainsLocked` | dieselbe | F5 |
| `Monitor_ShouldDeliverPendingNotification_WhenFirstWriteFailed` | `FinanceManager.Tests.Integration/Accounts/AccountIntegrityMonitorTests` | F7 |
| `Monitor_ShouldCheckOtherUsers_WhenOneCheckFails` | dieselbe | F8 |
| `Monitor_ShouldNotifyAdmins_WhenCheckNeverReturns` | dieselbe | F9 |
| `Monitor_ShouldNotAlert_WhenRestoreOrRebuildIsRunning` | dieselbe | F10 |
| `GetEntries_ShouldReturnOnlyOwnData_WhenUsersDiffer` | `FinanceManager.Tests.Integration/ApiClient/ApiClientAccountReconciliationTests` | Alle drei Endpunkte, Paging, fremder Benutzer und Administrator |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `EnumCoverageTests` | Neues Mitglied und vier neue Enums |
| `BackupRestoreCoverageTests`, `SetupImportServiceTests` | Neue Entitäten und Schrittzahl; Dienste über `ReconciliationTestServices` |
| `BackupServiceTests`, `BackupServiceFullExportTests`, `CurrencyExchangeRateBackupRestoreTests`, `PostingReferenceBackupRestoreTests`, `ReportSuppressedExpectationBackupRestoreTests`, `SavingsPlanLinkBackupRestoreTests` | Registrierung über `ReconciliationTestServices`, soweit sie `ApplyAsync` aufrufen |
| `LegacySqliteDatabaseRecoveryTests` | Zustandsdatei im Ablauf |
| `TestWebApplicationFactory` | Neue Optionen gemäß „Testinfrastruktur“; Monitor standardmäßig aus |
| Tests, die beim Start eingestellte Tasks zählen | Zusätzlicher `AccountReconciliation`-Task für vorab angelegte Benutzer |
| `ListViewModelFactory`- und Kontenlisten-Tests | Neue Unterart und Ribbon-Aktion, soweit vollständige Listen geprüft werden |

Ohne Anpassung als Regression auszuführen: `SecurityPriceErrorRecoveryTests`, `SchemaPatcherSourceGuardTests`, `RazorRootAbsolutePathTests`, `PostingReversalServiceTests_BalanceConsistency` und die Aggregat-Suiten.

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Upgrade einer Vorversions-DB mit falschem Saldo und falschen Aggregaten bis Hinweis, Protokoll und Periodendetails | `Tests/Accounts/AccountReconciliationUpgradeTests` | AK2, AK3, AK5 | Nur ein echter Prozess verbindet Migration, Queue, DB und Browser |
| Pflicht (T4) | Benutzer ohne Konten sieht „keine Abweichungen“ und öffnet das leere Protokoll | dieselbe | AK3 | Abschluss muss auch ohne Daten sichtbar sein |
| Pflicht | Vollständig konsistente Konten: Hinweis „keine Abweichungen“, alle Konten mit Differenz 0 | dieselbe | AK2, AK3 | Sichtbarer Nachweis ohne Änderung |
| Pflicht | Fremder Benutzer und Administrator sehen weder Hinweis noch Protokoll | dieselbe | AK3 | Isolation über alle Schichten |
| Pflicht | Prozess während des Laufs beenden; Kaltstart bei `Pending` (F1, F2) | `Tests/Accounts/AccountReconciliationRestartTests` | AK2, AK3 | Queue-Verlust ist nur prozessübergreifend real |
| Pflicht (P1) | Lauf schlägt fehl, Hinweis sichtbar, Anwender startet Rebuild im Setup, Neustart, Protokoll zeigt die ursprünglichen Werte (F12) | dieselbe | AK2, AK3 | Genau dieser Bedienweg zerstörte sonst den alten Wert |
| Pflicht (P2, L1) | Prozessende während der Legacy-Recovery, Neustart, Anmeldung, Protokoll vollständig (F13) | dieselbe | AK2 | Nur ein echter Prozess-Kill belegt den Dateizustand |
| Pflicht (L2) | Restore im Setup bei offenem Lauf, Prozessende während des Imports, Neustart: Hinweis nennt die unterbrochene Wiederherstellung, Protokoll zeigt alte und neue Konten; anschließender Restore gelingt (F16) | `Tests/Accounts/AccountReconciliationRestoreTests` | AK2, AK3 | Beginnt mit einer Benutzeraktion; nur ein Prozess-Kill belegt den Zwischenstand |
| Pflicht (L3) | Unlesbarer Aggregatbetrag und unlesbare Buchung auf zwei Konten: Hinweis nennt ein nicht abgleichbares Konto, Protokoll zeigt „nicht lesbar“, Rebuild im Setup läuft mit Hinweis durch (F18) | `Tests/Accounts/AccountReconciliationUnreadableTests` | AK2, AK3 | Der Anwender muss Ursache und Ausweg verstehen |
| Pflicht | Falscher Saldo: Hinweis, Konto öffnen, Saldo unverändert | `Tests/Accounts/AccountIntegrityNotificationTests` | AK1, AK5 | Aktive Meldung beim Anwender |
| Pflicht (T1) | Je eine Aggregatzeile ändern und löschen: Hinweis, Konto öffnen, Aggregate unverändert zurücklesen | dieselbe | AK1, AK5 | Belegt den Aggregatweg bis zum Anwender |
| Pflicht (T5) | Verbindung trennen, Hinweis entsteht, Verbindung wiederherstellen, neu laden (F15) | dieselbe | AK3, AK5 | Persistenz über getrennte Verbindung |
| Pflicht (T2) | Unlesbarer Aggregatbetrag eines nach dem Bootstrap angelegten Benutzers: Administrator sieht binnen 30 s die Ausfallmeldung ohne Finanzdetails und ohne Schaltfläche; normaler Benutzer sieht sie nicht | `Tests/Accounts/AccountIntegrityMonitorStallTests` | Betriebsvertrag, Szenario 8 | Sichtbarkeit und Empfängertrennung |
| Pflicht (T3) | Altes Backup im Setup hochladen und wiederherstellen, Neustart, Protokoll über Ribbon öffnen, weiterhin genau ein Lauf mit unveränderter Versuchszahl | `Tests/Accounts/AccountReconciliationRestoreTests` | AK3 | Beginnt mit einer Benutzeraktion und endet in der Oberfläche |
| Pflicht | Protokoll über das Ribbon ohne Lauf; Zurück-Navigation; Details mit und ohne Periodenwerte | `Tests/Accounts/AccountReconciliationProtocolTests` | AK3 | Verständlicher Leerzustand |
| Pflicht | Hinweis mit `security:error:` öffnet das Wertpapier, `setup:` öffnet das Setup, unbekannter Schlüssel hat keine Schaltfläche | `Tests/Home/HomeNotificationLinksE2ETests` | Begleitkorrektur | Regression bestehender Hinweise |

Neue und geänderte Hilfen:

- `PlaywrightWebAppFixture`: Hook zur DB-Vorbereitung vor dem Start; Beenden und Neustarten mit derselben DB und wählbarer Umgebung, wobei DB, `-wal` und `-shm` erst beim endgültigen Aufräumen gelöscht werden; Monitor standardmäßig aus, damit inkonsistente Testdaten anderer Fälle keine Hinweise erzeugen.
- `Infrastructure/ReconciliationUpgradeWebAppFixture`: legt die DB auf Migrationsstand `20261212225705` an, füllt sie und startet erst dann den Server. Für den Fehlerfall migriert sie bei gestopptem Server vollständig und setzt einen ablehnenden Test-Trigger auf die **Korrektur** des Protokollsatzes; die Erfassung bleibt möglich. Derselbe Zustand liefert den offenen Lauf für F16; dort entfernt sie den Trigger vor dem Neustart. Vor dem letzten Neustart entfernt sie ihn.
- `ReverseProxyForwarder`: `InterruptAsync` beendet offene HTTP- und WebSocket-Verbindungen und weist neue ab, `Resume` hebt das auf. Die Offline-Emulation des Browsers genügt nicht, weil sie bestehende WebSockets nicht verlässlich trennt.

**Sichtprüfung (präzisiert durch Anwenderentscheidung vom 2026-12-29):** Screenshots von Abschlusshinweis, Divergenzmeldung, Ausfallmeldung, Protokollliste, Periodendetails und Leerzustand, jeweils Desktop und 390 × 844 im einzigen vorhandenen Dark Theme. Geprüft werden Lesbarkeit, Kontraste, vollständige Beträge, tatsächlich dunkle Darstellung und fehlender horizontaler Überlauf. Ein BoundingBox-Vergleich sichert Tabellen und Hinweise im Container ab. Es entstehen keine Dialoge.

**Revisionsvermerk zur Sichtprüfung:** Die ursprüngliche Planfassung verlangte dieselben Screenshots „hell und dunkel“. Die Abnahme-Sichtung vom 2026-12-29 ergab, dass alle Light/Dark-Paare byteidentische Scheinpaare waren, weil die Anwendung fest `<body class="dark-mode">` rendert und keine helle Theme-Variante besitzt. Der Anwender bestätigte am 2026-12-29 ausdrücklich Variante A: Es gibt nur das Dark Theme, und es soll kein weiteres Theme geben. Die Dark-only-Matrix ist daher keine Abkürzung des Nachweises, sondern die wahrheitsgemäße Produktmatrix; die frühere rote Abnahme der Scheinpaare bleibt historisch gültig und wird nicht umgedeutet.

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PlaywrightWebAppFixture` | Neue Hooks, Monitor standardmäßig aus |
| `ReverseProxyForwarder` | Unterbrechbare Verbindung; bestehende Proxy-Fälle bleiben unverändert |

Unverändert als Regression: `SecurityTrendReversalE2ETests`, `SetupBackupTabPlaywrightTests` und die vorhandenen Kontenfälle.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path | Start der neuen Version | Vorversions-DB; Konto 1 mit Rohsumme 90, Saldo 100, einem falschen und einem fehlenden Periodenwert; Konto 2 konsistent; noch kein Marker | Migration legt Marker an → Bootstrap legt Lauf an → Start antwortet → Task erfasst und korrigiert → Hinweis → Besitzer öffnet Protokoll und Details | Hinweis „2 Konten geprüft, 1 Saldo und 2 Periodenwerte berichtigt“; Protokoll 100 → 90, Differenz −10; Details zeigen beide Periodenwerte; Kontenliste zeigt 90 | E2E Upgrade |
| 2 | Falscher Saldo | Monitorlauf | Abgleich beendet, Saldo um 5 verändert | Zwei gleiche Messungen → Hinweis → Konto öffnen | Hinweis nennt Konto und Differenz; Saldo bleibt unverändert | E2E Integritätshinweis |
| 3 | Falsches Aggregat | Monitorlauf | Abgleich beendet, eine Periodenzeile geändert, eine gelöscht | wie 2 | Hinweis nennt 2 abweichende Periodenwerte; Aggregate bleiben unverändert | E2E Integritätshinweis (T1) |
| 4 | Leerer oder konsistenter Bestand | Start der neuen Version | (a) kein Benutzer, (b) Benutzer ohne Konten, (c) Konto ohne Buchungen mit Saldo 0, (d) nur konsistente Konten | (a) Bootstrap ohne Lauf; (b)–(d) Lauf ohne Änderung | (a) normale Registrierung, neuer Benutzer erhält keinen Lauf; (b)–(d) Hinweis „keine Abweichungen“ | Integration für (a); E2E für (b) und (d); Servicetest für (c) |
| 5 | Start bei wartendem Lauf | Start der neuen Version | Lauf wird im Test angehalten | Health abfragen, dann Lauf freigeben | Anwendung nutzbar; Hinweis erst nach Abschluss | Integrationstest Startup |
| 6 | Neustart | Prozess wird beendet | (a) Teil der Konten fertig, (b) Recovery unvollständig, (c) Marker offen | Neustart setzt selbsttätig am persistenten Stand fort | Genau ein Abschlusshinweis und vollständiges Protokoll | E2E F1, F2, F13; Integration F14 |
| 7 | Fehlschlag mit anschließendem Rebuild | Korrektur kann nicht gespeichert werden | Ausgangswerte erfasst | `Failed` → Meldung → Anwender startet Rebuild → nächster Start wiederholt den Lauf | Hinweis nennt Fehlschlag und automatische Wiederholung beim nächsten Start; Protokoll zeigt danach die ursprünglichen Werte | E2E F12, ergänzend F5 |
| 8 | Monitor bleibt aus | Prüfung scheitert dauerhaft | Aktiver Administrator, normaler Benutzer | Frist läuft ab → Watchdog meldet | Hinweis nur beim Administrator, ohne Finanzdetails; Anwendung bleibt nutzbar | E2E Ausfall (T2), F9, Gatter |
| 9 | Restore eines alten Backups | Anwender startet Restore im Setup | Abgleich beendet; Backup ohne neue Sektionen | Restore → Neustart → Ribbon „Abgleichsprotokoll“ | Protokoll weiter erreichbar; kein zweiter Lauf | E2E Restore (T3) |
| 10 | Echter Zielstand | Bereitstellung des Pre-Release | Echter Bestand | Projektagent prüft Start, Protokoll und Hinweis | Reales Ergebnis beim Besitzer | **unbewiesen, Projektschritt 7** |
| 11 | Getrennte Browserverbindung | Verbindung bricht ab, während ein Hinweis entsteht | Besitzer angemeldet auf der Startseite | Hinweis wird gespeichert → Verbindung kehrt zurück → Anwender lädt neu | Hinweis genau einmal sichtbar, Ziel erreichbar | E2E F15 (T5) |
| 12 | Unterbrochener Restore | Anwender startet Restore; Prozess endet währenddessen | Abgleich offen | Neustart → Abgleich erfasst fehlende Konten → Hinweis → Anwender wiederholt den Restore | Hinweis nennt die unvollständige Wiederherstellung; Protokoll enthält alte und neue Konten | E2E F16 (L2), F17 |
| 13 | Unlesbare Werte | Start der neuen Version | Konto 1 mit unlesbarem Periodenwert, Konto 2 mit unlesbarer Buchung | Konto 1 wird berichtigt, Konto 2 bleibt unverändert → Rebuild möglich → Restore löst den Fall | Hinweis nennt 1 nicht abgleichbares Konto und den Ausweg; Protokoll zeigt „nicht lesbar“ statt 0 | E2E F18 (L3); Restore und F19 als Servicetest |

Die lokale Abnahme ist erst erfolgreich, wenn die Szenarien 1 bis 9 und 11 bis 13, F1 bis F19, die Lastmessung und das Kalenderzeit-Gatter ausgeführt und mit Snapshot belegt sind.

## Abdeckung der Gegenprüfungen

| Lücke | Schließung im Plan |
|---|---|
| T1 | Szenario 3, `AccountIntegrityNotificationTests` |
| T2 | Szenario 8, `AccountIntegrityMonitorStallTests`; Auslöser ohne Testcode im Produkt |
| T3 | Szenario 9, `AccountReconciliationRestoreTests` mit echtem altem Backup |
| T4 | Szenario 4b, `AccountReconciliationUpgradeTests` |
| T5 | Szenario 11, F15, unterbrechbarer `ReverseProxyForwarder` |
| T6 | Abschnitt „Testinfrastruktur“ |
| P1 | Unveränderliche Ausgangswerte, Erfassung vor jedem Rebuild und Restore, F12 |
| P2 | Deklarativer Marker, atomarer Bootstrap, abbruchsichere Recovery, F13 und F14 |
| P3 | Scope-Ausschluss 7, Abschnitt „Sonde und Alarmweg“, akzeptierte Restlücke |
| P4 | Gatter mit zwei Instanzen; 24-Stunden-Regel ausdrücklich unbewiesen |
| P5 | Korrekturumfang und Sonde als bestätigt am 2026-12-28 dokumentiert |
| L1 | „Legacy-Recovery fortsetzen“ mit Z1 bis Z6, F13, `LegacyRecoveryResumeTests` |
| L2 | „Ausgangswerte erfassen“ und „Restore“, F16, F17, Szenario 12 |
| L3 | „Nicht erfassbare Werte“ mit E1 bis E5, F18, F19, Szenario 13 |
| L4 | „Testinfrastruktur“ mit Umsetzung von F5, F7 bis F10 und F14, `FileDatabaseFactoryTests` |
| Hinweis Nachkontrolle | Umfang sind genau die Konten mit Protokollsatz; vor `Completed` hat jedes Konto einen |
| Hinweis Gate | Konstruktor und Übergabe unter „`BackupService` / `SetupImportService`“ |
| Hinweis F13 | `LegacyDatabaseBuilder` unter „Testinfrastruktur“ |

## Offene Punkte

Keine.

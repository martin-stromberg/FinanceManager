# Übersetzte Anforderung: Integritätsmonitor und nicht blockierender Reconciliationslauf

Quelle: Entwicklungsschritt 3 des Meta-Projekts #745 (betriebliche Absicherung des in Schritt 2/#735 korrigierten Buchungskerns).

## Anforderungstyp

`Feature-Wunsch`

## Fachliche Zusammenfassung

Der seit Schritt 2 transaktional konsistent fortgeschriebene Buchungskern (Rohpostings, `PostingAggregate`-Tabellen, `Account.CurrentBalance`) erhält eine betriebliche Überwachungsschicht: Ein Integritätsmonitor vergleicht diese drei Ebenen regelmäßig bzw. an geeigneten Prüfpunkten und meldet Divergenzen aktiv als Frühwarnung, ohne sie zu korrigieren. Zusätzlich läuft beim Deployment ein einmaliger, den Anwendungsstart nicht blockierender Reconciliationslauf, der je Konto den bisherigen `Account.CurrentBalance`-Wert, den abgeglichenen neuen Wert und die Differenz persistent protokolliert und den Anwender nach Abschluss über den vorhandenen `Notification`-Mechanismus nachvollziehbar benachrichtigt.

## Fachlicher Scope

- **Verarbeitungseinheit:** Die Integritätslage eines Benutzerkontos, bestehend aus drei Vergleichsebenen: (a) Rohpostings (`Posting`, Geldseite = `PostingKind.Bank`-Buchungen je `AccountId`, kanonische Wahrheit = Rohsumme der `Posting.Amount` inklusive invertierter Storno-Vorzeichen), (b) vorberechnete `PostingAggregate`-Zeilen desselben Kontos, (c) `Account.CurrentBalance`. Beobachtet wird je Lauf die Menge aller Konten (bzw. eines definierten Prüfumfangs) und deren Divergenz zwischen diesen Ebenen; beim Reconciliationslauf zusätzlich die protokollierte einmalige Korrektur des `CurrentBalance` auf den Rohsummen-Sollwert sowie der kontobezogen divergierenden `PostingAggregate` aus denselben fachlich wirksamen Rohpostings, jeweils mit Protokollsatz je betroffenem Konto.
- **Auslösende Ereignisse:**
  - Integritätsmonitor: wiederkehrender Systemereignis-Trigger (regelmäßiger Hintergrundlauf) und/oder fachliche Prüfpunkte nach relevanten Buchungsmutationen; kein Nutzerereignis.
  - Reconciliationslauf: einmaliges Systemereignis beim Anwendungsstart nach dem Deployment, das diese Version einführt; asynchron und nicht blockierend.
- **Erwartete Wirkung:**
  - Monitor: Bei einer Divergenz entsteht eine aktive, für den Anwender sichtbare Frühwarnung (vorhandener `Notification`-Mechanismus, z. B. `NotificationType.SystemAlert`); ohne Divergenz bleibt der Lauf unsichtbar.
  - Reconciliationslauf: Persistenter Protokollstand je betroffenem Konto mit altem Wert, neuem Wert und Differenz; nach Abschluss eine persistent nachvollziehbare Benutzerbenachrichtigung, die den Abschluss anzeigt und auf den Protokollstand verweist. Ein stiller Hintergrundlauf ohne sichtbares Ergebnis ist nicht zulässig.
- **Umgang mit fehlenden Objekten:**
  - Fehlende Protokoll-/Laufkennzeichnung beim ersten Start: Protokollentität(en) und Einmal-Kennzeichen werden erzeugt (neue persistierte Artefakte).
  - Benutzer ohne Konten bzw. ohne Postings: Lauf läuft leer durch, Abschlussbenachrichtigung erfolgt trotzdem nachvollziehbar (ggf. „keine Divergenzen").
  - Fehlende/unvollständige Aggregate oder divergierende `CurrentBalance` im Bestand: vom Monitor als Divergenz gemeldet; beim einmaligen Reconciliationslauf werden `CurrentBalance` auf den Rohsummen-Wert und divergierende kontobezogene Aggregate auf die aus den Rohpostings berechneten Werte abgeglichen bzw. neu aufgebaut; beide Korrekturen werden protokolliert. „Neuer Wert“ ist der abgeglichene Wert (bestätigt durch Anwenderantwort vom 2026-12-28).
  - Notification-Objekte: wiederverwendet (bestehender Mechanismus), nicht neu erfunden.
- **Scope-Ausschlüsse:**
  - Kein neuer externer Kommunikationskanal (kein E-Mail, kein Push, kein neuer externer Dienst); ausschließlich der vorhandene benutzersichtbare `Notification`-/Audit-Mechanismus.
  - Der Monitor korrigiert nichts und ist kein Konsistenzmechanismus; die eigentliche Konsistenz bleibt Aufgabe der transaktionalen Fortschreibung aus Schritt 2.
  - Rebuilds (`BackgroundTaskType.RebuildAggregates` / `IPostingAggregateService.RebuildForUserAsync`) bleiben Diagnose-/Reparaturwerkzeuge und werden nicht zur Normalvoraussetzung für korrekte Salden; kein automatischer Aggregate-Rebuild als Standardpfad des Monitors. Ausnahme ist ausschließlich die einmalige, protokollierte Deployment-/Bestandsreconciliation dieses Schritts, die kontobezogen divergierende Aggregate mitbestätigt korrigiert bzw. neu aufbaut.
  - Keine Änderung an Wertpapierpositionslogik, FX-Bewertung oder MCP-Abstimmungsverträgen (Schritte 4–6).
  - Keine erneute Implementierung des Buchungskerns; nur Vergleichs-, Protokoll- und Meldungslogik.
  - Der erste Deployment-/Pre-Release-Lauf mit echten Bestandsdaten ist externer Nachweis und gehört zu Projektschritt 7, nicht zu diesem Schritt.

Alle sechs Scope-Ausschlüsse sind durch Anwenderantwort vom 2026-12-28 bestätigt. Die dort genannte Ausnahme des einmaligen protokollierten Reconciliationslaufs ändert nichts daran, dass der spätere Integritätsmonitor niemals korrigiert und keinen Rebuild startet.

## Betroffene Klassen und Komponenten

Voraussichtlich betroffene bzw. neue Artefakte (Namen sind Vorschläge, finale Benennung im Plan):

- **Datenmodell (neu, `FinanceManager.Domain`):**
  - Neue Protokoll-Entität(en) für den Reconciliationslauf, z. B. `AccountReconciliationRun` (Lauf-Kopf: Zeitpunkt, Status, Anzahl Konten) und `AccountReconciliationEntry` (je Konto: `AccountId`, `OwnerUserId`, alter Wert, neuer Wert, Differenz) — `OwnerUserId` nach Projektregel im Konstruktor.
  - Ggf. eigene Entität für Monitor-Befunde/Läufe (z. B. `IntegrityCheckRun`), falls Monitor-Meldungen persistent nachvollziehbar sein sollen; alternativ reicht die `Notification` als persistente Meldung.
  - Neue Enums (z. B. Lauf-/Prüfstatus) sind in `EnumCoverageTests` zu ergänzen.
- **Persistenz (`FinanceManager.Infrastructure`):** `AppDbContext`-Erweiterung (DbSets/Konfiguration), EF-Migration per `dotnet ef migrations add`; Backup-Vollständigkeit beachten: neue Entitäten in `BackupService.BuildBackupDataAsync` exportieren und in `SetupImportService` mit `TryGetProperty`-Guard importieren, nicht in `RequiredDataProperties`.
- **Services/Logik:**
  - Neue Use-Case-Verträge in `Application/<Fachbereich>/` (z. B. `IPostingIntegrityCheckService`, `IAccountReconciliationService`) mit Implementierungen in `Infrastructure/<Fachbereich>/`, die Rohsummen, Aggregate und `CurrentBalance` set-basiert vergleichen.
  - Hintergrundlauf: entweder neuer `IBackgroundTaskExecutor` + `BackgroundTaskType`-Eintrag (Vorbild `RebuildAggregatesTaskExecutor`, Anmeldung über `SchemaPatcher.RunPostMigrationPatches`-Enqueue-Muster) oder eigener `BackgroundService` in `Web/Services/` (Vorbild `MonthlyReminderScheduler`, `SecurityPriceWorker`) — beide Varianten erfüllen „nicht blockierend"; die Einmaligkeit erfordert ein persistentes Kennzeichen.
  - Benachrichtigung über `INotificationWriter` (`CreateForUserAsync`/`CreateForAdminsAsync`) mit `NotificationType.SystemAlert`; Titel/Texte über resx (de + en).
- **UI:** Notification-Oberfläche sowie eine kleine nur lesende Protokollansicht bei Konten; Benachrichtigung und Konten-Ribbon verweisen auf den Protokollstand (durch Anwenderantwort vom 2026-12-28 bestätigt).
- **Tests:** `FinanceManager.Tests/<Quellprojekt>/<Bereich>/` — kontrolliert erzeugte Divergenzen (Saldo, Aggregate) müssen erkannt und aktiv gemeldet werden; Nicht-Blockierung des Starts und Idempotenz/Einmaligkeit des Laufs; persistente Protokollierung (alt/neu/Differenz); Backup/Restore der neuen Entität(en); `EnumCoverageTests` bei neuen Enum-Mitgliedern; ggf. Integrations-/E2E-Test für die Benachrichtigung.

## Implementierungsansatz

- **Vergleichslogik:** Set-basierte Sollwert-Ermittlung aus Rohpostings je Konto (`SUM(Posting.Amount)` über `PostingKind.Bank`-Buchungen je `AccountId`, inklusive invertierter Storno-Vorzeichen — keine Paar-Eliminierung, keine Betragsbildung) und Abgleich gegen `Account.CurrentBalance` sowie gegen die zugehörigen `PostingAggregate`-Summen. Vorlage für die Dimensionierung: `PostingAggregateService.RebuildForUserAsync` (gleiche Scoping-Logik über Owner-IDs).
- **Monitor:** Periodischer `BackgroundService` bzw. Prüfpunkt-Hook, der die Vergleichslogik aufruft und bei Divergenzen `INotificationWriter` nutzt; explizit ohne Korrekturaufruf. Fail-safe: Fehler im Monitor dürfen den Anwendungsbetrieb nicht beeinträchtigen (loggen, weiterlaufen).
- **Reconciliationslauf:** Einmal-Trigger beim Start (nicht in `ApplyMigrationsAndSeed` synchron ausführen — Vorbild ist das Enqueue-Muster in `SchemaPatcher.RunPostMigrationPatches`, das `RebuildAggregates`-Tasks über `IBackgroundTaskManager` einstellt, oder ein selbststeuernder `BackgroundService`), persistente Einmal-Markierung (z. B. Lauf-Satz oder Einstellung), danach asynchroner Lauf mit Protokollierung je Konto (alt/neu/Differenz) und abschließender `SystemAlert`-Benachrichtigung mit Verweis auf den Protokollstand. Fehler des Laufs müssen protokolliert und ebenfalls sichtbar gemeldet werden (kein stilles Fehlschlagen).
- **Abhängigkeiten:** `Account`, `Posting`, `PostingAggregate`, `AppDbContext`, `INotificationWriter`/`Notification`, `IBackgroundTaskManager`/`BackgroundTaskRunner` bzw. `BackgroundService`-Infrastruktur, `SchemaPatcher` als Startanker, resx-Ressourcen.
- **Tests:** Divergenz-Nachweis durch kontrolliert veränderte `CurrentBalance`-/Aggregatwerte in Tests (Ansatzpunkte: bestehende Test-Hilfen `SimulatedSqliteBusyCommitInterceptor`, `SqliteWriteLock` nicht zwingend nötig; direkte Datenmanipulation im Test genügt).

## Konfiguration

Vorschlag (im Plan zu konkretisieren): Prüfintervall/-punkte des Monitors als Anwendungseinstellung in `Web/appsettings.json`; der fachliche Vergleich erfolgt mit exakter decimal-Gleichheit ohne Toleranz. Keine benutzer- oder datensatzbezogene Konfiguration. Der Reconciliationslauf ist nicht abschaltbar vorgesehen, aber einmalig (persistentes Kennzeichen statt Konfigurationsschalter).

## Bestätigte Auflösung ursprünglich offener Fragen

Quelle für alle folgenden Entscheidungen: Anwenderantwort vom 2026-12-28. Die Entscheidungen sind verbindlich; es bleiben keine offenen fachlichen Rückfragen.

1. **Korrekturumfang des Reconciliationslaufs:** Variante B. Der einmalige, nicht blockierende Reconciliationslauf korrigiert protokolliert sowohl `Account.CurrentBalance` als auch divergierende `PostingAggregate` bzw. baut kontobezogen divergierende Aggregate aus den fachlich wirksamen Rohpostings neu auf. Dies ist ausdrücklich eine einmalige protokollierte Deployment-/Bestandsreconciliation und keine Normalisierung eines manuellen Rebuilds als Betriebsvoraussetzung. Der spätere Integritätsmonitor korrigiert niemals.
2. **Einmaligkeit:** Der Lauf erfolgt einmalig bei Einführung dieser Version. Ein unfertiger oder fehlgeschlagener Lauf wird beim nächsten Anwendungsstart automatisch fortgesetzt bzw. erneut angestoßen; bereits protokollierte Konten werden nicht doppelt verarbeitet.
3. **Prüfpunkte und Umfang des Monitors:** Erste Prüfung zwei Minuten nach dem Anwendungsstart, danach stündlich und vollständig je Benutzer.
4. **Adressat der Meldungen:** Fachliche Befunde gehen nur an den jeweiligen Kontobesitzer. Technische Monitorausfälle gehen ohne Finanzdetails an aktive Administratoren.
5. **Verweisbarkeit des Protokolls:** Das persistente Protokoll ist Bestandteil von Backup/Restore und über eine kleine nur lesende Protokollansicht bei Konten nachlesbar. Benachrichtigung und Konten-Ribbon verweisen darauf.
6. **Divergenz-Definition/Schwelle:** Exakte decimal-Gleichheit ohne Toleranz.
7. **Fehlerfall des Laufs:** Automatischer Wiederanlauf beim nächsten Anwendungsstart; bereits protokollierte Konten werden nicht doppelt verarbeitet.
8. **Begleitkorrektur Benachrichtigungslinks:** Bei Benachrichtigungen ohne bekanntes Linkziel wird die bisher wirkungslose Öffnen-Schaltfläche nicht mehr angezeigt.
9. **Wiederkehrende Sonde:** Es gibt keine wiederkehrende künstliche Divergenz im produktiven Datenbestand. Der positive Hinweisweg wird lokal kontrolliert bewiesen. Die verbleibende Betriebsrestlücke — ein Monitor, der fälschlich nie etwas findet, könnte im Dauerbetrieb unentdeckt bleiben — ist in Plan, Scope und Nachweisgrenzen ausdrücklich als bewusst akzeptierte Restlücke zu dokumentieren.

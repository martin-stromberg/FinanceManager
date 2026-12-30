# Code-Review der DEFERRED-only-Vereinfachung des Integritätsmonitors

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Entfernung der Trigger-/Scan-State-Lösung. Dieses Review ersetzt die vorherige Kopie dieser Datei; die früheren Durchgänge bleiben als `review-code.1.md` bis `review-code.4.md` archiviert. Schwerpunkt waren die Schließung der beiden Befunde aus `review-code.4.md`, die Transaktions- und Snapshot-Semantik des vereinfachten Vollscans, Rückstände der entfernten Migration, Nebenläufigkeit mit Buchungen und Wartungsarbeiten sowie die geänderte Lastmessung. Produkt- und Testcode wurden nicht geändert.

## Ergebnis

**Status:** Befunde vorhanden

Die beiden Altbefunde aus `review-code.4.md` sind strukturell geschlossen: Es gibt keine handgeführte Trigger-Migration und keine triggerabhängige Skip-Exaktheit mehr. Die Monitorimplementierung selbst ist mit der expliziten deferred Lesetransaktion pro Konto fachlich nachvollziehbar und wird durch die vorliegenden Buchungsmessungen nicht als Performance-Rückfall belastet.

Zwei neue Punkte verhindern dennoch ein grünes Review:

1. **Mittel:** Die reine Verifikationslesetransaktion der Reconciliation ist entgegen ihrem eigenen Kommentar nicht deferred; sie reserviert über den EF-Standard `BEGIN IMMEDIATE` die SQLite-Schreibsperre für den vollständigen Rohdatenscan je Konto.
2. **Mittel:** Die `reconciliationActive`-Seitenmessung erzwingt keine tatsächliche Überlappung mit dem Abgleich; das finale DEFERRED-only-Artefakt meldet ausdrücklich `RunningObservedBeforeMeasurement=false`. Ein grüner Test kann daher den im Plan geforderten Modus „während des Abgleichs" unbewiesen lassen.

## Prüfumfang

Geprüft wurden insbesondere:

- `FinanceManager.Infrastructure/Accounts/AccountIntegrityCheckService.cs` vollständig,
- `FinanceManager.Infrastructure/Accounts/SqliteAccountRawReader.cs` und `AccountIntegrityComparer.cs`,
- Monitorsteuerung und Wartungsabgrenzung in `FinanceManager.Web/Services/Accounts/AccountIntegrityMonitor.cs`,
- Reconciliation-Verifikation und Korrekturtransaktionen in `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs`,
- die Direktmanipulations- und REPLACE-Tests in `FinanceManager.Tests/Infrastructure/Accounts/AccountIntegrityCheckServiceTests.cs`,
- `FinanceManager.Tests/Architecture/AccountIntegrityDeferredTransactionGuardTests.cs`,
- Migrationsstand, Snapshot und Rückstände der entfernten Sondermigration,
- `FinanceManager.Tests.E2E/Tests/Accounts/AccountIntegrityLoadMeasurementTests.cs` und das finale Artefakt `load-measurement-20261229-232030.json`.

## Schließung der Altbefunde

### Altbefund 1: handgeführte Trigger-Migration — geschlossen

Die Migration `20261229213113_AddAccountIntegrityChangeTracking` samt Designer und spezifischem Migrationstest ist im Arbeitsstand nicht mehr vorhanden. Eine Repositorysuche nach `AccountIntegrityChanges`, `AccountIntegrityScanState` und `AddAccountIntegrityChangeTracking` findet keine Produkt- oder Testcode-Rückstände mehr. `FinanceManager.Infrastructure/Migrations/AppDbContextModelSnapshot.cs:18` zeigt wieder auf `20261228233706_AddAccountReconciliation`; die Migrationsliste endet dort ebenfalls.

Zusätzlich meldete `dotnet ef migrations has-pending-model-changes --context AppDbContext --no-build`: **„No changes have been made to the model since the last migration."** Die Snapshot-/Modellfrage ist damit für den aktuellen Stand geschlossen. Die große Snapshot-Umformatierung ist überwiegend EF-10/11-Generatornoise und kein erkennbarer fachlicher Defekt.

### Altbefund 2: REPLACE-Lücke der triggerbasierten Skip-Exaktheit — geschlossen

Es existiert kein Scan-State und keine Skip-Entscheidung mehr. `AccountIntegrityCheckService.CheckUserAsync` scannt jedes Konto des Benutzers bei jedem Lauf (`AccountIntegrityCheckService.cs:51-60`). Damit kann eine SQLite-`REPLACE`-Konfliktlöschung nicht mehr durch einen veralteten Cache verdeckt werden; der Triggerabdeckungsbeweis ist für die Monitor-Exaktheit nicht mehr erforderlich.

Die Exaktheit ist zudem positiv abgesichert:

- direktes UPDATE einer Buchung nach sauberem Scan: `AccountIntegrityCheckServiceTests.cs:287-305`,
- direkte Aggregatmanipulation: `:313-329`,
- dedizierter `INSERT OR REPLACE`-Fall: `:339-372`,
- direktes DELETE einer Buchung: `:380-395`.

## Technische Bewertung der DEFERRED-only-Implementierung

### 1. Snapshot- und Sperrsemantik des Monitors — korrekt

`AccountIntegrityCheckService.cs:73-91` öffnet je Konto eine eigene, explizit deferred Transaktion und liest Konto, Rohpostings und Aggregate innerhalb derselben Transaktion. Danach wird zurückgerollt; geschrieben wird nicht. Das liefert eine konsistente Snapshot-Sicht je Konto. Eine kontoübergreifende Snapshot-Generation ist nicht erforderlich, weil der fachliche Vergleich strikt kontobezogen ist und Buchungen samt Saldo/Aggregaten atomar entweder vor oder nach dem Snapshot sichtbar sind.

Der Kommentar in `AccountIntegrityCheckService.cs:66-72` beschreibt das SQLite-Problem zutreffend: Microsoft.Data.Sqlite beginnt standardmäßig als `BEGIN IMMEDIATE`. Eine eigene Minimalprobe außerhalb des Repositories bestätigte in WAL:

- Default-/EF-Transaktion plus reine SELECT-Lesung: paralleler Writer schlägt mit `SQLite Error 5: database is locked` fehl,
- `BeginTransaction(deferred: true)` plus SELECT: paralleler Writer kommt durch.

Die produktive Standarddatenbank ist über die historische Migration in WAL; vorhandene FinanceManager-Test-/E2E-Datenbanken zeigten bei Stichprobe ebenfalls `journal_mode=wal`. Für den regulären Migrationspfad ist die WAL-Voraussetzung damit gegeben.

### 2. Vollscan ohne Scan-State — fachlich einfacher und derzeit nicht messbar regressiv

Der Verzicht auf Änderungsbuchführung entspricht der ursprünglichen Plansemantik eines vollständigen stündlichen Monitorlaufs. Er erhöht zwar die Lesearbeit, entfernt aber eine komplette Fehlerklasse: keine prozesslokale Kohärenzannahme, keine Triggerpflege, keine Restore-Invalidierung, keine migrationsunsichtbaren Schemaobjekte.

Das finale Implementierungsartefakt belastet keinen Buchungsperformance-Rückfall:

- monitorDisabled Median/P95: **47,50 / 59,28 ms**,
- monitorActive Median/P95: **29,72 / 34,96 ms**,
- nur Sample 1 liegt über 100 ms — in beiden Modi (deaktiviert 856,10 ms, aktiv 573,34 ms); der zweithöchste aktive Wert liegt bei 50,84 ms,
- kein erkennbares 350-ms-Cluster mehr.

Das ist ein Stressintervall von einer Sekunde; das Produktintervall ist eine Stunde. Aus dem Vollscan allein ergibt sich daher derzeit kein neuer Performance-Befund. Die Aussage gilt nur für den gemessenen 50.000-Buchungen-Bestand und ersetzt nicht die noch ausstehende formale Back-to-back-Abnahme.

### 3. Wartungs- und Restore-Nebenläufigkeit — ausreichend gegen falsche Monitorbefunde abgesichert

Der Monitor prüft den Maintenance-Zustand unmittelbar vor und nach jeder Messung (`AccountIntegrityMonitor.cs:301-335`) und deckt Reconciliation, Restore, Rebuild und Demo-Daten ab (`:356-368`). Es bleibt ein theoretisch sehr kleines Fenster, in dem eine sehr kurze Wartung zwischen beiden Prüfungen beginnt und endet. Selbst dann entsteht höchstens eine transient inkonsistente erste Messung: Die Benachrichtigung erfordert zwei gleiche Messungen im Abstand der Confirmation-Delay. Ein nach Abschluss der Wartung konsistenter zweiter Zustand erzeugt keinen Fehlalarm.

Die Kontoliste wird vor den einzelnen Kontotransaktionen gelesen (`AccountIntegrityCheckService.cs:41-49`). Das ist akzeptabel: Ein zwischenzeitlich gelöschtes Konto liefert in der Konto-Transaktion keine Zeile und wird übersprungen (`:82-87`); eine gleichzeitige Umbenennung kann nur die angezeigte Kontobezeichnung veralten lassen, nicht die Integritätsentscheidung verfälschen.

### 4. Architektur-Guard — nützlich, aber bewusst nur Teilabdeckung

`AccountIntegrityDeferredTransactionGuardTests.cs:23-36` pinnt genau ein `BeginTransaction(deferred: true)` im Monitor-Check; `:42-48` enthält einen sinnvollen Selbsttest des Musters. Der Guard ist textbasiert und kann nicht beweisen, dass alle Kommandos die Transaktion benutzen. Trotzdem ist er als billiger Regressionsschutz gegen das versehentliche Entfernen des zentralen deferred Modus sinnvoll. Er ist jedoch bewusst auf den Monitor begrenzt und schützt nicht die in Befund 1 beschriebene Reconciliation-Verifikation.

### 5. Änderung der Lastmessung — keine Abschwächung der numerischen Budgets, aber eine Überlappungslücke

Das Artefakt wird vor den Budget-Assertions geschrieben (`AccountIntegrityLoadMeasurementTests.cs:158-166`). Die numerischen Prüfungen selbst sind unverändert: keine Busy-Fehler, maximale Schreibprobe höchstens 500 ms, vollständige 200 Buchungen und P95/Median-Vergleich (`:163-176`). Der frühere Start der Schreibprobe ist für die Maximalstatistik neutral bis konservativ; frühe Nicht-Overlap-Samples können einen späteren Sperrkonflikt nicht verdecken.

Daran unabhängig besteht die in Befund 2 beschriebene methodische Lücke der Seitenmessung.

## Neue Befunde

### 1. Mittel — Die Reconciliation-Verifikation reserviert entgegen dem Kommentar die Schreibsperre für reine Lesescans

**Befund:** In `AccountReconciliationService.VerifyAsync` steht unmittelbar über der Transaktion der Kommentar „one short deferred read transaction per account: a consistent view without blocking writers" (`AccountReconciliationService.cs:481`). Die Implementierung verwendet jedoch den EF-Standard `db.Database.BeginTransactionAsync(ct)` (`:483`) und liest anschließend Konto, alle Rohpostings und alle Aggregatzeilen in dieser Transaktion (`:487-490`).

Der EF-Standard ist nachweislich nicht deferred. Die eigene Minimalprobe mit `db.Database.BeginTransactionAsync()` zeigte: Bereits eine reine SELECT-Transaktion blockierte einen parallelen Writer in WAL mit `database is locked`; bei explizitem `BeginTransaction(deferred: true)` lief derselbe Writer durch. Damit erzeugt die Verifikation genau die Sperrklasse, deren Beseitigung im Monitor als zentrale Performance-Korrektur begründet und jetzt sogar statisch guard-geschützt ist.

Die Verifikation schreibt nicht. Sie braucht die Writer-Reservierung auch nicht für ihre Semantik: Konsistente Buchungen ändern Postings, Saldo und Aggregate atomar; eine deferred Snapshot-Sicht ist daher für die Divergenzprüfung ausreichend. Eine kontoubergreifende Serialisierung sämtlicher Benutzerbuchungen stellt die aktuelle Transaktion ohnehin nicht her. Die Korrekturtransaktion in `CorrectAccountAsync` ist davon ausdrücklich ausgenommen: Sie schreibt und benötigt eine Schreib-/Serialisierungssemantik; der Befund betrifft nur die reine Verifikation.

Das finale 500-ms-Schreibprobenbudget wurde im gemessenen 50.000-Buchungen-Bestand nicht überschritten (Maximum 257,61 ms). Der Befund ist deshalb kein Nachweis einer bereits verletzten Zahlgrenze, sondern ein realer, vermeidbarer Skalierungs- und Nebenläufigkeitsdefekt: Die unnötige Writer-Reservierung wächst mit der Scanmenge je Konto und kann bei größeren Beständen Benutzerbuchungen oder andere Writer spürbar verzögern. Zusätzlich dokumentiert der Kommentar ein nicht eingehaltenes Designversprechen.

**Erwartete Korrektur:** Die reine Verifikation muss wie der Monitorscan explizit deferred geöffnet werden, idealerweise über eine gemeinsame, nicht kopierbare Helferstruktur oder zumindest denselben geprüften Aufruf auf der `SqliteConnection`. Der Regressionsschutz ist so zu erweitern, dass alle als „deferred read transaction" bezeichneten reinen Rohscan-Pfade abgedeckt sind. Danach sind fokussierte Reconciliation-/Integritätstests und wegen des veränderten Sperrverhaltens die Lastmessung erneut auszuführen.

### 2. Mittel — Die `reconciliationActive`-Seitenmessung beweist keine tatsächliche Abgleichs-Überlappung

**Befund:** Der Plan verlangt die Seitenaufrufe „während des Abgleichs" (`plan.md:628-631`). Der Test startet die Messung aber erst nach dem Neustart und der Running-Beobachtung (`AccountIntegrityLoadMeasurementTests.cs:119-125`). `runningObserved` wird lediglich ins Artefakt geschrieben (`:127-134`); es gibt keine Assertion, dass die Seitenmessung mit einem laufenden Abgleich überlappte. `CompletedWithinMeasurement` wird erst nach der Messung abgefragt (`:132`) und kann eine vorherige Überlappung nicht beweisen.

Das finale DEFERRED-only-Artefakt `load-measurement-20261229-232030.json` dokumentiert selbst `RunningObservedBeforeMeasurement=false`. Die Begründung im Testergebnis — die kleine Reconciliation sei bereits vor der Beobachtung beendet gewesen — bestätigt gerade das Problem: Für die als `reconciliationActive` bezeichneten 90 Seitenaufrufe liegt kein Überlappungsnachweis vor; im naheliegenden Ablauf entstanden sie weitgehend oder vollständig erst nach Abschluss des Abgleichs. Trotzdem endete der Test grün, weil keine Überlappung erzwungen wird.

Das ist keine Abschwächung der numerischen Budgets und entwertet nicht die früh gestartete 500-ms-Schreibprobe. Es ist aber eine Evidenzlücke genau für den planmäßig geforderten Seitenlastmodus: Ein zukünftiger grüner Lauf kann dasselbe Rennen erneut verlieren und die Reconciliation-Seitenphase praktisch unbelastet messen.

**Erwartete Korrektur:** Die Messung muss den Überlappungsnachweis verbindlich machen. Zulässige Wege sind etwa ein realistisch größerer Korrekturumfang im vorgegebenen Datenbestand, eine parallel laufende Zustandsbeobachtung mit zeitlichem Overlap-Witness oder ein sofortiger Messbeginn mit anschließendem Nachweis, dass mindestens ein Teil der Seitenaufrufe in den Running-Zustand fiel. Ein Lauf ohne diesen Nachweis muss als ungültig/failed gelten, nicht als grüne `reconciliationActive`-Messung. Danach ist das finale Artefakt erneut zu erzeugen.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet test FinanceManager.Tests` Filter `AccountIntegrityCheckServiceTests` + `AccountIntegrityMonitorTests` + `AccountIntegrityDeferredTransactionGuardTests` | **19/19 grün** | inklusive Direct-UPDATE/DELETE/REPLACE-Fullscan-Tests und Guard |
| `dotnet test FinanceManager.Tests.Integration` Filter `FinanceManager.Tests.Integration.Accounts.AccountIntegrityMonitorTests` | **4/4 grün** | Monitor-Benachrichtigungen, Deferral und Watchdog-Verhalten |
| `dotnet test FinanceManager.Tests --no-build` Filter `AccountReconciliationMigrationTests` + `BackupRestoreCoverageTests` + `LegacySqliteDatabaseRecoveryTests` | **32/32 grün** | Migration/Backup/Recovery-Fokus |
| `dotnet ef migrations has-pending-model-changes --context AppDbContext --no-build` | **keine Modelländerung** | Snapshot konsistent zur letzten Migration |
| SQLite-Minimalprobe außerhalb des Repositories | **reproduziert** | Default-/EF-Transaktion blockierte Writer trotz reinem SELECT; deferred Transaktion ließ Writer durch |
| Sichtung/Parsing `load-measurement-20261229-232030.json` | abgeschlossen | Buchungsbudget deutlich eingehalten; Schreibprobe n=108, Maximum 257,61 ms, 0 Busy-Fehler; `RunningObservedBeforeMeasurement=false` |

Es wurden keine neue vollständige E2E-Suite und keine neue vollständige Lastmessung gestartet.

## Restlücken und unbewiesene Punkte

- Die formale Back-to-back-Reacceptance der Tasks 175/178 mit frischem Baseline-Worktree steht weiterhin aus und wurde in dieser Review nicht ersetzt.
- Die gemessene Datenbasis bleibt der synthetische 50.000-Buchungen-Bestand; sehr große echte Einzelkonten und die Zielplattform sind weiterhin unbewiesen.
- Der Normfall ist WAL. Bei einem manuell auf non-WAL umgestellten SQLite-File verhindert `BEGIN DEFERRED` nicht, dass reine Leser Writer beim Commit blockieren können; dieser Zustand ist nicht der reguläre Migrationspfad, bleibt aber eine Betriebsprämisse.
- Datenbanken, die nur während der verworfenen internen Performance-Iteration die temporäre Tracking-Migration bereits angewendet hatten, können physische Trigger-/Tabellenreste besitzen. Das betrifft keinen unterstützten Release-Upgrade-Pfad, weil die Migration nie committet wurde; für reine Entwicklungsdatenbanken ist es als iterationsinterne Altlast zu verstehen.
- Die parallele Scan-/Schreib-Exaktheit wurde primär aus SQLite-Snapshot-Semantik und den seriellen Direktmanipulationstests bewertet; ein dedizierter Racewitness für Monitor gegen Buchung existiert nicht.

**Einordnung für die weitere Abnahme:** Die formale erneute Abnahme der Tasks 175/178 kann noch nicht beginnen. Befund 1 ändert Produktcode und damit den zu akzeptierenden Stand; Befund 2 betrifft die Beweiskraft der Task-178-Messung selbst. Nach Korrektur sind die Fokustests zu wiederholen und die formale Lastmessung mit frischer, direkt gepaarter Baseline sowie nachgewiesener Reconciliation-Überlappung auszuführen.

Maschinell lesbarer Status: **Befunde vorhanden**

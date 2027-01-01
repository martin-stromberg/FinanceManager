# Code-Review (Nachprüfung der korrigierten Fassung)

Unabhängige erneute Prüfung des uncommitteten Arbeitsstands des Branches nach der Korrektur der vier Befunde aus `review-code.1.md` (Archiv). Geprüft wurden die Korrekturen direkt im Code, ihre Nebenwirkungen auf Transaktionen/Rollback, Besitzerfilterung/Datenschutz, Backup/Restore-Kompatibilität, EF-/SQLite-Rohzugriff, Lokalisierung de/en, Rebuild-/Monitorverhalten und UI-Sicherheit sowie die Gesamtkonsistenz gegen `plan.md` und AGENTS.md. Es wurden keine Produktivdateien geändert; die Prüfung war rein lesend, ergänzt um eigene fokussierte Testläufe.

## Ergebnis

**Status:** Keine Befunde

Alle vier Altbefunde sind nachweislich und ohne erkennbare neue technische Lücke geschlossen. Die Korrekturen sind jeweils durch einen aussagekräftigen Regressionstest belegt, der die ursprüngliche Fehlerfalle real nachstellt (korrupte Zeilen-Id `'keine-guid'`, Capture/Rebuild-Trennung über zwei Aufrufe). Die eigenen fokussierten Testläufe dieser Review-Sitzung waren vollständig grün (siehe „Prüfumfang").

## Altbefund-Validierung

### 1. Hoch — Persistente unleserliche Salden im späteren Rebuild/Restore — **geschlossen**

- `AccountReconciliationBaselineService.CaptureCoreAsync` ermittelt unleserliche Salden jetzt zusätzlich persistent aus allen Protokollsätzen des Laufs: `PreviousBalanceRaw != null` führt unabhängig vom Erfassungszeitpunkt in `AccountsWithUnreadableBalance` (`FinanceManager.Infrastructure/Accounts/AccountReconciliationBaselineService.cs:212-231`). `PreviousBalanceRaw` bleibt bei lesbarem Saldo `null` und wird nur im Unleserlichkeitsfall gesetzt (`Zeilen 288-299`), das Kriterium ist damit genau.
- Der set-basierte E3-Ersatz in `PostingAggregateService.RebuildForUserAsync` läuft vor der EF-Materialisierung der Konten (`FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs`, Schritt 6 vor der `ownedAccounts`-Materialisierung); zuvor werden nur `Id`-Projektionen und Postings materialisiert, die im betroffenen Szenario lesbar sind. Die frühere Abfolge „Delete → Abbruch am korrupten Saldo" ist damit nicht mehr erreichbar.
- Ziellose Konten sind ebenfalls persistent ausgeschlossen (`NewBalance == null && Status == Captured`, Zeilen 219-225), sodass die destruktive Rebuild-Phase sie nicht erfasst.
- Regressionstest `RebuildForUserAsync_ShouldRepairUnreadableBalance_WhenCaptureRanEarlier` trennt Capture und Reparatur durch zwei getrennte `EnsureCapturedAsync`-Aufrufe und belegt die Reparatur auf 100 sowie den vollständigen Aggregatwiederaufbau (8 Zeilen) — in dieser Sitzung grün gelaufen.
- Nebenwirkungsprüfung: Der Nachweis ist unveränderliche Evidenz; ein bereits repariertes Konto bleibt daher dauerhaft in der Liste. Das ist unschädlich, weil der set-basierte Ersatz denselben aus den Buchungen berechneten Sollwert erneut schreibt, den der Rebuild ohnehin für jedes Konto anwendet (idempotent, kein Überschreiben abweichender Nutzereingaben — der Saldo ist in dieser Anwendung immer buchungsabgeleitet).

### 2. Mittel — E4-Fehlerabschluss mit Anzahl und Backup-Ausweg — **geschlossen**

- `AccountReconciliationRun.Fail` nimmt jetzt Zählparameter entgegen und persistiert sie (`FinanceManager.Domain/Accounts/AccountReconciliationRun.cs:143-157`); der Lauf berechnet sie beim Fehlerabschluss aus den Protokollsätzen (`ComputeEntryCountsAsync`, `FinanceManager.Infrastructure/Accounts/AccountReconciliationService.cs:255-274`) statt Nullen — dieselbe Zählweise wie im erfolgreichen Abschluss.
- Die Benachrichtigung nennt bei `UnresolvedAccountCount > 0` die Anzahl (`Reconciliation_Failed_UnresolvedPart`) und bei `TargetUnreadable` den Backup-Ausweg (`Reconciliation_Failed_BackupHint`) — ohne Beträge, Kontonamen oder Rohtexte (`AccountReconciliationNotifier.cs`, `ComposeResultText`). Die Protokollzusammenfassung zeigt denselben Ausweg unter dem Fehlerhinweis (`AccountReconciliationSummary.razor:63-66`).
- Der Executor-Fehlertext trägt `(unresolved accounts: N)` neben dem technischen Code (`AccountReconciliationTaskExecutor.cs`); die Texte liegen vollständig in de/en/neutral vor (`Pages.de/en/resx:3967-3976`).
- Verifikation gegen `plan.md:222` („der Task nennt die Anzahl") und `plan.md:229` („Der Hinweis nennt die Wiederherstellung eines Backups als Ausweg") — beide Forderungen erfüllt. Belegt durch erweiterte Service-Assertions sowie Notifier- und Executor-Tests, in dieser Sitzung grün.

### 3. Mittel — Kopierte Roh-Parsinglogik — **geschlossen**

- `AccountReconciliationBaselineService` verwendet in Capture und Zielauflösung durchgehend `SqliteAccountRawReader` (`AccountReconciliationBaselineService.cs:274,302,309,424`); die privaten GUID-/Parameter-/SQL-Kopien sind entfernt. Repositoryweite Suche zeigt `Guid.TryParse`/`ToUpperInvariant` im Reconciliation-Bereich nur noch im zentralen Reader.
- Die Bank-Kind-Bedingung ist die zentrale dokumentierte Kompilierzeitkonstante `SqliteAccountRawReader.BankPostingKindValue = (int)PostingKind.Bank` (`SqliteAccountRawReader.cs:23`), per Interpolation in allen Rohstatements; keine verstreute Zahl `0` mehr. Die verbliebenen `Kind = 0`-Vorkommen liegen in historischen Migrationen und sind nicht Teil dieser Logik.
- Auch `AccountIntegrityCheckService` (Monitor) nutzt denselben Reader (`AccountIntegrityCheckService.cs:71-78`) — Baseline, Korrektur, Verifikation und Monitor teilen damit eine einzige Parsingimplementierung; das Copy-Paste-Verbot der AGENTS.md ist nicht mehr verletzt.
- Die Rohzugriffe in `LegacySqliteDatabaseRecovery` sind ein davon unabhängiger, vorbestehender Legacy-Pfad und nicht Gegenstand des Befunds.

### 4. Mittel — `Guid.Empty`-Korrekturfalle bei ungültigen Aggregat-Zeilen-IDs — **geschlossen**

- Der zentrale Reader klassifiziert unlesbare oder leere Zeilen-Ids als `UnreadableAggregateRow` mit `RowIdUnreadable = true` inklusive Rohtext-Evidenz (`SqliteAccountRawReader.cs:184-207`); eine solche Zeile gelangt nie in die lesbare Trefferliste.
- Die Korrektur prüft diesen Zustand vor jedem Schreibzugriff, rollt die Kontotransaktion zurück und meldet `NonRepairableRowIdentity`; der Lauf endet mit `DatabaseDamaged` (E5) (`AccountReconciliationService.cs:356-367`, `174-180`). Die id-basierten UPDATE/DELETE-Schleifen erreichen nur Zeilen mit gültiger Id.
- Die Nachkontrolle verlangt `UnreadableRows.Count == 0` für Konsistenz (`Zeilen 504-507`) — eine Scheinkonvergenz ist ausgeschlossen.
- Regressionstest `RunAsync_ShouldFailWithDatabaseDamaged_WhenAggregateRowIdIsUnreadable` stellt die exakte Altfalle nach (`Id = 'keine-guid'` bei gültiger Dimension und gültigem Betrag) und belegt: Lauf `Failed` mit `DatabaseDamaged`, Kontosaldo unverändert, korrupte Zeile roh nachgewiesen unangetastet — in dieser Sitzung grün gelaufen. Der set-basierte Rebuild bleibt als nicht id-adressierter Reparaturweg bestehen, wie im Code dokumentiert.

## Neue Befunde

Keine. Die gezielte Nebenwirkungsprüfung ergab:

- **Transaktionen/Rollback:** Der E5-Rückbau erfolgt vor jedem Schreibzugriff; die Konto-Transaktionen bleiben atomar. Retry-Logik (Lock-Contention) unverändert korrekt.
- **Besitzerfilter/Datenschutz:** Alle neuen Zähl- und Textpfade arbeiten ausschließlich mit Anzahlen und technischen Codes; Lesepfade filtern auf `OwnerUserId` (`GetEntryAsync`, `GetEntriesAsync`, `GetAggregateDetailsAsync`); Benachrichtigungen enthalten weiterhin keine Beträge, Kontonamen oder Rohtexte.
- **Backup/Restore:** Protokollsektionen werden exportiert (`BackupService.cs:858-876`) und optional/atomar importiert; alte Backups ohne die Sektionen bleiben einlesbar (TryGetProperty-Guards, keine Erweiterung von `RequiredDataProperties`). Die Backup-/Restore-fokussierten Suiten liefen grün.
- **Lokalisierung:** Neue Schlüssel vollständig in de/en/neutral; `AccountReconciliationResourceTests` grün.
- **Rebuild-/Monitorverhalten:** Monitor read-only und unverändert auf dem zentralen Reader; Rebuild-Ausschluss-/Reparaturlogik wie oben verifiziert.
- **UI-Sicherheit:** Keine neuen root-absoluten Pfade in den geänderten/neuen Razor-Dateien; Pflichtlauf weiterhin nicht abbrechbar.
- **Build:** `FinanceManager.Tests` und `FinanceManager.Tests.E2E` kompilieren in dieser Sitzung mit 0 Fehlern.

## Beobachtungen (keine Befunde)

- Bei `DatabaseDamaged` nennt die Fehlerbenachrichtigung keinen Backup-Ausweg (anders als bei `TargetUnreadable`). Der Plan verlangt den Ausweg-Hinweis ausdrücklich nur für E4 dauerhaft (`plan.md:229`); für E5 sieht er den Ausweg im Restore-Pfad beim Betreiber (`plan.md:223`). Eine nutzerseitige Ergänzung wäre eine sinnvolle Usability-Überlegung, ist aber keine Plan- oder Regelverletzung.
- Der Executor-Fehlertext ist englischsprachig (`AccountReconciliation failed: {code} (unresolved accounts: N)`). Das folgt dem bereits im Erstreview als korrekt bewerteten Muster des sanitisierten technischen Fehlertexts; die nutzerseitigen Texte sind vollständig lokalisiert.
- Die optionalen `new`-Fallbacks in Konstruktoren bleiben der dokumentierte, im Erstreview nicht beanstandete Design-Smell — unverändert und weiterhin kein Regelverstoß.

## Prüfumfang

**Eigene Testläufe dieser Sitzung (alle auf dem unveränderten Arbeitsstand):**

- Build `FinanceManager.Tests`: 0 Fehler. Build `FinanceManager.Tests.E2E`: 0 Fehler.
- Fokussierter Verbund `AccountReconciliation*` + `PostingAggregateServiceBaseline` + `AccountReconciliationResourceTests` (enthält die vier neuen Regressionstests, Service-, Notifier-, Executor-, Summary-, Ressourcen-Guard-Suiten): **149/149 grün** (3 min 06 s).
- Backup/Restore-Verbund `SetupImportServiceTests` + `BackupRestoreCoverageTests` + `LegacySqliteDatabaseRecoveryTests`: **34/34 grün** (6 s).
- Integritäts-Verbund `AccountIntegrity*` (Comparer, Monitor, Notifier, ViewModels): **44/44 grün** (18 s).

**Nicht erneut ausgeführt:** Gesamtsuite, Integrations- und E2E-Läufe (gemäß Auftrag nur fokussierte Validierung; die Gesamtdurchläufe sind Abnahme-Task 175).

**Schwerpunktmäßig vollständig gelesen:** `SqliteAccountRawReader`, `AccountReconciliationBaselineService`, `AccountReconciliationService`, `PostingAggregateService.RebuildForUserAsync`, `AccountReconciliationRun`, `AccountReconciliationNotifier`, `AccountReconciliationTaskExecutor`, relevante Ausschnitte von `SetupImportService`/`BackupService` (Diff), `AccountReconciliationSummary.razor`, Ressourcen de/en, die vier neuen Regressionstests sowie `plan.md` (E1-E5, Rebuild-/Restore-Abschnitte).

## unbewiesen / verbleibende bewusste Restlücken

- Physikalisch beschädigte SQLite-Images (`SQLITE_CORRUPT`/`SQLITE_NOTADB`) bleiben wie im Erstreview unbewiesen; die `DatabaseDamaged`-Klassifikation ist per Servicetest belegt, nicht am real beschädigten Bestand.
- Gesamt-, Integrations- und E2E-Läufe auf dem finalen Stand stehen als Abnahme-Tasks noch aus; der externe Erstlauf mit realem Bestand bleibt Projektschritt 7.
- Sehr große Produktbestände innerhalb der Zeitbudgets und pathologische Dubletten-Bereinigung bleiben wie im Erstreview unbekannt.

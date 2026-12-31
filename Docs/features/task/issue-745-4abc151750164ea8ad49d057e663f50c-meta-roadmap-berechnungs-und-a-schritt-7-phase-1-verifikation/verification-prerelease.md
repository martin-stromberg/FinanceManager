# Pre-Release-Verifikation — Phase-1-Referenzabgleich

Status: in Vorbereitung — wird während der Durchführung fortgeschrieben.
Begonnen: 2026-12-31 (UTC). Reihenfolge laut plan.md: (1) lokale Vorverifikation [abgeschlossen, siehe verification-local.md] → (2) CI-Gate → (3) Admin-Merge → (4) Pre-Release-Generierung → (5) Verifikation gegen den Pre-Release-Stand.

## unbewiesen

- Alle sechs Referenzwerte sowie die Gegenprobe am Pre-Release-Stand (noch nicht ausgeführt).
- Reconciliationsnachweis am Testsystem — abhängig von MCP-`finance`-Erreichbarkeit; der MCP-Zugang war zu Beginn dieses Schritts wiederholt nicht erreichbar (connect failure, dokumentierte Versuche 19:44/19:58/20:00/20:57/21:05 UTC). Zugangsproblem ≠ Produktionsproblem; anhaltender Ausfall wird als Eskalation in clarifications.md geführt.
- Watchdog-Dauerbetrieb (Stundentakt über Tage, 24h-Wiederholregel) — bewusst dem Dauerbetrieb vorbehalten, nicht Teil dieses Nachweises.

## kaputt

Keine (Stand Verifikationsbeginn).

## unbekannt

- Zeitdrift der Referenzwerte seit dem 21.12.2026 (neue Buchungen/Kurse) — wird über Datenstand und Kurs-Stichtage aufgelöst.

## Herleitung der Prüfformeln (maschinell reproduzierbar)

Aus der Referenz-xlsx hergeleitet und an den Summenzeilen verifiziert (selbst nachgerechnet):

- `Kursperformance bereinigt (2026) = Σ (Wert heute EUR − Wert 01.01.2026 EUR) − Σ Einzahlungen` = 24.811,10 − 19.283,22 = **5.527,88** ✓ (deckt sich mit dem Referenzwert)
- Berichtsäquivalent: `DepotDevelopment[2026].YearEndValue − YearStartValue − NetFlow` — gleiche Größe auf Portfolioebene (Jahresendwert − Jahresanfangswert − Nettozufluss).
- `Nettodividenden` und `Nettoeinzahlungen` sind direkte Felder des Cashflow-DTO (`NetDividendsCurrentYear`, `NetDepositsCurrentYear`).
- Positionswerte: `fm_securities_analysis.openQuantity` am Testsystem bzw. Wertpapier-API am Verifikationsstand.

## Verifikationsumgebung (Vorbereitung)

- Primärer Zielstand: Testsystem (produktive Linux-Installation) über MCP `finance` — Version/Commit, `fm_securities_analysis`, `fm_task_status` (Hintergrundtask AccountReconciliation), `fm_admin_notifications` (Abschlussbenachrichtigung).
- Interferenzbefund lokale IIS (localhost:86): fremde aktive Nutzung am 2026-12-31 (fxqa-Logins 19:58/19:59, Applikationsrecycle 20:52, WAL-Aktivität) — die IIS-Site wird für diese Verifikation NICHT verwendet; stattdessen interferenzfreie separate Kestrel-Instanz unter `D:\temp\FinanceManager\verify-prerelease` (außerhalb des Repos). Abweichung vom Standardweg ist begründet durch Betriebsvertrag §4 (Interferenz → Isolation). Tatsächliche Bindung der Generalprobe: Port **5003** gemäß `appsettings.Production.json` (die ursprünglich geplante Env-Überschreibung auf Port 8090 wurde verworfen; erster Startversuch scheiterte an einer DI-Auflösung in `Program.Main` infolge der Env-Kombination, zweiter Start ohne Env-Override erfolgreich, Health `{"status":"ok"}`). Die Generalprobe nutzt einen selbst publizierten win-x64-Build des PR-Head-Commits `20b3e4f8` — inhaltlich identisch mit dem nach dem Merge in `staging` entstehenden Pre-Release-Baum, da PR #756 über dem fachlichen Stand nur noch einen dokumentationsseitigen Projektstatus-Commit trägt. Für die eigentliche Pre-Release-Verifikation wird das originale Release-Artefakt des neuen Tags heruntergeladen und dessen Commit-Zuordnung nachgewiesen; die wiederholte Backup-Einspielung wird durch Übernahme der in der Generalprobe bereits wiederhergestellten SQLite-Datenbank abgekürzt (gleicher Datenstand, Migrationen inhaltsgleich — beide Builds desselben Baums).
- Datenstand für den exakten Abgleich: Referenzbackup `backup-20261221210831` (der Validierungsdatenstand der xlsx), als ZIP neu gepackt unter `D:\temp\FinanceManager\Backups` (63.386.973 Bytes) — produktive Finanzdaten, nur lokale Verarbeitung, Löschung nach Abschluss.
- Ergänzend Gegenprobe am aktuellen Produktivdatenstand (frisches Backup über MCP), sofern MCP erreichbar.

## Durchführungsprotokoll

(wird fortgeschrieben)

### Generalprobe Restore-Kette (2026-12-31, lokale Verifikationsinstanz)

- Benutzerprovisionierung: `New-FinanceManagerDeveloper.ps1` gegen `http://localhost:5003` (Registrierung über öffentlichen Register-Endpunkt, anschließend Admin-Beförderung direkt in der Instanz-eigenen SQLite-DB — dokumentierte Ausnahme des Provisioning-Skripts, keine produktive Datenbank). `Auth__AllowSelfRegistration` in dieser Instanz gesetzt.
- Backup-Upload über `POST api/setup/backups/upload` (multipart): zunächst HTTP 403 — Ursache: die API-Controller verlangen ausschließlich das JWT-Bearer-Schema (`Authorize(AuthenticationSchemes = JwtBearer...)`), das Login-Cookie allein genügt nicht. Korrektur der Scratchpad-Skripte: JWT aus dem `FinanceManager.Auth`-Cookie als `Authorization: Bearer`-Header mitsenden.
- Restore-Start über `POST api/setup/backups/{id}/apply/start` verlangt zentrale Bestätigung: `confirmationText`/`expectedFileName` müssen exakt dem Backup-Dateinamen entsprechen (`Err_Backup_ConfirmationRequired` bei leerem Body) — Sicherheitsmechanismus wie spezifiziert wirksam.
- Duplikatschutz wirksam: erneuter Upload desselben Dateinamens wird mit `Err_Conflict_DuplicateFileName` abgelehnt; das Skript nutzt dann das vorhandene Backup.
- Wiederherstellung läuft als nicht blockierender Hintergrundtask (Status-Endpunkt `api/setup/backups/restore/status` liefert `running/processed/total` mit Abschnittsfortschritt, z. B. „Security Prices" 120.532 Zeilen). Beobachtete Einspielgeschwindigkeit SQLite: grob 60 Zeilen/s in der Security-Prices-Sektion — Gesamtdauer der Generalprobe rund 45–60 Minuten. Die Instanz blieb währenddessen bedienbar (Health 200).


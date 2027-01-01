# Integrationsnachweis — Schritt 7 (PR #756, Merge, Pre-Release)

Stand: abgeschlossen — Merge, Pre-Release-Generierung und produktive Auto-Update-Installation nachgewiesen.

## PR #756

- Titel: projekt: Schritt 7 in Arbeit (head: `task/issue-745-...-schritt-7-phase-1-verifikation`, base: `staging`)
- Head-Commit zum Prüfzeitpunkt: `20b3e4f887566a0220f87bb34d1ab8a303dc0da1` („projekt: Schritt 6 abgeschlossen — FX-EUR-Depotanalyse fertig, Verifikation ausstehend (Schritt 7)")
- Integrationsgehalt: Schritt 2 (#735 Aggregatposten), Schritt 3 (Integritätsmonitor + Reconciliation), Schritt 4 (#739 MCP-Abstimmung), Schritt 5 (#734 openQuantity), Schritt 6 (#741 FX-EUR-Bewertung) — jeweils einzeln abgenommen, siehe Projekt-`integration.md`/`acceptance-schritt-*.md`.

## CI-Gate (Lauf 53026619756)

| Check | Ergebnis | Dauer |
|---|---|---|
| static checks | pass | 4m12s |
| no pending backmerge | pass | 2s |
| detect-backmerge | pass | 13s |
| back-merge-skip | skipping | – |
| build & test | **pass** | 58m55s |

Hinweis: Der vorherige Lauf desselben Branches scheiterte ausschließlich am bekannten, in `3facc3bb` bereits behobenen flakigen `UserMaintenanceGateTests`-Race; keine fachliche Ursache.

## Admin-Merge

**ERFOLGT 2026-12-31 21:32:17 UTC durch martin-stromberg** (nach Eskalation C3; der Admin-Merge war für das Agentenkonto technisch unmöglich — mergedBy laut `gh pr view 756`: martin-stromberg). Merge-Commit auf `staging`: **`ad6319565359cf7adc6ea656e978acda1eb905f4`**. Die automatische Staging-to-Main-Promotion lief ebenfalls erfolgreich durch (Workflow-Lauf 53041687351, success).

Historischer Vermerk der Blockade (2026-12-31 20:38-20:44 UTC): `GraphQL: At least 1 approving review is required by reviewers with write access`; Agentenkonto `softwarewerkstatt` nur write, kein admin, eigenes Review zählt als PR-Autor nicht.

## Pre-Release-Generierung

- Workflow-Lauf: **53041687385** („Pre-Release"), getriggert durch den Merge-Push auf `staging`, headSha **`ad631956`**.
- **ABGESCHLOSSEN success 2026-12-31 22:38 UTC** (alle Jobs success, inkl. `build & test` mit vollständiger Suite und E2E).
- **Pre-Release v1.40.0-rc.15** (erstellt 22:38:43 UTC, isPrerelease=true): `targetCommitish = ad6319565359cf7adc6ea656e978acda1eb905f4` — **deckungsgleich mit dem Merge-Commit von PR #756**, Tag-Commit-Zuordnung damit nachgewiesen. Assets: `FinanceManager-v1.40.0-rc.15-linux-x64.zip`, `FinanceManager-v1.40.0-rc.15-win-x64.zip`, `update.json` (Update-Manifest für die produktive Auto-Update-Kette; die produktive Installation mit includePrereleases=true wird den Stand im nächsten Prüffenster erkennen).
- Artefakt-Verifikation: win-x64-Zip (80.425.263 Bytes) über `gh release download` bezogen, entpackt (758 Dateien) und mit übernommener SQLite-Datenbank der Dress-Rehearsal (gleicher Datenstand, Migrationen inhaltsgleich) als eigenständige Instanz gestartet — Verifikation wiederholt auf dem originalen Release-Artefakt: Bericht neu generiert 22:42:28 UTC, **alle Werte identisch zur Dress-Rehearsal** (Positionen 4/4 exakt, Nettodividenden exakt, die zwei eskalierten Werte numerisch identisch reproduziert) — der Pre-Release-Stand ist damit der verifizierte Stand, nicht nur ein inhaltsgleicher Eigenbau.

### Polling-Protokoll (spaltengenau, ohne --watch)

| Zeit (UTC) | databaseId | status | conclusion |
|---|---|---|---|
| 2026-12-31 21:52 | 53041687385 | in_progress | – |
| 2026-12-31 22:09 | 53041687385 | in_progress (build & test: E2E) | – |
| 2026-12-31 22:17–22:37 | 53041687385 | in_progress | – |
| 2026-12-31 22:40 | 53041687385 | **completed** | **success** |

## Bezug zum Verifikationsprotokoll

Die Verifikation der sechs Referenzwerte, der Gegenprobe und des Reconciliationslaufs ist in `verification-prerelease.md` bzw. `verification-reconciliation.md` dokumentiert und verweist auf den hier nachgewiesenen Tag/Commit.


## Produktive Auto-Update-Installation (2027-01-01)

Die produktive Auto-Update-Kette hat den hier nachgewiesenen Pre-Release ohne manuellen Eingriff installiert:

- Letzter erfolgreicher Adminstatus vor der Umstellung: **2027-01-01 02:00:18 UTC**, `installedVersion 1.40.0-rc.14`.
- Erster erfolgreicher Adminstatus nach der Umstellung: **2027-01-01 02:01:20 UTC**, `installedVersion 1.40.0-rc.15`, `commitSha ad6319565359cf7adc6ea656e978acda1eb905f4`, `runtimeIdentifier linux-x64`, `status NoUpdate`, `lastCheckedAt 2027-01-01T02:01:05.8825207Z`, `downloadedAssetName FinanceManager-v1.40.0-rc.15-linux-x64.zip`, `lastError null`.
- Die extern beobachtbare Umstellung liegt damit innerhalb einer Obergrenze von **62 Sekunden**; der exakte interne Installationsbeginn ist über MCP nicht sichtbar. Der Zeitpunkt entspricht dem konfigurierten Installationsfenster `scheduledInstallTime 03:00` bei serverlokaler UTC+1-Zeit.
- Unmittelbar nach dem Start des neuen Prozesses lief der einmalige `AccountReconciliation`-Hintergrundtask erfolgreich (02:01:03–02:01:16 UTC). Details stehen in `verification-reconciliation.md`; die produktiven Referenzwerte stehen in `verification-prerelease.md` und `test-results.md`.

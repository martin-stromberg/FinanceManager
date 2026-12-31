# Integrationsnachweis — Schritt 7 (PR #756, Merge, Pre-Release)

Stand: in Erstellung — wird beim Merge fortgeschrieben.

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

- Workflow-Lauf: **53041687385** („Pre-Release"), getriggert durch den Merge-Push auf `staging`, headSha **`ad631956`** (= Merge-Commit, deckungsgleich mit der Tag-Commit-Zuordnung — Verifikationsgegenstand).
- Status 21:32 UTC: gestartet; `static checks`/`detect-backmerge` success, `build & test` in Arbeit (Referenzdauer beim PR-Lauf: 58m55s).
- Tag/Artefakte/Commit-Zuordnung: wird nach Abschluss eingetragen (Polling-Protokoll unten).

### Polling-Protokoll (spaltengenau, ohne --watch)

| Zeit (UTC) | databaseId | status | conclusion |
|---|---|---|---|
| 2026-12-31 21:52 | 53041687385 | in_progress | – |
| 2026-12-31 22:0x | 53041687385 | in_progress (build & test) | – |

## Bezug zum Verifikationsprotokoll

Die Verifikation der sechs Referenzwerte, der Gegenprobe und des Reconciliationslaufs ist in `verification-prerelease.md` bzw. `verification-reconciliation.md` dokumentiert und verweist auf den hier nachgewiesenen Tag/Commit.

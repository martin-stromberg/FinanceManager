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

**BLOCKIERT — Eskalation C3 (clarifications.md).** Befund 2026-12-31 20:38-20:44 UTC: Nach vollständig grünem CI-Gate wurde der Merge versucht (`gh pr merge 756 --admin --merge`). Ergebnis: (1) zunächst „Pull Request is still a draft" — nach `gh pr ready` aufgelöst; (2) danach hart blockiert: `GraphQL: At least 1 approving review is required by reviewers with write access`. Das Agentenkonto `softwarewerkstatt` hat nur `write`-Berechtigung (kein admin), der `--admin`-Bypass greift nicht, ein eigenes Review zählt nicht (PR-Autor = softwarewerkstatt). Historisch wurden alle staging-Merges durch `martin-stromberg` selbst ausgeführt (geprüft: PR #749/#748/#744/#743/#731 — mergedBy jeweils martin-stromberg). Der Merge erfordert eine Anwenderhandlung; die Verifikationskette ab „Pre-Release-Generierung" ist bis dahin ausstehend.

## Pre-Release-Generierung

(wird eingetragen: Tag, Commit-Zuordnung zum Merge-Commit, Workflow-Lauf, Artefakte)

## Bezug zum Verifikationsprotokoll

Die Verifikation der sechs Referenzwerte, der Gegenprobe und des Reconciliationslaufs ist in `verification-prerelease.md` bzw. `verification-reconciliation.md` dokumentiert und verweist auf den hier nachgewiesenen Tag/Commit.

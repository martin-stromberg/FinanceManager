# Integrationsziel und Upstream-Abgleich

- Projekt-Basisbranch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a`
- Zielintegrationsbranch: `staging`
- Quelle: Projektanforderung in `issue.md` (fachliche Einzelissues sollen jeweils per PR gegen `staging` in das Pre-Release einfließen) sowie dokumentierter Repository-Staging-Workflow in `.github/workflows/staging-to-main-promotion.yml` und `CI-CD.md`.

## Upstream-Abgleiche

| Datum | Prüfung / Aktion | Ergebnis | Nachweis |
|-------|------------------|----------|----------|
| 2026-12-26 | Ausgangszustand vor erstem Entwicklungsschritt | Projekt-Basisbranch, `staging` und `origin/staging` stehen auf demselben Commit `e1dc59c596a4419472272feb6abf91e4a270330e`; kein Upstream-Nachzug erforderlich. | `git rev-list --left-right --count origin/staging...HEAD` → `0 0` |

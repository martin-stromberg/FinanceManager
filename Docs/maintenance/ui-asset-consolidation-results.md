# UI-/Asset-Konsolidierung #711 – Umsetzung und Nachweise

Status: Umsetzung nach Freigabe, Verifikation ausstehend.

- Entscheidungsvorlage v1: https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7872933688; unveränderte lokale Kopie in `ui-asset-consolidation-proposal.md`.
- Freigabe des Repository-Inhabers im Bearbeitungsdialog: „ist freigegeben“. Im Issue dokumentiert: https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7873021982.
- Umsetzungbaseline nach Fast-forward auf staging: `d10478908f161efe8d0cd04c06fad2e2111fd21d`.
- #714 weiterhin offen, Head `aca8badf4da402200c62b5d15e76811a67227b30`; #701 bleibt Promotion staging → main. Keine weiteren offenen PRs bei Beginn der Umsetzung.
- Zur unabhängigen Bearbeitung wird ausschließlich die freigegebene Regelmigration aus #714 übernommen: identische AGENTS.md, Entfernen der alten AGENT-/Copilot-Regeldateien und der AGENTS-Ignore-Zeile sowie dieselben aktuellen Dokumentations-/Razor-Kommentarverweise. K1–K3 werden nicht übernommen. E1/E5 bleiben bis zum erfolgreichen Nachweis unverändert.
- Eigenständige ES-Modul-Entscheidung einschließlich Konventionsergänzung: https://github.com/martin-stromberg/FinanceManager/issues/715; lokaler Issue-Text in `javascript-es-modules-issue.md`.

## Freigegebener Umfang

1. QuickEditTable nach Components/StatementDrafts, using und CSS-Pfadkommentar.
2. Klassische auth.js/scroll.js nach wwwroot/js, relative Script-Einbindungen und aktueller Hilfeverweis; Byteinhalt und Ladereihenfolge bleiben erhalten.
3. E1/E5 erst nach erfolgreicher Verifikation ausschließlich für konsolidierte Teile einengen.

Keine CSS-/Ressourcenmigration, Änderungen unter external/ oder neue Strukturautomatisierung. Bestehende Tests/Guards bleiben maßgeblich; kein direkter QuickEdit-bUnit-Test vorhanden.

## Verifikation

Ausstehend: Solution-Build, benannte Unit-/Integrations-/Guardtests, vollständige E2E-Suite und Root-/PathBase-Browser-/Asset-Nachweis gemäß Entscheidungsvorlage. Ergebnisse werden mit Befehlen, Fallzahlen und Belegpfaden ergänzt. Fehlende Checks gelten nicht als Erfolg.

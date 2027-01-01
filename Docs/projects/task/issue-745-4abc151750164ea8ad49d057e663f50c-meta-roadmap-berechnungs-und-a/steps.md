# Entwicklungsschritte – Projekt Meta: Roadmap Berechnungs- und Aggregationsarchitektur

Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a`

| # | Titel | Abhängigkeiten | Branch | Status | Verifikation |
|---|-------|----------------|--------|--------|--------------|
| 1 | Kanonische Storno- und Filtersemantik verbindlich dokumentieren | Keine | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik` | Fertig | abgeschlossen |
| 2 | Buchungs-, Salden- und Aggregatfortschreibung atomar konsistent machen | Keine | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-2-salden-aggregatkonsistenz` | Fertig | abgeschlossen |
| 3 | Integritätsmonitor und nicht blockierenden Reconciliationslauf einführen | 2 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-3-integritaetsmonitor-reconciliation` | Fertig | ausstehend |
| 4 | Serverseitige Abstimmungsaggregation und vollständige Buchungsmetadaten im MCP bereitstellen | Keine | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-4-mcp-abstimmungsaggregation` | Fertig | abgeschlossen |
| 5 | Wertpapierpositionen auf die kanonische Storno-Semantik ausrichten | 1 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-5-openquantity-storno` | Fertig | ausstehend |
| 6 | Depotanalyse positionsweise währungsrichtig in EUR bewerten | 1, 5 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-6-fx-eur-depotanalyse` | Fertig | ausstehend |
| 7 | Phase-1-Pre-Release-Verifikation und ersten Phasenabschluss durchführen | 2, 3, 5, 6 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-7-phase-1-verifikation` | Fertig | ausstehend |
| 8 | Portfolio-Report-Vertrag und JSON-Serialisierung ohne Veröffentlichung vorbereiten | 6 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-8-portfolio-report-vertrag` | Fertig | ausstehend |
| 9 | Portfolio-Report im MCP nach erneuter Owner-Freigabe bereitstellen | 6, 7, 8 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-9-portfolio-report-mcp` | In Arbeit (Freigabe erteilt) | ungeprüft |
| 10 | Phase-2-Abschluss für Verifizierbarkeit und MCP-Nachweise durchführen | 4, 8, 9 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-10-phase-2-abschluss` | Offen | ungeprüft |
| 11 | Zuordnungsfelder von Kontoauszug-Entwürfen direkt im MCP editierbar machen | Keine | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-11-draft-edit-zuordnungsfelder` | In Arbeit | ungeprüft |
| 12 | Phase-3- und Meta-Abschluss inklusive Pre-Release-Nachweis durchführen | 7, 10, 11, 13 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-12-meta-abschluss` | Offen | ungeprüft |
| 13 | FX-Kurseinstellungen, Kursübersichten, manuellen Abruf und Fehlersichtbarkeit umsetzen (#766) | 6 | `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-13-fx-kursverwaltung` | Offen | ungeprüft |

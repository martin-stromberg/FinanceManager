# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. Referenzdefinition deckt vollständige Paare, negative Storno-Mengen, bidirektional verlinkte Paare mit Vorzeichenanomalien, unvollständige/widersprüchliche Reste, historische Verkaufsvorzeichen und die Abgrenzung zu Geldseite (#735) und Abstimmungsmodi (#739) ab | Umsetzungsreihenfolge Schritt 1 (Referenzdokument mit Paar-/Restsemantik, Mengen-/Vorzeichenregeln, Diagnoseweg, Beispielmatrix, Abgrenzungen); Designentscheidungen „Pairing-Begriff", „Wertanomalien", „Historische Sell-Vorzeichen", „Gruppen-Nebenbuchungen"; deckt zudem die Präzisierungspunkte 1–6 und 8–9 aus `inventory.md` Abschnitt 9 ab | Pflichtbegriffssuche per `grep` über `referenzdefinition.md`; Ist-/Ziel-Abgleich gegen `inventory.md` Abschnitt 4 | Abgedeckt |
| 2. Behandlung bidirektional verlinkter Paare mit Vorzeichenanomalien und unvollständiger/widersprüchlicher Reste entspricht exakt der bestätigten Semantik | Designentscheidungen „Pairing-Begriff" (nur isolierte, vollständig bidirektionale Zwei-Posting-Paare eliminieren; mehrdeutige Cluster bleiben aktiv) und „Wertanomalien" (Wertkonsistenz ist Diagnose-, kein Eliminationskriterium); Akzeptanzszenarien 2 und 3 | Pflichtbegriffssuche auf normative Aussagen („anomale bidirektionale Paare", „aktive/markierte Reste") | Abgedeckt |
| 3. Semantik als verbindliche Produktdefinition formuliert, nicht aus Implementierung abgeleitet; #740-Stand gesondert als Ausgangsbasis beschrieben | Designentscheidung „Verhältnis zur #740-Ist-Semantik" (getrennte Kapitel Zielsemantik vs. Ist-Bestand mit Abweichungen); Programmablauf Schritt 2; Risiko „Dokumentationswiderspruch" | Ist-/Ziel-Abgleich gegen die Abweichungsmatrix in `inventory.md` Abschnitt 4 | Abgedeckt |
| 4. Bestehende #740-Datenqualitätsdiagnose als Sichtbarkeitsweg festgelegt; neue separate Datenqualitätsanwendung ausdrücklich ausgeschlossen | Scope-Ausschluss 3 (bestätigt 2026-12-26); Referenzinhalt „Diagnoseweg" in Umsetzungsreihenfolge Schritt 1 | Issue-Matrix-Suche und Pflichtbegriffssuche | Abgedeckt |
| 5. Eindeutige Referenzierbarkeit für spätere Umsetzungen ohne Ad-hoc-Filter oder erneute #740-Implementierung | Ablage unter `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`; Verlinkung aus `Docs/help/wertpapiermanagement/index.md`; Einordnungshinweis in `business-rules.md`; Issue-Bezugsmatrix (#734, #740, #741, #742, Abgrenzung #735/#739); Scope-Ausschlüsse 1–2; Scope-Klärung „kein Ad-hoc-Filter in `SecurityService`" | Issue-Matrix-Suche per `grep`; Akzeptanzszenario 1 (Happy Path Auffindbarkeit) | Abgedeckt (jedoch Lücke bei der verbindlichen Projektbeleg-Referenz, siehe unten) |
| 6. Keine Produktivlogik, keine Migration, keine API-/MCP-/UI-Änderung, keine GitHub-Issue-/Checkboxänderung | Scope-Ausschlüsse 1, 2, 4 und 5 (alle bestätigt); Umsetzung ausschließlich auf Dokumentations- und Lifecycle-Dateien beschränkt; Risiko „Scope-Creep" benannt | Git-Diff-Scope-Prüfung; unveränderte Regressionsbaseline | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Nicht ausgefüllt — die Testanforderungen sind vollständig; die Lücke liegt in einem fehlenden Umsetzungsschritt (siehe unten).

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein anwendungsseitiger Benutzerfluss: Der Schritt erzeugt ausschließlich eine repositoryversionierte Referenzdefinition; keine UI-/Nutzeraktion, keine CLI, keine externe Schnittstelle, keine Anwendungspersistenz | Kein E2E-Test | Nicht erforderlich mit Begründung: Nachweis über dokumentierte Datei-, Inhalts- und Scope-Prüfungen; unveränderte Gesamttestsuite als Regressionsbaseline |

## Fehlende oder unvollständige Planbestandteile

- [ ] **Verbindliche Referenz aus dem Projektbeleg fehlt als Umsetzungsschritt.** Die AGENTS.md-Ablagekonvention (Tabelle „Doku/Lifecycle") schreibt für dauerhafte Konzepte unter `Docs/planung/<thema>/` zwingend vor: „müssen aber vom zugehörigen Projektbeleg referenziert sein." Der Plan legt die Referenzdefinition unter `Docs/planung/wertpapier-storno-filtersemantik/` ab und begründet den Ort ausdrücklich mit dieser Konvention, enthält aber keinen Schritt, der den zugehörigen Projektbeleg (`Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/`, z. B. `project-plan.md` Schritt 1 oder `steps.md`) um einen Verweis auf die Referenzdefinition ergänzt. Ein `grep` über `Docs/projects/` zeigt, dass derzeit kein Projektbeleg auf `Docs/planung` referenziert; die dokumentierte Ausnahme E6 betrifft nur `Docs/planung/mcp-integration/`. Ohne diesen Schritt verletzt das Ergebnis die verbindliche Ablagekonvention und würde im Review beanstandet. Der Plan muss die Projektbeleg-Verlinkung als eigenen Schritt (oder Erweiterung von Umsetzungsschritt 2) samt Aktualisierung der Auffindbarkeits-Designentscheidung ergänzen. Bezug: Akzeptanzkriterium 5 (stabile Referenzierbarkeit) und requirement.md „verbindlicher Repository-Pfad".

## Hinweise

- Alle übrigen Prüfpunkte sind erfüllt: `Scope-Klärung` ist vollständig (Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung, Umgang mit fehlenden Objekten); alle fünf Scope-Ausschlüsse tragen Begründung und Status `bestätigt (2026-12-26)`; `Akzeptanzszenarien` enthält einen vollständigen Happy Path vom Auslöser (Bearbeiter sucht die Semantik) bis zur sichtbaren Wirkung (eindeutige Auffindbarkeit) inklusive Ausgangszustand ohne existierende Referenzdefinition; `Offene Punkte` ist leer.
- Keine schritteigene `inventory/querschnitt.md` vorhanden; der Plan begründet in der `Querschnittsliste` nachvollziehbar, warum die projektweiten Produktivfundstellen in diesem Dokumentationsschritt unverändert bleiben (Produktivänderungen ausdrücklich ausgeschlossen). Keine Lücke.
- Die Pflichtbegriffssuche sollte in der Umsetzung neben der „#735/#739-Abgrenzung" auch die drei Modusnamen `excludeReversalPairs`, `includeAll` und `netted` sowie den #740-Diagnoseweg (`PortfolioDataQualityDto`) explizit als Pflichtbegriffe führen, damit Akzeptanzkriterien 1 und 4 lückenlos nachgewiesen sind (Hinweis aus `plan-check.1.md`, weiterhin gültig).
- Die E2E-Baseline wurde laut `inventory.md` Abschnitt 8.2 gestartet; `inventory/test-results/baseline-e2e-tests.log` enthält bisher nur die Startzeile („Ausführen von Tests ... FinanceManager.Tests.E2E.dll", 1 Zeile, selbst geprüft). Der Testnachweis des Schritts muss das Endergebnis der E2E-Baseline auswerten.
- Die in `inventory.md` Abschnitt 10 dokumentierte Prozessabweichung (kein Subagent-Startwerkzeug in dieser Ausführungsumgebung) gilt auch für diese Gegenprüfung und ist im Abschlussbericht zu wiederholen.
- `inventory.md` Abschnitt 9 Punkt 7 (kompakte #740-Diagnose muss ihre Texte von „ausgeschlossen" auf „eliminiert bzw. aktiv, aber inkonsistent markiert" ausrichten) ist im Plan über den Referenzinhalt „Diagnoseweg" abgedeckt; bei der Umsetzung ist darauf zu achten, dass diese Ziel-Ausrichtung in der Referenzdefinition explizit normativ festgelegt wird, nicht nur implizit.

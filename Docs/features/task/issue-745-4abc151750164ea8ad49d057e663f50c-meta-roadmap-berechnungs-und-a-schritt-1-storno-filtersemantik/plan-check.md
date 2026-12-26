# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. Referenzdefinition deckt vollständige Paare, negative Storno-Mengen, bidirektional verlinkte Paare mit Vorzeichenanomalien, unvollständige/widersprüchliche Reste, historische Verkaufsvorzeichen und die Abgrenzung zu Geldseite (#735) und Abstimmungsmodi (#739) ab | Umsetzungsreihenfolge Schritt 1 (Referenzdokument mit normativen Begriffen, Paar-/Restsemantik, Mengen-/Vorzeichenregeln, Diagnoseweg, Beispielmatrix, Abgrenzungen); Designentscheidungen „Pairing-Begriff", „Wertanomalien", „Historische Sell-Vorzeichen" (Regel gilt niemals für Buy und niemals als Storno-Erkennung — deckt negative Storno-Mengen), „Gruppen-Nebenbuchungen", „Phantompositionen", „Ersetzung vorläufiger Buchungen"; Akzeptanzszenario 4 (Abgrenzung) | Pflichtbegriffssuche per `grep` über `referenzdefinition.md` inkl. negativer Storno-Mengen, Sell-Vorzeichen, #735/#739-Abgrenzung und der drei Modi `excludeReversalPairs`/`includeAll`/`netted`; Ist-/Ziel-Abgleich gegen `inventory.md` Abschnitt 4 | Abgedeckt |
| 2. Behandlung bidirektional verlinkter Paare mit Vorzeichenanomalien und unvollständiger/widersprüchlicher Reste entspricht exakt der bestätigten Semantik (Paare als Ganzes eliminieren und bei anomalen Werten ausweisen; Reste wie aktive Buchungen behandeln und sichtbar markieren) | Designentscheidung „Pairing-Begriff" (Elimination nur für isolierte, vollständig bidirektional verlinkte Zwei-Posting-Paare; überlappende/mehrdeutige Cluster bleiben aktiv); Designentscheidung „Wertanomalien" (Wertkonsistenz ist Diagnose-, kein Eliminationskriterium); Akzeptanzszenarien 2 und 3 | Pflichtbegriffssuche auf die normativen Aussagen „anomale bidirektionale Paare" und „aktive/markierte Reste"; dokumentierte Inhaltsprüfung der normativen Sätze und Beispiele | Abgedeckt |
| 3. Semantik als verbindliche Produktdefinition formuliert, nicht aus der Implementierung abgeleitet; #740-Stand gesondert als Ausgangsbasis beschrieben | Designentscheidung „Verhältnis zur #740-Ist-Semantik" (getrennte Kapitel Zielsemantik vs. implementierter Ausgangsbestand mit Abweichungen); Programmablauf Schritt 2; Risiko „Dokumentationswiderspruch" | Ist-/Ziel-Abgleich gegen die Abweichungsmatrix in `inventory.md` Abschnitt 4 | Abgedeckt |
| 4. Bestehende #740-Datenqualitätsdiagnose als Sichtbarkeitsweg festgelegt; neue separate Datenqualitätsanwendung ausdrücklich ausgeschlossen | Scope-Ausschluss 3 (bestätigt 2026-12-26); Referenzinhalt „Diagnoseweg" in Umsetzungsreihenfolge Schritt 1; Designentscheidung „Phantompositionen" (#740-Berichtsregel bleibt dokumentiert) | Pflichtbegriffssuche inkl. #740-Diagnoseweg über `PortfolioDataQualityDto`/`PortfolioDataQualityNotice`; Issue-Matrix-Suche | Abgedeckt |
| 5. Eindeutige Referenzierbarkeit für spätere Umsetzungen, ohne Ad-hoc-Filter oder erneute #740-Implementierung zu begründen | Ablage unter `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`; Verlinkung aus `Docs/help/wertpapiermanagement/index.md`; normativer Einordnungshinweis in `business-rules.md`; Projektbeleg-Verweis in `project-plan.md` (Umsetzungsschritt 3); Issue-Bezugsmatrix (#734, #740, #741, #742, Abgrenzung #735/#739); Scope-Ausschlüsse 1–2; Scope-Klärung „keinen Ad-hoc-Filter in `SecurityService`" | Issue-Matrix-Suche per `grep` (alle sechs Issue-Nummern eindeutig zugeordnet; kein Ad-hoc-Filter, keine erneute #740-Implementierung gefordert); Akzeptanzszenario 1 (Happy Path Auffindbarkeit) | Abgedeckt |
| 6. Keine Produktivlogik, keine Migration, keine API-/MCP-/UI-Änderung, keine GitHub-Issue-/Checkboxänderung | Scope-Ausschlüsse 1, 2, 4 und 5 (alle mit Status `bestätigt (2026-12-26)`); Umsetzung ausschließlich auf Dokumentations- und Lifecycle-Dateien beschränkt; Risiko „Scope-Creep" benannt | Git-Diff-Scope-Prüfung; unveränderte Regressionsbaseline | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Nicht ausgefüllt — Status `Plan vollständig`; jedes Akzeptanzkriterium trägt einen konkreten dokumentierten Prüfnachweis.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein anwendungsseitiger Benutzerfluss: Der Schritt erzeugt ausschließlich eine repositoryversionierte Referenzdefinition; keine UI-/Nutzeraktion, keine CLI, keine externe Schnittstelle, keine Anwendungspersistenz | Kein E2E-Test | Nicht erforderlich mit Begründung: sichtbare Wirkung ist Vorhandensein und Auffindbarkeit der Dokumentation, kein Laufzeitverhalten; Nachweis über dokumentierte Datei-, Inhalts- und Scope-Prüfungen sowie die unveränderte Gesamttestsuite als Regressionsbaseline |

## Fehlende oder unvollständige Planbestandteile

Nicht ausgefüllt — Status `Plan vollständig`.

## Hinweise

- `inventory.md` Abschnitt 9 Punkt 7 verlangt, dass die kompakte #740-Diagnose ihre Texte und Bedeutung von „ausgeschlossen" auf „eliminiert bzw. aktiv, aber inkonsistent markiert" ausrichtet. Im Plan ist dies über den Referenzinhalt „Diagnoseweg" abgedeckt; bei der Umsetzung ist darauf zu achten, dass die Ziel-Ausrichtung in der Referenzdefinition explizit normativ formuliert wird, nicht nur implizit (weiterhin gültiger Hinweis aus `plan-check.2.md`/`plan-check.3.md`).
- Vorläufige-Ersetzungskodierung: Die im vorherigen Check angemerkte Einordnungsfrage ist nun über die Designentscheidung „Ersetzung vorläufiger Buchungen" behoben — die enge Kodierung (vollständig bidirektional verlinkt, gleicher Subtyp, Original vorläufig mit Betrag `0`, Gegenbuchung Betrag `0`/Menge `null`) gilt als legitime Sonderform ohne Inkonsistenzausweis, jede Abweichung als Wertanomalie eines dennoch eliminierten Paares.
- E2E-Baseline: `inventory/test-results/baseline-e2e-tests.log` enthält weiterhin nur die Startzeile (1 Zeile, selbst geprüft). `inventory.md` Abschnitt 8.2 sieht die Auswertung im Testnachweis des Schritts vor; der gestartete Baseline-Lauf muss dort ausgewertet bzw. sein Endstand dokumentiert werden, damit die Inventurzusage eingelöst ist.
- Weitere Hilfedateien beschreiben die #740-Ist-Semantik mit Ausschlusslogik (`api.md`, `ablauf-technisch.md`, `beschreibung.md`, `ablauf-anwender.md`); der normative Einordnungshinweis ist nur in `business-rules.md` geplant. Die dauerhafte Auffindbarkeit ist über den `index.md`-Link gewährleistet; eine erweiterte Einordnung kann bei späterer Doku-Pflege erfolgen — keine Lücke gegen die Anforderung.
- Prozessabweichung: `inventory.md` Abschnitt 10 dokumentiert, dass frühe Artefakte ohne Subagenten erstellt wurden. Diese Gegenprüfung wurde direkt mit selbst ausgeführten Nachweisen (Dateilesungen, `grep`-Abgleich, Log-Prüfung) erstellt; die Abweichung ist im Abschlussbericht zu wiederholen.

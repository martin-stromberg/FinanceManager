# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. Referenzdefinition deckt vollständige Paare, negative Storno-Mengen, bidirektional verlinkte Paare mit Vorzeichenanomalien, unvollständige/widersprüchliche Reste, historische Verkaufsvorzeichen und die Abgrenzung zu Geldseite (#735) und Abstimmungsmodi (#739) ab | Umsetzungsreihenfolge Schritt 1 (Referenzdokument mit normativen Begriffen, Paar-/Restsemantik, Mengen-/Vorzeichenregeln, Diagnoseweg, Beispielmatrix, Abgrenzungen); Designentscheidungen „Pairing-Begriff", „Wertanomalien", „Historische Sell-Vorzeichen", „Gruppen-Nebenbuchungen", „Phantompositionen" | Pflichtbegriffssuche per `grep` über `referenzdefinition.md` (alle genannten Themenfelder als normative Aussagen); Ist-/Ziel-Abgleich gegen `inventory.md` Abschnitt 4 | Abgedeckt |
| 2. Behandlung bidirektional verlinkter Paare mit Vorzeichenanomalien und unvollständiger/widersprüchlicher Reste entspricht exakt der bestätigten Semantik (Paare als Ganzes eliminieren und bei anomalen Werten ausweisen; Reste wie aktive Buchungen behandeln und sichtbar markieren) | Designentscheidung „Pairing-Begriff" (Elimination nur für isolierte, vollständig bidirektional verlinkte Zwei-Posting-Paare; mehrdeutige Cluster bleiben aktiv); Designentscheidung „Wertanomalien" (Wertkonsistenz ist Diagnose-, kein Eliminationskriterium); Akzeptanzszenarien 2 und 3 | Pflichtbegriffssuche auf die normativen Aussagen „anomale bidirektionale Paare" und „aktive/markierte Reste"; dokumentierte Inhaltsprüfung der normativen Sätze und Beispiele | Abgedeckt |
| 3. Semantik als verbindliche Produktdefinition formuliert, nicht aus der Implementierung abgeleitet; #740-Stand gesondert als Ausgangsbasis beschrieben | Designentscheidung „Verhältnis zur #740-Ist-Semantik" (getrennte Kapitel Zielsemantik vs. Ist-Bestand mit Abweichungen); Programmablauf Schritt 2; Risiko „Dokumentationswiderspruch" | Ist-/Ziel-Abgleich gegen die Abweichungsmatrix in `inventory.md` Abschnitt 4 | Abgedeckt |
| 4. Bestehende #740-Datenqualitätsdiagnose als Sichtbarkeitsweg festgelegt; neue separate Datenqualitätsanwendung ausdrücklich ausgeschlossen | Scope-Ausschluss 3 (bestätigt 2026-12-26); Referenzinhalt „Diagnoseweg" in Umsetzungsreihenfolge Schritt 1; Designentscheidung „Phantompositionen" (#740-Berichtsregel bleibt dokumentiert) | Pflichtbegriffssuche inkl. `#740-Diagnoseweg über PortfolioDataQualityDto/PortfolioDataQualityNotice`; Issue-Matrix-Suche | Abgedeckt |
| 5. Eindeutige Referenzierbarkeit für spätere Umsetzungen, ohne Ad-hoc-Filter oder erneute #740-Implementierung zu begründen | Ablage unter `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`; Verlinkung aus `Docs/help/wertpapiermanagement/index.md`; Einordnungshinweis in `business-rules.md`; Projektbeleg-Verweis in `project-plan.md` (Umsetzungsschritt 3); Issue-Bezugsmatrix im Referenzdokument; Scope-Ausschlüsse 1–2; Scope-Klärung „kein Ad-hoc-Filter in `SecurityService`" | Issue-Matrix-Suche per `grep` (`#734`, `#740`, `#741`, `#742`, `#735`, `#739` eindeutig zugeordnet; kein Ad-hoc-Filter, keine erneute #740-Implementierung gefordert); Akzeptanzszenario 1 (Happy Path Auffindbarkeit) | Abgedeckt |
| 6. Keine Produktivlogik, keine Migration, keine API-/MCP-/UI-Änderung, keine GitHub-Issue-/Checkboxänderung | Scope-Ausschlüsse 1, 2, 4 und 5 (alle bestätigt 2026-12-26); Umsetzung ausschließlich auf Dokumentations- und Lifecycle-Dateien beschränkt; Risiko „Scope-Creep" benannt | Git-Diff-Scope-Prüfung; unveränderte Regressionsbaseline | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Nicht ausgefüllt — Status `Plan vollständig`; jedes Akzeptanzkriterium trägt einen konkreten dokumentierten Prüfnachweis.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein anwendungsseitiger Benutzerfluss: Der Schritt erzeugt ausschließlich eine repositoryversionierte Referenzdefinition; keine UI-/Nutzeraktion, keine CLI, keine externe Schnittstelle, keine Anwendungspersistenz | Kein E2E-Test | Nicht erforderlich mit Begründung: sichtbare Wirkung ist Vorhandensein und Auffindbarkeit der Dokumentation, kein Laufzeitverhalten; Nachweis über dokumentierte Datei-, Inhalts- und Scope-Prüfungen sowie die unveränderte Gesamttestsuite als Regressionsbaseline |

## Fehlende oder unvollständige Planbestandteile

Nicht ausgefüllt — Status `Plan vollständig`.

## Hinweise

- Die in `plan-check.2.md` gemeldete Lücke (fehlende verbindliche Referenz aus dem Projektbeleg gemäß AGENTS.md-Ablagekonvention für `Docs/planung/`) ist im aktuellen Plan behoben: Umsetzungsschritt 3 „Projektbeleg referenzieren" und die Designentscheidung „Auffindbarkeit" enthalten den Verweis auf `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md` (selbst geprüft an `plan.md` Zeilen 31, 47 und 94–96).
- `inventory.md` Abschnitt 9 Punkt 7 (kompakte #740-Diagnose muss ihre Texte von „ausgeschlossen" auf „eliminiert bzw. aktiv, aber inkonsistent markiert" ausrichten) ist im Plan über den Referenzinhalt „Diagnoseweg" abgedeckt; bei der Umsetzung ist darauf zu achten, dass diese Ziel-Ausrichtung in der Referenzdefinition explizit normativ festgelegt wird, nicht nur implizit (weiterhin gültiger Hinweis aus `plan-check.2.md`).
- Vorläufige-Ersetzungskodierung: Die Inventur (Abschnitte 3.1 und 3.3) dokumentiert einen Ist-Sonderfall des Resolvers für die Ersetzung vorläufiger Buchungen (Betrag `0`/Menge `null`). Die Referenzdefinition sollte explizit einordnen, ob diese Kodierung als reguläres vollständiges Paar mit anomalen Werten (Elimination plus Inkonsistenzausweis) oder als legitime Sonderform ohne Inkonsistenzausweis gilt; die bestätigte Semantik legt das nicht fest, und eine ungeprüfte Anwendung der Regel „Werte nur Diagnosekriterium" würde jede reguläre Ersetzung als Inkonsistenz markieren.
- E2E-Baseline: `inventory/test-results/baseline-e2e-tests.log` enthält weiterhin nur die Startzeile (1 Zeile, selbst geprüft). `inventory.md` Abschnitt 8.2 sieht die Auswertung im Testnachweis des Schritts vor. Der Plan begründet E2E als nicht fachlich betroffen; der Testnachweis sollte den gestarteten Baseline-Lauf dennoch auswerten bzw. seinen Endstand dokumentieren, damit die Inventurzusage eingelöst ist.
- Weitere Hilfedateien beschreiben die #740-Ist-Semantik mit Ausschlusslogik (`api.md` Zeilen 134–136, `ablauf-technisch.md` Abschnitt 2a, `beschreibung.md`, `ablauf-anwender.md`); der normative Einordnungshinweis ist nur in `business-rules.md` geplant. Die dauerhafte Auffindbarkeit ist über den `index.md`-Link gewährleistet; eine erweiterte Einordnung kann bei späterer Doku-Pflege erfolgen — keine Lücke gegen die Anforderung.
- Prozessabweichung: `inventory.md` Abschnitt 10 dokumentiert, dass frühe Artefakte ohne Subagenten erstellt wurden. Diese Gegenprüfung wurde direkt mit selbst ausgeführten Nachweisen (Dateilesungen, `grep`, `wc`, Log-Prüfung) erstellt; die Abweichung ist im Abschlussbericht zu wiederholen.

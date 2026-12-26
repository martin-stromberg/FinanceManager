# Umsetzungsplan: Kanonische Storno- und Filtersemantik für Wertpapiertransaktionen

## Übersicht

Es wird ausschließlich eine verbindliche, stabil referenzierbare Produktsemantik für wirksame Wertpapiertransaktionen dokumentiert. Die bestehende #740-Implementierung wird als Ausgangsbasis beschrieben und von der kanonischen Zielsemantik klar abgegrenzt; Produktivcode, Datenmodell, API, MCP und UI bleiben unverändert.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Die kanonische Referenzdefinition für Auswahl und Bewertung wirksamer Wertpapiertransaktionen im Kontext von #734, #740, #741 und #742, inklusive Abgrenzung zu #735 und #739. |
| Auslösende Ereignisse | Orchestrierter Entwicklungsschritt 1 des Meta-Projekts #745; kein Laufzeitereignis der Anwendung. |
| Erwartete Wirkung | Ein versioniertes, eindeutig auffindbares Referenzdokument, das spätere Umsetzungen verbindlich steuert und keinen Ad-hoc-Filter in `SecurityService` begründet. |
| Umgang mit fehlenden Objekten | Kanonische Referenzdefinition: **erzeugen**. Dauerhafte Auffindbarkeit: **erzeugen** durch Verlinkung aus der Wertpapierdokumentation. Bestehender #740-Stand: **wiederverwenden**/dokumentieren. Bestehende #740-Diagnose: **wiederverwenden** als Sichtbarkeitsweg. GitHub-Issue-Texte: **unverändert lassen**. Produktivcode, Migrationen und UI: **verwerfen**/nicht anlegen. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Produktivimplementierung von #734, #738 oder #740 | Durch den Schrittauftrag verbindlich vorgegeben | bestätigt (2026-12-26) |
| 2 | Keine erneute Implementierung von #740 | #740 ist fachlich erledigt; nur Bestand und Abweichungen werden dokumentiert | bestätigt (2026-12-26) |
| 3 | Keine neue separate Datenqualitätsanwendung | Anwenderentscheidung: bestehende #740-Diagnose verwenden | bestätigt (2026-12-26) |
| 4 | Keine GitHub-Issue- oder Checkboxänderungen | In diesem Schritt ausdrücklich untersagt; Auffindbarkeit wird repositoryseitig hergestellt | bestätigt (2026-12-26) |
| 5 | Keine neue produktive Test- oder Guard-Implementierung | Reine Semantikdefinition; die inhaltliche Prüfung erfolgt über dokumentierte Review- und Vergleichsnachweise ohne neue Produktivlogik | bestätigt (2026-12-26) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Ablage der Referenzdefinition | `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md` | Dauerhaftes Konzept gemäß Ablagekonvention; unabhängig vom flüchtigen Feature-Beleg und damit für spätere Issues stabil referenzierbar. |
| Auffindbarkeit | Verlinkung aus `Docs/help/wertpapiermanagement/index.md`, normativer Einordnungshinweis im #740-Abschnitt von `Docs/help/wertpapiermanagement/business-rules.md`, Verweis im Projektbeleg `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md`; zusätzlich Issue-Bezugsmatrix im Referenzdokument | GitHub-Issues dürfen nicht geändert werden. Die Matrix nennt #734, #740, #741 und #742 suchbar und eindeutig; Hilfe und Projektbeleg machen den Pfad dauerhaft auffindbar und erfüllen die Ablagekonvention für `Docs/planung/`. |
| Verhältnis zur #740-Ist-Semantik | Getrennte Kapitel „verbindliche Zielsemantik“ und „implementierter #740-Ausgangsbestand mit Abweichungen“ | Verhindert, dass die vorhandene Implementierung fälschlich als Produktdefinition übernommen wird. |
| Pairing-Begriff | Elimination nur für isolierte, vollständig bidirektional verlinkte Zwei-Posting-Paare; überlappende/kettenförmige oder mehrdeutige Referenzcluster gelten als nicht eindeutig und bleiben aktiv | Der Anwender hat volle bidirektionale Paare als eliminierbar bestätigt, zugleich aber mehrdeutige Reste ausdrücklich von Elimination und Raterei ausgenommen. |
| Wertanomalien | Wertkonsistenz ist kein Eliminationskriterium, sondern nur Diagnosekriterium | Entspricht exakt der bestätigten Altbestandsregel: Verknüpfungsstruktur entscheidet über Paar-Elimination, Werte entscheiden über Inkonsistenzmarkierung. |
| Ersetzung vorläufiger Buchungen | Eine vorläufige Ersetzung ist nur dann eine legitime Sonderform ohne Inkonsistenzausweis, wenn das Paar vollständig bidirektional verlinkt ist, denselben Subtyp hat, das Original vorläufig ist und Betrag `0` trägt sowie die nicht vorläufige Gegenbuchung Betrag `0` und Menge `null` trägt. Jede Abweichung von dieser engen Kodierung ist eine Wertanomalie eines dennoch strukturell eliminierten Paares | Übernimmt den bestehenden engen #740-Sonderfall als legitime Ersetzungskodierung und verhindert, dass reguläre Ersetzungen fälschlich als Dateninkonsistenz erscheinen; zugleich bleiben Abweichungen sichtbar. |
| Gruppen-Nebenbuchungen | Keine eigenständige gruppenbasierte Raterei. Fee/Tax folgen deterministisch der wirksamen Hauptbuchung ihrer Gruppe: Sind alle Hauptbuchungen einer Gruppe durch ein vollständiges Paar eliminiert, sind die zugehörigen Nebenbuchungen nicht wirksam und werden als Gruppeninkonsistenz sichtbar; bleibt dagegen eine Hauptbuchung als unvollständiger/widersprüchlicher Rest aktiv, bleiben auch die Nebenbuchungen aktiv und werden nicht eigenständig ausgeschlossen | Die bestätigte Restsemantik verbietet Ausschluss und Raterei unvollständiger Storno-Konstellationen, ändert aber nicht die bereits etablierte deterministische #740-Zuordnung von Nebenbuchungen zur wirksamen Hauptbuchung. |
| Historische Sell-Vorzeichen | Mengen von wirksamen Sell-Buchungen werden betragsmäßig als Abgang interpretiert; diese Regel gilt niemals für Buy und niemals als Storno-Erkennung | Trennt die Altbestands-Kompatibilität normaler Verkäufe sauber von der Storno-Semantik. |
| Phantompositionen | Bestehende #740-Berichtsregel bleibt als aggregierte Datenqualitäts-/Positionsschutzregel dokumentiert | Der Anwender hat Phantompositionen nicht neu verhandelt; sie ist keine lokale Storno-Raterei, sondern eine bereits etablierte, sichtbare Folgeregel auf der wirksamen Basis. |

## Programmabläufe

### Referenzdefinition erstellen und auffindbar machen

1. Der Hauptagent erstellt `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md` mit normativen Begriffen, Paar-/Restsemantik, Mengen-/Vorzeichenregeln, Diagnoseweg, Beispielmatrix und Abgrenzungen.
2. Das Dokument beschreibt anschließend den implementierten #740-Ausgangsbestand getrennt als Baseline und benennt die bekannten Abweichungen zur Zielsemantik.
3. `Docs/help/wertpapiermanagement/index.md` erhält einen Link auf die Referenzdefinition.
4. Der #740-Abschnitt in `Docs/help/wertpapiermanagement/business-rules.md` erhält einen kurzen normativen Einordnungshinweis, dass die Referenzdefinition bei Ziel-/Ist-Abweichungen maßgeblich ist und der Abschnitt den implementierten Bestand beschreibt.
5. Der Projektbeleg `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md` erhält im Filterprinzip bzw. in Schritt 1 einen Verweis auf die versionierte Referenzdefinition, ohne die projektsteuernden Entscheidungen inhaltlich zu verändern.
6. Der dokumentierte Inhalt wird gegen die Akzeptanzkriterien und die Inventur-Abweichungsmatrix geprüft.

Beteiligte Klassen/Komponenten: keine Produktivklassen; Dokumentationsdateien `referenzdefinition.md`, `index.md`, `business-rules.md`, `project-plan.md`.

## Neue Klassen

Keine.

## Änderungen an bestehenden Klassen

Keine.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine produktiven Validierungsregeln. Die inhaltliche Dokumentprüfung prüft manuell bzw. per Suchkommando, ob alle normativen Pflichtbegriffe und Issue-Referenzen vorhanden sind.

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Dokumentationswiderspruch:** Der bestehende `business-rules.md`-Abschnitt beschreibt teilweise die implementierte Ausschlusslogik als Regel. Der Einordnungshinweis muss deutlich machen, dass dies der Ist-Bestand ist und die kanonische Zielsemantik im Referenzdokument steht.
- **Semantische Fehlinterpretation:** Eine unpräzise Formulierung könnte einseitige Reste erneut als ausgeschlossen beschreiben oder Wertanomalien als Eliminationskriterium missverstehen. Reviews prüfen genau diese Punkte.
- **Scope-Creep:** Jede Änderung an Produktivcode, Tests, API, MCP oder UI wäre ein Verstoß gegen den Schritt; die Implementierung beschränkt sich auf Dokumentationsdateien und Lifecycle-Artefakte.
- **Mehrdeutige Referenzcluster:** Ohne explizite Regel könnten Ketten oder Mehrfachverweise als Paare eliminiert werden. Die Definition legt sie als nicht eindeutig und aktiv fest.
- **Keine bekannten Seiteneffekte auf Laufzeitverhalten:** Es wird keine ausführbare Datei geändert.

### Querschnittsliste

Es existiert keine schritteigene `inventory/querschnitt.md`; die projektweite Querschnittsinventur bleibt unverändert. Für diesen Dokumentationsschritt ist keine Migration der dortigen Produktivfundstellen vorgesehen, weil jede Produktivänderung ausdrücklich ausgeschlossen ist.

## Umsetzungsreihenfolge

1. **Referenzdokument anlegen**
   - Voraussetzungen: `requirement.md` und `inventory.md` vorhanden; `Docs/planung/` existiert.
   - Beschreibung: Verzeichnis `Docs/planung/wertpapier-storno-filtersemantik/` und Datei `referenzdefinition.md` mit vollständiger normativer Semantik, Beispielen, Ist-/Ziel-Abweichungen und Issue-Bezugsmatrix erstellen.

2. **Wertpapier-Hilfe verlinken und einordnen**
   - Voraussetzungen: Schritt 1 abgeschlossen.
   - Beschreibung: `Docs/help/wertpapiermanagement/index.md` um den Referenzlink ergänzen; im #740-Abschnitt von `business-rules.md` einen kurzen normativen Hinweis auf die Referenzdefinition und den Ist-Charakter des Abschnitts ergänzen. Keine bestehende Ist-Regel umschreiben.

3. **Projektbeleg referenzieren**
   - Voraussetzungen: Schritt 1 abgeschlossen.
   - Beschreibung: `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md` um einen stabilen Link auf `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md` ergänzen, ohne Projektentscheidungen oder Verifikationskriterien inhaltlich zu verändern.

4. **Inhaltliche Konsistenzprüfung der Dokumentation**
   - Voraussetzungen: Schritte 1–3 abgeschlossen.
   - Beschreibung: Pflichtbegriffe und Issue-Nummern per Suchkommando prüfen; die Abweichungstabelle aus `inventory.md` gegen die Referenzdefinition abgleichen; Feststellen, dass keine Produktivdateien geändert wurden.

5. **Lifecycle-Reviews und Testnachweis**
   - Voraussetzungen: Schritte 1–4 abgeschlossen.
   - Beschreibung: Plan-Review, Code-/Dokument-Review, License-Check, Usability-Einordnung und Testnachweis als Dokumentationsartefakte erstellen; bei Befunden iterativ korrigieren.

## Tests

### Neue Tests

Keine neuen automatisierten Tests. Begründung: Der Schritt erzeugt ausschließlich Dokumentation und ändert kein ausführbares Verhalten. Eine neue produktive Guard-Implementierung würde den dokumentationsreinen Scope erweitern. Die Verifikation erfolgt über selbst ausgeführte Such-/Vergleichskommandos und die unveränderte Gesamttestsuite.

Zur vollständigen Nachweissteuerung sind die folgenden dokumentierten Prüfungen geplant; sie sind keine neuen Testklassen, sondern im Testnachweis reproduzierbare Kommandos bzw. Sichtprüfungen der Dateiinhalte:

| Prüfung | Prüfgegenstand | Was wird geprüft? |
|---------|----------------|-------------------|
| Pflichtbegriffssuche per `grep` über `referenzdefinition.md` | Akzeptanzkriterien 1, 2 und 4 | Vollständige Paare, negative Storno-Mengen, anomale bidirektionale Paare, aktive/markierte Reste, Sell-Vorzeichen, #735/#739-Abgrenzung, die drei Modi `excludeReversalPairs`, `includeAll`, `netted` sowie der #740-Diagnoseweg über `PortfolioDataQualityDto`/`PortfolioDataQualityNotice` sind als normative Aussagen vorhanden. |
| Issue-Matrix-Suche per `grep` | Akzeptanzkriterien 4 und 5 | `#734`, `#740`, `#741`, `#742`, `#735` und `#739` sind eindeutig und suchbar zugeordnet; kein Ad-hoc-Filter und keine erneute #740-Implementierung werden gefordert. |
| Ist-/Ziel-Abgleich gegen `inventory.md` Abschnitt 4 | Akzeptanzkriterium 3 | Die Referenz unterscheidet kanonische Produktdefinition und #740-Ausgangsbestand einschließlich aller dokumentierten Abweichungen. |
| Git-Diff-Scope-Prüfung | Akzeptanzkriterium 6 | Die Änderungsliste enthält nur Dokumentations- und Lifecycle-Artefakte; keine `FinanceManager.*`-Produktivdateien, Migrationen, API-/MCP-/UI-Dateien oder GitHub-Issue-Änderungen. |
| Unveränderte Regressionsbaseline | alle Akzeptanzkriterien indirekt | Build, Unit-/Komponententests, Integrationstests und verfügbare Node-Testspur bleiben erfolgreich; E2E ist als nicht fachlich betroffen begründet. |

### Betroffene bestehende Tests

Keine.

### E2E-Tests (primärer Funktionsnachweis)

Keine E2E-Tests erforderlich. Begründung: Die Anforderung berührt keinen über UI oder Nutzeraktion erreichbaren Anwendungsablauf, keine CLI, keine externe Schnittstelle und keine Anwendungspersistenz. Das Ergebnis ist eine repositoryversionierte Referenzdefinition; ihre sichtbare Wirkung ist das Vorhandensein und die Auffindbarkeit der Dokumentation, nicht ein Laufzeitverhalten der Anwendung. Unit-/Integrationstests werden nicht als Ersatz für einen Benutzerfluss herangezogen, sondern die vorhandene Gesamttestsuite dient als unveränderte Regressionsbaseline.

Bestehende E2E-Tests müssen nicht angepasst werden.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Referenzdefinition auffinden und anwenden | Ein Bearbeiter von #734/#740/#741/#742 sucht im Repository nach der Storno-/Filtersemantik | Vor Schrittbeginn existiert keine kanonische Referenzdefinition; GitHub-Issues bleiben unverändert | Wertpapier-Hilfeindex öffnen → Referenzlink folgen → normative Semantik und Issue-Bezugsmatrix lesen | Die verbindliche Semantik ist eindeutig auffindbar, nennt #734/#740/#741/#742 und grenzt #735/#739 ab | Dokumentierte Datei- und Inhaltsprüfung in `test-results.md` |
| 2 | Anwendung der Altbestandsregel | Ein späterer Implementierer prüft einen bidirektional verlinkten, aber wertanomalen Altbestand | Referenzdefinition existiert | Abschnitt zur Paarsemantik und Beispielmatrix lesen | Eindeutig: als Ganzes eliminieren und zusätzlich als Inkonsistenz ausweisen; Wertkonsistenz ist kein Eliminationskriterium | Dokumentierte Inhaltsprüfung der normativen Sätze und Beispiele |
| 3 | Anwendung der Restsemantik | Ein späterer Implementierer prüft einseitige, verwaiste oder unverlinkt storno-artige Reste | Referenzdefinition existiert | Abschnitt zur Restsemantik lesen | Eindeutig: nicht ausschließen, nicht raten; wie aktive Buchungen behandeln und sichtbar markieren | Dokumentierte Inhaltsprüfung der normativen Sätze und Beispiele |
| 4 | Abgrenzung zu Geld- und Abstimmungsseite | Ein Bearbeiter von #735/#739 prüft, ob die Wertpapier-Paarsemantik übernommen werden darf | Referenzdefinition existiert | Abgrenzungskapitel lesen | Eindeutig: #735 nutzt Rohsumme inklusive invertierter Vorzeichen; #739 behält clientseitige Modi; keine Vermischung mit der Wertpapierseite | Dokumentierte Inhaltsprüfung |

## Offene Punkte

Keine.

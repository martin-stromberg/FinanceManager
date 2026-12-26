# Übersetzte Anforderung: Kanonische Storno- und Filtersemantik für Wertpapiertransaktionen

## Anforderungstyp

`Feature-Wunsch`

Dieser Schritt ist ein dokumentations- und semantikdefinierender Feature-Schritt des Meta-Projekts #745. Er legt eine verbindliche Produktsemantik fest und implementiert keine Produktivlogik.

## Fachliche Zusammenfassung

Für wirksame Wertpapiertransaktionen ist eine kanonische, später eindeutig referenzierbare fachliche Referenzdefinition zu erstellen. Sie definiert die Auswahl und Bewertung vollständiger Storno-Paare, anomaler bidirektional verlinkter Paare, unvollständiger oder nicht eindeutig zuzuordnender Reste, negativer Storno-Mengen und historisch inkonsistenter Verkaufsvorzeichen. Zusätzlich grenzt sie die Wertpapierseite eindeutig von der Geldseite nach #735 und den clientseitig wählbaren Abstimmungsmodi nach #739 ab. Der bestehende fachliche und technische Ergebnisstand von #740 wird als Ausgangsbasis dokumentiert, aber nicht erneut implementiert.

## Fachlicher Scope

Verbindliche Abgrenzung vor der Umsetzung:

- **Verarbeitungseinheit:** Die fachliche Referenzdefinition für die Auswahl und Bewertung wirksamer Wertpapiertransaktionen im Kontext der Einzelissues #734, #740, #741 und #742 sowie der Abgrenzungen zu #735 und #739.
- **Auslösende Ereignisse:** Der orchestrierte Entwicklungsschritt 1 des Meta-Projekts #745; keine Benutzeraktion und kein Laufzeitereignis der Anwendung.
- **Erwartete Wirkung:** Eine im Repository versionierte, verbindliche und stabil referenzierbare Produktsemantik, die spätere Umsetzungen von #734, #741 und #742 sowie die Nutzung des bereits umgesetzten #740-Standes eindeutig steuert, ohne einen separaten Ad-hoc-Filter oder eine erneute #740-Implementierung zu begründen.
- **Umgang mit fehlenden Objekten:**
  - Kanonische Referenzdefinition: erzeugen.
  - Bestehender #740-Stand: wiederverwenden und dokumentieren, nicht erneut implementieren.
  - Bestehende kompakte Datenqualitäts-/Storno-Diagnose aus #740: als vorgesehenen Sichtbarkeitsweg wiederverwenden.
  - GitHub-Issue-Texte: unverändert lassen, weil Issue- und Checkboxänderungen in diesem Schritt ausdrücklich untersagt sind; die Auffindbarkeit wird über eine eindeutige, suchbare Issue-Bezugsmatrix in der Referenzdefinition und den verbindlichen Repository-Pfad hergestellt.
  - Produktivcode, Migrationen und UI: verwerfen bzw. nicht anlegen, weil dieser Schritt keine Implementierung enthält.
- **Scope-Ausschlüsse:**
  - Keine Produktivimplementierung von #734, #738 oder #740 — durch den Auftrag verbindlich vorgegeben und damit bestätigt.
  - Keine erneute Implementierung der bereits fachlich erledigten #740 — durch den Auftrag verbindlich vorgegeben und damit bestätigt.
  - Keine neue separate Datenqualitätsanwendung — durch die Anwenderklärung vom 2026-12-26 verbindlich bestätigt.
  - Keine GitHub-Issue- oder Checkboxänderungen — durch den Auftrag verbindlich vorgegeben und damit bestätigt.

## Verbindliche Produktsemantik

Die zu dokumentierende Semantik ist durch den Anwender bereits bestätigt und darf nicht aus der bestehenden Implementierung abgeleitet oder neu verhandelt werden:

1. Ein vollständig storniertes Buchungspaar aus Original und Gegenbuchung hat netto keinen Positionsbeitrag mehr.
2. Negative Storno-Mengen dürfen nicht betragsmäßig positiv gewertet werden.
3. Vollständig bidirektional verlinkte Paare werden auch bei Vorzeichenanomalien als Ganzes eliminiert. Wenn ihre Werte anomal sind, werden sie zusätzlich als Dateninkonsistenz ausgewiesen.
4. Einseitige, unvollständige oder nicht eindeutig zuzuordnende Reste werden weder ausgeschlossen noch geraten. Sie werden zunächst wie aktive Buchungen behandelt und sichtbar als Inkonsistenz markiert.
5. Die Sichtbarmachung erfolgt über die bestehende kompakte Datenqualitäts-/Storno-Diagnose aus #740; es wird keine neue separate Datenqualitätsanwendung geschaffen.
6. Historisch inkonsistente Verkaufsvorzeichen sind eine eigenständige Kompatibilitätsregel und dürfen nicht mit der Elimination vollständiger Storno-Paare vermischt werden.
7. Für die Geldseite nach #735 ist die Rohsumme inklusive invertierter Storno-Vorzeichen kanonisch.
8. Für die Wertpapierseite gilt die bestätigte Mengen- und Paarsemantik.
9. Für die Abstimmungssicht nach #739 bleiben `excludeReversalPairs`, `includeAll` und `netted` clientseitig wählbare Modi. `excludeReversalPairs` und `netted` sind bei vollständigen Paaren in der Betragsumme numerisch identisch.
10. Der bestehende #740-Stand ist als Ausgangsbasis zu dokumentieren, nicht erneut zu implementieren.

## Betroffene Klassen und Komponenten

Voraussichtlich betroffene oder zu referenzierende Artefakte:

- Fachliche Referenzdokumentation unter `Docs/` (neu).
- Bestehende Dokumentation des Wertpapierbereichs unter `Docs/help/wertpapiermanagement/` (nur soweit zur dauerhaften Auffindbarkeit und Einordnung erforderlich).
- `SecurityReversalResolver` und `IEffectiveSecurityTransactionService` als bereits bestehender #740-Ausgangsbestand (nur analysieren und dokumentieren, nicht ändern).
- `PortfolioDataQualityDto` und die kompakte Datenqualitäts-/Storno-Diagnose des Depotberichts als vorgesehener Sichtbarkeitsweg (nur analysieren und dokumentieren, nicht ändern).
- `SecurityService.OpenQuantity` und `fm_securities_analysis` als spätere #734-Verbraucher der Semantik (nur Bestandsaufnahme und Abgrenzung, keine Implementierung).
- `PortfolioAnalysisReportService` als #740/#741/#742-betroffener Auswertungspfad (nur Bestandsaufnahme und Abgrenzung, keine Implementierung).
- Lifecycle-Artefakte unter `Docs/features/{branchname}/`.
- Keine Datenmodellklassen, Migrationen, Services, Controller, Enums, UI-Komponenten oder produktiven Tests als Implementierungsgegenstand dieses Schritts.

## Implementierungsansatz

- Bestandsaufnahme der bestehenden #740-Semantik und der divergenten offenen #734-Berechnung durchführen.
- Eine eigenständige, stabil adressierbare Referenzdefinition unter `Docs/` erstellen.
- Die Referenzdefinition mit einer expliziten Matrix der betroffenen Issues #734, #740, #741 und #742 sowie der Abgrenzungen zu #735 und #739 versehen.
- Die bestehende Wertpapierdokumentation so verlinken oder ergänzen, dass die Referenzdefinition dauerhaft auffindbar ist, ohne eine Anwenderfunktion zu behaupten.
- Keine Produktivlogik, keine EF-Migration, keine API-, MCP- oder UI-Änderung.
- Nur dokumentationsnahe Guard-Tests erwägen, wenn sie ohne Scope-Erweiterung die Existenz und zentrale normative Aussagen der Referenzdefinition gegen versehentliches Entfernen absichern können.

## Konfiguration

Keine Konfiguration erforderlich.

## Akzeptanzkriterien

1. Die Referenzdefinition deckt vollständige Paare, negative Storno-Mengen, bidirektional verlinkte Paare mit Vorzeichenanomalien, unvollständige/widersprüchliche Reste, historische Verkaufsvorzeichen und die Abgrenzung zu Geldseiten- und Abstimmungsmodi ab.
2. Die Behandlung bidirektional verlinkter Paare mit Vorzeichenanomalien und unvollständiger/widersprüchlicher Reste entspricht exakt der vom Anwender bestätigten Semantik: Paare als Ganzes eliminieren und bei anomalen Werten als Inkonsistenz ausweisen; Reste wie aktive Buchungen behandeln und sichtbar markieren.
3. Die Semantik ist nicht aus der bestehenden Implementierung abgeleitet, sondern als verbindliche Produktdefinition formuliert; der bestehende #740-Stand ist gesondert als Ausgangsbasis beschrieben.
4. Die Verwendung der bestehenden #740-Datenqualitätsdiagnose als Sichtbarkeitsweg ist festgelegt; eine neue separate Datenqualitätsanwendung wird ausdrücklich ausgeschlossen.
5. Die Definition ist so dokumentiert, dass spätere Umsetzungen sie eindeutig referenzieren können, ohne einen separaten Ad-hoc-Filter oder eine erneute #740-Implementierung zu begründen.
6. Es wurden keine Produktivlogik, keine Migration, keine API-/MCP-/UI-Änderung und keine GitHub-Issue-/Checkboxänderung umgesetzt.

## Offene Fragen

Keine. Die produktseitigen Klärungen sind in `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/clarifications.md` verbindlich beantwortet.

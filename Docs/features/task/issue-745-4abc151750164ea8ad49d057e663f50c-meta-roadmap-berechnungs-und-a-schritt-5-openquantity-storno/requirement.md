# Übersetzte Anforderung: openQuantity-Stornokorrektur für Wertpapiere (Schritt 5 des Meta-Projekts #745)

## Anforderungstyp

`Fehlerbehebung` mit fachlich verbindlicher Verhaltenskorrektur der gemeinsamen Wertpapier-Transaktionsbasis. Die Korrektur folgt der kanonischen Referenzdefinition aus Schritt 1; sie ist keine Neuimplementierung von #740 und keine neue Datenqualitätsanwendung.

## Fachliche Zusammenfassung

`openQuantity` eines Wertpapierbestands muss aus derselben wirksamen Transaktionsbasis berechnet werden wie die aktuelle und stichtagsbezogene Positionslogik der Wertpapier- und Depotanalyse. Vollständige, isolierte und bidirektional verknüpfte Storno-Paare tragen netto nichts bei — unabhängig davon, ob ihre Werte konsistent sind. Negative Buy-Mengen wirksamer Reste bleiben negative Mengenbeiträge und werden niemals betragsmäßig zu Käufen. Unvollständige, mehrfach verknüpfte, kettenförmige oder widersprüchliche Reste werden nicht ausgeschlossen, gekürzt oder über Menge/Betrag/Datum geraten; sie bleiben wirksam und werden über die bestehende kompakte Datenqualitätsdiagnose sichtbar gemacht. Historisch unterschiedlich kodierte Verkaufsmengen bleiben eine eigene Kompatibilitätsregel: Sell-Mengen zählen betragsmäßig als Abgang.

## Verbindliche fachliche Regeln

Maßgeblich ist `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`, Kapitel 1 bis 8:

1. Ein vollständiges Paar besteht aus genau zwei isolierten, wechselseitig korrekt verknüpften Buchungen (`ReversedByPostingId`/`ReversalForPostingId`). Die Elimination folgt allein dieser Verknüpfungsstruktur.
2. Wertkonsistente Paare werden neutral als eliminierte Paare gezählt. Anomale vollständige Paare werden ebenfalls eliminiert und zusätzlich als Inkonsistenz ausgewiesen.
3. Der enge Sonderfall ersetzter vorläufiger Buchungen bleibt eine legitime, nicht inkonsistente Paarform.
4. Jeder verknüpfte Nicht-Paar-Rest und jede unverknüpfte Buy-Buchung mit negativer Menge bleibt wirksam und wird als Inkonsistenz ausgewiesen. Kein Matching, kein Trimmen, kein Ausschluss und keine Vorzeichenumdeutung.
5. Wirksame Buy-Mengen zählen mit gespeichertem Vorzeichen. Wirksame Sell-Mengen zählen aus Kompatibilitätsgründen betragsmäßig als Abgang.
6. Die Positionsmenge ist die vorzeichenrichtige Nettomenge; sie wird nicht auf null geklemmt. Einzige Ausnahme ist die Phantompositionsregel: Bei null oder negativer Nettomenge und noch offenen FIFO-Lots wird Positionsmenge `0` ausgewiesen und die Lots wirken weder auf Bestand/Marktwert noch auf investiertes Kapital.
7. Gebühren und Steuern folgen der wirksamen Hauptbuchung ihrer Gruppe. Sie werden nur dann als Gruppeninkonsistenz nicht wirksam, wenn alle vorhandenen Hauptbuchungen der Gruppe durch vollständige Paare eliminiert sind. Wirksame Reste halten sie wirksam.
8. Aktuelle und stichtagsbezogene Positionsberechnungen verwenden dieselbe Auswahl wirksamer Buchungen und dieselbe Storno-/Mengensemantik.

## Scope

- `SecurityService` bzw. `SecurityDto.OpenQuantity` nutzt den gemeinsamen effektiven Transaktionspfad (`IEffectiveSecurityTransactionService`/`SecurityReversalResolver`) statt einer eigenen SQL-Summe.
- Der Resolver wird von der bisherigen #740-Ausschluss-/Matching-/Trim-Semantik auf die kanonische Zielsemantik korrigiert.
- `FifoCostBasisCalculator` und `SecurityValuationHelper.SharesHeldOnDate` werden an Nettomenge, negative Reste und Phantompositionsregel angeglichen; FIFO-Lots selbst bleiben unverändert und werden nicht geraten oder gekürzt.
- Archivierungsprüfung, Positionen/Marktwerte, Statistiken und `valueEur` müssen denselben vorzeichenrichtigen Wert verwenden; eine negative Position ist keine leere Position.
- UI, öffentliche API und MCP müssen für denselben aktuellen Bestand denselben Wert liefern, soweit sie einen Positionsbestand ausweisen.
- Die bestehende kompakte Diagnose (`PortfolioDataQualityDto`, `PortfolioDataQualityNotice`) wird textlich/fachlich auf „eliminiert“, „anomal eliminiert“, „wirksamer inkonsistenter Rest“, Gruppeninkonsistenz und Phantomposition angepasst. Es entsteht keine neue Datenqualitätsanwendung.
- MCP- und fachliche Dokumentation erklären negative `openQuantity`-Werte und die neue Restwirksamkeit.
- Die funktionale Entblockung von #734 wird im Projekt-/Issue-Kontext dokumentiert, ohne formale Blocker-Beziehungen zu ändern und ohne #740 erneut zu implementieren.

## Explizit ausgeschlossen

- Kein produktiver Datenkorrekturlauf.
- Keine Implementierung von #738.
- Keine Neuimplementierung der Berichts-, FIFO- oder Rendering-Kette von #740 außerhalb der hier zwingend gemeinsamen Transaktions- und Positionssemantik.
- Keine Änderung der Geldseite #735 oder der MCP-Abstimmung #739.
- Keine neue separate Datenqualitätsanwendung.
- Kein Branchwechsel, Merge oder Push.

## Betroffene Komponenten

- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs`
- `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs`
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs`
- `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs`
- `FinanceManager.Infrastructure/Securities/SecurityService.cs`
- Depot-/Einzelanalyse über `PortfolioAnalysisReportService` und `ReturnAnalysisService` (durch die gemeinsame Basis mitbetroffen)
- `FinanceManager.Web/Mcp/Tools/FmSecuritiesAnalysisTool.cs` und `Docs/help/wertpapiermanagement/*` für Vertrags-/Fachdokumentation
- `PortfolioDataQualityNotice` und `FinanceManager.Web/Resources/Pages*.resx` für Diagnose-Texte
- Unit-/Integrationstests der Resolver-, FIFO-, SecurityService-, Portfolio- und MCP-Pfade

## Nachweis / lokale Abnahme

Die lokale Abnahme muss mindestens die kanonische Beispielmatrix, vollständige anomale Paare, wirksame Reste, negative Positionen ohne offene Lots, Phantompositionen, Gruppenregeln, Archivierung, API/MCP-Konsistenz sowie die Stichtagsberechnung automatisiert absichern. Die produktiven Kontrollwerte aus #734 (STOXX `168,12989`, MSCI EM `61,30584`, Xtrackers `0`, S&P 500 `107,86266`) sind Kontext für die spätere produktive Verifikation und kein lokaler produktiver Datenbeweis.

## Offene Fragen

Keine fachlichen Kernfragen. Offen ist nur die dokumentarische Form der #734-Entblockung im Projekt-/Issue-Kontext ohne Push und ohne Änderung formaler Blocker-Beziehungen.

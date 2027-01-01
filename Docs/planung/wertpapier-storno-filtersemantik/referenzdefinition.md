# Kanonische Storno- und Filtersemantik für Wertpapiertransaktionen

Diese Referenzdefinition legt verbindlich fest, welche Wertpapierbuchungen wirksam sind und wie sie bewertet werden. Sie gehört zu Schritt 1 des Meta-Projekts [#745](https://github.com/martin-stromberg/FinanceManager/issues/745).

- **Kapitel 1 bis 8** beschreiben die **verbindliche Zielsemantik** (Produktdefinition).
- **Kapitel 9** beschreibt den **implementierten #740-Ausgangsbestand** und seine Abweichungen. Er ist nicht Teil der Produktdefinition.
- **Kapitel 10** veranschaulicht die Zielsemantik; bei Widerspruch gelten Kapitel 1 bis 8.
- **Kapitel 11** legt die Verwendung dieser Definition verbindlich fest; die dort genannten Abnahmewerte sind nur Kontext.

Weicht der Code oder eine andere Dokumentation von der Zielsemantik ab, ist diese Definition maßgeblich. Mit ihr ist keine Änderung von Produktivcode, Datenmodell, API, MCP oder UI verbunden.

## 1. Geltungsbereich und Begriffe

Die Definition gilt für die Buchungen eines Wertpapiers des angemeldeten Benutzers (Kauf, Verkauf, Dividende, Gebühr, Steuer) und damit für Position, FIFO-Lots, investiertes Kapital, Cashflows und daraus abgeleitete Werte.

| Begriff | Bedeutung |
|---|---|
| Verknüpfung | Die Storno-Referenzen `ReversedByPostingId` (Original zeigt auf Gegenbuchung) und `ReversalForPostingId` (Gegenbuchung zeigt auf Original). Eine Buchung ist verknüpft, wenn sie selbst eine dieser Referenzen trägt oder durch eine referenziert wird. |
| Vollständiges Paar | Genau zwei Buchungen: Das Original verweist über `ReversedByPostingId` auf die Gegenbuchung, die Gegenbuchung über `ReversalForPostingId` auf das Original, und beide sind an keiner weiteren Verknüpfung beteiligt (isoliert, vollständig bidirektional). |
| Rest | Jede verknüpfte Buchung, die zu keinem vollständigen Paar gehört, sowie jede unverknüpfte Buy-Buchung mit negativer Menge. |
| Wirksame Buchung | Buchung, die in die Berechnung eingeht. |
| Eliminiert | Buchung eines vollständigen Paares; sie geht nicht in die Berechnung ein. |
| Inkonsistenz | Sichtbar gemachter Datenqualitätsbefund. Die Markierung allein entscheidet nicht über die Wirksamkeit. |

Die Auswahl wirksamer Buchungen ist für aktuelle und stichtagsbezogene Berechnungen dieselbe.

## 2. Vollständige Paare

1. Ein vollständiges Paar wird **als Ganzes eliminiert**. Es hat netto keinen Positionsbeitrag.
2. Über die Elimination entscheidet **allein die Verknüpfungsstruktur**. Wertgleichheit ist kein Eliminationskriterium.
3. Die Werte entscheiden nur darüber, ob das eliminierte Paar **zusätzlich als Inkonsistenz** markiert wird.

Ein Paar ist **wertkonsistent**, wenn eine der beiden Formen zutrifft:

- **Reguläres Storno:** derselbe Subtyp, exakt negierter Betrag und exakt negierte Menge (beide Mengen leer ist zulässig).
- **Ersetzte vorläufige Buchung:** siehe Abschnitt 2.1.

In jedem anderen Fall ist das Paar **anomal**. Es wird trotzdem eliminiert und zusätzlich als Dateninkonsistenz ausgewiesen. Das gilt insbesondere für:

- abweichenden Subtyp (Typanomalie),
- nicht exakt negierten Betrag (Betragsanomalie),
- nicht exakt negierte oder nur einseitig fehlende Menge (Mengenanomalie),
- gleiche statt entgegengesetzter Vorzeichen (Vorzeichenanomalie).

### 2.1 Sonderfall: ersetzte vorläufige Buchungen

Ersetzt ein echter Kontoauszug eine vorläufige Buchung, ist das Paar eine **legitime Sonderform ohne Inkonsistenzausweis**, wenn **alle** Bedingungen zutreffen:

- vollständig bidirektional verlinktes Paar,
- derselbe Subtyp,
- das Original ist vorläufig und hat den Betrag `0`,
- die Gegenbuchung ist nicht vorläufig, hat den Betrag `0` und die Menge `null`.

Jede Abweichung von dieser Kodierung (die auch kein reguläres Storno ist) macht das Paar zu einem **anomalen, dennoch eliminierten Paar**. Fehlt die vollständige Verknüpfung, liegt kein Paar vor, und Kapitel 3 gilt.

## 3. Reste

Einseitige, unvollständige, mehrdeutige oder kettenförmige Reste werden **weder ausgeschlossen noch geraten**. Sie werden **wie aktive Buchungen behandelt** und **sichtbar als Inkonsistenz markiert**, bei Gebühren und Steuern vorbehaltlich der Gruppenregel in Kapitel 5.

Dazu gehören:

- eine Verknüpfung ohne vorhandenes Gegenstück,
- eine Verknüpfung, die nicht zurückverweist; auch die Verwendung desselben Referenzfeldes auf beiden Seiten ist keine Rückverweisung und bleibt daher ein Restfall,
- Ketten, Mehrfachverweise und überlappende Verknüpfungen: Der gesamte zusammenhängende Cluster ist nicht eindeutig; auch darin enthaltene gegenseitige Verweise werden nicht als Paar eliminiert,
- eine Buy-Buchung mit negativer Menge ohne jede Verknüpfung.

Andere unverknüpfte Buchungen sind unabhängig von ihrem Vorzeichen kein Rest.

Unzulässig sind insbesondere:

- die Suche nach einem „passenden“ Gegenstück über Menge, Betrag oder Datum,
- das Kürzen (Trimmen) oder Ausschließen von Käufen, um offene Stornomengen auszugleichen,
- das Umdeuten eines Vorzeichens, um einen Rest unwirksam oder positiv zu machen.

## 4. Mengen, Beträge und Vorzeichen

### 4.1 Buy

Die Menge eines wirksamen Buy zählt **mit ihrem gespeicherten Vorzeichen**. Eine negative Storno-Menge wird beim Buy **niemals betragsmäßig positiv** gewertet. Das gilt auch für aktive Reste.

Ein wirksamer Buy-Rest mit negativer Menge legt **kein FIFO-Lot an und kürzt kein bestehendes Lot**, weil jede Zuordnung geraten wäre. Bei der Menge mindert er ausschließlich die wirksame Nettomenge (Buy nach diesem Abschnitt abzüglich Sell nach Abschnitt 4.2); sein Betrag folgt Abschnitt 4.3.

Die auszuweisende Positionsmenge ist grundsätzlich die **vorzeichenrichtige Nettomenge**, also auch ein negativer Wert; sie wird weder auf null begrenzt noch unterdrückt. Offene FIFO-Lots und ihre Kostenbasis bleiben unverändert, auch wenn ihre Summe die positive Nettomenge übersteigt; „unverändert“ bedeutet hier nur: kein Trimmen und kein Raten auf Buchungs- bzw. Lot-Ebene. Diese Divergenz darf nicht durch Trimmen oder Raten verdeckt werden. Geht sie auf einen Buy-Rest zurück, ist sie durch dessen Markierung nach Kapitel 3 sichtbar. Entsteht sie ohne Rest, etwa durch einen Verkauf oberhalb früherer Käufe, ist sie keine Storno-Inkonsistenz; diese Definition verlangt dafür keine zusätzliche Markierung. Einzige Ausnahme ist die Phantompositionsregel (Kapitel 6): Liegen trotz null oder negativer Nettomenge noch offene Lots vor, wird keine Position dargestellt. Die Positionsmenge ist dann `0` (nicht `null`), auch bei negativer Nettomenge, und die Lots wirken weder auf Bestand und Marktwert noch auf das investierte Kapital. Ohne offene Lots bleibt eine negative Nettomenge als negative Positionsmenge sichtbar, und bei einer Nettomenge von null ohne offene Lots ist die Positionsmenge ohnehin `0`.

### 4.2 Historische Verkaufsvorzeichen (eigene Kompatibilitätsregel)

Die Menge eines wirksamen Sell wird **betragsmäßig als Abgang** interpretiert, weil historische und manuelle Bestände positive oder negative Verkaufsmengen enthalten.

Diese Regel

- gilt **niemals für Buy**,
- ist **keine Storno-Erkennung** und ändert nichts an der Paarbildung,
- wird erst auf die nach Kapitel 2 und 3 wirksamen Buchungen angewendet.

Ein aktiver Sell-Rest zählt deshalb wie jeder andere Sell als Abgang.

### 4.3 Beträge wirksamer Buchungen und Reste

Als Auslegung der Regel „Reste werden wie aktive Buchungen behandelt“ gilt: Beträge wirksamer Reste folgen **denselben subtypbezogenen Bewertungs- und Kompatibilitätsregeln** wie die Beträge aller anderen wirksamen Buchungen. Verknüpfung, Menge oder Datum begründen **keine stornospezifische Betragsumdeutung und kein Umvorzeichnen**.

| Subtyp | Betrag in den Auswertungen |
|---|---|
| Buy | Betragsmäßig in Netto-Einzahlungen, externem Cashflow und historisch eingesetztem Kapital; die FIFO-Kostenbasis richtet sich lotbezogen nach Abschnitt 4.1 |
| Sell | Mit gespeichertem Vorzeichen als Erlös; in der Netflow-Formel wird er abgezogen, ein negativer Sell-Betrag erhöht also den Netflow |
| Dividend | Mit gespeichertem Vorzeichen |
| Fee | Betragsmäßig in Gebührensumme, externem Cashflow, FIFO-Kostenbasis und historisch eingesetztem Kapital bzw. bei verkaufsbezogenen Gebühren als Abzug vom Verkaufserlös |
| Tax | Betragsmäßig in Steuersumme und Netto-Dividenden |

Dies ist eine **Kompatibilitäts- und Bewertungsregel, keine Storno-Erkennung**: Sie ändert weder Paarbildung noch Wirksamkeit und wird erst auf die nach Kapitel 2, 3 und 5 wirksamen Buchungen angewendet.

In der Einzelwertpapier-Renditeanalyse verwenden dagegen interner Zinsfuß, TWR und Cashflow-Zeitreihe die einbezogenen Beträge mit gespeichertem Vorzeichen; dort kann ein inverser Rest als Rückfluss wirken.

Folge: Ein wirksamer Buy-, Fee- oder Tax-Rest mit inversem (positivem) Betrag kann deshalb in den betragsmäßig rechnenden Auswertungen **wie eine weitere Einzahlung bzw. weitere Kosten wirken**, obwohl Menge oder fachliche Herkunft auf ein Storno hindeuten. Das wird nicht still korrigiert, sondern gehört zum sichtbar markierten inkonsistenten Datenbestand. Vollständig eliminierte Paare sind davon nicht betroffen.

## 5. Gebühren und Steuern einer Gruppe

Gebühren (Fee) und Steuern (Tax) folgen deterministisch der wirksamen Hauptbuchung (Buy, Sell, Dividende) ihrer Gruppe. Eine eigenständige gruppenbasierte Raterei findet nicht statt.

| Zustand der Gruppe | Behandlung der Gebühren/Steuern |
|---|---|
| Hauptbuchungen vorhanden, alle durch vollständige Paare eliminiert | Nicht wirksam; als Gruppeninkonsistenz sichtbar |
| Mindestens eine Hauptbuchung ist wirksam, auch als unvollständiger oder widersprüchlicher Rest | Wirksam; kein eigenständiger Ausschluss |
| Gruppe ohne Hauptbuchung, oder Gebühr/Steuer ohne Gruppen-ID | Wirksam; keine Gruppeninkonsistenz |

Gebühren und Steuern, die selbst ein vollständiges Paar bilden, werden nach Kapitel 2 eliminiert.

**Vorrang:** Für Gebühren und Steuern geht diese Gruppenregel der Restregel aus Kapitel 3 vor. Sind alle vorhandenen Hauptbuchungen der Gruppe eliminiert, ist auch eine Gebühren- oder Steuerbuchung nicht wirksam, die selbst ein Rest ist; sie wird als Gruppeninkonsistenz sichtbar.

## 6. Phantompositionen

Bleiben auf der wirksamen Basis offene FIFO-Lots übrig, obwohl die wirksame Nettomenge (Buy nach Abschnitt 4.1 abzüglich Sell nach Abschnitt 4.2) null oder negativ ist, wird für das Wertpapier **keine Position dargestellt** und der Befund als Phantomposition sichtbar gemacht. Die auszuweisende Positionsmenge ist dann `0` (nicht `null`). Die noch rechnerisch offenen Lots gehen weder in Bestand und Marktwert noch in das investierte Kapital ein; sie erscheinen nur in der Diagnose.

Dies ist eine **positionsbezogene Sichtbarkeits- und Schutzregel auf der wirksamen Basis**. Sie ist keine Storno-Erkennung: Sie eliminiert keine Buchungen und ordnet keine Reste zu. Sie gilt nur für den Sonderfall, dass trotz nichtpositiver Nettomenge noch offene Lots übrig sind: Die überzähligen Lots zeigen eine nicht auflösbare Dateninkonsistenz, für die keine belastbare Position darstellbar ist; in genau diesem Fall weist die Regel ausnahmsweise auch bei negativer Nettomenge die Positionsmenge `0` aus. Ohne offene Lots bleibt eine negative Nettomenge dagegen als negative Positionsmenge sichtbar (Abschnitt 4.1), und bei einer Nettomenge von null ohne offene Lots ist die Positionsmenge ohnehin `0`. Realisierte Gewinne, Dividenden und die übrigen wirksamen Buchungen bleiben erhalten.

## 7. Sichtbarkeit

Sichtbarkeitsweg ist die **bestehende kompakte Datenqualitäts-/Storno-Diagnose aus #740** (`PortfolioDataQualityDto`, `PortfolioDataQualityNotice`). Eine **neue separate Datenqualitätsanwendung wird nicht geschaffen**.

Die Diagnose muss fachlich unterscheiden zwischen

- **eliminierten Paaren** (neutraler Hinweis),
- **eliminierten, aber anomalen Paaren** (zusätzlich Inkonsistenz),
- **wirksamen, aber inkonsistenten Resten** (Inkonsistenz, nicht „ausgeschlossen“),
- **Gruppeninkonsistenzen** und **Phantompositionen**.

## 8. Abgrenzung zu Geldseite (#735) und Abstimmung (#739)

Die Paarsemantik dieses Dokuments gilt **nur für die Wertpapierseite**.

| Sicht | Verbindliche Regel |
|---|---|
| Wertpapierseite (#734, #740, #741, #742) | Mengen- und Paarsemantik nach Kapitel 2 bis 6 |
| Geldseite (#735): Salden und Aggregate | **Rohsumme inklusive invertierter Storno-Vorzeichen** ist kanonisch; kein Paar-Matching |
| Abstimmungssicht (#739) | Clientseitig wählbare Modi (siehe unten) |

Modi der Abstimmungssicht:

- `excludeReversalPairs` (Default): entfernt vollständige Storno-Paare mit beiden Seiten, auch über Periodengrenzen hinweg.
- `includeAll`: liefert alle Buchungen ungefiltert.
- `netted`: bildet die Rohsumme inklusive invertierter Storno-Vorzeichen.

`excludeReversalPairs` und `netted` sind bei vollständigen Paaren in der Betragsumme numerisch identisch. Das gilt nur für Summen, die beide Seiten des Paares enthalten; liegen die Seiten in verschiedenen Perioden oder liegt eine Seite außerhalb des abgefragten Zeitraums, weichen die Modi voneinander ab. Die Identität beruht auf exakt negierten Beträgen und ist nicht auf betragsanomale Paare übertragbar. Unvollständige oder widersprüchliche Paare führen in #739 zu einem Warnhinweis (z. B. `incompleteReversalsDetected`) und werden nicht geraten.

## 9. Implementierter #740-Ausgangsbestand (Baseline, nicht Zielsemantik)

Stand: 2026-12-26. #740 ist umgesetzt und wird nicht erneut implementiert. `IEffectiveSecurityTransactionService` lädt die Buchungen je Benutzer und wendet je Wertpapier `SecurityReversalResolver.Resolve` an. Die Berechnungen von Portfoliobericht und Einzelwertpapier-Renditeanalyse verwenden nur dessen `ActiveTransactions`; der Portfoliobericht wertet für die Diagnose zusätzlich `EliminatedPairCounts` und `Inconsistencies` aus.

### 9.1 Abweichungen zur Zielsemantik

| Fall | Implementierter #740-Stand | Zielsemantik |
|---|---|---|
| Wertkonsistentes vollständiges Paar | Eliminiert (`EliminatedPairCounts`) | Ebenso |
| Anomales vollständiges Paar | Beide Seiten als `CounterpartMismatch` ausgeschlossen, nicht als eliminiertes Paar gezählt | Eliminiert und zusätzlich Inkonsistenz |
| Verknüpfung ohne Gegenstück | Verweisende Buchung als `CounterpartMissing` ausgeschlossen | Wirksam und markiert |
| Einseitige Verknüpfung | Als `CounterpartNotLinkedBack` ausgeschlossen, einschließlich des Ziels, sofern dieses nicht bereits als Paar eliminiert ist | Wirksam und markiert |
| Kette/Mehrfachverweis | Ein darin enthaltenes konsistentes Teilpaar kann eliminiert werden; die Reste werden ausgeschlossen | Gesamter Cluster wirksam und markiert |
| Negative Buy-Menge ohne verwertbare Verknüpfung (unverlinktes Matching) | Als `UnlinkedReversal` bzw. `CounterpartMissing` behandelt; ein Kauf gleicher Menge wird nach Betrag und Datum gesucht (vorrangig am oder vor dem Stornodatum) und ausgeschlossen | Kein Matching; wirksam und markiert |
| Offene Stornomengen (Kontrollsalden-/Trim-Logik) | Tagesweiser Kontrollsaldo entfernt oder kürzt die neuesten Käufe anteilig, ggf. Zuordnung zu einem späteren Kauf | Kein Trimmen und kein Ausschluss |
| Gruppenvervollständigung | Fee/Tax einer Gruppe, deren vorhandene Hauptbuchungen alle eliminiert oder ausgeschlossen sind, als `GroupPartiallyReversed` ausgeschlossen, auch wenn eine Hauptbuchung nur als Rest ausgeschlossen wurde. Fee/Tax ohne Hauptbuchung in der Gruppe oder ohne Gruppen-ID bleiben wirksam | Folge der Hauptbuchung nach Kapitel 5; wirksame Reste halten Fee/Tax wirksam |
| Ersetzte vorläufige Buchung | Enger Sonderfall; eliminiert ohne Inkonsistenz | Ebenso; Abweichungen davon sind anomale eliminierte Paare |
| Phantomposition | Offene Lots werden verworfen und als `PhantomPosition` gemeldet | Ebenso, auf der wirksamen Basis nach Kapitel 2 bis 5 |

### 9.2 Diagnose-DTO und UI

`PortfolioDataQualityDto` (`EliminatedPairs`, `Inconsistencies`) und `PortfolioDataQualityNotice.razor` zeigen die Befunde im Depot-Analysebericht. XML-Kommentare, die Beschreibung der `SecurityDataInconsistencyKind`-Werte und die UI-Texte sagen aus, dass Reste ausgeschlossen oder nur teilweise eingerechnet werden. Sie unterscheiden damit nicht wie in Kapitel 7 zwischen eliminiert, anomal eliminiert und wirksam-inkonsistent. Die Anpassung ist in Kapitel 11 zugeordnet.

### 9.3 Weitere Ausgangslage

- `openQuantity` (`SecurityService`) nutzt den #740-Pfad nicht. Die Berechnung ist storno-blind und wertet eine negative Buy-Menge betragsmäßig positiv. Das korrigiert #734.
- `FifoCostBasisCalculator` legt für Buy-Mengen kleiner oder gleich `0` kein Lot an. Ein nach Kapitel 3 wirksamer negativer Rest wirkt dort bisher nur über die Nettomengenprüfung der Phantomposition. Als Positionsmenge verwenden Depotbericht und Renditeanalyse teils die Summe der offenen Lots (`TotalSharesHeld`), die von der Nettomenge nach Abschnitt 4.1 abweichen kann.
- `SecurityValuationHelper.SharesHeldOnDate` begrenzt eine negative Nettomenge auf `0`. Das weicht von der Zielsemantik ab: Nach Abschnitt 4.1 wird eine negative Nettomenge ohne offene Lots als negative Positionsmenge ausgewiesen.
- `SecurityCashflowHelper` wertet Buy- und Fee-Beträge (Cashflow) sowie Tax-Beträge (Netto-Dividenden) betragsmäßig und verrechnet Sell und Dividend mit gespeichertem Vorzeichen. Ausgeschlossene Reste erreichen diese Berechnung heute nicht.
- `ReturnAnalysisService` rechnet gemischt: historisch eingesetztes Kapital sowie Gebühren- und Steuersummen betragsmäßig; internen Zinsfuß, TWR und Cashflow-Zeitreihe mit gespeichertem Vorzeichen.
- Bestehende #740-Tests sichern teilweise das Ausschlussverhalten ab. Sie belegen den Ist-Stand, nicht die Zielsemantik.

## 10. Beispielmatrix

| Nr. | Ausgangslage | Wirksam | Inkonsistenz |
|---|---|---|---|
| 1 | Buy `+10` und Gegenbuchung Buy `-10`, Beträge exakt negiert, vollständig verlinkt | Keine der beiden | Nein |
| 2 | Vollständig verlinkt, Gegenbuchung hat Menge `+10` statt `-10` | Keine der beiden | Ja (anomales Paar) |
| 3 | Vollständig verlinkt, abweichender Subtyp oder Betrag | Keine der beiden | Ja (anomales Paar) |
| 4 | Sell mit historisch positiver Menge `+5`, vollständig verlinkt mit Sell `-5`, Beträge exakt negiert | Keine der beiden | Nein |
| 5 | Buy `-10` verweist auf ein fehlendes Original | Die Buchung, Mengenbeitrag `-10` | Ja |
| 6 | Buy `-10` ohne Verknüpfung, daneben nur ein Buy `+10` | Beide, Nettomenge `0`; das Lot aus `+10` bleibt rechnerisch offen, zählt aber nicht zum Bestand; Positionsmenge `0` | Ja (für `-10`); zusätzlich Phantomposition (Kapitel 6) |
| 7 | A und B gegenseitig verlinkt, B zusätzlich mit C verlinkt | A, B und C | Ja |
| 8 | Einseitiger Sell-Storno-Rest mit positiver Menge | Die Buchung, als Abgang (Abschnitt 4.2) | Ja |
| 9 | Ersetzte vorläufige Buchung nach Abschnitt 2.1 | Keine der beiden | Nein |
| 10 | Buy `+10`, Buy `+20` und Buy `-10` ohne Verknüpfung | Alle; Positionsmenge `20`, offene Lots weiterhin `10` und `20` mit unveränderter Kostenbasis | Ja (für `-10`); keine Phantomposition |
| 11 | Buy `-10` ohne Verknüpfung, keine weiteren Buchungen und keine offenen Lots | Die Buchung, Positionsmenge `-10` (negative Nettomenge bleibt sichtbar) | Ja (Rest-Inkonsistenz); keine Phantomposition, da keine offenen Lots übrig sind |
| 12 | Buy `+10` und Buy `-20` ohne Verknüpfung | Beide, Nettomenge `-10`; das Lot aus `+10` bleibt rechnerisch offen, zählt aber nicht zum Bestand; Positionsmenge `0` | Ja (für `-20`); zusätzlich Phantomposition (Kapitel 6) |

## 11. Issue-Bezugsmatrix und Verwendung

| Issue | Thema | Bezug zu dieser Definition |
|---|---|---|
| [#734](https://github.com/martin-stromberg/FinanceManager/issues/734) | `openQuantity` in MCP und Wertpapier-Service | Setzt Kapitel 2 bis 7 im gemeinsamen Lade- und Filterpfad um, schließt dabei die Abweichungen aus Kapitel 9 und passt die Diagnose an. Depotbericht und Renditeanalyse ändern sich dadurch mit |
| [#740](https://github.com/martin-stromberg/FinanceManager/issues/740) | Storno-Semantik der Wertpapier-Analysekette | Ausgangsbestand (Kapitel 9); keine erneute Implementierung |
| [#741](https://github.com/martin-stromberg/FinanceManager/issues/741) | FX-Umrechnung der Depotanalyse | Bewertet die nach dieser Definition wirksamen Bestände und Cashflows |
| [#742](https://github.com/martin-stromberg/FinanceManager/issues/742) | Portfolio-Report im MCP | Gibt dieselbe wirksame Basis und Diagnose wieder, ohne Parallelberechnung |
| [#735](https://github.com/martin-stromberg/FinanceManager/issues/735) | Aggregatposten und Kontosaldo | Abgegrenzt: Rohsumme (Kapitel 8) |
| [#739](https://github.com/martin-stromberg/FinanceManager/issues/739) | Abstimmungs-Aggregation im MCP | Abgegrenzt: wählbare Modi (Kapitel 8) |

Umsetzungen verweisen auf dieses Dokument und verwenden oder erweitern den gemeinsamen Lade- und Filterpfad. Ein separater Ad-hoc-Filter, etwa in `SecurityService`, ist nicht zulässig.

### Nachgelagerte Abnahmewerte von #734 (Kontext)

Diese Werte prüfen die spätere #734-Umsetzung; sie sind kein Implementierungsauftrag dieses Dokuments.

| Bestand | Erwartete `openQuantity` |
|---|---|
| STOXX | `168,12989` |
| MSCI EM | `61,30584` |
| Xtrackers | `0` |
| S&P 500 (Gegenprobe: Bestand ohne Stornobuchungen) | `107,86266` |

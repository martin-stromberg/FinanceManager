# Umsetzungsplan: Storno-Semantik in der Wertpapier-Analysekette (Issue #740)

> ## ⛔ IMPLEMENTIERUNGSSPERRE
>
> **Vor Beginn der Implementierung, also vor der ersten Änderung an Produktivcode oder Tests (Lifecycle-Schritt 6), ist eine gesonderte, ausdrückliche Freigabe des Anwenders zwingend einzuholen.**
> Die Beantwortung der offenen Punkte und die Bestätigung der Scope-Ausschlüsse (Lifecycle-Schritt 5a) ersetzt diese Freigabe **nicht**. Gemeint ist nicht Schritt 6 der Umsetzungsreihenfolge unten: Die Sperre gilt bereits vor deren Schritt 1. Grundlage: `requirement.md`, Abschnitt „Implementierungssperre". Siehe auch „Offene Punkte" Nr. 1.

## Übersicht

Portfoliobericht und Einzelwertpapieranalyse beziehen ihre Wertpapierbuchungen künftig aus einem gemeinsamen Ladedienst, der konsistente Storno-Paare vor jeder Berechnung eliminiert, inkonsistente Reste ausschließt und als Diagnose zurückgibt. Zusätzlich zeigt die Dividenden-Kachel Netto-Dividenden, der Bericht erhält einen kompakten Datenqualitätshinweis, und alte Berichtscaches werden durch eine neue Version ungültig. Betroffen sind `Application/Securities/ReturnAnalysis`, `Infrastructure` (Portfolio, ReturnAnalysis), `Shared/Dtos` und die Portfolio-Seite in `Web`.

Stornos entstehen im Bestand auf zwei Wegen, und der Plan deckt beide ab: durch den Storno-Service (`PostingReversalService`, exakt negierte Gegenbuchung) und durch die automatische Ersetzung vorläufiger Buchungen beim Buchen eines echten Auszugs (`StatementDraftService.ReversePreliminaryPostingsAsync`, Betrag auf 0 gesetzt, Gegenbuchung ohne Menge).

> **Stand (2026-12-22):** Alle Fachfragen sind vom Anwender entschieden. Festgelegt wurden zuletzt drei Regeln. Automatisch ersetzte vorläufige Buchungen gelten über ein eigenes, enges Kriterium als konsistentes Paar. Bei einseitigen oder unverknüpften Stornos wird auch das Original ausgeschlossen und zusammen mit dem Storno gemeldet. Danach hat der Anwender die Zuordnung unverknüpfter Stornos zeitlich geordnet: Käufe am oder vor dem Stornodatum haben Vorrang vor späteren. Offen ist nur noch die Implementierungsfreigabe (siehe „Offene Punkte").

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | **Buchungspaar** (Original + Storno-Buchung) innerhalb desselben Wertpapiers. Jede Buchung der Storno-Gruppe (Kauf, Verkauf, Dividende, Gebühr, Steuer) bildet mit ihrem Gegenstück ein eigenes Paar, denn der Storno-Service storniert gruppenweise und verknüpft jede Buchung einzeln. Die `GroupId` dient nicht zur Paarbildung (Original und Storno haben verschiedene Gruppen), sondern nur zur **Vollständigkeitsprüfung** des Geschäftsvorfalls: Sie deckt Gebühren/Steuern ohne Storno-Gegenstück auf. |
| Auslösende Ereignisse | (1) Aufruf des Portfolioberichts ohne gültigen Cache-Eintrag, auch über „Aktualisieren"; (2) erster Aufruf nach dem Update, weil Einträge der Version `"7"` nicht mehr gelten; (3) Aufruf der Einzelwertpapieranalyse ohne Treffer im Speicher-Cache. Ein Storno über den Storno-Service invalidiert beide Caches bereits heute; das Ersetzen vorläufiger Buchungen ebenfalls, mit einer Randausnahme (siehe „Bekannte Grenzen"). Daran ändert sich nichts. |
| Erwartete Wirkung | Bestand, FIFO-Lots, investiertes Kapital, Gewinne, Cashflows, Dividenden, Gebühren, Steuern, Renditen und Liquiditätsquote entsprechen einem Datenbestand, in dem die stornierte Buchung nie existierte. Ausnahmen, vor allem bei unverknüpften Stornos, stehen unter „Bekannte Grenzen". Eliminierte Paare und inkonsistente Reste sind im Bericht sichtbar. |

### Umgang mit fehlenden oder nicht eindeutig zuordenbaren Objekten

| Fall | Festlegung |
|------|------------|
| Gegenstück fehlt | Nicht als Paar zählen; die markierte Buchung ausschließen und als Rest melden (siehe „Designentscheidungen", Inkonsistente Storno-Reste). |
| Gegenstück ist vorhanden, verweist aber nicht zurück (einseitige Verknüpfung, beide Richtungen) | Original **und** Gegenbuchung ausschließen und gemeinsam als ein Rest melden, auch wenn eine der beiden selbst keine Markierung trägt. |
| Kauf mit negativer Menge ohne Verknüpfung, oder mit Verweis auf ein nicht vorhandenes Original | Zugehörigen Kauf nach fester Regel suchen, beide ausschließen und melden. Käufe am oder vor dem Stornodatum haben Vorrang. Passt keiner davon, werden Käufe nur so weit gekürzt oder ausgeschlossen, wie der Bestand sonst ein Phantom wäre; erst für eine danach noch offene Stornomenge kommt ein späterer Kauf in Frage (siehe „Storno-Regel anwenden", Schritte 4 bis 6). |
| Vorläufige Buchung, die ein echter Auszug ersetzt hat | Als konsistentes Paar eliminieren; keine Warnung. |
| Vorläufige Buchung, die noch nicht ersetzt wurde | Bleibt wirksam wie bisher. |
| Gegenseitig verknüpft, aber Subtyp, Menge oder Betrag nicht exakt entgegengesetzt | Wie oben. Das ist der wahrscheinliche Fall der Xtrackers-Datenruine, deren Vorzeichen laut Issue uneinheitlich sind. |
| Gebühr/Steuer ohne Storno in einer Gruppe, deren Hauptbuchung eliminiert oder ausgeschlossen ist | Ausschließen und als Rest melden. Das gilt auch, wenn die Hauptbuchung erst als Original eines einseitigen oder unverknüpften Stornos entfällt. |
| Aktive Menge ≤ 0, aber FIFO-Menge > 0 | Keine Position darstellen; als Phantomposition melden. |
| Bedeutung von „keine Position" | Kein Eintrag in Struktur, Top-10 und investiertem Kapital. Realisierte Gewinne, Dividenden und frühere Jahre des Wertpapiers bleiben in Cashflow, Performance und Depotentwicklung erhalten. |
| Wertpapier ohne verbleibende aktive Buchungen | Keine Position; Diagnose bleibt trotzdem erhalten. |
| Cache-Eintrag mit alter Version | Verwerfen und neu berechnen (bestehender Mechanismus). |
| Kein Befund (weder eliminierte Paare noch Reste noch Phantomposition) | Der Datenqualitätshinweis wird nicht gerendert. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Reale Depotdaten werden nicht korrigiert, auch nicht die Xtrackers-Datenruine. Der Bericht meldet sie nur. | Nicht-Ziel der Anforderung; separater Datenkorrekturprozess. | bestätigt (2026-12-22) |
| 2 | Kein Audit-Report: Die Diagnose zeigt Anzahlen je Buchungsart und je Wertpapier eine Zeile pro Inkonsistenzart, keine Liste einzelner Buchungen. | Nicht-Ziel der Anforderung; „kompakt" gefordert. | bestätigt (2026-12-22) |
| 3 | Die buchhalterische Storno-Erzeugung (`PostingReversalService`) bleibt unverändert. | Sie liefert alle benötigten Verknüpfungen; eine Änderung ist nicht nötig. | bestätigt (2026-12-22) |
| 4 | Die offene Menge in Wertpapierliste, Wertpapierkarte und MCP (`SecurityService.OpenQuantity`) wird **nicht** korrigiert. Bis zur Lösung von #734 kann sie vom korrigierten Bericht abweichen. | Eigenes offenes Issue #734 (#736 wurde als Duplikat davon geschlossen). Die neue Storno-Regel wird so gebaut, dass #734 sie nutzen kann. | bestätigt (2026-12-22) |
| 5 | Die Diagnose erscheint nur im Portfoliobericht, nicht auf der Einzelwertpapierseite. | Die Anforderung verlangt sie für „den Bericht". Der Bericht nennt das betroffene Wertpapier und verlinkt es. | bestätigt (2026-12-22) |
| 6 | Perioden**renditen** von Portfolio und Einzelwertpapier werden nicht auf dieselbe Formel gebracht. Der Bericht gewichtet Cashflows pauschal mit 0,5, die Einzelanalyse taggenau; außerdem simuliert nur die Einzelanalyse fehlende Kurse. Identisch werden Transaktionsbasis, Bestände, Lots, investiertes Kapital, Cashflow-Beträge, realisierte Gewinne und Netto-Dividenden. | `requirement.md` nimmt die Periodenrenditen in „Erwartete Wirkung" und in den Akzeptanzkriterien ausdrücklich aus. Die Unterschiede sind methodisch und nicht storno-bedingt. Eine Angleichung würde alle historischen Berichtsrenditen ändern, auch die am 21.12.2026 nachgerechneten. | bestätigt (2026-12-22) |
| 7 | „Netto-Einzahlungen" (Kachel, Depotentwicklung) bleibt Käufe − Verkäufe **ohne** Gebühren; der externe Cashflow der Renditeberechnung bleibt **mit** Gebühren. Beide Definitionen werden zentral benannt, die Werte aber nicht angeglichen. | Für die Storno-Konsistenz nicht nötig: Beide arbeiten auf der bereinigten Basis. Der Hilfetext der Kachel beschreibt die Definition ohne Gebühren. | bestätigt (2026-12-22) |
| 8 | „Dividendenrendite (laufendes Jahr)" der Einzelanalyse bleibt brutto; realisierte Gewinne bleiben ohne Steuerabzug. | Gefordert ist die Umstellung der Dividenden-Kachel. | bestätigt (2026-12-22) |
| 9 | Alte Korrekturen **ohne** Storno-Verknüpfung werden nur bei Käufen mit negativer Menge erkannt. Bei Verkäufen und Dividenden sind sie nicht sicher von echten Buchungen unterscheidbar und bleiben wirksam. | Verkaufsmengen sind historisch mit beiden Vorzeichen gespeichert, negative Dividenden können echte Korrekturen sein. Raten wäre unzulässig. | bestätigt (2026-12-22) |
| 10 | Andere Auswertungen (Aggregatberichte, Startseiten-KPIs, `SecurityReportService`, Budgetberichte) bleiben unverändert. | Nicht Teil der Analysekette; Aggregatposten sind Gegenstand von #735. | bestätigt (2026-12-22) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Storno-Regel | Reine Funktion `SecurityReversalResolver` in Application (Specification), ohne Datenbankzugriff | Einmal definiert, ohne DB testbar, für #734 wiederverwendbar. |
| Laden | Service Layer: `IEffectiveSecurityTransactionService` (Application) mit Implementierung in Infrastructure; lädt für einen Benutzer alle oder genau ein Wertpapier | Beide Analysepfade erhalten zwingend dieselbe Basis. Ersetzt die zwei privaten Ladeabfragen. |
| Vertrag `SecurityTransaction` | Bleibt unverändert; Storno-Felder stehen nur im neuen Eingabetyp `SecurityPostingSnapshot` | Nachgelagerte Berechnungen können Stornos dadurch gar nicht erst sehen oder einzeln behandeln. |
| Auswertungsgrenze | Der Resolver arbeitet immer **je Wertpapier** | Sonst könnte dieselbe Buchung im Portfolio als Paar und in der Einzelanalyse als Rest gelten. |
| Paarkriterien (regulärer Storno) | Gegenseitiger Verweis, gleicher `SecuritySubType`, exakt negierter Betrag, exakt negierte Menge (beide `null` ist zulässig); **keine Toleranz** | Die Anforderung verlangt „exakt entgegengesetzt", und der Storno-Service negiert exakt. Das Buchungsdatum ist kein Kriterium: Der vorhandene Test `GetReturnSummaryAsync_WithReversedPostings_UsesOnlyActiveTransactions` nutzt abweichende Daten. |
| Paarkriterien (ersetzte vorläufige Buchung) | Eigenes, enges Kriterium neben der unveränderten Hauptregel: gegenseitiger Verweis, gleicher `SecuritySubType`, Original mit `IsPreliminary = true`, Gegenbuchung nicht vorläufig, **beide Beträge exakt 0**, Menge der Gegenbuchung `null`. Die Menge des Originals ist beliebig. | Vom Anwender bestätigt (2026-12-22). Genau diese Form erzeugt `ReversePreliminaryPostingsAsync` und nichts anderes. Bei Dividende, Gebühr und Steuer (Menge immer `null`) greift schon die Hauptregel, denn 0 ist exakt negierte 0; das Zusatzkriterium wird nur für Käufe und Verkäufe gebraucht. Eine allgemeine Lockerung („Menge der Gegenbuchung darf fehlen") würde echte Defekte verdecken. Ohne das Zusatzkriterium zeigte der Bericht nach jeder Ersetzung dauerhaft eine Warnung, die der Anwender nicht beheben kann. |
| Inkonsistente Storno-Reste | Aus der Berechnung **ausschließen** und sichtbar melden; einzige Ausnahme sind aktive Hauptbuchungen in teilweise stornierten Gruppen | Vom Anwender bestätigt (2026-12-22). Einrechnen würde die Phantomlots erhalten, etwa bei Xtrackers. Der Ausschluss entspricht dem heutigen Verhalten der Einzelanalyse. Nachteil: Ist nur die Storno-Markierung falsch, fehlt eine echte Buchung in den Zahlen; darauf weist die Warnung hin. |
| Original bei einseitigem oder unverknüpftem Storno | Der Rest umfasst **beide Seiten**: Auch das unmarkierte Original wird ausgeschlossen, samt Gebühren und Steuern seiner Gruppe | Vom Anwender bestätigt (2026-12-22); setzt die Festlegung darüber fort. Würde nur die Gegenbuchung ausgeschlossen, stiege der Bestand gegenüber heute (bei +60/−60 von 0 auf 60) und genau die Phantomposition entstünde, die `requirement.md` ausschließt. Nachteil: Ist der Verweis selbst falsch, fehlt eine echte Buchung in den Zahlen; die Warnung nennt das Wertpapier. |
| Zuordnung unverknüpfter Storno-Käufe | Feste Regel über exakt entgegengesetzte Menge, **zeitlich geordnet**: zuerst Käufe am oder vor dem Stornodatum, dann der Bestandsabgleich, zuletzt für eine noch offene Stornomenge ein späterer Kauf. Ohne passenden Kauf keine Zuordnung, außer der Bestand wäre sonst ein Phantom | Vom Anwender bestätigt (2026-12-22), die zeitliche Ordnung in einer eigenen Entscheidung am selben Tag. Ein Storno betrifft in der Regel einen früheren Kauf; ohne diese Ordnung konnte ein echter späterer Kauf entfallen, während die stornierten Käufe aktiv blieben. Ganz ausgeschlossen ist das auch jetzt nicht: Passt kein früherer Kauf exakt und liegt weiterer Bestand dieses Wertpapiers im Depot, kann Schritt 6 den späteren Kauf weiterhin ausschließen, auch die echte Neubuchung (siehe „Bekannte Grenzen", „Späterer Kauf bei weiter offener Stornomenge"). Der Anwender erwägt außerdem eine eigene Erfassung für diese Stornoart. Die Regel soll deshalb nicht nur für Altdaten tragen. „Nicht still raten" aus dem Issue bleibt gewahrt: Jede Zuordnung wird als Rest gemeldet und nie als konsistentes Paar gezählt. Bei mehreren gleich großen Käufen ist die Nettomenge (Käufe − Verkäufe) unabhängig davon, welcher entfällt. Der Bestand in der Struktur stimmt damit aber nur überein, solange die verbleibenden Käufe jeden Verkauf decken (siehe „Bekannte Grenzen", „Früherer Verkauf aus einem ausgeschlossenen Kauf"). |
| Ablauf der Zuordnung späterer Käufe | Eigener Schritt 6 nach dem Bestandsabgleich: Es wird **ein** Storno nachträglich zugeordnet, dann läuft Schritt 5 vollständig neu, ausgehend vom Stand nach Schritt 4. Das wiederholt sich, bis kein Storno mehr in Frage kommt. | Eine Verarbeitung in einem einzigen Durchlauf ist nicht möglich: Ob eine Stornomenge offen bleibt, steht erst nach dem letzten Buchungstag fest. Der Neustart verhindert, dass Kürzungen für einen inzwischen zugeordneten Storno stehen bleiben. Jeder Storno wird höchstens einmal nachträglich zugeordnet, Schritt 5 läuft also höchstens einmal mehr, als es offene Stornos gibt. |
| Teilweise verrechneter Storno | Auch eine nur teilweise offene Stornomenge erlaubt die Zuordnung eines späteren Kaufs | Folgt der Vorgabe „noch eine ungedeckte Stornomenge offen". Nur vollständig offene Stornos zuzulassen, vermiede zwar die Restgrenze „Bestand in der Zwischenzeit bei nachträglicher Zuordnung", ergäbe dort aber einen zu hohen **heutigen** Bestand (30 statt 20). |
| Umsetzung der Phantomausnahme | Bestandsabgleich über die **gesamte Buchungsfolge**: nach jedem Buchungstag prüfen, nicht nur am Stornodatum. Gekürzt werden nur Stücke, die nach FIFO an diesem Tag noch offen sind; verkaufte Stücke bleiben mit ihren Kosten erhalten. Der gekürzte Kauf bleibt eine normale `SecurityTransaction` mit kleinerer Menge und anteiligem Betrag. | Technische Umsetzung der Festlegung darüber, keine neue Fachregel. Eine Prüfung nur am Stornodatum übersieht spätere Verkäufe (+60, −10, Verkauf 50 ergäbe dauerhaft 10 Stück). Der Ausschluss ganzer Käufe nähme früheren Verkäufen ihre Lots, und ihr voller Erlös gälte als Gewinn. Die Kürzung liegt im Resolver, damit FIFO, Zeitreihe und Cashflow dieselbe Basis sehen; eine Korrektur nur in der Phantomprüfung erreichte die Zeitreihe nicht. |
| Meldung bei vollständig konsistenten Paaren | Keine Warnung, auch nicht bei Xtrackers: Die Position verschwindet, die Paare erscheinen nur in der Anzahl eliminierter Paare | Vom Anwender bestätigt (2026-12-22). Eine Warnung ohne verbleibende Inkonsistenz wäre bei jedem normalen Storno ein Fehlalarm. Welcher Fall bei Xtrackers vorliegt, zeigt die Echtdaten-Abnahme. |
| Steuerzuordnung der Netto-Dividenden | Dividenden des Jahres abzüglich **aller** Steuern des Jahres, ohne Gruppenzuordnung, wie in der Depotentwicklung | Vom Anwender bestätigt (2026-12-22). Kachel und Depotentwicklung zeigen denselben Wert (dort 1.923,43 gegenüber brutto 2.197,62). Nachteil: Steuern auf Verkäufe mindern ebenfalls die Dividenden. Eine Gruppenzuordnung müsste auch Depotentwicklung und Einzelanalyse ändern. |
| Phantomposition | Prüfung zentral in `FifoCostBasisCalculator.Calculate`: Nettomenge (Käufe − \|Verkäufe\|) ≤ 0 bei offenen Lots → Lots verwerfen und als `DiscardedLots` ausweisen | Gilt dadurch automatisch für Struktur, Depotentwicklung je Stichtag und Einzelanalyse und passt zu `SharesHeldOnDate`, das hier bereits 0 liefert. Die Prüfung sieht ausgeschlossene Stornomengen **nicht** und kann Phantome daraus nicht erkennen. Das leistet erst der Bestandsabgleich im Resolver (Schritt 5): Er zieht jede nicht zugeordnete Stornomenge ab, sobald der Kontrollbestand ≤ 0 ist. Danach ist an einem solchen Tag entweder kein Lot mehr offen, oder die aktive Nettomenge ist ≤ 0 und diese Prüfung greift. Der zweite Fall tritt nur auf, wenn einem Verkauf ausreichende Käufe fehlen: entweder schon in den Ausgangsdaten oder weil ein früherer Schritt den Kauf ausgeschlossen hat, aus dem verkauft wurde (siehe „Bekannte Grenzen", „Früherer Verkauf aus einem ausgeschlossenen Kauf"). |
| Cashflow-/Dividendenregeln | Statische Hilfsklasse `SecurityCashflowHelper` neben `SecurityValuationHelper`; beide Services nutzen sie | Entfernt die doppelten Definitionen, ohne die Gewichtung der Renditeformeln zu ändern. |
| DTO-Feld der Kachel | `DividendsCurrentYear` → `NetDividendsCurrentYear` | Eine stille Bedeutungsänderung unter gleichem Namen wäre für API-Nutzer nicht erkennbar. |
| Darstellung der Diagnose | Hinweisbereich `PortfolioDataQualityNotice` oberhalb des Kachelrasters, keine konfigurierbare Kachel | Eine Kachel ließe sich abwählen und die Warnung verschwände. Außerdem bleiben `PortfolioTileId` und gespeicherte Konfigurationen unberührt. |
| Cache | `CacheSchemaVersion` von `"7"` auf `"8"` | Der Mechanismus existiert und ist getestet; Löschmigration unnötig. Der Einzelanalyse-Cache liegt im Prozessspeicher und ist nach dem Update leer. |

## Programmabläufe

### Bereinigte Transaktionsbasis laden

1. `EffectiveSecurityTransactionService.LoadAsync` lädt Buchungen mit gesetztem `SecuritySubType` über den Join auf `Securities` und filtert dort auf `OwnerUserId`; optional auf ein Wertpapier eingeschränkt. Lesend mit `AsNoTracking`.
2. Je Wertpapier erhält `SecurityReversalResolver.Resolve` die `SecurityPostingSnapshot`-Liste (inklusive `IsPreliminary`) und wendet die Storno-Regel an (nächster Abschnitt).
3. Ergebnis je Wertpapier: `EffectiveSecurityTransactions` mit aktiven Buchungen (sortiert nach Datum, `Id`), Paaranzahlen und Resten. Bei Resten protokolliert der Dienst eine Warnung mit Wertpapier-Id und Anzahl, ohne Beträge.

Beteiligte Klassen: `EffectiveSecurityTransactionService`, `SecurityReversalResolver`, `SecurityPostingSnapshot`, `EffectiveSecurityTransactions`

### Storno-Regel anwenden

Die Schritte laufen in dieser Reihenfolge, jeweils innerhalb eines Wertpapiers; nur Schritt 5 kann durch Schritt 6 wiederholt werden. Buchungen, die kein Schritt erfasst, sind aktiv.

1. **Konsistente Paare eliminieren.** Gegenseitig verknüpfte Buchungen, die das reguläre Kriterium oder das Kriterium für ersetzte vorläufige Buchungen erfüllen, werden entfernt und je Subtyp gezählt.
2. **Verknüpfte Reste ausschließen.** Jede übrige Buchung mit Storno-Markierung wird ausgeschlossen, ebenso die von ihr referenzierte Buchung, auch wenn diese selbst nicht markiert ist. Das gilt für alle Subtypen und beide Richtungen. Bereits eliminierte Paare bleiben davon unberührt. Arten:
   - `CounterpartMissing`: Der Verweis führt zu keiner Buchung dieses Wertpapiers.
   - `CounterpartNotLinkedBack`: Das Gegenstück existiert, verweist aber nicht oder auf eine andere Buchung zurück.
   - `CounterpartMismatch`: Gegenseitig verknüpft, aber kein Paarkriterium ist erfüllt.
3. **Storno-Käufe ohne Original sammeln.** Das sind Käufe mit negativer Menge, die weder markiert noch referenziert sind (`UnlinkedReversal`), sowie Storno-Käufe mit negativer Menge aus Schritt 2, deren Original fehlt (`CounterpartMissing`). Beide sind selbst ausgeschlossen. Markierte Käufe mit positiver oder ohne Menge bleiben nach Schritt 2 ausgeschlossen, gehen aber nicht in die Stornomenge ein.
4. **Kauf am oder vor dem Stornodatum zuordnen.** Je Storno-Kauf aus Schritt 3, in der Reihenfolge Datum, `Id`:
   1. Gesucht wird ein Kauf mit exakt entgegengesetzter Menge, dessen Datum **am oder vor** dem Stornodatum liegt; verglichen wird wie in `SecurityValuationHelper` nur der Kalendertag. Spätere Käufe bleiben hier unberücksichtigt, auch wenn Menge und Betrag genau passen.
   2. Zuerst zählen bereits ausgeschlossene Käufe, deren Gegenstück fehlt; damit trifft die Suche nicht die Neubuchung, wenn das Original schon als storniert markiert ist. Danach folgen aktive Käufe.
   3. Bei mehreren Treffern entscheidet: exakt entgegengesetzter Betrag, dann das nächstliegende Datum, zuletzt die `Id`.
   4. Ein gefundener aktiver Kauf wird ganz ausgeschlossen, auch mit bereits verkauften Stücken, und zählt zum selben Rest. Die Kürzung aus Schritt 5 gilt hier bewusst nicht (siehe „Bekannte Grenzen", „Früherer Verkauf aus einem ausgeschlossenen Kauf"). Jeder Kauf wird höchstens einmal zugeordnet, auch über Schritt 6 hinweg.
   5. Ohne Treffer gilt der Storno-Kauf als **offen** und geht mit seiner Menge in Schritt 5 ein.
5. **Bestand über die Zeit abgleichen.** Nur nötig, wenn offene Storno-Käufe übrig sind. Der Resolver spielt die aktiven Käufe und Verkäufe in der Reihenfolge des FIFO-Rechners durch (Datum, Subtyp, `Id`) und führt je Kauf die noch offene Stückzahl mit. **Nach jedem Tag mit Buchungen**, auch nach dem letzten Storno, gilt:
   - **Offene Stornomenge** = Mengen aller offenen Storno-Käufe bis zu diesem Tag, abzüglich der bereits verrechneten Menge.
   - **Kontrollbestand** = aktive Käufe − |aktive Verkäufe| − offene Stornomenge, jeweils bis zu diesem Tag.
   - Ist der Kontrollbestand > 0, bleibt alles unverändert. Der Bestand kann um die offene Stornomenge zu hoch sein.
   - Ist er ≤ 0 und sind noch Stücke offen, wären sie ein Phantom. Dann werden offene Stücke entfernt, höchstens so viele wie die offene Stornomenge, der jüngste Kauf zuerst. Die entfernte Menge gilt als verrechnet; ein Rest der Stornomenge zählt an späteren Tagen weiter mit.
   - Ein Kauf, von dem nichts verkauft war und nichts übrig bleibt, wird ausgeschlossen. Sonst wird er **gekürzt**: verbleibende Menge = ursprüngliche Menge − entfernte Stücke (bereits verkaufte Stücke bleiben also enthalten), Betrag = Betrag × verbleibende Menge ÷ ursprüngliche Menge, ohne Rundung auf Cent. `Id`, Datum und `GroupId` bleiben gleich. Seine Gebühren und Steuern bleiben in voller Höhe wirksam, denn für sie liegt kein Storno vor.
   - Gekürzte und ausgeschlossene Käufe zählen je einmal zum Rest des ältesten offenen Storno-Kaufs, dessen Menge dabei verrechnet wird, und erhalten dessen Art.
   - Die Stornomenge wird immer vom ältesten offenen Storno-Kauf an verrechnet (Datum, `Id`). Daraus ergibt sich je Storno-Kauf, wie viel nach dem letzten Buchungstag noch offen ist.
6. **Späteren Kauf für eine noch offene Stornomenge zuordnen.**
   1. Geprüft werden die offenen Storno-Käufe in der Reihenfolge Datum, `Id`, deren Menge nach Schritt 5 ganz oder teilweise offen ist.
   2. Gesucht wird ein Kauf mit exakt entgegengesetzter Menge **nach** dem Stornodatum, den Schritt 5 weder gekürzt noch ausgeschlossen hat. Die Rangfolge ist dieselbe wie in Schritt 4 (Teilschritte 2 und 3).
   3. Beim ersten Storno-Kauf mit Treffer wird dieser Kauf ganz ausgeschlossen und zählt zum selben Rest. Der Storno-Kauf gilt nicht mehr als offen.
   4. Alle Kürzungen und Ausschlüsse aus Schritt 5 werden verworfen, und Schritt 5 läuft mit den verbleibenden offenen Storno-Käufen neu. Danach beginnt Schritt 6 von vorn.
   5. Ohne weiteren Treffer endet der Ablauf; das letzte Ergebnis aus Schritt 5 gilt.
7. **Gruppen vervollständigen.** Je `GroupId` (`Guid.Empty` ausgenommen): Enthält die Gruppe **mindestens eine Hauptbuchung** (Kauf, Verkauf, Dividende) und sind alle ihre Hauptbuchungen nach den Schritten 1–6 eliminiert oder ausgeschlossen, werden ihre noch aktiven Gebühren und Steuern als `GroupPartiallyReversed` ausgeschlossen. Gruppen ohne Hauptbuchung, also eigenständig gebuchte Gebühren oder Steuern, bleiben wirksam. Ein gekürzter Kauf gilt als aktive Hauptbuchung. Umgekehrt wird eine aktive Hauptbuchung nie wegen einer stornierten Gebühr oder Steuer ausgeschlossen. Dieser Schritt läuft bewusst zuletzt, damit er auch die Gruppen der in den Schritten 4 bis 6 ausgeschlossenen Käufe erfasst.

**Zusicherung aus Schritt 5** (für den letzten Durchlauf): An jedem Tag mit Kontrollbestand ≤ 0 zeigen Struktur und Zeitreihe keinen Bestand. Lag der Kontrollbestand der nach den Schritten 4 und 6 verbleibenden Folge nie unter 0, behält außerdem jeder Verkauf ausreichend Lots, sodass kein Erlös ohne Einstandskosten als Gewinn gilt. Schließt Schritt 4 oder 6 einen Kauf aus, aus dem schon verkauft wurde, kann diese Voraussetzung fehlen. Die Kürzung wirkt ab dem Kaufdatum, wie der Ausschluss eines ganzen Kaufs.

In den Beispielen stehen die Buchungen in zeitlicher Reihenfolge; negative Mengen sind Storno-Käufe.

| Beispiel | Aktive Basis | Meldung |
|---|---|---|
| +60 und −60, nur der Storno verweist auf das Original | leer | `CounterpartNotLinkedBack`, 2 Buchungen |
| +60 mit Gebühr und −60, beide ohne Verknüpfung | leer | `UnlinkedReversal`, 2 Buchungen; `GroupPartiallyReversed`, 1 Buchung |
| +60, −60, Neubuchung +50, ohne Verknüpfung | +50 | `UnlinkedReversal`, 2 Buchungen |
| +30, +30, −60, ohne Verknüpfung | leer (Kontrollbestand 0, beide Käufe vollständig offen) | `UnlinkedReversal`, 3 Buchungen |
| +60, −10, ohne Verknüpfung | +60 (kein passender Kauf, Kontrollbestand 50) | `UnlinkedReversal`, 1 Buchung; Bestand, investiertes Kapital und Netto-Einzahlungen können zu hoch sein (bekannte Grenze) |
| +60, −10, Verkauf 50, ohne Verknüpfung | Kauf auf +50 gekürzt, Verkauf 50; Bestand 0 (Kontrollbestand nach dem Verkauf 0, 10 offene Stücke entfernt) | `UnlinkedReversal`, 2 Buchungen |
| +60, +10, Verkauf 20, −50, danach +30, ohne Verknüpfung | erster Kauf auf +20 gekürzt, zweiter ausgeschlossen, Verkauf 20, +30; Bestand 30, Gewinn aus 20 Stück des ersten Kaufs | `UnlinkedReversal`, 3 Buchungen |
| −60, danach +30 und +30, ohne Verknüpfung | leer (Stornomenge wird mit den späteren Käufen verrechnet) | `UnlinkedReversal`, 3 Buchungen |
| +30/−300, +30/−300, −60/+600, einen Tag später Neubuchung +60/−900, ohne Verknüpfung | +60/−900; Bestand am Stornotag 0, Kapital 900 (die Neubuchung passt zwar exakt, liegt aber nach dem Storno; Schritt 5 schließt beide früheren Käufe aus) | `UnlinkedReversal`, 3 Buchungen |
| +60/−600, −10/+100, Verkauf 50/+550, danach unbeteiligter Kauf +10/−150, ohne Verknüpfung | erster Kauf auf +50/−500 gekürzt, Verkauf 50, +10/−150; Bestand 0 bis zum späteren Kauf, danach 10, Kapital 150 | `UnlinkedReversal`, 2 Buchungen |
| +10/−150, −10/+100, danach Neubuchung +10/−100, ohne Verknüpfung | +10/−100 (der frühere Kauf hat Vorrang, obwohl der Betrag der Neubuchung passt); Bestand am Stornotag 0, Kapital 100 | `UnlinkedReversal`, 2 Buchungen |
| +30/−300, +30/−300, +20/−200, −60/+600, Tage später +60/−900, ohne Verknüpfung | +30, +30, +20; Bestand heute 80, Kapital 800 (Kontrollbestand 20, Stornomenge bleibt offen; Schritt 6 ordnet den späteren Kauf zu). Bekannte Grenze, gleich ob der spätere Kauf die Neubuchung oder ein unbeteiligter Kauf ist: Das Kapital beträgt tatsächlich 1.100, die Netto-Einzahlungen weichen ebenfalls ab, und zwischen Storno und späterem Kauf zeigt der Bericht 80 statt 20 Stück | `UnlinkedReversal`, 2 Buchungen |
| −60, danach am selben Tag +60 und +20, ohne Verknüpfung | +20 (kein früherer Kauf, Schritt 6 ordnet +60 zu) | `UnlinkedReversal`, 2 Buchungen |
| +60, Verkauf 20, dann am selben Tag −60 und Neubuchung +58, ohne Verknüpfung | Verkauf 20, +58; Struktur 58, Zeitreihe 38 (bekannte Grenze) | `UnlinkedReversal`, 2 Buchungen; Bestand, investiertes Kapital und Gewinn können zu hoch sein |
| +60, +30, −60, −10, Verkauf 20, ohne Verknüpfung | erster Kauf ausgeschlossen (exakter Treffer), zweiter auf +20 gekürzt, Verkauf 20; Bestand 0 | `UnlinkedReversal`, 4 Buchungen |
| Vorläufiger Kauf +5 mit Betrag 0, Gegenbuchung Betrag 0 ohne Menge, echter Kauf +5 | +5 (echter Kauf) | keine; 1 eliminiertes Paar |

Beteiligte Klasse: `SecurityReversalResolver`

### Portfoliobericht berechnen

1. `PortfolioAnalysisReportCacheService.GetPortfolioReportAsync` verwirft Einträge, deren Version nicht `"8"` ist.
2. `LoadPositionsAsync` bezieht die Buchungen über `IEffectiveSecurityTransactionService` und sammelt die Diagnose **vor** dem Überspringen von Wertpapieren ohne aktive Buchungen.
3. `IFifoCostBasisCalculator.Calculate` läuft auf der bereinigten Basis. Bei `HasPhantomLots` entsteht keine Position in der Struktur; die Diagnose erhält eine Zeile `PhantomPosition` mit Anzahl und Zeitraum aus `DiscardedLots`. Das Wertpapier bleibt in Performance, Cashflow und Depotentwicklung enthalten.
4. `LoadDepotCashBalanceAsync` ermittelt die Verrechnungskonten nur noch aus Gruppen aktiver Buchungen. Sonst würde ein versehentlich auf das falsche Konto gebuchter und stornierter Kauf dessen Saldo weiter in die Liquiditätsquote einrechnen.
5. `BuildStructure`, `BuildPerformance`, `BuildCashflow` und `BuildDepotDevelopment` rechnen unverändert auf dieser Basis; Cashflow- und Dividendenregeln kommen aus `SecurityCashflowHelper`.
6. `BuildDataQuality` verdichtet die Diagnose zu `PortfolioDataQualityDto`.

Beteiligte Klassen: `PortfolioAnalysisReportCacheService`, `PortfolioAnalysisReportService`, `FifoCostBasisCalculator`, `SecurityCashflowHelper`

### Einzelwertpapieranalyse berechnen

1. `ReturnAnalysisService.LoadPostingsAsync` delegiert an `IEffectiveSecurityTransactionService` und gibt die aktiven Buchungen zurück. Die acht Aufrufstellen bleiben unverändert.
2. Netto-Dividenden und Cashflow-Vorzeichen (`ComputeModifiedDietz`, `BuildAnnualDividends`, Summary, Detailmetriken, KPI-Aufschlüsselung) kommen aus `SecurityCashflowHelper`.

Beteiligte Klassen: `ReturnAnalysisService`, `EffectiveSecurityTransactionService`, `SecurityCashflowHelper`

### Netto-Dividenden-Kachel anzeigen

1. `BuildCashflow` berechnet `NetDividendsCurrentYear` mit derselben Methode wie `BuildDepotDevelopment` (`SecurityCashflowHelper.NetDividends`): Dividenden des laufenden Jahres abzüglich aller Steuern dieses Jahres, auch der Steuern auf Verkäufe. Kachel und Zeile des laufenden Jahres stimmen dadurch überein.
2. `PortfolioCashflowCard` zeigt den Wert als „Netto-Dividenden (dieses Jahr)" / „Net dividends (this year)" in Zeile und Diagramm; der Hilfetext beschreibt den Steuerabzug.

### Datenqualitätshinweis anzeigen

1. `PortfolioAnalysisReportPage` rendert `PortfolioDataQualityNotice` im Ansichtsmodus oberhalb des Kachelrasters.
2. Ohne Befund wird nichts gerendert. Nur eliminierte Paare: neutrale Infozeile mit Anzahl je Buchungsart; ersetzte vorläufige Buchungen zählen dort mit.
3. Mit mindestens einer Inkonsistenz, auch wenn eine Phantomposition der einzige Befund ist: Warnung mit Tabelle (Wertpapier, Art, Anzahl Buchungen, Zeitraum). Darunter stehen nur die Erläuterungen, die zu den vorhandenen Arten passen (Texte siehe unten).
4. Der Wertpapiername ist ein relativer Link auf `card/securities/{id}`. Die Erläuterung öffnet `KpiInfoButton` wie in den vorhandenen Kacheln.

**Was Anzahl und Zeitraum zählen** (Zeitraum = frühestes bis spätestes Buchungsdatum der gezählten Buchungen):

| Art | Gezählte Buchungen | Wirkung in der Berechnung |
|---|---|---|
| Alle Arten außer `PhantomPosition` | Jede wegen dieses Befunds ausgeschlossene Buchung und jeder gekürzte Kauf, je einmal | Ausgeschlossene Buchungen: keine. Gekürzte Käufe: nur mit der verbleibenden Menge. |
| `PhantomPosition` | Nur die Käufe, deren offene Lots die Phantomprüfung verworfen hat (ein Lot je Kauf), Stand heute. Verkäufe, Dividenden, Gebühren, Steuern und vollständig verkaufte Käufe zählen nicht. | Keine Position und kein investiertes Kapital; die Buchungen bleiben in Performance, Cashflow und Depotentwicklung wirksam. |

**Erläuterungstexte** (verbindlicher Wortlaut; Schlüssel mit Präfix `PortfolioReport_DataQuality_`):

| Schlüssel | Anzeige bei | Deutsch | Englisch |
|---|---|---|---|
| `Explain_Excluded` | mindestens einer Art außer `PhantomPosition` | „Diese Buchungen gehören zu unvollständigen oder widersprüchlichen Stornos und fließen nicht in die Berechnung ein. Ausnahme: Gekürzte Käufe zählen weiter mit ihrer verbleibenden Stückzahl. Wurden aus einem ausgeschlossenen Kauf schon Stücke verkauft, können Bestand, investiertes Kapital und realisierter Gewinn zu hoch sein." | "These postings belong to incomplete or contradictory reversals and are not included in the calculation. Exception: reduced purchases still count with their remaining quantity. If shares from an excluded purchase had already been sold, holdings, invested capital and realized gains may be too high." |
| `Explain_Unmatched` | `UnlinkedReversal` oder `CounterpartMissing` | „Bei Stornos ohne passenden Kauf kann der angezeigte Bestand um die Stornomenge zu hoch sein. Fehlt die Verknüpfung, wird der zugehörige Kauf nach Stückzahl, Betrag und Datum bestimmt. Trifft das den falschen Kauf, können investiertes Kapital, Netto-Einzahlungen, realisierter Gewinn und frühere Bestände abweichen." | "For reversals without a matching purchase, the displayed holdings may be too high by the reversed quantity. If the link is missing, the related purchase is determined by quantity, amount and date. If this selects the wrong purchase, invested capital, net deposits, realized gains and past holdings may differ." |
| `Explain_Phantom` | `PhantomPosition` | „Phantomposition: Rechnerisch ist kein Bestand mehr vorhanden, obwohl einzelne Käufe noch offen sind. Anzahl und Zeitraum beziehen sich auf diese offenen Käufe. Das Wertpapier erscheint nicht als Position und nicht im investierten Kapital; alle nicht ausgeschlossenen Buchungen zählen weiterhin in Renditen, Einzahlungen, Dividenden und realisierten Gewinnen." | "Phantom position: No holdings remain by calculation, although some purchases are still open. Count and period refer to these open purchases. The security is not shown as a position or in invested capital; all postings that are not excluded still count towards returns, deposits, dividends and realized gains." |

Hat ein Wertpapier beide Befunde, erscheinen zwei Zeilen und beide Erläuterungen.

Der Satz zu früheren Verkäufen steht in `Explain_Excluded` und nicht in `Explain_Unmatched`: Er betrifft gerade Stornos **mit** zugeordnetem Kauf und gilt auch für einseitige und widersprüchliche Verknüpfungen.

## Neue Klassen

| Klasse | Typ / Ablage | Zweck |
|--------|-----|-------|
| `SecurityDataInconsistencyKind` | Enum, `Shared/Dtos/Securities/` | `CounterpartMissing`, `CounterpartNotLinkedBack`, `CounterpartMismatch`, `GroupPartiallyReversed`, `UnlinkedReversal`, `PhantomPosition` |
| `SecurityPostingSnapshot` | Record, `Application/Securities/ReturnAnalysis/` | Resolver-Eingabe: Buchungsdaten, beide Storno-Verweise und `IsPreliminary` |
| `SecurityPostingInconsistency` | Record, ebenda | Einzelne ausgeschlossene oder gekürzte Buchung: Buchungs-Id, Subtyp, Datum, Art |
| `EffectiveSecurityTransactions` | Record, ebenda | Aktive Buchungen (gekürzte Käufe mit verbleibender Menge), Paaranzahl je Subtyp, Reste |
| `SecurityReversalResolver` | Statische Klasse, ebenda | Storno-Regel |
| `SecurityCashflowHelper` | Statische Klasse, ebenda | `NetTradeFlow` (Kauf − Verkauf), `ExternalCashflow` (zusätzlich Gebühren), `NetDividends` (Dividende − \|Steuer\|) |
| `IEffectiveSecurityTransactionService` | Interface, ebenda | Ladevertrag beider Analysepfade |
| `EffectiveSecurityTransactionService` | Klasse, `Infrastructure/Securities/ReturnAnalysis/` | EF-Implementierung |
| `PortfolioDataQualityDto` | Record, `Shared/Dtos/Portfolio/` | Eliminierte Paare und Inkonsistenzen des Berichts |
| `PortfolioEliminatedReversalCountDto` | Record, `Shared/Dtos/Portfolio/` | Subtyp und Paaranzahl |
| `PortfolioDataInconsistencyDto` | Record, `Shared/Dtos/Portfolio/` | Wertpapier-Id und -Name, Art, Buchungsanzahl, erstes und letztes Buchungsdatum; Zählweise siehe „Datenqualitätshinweis anzeigen" |
| `PortfolioDataQualityNotice` | Razor-Komponente, `Web/Components/Pages/Portfolio/` | Hinweisbereich; nur auf dieser Seite verwendet |

## Änderungen an bestehenden Klassen

### `FifoCostBasisCalculator` / `FifoCostBasisResult`

- **Neue Eigenschaften:** `DiscardedLots` (`IReadOnlyList<FifoLot>?`, optionaler letzter Parameter mit Standard `null`, damit bestehende Aufrufe gültig bleiben) — verworfene Lots mit Kaufdatum als Quelle für Anzahl und Zeitraum der Phantommeldung; `HasPhantomLots` (`bool`, daraus abgeleitet).
- **Geänderte Methode:** `Calculate` — liefert bei Phantomlots leere `RemainingLots`, die verworfenen Lots in `DiscardedLots`, `TotalSharesHeld = 0` und nur noch `StandaloneFeeTotal` als Kostenbasis. `RealizedGains` und die Oversell-Warnung bleiben.

### `PortfolioAnalysisReportService`

- **Neue Abhängigkeit:** `IEffectiveSecurityTransactionService` im Konstruktor.
- **Neue Methode:** `BuildDataQuality`.
- **Geänderte Methoden:** `LoadPositionsAsync` (gemeinsame Basis, Diagnose), `LoadDepotCashBalanceAsync` (nur aktive Gruppen), `ExternalCashflowInPeriod`, `BuildCashflow`, `BuildDepotDevelopment` (zentrale Regeln), `GetPortfolioAnalysisReportAsync` (Diagnose im DTO).

### `ReturnAnalysisService`

- **Neue Abhängigkeit:** `IEffectiveSecurityTransactionService` im Konstruktor.
- **Geänderte Methoden:** `LoadPostingsAsync` (eigene Abfrage samt Storno-Filter entfällt), `ComputeModifiedDietz`, `BuildAnnualDividends`, `ComputeReturnSummaryAsync`, `ComputeDetailedMetricsAsync`, `ComputeKpiBreakdownsAsync` (zentrale Regeln, gleiche Ergebnisse).

### `PortfolioAnalysisReportCacheService`

- **Geänderte Konstante:** `CacheSchemaVersion = "8"`. Der Kommentar hält fest, dass die Version auch bei Berechnungsänderungen anzuheben ist.

### DTOs, UI und Registrierung

- `PortfolioAnalysisReportDto`: neue Eigenschaft `DataQuality` (`PortfolioDataQualityDto`).
- `PortfolioCashflowDto`: Umbenennung in `NetDividendsCurrentYear`, Dokumentation „net".
- `PortfolioCashflowCard.razor`: neues Feld. `PortfolioAnalysisReportPage.razor`: Einbindung des Hinweises; `@rendermode InteractiveServer` ist bereits gesetzt.
- `Pages.de.resx`, `Pages.en.resx` und neutrale `Pages.resx`: `PortfolioReport_Dividends`, `PortfolioReport_Explain_Dividends_Title` und `_Text` anpassen; neue Schlüssel `PortfolioReport_DataQuality_*` für Titel, Infozeile, Warnung, Spalten, Buchungsarten, sechs Inkonsistenzarten und die drei Erläuterungstexte. Die neutrale Datei ist der bewusste Fallback, enthält heute exakt dieselben 1520 Schlüssel und nennt die Dividenden sonst weiter „gross, before taxes"; sie erhält die englischen Texte.
- `app.PortfolioReport.css` / `theme.Dark.PortfolioReport.css`: Styles des Hinweises, Warnfarbe über `var(--warning, #b58900)` wie in `app.McpRights.css`, weil `--warning` außerhalb des Dark-Themes nicht definiert ist.
- `ServiceCollectionExtensions`: Registrierung des neuen Dienstes als Scoped.

`SecurityValuationHelper`, `PostingReversalService`, `StatementDraftService`, `SecurityService` und `PortfolioTileId` bleiben unverändert.

## Datenbankmigrationen

Keine. Es entstehen keine persistierten Felder; damit ist auch keine Backup-Erweiterung nötig. Die Cache-Version steht im vorhandenen Feld `ReportCacheEntry.Parameter`.

## Validierungsregeln

Keine neuen Benutzereingaben. Die Paarkriterien und Restarten stehen unter „Designentscheidungen" und „Programmabläufe".

## Konfigurationsänderungen

Keine. Bereinigung und Diagnose sind immer aktiv.

## Seiteneffekte und Risiken

- **Sichtbare Wertänderung:** Marktwert, investiertes Kapital, Renditen, Dividenden und Liquiditätsquote ändern sich nach dem Update bei Beständen mit Stornos. Die Dividenden-Kachel ändert sich bei jedem Bestand mit Steuerbuchungen. In die Release Notes aufnehmen.
- **API-Vertrag:** `GET /api/portfolio/analysis-report` liefert ein umbenanntes und ein neues Feld. Im Repository nutzt nur die Portfolio-Seite das Feld; externe Nutzer müssten anpassen. MCP-Tools sind nicht betroffen.
- **Steuern auf Verkäufe:** Bei Zuordnung über das Jahr mindern auch sie die Netto-Dividenden (bestätigte Festlegung, siehe „Designentscheidungen"). Das gilt heute schon für die Depotentwicklung.
- **Unvollständige Historie:** Fehlt der Kauf zu einem frühen Verkauf, kann die Nettomenge ≤ 0 sein, obwohl real Stücke vorhanden sind. Die Position verschwindet dann aus der Struktur und wird als Phantomposition gemeldet. Die Zeitreihe zeigt hier schon heute 0.
- **Einzelanalyse:** Der bisherige Filter entfernte markierte Buchungen einzeln und still. Für vollständige und für gegenseitig verknüpfte Paare bleiben die Zahlen gleich, auch für ersetzte vorläufige Buchungen. Neu ausgeschlossen werden unmarkierte Gegenstücke einseitiger Verknüpfungen, unverknüpfte Storno-Käufe samt zugeordnetem oder gekürztem Kauf sowie Gebühren und Steuern ohne Storno in entfallenen Gruppen. Bei solchen Beständen ändern sich die Zahlen.
- **Ersetzte vorläufige Buchungen:** Im Portfoliobericht zählt ein ersetzter vorläufiger Kauf heute doppelt: Das Original behält seine Menge und bildet ein Lot mit Kosten 0, und weil die Gegenbuchung keine Menge trägt, gleicht auch `SharesHeldOnDate` ihn nicht aus. Nach dem Update sinken Bestand und Marktwert in diesen Fällen sichtbar. In die Release Notes aufnehmen.
- **Gemeinsame Berechnungsschicht:** #740 wird unabhängig von #734 (offene Menge) und #735 (Aggregatposten) zuerst umgesetzt (bestätigt 2026-12-22); eine technische Abhängigkeit besteht nicht. Beide berühren benachbarten Code, Merge-Konflikte sind möglich. #734 sollte danach `SecurityReversalResolver` bzw. den Ladedienst wiederverwenden.
- **Dokumentation (Lifecycle-Schritt 12):** Unter `Docs/help/wertpapiermanagement/` beschreiben `business-rules.md`, `ablauf-technisch.md` und `api.md` Berechnung und DTO; `beschreibung.md` und `ablauf-anwender.md` beschreiben die Cashflow-Kachel und müssen den Hinweisbereich erklären.
- **Lizenzen:** Kein neues Paket.

### Bekannte Grenzen

Bleibt ein stornierter Kauf ganz oder teilweise wirksam oder entfällt statt seiner ein anderer, weichen auch Netto-Einzahlungen und externer Cashflow ab.

- **Storno-Kauf ohne passenden Kauf, solange der Kontrollbestand positiv bleibt:** Nur der Storno wird ausgeschlossen, der Bestand kann um dessen Menge zu hoch sein. Die Warnung weist darauf hin. Investiertes Kapital und Netto-Einzahlungen sind dann ebenfalls zu hoch, ebenso der realisierte Gewinn bei einem späteren Verkauf dieser Stücke. Real leere Bestände sind davon nicht betroffen: Fällt der Kontrollbestand durch spätere Verkäufe auf 0, greift Schritt 5. Auch eine Neubuchung am Tag des Stornos hält ihn positiv: +30, +30, dann −60 und +58 am selben Tag ergeben 118 Stück. Liegt die Neubuchung einen Tag später, sind es richtig 58.
- **Früherer Verkauf aus einem ausgeschlossenen Kauf:** Die Daten sind hier nicht widersprüchlich; es ist eine bewusst akzeptierte Folge der bestätigten Zuordnungsregel und der geforderten Äquivalenz „als hätte die stornierte Buchung nie existiert".
  - **Unverändert durch die zeitliche Ordnung:** Der zugeordnete Kauf liegt hier vor dem Storno und wird weiterhin in Schritt 4 gefunden. Alle Zahlen dieses Abschnitts wurden mit der neuen Regel nachgerechnet und bleiben gleich.
  - **Voraussetzung:** Aus dem Kauf, der dem Storno zugeordnet wird (Schritt 4), wurde vorher schon verkauft, und kein anderer aktiver Kauf deckt diesen Verkauf. Der Kauf entfällt ganz, dem Verkauf fehlen die Lots.
  - **Beispiel:** Kauf 60/−600, Verkauf 20/+240, danach am selben Tag unverknüpfter Storno −60/+600 und Neubuchung +58/−580. Über alle Buchungen beträgt der Bestand 60, 40 und 38.

    | Größe | Bericht | Tatsächlich |
    |---|---|---|
    | Bestand in der Struktur | 58 | 38 |
    | Investiertes Kapital | 580 | 380 |
    | Bestand in der Zeitreihe nach der Neubuchung | 38 | 38 |
    | Bestand in der Zeitreihe zwischen Verkauf und Neubuchung | 0 | 40 |
    | Realisierter Gewinn | 240 | 40 |

  - **Folge beim Restverkauf:** Werden danach die 38 Stück für 456 verkauft, ist der Bestand richtig 0, der Gewinn aber 316 statt 116. Zusätzlich erscheint eine Zeile `PhantomPosition`, weil 20 Stück der Neubuchung rechnerisch offen bleiben.
  - **Nicht betroffen:** Trägt die Neubuchung das ursprüngliche Kaufdatum, deckt sie den Verkauf; Bestand 38 und Gewinn 40 stimmen.
  - **Neu betroffen:** Gleicht der Stornobetrag nicht dem Original, sondern einer späteren, gleich großen Neubuchung, traf die frühere Regel die Neubuchung. Jetzt entfällt das Original, und die Grenze greift: Kauf 60/−650, Verkauf 20/+240, Storno −60/+600, Tage später Neubuchung +60/−600 ergeben in der Struktur 60 statt 40 Stück und einen Gewinn von 240. Das entspricht dem Verhalten bei verknüpften Stornos.
  - **Mehrere gleich große Käufe:** Kauf 60/−600, Verkauf 60, Käufe 60/−660 und 10/−110, Storno −60/+600. Der Betrag entscheidet für den ersten, schon verkauften Kauf; die Struktur zeigt 70 statt 10 Stück.
  - **Verknüpfte Stornos:** Der Ausschluss in den Schritten 1 und 2 wirkt genauso. Bei konsistenten Paaren erscheint dazu bewusst keine Warnung, denn das Ergebnis ist die geforderte Äquivalenz. In allen anderen Fällen weist `Explain_Excluded` auf die möglichen Abweichungen hin.
  - **Keine Kürzung wie in Schritt 5:** Bei einer Neubuchung mit ursprünglichem Kaufdatum könnte der Bestand dadurch je nach `Id`-Reihenfolge 58 statt richtig 38 betragen. Außerdem wäre es eine Änderung der bestätigten Regel.
- **Exakt gleich große Neubuchung am Stornotag:** „Am oder vor dem Stornodatum" schließt denselben Tag ein, denn verglichen wird nur der Kalendertag; die Reihenfolge innerhalb eines Tages ist aus den Buchungen nicht verlässlich ablesbar. +30/−300, +30/−300, dann −60/+600 und +60/−900 am selben Tag: Schritt 4 ordnet die Neubuchung zu, die beiden Fehlkäufe bleiben. Der Bestand (60) stimmt, das investierte Kapital beträgt 600 statt 900. Gibt es einen einzelnen Fehlkauf mit passendem Betrag, tritt das nicht auf.
- **Späterer Kauf bei weiter offener Stornomenge:** Bleibt der Bestand nach dem Storno durchgehend positiv, deckt Schritt 5 die Stornomenge nicht, und Schritt 6 ordnet einen exakt passenden späteren Kauf zu. Das kann ein unbeteiligter Kauf sein oder die **echte Neubuchung**, wenn daneben anderer Bestand dieses Wertpapiers liegt.
  - **Folge:** Der heutige Bestand stimmt. Zwischen Storno und späterem Kauf ist der Bestand um die Stornomenge zu hoch. Investiertes Kapital, Netto-Einzahlungen, externer Cashflow und realisierter Gewinn können abweichen. Gemessen an der Äquivalenz „als hätte es den Fehlkauf nie gegeben" beginnt die Abweichung schon mit dem Fehlkauf: Jahresendwerte, Einzahlungen und Renditen können von diesem Jahr bis zum Jahr des späteren Kaufs falsch sein.
  - **Beispiele**, jeweils ohne Verknüpfung und ohne Verkauf dazwischen:
    - Neubuchung neben anderem Bestand: +30/−300, +30/−300, +20/−200, −60/+600, Tage später Neubuchung +60/−900.
    - Unbeteiligter Kauf: +60/−600, −10/+100, später +10/−150.

    | Größe | Neubuchung: Bericht | Neubuchung: tatsächlich | Unbeteiligter Kauf: Bericht | Unbeteiligter Kauf: tatsächlich |
    |---|---|---|---|---|
    | Bestand heute | 80 | 80 | 60 | 60 |
    | Investiertes Kapital | 800 | 1.100 | 600 | 650 |
    | Bestand zwischen Storno und späterem Kauf | 80 | 20 | 60 | 50 |

  - **Verlauf über die Jahre:** die Neubuchungskette, verteilt auf drei Jahre. „Richtig" bedeutet: als hätte es die Fehlkäufe nie gegeben.

    | Jahr | Netto-Einzahlungen: Bericht | Netto-Einzahlungen: richtig | Bestand am Jahresende: Bericht | Bestand am Jahresende: richtig |
    |---|---|---|---|---|
    | Fehlkäufe (und der übrige Kauf +20/−200) | 800 | 200 | 80 | 20 |
    | Storno | 0 | 0 | 80 | 20 |
    | Neubuchung | 0 | 900 | 80 | 80 |

    Die Kachel „Netto-Einzahlungen (dieses Jahr)" zeigt im Jahr der Neubuchung also 0 statt 900. Beim unbeteiligten Kauf ist es entsprechend: Netto-Einzahlungen 600, 0 und 0 statt 500, 0 und 150.

  - **Einordnung:** Ohne Schritt 6 wäre der heutige Bestand zu hoch (140 bzw. 70 Stück). Das ist die bewusste Folge der Regel „erst wenn die Stornomenge noch offen ist".
- **Bestand in der Zwischenzeit bei nachträglicher Zuordnung (technisch erwartbarer Rest):**
  - **Voraussetzung:** Eine Stornomenge wird in Schritt 5 nur teilweise verrechnet und der Storno danach in Schritt 6 einem späteren Kauf zugeordnet. Bei widerspruchsfreien Daten trat das nur auf, wenn ein weiterer unverknüpfter Storno in Schritt 4 einen früheren Kauf ausgeschlossen hatte.
  - **Beispiel:** T1 +10/−100, T2 +20/−200, T3 −30/+300, T4 +30/−360, T5 −10/+100, alle Stornos unverknüpft. Der heutige Bestand (20) stimmt. Die Zeitreihe zeigt an T3 aber 20 statt 0 Stück, und das investierte Kapital beträgt 200 statt 240.
  - **Größenordnung:** In einer Simulation der Planprüfung mit 53.468 widerspruchsfreien Zufallsfolgen sank die Zahl der Folgen mit Phantomtagen von 786 auf 23. Mit der hier festgelegten Fassung sind es im selben Datensatz 13. In einer größeren Simulation (267.195 Folgen) sank sie von 3.974 auf 72. Alle 72 zeigen das beschriebene Muster, in 68 davon stimmt der heutige Bestand. Die Anteile gelten für Zufallsdaten. Ob es solche Ketten im Produktivbestand gibt, ist nicht geprüft; ein vollständiger Beweis, dass keine weitere Ursache möglich ist, liegt nicht vor.
- **Mehr Verkäufe und Stornos als Käufe:** Fällt der Kontrollbestand schon ohne die Ausschlüsse aus den Schritten 4 und 6 unter 0, sind die Daten in sich widersprüchlich. Spätere Käufe werden dann bis zur Höhe der noch offenen Stornomenge gekürzt, und einem späteren Verkauf können Lots fehlen; sein Erlös erhöht insoweit den realisierten Gewinn zu stark. Auch der Phantombestand aus dem vorigen Punkt ist hier möglich, schon mit einem einzigen Storno (+20, −60, danach +60: heute richtig 20, am Stornotag aber 20 statt 0). Der Storno steht in jedem Fall in der Warnung.
- **Kauf zwischen offenem Storno und Kürzung:** Schritt 5 kürzt den jüngsten Kauf, auch wenn dieser erst nach dem Storno gebucht wurde. Die zeitliche Ordnung aus Schritt 4 ändert daran nichts, weil hier kein Kauf exakt passt. Der Bestand stimmt, der Gewinn kann sich verschieben: +60/−600, −10/+100, +20/−400 und Verkauf von 70 für 1.400 ergeben 600 statt 500.
- **Verkäufe und Dividenden ohne Verknüpfung** bleiben wirksam (Scope-Ausschluss 9).
- **Verkauf ohne ausreichende Lots und späterer Kauf:** Die Nettomenge kann positiv, aber kleiner als die FIFO-Menge sein. Die Phantomprüfung greift dann nicht, und Struktur und Zeitreihe weichen voneinander ab. Fehlt der Kauf schon in den Ausgangsdaten, verlangt die Anforderung hier nichts; fehlt er wegen eines Stornos, gilt der Punkt „Früherer Verkauf aus einem ausgeschlossenen Kauf".
- **Verknüpfung über zwei Wertpapiere hinweg** gilt als `CounterpartMissing`. Keiner der beiden Storno-Erzeuger legt so etwas an.
- **Cache nach dem Ersetzen vorläufiger Buchungen:** `InvalidatePortfolioAnalysisReportCacheAfterBookingAsync` löscht den Berichtscache nur, wenn der echte Auszug Wertpapierposten erzeugt oder das Konto `SecurityProcessingEnabled` gesetzt hat. Vorläufige Wertpapierbuchungen setzen diese Kontoeinstellung bereits voraus; die Lücke entsteht also nur, wenn sie zwischen vorläufiger und echter Buchung abgeschaltet wird. „Aktualisieren" behebt den Zustand. Keine Änderung in diesem Issue.

Eine Querschnittsliste (`inventory/querschnitt.md`) existiert nicht.

## Umsetzungsreihenfolge

0. **Freigabe einholen**
   - Voraussetzungen: Alle Fachfragen und Scope-Ausschlüsse bestätigt und eingearbeitet (2026-12-22); Planprüfung und Planungscommit abgeschlossen.
   - Beschreibung: Ausdrückliche Implementierungsfreigabe des Anwenders dokumentieren. Ohne sie endet der Ablauf hier.
1. **Reproduzierenden Regressionstest schreiben**
   - Voraussetzungen: Keine; nutzt den heutigen Konstruktor.
   - Beschreibung: Testhilfe `SecurityReversalTestData` anlegen (nur vorhandene Domaintypen), dann den ersten Test aus „Neue Tests" schreiben und den Fehlschlag nachweisen.
2. **Verträge und Enum anlegen**
   - Voraussetzungen: Keine.
   - Beschreibung: `SecurityDataInconsistencyKind`, dann die drei Application-Records; `EnumCoverageTests` ergänzen.
3. **`SecurityReversalResolver` mit Tests**
   - Voraussetzungen: Schritt 2.
   - Beschreibung: Storno-Regel in der Reihenfolge des Abschnitts „Storno-Regel anwenden" umsetzen.
4. **`SecurityCashflowHelper` mit Tests**
   - Voraussetzungen: Keine; nutzt das vorhandene `SecurityTransaction`.
   - Beschreibung: Zentrale Regeln umsetzen, noch ohne Aufrufer.
5. **Phantomprüfung in `FifoCostBasisCalculator` mit Tests**
   - Voraussetzungen: Keine.
   - Beschreibung: `DiscardedLots` und `HasPhantomLots` ergänzen.
6. **Ladedienst mit Tests**
   - Voraussetzungen: Schritt 3.
   - Beschreibung: Interface, Implementierung und Registrierung.
7. **`ReturnAnalysisService` umstellen**
   - Voraussetzungen: Schritte 4 und 6.
   - Beschreibung: Laden delegieren, Regeln ersetzen, Testkonstruktoren anpassen.
8. **DTOs ändern und `PortfolioAnalysisReportService` umstellen**
   - Voraussetzungen: Schritte 4 bis 6.
   - Beschreibung: Diagnose-DTOs, Umbenennung samt Compile-Anpassung in `PortfolioCashflowCard`, Berechnung und Diagnose. Der Test aus Schritt 1 wird grün.
9. **Cache-Version anheben**
   - Voraussetzungen: Schritt 8, damit kein Eintrag mit neuer Version und alter Berechnung entsteht. Beide Schritte gehören in denselben Commit.
   - Beschreibung: Version `"8"` samt Test.
10. **UI umsetzen**
    - Voraussetzungen: Schritt 8.
    - Beschreibung: Ressourcen, `PortfolioDataQualityNotice`, Einbindung, Styles, Komponententests.
11. **Integrations- und E2E-Tests**
    - Voraussetzungen: Schritte 7 bis 10. Browser-Fixtures und `TestUserSeeder` sind vorhanden; `SecurityReversalSeedHelper` fehlt noch.
    - Beschreibung: Zuerst `SecurityReversalSeedHelper` anlegen und `PostingReversalPlaywrightTests` darauf umstellen, dann die Szenarien aus dem Abschnitt „Tests".
12. **Gesamtlauf**
    - Voraussetzungen: Alle vorherigen Schritte.
    - Beschreibung: Unit, Integration, E2E und `dotnet format --verify-no-changes`. Die fünf im Ausgangslauf abgebrochenen Playwright-Fälle mit `inventory/tests.md` vergleichen.

## Tests

**Äquivalenzstrategie:** Zwei Benutzer erhalten denselben Grundbestand. Benutzer A hat fehlerhafte Buchung, Storno und Neubuchung, Benutzer B nur die Neubuchung. Verglichen werden die vollständigen fachlichen Ergebnisse, nicht einzelne Kennzahlen; ausgenommen sind nur Zeitstempel, Ids und die Diagnose. Die Testnamen folgen dem Muster aus `AGENTS.md`, das der allgemeinen Skill-Vorgabe vorgeht.

**Keine Sollwerte für die Jahresrendite 2025:** Weder −9,78 % (ohne Orion-Korrekturkette) noch −11,68 % (mit ihr) dient als erwarteter Testwert, denn auch −9,78 % enthält noch zwei verzerrende Alt-Ketten vom Januar 2025. Die zuvor vertauschte Angabe ist in `requirement.md`, Abschnitt „Anforderungstyp", Punkt „Ergebnis", berichtigt.

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| **`GetPortfolioAnalysisReportAsync_ShouldEqualReportWithoutFaultyBuy_WhenBuyWasReversedAndRebooked`** (reproduzierender Regressionstest, muss zuerst fehlschlagen) | `PortfolioAnalysisReportServiceTests_Reversals` (`FinanceManager.Tests/Infrastructure/Portfolio/`) | Struktur, Performance, Cashflow und Depotentwicklung sind identisch zu „nur Neubuchung", inklusive Gebühr. |
| `SecurityReversalTestData` | `FinanceManager.Tests/TestHelpers/` | Erzeugt (a) verknüpfte Paare samt Gebühr/Steuer mit neuer `GroupId` wie der Storno-Service, (b) ersetzte vorläufige Buchungen wie `ReversePreliminaryPostingsAsync` (Original vorläufig, Betrag 0, Menge erhalten; Gegenbuchung Betrag 0, Menge `null`, eigene `GroupId` je Buchung), (c) gezielt defekte Varianten: einseitig in beide Richtungen, unverknüpft, abweichende Werte. |
| `GetPortfolioAnalysisReportAsync_ShouldConsumeOnlyActiveLots_WhenSellFollowsReversedBuy` | wie oben | Realisierter Gewinn und Restlots nach Verkauf. |
| `GetPortfolioAnalysisReportAsync_ShouldKeepHolding_WhenSellWasReversed` | wie oben | Ein stornierter Verkauf wird nicht erneut abgezogen, weder in FIFO noch in der Zeitreihe. |
| `GetPortfolioAnalysisReportAsync_ShouldIgnoreDividendAndTax_WhenDividendGroupWasReversed` | wie oben | Kachel und Depotentwicklung bleiben unverändert. |
| `GetPortfolioAnalysisReportAsync_ShouldMatchDepotDevelopmentNetDividends_WhenTaxWasBooked` | wie oben | Kachelwert = Zeile des laufenden Jahres, mit Steuer auf eine Dividende und Steuer auf einen Verkauf. |
| `GetPortfolioAnalysisReportAsync_ShouldIgnoreAccount_WhenOnlyReversedGroupsReferenceIt` | wie oben | Liquiditätsquote ohne Konto einer stornierten Fehlbuchung. |
| `GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenPairSignsMismatch` | wie oben | Xtrackers-Muster: aktive Menge 0, keine Position, Diagnosezeile. |
| `GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenOnlyReversalIsLinked` (T1) | wie oben | Storno mit `ReversalForPostingId`, Original ohne Markierung: keine Position, Zeitreihe 0, kein Cashflow, Zeile `CounterpartNotLinkedBack` mit 2 Buchungen. |
| `GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenOnlyOriginalIsMarked` (T1) | wie oben | Gegenrichtung: Original mit `ReversedByPostingId`, Gegenbuchung ohne Markierung. |
| `GetPortfolioAnalysisReportAsync_ShouldReportInconsistencyWithoutPosition_WhenNegativeBuyIsUnlinked` (T1) | wie oben | Kauf mit Gebühr und unverknüpfter negativer Kauf: keine Position, Gebühr ohne Beitrag zur Kostenbasis, Zeilen `UnlinkedReversal` und `GroupPartiallyReversed`. |
| `GetPortfolioAnalysisReportAsync_ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked` (T1, Theory: ein Fehlkauf; zwei Fehlkäufe mit gemeinsamer Neubuchung) | wie oben | Unverknüpfte Korrekturkette mit Neubuchung: nur das Lot der Neubuchung bleibt. Zweiter Fall: 30/300 und 30/300, unverknüpfter Storno −60/+600 im Vorjahr, Neubuchung 60/900 in diesem Jahr. Erwartet: investiertes Kapital 900, Depotentwicklung am Vorjahresende 0 Stück; `UnlinkedReversal` mit 3 Buchungen. |
| `GetPortfolioAnalysisReportAsync_ShouldShowNoPosition_WhenSellFollowsUnlinkedPartialReversal` | wie oben | Gegenbeispiel (a): Kauf 60 Stück/600 und unverknüpfter Storno −10/+100 im Vorjahr, heute Verkauf von 50 Stück zu 550. Erwartet: keine Position; Depotentwicklung Vorjahresende 50 Stück × Kurs, heute 0; realisierter Gewinn 50; genau eine Zeile `UnlinkedReversal` mit 2 Buchungen, Zeitraum Kauf bis Storno. |
| `GetPortfolioAnalysisReportAsync_ShouldHoldOnlyLaterBuy_WhenSellPrecedesUnlinkedReversal` | wie oben | Gegenbeispiel (b), jede Buchung in einem eigenen abgeschlossenen Jahr: Kauf 60/600, Kauf 10/120, Verkauf 20/240, unverknüpfter Storno −50/+520, Kauf 30/330. Erwartet: Struktur **und** Zeitreihe 30 Stück, investiertes Kapital 330, Bestand 0 am Ende des Storno-Jahres; Zeile `UnlinkedReversal` mit 3 Buchungen. |
| `GetPortfolioAnalysisReportAsync_ShouldCountBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced` (T2) | wie oben | Datenform der ersetzten vorläufigen Buchung plus echter Kauf: Bestand, Lots und Zeitreihe nur aus dem echten Kauf, ein eliminiertes Paar, keine Inkonsistenz. |
| `GetPortfolioAnalysisReportAsync_ShouldShowNoPositionAndNoWarning_WhenXtrackersChainIsConsistent` (T3) | wie oben | Käufe ab 2021, vollständiger Verkauf, zwei konsistent stornierte Käufe vom Januar 2025 (zusammen 60 Stück): Bestand exakt 0, keine Position, keine Inkonsistenz, zwei eliminierte Kaufpaare; realisierter Gewinn nur aus den aktiven Lots. |
| `GetPortfolioAnalysisReportAsync_ShouldReportPhantomPosition_WhenActiveQuantityIsZeroButLotsRemain` | wie oben | Verkauf 10 am Tag 1, Kauf 4 am Tag 2, Kauf 6 am Tag 3, ohne Storno: keine Position und kein investiertes Kapital; genau eine Zeile `PhantomPosition` mit Anzahl **2** und Zeitraum Tag 2 bis Tag 3 (der Verkauf zählt nicht); `NetFlow` der Depotentwicklung enthält alle drei Buchungen. |
| `GetPortfolioAnalysisReportAsync_ShouldYieldValidatedQuantity_WhenCorrectionChainExists` (Theory) | wie oben | STOXX-Muster 166,61152 + 1,77362 − 1,77362 + 1,51837 = **168,12989**; MSCI-EM-Muster 17,7235 storniert, 17,72358 neu, Ergebnis **61,30584**. |
| `Resolve_Should…_When…` für konsistente Paare: je Subtyp, abweichendes Datum (weiterhin Paar), manuell stornierte vorläufige Buchung (reguläres Kriterium) | `SecurityReversalResolverTests_ConsistentPairs` (`FinanceManager.Tests/Application/Securities/ReturnAnalysis/`) | Reguläres Paarkriterium ohne Datenbank. |
| `Resolve_ShouldEliminatePair_WhenPreliminaryPostingWasReplaced` (Theory: Kauf, Verkauf, Dividende, Gebühr, Steuer) und Gegenproben `Resolve_ShouldReportMismatch_WhenZeroAmountOriginalIsNotPreliminary`, `…_WhenPreliminaryOriginalHasNonZeroAmount` (T2) | `SecurityReversalResolverTests_PreliminaryReplacement` (ebenda) | Das Zusatzkriterium greift nur bei der Form aus `ReversePreliminaryPostingsAsync`. |
| `Resolve_Should…_When…` für Reste: fehlendes Gegenstück (beide Richtungen), einseitige Verknüpfung (beide Richtungen, auch Dividende, Gebühr und Verkauf), abweichende Menge, abweichender Betrag, abweichender Subtyp, zweiter Storno auf ein bereits eliminiertes Original | `SecurityReversalResolverTests_LinkedRemnants` (ebenda) | Beide Seiten sind ausgeschlossen, Art und Buchungsanzahl stimmen. |
| `Resolve_Should…_When…` für unverknüpfte Storno-Käufe: eindeutiger Treffer, Betrag entscheidet, nächstliegendes früheres Datum entscheidet, Original schon markiert (Neubuchung bleibt aktiv) | `SecurityReversalResolverTests_UnlinkedReversals` (ebenda) | Zuordnungsregel aus Schritt 4; alle Kandidaten liegen am oder vor dem Stornodatum. |
| `Resolve_ShouldKeepLaterExactBuy_WhenEarlierBuysCoverReversal` (Theory) | wie oben | Später exakt passender Kauf wird **nicht** herangezogen, mit echtem `FifoCostBasisCalculator`. (1) T1: +30/−300; T2: +30/−300; T3: −60/+600; T4: +60/−900 → aktiv nur T4, Kapital 900, `SharesHeldOnDate` an T3 0, 3 Buchungen im Rest. (2) T1: +60/−600; T2: −10/+100; T3: Verkauf 50/+550; T5: +10/−150 → Kapital 150, von T3 bis vor T5 0 Stück, 2 Buchungen. (3) Wie (2) mit Verkauf 10/+160 an T6 → Bestand 0, realisierter Gewinn 60. (4) T1: +10/−150; T2: −10/+100; T3: +10/−100 → aktiv nur T3, Kapital 100, an T2 0 Stück, 2 Buchungen. |
| `Resolve_ShouldMatchLaterExactBuy_WhenReversalStaysOpen` (Theory) | wie oben | Später exakt passender Kauf **wird** herangezogen (Schritt 6). (1) Drei Käufe an T1: +30/−300, +30/−300, +20/−200; T3: −60/+600; T9: +60/−900 → 80 Stück, Kapital **800**, `SharesHeldOnDate` von T3 bis vor T9 **80** (bekannte Grenze). (2) Kein früherer Kauf: T1: −60/+600; T2: +60/−600 und +20/−240 → 20 Stück, Kapital 240. (3) T1: +60/−600; T2: −10/+100; T5: +10/−150 → 60 Stück, Kapital **600**, `SharesHeldOnDate` von T2 bis vor T5 **60** (bekannte Grenze). Je 2 Buchungen im Rest. Die Fälle (1) und (3) halten die Grenze „Späterer Kauf bei weiter offener Stornomenge" fest. Der XML-Kommentar kennzeichnet ihre Werte als akzeptierte Abweichung und nennt die tatsächlichen: Fall (1) Kapital 1.100 und 20 Stück in der Zwischenzeit; Fall (3) Kapital 650 und 50 Stück in der Zwischenzeit. Er weist außerdem darauf hin, dass auch die Netto-Einzahlungen abweichen. |
| `Resolve_ShouldMatchEachReversalOnce_WhenSeveralReversalsStayOpen` | wie oben | Wiederholung von Schritt 5 und 6. T1: +50/−500; T2: −10/+100; T3: −20/+200; T4: +10/−120; T5: +20/−260. Erwartet: nur der erste Kauf aktiv, 50 Stück, Kapital **500**, `SharesHeldOnDate` an T2, T3 und T4 je **50**; 4 Buchungen im Rest, je Storno genau ein Kauf. Der Fall gehört zur Grenze „Späterer Kauf bei weiter offener Stornomenge". Der XML-Kommentar kennzeichnet die Werte als akzeptierte Abweichung und nennt die tatsächlichen: Kapital 580 sowie 40 Stück an T2, 20 an T3 und 30 an T4. Er weist außerdem darauf hin, dass auch die Netto-Einzahlungen abweichen. |
| `Resolve_ShouldKeepCurrentHolding_WhenPartlyOffsetReversalMatchesLaterBuy` | wie oben | Hält die Restgrenze „Bestand in der Zwischenzeit bei nachträglicher Zuordnung" fest. Buchungen wie im dortigen Beispiel. Erwartet: aktiv nur +20/−200, Bestand heute 20, `SharesHeldOnDate` an T3 **20**; 4 Buchungen im Rest. Ein XML-Kommentar nennt die akzeptierten Abweichungen: Bestand an T3 tatsächlich 0, investiertes Kapital 200 statt tatsächlich 240. |
| `Resolve_ShouldMatchSameDayBuy_WhenQuantityIsExact` | wie oben | Hält die Grenze „Exakt gleich große Neubuchung am Stornotag" fest: 60 Stück, Kapital **600**; XML-Kommentar nennt tatsächlich 900. |
| `Resolve_ShouldCoverEarlierSellByRebooking_WhenRebookingHasOriginalDate` | wie oben | Schritt 4 mit früherem Verkauf, mit echtem `FifoCostBasisCalculator`. T1: +60/−600 und +58/−580; T2: Verkauf 20/+240; T5: unverknüpfter Storno −60/+600. Erwartet: 38 Stück in `TotalSharesHeld` und `SharesHeldOnDate`, realisierter Gewinn 40, keine Oversell-Warnung; `UnlinkedReversal` mit 2 Buchungen. Werte unter der zeitlich geordneten Regel unverändert. |
| `Resolve_ShouldExcludeMatchedBuyCompletely_WhenSellPrecedesReversalAndRebooking` (Theory: ohne und mit Restverkauf) | wie oben | Hält die bekannte Grenze „Früherer Verkauf aus einem ausgeschlossenen Kauf" fest, mit echtem `FifoCostBasisCalculator`. T1: +60/−600; T2: Verkauf 20/+240; T5: unverknüpfter Storno −60/+600 und Neubuchung +58/−580. Erwartet: aktiv sind nur Verkauf und Neubuchung, `TotalSharesHeld` **58**, `SharesHeldOnDate` **38**, investiertes Kapital **580**, realisierter Gewinn **240**, Oversell-Warnung, `HasPhantomLots = false`; `UnlinkedReversal` mit 2 Buchungen. Mit Verkauf 38/+456 an T6: beide Bestände 0, Gewinn **316**, `HasPhantomLots = true`. Ein XML-Kommentar nennt die akzeptierte Abweichung (tatsächlich 38 Stück, Kapital 380, Gewinn 40 bzw. 116). Werte unter der zeitlich geordneten Regel unverändert. |
| `Resolve_ShouldTrimBuyToSoldQuantity_WhenLaterSellEmptiesControlBalance` | `SecurityReversalResolverTests_ControlBalance` (ebenda) | Gegenbeispiel (a): Kauf mit Menge 50 und Betrag −500 statt 60/−600, gleiche `Id` und `GroupId`; `SharesHeldOnDate` nach dem Verkauf 0; Rest umfasst Storno und gekürzten Kauf. |
| `Resolve_ShouldKeepSoldQuantityWithCost_WhenSellPrecedesUnlinkedReversal` | wie oben | Gegenbeispiel (b): erster Kauf auf 20/−200 gekürzt, zweiter ausgeschlossen, spätere 30 unverändert. Mit echtem `FifoCostBasisCalculator`: realisierter Gewinn **40** statt 240, keine Oversell-Warnung, offene Lots 30. |
| `Resolve_ShouldTrimRemainingBuy_WhenMatchedAndOpenReversalsAreMixed` | wie oben | Schritt 4 und 5 zusammen (Schritt 6 findet keinen Kauf; Werte unverändert), mit echtem `FifoCostBasisCalculator`, alle Stornos unverknüpft. T1: +60/−600; T2: +30/−300; T3: −60/+600; T4: −10/+100; T5: Verkauf 20/+260. Erwartet: erster Kauf ausgeschlossen, zweiter auf 20/−200 gekürzt, Bestand 0 in `TotalSharesHeld` und `SharesHeldOnDate`, realisierter Gewinn 60, keine Oversell-Warnung; `UnlinkedReversal` mit 4 Buchungen. |
| `Resolve_ShouldExcludeLaterBuys_WhenUnlinkedReversalPrecedesThem` | wie oben | −60, danach +30 und +30: keine aktive Buchung, 3 Buchungen im Rest. |
| `Resolve_ShouldKeepLaterBuy_WhenReversalQuantityIsUsedUp` | wie oben | +30, +30, −60, danach +20: nur +20 aktiv. |
| `Resolve_ShouldKeepBuyUntrimmed_WhenControlBalanceStaysPositive` (Theory) | wie oben | +60, −10 sowie +60, −10, Verkauf 30: Kauf unverändert, nur der Storno im Rest. Hält die Grenze „Storno-Kauf ohne passenden Kauf, solange der Kontrollbestand positiv bleibt" fest. Ein XML-Kommentar nennt die akzeptierte Abweichung: Bestand 60 statt tatsächlich 50, im zweiten Fall nach dem Verkauf 30 statt tatsächlich 20. |
| `Resolve_ShouldLeaveNoHolding_WhenControlBalanceIsNotPositive` (Theory mit festen Buchungsfolgen) | wie oben | Zusicherung aus Schritt 5 an jedem Tag mit Kontrollbestand ≤ 0: `SharesHeldOnDate` = 0 und `TotalSharesHeld` = 0. Folgen: (a), (b), zwei Stornos mit verschiedenen Daten, `CounterpartMissing`-Storno, Verkauf ohne ausreichende Käufe, nachträgliche Zuordnung aus Schritt 6. Der Kontrollbestand bezieht sich auf die nach den Schritten 4 und 6 verbleibende Folge. |
| `Resolve_ShouldKeepFeeInFull_WhenBuyIsTrimmed` | wie oben | Gebühr der Kaufgruppe bleibt aktiv und in voller Höhe; keine Meldung `GroupPartiallyReversed`. |
| `Resolve_Should…_When…` für Gruppen: Gebühr/Steuer ohne Storno, Gebühr bei unverknüpft storniertem Kauf, aktive Hauptbuchung bei stornierter Gebühr, eigenständige Gebühr bzw. Steuer in einer Gruppe ohne Hauptbuchung (bleibt aktiv, keine Meldung), `Guid.Empty` ohne Gruppenwirkung | `SecurityReversalResolverTests_GroupCompleteness` (ebenda) | Vollständigkeitsprüfung aus Schritt 7. |
| `NetTradeFlow_ShouldSubtractSales_WhenBuysAndSellsExist`, `ExternalCashflow_ShouldIncludeFees_WhenFeesExist`, `ExternalCashflow_ShouldIgnoreDividendsAndTaxes_WhenPresent`, `NetDividends_ShouldSubtractAllTaxes_WhenTaxSignsDiffer` | `SecurityCashflowHelperTests` (ebenda) | Vorzeichen, Gebührenbehandlung, Steuerabzug. |
| `Calculate_ShouldDiscardLots_WhenNetQuantityIsNotPositive`, `Calculate_ShouldKeepLots_WhenNetQuantityIsPositive` | `FifoCostBasisCalculatorTests_PhantomLots` (ebenda) | Phantomprüfung und Gegenprobe; `DiscardedLots` enthält je Kauf mit offener Restmenge ein Lot mit dessen Kaufdatum bzw. ist leer. |
| `LoadAsync_ShouldReturnOnlyOwnSecurities_WhenOtherUserHasPostings`, `LoadAsync_ShouldReturnSameResult_WhenLoadedForAllOrSingleSecurity` | `EffectiveSecurityTransactionServiceTests` (`FinanceManager.Tests/Infrastructure/Securities/ReturnAnalysis/`) | Benutzertrennung und gleiche Basis beider Pfade. |
| `GetReturnSummaryAsync_ShouldEqualAnalysisWithoutFaultyBuy_WhenBuyWasReversedAndRebooked` sowie entsprechend für Detailmetriken, Periodenrenditen, Cashflow-Zeitachse, Chart und KPI-Aufschlüsselung (`GetKpiBreakdownsAsync_…`) | `ReturnAnalysisServiceTests_Reversals` (ebenda) | Äquivalenz der Einzelanalyse mit echtem FIFO-Rechner. |
| `GetPeriodicReturnsAsync_ShouldKeepGrossAndNetDividends_WhenDividendGroupWasReversed` (T6) | `ReturnAnalysisServiceTests_Reversals` | Jahresdividenden brutto und netto (`BuildAnnualDividends`) enthalten nur die aktive Dividende. |
| `GetDetailedMetricsAsync_ShouldKeepDividendYield_WhenDividendGroupWasReversed` (T6) | `ReturnAnalysisServiceTests_Reversals` | `DividendYieldCurrentYear` (brutto) bleibt von der stornierten Dividende unberührt. |
| `GetReturnSummaryAsync_ShouldExcludeBothSides_WhenOnlyReversalIsLinked` (T1) | `ReturnAnalysisServiceTests_Reversals` | Die Einzelanalyse behandelt einseitige Stornos wie der Bericht. |
| `Analyses_ShouldAgreeOnHoldingsAndCashflows_WhenReversalsExist` (Theory: konsistente Kette, Gegenbeispiele (a) und (b)) | `SecurityAnalysisConsistencyTests` (ebenda) | Portfolio mit einem Wertpapier = Einzelanalyse bei Bestand, Kapital, realisiertem Gewinn, Netto-Dividenden. |
| `GetPortfolioReportAsync_ShouldRecalculate_WhenEntryHasPreviousCalculationVersion` | `PortfolioAnalysisReportCacheServiceTests` | Gültiger Eintrag der Version `"7"` wird verworfen, neuer trägt `"8"`. |
| `SecurityDataInconsistencyKind_Values` | `EnumCoverageTests` | Vollständige Memberliste. |
| `Render_ShouldShowNothing_WhenNoFindingsExist`, `Render_ShouldShowInfoOnly_WhenOnlyPairsWereEliminated`, `Render_ShouldShowWarningTable_WhenInconsistenciesExist`, `Render_ShouldLinkSecurityRelatively_WhenInconsistenciesExist` | `PortfolioDataQualityNoticeTests` (`FinanceManager.Tests/Web/Components/Pages/Portfolio/`) | Drei Zustände der Komponente und relativer Link. |
| `Render_ShouldShowExactPhantomText_WhenPhantomPositionIsOnlyFinding` (Theory: `de-DE`, `en-US`) | wie oben | Einziger Befund ist eine Phantomposition mit Anzahl 2: Warnung (nicht Infozeile), eine Tabellenzeile mit Anzahl und beiden Datumsgrenzen, `Explain_Phantom` im exakten Wortlaut. `Explain_Excluded` und `Explain_Unmatched` fehlen. Echter `PagesStringLocalizer` mit fester Kultur wie in `StatementDraftEntriesListStatusTextTests`. |
| `Render_ShouldShowOnlyMatchingExplanations_WhenKindsDiffer` (Theory) | wie oben | Nur `CounterpartMismatch`: allein `Explain_Excluded`, einschließlich des Satzes zu früheren Verkäufen. Nur `UnlinkedReversal`: zusätzlich `Explain_Unmatched` mit allen drei Sätzen. Mit `PhantomPosition` gemischt: alle passenden Texte und zwei Zeilen. |
| `AnalysisReport_ShouldExcludeBuy_WhenReversedThroughApi` | `PortfolioReversalReportTests` (`FinanceManager.Tests.Integration/Portfolio/`) | Buchen, Bericht abrufen (Cache gefüllt), über API stornieren, erneut abrufen: echter Storno-Service, Cache-Invalidierung und Bericht greifen zusammen. |
| `AnalysisReport_ShouldCountBuyOnce_WhenPreliminaryBuyWasReplacedByStatement` (T2) | `PortfolioReversalReportTests` | Echter Buchungsweg: vorläufigen Kauf buchen, Bericht abrufen, echten Auszug mit demselben Kauf buchen (Warnung zu vorläufigen Buchungen bestätigt), Bericht erneut abrufen. Bestand nur einmal, keine Inkonsistenz, Cache erneuert. Sichert zugleich, dass die Testdatenform aus `SecurityReversalTestData` der echten entspricht. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PortfolioAnalysisReportServiceTests`, `PortfolioAnalysisReportServiceTests_DepotDevelopment` | Neuer Konstruktorparameter; `GetPortfolioReport_WithDividends_CashflowCalculatedCorrectly` zusätzlich wegen der Umbenennung (Wert 42 bleibt, da ohne Steuer). |
| `ReturnAnalysisServiceTests` (drei Konstruktoraufrufe) | Neuer Konstruktorparameter; der vorhandene Storno-Test muss inhaltlich unverändert grün bleiben. |
| `PortfolioAnalysisReportControllerTests`, `PortfolioAnalysisReportCacheServiceTests`, `PortfolioAnalysisReportPageViewModelTests` | Neues DTO-Feld `DataQuality`. |

Die Dateien bleiben am heutigen Ort (Ausnahme E3); nur neue Klassen folgen der kanonischen Ablage. `StatementDraftBookingTests` bleibt unverändert, weil sich die Ersetzung vorläufiger Buchungen nicht ändert.

### E2E-Tests (primärer Funktionsnachweis)

Neue Klasse `PortfolioReversalReportPlaywrightTests` in `FinanceManager.Tests.E2E/Tests/Portfolio/`.

**Testdaten (T7):** `SeedDepotHistoryAsync` ist ungeeignet: Es legt weder Bankbuchung noch `GroupId` an, ein Storno über die Oberfläche würde mit `NoBankDraftSource` abgelehnt. Die passende Methode `SeedSecurityReversalGroupAsync` (Bank, Kauf, Gebühr und Steuer in einer Gruppe) existiert bereits, ist aber privat in `PostingReversalPlaywrightTests` und legt keinen Kurs an. Eine gleichnamige private Methode in `McpPostingReverseEndToEndTests` gehört zum Integrationsprojekt und bleibt dort. Deshalb entsteht `SecurityReversalSeedHelper` in `FinanceManager.Tests.E2E/Helpers/`, neben `TestUserSeeder`:

- `SeedSecurityReversalGroupAsync`: aus `PostingReversalPlaywrightTests` übernommen, mit **wählbarem Buchungsdatum** (Standard wie bisher 01.05.2025), optionalem Kurs und zusätzlicher Rückgabe der Wertpapier-Id. Der bestehende Test ruft sie künftig hier auf.
- Aufbauend darauf Methoden für Korrekturkette, Dividendengruppe mit Steuer, Verkauf, defektes Paar und vorläufigen Kauf, jeweils mit Datum als Parameter. E2E 4, 7 und 8 prüfen Kachelwerte des laufenden Jahres und übergeben deshalb ein Datum in diesem Jahr, das nicht in der Zukunft liegt.

| Priorität | Szenario | Testmethode | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Bericht öffnen, Kauf über die Oberfläche stornieren und bestätigen, Bericht erneut öffnen | `ReversedBuy_ShouldDisappearFromReport_WhenReversedInUi` | Stornierter Kauf ohne Wirkung | Einziger Nachweis der Kette Storno → Cache → Anzeige |
| Pflicht | Fehlerhafter Kauf, Storno, Neubuchung | `Report_ShouldShowOnlyRebookedPosition_WhenCorrectionChainExists` | Äquivalenz; Anzahl eliminierter Paare sichtbar | Anzeige der bereinigten Werte und Infozeile |
| Pflicht | Defektes Paar | `Report_ShouldShowWarningWithoutPosition_WhenReversalIsInconsistent` | Keine Phantomposition, sichtbare Meldung | Warnung, Link zur Wertpapierkarte; BoundingBox-Prüfung innerhalb des Containers auf Desktop und Mobilansicht |
| Pflicht | Aktive Dividende mit Steuer | `CashflowTile_ShouldShowNetDividends_WhenTaxWasBooked` | Netto-Wert und eindeutige Beschriftung | Beschriftung, Wert und Hilfetext in der Oberfläche |
| Pflicht | Einzelwertpapierseite mit Korrekturkette | `SecurityPerformance_ShouldMatchReportHolding_WhenCorrectionChainExists` | Konsistenz beider Ansichten | Vergleich zweier realer Seiten |
| Pflicht | Gültiger Cache-Eintrag der Version `"7"` | `Report_ShouldIgnoreStoredReport_WhenCalculatedByPreviousVersion` | Kein alter Berechnungsstand | Entspricht dem ersten Aufruf nach dem Update |
| Pflicht | Dividende mit Steuer ist storniert, zweite Dividende mit Steuer aktiv (T4) | `CashflowTile_ShouldIgnoreReversedDividend_WhenDividendGroupWasReversed` | Stornierte Dividenden und Steuern ohne Beitrag | Kachel und Zeile des laufenden Jahres in der Depotentwicklung zeigen denselben Wert |
| Pflicht | Fehlkauf, Storno, Neubuchung, danach Teilverkauf (T5) | `CashflowTile_ShouldShowRealizedGainOfActiveLots_WhenSellFollowsReversedBuy` | Verkäufe verbrauchen nur aktive Lots | Realisierter Gewinn steht sichtbar in der Kachel; Restbestand in der Struktur |
| Pflicht | Vorläufiger Kauf wird durch Buchen eines echten Auszugs ersetzt (T2) | `Report_ShouldShowBuyOnceWithoutWarning_WhenPreliminaryBuyWasReplaced` | Diagnose unterscheidet; kein Fehlalarm bei regulärem Vorgang | Alltäglicher Ablauf mit sichtbar falschem Bestand im heutigen Stand |

Die Nummern „E2E 1" bis „E2E 9" folgen der Reihenfolge dieser Tabelle. Einseitige und unverknüpfte Stornos (T1) erhalten keinen eigenen E2E-Test: Sie sind über die Oberfläche nicht erzeugbar, und die Anzeige (Warnung statt Position) ist dieselbe wie in E2E 3; die Berechnung sichern die Berichtstests. Das gilt auch für unverknüpfte Stornos mit Verkäufen (Gegenbeispiele (a) und (b)) oder späteren Käufen (Akzeptanzszenario 11) und für die reine Phantomposition: Sie nutzt denselben Anzeigeweg wie E2E 3, und ihren eigenen Text prüft der Komponententest wörtlich.

**Betroffene bestehende E2E-Tests:** Nur `PostingReversalPlaywrightTests`, weil die Seed-Methode in den Helper wandert; Szenarien und Assertions bleiben gleich. `PortfolioAnalysisReportE2ETests` prüft weder Dividendenbeschriftung noch Stornodaten und bleibt unverändert.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Fehlkauf korrigieren | Anwender storniert einen Kauf | Kauf mit falscher Stückzahl, Bericht im Cache | Stornieren und bestätigen, richtigen Kauf buchen, Bericht öffnen | Bestand, Kapital, Einzahlungen und Renditen wie ohne Fehlkauf; Infozeile nennt das eliminierte Paar | E2E 1 und 2, Regressionstest |
| 2 | Erster Aufruf nach dem Update | Anwender öffnet den Bericht | Gültiger Eintrag der Version `"7"` mit falschen Werten | Bericht öffnen; während der Neuberechnung steht die vorhandene Ladeanzeige | Korrigierte Werte ohne manuelles Aktualisieren | E2E 6, Cache-Test |
| 3 | Datenruine | Anwender öffnet den Bericht | Paar mit uneinheitlichen Vorzeichen, aktive Menge 0 | Bericht öffnen, Link in der Warnung folgen | Keine Position; Warnung mit Art, Anzahl und Zeitraum; Wertpapierkarte öffnet sich | E2E 3 |
| 4 | Stornierte Dividende | Anwender öffnet den Bericht | Dividende mit Steuer storniert, zweite Dividende aktiv | Bericht öffnen | Kachel zeigt nur die aktive Dividende abzüglich ihrer Steuer; gleicher Wert in der Depotentwicklung | E2E 7, Unit-Tests |
| 5 | Bestand ohne Befund oder ohne Wertpapiere | Anwender öffnet den Bericht | Weder Stornos noch Phantomposition | Bericht öffnen | Kein Hinweisbereich; Kacheln wie bisher | Komponententest, bestehende E2E-Tests |
| 6 | Abnahme mit Echtdaten | Anwender öffnet den Bericht nach dem Update | Produktivbestand | STOXX, MSCI EM, Xtrackers prüfen | 168,12989 und 61,30584 Stück; keine Xtrackers-Position; Warnung zu Xtrackers nur, falls Paare inkonsistent sind | Sichtprüfung durch den Anwender |
| 7 | Vorläufige Buchung wird ersetzt | Anwender bucht einen echten Auszug | Vorläufiger Kauf ist gebucht und steht als Position im Bericht | Auszug mit demselben Kauf buchen, Warnung zu vorläufigen Buchungen bestätigen, Bericht öffnen | Kauf erscheint genau einmal mit den echten Werten; Infozeile zählt ein eliminiertes Paar; keine Warnung | E2E 9, Integrationstest |
| 8 | Einseitig oder nicht verknüpfter Storno | Anwender öffnet den Bericht | Kauf und Storno ohne vollständige Verknüpfung, etwa aus Altdaten oder einem Backup-Import | Bericht öffnen | Keine Position; Warnung nennt Wertpapier, Art und Anzahl | Berichtstests (T1), Anzeige über E2E 3 |
| 9 | Verkauf nach korrigiertem Kauf | Anwender öffnet den Bericht | Fehlkauf storniert, neu gebucht, danach Teilverkauf im laufenden Jahr | Bericht öffnen | Realisierter Gewinn und Restbestand beruhen nur auf der Neubuchung | E2E 8, Unit-Test |
| 10 | Unverknüpfter Teilstorno, danach Verkauf des Rests | Anwender öffnet den Bericht | Altdaten: Kauf 60, unverknüpfter Storno −10, Verkauf 50 | Bericht öffnen | Keine Position, Depotwert heute 0; Gewinn nur aus den 50 verkauften Stücken; Warnung mit 2 Buchungen | Berichtstest und Resolver-Test zu Gegenbeispiel (a), Anzeige über E2E 3 |
| 11 | Unverknüpfter Sammelstorno mit späterer Neubuchung | Anwender öffnet den Bericht | Altdaten: zwei Käufe zu je 30 Stück, unverknüpfter Storno −60, Tage später Neubuchung +60 zu einem anderen Preis; kein weiterer Bestand dieses Wertpapiers (sonst gilt die bekannte Grenze „Späterer Kauf bei weiter offener Stornomenge") | Bericht öffnen | Nur die Neubuchung zählt für Bestand und investiertes Kapital; zwischen Storno und Neubuchung kein Bestand; Warnung mit 3 Buchungen | Berichtstest `…ShouldKeepOnlyRebookedLot_WhenReversalIsUnlinked` und Resolver-Test `Resolve_ShouldKeepLaterExactBuy_…`, Anzeige über E2E 3 |

## Offene Punkte

> **⛔ Punkt 1 ist eine Sperre, keine Fachfrage.** Er wird erst unmittelbar vor Beginn der Implementierung (erste Änderung an Produktivcode oder Tests, Lifecycle-Schritt 6) gesondert abgefragt, nicht vor Planprüfung oder Planungscommit. Er gilt erst als erledigt, wenn der Anwender die Implementierung ausdrücklich freigibt. Die Antworten vom 2026-12-22 zu Fachfragen und Scope-Ausschlüssen sind keine Freigabe, auch nicht die Antwort „wie empfohlen" zu den früheren Punkten 2 und 3.

| # | Offener Punkt | Empfohlener Vorschlag |
|---|---------------|----------------------|
| 1 | **Ausdrückliche Freigabe der Implementierung** (Beginn der Code- und Teständerungen). | Nach Planprüfung und Planungscommit gesondert abfragen: „Darf die Implementierung von Issue #740 jetzt beginnen?" Dabei kurz auf die Berichtigung hinweisen: Die Begründung der bestätigten Regel „Zuordnung unverknüpfter Storno-Käufe" sagte bisher, bei gleich großen Käufen stimme der Bestand in jedem Fall. Das trifft nicht zu, wenn aus dem zugeordneten Kauf schon verkauft wurde und kein anderer Kauf den Verkauf deckt. Dann können Bestand, investiertes Kapital und realisierter Gewinn zu hoch sein, auch bei nur einem passenden Kauf (Beispiel: 58 statt 38 Stück, Gewinn 240 statt 40; siehe „Bekannte Grenzen"). An dieser Folge ändert sich nichts. Zusätzlich gilt: Die Zuordnungsregel aus Schritt 4 ist jetzt auf Wunsch des Anwenders zeitlich geordnet (Käufe am oder vor dem Stornodatum zuerst), weil künftig eine eigene Erfassung für diese Stornoart erwogen wird. Auch damit bleibt eine Grenze: Storniert eine unverknüpfte Buchung mehrere Käufe oder nur einen Teil und liegt weiterer Bestand im Depot, kann statt der Fehlkäufe die Neubuchung entfallen. Der heutige Bestand stimmt dann, Kapital, Einzahlungen und frühere Jahre aber nicht (siehe „Bekannte Grenzen", „Späterer Kauf bei weiter offener Stornomenge"). |

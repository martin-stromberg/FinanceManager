# Anforderungsübersetzung: Meta-Projekt #745 — Roadmap Berechnungs- und Aggregationsarchitektur

## 1. Ziel

### Anforderungstyp

`Projekt / Meta-Koordination` mit mehreren gebündelten `Fehlerberichten` und `Feature-Wünschen`. Das Meta-Projekt implementiert die Einzelthemen nicht selbst, sondern steuert ihre verbindliche, abhängigkeits- und releasegerechte Abarbeitung.

### Fachliche Zusammenfassung

Die Buchhaltung ist durch eine neunmonatige, centgenaue Bankabstimmung als im Kern korrekt belegt. Die davon abgeleitete Berechnungs-, Analyse- und Verifikationsschicht ist dagegen fehlerhaft: Ein Kontosaldo wich durch veraltete abgeleitete Daten um **5.742,92 EUR** ab, die storno-blinde Wertpapieranalyse erzeugte eine halluzinierte Xtrackers-Position von **9.129,60 EUR**, Fremdwährungswerte wurden ohne Umrechnung wie EUR summiert, und maschinelle Prüfung war nur unzureichend möglich.

Ziel des Meta-Projekts ist die koordinierte Abarbeitung der acht aktiven Einzelissues #734, #735, #737, #738, #739, #740, #741 und #742. #736 ist ein bereits geschlossenes Duplikat von #734 und gehört nicht zum aktiven Scope. #740 ist fachlich erledigt und darf nicht erneut implementiert werden; seine Ergebnisse sind jedoch verbindliche Grundlage für abhängige Arbeiten. #738 ist bewusst zurückgestellt und nicht implementierungsfreigegeben.

### Fachlicher Scope

- **Verarbeitungseinheit:** Jedes Einzelissue ist eine eigenständig plan-, implementier- und abnehmbare fachliche Korrektur bzw. Erweiterung. Das Meta-Projekt betrachtet zusätzlich die phasenweise Gesamtwirkung dieser Einzelissues auf die Berechnungs- und Verifikationsschicht.
- **Auslösende Ereignisse:** Aufnahme eines freigegebenen Einzelissues in die Projektplanung, Abschluss eines Einzelissues mit PR gegen `staging`, Erreichen einer Phasengrenze, Phase-1-Verifikation gegen die Referenzrechnung und die abschließende Pre-Release-Integration.
- **Erwartete Wirkung:** UI, öffentliche API und MCP liefern für Salden, Wertpapierbestände, Depotanalyse und Abstimmungsdaten konsistente, nachvollziehbare und maschinell prüfbare Ergebnisse. Die Phase-1-Korrekturen sind gegen eine unabhängige Referenzrechnung verifiziert. Alle fachlich freigegebenen Umsetzungsumfänge sind über PRs gegen `staging` in das Pre-Release eingeflossen.
- **Umgang mit fehlenden Objekten:** Fehlende verbindliche Definitionen — insbesondere das gemeinsame Filterprinzip, Backup-Regeln je Phase und die Bereitstellung lokaler Referenzdateien — sind vor bzw. während der betroffenen Umsetzung explizit zu klären. Sie dürfen nicht improvisiert werden.
- **Scope-Ausschlüsse:** Keine erneute Implementierung von #740, keine Implementierung von #738 ohne spätere gesonderte Freigabe, keine Aufnahme des externen Roadmap-Dokuments ins Repository, keine Main-Promotion als Projektaufgabe.

## 2. Fachliche Anforderungen

### 2.1 Übergreifende, projektverbindliche Anforderungen

1. **Einzelissues bleiben fachlich maßgeblich.** Das Meta-Issue ersetzt weder deren fachliche und technische Detailanforderungen noch die darin dokumentierten Produktentscheidungen.
2. **Empfehlungen sind nur nach Bestätigung verbindlich.** In den Einzelissues als Empfehlung markierte Produktentscheidungen mussten vom Anwender bestätigt werden. Für #735, #737, #739, #741 und #742 ist die Bestätigung der eingearbeiteten Entscheidungen ausdrücklich dokumentiert; für #738 sind die Entscheidungen eingearbeitet, aber die Implementierung ausdrücklich nicht freigegeben. Bei #734 ist dagegen nicht eindeutig, ob die allgemeine Implementierungsfreigabe zugleich die zuvor ausdrücklich verlangte finale Bestätigung der Altbestandsregeln und Scope-Trennung ersetzt; dies ist in Abschnitt 8.2 als Klärungsbedarf geführt.
3. **Gemeinsames Filterprinzip verbindlich klären.** Das in #734 und #740 benannte gemeinsame Lade-/Filterprinzip für wirksame Wertpapiertransaktionen muss verbindlich definiert, dokumentiert und in den betroffenen Einzelissues referenziert werden. #734 darf keinen separaten Ad-hoc-Filter einführen.
   - Belegte Mindestsemantik auf Wertpapierseite: Ein vollständig storniertes Buchungspaar muss sich in der wirksamen Position netto zu `0` auswirken, und Storno-Mengen dürfen nicht betragsmäßig positiv gewertet werden. Der mit #740 etablierte Resolver eliminiert vollständig konsistente Paare bereits vor den dortigen Berechnungen. Die verbindliche kanonische Behandlung bidirektional verlinkter Paare mit Vorzeichenanomalien sowie unvollständiger/widersprüchlicher Reste ist dagegen noch nicht eindeutig bestätigt und Teil der zu klärenden Referenzdefinition.
   - Abzugrenzen ist die davon unterschiedliche Geldseiten-Entscheidung aus #735: Für Salden und Aggregate gilt die Rohsumme inklusive invertierter Storno-Vorzeichen als kanonische Wahrheit, nicht die Paar-Eliminierung.
   - Ebenfalls abzugrenzen ist die Abstimmungssicht aus #739: Dort sind `excludeReversalPairs`, `includeAll` und `netted` als clientseitig wählbare Modi definiert; bei vollständigen Paaren sind `excludeReversalPairs` und `netted` numerisch identisch.
4. **Keine neue Parallelimplementierung der Berechnungslogik.** Bereits mit #740 etablierte gemeinsame Lade-, Filter- oder Aufbereitungswege sind zu verwenden oder bewusst zu erweitern. Abweichungen müssen in der jeweiligen Planung begründet werden.
5. **Verifikationsfähigkeit ist Teil des fachlichen Ergebnisses.** Die Berechnungskorrekturen müssen durch Referenzwerte, maschinelle Verträge oder kontrollierte manuelle Anwenderprüfung abgesichert werden. Ein reiner Codefix ohne nachvollziehbare fachliche Gegenprobe genügt für die kritischen Berechnungsthemen nicht.
6. **Keine stille Korrektur finanzrelevanter Daten.** Reconciliation-Korrekturen, Dateninkonsistenzen, Ersatzkurse und unvollständige Storno-Paare müssen jeweils gemäß den Einzelissue-Vorgaben sichtbar, protokollierbar oder diagnostizierbar sein.

### 2.2 Scope-Matrix der Einzelissues

| Issue | Fachliches Thema | Freigabeumfang | Projektstatus / zulässige Bearbeitung |
|---|---|---|---|
| #735 | Aggregatposten und `Account.CurrentBalance` buchungsbegleitend konsistent aktualisieren | Vollständig freigegeben | Unabhängig und sofort parallel startbar; kritischster Einzelbefund |
| #734 | Korrekte `openQuantity` bei stornierten Wertpapierbuchungen | Implementierung vollständig freigegeben; Detailbestätigung der Altbestandsregeln siehe Abschnitt 8.2 | Fachlich seit #740 entblockt; muss das gemeinsame Filterprinzip verwenden |
| #741 | FX-Umrechnung der Depotanalyse | Vollständig freigegeben | Fachlich seit #740 entblockt |
| #737 | Entwurfsfelder in Kontoauszug-Entwürfen direkt über MCP editieren | Vollständig freigegeben | Völlig unabhängig; kann vorgezogen oder parallel bearbeitet werden |
| #739 | MCP-Aggregations-Endpunkt für Buchungssummen und optionalen Saldenverlauf | Vollständig freigegeben | Grundsätzlich unabhängig und jederzeit parallel; Nutzung vorberechneter Pfade ist von der #735-Konsistenzlage abhängig |
| #742 | Depot-Analysebericht im MCP exponieren | Nur Vertragsdesign und Serialisierung freigegeben; Aktivierung/Veröffentlichung erst nach #741 | Vorbereitung darf parallel laufen; produktive Aktivierung bleibt bis Erledigung von #741 geblockt |
| #740 | Storno-Blindheit der Wertpapier-Analysekette | Bereits fachlich erledigt | Nicht erneut implementieren; Ergebnisse und Wechselwirkungen für #734, #741 und #742 berücksichtigen |
| #738 | Bargeldlose Kapitalmaßnahmen mit Einstandskostenübertrag | **Nicht freigegeben** | Bewusst zurückgestellt; nur verfolgen/planen, keine Implementierung |

### 2.3 Anforderungen aus #735 — Aggregatposten und Kontosaldo

1. Jede fachlich wirksame Buchungsmutation — Buchung, Storno, Neubuchung, Massenstorno und Ersetzung vorläufiger Buchungen — muss Postings, `Account.CurrentBalance` und alle abgeleiteten Aggregate in derselben Datenbanktransaktion konsistent fortschreiben.
2. `Account.CurrentBalance` ist der aktuelle Saldo ohne zeitliche Filterung nach Banking-Konvention. Stichtagsbezogene Salden gehören in die Abstimmungs-/Reportschicht, insbesondere #739.
3. Für die Geldseite ist die Rohsumme inklusive invertierter Storno-Vorzeichen die kanonische Wahrheit. Diese Entscheidung weicht bewusst von der ursprünglichen Empfehlung der Paar-Eliminierung ab. Die Mengen-/FIFO-Paarsemantik der Wertpapierseite bleibt davon unberührt.
4. Ein manueller Rebuild darf niemals Voraussetzung für einen korrekten Saldo sein. Rebuilds sind höchstens Diagnose- oder Reparaturwerkzeuge.
5. Ein Integritätsmonitor soll Rohpostings, Aggregate und `Account.CurrentBalance` vergleichen und Divergenzen aktiv melden. Er ist Frühwarn- und Regressionsschutz, nicht Konsistenzmechanismus.
6. Beim Deployment ist ein einmaliger Reconciliationslauf erforderlich. Er muss pro Konto alten Wert, neuen Wert und Differenz persistent protokollieren und den Anwender nach Abschluss nachvollziehbar benachrichtigen. Der Anwendungsstart darf dadurch nicht blockiert werden.
7. Reproduktions- und Regressionstestfälle umfassen mindestens die Massen-Rückabwicklung von 82 Buchungen am 29.05.2026, normale Storno-/Neubuchungsketten, Ersetzung vorläufiger Buchungen, erzwungene Abbrüche zwischen Speicherschritten und Konsistenz zwischen UI-Bankkontenübersicht, UI-Kontodetail und MCP.
8. #735 ist unabhängig von der Wertpapierseite startbar, soll aber wegen des gemeinsamen Architekturmusters divergenter Berechnungspfade mit #734 und #739 abgestimmt werden.

### 2.4 Anforderungen aus #734 — `openQuantity` im MCP und Wertpapier-Service

1. `SecurityService.OpenQuantity` muss so korrigiert werden, dass vollständige Storno-Paare keinen Positionsbeitrag liefern und negative Storno-Mengen nicht betragsmäßig als positive Kaufmengen gewertet werden.
2. Die Umsetzung muss das aus #740 etablierte gemeinsame Lade-/Filterprinzip verwenden oder dieses fachlich konsistent erweitern. Ein separater Ad-hoc-Filter ist nicht zulässig.
3. Aktuelle Position (`openQuantity`) und stichtagsbezogene Positionsberechnungen müssen dieselbe Transaktionsauswahl- und Storno-Semantik teilen.
4. Für Altbestände dokumentiert #734 eine vom Anwender empfohlene, aber noch nicht eindeutig final bestätigte Zielrichtung: Vollständig bidirektional verlinkte Paare sollen als Ganzes eliminiert werden, auch bei Vorzeichenanomalien innerhalb des Paars. Unvollständige oder widersprüchliche Konstellationen sollen nicht still geraten, sondern als Dateninkonsistenz gekennzeichnet und bis zur Klärung wie aktive Buchungen behandelt werden. Weil diese Zielrichtung zudem mit der bereits etablierten #740-Resolver-Semantik abgeglichen werden muss, ist die verbindliche kanonische Behandlung ausdrücklich Teil der noch zu erstellenden und ggf. erneut zu bestätigenden Filterprinzip-Definition und darf nicht improvisiert werden.
5. Historisch inkonsistente Verkaufsvorzeichen sind als eigene Kompatibilitätsregel zu dokumentieren und dürfen nicht mit der Elimination vollständiger Storno-Paare vermischt werden.
6. UI, öffentliche API und MCP müssen für dieselbe aktuelle Position denselben Wert liefern. Abhängige Verbraucher wie Archivierungsprüfung, `statistics`, Marktwerte, `valueEur`, Positionsfilter `openQuantity != 0` und UI-Bestandsanzeigen sind gegenzuprüfen.
7. Verbindliche Referenzwerte: STOXX `openQuantity = 168,12989`, MSCI EM `openQuantity = 61,30584`; die Gegenprobe ohne Storno bleibt `107,86266`.
8. MCP- und Fachdokumentation zu negativem `openQuantity` ist nach der finalen Semantik zu aktualisieren.

### 2.5 Ergebnis und Wechselwirkungen von #740 — Storno-Semantik der Wertpapier-Analysekette

1. #740 ist laut Anwender fachlich erledigt. Der noch offene GitHub-Zustand ist im Rahmen des beschriebenen Staging-/Main-Prozesses nicht automatisch als fachliche Unerledigtheit zu interpretieren.
2. Das Issue darf nicht erneut implementiert werden. Bereits erzielte Ergebnisse sind als Bestand zu verwenden und bei abhängigen Arbeiten zu respektieren.
3. Belegte Ergebnisse aus der bereits in `staging` gemergten Umsetzung sind eine zentrale Storno-Elimination vor FIFO-/Bestands-/Cashflow-/Dividenden-/Renditeberechnung, ein gemeinsamer Ladedienst mit `SecurityReversalResolver`/`IEffectiveSecurityTransactionService`, Netto-Dividenden in der Dividenden-Cashflow-Kachel, eine kompakte Datenqualitäts-/Storno-Diagnose sowie eine erhöhte Cache-Schemaversion gegen veraltete Berichtscaches.
4. Für #734 ist insbesondere der gemeinsame Transaktionslader bzw. dessen Semantik relevant. Für #741 ist relevant, dass erst die korrigierten Bestände und Cashflows anschließend währungsrichtig bewertet werden. Für #742 ist relevant, dass der später exponierte Bericht die Datenqualitätsdiagnose und die korrigierte Storno-Semantik nicht verwässert.

### 2.6 Anforderungen aus #741 — FX-Umrechnung der Depotanalyse

1. Alle positionsübergreifend aggregierten Berichtswerte werden in der einheitlichen Berichtswährung EUR ausgewiesen. Es darf an keiner Stelle mehr still 1:1 über Währungen hinweg summiert werden.
2. Die vorhandene FX-Infrastruktur (`CurrencyExchangeRate`, `IFxRateService`/`FxRateService`, `FrankfurterFxRateProvider`) ist wiederzuverwenden. Es werden keine parallele Kursquelle, kein paralleler Cache und keine abweichende Kurskonvention eingeführt.
3. `RatePerEur` bedeutet Fremdwährungseinheiten je 1 EUR; die Umrechnung nach EUR erfolgt durch Division. EUR hat Faktor 1.
4. Positionssnapshots müssen Währung, verwendeten Wertpapierkurs und Kursdatum enthalten. FX-Kurse sind während einer Berichtsberechnung je Währung/Datum zwischenzupuffern.
5. Aktuelle und historische Marktwerte sind positionsweise vor jeder Aggregation in EUR umzurechnen — einschließlich Struktur, Top-Positionen, Allokationen, Performance, Cashflow-Gegenüberstellung und Depotentwicklung.
6. `Posting.Amount` ist bei Wertpapierbuchungen empirisch bestätigt der EUR-Abrechnungs-/Kontobetrag. Einzahlungen, Verkaufserlöse, Dividenden, Gebühren, Steuern und FIFO-Cost-Basis werden nicht erneut umgerechnet.
7. Der aktuelle Wert ist eine Schätzung zum Berichtstag: letzter bekannter Wertpapierkurs, bewertet mit dem FX-Kurs am Berichtstag oder dem letzten verfügbaren FX-Kurs davor. Das Wertpapierkursdatum ist je Position sichtbar zu machen. Historische Stichtage verwenden analog den jeweiligen FX-Stichtag.
8. Fehlende tagesgenaue FX-Kurse werden durch ältere Ersatzkurse ersetzt, aber mit Kursdatum, Quelle und Alter/Staleness sichtbar gekennzeichnet. Ein stiller 1:1-Fallback und stilles Auslassen sind verboten. Existiert überhaupt kein Kurs, wird die Position aus EUR-Summen ausgenommen und der Bericht als unvollständig markiert.
9. Die Ergebnisqualität ist positions- oder mindestens berichtsweise im DTO/UI auszuweisen.
10. Für nicht providerseitig abrufbare Währungen ist eine manuelle Kurseingabe als Leitplanke vorzusehen. Manuelle Kurse dürfen den globalen Referenzdatenpool nicht ungewollt verfälschen oder benutzerübergreifend ungeprüft überschreiben. Persistenz und Backup/Restore folgen den Projektregeln.
11. Die getrennte Ausweisung von FX- und Kurseffekt ist kein Teil dieses Bugfixes, sondern ein Folgeissue nach Abschluss von #741.

### 2.7 Anforderungen aus #739 — Abstimmungs-Aggregations-Endpunkt

1. Es ist ein eigenständiger, abstimmungsorientierter MCP-Vertrag für serverseitig aggregierte Bankpostings erforderlich. Er darf nicht von der Report- oder Favoriten-Schicht als fachlicher Wahrheitsquelle abhängen.
2. Der Vertrag soll ein Konto gegen eine externe Bankwahrheit mit wenigen kompakten, vollständigkeits- und berechtigungssicheren Aufrufen abstimmen können, ohne vollständige Posting-Objekte oder untrusted Buchungstexte zu übertragen.
3. Platzhalterhaft skizzierter Vertrag: `fm_postings_aggregate(accountId, from, to, interval, reversalMode = excludeReversalPairs, dateKind = booking)`. Endgültige Tool- und Feldnamen sind im MCP-Toolkatalog festzulegen.
4. Verbindliche Semantik:
   - `accountId` ist verbindlich, benutzer- und datensatzscharf.
   - `from` und `to` sind inklusive Kalendertage in Benutzerzeitzone.
   - `dateKind` ist wählbar; Default ist `BookingDate`, optional `ValutaDate`.
   - `interval` unterstützt verbindlich `month` und `year`; `day` ist optional.
   - Jede Kalenderperiode im Zeitraum wird ausgegeben, leere Perioden mit `count = 0` und `sumAmount = 0`.
   - Je Periode sind mindestens `periodStart`, `count`, `sumAmount`, `preliminaryCount` und `preliminarySum` vorzusehen; finale Feldnamen folgen dem Vertrag.
   - Vorläufige Buchungen werden einbezogen und separat ausgewiesen.
   - Ersetzte vorläufige Buchungen folgen der Storno-Paar-Logik.
   - Der Parameter `kind` wird im initialen Vertrag weggelassen.
5. Alle drei Stornomodi gehören in den initialen Vertrag:
   - `excludeReversalPairs` als Default entfernt vollständige Storno-Paare einschließlich beider Seiten, auch wenn Original und Storno in unterschiedliche Perioden fallen.
   - `includeAll` liefert alle Buchungen ungefiltert.
   - `netted` bildet die Rohsumme inklusive invertierter Storno-Vorzeichen.
   - Unvollständige oder widersprüchliche Paare dürfen nicht geraten werden; die Antwort soll einen Warnhinweis wie `incompleteReversalsDetected` enthalten.
6. Ein optionaler Saldenverlauf darf zusätzlich oder in einem zweiten Schritt implementiert werden. Er ist die reine Posting-Summe ab Datenbeginn; Anfangsbestände werden ausschließlich als Buchungen abgebildet, ein neues `openingBalance`-Feld im Kontomodell wird nicht eingeführt. Zukünftige Buchungen sind bei einem Endsaldo „heute“ auszunehmen oder separat auszuweisen.
7. Scopes: Buchungsaggregation benötigt `(Buchungen, Lesen)`; Saldenverlauf benötigt zusätzlich `(Konten, Lesen)`. `(Reports, Lesen)` ist nicht erforderlich. Aggregationen und Metadaten dürfen keine Beträge, Zählwerte oder Existenzinformationen aus Datensätzen offenbaren, die der Zugang nicht lesen darf.
8. Solange #735 nicht gelöst bzw. die Konsistenz der vorberechneten Pfade nicht nachgewiesen ist, darf die Bankabstimmung nicht ungeprüft auf `PostingAggregate` oder `Account.CurrentBalance` beruhen. Bevorzugt ist serverseitige Aggregation wirksamer Rohpostings oder ein anderer nachweislich konsistenter Pfad.
9. `fm_postings_query` muss unabhängig davon `totalCount` und `hasMore` liefern. Die Metadaten müssen die effektive Ergebnismenge nach allen fachlichen und Record-Level-Filtern beschreiben; falls dafür die Filterung vor dem Paging korrigiert werden muss, ist dies Teil des Umfangs.

### 2.8 Anforderungen aus #742 — Portfolio-Report im MCP

1. Der Depot-Analysebericht soll als read-only MCP-Tool exponiert werden. Der Arbeitstitel `fm_portfolio_analysis_report` ist nicht verbindlich.
2. Der Handler muss denselben Application-/Cache-Pfad wie `GET /api/portfolio/analysis-report` verwenden, insbesondere keine eigene FIFO-, Rendite-, Cashflow- oder Depotentwicklungsberechnung implementieren.
3. Der parameterlose Aufruf liefert den vollständigen implementierten Bericht. Ein optionaler `sections`-Parameter darf die Antwort auf dokumentierte logische Bereiche einschränken.
4. Das unbefüllte `Risk`-Objekt wird nicht exponiert. Die FIFO-Lot-Aufschlüsselung einschließlich `InvestedCapitalBreakdown` wird vollständig und ohne Pagination ausgegeben.
5. Die JSON-Projektion folgt MCP-Regeln: Frei steuerbare oder aus Stammdaten stammende Texte stehen unter `untrusted_data`; numerische Werte, IDs, Datumsangaben und Systemmetadaten sind strukturierte Felder.
6. Nach #741 muss der Vertrag maschinell rückrechenbare FX-Metadaten enthalten: je Position mindestens `priceCurrency`, `priceAsOf`, `fxRate`, `fxAsOf`, `fxStale`, `valueEur` und den nativen Wert; berichtsweise mindestens `reportingCurrency: "EUR"` und den Bewertungsstichtag.
7. `forceRefresh` wird als optionaler boolescher Parameter angeboten. Default ist `false` und damit der vorhandene Cache. Bei `true` wird über denselben gemeinsamen Pfad neu berechnet, ohne Fachdaten zu verändern. Kosten und gelieferter Berechnungsstand sind sichtbar zu dokumentieren.
8. Es entsteht keine MCP-spezifische abweichende Cachelogik.
9. Das Tool erfordert ausschließlich `(Reports, Lesen)`. Kontexte ohne vollständige Sicht auf die dem Bericht zugrunde liegenden Daten erhalten fail-closed einen eindeutigen klassifizierten Fehler; ein Teilbericht oder unvollständige Summen sind ausgeschlossen.
10. Leere Depots, fehlende Kurse und nicht berechenbare Renditen folgen den dokumentierten `null`- bzw. Leersemantiken des gemeinsamen Berechnungspfads.
11. Der freigegebene Anfangsumfang umfasst nur Vertragsdesign und Serialisierungsimplementierung. Aktivierung oder Veröffentlichung des Endpunkts ist bis zur Erledigung von #741 blockiert.

### 2.9 Anforderungen aus #737 — Entwurfsfelder direkt editierbar

1. `updateEntry` des vorhandenen MCP-Werkzeugs `fm_statement_draft_edit` soll sämtliche Zuordnungsfelder eines Kontoauszug-Entwurfseintrags direkt überschreiben können.
2. Zum vollen Feldumfang gehören `contactId`, `securityId`, `securityTransactionType`, `securityQuantity`, `securityFeeAmount`, `securityTaxAmount`, `savingsPlanId`, `archiveSavingsPlanOnBooking`, `isCostNeutral` und `splitDraftId`.
3. Verbindliche Patch-Semantik: nicht übergebene Felder bleiben unverändert; explizit auf `null` gesetzte Felder werden geleert bzw. entfernt.
4. Die vorhandenen fachlichen Validierungen von `SaveEntryAllAsync` bleiben maßgeblich, einschließlich der Regeln für Wertpapierzuordnung, Kontakt und Sparplan.
5. Das alleinige Änderungs-Recht für Kontoauszugsentwürfe reicht für diese Zuordnungskorrekturen aus.
6. Manuell gesetzte, geänderte oder bewusst entfernte Kontakte müssen vor automatischer Reklassifizierung geschützt werden. Analoges gilt für Security-Zuordnungen, sofern dort eine Auto-Klassifizierung existiert.
7. `complete` bleibt ein Lückenfüller und erhält keinen Überschreibmodus. Bereits gebuchte oder vorgemerkte Entries bleiben ihren bestehenden Pipeline-Sperrregeln unterworfen.
8. Die Duplikat-Heuristik bei Entwurfs-Neuanlage ist bewusst nicht Teil dieses Issues.

### 2.10 Zurückgestellte Anforderungen aus #738 — Kapitalmaßnahmen

#738 ist fachlich vollständig geklärt, aber **nicht implementierungsfreigegeben**. Die eingearbeiteten Entscheidungen sind als spätere Umsetzungsgrundlage zu erhalten, nicht als aktueller Arbeitsauftrag:

1. Generischer Basistyp „Ein-/Ausbuchung ohne Zahlungsstrom“ mit den Spezialfällen Umtausch/Fusion und Spin-off; Splits und Kapitalerhöhungen sind nur Erweiterungspunkte.
2. Steuerneutrale und steuerpflichtige Fälle werden über ein Flag wie `isTaxable` unterschieden; steuerneutral erfolgt voller Kostenübertrag, steuerpflichtig Veräußerung zu Marktwert und neue Anschaffungskosten.
3. FIFO-Kostenübertrag erfolgt lot-genau unter Erhalt der Anschaffungsdaten; Bruchteilsabrechnungen realisieren nur anteilige Ergebnisse.
4. Spin-off-Kostenaufteilung erfolgt nach Marktwertverhältnis am Wirksamkeitsdatum oder nach manueller Quote, wenn kein Kurs vorliegt.
5. Aus- und Einbuchung sind nachvollziehbar zu verknüpfen; Erfassung erfolgt zunächst über Kontoauszug-Entwürfe, ein Assistent ist Folgeverbesserung.
6. Fremdwährungspositionen müssen unterstützt werden, ohne dass #738 eigene FX-Umrechnung implementiert; diese bleibt #741 vorbehalten.
7. Es erfolgt keine automatische Altdaten-Migration.

## 3. Betroffene Bereiche

Ohne die Einzelimplementierungen vorwegzunehmen, sind folgende Bereiche voraussichtlich betroffen bzw. für die Koordination relevant:

- **Buchungs- und Aggregationskern:** `Posting`, `PostingAggregate`, `Account.CurrentBalance`, `PostingReversalService`, `PostingAggregateService`, vorläufige Buchungen, Massenstornos und transaktionale Fortschreibung.
- **Wertpapierberechnung:** `SecurityService`, `ISecurityService`, `openQuantity`, FIFO-Lots, Einzelwertpapier-Renditeanalyse, Portfoliobericht, bestehende `SecurityReversalResolver`-/`IEffectiveSecurityTransactionService`-Ergebnisse aus #740 sowie Datenqualitätsdiagnose.
- **FX-Bewertung:** `CurrencyExchangeRate`, `IFxRateService`/`FxRateService`, `FrankfurterFxRateProvider`, Positionssnapshots, Berichts-DTO/UI und manuelle Kurseingabe.
- **MCP-Verträge und Tools:** `fm_securities_analysis`, `fm_postings_query`, neuer Abstimmungsvertrag aus #739, künftiger Portfolio-Report-Vertrag aus #742 sowie `fm_statement_draft_edit` aus #737.
- **REST/UI-Konsistenz:** Kontenübersicht, Kontodetail, Wertpapierpositionsliste, Depot-Analysebericht und Vergleichbarkeit von REST/UI mit MCP.
- **Kontoauszug-Entwürfe:** `IStatementDraftService.SaveEntryAllAsync`, Zuordnungsfelder, Patch-Semantik, manuelle Zuordnungsentscheidungen und Auto-Reklassifizierung.
- **Betrieb und Nachvollziehbarkeit:** Audit-Protokolle, Benachrichtigungen, Integritätsmonitor, Cache-Versionierung/Invalidierung, Backup/Restore, MCP-Dokumentation, Benutzer-/Entwicklerdokumentation und Tests.
- **Projekt-/Release-Steuerung:** Branches der Einzelissues, PRs gegen `staging`, Pre-Release-Verifikation, Checkboxen im Meta-Issue und Abhängigkeitsverwaltung in GitHub.

## 4. Abläufe / Steuerungs- und Releaseprozess

### 4.1 Steuerungsregeln

1. Die GitHub-Blocker-Beziehungen an den Einzelissues sind formal führend; ihre Abweichung vom fachlich dokumentierten Stand ist jedoch explizit zu klären und darf nicht still uminterpretiert werden.
2. Issues ohne Blocker dürfen parallel bearbeitet werden.
3. Der Fortschritt wird über die Checkboxen im Meta-Issue als Stakeholder-Übersicht geführt. Diese Checkboxen ersetzen weder PR-Nachweise noch fachliche Abnahmen.
4. GitHub-Status und fachlicher Umsetzungsstand können wegen des Staging-Prozesses auseinanderlaufen. Für #740 ist der fachlich erledigte Stand durch Anwenderaussage und den bereits nach `staging` gemergten PR #744 belegt.
5. Produktentscheidungen in Einzelissues sind vor der Umsetzung bestätigt worden oder bleiben offen; das Meta-Issue erzeugt keine stillen zusätzlichen Entscheidungen.

### 4.2 Phasenmodell

| Phase | Inhalt | Parallelisierung / Vorgaben |
|---|---|---|
| Phase 1 — Datenintegrität der Berechnungsschicht | #735, #734, #741; #740 bereits fachlich erledigt | #735 unabhängig parallel startbar. #734 und #741 sind fachlich seit #740 entblockt; die formale GitHub-Blockerlage ist zu klären. |
| Phase 2 — Verifizierbarkeit | #742, #739 | #739 ist unabhängig und zeitnah sinnvoll, weil es die externe Verifikation der Phase-1-Fixes ermöglicht. #742-Vertragsdesign/Serialisierung darf parallel vorbereitet werden; Aktivierung erst nach #741. |
| Phase 3 — Fachliche Erweiterungen | #738, #737 | #737 ist völlig unabhängig und freigegeben. #738 ist empfohlen nach #740, aber nicht hart blockiert und ausdrücklich nicht freigegeben. |

### 4.3 Belegte Abhängigkeiten und Blocker

Zum Zeitpunkt dieser Anforderungsübersetzung in GitHub gepflegte Blocker-Beziehungen:

- #734 ist durch #740 blockiert.
- #741 ist durch #740 blockiert.
- #742 ist durch #741 blockiert.
- Für #735, #737, #738, #739 und #745 sind keine Blocker-Beziehungen gepflegt.

Textuell belegte fachliche Einordnung:

- #740 ist fachlich erledigt; daher sind #734 und #741 fachlich entblockt, obwohl GitHub #740 weiterhin als offenen Blocker zeigt.
- #742 ist bis zur Erledigung von #741 blockiert; das entspricht der GitHub-Beziehung.
- #738 ist nicht hart blockiert, aber nicht freigegeben.
- #739 ist grundsätzlich unabhängig und jederzeit parallel bearbeitbar. Gleichzeitig besteht eine inhaltliche Wechselwirkung zu #735, weil vorberechnete Aggregate oder `Account.CurrentBalance` nur bei nachgewiesener Konsistenz verwendet werden dürfen.
- #737 ist völlig unabhängig.

**Klärungsbedarf statt Improvisation:** Die textuelle Entblockung von #734/#741 und die formal weiterhin offenen GitHub-Blocker durch #740 sind vor oder bei der ersten betroffenen Umsetzung zu harmonisieren. Die Art der Korrektur oder dokumentierten Steuerungsentscheidung ist nicht Teil dieser Übersetzung.

### 4.4 Releaseprozess und Abschlusskriterium

1. Korrekturen werden als Pre-Release im Test bereitgestellt.
2. Jede freigegebene fachliche Umsetzung muss mit einem PR gegen `staging` in das Pre-Release einfließen.
3. Das konkrete Abschlusskriterium des Meta-Projekts ist: Alle fachlich freigegebenen Issues bzw. freigegebenen Teilumfänge sind mit PR gegen `staging` in das Pre-Release eingeflossen.
4. Die Checkboxen im Meta-Issue sind die Übersicht für Stakeholder. Sie sind nicht selbst das technische Integrationskriterium.
5. Der Main-PR entsteht automatisiert und wird vom Owner gemergt. Die Main-Promotion gehört nicht zum Projekt-Workflow und ist kein vom Projektteam auszuführender Abschlussschritt.
6. Einzelissues können daher nach erfolgreicher Umsetzung in `staging` auf GitHub weiterhin offen bleiben. Das ist für #740 bereits sichtbar und darf nicht als automatischer Implementierungsauftrag missverstanden werden.
7. Nach jeder Phase ist gemäß aktuellem GitHub-Body von #745 ein Backup anzulegen. Umfang, Ablageort und Verantwortlichkeit sind noch nicht festgelegt und vor der ersten Phasenabnahme zu klären.

### 4.5 Phase-1-Verifikation

Nach Phase 1 ist der Depotbericht gegen die unabhängige Referenzrechnung des Anwenders zu prüfen: `Depotanalyse_2026.xlsx` / `repliziere_bericht.py`.

Verbindliche Referenzwerte für 2026:

- Kursperformance bereinigt: **+5.527,88 EUR**
- Nettodividenden: **+1.923,43 EUR**
- Nettoeinzahlungen: **21.421,80 EUR**
- Soll-Bestand STOXX: **168,12989**
- Soll-Bestand MSCI EM: **61,30584**
- Soll-Bestand Xtrackers: **0**

Diese Verifikation erfolgt gegen den Pre-Release-Stand, nicht erst nach dem Main-Merge. Offen ist, ob die lokal beim Anwender liegenden Referenzdateien bereitgestellt werden oder ob der Abgleich ausdrücklich manuell durch den Anwender erfolgt.

## 5. Konfiguration

1. Das Meta-Projekt selbst verlangt keine neue produktive Konfiguration.
2. #739 und #742 erfordern MCP-Vertrags-, Scope- und Katalogfestlegungen; endgültige Tool-Namen, Response-Feldnamen, `sections`-Mapping und Fehlercodes sind in der jeweiligen Implementierungsplanung zu bestätigen.
3. #741 erfordert keine neue parallele FX-Infrastruktur. Für manuelle FX-Kurse ist bei Bedarf eine persistenz- und backupkonforme Modellierung zu planen, die den globalen Referenzdatenpool nicht unbeabsichtigt verändert.
4. #735 erfordert einen nicht blockierenden Reconciliationslauf sowie persistente Audit- und Benachrichtigungsausgestaltung. Der konkrete Benachrichtigungskanal ist noch zu konkretisieren.
5. Die Backup-Anforderung nach jeder Projektphase ist erst nach Klärung von Umfang, Ablageort und Verantwortlichkeit operational konfigurierbar.

## 6. Akzeptanzkriterien

### 6.1 Meta-Projekt

1. Alle fachlich freigegebenen Umsetzungsumfänge sind jeweils mit einem PR gegen `staging` in das Pre-Release eingeflossen: #735, #734, #741, #737 und #739 vollständig; #742 im jeweils zulässigen freigegebenen Umfang, mindestens Vertragsdesign und Serialisierung. Eine Aktivierung/Veröffentlichung von #742 ist erst nach Erledigung von #741 zulässig; ob dafür zusätzlich eine erneute Freigabe oder nur der Nachweis korrekter Werte erforderlich ist, ist vorher zu klären. #740 ist bereits fachlich erledigt und als eingeflossener Bestand zu berücksichtigen.
2. #738 wurde nicht implementiert; höchstens dokumentierte Nachverfolgung oder Planung ohne Produktivcode liegt vor.
3. Das gemeinsame Filterprinzip ist verbindlich definiert, dokumentiert und in den betroffenen Einzelissues referenziert. #734 nutzt es nachweislich statt eines separaten Ad-hoc-Filters.
4. Die Geldseiten-Entscheidung aus #735, die Wertpapier-Paarsemantik aus #740/#734 und die drei Abstimmungsmodi aus #739 sind konsistent dokumentiert und nicht versehentlich als dieselbe Regel implementiert.
5. Die Phase-1-Verifikation gegen die Referenzwerte wurde entweder maschinell reproduzierbar oder ausdrücklich durch den Anwender durchgeführt und dokumentiert.
6. Die Referenzwerte der Phase-1-Verifikation stimmen mit dem Pre-Release-Stand überein oder alle Abweichungen sind fachlich erklärt und vom Anwender akzeptiert.
7. Nach jeder Phase wurde gemäß der zuvor geklärten Regel ein Backup angelegt und dokumentiert.
8. Die Checkboxen in #745 geben den tatsächlich integrierten Stand wieder; Abweichungen zwischen Checkbox, GitHub-Status und PR-Stand sind erklärt.
9. Es wurde kein Main-Merge als Projektaufgabe ausgeführt oder als Voraussetzung der Meta-Abnahme behandelt.
10. Das externe Dokument `Korrekturpläne/07_FinanceManager_Issues_Roadmap.md` wurde nicht ins Repository aufgenommen und sein nicht belegter Inhalt wurde nicht rekonstruiert.

### 6.2 Einzelissue-bezogene Mindestnachweise

1. **#735:** Buchung → Storno → Neubuchung, Massenstorno, Ersetzung vorläufiger Buchungen und Abbruchtests erzeugen keine persistent divergierenden Salden/Aggregate. UI-Übersicht, UI-Detail und MCP liefern denselben aktuellen Saldo. Der Reconciliationslauf blockiert den Start nicht, protokolliert persistent und benachrichtigt nach Abschluss.
2. **#734:** STOXX liefert `168,12989`, MSCI EM `61,30584`, die Gegenprobe ohne Storno `107,86266`; UI, API und MCP liefern denselben Wert. Vollständige Storno-Paare verändern `openQuantity` netto nicht; unvollständige Konstellationen werden nicht still geraten.
3. **#741:** Ein definierter Testbestand mit 10 Anteilen à 100 USD und Kurs 1,25 USD je EUR ergibt 800 EUR; gemischte EUR/USD/GBP/CHF-Portfolios entsprechen unabhängiger Nachrechnung. Ersatzkurse und fehlende Kurse sind sichtbar gekennzeichnet; Transaktionsbeträge werden nicht doppelt umgerechnet.
4. **#739:** Eine Monatsabstimmung über ein Jahr benötigt keine vollständigen Posting-Objekte und keine clientseitige Summierung. Alle Perioden inklusive leerer Perioden erscheinen; Stornomodi, vorläufige Buchungen, `booking`/`valuta`, Record-Scopes und `totalCount`/`hasMore` sind getestet.
5. **#742:** Für denselben Benutzer und Datenstand stimmen numerische Fachwerte des MCP-Tools mit `GET /api/portfolio/analysis-report` überein. FIFO-Lots sind vollständig, `Risk` fehlt solange unbefüllt, Texte liegen unter `untrusted_data`, Berechtigungen und Fail-closed-Verhalten sind getestet.
6. **#737:** Ein Entwurfseintrag kann über MCP in einem Aufruf hinsichtlich Kontakt, Wertpapier-Tupel, Sparplan und übriger freigegebener Zuordnungsfelder geändert oder gezielt geleert werden; manuelle Kontakt-/Security-Entscheidungen werden nicht automatisch zurücküberschrieben.

## 7. Explizite Nicht-Ziele

1. Keine Implementierung von #738 vor einer späteren gesonderten Freigabe.
2. Keine erneute Implementierung der bereits fachlich erledigten #740.
3. Keine Aufnahme oder Rekonstruktion des externen Dokuments `Korrekturpläne/07_FinanceManager_Issues_Roadmap.md` im Repository.
4. Kein Merge nach `main` und keine Main-Promotion als Projektaufgabe.
5. Keine erneute Behandlung von #736; es ist ein geschlossenes Duplikat von #734.
6. Kein weiteres Verfolgen von M-4 (VISA-Valuta); dieser Punkt wurde verworfen.
7. Keine FX-/Kurseffekt-Trennung der Performance in #741; dafür ist nach Abschluss von #741 ein Folgeissue anzulegen.
8. Keine Duplikat-Heuristik bei Entwurfs-Neuanlage in #737; dafür ist ein separates kleines Issue anzulegen.
9. Keine allgemein konfigurierbare Berichtswährung, keine Fremdwährungskonten, keine vollständige Mehrwährungs-Buchhaltung, keine Live-Kursabfragen und keine zusätzlichen FX-Provider in #741.
10. Kein vollständiger Audit-Report aller stornierten Geschäftsvorfälle in #740; die kompakte Diagnose bleibt der etablierte Umfang.
11. Keine Korrektur oder Rückdatierung realer Depotdaten im Produktivbestand durch das Meta-Projekt; insbesondere die frühere Xtrackers-Datenruine ist kein erneuter Implementierungsauftrag.
12. Keine generische Query-/Reporting-Engine und kein frei formulierbarer Datenbankzugriff über MCP in #739 oder #742.
13. Keine Änderung von Buchungs-, Storno- oder Import-Schreibprozessen durch #739.
14. Kein neues `openingBalance`-Feld im Kontomodell für #739.
15. Kein Überschreibmodus in `fm_statement_draft_complete` für #737.
16. Keine UI-Änderung am Depot-Analysebericht als Zweck von #742.
17. Kein Exponieren des unbefüllten `Risk`-Objekts in #742.

## 8. Offene Fragen bzw. behandelte Klärungen

### 8.1 Bereits behandelte Klärungen

1. **Externes Roadmap-Dokument:** Es wird nicht ins Repository aufgenommen. `issue.md` belegt ausschließlich, dass `Korrekturpläne/07_FinanceManager_Issues_Roadmap.md` Hintergrund, vollständige Beweisführung und Phasenbegründung enthält; darüber hinaus wird kein Inhalt des nicht verfügbaren Dokuments übernommen oder rekonstruiert.
2. **Abschlusskriterium:** Alle fachlich freigegebenen Issues bzw. Teilumfänge müssen per PR gegen `staging` in das Pre-Release eingeflossen sein. Checkboxen sind Stakeholder-Übersicht. Der Main-PR entsteht automatisiert und wird vom Owner gemergt.
3. **#736:** Duplikat von #734 und geschlossen.
4. **#735:** Saldosemantik, Rohsummen-Entscheidung, strikte Transaktionalität, Integritätsmonitor und nicht blockierender Reconciliationslauf sind entschieden.
5. **#734:** Implementierung ist freigegeben; Lösung über das gemeinsame Lade-/Filterprinzip statt Ad-hoc-Filter. Ob damit zugleich die zuvor verlangte finale Bestätigung der Altbestandsregeln und Scope-Trennung erfolgt ist, bleibt offen.
6. **#741:** Bewertungssemantik, Ersatzkurse, EUR-Abrechnungssemantik von `Posting.Amount`, Provider-Grenzen und Folgeissue für FX-/Kurseffekt-Trennung sind entschieden.
7. **#739:** Eigenständiger Vertrag, alle drei `reversalMode`-Werte, Weglassen von `kind`, Kalendertage in Benutzerzeitzone, `BookingDate` als Default und keine neue `openingBalance`-Modellierung sind entschieden.
8. **#742:** Voller Bericht als Default, optionaler `sections`-Parameter, `forceRefresh`, nur `(Reports, Lesen)`, fail-closed, vollständige FIFO-Lots und FX-Metadaten sind entschieden.
9. **#737:** Alleiniges Änderungs-Recht, Schutz manueller Zuordnungsentscheidungen, voller Felder-Umfang und Auslagerung der Duplikat-Heuristik sind entschieden.
10. **#738:** Die fachlichen Produktentscheidungen sind eingearbeitet; die Implementierung ist trotzdem bewusst nicht freigegeben.

### 8.2 Noch offene Fragen / Klärungsbedarf

1. **GitHub-Blocker versus fachlicher Stand:** #734 und #741 sind formal weiterhin durch das noch offene #740 blockiert, obwohl #740 fachlich erledigt ist. Es ist zu entscheiden, wie diese Abweichung in GitHub bzw. der Projektsteuerung korrigiert oder dokumentiert wird.
2. **Gemeinsames Filterprinzip und #734-Altbestandsregeln:** Die belegte Mindestsemantik ist in dieser Anforderung festgehalten; die verbindliche technische und fachliche Referenzdefinition muss noch erstellt bzw. in den betroffenen Issues verlinkt werden. Zusätzlich ist unklar, ob die allgemeine Implementierungsfreigabe von #734 die im Issue ausdrücklich verlangte finale Bestätigung der Altbestandsregeln und Scope-Trennung bereits ersetzt hat. Außerdem ist eine inhaltliche Spannung zu klären: #734 beschreibt als empfohlene Zielrichtung für unvollständige/inkonsistente Storno-Reste die Behandlung „wie aktive Buchungen plus Inkonsistenzmeldung“, während der mit #740 etablierte `SecurityReversalResolver` verlinkte unvollständige oder widersprüchliche Reste laut seiner aktuellen Typdokumentation aus der wirksamen Transaktionsbasis ausschließt, als Inkonsistenz ausweist und für weitere unvollständige Konstellationen eine eigene Resolver-Logik anwendet. Welche Semantik für `openQuantity` kanonisch ist, darf nicht improvisiert werden.
3. **Referenzdateien:** Es ist ungeklärt, ob `Depotanalyse_2026.xlsx` und `repliziere_bericht.py` für reproduzierbare maschinelle Verifikation bereitgestellt werden oder ob der Anwender den Abgleich manuell ausführt.
4. **Backup nach jeder Phase:** Die Anforderung steht im aktuellen GitHub-Body von #745, nicht jedoch in der lokalen Kopie in `issue.md`; sie wurde wegen des ausdrücklich aktuellen GitHub-Stands übernommen. Umfang, Ablageort und Verantwortlichkeit sind ungeklärt.
5. **Checkbox-Pflege:** Wer die Checkboxen in #745 verbindlich aktualisiert, ist nicht eindeutig festgelegt. Die Antwort „Das muss unbedingt mit erledigt werden“ ist in der lokalen `issue.md` dem gemeinsamen Filterprinzip zugeordnet; in der ursprünglichen GitHub-Kommentarnummerierung stand an Position 3 dagegen die Checkbox-Frage. Weil die Zuordnung dort semantisch nicht passt, wird die lokale Zuordnung zum Filterprinzip übernommen und die Checkbox-Verantwortung weiterhin als offen geführt.
6. **#742-Aktivierung:** Aktivierung/Veröffentlichung ist bis zur Erledigung von #741 blockiert. Nicht eindeutig dokumentiert ist, ob das Entfallen dieser Blockade allein die Aktivierung freigibt oder ob zusätzlich eine erneute ausdrückliche Freigabe bzw. ein bestimmter Nachweis korrekter Werte erforderlich ist — insbesondere ob dafür der Merge von #741 nach `staging`, der erfolgreiche Phase-1-Abgleich oder eine separate fachliche Bestätigung maßgeblich ist.
7. **#742-Vertragsdetails:** Endgültiger Tool-Name, konkrete `sections`-Enum-Werte, Auswertungsmatrix der Vollsichtprüfung, Fehlercode und optionale Cache-Felder wie `cacheHit`/`refreshed` bleiben Implementierungs-/Vertragsentscheidungen.
8. **#739-Vertragsdetails:** Endgültige Tool- und Response-Feldnamen bleiben im MCP-Toolkatalog zu bestätigen.
9. **#734-Darstellung von Inkonsistenzen:** Ob Dateninkonsistenzen nur in Logging/Diagnose, in der UI, in API/MCP-Feldern oder in einer separaten Datenqualitätsauswertung sichtbar werden, ist noch final zu entscheiden bzw. mit der #740-Diagnose abzustimmen.
10. **#734-UI-Pfad:** Der konkrete Datenpfad der referenzierten UI-Positionsliste ist bei Implementierungsplanung noch eindeutig zuzuordnen.
11. **#735-Benachrichtigung:** Der konkrete Audit-/Benachrichtigungskanal des Reconciliationslaufs ist noch zu konkretisieren.
12. **#741-manuelle Kurse:** Die konkrete Modellierung manueller FX-Kurse im Verhältnis zum globalen Referenzdatenpool ist im Rahmen der Umsetzungsplanung zu entscheiden und zu begründen.
13. **Python-Replikation als Testoracle:** Für #734 bzw. die weitere Verifikation ist noch zu entscheiden, ob und in welcher Form die vorhandene Python-Replikation als Oracle für anonymisierte Testdaten-Erwartungswerte genutzt werden kann.

## 9. Belegte Vorgaben vs. Annahmen

### 9.1 Belegte Vorgaben

Die folgenden Punkte sind durch `issue.md`, die aktuellen GitHub-Issue-Bodies/Kommentare oder den genannten PR direkt belegt:

- Acht aktive Einzelissues; #736 ist geschlossenes Duplikat.
- Freigabeumfang: #735, #734, #741, #737 und #739 vollständig; #742 nur Vertragsdesign/Serialisierung mit Aktivierung erst nach #741; #738 nicht freigegeben.
- #740 ist fachlich erledigt und darf nicht erneut implementiert werden; PR #744 ist nach `staging` gemergt.
- Das externe Roadmap-Dokument wird nicht ins Repository aufgenommen.
- Abschlusskriterium und Stakeholder-Rolle der Checkboxen sowie Owner-gesteuerte Main-Promotion.
- Referenzwerte und Soll-Bestände der Phase-1-Verifikation.
- Textuelle Abhängigkeiten, aktuelle GitHub-Blocker-Beziehungen und deren Abweichung.
- Alle in Abschnitt 2 genannten fachlichen Einzelanforderungen und Produktentscheidungen.

### 9.2 Annahmen

Es wurden keine ergänzenden inhaltlichen Annahmen getroffen. Punkte, die nicht eindeutig belegt sind — insbesondere die kanonische #734-Altbestands-/Filtersemantik, die endgültige Aktivierungshoheit bei #742, die Bereitstellung der Referenzdateien, die Backup-Ausgestaltung und die Harmonisierung der GitHub-Blocker — werden ausdrücklich als offene Fragen geführt und nicht durch Vermutungen geschlossen.

## Quellen

### Lokale Dateien

- `issue.md` im Repositoryroot — vollständige Nutzeranforderung und Freigabestand.
- `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/integration.md` — bereits festgelegtes Integrationsziel `staging`.
- `FinanceManager.Application/Securities/ReturnAnalysis/IEffectiveSecurityTransactionService.cs` — dokumentiert den mit #740 etablierten gemeinsamen Ladedienst für wirksame Wertpapiertransaktionen.
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs` — dokumentiert die aktuelle Resolver-Semantik, insbesondere Elimination konsistenter Paare und Ausschluss/Kennzeichnung unvollständiger oder widersprüchlicher Reste; Grundlage für den ausgewiesenen Klärungsbedarf zum gemeinsamen Filterprinzip.

### GitHub-Issues in `martin-stromberg/FinanceManager`

- #745 — Meta-Issue inklusive Body, Kommentaren, Phasenmodell, Verifikations- und Releaseprozess.
- #734 — `openQuantity` bei stornierten Buchungen inklusive Implementierungsfreigabe.
- #735 — Aggregatposten/Kontosaldo inklusive Implementierungsfreigabe und finaler Geldseiten-Entscheidung.
- #737 — direkt editierbare Entwurfsfelder inklusive Implementierungsfreigabe.
- #738 — Kapitalmaßnahmen mit Kostenübertrag; Entscheidungen eingearbeitet, aber nicht freigegeben.
- #739 — MCP-Aggregations-Endpunkt inklusive Implementierungsfreigabe.
- #740 — Storno-Blindheit der Wertpapier-Analysekette; fachlicher Erledigtstand laut Anwender/Meta-Issue.
- #741 — FX-Umrechnung inklusive Implementierungsfreigabe.
- #742 — Portfolio-Report im MCP inklusive teilweiser Implementierungsfreigabe.

### Ergänzende GitHub-Nachweise

- PR #744 — `fix: durchgaengige Storno-Semantik in der Wertpapier-Analysekette (#740)`, gemergt nach `staging`; verwendet ausschließlich zur Belegung des bereits erledigten #740-Ergebnisses und der etablierten technischen Wechselwirkungen, nicht als erneuter Implementierungsauftrag.
- GitHub-Issue-Dependency-Endpunkte `blocked_by`/`blocking` für #734, #735, #737, #738, #739, #740, #741, #742 und #745 — Grundlage der dokumentierten Ist-Blocker-Matrix.

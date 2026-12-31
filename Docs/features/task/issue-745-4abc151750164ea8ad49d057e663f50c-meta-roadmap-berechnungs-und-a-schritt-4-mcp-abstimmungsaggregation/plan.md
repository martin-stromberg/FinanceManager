# Umsetzungsplan: MCP-Abstimmungsaggregation und Buchungsmetadaten (Schritt 4, #739)

## Umgebungsreferenz und Pflichtstufe (Betriebsvertrag §1)

Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2 (2026-12-27), geprüft am 2026-12-31.

**Systemform:** Feature (reiner lesender MCP-Vertrag). Bewertung der vier Dienstkriterien einzeln:

1. Unbeaufsichtigter Dauerbetrieb / eigenständige Ereignisreaktion — **Nein**: reiner Request/Response-Lesepfad innerhalb des bestehenden Web-/MCP-Hostprozesses, kein eigener Hintergrundbetrieb.
2. Zeitliche/umgebungsbedingte Korrektheit (Token-Ablauf, Degradation, Stalls, Drift) — **Nein**: keine eigenen Tokens, Caches oder zeitlich driftenden Zustände; jede Antwort wird zum Aufrufzeitpunkt aus den Rohpostings berechnet.
3. Wiederanlauf nach Prozessende/Wirt-Neustart/Netzverlust — **Nein**: zustandslose Lesefunktion, nichts wiederaufzusetzen.
4. Wirkung erst durch mehrgliedrige Kette über Systemgrenzen — **Nein**: ein einzelner in-process Aufrufpfad MCP-Endpunkt → Anwendungsservice → SQLite.

**Pflichtstufe 3** (eindeutig nicht dienstförmig): Für die Dienstpflichten (Kettenmatrix, Fehler-Injektionen, Kalenderzeit-Gatter, Sonde) genügt diese begründete Nichtanwendbarkeit. Die fachlichen Abnahmepflichten — insbesondere die sicherheitsrelevanten Rechte-/Record-Level-Anforderungen und die reale Protokollabnahme über echte `tools/call`-Aufrufe — bleiben vollständig bestehen. Interferenz: keine parallelen Nachweise auf dieser Maschine bekannt; Tests laufen sequenziell in dieser Sitzung.

## Übersicht

Implementierung des freigegebenen abstimmungsorientierten MCP-Vertrags aus #739: zwei neue lesende Tools `fm_postings_aggregate` (Periodenaggregation) und `fm_account_balance_history` (Saldenverlauf) über wirksame Rohpostings, plus Korrektur der Vollständigkeitsmetadaten von `fm_postings_query` (`totalCount`/`hasMore` nach allen fachlichen und Record-Level-Filtern). Keine UI-, keine Schreibprozess-, keine Schemaänderung.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein lesender MCP-`tools/call` auf genau ein Bankkonto (`accountId`) über einen abgefragten Kalenderzeitraum |
| Auslösende Ereignisse | Externer MCP-Client-Aufruf (JSON-RPC `tools/call`) |
| Erwartete Wirkung | Kompakte, vollständige, berechtigungssichere Periodenaggregation bzw. Saldenverlauf als strukturierte MCP-Antwort; korrekte `totalCount`/`hasMore` bei `fm_postings_query` |
| Umgang mit fehlenden Objekten | Fremdes/fehlendes/record-gefiltertes Konto → Nullperioden ohne Existenzoffenbarung (verwerfen der Daten, nicht des Aufrufs); fehlende Benutzerzeitzone → UTC-Fallback (wiederverwenden); noch keine Buchungen → Nullperioden |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein `kind`-/Unterart-Parameter | Anwenderentscheidung #739 (22.12.2026) | bestätigt (2026-12-22, Issue-Kommentar) |
| 2 | Kein Eröffnungssaldofeld im Kontomodell; Saldenverlauf = reine Posting-Summe ab Datenbeginn | Anwenderentscheidung #739 | bestätigt (2026-12-22, Issue-Kommentar) |
| 3 | Keine Änderung von Schreibprozessen und keine Schema-/EF-Migration | Nicht-Ziel von #739; reiner Lesevertrag | bestätigt (2026-12-22, Issue-Kommentar) |
| 4 | Kein stabiler Cursor bei `fm_postings_query`; Offset-Paging reicht | Anwenderentscheidung #739 | bestätigt (2026-12-22, Issue-Kommentar) |
| 5 | Keine UI-Änderung; kein IIS-Sichtprüfpfad als fachlicher Nachweis | Reiner Backend-/MCP-Vertrag ohne Oberfläche | bestätigt (2026-12-31, Auftrag des Meta-Projekts Schritt 4: „die IIS-Sichtprüfung ist bei reinem Backend/MCP-Vertrag in der Regel nicht erforderlich") |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Aggregationspfad | Serverseitige In-Memory-Aggregation aller Bank-Rohpostings des Kontos in einem neuen Anwendungsservice (Service Layer); kein `PostingAggregate`, kein `Account.CurrentBalance` | Abstimmung ist unabhängige Prüfinstanz; #735-Nachweisfrage entfällt für diesen Pfad vollständig; Datenaufkommen (Einzelanwender, Tausende Postings) ist klein und bleibt serverseitig |
| Paarauflösung | Verknüpfungsgraph über `ReversedByPostingId`/`ReversalForPostingId` in beiden Richtungen; Clusterbildung (union); vollständiges Paar = Cluster der Größe 2 mit strikt bidirektionaler Richtverknüpfung (Original.ReversedBy→Gegenbuchung, Gegenbuchung.ReversalFor→Original); alles andere bleibt wirksam und setzt `incompleteReversalsDetected` | Exakt die kanonische Verknüpfungsstruktur der Referenzdefinition Kap. 2/3, übernommen für die Abstimmungssicht Kap. 8; kein Raten über Beträge/Daten |
| Periodenzuordnung | Naive Kalenderdaten direkt (`BookingDate`/`ValutaDate` `.Date`); `from`/`to` inklusive Kalendertage; Benutzerzeitzone nur für „heute" beim Saldenverlauf | Buchungsdaten sind bankseitige Kalendertage ohne Zeitpunktsemantik (Bestandsaufnahme) — eine Instant-Konvertierung wäre semantisch falsch; dokumentiert im Toolvertrag |
| Record-Level-Filterung der Aggregattools | Einmaliges Anker-Urteil je Konto: Kontotyp des Kontos gegen die `(Postings, Lesen)`-Scope-Zeilen; negatives Urteil → Nullperioden ohne jede Datenoffenbarung | Innerhalb eines Kontos ist das Urteil uniform (alle Bankpostings tragen denselben Anker); Aggregation über ausgefilterte Konten würde Beträge/Zählwerte/Existenz durchleuchten lassen |
| `fm_postings_query`-Korrektur | Uniformes Anker-Urteil je Kontext (Konto/Kontakt/Sparplan/Wertpapier) statt zeilenweiser Nachfilterung; `totalCount` über neue Count-Methoden desselben SQL-Filters; `hasMore = skip + geliefert < totalCount` | Das Filterurteil ist innerhalb eines Kontexts uniform (alle Zeilen tragen denselben Anker), daher ist die korrekte Filter-vor-Paging-Semantik ohne Vollscan erreichbar; additive Vertragserweiterung bricht keine Clients |
| Saldenverlauf „heute" | `endBalance` je Periode = Summe wirksamer Postings mit Datum ≤ min(Periodenende, heute in Benutzerzeitzone); zukünftige wirksame Buchungen im Fenster werden als `futurePostingsExcluded` + `futurePostingsCount`/`futurePostingsSum` separat ausgewiesen | Bankvergleichbarkeit des Endsalds; dokumentierte, nicht stille Behandlung zukünftiger Buchungen |
| Tool-Namen | `fm_postings_aggregate` und `fm_account_balance_history` | Katalog-Konvention `fm_<bereich>_<aktion>`; Bestätigung im Toolkatalog-Dokument (scope-und-toolkatalog.md) als finaler Vertrag |
| `netted`-Semantik | Rohsumme und Rohanzahl aller wirksamen Buchungen ohne jede Paarprüfung — numerisch identisch zu `includeAll` in `count`/`sumAmount` | Stornobuchungen tragen in diesem System bereits negierte Beträge (`PostingReversalService`: `amount: -original.Amount`); damit ist die „Rohsumme inklusive invertierter Storno-Vorzeichen" exakt die ungefilterte Rohsumme. Die verbindlich geforderte Identität `excludeReversalPairs` == `netted` bei vollständigen Paaren bleibt erfüllt; Divergenz entsteht bei perioden- oder fensterübergreifenden Paaren exakt wie in Referenzdefinition Kap. 8 beschrieben. Der Modusunterschied ist vertragliche Absicht (forensische Rohsicht vs. kanonische Geldwahrheit ohne Paarprüfung); diese Interpretation wird im Abschlussbericht als Vertragsinterpretation benannt |

## Programmabläufe

### Periodenaggregation (`fm_postings_aggregate`)

1. Handler validiert Syntax/Pflichtfelder über `McpToolArguments` (`accountId` Pflicht, `from`/`to` Pflicht-Kalendertage, `interval` ∈ `day|month|year` Default `month`, `dateKind` ∈ `booking|valuta` Default `booking`, `reversalMode` ∈ `excludeReversalPairs|includeAll|netted` Default `excludeReversalPairs`, `from` ≤ `to`).
2. Handler prüft das Anker-Record-Urteil (Kontotyp über `IAccountService.GetAsync` des Besitzers; kein Konto/kein Treffer oder negatives Urteil → Nullperioden-Antwort).
3. `IPostingReconciliationService.GetAccountAggregationAsync` lädt alle Bankpostings des Kontos (`Kind == Bank`, besitzerscharf), löst Storno-Paare nach der Verknüpfungsstruktur auf, wendet den `reversalMode` an und gruppiert die wirksamen Postings nach Kalenderperiode des gewählten Datums.
4. Alle Kalenderperioden zwischen `from` und `to` werden emittiert (auch leere), je Periode `periodStart`, `count`, `sumAmount`, `preliminaryCount`, `preliminarySum` (Preliminary-Werte über derselben wirksamen Menge).
5. Antwort trägt `incompleteReversalsDetected` (true, sobald verknüpfte Buchungen kein vollständiges Paar bilden — in allen Modi berechnet, da es eine Datenqualitätsauskunft ist). Keine Buchungstexte/Posting-Objekte verlassen den Server.

### Saldenverlauf (`fm_account_balance_history`)

1. Wie Aggregation, zusätzlich Scope `(Konten, Lesen)` durch den Dispatcher.
2. Je Periode: Bewegungswerte wie bei der Aggregation plus `endBalance` = kumulierte Summe wirksamer Postings ab Datenbeginn bis min(Periodenende, heute Benutzerzeitzone); Perioden ohne Bewegung tragen den unveränderten Endsaldo.
3. Wirksame Buchungen mit Datum nach „heute" im abgefragten Fenster fließen in keinen Endsaldo ein und werden aggregiert als `futurePostingsCount`/`futurePostingsSum` samt `futurePostingsExcluded: true` ausgewiesen; `asOfDate` nennt das verwendete „heute".

### `fm_postings_query`-Metadaten

1. Handler löst je Kontext einmalig das Anker-Record-Urteil; negativ → leere Liste mit `totalCount = 0`, `hasMore = false`.
2. Positiv: Seite wie bisher plus `totalCount` aus neuer Count-Methode desselben Filter-SQL; `hasMore` aus `skip + seitenlänge < totalCount`.

Beteiligte Klassen: `FmPostingsAggregateTool`/`FmAccountBalanceHistoryTool` (neu), `IPostingReconciliationService`/`PostingReconciliationService` (neu), `FmPostingsQueryHandler`, `IPostingsQueryService`/`PostingsQueryService`, `McpRecordScopeFilter`, `ITimeZoneResolver`, `TimeProvider`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `FinanceManager.Domain/Postings/PostingReversalMode.cs` | Enum | `ExcludeReversalPairs`, `IncludeAll`, `Netted` |
| `FinanceManager.Domain/Postings/PostingAggregationInterval.cs` | Enum | `Day`, `Month`, `Year` |
| `FinanceManager.Domain/Postings/PostingDateKind.cs` | Enum | `Booking`, `Valuta` |
| `FinanceManager.Application/Postings/IPostingReconciliationService.cs` | Interface + Vertragsrecords (`PostingPeriodAggregate`, `PostingBalancePeriod`, `PostingAggregationResult`, `PostingBalanceHistoryResult`) | Service Layer-Vertrag der Abstimmungsaggregation |
| `FinanceManager.Infrastructure/Postings/PostingReconciliationService.cs` | Klasse | EF-Implementierung über Rohpostings inkl. Paarauflösung |
| `FinanceManager.Web/Mcp/Tools/FmPostingsAggregateTool.cs` | Descriptor + Handler | MCP-Tool `fm_postings_aggregate`, Scope `(Buchungen, Lesen)` |
| `FinanceManager.Web/Mcp/Tools/FmAccountBalanceHistoryTool.cs` | Descriptor + Handler | MCP-Tool `fm_account_balance_history`, Scopes `(Buchungen, Lesen)` + `(Konten, Lesen)` |

## Änderungen an bestehenden Klassen

### `IPostingsQueryService` (Interface, `FinanceManager.Application/Postings`) und Web-`IPostingsQueryService`/`PostingsQueryService`

- **Neue Methoden:** `CountAccountPostingsAsync`, `CountContactPostingsAsync`, `CountSavingsPlanPostingsAsync`, `CountSecurityPostingsAsync` — jeweils mit denselben Filterparametern wie die Paging-Methoden (ohne skip/take); interne Extraktion der Filter-Query-Bildung, damit Zählung und Seite garantiert denselben Filter verwenden.

### `FmPostingsQueryHandler` (`FinanceManager.Web/Mcp/Tools`)

- **Geänderte Methode:** `InvokeAsync` — einmaliges Anker-Record-Urteil je Kontext statt zeilenweiser Nachfilterung; Antwort ergänzt `totalCount`/`hasMore`.
- Die bisherige Methode `ApplyRecordFilterAsync` entfällt zugunsten einer Anker-Prüfung (das Urteil ist kontextuniform; siehe Designentscheidung).

### `McpServiceExtensions` (`FinanceManager.Web/Extensions`)

- Registrierung der zwei neuen Descriptoren/Handler und des `IPostingReconciliationService`.

### `EnumCoverageTests` (`FinanceManager.Tests/Architecture`)

- Drei neue Testmethoden für die neuen Enums.

### `Docs/planung/mcp-integration/scope-und-toolkatalog.md`

- Finale Vertragsfestlegung der beiden neuen Tools (Namen, Argumente, Response-Felder, Scopes) sowie die `totalCount`/`hasMore`-Ergänzung von T02.

## Datenbankmigrationen

Keine.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `accountId` | Pflicht, UUID (Syntax) | `Err_Mcp_InvalidArguments` |
| `from`/`to` | Pflicht, Datum; `from` ≤ `to` | `Err_Mcp_InvalidArguments` |
| `interval`/`dateKind`/`reversalMode` | Whitelist der dokumentierten Zeichenketten, Defaults bei Abwesenheit | `Err_Mcp_InvalidArguments` bei unbekanntem Wert |
| Zeitraumgröße | keine Hartgrenze — Periodenzahl ist durch die Kalenderarithmetik natürlich klein; keine Domain-Wertebereichseinschränkung an der Schnittstelle | — |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **`fm_postings_query`-Antwort wächst** um `totalCount`/`hasMore` — additiv, bestehende Clients brechen nicht; die Anker-Uniformfilterung kann bei record-gefilterten Teilseiten sichtbar mehr liefern als bisher (fachlich korrekte, gewollte Verhaltenskorrektur; in Release Notes zu nennen).
- **Zeilenweise Nachfilterung entfällt:** Da das Urteil kontextuniform ist, ändert sich kein fachliches Ergebnis außer der Korrektur der Paging-Lücke. Risiko: Kontexte, in denen Postings Mischanker tragen — bei `GetAccountPostingsAsync` nicht möglich (`Kind == Bank` und festes `AccountId`); wird durch Integrationstests belegt.
- **Speicherbedarf:** alle Bankpostings eines Kontos werden in-memory aggregiert; bei Einzelanwender-Datenlage unkritisch, serverseitig begrenzt durch Besitzerscope.
- **Bestehende Tests** zu `fm_postings_query` können die neue Antwortstruktur sehen; additive Felder brechen JSON-Deserialisierung nicht.
- Keine neuen Drittanbieter-Abhängigkeiten.

## Umsetzungsreihenfolge

1. **Domain-Enums + EnumCoverageTests**
   - Voraussetzungen: keine
   - Drei Enums anlegen, Guardtest ergänzen.
2. **Service-Vertrag und Implementierung `PostingReconciliationService`**
   - Voraussetzungen: Schritt 1; vorhandene `AppDbContext`-/`ITimeZoneResolver`-/`TimeProvider`-Infrastruktur
   - Paarauflösung, Periodenaggregation, Saldenverlauf.
3. **Unit-Tests der Aggregationslogik** (siehe Tests)
   - Voraussetzungen: Schritt 2
4. **MCP-Tools + DI-Registrierung + Katalog-Doku**
   - Voraussetzungen: Schritt 2
5. **`fm_postings_query`-Korrektur (Count-Methoden, Anker-Filter, Metadaten)**
   - Voraussetzungen: keine neuen
6. **Integrationstests über echte `tools/call`-Round-Trips**
   - Voraussetzungen: Schritte 4, 5
7. **CI-Gate-Replik lokal** (restore/format/build TreatWarningsAsErrors, Unit+Integrationstests)
   - Voraussetzungen: alle vorherigen

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `PostingsQuery_ShouldExposeZeroTotalCount_WhenPagingBeyondEnd` (Reproduktion des Metadaten-Fehlverhaltens) | `FinanceManager.Tests.Integration/Mcp/McpPostingsQueryMetadataTests.cs` | Beobachtetes Fehlverhalten: Antwort ohne `totalCount`/`hasMore` bzw. verkürzte Seite trotz weiterer Treffer; nach Fix korrekte Metadaten inkl. Kombination Filter+Paging |
| Aggregationslogik: vollständige Paare gleiche/verschiedene Periode, Reste, Warnflag, drei Modi, Summenidentität `excludeReversalPairs`/`netted` bei vollständigen Paaren, Preliminary-Ausweis, ersetzte vorläufige Buchungen (ZeroAmount-Paar), booking/valuta, day/month/year, leere Perioden, Zeitzonen-„heute"-Kappe, Zukunftsausweis | `FinanceManager.Tests/Infrastructure/Postings/PostingReconciliationServiceTests.cs` | Kernlogik gegen kontrollierte In-Memory-/SQLite-Daten |
| `fm_postings_aggregate` Happy Path über ein Jahr mit leeren Perioden | `FinanceManager.Tests.Integration/Mcp/McpPostingsAggregateTests.cs` | echtes `tools/call`, Periodenbeginn/Anzahl/Summe/Preliminary, keine Buchungstexte in der Antwort |
| Scope- und Record-Tests | dieselbe Klasse + `McpAccountBalanceHistoryTests.cs` | `(Buchungen, Lesen)` genügt für Aggregation; `(Reports, Lesen)` nicht erforderlich; Saldenverlauf erfordert zusätzlich `(Konten, Lesen)`; record-gefiltertes Konto → Nullperioden ohne Existenz-/Betrags-/Zählwert-Leck (auch nicht leer/nicht-leer-Ableitung); fremdes Konto → Nullperioden |
| Enum-Guards | `FinanceManager.Tests/Architecture/EnumCoverageTests.cs` | exakte Memberlisten der drei neuen Enums |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| etwaige Integrationstests auf `fm_postings_query`-Antwortstruktur | additive Felder — voraussichtlich keine Anpassung nötig; Prüfung im Lauf |

### E2E-Tests (primärer Funktionsnachweis)

Keine UI-E2E-Tests erforderlich: Die Anforderung berührt keinen über UI oder Nutzeraktion erreichbaren Ablauf — reiner MCP-/Backend-Vertrag ohne Oberfläche. Der primäre Funktionsnachweis ist der geforderte echte Protokollaufruf (`tools/call` gegen den live gehosteten Testserver mit Seed-Daten inkl. Domain-Randwerten), den die Integrationstestsuite abdeckt; dies entspricht der Lifecycle-Regel für externe Schnittstellen (echte Protokollaufrufe statt UI-E2E).

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Monatsabstimmung über ein Jahr | MCP-Client ruft `fm_postings_aggregate` mit `accountId`, `from`/`to` über 12 Monate, Defaults | Konto mit >200 Bankpostings inkl. Stornos, vorläufigen und ersetzten vorläufigen Buchungen, Perioden ohne Buchung | `tools/call` → Handler → Service → Antwort | 12 Perioden inkl. leerer mit `periodStart`/`count`/`sumAmount`/`preliminaryCount`/`preliminarySum`; keine Posting-Objekte/Buchungstexte übertragen; keine clientseitige Summierung nötig | Integrationstest, Vergleich gegen unabhängige Kontrollrechnung über Rohpostings |
| 2 | Stornomodi-Matrix | wie 1 mit `reversalMode` `excludeReversalPairs`/`includeAll`/`netted` | kontrollierte Paare: gleiche Periode, periodenübergreifend, unvollständig/anomal | je Modus Antwort vergleichen | definierte Ergebnisse; Summenidentität `excludeReversalPairs`/`netted` bei vollständigen Paaren; `incompleteReversalsDetected: true` bei Resten | Unit- + Integrationstests |
| 3 | Saldenverlauf gegen bekannte Buchungskette | `fm_account_balance_history` | Konto mit Eröffnungsbuchung und Bewegungen über mehrere Perioden, eine zukünftige Buchung | `tools/call` | centgenauer Endsaldo je Periode; Perioden ohne Bewegung behalten Vorsaldo; zukünftige Buchung nicht im „heute"-Endsaldo, separat ausgewiesen; kein Eröffnungssaldofeld | Integrationstest |
| 4 | Berechtigungen | Zugriff ohne `(Reports, Lesen)`; Zugriff mit Record-Filter auf Kontotyp; Zugriff auf fremdes Konto | Access mit eingeschränkten individuellen Scopes | `tools/call` auf beide Tools + `fm_postings_query` | Aggregation funktioniert ohne `(Reports, Lesen)`; Saldenverlauf nur mit `(Konten, Lesen)`; gefilterte/fremde Konten liefern Nullperioden ohne Existenz-/Wert-Leck | Integrationstests |
| 5 | Paging-Vollständigkeit | `fm_postings_query` bei Treffermenge > `take`, kombiniert mit `q`/Datumsfilter und Record-Scope | Konto mit >200 Buchungen, teils filter-passend | Blättern bis `hasMore == false` | vollständige Menge ohne stille Lücke; `totalCount` entspricht effektiver Treffermenge | Integrationstest |

## Offene Punkte

Keine.

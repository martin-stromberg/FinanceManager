# Übersetzte Anforderung: MCP-Abstimmungsaggregation für Bankpostings (Schritt 4 des Meta-Projekts #745)

## Anforderungstyp

`Feature-Wunsch` (mit kleinem Fehlerkorrektur-Anteil an `fm_postings_query`: `totalCount`/`hasMore` fehlen bzw. die Record-Filterung erfolgt nach dem Paging — dieser Teil folgt wegen der Korrektur bestehenden Verhaltens dem reproduzierenden Testansatz).

## Fachliche Zusammenfassung

Implementierung des in GitHub-Issue #739 freigegebenen, eigenständigen abstimmungsorientierten MCP-Lesevertrags für serverseitig aggregierte Bankpostings: ein MCP-Client soll ein Konto mit wenigen kompakten Aufrufen gegen eine externe Bankwahrheit abstimmen können, ohne vollständige Posting-Objekte oder nicht vertrauenswürdige Buchungstexte zu übertragen. Der Vertrag aggregiert nachweislich über wirksame Rohpostings (kein `PostingAggregate`/`Account.CurrentBalance` als Wahrheitsquelle), unterstützt drei Stornomodi, Perioden `day`/`month`/`year`, Datumsart `booking`/`valuta`, inklusive Kalendertage in Benutzerzeitzone sowie einen Saldenverlauf. Ergänzend liefert `fm_postings_query` korrekte Vollständigkeitsmetadaten (`totalCount`, `hasMore`) auf Basis der nach allen fachlichen und Record-Level-Filtern verbleibenden Ergebnismenge.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein lesender MCP-`tools/call` auf ein einzelnes Bankkonto (Pflichtparameter `accountId`) über einen abgefragten Kalenderzeitraum.
- **Auslösende Ereignisse:** Externer MCP-Client-Aufruf (JSON-RPC `tools/call`).
- **Erwartete Wirkung:** Kompakte, vollständige und berechtigungssichere Periodenaggregation (und Saldenverlauf) als strukturierte MCP-Antwort; Monatsabstimmung über ein Jahr ohne vollständige Posting-Objekte und ohne clientseitige Summierung.
- **Umgang mit fehlenden Objekten:** Nicht vorhandenes, fremdes oder record-gefiltertes Konto → Antwort ohne jede Existenz-/Datenoffenbarung (Nullperioden, bestehende 404-/Leermengen-Semantik des MCP). Benutzerzeitzone fehlend/ungültig → UTC-Fallback über `ITimeZoneResolver` (wiederverwenden).
- **Scope-Ausschlüsse:**
  1. Kein `kind`-Parameter (Anwenderentscheidung #739).
  2. Kein neues Eröffnungssaldofeld im Kontomodell; Anfangsbestände ausschließlich als Buchungen (Anwenderentscheidung).
  3. Keine Änderung von Schreibprozessen (Buchung, Storno, Import).
  4. Keine Verwendung des Reportpfads `fm_reporting_aggregate` als fachliche Wahrheitsquelle; `(Reports, Lesen)` ist nicht erforderlich.
  5. Kein stabiler Cursor bei `fm_postings_query` — Offset-Paging mit `totalCount`/`hasMore` reicht aus (Anwenderentscheidung).
  6. Keine UI-Änderung — reiner MCP-/Backend-Vertrag.

## Verbindlicher Vertrag (aus #739, kommentarbasiert bestätigt, und Referenzdefinition Kapitel 8)

- `accountId` benutzer- und datensatzscharf; `from`/`to` inklusive Kalendertage in Benutzerzeitzone.
- `dateKind`: `booking` (Default) | `valuta`.
- `interval`: `month`, `year` verbindlich; `day` wird in diesem Schritt mitgeliefert.
- `reversalMode`: `excludeReversalPairs` (Default, entfernt vollständige Paare inkl. beider Seiten auch über Periodengrenzen hinweg), `includeAll` (ungefiltert), `netted` (Rohsumme inkl. invertierter Storno-Vorzeichen, ohne Paarprüfung).
- Jede Kalenderperiode wird ausgegeben, auch leere (`count = 0`, `sumAmount = 0`); je Periode mindestens `periodStart`, `count`, `sumAmount`, `preliminaryCount`, `preliminarySum`.
- Unvollständige/widersprüchliche Paare werden nicht geraten → `incompleteReversalsDetected: true`.
- Vorläufige Buchungen einbezogen und separat ausgewiesen; ersetzte vorläufige Buchungen folgen der Storno-Paar-Logik.
- Saldenverlauf: reine Posting-Summe ab Datenbeginn; zukünftige Buchungen bei Endsaldo „heute" ausgeschlossen oder separat ausgewiesen; Scopes `(Buchungen, Lesen)` + `(Konten, Lesen)`.
- Buchungsaggregation: Scope `(Buchungen, Lesen)` allein.
- Aggregierte Informationen sind vertraulich: keine Beträge/Zählwerte/Existenz aus nicht lesbaren Datensätzen — weder direkt noch abgeleitet.

## Betroffene Klassen und Komponenten

- Neu: MCP-Tool `fm_postings_aggregate` + `fm_account_balance_history` (Descriptor/Handler in `FinanceManager.Web/Mcp/Tools/`).
- Neu: Application-Vertrag + Infrastructure-Implementierung der Abstimmungsaggregation über Rohpostings.
- Geändert: `FmPostingsQueryHandler`/`IPostingsQueryService` für `totalCount`/`hasMore` und Filter-vor-Paging-Korrektur.
- Geändert: `McpServiceExtensions` (DI-Registrierung), Toolkatalog-Dokumentation.
- Tests: Unit (Aggregationslogik), Integration (echte `tools/call`-Round-Trips inkl. Scopes/Record-Filtern), EnumCoverageTests falls neue Enums.

## Implementierungsansatz

Eigenständiger Anwendungsservice (Service Layer) über wirksame Rohpostings (`AppDbContext.Postings`, `Kind == Bank`), Paarauflösung nach der kanonischen Verknüpfungsstruktur (`ReversedByPostingId`/`ReversalForPostingId`, bidirektional und isoliert) gemäß `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md` Kapitel 8. Keine Abhängigkeit von `PostingAggregate` oder `Account.CurrentBalance`.

## Konfiguration

Keine neuen Konfigurationseinträge.

## Offene Fragen

Keine — alle fachlichen Entscheidungen sind durch #739 (Owner-Kommentare) und die Referenzdefinition getroffen. Die Interpretation von `netted` vs. `includeAll` wird im Plan als Designentscheidung dokumentiert.

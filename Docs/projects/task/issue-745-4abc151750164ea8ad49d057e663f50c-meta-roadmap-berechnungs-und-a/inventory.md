# Bestandsaufnahme: Meta-Projekt #745 — Roadmap Berechnungs- und Aggregationsarchitektur

Analyse des tatsächlichen Repository-Stands für die in `requirement.md` genannten Bereiche Buchungs-/Aggregationskern (#735), Wertpapierpositionsberechnung (#734, #740), FX-Infrastruktur (#741), MCP-Verträge (#737, #739, #742), REST/UI-Konsistenzpfade, Kontoauszug-Entwürfe und Testinfrastruktur. Stand: Branch `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a`, Commit `e1dc59c596a4419472272feb6abf91e4a270330e` (Merge der #740-Umsetzung).

## Zusammenfassung

**Was vorhanden ist:**

- **#740 ist im Stand enthalten:** Der HEAD-Commit ist der Merge der #740-Umsetzung. `SecurityReversalResolver` + `EffectiveSecurityTransactionService` (`IEffectiveSecurityTransactionService`) bilden den gemeinsamen Lade-/Filterweg wirksamer Wertpapiertransaktionen; `ReturnAnalysisService` und `PortfolioAnalysisReportService` nutzen ihn bereits. Die Datenqualitätsdiagnose (`PortfolioDataQualityDto` mit eliminierten Paaren und Inkonsistenzarten) ist Teil des Depotberichts, die Cache-Schemaversion steht auf `"8"`.
- **Buchungspfad transaktional konsistent:** `StatementDraftService.BookAsync` schreibt Buchungen, `PostingAggregates` und `Account.CurrentBalance` in einer Datenbanktransaktion (außer InMemory-Tests). Der Einzelstorno (`PostingReversalService`) ist ebenfalls vollständig transaktional abgesichert inklusive atomarem Claim, Rollback-Reset des Change-Trackers und Cache-Invalidierung.
- **FX-Infrastruktur vollständig vorhanden:** `CurrencyExchangeRate` (globaler Referenzpool, Backup/Restore-fähig), `FxRateService` mit persistentem Zwischenspeicher und Provider-Fill, `FrankfurterFxRateProvider`. Bisheriger einziger fachlicher Verbraucher: `fm_securities_analysis` mit opt-in `includeEurValue`.
- **MCP-Gerüst mit klaren Erweiterungspunkten:** Descriptor/Handler-Muster, Scope-System, Record-Level-Filter, untrusted_data-Konvention (34 von 38 Tool-Dateien), Audit. `fm_statement_draft_edit` existiert bereits mit `updateEntry`/`addEntry`/`deleteEntry`/`resetDuplicate`/`assignAccount` für die Kernfelder.

**Was im Ist-Stand divergiert bzw. fehlt (Bestandsaufnahme, keine Bewertung):**

- **Kontosalden:** `Account.CurrentBalance` wird ausschließlich im Buchungspfad fortgeschrieben. Der Einzelstorno (invertierte Beträge) und die Ersetzung vorläufiger Buchungen (Genullte Beträge) korrigieren den Saldo nicht — die zwei dokumentierten Divergenzquellen aus #735 sind im Code direkt nachvollziehbar. Ein Integritätsmonitor oder automatischer Reconciliationslauf existiert nicht; nur der manuelle `RebuildForUserAsync` gleicht Salden nach.
- **Aggregate:** `PostingAggregateService` ist rein additiv. Die Ersetzung vorläufiger Buchungen hinterlässt die ursprünglich addierten Beträge in den Aggregaten (die Nullung wird nicht nachgetragen), der Storno schreibt invertierte Beträge korrekt nach. Es gibt keine leeren Periodenzeilen, keinen Count, keine Vorläufigkeitsausweisung und keine `day`-Granularität.
- **Zwei inkompatible Positionsbegriffe bei Wertpapieren:** `SecurityService.OpenQuantity` (REST/UI/MCP) ist storno-blind und wertet negative Storno-Mengen betragsmäßig positiv; die Analysekette (FIFO/Rendite/Depotbericht) nutzt die wirksamen Transaktionen des #740-Resolvers. Der Resolver eliminiert nur vollständig konsistente Paare; Paare mit Vorzeichenanomalien werden als Inkonsistenz ausgewiesen, nicht als Ganzes eliminiert. Eine stichtagsbezogene `openQuantity` existiert nicht.
- **FX im Depotbericht fehlt vollständig:** `PortfolioAnalysisReportService` lädt nicht einmal `CurrencyCode` und summiert positionsübergreifend 1:1 über Währungen hinweg. Es gibt keine Währungs-/Kursdatums-/FX-Metadaten in den Berichts-DTOs, keine Staleness-Kennzeichnung in `FxRate` und keinen manuellen Kurseingabe-Mechanismus. Das unbefüllte `Risk`-Objekt wird im DTO mit ausgeliefert.
- **MCP-Lücken:** `fm_postings_query` liefert weder `totalCount` noch `hasMore`, und die Record-Level-Filterung greift erst nach dem Paging. Ein abstimmungsorientierter Aggregationsendpunkt (`fm_postings_aggregate`) und ein Portfolio-Report-Tool existieren nicht. `fm_statement_draft_edit` kann nur Kernfelder editieren — Zuordnungs-/Klassifikationsfelder (Kontakt, Sparplan, Wertpapier, Gebühren/Steuern, Kostenneutralität, Split) sind ausschließlich über den REST-Pfad `SaveEntryAllAsync` erreichbar.
- **REST/UI-Konsistenz:** UI, REST und MCP liefern für Kontosaldo (`CurrentBalance`) und `openQuantity` jeweils denselben Wert — die Konsistenzpfade sind formal einheitlich, basieren aber beide auf den divergenten Berechnungen (Details in `inventory/querschnitt.md`).

**Test-Ausgangszustand:** Alle drei .NET-Suiten vollständig grün — reguläre Tests 3754/3754, Integrationstests 264/264, E2E-Tests 340/340 (jeweils Exit-Code 0, keine Fehlschläge, keine übersprungenen Tests). Node-Skripttests 54/54 nach einmaligem `npm ci` (der erste Lauf scheiterte mit vier Infrastrukturfehlern wegen fehlendem `node_modules` — dokumentiert, kein fachlicher Testfehler). Nachweise: [inventory/tests.md](inventory/tests.md).

## Details

- [Datenmodell](inventory/models.md) — `Posting`, `PostingAggregate`, `Account`, `CurrencyExchangeRate`, `Security`, `StatementDraftEntry`, Portfolio-DTOs
- [Logik](inventory/logic.md) — Buchungs-/Storno-/Ersetzungsprozesse, Aggregatservice, Wertpapierberechnung, FX, Portfoliobericht, Kontoauszug-Entwürfe, MCP-Struktur
- [Interfaces](inventory/interfaces.md) — Service- und MCP-Verträge, REST-Endpunkte
- [Enums](inventory/enums.md) — Buchungs-, Wertpapier-, Inkonsistenz- und Aggregations-Enums
- [Querschnitt](inventory/querschnitt.md) — divergente Salden-, Aggregations-, Storno-, Positions-, FX- und Portfolio-Berechnungspfade mit Fundstellen
- [Tests](inventory/tests.md) — Test-Ausgangszustand, relevante Testklassen, Ausführungsnachweise

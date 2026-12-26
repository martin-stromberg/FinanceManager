# Bestandsaufnahme: Buchungs-, Salden- und Aggregatfortschreibung

Diese Bestandsaufnahme dokumentiert den im Repository vorgefundenen Ist-Zustand des Buchungskerns bezogen auf Schritt 2 des Meta-Projekts #745 / Issue #735: Buchung, Storno, Preliminary-Ersetzung, SavingsPlan-Istmeldung, Periodenaggregate, `Account.CurrentBalance`, Lesepfade und vorhandene Tests. Sie enthält keine Umsetzungsplanung.

## Zusammenfassung

- `Account.CurrentBalance` ist ein persistiertes Feld der Entität `Account` und wird über `AdjustBalance(decimal delta)` rein additiv verändert. Es ist in den Backup-DTOs vollständig abgebildet; eine Schemaänderung ist im Ist-Bestand nicht erkennbar.
- `Posting` trägt bereits alle für die Untersuchung relevanten Zustände: `Amount`, `OriginalAmount`, `IsPreliminary`, Gruppenbezug und bidirektionale Storno-Verknüpfungen. `ZeroAmount` kann den Betrag unter Erhalt des Originalbetrags nullen, verändert aber weder Aggregate noch Kontosalden.
- `PostingAggregate` speichert additive Periodensummen je `PostingKind`, Zielreferenz, Periode, Periodenstart und `AggregateDateKind` (Booking/Valuta). `PostingAggregateService.UpsertForPostingAsync` ist rein additiv und ignoriert Postings mit `Amount == 0m` vollständig.
- Die normale Kontoauszugbuchung erzeugt neue Postings, ruft deren Aggregat-Upserts und passt den Kontosaldo innerhalb der relationalen `BookAsync`-Transaktion an. Mehrere `SaveChangesAsync`-Aufrufe bleiben durch die äußere Transaktion bis zum gemeinsamen Commit unendgültig; ein vorhandener Rollbacktest belegt das für einen Attachment-Fehler.
- `PostingReversalService.ReversePostingAsync` erzeugt fachlich korrekt invertierte Reversal-Postings und ruft deren Aggregat-Upserts innerhalb der Storno-Transaktion auf. Der Service verändert `Account.CurrentBalance` jedoch nicht; der gespeicherte Kontosaldo bleibt daher nach erfolgreichem Storno im Ist-Zustand unverändert.
- Die Storno-Transaktion besitzt bereits relationale Nebenläufigkeits- und Rollback-Absicherung: guarded Updates gegen gleichzeitige Doppelstornos, Change-Tracker-Snapshot/Reset und dateibasierte SQLite-Tests für Abbruch und konkurrierende Ausführung.
- Bei der Ersetzung vorläufiger Buchungen werden Originalposting und Marker-Reversal jeweils auf `Amount == 0m` gesetzt bzw. mit `Amount == 0m` erzeugt. Weil der Aggregatservice Nullbeträge ignoriert, wird der ursprünglich addierte vorläufige Betrag nicht wieder aus den Aggregaten entfernt. Auch der beim vorläufigen Bankposting erfolgte Saldenbeitrag wird nicht invertiert.
- `SavingsPlanService.ReportActualBalanceAsync` erzeugt ein korrekt markiertes SavingsPlan-Korrekturposting ohne Konto Bezug. Es wird zuerst das Posting gespeichert und erst danach optional das Aggregat in einem zweiten `SaveChangesAsync` gespeichert; eine übergreifende Transaktion ist im Methodenrumpf nicht vorhanden.
- `PostingAggregateService.RebuildForUserAsync` kann Aggregate und Kontosalden aus Rohpostings vollständig neu aufbauen. Dieser Rebuild ist ein vorhandener Reparaturpfad und kaschiert im Ist-Zustand die fehlerhaften Fortschreibungswege, ist aber keine Normalvoraussetzung der einzelnen Mutationen.
- UI-Kontenübersicht, UI-Kontodetail und MCP-Kontosicht lesen nachweisbar denselben persistierten `Account.CurrentBalance` über `AccountService` bzw. dieselben DTO-Werte. Es existiert kein separater MCP-eigener Summierungspfad für den Kontosaldo.
- Die Detailansicht nutzt zusätzlich `PostingTimeSeriesService.GetMonthlySplitAsync` für Monatsvergleiche aus Rohpostings; dieser Pfad verändert nichts an der Saldenquelle der Übersicht/Detaildarstellung.
- Vorhandene Tests decken Storno-Verknüpfungen, Gruppenregeln, Owner-Prüfungen, Concurrency, Rollback des Storno-Zustands, Preliminary-Flags/Nullung, additive Aggregat-Upserts und reale MCP-/Browser-Stornopfade ab. Sie assertieren im Ist-Zustand keine Kontosalden oder persistierten Aggregatendwerte nach Storno bzw. Preliminary-Ersetzung.
- Es wurde kein vorhandener Test gefunden, der die massenhafte Rückabwicklung vieler Buchungen — insbesondere 82 Buchungen vom 29.05.2026 — gegen Rohsumme, `Account.CurrentBalance` und Periodenaggregate abgleicht.

## Details

- [Persistierte Modelle](inventory/models.md) — `Account`, `Posting`, `PostingAggregate`, Backup-Abbildung und relevante Entitätsmethoden.
- [Enums](inventory/enums.md) — Posting-, Aggregat-, SavingsPlan- und Security-Enums mit ihren vorhandenen Werten und Bedeutungen.
- [Interfaces und Contracts](inventory/interfaces.md) — vorhandene Serviceverträge der Buchungs-, Storno-, Aggregat-, Konto- und MCP-nahen Pfade.
- [Storno- und Aggregatlogik](inventory/logic-reversal-aggregates.md) — detaillierte Ablauf- und Transaktionsanalyse von `PostingReversalService` und `PostingAggregateService` einschließlich Concurrency-/Rollback-Verhalten.
- [StatementDraft-Buchungslogik](inventory/logic-statementdraft.md) — Kontoauszugbuchung, Transaktionsklammer, Preliminary-Ersetzung, Nullungsmechanik und Zusammenhang mit Massenbuchung.
- [SavingsPlan-Istmeldung](inventory/logic-savings.md) — genaue Speicherfolge von `ReportActualBalanceAsync`, erzeugte Postingdaten, Aggregatwirkung und fehlende Transaktionsklammer.
- [Lesepfade des Kontosaldos](inventory/readpaths.md) — Datenfluss des persistierten `CurrentBalance` über Service, REST, API-Client, ViewModels/Razor und MCP sowie die getrennten Rohposting-Monatsaggregate.
- [Tests und Testinfrastruktur](inventory/tests.md) — vorhandene Testklassen, Testmethoden, Hilfsmethoden, Provider-/Transaktionsaussagekraft und nicht abgedeckte Konsistenzaspekte.

## Für die Anforderung besonders relevante Ist-Befunde

| Bereich | Ist-Befund | Zentrale Detaildatei |
|---|---|---|
| Einzelstorno | Reversal-Postings tragen invertierte Vorzeichen; Aggregat-Upserts laufen transaktional; `Account.CurrentBalance` wird nicht angepasst. | `inventory/logic-reversal-aggregates.md` |
| Preliminary-Ersetzung | Original und Marker haben nach der Nullung Betrag 0; Nullbeträge erzeugen kein Aggregatdelta; kein invertierter Saldenausgleich erfolgt. | `inventory/logic-statementdraft.md` |
| SavingsPlan-Istmeldung | Posting und Aggregat werden in getrennten `SaveChangesAsync`-Schritten ohne eigene übergreifende Transaktion gespeichert. | `inventory/logic-savings.md` |
| Rohsummen-/Saldenwahrheit | Der manuelle Rebuild summiert wirksame Bankpostings inklusive ihrer gespeicherten Vorzeichen und schreibt daraus `Account.CurrentBalance`; er kann fehlerhafte Schreibpfade nachträglich kaschieren. | `inventory/logic-reversal-aggregates.md` |
| Lesepfade | UI-Übersicht, UI-Detail und MCP lesen denselben persistierten Saldo; Inkonsistenzen entstehen daher nicht durch getrennte Leselogik, sondern durch fehlerhafte Fortschreibung des persistierten Werts. | `inventory/readpaths.md` |
| Testabdeckung | Fachliche Storno- und Buchungstests sind umfangreich vorhanden; Salden- und Aggregatendwerte der kritischen Mutationen sind nicht abgedeckt. | `inventory/tests.md` |

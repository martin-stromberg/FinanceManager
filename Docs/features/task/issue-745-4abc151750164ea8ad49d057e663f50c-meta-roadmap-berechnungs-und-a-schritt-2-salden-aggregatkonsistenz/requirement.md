# Übersetzte Anforderung

## Anforderungstyp

**Fehlerbericht / Defect.** Die Produkt- und Scope-Entscheidungen aus Issue #735 sowie Schritt 2 des Meta-Projekts #745 sind bereits freigegeben; es verbleiben keine fachlichen Klärungspunkte.

## Fachliche Zusammenfassung

Der Buchungskern ist so zu korrigieren, dass jede fachlich wirksame Geldbuchungsmutation Buchungsdaten, `Account.CurrentBalance` und alle abgeleiteten Periodenaggregate in derselben Datenbanktransaktion konsistent fortschreibt. Dies gilt für Buchung, Einzelstorno, wiederholte Storno-/Neubuchungsketten, massenhafte Rückabwicklungen — insbesondere das bekannte Szenario von 82 Buchungen vom 29.05.2026 — und die Ersetzung vorläufiger Buchungen. `Account.CurrentBalance` ist der aktuelle, nicht stichtagsgefilterte Kontosaldo nach Banking-Konvention; auf der Geldseite ist die Rohsumme inklusive invertierter Storno-Vorzeichen die kanonische Wahrheit. Ein manueller Rebuild darf niemals Voraussetzung für einen korrekten Saldo sein. UI-Kontenübersicht, UI-Kontodetail und die vorhandene MCP-Kontosicht müssen denselben persistenten Saldo liefern.

## Gesicherte Fehlerbilder

1. `PostingReversalService.ReversePostingAsync` erzeugt Stornopostings mit invertiertem Vorzeichen und aktualisiert Periodenaggregate innerhalb der Stornierungstransaktion, passt `Account.CurrentBalance` jedoch nicht an. Der gespeicherte Kontosaldo bleibt daher nach Stornos veraltet.
2. Beim Ersetzen vorläufiger Buchungen setzt `StatementDraftService` die ursprünglichen vorläufigen Postings auf Betrag 0 und erzeugt Marker mit Betrag 0. `PostingAggregateService.UpsertForPostingAsync` ignoriert Betrag 0 und ist rein additiv; der ursprünglich addierte vorläufige Betrag bleibt deshalb in Aggregaten und `Account.CurrentBalance` erhalten.
3. `SavingsPlanService.ReportActualBalanceAsync` speichert das Korrekturposting und das Aggregat in getrennten Speicherschritten ohne übergreifende Transaktion. Ein Abbruch zwischen diesen Schritten kann persistent divergente Daten erzeugen.
4. `PostingAggregateService.RebuildForUserAsync` berechnet Aggregate und Kontosalden aus Rohpostings neu und kaschiert dadurch die fehlerhaften Schreibpfade, ohne sie zu korrigieren.

## Betroffene Klassen und Komponenten

### Logikklassen / Services

- `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` — Storno-Mutation, Transaktionsgrenze, Aggregatfortschreibung; fehlende Saldenfortschreibung.
- `FinanceManager.Infrastructure/Statements/StatementDraftService.cs` und `StatementDraftService.Preliminary.cs` — Buchungspfad, Ersetzung vorläufiger Buchungen, Nullung vorläufiger Postings, bestehende Buchungstransaktion.
- `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs` und `FinanceManager.Application/Aggregates/IPostingAggregateService.cs` — additive Aggregatfortschreibung; erforderliche Erweiterung für negative Betragsdeltas beim Nullsetzen vorläufiger Postings.
- `FinanceManager.Infrastructure/Savings/SavingsPlanService.cs` — `ReportActualBalanceAsync` mit bislang nicht atomarer Posting-/Aggregatspeicherung.
- Interne Hilfslogik für Kontosalden-Deltas, falls zur Vermeidung doppelter Saldenlogik eingeführt (voraussichtlich in `FinanceManager.Infrastructure`).

### Datenmodellklassen / bestehende Persistenz

- `FinanceManager.Domain/Accounts/Account.cs` — `CurrentBalance`, `AdjustBalance(decimal delta)`; kein neues persistiertes Feld erforderlich.
- `FinanceManager.Domain/Postings/Posting.cs` — `Amount`, `OriginalAmount`, `ZeroAmount`, Storno-Verlinkungen; kein Schemaänderungsbedarf erkennbar.
- `FinanceManager.Domain/Postings/PostingAggregate.cs` — Periodenaggregat; kein Schemaänderungsbedarf erkennbar.

### Lesende Oberflächen zur Abnahme

- UI-Bankkontenübersicht (`/list/accounts`) und UI-Kontodetail (`/card/accounts/{id}`) über die bestehenden Account-ViewModels.
- Bestehende REST-Account-Endpoints als technische Datenquelle der UI.
- MCP `fm_accounts_overview` (`FinanceManager.Web/Mcp/Tools/FmAccountsOverviewTool.cs`) als bestehender Kontosaldo-Lesepfad. Keine MCP-Vertragserweiterung.

### Tests

- `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests*.cs` — Salden- und Aggregatkorrektheit nach Einzelstorno, Storno-/Neubuchungskette, Massenstorno von 82 Buchungen und Abbruch/Rollback.
- `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs` — Ersetzung vorläufiger Buchungen ohne doppelte oder fehlende Salden-/Aggregatbeträge.
- `FinanceManager.Tests/Savings/SavingsPlanServiceActualReportTests.cs` — atomare Speicherung bzw. vollständiger Rollback bei erzwungenem Aggregatfehler.
- `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs` oder ein benachbarter MCP-Integrationstest — MCP-Saldo nach produktivem Storno.
- `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` oder ein benachbarter E2E-Test — reale Browser-Persistenz und Übereinstimmung von UI-Übersicht und UI-Detail.

## Implementierungsansatz

- Für normale Stornos werden die invertierten Bankbeträge der erzeugten Stornopostings innerhalb derselben Transaktion auf die betroffenen `Account.CurrentBalance`-Werte angewendet. Die Rohsumme der Bankpostings inklusive invertierter Stornos bleibt damit die fachliche Wahrheit.
- `IPostingAggregateService` erhält voraussichtlich eine deltaorientierte Ergänzung, mit der eine Betragsänderung eines bestehenden Postings als positiver oder negativer Aggregatbeitrag fortgeschrieben werden kann. Beim Ersetzen vorläufiger Buchungen wird vor bzw. zusammen mit dem Nullsetzen des Originalpostings der negative ursprüngliche Betrag als Aggregatdelta gebucht; für Bankpostings wird zusätzlich `Account.CurrentBalance` um denselben negativen Delta angepasst.
- Die Ersetzung vorläufiger Buchungen bleibt Teil der bestehenden `StatementDraftService.BookAsync`-Transaktion. Finale Buchungen desselben Buchungslaufs fügen anschließend ihre eigenen Beträge hinzu, sodass weder vorläufige noch finale Beträge doppelt oder fehlend enthalten sind.
- `SavingsPlanService.ReportActualBalanceAsync` fügt Posting und Aggregat in einer einzigen relationalen Datenbanktransaktion bzw. einem einzigen Speichervorgang innerhalb dieser Transaktion ein. Bei einem Fehler bleibt kein persistentes Teilposting ohne Aggregat und kein Aggregat ohne Posting zurück.
- Bestehende Buchungspfade, die bereits Postings, Salden und Aggregate transaktional fortschreiben, bleiben funktional unverändert und dienen als Referenzverhalten.
- Es wird kein Integritätsmonitor, kein Deployment-Reconciliationslauf und keine Schema- oder Datenmigration eingeführt.

## Konfiguration

Keine neue Konfiguration. Die Konsistenzgarantie ist verbindlich und nicht abschaltbar.

## Verbindliche Abnahmekriterien

1. Buchung → Storno → Neubuchung: Kontosaldo und relevante Periodenaggregate sind nach jedem Schritt ohne manuellen Rebuild korrekt.
2. Eine Massen-Rückabwicklung von 82 Buchungen erzeugt keine divergierenden persistenten Salden oder Aggregate.
3. Die Ersetzung vorläufiger Buchungen erzeugt weder doppelte noch fehlende Beträge in `Account.CurrentBalance` oder Aggregaten.
4. Erzwungene Abbrüche zwischen relevanten Speicherschritten hinterlassen keine persistent teilaktualisierten Salden oder Aggregate.
5. UI-Übersicht, UI-Kontodetail und MCP liefern bei denselben Testdaten denselben aktuellen Kontosaldo.
6. Die Rohsummen-Semantik einschließlich invertierter Storno-Vorzeichen ist durch Regressionstests belegt.

## Verbindliche Nicht-Ziele / Scope-Ausschlüsse

- Kein Integritätsmonitor und kein einmaliger Deployment-Reconciliationslauf; beides ist Schritt 3 des Meta-Projekts.
- Keine Wertpapier-Mengenkorrektur aus #734/#740 und keine Änderung der dortigen Paar-/FIFO-Semantik.
- Keine serverseitige Abstimmungs-/Aggregations-API aus #739.
- Keine MCP-Query-Erweiterung und kein neuer MCP-Vertrag.
- Keine Änderung realer Benutzerdaten und keine Datenmigration.
- Kein Merge, Push oder Pull Request; kein Closing-Keyword für #735 in Commit-Messages.
- Keine Änderungen an `_scratchpad`.

## Offene Fragen

Keine. Die Saldosemantik, die kanonische Rohsummen-Wahrheit, die strikte Transaktionalität und die Scope-Ausschlüsse sind durch den freigegebenen Projektauftrag bereits entschieden.

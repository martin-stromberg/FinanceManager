# Übersetzte Anforderung

Quelle: GitHub-Issue #708 „fix: Wertpapier-Statistikcache wird beim Buchen nicht selektiv invalidiert". Die im Issue offene Scope-Frage zum Storno-Pfad wurde vom Anwender verbindlich entschieden: **Auch der Storno-Pfad invalidiert den wertpapierbezogenen Return-/Statistik-Cache.**

## Anforderungstyp

Bugfix (Fehlerbehebung an bestehendem Verhalten, kein neues Feature).

## Ziel

Beim Buchen von Kontoauszugpositionen mit Wertpapierbezug — und ebenso beim Storno solcher Buchungen — wird der wertpapierbezogene Return-/Statistik-Cache (`IReturnAnalysisService.InvalidateCacheAsync(securityId, ownerUserId)`) für jedes betroffene Wertpapier selektiv invalidiert, sodass das Bestands-KPI-Panel der Wertpapierdetailansicht ohne manuellen Cache-Reset die korrekten Daten anzeigt. Die Invalidierung erfolgt ausschließlich selektiv pro `securityId`/`ownerUserId`; ein unselektiver Global-Reset ist nicht das Normalverhalten, und unbeteiligte Wertpapier-Caches bleiben erhalten. Das bestehende Invalidierungsverhalten des separaten Portfolio-Analysis-Report-Caches bleibt unverändert zusätzlich bestehen.

## Hintergrund / Fehlerbild

- Bei einem Wertpapier war in einer Buchung für einen Verkauf aller Anteile fälschlich **Kauf** statt Verkauf eingestellt; dadurch wurde die Bestandsmenge falsch.
- Die falsche Buchung wurde storniert und die korrigierte Kontoauszugposition erneut gebucht.
- Das Bestands-KPI-Panel der Wertpapierdetailansicht zeigte weiterhin die falsche (alte) Menge.
- Erst ein manueller globaler Cache-Reset in den Einstellungen korrigierte die Anzeige — ein solcher manueller Eingriff darf nicht erforderlich sein.

## Verarbeitungseinheit

- Buchung von Kontoauszugpositionen in `StatementDraftService` (`FinanceManager.Infrastructure/Statements/StatementDraftService.cs`) — vollständiges Buchen eines Entwurfs sowie partielles Buchen einzelner Entwurfszeilen.
- Storno-Pfad in `PostingReversalService` (`FinanceManager.Infrastructure/Postings/PostingReversalService.cs`) — verbindlich im Scope.
- Selektiver Invalidierungsvertrag: `IReturnAnalysisService.InvalidateCacheAsync(Guid securityId, Guid ownerUserId)` (`FinanceManager.Application/Securities/ReturnAnalysis/IReturnAnalysisService.cs`), Implementierung in `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs`.

## Auslösende Ereignisse

- Vollständiges Buchen eines Kontoauszug-Entwurfs mit Wertpapierbezug → Invalidierung des Return-Caches jeder enthaltenen `SecurityId` genau einmal (bei mehreren betroffenen Wertpapieren je Wertpapier einmal).
- Partielles Buchen einer einzelnen Entwurfszeile mit Wertpapierbezug → Invalidierung des Return-Caches der betroffenen `SecurityId`.
- Storno von Buchungen mit Wertpapierposten → Invalidierung des Return-Caches des betroffenen Wertpapiers (verbindlich im Scope).
- Buchungen ohne Wertpapierbezug → keine Invalidierung eines Wertpapier-Return-Caches.

## Erwartete Wirkung

1. Nach dem (korrigierten) Buchen einer Kontoauszugposition mit Wertpapierbezug zeigt die Wertpapierdetailansicht ohne manuellen Cache-Reset die aktuelle Bestandsmenge.
2. Die selektive Invalidierung deckt neben der Bestandsmenge alle übrigen Return-KPIs, KPI-Breakdowns, Sparkline-, Performance-, Cashflow- und Benchmark-Ergebnisse desselben Wertpapiers ab — entsprechend dem bestehenden Vertrag von `InvalidateCacheAsync(securityId, ownerUserId)`.
3. Nach einem Storno mit Wertpapierposten ist der Return-/Statistik-Cache des betroffenen Wertpapiers ebenfalls invalidiert.
4. Caches anderer (unbeteiligter) Wertpapiere bleiben nachweislich erhalten — keine versteckte globale Invalidierung.
5. Die bestehende Invalidierung des Portfolio-Analysis-Report-Caches (`InvalidatePortfolioAnalysisReportCacheAfterBookingAsync` / `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync`) bleibt unverändert zusätzlich bestehen — diese ist ein separater Cache und darf nicht mit dem Return-/Statistik-Cache verwechselt werden.

## Akzeptanzszenarien

### Happy Path: Korrigierte Buchung aktualisiert Bestandsanzeige

Eine Wertpapierbuchung mit falscher Transaktionsart (Verkauf aller Anteile fälschlich als Kauf) wird storniert und die korrigierte Kontoauszugposition erneut mit Wertpapierbezug gebucht. Beim Öffnen der Wertpapierdetailansicht zeigt das Bestands-KPI-Panel die korrekte aktuelle Menge — ohne manuellen Cache-Reset.

### Vollständiges Buchen eines Entwurfs

Beim vollständigen Buchen eines Entwurfs mit mehreren wertpapierbezogenen Zeilen wird der Return-Cache jeder enthaltenen `SecurityId` genau einmal invalidiert (keine Doppel-Invalidierung bei mehreren Zeilen desselben Wertpapiers).

### Partielles Buchen einer Entwurfszeile

Beim partiellen Buchen einer einzelnen Entwurfszeile mit Wertpapierbezug wird der Return-Cache genau der betroffenen `SecurityId` invalidiert.

### Storno mit Wertpapierposten

Nach einem Storno, das Wertpapierposten betrifft, ist der Return-/Statistik-Cache des betroffenen Wertpapiers invalidiert; anschließende KPI-/Bestandsabfragen liefern aktuelle Werte.

### Negativfall: Buchung ohne Wertpapierbezug

Beim Buchen von Kontoauszugpositionen ohne Wertpapierbezug wird kein Wertpapier-Return-Cache invalidiert.

### Selektivität: Unbeteiligte Wertpapiere

Caches anderer Wertpapiere desselben Benutzers bleiben bei allen Invalidierungsereignissen nachweislich erhalten; es findet kein versteckter Global-Reset statt. Der globale Benutzer-Reset (`DELETE /api/securities/return-cache` / `Securities_ResetReturnCacheAsync`) bleibt eine manuelle Option und ist nicht die normale fachliche Lösung.

### Regressionstest

Ein Regressionstest stellt einen veralteten Return-/Statistik-Cache für das betroffene Wertpapier nach und schlägt vor der Implementierung fehl; nach der Implementierung besteht er.

## Scope-Ausschlüsse

- Kein unselektiver Global-Reset als Normalverhalten.
- Keine Entfernung oder Abschwächung der bestehenden Portfolio-Analysis-Report-Cache-Invalidierung.
- Keine Änderung am Invalidierungsvertrag oder an der Implementierung der selektiven Invalidierung in `ReturnAnalysisService` selbst (der Baustein existiert bereits und wird nur ausgelöst); der vorhandene Endpunkt `DELETE /api/securities/{id}/return-cache` bleibt unverändert.

## Offene Punkte der Issue-Beschreibung — Klärung

1. **Storno-Pfad (`PostingReversalService`):** Verbindlich vom Anwender entschieden — **ja**, der Storno-Pfad invalidiert denselben wertpapierbezogenen Return-/Statistik-Cache und ist im selben Issue im Scope.
2. **Abdeckung aller Return-KPIs:** Gemäß bestehendem `InvalidateCacheAsync(securityId, ownerUserId)`-Vertrag sind neben der Bestandsmenge auch KPI-Breakdowns, Sparkline-, Performance-, Cashflow- und Benchmark-Ergebnisse desselben Wertpapiers durch dieselbe selektive Invalidierung abgedeckt; dies ist in der Implementierung zu verifizieren.

## Bereits vorhandene Bausteine (Ausgangslage)

- `IReturnAnalysisService.InvalidateCacheAsync(Guid securityId, Guid ownerUserId)` invalidiert selektiv ein Wertpapier für einen Benutzer.
- `DELETE /api/securities/{id}/return-cache` nutzt diesen Mechanismus bereits.
- `StatementDraftService.InvalidatePortfolioAnalysisReportCacheAfterBookingAsync(...)` bzw. `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync(ownerUserId, ct)` invalidiert den separaten Portfolio-Analysis-Report-Cache bereits beim Buchen.

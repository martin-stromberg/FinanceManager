# Plan-Check: Wertpapier-Statistikcache beim Buchen und Storno selektiv invalidieren

Geprüft: `plan.md` gegen `requirement.md`, `inventory.md` und den realen Produktivcode (Branch `task/issue-708-...`). Alle zentralen technischen Behauptungen des Plans wurden belegbasiert im Code verifiziert.

## Verifizierte Schlüsselbehauptungen (Belege)

| Behauptung im Plan | Beleg im Code | Ergebnis |
|--------------------|---------------|----------|
| `FifoCostBasisCalculator.ProcessBuy` ignoriert negative/`0`-Mengen eines `Buy`-Postens | `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs` Zeilen 128–142 (`if (quantity <= 0m) ... return;`) | bestätigt |
| `ProcessSell` nutzt `Math.Abs(tx.Quantity)` — ein Storno-Gegenposten eines Verkaufs (positiv negierte Quantity) würde ohne Filter als **zweiter** Verkauf doppelt zählen | `FifoCostBasisCalculator.cs` Zeile ~164 | bestätigt — zentraler Beleg für die Notwendigkeit der Filterung |
| `Posting.ZeroAmount()` nullt nur den Amount, **nicht** die Quantity | `FinanceManager.Domain/Postings/Posting.cs` Zeilen 495–507 | bestätigt |
| Vorläufige Ersetzung erzeugt Marker-Gegenposten mit `amount: 0m`, `quantity: null`, Verknüpfung via `SetReversedBy`/`SetReversalFor` | `FinanceManager.Infrastructure/Statements/StatementDraftService.Preliminary.cs` (`ReversePreliminaryPostingsAsync`) | bestätigt — rechnerische Aufhebung für dieses Muster tatsächlich unmöglich |
| Produktiver Storno erzeugt Gegenposten mit negiertem Amount und negierter Quantity | `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` Zeilen 220–240 (`CreateReversalPosting`) | bestätigt |
| `LoadPostingsAsync` hat aktuell keinen Reversal-Filter; alle KPI-Pfade lesen darüber | `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs` Zeilen 1272–1297; Aufrufe an Zeilen 189, 326, 355, 474, 612 | bestätigt — zentrale Filterung wirkt tatsächlich für Summary, Breakdowns, Sparkline, Performance, Cashflows, Benchmark |
| `ReversePreliminaryPostingsAsync` wird nur bei nicht-vorläufigen Entwürfen vor der Buchung aufgerufen | `StatementDraftService.cs` Zeilen 2487–2489 | bestätigt |
| Security-Postings werden ohne `AccountId` angelegt (Test-Realismusannahme) | `StatementDraftService.cs` Zeilen 2574, 2917 | bestätigt |
| Commit erfolgt in `BookAsync` nach Rücklauf von `BookCoreAsync`; InMemory-Sonderpfad ohne Transaktion existiert | `StatementDraftService.cs` Zeilen 2356–2371 | bestätigt — Invalidierung nach Commit bzw. nach Rücklauf ist wie geplant umsetzbar |
| `allPostings` steht im Storno nach dem Commit weiter zur Verfügung; bestehende Portfolio-Cache-Invalidierung sitzt bereits nach `CommitAsync` | `PostingReversalService.cs` Zeilen 82–117 | bestätigt |
| `InvalidateCacheAsync(Guid securityId, Guid ownerUserId)` existiert; DI-Registrierung scoped vorhanden | `IReturnAnalysisService.cs` Zeile 118; `ServiceCollectionExtensions.cs` Zeile 170 | bestätigt — optionale Konstruktorparameter werden produktiv automatisch versorgt |
| `BookingResult.Success` existiert als Erfolgsgate | `FinanceManager.Shared/Dtos/Statements/BookingResult.cs` Zeile 13 | bestätigt |
| Report-Bereich behandelt Reversals bereits gesondert (Konsistenzlücke im Return-Bereich) | `ReportProjectionEventLoader.cs` Zeile 298 (`IsReversal` in Projektion) | bestätigt |
| Integrations-Testinfrastruktur (`FinanceManager.Tests.Integration/ApiClient`) existiert | Verzeichnis mit zahlreichen `ApiClient*Tests.cs` vorhanden | bestätigt |

## Prüffragen im Einzelnen

### 1. Erfüllt der Plan alle Akzeptanzszenarien?

Ja, lückenlos:

- **Happy Path (korrigierte Buchung aktualisiert Bestandsanzeige):** E2E-Regressionstest `Securities_GetReturnSummaryAfterRebooking_WhenCacheWasPrimed_DoesNotReturnStaleSharesHeld` plus „Fachlicher Korrekturfluss" im Plan.
- **Vollständiges Buchen / Deduplizierung:** zwei dedizierte Mock-Verify-Tests inkl. Mehrere-Wertpapiere-Fall.
- **Partielles Buchen:** eigener Test, der zusätzlich die Nicht-Invalidierung ungebuchter Zeilen prüft.
- **Storno:** zwei Tests (mit/ohne Security), dedupliziert über Trade/Fee/Tax.
- **Negativfall ohne Wertpapierbezug:** für Buchung und Storno je ein Test.
- **Selektivität unbeteiligter Wertpapiere:** exakte Mock-Verifikationen (`Times.Once`/`Times.Never`, kein `InvalidateAllUserCachesAsync`) plus bestehende Präfix-Tests der Cache-Rohmechanik — kombinierter Nachweis ist auf beiden Ebenen schlüssig.
- **Regressionstest rot vor Implementierung:** Umsetzungsschritt 1 vor jeder Produktivcodeänderung.

### 2. Red-first-Vorgehen ab erstem Implementierungsdurchlauf konkret genug?

Ja. Schritt 1 erzwingt den roten HTTP-End-to-End-Test **vor** jeder Produktivcodeänderung; Schritt 2 (Filter) und Schritt 4 (Interaktionstests) folgen jeweils dem Rot-zuerst-Muster mit benannten Testklassen und gezielter Ausführung. Schritt 7 verlangt ausdrücklich, dass der E2E-Test ohne Teständerung grün wird. Die Reihenfolge ist stimmig: Der E2E-Test bleibt nach Schritt 2 garantiert rot (ohne Invalidierung bleibt der geprimte Cache stehen), kann also nicht versehentlich „zu früh" grün werden.

### 3. Buchung vollständig/partiell, Split-Drafts, vorläufige Ersetzung, Storno — korrekt und realistisch?

Ja. Alle vier Pfade sind im Code verifiziert und die Mechanik (operation-lokale `HashSet<Guid>`-Sammlung, Rekursionsweitergabe, Erfolgsgate) ist technisch realistisch: vollständig und partiell laufen über denselben `BookCoreAsync`-Pfad; die Split-Rekursion hat bereits einen Parameter-Durchreiche-Mechanismus (`visited`); `ReversePreliminaryPostingsAsync` lädt mit `allGroupPostings` bereits alle Postings der Gruppen inklusive der Security-Postings ohne `AccountId` — die geplante ID-Sammlung greift damit ohne neue Queries.

### 4. Zentrale Reversal-Filterung in `LoadPostingsAsync` — notwendig, nicht überbordend?

**Notwendig — hart belegt:** Ohne Filter kann das Akzeptanzszenario rechnerisch nicht erfüllt werden. Im Fehlerbild (Verkauf fälschlich als Kauf, dann Storno) sieht FIFO ohne Filter: Kauf 10, Kauf 10, Storno-Gegenkauf −10 — Letzterer wird von `ProcessBuy` wegen `quantity <= 0` **ignoriert** (Zeile ~137), der Fehlbestand von 20 bliebe trotz korrekter Invalidierung bestehen. Umgekehrt würde bei einem stornierten Verkauf der Gegenposten durch `Math.Abs` in `ProcessSell` als zweiter Verkauf doppelt zählen. Für die vorläufige Ersetzung ist eine rechnerische Aufhebung generell unmöglich (Quantity bleibt am Original, Marker-Gegenposten trägt `quantity: null`).

**Nicht überbordend:** Die Filterung entspricht exakt der Storno-Semantik (Storno = fachliches Rückgängigmachen), betrifft ausschließlich stornierte Paare, schließt eine dokumentierte Konsistenzlücke zum Report-Bereich und wirkt zentral für alle Return-KPIs. Die Änderung historischer KPIs für bereits stornierte Buchungen ist im Plan transparent als beabsichtigte fachliche Wirkung deklariert (Seiteneffekte). Die Scope-Klärung ist zudem sauber vom ausgeschlossenen Invalidierungsvertrag abgegrenzt: `InvalidateCacheAsync` und die Reset-Endpunkte bleiben unverändert; geändert wird nur die Berechnungsselektion — das ist kein Verstoß gegen die Scope-Ausschlüsse der Anforderung, die sich auf den Invalidierungsbaustein beziehen.

### 5. Transaktions-/Commit-Zeitpunkt, Selektivität, Deduplizierung, Owner-/Security-Zuordnung?

Korrekt geplant: Invalidierung erst nach `CommitAsync` bzw. nach erfolgreichem InMemory-Rücklauf und nur bei `Success == true`; Deduplizierung natürlich per `HashSet`; `ownerUserId`/`userId` ausschließlich serverseitig aus dem autorisierten Aufrufkontext; keine neuen clientseitigen Parameter. Der Ownership-Join in `LoadPostingsAsync` bleibt unverändert. Keine neuen persistierten Felder — Backup-/Migrationsausschluss korrekt (`ReversedByPostingId`/`ReversalForPostingId` sind bereits persistierte, in EF abfragbare Felder).

### 6. Reale End-to-End-Abnahme und UI-E2E-Verzicht korrekt begründet?

Ja. Es gibt keine neue oder geänderte Benutzerinteraktion — ein Playwright-Test hätte kein unterscheidbares UI-Verhalten. Die reale Abnahme ist wegen Singleton-Cache, DI-Verdrahtung der optionalen Abhängigkeit und echter Transaktionen dennoch nötig und mit der vorhandenen `TestWebApplicationFactory`-Infrastruktur realistisch; der Verzicht auf Browser-E2E ist damit fachlich sauber begründet.

### 7. Scope-Ausschlüsse konsistent, `Offene Punkte` leer?

Alle fünf Ausschlüsse sind mit den verbindlichen Ausschlüssen der Anforderung deckungsgleich und begründet. Die einzige inhaltliche Spannung — die Anforderung schließt Änderungen „an der Implementierung der selektiven Invalidierung in `ReturnAnalysisService` selbst" aus, der Plan ändert `LoadPostingsAsync` — ist im Plan transparent aufgelöst: Der Ausschluss bezieht sich dem Wortlaut und der Klammerbemerkung („der Baustein existiert bereits und wird nur ausgelöst") nach auf den Invalidierungsbaustein, nicht auf die Berechnungsselektion; zudem ist die Filterung nachweislich zwingend für das Akzeptanzszenario (s. Punkt 4). Die Entscheidung liegt damit belegt und sichtbar in der Plan-Genehmigung beim Anwender — ein versteckter offener Punkt besteht nicht. `Offene Punkte: Keine` ist daher zulässig.

## Beobachtungen (nicht blockierend, keine Korrektur erforderlich)

1. Ein expliziter Test „fehlgeschlagene Buchung invalidiert nicht" fehlt; das `Success`-Gate ist aber trivial, und bei Validierungsfehlern entstehen ohnehin keine Postings/IDs. Optional bei der Implementierung mitnehmbar.
2. Wie die Korrektur des Storno-Entwurfs (Transaktionsart Kauf→Verkauf) im E2E-Test über die API erfolgt, ist Implementierungsdetail; die Entry-Update-Endpunkte existieren, die Hilfsmethode ist benannt.
3. Wirft die Invalidierung nach erfolgreichem Commit eine Ausnahme, sieht der Aufrufer einen Fehler trotz erfolgreicher Buchung/Storno — im Plan bewusst ohne neuen Fehler-Schluckmechanismus entschieden und als Seiteneffekt dokumentiert; die InMemory-Implementierung wirft nicht.

## Ergebnis

**Status: Plan vollständig**
**Anzahl gefundener Lücken: 0**

# Umsetzungsplan: Wertpapier-Statistikcache beim Buchen und Storno selektiv invalidieren

## Übersicht

Der wertpapierbezogene Return-/Statistik-Cache wird beim vollständigen und partiellen Buchen von Kontoauszugpositionen sowie beim erfolgreichen Storno von Buchungsgruppen mit Wertpapierposten selektiv pro `SecurityId`/`OwnerUserId` invalidiert. Die Implementierung nutzt ausschließlich den vorhandenen Vertrag `IReturnAnalysisService.InvalidateCacheAsync(securityId, ownerUserId)`; der separate Portfolio-Analysis-Report-Cache bleibt unverändert zusätzlich bestehen. Es entsteht kein UI-Feature und keine UI-Änderung; die fachliche Abnahme erfolgt über Unit-Tests und einen realen HTTP-End-to-End-Integrationstest mit Persistenz und produktivem Cache.

Zusätzlich ist eine minimale Korrektur der Transaktionsauswahl in `ReturnAnalysisService.LoadPostingsAsync` erforderlich: Storno-Originalposten und ihre Storno-Gegenposten müssen aus den Return-Berechnungen ausgenommen werden. Ohne diese Korrektur kann das Akzeptanzszenario auch mit korrekter Cache-Invalidierung nicht erfüllt werden, weil `FifoCostBasisCalculator.ProcessBuy` negative Mengen des Storno-Gegenpostens vom Typ `Buy` ignoriert und der ursprüngliche fehlerhafte Bestand dadurch rechnerisch bestehen bleibt. Der Invalidierungsvertrag und die Implementierung von `InvalidateCacheAsync` selbst bleiben davon unberührt. Die Begründung dieser Erweiterung ist im Abschnitt **Scope-Klärung** ausgeführt.

## Scope-Klärung

### Zentrale Reversal-Filterung in `LoadPostingsAsync` — verbindlich im Scope

Das Ausschließen von Postings mit `ReversedByPostingId` (stornierte Originale) und `ReversalForPostingId` (Storno-Gegenposten) in `ReturnAnalysisService.LoadPostingsAsync` ist **kein optionaler Zusatz, sondern zwingender Bestandteil des Bugfixes**. Begründung:

1. **Fachliches Ziel sonst unerfüllt:** Selbst bei korrekter Cache-Invalidierung bliebe das Fehlerbild bestehen, weil die Neuberechnung nach Invalidierung weiterhin die stornierten Posten einbeziehen würde. Das Akzeptanzszenario „korrigierte Buchung aktualisiert Bestandsanzeige" scheitert dann an der Berechnung, nicht am Cache.
2. **Konsistenz mit den Report-Berechnungen:** Die bestehenden Report-Berechnungen behandeln Reversals bereits gesondert statt als normale Transaktionen: `ReportProjectionEventLoader.LoadSecurityHoldingTransactionsAsync` (`FinanceManager.Infrastructure/Reports/ReportProjectionEventLoader.cs`, Zeile 298 ff.) projiziert das Merkmal `IsReversal` explizit, und `ReportAggregationService.HasPositiveHolding` (`FinanceManager.Infrastructure/Reports/ReportAggregationService.cs`, Zeile 1441 ff.) wertet Reversal-Transaktionen mit eigener Fallunterscheidung aus. Nur der Return-/Statistikbereich (`SecurityValuationHelper`, `FifoCostBasisCalculator` über `LoadPostingsAsync`) ignoriert die Reversal-Information vollständig — diese Asymmetrie ist Teil des Fehlerbilds und wird durch die zentrale Filterung beseitigt.
3. **Filterung ist der einzige für beide Storno-Muster korrekte Mechanismus:** Der produktive Storno (`PostingReversalService`, Zeilen 229/234) erzeugt Gegenposten mit **negiertem** Amount und **negierter** Quantity — dort wäre eine rechnerische Aufhebung denkbar (so arbeitet `ReportAggregationService`). Die automatische Ersetzung vorläufiger Buchungen (`ReversePreliminaryPostingsAsync`, `StatementDraftService.Preliminary.cs`) erzeugt dagegen Marker-Gegenposten mit `amount: 0m` und `quantity: null` und nullt beim Original nur den Amount (`ZeroAmount` nullt **nicht** die Quantity, siehe `Posting.ZeroAmount`, `FinanceManager.Domain/Postings/Posting.cs` Zeile 495). Eine rechnerische Aufhebung ist für dieses Muster unmöglich: die Quantity des vorläufigen Originalpostens bliebe ohne Filterung voll wirksam. Die zentrale Filterung beider Seiten des Reversal-Paars behandelt beide Muster einheitlich korrekt.
4. **FIFO-Zwang:** `FifoCostBasisCalculator.ProcessBuy` ignoriert negative Mengen eines `Buy`-Postens; ein Storno-Gegenposten vom Typ `Buy` würde also nicht als Aufhebung wirken. Nur das rechtzeitige Ausschließen des Paares vor der FIFO-Verarbeitung liefert die fachlich aktive Position.

Der Invalidierungsvertrag `InvalidateCacheAsync` selbst bleibt unverändert; die Filterung betrifft ausschließlich die Auswahl der in die Berechnung einfließenden Transaktionen.

### Automatische Ersetzung vorläufiger Buchungen — verbindlich im Scope der Cache-Invalidierung

Beim Buchen eines **nicht-vorläufigen** Entwurfs ruft `BookCoreAsync` (`StatementDraftService.cs` Zeile 2489) vor der eigentlichen Buchung `ReversePreliminaryPostingsAsync(account.Id, ownerUserId, ct)` auf. Diese Methode storniert alle noch aktiven vorläufigen Buchungsgruppen des Kontos — einschließlich eventuell enthaltener Security-Postings. Dadurch können vorläufige Security-Positionen fachlich entfallen, **auch wenn dieselbe Security in der finalen Buchung nicht erneut vorkommt**. Ohne Invalidierung der Return-Caches genau dieser Securitys bliebe deren Bestands-KPI veraltet. Die Security-IDs der durch `ReversePreliminaryPostingsAsync` stornierten vorläufigen Postings werden deshalb in dieselbe operation-lokale, deduplizierende Invalidierungssammlung aufgenommen wie die Security-IDs der neu erzeugten Buchungsposten.

**Dokumentierte Quantity-/Amount-Semantik der vorläufigen Ersetzung** (Ist-Stand, durch diesen Bugfix nicht geändert):

- Das vorläufige Originalposting wird per `ZeroAmount()` (`Posting.cs` Zeile 495) im **Amount** genullt; `OriginalAmount` bewahrt den Ausgangswert. Die **Quantity wird nicht genullt** — sie bleibt am Original unverändert erhalten.
- Das Marker-Gegenposting trägt `amount: 0m` und `quantity: null` und kopiert die fachlichen Referenzen des Originals (u. a. `SecurityId`, `SecuritySubType`).
- Beide Seiten werden verknüpft: `original.SetReversedBy(reversal, ownerUserId)` bzw. `reversal.SetReversalFor(original)` — beide Postings tragen anschließend ein Reversal-Kennzeichen und werden durch die zentrale Filterung in `LoadPostingsAsync` vollständig aus den Return-Berechnungen entfernt. Genau diese Kombination (Quantity bleibt am Original, Gegenposten trägt keine Quantity) macht die Filterung zum einzig korrekten Mechanismus; eine rechnerische Aufhebung wie im Report-Pfad kann die vorläufige Position nicht neutralisieren.

### Scope-Ausschlüsse

| Ausschluss | Status | Begründung |
|------------|--------|------------|
| Kein unselektiver Global-Reset als Normalverhalten | bestätigt | Verbindlicher Ausschluss aus der Anforderung: die Invalidierung erfolgt ausschließlich selektiv pro `securityId`/`ownerUserId`; der benutzerweite Reset (`InvalidateAllUserCachesAsync`, `DELETE /api/securities/return-cache`) bleibt eine manuelle Option und wird nicht automatisiert ausgelöst. |
| Keine Entfernung oder Abschwächung der separaten Portfolio-Cache-Invalidierung | bestätigt | Verbindlicher Ausschluss aus der Anforderung: `InvalidatePortfolioAnalysisReportCacheAfterBookingAsync` / `IPortfolioAnalysisReportCacheService.InvalidateCacheAsync` ist ein separater Cache und bleibt an allen bisherigen Aufrufstellen unverändert zusätzlich bestehen. |
| Keine Änderung am öffentlichen Invalidierungsvertrag oder den manuellen Reset-Endpunkten | bestätigt | Verbindlicher Ausschluss aus der Anforderung: `IReturnAnalysisService.InvalidateCacheAsync(securityId, ownerUserId)`, dessen Implementierung und `DELETE /api/securities/{id}/return-cache` werden nur ausgelöst, nicht verändert. |
| Keine Invalidierung des Return-Caches bei Kursänderungen (`SecurityPriceService`) | bestätigt | In der Bestandsaufnahme als gleiches Lückenmuster dokumentiert, aber ausdrücklich nicht Teil der Anforderung: Auslöser der Anforderung sind ausschließlich Buchen und Storno. |
| Keine Änderung des Storno-Mechanismus selbst (negierte Gegenposten, Reversal-Statement-Draft-Erzeugung, vorläufige Ersetzung) | bestätigt | Die vorhandene fachliche Storno-/Ersetzungssemantik ist nicht Gegenstand des Fehlerbilds; der Bugfix ergänzt nur deren Cache-Folgewirkung und die Berechnungsselektion. |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|------------------|------------|
| Buchungsseitige Invalidierung | Operation-lokale `HashSet<Guid>`-Sammlung der tatsächlich gebuchten `SecurityId`s, die von `BookAsync` in `BookCoreAsync` und die Split-Draft-Rekursion weitergereicht wird; Invalidierung erst nach erfolgreichem Buchungsergebnis und nach dem Transaktions-Commit | Service-Layer-Ansatz ohne Zustand im scoped Service: dedupliziert natürlich, erfasst nur erfolgreich erzeugte Security-Postings, vermeidet Invalidierung vor Persistenz und hält partielle wie vollständige Buchung in einem zentralen Pfad zusammen. |
| Split-Draft-Kaskade | Security-Postings aus verknüpften Kind-Entwürfen werden in dieselbe operation-lokale Sammlung aufgenommen | Diese Postings entstehen ebenfalls durch denselben Buchungsvorgang. Eine Ausnahme wäre ein versteckter Scope-Ausschluss und würde für diese Buchungen veraltete Caches zulassen. Die bestehende Portfolio-Cache-Logik wird dadurch nicht verändert. |
| Ersetzung vorläufiger Buchungen | `ReversePreliminaryPostingsAsync` erhält dieselbe operation-lokale Sammlung und nimmt die `SecurityId`s der von ihm stornierten vorläufigen Security-Postings auf | Das fachliche Entfallen vorläufiger Security-Positionen verändert den Bestand genauso wie eine Neubuchung — auch wenn die finale Buchung diese Security nicht enthält. Ohne diese Erfassung bliebe der Return-Cache der ersetzten Security veraltet. Die Sammlung dedupliziert gegenüber Neubuchungen desselben Vorgangs automatisch. |
| Abhängigkeit `IReturnAnalysisService` | Als optionaler Konstruktorparameter am Ende der vorhandenen Konstruktoren von `StatementDraftService` und `PostingReversalService` | Folgt dem etablierten Muster der optionalen Cache-Abhängigkeiten, bricht keine der vorhandenen direkten Testinstanziierungen und wird in der produktiven DI automatisch mit dem registrierten scoped `ReturnAnalysisService` versorgt. Der reale Integrationstest weist diese Verdrahtung nach. |
| Storno-Wirkung in Return-Berechnungen | `LoadPostingsAsync` filtert Postings mit `ReversedByPostingId` oder `ReversalForPostingId` zentral aus; `SecurityTransaction` bleibt unverändert | Ein Storno hebt die Originalbuchung fachlich vollständig auf. Das Filtern beider Seiten ist für lineare Summen äquivalent zur rechnerischen Aufhebung und zugleich der einzige Mechanismus, der beide Storno-Muster abdeckt: negierte Gegenposten des produktiven Stornos (FIFO kann negative `Buy`-Mengen nicht verarbeiten) und Marker-Gegenposten der vorläufigen Ersetzung mit `quantity: null` (rechnerische Aufhebung unmöglich, weil das Original seine Quantity behält). Die Report-Berechnungen (`ReportProjectionEventLoader`, `ReportAggregationService`) behandeln Reversals bereits gesondert — die Filterung schließt diese Konsistenzlücke im Return-Bereich. Da alle Return-KPIs über `LoadPostingsAsync` lesen, gilt die Korrektur zentral für Summary, Breakdowns, Sparkline, Performance, Cashflows und Benchmark. |
| Nachweis der Selektivität | Exakte Mock-Verifikationen von `SecurityId`/`OwnerUserId`, `Times.Once` je betroffenem Wertpapier, `Times.Never` für unbeteiligte IDs und `InvalidateAllUserCachesAsync`, ergänzt durch die bereits vorhandenen Präfix-Tests des Caches | Die Aufruflogik und die Cache-Rohmechanik werden jeweils auf ihrer Ebene nachgewiesen. Zusammen ist belegt, dass nur das betroffene Wertpapier invalidiert wird und fremde Einträge erhalten bleiben. |

## Programmabläufe

### Vollständiges oder partielles Buchen eines Kontoauszug-Entwurfs

1. Ein Auslöser (`StatementDraftsController`, `BookingTaskExecutor` oder `FmStatementDraftBookTool`) ruft `IStatementDraftService.BookAsync(draftId, entryId, ownerUserId, forceWarnings, ct)` auf. `entryId == null` bedeutet vollständige Buchung, `entryId != null` partielle Buchung.
2. `StatementDraftService.BookAsync` erzeugt eine operation-lokale leere `HashSet<Guid>`-Sammlung für zu invalidierende Wertpapier-IDs und übergibt sie an `BookCoreAsync`.
3. `BookCoreAsync` führt zunächst die bestehende Validierung aus. Bei Validierungsfehlern, nicht erzwungenen Warnungen oder bereits verarbeiteten Buchungen werden keine Postings erzeugt und keine IDs gesammelt.
4. Beim Buchen eines **nicht-vorläufigen** Entwurfs ruft `BookCoreAsync` vor der eigentlichen Buchung `ReversePreliminaryPostingsAsync(account.Id, ownerUserId, ct)` auf. Diese Methode erhält die operation-lokale Sammlung und nimmt die `SecurityId` jedes von ihr stornierten vorläufigen Postings mit `Kind == PostingKind.Security` und `SecurityId.HasValue` auf. Das gilt unabhängig davon, ob die finale Buchung dieselbe Security erneut enthält.
5. Beim Erzeugen von Security-Postings in der lokalen Funktion `CreateSecurityPostingsAsync` wird die nicht-leere `StatementDraftEntry.SecurityId` in die Sammlung aufgenommen. Trade-, Fee- und Tax-Postings derselben Entwurfszeile erzeugen dadurch keine Mehrfachinvalidierung.
6. Bei Zahlungsvermittler-/Split-Draft-Buchungen wird dieselbe Sammlung an `BookSplitDraftGroupAsync` und dessen Rekursion weitergereicht. Die dortige lokale Funktion `CreateSecurityAsync` nimmt Security-IDs aus gebuchten Kind-Entwurfszeilen ebenfalls auf.
7. Nach dem Ende von `BookCoreAsync` wird nur bei `BookingResult.Success == true` invalidiert:
   - bei relationalen Providern zuerst `transaction.CommitAsync`, danach die Cache-Invalidierung;
   - beim InMemory-Provider ohne echte Transaktion unmittelbar nach dem erfolgreichen Rücklauf von `BookCoreAsync`.
8. Die Invalidierung ruft für jede deduplizierte ID genau einmal `IReturnAnalysisService.InvalidateCacheAsync(securityId, ownerUserId)` auf. Der `ownerUserId`-Wert stammt ausschließlich aus dem serverseitigen Buchungsparameter. Ohne gesammelte IDs oder ohne registrierte optionale Abhängigkeit erfolgt kein Aufruf.
9. Die bestehenden Aufrufe von `InvalidatePortfolioAnalysisReportCacheAfterBookingAsync` an den bisherigen Stellen in `BookCoreAsync` bleiben unverändert; ebenso bleiben Report-Cache-Markierung und Budget-/Attachments-/Savings-Plan-Verhalten unverändert.

Beteiligte Klassen/Komponenten: `StatementDraftsController`, `BookingTaskExecutor`, `FmStatementDraftBookTool`, `IStatementDraftService`, `StatementDraftService`, `IReturnAnalysisService`, `ReturnAnalysisService`, `IReturnAnalysisCache`

### Storno einer Buchungsgruppe mit Wertpapierposten

1. Ein Auslöser (`PostingsController`, UI über `PostingsCardViewModel` oder `FmPostingReverseTool`) ruft `IPostingReversalService.ReversePostingAsync(postingId, userId, ct)` auf.
2. `PostingReversalService` validiert wie bisher Besitz und Stornierbarkeit, erzeugt innerhalb der Transaktion negierte Gegenpostings, markiert die Originale, persistiert Aggregates und committet die Transaktion.
3. Erst nach erfolgreichem Commit ermittelt der Service aus `allPostings` alle `SecurityId`s mit `Kind == PostingKind.Security` und `SecurityId.HasValue` und dedupliziert sie. Trade-, Fee- und Tax-Postings desselben Wertpapiers führen dadurch nur zu einer Invalidierung.
4. Für jede deduplizierte ID wird genau einmal `IReturnAnalysisService.InvalidateCacheAsync(securityId, userId)` aufgerufen. `userId` ist der bereits autorisierte Besitzer aus dem Storno-Aufruf.
5. Die bestehende benutzerweite Invalidierung des separaten Portfolio-Analysis-Report-Caches bleibt unverändert und unabhängig davon bestehen. Ein Storno ohne Security-Postings löst keine Return-Cache-Invalidierung aus. Schlägt Validierung oder Transaktion fehl, wird ebenfalls nicht invalidiert.

Beteiligte Klassen/Komponenten: `PostingsController`, `PostingsCardViewModel`, `FmPostingReverseTool`, `IPostingReversalService`, `PostingReversalService`, `IReturnAnalysisService`, `IPortfolioAnalysisReportCacheService`

### Zentrale Auswahl aktiver Wertpapiertransaktionen für Return-KPIs

1. `ReturnAnalysisService.LoadPostingsAsync` lädt weiterhin alle benutzer- und wertpapierbezogenen Security-Transaktionen über den Ownership-Join auf `Security.OwnerUserId`.
2. Zusätzlich werden Postings ausgeschlossen, die bereits durch ein Gegenposting storniert wurden (`ReversedByPostingId.HasValue`), sowie Postings, die selbst ein Storno sind (`ReversalForPostingId.HasValue`).
3. Dadurch sieht die FIFO-/KPI-Berechnung ausschließlich fachlich aktive Transaktionen. Eine Erweiterung von `SecurityTransaction` oder `SecurityValuationHelper` um Reversal-Felder ist nicht erforderlich, weil stornierte Paare gar nicht erst in das Berechnungsmodell gelangen.
4. `InvalidateCacheAsync`, `InvalidateAllUserCachesAsync`, `MemoryReturnAnalysisCache`, `ReturnAnalysisCacheKeys` und die HTTP-Endpunkte für manuelle Cache-Resets bleiben unverändert.

Beteiligte Klassen/Komponenten: `ReturnAnalysisService`, `FifoCostBasisCalculator`, `SecurityValuationHelper`, `Posting`

### Fachlicher Korrekturfluss aus dem Fehlerbild

1. Eine fehlerhafte Wertpapierbuchung (Verkauf fälschlich als Kauf) wird gebucht und der Return-Summary-Cache dadurch oder durch eine spätere KPI-Abfrage mit dem falschen Bestand befüllt.
2. Das Storno der Buchungsgruppe invalidiert nach erfolgreichem Commit den Return-Cache dieses Wertpapiers selektiv.
3. Die nächste KPI-Abfrage berechnet auf Basis aktiver Transaktionen den Bestand ohne das stornierte Paar neu.
4. Die korrigierte Kontoauszugposition aus dem Storno-Entwurf wird als Verkauf erneut gebucht; die Buchung invalidiert denselben Cache erneut selektiv.
5. Die Wertpapierdetailansicht erhält bei der nächsten Abfrage den aktuellen Bestand ohne manuellen globalen Cache-Reset. Caches anderer Wertpapiere werden nicht angerührt.

Beteiligte Klassen/Komponenten: `StatementDraftService`, `PostingReversalService`, `ReturnAnalysisService`, `SecuritiesController`, Wertpapierdetailansicht (nur lesender Konsument, unverändert)

## Neue Klassen

Keine Produktivklassen. Neue Testklassen und Test-Hilfsmethoden sind im Abschnitt **Tests** aufgeführt.

## Änderungen an bestehenden Klassen

### `StatementDraftService` (Service)

- **Neue Eigenschaften:** keine persistierten oder öffentlichen Eigenschaften.
- **Neue Felder:** `_returnAnalysisService` (`IReturnAnalysisService?`) — optionale Abhängigkeit für die selektive Return-Cache-Invalidierung.
- **Geänderter Konstruktor:** neuer letzter optionaler Parameter `IReturnAnalysisService? returnAnalysisService = null` nach `portfolioAnalysisReportCacheService`; Zuweisung auf das neue Feld. Die öffentliche Service-Signatur bleibt für vorhandene Aufrufer kompatibel.
- **Geänderte Methoden:**
  - `BookAsync` — erzeugt die operation-lokale Security-ID-Sammlung, übergibt sie an `BookCoreAsync` und ruft nach erfolgreichem Buchungsergebnis bzw. nach Commit die neue Invalidierungshilfsmethode auf.
  - `BookCoreAsync` — erhält einen zusätzlichen privaten Parameter für die Security-ID-Sammlung; keine Änderung am öffentlichen `IStatementDraftService`-Vertrag.
  - `ReversePreliminaryPostingsAsync` (Partial `StatementDraftService.Preliminary.cs`) — erhält die operation-lokale Sammlung als zusätzlichen privaten Parameter und nimmt die `SecurityId` jedes stornierten vorläufigen Security-Postings (`Kind == PostingKind.Security && SecurityId.HasValue` in `allGroupPostings`) auf. Die Storno-Logik selbst (ZeroAmount, Marker-Gegenposten mit `amount: 0m`/`quantity: null`, Verknüpfung via `SetReversedBy`/`SetReversalFor`) bleibt unverändert.
  - lokale Funktion `CreateSecurityPostingsAsync` — nimmt die `SecurityId` jeder tatsächlich verarbeiteten wertpapierbezogenen Entwurfszeile in die Sammlung auf.
  - `BookSplitDraftGroupAsync` — erhält und reicht dieselbe Sammlung rekursiv weiter; die lokale Funktion `CreateSecurityAsync` ergänzt Security-IDs aus gebuchten Kind-Entwurfszeilen.
- **Neue Methoden:** private Hilfsmethode zur Invalidierung gesammelter Security-IDs für einen Besitzer, z. B. `InvalidateReturnAnalysisCachesAfterBookingAsync(Guid ownerUserId, IEnumerable<Guid> securityIds)` — No-Op bei `null`-Abhängigkeit oder leerer Sammlung; ruft je deduplizierter ID genau einmal `InvalidateCacheAsync` auf.
- **Neue Events:** keine.
- **Neue Event-Handler:** keine.

### `PostingReversalService` (Service)

- **Neue Eigenschaften:** keine.
- **Neue Felder:** `_returnAnalysisService` (`IReturnAnalysisService?`) — optionale Abhängigkeit für die selektive Return-Cache-Invalidierung.
- **Geänderter Konstruktor:** neuer letzter optionaler Parameter `IReturnAnalysisService? returnAnalysisService = null` nach `portfolioCache`.
- **Geänderte Methoden:** `ReversePostingAsync` — ermittelt nach erfolgreichem Commit deduplizierte Security-IDs der stornierten Gruppe und invalidiert deren Return-Caches selektiv für `userId`.
- **Neue Methoden:** optional eine kleine private Hilfsmethode zum Extrahieren/Invalidieren der Security-IDs; keine öffentliche Vertragsänderung.
- **Neue Events:** keine.
- **Neue Event-Handler:** keine.

### `ReturnAnalysisService` (Service)

- **Neue Eigenschaften:** keine.
- **Neue Methoden:** keine.
- **Geänderte Methoden:** `LoadPostingsAsync` — schließt stornierte Originalposten und Storno-Gegenposten zentral aus der Projektion in `SecurityTransaction` aus. `InvalidateCacheAsync` und `InvalidateAllUserCachesAsync` bleiben ausdrücklich unverändert.
- **Neue Events:** keine.
- **Neue Event-Handler:** keine.

### Nicht zu ändernde Bausteine

- `IReturnAnalysisService`, `IReturnAnalysisCache`, `MemoryReturnAnalysisCache`, `ReturnAnalysisCacheKeys`
- `SecuritiesController` einschließlich `DELETE /api/securities/{id}/return-cache` und `DELETE /api/securities/return-cache`
- `IPortfolioAnalysisReportCacheService` und dessen bestehende Invalidierungslogik
- `SecurityPriceService` (Kursänderungen sind kein Auslöser dieser Anforderung)
- Storno- und Ersetzungsmechanik selbst (`PostingReversalService`-Gegenposten-Erzeugung, `Posting.ZeroAmount`, Reversal-Statement-Draft-Erzeugung)
- UI/Razor/ViewModels, resx-Ressourcen, Ribbon, Navigation und API-Client-Oberflächen

## Datenbankmigrationen

Keine. Es werden keine persistenten Felder oder Entitäten hinzugefügt; Backup-DTOs und Backup-/Restore-Verhalten sind unberührt.

## Validierungsregeln

Keine. Es werden keine neuen Eingaben oder clientseitig steuerbaren Parameter eingeführt. Die Invalidierung nutzt serverseitig ermittelte `SecurityId`s und die bereits autorisierte `ownerUserId`/`userId`.

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Optionale Abhängigkeit:** Direkt instanziierte Tests ohne die neue Abhängigkeit laufen weiterhin ohne Invalidierung. Die Produktivverdrahtung wird deshalb nicht nur per DI-Inspection, sondern durch den realen HTTP-Integrationstest abgesichert.
- **Transaktionszeitpunkt:** Die buchungsseitige Invalidierung erfolgt bewusst erst nach dem Commit. Dadurch kann eine gleichzeitige KPI-Abfrage vor dem Commit nicht mehr durch eine zu frühe Invalidierung verlässlich alte Daten erneut in den Cache schreiben; ein vollständig nebenläufigkeitsfreier Cache ist mit dem vorhandenen `IMemoryCache`-Ansatz nicht Ziel dieses Bugfixes.
- **Storno-Berechnung:** Das zentrale Filtern von Storno-Paaren ändert Return-KPIs für bereits stornierte Buchungen hin zur fachlich aktiven Position. Das ist erforderlich, um das Akzeptanzszenario zu erfüllen; es ist keine Änderung des Invalidierungsmechanismus. Bisherige Berechnungen, die stornierte Paare (teils unvollständig) rechnerisch einbezogen, werden korrigiert — das ist die beabsichtigte fachliche Wirkung.
- **Vorläufige Ersetzung:** Da `ReversePreliminaryPostingsAsync` das Original nur im Amount nullt und die Quantity am Original verbleibt, hing die Return-Berechnung für vorläufig ersetzte Positionen bisher zusätzlich von der Verknüpfungskorrektheit ab. Die zentrale Filterung entfernt beide Seiten des Paars vollständig; die Invalidierung der Return-Caches der ersetzten Securitys stellt sicher, dass diese Korrektur auch im Cache ankommt.
- **Fehler der Invalidierung:** Die vorhandene InMemory-Implementierung ist nicht werfend zu erwarten. Wie bei den bestehenden Cache-Abhängigkeiten wird kein neuer Fehler-Schluckmechanismus eingeführt.
- **Split-Drafts:** Die Signaturänderung an `BookSplitDraftGroupAsync` ist privat und intern. Das zusätzliche Invalidieren von Kind-Security-Postings ist beabsichtigt und wird durch einen Test abgesichert.
- **Unabhängige Storno-Hürden:** Dieser Bugfix ändert weder Owner-Auflösung noch Reversal-Statement-Draft-Erzeugung. Erfolgt ein Storno erst gar nicht erfolgreich, findet auch keine Invalidierung statt; das ist korrektes Verhalten dieses Hooks.

## Umsetzungsreihenfolge

1. **Reproduzierenden roten HTTP-End-to-End-Regressionstest erstellen**
   - Voraussetzungen: vorhandene `TestWebApplicationFactory`, `FinanceManager.Shared.ApiClient`, Statement-Upload-/Booking-Endpunkte, Reversal-Endpunkt und Return-Summary-Endpunkt sind bereits im Repo vorhanden.
   - Beschreibung: Neue Integrationstestklasse `ApiClientSecurityReturnCacheInvalidationTests` mit dem in **Tests** beschriebenen Fehlerbildszenario erstellen. Test gezielt ausführen und den roten Zustand protokollieren. Keine Produktivcodeänderung vor diesem Schritt.

2. **Roten Test für die Storno-Transaktionsauswahl erstellen und minimal korrigieren**
   - Voraussetzungen: bestehende `ReturnAnalysisServiceTests`, `TestReturnAnalysisLocalizer`, gemockte `IFifoCostBasisCalculator`-Infrastruktur.
   - Beschreibung: Test `GetReturnSummaryAsync_WithReversedPostings_UsesOnlyActiveTransactions` ergänzen und rot nachweisen. Danach ausschließlich den zentralen Reversal-Filter in `LoadPostingsAsync` implementieren und diesen Test grün machen. `InvalidateCacheAsync` nicht anfassen.

3. **Nichtbehaviorale Constructor-Seams einführen**
   - Voraussetzungen: Schritte 1–2; produktive DI-Registrierung von `IReturnAnalysisService` ist bereits vorhanden.
   - Beschreibung: In `StatementDraftService` und `PostingReversalService` nur Feld, optionalen Konstruktorparameter und Zuweisung für `IReturnAnalysisService` ergänzen. Noch keine Invalidierungslogik auslösen. Kompilieren sicherstellen.

4. **Rote Interaktionstests für Buchung, vorläufige Ersetzung und Storno ergänzen**
   - Voraussetzungen: Schritt 3; bestehende Testklassen `StatementDraftBookingTests`, `StatementDraftSplitLinkTests`, `PostingReversalServiceTests` und Moq.
   - Beschreibung: Alle im Abschnitt **Tests** genannten Mock-Verify-Tests für vollständige Buchung, Deduplizierung, partielle Buchung, Negativfall, Split-Kind-Buchung, Ersetzung vorläufiger Buchungen und Storno ergänzen. Gezielt ausführen; die neuen positiven Erwartungen müssen rot sein, weil noch keine Invalidierung ausgelöst wird.

5. **Buchungsseitige selektive Invalidierung implementieren**
   - Voraussetzungen: Schritte 3–4; keine neuen Pakete oder Basisklassen erforderlich.
   - Beschreibung: Operation-lokale `HashSet<Guid>`-Sammlung in `BookAsync`/`BookCoreAsync` verdrahten, in `ReversePreliminaryPostingsAsync`, `CreateSecurityPostingsAsync` und der Split-Draft-Rekursion füllen, nach erfolgreichem Ergebnis und Commit dedupliziert invalidieren. Buchungsbezogene Tests einschließlich des Ersetzungstests gezielt grün machen.

6. **Stornoseitige selektive Invalidierung implementieren**
   - Voraussetzungen: Schritte 3–4.
   - Beschreibung: Nach erfolgreichem Reversal-Commit Security-IDs der Gruppe deduplizieren und selektiv invalidieren. Stornobezogene Tests gezielt grün machen. Portfolio-Cache-Aufruf unverändert lassen.

7. **End-to-End-Regressionstest grün machen**
   - Voraussetzungen: Schritte 2, 5 und 6.
   - Beschreibung: Den aus Schritt 1 bekannten roten Integrationstest erneut ausführen. Er muss ohne Änderung am Test grün werden; falls nicht, Ursache im Implementierungsumfang beheben, nicht den Test abschwächen.

8. **Vollständige Verifikation**
   - Voraussetzungen: Schritte 1–7 abgeschlossen.
   - Beschreibung: Build sowie vollständige Unit- und Integrationstest Suites ausführen. Ergebnisse und etwaige Umgebungsbeschränkungen später in `test-results.md` dokumentieren. Keine manuellen Produktiv- oder Testcodeänderungen an EF-Migrationen.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `Securities_GetReturnSummaryAfterRebooking_WhenCacheWasPrimed_DoesNotReturnStaleSharesHeld` | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecurityReturnCacheInvalidationTests.cs` (neu) | Realer HTTP-End-to-End-Regressionstest: initialer Kauf, gezielte Fehlbuchung eines Verkaufs als Kauf, Cache auf falschem Bestand primen, Storno, Summary muss aktualisiert werden, Storno-Entwurf auf Verkauf korrigieren und erneut buchen, Summary muss den finalen Bestand ohne manuellen Reset liefern. Der Test muss vor der Implementierung rot sein. |
| Hilfsmethode zum Buchen einer einzelnen Wertpapierbewegung über ING-CSV | `ApiClientSecurityReturnCacheInvalidationTests` | Kapselt Upload einer einzeiligen CSV, Kontakt- und Security-Zuordnung sowie vollständige Buchung; liefert Draft-/Entry-/Posting-Informationen für das Szenario. |
| `GetReturnSummaryAsync_WithReversedPostings_UsesOnlyActiveTransactions` | `FinanceManager.Tests/Securities/ReturnAnalysisServiceTests.cs` | Nachweis über die an `IFifoCostBasisCalculator.Calculate` übergebene Transaktionsliste, dass stornierte Originale und Storno-Gegenposten nicht in Return-Berechnungen einlaufen; aktive Transaktionen bleiben enthalten. Vor dem Filter rot. |
| `BookAsync_FullSecurityBooking_InvalidatesReturnCacheForSecurityAndOwner` | `FinanceManager.Tests/Statements/StatementDraftBookingTests.cs` | Vollständige Buchung mit Wertpapierbezug ruft `InvalidateCacheAsync(securityId, owner)` genau einmal auf; `InvalidateAllUserCachesAsync` wird nie aufgerufen. |
| `BookAsync_FullBookingWithRepeatedSecurity_DeduplicatesReturnCacheInvalidation` | `StatementDraftBookingTests` | Mehrere Zeilen desselben Wertpapiers führen zu genau einer Invalidierung; ein zweites enthaltenes Wertpapier wird ebenfalls genau einmal invalidiert; ein unbeteiligtes drittes Wertpapier und der benutzerweite Reset werden nie aufgerufen. |
| `BookAsync_PartialSecurityBooking_InvalidatesOnlyBookedEntrySecurity` | `StatementDraftBookingTests` | Partielles Buchen einer Zeile invalidiert nur die `SecurityId` dieser Zeile mit korrektem `ownerUserId`; die Security einer ungebuchten Zeile bleibt unberührt. |
| `BookAsync_BookingWithoutSecurity_DoesNotInvalidateReturnCache` | `StatementDraftBookingTests` | Buchung ohne Wertpapierbezug löst weder selektive noch globale Return-Cache-Invalidierung aus. |
| `BookAsync_FinalBookingReplacingPreliminarySecurity_InvalidatesReplacedSecurityReturnCache` | `StatementDraftBookingTests` | Zentrales Interaktionsszenario der vorläufigen Ersetzung: Ein vorläufiges Security-Posting der Security A existiert auf dem Konto; die finale (nicht-vorläufige) Buchung enthält Security A **nicht** erneut. Nach erfolgreicher Buchung wird `InvalidateCacheAsync(securityA, owner)` genau einmal aufgerufen, weil `ReversePreliminaryPostingsAsync` die vorläufige Position fachlich entfernt hat. Nachweis zusätzlich: kommt dieselbe Security in der finalen Buchung erneut vor, bleibt es wegen der `HashSet`-Deduplizierung bei genau einem Aufruf. |
| `BookAsync_SplitChildSecurityBooking_InvalidatesChildSecurityReturnCache` | `FinanceManager.Tests/Statements/StatementDraftSplitLinkTests.cs` | Beim Buchen eines Parent-/Split-Draft-Verbunds wird eine in einer gebuchten Kind-Entwurfszeile gesetzte `SecurityId` ebenfalls genau einmal invalidiert. |
| `ReversePostingAsync_SecurityReversal_InvalidatesReturnCacheOnceForSecurityAndOwner` | `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs` | Storno einer Gruppe mit Trade/Fee/Tax-Postings desselben Wertpapiers invalidiert genau einmal mit der richtigen `SecurityId` und `OwnerId`; kein Global-Reset, keine unbeteiligte ID. Security-Postings werden produktionsnah ohne `AccountId` angelegt. |
| `ReversePostingAsync_ReversalWithoutSecurity_DoesNotInvalidateReturnCache` | `PostingReversalServiceTests` | Storno ohne Security-Posten löst keine Return-Cache-Invalidierung aus. |
| Hilfsmethode zum Erzeugen/Verknüpfen von Reversal-Posting-Paaren | `ReturnAnalysisServiceTests` oder lokale Test-Hilfsmethode | Erzeugt Original- und Gegenposting inklusive `SetReversalFor`/`SetReversedBy`, damit der Filter realistisch getestet wird. |
| Hilfsmethode zum Anlegen vorläufiger Security-Postings | `StatementDraftBookingTests` | Erzeugt eine aktive vorläufige Buchungsgruppe mit Bank- und Security-Posting (`IsPreliminary`, ohne `ReversedByPostingId`) auf dem Zielkonto, damit `ReversePreliminaryPostingsAsync` im Buchungspfad real greift. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PostingReversalServiceTests.CreateService` | Test-Hilfsmethode erhält einen optionalen Mock-Parameter für `IReturnAnalysisService`; bestehende Aufrufe bleiben kompatibel. |
| `StatementDraftBookingTests` / `StatementDraftSplitLinkTests` Testinstanziierungen | Neue Tests übergeben den Return-Analysis-Mock mit benanntem optionalem Konstruktorargument; bestehende Instanziierungen bleiben wegen des optionalen Parameters unverändert. |
| `ReturnAnalysisCacheTests.InvalidateAsync_Should_NotRemoveEntries_WithDifferentPrefix` | Keine Anpassung nötig; der bestehende Test wird als Selektivitätsnachweis der Cache-Rohmechanik herangezogen. |
| `ReturnAnalysisServiceTests.InvalidateCacheAsync_Should_InvalidateCorrectToken_When_CalledWithValidIds` | Keine Anpassung nötig; der bestehende Test belegt, dass der vorhandene Vertrag beide IDs im Invalidierungstoken verwendet. |

### E2E-Tests (Pflicht)

Es gibt keine neue oder geänderte Benutzerinteraktion und keine UI-Änderung; daher ist kein neuer Playwright-Browser-Test fachlich begründbar. Die reale End-to-End-Abnahme ist wegen Persistenz, Transaktionen, DI und Singleton-Cache dennoch erforderlich und technisch möglich. Sie erfolgt über den HTTP-Integrationstest mit vollständigem API-/Service-/Datenbankpfad:

| Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium |
|----------|------------------------|-------------------------------|
| Fehlerhafte Wertpapierbuchung → Cache primen → Storno → korrigierte Buchung → aktualisierte Bestandsmenge | `FinanceManager.Tests.Integration/ApiClient/ApiClientSecurityReturnCacheInvalidationTests.cs` | Happy Path des Fehlerbilds, vollständige Buchung und Storno mit realem `MemoryReturnAnalysisCache`, realer SQLite-Persistenz und produktiver DI. |
| Partielles Buchen | Unit-Interaktionstest in `StatementDraftBookingTests` | Akzeptanzszenario partielles Buchen; derselbe produktive `BookAsync`-Pfad und selektiver Vertrag. Browser-E2E ist nicht erforderlich, da keine Interaktion geändert wird. |
| Ersetzung vorläufiger Buchungen | Unit-Interaktionstest in `StatementDraftBookingTests` | Return-Cache einer vorläufigen Security wird invalidiert, obwohl die finale Buchung sie nicht enthält. |
| Selektivität/Deduplizierung/Negativfälle | Unit-Interaktionstests plus vorhandene `ReturnAnalysisCacheTests` | Nachweis korrekter IDs, Besitzer, `Times.Once`, keine Globalinvalidierung und Erhalt fremder Cache-Einträge. |

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine.

## Offene Punkte

Keine.

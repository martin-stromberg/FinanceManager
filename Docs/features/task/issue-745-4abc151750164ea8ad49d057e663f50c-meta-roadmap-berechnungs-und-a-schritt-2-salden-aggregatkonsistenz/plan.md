# Umsetzungsplan: Buchungs-, Salden- und Aggregatfortschreibung atomar konsistent machen

## Übersicht

Der Buchungskern wird so korrigiert, dass jede fachlich wirksame Geldbuchungsmutation Buchungsdaten, `Account.CurrentBalance` und die abgeleiteten Periodenaggregate in derselben relationalen Datenbanktransaktion fortschreibt. Betroffen sind der Einzelstorno in `PostingReversalService`, die Ersetzung vorläufiger Buchungen in `StatementDraftService` sowie die Sparplan-Istmeldung in `SavingsPlanService`; die bereits konsistente normale Kontoauszugsbuchung bleibt das Referenzverhalten. Die Rohsumme der Bankpostings inklusive invertierter Storno-Vorzeichen bleibt die kanonische Wahrheit des aktuellen Kontosaldos; kein manueller Rebuild ist für die Korrektheit erforderlich.

## Scope-Klärung

Im Scope liegt ausschließlich die Korrektur der schreibenden Produktivpfade für kontrollierte, neue Mutationen:

- Einzelstorno einer Buchungsgruppe über den vorhandenen `PostingReversalService` (API/UI/MCP nutzen denselben Pfad).
- Wiederholte Storno-/Neubuchungsketten, wobei die Neubuchung weiterhin ein separater späterer Kontoauszugs-Buchungsvorgang ist.
- Massenhafte Rückabwicklung durch wiederholten Aufruf der vorhandenen Einzelstorno-Operation; insbesondere der Nachweis mit 82 kontoführenden Buchungen vom 29.05.2026.
- Ersetzung vorläufiger Buchungen innerhalb der bestehenden `StatementDraftService.BookAsync`-Transaktion.
- Atomare Persistenz des Sparplan-Korrekturpostings und seines Aggregats in `ReportActualBalanceAsync`.
- Test-/Seed-Infrastruktur wird korrigiert, soweit sie produktive Buchungszustände simulieren soll, bisher aber `Account.CurrentBalance` oder Aggregate nicht produktionsäquivalent mitpflegt.

Nicht im Scope liegt die Reparatur bereits vorhandener realer Benutzerdaten. Bestehende persistente Altinkonsistenzen werden durch diesen Schritt weder erkannt noch migriert; das ist ausdrücklich Schritt 3 des Meta-Projekts.

## Scope-Ausschlüsse

| Ausschluss | Grund | Status |
|---|---|---|
| Integritätsmonitor oder einmaliger Deployment-Reconciliationslauf | Gehört zu Schritt 3 des Meta-Projekts, nicht zur Korrektur der Schreibpfade | Ausgeschlossen |
| Wertpapier-Mengenkorrektur, FIFO-/Paar-Semantik aus #734/#740 | Fachlich separater Wertpapierstrang; dieser Schritt betrifft nur Geldbuchungen, Kontosalden und Betragsaggregate | Ausgeschlossen |
| Serverseitige Abstimmungs-/Aggregations-API aus #739 | Separater Projektbaustein; keine neue API erforderlich | Ausgeschlossen |
| MCP-Query-Erweiterung oder neuer MCP-Vertrag | Der bestehende Lesepfad `fm_accounts_overview` reicht als Abnahmeoberfläche | Ausgeschlossen |
| Schema- oder Datenmigration | `Account.CurrentBalance`, `Posting` und `PostingAggregate` enthalten bereits alle benötigten Daten | Ausgeschlossen |
| Änderung realer Benutzerdaten | Verboten; Tests arbeiten mit kontrollierten Testdaten | Ausgeschlossen |
| Spekulative Massen-Storno-API | Der Massennachweis erfolgt über wiederholte Aufrufe der vorhandenen Einzeloperation | Ausgeschlossen |
| Merge, Push, Pull Request oder Closing-Keyword für #735 | Durch den Meta-Projektauftrag untersagt | Ausgeschlossen |
| Änderungen an `_scratchpad` | Durch den Meta-Projektauftrag untersagt | Ausgeschlossen |

## Akzeptanzszenarien

### Szenario 1: Buchung → Storno → Neubuchung (Happy Path)

**Ausgangszustand:** Ein Testbenutzer besitzt ein Girokonto mit produktionsäquivalent gebuchtem Bankposting über 100,00 € am 10.01.2026. `Account.CurrentBalance` beträgt 100,00 €; die Periodenaggregate für Buchungs- und Valutadatum enthalten 100,00 €. Es wurde kein Rebuild nach der Buchung ausgeführt.

**Ablauf:**
1. Die Buchungsgruppe wird über die vorhandene Einzelstorno-Operation storniert.
2. Der erzeugte offene Storno-Kontoauszug wird anschließend über den regulären Buchungspfad erneut gebucht.

**Erwartung:** Nach dem Storno betragen Kontosaldo und relevante Aggregate 0,00 €. Nach der Neubuchung entsprechen Kontosaldo und Aggregate dem neuen Buchungsbetrag. Die persistente Rohsumme der Bankpostings inklusive invertierter Stornos ist in jedem Schritt identisch mit `Account.CurrentBalance`.

### Szenario 2: Wiederholte Storno-/Neubuchungskette

**Ausgangszustand:** Wie Szenario 1, jedoch werden zwei unabhängige Storno-/Neubuchungszyklen mit unterschiedlichen korrigierten Beträgen ausgeführt.

**Erwartung:** Nach jedem Zyklus gilt exakt einmal der jeweils aktuelle korrigierte Betrag als Saldo und Aggregatbeitrag. Ältere, vollständig stornierte Beträge wirken nicht doppelt und fehlen nicht.

### Szenario 3: 82 Buchungen vom 29.05.2026

**Ausgangszustand:** Ein Testbenutzer besitzt ein Konto mit 82 kontrollierten, kontoführenden Bankbuchungen desselben Datums 29.05.2026 und bekannten unterschiedlichen Vorzeichen/Beträgen. Kontosaldo und Aggregate entsprechen zunächst der Rohsumme aller 82 Buchungen.

**Ablauf:** Die vorhandene Einzelstorno-Operation wird 82-mal nacheinander auf je eine dieser Buchungen angewendet — ohne neue Massen-API und ohne Rebuild.

**Erwartung:** Nach allen Einzelstornos beträgt die Rohsumme der Bankpostings einschließlich der invertierten Stornopostings 0,00 €; `Account.CurrentBalance` und die relevanten Aggregatsummen betragen ebenfalls 0,00 €. Es gibt keine persistent divergierenden Teilsalden oder Aggregate.

### Szenario 4: Ersetzung vorläufiger Buchung durch finale Kontoauszugsbuchung

**Ausgangszustand:** Eine vorläufige Bankbuchung über -80,00 € und ggf. ihre zugehörige Gruppe sind gespeichert; der Kontosaldo und die Aggregate enthalten diese -80,00 € genau einmal. Ein realer Kontoauszug enthält die zugehörige finale Buchung über -80,00 €.

**Ablauf:** Der Kontoauszug wird über den regulären `BookAsync`-Pfad gebucht; die vorläufige Buchung wird im selben Lauf ersetzt.

**Erwartung:** Der ursprüngliche vorläufige Betrag wird genau einmal aus Saldo und Aggregaten herausgenommen, die finale Buchung genau einmal eingerechnet. Endsaldo und Endaggregate enthalten -80,00 € einmal — nicht 0,00 €, nicht -160,00 € und nicht zusätzlich den vorläufigen Betrag.

### Szenario 5: Erzwungener Abbruch im Storno

**Ausgangszustand:** Wie Szenario 1. Der produktive Aggregatservice wird in einem relationalen SQLite-Test so ersetzt oder ummantelt, dass die Aggregatfortschreibung nach Beginn der Stornierungstransaktion kontrolliert fehlschlägt.

**Erwartung:** Nach dem Fehler sind weder Stornopostings noch geänderte IsReversed-Markierungen, Kontosalden oder Aggregate persistent. Der Ausgangszustand bleibt vollständig erhalten.

### Szenario 6: Erzwungener Abbruch der Sparplan-Istmeldung

**Ausgangszustand:** Ein aktiver Sparplan ist vorhanden. Die Aggregatfortschreibung in `ReportActualBalanceAsync` schlägt kontrolliert fehl.

**Erwartung:** Es bleibt kein persistentes Korrekturposting ohne Aggregat und kein Aggregat ohne Posting zurück; der vorherige Datenstand bleibt unverändert.

### Szenario 7: Gleiche Saldodarstellung in UI und MCP

**Ausgangszustand:** Ein Benutzer besitzt ein Konto mit produktionsäquivalent gebuchtem Saldo. Eine Stornierung wurde erfolgreich durchgeführt; kein Rebuild lief danach.

**Erwartung:** Die UI-Kontenübersicht `/list/accounts`, die UI-Kontodetailseite `/card/accounts/{id}` und der bestehende MCP-Lesepfad `fm_accounts_overview` liefern denselben aktuellen persistenten Kontosaldo. Dieser Saldo entspricht der Rohsumme der aktiven und stornierenden Bankpostings inklusive Vorzeichen.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|---|---|---|
| Aggregatfortschreibung | `IPostingAggregateService` wird um eine deltaorientierte Service-Layer-Methode `ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken cancellationToken)` ergänzt; `UpsertForPostingAsync` bleibt als kompatibler Wrapper für den Initialbetrag bestehen | Ein positiver/negativer Betragsdelta ist die fachlich präzise Operation beim Nullsetzen vorläufiger Postings. Zero-amount-Upserts weiterhin zu ignorieren verhindert Missbrauch, ohne bestehende additive Aufrufer zu brechen. |
| Kontosalden-Deltas | Neue interne Infrastruktur-Hilfskomponente `AccountBalanceDeltaApplier` zentralisiert Netting, Validierung und genau einmalige `AdjustBalance`-Aufrufe je Konto | Verhindert duplizierte Saldenlogik in Storno und vorläufiger Ersetzung und macht exactly-once pro Konto testbar. Kein eigener Speichervorgang — die äußere Transaktion bleibt führend. |
| Storno-Saldo | Nur Bankpostings mit `AccountId` erzeugen Kontosalden-Deltas; Security-, Contact- und SavingsPlan-Postings bleiben aggregat-/fachseitig, aber nicht kontosaldowirksam | `Account.CurrentBalance` ist ein Bankkontosaldo. Die kanonische Wahrheit ist die Rohsumme der Bankpostings, nicht aller fachlichen Nebenpostings. |
| Vorläufige Buchungen | Negative Kompensation auf Basis des vor `ZeroAmount()` erfassten Originalbetrags; Markerpostings mit Betrag 0 bleiben aggregatneutral | Erhält die bestehende fachliche Verlinkung und Ersetzungslogik, korrigiert aber genau einmal die zuvor fortgeschriebenen Beträge. |
| Sparplan-Istmeldung | Relationale Transaktion umfasst Validierung/Lesen des relevanten Zustands, Posting-Einfügung, Aggregatdelta und genau einen commitfähigen Speichervorgang | Verhindert persistente Teilzustände zwischen Posting und Aggregat und folgt dem bestehenden Transaktionsmuster der Buchungspfade. |
| Testdaten | E2E-/Integrationsseeds, die produktive Buchungszustände direkt in SQLite erzeugen, werden produktionsäquivalent um Saldo- und Aggregatfortschreibung ergänzt oder nutzen bestehende produktive Helfer | Ohne konsistente Seeds würden Tests zufällig alte Defekte oder unrealistische Zustände prüfen statt des produktiven Verhaltens. |

## Programmabläufe

### Normale Kontoauszugsbuchung als Referenz (unverändert)

1. `StatementDraftService.BookAsync` erwirbt den bestehenden Buchungs-Guard.
2. Für relationale Provider öffnet der Pfad die vorhandene Datenbanktransaktion und ruft `BookCoreAsync` auf.
3. `BookCoreAsync` erzeugt Bank-/Contact-/SavingsPlan-/Security-Postings, ruft für kontoführende Bankpostings genau einmal `Account.AdjustBalance` auf und fortgeschriebene Aggregate über `IPostingAggregateService`.
4. Der Commit erfolgt innerhalb der Transaktion; Fehler führen zum vollständigen Rollback. Cache-Invalidierungen bleiben bewusst nach dem Commit.
5. Dieser Ablauf wird nicht funktional geändert und dient als Referenz für exactly-once Saldenfortschreibung.

Beteiligte Klassen/Komponenten: `StatementDraftService`, `StatementDraftService.Aggregates`, `PostingAggregateService`, `Account`, `AppDbContext`

### Einzelstorno mit Salden- und Aggregatfortschreibung

1. `PostingReversalService.ReversePostingAsync` löst Besitzer und Zielposting weiterhin fail-closed auf und validiert die Gruppe.
2. Die Originalpostings werden in deterministischer Reihenfolge durch die vorhandenen guarded Updates atomar als storniert beansprucht.
3. Die bestehende Erstellung der Stornopostings bleibt unverändert: Beträge und Mengen werden invertiert, die Stornos erhalten eine gemeinsame neue Gruppen-ID und Rückverweise.
4. Für jedes neu erzeugte Stornoposting mit `PostingKind.Bank` und vorhandener `AccountId` wird dessen invertierter Betrag als Kontosalden-Delta gesammelt.
5. `AccountBalanceDeltaApplier` netted diese Deltas je Konto, lädt die betroffenen Konten nachverfolgt im selben `AppDbContext` und ruft je Konto genau einmal `AdjustBalance(netDelta)` auf. Der Helfer speichert nicht selbst.
6. Die Stornopostings, Saldenänderungen, Storno-StatementDraft-Erzeugung und Aggregat-Upserts der Stornopostings werden innerhalb derselben relationalen Transaktion gespeichert.
7. Erst nach erfolgreichem Commit bleibt der Zustand sichtbar. Bei jedem Fehler wird mit `CancellationToken.None` zurückgerollt und der bestehende Change-Tracker-Reset ausgeführt.
8. Ein manueller oder automatischer `RebuildForUserAsync` ist nicht Teil dieses Pfads.

Beteiligte Klassen/Komponenten: `PostingReversalService`, `AccountBalanceDeltaApplier`, `Account`, `Posting`, `PostingAggregateService`, `AppDbContext`

### Wiederholte Storno-/Neubuchungskette und 82-fache Einzelstornierung

1. Für den Kettennachweis wird nach einem erfolgreichen Storno der erzeugte Kontoauszug über den regulären Buchungspfad erneut gebucht; dieser zweite Schritt ist bewusst kein automatischer Reposting-Teil des Stornos.
2. Für den Massennachweis werden 82 unabhängige kontoführende Originalbuchungen erzeugt und anschließend 82-mal nacheinander dieselbe vorhandene Einzelstorno-Operation aufgerufen.
3. Jede Einzeloperation folgt dem Ablauf „Einzelstorno mit Salden- und Aggregatfortschreibung“.
4. Nach allen Operationen werden Rohsumme der Bankpostings, `Account.CurrentBalance` und Aggregatsummen verglichen; ein Rebuild ist nicht erlaubt.

Beteiligte Klassen/Komponenten: `PostingReversalService`, `StatementDraftService`, `AccountBalanceDeltaApplier`, `PostingAggregateService`

### Ersetzung vorläufiger Buchungen

1. `StatementDraftService.BookAsync`/`BookCoreAsync` führt `ReversePreliminaryPostingsAsync` weiterhin innerhalb derselben relationalen Buchungstransaktion aus.
2. `ReversePreliminaryPostingsAsync` bestimmt unverändert die ersetzbaren vorläufigen Bankpostings und alle unumkehrten Postings ihrer Gruppen.
3. Vor `ZeroAmount()` wird der bisherige `Amount` jedes Originalpostings als `originalAmount` erfasst.
4. Original und Marker werden wie bisher verlinkt; der Marker behält Betrag 0 und bleibt aggregatneutral.
5. Für jedes Original mit `originalAmount != 0` wird `ApplyAmountDeltaAsync(originalPosting, -originalAmount, ct)` aufgerufen. Dadurch werden Monat, Quartal, Halbjahr und Jahr für Buchungs- und effektives Valutadatum genau einmal um den negativen ursprünglichen Beitrag reduziert.
6. Für jedes betroffene Original mit `PostingKind.Bank` und vorhandener `AccountId` wird zusätzlich `-originalAmount` als Kontosalden-Delta an `AccountBalanceDeltaApplier` übergeben.
7. Die finalen Kontoauszugsbuchungen desselben Buchungslaufs durchlaufen anschließend den unveränderten normalen Buchungspfad und addieren ihre finalen Beträge genau einmal auf Saldo und Aggregate.
8. Alle Schritte werden gemeinsam committed oder gemeinsam zurückgerollt; es gibt keine separate Speicherung der Nullung.

Beteiligte Klassen/Komponenten: `StatementDraftService`, `StatementDraftService.Preliminary`, `PostingAggregateService`, `AccountBalanceDeltaApplier`, `Posting`, `Account`

### Atomare Sparplan-Istmeldung

1. `SavingsPlanService.ReportActualBalanceAsync` validiert Plan, Besitzer, Datum und Betrag weiterhin fachlich.
2. Für relationale Provider wird vor dem ersten mutierenden Lesen/Schreiben eine Datenbanktransaktion geöffnet; der InMemory-Provider behält den bestehenden nicht relationalen Testpfad.
3. Das neue SavingsPlan-Posting wird dem Kontext hinzugefügt.
4. `IPostingAggregateService.UpsertForPostingAsync` bzw. die gemeinsame Delta-Kernlogik fügt denselben Betrag den Aggregaten hinzu.
5. Es erfolgt genau ein `SaveChangesAsync` für Posting und Aggregat innerhalb der Transaktion; danach wird committed.
6. Schlägt Validierung, Postinginsert, Aggregatupsert oder Speichern fehl, wird mit `CancellationToken.None` zurückgerollt. Kein persistentes Teilposting und kein Teilaggregat bleibt zurück.
7. Die bisherige Konstruktor-Optionalität des Aggregatservices wird entfernt; Testinstanzen erhalten den produktiven `PostingAggregateService` bzw. ein kontrolliertes Failing-Testdouble nur für Abbruchtests.

Beteiligte Klassen/Komponenten: `SavingsPlanService`, `IPostingAggregateService`, `PostingAggregateService`, `AppDbContext`

### Konsistente Lesepfade (unverändert)

1. UI-Kontenübersicht und UI-Kontodetail lesen weiterhin den persistierten `Account.CurrentBalance` über die vorhandenen REST-/DTO-/ViewModel-Pfade.
2. MCP `fm_accounts_overview` liest denselben persistenten Wert.
3. Es gibt keine Änderung an Verträgen, Queries oder Darstellung; die Konsistenz entsteht ausschließlich durch korrekte Schreibpfade und wird durch Tests nachgewiesen.

Beteiligte Klassen/Komponenten: `AccountsController`, Account-ViewModels, `FmAccountsOverviewTool`, `AccountDto`

## Neue Klassen

| Klasse | Typ | Zweck |
|---|---|---|
| `AccountBalanceDeltaApplier` | interne statische Hilfsklasse in `FinanceManager.Infrastructure/Accounts` | Zentralisiert Netting und exactly-once Anwendung von Kontosalden-Deltas im aktuellen `AppDbContext`, ohne selbst zu speichern. Ein unmittelbar zugehöriger kleiner Werttyp `AccountBalanceDelta` darf in derselben Datei liegen. |

## Änderungen an bestehenden Klassen

### `IPostingAggregateService` (Interface)

- **Neue Methoden:** `ApplyAmountDeltaAsync(Posting posting, decimal amountDelta, CancellationToken cancellationToken)` — schreibt einen positiven oder negativen Betragsdelta eines bereits bestehenden Postings in alle relevanten Periodenaggregate fort; speichert nicht selbst.
- **Geänderte Methoden:** `UpsertForPostingAsync` bleibt erhalten und delegiert semantisch auf die Delta-Kernlogik mit dem aktuellen `posting.Amount`; Betrag 0 bleibt ein No-Op.

### `PostingAggregateService` (Service)

- **Neue Methoden:** `ApplyAmountDeltaAsync` — gemeinsame Implementierung für Buchungs- und Valutaperioden; negative Deltas sind zulässig; keine eigene `SaveChanges`-Verantwortung.
- **Geänderte Methoden:** `UpsertForPostingAsync` wird auf die gemeinsame Delta-Kernlogik umgestellt, ohne die bestehende Datums-/Perioden-/Subtype-Semantik zu verändern.
- **Keine Änderung:** `RebuildForUserAsync` bleibt ein explizit manueller/technischer Rebuild und wird nicht in Normalpfade eingebaut.

### `PostingReversalService` (Service)

- **Geänderte Methoden:** `ReversePostingAsync` sammelt die Beträge neu erzeugter Bank-Stornopostings, ruft `AccountBalanceDeltaApplier` innerhalb der bestehenden Transaktion auf und lässt Saldenänderungen gemeinsam mit Stornopostings und Aggregaten committen bzw. zurückrollen.
- **Keine neue Massenoperation:** Die API bleibt eine Einzelstorno-Operation.

### `StatementDraftService` / `StatementDraftService.Preliminary` (partielle Services)

- **Geänderte Methoden:** `ReversePreliminaryPostingsAsync` erfasst Originalbeträge vor `ZeroAmount`, ruft negative Aggregatdeltas für alle betroffenen Originalpostings und negative Kontosalden-Deltas für betroffene Bankpostings auf; Zero-Marker bleiben neutral.
- **Geänderte Methoden:** Der umschließende `BookCoreAsync`-Ablauf stellt sicher, dass Kompensation und finale Buchung in derselben Transaktion landen; keine zweite getrennte Speichertransaktion.

### `SavingsPlanService` (Service)

- **Geänderte Methoden:** `ReportActualBalanceAsync` verwendet bei relationalen Providern eine übergreifende Transaktion und genau einen gemeinsamen Speichervorgang für Posting und Aggregat.
- **Geänderter Konstruktor:** `IPostingAggregateService` wird als verbindliche produktive Abhängigkeit behandelt; testspezifische Failing-Doubles sind nur für Abbruchtests zulässig.

### `SecurityReversalSeedHelper` (E2E-Testhilfe)

- **Geänderte Hilfsmethoden:** Seeds, die produktionsäquivalente Kontobuchungen direkt erzeugen, setzen Kontosalden und Aggregate konsistent oder nutzen produktive/mehrfach verwendete Seed-Operationen.
- **Zweck:** Keine Produktivlogik; ausschließlich realistische Testausgangszustände.

### `McpPostingReverseEndToEndTests` und benachbarte Testseeds (Integrationstestinfrastruktur)

- **Geänderte Hilfsmethoden:** Direkt erzeugte produktionsförmige Buchungsgruppen erhalten konsistenten Kontosaldo und konsistente Aggregate, damit der MCP-Lesepfad den produktiven Endzustand prüft.

## Datenbankmigrationen

Keine.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---|---|---|
| `AccountBalanceDelta` | Netto-Deltas 0 werden übersprungen; jedes andere Delta benötigt ein vorhandenes Konto | Fehlendes Konto führt zu einer Ausnahme und damit zum Rollback der äußeren Transaktion |
| `AccountBalanceDeltaApplier` | Mehrere Deltas desselben Kontos werden vor der Anwendung nettiert; je Konto erfolgt höchstens ein `AdjustBalance`-Aufruf | Bei geladenem Kontenbestand ungleich den angeforderten IDs wird fail-closed abgebrochen |
| `ApplyAmountDeltaAsync` | `amountDelta == 0` ist ein No-Op; negative und positive Deltas sind zulässig | Null-Posting oder ungültige referenzielle Mindestdaten folgen den bestehenden Guard-/Aggregate-Konventionen |
| `ReversePreliminaryPostingsAsync` | Kompensation verwendet ausschließlich den vor dem Nullsetzen erfassten Originalbetrag | Abweichungen erzeugen keine teilpersistente Nullung, weil die äußere Transaktion zurückrollt |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Bestehende Aggregat-Aufrufer:** `UpsertForPostingAsync` bleibt bestehen; normale Buchungen, Stornos und Report-Tests müssen unverändert weiterlaufen.
- **Tests mit InMemory-Provider:** EF InMemory bildet keine echten relationalen Transaktionen ab. Rollback- und Atomaritätsnachweise müssen SQLite nutzen; bestehende InMemory-Tests bleiben funktionale, aber keine Transaktionsbeweise.
- **Direkt seedende Tests:** Bisher unrealistische Seeds können nach Korrektur andere Salden/Aggregate liefern. Betroffene Testerwartungen müssen auf produktionsäquivalente Werte aktualisiert werden, ohne fachliche Sicherheits-/FIFO-Semantik zu ändern.
- **Sparplan-Service-Konstruktor:** Testinstanzen ohne Aggregatservice müssen angepasst werden; produktive DI liefert die Abhängigkeit bereits.
- **Wertpapierlogik:** Security-Mengen werden durch die Salden-Deltas nicht verändert. Regressionen aus #740 müssen unverändert grün bleiben.
- **Mehrere Bankpostings in einer Gruppe:** Das Netting je Konto muss auch hier exactly-once bleiben; fehlende Konten dürfen nicht stillschweigend ignoriert werden.

## Umsetzungsreihenfolge

1. **Rote Aggregat- und Saldenbasis testschreiben**
   - Voraussetzungen: Bestehende Testprojekte, SQLite-Testinfrastruktur, `Posting`, `Account`, `PostingAggregateService` sind vorhanden.
   - Beschreibung: Zuerst fehlschlagende SQLite-/Unit-Regressionstests für `ApplyAmountDeltaAsync`, `AccountBalanceDeltaApplier`, Storno-Saldo, 82-faches Einzelstorno, vorläufige Ersetzung und Sparplan-Rollback anlegen.

2. **Deltaorientierte Aggregat-API einführen**
   - Voraussetzungen: Schritt 1; vorhandene `IPostingAggregateService`-Implementierung und direkte Aggregattests.
   - Beschreibung: `ApplyAmountDeltaAsync` in Interface und Implementierung ergänzen; `UpsertForPostingAsync` als Wrapper erhalten; alle Produktivaufrufer kompilieren unverändert.

3. **Kontosalden-Delta-Helfer implementieren**
   - Voraussetzungen: `Account.AdjustBalance` und EF-Core-Infrastruktur vorhanden; Schritt 1.
   - Beschreibung: `AccountBalanceDeltaApplier` anlegen und mit Unit-/SQLite-Tests für Netting, Zero-Skip, fehlende Konten und exactly-once absichern.

4. **Einzelstorno atomar korrigieren**
   - Voraussetzungen: Schritte 2 und 3; vorhandene Reversal-Transaktion, Claim-Updates und Rollback-/Tracker-Reset.
   - Beschreibung: Bank-Stornobeträge als Salden-Deltas in `ReversePostingAsync` integrieren; keine eigene Speicherung im Helfer; rote Reversaltests grün machen.

5. **Vorläufige Ersetzung atomar korrigieren**
   - Voraussetzungen: Schritte 2 und 3; bestehender `BookAsync`-Transaktionsrahmen.
   - Beschreibung: Originalbeträge vor `ZeroAmount` erfassen, negative Aggregatdeltas und Kontosalden-Deltas anwenden, Zero-Marker neutral lassen und die finalen Buchungen unverändert im selben Commit fortzuschreiben.

6. **Sparplan-Istmeldung atomar machen**
   - Voraussetzungen: Schritt 2; produktive DI für `IPostingAggregateService` vorhanden.
   - Beschreibung: Transaktionsgrenze und einzelnen Speichervorgang in `ReportActualBalanceAsync` herstellen, Konstruktor-/Testinstanzen produktionsäquivalent machen und Abbruchtest grün machen.

7. **Integrations-, MCP- und E2E-Seeds/Nachweise ergänzen**
   - Voraussetzungen: Schritte 2 bis 6; vorhandene `McpIntegrationTestBase`, `SecurityReversalSeedHelper`, `AccountsApiSeedHelper` und Playwright-Fixtures.
   - Beschreibung: Seeds produktionsäquivalent korrigieren; MCP-Saldo- und UI-Übersicht/Detail-Konsistenztests ergänzen; keine neue UI oder MCP-Verträge bauen.

8. **Vollständige Regression und Reviewvorbereitung**
   - Voraussetzungen: Schritte 1 bis 7 implementiert.
   - Beschreibung: Betroffene Unit-, Integrations- und E2E-Tests ausführen, fehlerhafte alte Erwartungen nur dort anpassen, wo unrealistische Seeds korrigiert wurden, und Ergebnisse für den Lifecycle-Testlauf dokumentieren.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|---|---|---|
| `ApplyAmountDeltaAsync_NegativeDelta_ReducesAllBookingAndValutaPeriods` | `PostingAggregateServiceTests_Delta` | Negatives Delta reduziert Monat/Quartal/Halbjahr/Jahr für beide Datumsarten genau einmal |
| `ApplyAmountDeltaAsync_ZeroDelta_DoesNotCreateOrChangeAggregates` | `PostingAggregateServiceTests_Delta` | Zero-Delta bleibt No-Op |
| `UpsertForPostingAsync_ExistingBehavior_DelegatesToDeltaLogic` | `PostingAggregateServiceTests_Delta` | Kompatibilität der bestehenden Upsert-Semantik |
| `ApplyAsync_MultipleDeltasSameAccount_AdjustsBalanceOnce` | `AccountBalanceDeltaApplierTests` | Netting und exactly-once je Konto |
| `ApplyAsync_ZeroNetDelta_SkipsMissingAccountRequirement` | `AccountBalanceDeltaApplierTests` | Nullsummen sind neutral |
| `ApplyAsync_MissingAccount_ThrowsAndDoesNotAdjustOtherAccounts` | `AccountBalanceDeltaApplierTests` | Fail-closed-Verhalten ohne Teilanwendung im selben Kontext |
| `ReversePostingAsync_BankPosting_AdjustsCurrentBalanceByInvertedAmount` | `PostingReversalServiceTests_BalanceConsistency` | Einzelstorno korrigiert `Account.CurrentBalance` ohne Rebuild |
| `ReversePostingAsync_ReversalChain_MatchesRawBankSumWithoutRebuild` | `PostingReversalServiceTests_BalanceConsistency` | Storno-/Neubuchungskette und Rohsummen-Semantik |
| `ReversePostingAsync_EightyTwoSingleReversals_LeavesZeroBalanceAndAggregates` | `PostingReversalServiceTests_BalanceConsistency` | 82 Buchungen vom 29.05.2026, wiederholte Einzeloperation, Endsummen |
| `ReversePostingAsync_AggregateFailure_RollsBackPostingsBalanceAndAggregates` | `PostingReversalServiceTests_RollbackReset` oder neue passende SQLite-Topic-Klasse | Kein persistenter Teilzustand bei erzwungenem Aggregatfehler |
| `BookAsync_PreliminaryReplacement_NetsOriginalAndFinalAmountExactlyOnce` | `StatementDraftBookingTests_PreliminaryConsistency` | Vorläufiger Betrag weder doppelt noch fehlend in Saldo/Aggregaten |
| `BookAsync_PreliminaryReplacementFailure_RollsBackOriginalBalanceAndAggregates` | `StatementDraftBookingTests_PreliminaryConsistency` | Keine teilpersistente Nullung bei Fehler |
| `ReportActualBalanceAsync_AggregateFailure_RollsBackPostingAndAggregate` | `SavingsPlanServiceActualReportTests` | Atomarität bzw. vollständiger Rollback der Sparplan-Istmeldung |
| `ReportActualBalanceAsync_ValidReport_PersistsPostingAndAggregateInSingleCommittedUnit` | `SavingsPlanServiceActualReportTests` | Positivnachweis der produktiven Speicherung |
| `FmPostingReverse_CompletedReversal_AccountsOverviewShowsRawBankSum` | `McpPostingReverseEndToEndTests` oder neue MCP-Topic-Klasse | MCP-Kontosaldo nach produktivem Storno ohne Rebuild |
| `ReverseSecurityPosting_AfterReversal_AccountOverviewAndCardShowSameBalance` | `PostingReversalPlaywrightTests` oder neue E2E-Topic-Klasse desselben Flusses | UI-Übersicht und UI-Detail zeigen denselben persistenten Saldo |
| Produktionsäquivalente Seed-Hilfserweiterung | `SecurityReversalSeedHelper` / lokale MCP-Seed-Helfer | Kontosaldo und Aggregate direkt seedender Buchungsgruppen konsistent setzen |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|---|---|
| `PostingReversalServiceTests*` | Mocked Aggregate reichen nicht mehr aus; Salden- und echte Aggregatbehauptungen sowie SQLite-Transaktionsnachweise kommen hinzu |
| `StatementDraftBookingTests.cs` | Bestehende Hilfen werden für vorläufige Replacement-Szenarien erweitert; unrealistische Saldenannahmen werden korrigiert |
| `SavingsPlanServiceActualReportTests.cs` und andere `new SavingsPlanService(db)`-Tests | Aggregatservice wird produktionsäquivalent injiziert; Abbruchtest nutzt kontrolliertes Failing-Double |
| `PostingAggregatesTests.cs` und subtypebezogene Aggregattests | Bestehende Upsert-Kompatibilität muss nach Refactoring grün bleiben |
| `PostingReversalPlaywrightTests.cs` | Produktionsäquivalente Seeds und zusätzliche UI-Saldoprüfung |
| `McpPostingReverseEndToEndTests.cs` | Produktionsäquivalente Seeds und zusätzliche MCP-Saldoprüfung |
| Security-/Portfolio-Tests, die `SecurityReversalSeedHelper` verwenden | Korrigierte Seeds können Salden/Aggregate realistisch verändern; Erwartungen nur dort anpassen, wo sie bisher unrealistisch waren |

### E2E-Tests (Pflicht)

| Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium |
|---|---|---|
| Storno über Browser, danach UI-Übersicht und UI-Detail mit identischem Saldo | `FinanceManager.Tests.E2E/Tests/Postings/PostingReversalPlaywrightTests.cs` bzw. fokussierte neue Topic-Klasse | Kriterium 5 für UI-Übersicht/UI-Detail und Kriterium 1 im realen Browserpfad |
| Produktionsäquivalentes E2E-Seed eines reversal-fähigen Kontos | `FinanceManager.Tests.E2E/Helpers/SecurityReversalSeedHelper.cs` indirekt über den Browser-Test | Keine Rebuild-Abhängigkeit und realistische Browser-Persistenz |
| MCP `fm_accounts_overview` nach echtem `fm_posting_reverse`-Approvalflow | `FinanceManager.Tests.Integration/McpPostingReverseEndToEndTests.cs` bzw. benachbarte MCP-Topic-Klasse | Kriterium 5 für MCP sowie Kriterium 6 auf Protokollebene |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|---|---|
| `PostingReversalPlaywrightTests` | Zusätzliche Abfrage von Kontenübersicht und Kontodetail nach erfolgreicher Stornierung |
| Tests mit `SecurityReversalSeedHelper` | Produktionsäquivalente Salden-/Aggregatseeds statt bisher unvollständiger Direktseeds |

## Offene Punkte

Keine.

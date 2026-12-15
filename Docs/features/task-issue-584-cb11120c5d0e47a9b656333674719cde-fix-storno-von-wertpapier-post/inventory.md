# Bestandsaufnahme: fix: Storno von Wertpapier-Postings schlägt fehl (Cannot determine owner for posting)

Analysiert wurde der Storno-/Owner-/Posting-Gruppen-Kontext (`PostingReversalService`, Controller-Statusmapping, Datenmodell, Anlagepfade, MCP-/UI-Aufrufpfade, Persistenz/Transaktionen) bezogen auf die Anforderung aus GitHub-Issue #584.

## Zusammenfassung

- **Fehlerursache im Code bestätigt:** `GetPostingOwnerUserIdAsync` (`PostingReversalService.cs:338`) kennt ausschließlich den Pfad `AccountId` → `Account.OwnerUserId` und wirft sonst exakt die im Issue gemeldete `InvalidOperationException("Cannot determine owner for posting {id}: no account reference found")`. Der für Contact angedachte Fallback ist nur ein unimplementierter Kommentar.
- **Produktiv erzeugte Postings ohne `AccountId` sind die Regel, nicht die Ausnahme:** `StatementDraftService` legt Contact-, SavingsPlan- und sämtliche Security-Postings (Haupt/Fee/Tax) grundsätzlich mit `accountId: null` an; nur das Bank-Posting der Buchungsgruppe trägt eine `AccountId`. Die SavingsPlan-Istmeldung (`SavingsPlanService.ReportActualBalanceAsync`) erzeugt zudem ein **ungroupiertes** Posting (`GroupId = Guid.Empty`, kein Bank-Posting in einer Gruppe).
- **Zweiter Fehlschlagspunkt bestätigt:** `CreateReversalStatementDraftAsync` (`PostingReversalService.cs:253`) wirft bei `AccountId == null` des angefragten Postings mitten in der Transaktion — selbst ein gefixter Owner-Lookup allein liefe wieder in einen Rollback.
- **Statusmapping bestätigt:** `POST /api/postings/{id}/reverse` bildet jede nicht bereits-storniert-bezogene `InvalidOperationException` auf **400** ab; die im Interface/Controller-XML dokumentierte `UnauthorizedAccessException` → 403 wird vom Service nie geworfen. `GET /api/postings/{id}/validate-reversal` ruft `CanReverseAsync` ohne try/catch — die Owner-Exception eskaliert zu **500**. Der Integrationstest `ReversePosting_ShouldReturn400_WhenUserIsNotOwner` zementiert das 400-Verhalten derzeit als Erwartung.
- **Gruppenaufloesung und Storno-Mechanik selbst sind vorhanden und getestet:** All-or-nothing über `GroupId`, Reversal-Postings mit negiertem Betrag in neuer gemeinsamer `GroupId`, Draft-Spiegelung inkl. Contact/SavingsPlan/Security-Zuordnung und Fee/Tax-Summen, Portfolio-Cache-Invalidierung.
- **Owner-Auflösung über alle vier Entitätstypen existiert bereits als Muster** im selben Controller (`GetById`, Zeile 66–71, und `GetGroupLinksAsync`) — nur nicht im `PostingReversalService`.
- **Testlücke bestätigt:** Alle bestehenden Tests legen Security-/Contact-/SavingsPlan-Postings mit `AccountId` an (nicht produktionsnah); `CanReverseAsync_ShouldThrow_WhenPostingHasNoAccount` erwartet sogar das Fehlverhalten. Es gibt keinen Test für den produktiven Shape (kontoloses Posting mit Bank-Posting in der Gruppe; ungroupierte Istmeldung).
- **Vertragsdetail:** `ReversalResultDto.StatementDraftId` ist nicht nullable — relevant für den offenen Punkt „Buchungsgruppe ohne Bank-Posting".
- **Parallelimplementierung beachten:** `ReversePreliminaryPostingsAsync` (`StatementDraftService.Preliminary.cs`) implementiert ein eigenes Storno-Verfahren (ZeroAmount + Marker) unabhängig vom `PostingReversalService`.
- **MCP/UI:** `fm_posting_reverse` und die Ribbon-Aktion im `PostingsCardViewModel` rufen denselben Service ohne eigene Owner-Logik — sie profitieren indirekt vom Fix; im MCP-Handler werden Exceptions bei kontolosen Postings aktuell nicht sauber klassifiziert.

Test-Ausgangszustand: Baseline-Lauf `dotnet test FinanceManager.sln` auf Commit `f3b477e5` — **Unit 3423/3423 und Integration 245/245 erfolgreich** (darunter alle bestehenden Reversal-Tests); E2E 303 bestanden / **5 nachgewiesene Fehlschläge** (4× Timeout in `QuickEditSessionExpiryPlaywrightTests`, 1× `AccountsList_DesktopViewports_NoTableHorizontalOverflow`), alle ohne Bezug zum Storno-Bereich. Details und Nachweis: [Tests](inventory/tests.md).

## Details

- [Datenmodell](inventory/models.md) — `Posting`, `Account`, `Security`, `Contact`, `SavingsPlan`, `StatementDraft`, Anlagepfade in `StatementDraftService`/`SavingsPlanService`/`StatementDraftService.Preliminary`
- [Logik](inventory/logic.md) — `PostingReversalService`, `PostingsController`, `FmPostingReverseHandler`, `PostingsCardViewModel` (UI)
- [Enums](inventory/enums.md) — `PostingKind`, `SecurityPostingSubType`, `SavingsPlanPostingSubType`, `BankPostingType`
- [Interfaces](inventory/interfaces.md) — `IPostingReversalService`, DTO-Verträge, Neben-Interfaces
- [Tests](inventory/tests.md) — Test-Ausgangszustand mit Nachweisen, Testklassen, Hilfsmethoden, Testlücken

Eine projektweite Konventionsänderung liegt nicht vor; ein Querschnittsdokument entfällt daher.

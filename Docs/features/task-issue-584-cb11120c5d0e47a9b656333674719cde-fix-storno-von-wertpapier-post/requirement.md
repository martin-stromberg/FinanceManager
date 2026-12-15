# Übersetzte Anforderung: fix: Storno von Wertpapier-Postings schlägt fehl (Cannot determine owner for posting)

**Quelle:** GitHub-Issue #584, Aufgaben-ID `cb11120c-5d0e-47a9-b656-333674719cde`

## Anforderungstyp

`Fehlerbericht`

- **Beobachtetes Fehlverhalten:** Das Storno eines Wertpapier-Postings über `POST /api/postings/{id}/reverse` (sowie über die UI und die MCP-Schnittstelle `fm_posting_reverse`) schlägt stets mit `400 Bad Request` fehl: `Cannot determine owner for posting {id}: no account reference found`. Betroffen ist strukturell jedes `Posting` ohne `AccountId` — dazu gehören sämtliche Security-Postings (werden in `StatementDraftService` grundsätzlich mit `accountId: null` angelegt), die Ist-Saldo-Korrekturbuchung von SavingsPlans sowie Contact-Postings. Nach einem reinen Owner-Lookup-Fix würde der Storno erneut in `CreateReversalStatementDraftAsync` scheitern (`"Cannot create statement draft for posting without account"`, mitten in der Transaktion mit Rollback). Zusätzlich liefert `GET /api/postings/{id}/validate-reversal` für solche Postings `500` statt eines `ReversalValidationDto`, und fehlende Berechtigung wird als `400` statt des dokumentierten `403` ausgeliefert.
- **Erwartetes Verhalten:** Das Storno eines Postings ohne `AccountId` (insbesondere eines Security-Postings mit Bank-Posting in derselben `GroupId`) ist erfolgreich (`200`) und kehrt die gesamte Buchungsgruppe um. Der Besitzer der Buchung wird zuverlässig über die vorhandenen Referenzen des Postings ermittelt, ein Storno durch fremde Benutzer wird mit korrektem HTTP-Status abgelehnt, und `validate-reversal` liefert für Nicht-Account-Postings ein reguläres `ReversalValidationDto` statt eines Serverfehlers.

## Fachliche Zusammenfassung

Der `PostingReversalService` ist so zu korrigieren, dass die Besitzer-Ermittlung (`GetPostingOwnerUserIdAsync`) einer Buchung nicht ausschließlich über `AccountId` erfolgt, sondern über die weiteren fachlichen Referenzen des Postings (`SecurityId`, `ContactId`, `SavingsPlanId`, ggf. Bank-Posting der Buchungsgruppe). Zudem ist die Erzeugung des Reversal-StatementDrafts so anzupassen, dass als Draft-Grundlage ein Bank-Posting der Buchungsgruppe dient, und die HTTP-Status-Abbildung sowie der Validierungs-Endpunkt sind auf demselben Codepfad zu bereinigen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein einzelnes `Posting` (ggf. eingebettet in seine Buchungsgruppe über `GroupId`), das per Storno-Aktion umgekehrt werden soll — unabhängig davon, ob es eine `AccountId` trägt.
- **Auslösende Ereignisse:** Nutzeraktion über die UI bzw. den API-Endpunkt `POST /api/postings/{id}/reverse` (auch über die MCP-Schnittstelle `fm_posting_reverse`); Validierungsanfrage über `GET /api/postings/{id}/validate-reversal`.
- **Erwartete Wirkung:** Erfolgreiches Storno kehrt die gesamte Buchungsgruppe des Postings um (HTTP `200`); nicht berechtigte oder nicht stornierbare Anfragen werden sauber und nachvollziehbar mit korrektem HTTP-Status abgelehnt; `validate-reversal` liefert ein `ReversalValidationDto` statt `500`.
- **Umgang mit fehlenden Objekten:**
  - Posting ohne `AccountId` mit `SecurityId`/`ContactId`/`SavingsPlanId`: Owner über die jeweilige Entität auflösen (wiederverwenden der vorhandenen `OwnerUserId`).
  - Posting ohne jede direkte Referenz: optional letzter Fallback über das Bank-Posting derselben `GroupId`; wenn auch das fehlt (z. B. ungroupiertes SavingsPlan-Posting), sauber ablehnen statt Exception.
  - Buchungsgruppe ohne Bank-Posting: Verhalten ist zu klären (offener Punkt) — Reversal-StatementDraft entfällt oder wird anders abgebildet.
- **Scope-Ausschlüsse:** Keine explizit genannten; in der Klarstellung enthalten ist, dass der Fix empfohlenermaßen für alle Posting-Arten ohne `AccountId` gilt, nicht nur für `PostingKind.Security` (offener Punkt). Das 400/403/500-Statusmapping ist ggf. separat zu verfolgen (offener Punkt).

## Betroffene Klassen und Komponenten

- `PostingReversalService` (`FinanceManager.Infrastructure/Postings/PostingReversalService.cs`):
  - `GetPostingOwnerUserIdAsync` (~Zeile 338) — Owner-Auflösung erweitern
  - `CreateReversalStatementDraftAsync` (~Zeile 255) — Draft-Basis auf Bank-Posting der Gruppe umstellen
  - `CanReverseAsync`, `ReversePostingAsync` — Exception-Verhalten / Validierungsrückgabe
- Controller für `POST /api/postings/{id}/reverse` und `GET /api/postings/{id}/validate-reversal` — HTTP-Status-Mapping (`403` statt `400` bei fehlender Berechtigung, kein `500` bei validate-reversal)
- Datenmodell (nur gelesen, nicht erweitert): `Posting`, `Account`, `Security`, `Contact`, `SavingsPlan` — jeweils mit `OwnerUserId` bzw. Referenz-IDs
- Anlage-Pfade (Kontext, ggf. nicht geändert): `StatementDraftService.cs` (~Zeilen 2476, 2819), `SavingsPlanService.cs` (~Zeile 646)
- Tests: `PostingReversalServiceTests` — produktionsnahe Posting-Shapes ohne `AccountId` (mit und ohne `GroupId`); die bestehenden Tests legen Security-Postings fälschlich mit `AccountId` an und decken den Fehler nicht ab
- MCP-Schnittstelle `fm_posting_reverse` — profitiert indirekt, keine eigene Änderung erkennbar

## Implementierungsansatz

- `GetPostingOwnerUserIdAsync` um eine mehrstufige Owner-Auflösung erweitern, in der im Issue empfohlenen Reihenfolge:
  1. `AccountId` → `Account.OwnerUserId` (bisheriger Pfad)
  2. `SecurityId` → `Security.OwnerUserId`
  3. `ContactId` → `Contact.OwnerUserId`
  4. `SavingsPlanId` → `SavingsPlan.OwnerUserId`
  5. Optionaler letzter Fallback: Bank-Posting derselben `GroupId` (analog `GetRelatedPostingsAsync`)
- `CreateReversalStatementDraftAsync` so anpassen, dass als Draft-Grundlage ein Bank-Posting aus der Buchungsgruppe gewählt wird statt pauschal das angefragte Posting.
- Erweiterung einer bestehenden Klasse (kein neues Interface); Abhängigkeiten zu `Account`-, `Security`-, `Contact`- und `SavingsPlan`-Entitäten über den vorhandenen DbContext.
- Annahme: Der Regressionstest nach `/fix-with-test` reproduziert zunächst das Fehlverhalten mit produktionsnahem Posting-Shape (Security-Posting ohne `AccountId`, mit Bank-Posting in der Gruppe).

## Konfiguration

Nicht erforderlich — das Verhalten ist eine Fehlerkorrektur ohne Konfigurationsbedarf.

## Offene Fragen

- Gilt der Fix für alle Posting-Arten ohne `AccountId` (empfohlen) oder nur für `PostingKind.Security` (laut Issue-Titel)?
- Verhalten beim Storno einer Buchungsgruppe ohne Bank-Posting bzw. eines ungroupierten Postings (z. B. SavingsPlan-Istmeldung): Reversal-StatementDraft entfällt, oder soll er anders abgebildet werden?
- Soll `CanReverseAsync` eine nicht auflösbare Owner-Bestimmung als Validierungsfehler im `ReversalValidationDto` melden statt eine Exception zu werfen?
- Wird das 400/403/500-Statusmapping in diesem Issue mitkorrigiert oder separat verfolgt?

## Akzeptanzkriterien (aus der Anforderung)

- Storno eines Security-Postings (mit Bank-Posting in derselben `GroupId`) liefert `200` und kehrt die gesamte Gruppe um.
- Storno eines ungroupierten SavingsPlan-Postings ohne `AccountId` ist möglich bzw. wird sauber und nachvollziehbar abgelehnt.
- Storno durch einen fremden Benutzer wird zuverlässig abgelehnt (keine Fehlauskunft über den Owner, korrekter HTTP-Status).
- `validate-reversal` liefert für Nicht-Account-Postings ein `ReversalValidationDto` statt `500`.
- `PostingReversalServiceTests` enthält Fälle mit produktionsnahen Posting-Shapes (ohne `AccountId`, mit und ohne `GroupId`).

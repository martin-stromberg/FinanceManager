# Release Notes

## Important Notes Before Update

- There are no special notices.

## What's New

- Statement import: Sparkasse transaction CSV exports are now supported — the unmodified file from the account's transaction export dialog can be uploaded in all three CSV header variants ("CSV", "camt.052 v2/v8 als CSV", "MT940 als CSV"); format, bank ("Sparkasse") and account assignment are detected automatically from the quoted header and the `Auftragskonto` IBAN, only booked transactions (`Info` = "Umsatz gebucht") are imported, and files covering multiple accounts produce one statement draft per account (issue #563).
- Statement import: MT940/SWIFT text statements from Sparkasse online banking (.TXT) are now supported — the unmodified export file is recognized by its tag structure (`:20:`/`:25:`/`:60:`), all day blocks of a file are merged into a single statement draft, a German IBAN is derived automatically from the `:25:` bank code/account number via the mod-97 procedure for account assignment, and only booked movements (`N` transaction codes, no `EC`/`ED` pending marks) are imported; the bank is reported as "Sparkasse" in mass import (issue #563).
- MCP: the read tool `fm_securities_analysis` now always returns a top-level `latestPrice` field `{ close, date }` per security — the most recently stored closing price and its date — in both the list and the single-security query, regardless of `includePrices`/`priceTake`; `latestPrice` is `null` when no price is stored and is still returned when `hasPriceError` is set (the flag remains an independent signal), so the previous `includePrices: true` + `priceTake: 1` workaround is no longer needed (issue #559).

## Wichtige Hinweise vor dem Update

- Es gibt keine besonderen Hinweise.

## Neuerungen

- Kontoauszugsimport: Umsatz-CSV-Exporte der Sparkasse werden jetzt unterstützt — die unveränderte Datei aus dem Umsatzexport-Dialog des Kontos kann in allen drei CSV-Header-Varianten („CSV", „camt.052 v2/v8 als CSV", „MT940 als CSV") hochgeladen werden; Format, Bank („Sparkasse") und Kontozuordnung werden automatisch über die quotierte Kopfzeile und die `Auftragskonto`-IBAN erkannt, nur gebuchte Umsätze (`Info` = „Umsatz gebucht") werden importiert, und Dateien mit mehreren Konten erzeugen je Konto einen Auszugsentwurf (Issue #563).
- Kontoauszugsimport: MT940/SWIFT-Textexporte der Sparkasse (.TXT) werden jetzt unterstützt — die unveränderte Datei aus dem Online-Banking wird an ihrer Tag-Struktur (`:20:`/`:25:`/`:60:`) erkannt, alle Tagesblöcke einer Datei fließen in einen einzigen Auszugsentwurf, eine deutsche IBAN wird automatisch aus der `:25:`-Bankleitzahl/Kontonummer per mod-97-Verfahren für die Kontozuordnung abgeleitet, und nur gebuchte Umsätze (`N`-Transaktionscodes, keine `EC`/`ED`-Vormerkposten) werden importiert; im Massenimport erscheint die Bank als „Sparkasse" (Issue #563).
- MCP: Das Lesetool `fm_securities_analysis` liefert jetzt je Wertpapier ein immer vorhandenes Top-Level-Feld `latestPrice` `{ close, date }` — den zuletzt gespeicherten Schlusskurs samt Datum — in der Listen- wie in der Einzelabfrage, unabhängig von `includePrices`/`priceTake`; `latestPrice` ist `null`, wenn kein Kurs gespeichert ist, und wird auch bei gesetztem `hasPriceError` ausgegeben (das Flag bleibt eigenständiges Signal) — der bisherige Workaround `includePrices: true` + `priceTake: 1` entfällt damit (Issue #559).

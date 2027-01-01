# Lokale Vorverifikation (vor dem Merge) — maschineller Abgleich soweit lokal möglich

Datum: 2026-12-31 (UTC), ausgeführt vor dem Admin-Merge von PR #756.

## unbewiesen

- Die eigentliche Verifikation der Berichtswerte gegen den Pre-Release-Stand ist lokal vor dem Merge nicht möglich — per Projektdefinition läuft sie gegen den im Pre-Release verfügbaren Stand. Diese Datei belegt nur die Vorverifikation der Oracle-Kette und Erwartungswerte.
- Watchdog-Dauerbetrieb und 24h-Wiederholregel des Integritätsmonitors bleiben unbewiesen (Kalenderzeit-Gatter, dem Dauerbetrieb vorbehalten).

## kaputt

Keine.

## unbekannt

- Ob seit dem Referenzbackup (21.12.2026) neue produktive Buchungen/Kurse eingegangen sind, die die Berichtswerte legitimerweise verschieben — wird bei der Pre-Release-Verifikation über Preis-Stichtage und Buchungsdaten aufgelöst.
- MCP-Erreichbarkeit zum Zeitpunkt dieser Vorverifikation: nicht gegeben (connect failure) — Zugangsproblem, zyklische Wiederholung.

## 1. Referenzartefakte maschinell ausgewertet

Befehl (selbst ausgeführt): `python3` mit openpyxl gegen `_scratchpad/Depotanalyse_2026.xlsx` (nicht versioniert, gitignore-bestätigt via `git check-ignore`).

Ergebnis (Auszug, maschinell erzeugt):

| Wertpapier | Bestand heute (xlsx) |
|---|---|
| iShares STOXX Europe 600 (DE0002635307) | 168,12989 |
| iShs MSCI EM U.ETF USD (D) (IE00B0M63177) | 61,30584 |
| ISHV-S+500INF.T.SECT.DLA (IE00B3WJKG14) | 107,86266 |
| Xtrackers | nicht in Positionszeilen enthalten — Nullbestand |

Summenzeilen der xlsx: Kursperformance bereinigt gesamt 5.527,88; Dividenden je Währungsgruppe 1.596,08 (EUR-Positionen) + 18,21 (GBP-Positionen) + 309,14 (USD-Positionen) = 1.923,43 netto. Beide Werte decken sich exakt mit den verbindlichen Referenzwerten. Nettoeinzahlungen 21.421,80 werden zusätzlich durch die Python-Replikation bestätigt (s. u.).

FX-Konvention der Referenz (xlsx-Zeilen 37-44, selbst gelesen): Die Währungsgruppen-Summen sind bereits in EUR umgerechnet („Werte in EUR") — die Referenz ist also währungsrein und nach dem #741-Fix exakt zu erwarten, kein 1:1-Mischwert. FX-Hinweis der xlsx (Zeile 42, Originalwortlaut): „EUR-Umrechnung mit EZB-Referenzkursen (Frankfurter-API) — 31.12.2025: 1 EUR = 1,175 USD / 0,8726 GBP; 21.12.2026: 1 EUR = 1,0707 USD / 0,83743 GBP. Kursperformance bereinigt enthält damit den Währungseffekt." Das bestätigt zwei Dinge: (1) Die Referenz nutzt exakt die #741-Kurskonvention (Fremdwährungseinheiten je 1 EUR, EZB/Frankfurter) — die Pre-Release-Verifikation kann exakte Übereinstimmung erwarten, sofern die EZB-Kurse der beiden Stichtage im System vorliegen; (2) die bewusste Vermischung von Kurs- und Währungseffekt in dieser Kennzahl ist dokumentierter Referenzbestandteil und begründet das Folgeissue #762 (FX-/Kurseffekt-Trennung).

## 2. Python-Replikation als Oracle ausgeführt

Befehl (selbst ausgeführt):
`python3 _scratchpad/repliziere_bericht.py C:\Users\Martin\AppData\Local\Temp\fm-backup\backup-20261221210831.ndjson 2026-12-21`

Relevante Ausgabe (Originalzahlen): Xtrackers-Phantomposition 60 × 152,16 = 9.129,60; STOXX repliziert-fehlerhaft 169,904; MSCI EM repliziert-fehlerhaft 79,0293; S&P 500 107,863 (in der fehlerhaften Logik bereits korrekt — positive Kontrolle); Netto-Einzahlungen 21.421,80 (exakt der Referenzwert); Dividenden brutto 2.197,62.

Lesart laut Skript-Header: Die Replikation bildet die Vor-Fix-Programmlogik exakt ab. Nach den Fixes muss der Programmstand von diesen Werten in Richtung der Soll-Werte abweichen. Die Oracle-Kette ist damit funktionsfähig und die Erwartungsrichtung maschinell dokumentiert.

## 3. Unabhängige Positions-Gegenprobe mit kanonischer Semantik

Befehl (selbst ausgeführt): `python3 _scratchpad/verify_reference_positions.py` (Skript vom Verifikationsagenten erstellt, liegt unversioniert in `_scratchpad`; implementiert unabhängig vom Produktivcode die kanonische Semantik: Elimination vollständig bidirektional verlinkter Storno-Paare, Käufe vorzeichenbehaftet, Verkäufe minus Betrag — abgeglichen gegen `SecurityValuationHelper.PositionQuantity` und `SecurityReversalResolver`, FinanceManager.Application/Securities/ReturnAnalysis/).

Ausgabe (Original):

```
Security                    berechnet       erwartet     Status
STOXX                       168.12989      168.12989         OK  (Postings 63, Paare eliminiert 1)
MSCI EM                      61.30584       61.30584         OK  (Postings 14, Paare eliminiert 1)
Xtrackers                     0.00000        0.00000         OK  (Postings 9, Paare eliminiert 2)
S&P 500 (Gegenprobe)        107.86266      107.86266         OK  (Postings 56, Paare eliminiert 0)
ERGEBNIS: ALLE REFERENZPOSITIONEN BESTAETIGT
```

Befund: Die kanonische Semantik liefert auf den realen Referenzdaten exakt die vier Soll-Bestände; die S&P-500-Gegenprobe bleibt unverändert (0 eliminierte Paare — kein Storno involviert). Die Erwartungswerte für die Pre-Release-Verifikation sind damit unabhängig und maschinell reproduzierbar abgesichert.

## Umgebungssnapshot dieser Vorverifikation

| Snapshot | Anwendung / Stand | Laufzeit | Daten | Revision/Zeitpunkt |
|---|---|---|---|---|
| L1 | Referenzartefakte `_scratchpad` (unversioniert), Produktivcode nur gelesen, Stand `01867296` | Python 3.13 (Windows-Store), Windows 11 | Backup `backup-20261221210831.ndjson` (38.717 Postings, 42 Securities, 120.532 Kurse) — reale Produktivdaten, nur lokal verarbeitet | Umgebungsbeschreibung r2, geprüft 2026-12-31 |

## Ergebnis

Lokale Vorverifikation **sauber** — der Merge nach `staging` ist aus Sicht der Vorverifikation zulässig, sobald die PR-Checks erfolgreich sind.

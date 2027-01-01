# Planprüfung: FX-/EUR-Depotanalyse

## unbewiesen

- Die strikte Behandlung vollständig nicht bewertbarer Positionen als aus allen Berechnungspositionen ausgenommen ist zwar direkt aus der Anforderung abgeleitet, muss aber in den Tests sichtbar gegen die Qualitätsanzeige geprüft werden, damit kein stilles Verschwinden entsteht.
- Die Zusammenstellung der FX-Qualitäts-DTOs ist noch nicht gegen die tatsächliche JSON-Serialisierung des monatlichen Berichtscaches verifiziert; der Cache-Test mit Schemaversion `10` ist dafür verbindlich.
- Die Browser-E2E-Umgebung für die manuelle FX-Eingabe ist zum Planungszeitpunkt noch nicht gelaufen; der Happy Path ist geplant, aber unbewiesen.

## kaputt

- Keine neue Planungslücke als bereits kaputt bekannt.
- Bekannter Ausgangsbestand: Der generische `FxRateService` kann als letzte Rückfallebene einen gespeicherten Kurs nach dem angefragten Datum liefern. Der Plan berücksichtigt das ausdrücklich durch Verwerfen solcher Kurse im Berichtsresolver; ohne diese Korrektur wäre die Anforderung verletzt.

## unbekannt

- Wie viele unterschiedliche `(Währung, Datum)`-Paare reale Langzeitdepots in der ersten Neuberechnung erzeugen, ist datenbestandsabhängig. Der Plan nutzt die vorhandene Lazy-Fill-Infrastruktur und berechnungslokale Deduplizierung, führt aber keine neue Bereichsabfrage ein, weil zusätzliche Provider/Abfragemodelle ausdrücklich Nicht-Ziel sind.
- Ob die lokale IIS-Verifikationsumgebung ausreichende reale FX-Daten enthält, ist erst bei der späteren Umgebungsprüfung bekannt; die automatisierte Verifikation verwendet deterministische Testkurse.

## Ergebnis

Der Plan deckt die übersetzte Anforderung vollständig ab und ist zur Implementierung geeignet, sofern die unten genannten Prüfpunkte während der Umsetzung verbindlich beachtet werden.

## Prüfung gegen die Anforderung

| Anforderung | Planabdeckung | Bewertung |
|---|---|---|
| Positionssnapshots enthalten Währung, Wertpapierkurs und Kursdatum | Arbeitspaket 4 / `PositionSnapshot` | Erfüllt |
| Aktuelle Werte als Berichtstagsschätzung | Programmablauf Depotbericht, aktuelle Positionsbewertung | Erfüllt |
| Historische Stichtage verwenden ihren FX-Stichtag | Programmablauf Depotbericht, asynchrone Stichtagsbewertung | Erfüllt |
| Umrechnung vor allen Aggregationen | `BuildStructure`, `BuildPerformance`, `BuildDepotDevelopment` | Erfüllt |
| Keine erneute Umrechnung von `Posting.Amount` | Programmablauf Punkt 8 und Tests | Erfüllt |
| Bestehende Kurskonvention Division durch `RatePerEur` | `PortfolioFxRateResolver` und Berechnungstests | Erfüllt |
| Berechnungslokale Zwischenpufferung je Währung/Datum | `PortfolioFxRateResolver` | Erfüllt |
| Nur ältere Ersatzkurse, kein stiller 1:1-Fallback | Resolverregel `RateDate <= RequestedDate`, Qualitäts-DTO | Erfüllt |
| Position ohne jeden Kurs ausnehmen und Bericht unvollständig markieren | Währungsabdeckung und `FxQuality` | Erfüllt; Test muss Sichtbarkeit beweisen |
| Qualität in DTO und UI | `FxQuality`, `PortfolioFxQualityNotice` | Erfüllt |
| Wertpapierkursdatum je Position sichtbar | `PortfolioFxPositionQualityDto` und UI-Tabelle | Erfüllt |
| Cache versioniert/invalidiert | Schemaversion `10` plus manueller Upsert-Invalidierung | Erfüllt |
| Manuelle Kurse benutzerbezogen, persistent, backupfähig | eigene Entität, Service, Backup/Restore | Erfüllt |
| Kein globaler Pool durch manuelle Kurse verfälscht | getrennte `ManualCurrencyExchangeRates`-Tabelle | Erfüllt |
| Nicht-Ziele eingehalten | keine neue Berichtswährung, keine Fremdwährungskonten, keine neue Provider-/Live-Abfragearchitektur, keine FX-/Kurseffekt-Trennung | Erfüllt |

## Prüfung des Testbedarfs

Der Plan enthält ausreichenden Testbedarf für:

1. den verbindlichen Referenzfall 10 × 100 USD bei 1,25 USD/EUR = 800 EUR,
2. gemischte Währungen und unabhängige positionsweise Nachrechnung,
3. historische Stichtagsbewertung,
4. sichtbare Ersatzkurse inklusive Staleness,
5. Ausschluss und Unvollständigkeit bei fehlenden Kursen,
6. keine Doppelumrechnung von Buchungsbeträgen,
7. berechnungslokale FX-Pufferung,
8. Zurückweisung zukünftiger FX-Fallbacks und manuellen Fallback,
9. Persistenz und Upsert manueller Kurse,
10. Backup/Restore inklusive Altbackup-Kompatibilität,
11. Cache-Schemaversion,
12. Browser-Happy-Path der manuellen Eingabe.

Kritische Ergänzung für die Implementierung: Die beständeübergreifenden Storno-Regressionstests aus Schritt 5 müssen nach der Konstruktoranpassung unverändert grün bleiben; sie sind der Nachweis, dass die FX-Umstellung die kanonische Positionsemantik nicht erneut verändert.

## Betriebsvertrag-Prüfung

Es entsteht kein neuer eigenständiger Dienst, keine Hintergrundverarbeitung und keine zusätzliche externe Providerverantwortung. Die FX-Auflösung bleibt im bestehenden Berichts- und Lazy-Fill-Pfad. Die geplante Stufe-3-Prüfung ist daher vertretbar; die Abnahme muss Stabilitätsbilanz, Umgebungsbezug und verbleibende `unbewiesen`/`kaputt`/`unbekannt`-Punkte ehrlich dokumentieren.

## Empfohlene Planpräzisierungen

1. In den Service-Tests explizit prüfen, dass negative oder null gewordene Positionen keine unnötigen FX-Qualitätszeilen als aktuelle Positionen erzeugen, aber historische fehlende FX-Verwendungen weiterhin berichtsweise sichtbar sind.
2. In der UI nicht nur fehlende Kurse, sondern auch manuelle und ältere Ersatzkurse eindeutig von exakten Referenzkursen unterscheiden.
3. Beim manuellen Upsert die Cache-Invalidierung nicht clientseitig voraussetzen, sondern serverseitig erzwingen, damit auch nichtaktuelle Clients korrekte Ergebnisse erhalten.

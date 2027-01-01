# Plancheck: Portfolio-Report-Vertrag (Schritt 8)

## Prüfung gegen die Anforderung

| Anforderung | Abdeckung im Plan | Befund |
|---|---|---|
| Vollständiger Bericht als parameterloser Default | AP 2/3: alle sechs fachlichen Bereiche, Metadaten immer enthalten | erfüllt |
| Dokumentierte `sections`-Werte | AP 2/4: sechs kanonische Werte, Leer-/Nullsemantik | erfüllt |
| `Risk` nicht exponieren | AP 3: ausdrückliches Verbot in der Projektion, Tests | erfüllt |
| FIFO-Lot-Aufschlüsselung vollständig ohne Pagination | AP 3: vollständige Arrays, dedizierter Test | erfüllt |
| `untrusted_data` für Stammdaten-/Freitexte | AP 3 und Tests | erfüllt |
| FX-Metadaten je Position und berichtsweit | AP 3: `fxQuality.positions`, `reportingCurrency`, `valuationDate` | erfüllt |
| `forceRefresh` Default false, gemeinsamer Pfad | AP 1/2: Erweiterung desselben Cache-Service, REST-Kompatibilität | erfüllt |
| Keine MCP-spezifische Berechnung/Cachelogik | AP 1/2: ein interner Get-or-Compute-Pfad, keine Schemaänderung | erfüllt |
| Nur `(Reports, Lesen)` plus fail-closed-Vollsicht | AP 2: Descriptor und Matriximplementierung, Tests | erfüllt |
| Fehlerklassifikation verbindlich | requirement + AP 2/4 | erfüllt |
| Leere Depots/fehlende Kurse/nicht berechenbare Renditen | AP 3 Null-/Leersemantik und Tests | erfüllt |
| Nachweisbar nicht produktiv aufrufbar | AP 2 Nichtregistrierung + AP 5 Integrationstests | erfüllt |
| Keine Veröffentlichung/Katalogsichtbarkeit | explizite Nichtziele, keine DI-Registrierung, keine Katalogversionserhöhung | erfüllt |

## Kritische Designprüfung

- Die Vollsichtmatrix erlaubt Reports-only-Zugänge (keine Quellscope-Zeilen) und sperrt nur nachweislich aktive, ausschließlich gefilterte Quellscope-Zeilen. Damit ist sie weder faktisch immer erlaubend noch faktisch immer sperrend.
- Die OR-Semantik mehrerer Scope-Zeilen bleibt erhalten: Eine ungefilterte Zeile macht den Datentyp vollständig sichtbar.
- `forceRefresh=true` aktualisiert internen Cache-Zustand, verändert aber keine Fachdaten. Das ist explizit im Issue freigegeben.
- Die Projektion erfindet bei fehlendem altem `FxQuality` keine Werte; die leere Struktur ist transporttechnische Kompatibilität und keine fachliche Kompensation.
- Da die MCP-Endpoint-Serialisierung anonyme Objekte/Dictionaries mit ihren deklarierten camelCase-Membernamen ausgibt, ist die Feldnamenhoheit der Projektion testbar.

## Ergebnis

Der Plan deckt die Schritt-8-Anforderung vollständig ab. Keine offenen Planungsfragen.

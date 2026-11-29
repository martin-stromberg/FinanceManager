# Übersetzte Anforderung – Issue #627: Suche in der Hilfe funktioniert nicht

Quelle: SCM-Request `9f2d017e-ba20-41f1-a875-f3f19798364d` (Assignee-Zuweisung auf überwachtes Konto). Beobachtet in Version **1.34.0-rc.8** (installierte Vorabversion).

## Ziel

Die Suche im Hilfebereich (`/help`) funktioniert wieder zuverlässig: Sie lässt sich auslösen, gibt unmittelbar sichtbare Rückmeldung (Trefferliste, „nicht gefunden"-Hinweis oder Ladeindikator) und funktioniert unabhängig davon, wie die Hilfe-Seite erreicht wurde.

## Ist-Verhalten

- Nach Eingabe eines Suchbegriffs und Absenden über die Eingabetaste oder den „S"-Button passiert nichts: weder eine Trefferliste noch ein „Suchbegriff nicht gefunden"-Hinweis erscheint. Es gibt keinerlei sichtbare Rückmeldung.
- **Reproduktion:** `/help` aufrufen → Suchbegriff ins Suchfeld eingeben → Eingabetaste betätigen oder „S"-Button klicken.
- **Browser-Diagnose (1.34.0-rc.8):** Kein Eintrag in der Konsole und kein Eintrag im Netzwerk-Tab — die Suchfunktion scheint gar nicht ausgeführt zu werden. Auch der Hinweis „Die Hilfesuche ist aktuell nicht verfügbar." erscheint nicht.

## Soll-Verhalten

- Die Suche lässt sich per Eingabetaste, per „S"-Button **und weiterhin live während der Eingabe** auslösen; das bestehende Debounce-Verhalten bleibt erhalten.
- Nach dem Auslösen einer Suche ist unmittelbar eine Reaktion erkennbar: Trefferliste, „nicht gefunden"-Hinweis oder — solange der Suchindex initial geladen wird — ein Ladeindikator neben dem Button.
- Bei Treffern wird eine Liste der gefundenen Themen gezeigt; die Themen können darüber direkt aufgerufen werden.
- Ohne Treffer weist ein verständlicher Hinweistext darauf hin.
- Schlägt das Laden des Suchindex fehl, wird eine verständliche Fehlermeldung angezeigt statt eines stillen Ausfalls.
- Das Verhalten ist in beiden Hilfe-Sprachen (de/en) konsistent.

## Fachliche Festlegungen (aus der Anwender-Rückmeldung)

- **Auslösen:** Eingabetaste, „S"-Button und live während der Eingabe — kein reines Submit-Verhalten.
- **Mindestlänge (Vorschlag):** Mindestens 2 Zeichen (bisheriger Schwellenwert). Bei kürzerer oder geleerter Eingabe wird die vollständige Themenliste wieder angezeigt — das entspricht dem bereits implementierten Verhalten und erfordert keinen Fehlerhinweis.
- **Sichtbare Rückmeldung:** Der Anwender muss erkennen können, dass eine Suche ausgelöst wurde; das unmittelbare Erscheinen von Trefferliste bzw. Hinweis genügt dafür. Ein Ladesymbol ist nur während des initialen Ladens des Suchindex erforderlich.

## Relevante technische Hinweise aus dem Text

- Die Hilfe-Seite wird statisch serverseitig gerendert (kein Blazor-Circuit); die Suche läuft vollständig clientseitig in `FinanceManager.Web/wwwroot/help/js/help-search.js` (`HelpPageManager`).
- `App.razor` bindet `help-search.js` nur ein, wenn die beim Rendern erkannte Route die Hilfe-Oberfläche ist (`_isHelpSurface`, Prüfung von `Navigation.Uri`). Wird `/help` über die Blazor Enhanced Navigation (z. B. Menü-Link) erreicht, kann das Skript nicht ausgeliefert werden — nachträglich ins DOM eingefügte `<script>`-Tags führt der Browser ohnehin nicht aus.
- Der Suchindex wird beim Seitenaufruf per `fetch('api/help/search-index/{de|en}.json')` geladen und von `HelpController.GetSearchIndex` ausgeliefert. Die Datei `wwwroot/help/{lang}/search-index.json` wird beim Build vom Tool `FinanceManager.HelpSearchIndexGenerator` aus den Markdown-Quellen unter `Docs/help` erzeugt (nicht im Repo eingecheckt).
- Alle statischen Help-Assets unter `/help/**` mit Dateiendung — einschließlich `help-search.js` selbst — sowie der Suchindex werden zur Laufzeit gegen das Signatur-Manifest `help-assets.sha256` geprüft (`HelpAssetIntegrityValidator` + Middleware in `ProgramExtensions`). Fehlende oder hash-abweichende Assets werden mit HTTP 404 blockiert.
- Trefferliste (`#searchResults`), „nicht gefunden"-Hinweis und die Live-Suche (Debounce 200 ms) sind im Skript bereits implementiert; Suchbegriffe unter 2 Zeichen werden stillschweigend verworfen und die Themenliste wieder eingeblendet.

### Bewertete Ursachenhypothesen (Stand nach Rückmeldung)

- **Wahrscheinlichste Ursache — Skript läuft nie:** `help-search.js` wird im ausgelieferten HTML gar nicht eingebunden oder nach dem Rendern nicht ausgeführt. Kein Konsolen-Fehler, kein Netzwerk-Eintrag und das Fehlen jeder Fehlermeldung passen zu diesem Bild. Kandidaten: `_isHelpSurface`-Erkennung in `App.razor` (Skript-Tag wird nicht gerendert) bzw. Aufruf von `/help` über Enhanced Navigation ohne vollständigen Seitenaufruf. **Gegenprobe:** `/help` direkt per URL bzw. mit F5 laden — funktioniert die Suche dann?
- **Nachrangig — Integritäts-Blockade:** `help-search.js` wird von der Middleware mit 404 blockiert (Manifest `help-assets.sha256` fehlt/veraltet). Dann wäre der Request allerdings im Netzwerk-Tab sichtbar gewesen; prüfbar über das Server-Log („Blocked untrusted static help asset").
- **Ausgeschlossen — reines Index-Problem:** Ein Fehlschlag des Fetch auf `api/help/search-index/{lang}.json` allein würde den Hinweis „Die Hilfesuche ist aktuell nicht verfügbar." anzeigen, der nicht erscheint.

### Verbleibende Klärung bei der Bearbeitung

- Direktaufruf-Test: `/help` per URL-Eingabe bzw. F5 laden — funktioniert die Suche dann? (Unterscheidet „Skript nie eingebunden" von „Skript geblockt".)
- Prüfen, ob das ausgelieferte HTML von `/help` das Tag `<script src="help/js/help-search.js">` enthält (Seitenquelltext).
- Server-Log auf Einträge „Blocked untrusted static help asset" und 404-Antworten unter `/api/help/**` prüfen.

## Akzeptanzkriterien

- Die Suche funktioniert unabhängig davon, ob `/help` direkt per URL oder über die App-Navigation erreicht wird.
- Die Suche löst per Eingabetaste, Button und live während der Eingabe aus; ab 2 Zeichen wird gesucht, darunter erscheint die vollständige Themenliste.
- Bei Treffern erscheint eine Liste der gefundenen Themen; jedes Thema ist daraus direkt aufrufbar.
- Ohne Treffer erscheint ein verständlicher Hinweistext.
- Nach jedem Auslösen ist unmittelbar eine Reaktion sichtbar; während des initialen Ladens des Suchindex wird ein Ladeindikator neben dem Button angezeigt.
- Schlägt das Laden des Suchindex fehl, wird eine verständliche Fehlermeldung statt eines stillen Ausfalls angezeigt.
- Das Verhalten ist in beiden Hilfe-Sprachen (de/en) konsistent.

## Annahmen und Randbedingungen

- Der Fehler wurde in der Vorabversion 1.34.0-rc.8 beobachtet; die Behebung gilt für die aktuelle Entwicklungslinie.
- Die Kernfunktionen der Suche (Trefferliste, „nicht gefunden"-Hinweis, Live-Debounce von 200 ms, 2-Zeichen-Schwelle) sind in `help-search.js` bereits implementiert — die Anforderung zielt primär darauf, dass das Skript zuverlässig geladen und ausgeführt wird, nicht auf eine Neuimplementierung der Suche.
- Die Mindestlänge von 2 Zeichen ist als „Vorschlag" formuliert und entspricht dem bisherigen Schwellenwert; eine Abweichung davon ist nicht gefordert.
- Bei kürzerer oder geleerter Eingabe ist kein Fehlerhinweis zu zeigen — die vollständige Themenliste wird wieder eingeblendet (bereits implementiertes Verhalten).
- Neue oder geänderte UI-Texte (z. B. Hinweis- oder Fehlermeldung) sind projektkonform in den resx-Ressourcen für de und en zu pflegen.
- Da `App.razor`/`help-search.js` interne Assets einbinden, ist die Projektregel zu beachten, interne Pfade relativ (nicht root-absolut) zu referenzieren (`UsePathBase()`/Reverse-Proxy-Unterordner).

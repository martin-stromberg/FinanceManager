# Detail: Such-Frontend (`help-search.js`, Markup, Styling, Texte)

## `FinanceManager.Web/wwwroot/help/js/help-search.js` (163 Z.)

`class HelpPageManager` — reines Client-Skript, kein Blazor:

- **Init** (Z. 5-11, 157-163): Instanz `window.helpPageManager` bei `DOMContentLoaded` bzw. sofort, wenn `readyState !== 'loading'`. Sprache via `detectLanguage()` (Z. 13-16): `data-culture`-Attribut → `html lang` → `navigator.language`; `'en'` wenn Prefix `en`, sonst `'de'`.
- **`loadSearchIndex()`** (Z. 29-39): `fetch('api/help/search-index/' + lang + '.json')` — relativ, löst gegen `<base href>` auf → `{PathBase}/api/help/…`. `!response.ok` → `throw`. Filtert `data.documents` über `isValidFeature` (Z. 146-154: `id`-Pattern `^[a-z][a-z0-9-]{0,63}$`, Strings für `title`/`excerpt`, `keywords`-String-Array).
- **Fehlerpfad** (Z. 18-27): Catch → `showError()` (Z. 136-144) schreibt `.alert alert-warning` in `#searchResults` und entfernt `d-none`. Texte: en „The help search is currently unavailable.", de „Die Hilfesuche ist aktuell nicht verfuegbar." — **hardcodiert im JS**, nicht resx.
- **`setupSearch()`** (Z. 41-61): Early-Return ohne `#helpSearch`/`#searchBtn`. Listener: `keyup` Enter → `performSearch`, `click` auf Button → `performSearch`, `input` mit 200-ms-Debounce → `performSearch`.
- **`performSearch()`** (Z. 63-85): Early-Return ohne `#searchResults`/`#featureList`. Query < 2 Zeichen → `#searchResults` `d-none` hinzufügen + leeren, `#featureList` `d-none` entfernen. Sonst `searchFeatures` (Z. 87-93: Case-insensitive Contains auf `title`, `excerpt`, `keywords`) → Treffer → `renderResults` (`.help-topic-grid` mit `.help-topic-card`-Links `href="help/view/{id}"`), keine Treffer → `.alert alert-warning` „Keine passenden Hilfethemen gefunden."/„No matching help topics found."; dann `#featureList` `d-none` hinzufügen, `#searchResults` `d-none` entfernen.
- **Kein Ladeindikator:** Während `loadSearchIndex` läuft, gibt es keine sichtbare Rückmeldung (Soll-Anforderung: Ladeindikator neben dem Button während initialen Ladens).
- Alle UI-Strings inline per `lang === 'en' ? … : …` (en/de) — Konvention der Hilfe-Seiten, aber Abweichung von der resx-Regel für neue Texte.

## Markup in `HelpHub.razor`

- Such-Panel Z. 29-44: `#helpSearch` (`type="search"`, `class="form-control"`) + `#searchBtn` (`class="btn btn-primary"`, Label „S" als `aria-hidden`-Span, `aria-label` lokalisiert inline). Kein Spinner-/Status-Element vorhanden.
- Ergebnisbereich Z. 55: `<div id="searchResults" class="d-none" aria-live="polite">`.
- Themenliste Z. 57-80: `#featureList` → `.help-topic-grid` mit `.help-topic-card`-Ankern `href="help/view/{Id}"` (relativ → `<base>`-aufgelöst), `data-help-topic-id`.
- Dokumente serverseitig via `HelpSearchIndexBuilder.Build(docsPath, language, IsTrustedHelpFile)` gefiltert auf `HelpContentCatalog`-Topics (Z. 94-112) — UI-Texte inline `lang == "en" ? … : …`.

## CSS-Befund (wichtig für die Sichtbarkeits-Anforderung)

- `FinanceManager.Web/wwwroot/help/css/help-page.css` (470 Z.) definiert ausschließlich `help-*`-Klassen plus `.form-control`/`.btn` nur **scoped** unter `.help-search-control` (Z. 92-99) und `mark`/`.search-highlight` (Z. 338-344). Responsive/Dark-Media-Queries vorhanden.
- **Folgende im Hilfe-Markup/Skript verwendeten Klassen sind im gesamten Projekt nicht definiert** (kein Bootstrap im Projekt — kein Stylesheet, kein Package; Repo-weite Suche):
  - `.d-none` → `classList.add/remove('d-none')` im Skript ist **funktionslos**: `#searchResults` ist initial leer (daher unsichtbar), aber `#featureList` wird bei Treffern nie ausgeblendet und `#searchResults` bleibt technisch immer sichtbar. Für „unmittelbar sichtbare Reaktion"/„Themenliste wieder einblenden" muss eine eigene Hide-Regel her (z. B. `.d-none { display:none }` oder `hidden`-Attribut/eigene Klasse in `help-page.css`).
  - `.alert`/`.alert-warning` → „nicht gefunden"- und Fehlerhinweise rendern als ungestylter Textblock (sichtbar, aber nicht als Hinweisbox).
  - `.input-group input-group-lg`, `.btn btn-primary`, `.form-control` → nur teilweise gestylt (`.help-search-control`-Regeln greifen; `.btn`/`form-control` an sich ungestylt — aktuell „okay aussehend" durch Panel-CSS).
  - `.spinner-border spinner-border-sm` (`HelpPageView.razor:21`) → Spinner ist leerer `<span>`, nie sichtbar. Eigene Spinner-Konventionen existieren: `.spinner`/`.seg` (`app.AggregateBarChart.css:141-174` mit `@keyframes spin`), `.budget-report-spinner`, `.budget-loading-spinner`.
  - `.visually-hidden-focusable` ist definiert (`app.css:354`) — Skip-Link ok.
- `.alert info`/`.btn`/`.btn-secondary`-Fragmente existieren vereinzelt in Feature-CSS (`theme.Dark.SecurityPrices.css`, `theme.Dark.ReportsHome.css` etc.) — keine globale Utility-Palette.

## Texte / resx-Befund

- Hilfe-Seiten nutzen **inline Ternaries** (`lang == "en" ? "…" : "…"`) — sowohl im Razor-Markup als auch im JS. Einzige resx-Nutzung auf der Hilfe: `Help_SkipToSearch` (`HelpLayout.razor:6`) und `Nav_Help` (Rail).
- resx-Dateien: `FinanceManager.Web/Resources/Pages.resx` (neutral = en-Basis), `Pages.de.resx`, `Pages.en.resx` — neue Keys müssen in **allen drei** gepflegt werden (AGENT.md-Regel: neue UI-Texte in resx de+en, keine hartkodierten Strings; `requirement.md` Z. 66 verlangt das explizit).
- Für JS-seitige Texte gibt es bisher keinen resx-Kanal — die Fehlermeldung ist hardcodiert. Optionen für neue/geänderte Texte: data-Attribute/`aria-label` aus Razor ins DOM schreiben und vom JS lesen, oder Server-Strings weiterhin inline belassen (Bestandskonvention) — Entscheidung in der Planung, resx-Regel beachten.
- `aria-live="polite"` auf `#searchResults` bereits vorhanden (Screenreader-Feedback).

## Sprachpfad de/en

- UI-Sprache: Server via `CurrentUICulture` (Claim-basiert), JS via `data-culture` → konsistent de/en.
- Index-URL: `api/help/search-index/de.json` / `en.json`; beide werden beim Build aus `Docs/help` erzeugt (Inhalte aktuell faktisch deutsch; `*.en.md`-Varianten würden via `ToLocalizedFileName` berücksichtigt, existieren aber nicht).

# Umsetzungsplan – Issue #627: Suche in der Hilfe funktioniert nicht

Bezug: [requirement.md](requirement.md), [inventory.md](inventory.md) + Detaildokumente unter `inventory/`.
Branch: `task/issue-627-…`, Zielbranch `staging`. Nur Bugfix-Umfang; keine neuen Entitäten/EF-Migrationen.

## 1. Befund und Lösungsentscheidung

### 1.1 Bestätigte Hauptursache

`/help` ist statisches SSR ohne `blazor.web.js`; `App.razor:90-93` bindet `help/js/help-search.js` nur im `_isHelpSurface`-Zweig ein. Der einzige App-interne Einstiegspunkt nach `/help` ist der Rail-Link `NavLink href="help"` (`MainLayout.razor:91`). Klickt ein angemeldeter Nutzer darauf, fängt `blazor.web.js` den internen Link per **Enhanced Navigation** ab (Fetch + DOM-Patch). Dabei ins DOM eingefügte `<script>`-Elemente werden vom Browser **nicht ausgeführt** → `HelpPageManager` startet nie → keine Listener, kein `fetch` auf den Suchindex. Das deckt sich exakt mit der Diagnose (kein Konsolen-Fehler, kein Netzwerk-Eintrag, keine Fehlermeldung). Direktaufruf/F5 (Vollladung) ist davon nicht betroffen.

### 1.2 Entscheidung: `data-enhance-nav="false"` am Hilfe-`NavLink`

Das NavLink-Element in `MainLayout.razor` erhält `data-enhance-nav="false"`; `NavLink` reicht unbekannte Attribute über `CaptureUnmatchedValues` an das gerenderte `<a>` durch. Der Klick wird damit zu einer normalen Vollladung → `help-search.js` wird regulär ausgeführt.

**Begründung / Alternativenbewertung:**

- **Minimalinvasiv und vollständig:** `NavLink href="help"` ist der einzige Enhanced-Nav-Einstiegspunkt (repo-weit kein `NavigateTo("help")`, keine weiteren Links von interaktiven Seiten auf `/help`; Gäste haben keine `.nav-links`; auf Hilfe-Seiten selbst ist `blazor.web.js` nicht geladen, sodass Rückweg und Hilfe-interne Links ohnehin Vollladungen sind). Ein einziges Attribut schließt die gesamte Fehlerklasse an der Quelle.
- **Verworfen – Skript immer einbinden + `enhancedload`-Re-Init:** `help-search.js` würde auf jeder Seite den Index fetchen (der Element-Check in `setupSearch` kommt erst nach dem Fetch) und müsste nach jeder Enhanced Navigation re-initialisiert werden (Event-Bindings gehen beim DOM-Patch verloren). Mehr Code, mehr Fehlerfälle, dauerhafter Mehrverkehr.
- **Verworfen – dynamisches Script-Injection per `enhancedload`-Listener in `financeManager.js`:** technisch CSP-konform (`script-src 'self'` erlaubt externe Skripte; `enhancedload` wird in `financeManager.js` bereits für nav/ribbon genutzt), aber komplexer: Zwei-Phasen-Initialisierung, Guard gegen Mehrfach-Instanzen, Abhängigkeit der Hilfe von einem App-Skript. Kein Mehrwert gegenüber der Vollladung.
- Die Vollladung ist fachlich unschädlich: die Hilfe ist bewusst Circuit-frei, es gibt keinen Circuit-Zustand, der beim Übergang verloren ginge; `MainLayout` startet aufgrund `context.IsNavigationIntercepted` ohnehin schon die LoadingBar.

### 1.3 Mit zu schließende Sichtbarkeits-/Feedback-Lücken

1. **`d-none` ist im Projekt nicht definiert** (kein Bootstrap): die `classList`-Toggles in `help-search.js` (Z. 72-84, 143) sind funktionslos — `#featureList` wird bei Treffern nie ausgeblendet, `#searchResults` ist technisch nie versteckt. → eigene Hide-Regel in `help-page.css`.
2. **`.alert`/`.alert-warning`/`.alert-info` sind ungestylt** → Hinweis- und Fehlermeldungen wirken nicht als Hinweisbox. → gestylte, **auf `.help-shell` gescopte** Regeln (help-page.css wird auf allen Seiten geladen, globale `.alert`-Definitionen würden `Home.razor`/`UploadStatus.razor` beeinflussen).
3. **Kein Ladeindikator** während des initialen Index-Ladens (Soll-Anforderung) → Spinner neben `#searchBtn` plus resx-`aria-label`.
4. **JS-Texte hardcodiert** (`init`-Catch, „nicht gefunden", Karten-Labels) → Übergabe aus Razor per `data-*`-Attributen, Quelle resx (Regel: neue UI-Texte in resx de+en).
5. Kleinigkeit: `spinner-border` in `HelpPageView.razor:21` ist ein toter Bootstrap-Rest → auf den neuen Hilfe-Spinner umstellen.

## 2. Konkrete Änderungen

### 2.1 `FinanceManager.Web/Components/Layout/MainLayout.razor` (Z. 91)

```razor
<NavLink href="help" title="@L["Nav_Help"]" data-enhance-nav="false">
```

Damit erzwingt jeder Rail-Klick auf „Hilfe" eine Vollladung. Keine weiteren Nav-Änderungen nötig.

### 2.2 `FinanceManager.Web/Components/Pages/HelpHub.razor`

- `@inject Microsoft.Extensions.Localization.IStringLocalizer<FinanceManager.Web.Pages> L` ergänzen (Konvention wie `HelpLayout.razor:3`).
- **Ladeindikator** direkt nach `#searchBtn` innerhalb `.help-search-control` (Z. ~42):

  ```razor
  <span id="helpSearchIndexLoading" class="help-search-spinner" role="status"
        aria-label="@L["Help_Search_IndexLoading"]"></span>
  ```

  Initial sichtbar (der Index lädt ab Seitenrendern), vom Skript nach Erfolg oder Fehlschlag per `d-none` ausgeblendet.
- **Textkanal für das Skript** auf `#searchResults` (Z. 55):

  ```razor
  <div id="searchResults" class="d-none" aria-live="polite"
       data-text-unavailable="@L["Help_Search_Unavailable"]"
       data-text-no-results="@L["Help_Search_NoResults"]"
       data-text-guide="@L["Help_Search_Guide"]"
       data-text-open-topic="@L["Help_Search_OpenTopic"]"></div>
  ```

- Bestehende Inline-Ternaries im Server-Markup bleiben unverändert (Bestandskonvention der Hilfe-Seiten, keine geänderten Texte).

### 2.3 `FinanceManager.Web/Resources/Pages.{resx,de.resx,en.resx}`

Neue Keys (in allen drei Dateien, Einzeiler-Format wie `Help_SkipToSearch`, z. B. dahinter einfügen):

| Key | de | en/neutral |
|---|---|---|
| `Help_Search_IndexLoading` | `Suchindex wird geladen` | `Loading search index` |
| `Help_Search_Unavailable` | `Die Hilfesuche ist aktuell nicht verfügbar.` | `The help search is currently unavailable.` |
| `Help_Search_NoResults` | `Keine passenden Hilfethemen gefunden.` | `No matching help topics found.` |
| `Help_Search_Guide` | `Anleitung` | `Guide` |
| `Help_Search_OpenTopic` | `Thema öffnen` | `Open topic` |

Hinweis: vorhandene resx-Texte enthalten bewusst unmaskierte Umlaute (XML-Datei ist UTF-8; `Pages.de.resx` nutzt bereits „verständliche" etc.) — die ASCII-Umschreibungen (`verfuegbar`) in `help-search.js`/Markup sind Bestand; neue resx-Werte dürfen echte Umlaute enthalten. Enkodiertheit in Razor-Attributen wird vom Renderer übernommen.

### 2.4 `FinanceManager.Web/wwwroot/help/js/help-search.js`

- `init()` (Z. 18-27): Indikator in `finally` ausblenden — `#helpSearchIndexLoading` per `classList.add('d-none')`, unabhängig von Erfolg/Fehlschlag.
- Texte lesen: in `init()`/`performSearch()`/`createFeatureCard()` Strings aus `document.getElementById('searchResults').dataset` beziehen (`textUnavailable`, `textNoResults`, `textGuide`, `textOpenTopic`) mit den bisherigen Literalen als Fallback — das Skript bleibt robust gegenüber Alt-Markup.
- Nach `setupSearch()` (Z. 21): wenn `#helpSearch` bereits einen Wert mit ≥ 2 Zeichen enthält (Eingabe während des Index-Ladens), einmal `performSearch(searchInput.value)` ausführen — sichert „unmittelbare sichtbare Reaktion" auch dann, wenn die Eingabe die Listener-Registrierung zeitlich vorauseilte.
- `d-none`-Toggles unverändert lassen (wirken ab jetzt durch die CSS-Regel).
- Keine Pfad-Änderungen: `fetch('api/help/search-index/…')` und `href="help/view/…"` bleiben relativ (Guard `RazorRootAbsolutePathTests`).

### 2.5 `FinanceManager.Web/wwwroot/help/css/help-page.css`

Alle neuen Regeln **unter `.help-shell` gescopet** (Datei wird global geladen):

```css
.help-shell .d-none { display: none; }
.help-shell .alert { padding: 12px 16px; border-radius: 8px; border: 1px solid transparent; }
.help-shell .alert-warning { /* bestehende --warning/--text-Variablen der Datei verwenden */ }
.help-shell .alert-info { /* neutrale Variante für den Ladezustand in HelpPageView */ }
.help-search-spinner { width:18px; height:18px; border:2px solid transparent; border-top-color: currentColor; border-radius:50%; animation: help-spin .8s linear infinite; align-self:center; }
@keyframes help-spin { to { transform: rotate(360deg); } }
```

Eigener Keyframe-Name `help-spin` statt `spin`, um keine implizite Kopplung an `app.AggregateBarChart.css` (definiert global `@keyframes spin`) aufzubauen. Keine `style=""`-Attribute (CSP `style-src 'self'`).

### 2.6 `FinanceManager.Web/Components/Pages/HelpPageView.razor` (Z. 21)

`spinner-border spinner-border-sm me-2` → `help-search-spinner`; das umschließende `alert alert-info` ist durch die gescopte Regel gestylt. Reine Konsistenzbereinigung des Ladezustands.

### 2.7 Bewusst unverändert

`App.razor`/`_isHelpSurface`, CSP- und Integritäts-Middleware, Suchindex-Pipeline/Manifest (Hash des geänderten `help-search.js` wird beim Build automatisch neu erzeugt), Ribbon, Backup, `EnumCoverageTests` (kein Enum-Mitglied neu).

## 3. Testplan

Voraussetzung für Integration/E2E lokal: `dotnet build FinanceManager.Web` (erzeugt `search-index.json` + `help-assets.sha256` im bin-wwwroot).

### 3.1 bUnit — `FinanceManager.Tests/Components/MainLayoutTests.cs`

- Neuer Fact: `RendersNavRail_WhenAuthenticated`-Setup → `a[href='help']` trägt Attribut `data-enhance-nav="false"` (pinnt die Enhanced-Nav-Deaktivierung am einzigen Einstiegspunkt).

### 3.2 Integration — `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs`

- Neuer Fact `HelpUi_IncludesSearchAssetsAndFeedbackMarkup`: `GET /help` → HTML enthält `<script src="help/js/help-search.js"`, `id="helpSearch"`, `id="searchResults"` mit `data-text-unavailable`, `id="helpSearchIndexLoading"` (pinnt Skript-Einbindung, resx-Kanal und Indikator-Markup).
- Bestehende CSP-/Inline-Skript-Assertions (`HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp`) müssen unverändert grün bleiben — der Fix führt keinerlei Inline-Skripte/-Styles ein.

### 3.3 E2E — neue Datei `FinanceManager.Tests.E2E/Tests/Help/HelpSearchPlaywrightTests.cs`

Fixture/Login wie `HelpPagePlaywrightTests` (`CreateSessionAsync`, `LoginNewUserAsync`, `CaptureAsync`).

| Test | Szenario | Kern-Assertion |
|---|---|---|
| `HelpSearch_ViaRailNavigation_ReturnsResults` | Login → auf interaktiver Seite (z. B. Start nach Login) → `nav.sidebar .nav-links a[href='help']` klicken → `#helpSearch` mit `PressSequentiallyAsync("Konten")` füllen | `#searchResults .help-topic-card` wird sichtbar; Klick auf Karte → `**/help/view/…`. **Kern-Regressionstest für den Enhanced-Nav-Bug.** |
| `HelpSearch_DirectLoad_EnterAndButton` | `GotoAsync("/help")` → Begriff eingeben → `PressAsync("Enter")`; zweite Runde `ClickAsync("#searchBtn")` | Trefferliste sichtbar bei beiden Auslösern |
| `HelpSearch_NoMatches_ShowsNotice` | Direktaufruf → unsinniger Begriff | `.alert-warning` in `#searchResults` sichtbar, `#featureList` ausgeblendet (`ToBeHiddenAsync`) |
| `HelpSearch_ShortQuery_RestoresTopicList` | ≥2 Zeichen suchen → auf 1 Zeichen kürzen/leeren | `#featureList` wieder sichtbar, `#searchResults` verborgen, kein Fehlerhinweis |
| `HelpSearch_IndexLoading_ShowsSpinner` | `page.RouteAsync("**/api/help/search-index/*.json")` mit verzögerter Fulfill | `#helpSearchIndexLoading` während pending sichtbar, danach verborgen |
| `HelpSearch_IndexFailure_ShowsError` | Route aborten (`route.AbortAsync()`) | resx-Fehlertext in `#searchResults` sichtbar, Indikator verborgen — kein stiller Ausfall |
| `HelpSearch_EnglishLocale_UsesEnglishIndex` | Session `Locale = "en-US"` (Gast; Accept-Language → `data-culture="en"`) → suchen | Fetch auf `api/help/search-index/en.json` (Route-Assertion), englische Hinweis-/Kartentexte; de-Basispfade laufen mit `Locale = "de-DE"` |

Der Rail-Klick-Pfad deckt das zentrale Akzeptanzkriterium „unabhängig vom Weg" ab; der Direktaufruf ist zusätzlich separat verankert.

### 3.4 Verbleibende Guards

- `RazorRootAbsolutePathTests` (Unit): schlägt bei root-absoluten Literalen — alle neuen Referenzen bleiben relativ.
- `dotnet test FinanceManager.Tests` + `FinanceManager.Tests.Integration` als Blocker; E2E-Lauf nach Web-Build.

## 4. Mapping Anforderung → Umsetzung → Nachweis

| Akzeptanzkriterium | Umsetzung | Nachweis |
|---|---|---|
| Suche funktioniert unabhängig vom Aufrufweg | `data-enhance-nav="false"` (Vollladung aus App-Navigation) | E2E Rail-Klick + Direktaufruf; bUnit-Attribut-Assert |
| Auslösen per Enter, Button, live; ≥2 Zeichen, darunter Themenliste | bestehendes Verhalten in `help-search.js` bleibt; Toggles wirken durch neue `.d-none`-Regel | E2E Enter/Button/Live, Short-Query-Rückfall |
| Trefferliste, Thema direkt aufrufbar | `renderResults` unverändert, jetzt sichtbar | E2E Klick → `/help/view/…` |
| „Nicht gefunden"-Hinweis verständlich | resx-Text via `data-text-no-results` + `.alert-warning`-Styling | E2E No-Matches |
| Ladeindikator während initialem Index-Laden | `#helpSearchIndexLoading` + CSS-Spinner, ausgeblendet nach Ladeende | E2E Route-Delay; Integration-Markup-Assert |
| Index-Fehler = verständliche Meldung | `showError` mit resx-Text via `data-text-unavailable` | E2E Route-Abort |
| de/en konsistent | resx de+en, `data-culture`/`detectLanguage`, Index `de.json`/`en.json` | E2E en-Locale + de-Basis |
| Projektregeln | relative Pfade, keine Inline-Skripte/Styles (CSP), resx für neue Texte, externe `.js` im Manifest | `RazorRootAbsolutePathTests`, `HelpSecurityMiddlewareTests` |

## 5. Reihenfolge der Umsetzung

1. `MainLayout.razor`: `data-enhance-nav="false"` (Hauptfix).
2. resx-Keys in `Pages.resx`/`Pages.de.resx`/`Pages.en.resx`.
3. `HelpHub.razor`: Localizer, Indikator-Span, `data-text-*`-Attribute.
4. `help-page.css`: gescopte `.d-none`/`.alert`-/Spinner-Regeln.
5. `help-search.js`: Indikator-Ausblendung, Dataset-Texte mit Fallback, `performSearch`-Nachlauf bei ≥2 Zeichen.
6. `HelpPageView.razor`: Spinner-Klasse bereinigen.
7. Tests: bUnit-Fact, Integration-Fact, `HelpSearchPlaywrightTests.cs`.
8. Build (`dotnet build FinanceManager.Web`), `dotnet test` Unit + Integration, E2E-Lauf; `nul`-Umleitungen vermeiden (`/dev/null`/`$null`).

## 6. Risiken und Randnotizen

- `NavLink`-Attribut-Passthrough ist Blazor-Standardverhalten; bUnit- und E2E-Nachweis sichern es zusätzlich ab.
- Geänderter `help-search.js`-Inhalt fließt automatisch ins Integritätsmanifest (Generator hashst `.js` unter `wwwroot/help/**` beim Build) — kein manueller Manifest-Eingriff.
- Korrektur zur Bestandsaufnahme: `enhancedload` **wird** bereits genutzt (`financeManager.js:408,526` für nav/ribbon) — stützt die Bewertung, dass ein Re-Init-Ansatz möglich, aber unnötig komplex wäre.
- Keine blockierenden offenen Punkte; die in `requirement.md` genannten Klärungsfragen (Direktaufruf-Gegenprobe, Script-Tag im HTML, Server-Log) sind durch die Root-Cause-Analyse aus der Bestandsaufnahme beantwortet und werden durch die geplanten Tests verifiziert statt manuell geprüft.
- Commit am Ende mit Closing-Keyword `Fixes #627`; PR gegen `staging` (Issue schließt bei Promotion nach main).

# Plan-Prüfung – Issue #627: Suche in der Hilfe funktioniert nicht

Status: **Plan vollständig**

Geprüft gegen `requirement.md`, `inventory.md` + Detaildokumente und den realen Code (Stand Branch `task/issue-627-…`). Alle Akzeptanzkriterien sind adressiert, die technische Kernentscheidung ist verifiziert, der Testbedarf ist vollständig abgedeckt und die Projektregeln werden eingehalten. Es bestehen **keine inhaltlichen Lücken**; unten stehen konkrete Präzisierungen, die bei der Umsetzung zu beachten sind (Detailkorrekturen an den im Plan skizzierten Snippets, keine fehlenden Fälle).

## 1. Verifizierte Kernentscheidung (Enhanced Navigation)

Die Befundkette des Plans ist gegen den Code bestätigt:

- `App.razor:84-93` bindet `help/js/help-search.js` ausschließlich im `_isHelpSurface`-Else-Zweig ein; `blazor.web.js` wird auf Hilfe-Seiten nicht ausgeliefert (`App.razor:88` unter `!_isHelpSurface`). `help-page.css` wird dagegen auf **allen** Seiten geladen (`App.razor:35`) — das legitimiert die im Plan geforderte `.help-shell`-Scoping aller neuen CSS-Regeln.
- `MainLayout.razor:91` (`<NavLink href="help" …>`) ist tatsächlich der einzige App-interne Einstiegspunkt: Repo-Suche findet `href="help…"` nur noch in `HelpPageView.razor:32,40` und `HelpLayout.razor:6` — alles auf der Hilfe-Oberfläche ohne `blazor.web.js` (Vollladungen). Kein `NavigateTo("help")` im Code. Gäste rendern keine `.nav-links` (`MainLayout.razor:111-116`).
- `AddInteractiveServerRenderMode()` (`ProgramExtensions.cs:821`) aktiviert Enhanced Navigation; `data-enhance-nav`, `enhancedload`-Relevanz für die Hilfe ist unbehandelt — die eingefügten `<script>`-Tags laufen bei DOM-Patch nicht. Deckt sich exakt mit der Browser-Diagnose (kein Konsolen-/Netzwerk-Eintrag).
- `data-enhance-nav="false"` am `NavLink` ist die von Microsoft dokumentierte Deaktivierung pro Link/Ancestor und wird vom `blazor.web.js`-Click-Handler vor jeder weiteren Navigation (inkl. Circuit-Router-Fallback auf Enhanced Nav zu nicht-interaktiven Endpunkten) ausgewertet → Vollladung. `NavLink` splattet unbekannte Attribute via `CaptureUnmatchedValues`/`AdditionalAttributes` an `<a>` durch — die Behauptung des Plans ist korrekt.
- Die Alternativenbewertung ist schlüssig: „Skript immer einbinden" würde den Index auf jeder Seite fetchen (Element-Check in `setupSearch` kommt erst nach dem `fetch`, `help-search.js:41-46` vs. `init` Z. 18-27); Script-Injection wäre komplexer ohne Mehrwert. Die Plannotiz zu `enhancedload` stimmt: `financeManager.js:408` (navApply) und `:526` (ribbonScanAll) nutzen das Event bereits.
- `/legal` ist zwar statisch, benötigt aber kein Zusatzskript → keine gleiche Fehlerklasse; kein Plan-Bedarf.

## 2. Verifizierte Sekundärbefunde und Markup-/CSS-Entscheidungen

- `d-none` existiert **nirgends** als CSS-Regel (Repo-Suche: nur `HelpHub.razor:55` + `help-search.js`) — die Toggles sind tatsächlich funktionslos; die neue `.help-shell .d-none`-Regel schließt die Sichtbarkeitslücke korrekt (`#searchResults`, `#featureList`, Spinner liegen alle innerhalb `.help-shell`, `HelpHub.razor:16-88`).
- `.alert`-Nutzung außerhalb der Hilfe existiert (`Home.razor:47,54`, `UploadStatus.razor:30`), und `app.SecurityPrices.css:54` definiert bereits global `.alert.info` — unscoped `.alert*`-Regeln in `help-page.css` würden andere Seiten verändern. Scoping-Entscheidung des Plans ist richtig und notwendig.
- resx-Befund stimmt: `Pages.resx` ist die neutrale/en-Basis (`Help_SkipToSearch` = „Skip to help search"), `Pages.de.resx`/`Pages.en.resx` existieren; `PagesStringLocalizer` liest per `ResourceManager` ohne Designer-Datei → neue Keys nur in den drei resx pflegen. Die geplanten Keys (`Help_Search_*`) existieren noch nicht.
- CSP-Vertrag stimmt: `HelpSecurityPolicy.cs:11` — `script-src 'self'`, `style-src 'self'`, kein `unsafe-inline` → keine Inline-Skripte/`style=""`; externe Dateien + Klassen sind der einzig zulässige Weg. Plan konform.
- Integritätsmanifest: `FinanceManager.Web.csproj` Targets `GenerateHelpSearchIndexes`/`GenerateHelpAssetManifest` regenerieren Hash + Index beim Build — geändertes `help-search.js` ist automatisch abgedeckt; kein manueller Manifest-Eingriff nötig. Lokaler Build als Testvoraussetzung korrekt benannt.
- `HelpPageView.razor:21` `spinner-border`-Rest und `isLoading`-State bestätigt; Umstellung ist Konsistenzbereinigung (SSR ohne Streaming zeigt den Ladezustand ohnehin faktisch nicht) — unkritisch.
- Alle im Plan genannten Zeilenreferenzen (`help-search.js` init/setupSearch/performSearch/showError, `App.razor`, `MainLayout.razor`, `HelpHub.razor`, `ProgramExtensions.cs:608-619`) wurden stichprobenartig verifiziert und stimmen.

## 3. Abdeckung der Akzeptanzkriterien

Alle sieben ACs haben Umsetzung + Nachweis (§4-Mapping stimmt):

| AC | Abgedeckt durch |
|---|---|
| Unabhängig vom Aufrufweg | `data-enhance-nav="false"`; E2E Rail-Klick (prä-Fix-Fail) + Direktaufruf; bUnit-Attribut |
| Enter/Button/Live, ≥2-Zeichen-Schwelle | Bestandscode bleibt; `d-none`-Regel macht Umschaltung wirksam; E2E Enter/Button/Short-Query |
| Trefferliste + direkt aufrufbare Themen | `renderResults` + E2E Klick → `**/help/view/…` |
| „Nicht gefunden"-Hinweis verständlich | resx `data-text-no-results` + `.alert-warning`-Styling; E2E No-Matches |
| Unmittelbare Reaktion + Ladeindikator | `#helpSearchIndexLoading` + `finally`-Ausblendung + `performSearch`-Nachlauf bei ≥2 Zeichen während Ladens; E2E Route-Delay |
| Index-Fehler → Fehlermeldung | `showError` mit resx-Text; E2E `route.AbortAsync()` |
| de/en konsistent | resx in allen drei Dateien, `data-culture`/`detectLanguage`, `Accept-Language`-Pfad für Gäste (`UserPreferenceRequestCultureProvider` gibt unauthentifiziert `null` zurück → `AcceptLanguageHeaderRequestCultureProvider` greift — verifiziert); E2E en-Locale |

Zusätzlich sauber adressiert: Der Nachlauf `performSearch(searchInput.value)` nach `setupSearch()` schließt den Fall „Eingabe während des Index-Ladens" — ein echter, sonst verlorener Auslöser.

## 4. Testplan-Bewertung

- **bUnit** (`MainLayoutTests.cs`): Setup (`BunitContext`, `PagesStringLocalizer`, Fake-`ICurrentUserService`) existiert; Attribut-Assertion `a[href='help']`/`data-enhance-nav` machbar.
- **Integration** (`HelpSecurityMiddlewareTests.cs`): `GET /help`+HTML-Assert-Konvention vorhanden; Assertion auf `<script src="help/js/help-search.js"`, `id="helpSearch"`, `data-text-*`, `id="helpSearchIndexLoading"` passt (Hub-Markup ist auch für Gäste gerendert; `data-enhance-nav` korrekterweise **nicht** über `/help`-HTML gepinnt — Rail nur für Authentifizierte). Bestehende CSP-Assertions bleiben unverändert grün (kein Inline-Markup neu).
- **E2E**: Fixture-API verifiziert (`CreateSessionAsync` mit `Locale`, `PlaywrightWebAppFixture.cs:204-246`; `LoginNewUserAsync`/`CaptureAsync`-Pattern aus `HelpPagePlaywrightTests` replizierbar — private Helper müssen in der neuen Klasse dupliziert werden); `PressSequentiallyAsync` wird bereits verwendet (`QuickEditSessionExpiryPlaywrightTests.cs:83`); `page.RouteAsync`/`AbortAsync` für Delay/Fehler ist Standard. Der Rail-Klick-Test ist der Kern-Regressionstest und würde ohne Fix rot laufen. Live-Suche ist implizit über `PressSequentiallyAsync` abgedeckt (ausreichend).
- **Guards**: `RazorRootAbsolutePathTests` prüft `href|src|srcset|action|formaction|poster`, `NavigateTo`, `fetch`, `location`, `url(/…)` — `data-text-*`-Attribute und `data-enhance-nav` werden nicht getriggert; alle Referenzen bleiben relativ.

## 5. Konkrete Präzisierungen für die Umsetzung (keine inhaltlichen Lücken)

1. **`.help-search-spinner` benötigt `display:inline-block`** (oder `.help-search-control { display:flex; align-items:center; gap:… }`): Das geplante `<span>` ist inline — `width`/`height` werden ignoriert und `align-self:center` ist ein No-op, weil `.help-search-control`/`.input-group` kein Flex-Layout hat (`help-page.css:92-99` setzt nur `min-height`/`min-width`). Ohne `display:inline-block` (+ ggf. `vertical-align:middle`) ist der Ladeindikator faktisch unsichtbar; der E2E-Test `HelpSearch_IndexLoading_ShowsSpinner` würde eine ~0-Box messen.
2. **Null-Guards in `help-search.js` zwingend**: Das Skript läuft auf **allen** `/help*`-Routen, also auch `/help/view/…` ohne `#helpSearchIndexLoading`, `#helpSearch`, `#searchResults`, `#featureList`. Die `finally`-Ausblendung (`classList.add('d-none')`) und die `dataset`-Lesungen müssen `?.`/Existenz-Checks verwenden, sonst wirft `init()` auf jeder Detailseite eine unhandled `TypeError` (Konsolen-Rauschen; bricht zwar nichts, ist aber zu vermeiden). Der Plan-Fallback-Hinweis impliziert das — in der Umsetzung explizit absichern.
3. **Abstand in `HelpPageView`**: `me-2` entfällt mit dem Bootstrap-Rest → `.help-state .help-search-spinner { margin-right: .5rem }` o. ä. ergänzen, sonst klebt der Spinner am Text.
4. **Dark-Theme**: Neue `.alert-*`-Farben sollten sich der vorhandenen `@media (prefers-color-scheme: dark)`-Sektion (`help-page.css:346+`) anschließen bzw. ausschließlich die vorhandenen `--*`-Variablen nutzen — Plan verweist bereits darauf, in der Umsetzung Kontrast beider Themes prüfen.
5. **Bekannte Restbeschränkung (dokumentieren, kein Fix nötig)**: Wird `help-search.js` selbst geblockt (Integritäts-404) oder schlägt das Skriptladen fehl, dreht `#helpSearchIndexLoading` endlos ohne Fehlermeldung — ohne Inline-Loader (CSP) nicht lösbar; akzeptabel, da besser als der bisherige stille Ausfall.

## 6. Projektregel-Konformität

- Relative Pfade: keine neuen URL-Referenzen; `fetch`/`href` bleiben relativ; `RazorRootAbsolutePathTests` unberührt.
- resx de+en für alle neuen Texte (drei Dateien); bestehende Inline-Ternaries bleiben (begründete Bestandskonvention, keine neuen hartkodierten UI-Texte — die JS-Fallback-Literale ersetzen nur Bestandstexte und sind dokumentiert).
- `@rendermode`-Ausnahme der Hilfe-Seiten unberührt; keine neuen Inline-Skripte/-Styles (CSP).
- Keine Berührung von Backup/OwnerUserId/Ribbon/`EnumCoverageTests`/EF-Migrationen — korrekt bewertet.
- `nul`-Redirect-Verbot ist in §5.8 adressiert; `Fixes #627` als Closing-Keyword ist geplant (Issue-Nummer stimmt), PR-Ziel `staging` korrekt.

## 7. Risiken

- Verbleibendes Restrisiko gering: einziges Risiko ist die Genauigkeit der `data-enhance-nav`-Auswertung durch `blazor.web.js` — durch E2E-Rail-Klick-Test verifiziert, bUnit pinnt das Attribut.
- Die Klärungsfragen aus `requirement.md` (Direktaufruf-Gegenprobe, Script-Tag im HTML, Server-Log) sind durch die Root-Cause-Verifikation ausreichend beantwortet und durch Integrationstest (`<script src="help/js/help-search.js"` im HTML) + E2E (funktionierende Suche nach beiden Wegen) stichprobenfest abgesichert — manuelle Gegenprobe vor Implementierung nicht zwingend nötig, aber billig und empfohlen.

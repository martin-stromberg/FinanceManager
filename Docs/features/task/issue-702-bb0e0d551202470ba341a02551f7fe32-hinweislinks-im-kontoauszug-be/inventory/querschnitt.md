# Querschnitt: Repoweite Aufnahme root-absoluter interner URLs und Pfade

Methodik: Suchen nach `href="/`, `src="/`, `NavigateTo("/`, `fetch("/`, `url(/`, `location`-Zuweisungen sowie nach serverseitig erzeugten internen Pfaden mit führendem `/` (`"/list/…"`, `"/card/…"` u. ä.) in allen Produktivprojekten. Stand der Aufnahme: aktueller Commit.

## 1. Ergebnis: Client-Markup ist sauber, der Fehler steckt in einer Server-Nutzlast

### 1.1 Razor/wwwroot — keine root-absoluten Literale gefunden

- `grep 'href="/'` über alle `*.razor` in `FinanceManager.Web`: **keine Treffer**. Ebenso `NavigateTo("/` und `fetch("/`.
- wwwroot-Skripte verwenden durchgehend relative API-Pfade: `auth.js:9/33/45` (`fetch('api/auth/login', …)`), `help-search.js:73`, `attachments.js:35/43`, `financeManager.js:231` — alles relativ, korrekt.
- Sprite-/Icon-Referenzen relativ: `<use href="icons/sprite.svg#…"/>` (z. B. `ValidationResultPanel.razor:19`).
- `@page`-Deklarationen sind root-absolut (`CardPage.razor:1-5`, `ListPage.razor:1`) — erlaubte Ausnahme (Routing, wird nicht browserseitig aufgelöst).

### 1.2 Serverseitig erzeugte interne Pfade mit führendem `/` — die relevanten Treffer

| Stelle | Pfad | Bewertung |
|---|---|---|
| **`FinanceManager.Infrastructure/Statements/StatementDraftService.cs:2317`** | `$"Validation_PRELIMINARY_POSTINGS_WILL_BE_REVERSED\|/list/postings/account/{accountId}"` | **Der gemeldete Fehler.** Einzige Stelle, an der ein UI-Navigationsziel root-absolut in einer Server-zu-UI-Nutzlast erzeugt wird. Liegt außerhalb jeder Guard-Abdeckung (s. Abschnitt 3). |
| `FinanceManager.Domain/WellKnown/WellKnownSettings.cs:16` | `DefaultChangePasswordUrl = "/change-password"` | Root-absoluter konfigurierbarer URL-Default, domänenseitig. Verwendung: `WellKnownController.cs:30` als **Redirect** (`Redirect(url)`) — ein Redirect-Ziel wird serverseitig ausgegeben; bei PathBase-Hosting verlässt `/change-password` den Präfix. Zusätzlich über `FmAdminSettingsTool.cs:141/312` als `untrusted_data` nach außen sichtbar und über `WellKnownSettingsTab.razor:27` admin-konfigurierbar. **Gleiche Fehlerklasse, gleiches Risiko** — allerdings ein Redirect-Endpunkt (`/api/…` bzw. well-known-Route), kein gerendertes href; nicht Teil dieser Anforderung, aber als verwandter Befund dokumentiert. |
| `FinanceManager.Web/Controllers/AuthController.cs:173` | `LocalRedirect(Request.PathBase + "/login")` | **Korrekt**: explizit mit `Request.PathBase` zusammengesetzt — die dokumentierte Ausnahme. |
| `FinanceManager.Web/Infrastructure/Auth/AuthenticationRedirectMiddleware.cs:57-58` | `context.Request.PathBase + "/" + AuthReturnUrl.BuildLoginUrl(returnUrl)` | **Korrekt**: explizite PathBase-Verkettung, die referenzierte Ausnahme in `AGENT.md`. |
| `FinanceManager.Web/Mcp/Tools/FmAdminBackupsTool.cs:390` | `$"{scheme}://{host}{request.PathBase…}{path}"` | **Korrekt**: absolute URL inkl. PathBase für Download-Tickets. |
| `FinanceManager.Web/Infrastructure/Auth/AuthReturnUrl.cs:108/164-165`, `JwtRefreshMiddleware.cs:89`, `HelpSecurityPolicy.cs:22`, `MiddlewarePipelineExtensions.cs:194/338` | `StartsWith("/api/…")` / Pfad-Vergleiche | Kein Linkaufbau, sondern Request-Klassifizierung — irrelevant für diese Fehlerklasse. |
| `FinanceManager.Infrastructure/Notifications/NagerDate*.cs:107/77` | `$"/api/v3/PublicHolidays/…"` | Externe API (Nager.Date) gegen deren Basis-URL — kein interner Pfad. |

### 1.3 Positive Muster: korrekte relative Linkerzeugung in ViewModels

Dieselbe Zielroute (`list/postings/account/{id}`) wird an anderen Stellen **relativ** erzeugt — der Server-Spezialfall ist die Ausnahme, nicht die Konvention:

- `BankAccountCardViewModel.cs:585`: `var url = $"list/postings/account/{Id}";` — **exakt dieselbe Route wie der fehlerhafte Hinweislink**, hier korrekt relativ.
- `ContactCardViewModel.cs:300`: `list/postings/contact/{Id}`
- `SavingsPlanCardViewModel.cs:899-900`: `card/savings-plans/categories/{id}`, `list/postings/savings-plan/{Id}`
- `SecurityCardViewModel.cs:396/398`: `list/postings/security/{Id}`, `list/securities/prices/{Id}`
- `StatementDraftEntryCardViewModel.cs:529/545/1046`: `card/statement-drafts/{id}`
- `BaseViewModel.cs:368`: `card/{route}/{linkedId}`
- `NavigationManagerExtensions.cs`: Hilfsmethoden (`NavigateToModelCard`, `NavigateToModelCreate` u. a.) normalisieren auf relative Pfade ohne führenden Slash (`NavigateTo($"card/contacts/{g}")` etc.).

## 2. Dynamische hrefs — die strukturelle Lücke

Der Guard kann nur Literale prüfen. Der betroffene Link ist `href="@relatedRecordUrl"` (`ValidationResultPanel.razor:33`) — ein dynamisch gebautes Attribut. Solche Stellen sind der eigentliche Risikoraum dieser Fehlerklasse:

- `ValidationResultPanel.razor:33` — der vorliegende Fehlerfall.
- `CardPage.razor:116` (`basePath + "?back=" + …`), `CardPage.razor:268/281/300/412`, `GenericCardPage.razor:773`, `ListPage.razor:213` — alle erzeugen Ziele programmgesteuert; aktuell durchgehend relativ, aber ohne Guard-Schutz bei künftiger Änderung.

## 3. Guard-Test `RazorRootAbsolutePathTests` — Abdeckung und Lücken

`FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs` (327 Zeilen, 4 Testmethoden):

**Abdeckung:**

- `RazorFiles_ShouldNotContainRootAbsoluteReferences` (Zeile 97): scannt `*.razor`, `*.razor.js`, `*.razor.css` unter `FinanceManager.Web` mit 6 Regexen: URL-Attribute (`href|src|srcset|action|formaction|poster`), `NavigateTo("/…")` inkl. interpolierter Varianten, `fetch(`/`import(`, `sendBeacon`/`EventSource`/`xhr.open(`, `location`-Zuweisungen, `url(/…)` in Styles.
- `CodeFiles_ShouldNotContainRootAbsoluteReferences` (Zeile 126): scannt `*.cs` unter `FinanceManager.Web` auf Markup-Kontext-Attribute (`<a href="/x">` in `MarkupString`/`AddMarkupContent`) und `NavigateTo`.
- `WwwrootAssets_ShouldNotContainRootAbsoluteReferences` (Zeile 146): scannt `wwwroot/**/*.js` und `*.css`.
- `GuardPatterns_ShouldMatchKnownViolationVectors` (Zeile 194): Selbsttest der Regexen inkl. Positiv-/Negativpins.

**Dokumentierte Residuallücken** (Header-Remark, Zeile 17–26): unquoted Attribute, `srcset` hinter dem ersten Eintrag, CSS-`@import` als String, URL-tragende `data-*` jenseits der Suffix-Matches, `Worker`/`importScripts`/`serviceWorker`/`WebSocket`/`pushState`/`replaceState`, `manifest.json`, JS-Interop-Dispatch (`InvokeVoidAsync("fetch", "/x")`), zeilenübergreifende Literale.

**Für diesen Fehler relevante, nicht dokumentierte Lücken:**

1. **Projektgrenze:** Der Guard scannt ausschließlich `FinanceManager.Web` (`WebProjectName`-Konstante). `FinanceManager.Infrastructure`, `FinanceManager.Application`, `FinanceManager.Domain` sind ausgenommen — die Fehlerquelle `StatementDraftService.cs:2317` liegt dort. Dort gibt es zwar kein Markup, aber eben serverseitig erzeugte UI-Pfade.
2. **Semantik statt Syntax:** Ein Pfad, der als **Daten** transportiert wird (Pipe-Nutzlast, JSON-Feld) und erst clientseitig in ein `href` mündet, ist für keinen Literal-Scan erkennbar. Der String `/list/postings/account/…` allein ist in Infrastruktur-Code nicht als URL erkennbar — nur im Kontext.
3. **Dynamische Attribute:** `href="@variable"` in Razor ist per Regex-Design nicht erfassbar; die korrekte Behandlung hängt am Erzeuger der Variable.
4. **`StartsWith("/")`-Kopplung:** Das Panel *verlangt* sogar den führenden Slash (`ValidationResultPanel.razor:86`) — ein Anti-Pattern, das statisch nicht erfasst wird.

**Etabliertes E2E-Gegenstück:** `PathBaseSmokePlaywrightTests` (s. `tests.md`) prüft browserseitig, dass gerenderte Links relativ sind und innerhalb des Präfixes auflösen — aktuell aber nur für Rail-/LoginStatus-Links, nicht für das Validierungspanel.

## 4. Historie der Fehlerklasse

Laut `AGENT.md` und Guard-Header: Fixes `0890dd16`/`23898593`/`0ba3b200`, Rückfall durch Redesign PR #591; der Guard wurde danach als regulärer Unit-Test etabliert. Der vorliegende Fehler ist dieselbe Klasse über einen neuen Eintrittsvektor (Daten-Nutzlast statt Markup-Literal).

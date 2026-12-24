# Entscheidungsvorlage v1 zu #711 – QuickEdit und Root-JavaScript

Status: Phase 1, zur schriftlichen Freigabe durch den Repository-Inhaber. Die Entscheidungen vom 19.12.2026 (https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7872850337) sind berücksichtigt. Sie legen Ziele und Randbedingungen fest; die nachstehende konkrete Referenz- und Änderungsliste wurde damit noch nicht vorab freigegeben. Keine Produktdatei wurde verschoben oder geändert.

## Baseline und Konventionsabhängigkeit

- Inventur: 19.12.2026, Abfragen im laufenden Bearbeitungsdialog.
- Arbeitsbranch: `task/issue-711-195d7b4e2b4f4e5ea993cf5bf26c64db-struktur-quickedit-und-root-ja`, HEAD `7d99dd048d78e3456c448244b8535517701ddf03`; Arbeitsbaum bei Beginn sauber.
- Nach Fetch: `origin/staging` = `d10478908f161efe8d0cd04c06fad2e2111fd21d`. Der Arbeitsbranch ist älter. Insbesondere `auth.js`, `Login.razor`, `ChangePassword.razor`, `AuthJsResult.cs`, `ListPageGateway.cs`, `QuickEditSessionExpiryPlaywrightTests.cs` und `SessionExpiryProbe.cs` wurden inzwischen geändert. Kein Umzug darf eine ältere Dateifassung zurückbringen.
- #706 wird durch den weiterhin offenen PR #714 gegen staging umgesetzt. Geprüfter PR-Head: `aca8badf4da402200c62b5d15e76811a67227b30`; darin liegt die freigegebene `AGENTS.md` mit Strukturabschnitt und E1–E7. Auf aktuellem staging fehlt AGENTS.md noch; lokal gelten noch AGENT.md und die Copilot-Datei.
- Aus #714 maßgeblich: wiederverwendbare Komponenten nach `Web/Components/<Fachbereich>/`, kein neuer Shared-Bereich; neue JS-Dateien nach `Web/wwwroot/js/<funktion-in-kebab-case>.js`; E1 umfasst QuickEdit UND bestehende Komponenten direkt in Pages; E5 umfasst Root-JS UND bestehende CSS-/Ressourcenverteilung. `Web` bedeutet `FinanceManager.Web`.
- Empfehlung: vor Phase 2 staging aktualisieren und den freigegebenen Konventionsstand aus #714 integrieren, vorzugsweise nach dessen Merge. Für unabhängige Bearbeitung kann die AGENTS-Regelmigration aus #714 separat übernommen werden, aber einschließlich Auflösung der alten parallelen Regelquellen und der Ignore-Regel; kein isoliertes Kopieren mit widersprüchlicher AGENT/Copilot-Datei. Diese Vorbereitung erfolgt erst zusammen mit der freigegebenen Umsetzung. E1/E5 bleiben dabei zunächst vollständig erhalten. Keine ungeprüfte Gesamtübernahme von K1–K3 als Teil dieses Issues.

## Aktive Arbeiten und Reihenfolge

GitHub listet zum Inventurzeitpunkt genau zwei offene PRs:

- #714: Konventions-Bootstrap, Branch `task/issue-706-cb436e35dcf24b93b1048e895febe188-bootstrap-preskriptive-struktu`, Ziel staging. Direkter Konfliktbereich AGENTS/AGENT/Copilot/Ignore und Ausnahmen; außerdem Help-Razor-Kommentare. Nachfolgende E1/E5-Einengung mit diesem Stand abstimmen. Diff zwischen aktuellem staging und #714 verändert die hier umzuziehenden Produktdateien und E2E-Dateien nicht.
- #701: automatische Promotion, Branch staging, Ziel main. Enthält unter anderem Auth-/Login-/QuickEdit-E2E-Pfade aus staging; keine eigenständige Umzugsarbeit. Dieser Auftrag richtet seinen späteren PR ausschließlich gegen staging und greift nicht in die Promotion ein.

Lokale Branches: main, staging und dieser Taskbranch; Remote-Tracking-Branches sind vorhanden, aber ihre Existenz beweist keine aktive Arbeit. Offene PRs und staging müssen unmittelbar vor Umsetzung erneut abgefragt werden. Andere nicht veröffentlichte Arbeiten sind durch diese Inventur nicht ausschließbar. Reihenfolge: staging-Abgleich → verbindliche Konvention verfügbar machen → freigegebene Umzüge → Verifikation → Ausnahmen enger fassen.

## QuickEdit: Referenzen und begrenzte Änderungsliste

1. `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` nach **`FinanceManager.Web/Components/StatementDrafts/QuickEditTable.razor`**. Kein explizites `@namespace`; bisher aus Pfad abgeleitet `FinanceManager.Web.Shared.QuickEdit`, danach `FinanceManager.Web.Components.StatementDrafts`. Kein Code-behind oder isoliertes CSS als Begleitdatei vorhanden.
2. `FinanceManager.Web/Components/Pages/GenericCardPage.razor:6`: direkten `@using` auf den neuen Namespace ändern. Einzige produktive Komponentenverwendung ist Zeile 115, nur für `StatementDraftEntriesListViewModel` und aktives QuickEdit (Bedingung um Zeile 110); der Kommentar um Zeile 108 bleibt fachlich richtig.
3. Einzige versionierte `_Imports.razor`: `FinanceManager.Web/Components/_Imports.razor`. Importiert Web/Components/Layout/Shared/Statements sowie Frameworktypen, aber keinen alten QuickEdit-Namespace. Nach Umzug werden diese Imports geerbt; sie widersprechen den expliziten Imports der Komponente nicht. Kein neuer globaler QuickEdit-Import nötig. Razor-Generierung/Build muss diese zusätzliche Import-Vererbung prüfen.
4. Explizite Imports der Komponente: `FinanceManager.Web.ViewModels.StatementDrafts`, `.Common`, `FinanceManager.Shared.Dtos.Statements`, `Microsoft.AspNetCore.Components.Web`, `Microsoft.JSInterop`, `System.Linq`, `System.Collections.Generic`, `System.Globalization`. Unverändert lassen, ebenso `IServiceProvider`/`IJSRuntime` und ViewModel-Typen.
5. JS-Interop in QuickEditTable: `financeManager.quickEdit.applyValues` (48, 220, 225), `.isFocusInsideRow` (82), `.focusById` (118, 274, 312, 542). Implementiert in `FinanceManager.Web/wwwroot/js/financeManager.js:363–382` als `fm.quickEdit` mit `applyValues`, `focusById`, `isFocusInsideRow`. Dieser JS-Pfad, Funktionsnamen, DOM-IDs, Events und Ausführungsmodell bleiben unverändert.
6. `FinanceManager.Web/wwwroot/css/app.ListDetail.css:7`: ausschließlich Pfadkommentar von `Shared/QuickEdit/QuickEditTable.razor` auf `Components/StatementDrafts/QuickEditTable.razor` aktualisieren, im QuickEdit-Commit. `app.css:1042` nennt nur den unveränderten Typnamen; keine Anpassung erforderlich. Keine CSS-Dateien oder Ressourcen verschieben.
7. Aktuelle Hilfe `Docs/help/benutzeroberflaeche/ablauf-technisch.md:28` nennt den Typnamen und Tabellenverhalten; unverändert richtig. `changes.log` enthält historische Typnennungen und wird nicht nachträglich umgeschrieben. Historische Inventare, Coverage und HTML-Belege stehen im vollständigen Dateiverzeichnis im Anhang und bleiben als damalige Belege unverändert.

Direkte Tests: Repository-Suche in den Unit-/Integrationsprojekten findet keine `QuickEditTable`-Typreferenz, keinen alten Komponentennamespace und keinen direkten bUnit-Test der QuickEdit-Komponente. Das ist keine bestandene Testsuite. Indirekt relevant sind `FinanceManager.Tests/Components/GenericCardPageRowsTests.cs` (generischer Elternrenderer, kein QuickEdit-Szenario), `FinanceManager.Tests/ViewModels/StatementDraftCardViewModelTests.cs`, `StatementDraftEntriesListStatusTextTests.cs`, `StatementDraftEntriesListViewModelTests.cs`, `FinanceManager.Tests/Shared/ApiClientStatementDraftsBatchUpdateTests.cs`, `FinanceManager.Tests/Web/Services/FmWidthTokensAndPaletteTests.cs` (gemeinsame CSS-Hilfen) und die unten genannten Browserfälle. E2E-Hilfen: `Helpers/CspStatementDraftSeeder.cs`, `Helpers/SessionExpiryProbe.cs` und Auth-/Host-Fixtures; keine Pfadänderung erforderlich.

## auth.js und scroll.js: Referenzen und begrenzte Änderungsliste

1. `FinanceManager.Web/wwwroot/auth.js` → **`FinanceManager.Web/wwwroot/js/auth.js`**, `FinanceManager.Web/wwwroot/scroll.js` → **`FinanceManager.Web/wwwroot/js/scroll.js`**. Byteinhalt aus dem vor Umsetzung aktualisierten staging beibehalten, einschließlich der dort neu hinzugekommenen Passwortänderungsfunktion.
2. Einzige aktive Script-Einbindungen: `FinanceManager.Web/Components/App.razor:102–103`: `src="auth.js"` → `src="js/auth.js"`, `src="scroll.js"` → `src="js/scroll.js"`. Klassische Scripts ohne `type="module"`, Reihenfolge nach `js/fm-reconnect-modal.js` und vor `_framework/blazor.web.js` unverändert.
3. `App.razor:7`: dynamisches `<base href>` aus `Request.PathBase + "/"`. Auf Root lösen die Ziele zu `/js/auth.js` und `/js/scroll.js` auf, unter `/finance` zu `/finance/js/auth.js` und `/finance/js/scroll.js`. Keine führenden Slashes und keine relativen Fetch-Ziele verändern: klassische Scripts verwenden weiter die Dokumentbasis, nicht ihren verschobenen Dateipfad.
4. Help-Surface: `App.razor` unterdrückt beide Scripts, ImportMap und interaktive Infrastruktur für help/help/*; stattdessen `help/js/help-search.js`. Diese Bedingung bleibt erhalten.
5. `auth.js` stellt auf lokalem HEAD `window.fmAuthLogin`, `fmAuthLogout`, `fmAuthIsAuthenticated` bereit; aktuelles staging zusätzlich `fmAuthChangePassword`. Aufrufer: `Components/Pages/Login.razor`, auf staging `ChangePassword.razor` und `Infrastructure/Auth/AuthJsResult.cs` als Rückgabevertrag, `Components/AuthRedirect.razor:138`, `Components/BackgroundTaskStatusPanel.razor:72`. Logout-Funktion bleibt erhalten, auch ohne gefundenen produktiven JS-Interop-Aufrufer; `Controllers/AuthController.cs` dokumentiert ihren HTTP-Vertrag. Fetch-Ziele `api/auth/login`, `api/user/settings/password` und `api/antiforgery` (staging), `api/auth/logout`, `api/user/settings/profile` bleiben relativ. Kein Auth-/Antiforgery-Umbau.
6. Indirekte Auth-Referenzen: `FinanceManager.Tests.E2E/Helpers/AuthGateway.cs:110` wartet auf `window.fmAuthLogin`; `FinanceManager.Tests/Components/BackgroundTaskStatusPanelTests.cs` simuliert `fmAuthIsAuthenticated`; `FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs` prüft u.a. Logout-Verträge. `scripts/screenshots/mcp-granular-shots.js:96` und `scripts/screenshots/lib/app-harness.js:165–191` verwenden/wrappen `fmAuthLogin`; unverändert, weil globale APIs erhalten bleiben. `probe-circuit-auth.js` ist ein anderes Werkzeug, keine Einbindung des Root-Scripts.
7. `scroll.js` stellt `window.fmScroll.getScrollInfo` und `window.fmInfinite.observe/refresh` bereit. Kein produktiver Aufrufer von `fmScroll` gefunden; API trotzdem erhalten. `Components/Pages/GenericListPage.razor:362,377` ruft `fmInfinite.observe/refresh`; IntersectionObserver ruft `LoadMoreFromJs` auf demselben Renderer auf. Sentinel, Observer-Lebenszyklus und Root-Parameter nicht verändern.
8. Static Assets: `FinanceManager.Web/FinanceManager.Web.csproj` verwendet SDK-Standardaufnahme für beide Dateien; keine expliziten Root-JS-Includes gefunden. `FinanceManager.Web/Extensions/MiddlewarePipelineExtensions.cs` bindet PathBase-Routing (76–98), TrustedForwardedHeaders (100ff), `UseStaticFiles` (289) und `MapStaticAssets` (329). Diese Infrastruktur bleibt unverändert. Build muss die Static-Web-Assets/ImportMap neu erzeugen; keine generierten Manifeste manuell ändern.
9. CSP: `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` erlaubt externe Scripts über `script-src 'self'`; `Services/CspNonce.cs` und `App.razor` autorisieren die ImportMap mit einem Response-Nonce. Ein gleich-origin Pfadumzug benötigt keine CSP-/Nonce-Anpassung. `Services/Help/HelpSecurityPolicy.cs` und Middleware-Surface-Trennung bleiben erhalten.
10. `FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs` scannt JS unter `wwwroot/js/**/*.js`: beide Scripts geraten nach Umzug erstmals automatisch in diesen bestehenden Scan. Keine neue Automatisierung, keine Baseline-Aufweichung. Razor-Dateien werden rekursiv erfasst, ebenso vom `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs`-Guard; keine hartkodierte alte QuickEdit-Datei in Tests gefunden.
11. Aktuelle Hilfe `Docs/help/systemverwaltung-und-setup/business-rules.md` nennt `Login.razor`/`auth.js`: bei Umzug die fachliche Implementierungsreferenz ausdrücklich auf `js/auth.js` präzisieren, im JS-Commit. Historische HTML-Belege enthalten echte Script-Tags sowie ImportMap-/Integritätsreferenzen; sie sind keine aktiven Einbindungen und werden nicht manipuliert. Alle gefundenen historischen Dateipfade stehen im Anhang.

## Bewertung und Empfehlung je Artefakt

| Artefakt | Aufwand / Risiko | Abhängigkeiten und Umfang | Empfehlung / Vermeidung / Rollback |
|---|---|---|---|
| QuickEditTable | M: Datei und ein using sind klein, Razor-Importvererbung, CSS-Kommentar und Browser-Validierung machen den Gesamtaufwand mittel; mittleres Bindungs-/Fokusrisiko. | Freigegebene Konvention, aktueller Elternrenderer, StatementDrafts-VM, unveränderte financeManager.js-Interop. Ziel Components/StatementDrafts wie vom Inhaber entschieden. | Verschieben mit genau begrenzten Referenz-/Kommentaränderungen aus obiger Liste. Kein JS-/CSS-/Ressourcenumzug. Bei Build-/E2E-Regression nicht freigeben; zusammenhängenden QuickEdit-Commit zurücknehmen, E1-Teil behalten. |
| auth.js | M: mechanisch S, aber Login, Passwortwechsel, Session-Prüfung, Reverse Proxy und CSP benötigen breite Verifikation; mittleres bis hohes Ausfallrisiko. | Aktuelles staging mit Passwortänderung, App.razor, base href, bestehende globale API. Ziel wwwroot/js/auth.js. | Reiner Pfadumzug mit App-/aktuellem Hilfeverweis. Kein ES-Modul, kein API-Cleanup. Bei Regression gesamten JS-Commit zurücknehmen; E5-Root-JS-Teil bleibt. |
| scroll.js | S für Umzug und Einbindung, M einschließlich echtem Infinite-Scroll-/PathBase-Nachweis; mittleres Laufzeitrisiko durch fehlendes Nachladen. | App.razor, GenericListPage, Sentinel/LoadMoreFromJs, bestehender Guard. Ziel wwwroot/js/scroll.js. | Reiner Pfadumzug. Observer und window-APIs unangetastet. Gemeinsam mit Einbindung zurückrollen; bei nicht belegtem Smoke unverändert als E5-Ausnahme belassen. |

## Vorgesehene Commit-Aufteilung und Ausnahmen

0. Falls #714 noch nicht gemergt: separat nachvollziehbare Übernahme seiner freigegebenen Regelmigration und staging-Abgleich. Vor jeder Produktänderung Herkunft/Version dokumentieren; keine parallelen widersprüchlichen Regelquellen erzeugen.
1. QuickEdit-Umzug, using-Anpassung und genau der CSS-Pfadkommentar.
2. Beide JavaScript-Umzüge, ihre zwei relativen Script-Einbindungen und der aktuelle Hilfeverweis; Byteinhalt und Ladereihenfolge unverändert.
3. Erst nach erfolgreichen folgenden Checks: E1 um `Web/Shared/QuickEdit/` reduzieren, Ausnahme für bestehende Komponenten direkt unter Pages ausdrücklich behalten. E5 nur um `wwwroot/auth.js`/`scroll.js` und die erledigte Root-JS-Begründung reduzieren, bestehende CSS-/Localizer-/Ressourcenverteilung ausdrücklich weiterhin zulassen. IDs und andere Ausnahmen beibehalten, Nachweis aus #711 verlinken.

Falls keine Umsetzung freigegeben wird oder die Verifikation nicht gelingt, bleiben E1/E5 unverändert und werden mit diesem Regressions-/Abhängigkeitsrisiko bestätigt. Revert nach Ausnahme-Anpassung umfasst auch deren Wiederherstellung. Es gibt keine Kompatibilitätskopien oder Redirect-Aliase als neue dauerhafte Parallelablage. Der spätere PR zielt auf staging. external/, #707-Automatisierung und pauschale CSS-/Ressourcenmigration sind ausgeschlossen.

## Konkreter Verifikationsumfang nach Freigabe

Inventur ist keine Laufzeitabnahme: In Phase 1 wurden keine Build-/Testsuite-Erfolge behauptet. SDK `11.0.101` ist verfügbar (`global.json`: 11.0.100, latestFeature), Projekte net11.0, Microsoft.Testing.Platform. Keine leeren Testfilter als Erfolg werten.

- `dotnet build FinanceManager.sln` mit Restore. Erfolgreicher Build mit Fehler-/Warnungszahlen und neu erzeugten Static-Web-Assets erforderlich.
- Unit/bUnit/Guards im bestehenden `FinanceManager.Tests`-Projekt: `GenericCardPageRowsTests`, `BackgroundTaskStatusPanelTests`, `StatementDraftCardViewModelTests`, `StatementDraftEntriesListStatusTextTests`, `StatementDraftEntriesListViewModelTests`, `ApiClientStatementDraftsBatchUpdateTests`, `FmWidthTokensAndPaletteTests`, `RazorRootAbsolutePathTests`, `CspInlineArtifactGuardTests`, `CspNonceTests`, Policy-Assertions der unten genannten SecurityHeadersTests. Testentdeckung mit nichtleeren Ergebnissen protokollieren; weiterhin ausdrücklich kein direkter QuickEdit-bUnit-Nachweis.
- Integration: `CspRenderTests`, `SecurityHeadersTests`, `HelpSecurityMiddlewareTests`, `HelpEndpointAuthorizationIntegrationTests`, `ReconnectModalRenderTests` und bestehende Auth-/StatementDraft-API-Tests (`ApiClientAuthTests`, `ApiClientStatementDraftsTests`, `ApiClientStatementDraftValidationTests`). Response-Nonce/ImportMap, Policy, Help-Surface und Session-Verträge beibehalten.
- **Gesamtes vorhandenes `FinanceManager.Tests.E2E`-Projekt erfolgreich ausführen**, wie vom Inhaber gefordert; tatsächliche entdeckte/ausgeführte/bestandene/fehlgeschlagene/übersprungene Fälle und Browser dokumentieren. Alle folgenden vorhandenen Szenarien sind darin verbindlich enthalten, nicht durch einen leeren Teilfilter ersetzbar:
  - Login: `Tests/Auth/AuthenticationFlowPlaywrightTests.cs` (Desktop/Mobil, Logout/Login, ReturnUrl/Expiry), `LoginHandoffPlaywrightTests`, `LoginHandoffPathBasePlaywrightTests`, `LoginHandoffReverseProxyPlaywrightTests`, `LoginHandoffHairpinPlaywrightTests`, `LoginRateLimitingPlaywrightTests`, `ChangePasswordWellKnownPlaywrightTests`, `SessionExpiryPlaywrightTests`.
  - Infinite Scrolling: `Tests/Accounts/AccountsOverviewStatisticsPlaywrightTests.AccountsOverview_InfiniteScroll_DoesNotChangeStatisticsTotal`: 55 Konten anlegen, letztes Konto über Sentinel-Scroll sichtbar laden, Gesamtsumme 55 beibehalten. `Helpers/ListPageGateway.LoadMoreUntilAccountVisibleAsync` scrollt tatsächlich `.infinite-sentinel`; kein bloßer Layouttest.
  - QuickEdit: `Tests/StatementDrafts/StatementDraftQuickEditValueTakeoverE2ETests` vollständig (Fokus/Ctrl+Pfeil, F8/Ctrl+F8, Datum, Save, Blur/Keepalive), `QuickEditSessionExpiryPlaywrightTests` vollständig (bestehende/Platzhalter-Zeilen, Liveinput, Speichern/Wiederöffnen), `StatementDraftEntriesStatusColumnE2ETests` (de/en), `PreliminaryStatementDraftE2ETests` (Ribbon → QuickEdit), sowie `Tests/Csp/CspHardeningPlaywrightTests.QuickEditFlow_HasNoCspViolations`.
  - CSP/Browser: `CspHardeningPlaywrightTests` einschließlich `InteractiveSmokeFlow_HasNoCspViolations` für Chromium/Firefox/WebKit und Logout/Login, `CspProductionReexecutionPlaywrightTests`, `ReconnectModalPlaywrightTests`.
  - PathBase/Proxy: `Tests/Navigation/PathBaseSmokePlaywrightTests` (base und keine Präfix-Flucht), vorgenannte Login-Handoff-PathBase/ReverseProxy-Tests, `StatementDraftValidationLinkRootPlaywrightTests` und `StatementDraftValidationLinkPathBasePlaywrightTests`. Fixtures: `Infrastructure/PathBaseWebAppFixture.cs`, `ReverseProxyWebAppFixture.cs`, `ReverseProxyForwarder.cs`; AuthGateway muss globale Funktionen weiterhin finden.
- Zusätzlich gezielte statische Diff-/Referenzprüfung: keine produktiven alten Script-/Namespace-/QuickEdit-Pfadreferenzen, keine root-absoluten Scriptpfade; erwartete Ziel-/Quellpfade vorhanden/entfallen; `git diff --check`; Inhalt der verschobenen Scripts byteidentisch zur unmittelbar vorher festgehaltenen Umsetzungbaseline, CSS ausschließlich Kommentaränderung, financeManager.js/external unverändert. Historische Fundstellen werden bewusst aus der Nulltrefferforderung ausgenommen und im Anhang ausgewiesen.
- Laufender Browser/HTTP-Smoke auf Root und `/finance`: beide neuen Script-URLs liefern JavaScript statt 404/HTML, globale APIs vorhanden, kein 404/CSP-/Interopfehler; Login, Passwortwechsel, Nachladen und QuickEdit-Speichern funktionieren. Bei unzureichenden bestehenden Assertions gezielt ergänzen, keine pauschalen neuen Guards. Browser-Installation/Hoststart und vollständiger Suite-Erfolg sind noch nicht verifiziert; Blockaden transparent melden und Ausnahmen dann nicht einengen.

## Erbetene schriftliche Freigabe

Bitte **Entscheidungsvorlage v1** ausdrücklich vollständig oder mit benannten Teilfreigaben bestätigen: QuickEdit nach Components/StatementDrafts mit using/CSS-Kommentar, beide klassischen Scripts nach wwwroot/js mit relativen Einbindungen/aktuellem Hilfeverweis, staging-/Konventionsabgleich nach obiger Strategie, vollständige E2E-Suite und erst nach erfolgreicher Verifikation die begrenzte Einengung von E1/E5. Bis dahin bleibt Phase 2 gesperrt. Das separate ES-Modul-Folgeissue [#715](https://github.com/martin-stromberg/FinanceManager/issues/715) fordert ausdrücklich eine Ergänzung der Projektkonventionen und ist keine Umsetzungserlaubnis für Module in #711.

## Anhang A – vollständige direkte Referenzfundstellen im aktuellen staging

Suche über alle versionierten Produkt-, Test- und Skriptdateien, einschließlich globaler APIs. Präfix origin/staging bezeichnet d10478908f161efe8d0cd04c06fad2e2111fd21d. financeManager.js definiert das Objekt als fm.quickEdit (siehe Haupttext).

```text
origin/staging:FinanceManager.Tests.E2E/Helpers/AuthGateway.cs:110:        await _page.WaitForFunctionAsync("() => typeof window.fmAuthLogin === 'function'");
origin/staging:FinanceManager.Tests.E2E/Tests/StatementDrafts/StatementDraftEntriesStatusColumnE2ETests.cs:8:/// grid (<c>QuickEditTable</c>) - show the localized status text from the real <c>Pages.de.resx</c>/
origin/staging:FinanceManager.Tests.Integration/HelpSecurityMiddlewareTests.cs:271:    /// <c>fmAuthLogout</c>, JSON clients) keep the previous 200 contract.
origin/staging:FinanceManager.Tests/Components/BackgroundTaskStatusPanelTests.cs:41:    /// fallback ("fmAuthIsAuthenticated" JS check) says the user is authenticated - covering the
origin/staging:FinanceManager.Tests/Components/BackgroundTaskStatusPanelTests.cs:161:            JSInterop.Setup<bool>("fmAuthIsAuthenticated").SetResult(jsAuthenticated.Value);
origin/staging:FinanceManager.Web/Components/App.razor:102:        <script src="auth.js"></script>
origin/staging:FinanceManager.Web/Components/App.razor:103:        <script src="scroll.js"></script>
origin/staging:FinanceManager.Web/Components/AuthRedirect.razor:138:            return await JS.InvokeAsync<bool>("fmAuthIsAuthenticated");
origin/staging:FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor:72:            _authenticatedForPolling = await JS.InvokeAsync<bool>("fmAuthIsAuthenticated");
origin/staging:FinanceManager.Web/Components/Pages/ChangePassword.razor:65:            var result = await JS.InvokeAsync<AuthJsResult>("fmAuthChangePassword", _model.CurrentPassword, _model.NewPassword);
origin/staging:FinanceManager.Web/Components/Pages/GenericCardPage.razor:6:@using FinanceManager.Web.Shared.QuickEdit
origin/staging:FinanceManager.Web/Components/Pages/GenericCardPage.razor:108:       StatementDraft entries list and quick-edit is active, render the QuickEditTable component instead
origin/staging:FinanceManager.Web/Components/Pages/GenericCardPage.razor:115:                <QuickEditTable ViewModel="sd" />
origin/staging:FinanceManager.Web/Components/Pages/GenericListPage.razor:362:            await JS.InvokeVoidAsync("fmInfinite.observe", _sentinel, _selfRef, null);
origin/staging:FinanceManager.Web/Components/Pages/GenericListPage.razor:377:        if (Provider.CanLoadMore) { await JS.InvokeVoidAsync("fmInfinite.refresh"); }
origin/staging:FinanceManager.Web/Components/Pages/Login.razor:76:            var result = await JS.InvokeAsync<AuthJsResult>("fmAuthLogin", username, password);
origin/staging:FinanceManager.Web/Controllers/AuthController.cs:153:    /// Blazor circuit) are redirected to the login page; fetch callers (<c>fmAuthLogout</c>) keep receiving 200
origin/staging:FinanceManager.Web/Infrastructure/Auth/AuthJsResult.cs:5:/// (<c>fmAuthLogin</c>, <c>fmAuthChangePassword</c>) used by the login and change-password pages.
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:48:            await JS.InvokeVoidAsync("financeManager.quickEdit.applyValues", new[]
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:82:        var stillInRow = await JS.InvokeAsync<bool>("financeManager.quickEdit.isFocusInsideRow", $"qe_row_{id}");
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:118:                await JS.InvokeVoidAsync("financeManager.quickEdit.focusById", elId);
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:220:            await JS.InvokeVoidAsync("financeManager.quickEdit.applyValues", values);
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:225:            await JS.InvokeVoidAsync("financeManager.quickEdit.applyValues", new[]
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:274:            await JS.InvokeVoidAsync("financeManager.quickEdit.focusById", targetElementId);
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:312:            _ = JS.InvokeVoidAsync("financeManager.quickEdit.focusById", $"qe_booking_{focusId}");
origin/staging:FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor:542:                    await JS.InvokeVoidAsync("financeManager.quickEdit.focusById", $"qe_booking_{focusId}");
origin/staging:FinanceManager.Web/wwwroot/auth.js:1:window.fmAuthLogin = async (username, password) => {
origin/staging:FinanceManager.Web/wwwroot/auth.js:31:window.fmAuthChangePassword = async (currentPassword, newPassword) => {
origin/staging:FinanceManager.Web/wwwroot/auth.js:68:window.fmAuthLogout = async () => {
origin/staging:FinanceManager.Web/wwwroot/auth.js:80:window.fmAuthIsAuthenticated = async () => {
origin/staging:FinanceManager.Web/wwwroot/css/app.ListDetail.css:7:   QuickEdit-Tabelle (Shared/QuickEdit/QuickEditTable.razor)
origin/staging:FinanceManager.Web/wwwroot/css/app.css:1043:   than app.StatementDraftDetail.css. Other .fm-table.wide tables (QuickEditTable,
origin/staging:FinanceManager.Web/wwwroot/scroll.js:1:window.fmScroll = {
origin/staging:FinanceManager.Web/wwwroot/scroll.js:12:window.fmInfinite = (function () {
origin/staging:scripts/screenshots/lib/app-harness.js:165:  await page.waitForFunction(() => typeof window.fmAuthLogin === 'function', null, { timeout: 30000 });
origin/staging:scripts/screenshots/lib/app-harness.js:167:    window.__fmAuthLoginCalls = 0;
origin/staging:scripts/screenshots/lib/app-harness.js:168:    if (!window.__fmAuthLoginOriginal) {
origin/staging:scripts/screenshots/lib/app-harness.js:169:      window.__fmAuthLoginOriginal = window.fmAuthLogin;
origin/staging:scripts/screenshots/lib/app-harness.js:171:    window.fmAuthLogin = async (...args) => {
origin/staging:scripts/screenshots/lib/app-harness.js:172:      window.__fmAuthLoginCalls += 1;
origin/staging:scripts/screenshots/lib/app-harness.js:173:      return await window.__fmAuthLoginOriginal(...args);
origin/staging:scripts/screenshots/lib/app-harness.js:191:      await page.waitForFunction(() => window.__fmAuthLoginCalls > 0, null, { timeout: 8000 });
origin/staging:scripts/screenshots/mcp-granular-shots.js:96:    await page.waitForFunction(() => typeof window.fmAuthLogin === 'function', null, { timeout: 15000 });
```

## Anhang B – vollständige historische Belegdateien mit Pfad-/Typreferenzen

HEAD-Suche nach QuickEditTable, Shared/QuickEdit bzw. Shared.QuickEdit, auth.js und scroll.js: 161 Dateien unter Docs/features, Docs/projects und Docs/design/inventory/html. Diese eingefrorenen Belege werden nicht umgeschrieben. Die HTML-Belege enthalten auch alte script-src-/ImportMap-/Integritätspfade; kein produktiver Ladeort. Coverage-XML enthält alte generierte Namespaces. Aktuelle Hilfe und Produktkommentare sind oben separat bewertet.

```text
HEAD:Docs/design/inventory/html/desktop/card-account.html
HEAD:Docs/design/inventory/html/desktop/card-budget-category.html
HEAD:Docs/design/inventory/html/desktop/card-budget-purpose.html
HEAD:Docs/design/inventory/html/desktop/card-budget-rule.html
HEAD:Docs/design/inventory/html/desktop/card-contact-category.html
HEAD:Docs/design/inventory/html/desktop/card-contact.html
HEAD:Docs/design/inventory/html/desktop/card-mcp-access-new.html
HEAD:Docs/design/inventory/html/desktop/card-mcp-access.html
HEAD:Docs/design/inventory/html/desktop/card-mcp-approvals.html
HEAD:Docs/design/inventory/html/desktop/card-mcp-audit.html
HEAD:Docs/design/inventory/html/desktop/card-mcp-security.html
HEAD:Docs/design/inventory/html/desktop/card-posting.html
HEAD:Docs/design/inventory/html/desktop/card-savings-plan-category.html
HEAD:Docs/design/inventory/html/desktop/card-savings-plan.html
HEAD:Docs/design/inventory/html/desktop/card-security-category.html
HEAD:Docs/design/inventory/html/desktop/card-security.html
HEAD:Docs/design/inventory/html/desktop/card-setup.html
HEAD:Docs/design/inventory/html/desktop/card-statement-draft-entry.html
HEAD:Docs/design/inventory/html/desktop/card-statement-draft.html
HEAD:Docs/design/inventory/html/desktop/card-user.html
HEAD:Docs/design/inventory/html/desktop/change-password.html
HEAD:Docs/design/inventory/html/desktop/error.html
HEAD:Docs/design/inventory/html/desktop/home.html
HEAD:Docs/design/inventory/html/desktop/legal.html
HEAD:Docs/design/inventory/html/desktop/list-accounts.html
HEAD:Docs/design/inventory/html/desktop/list-budget-categories.html
HEAD:Docs/design/inventory/html/desktop/list-budget-purposes.html
HEAD:Docs/design/inventory/html/desktop/list-budget.html
HEAD:Docs/design/inventory/html/desktop/list-contacts-categories.html
HEAD:Docs/design/inventory/html/desktop/list-contacts.html
HEAD:Docs/design/inventory/html/desktop/list-mcp-accesses.html
HEAD:Docs/design/inventory/html/desktop/list-postings-account.html
HEAD:Docs/design/inventory/html/desktop/list-postings-contact.html
HEAD:Docs/design/inventory/html/desktop/list-postings-savings-plan.html
HEAD:Docs/design/inventory/html/desktop/list-postings-security.html
HEAD:Docs/design/inventory/html/desktop/list-savings-plans-categories.html
HEAD:Docs/design/inventory/html/desktop/list-savings-plans.html
HEAD:Docs/design/inventory/html/desktop/list-securities-categories.html
HEAD:Docs/design/inventory/html/desktop/list-securities-prices.html
HEAD:Docs/design/inventory/html/desktop/list-securities.html
HEAD:Docs/design/inventory/html/desktop/list-statement-drafts.html
HEAD:Docs/design/inventory/html/desktop/list-users.html
HEAD:Docs/design/inventory/html/desktop/login.html
HEAD:Docs/design/inventory/html/desktop/overlay-budget-settings.html
HEAD:Docs/design/inventory/html/desktop/overlay-confirm-dialog.html
HEAD:Docs/design/inventory/html/desktop/overlay-dashboard-filters.html
HEAD:Docs/design/inventory/html/desktop/overlay-home-mass-import.html
HEAD:Docs/design/inventory/html/desktop/overlay-mcp-access-wizard.html
HEAD:Docs/design/inventory/html/desktop/portfolio-analysis-report.html
HEAD:Docs/design/inventory/html/desktop/register.html
HEAD:Docs/design/inventory/html/desktop/reports-budget.html
HEAD:Docs/design/inventory/html/desktop/reports-dashboard.html
HEAD:Docs/design/inventory/html/desktop/reports.html
HEAD:Docs/design/inventory/html/desktop/security-performance-benchmark.html
HEAD:Docs/design/inventory/html/desktop/security-performance-cashflows.html
HEAD:Docs/design/inventory/html/desktop/security-performance-metrics.html
HEAD:Docs/design/inventory/html/desktop/security-performance-overview.html
HEAD:Docs/design/inventory/html/desktop/security-performance-timeseries.html
HEAD:Docs/design/inventory/html/desktop/security-performance.html
HEAD:Docs/design/inventory/html/desktop/setup-section-01-profil.html
HEAD:Docs/design/inventory/html/desktop/setup-section-02-benachrichtigungen.html
HEAD:Docs/design/inventory/html/desktop/setup-section-03-kontoauszuege.html
HEAD:Docs/design/inventory/html/desktop/setup-section-04-anhaenge.html
HEAD:Docs/design/inventory/html/desktop/setup-section-05-sicherung.html
HEAD:Docs/design/inventory/html/desktop/setup-section-06-sicherheit.html
HEAD:Docs/design/inventory/html/desktop/setup-section-07-security-txt.html
HEAD:Docs/design/inventory/html/desktop/setup-section-08-well-known.html
HEAD:Docs/design/inventory/html/desktop/setup-section-09-renditeanalyse.html
HEAD:Docs/design/inventory/html/mobile/card-account.html
HEAD:Docs/design/inventory/html/mobile/card-budget-category.html
HEAD:Docs/design/inventory/html/mobile/card-budget-purpose.html
HEAD:Docs/design/inventory/html/mobile/card-budget-rule.html
HEAD:Docs/design/inventory/html/mobile/card-contact-category.html
HEAD:Docs/design/inventory/html/mobile/card-contact.html
HEAD:Docs/design/inventory/html/mobile/card-mcp-access-new.html
HEAD:Docs/design/inventory/html/mobile/card-mcp-access.html
HEAD:Docs/design/inventory/html/mobile/card-mcp-approvals.html
HEAD:Docs/design/inventory/html/mobile/card-mcp-audit.html
HEAD:Docs/design/inventory/html/mobile/card-mcp-security.html
HEAD:Docs/design/inventory/html/mobile/card-posting.html
HEAD:Docs/design/inventory/html/mobile/card-savings-plan-category.html
HEAD:Docs/design/inventory/html/mobile/card-savings-plan.html
HEAD:Docs/design/inventory/html/mobile/card-security-category.html
HEAD:Docs/design/inventory/html/mobile/card-security.html
HEAD:Docs/design/inventory/html/mobile/card-setup.html
HEAD:Docs/design/inventory/html/mobile/card-statement-draft-entry.html
HEAD:Docs/design/inventory/html/mobile/card-statement-draft.html
HEAD:Docs/design/inventory/html/mobile/card-user.html
HEAD:Docs/design/inventory/html/mobile/change-password.html
HEAD:Docs/design/inventory/html/mobile/error.html
HEAD:Docs/design/inventory/html/mobile/home.html
HEAD:Docs/design/inventory/html/mobile/legal.html
HEAD:Docs/design/inventory/html/mobile/list-accounts.html
HEAD:Docs/design/inventory/html/mobile/list-budget-categories.html
HEAD:Docs/design/inventory/html/mobile/list-budget-purposes.html
HEAD:Docs/design/inventory/html/mobile/list-budget.html
HEAD:Docs/design/inventory/html/mobile/list-contacts-categories.html
HEAD:Docs/design/inventory/html/mobile/list-contacts.html
HEAD:Docs/design/inventory/html/mobile/list-mcp-accesses.html
HEAD:Docs/design/inventory/html/mobile/list-postings-account.html
HEAD:Docs/design/inventory/html/mobile/list-postings-contact.html
HEAD:Docs/design/inventory/html/mobile/list-postings-savings-plan.html
HEAD:Docs/design/inventory/html/mobile/list-postings-security.html
HEAD:Docs/design/inventory/html/mobile/list-savings-plans-categories.html
HEAD:Docs/design/inventory/html/mobile/list-savings-plans.html
HEAD:Docs/design/inventory/html/mobile/list-securities-categories.html
HEAD:Docs/design/inventory/html/mobile/list-securities-prices.html
HEAD:Docs/design/inventory/html/mobile/list-securities.html
HEAD:Docs/design/inventory/html/mobile/list-statement-drafts.html
HEAD:Docs/design/inventory/html/mobile/list-users.html
HEAD:Docs/design/inventory/html/mobile/login.html
HEAD:Docs/design/inventory/html/mobile/overlay-budget-settings.html
HEAD:Docs/design/inventory/html/mobile/overlay-confirm-dialog.html
HEAD:Docs/design/inventory/html/mobile/overlay-dashboard-filters.html
HEAD:Docs/design/inventory/html/mobile/overlay-home-mass-import.html
HEAD:Docs/design/inventory/html/mobile/overlay-mcp-access-wizard.html
HEAD:Docs/design/inventory/html/mobile/portfolio-analysis-report.html
HEAD:Docs/design/inventory/html/mobile/register.html
HEAD:Docs/design/inventory/html/mobile/reports-budget.html
HEAD:Docs/design/inventory/html/mobile/reports-dashboard.html
HEAD:Docs/design/inventory/html/mobile/reports.html
HEAD:Docs/design/inventory/html/mobile/security-performance-benchmark.html
HEAD:Docs/design/inventory/html/mobile/security-performance-cashflows.html
HEAD:Docs/design/inventory/html/mobile/security-performance-metrics.html
HEAD:Docs/design/inventory/html/mobile/security-performance-overview.html
HEAD:Docs/design/inventory/html/mobile/security-performance-timeseries.html
HEAD:Docs/design/inventory/html/mobile/security-performance.html
HEAD:Docs/design/inventory/html/mobile/setup-section-01-profil.html
HEAD:Docs/design/inventory/html/mobile/setup-section-02-benachrichtigungen.html
HEAD:Docs/design/inventory/html/mobile/setup-section-03-kontoauszuege.html
HEAD:Docs/design/inventory/html/mobile/setup-section-04-anhaenge.html
HEAD:Docs/design/inventory/html/mobile/setup-section-05-sicherung.html
HEAD:Docs/design/inventory/html/mobile/setup-section-06-sicherheit.html
HEAD:Docs/design/inventory/html/mobile/setup-section-07-security-txt.html
HEAD:Docs/design/inventory/html/mobile/setup-section-08-well-known.html
HEAD:Docs/design/inventory/html/mobile/setup-section-09-renditeanalyse.html
HEAD:Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/styles.md
HEAD:Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/views.md
HEAD:Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/inventory.md
HEAD:Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/plan.md
HEAD:Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/review-code.md
HEAD:Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results/unit-coverage.cobertura.xml
HEAD:Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results.md
HEAD:Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/integration/b71ed205-bde2-4862-8d50-286ebf722016.cobertura.xml
HEAD:Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/unit/f20db443-5111-4a05-a7d0-417e8f35fe40.cobertura.xml
HEAD:Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/inventory.md
HEAD:Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/plan-check.md
HEAD:Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/plan.md
HEAD:Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/review-code.md
HEAD:Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/review.md
HEAD:Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri-tasks.md
HEAD:Docs/features/task/issue-658-ea71307f49c24bef8015ad1da28194ac-security-rate-limiting-auf-den-tasks.md
HEAD:Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/implementation-notes-p0-p1.md
HEAD:Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/cluster.md
HEAD:Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/csp-und-nonce.md
HEAD:Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/guard-und-baseline.md
HEAD:Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/inline-artefakte.md
HEAD:Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/plan.md
HEAD:Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/acceptance-schritt-3.md
HEAD:Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory.md
HEAD:Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/hilfe-layout.md
```

Reproduzierbar mit git grep -n/-l -E und den angegebenen Mustern/Pfadbereichen. rg ohne --no-ignore lieferte in dieser Umgebung für mehrere Verzeichnisse keine Treffer; deshalb wurden die abschließenden Listen über den versionierten Git-Bestand erstellt.


## Historical search-output preservation (#713)

The frozen `HEAD:` search excerpts above are historical evidence, not current-tree navigation. Their original targets are preserved at commit `53dc9ab293a05850d6d91ad165e54b3280c59045`; [the complete preservation manifest](documentation-metadata-cleanup-results.md#complete-402-file-preservation-manifest) provides immutable file links. Retrieve a quoted target with `git show 53dc9ab293a05850d6d91ad165e54b3280c59045:<path-after-HEAD:>`. This binding identifies a retrievable preservation snapshot; it does not change the proposal's originally reported working HEAD.

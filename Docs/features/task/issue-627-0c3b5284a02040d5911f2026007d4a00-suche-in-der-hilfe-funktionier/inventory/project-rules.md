# Detail: Relevante Projektregeln für die Bearbeitung

## Relative interne Pfade (AGENT.md + Guard-Test)

- Interne Ziele **immer relativ** (`href="help"`, `src="help/js/help-search.js"`, `fetch("api/…")`), Auflösung über dynamisches `<base href>` aus `Request.PathBase` (`App.razor:7`). Keine root-absoluten `href`/`src`/`NavigateTo`/`fetch`/`location`/`url(/…)`.
- Guard: `FinanceManager.Tests/Web/RazorRootAbsolutePathTests.cs` — scannt `.razor`, `.cs`, `wwwroot/*.js`, `wwwroot/*.css` und schlägt bei Verstößen fehl. Die Fehlerklasse trat bereits zweimal auf (AGENT.md).
- Bestandszustand erfüllt die Regel: `<script src="help/js/help-search.js">`, `fetch('api/help/search-index/…')`, `href="help/view/…"`, `action="api/auth/logout"`, Skip-Link `href="help#helpSearch"` — alles relativ.
- `help-search.js`-Trefferkarten `href="help/view/{id}"` (Z. 109) sind relativ → ok.

## resx für neue/geänderte UI-Texte

- AGENT.md: neue UI-Texte immer in `Resources/*.resx` de + en — keine hartkodierten Strings. `requirement.md` Z. 66 wiederholt das explizit.
- Bestandsausnahme: Hilfe-Seiten + `help-search.js` nutzen inline `lang == "en" ? … : …` (vor der resx-Regel entstanden; `HelpLayout` nutzt `Localizer["Help_SkipToSearch"]`). Bei neuen Texten (Ladeindikator-`aria-label`, ggf. Fehlertexte) resx-Regel anwenden; Übergabe an JS ggf. über `data-*`-Attribute/`aria-*` aus dem Razor-Markup.
- resx-Dateien: `Pages.resx` (neutral/en-Basis), `Pages.de.resx`, `Pages.en.resx` — Keys in allen drei pflegen (`PagesStringLocalizer`).

## Render-Mode-Ausnahme und CSP

- Hilfe-Seiten bleiben statisches SSR **ohne** `@rendermode` (begründete Ausnahme, in den Dateien kommentiert, Issue #628; gepinnt durch `HelpSecurityMiddlewareTests.HelpUi_RendersWithoutInlineScriptsUnderRestrictiveCsp` — kein `blazor.web.js`, kein Importmap, keine Inline-`<script>`).
- CSP `script-src 'self'` auf allen `/help*`/`/api/help*` Routen (`HelpSecurityPolicy.cs:11`) → **keine Inline-Skripte, kein `unsafe-inline`, keine `style=""`-Attribute** (Inline-Styles werden ebenfalls geblockt — bei neuem Markup Klassen in `help-page.css` verwenden).
- `help-search.js` muss daher eine externe Datei unter `wwwroot/help/js/` bleiben (oder ein anderes vertrauenswürdiges externes Asset — neue Dateien gehören ins Manifest via `IsSourceStaticHelpAsset`-Allowlist `.css`/`.js`/`.html`).

## Weitere Regeln mit Berührungspunkt

- Integritätsmanifest: neue/veränderte Dateien unter `wwwroot/help/**` landen automatisch im Manifest (Generator enumeriert `.css`/`.js`/`.html`); ein veränderter `help-search.js`-Inhalt ist vom Manifest abgedeckt (Build regeneriert Hash). Manifest-Blindspot: `.sha256` wird **nicht** selbst signiert — egal für den Fix.
- Backup-/Owner-Regeln: nicht betroffen (keine neuen persistierten Felder, kein benutzereigener Datensatz).
- `EnumCoverageTests`: nicht betroffen.
- Ribbon-Gruppierung: nicht betroffen (statische Hilfe hat kein Ribbon).
- Sprache für Code/Kommentare/Commits: Englisch; UI-Texte lokalisiert (copilot-instructions §1).
- Commit-Message beim Abschluss: Closing-Keyword `Fixes #627`/`Closes #627` (globale Regel; Issue-Nummer aus `issue.md` bestätigt).
- PR-Zielbranch: `staging` (Aufgabenhinweis); Issue schließt erst bei Promotion nach main — gewünscht.
- Test-Konventionen: `{Klasse}Tests_{Thema}`-Split; E2E in `FinanceManager.Tests.E2E/Tests/Help/`; Integration in `FinanceManager.Tests.Integration/`.

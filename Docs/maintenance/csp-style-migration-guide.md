# Entwickleranleitung: Styling ohne Inline-Styles (Issue #672)

**Status:** Gerüst, eingeführt mit Paket 1 der `style-src`-Migration; wird mit den Migrationspaketen 2–11 vervollständigt.
**Verbindlicher Plan:** [Historischer Migrationsplan](https://github.com/martin-stromberg/FinanceManager/blob/53dc9ab293a05850d6d91ad165e54b3280c59045/Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/plan.md)

Die normale interaktive Blazor-Surface wird auf `style-src 'self'` ohne `'unsafe-inline'` umgestellt. Produktives serverseitig gerendertes Markup darf keine `style`-Attribute und keine `<style>`-Elemente mehr enthalten. Diese Anleitung beschreibt die vier verbindlichen Migrationswege und die Schutzmechanismen.

## Die vier Migrationswege

### 1. Statische Werte → Feature-CSS

Feste Ausrichtungen, Breiten, Abstände, Borders und Farben gehören in die featurenahe Datei `wwwroot/css/app.<Feature>.css` (Dark-Theme-Gegenstück `theme.Dark.<Feature>.css`). Benennung: kebab-case mit Featurepräfix (z. B. `.mcp-audit-table`); semantische Namen, keine mechanische Spiegelung früherer Inline-Strings (`.style-1` ist verboten). Echte Wiederholungen über Featuregrenzen hinweg dürfen als Shared Utility mit `fm-`-Präfix in `app.css` (z. B. `.fm-muted`, `.fm-offscreen`).

### 2. Diskrete Zustände → Zustands-/Modifierklassen

Endliche Zustandsmengen (aktiv/inaktiv, positiv/negativ/neutral, Wizard-Schritte, Badges, Skeleton-Delays) werden über Modifier- bzw. `is-*`-Klassen abgebildet, die serverseitig per bedingtem Klassenattribut gesetzt werden. Endliche Farbpaletten nutzen `.fm-chart-color-N` / `.fm-chart-bg-N` (Obergrenze: 8, per Unit-Test abgesichert).

### 3. SVG → Präsentationsattribute

SVG-native Geometrie und Farben (`width`, `height`, `x`, `y`, `d`, `fill`, `stroke`, `stroke-dasharray`, `transform` als SVG-Attribut) werden als Präsentationsattribute gerendert — niemals per `style`. Präsentationsattribute sind CSP-konform, benötigen kein JavaScript und wirken bereits im Prerender. Pie-/Donut-Darstellungen werden als SVG-Segmente umgesetzt, nicht als dynamische Gradient-CSS-Strings.

### 4. Kontinuierliche Werte → whitelisted `data-fm-*` + zentrale Bridge

Kontinuierliche numerische Werte (Prozentbreiten, Markerpositionen, Fortschritt) werden über registrierte `data-fm-*`-Attribute transportiert und ausschließlich von der zentralen Bridge `wwwroot/js/fm-css-vars.js` als validierte `--fm-*` Custom Properties gesetzt:

- Komponenten rufen nach jedem relevanten Render `IFmCssVarsInterop.ApplyAsync(root)` in `OnAfterRenderAsync` auf — `firstRender` allein reicht nicht, weil spätere Datenaktualisierungen erneute Renders betreffen. Der Aufruf ist idempotent.
- Die Bridge validiert streng: numerische Werte als invariant-culture Dezimalzahlen mit Range-Clamping, `NaN`/`Infinity`/nicht-numerische Werte werden verworfen; Farben nur als `#rrggbb`/`#rrggbbaa` oder explizit registrierte Tokens (`chart-1`…`chart-8`, `chart-muted`); `url()`, `expression()`, `rgb()`, `hsl()` und beliebige CSS-Funktionen werden nie akzeptiert.
- Entfernte oder invalide Attribute räumt die Bridge selbstständig auf (keine stale Custom Properties nach Blazor-Diffing).
- Neue `data-fm-*`-Attribute erfordern einen Registry-Eintrag, Unit-Tests und eine knappe Begründung; ein statischer Test (`FmWidthTokensAndPaletteTests.DataFmAttributes_AreAllRegistered`) verhindert unregistrierte Attribute.
- Die Wirkung entsteht nur dort, wo externe CSS die Custom Property explizit konsumiert. Prerender-Defaults sind neutral (meist 0) und werden je Komponente in der Abweichungsliste dokumentiert.

## Verboten — ohne Ausnahme

- serverseitige `style`-Attribute in Razor-/HTML-/SVG-Templates, `(MarkupString)`-Vorlagen und RenderFragments;
- `builder.AddAttribute(..., "style", ...)` im RenderTreeBuilder;
- serverseitig gerenderte `<style>`-Elemente;
- `cssText`, `setAttribute('style')`, dynamisch erzeugte `<style>`-Elemente, `insertRule`/`addRule`;
- direkte `element.style.*`-Schreibzugriffe in produktivem JavaScript — die einzigen erlaubten Stellen sind die hash-registrierte LoadingBar-Farbsetzung und die Bridge-interne Zeile in `fm-css-vars.js` (JS-Guard mit Positive-/Negative-Controls). Die LoadingBar-Farbsetzung ist ein explizit begrenzter Sonderfall und kein Freibrief für direkte CSSOM-Nutzung.

## Schutzmechanismen

- `CspInlineArtifactGuardTests` (statischer Quelltest über `.razor`/`.cs` plus produktivem `wwwroot/js/**/*.js`),
- Ratchet-Baselines `csp-inline-style-baseline.json` und `csp-inline-js-baseline.json` (nur sinkend),
- `RazorRootAbsolutePathTests` (keine root-absoluten internen Pfade),
- Browser-/Live-DOM-Assertions gemäß Plan Abschnitt 2.3 (werden mit Paket 9 ergänzt).

## Reconnect-Modal

*(Platzhalter — wird mit Paket 10 ausgefüllt: das `components-reconnect-modal`-Element darf niemals entfernt oder umbenannt werden; ohne es fällt das Framework auf die CSP-inkompatible `DefaultReconnectDisplay` zurück. Änderungen an der Reconnect-UI erfolgen ausschließlich über `app.ReconnectModal.css` und `fm-reconnect-modal.js`.)*

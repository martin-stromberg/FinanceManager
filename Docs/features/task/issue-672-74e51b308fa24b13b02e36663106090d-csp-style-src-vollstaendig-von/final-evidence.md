# Finaler Test- und Evidenznachweis — Issue #672

Stand: 2026-12-08, finaler Arbeitsbaum nach den Review-Fixes und den beiden visuellen CSS-Korrekturen.

## Automatisierte Tests

| Nachweis | Ergebnis |
|---|---|
| Vollständige Unit-/Komponententests `FinanceManager.Tests` | 3290/3290 bestanden |
| Vollständige Integrationstests `FinanceManager.Tests.Integration` | 225/225 bestanden |
| Finaler gezielter Guard-/Header-/Reconnect-/LoadingBar-Lauf | 34/34 bestanden |
| `node --test scripts/fm-reconnect-modal.test.mjs` | 15/15 bestanden |
| `node --test scripts/fm-copy-text.test.mjs` | 4/4 bestanden |
| CSP-/LoadingBar-/Reconnect-E2E-Matrix (Chromium/Edge, Firefox, WebKit) | 23 Tests im Gesamtlauf bestanden; der zunächst einzige Fehlschlag war ein zu enges Test-Regex im Negativtest, nach dessen Korrektur `InjectedInlineStyleAttribute_IsBlocked` 1/1 bestanden hat. Damit ist jeder Test der Matrix mindestens einmal auf dem finalen Produktivcode grün. |

Die E2E-Matrix deckt mindestens ab: Login/Logout und interne Navigation, Startseite/KPIs, Listen-/Detailnavigation, Quick-Edit, Ribbon-Aktionen, Attachment-Upload/-Download, Setup/Backup, ING-CSV-Import, Statement-Draft-CSV-Export, Budget-Report/Chart sowie LoadingBar und Reconnect-Modal. Die Negativtests belegen, dass nonce-lose Inline-Scripts und injizierte Inline-Style-Attribute blockiert werden.

## Visuelle Same-Engine-Regression

Die finale Vergleichsmessung liegt als `visual-comparison-final.md` im Feature-Verzeichnis; die Rohdaten liegen lokal unter `evidence/post-final-v3/`.

- 19 Routen/Viewport-Zustände pro Engine in Chromium/Edge, Firefox und WebKit erfasst.
- Sämtliche gemessenen Geometrien sind identisch (`Max geom. delta = 0px`); es gibt keine Positions-, Größen- oder Layoutverschiebungen.
- Es verbleiben keine unklassifizierten oder unerklärten Pixeldifferenzen.
- Die zuvor reale mobile Filterregression wurde durch die Korrektur der mobilen `.month-row`-/`.row.inline`-Spezifität behoben.
- Die zuvor reale Tabellenregression in Attachments/Quick-Edit wurde durch die scopeschärferen rechtsbündigen Tabellenselektoren behoben; `card-account-attachments-overlay-desktop` ist in allen drei Engines pixelidentisch.
- Verbleibende farbige Pixeldifferenzen sind einzeln dokumentierte Capture-Rauschen oder dokumentierte Abweichungsklassen: unabhängig seedbedingte Sortierung gleicher 0,00-Gruppen, seedbedingte MCP-Zeitstempel, einmaliger Firefox-Hoverzustand, wenige Anti-Aliasing-Pixel und die laufende LoadingBar-Animation.
- Im Anwendungsprotokoll der finalen Captures treten keine Konsolenfehler und keine CSP-Verletzungen auf. Die WebKit-Meldungen entstehen reproduzierbar durch Playwright `page.screenshot()` selbst und sind im Vergleichsbericht explizit als Capture-Tool-Artefakt klassifiziert.

## Manuelle Sichtprüfung

Die finalen Screenshots wurden stichprobenartig einzeln sichtgeprüft, darunter:

- `chromium/home-desktop.png`
- `chromium/reports-dashboard-edit-desktop.png`
- `chromium/card-account-attachments-overlay-desktop.png`
- `chromium/reports-dashboard-edit-mobile.png`
- `firefox/reports-dashboard-edit-mobile.png`
- `firefox/card-setup-desktop.png`
- `firefox/loading-bar-mobile.png`
- `webkit/reports-dashboard-edit-mobile.png`
- `webkit/home-mobile.png`
- `webkit/loading-bar-mobile.png`

Befund der Sichtprüfung: keine bedienblockierenden Overlays, keine leeren Charts oder Gauges, keine abgeschnittenen mobilen Filtereingaben, keine unbeabsichtigten Tabellenverschiebungen und keine sichtbaren CSP-Leerzustände. Die WebKit-Mobile-Darstellung entspricht der Baseline einschließlich des dort bereits bestehenden schmalen Inhaltlayout-Verhaltens.

## Finale Rumpfprüfungen

- `SecurityHeadersPolicy` lautet final: `style-src 'self'` ohne `style-src-attr`, ohne `'unsafe-hashes'` und ohne Inline-Ausnahme.
- `csp-inline-style-baseline.json` ist eine dokumentierte Null-Baseline (`files: {}`).
- `git diff --check` meldet keine Whitespace-/Patchfehler.
- Lizenzprüfung: siehe `license-check.md`; keine neuen Laufzeit- oder Build-Dependencies im Branch-Diff.

# Abschlussnotizen — Issue #672

## Umsetzungsergebnis

- `style-src 'unsafe-inline'` wurde vollständig entfernt; die finale Policy lautet `style-src 'self'`.
- Produktive Razor-/RenderTree-/Markup-Styles wurden auf externe Klassen, Zustandsklassen oder die validierende CSSOM-Brücke umgestellt.
- Die Ratchet-Baseline steht bei null; neue produktive Inline-Style-Artefakte werden statisch blockiert.
- Die LoadingBar wurde lokal CSP-kompatibel neu implementiert; Konfiguration und Animation laufen über externes CSS bzw. die hashgenau registrierte Farbpaletten-CSSOM-Zeile.
- Die Reconnect-UI nutzt den benutzerdefinierten Blazor-Pfad, wodurch kein frameworkerzeugter Shadow-DOM-Styleblock entsteht. Die UI wurde zusätzlich barriereärmer umgesetzt: kein Countdown-Screenreader-Spam, Fokus nur in blockierenden Zuständen, Fokuswiederherstellung, Inert-Schale, Reduced-Motion und lokalisierter Ladezustand.

## Review-Iteration und Korrekturen

Die erste Review-Runde fand keine verbleibende Inline-Ausführungslücke, aber mehrere Qualitäts- und Evidenzbefunde. Alle behandlungsbedürftigen Punkte wurden geschlossen:

- Race-Schutz und Serialisierung manueller Retry/Resume/Reload-Aktionen.
- Neuverdrahtung eines durch Enhanced Navigation ersetzten Modals über MutationObserver statt reinem Window-Guard.
- korrekte Priorität gleichzeitig vorhandener Framework-Zustandsklassen (`retrying` vor `show`).
- server- und clientseitige Validierung der LoadingBar-Farbpalette.
- Reconnect-Usability-Befunde B1 bis B7 einschließlich CSS-Fallback für den Failed-Zustand.
- reale visuelle Regressionen in der mobilen Filterzeile und in rechtsbündigen Tabellenzellen.
- Negativtest-Auswertung für die tatsächliche Chromium-Fehlermeldung bei Inline-Styles.
- Klassifikation des WebKit-Screenshot-Artefakts als Playwright-Capture-Problem, nicht als Anwendungsverletzung.

## Bewusste Restentscheidungen

- Vier `style`-Treffer in `BudgetReportExportService.cs` sind OpenXML-Spreadsheet-Artefakte und keine Browser-Styles. Sie bleiben hashgenau registriert.
- `wwwroot/icons/sprite.svg` behält sein Root-`style="display:none"` als SVG-Dokumentattribut. Es wird nicht als HTML-Inline-Style in der Blazor-Surface ausgeführt und erzeugte in allen Captures und E2E-Läufen keine CSP-Verletzung. Neue HTML-/Razor-Inline-Styles bleiben dennoch blockiert.
- Die visuellen Rohdaten sind wegen ihrer Größe nicht als Repository-Binärartefakte gedacht. Der vollständige textuelle Vergleichsbericht ist committet (`visual-comparison-final.md`); repräsentative Screenshots werden dem SCM-Abschluss als Anhänge beigegeben.

## Abschlussnachweise

Siehe `final-evidence.md` für Testmatrix, Browsermatrix, visuelle Regression und Sichtprüfung.

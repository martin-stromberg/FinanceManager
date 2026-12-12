# Bestandsaufnahme: `style-src 'unsafe-inline'` vollständig entfernen (Issue #672)

## Status und Abgrenzung

- Branch: `task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von`
- Untersuchter Commit: `9bd4a1f805c889416bc9f700ceac7c9fbf463c61` (`v1.37.0-rc.5`, zugleich `origin/staging`)
- Vergleichsbasis: `origin/staging`; Branch und Basis sind auf denselben Commit gesetzt, `git merge-base HEAD origin/staging` ergibt `9bd4a1f805c889416bc9f700ceac7c9fbf463c61`.
- Issue #653 ist gemergt: Merge-Commit `abe481e8` ist Vorfahre des untersuchten Commits. Die Vorbedingung aus der Anforderung ist damit erfüllt.
- Produktcode wurde nicht geändert. Diese Bestandsaufnahme besteht ausschließlich aus Lifecycle-Artefakten unter diesem Feature-Verzeichnis.
- Diese Inventur ist eine Faktensammlung, keine Implementierungsbewertung und keine Migrationsfreigabe.

## Detaildokumente

1. [CSP-Stand und Ergebnis aus Issue #653](inventory/csp-und-nonce.md)
2. [Guard- und Ratchet-Infrastruktur mit reproduzierbarer Zählweise](inventory/guard-und-baseline.md)
3. [Inventur der Inline-Style-Arten und dynamischen Werte](inventory/inline-artefakte.md)
4. [Cluster nach Komponenten und Ursache](inventory/cluster.md)
5. [LoadingBar: Paket, Renderverhalten, Konfiguration, Tests, Austauschpunkte](inventory/loadingbar.md)
6. [CSS-Infrastruktur und Organisationsmuster](inventory/css-infrastruktur.md)
7. [E2E-/Browsermatrix- und Screenshot-Infrastruktur](inventory/e2e-und-browsermatrix.md)
8. [Repoweite Querschnittsliste von Inline-/Style-Mustern](inventory/repoweite-funde.md)
9. [Build-, Test- und Paketabhängigkeiten](inventory/build-test-abhaengigkeiten.md)

## Zentrale Zahlen des aktuellen Stands

| Messgröße | Aktueller Wert | Bedeutung |
|---|---:|---|
| Dateien in `csp-inline-style-baseline.json` | 67 | vom Ratchet erfasste Dateien |
| Summe der Ratchet-Baseline | 838 | rohe Regex-Treffer: 830 `style\s*=` plus 8 RenderTree-Styles |
| Aktuell neu gezählte Ratchet-Werte | 838 in 67 Dateien | zeichengenau identisch mit der eingecheckten Baseline |
| Klar erkennbare Nicht-HTML-Fehltreffer in der rohen Baseline | 5 | 1 Kommentar in `MainLayout.razor`, 4 OpenXML-/Excel-Style-Begriffe in `BudgetReportExportService.cs` |
| Semantisch korrigierte `style=`-Kandidaten | 825 in 66 Dateien | 838 − 8 RenderTree − 5 Fehltreffer; enthält weiterhin Einzelfall-Unsicherheiten |
| Zusätzliche RenderTree-`style`-Attribute | 8 | alle in `Components/Pages/GenericCardPage.razor` |
| Inline-style-erzeugende serverseitige Kandidaten inkl. RenderTree | 833 | 825 `style=` + 8 RenderTree |
| Quelltextlich statische `style=`-Kandidaten | 748 | feste Literale ohne erkennbaren Razor-Ausdruck |
| `style=`-Kandidaten mit Razor-/String-Ausdruck | 77 | nicht alle sind semantisch kontinuierlich dynamisch |
| Davon kontinuierlich dynamisch | 38 | Prozentwerte, Pixelhöhen, Positionen, freie Farben/Gradienten |
| Davon diskret dynamisch | 30 | boolesche/enumartige Zustände oder endliche Paletten |
| Davon schein-dynamische Konstanten | 5 | `@MenuItemStyle`/`FileOverlayInputStyle`, faktisch Konstanten |
| Davon nicht eindeutig/config-getrieben | 4 | frei konfigurierbare Breiten in Listen/Overlays |
| `<style>`-Elemente in eigenen Razor-Dateien | 0 | der produktive `<style>`-Block kommt aus der externen LoadingBar |
| Src-lose `<script>`-Elemente in eigenen Razor-Dateien | 0 | Importmap wird frameworkgerendert und genoncet |
| Produktive JS-CSSOM-Schreibzugriffe | 8 lexikalische Zugriffe in 2 Dateien | `attachments.js` 4, `financeManager.js` 4; kein `cssText`, `setAttribute('style')` oder `insertRule` |
| Repoweiter Rohscan außerhalb `FinanceManager.Web` | 10 ratchetähnliche Treffer | davon keiner produktives App-Markup; Details in `repoweite-funde.md` |

## Wesentliche Feststellungen

1. Die normale interaktive Surface hat aktuell `script-src 'self' 'nonce-{response}'` ohne `'unsafe-inline'` und weiterhin `style-src 'self' 'unsafe-inline'` (`FinanceManager.Web/Services/SecurityHeadersPolicy.cs:18-22`).
2. Die #653-Nonce-Infrastruktur ist produktiv vorhanden: requestlokale 128-bit-Nonce in `HttpContext.Items`, Importmap-Nonce in `App.razor`, no-store/no-cache für nonce-tragendes HTML, Browsermatrix für Chromium/Firefox/WebKit.
3. Die eingecheckte Ratchet-Baseline ist aktuell exakt reproduzierbar. Die früher kommunizierte Zahl „825 in 65 Dateien“ ist nicht identisch mit der technischen Baseline: Die Baseline zählt roh 838 Treffer in 67 Dateien. Nach manuell nachvollziehbarer Bereinigung klarer Fehltreffer ergeben sich 825 `style=`-Kandidaten in **66** Dateien. Die Abweichung zur alten Dateizahl ist methodisch: `SavingsPlansListViewModel.cs` enthält ein SVG-String-`style`, das in der alten Einzeldateiübersicht nicht sichtbar war.
4. Die fünf größten Rohcluster sind unverändert `ReportDashboard.razor` (75), `McpAuditPanel.razor` (68), `BudgetReport.razor` (62), `McpRightsEditor.razor` (57) und `McpApprovalsPanel.razor` (56). Zusammen 318 von 838 Rohpunkten.
5. `msTools.Web.Blazor` 1.0.0 rendert produktiv ein Inline-`style`-Attribut mit vier Custom Properties und zusätzlich ein konfigurierbares `<style>`-Element für die mobile Media Query. Das Paket liegt nur als lokales `.nupkg` ohne Quelltext im Repo vor.
6. Die Browsermatrix-Infrastruktur aus #653 ist bereits für Chromium, Firefox und WebKit vorhanden; Chromium läuft standardmäßig über den Edge-Kanal `msedge`. CSP-Verletzungen werden engineübergreifend über Konsolenmuster ausgewertet.
7. Vorhandene visuelle Screenshot-Infrastruktur (`scripts/screenshots/csp-visual-evidence.js`) erfasst derzeit nur Login und Home mit Bounding-Box-Messungen; sie deckt die großen Inline-Style-Cluster noch nicht repräsentativ ab.
8. Die meisten statischen Vorkommen sind Tabellen-, Layout-, Abstands-, Overlay-, Symbol- und Formularstyles. Kontinuierlich dynamische Werte konzentrieren sich auf Diagramme, Fortschrittsbalken, KPI-Marker und Heatmaps.

## Reproduzierbarkeit

Die verwendeten Suchmuster, Scope-Entscheidungen, Fehltrittbereinigungen und Klassifikationsregeln sind in [guard-und-baseline.md](inventory/guard-und-baseline.md), [inline-artefakte.md](inventory/inline-artefakte.md) und [repoweite-funde.md](inventory/repoweite-funde.md) dokumentiert. Alle Zahlen beziehen sich auf den oben genannten Commit und manuell verifizierte Dateiinhalte; sie wurden nicht aus der alten #653-Inventur ungeprüft übernommen.

## Gesondert markierte Unsicherheiten

- Die vier config-getriebenen Breiten in `GenericListPage.razor` (2), `ListPage.razor` (1) und `OverlayHost.razor` (1) sind nicht eindeutig diskret oder kontinuierlich, weil Aufrufer freie CSS-Längen liefern können.
- `GenericListPage.razor` erlaubt `AllowHtml` und rendert dann `(MarkupString)txt`; ob konkrete Datensätze Inline-Styles enthalten, ist daten- und providerabhängig und statisch nicht abschließend belegbar.
- Die Hilfe rendert sanitized HTML über `MarkupString`; sie gehört nicht zur normalen interaktiven Surface und hat bereits eine strengere CSP.
- Die Browserwirkung direkter CSSOM-Schreibzugriffe ist aus #653 recherchiert, aber für die finale Policy erneut browserseitig nachzuweisen. Die Inventur bewertet diese Mechanismen nicht.

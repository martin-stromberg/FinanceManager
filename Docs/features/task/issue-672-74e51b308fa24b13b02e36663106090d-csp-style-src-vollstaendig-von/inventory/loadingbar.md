# LoadingBar-Paket (msTools.Web.Blazor)

## 1. Herkunft und Einbindung

- Paket: `msTools.Web.Blazor` **1.0.0**, aus lokaler NuGet-Quelle `external/msTools.Web.Blazor` (registriert in `NuGet.config`).
- Verwendung in `FinanceManager.Web/Components/Layout/MainLayout.razor`: `<LoadingBar ...>` mit Parametern `Height="3"`, `MobileTop="54"`, `ZIndex="1200"` und einer festen Farbpalette (`Colors`).
- Das Paket wird kompiliert eingebunden; der eigene Ratchet-Guard scannt sein Markup nicht mit.

## 2. Gerendertes Markup der Komponente

Die decompilierte Komponente `LoadingBar` (ilspycmd, Package 1.0.0) erzeugt zwei CSP-relevante Artefakte:

### a) Inline-`style`-Attribut auf dem Root-Div

```text
style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0px;
       --mst-loading-bar-mobile-top:54px;--mst-loading-bar-z-index:1200;"
```

Vier CSS Custom Properties werden als Wert eines Inline-`style`-Attributs geschrieben. Der Wert ist vollständig aus den (literal gesetzten) Komponentenparametern zusammengesetzt — in der aktuellen App-Konfiguration faktisch konstant.

### b) `<style>`-Element für die Mobile-Media-Query

Die Komponente rendert zusätzlich ein `<style>`-Element, das die Mobile-Media-Query und Höhenregeln enthält (u. a. `@media` für Mobilgeräte, um `top`/`height` anzupassen). Das Element hat keine Nonce und ist unter `style-src 'self'` ohne `'unsafe-inline'` blockiert.

### c) Farbsetzung per `data-loading-colors` + JS

- Farben werden **nicht** inline geschrieben. Stattdessen emittiert die Komponente ein `data-loading-colors`-Attribut mit der Farbpalette.
- `FinanceManager.Web/wwwroot/js/financeManager.js:53` setzt die tatsächliche Laufzeitfarbe per CSSOM: `el.style.setProperty('--mst-loading-bar-color', randomColor(el))`.
- Das ist ein `style`-Schreibzugriff über die CSS Object Model API.

## 3. CSP-Klassifikation der drei Mechanismen

| Mechanismus | Wird durch `style-src`-Entfernung von `unsafe-inline` blockiert? |
|---|---|
| Inline-`style`-Attribut mit den vier Custom Properties | Ja — `style-src` bzw. `style-src-attr` ohne `'unsafe-inline'` verbietet Inline-Attribute |
| `<style>`-Element ohne Nonce | Ja — `style-src`/`style-src-elem` ohne `'unsafe-inline'` blockiert noncenlose Style-Elemente |
| `el.style.setProperty(...)` (CSSOM) | **Nein** — CSSOM-Schreibzugriffe über `element.style`/`cssTypedOM` werden von CSP `style-src` **nicht** eingeschränkt. CSP blockiert nur `style`-Attribute, `<style>`-Elemente, `<link>`-Ziele und `@import`. Die Spezifikation definiert Inline-Style-Blockierung anhand des `style`-Attributs, nicht der CSSOM-Property-API |

Die CSSOM-Schreibweise der Laufzeitfarbe ist damit CSP-konform und muss **nicht** entfernt werden. Zu migrieren sind nur das Inline-Attribut und das `<style>`-Element.

## 4. Migrationsspielräume

Da das Paket kompiliert eingebunden wird, gibt es keinen eigenen Quelltext im Repo. Mögliche Wege:

1. **Lokale Quelle patchen:** `external/msTools.Web.Blazor` enthält nur `msTools.Web.Blazor.1.0.0.nupkg` — keine Quellen. Direktes Patchen entfällt; Option wäre Dekompilieren+Fork oder Kontakt zum Paketautor.
2. **CSSOM-Übernahme der statischen Properties:** Da alle vier Werte konstant sind, könnten sie in eine eigene statische CSS-Datei (`wwwroot/css/app.loadingbar.css`) mit festen Werten bzw. per `:root`-Custom-Properties ausgelagert werden — unabhängig davon, was die Komponente ausgibt. Das `<style>`-Element und das Inline-Attribut blieben aber im DOM und würden weiterhin blockiert (Funktionsverlust: Mobile-Media-Query).
3. **Eigene LoadingBar-Ersatzkomponente** nachbauen (die Komponente ist klein: Fortschrittsbalken + Media-Query).
4. **Upstream-Fix** beim Paketautor anfragen (Nonce-Support / CSS-Isolation).

## 5. Betroffene Tests

- `FinanceManager.Tests/Web/LoadingBar/LoadingBarComponentTests.cs` — assertiert aktuell das Inline-`style`-Attribut mit den Custom Properties. Muss bei Migration angepasst werden.
- `FinanceManager.Tests/Web/LoadingBar/LoadingBarPlaywrightTests.cs` — 5+ E2E-Tests, prüfen Sichtbarkeit und Verhalten der LoadingBar. Relevant für visuelle Regression.
- `CspHardeningPlaywrightTests` — erfassen CSP-Verletzungen; die LoadingBar-`<style>`-Verletzung würde nach `unsafe-inline`-Entfernung auftreten.

## 6. Zahlen-Beitrag zur Inventur

Die LoadingBar trägt nicht zur Baseline bei (kompiliertes Paket). Sie ist ein eigenständiger Migrationsblocker mit:

- 1 Inline-`style`-Attribut (4 Custom Properties, konstant),
- 1 `<style>`-Element (Media-Query),
- 1 CSSOM-`setProperty`-Zugriff (CSP-konform, nicht zu migrieren).

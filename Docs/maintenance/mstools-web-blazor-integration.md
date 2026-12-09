# LoadingBar: lokale CSP-kompatible Implementierung

FinanceManager verwendet seit der `style-src`-Härtung (Issue #672, Paket 8) keine externe
`msTools.Web.Blazor`-LoadingBar mehr. Komponente, Options, Service und Verhalten sind lokal im
Projekt implementiert, damit das produktive Markup ohne serverseitige `style`-Attribute und ohne
generierte `<style>`-Elemente auskommt.

Die separate Paketquelle `external/msTools.Updater` und das Paket `msTools.Updater` sind davon
unberührt; sie gehören nicht zur LoadingBar.

## Beteiligte Projektteile

- Komponente: `FinanceManager.Web/Components/Shared/LoadingBar.razor`
- Options: `FinanceManager.Web/Services/LoadingBarOptions.cs`
- Service: `FinanceManager.Web/Services/LoadingBarService.cs`
- Registrierung: `FinanceManager.Web/Extensions/LoadingBarExtensions.cs`
- Stylesheet: `FinanceManager.Web/wwwroot/css/app.LoadingBar.css`
- JavaScript-Endpunkte: `financeManager.loadingBar.start`, `.restart` und `.stop` in
  `FinanceManager.Web/wwwroot/js/financeManager.js`

Die Komponente wird genau einmal in `FinanceManager.Web/Components/App.razor` nahe am Root der
Nicht-Hilfe-Surface gerendert:

```razor
<LoadingBar />
```

## Zentrale Konfiguration

Die Registrierung erfolgt in `CoreServicesExtensions.AddDomainSupportServices` über die lokale
Extension `AddLoadingBar`. Die produktive Palette enthält sieben Farben:

```csharp
builder.Services.AddLoadingBar(options =>
{
    options.Colors = new[]
    {
        "#4dabf7",
        "#51cf66",
        "#ffd43b",
        "#ff6b6b",
        "#b197fc",
        "#20c997",
        "#ff922b"
    };
    options.Height = "3px";
    options.Top = "0";
    options.MobileTop = "54px";
    options.MobileBreakpoint = "900px";
    options.ZIndex = 1200;
});
```

Element-ID, zusätzliche Hostklasse und Palette bleiben zentral konfigurierbar. Die Geometrie ist
bewusst auf genau das oben gezeigte produktive Profil beschränkt und wird per Optionsvalidierung
beim Anwendungsstart geprüft:

- Höhe `3px`,
- Desktop-Top `0`,
- Mobile-Top `54px`,
- Breakpoint `900px`,
- z-index `1200`.

Abweichende Werte sind ein früher Konfigurationsfehler. Grund: Media-Query-Bedingungen können keine
CSS-Custom-Properties konsumieren. Eine frei konfigurierbare Geometrie wäre mit einer statischen
externen CSS-Datei nicht abbildbar und dürfte nicht still auf Inline-Styles zurückfallen.

## Bewusste Kompatibilitätsgrenze

Die lokale Komponente unterstützt keine per-Instanz-Razor-Parameter für `Height`, `Top`,
`MobileTop`, `MobileBreakpoint`, `ZIndex` oder `Colors` mehr. Konfiguration erfolgt ausschließlich
zentral über `LoadingBarOptions`/DI. FinanceManager rendert ohnehin genau eine parameterlose
Instanz; die Override-Semantik des früheren Pakets war produktiv ungenutzt und ließe sich nicht mit
einer statischen CSP-kompatiblen CSS-Datei kombinieren.

Die öffentliche Service-API bleibt erhalten:

```csharp
Task StartAsync();
Task StopAsync();
Task RunAsync(Func<Task> action);
Task<T> RunAsync<T>(Func<Task<T>> action);
```

`RunAsync` startet die Bar, führt die Aktion aus und stoppt sie im `finally`. Ausnahmen der Aktion
werden nicht verschluckt. Erwartete Interop-Ausnahmen während Prerendering oder Circuit-Teardown
werden nur unmittelbar um den JavaScript-Aufruf kontrolliert ignoriert.

## DOM und CSS

Das serverseitige Markup hat diese Form:

```html
<div id="fm-loading-bar"
     class="fm-loading-bar"
     data-fm-loading-bar
     data-loading-colors="#4dabf7,#51cf66,#ffd43b,#ff6b6b,#b197fc,#20c997,#ff922b"
     aria-hidden="true"></div>
```

Es enthält weder ein `style`-Attribut noch ein `<style>`-Element. Geometrie, Sweep-Gradient, Glow,
Keyframes und die mobile Position stehen vollständig in `app.LoadingBar.css`. Die indeterminierte
Animation verwendet weiterhin einen 42 % breiten Sweep mit `min-width: 6rem`,
`translateX(240%)` → `translateX(-140%)`, `0,9s`, `cubic-bezier(.4, 0, .2, 1)` und infinite.
Die zufällige Palettenfarbe wird beim Start ausschließlich als CSSOM-Custom-Property
`--fm-loading-bar-color` gesetzt; der CSS-Fallback bleibt `currentColor`.

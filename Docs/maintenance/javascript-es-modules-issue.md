## Hintergrund

Folgeauftrag aus #711, ausdrücklich angefordert durch den Repository-Inhaber: https://github.com/martin-stromberg/FinanceManager/issues/711#issuecomment-7872850337.

#711 konsolidiert nach eigener Freigabe ausschließlich Ablage und Referenzen von `auth.js` und `scroll.js` nach `FinanceManager.Web/wwwroot/js/`. Die klassischen Scripts und ihre globalen `window.*`-APIs bleiben dort erhalten. Die Umstellung auf echte ES-Module ist eine eigenständige Architektur- und Implementierungsentscheidung.

Die kanonische `AGENTS.md` wird mit #706 / PR #714 eingeführt. Ihr Strukturabschnitt bezeichnet neue JavaScript-Dateien als „JS-Module“, ohne den verbindlichen technischen Modulvertrag ausreichend festzulegen. Dieses Issue muss diese Projektkonvention ausdrücklich ergänzen; eine reine Implementierung ohne Regelklärung erfüllt den Auftrag nicht.

## Ziel und verbindliche Bestandsaufnahme

Vor Änderungen eine konkrete Entscheidungsvorlage mit aktuellem Branch/Commit, Stand von #711/#714, aktiven PRs, Aufwand und Risiken veröffentlichen. Die tatsächlich vorhandenen Pfade prüfen, nicht den Abschluss von #711 voraussetzen.

- Alle Exporte/globalen APIs und Aufrufer von auth/scroll einschließlich Login, Passwortänderung, Logout, AuthRedirect, BackgroundTaskStatusPanel, Infinite Scrolling und Test-/Screenshot-Hilfen inventarisieren.
- `App.razor`, Ladereihenfolge, Blazor-Start/Prerender, Help-Surface, dynamisches `<base href>`, CSP/Nonce/ImportMap und Static-Web-Assets/Publish einbeziehen.
- Dynamischen `import`/`IJSObjectReference`, Initialisierung und Dispose-Verantwortung gegen bestehende Script-Tags bewerten. Ziel-API, Übergangsstrategie und Entfernen beziehungsweise Beibehalten einzelner globaler Brücken explizit entscheiden.
- Relative `fetch`-Auflösung und relative Modul-Imports getrennt prüfen: Dokumentbasis und Moduldateibasis sind verschiedene Auflösungskontexte. Root und PathBase-/Reverse-Proxy-Betrieb müssen funktionieren.
- Session-/Login-/Passwortwechsel- und Observer-Verhalten dürfen sich nicht unbeabsichtigt ändern. Keine automatische Mitmigration von `financeManager.js` oder anderen Scripts ohne ausdrücklich benannten Umfang.

Erst nach schriftlicher Freigabe der konkreten Vorlage durch den Repository-Inhaber implementieren.

## Geforderte Ergänzung der Projektkonventionen

Im Abschnitt „Projektstruktur und Ablagekonventionen“ und gegebenenfalls bei JS-Interop in `AGENTS.md` verbindlich dokumentieren:

- Wann echte ES-Module vorgeschrieben sind und welche klassischen Bestandsscripts weiterhin explizit zulässig sind. Dateilage `Web/wwwroot/js/<funktion-in-kebab-case>.js` von technischer Ausführungsform unterscheiden.
- Einheitliches Import-/Interop-Verfahren, Exportbenennung, Zuständigkeit für Initialisierung und Dispose sowie Regeln für globale `window.*`-Brücken.
- PathBase-sichere Asset-/Import-/Fetch-Pfade, Ladeabhängigkeiten und Einhaltung bestehender CSP-/Nonce-Regeln ohne Policy-Aufweichung.
- Umgang mit Prerender/Interaktivität und statischer Hilfe sowie konkrete Verifikationspflichten.
- Betroffene Ausnahmen nur nach tatsächlich erfolgreicher Konsolidierung präzisieren; bestehende CSS-/Localizer-/Ressourcenausnahmen erhalten.

Keine zweite Regelquelle schaffen. Neue Strukturautomatisierung und Monatsreview bleiben bei #707.

## Umsetzung und Verifikation

Kleine getrennte Commits für freigegebene Konvention, Auth-Module und Scroll-Module; PR gegen `staging`. Rollback muss Moduldateien und ihre Aufrufer/Initialisierung zusammen zurücknehmen. Kein pauschaler CSS-/Ressourcenumzug, keine Änderungen unter `external/`.

Mindestens Solution-Build, vorhandene Komponenten-/Interop-/Guardtests, CSP-/Nonce-/Render-Integrationstests und die vollständige bestehende E2E-Suite erfolgreich nachweisen. Besonders benennen: AuthenticationFlow, ChangePasswordWellKnown, LoginHandoff mit PathBase/ReverseProxy, AccountsOverview_InfiniteScroll_DoesNotChangeStatisticsTotal, QuickEditValueTakeover/SessionExpiry, CspHardening und PathBaseSmoke. Root und Präfixbetrieb müssen Module mit korrektem MIME-Typ laden, ohne 404, CSP- oder Interopfehler. Testentdeckung, Fallzahlen, Browser und eventuelle Blockaden dokumentieren; fehlende oder übersprungene Checks nicht als Erfolg ausgeben.

## Abnahmekriterien

- [ ] Inventur mit vollständig benannten APIs/Aufrufern, Abhängigkeiten, aktiven PRs, Zielmodell und Rollback veröffentlicht und schriftlich freigegeben.
- [ ] AGENTS.md definiert ausdrücklich technische ES-Modul-/Interop-/Lebenszyklus- und Pfadregeln sowie verbleibende Bestandsausnahmen.
- [ ] Ausschließlich freigegebene Scripts/Aufrufer umgestellt, globale Brücken nachvollziehbar behandelt.
- [ ] Login/Logout/Passwortwechsel, Session-Prüfung, Infinite Scrolling und QuickEdit unverändert funktionsfähig unter Root und PathBase/Reverse Proxy.
- [ ] Build, festgelegte Unit-/Integrations-/Guardtests und gesamte bestehende E2E-Suite erfolgreich; tatsächliche Ergebnisse verlinkt.
- [ ] PR gegen staging, thematische Commits; keine CSP-Aufweichung, CSS-/Ressourcenmigration, external-Änderung oder vorweggenommene #707-Automatisierung.

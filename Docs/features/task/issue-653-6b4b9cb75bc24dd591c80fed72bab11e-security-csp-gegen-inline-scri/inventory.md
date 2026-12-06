# Bestandsaufnahme: Content-Security-Policy gegen Inline-Scripts härten

## Status

Diese Bestandsaufnahme erfasst den aktuellen Zustand vor einer Implementierung auf Branch `task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri` bei Commit `527aaaf7`. Produktcode wurde nicht geändert. Sie beantwortet die offenen Fragen der Anforderung so weit wie ohne Produktumbau belastbar möglich und benennt verbleibende Implementierungsrisiken.

Detailinventare:

- [Security-Header und CSP](inventory/security-headers.md)
- [Blazor-Rendering, Importmap und Laufzeitmechanik](inventory/blazor-rendering.md)
- [Inline-Artefakte und Querschnitt](inventory/querschnitt.md)
- [Automatisch erfasste Inline-Artefakte im Runtime-Quellbestand](inventory/inline-artefakte.md)
- [Projektweite Inline-/Eventhandler-Funde](inventory/querschnitt-details.md)
- [Tests, Browser-Verifikation und Test-Ausgangszustand](inventory/tests.md)
- [Bestehende Dokumentation und möglicher Entscheidungsort](inventory/dokumentation.md)

## 1. Ausgangslage

Die zentrale globale Policy liegt in `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` und wird über die Security-Header-Middleware in `ProgramExtensions.cs` auf alle Responses angewendet. Der aktuelle CSP-Kern ist:

```text
script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'
```

Damit sind Inline-Scripts, Inline-Importmaps und Inline-Styles auf der normalen interaktiven Blazor-Surface derzeit erlaubt. Zusätzliche Schutzheader (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`) sind bereits vorhanden; sie ändern nichts an der XSS-Ausführungsmöglichkeit durch erlaubte Inline-Scripts.

Die Hilfe-Surface ist bereits strenger: `FinanceManager.Web/Services/Help/HelpSecurityPolicy.cs` ersetzt auf `/help` und `/api/help` die CSP durch `script-src 'self'; style-src 'self'` ohne `'unsafe-inline'`. Die Hilfe rendert statisch und ist damit kein Nachweis, dass die normale Blazor-Surface bereits ohne Inline-Ausnahme funktioniert.

## 2. Wesentliche Bestände

### 2.1 Normale Blazor-Surface

`FinanceManager.Web/Components/App.razor` ist die Shell für die normale Surface. Sie enthält:

- `<ImportMap />` im Head,
- `<LoadingBar />` im Body,
- `<Routes @rendermode="InteractiveServer" />`,
- externe Script-Einbindungen für `js/financeManager.js`, `auth.js`, `scroll.js` und `_framework/blazor.web.js`,
- featurebezogene ES-Modulimporte per JS-Interop, insbesondere `./js/attachments.js` und `./js/profile.js`.

Beim gerenderten `/login` des Inventur-Probe-Builds ist die Importmap ein Inline-`<script type="importmap">` von 990 Zeichen. Sie war in Development- und Production-Testhost identisch; der SHA-256-Kandidat dieses Builds lautet:

```text
sha256-wGt449kxwOlLqfLZewKUKsEqxm+Hz0Zy253dS9qQyAg=
```

Dieser Wert ist exakt whitespace-sensitiv. Er gilt nur für die beobachtete konkrete Importmap in diesem Framework-/Konfigurationsstand und darf nicht als dauerhaft stabiler Wert ohne Regressionstest übernommen werden.

Die Importmap ist erforderlich, weil mehrere Module relative Specifier wie `./js/profile.js` importieren. Eine externe Importmap-Datei ist browserseitig keine belastbare Alternative: Die Browserunterstützung für externe Importmaps ist nicht gegeben. Daher bleiben für die Inline-Importmap realistisch nur Hash oder Nonce — oder der Verzicht auf relevante Modul-Importe.

### 2.2 ImportMap-Komponente

Die verwendete ASP.NET-Core-ImportMap-Komponente in .NET 10.0.15 rendert das Importmap-JSON als Markup und reicht zusätzliche Attribute an das Script-Tag weiter. Eine fest eingebaute CSP-Nonce-API ist nicht vorhanden. Eine Nonce kann daher technisch nur dann funktionieren, wenn die Anwendung pro Response eine zufällige Nonce erzeugt, in den Header schreibt und beim Rendern als `nonce`-Attribut an `<ImportMap />` übergibt.

Das ist prinzipiell machbar, aber nicht trivial: Die Nonce muss für Prerendering, Circuit-Reconnect und etwaige Exception-Reexecution konsistent und sicher gehandhabt werden. Middleware-Header werden nach dem Rendern typischerweise nicht mehr geändert; daher darf die Nonce nicht erst am Ende der Middleware nach festem Headerbau erzeugt werden.

### 2.3 msTools.Web.Blazor LoadingBar

Das Paket `msTools.Web.Blazor 1.0.0` ist die kritischste externe Inline-Quelle. Die dekompilierte `LoadingBar` rendert:

- ein `<div>` mit einem Inline-`style`-Attribut und mehreren CSS-Variablen,
- ein festes `<style>`-Element mit einer Media-Query.

Gerendertes Beispiel aus `/login`:

```html
<div style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading-bar-z-index:1200" ...>
<style b-w8317ziaus>
@media (max-width: 900px) {
        #fm-loading-bar {
            top: var(--mst-loading-bar-mobile-top, var(--mst-loading-bar-top, 0));
        }
    }
</style>
```

Der CSS-Inhalt des gerenderten `<style>`-Blocks ist im Probe-Build stabil (153 Zeichen) und hat den SHA-256-Kandidaten:

```text
sha256-tqqvNCvPV6XCYisVVT+qrC5vSZ+GRE8OgeGyGLz3gXk=
```

Das Problem ist damit zweigeteilt:

- Das `<style>`-Element ist theoretisch hash- oder nonce-fähig, liegt aber in einer externen Komponente ohne erkennbare CSP-Erweiterungsmöglichkeit.
- Das Inline-`style`-Attribut ist nicht mit normalen Script-/Style-Hashes autorisiert. Für Attribute müsste `'unsafe-hashes'` verwendet werden oder das Paket müsste geändert/ersetzt werden. `'unsafe-hashes'` erlaubt jedoch gerade wieder Inline-Handler-/Attributausführung in relevanten Kontexten und ist für das Security-Ziel höchstens eingeschränkt akzeptabel.

Eine CSP ohne lockere `style-src`-Ausnahme ist daher ohne Umbau der LoadingBar nicht erreichbar.

### 2.4 Anwendungseigene Inline-Artefakte

Der statische Runtime-Scan fand in 68 relevanten Runtime-Dateien:

- 825 `style`-Attribute in `.razor`/`.razor.cs`/Runtime-CS,
- 5 Script-Elemente in Runtime-Dateien,
- 6 CSSOM-/style-Schreibzugriffe in Runtime-JavaScript,
- 1 `MarkupString` mit Inline-style-Bezug.

Diese Zahlen sind sicherheitsrelevant: Nach dem `style-src`-Modell werden serverseitig gerenderte HTML-`style`-Attribute ohne `'unsafe-inline'` bzw. ohne passende `style-src-attr`-Freigabe blockiert. Die 825 Vorkommen sind daher bei einem vollständigen Entfernen von `style-src 'unsafe-inline'` grundsätzlich Migrationsfälle, auch wenn viele nur optische Dimensionen, Positionen, Raster- oder Diagrammparameter sind. Direkte JavaScript-CSSOM-Zugriffe (`element.style.x = ...`, `setProperty`) werden dagegen von aktuellen Browsern typischerweise nicht wie HTML-`style`-Attribute blockiert; sie sind ein möglicher Zielmechanismus für dynamische Werte, müssen aber browserverifiziert werden.

Die konkreten Listen stehen in [inline-artefakte.md](inventory/inline-artefakte.md) und [querschnitt-details.md](inventory/querschnitt-details.md). Der projektweite Scan enthält zusätzlich Docs-, Tooling- und Designbestände und darf nicht als Runtime-Maß gelesen werden.

### 2.5 Blazor-interne Mechanismen

`blazor.web.js` ist ein externes Script und damit grundsätzlich CSP-kompatibel. Die Runtime verwendet intern registrierte Eventhandler; in statischem HTML erscheinen keine echten HTML-Inline-Eventhandler wie `onclick="alert(…)"` für die normale Surface. In gespeicherten gerenderten Seiten sind frameworkinterne `__internal_stoppropagation_onclick`-Artefakte sichtbar. Sie sind keine Authoring-Inline-Handler im Sinne der klassischen HTML-Attribute und werden nicht direkt als JavaScript-`onclick`-Attribute ausgeführt.

Die Anwendung verwendet den standardmäßigen Autostart von `blazor.web.js`; es wurde keine anwendungseigene `eval`-/`new Function`-Nutzung und keine String-basierte `setTimeout`/`setInterval`-Nutzung gefunden. Ein Bedarf für `'unsafe-eval'` ist daher nicht erkennbar.

### 2.6 Hilfe-Surface

Die Hilfe ist statisch, enthält keine Importmap und kein `blazor.web.js` im statischen Pfad. Ihre restriktive CSP ist bereits durch Integrationstests abgesichert. Sie sollte im Zielbild unverändert bleiben; die Änderung betrifft die normale interaktive Surface.

## 3. Beantwortung der offenen Fragen der Anforderung

### 3.1 Kann die Importmap zuverlässig nonce-/hash-fähig gemacht werden?

**Ja, grundsätzlich.** Beide Wege sind technisch denkbar:

- **Hash:** sehr einfach in der Middleware, weil keine responseabhängige Nonce nötig ist. Er ist aber fragil gegenüber Framework-/Fingerprint-/Konfigurationsänderungen und muss exakt zum gerenderten Inhalt passen. Ein Regressionstest müsste den Hash aus dem tatsächlich gerenderten HTML extrahieren und mit der Policy vergleichen.
- **Nonce:** robuster gegen Inhaltsänderungen und entspricht dem aktuellen Sicherheitsverständnis für dynamisch autorisierte Inline-Scripts. Erfordert aber eine responsebezogene Zufallsnonce, Header-/Rendering-Integration und besondere Prüfung von Reexecution/Prerendering.

Die Komponente kann Attribute durchreichen; daher ist ein Nonce-Attribut technisch erreichbar. Ohne Produktumbau ist jedoch noch nicht bewiesen, wie die Nonce in allen Renderpfaden verfügbar gemacht wird.

### 3.2 Bleibt eine Nonce über Prerendering, Circuit-Aufbau und Exception-Reexecution stabil?

**Noch nicht vollständig bewiesen.** Für eine HTML-Importmap ist nicht die Circuit-Lebensdauer entscheidend, sondern dass das konkret ausgelieferte HTML und dessen Header zusammenpassen. Bei Prerendering und normalem Circuit-Aufbau wird dieselbe HTML-Antwort verwendet; eine responsebezogene Nonce ist daher plausibel.

Kritisch sind:

- Exception-Reexecution: Wenn die Antwort nach einem Fehler erneut ausgeführt wird, müssen Header und erneut gerendertes HTML dieselbe Nonce verwenden. `HttpContext.Items` wäre ein naheliegender stabiler Kontext pro Request; bei neuer Middleware-Ausführung muss eine bereits gesetzte Nonce wiederverwendet statt neu erzeugt werden.
- Response-Caching/Compression: Da jede Antwort eine neue Nonce benötigt, dürfen vollständige HTML-Antworten mit Nonce nicht response-gecacht und wiederverwendet werden.
- WebSocket-/Circuit-Reconnect: Der Circuit selbst läuft über WebSocket/SignalR; spätere Circuit-Nachrichten sind nicht nochmals HTML-Scripts. Dennoch muss die erste HTML-Antwort sauber nonce-konsistent sein.

Diese Punkte sind mit Integrationstests machbar, aber nicht durch die reine Inventur bewiesen.

### 3.3 Welche Inline-Style-Nutzung ist tatsächlich `style-src`-relevant?

Relevant sind vor allem:

- `<style>`-Elemente,
- serverseitig gerenderte HTML-`style`-Attribute,
- programmgesteuert erzeugtes HTML mit `style`-Attributen,
- `setAttribute("style", …)` im Browser.

Externe CSS-Dateien sind dagegen bereits der CSP-kompatible Normalfall. Nach der durchgeführten CSSOM-/CSP-Recherche werden direkte Zugriffe wie `element.style.x = ...` und `element.style.setProperty(...)` von aktuellen Browsern typischerweise nicht als HTML-`style`-Attribut blockiert; `cssText`/`insertRule` sind spezifikationsseitig weniger eindeutig und müssen in der Browsermatrix ebenfalls verifiziert werden.

Damit ist der Style-Umbau größer als nur die LoadingBar: 748 der 825 anwendungsnahen Razor-`style`-Vorkommen wurden statisch/literal klassifiziert, 77 dynamisch oder gemischt. Statische Konstanten sind überwiegend in CSS-Klassen überführbar. Dynamische Werte benötigen je Fall endliche Klassen, data-/klassengesteuerte CSS-Regeln oder verifizierte CSSOM-Schreibzugriffe. Das ist machbar, aber ein eigenes Migrationsvolumen und kein Nebenprodukt der Importmap-Lösung.

### 3.4 Sind Hashes oder `'unsafe-hashes'` erforderlich?

- Für die Importmap ist ein normaler Script-Hash (`sha256-…`) möglich.
- Für das LoadingBar-`<style>`-Element ist ein normaler Style-Hash möglich.
- Für das LoadingBar-`style`-Attribut helfen normale Hashes nicht. `'unsafe-hashes'` wäre eine denkbare, aber sicherheitsseitig unattraktive Ausnahme, weil damit gerade attributbasierte Inline-Ausführung wieder teilweise legitimiert wird. Es ist keine saubere Erfüllung des Ziels „ohne pauschale Inline-Ausnahmen“.

Die bessere Lösung ist ein Paket-/Komponentenumbau: LoadingBar ohne `<style>`-Element und ohne `style`-Attribut, z. B. über statische CSS-Datei und klassenbasierte Konfiguration.

### 3.5 Welche Browsermatrix ist erforderlich?

Mindestens Chromium/Edge, weil die bestehende Playwright-Infrastruktur Chromium/Edge verwendet. Da Importmap-/CSP-Verhalten enginespezifisch ist und die Anforderung eine belegte Browsermatrix verlangt, sollten mindestens zusätzlich Firefox und WebKit eingeschlossen werden. Eine Vollmatrix kann für den finalen Implementierungsnachweis reduziert auf repräsentative Flows erfolgen, wenn alle Kernpfade (Login, Start/Circuit, Modul-Import, LoadingBar, Navigation) je Engine laufen.

### 3.6 Wo wird die Entscheidung dokumentiert?

Der naheliegendste Ort ist ein neuer Security-Decision-Record unter `Docs/maintenance/`, ergänzt um eine kurze verbindliche Aktualisierung in `Docs/help/systemverwaltung-und-setup/business-rules.md`. `sicherheit-help.md` ist nicht der richtige Hauptort, weil sie nur die Hilfe-Surface beschreibt. Details stehen in [dokumentation.md](inventory/dokumentation.md).

## 4. Variantenbewertung

### Variante A: Hash für Importmap + vollständige Style-Migration

**Bewertung:** technisch am einfachsten für die Script-Seite und CSP-stabil, aber frameworkfragil für die Importmap. Voraussetzung für `style-src 'self'` ist zusätzlich die Migration der serverseitigen `style`-Attribute, nicht nur die LoadingBar-Bereinigung.

Mögliche Zielpolicy:

```text
script-src 'self' 'sha256-wGt449kxwOlLqfLZewKUKsEqxm+Hz0Zy253dS9qQyAg=';
style-src 'self' [ggf. kein Style-Hash, wenn LoadingBar vollständig entfernt/umgebaut]
```

Vorteile:

- kein responseabhängiger Nonce-Lebenszyklus,
- keine Änderung an `SecurityHeadersPolicy.Apply` erforderlich, wenn der Hash konstant bleibt,
- geringere Laufzeitkomplexität.

Nachteile:

- Hash bricht bei jeder Importmap-Inhaltsänderung,
- Fingerprint-/Static-Asset-Versionierung kann den Hash ändern,
- benötigt einen Test, der Hash und HTML synchron hält,
- LoadingBar und alle anwendungseigenen serverseitigen Inline-Styles müssen ebenfalls behoben werden.

### Variante B: Nonce für Importmap + vollständige Style-Migration

**Bewertung:** sicherheitsarchitektonisch sauberer und robuster gegen Importmap-Inhaltsänderungen, aber implementierungsaufwendiger. Wie Variante A setzt die dargestellte Endpolicy die vollständige Migration serverseitiger Inline-Styles voraus.

Mögliche Zielpolicy:

```text
script-src 'self' 'nonce-<zufällig-pro-response>';
style-src 'self'
```

Vorteile:

- Importmap darf inhaltsveränderlich sein,
- kein Hash-Drift bei Framework-/Fingerprint-Updates,
- modernes CSP-Muster.

Nachteile:

- Nonce muss in Middleware und Rendering koordiniert werden,
- Reexecution-/Caching-Fehler können zu schwer diagnostizierbaren Startfehlern führen,
- alle scripttragenden Komponenten müssen nonce-fähig sein,
- LoadingBar kann die Nonce derzeit nicht selbst setzen und muss umgebaut/ersetzt werden,
- die 825 serverseitigen `style`-Vorkommen bleiben ein davon unabhängiges Migrationspaket.

### Variante C: Nur dokumentiertes Restrisiko mit `'unsafe-inline'`

**Bewertung:** fachlich schwach, weil damit das zentrale XSS-Schutzziel nicht erreicht wird. Diese Variante ist nur vertretbar, wenn ein Blocker nachweislich nicht rechtzeitig lösbar ist. Dann müssen Restrisiko, Angriffsszenario, Mitigationen, Verantwortlichkeit und Neubewertungsdatum exakt dokumentiert werden. Der vorliegende Bestand zeigt keinen unlösbaren Frameworkblocker; die Hürde ist vielmehr das Gesamtvolumen aus Importmap-Integration, LoadingBar und breiter Style-Migration.

### Variante D: Gezielte Übergangsausnahme für Styles, Scripts vollständig hart

**Bewertung:** möglicher Zwischenschritt, aber keine Endlösung.

Beispiel:

```text
script-src 'self' 'nonce-…';
style-src 'self' 'unsafe-inline'
```

Das würde Inline-Scripts schon wirksam blockieren, aber Inline-CSS weiter erlauben. CSS ist weniger direkt ausführbar als JavaScript, kann aber dennoch UI-Redressing/Data-Exfiltration in bestimmten Kontexten ermöglichen. Als dokumentierter Migrationspfad denkbar; als Endzustand nur mit explizitem Restrisiko.

## 5. Inventar-Empfehlung

Die beste Zielrichtung ist **Variante B oder A plus verbindlicher LoadingBar- und Inline-Style-Bereinigung**. Aus der Bestandsaufnahme ergibt sich keine Notwendigkeit, `'unsafe-inline'` für Scripts dauerhaft beizubehalten. Für Styles ist ein vollständiger Verzicht ebenfalls technisch denkbar, aber deutlich umfangreicher, weil 825 serverseitige Vorkommen migriert oder bewusst als Restrisiko behandelt werden müssen.

Pragmatische Entscheidungslogik:

1. Wenn der Implementierungsaufwand für responsebezogene Nonces gut beherrschbar ist, ist **Nonce** die vorzugswürdige Script-Lösung, weil sie nicht an exakte Importmap-Bytes gekoppelt ist.
2. Wenn Reexecution-/Caching-Risiken zu hoch erscheinen oder eine sehr kleine Änderung gewünscht ist, ist ein **Importmap-Hash mit Regressionstest** akzeptabel.
3. `'unsafe-hashes'` sollte vermieden werden; für 825 teils dynamische Attribute wäre es praktisch und sicherheitsseitig keine tragfähige Lösung.
4. Die LoadingBar darf nicht weiter Inline-`<style>`-Elemente und `style`-Attribute rendern; bevorzugt Paketfix oder eigene schlanke Ersatzkomponente mit statischer CSS.
5. Die Style-Migration sollte nach den in `inline-artefakte.md` klassifizierten statischen/dynamischen Clustern geplant werden. Falls sie im Issue-Umfang nicht vollständig geleistet werden kann, ist Variante D als zeitlich befristeter, dokumentierter Zwischenstand mit harter Script-CSP und begründetem `style-src`-Restrisiko fachlich plausibler als gar keine Härtung.
6. Die Browser-Konsole muss in E2E künftig auf CSP-Verletzungen ausgewertet werden, sonst kann eine unbrauchbare Startseite trotz teilweise erfolgreicher Fachtests unentdeckt bleiben.

## 6. Betroffene Änderungsfelder für die Implementierung

Keine Implementierung in dieser Phase. Die Inventur identifiziert folgende wahrscheinliche Arbeitspakete:

1. **CSP-Policy-Middleware:** Hash- oder Nonce-Unterstützung; Konstante/Policy strukturiert erweiterbar machen; Hilfe-Ausnahme unverändert lassen.
2. **App-/Rendering-Integration:** Importmap nonce-fähig machen oder Hash-Regressionstest etablieren.
3. **LoadingBar:** Paketuntersuchung, Upstream-Fix, eigenes Fork-/Ersatzkonzept oder Entfernung; statische CSS-Datei statt Inline-Style.
4. **Inline-Style-Migration:** statische Attribute clusterweise in CSS-Klassen auslagern; dynamische Attribute je Fall auf endliche Klassen, data-/klassengesteuerte Regeln oder verifizierte CSSOM-Mechanismen umstellen; MarkupString-/RenderTree-Sonderfälle gesondert behandeln.
5. **Integrationstests:** Policy-Tests für normale Surface, Hilfe-Regressionstests, Reexecution-/Production-Probe.
6. **E2E:** Console-Capture als harte Assertion auf CSP-Verletzungen; repräsentative Flows mindestens in Chromium, ergänzend Firefox/WebKit.
7. **Screenshot-/Design-Werkzeuge:** prüfen, ob sie Importmap-/Script-Verhalten noch korrekt beschreiben; Kommentare und Mechanik aktualisieren.
8. **Dokumentation:** neuen Decision Record anlegen und Betriebsregel aktualisieren; bei Restrisiko Reviewtermin festlegen.

## 7. Risiken und Unsicherheiten

| Risiko | Auswirkung | Inventar-Einschätzung |
|---|---|---|
| Importmap-Hash ändert sich durch Framework-/Fingerprint-Update | App startet nicht mehr | hoch, aber mit HTML-Hash-Regressionstest beherrschbar |
| Nonce wird bei Reexecution neu erzeugt, Header/HTML passen nicht zusammen | sporadische Produktionsfehler nur bei Exceptions | mittel bis hoch; gezielt testbar |
| LoadingBar ist geschlossenes Paket | strict CSP nicht erreichbar ohne Ersatz | zentraler externer Blocker, aber klein genug für Ersatz |
| Browser behandeln Importmap-/CSP leicht unterschiedlich | engineabhängige Startfehler | durch Matrixtest nötig |
| Viele serverseitige style-Attribute werden beim Entfernen von `style-src 'unsafe-inline'` blockiert | breite visuelle Regressionen ohne systematische Migration | hohes Migrationsvolumen, aber durch statische/dynamische Klassifikation planbar |
| CSP-Verletzungen bleiben in Browser-Konsole nur Artefakt | falscher grüner E2E-Nachweis | reale Testlücke |
| `unsafe-inline` für `style-src` bleibt als bequeme Zwischenlösung | Restrisiko verfestigt sich | nur als zeitlich befristeter, dokumentierter Migrationsschritt akzeptabel |

## 8. Test-Ausgangszustand

Der detaillierte Stand inklusive Nachweisen und einer durch den Inventarprozess gestörten ersten E2E-Ausführung ist in [tests.md](inventory/tests.md) dokumentiert. Kurzfassung:

- Build: bestanden.
- Reguläre Tests: 3156/3156 erfolgreich.
- Integrationstests: 203/203 erfolgreich.
- Security-Scan: keine bekannten anfälligen Pakete.
- E2E: funktional grüner Ausgangszustand mit dokumentierter Instabilität; alle 273 eindeutigen Testfälle waren über Gesamtlauf plus bereinigte Nachläufe mindestens einmal erfolgreich, und der einzige flaky Fehler bestand eine isolierte Wiederholung.

## 9. Abschlussbewertung der Bestandsaufnahme

Die Härtung ist technisch machbar, aber nicht klein. Es gibt keinen Hinweis auf eine grundsätzliche Unmöglichkeit in Blazor Server unter .NET 10. Die harten Abhängigkeiten sind:

- Importmap muss nonce-/hash-fähig integriert werden,
- LoadingBar muss inlinefrei werden oder ersetzt werden,
- serverseitige `style`-Attribute müssen migriert oder als begründetes Restrisiko behandelt werden,
- Tests müssen echte Browser-CSP-Verletzungen erkennen,
- die Entscheidung muss nachvollziehbar dokumentiert werden.

Ein reines Restrisiko-Dokument ohne Härtung ist aus heutiger Sicht nicht die fachlich naheliegende Lösung. Gut vertretbar ist dagegen eine stufenweise Härtung: Script-CSP zuerst vollständig hart machen und für `style-src` nur dann eine befristete Ausnahme dokumentieren, wenn die umfangreiche Style-Migration im selben Umsetzungsschritt nachweislich nicht sicher leistbar ist. Die Hauptunsicherheiten liegen in der korrekten response-/renderpfadübergreifenden Integration, der externen LoadingBar-Komponente und dem Migrationsumfang der dynamischen Styles.

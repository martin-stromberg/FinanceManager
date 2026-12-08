# Anforderung: `style-src 'unsafe-inline'` vollständig entfernen

## 1. Ausgangslage und Kontext

Dieses Issue ist das Style-Folgeissue zu Issue #653. Issue #653 ist zum Zeitpunkt der Anforderungsaufbereitung noch offen. Die dort beschriebene Entfernung von `'unsafe-inline'` aus `script-src` sowie die geplanten Inventur-, Ratchet- und Guard-Artefakte sind daher verbindliche Vorbedingungen und nicht als bereits verfügbarer Ist-Stand zu behandeln.

Der angestrebte Endzustand von #653 ist:

- `script-src` enthält keine pauschale Inline-Ausnahme mehr.
- Die von Blazor gerenderte Importmap wird über eine kryptografische, pro Response rotierende Nonce freigegeben.
- `'unsafe-inline'` verbleibt anschließend nur noch in `style-src` als dokumentierte, zeitlich begrenzte Ausnahme.

Die ursprüngliche Inventur unter `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri/inventory/inline-artefakte.md` hatte 825 serverseitige Inline-Style-Vorkommen in 65 Dateien identifiziert. Diese Zahl ist ein Rohbestand: Die technische Ratchet-Baseline zählt regexbasiert und kann semantisch abweichen. Zu Beginn dieser Umsetzung sind Inventur, Baseline und Cluster auf dem dann aktuellen Zielbranch zu aktualisieren und zu verifizieren.

## 2. Verbindliche Abhängigkeit zu Issue #653

Die Umsetzung beginnt frühestens, wenn eine der folgenden Bedingungen erfüllt ist:

1. Issue #653 ist gemergt, oder
2. die aus #653 geplanten Inventur-, Ratchet- und Guard-Artefakte liegen in vergleichbarer Form im Zielbranch vor.

Endet #653 mit einem anderen technischen Ergebnis als beschrieben, ist der Umfang dieses Issues vor Umsetzungsbeginn erneut zu bewerten.

## 3. Ziel

`'unsafe-inline'` wird in der finalen, erzwungenen Content Security Policy der normalen interaktiven Blazor-Surface vollständig aus `style-src` entfernt, ohne UI- oder Funktionsregressionen.

Die Härtung darf nicht nur formal erfolgen:

- Inline-Style-Ausführung wird weder über `style-src-attr 'unsafe-inline'` noch über eine vergleichbare Ausnahme wieder eingeführt.
- Pauschale Hashes oder `'unsafe-hashes'` werden nicht als Ersatz für die Inline-Ausnahme verwendet.
- Statische und dynamische Darstellung werden auf CSP-kompatible, wartbare Mechanismen umgestellt.

## 4. Scope

Im Scope liegt produktives, serverseitig oder durch produktive Komponenten gerendertes Markup der normalen interaktiven Blazor-Surface, einschließlich:

- Razor-Komponenten, Layouts und RenderFragments,
- per `RenderTreeBuilder` erzeugter `style`-Attribute,
- in `AddMarkupContent` eingebetteter Style-Attribute und `<style>`-Elemente,
- der von `msTools.Web.Blazor/LoadingBar` gerenderten Ladeanzeige,
- dynamisch erzeugter Breiten, Positionen, Farbwerte und sonstiger Style-Werte in produktiven Visualisierungen.

Test-, Demo- oder Entwicklungsmarkup ist nur relevant, soweit es in einem produktiven Build erreichbar ist oder produktive Komponenten beeinflusst.

## 5. Explizite Nicht-Ziele und Abgrenzung

- Keine Aufweichung der aus #653 resultierenden `script-src`-Härtung.
- Keine Aufweichung der bereits strengeren Hilfe-CSP; die Hilfe-Surface wird höchstens regressionssicher mitgeprüft.
- Keine Änderung an der bewussten Entscheidung gegen `upgrade-insecure-requests` für LAN-/HTTP-Betrieb.
- Keine allgemeine UI-Neuarchitektur oder Designänderung über den für die CSP-Migration notwendigen Umfang hinaus.
- Keine Ersetzung einer Inline-Ausnahme durch eine funktional gleichwertige andere Inline-Ausnahme.

## 6. Funktionale Anforderungen

1. Die normale interaktive Blazor-Surface funktioniert nach Entfernen von `style-src 'unsafe-inline'` ohne UI- oder Funktionsregressionen.
2. Statische und dynamische Darstellung bleibt erhalten, darunter insbesondere dynamisch erzeugte Breiten, Positionen, Farben und Zustände in produktiven Visualisierungen.
3. Die LoadingBar behält ihr bestehendes Verhalten, darf aber kein produktives Inline-`style`-Attribut mehr verwenden.
4. Bewusst bereinigte visuelle Unterschiede sind von unbeabsichtigten Layoutänderungen zu unterscheiden und einzeln zu dokumentieren.
5. Mindestens die folgenden Abläufe bleiben mit der finalen CSP funktionsfähig und nachweisbar frei von unerwarteten CSP-Verletzungen:
   - Login/Logout,
   - Navigation,
   - Listen- und Detailseiten,
   - Quick-Edit,
   - Ribbon-Aktionen,
   - Upload/Download,
   - Setup/Import,
   - mindestens ein Bericht/Chart,
   - LoadingBar.

## 7. Technische Anforderungen

### 7.1 Vorbedingung und Baseline

- Vor Umsetzungsbeginn ist sicherzustellen, dass #653 gemergt ist oder Inventur, Ratchet-Baseline und Guard-Tests in vergleichbarer Form im Zielbranch vorliegen.
- Die folgenden Artefakte sind gegen den dann aktuellen Stand zu prüfen:
  - `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri/inventory/inline-artefakte.md`,
  - `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json`,
  - `FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs`.
- Die Ausgangszahlen 825 Vorkommen in 65 Dateien sind zu aktualisieren.
- Die Zählweise ist so zu dokumentieren, dass semantisch relevante Vorkommen von rohen Regex-Treffern, Kommentaren, Tests und nicht produktivem Markup unterscheidbar sind.

### 7.2 Inventur und Cluster

- Statische Styles, wiederholte diskrete Varianten und kontinuierlich dynamische Werte sind getrennt zu erfassen.
- Vorkommen sind nach Komponente und Ursache zu clustern.
- Große Cluster umfassen mindestens:
  - `ReportDashboard.razor`,
  - `McpAuditPanel.razor`,
  - `BudgetReport.razor`,
  - `McpRightsEditor.razor`,
  - `McpApprovalsPanel.razor`.
- RenderTree-Styles (`builder.AddAttribute(..., "style", ...)`) und Style-Attribute in `AddMarkupContent` sind explizit als eigene Cluster zu behandeln.
- Tote oder nicht mehr erreichbare Vorkommen werden nicht migriert; sie sind nachweisbar zu entfernen oder als begründete Ausnahme aus der produktiven Inventur zu nehmen.

### 7.3 LoadingBar

- Es ist zu analysieren, welche Inline-Styles die Paketkomponente `msTools.Web.Blazor/LoadingBar` rendert.
- Es ist zu prüfen, ob die hostseitige Konfiguration (`Height`, `Top`, `MobileTop`, `ZIndex`, Farben) ohne Inline-Attribute abbildbar ist.
- Bevorzugt wird das Paket so umgebaut, dass die Konfiguration über CSS-Dateien, CSS-Klassen oder einen nachweislich CSP-kompatiblen Mechanismus ohne `style`-Attribut erfolgt.
- Falls ein paketseitiger Umbau nicht zeitnah möglich ist, wird die LoadingBar durch eine eigene CSP-kompatible Ladeanzeige mit gleichem Verhalten ersetzt.
- Bestehende Komponenten- und Playwright-Tests der LoadingBar sind auf den neuen Mechanismus umzustellen.
- Kein Test darf weiterhin ein produktives Inline-`style`-Attribut als erwünscht assertieren.

### 7.4 Migration der Inline-Styles

- Statische Werte werden in benannte CSS-Klassen in den vorhandenen komponentennahen Stylesheets ausgelagert.
- Diskrete Zustände oder Varianten werden über Modifier- oder Zustandsklassen abgebildet.
- Kontinuierlich dynamische Werte werden nicht wieder als Inline-`style`-Attribut ausgegeben.
- Zulässig sind nur Mechanismen, die mit der finalen CSP nachweislich funktionieren, beispielsweise:
  - vordefinierte Klassen,
  - extern erzeugte oder gebündelte Stylesheets,
  - browserübergreifend verifizierte CSSOM-Nutzung ohne blockiertes Inline-Style-Attribut.
- CSS-Custom-Properties können Teil der Lösung sein, gelten aber nicht automatisch als CSP-konform, wenn sie weiterhin in einem Inline-`style`-Attribut gesetzt werden.
- Für extern erzeugte oder dynamisch zusammengestellte CSS-Texte ist CSS-Injection zu vermeiden; Werte sind zu validieren, zu escapen oder auf definierte Wertemengen zu begrenzen.

### 7.5 Ratchet und Guards

- `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json` ist mit jedem Migrationsschritt zu reduzieren.
- `CspInlineArtifactGuardTests` sind so beizubehalten beziehungsweise zu ergänzen, dass neue serverseitige `style`-Attribute und `<style>`-Elemente blockiert werden.
- Bei vollständiger Migration wird die Baseline auf null reduziert oder durch einen endgültigen Nullbestand-Test ersetzt.

### 7.6 CSP-Umstellung und Verifikation

- `'unsafe-inline'` wird erst nach vollständiger Migration aus `style-src` in `FinanceManager.Web/Services/SecurityHeadersPolicy.cs` entfernt.
- Integrations- oder Header-Tests für die finale CSP sind zu ergänzen.
- Browser- oder E2E-Nachweise sind für mindestens die unter „Funktionale Anforderungen“ genannten Abläufe zu ergänzen oder vorhandene Tests entsprechend zu erweitern.
- Browser-Konsole beziehungsweise CSP-Verletzungsberichte dieser Läufe sind auszuwerten.

### 7.7 Visuelle Regression und Browsermatrix

- Vor der Migration sind repräsentative visuelle Baselines für die größten Cluster und die LoadingBar festzulegen.
- Nach der Migration sind bewusst dokumentierte Abweichungen von unbeabsichtigten Layoutänderungen zu trennen.
- Chromium/Edge, Firefox und WebKit sind zu prüfen.
- Falls die vorhandene Playwright-Infrastruktur nicht alle drei Browserfamilien automatisiert abdeckt, ist vor Implementierungsbeginn festzulegen, ob sie erweitert wird oder welche dokumentierten manuellen Nachweise als gleichwertige Evidenz gelten.

### 7.8 Dokumentation und Rollout

- `Docs/maintenance/security-csp-inline-decision.md` ist nach dem Merge von #653 beziehungsweise am dann gültigen Dokumentationsort um den endgültigen Style-Entscheid zu ergänzen.
- Migrierte Mechanismen, verbleibende Einschränkungen und bewusst bereinigte visuelle Unterschiede sind zu dokumentieren.
- Wegen der breiten UI-Berührung erfolgt die Migration in reviewbaren, clusterweisen Schritten.
- Die Entfernung der Policy-Ausnahme erfolgt erst im letzten Schritt.

## 8. Akzeptanzkriterien

- [ ] Die finale erzwungene CSP der normalen Blazor-Surface enthält für `style-src` kein `'unsafe-inline'` mehr.
- [ ] Keine andere CSP-Direktive wie `style-src-attr` führt Inline-Styles funktional wieder ein.
- [ ] Produktives serverseitig oder durch produktive Komponenten gerendertes Markup der normalen Surface enthält keine Inline-`style`-Attribute und keine `<style>`-Elemente mehr.
- [ ] Der Nullbestand ist durch automatisierte Guards oder eine endgültige Null-Baseline abgesichert.
- [ ] RenderTree-Styles und in `AddMarkupContent` eingebettete Style-Attribute sind entfernt oder so umgebaut, dass sie kein blockiertes Inline-Style-Markup mehr erzeugen.
- [ ] Die LoadingBar funktioniert mit der finalen CSP und ohne produktives Inline-Style-Attribut; bestehende Verhaltenstests wurden angepasst und bestehen.
- [ ] Dynamische Visualisierungen zeigen Breiten, Positionen, Farben und Zustände weiterhin korrekt; bewusst bereinigte Unterschiede sind dokumentiert.
- [ ] Die Ratchet-Baseline wurde in jedem Migrationsschritt reduziert und endet bei null beziehungsweise wird durch einen Nullbestand-Test abgelöst.
- [ ] Neue Inline-Style-Vorkommen werden automatisiert verhindert.
- [ ] Integrations- oder Header-Tests belegen die finale CSP und verhindern eine versehentliche Wiedereinführung von `'unsafe-inline'`.
- [ ] Browser- oder E2E-Nachweise decken mindestens Login/Logout, Navigation, Listen-/Detailseiten, Quick-Edit, Ribbon-Aktionen, Upload/Download, Setup/Import, einen Bericht/Chart und die LoadingBar ab.
- [ ] In diesen Browser- oder E2E-Läufen treten keine unerwarteten CSP-Verletzungen auf.
- [ ] Chromium/Edge, Firefox und WebKit wurden mit der finalen Policy geprüft; Testausgaben, Konsolenprotokolle oder dokumentierte manuelle Nachweise belegen das Ergebnis je Browserfamilie.
- [ ] Visuelle Regressionstests oder Screenshot-Evidenz zeigen keine unbeabsichtigten Layoutänderungen.
- [ ] Bewusste visuelle Abweichungen sind einzeln benannt und begründet.
- [ ] `script-src` aus #653, die strengere Hilfe-CSP und die Entscheidung gegen `upgrade-insecure-requests` bleiben unverändert.
- [ ] Die Dokumentation beschreibt den finalen Style-CSP-Stand, die gewählten Migrationsmechanismen und etwaige verbleibende Einschränkungen eindeutig.

## 9. Offene Punkte und Entscheidungsbedarfe

- In welchem genauen Endzustand werden Inventur, Baseline und Guard-Tests durch #653 bereitgestellt, und stimmen die Zahlen 825 Vorkommen/65 Dateien auf dem dann aktuellen Branch noch?
- Wie ist „produktives serverseitiges Markup“ für Randfälle verbindlich abgegrenzt, insbesondere bei dynamisch gerenderten HTML-Fragmenten, Benutzer-/Admininhalten und nur indirekt eingebetteten Komponenten?
- Kann `msTools.Web.Blazor` paketseitig geändert und zeitnah aktualisiert werden, oder ist eine eigene LoadingBar der sicherere Weg?
- Welche dynamischen Style-Anwendungsfälle lassen sich auf endliche Zustandsklassen abbilden, und welche benötigen kontinuierliche Werte?
- Ist CSSOM-basiertes Setzen einzelner Style-Eigenschaften in allen Zielbrowsern mit der finalen CSP zulässig und ausreichend regressionssicher, oder muss auf generierte externe Stylesheets beziehungsweise vordefinierte Klassen ausgewichen werden?
- Wie wird die geforderte Browsermatrix Chromium/Edge, Firefox und WebKit technisch abgedeckt, wenn die vorhandene Playwright-Fixture aktuell primär Chromium/Edge startet?
- Welche Seiten/Komponenten bilden die minimale, aber repräsentative visuelle Regressionssuite?
- Ist eine zeitweise `Content-Security-Policy-Report-Only`-Phase als zusätzliche Beobachtung vor dem Enforcing gewünscht, ohne dass sie als Erfüllung des Ziels gilt?

## 10. Referenzen

- Issue #653: `security: CSP gegen Inline-Scripts härten oder Restrisiko dokumentieren`
- `Docs/maintenance/security-csp-inline-decision.md` (voraussichtlich erst nach Merge von #653 vorhanden)
- `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri/inventory/inline-artefakte.md` (voraussichtlich erst nach Merge von #653 vorhanden)
- `FinanceManager.Web/Services/SecurityHeadersPolicy.cs`
- `FinanceManager.Tests/Web/Security/CspInlineArtifactGuardTests.cs` (voraussichtlich erst nach Merge von #653 vorhanden)
- `FinanceManager.Tests/Web/Security/csp-inline-style-baseline.json` (voraussichtlich erst nach Merge von #653 vorhanden)

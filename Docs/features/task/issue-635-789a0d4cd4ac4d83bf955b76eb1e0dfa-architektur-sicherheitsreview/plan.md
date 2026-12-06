# Umsetzungsplan: Architektur- & Sicherheitsreview 2026-12

## Übersicht

Umgesetzt wird ein reproduzierbarer Architektur- und Sicherheitsreview der FinanceManager-Codebase auf Basis des Branches `task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` und des in der Bestandsaufnahme festgehaltenen Commits `527aaaf781d61a88420700bb7c82b80b93d5a912`. Das Ergebnis ist ausschließlich ein deutscher Markdown-Bericht unter `Docs/maintenance/`; Produktcode, Tests, Konfiguration und Automatisierung werden nicht verändert. Der Bewertungsstichtag ist der 2026-12-06.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein vollständiger, risikobasierter Review-Durchlauf über die bezeichnete Codebase-Momentaufnahme, bestehend aus Abhängigkeiten/Plattform, AuthN/AuthZ, Betrieb, Architektur/Wartbarkeit/Testbarkeit sowie Build-/CI-Sicherheitsautomatisierung. |
| Auslösende Ereignisse | GitHub-Issue #635 `Architektur- & Sicherheitsreview – 2026-12` und die aktuelle Lifecycle-Bearbeitung. Es handelt sich nicht um einen Endanwender-Laufzeitablauf. |
| Erwartete Wirkung | Der Bericht `Docs/maintenance/architecture-security-review-2026-12.md` ist im Repository vorhanden und enthält Bewertungsstichtag, geprüften Branch/Commit, die Liste der geprüften direkten und relevanten transitiven Paketversionen, Befunde mit Quellen, priorisierte Empfehlungen mit Pflichtfeldern sowie eine klare Trennung zwischen sofort sicherheitsrelevanten Maßnahmen und strategischer Modernisierung. Zusätzlich wird in Issue #635 ein kurzer Kommentar mit Verweis auf das Review-Dokument abgesetzt. |
| Umgang mit fehlenden Objekten | Vorherige Baseline: in `Docs/` und im Issue-Verlauf suchen und wiederverwenden; falls keine gefunden wird, als fehlende Baseline festhalten. Ergebnisdokument: neu erzeugen, keine vorhandene Datei überschreiben. Scan-Evidenz: vorhandene Inventory-Rohdaten primär wiederverwenden und nur bei Lücken gezielt erneuern. Deployment-Kontext: fehlende Informationen nicht ergänzen, sondern als Annahme/Bewertungslücke dokumentieren. Folge-Issues: nur issue-reif formulieren, nicht automatisch anlegen. |

### Getroffene Annahmen für den automatisierten Lauf

Da im automatisierten Lauf keine Rückfrage an den Anwender möglich ist, werden folgende Annahmen verbindlich für diesen Plan getroffen und im Bericht als solche kenntlich gemacht, soweit sie die Bewertung beeinflussen:

1. **Ergebnisumfang:** Als Repository-Artefakt wird nur der Analysebericht erstellt. Paketupdates, Quick Wins, Codeänderungen und Änderungen an Dependabot/CI werden ausdrücklich nicht umgesetzt. Der von der Anforderung ebenfalls geforderte kurze Issue-Kommentar mit Verweis auf den Bericht ist kein Repository-Artefakt, sondern ein Kommunikationsschritt am Ende der Umsetzung (siehe Umsetzungsschritt 11) und ist damit Bestandteil des Ergebnisumfangs.
2. **Ablageort und Sprache:** Der Bericht wird als deutsche Markdown-Datei `Docs/maintenance/architecture-security-review-2026-12.md` angelegt. `Docs/maintenance/` ist der passende Ort, weil dort bereits betriebs- und wartungsbezogene Verfahrensdokumente liegen.
3. **Aufwandsrahmen:** Es wird ein risikobasierter, zeitlich begrenzter Einzeldurchlauf ohne vollständige Code-Review-Tiefe durchgeführt; Tiefe wird dort erhöht, wo Inventory-Befunde ein erkennbares Sicherheits- oder Wartbarkeitsrisiko nahelegen.
4. **E2E-Testbarkeit:** Die E2E-Infrastruktur wird nur auf Ebene der vorhandenen Inventory-Fakten und ihrer Wartbarkeits-/Stabilitätsauswirkungen bewertet. Es erfolgt kein vollständiges Audit aller Playwright-Tests.
5. **Produktivbetrieb:** Reverse Proxy, TLS-Terminierung, Exposure und Update-Prozess werden nicht als bekannt unterstellt. Der Bericht trennt repo-belegte Fakten von deploymentabhängigen Risiken.
6. **Baseline:** Wenn kein früherer Review-Bericht gefunden wird, wird das als fehlende Baseline dokumentiert; es werden keine unbewiesenen Aussagen wie „neu seit dem letzten Review“ verwendet.

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Paketupdates oder sonstigen Quick Wins im selben Branch | Der Auftrag für diesen Lauf ist auf den Analysebericht begrenzt; Änderungen würden die Momentaufnahme vermischen und die Review-Abgrenzung verwässern. | bestätigt durch Auftragskontext 2026-12-06 |
| 2 | Keine Umsetzung von Verbesserungen an Dependabot, Renovate oder CI-Gates | Die Automatisierung wird nur bewertet; Umsetzung ist jeweils Inhalt möglicher Folge-Issues. | bestätigt durch Auftragskontext 2026-12-06 |
| 3 | Keine vollständige Re-Architektur und kein vollständiger Code-Review aller Komponenten | Im Issue ausdrücklich ausgeschlossen; der Review ist risikobasiert und stichprobenartig. | bestätigt durch Auftragskontext 2026-12-06 |
| 4 | Keine produktive Verhaltensänderung, keine UI-/Ribbon-/Backup-/Datenmodelländerung | Ergebnis ist ein Bericht; Produktcode und Benutzerflüsse bleiben unverändert. | bestätigt durch Auftragskontext 2026-12-06 |
| 5 | Keine automatische Erstellung von Folge-Issues | Empfehlungen werden issue-reif formuliert, das Anlegen ist ein separater späterer Schritt. | bestätigt durch Auftragskontext 2026-12-06 |
| 6 | Kein vollumfänglicher npm- oder GitHub-Actions-CVE-Scan | Primärer Paketscope sind NuGet inklusive transitiver und vendored Pakete; npm/Actions werden nur im Kontext der Build-/Release-Kette betrachtet. | bestätigt durch Auftragskontext 2026-12-06 |
| 7 | Keine Bewertung produktiver Infrastruktur über Repository- und dokumentierte Hinweise hinaus | Der tatsächliche Betrieb ist im Repository nicht vollständig belegt; fehlende Angaben werden als Bewertungslücke geführt. | bestätigt durch Auftragskontext 2026-12-06 |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|------------------|------------|
| Ablageort und Dateiname | `Docs/maintenance/architecture-security-review-2026-12.md` | `Docs/maintenance/` enthält bereits wartungsbezogene Prozessdokumente; eine eigene dateibasierte Momentaufnahme ist versionierbar, reviewbar und später als Baseline wiederverwendbar. |
| Berichtssprache und Struktur | Deutsch; feste Kapitel für Snapshot/Scope, Methode, Befunde je Themenblock, priorisierte Empfehlungen, sicherheitskritische vs. strategische Maßnahmen, Annahmen/Lücken und Evidenz | Entspricht der überwiegend deutschen Projektdokumentation und macht die Akzeptanzkriterien direkt prüfbar. |
| Evidenzstrategie | Vorhandene Inventory-Detaildokumente und Rohlogs als primäre Grundlage verwenden; gezielte Nachrecherche und ergänzende Scans nur für ungeklärte oder veraltete Punkte | Die Scans vom 2026-12-06 liegen bereits vor; unnötige Wiederholung vermeiden, ohne fehlende Belege als Tatsachen darzustellen. |
| Priorisierungsmodell | Vier Prioritäten `kritisch`, `hoch`, `mittel`, `niedrig`; Bewertung entlang Ausnutzbarkeit/Exposition, betroffener Komponente, tatsächlicher Nutzung, Vertrauensgrad des Befunds, Aufwand und Nutzen | Die Prioritäten sind im Issue vorgegeben; die zusätzlichen Bewertungsdimensionen machen die Einordnung nachvollziehbar und issue-reif. |
| Quellenpolitik | Jede sicherheits- oder versionsbezogene Empfehlung benötigt CVE/GitHub Advisory, Microsoft-Learn-/Release-Notes-Quelle, Paketquelle oder konkreten Repository-Nachweis | Verhindert unbelegte Vermutungen und ermöglicht spätere Verifikation am Stichtag. |
| Umgang mit unbekanntem Deployment | Risiken als „repo-belegt“, „deploymentabhängig“ oder „nicht bewertbar“ kennzeichnen | Reverse Proxy/TLS/Exposure sind nicht im Repository eindeutig belegt; eine pauschale Risikoaussage wäre unseriös. |
| Automatisierungsbewertung | Bestehende Mechanismen zuerst als vorhanden würdigen und nur tatsächliche Lücken/Fail-Verhalten/Zielbranch-/Gruppierungsfragen empfehlen | Dependabot, Security-Scan und wiederkehrende Review-Issues existieren bereits; der Bericht darf sie nicht fälschlich als fehlend einordnen. |

## Programmabläufe

### Snapshot- und Evidenzkonsolidierung

1. Den geprüften Branch, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` und Bewertungsstichtag 2026-12-06 aus `inventory.md` übernehmen.
2. In `Docs/` und im Verlauf von Issue #635 nach einer früheren Review-Baseline suchen; Ergebnis als „Baseline gefunden“ oder „keine Baseline gefunden“ festhalten.
3. Die Detailinventare `dependencies.md`, `auth.md`, `models.md`, `architektur.md`, `security-basics.md`, `betrieb.md`, `ci.md` und `tests.md` sowie die Rohlogs unter `inventory/test-results/` als Evidenzgrundlage konsolidieren. `models.md` liefert dabei insbesondere die Besitzbeziehungen der sicherheitsrelevanten Bestandsmodelle (`User`, `BackupRecord`, `Attachment`, `IpBlock`) für die Bewertung der serverseitigen Besitzprüfung.
4. Fehlende oder widersprüchliche Evidenz markieren und nur dort gezielt ergänzen, wo sie für eine belastbare Empfehlung erforderlich ist.

Beteiligte Artefakte: `inventory.md`, `inventory/*.md`, `inventory/test-results/nuget-vulnerable.log`, `inventory/test-results/nuget-outdated.log`, `inventory/test-results/nuget-deprecated.log`, `Docs/maintenance/architecture-security-review-2026-12.md`

### Abhängigkeits-, CVE- und Versionsbewertung

1. Direkte Paketreferenzen aus allen `*.csproj` mit den Ergebnissen des Vulnerability-, Outdated- und Deprecated-Scans abgleichen.
2. Transitive Befunde und die Aussage „keine anfälligen Pakete“ des Scans einordnen, ohne daraus eine allgemeine Sicherheitsgarantie abzuleiten.
3. Die gemischten Microsoft-Versionslinien `10.0.15`/`11.0.0`, die älteren `2.3.14`-Pakete, JWT/IdentityModel, Serilog, `Portable.BouncyCastle`, `PdfPig`, `itext`, `itext.bouncy-castle-adapter` und vendored `msTools.*`-Pakete bewerten.
4. Für relevante Pakete Pflegezustand, Ersatzprodukte, Breaking-Change-Risiko und tatsächliche Projektverwendung prüfen; offizielle Quellen oder Paket-/Projektquellen zitieren.
5. Befunde in sofort sicherheitsrelevante Maßnahmen und strategische Versionshygiene aufteilen.

Beteiligte Artefakte: `FinanceManager.*/*.csproj`, `NuGet.config`, `global.json`, `Directory.Build.props`, `external/`, `inventory/test-results/nuget-*.log`

### Authentifizierungs- und Autorisierungsreview

1. JWT-Schlüsselvalidierung, Tokenparameter, SecurityStamp-Prüfung, Refresh-Verhalten und Cookie-/Bearer-Zusammenspiel anhand der im Inventory benannten Klassen bewerten.
2. Passwort-Hashing, Lockout, Rate-Limits, Registrierungs-Gate und IP-Blockierung gegen aktuelle Empfehlungen einordnen.
3. Serverseitige Besitzprüfung anhand des `OwnerUserId`-Modells und stichprobenartiger Service-/Controller-Pfade bewerten; besonders prüfen, dass UserIds nicht aus Clientparametern verbindlich übernommen werden.
4. Besondere Endpunkte (`AttachmentsController.DownloadAsync`, `HealthController`, `SecurityTxtController`, Help-Endpunkte, MCP-PAT) gesondert einordnen.
5. Befunde mit konkreter Komponente, Quelle und priorisierter Empfehlung erfassen.

Beteiligte Klassen/Komponenten: `UserAuthService`, `JwtTokenService`, `JwtOptionsValidator`, `JwtTokenValidationParametersFactory`, `Pbkdf2IdentityPasswordHasher`, `UserAdminService`, `JwtRefreshMiddleware`, `JwtRefreshService`, `CircuitAuthTokenStore`, `CurrentUserService`, `AuthController`, `AttachmentsController`, `McpAuthHandler`, `ProgramExtensions`

### Betriebs-, Plattform- und Security-Basics-Review

1. ASP.NET Core, Blazor Server, .NET 10, EF Core 10 und SQLite gegen aktuelle Microsoft-Empfehlungen und Breaking-Changes-/Support-Informationen zum Stichtag einordnen.
2. HTTP-/HTTPS-/HSTS-/Forwarded-Headers-Konfiguration, `AllowedHosts`, Security-Header, CSP und CSRF-Header-Presence-Check bewerten.
3. Upload-, Backup- und Restore-Absicherung sowie relevante Größenlimits und Pfadbehandlung prüfen.
4. Logging, Secret-Handling, Health-Endpunkt, Hintergrundprozesse und Update-Konfiguration aus Betriebssicht einordnen.
5. OpenTelemetry/Metriken/Tracing nur als strategische Empfehlung mit getrennter Aufwand-/Nutzenbewertung behandeln, sofern keine akute Sicherheitslücke vorliegt.

Beteiligte Klassen/Komponenten: `ProgramExtensions`, `SecurityHeadersPolicy`, `CookieCsrfProtectionMiddleware`, `IpBlockMiddleware`, `AttachmentContentPolicy`, `BackupService`, `RequestLoggingMiddleware`, `FileLoggerProvider`, `appsettings*.json`

### Architektur-, Wartbarkeits- und Testbarkeitsstichprobe

1. Projektverweisrichtung und Schichtung `Shared` → `Domain` → `Application` → `Infrastructure`/`Web` grob bewerten.
2. Zentrale Erweiterungspunkte `ProgramExtensions` und `ServiceCollectionExtensions`, Hintergrundtasks und EF-Core-/SQLite-Nutzung auf Wartbarkeitsrisiken prüfen.
3. Das Nebeneinander von EF-Migrationen und `SchemaPatcher` sowie die Größe des Migrationssatzes einordnen.
4. Die vorhandene Testpyramide anhand der Inventory-Fakten bewerten; die E2E-Infrastruktur nur stichprobenartig im Hinblick auf Stabilität/Wartbarkeit berücksichtigen.
5. Keine vollständige Codequalitätsanalyse durchführen, sondern nur belegte, sicherheits- oder wartbarkeitsrelevante Beobachtungen in Empfehlungen überführen.

Beteiligte Klassen/Komponenten: `AppDbContext`, `SchemaPatcher`, `ServiceCollectionExtensions`, `ProgramExtensions`, `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`

### CI-/Automatisierungsbewertung

1. Dependabot-Konfiguration auf Zielbranch, Gruppierung, Ökosysteme und Ausschlüsse prüfen.
2. Die Composite Action `.github/actions/security-scan/action.yml` und ihre Verwendung in PR-/Staging-/Wochen-Workflows auf Wirksamkeit und Fail-Verhalten bewerten.
3. `weekly-nuget-review.yml` und `monthly-architecture-security-review.yml` als vorhandene Governance-Mechanismen einordnen.
4. Lücken oder Verbesserungen nur als Empfehlung formulieren; keine Workflow-Dateien ändern.

Beteiligte Artefakte: `.github/dependabot.yml`, `.github/actions/security-scan/action.yml`, `.github/workflows/security-scan.yml`, `.github/workflows/pr-staging-ci.yml`, `.github/workflows/staging-ci.yml`, `.github/workflows/weekly-nuget-review.yml`, `.github/workflows/monthly-architecture-security-review.yml`

### Berichtserstellung und Abnahme

1. Alle Befunde nach Themenblöcken strukturieren und jeweils Fakten, Bewertung, Quelle und Vertrauensgrad trennen.
2. Eine priorisierte Empfehlungsliste erstellen; jede Zeile enthält Priorität, Begründung, Komponente/Paket, Aufwand, Nutzen und Quelle/CVE bzw. Repository-Nachweis.
3. Die Empfehlungen eindeutig in „sofort sicherheitsrelevant“ und „strategische Modernisierung“ gruppieren.
4. Jede Empfehlung als issue-reifen Vorschlag mit konkretem Ergebnis und Abgrenzung formulieren.
5. Den Bericht gegen die Akzeptanzkriterien des Issues und diesen Plan prüfen, fehlende Pflichtangaben ergänzen und unbelegte Vermutungen entfernen oder ausdrücklich als Annahme kennzeichnen.

Beteiligte Artefakte: `Docs/maintenance/architecture-security-review-2026-12.md`, `requirement.md`, `inventory.md`, `inventory/*.md`

## Neue Klassen

Keine. Es wird keine Produkt- oder Testklasse angelegt; das einzige neue Artefakt ist das Markdown-Berichtsdokument.

## Änderungen an bestehenden Klassen

Keine. Bestehende Produkt-, Test-, Konfigurations- und Workflow-Klassen bzw. -Dateien werden nicht geändert.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Für Produktcode entstehen keine neuen Eingaben und daher keine neuen Validierungsregeln. Für das Ergebnisdokument gelten folgende inhaltliche Qualitätsregeln:

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| Bewertungsstichtag und Snapshot | Datum 2026-12-06, Branch und Commit müssen im Bericht eindeutig genannt sein. | Bericht ist nicht reproduzierbar und gilt als unvollständig. |
| Paket-/Versionsbefund | Betroffene Version, Quelle und tatsächliche bzw. nicht nachgewiesene Nutzung im Projekt müssen genannt werden. | Befund wird nicht als belastbare Empfehlung übernommen. |
| Empfehlung | Pflichtfelder: Priorität, Begründung, Komponente/Paket, grober Aufwand, Nutzen, Quelle/Beleg, Zuordnung sicherheitskritisch/strategisch. | Empfehlung ist nicht issue-reif und muss überarbeitet werden. |
| Quelle/Beleg | CVE, Advisory, Microsoft-/Paketdokumentation oder konkrete Repository-Stelle muss benannt sein. | Unbelegte Behauptung wird entfernt oder als Annahme gekennzeichnet. |
| Vergleiche zur Baseline | Aussagen wie „neu seit dem letzten Review“ nur bei gefundener Baseline. | Formulierung streichen und fehlende Baseline dokumentieren. |
| Deploymentabhängige Risiken | Klare Kennzeichnung als deploymentabhängig bzw. nicht abschließend bewertbar. | Keine endgültige Risikoaussage auf unbekannter Infrastruktur. |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Produktverhalten:** Keine bekannten Seiteneffekte, da keine Produktcode- oder Konfigurationsänderung erfolgt.
- **Dokumentationsdrift:** Der Bericht ist eine Momentaufnahme zum 2026-12-06; spätere Paket-/Empfehlungsänderungen können ihn veralten lassen. Der Stichtag und geprüfte Versionen müssen daher prominent stehen.
- **Externe Recherche:** Paket- und Sicherheitsinformationen können je nach Quelle unterschiedlich aktuell sein. Das Risiko wird durch Quellenangabe und Recherchedatum gemindert.
- **Unbekannter Produktivbetrieb:** Transport- und Exposure-Risiken können ohne Deployment-Informationen nur bedingt bewertet werden; der Bericht muss diese Grenze sichtbar machen.
- **Inventory-E2E-Stand:** Der E2E-Lauf war in der Bestandsaufnahme nicht abgeschlossen und enthielt mindestens einen Timeout-Fehlschlag. Dieser Befund darf nur als zum Aufnahmezeitpunkt beobachtete Instabilität/Ausführungslücke beschrieben werden, nicht als endgültige Testgesamtaussage.

Eine Datei `inventory/querschnitt.md` existiert nicht; daher ist keine Querschnittsliste zu übernehmen.

## Umsetzungsreihenfolge

1. **Baseline und Ablagekontext prüfen**
   - Voraussetzungen: `requirement.md`, `inventory.md`, vorhandene Struktur unter `Docs/maintenance/`; Zugriff auf Issue #635, sofern im Lauf verfügbar.
   - Beschreibung: Prüfen, ob ein früherer Review-Bericht oder eine vergleichbare Baseline existiert. Zielpfad `Docs/maintenance/architecture-security-review-2026-12.md` bestätigen und sicherstellen, dass keine vorhandene Datei überschrieben wird.

2. **Evidenzmatrix zu Abhängigkeiten erstellen**
   - Voraussetzungen: `inventory/dependencies.md`, `inventory/test-results/nuget-restore.log`, `inventory/test-results/nuget-vulnerable.log`, `inventory/test-results/nuget-outdated.log`, `inventory/test-results/nuget-deprecated.log`, alle `*.csproj`, `NuGet.config`, `external/`.
   - Beschreibung: Direkte Paketversionen, transitive Scan-Ergebnisse, verfügbare Updates, Deprecated-Status, lokale/vendored Pakete und Versionsmischungen in einer arbeitsinternen Matrix zusammenführen.

3. **Externe Paket- und Plattformrecherche durchführen**
   - Voraussetzungen: Evidenzmatrix aus Schritt 2; Zugriff auf offizielle Microsoft-/NuGet-/GitHub-/Projektquellen zum Recherchezeitpunkt.
   - Beschreibung: Für sicherheitsrelevante oder obsoleszenzverdächtige Pakete Quellen prüfen, insbesondere Microsoft-`10.0.x`/`11.0.x`, `Microsoft.AspNetCore.Identity`/`Mvc.Core 2.3.14`, JWT/IdentityModel, Serilog, `PdfPig`, `itext`, `Portable.BouncyCastle` und `msTools.*`. Quellen mit Datum und URL festhalten.

4. **Authentifizierung und Autorisierung bewerten**
   - Voraussetzungen: `inventory/auth.md`, `inventory/logic.md`, `inventory/interfaces.md`; die dort benannten Produktcode-Dateien liegen unverändert im geprüften Snapshot vor.
   - Beschreibung: JWT, SecurityStamp, Refresh, Cookie-Flags, PBKDF2, Lockout, Rate-Limiting, Registrierung, MCP-PAT und serverseitige Owner-Filter einordnen und priorisierbare Befunde formulieren.

5. **Security-Basics und Betrieb bewerten**
   - Voraussetzungen: `inventory/security-basics.md`, `inventory/betrieb.md`, `inventory/architektur.md`.
   - Beschreibung: Security-Header/CSP, HTTPS/HSTS, Forwarded Headers, AllowedHosts, Upload-/Backup-Validierung, Logging, Secret-Handling, Health-Endpunkt, Hintergrundprozesse und Updatekonfiguration bewerten. Deploymentabhängige Punkte ausdrücklich kennzeichnen.

6. **Architektur-, Wartbarkeits- und Testbarkeitsstichprobe bewerten**
   - Voraussetzungen: `inventory/architektur.md`, `inventory/tests.md`, `inventory/logic.md`.
   - Beschreibung: Schichtung, Projektverweisrichtung, EF-Migrationen/`SchemaPatcher`, Erweiterungspunkte, Service-Lebenszeiten und Testpyramide stichprobenartig einordnen. E2E nur auf Inventory-Ebene bewerten.

7. **CI- und Automatisierungsbewertung erstellen**
   - Voraussetzungen: `inventory/ci.md`, `.github/dependabot.yml`, `.github/actions/security-scan/action.yml`, relevante Workflow-Dateien.
   - Beschreibung: Vorhandene Dependabot-, Security-Scan-, CI-Gate- und Review-Issue-Automatisierung würdigen; nur tatsächliche Lücken als Empfehlungen formulieren.

8. **Befunde priorisieren und issue-reife Empfehlungen formulieren**
   - Voraussetzungen: Abgeschlossene Bewertungen aus den Schritten 2–7; festgelegtes Priorisierungsmodell.
   - Beschreibung: Befunde nach `kritisch`/`hoch`/`mittel`/`niedrig` einordnen, Pflichtfelder je Empfehlung ausfüllen und sicherheitskritische Maßnahmen von strategischer Modernisierung trennen.

9. **Review-Bericht schreiben**
   - Voraussetzungen: Vollständige priorisierte Empfehlungsliste aus Schritt 8; Zielpfad aus Schritt 1; keine Produktcode-Änderungen im Arbeitsstand.
   - Beschreibung: `Docs/maintenance/architecture-security-review-2026-12.md` mit allen Pflichtabschnitten, Quellen, Stichtag, Annahmen, Bewertungslücken und Evidenzverweisen erstellen. Pflichtbestandteil ist ein eigener, explizit benannter Berichtsabschnitt mit der Liste der geprüften direkten und relevanten transitiven Paketversionen (Paketname, geprüfte Version, direkt/transitiv/vendored, Quelle der Versionsfeststellung), damit dieses Akzeptanzkriterium bei der Abnahme direkt nachschlagbar ist.

10. **Bericht gegen Akzeptanzkriterien prüfen und bereinigen**
    - Voraussetzungen: Berichtsentwurf aus Schritt 9.
    - Beschreibung: Vollständigkeit der Pflichtfelder und Akzeptanzkriterien prüfen — insbesondere das Vorhandensein des eigenen Abschnitts mit der Liste der geprüften direkten und transitiven Paketversionen —, unbelegte Aussagen entfernen oder kennzeichnen, Verweise auf Inventory-/Rohdaten kontrollieren und `git diff --check` für die geänderte Dokumentation ausführen. Keine Produkt- oder Testcode-Ausführung erforderlich.

11. **Kurzen Kommentar in Issue #635 mit Verweis auf den Bericht absetzen** (Kommunikationsschritt)
    - Voraussetzungen: Bericht aus Schritt 9/10 ist final und im Branch committet; GitHub-Anbindung im Lauf verfügbar.
    - Beschreibung: Am Ende der Umsetzung setzt der ausführende SCM-Agent bzw. der orchestrierende Lifecycle-Prozess über die GitHub-Anbindung einen kurzen Kommentar in Issue #635, der auf das Review-Dokument `Docs/maintenance/architecture-security-review-2026-12.md` verweist. Der Kommentar ist bewusst knapp zu halten (Verweis auf Berichtspfad und Kernergebnis in einem Satz); er ersetzt nicht den Bericht und erzeugt keine Folge-Issues. Ist die GitHub-Anbindung im Lauf nicht verfügbar, wird dies als Restaufgabe im Abschlussbericht des Laufs vermerkt statt den Kommentar stillschweigend auszulassen.

## Tests

### Neue Tests

Keine neuen Produkt- oder Testcode-Tests. Die Anforderung erzeugt ein reines Dokumentationsartefakt ohne Verhaltensänderung. Die inhaltliche Abnahme erfolgt über die Validierungsregeln und Akzeptanzszenarien dieses Plans sowie die manuelle Vollständigkeitsprüfung des Berichts.

### Betroffene bestehende Tests

Keine.

### E2E-Tests (primärer Funktionsnachweis)

Keine E2E-Tests erforderlich. Die Anforderung berührt keinen über UI oder Nutzeraktion erreichbaren Benutzerfluss, verändert keine Seite, keinen Dialog, keine API und kein Laufzeitverhalten. Der einzige sichtbare Ergebnisgegenstand ist ein Markdown-Dokument im Repository; dafür ist ein browserbasierter E2E-Test nicht geeignet. Die in der Inventory beobachtete E2E-Instabilität ist Review-Eingangsmaterial, aber keine neue Testanforderung dieser Umsetzung.

Angepasste bestehende E2E-Tests: Keine.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: vollständiger Review-Bericht inkl. Issue-Kommentar | Lifecycle-Implementierung zu Issue #635 | Inventory und Scan-Rohdaten sind vorhanden; Bericht existiert noch nicht; Issue #635 ist über die GitHub-Anbindung erreichbar | Snapshot übernehmen, Baseline suchen, Themenblöcke bewerten, Quellen recherchieren, Empfehlungen priorisieren, Bericht schreiben und prüfen, kurzen Issue-Kommentar mit Verweis absetzen | `Docs/maintenance/architecture-security-review-2026-12.md` enthält Stichtag 2026-12-06, Branch/Commit, einen eigenen Abschnitt mit der Liste der geprüften direkten und relevanten transitiven Paketversionen, CVE-/Versionsbefunde, Auth-/Betriebs-/Architektur-/CI-Bewertung und eine vollständige priorisierte Empfehlungsliste; in Issue #635 existiert ein kurzer Kommentar mit Verweis auf den Bericht | Manuelle Dokumentenprüfung gegen die Pflichtfelder; `git diff` zeigt nur Dokumentationsänderungen; Kommentar in Issue #635 sichtbar |
| 2 | Keine frühere Baseline auffindbar | Baseline-Suche im Implementierungslauf | Kein vorheriger Review-Bericht in `Docs/` oder Issue-Verlauf nachweisbar | Suche durchführen, Ergebnis dokumentieren, Vergleichsformulierungen vermeiden | Bericht benennt ausdrücklich „keine Baseline gefunden“ und enthält keine unbewiesenen „neu seit“-Aussagen | Abschnitt zu Methode/Baseline im Bericht |
| 3 | Deployment-Kontext unbekannt | Bewertung von HTTPS, Reverse Proxy, TLS und Exposure | Repository enthält nur Kestrel-/Forwarded-Headers-/AllowedHosts-Konfiguration, aber keine verbindliche Betriebsbeschreibung | Repo-Fakten bewerten, fehlende Infrastrukturinformationen als Bewertungslücke markieren, Risiken bedingt formulieren | Transport-/Exposure-Empfehlungen sind als deploymentabhängig gekennzeichnet statt als gesicherte produktive Schwachstelle | Bericht enthält Annahmen-/Lückenabschnitt und entsprechende Kennzeichnung je Befund |
| 4 | Vulnerability-Scan meldet keine anfälligen Pakete | Auswertung von `nuget-vulnerable.log` | Scan vom 2026-12-06 meldet keine anfälligen Pakete | Scanergebnis zitieren, Grenzen des Scans erläutern, trotzdem Obsoleszenz-, Versionskonsistenz- und Pflegezustandsthemen prüfen | Bericht behauptet keine absolute Sicherheit, sondern unterscheidet CVE-Befundlage, Scan-Grenzen und Modernisierungsrisiken | Abschnitt Abhängigkeiten/CVEs im Bericht |
| 5 | Inventory-Evidenz ist unvollständig oder veraltet | Verarbeitung der Scan-/Testnachweise | E2E-Lauf war bei Inventory nicht abgeschlossen; einzelne externe Informationen fehlen | Nur belastbare Fakten übernehmen, gezielte ergänzende Recherche durchführen, nicht auflösbare Lücken dokumentieren | Der Bericht trennt belegte Fakten, Annahmen und nicht abschließend bewertbare Punkte | Evidenz-/Quellenverweise und Lückenabschnitt im Bericht |
| 6 | Scope-Schutz: keine Quick Wins | Versuch, ein kleines Paketupdate als naheliegende Maßnahme umzusetzen | Verfügbare Updates sind im Outdated-Scan erkennbar | Updates ausschließlich als Empfehlungen mit Aufwand/Nutzen formulieren; keine `*.csproj`- oder Workflow-Änderung vornehmen | Der Pull Request enthält kein Paketupdate und keine Automatisierungsänderung; Empfehlungen sind stattdessen issue-reif im Bericht | `git diff --name-only` zeigt keine Produkt-, Projekt- oder Workflow-Dateien |

## Offene Punkte

Keine. Die im Ausgangsmaterial offenen Scope-Fragen wurden für diesen automatisierten Lauf durch die oben dokumentierten Annahmen entschieden oder als im Bericht zu dokumentierende Bewertungslücken eingeordnet.

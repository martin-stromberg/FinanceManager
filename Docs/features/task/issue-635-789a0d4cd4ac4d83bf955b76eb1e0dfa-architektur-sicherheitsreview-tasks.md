# Tasks: Architektur- & Sicherheitsreview 2026-12

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Analysevorbereitung | Frühere Architektur-/Sicherheitsreview-Baseline in `Docs/` suchen und Ergebnis festhalten | Erledigt | Kein direkter Test |
| 2 | Analysevorbereitung | Issue-Verlauf zu #635 auf vorhandene Baseline oder zusätzliche Vorgaben prüfen, sofern Zugriff verfügbar ist | Erledigt | Kein direkter Test |
| 3 | Analysevorbereitung | Zielpfad `Docs/maintenance/architecture-security-review-2026-12.md` auf Kollisionen prüfen | Erledigt | Kein direkter Test |
| 4 | Abhängigkeiten | Direkte Paketversionen aller `*.csproj` mit `nuget-vulnerable.log` abgleichen | Erledigt | Kein direkter Test |
| 5 | Abhängigkeiten | Direkte Paketversionen aller `*.csproj` mit `nuget-outdated.log` und `nuget-deprecated.log` abgleichen | Erledigt | Kein direkter Test |
| 6 | Abhängigkeiten | Versionsmischungen der Microsoft-/System-Pakete einschließlich `10.0.15`, `11.0.0` und `2.3.14` bewerten | Erledigt | Kein direkter Test |
| 7 | Abhängigkeiten | `Portable.BouncyCastle`, `PdfPig`, `itext` und `itext.bouncy-castle-adapter` auf Pflegezustand, Nutzung und Ersatzbedarf bewerten | Erledigt | Kein direkter Test |
| 8 | Abhängigkeiten | Vendored `msTools.*`-Pakete und lokale Paketquellen hinsichtlich Aktualisierungs- und Lieferkettenrisiko bewerten | Erledigt | Kein direkter Test |
| 9 | Plattformrecherche | Aktuelle Microsoft-Empfehlungen und Support-/Breaking-Change-Informationen zu .NET 10, ASP.NET Core, Blazor Server und EF Core 10 zum Stichtag recherchieren | Erledigt | Kein direkter Test |
| 10 | Authentifizierung | JWT-Schlüsselvalidierung, Tokenparameter, SecurityStamp-Prüfung und Refresh-Verhalten bewerten | Erledigt | Kein direkter Test |
| 11 | Authentifizierung | Cookie-/Bearer-Zusammenspiel, Cookie-Flags, CSRF-Ansatz und Circuit-Tokenübergabe bewerten | Erledigt | Kein direkter Test |
| 12 | Authentifizierung | PBKDF2-Parameter, Passwort-Policy, Lockout, Rate-Limits, Registrierungs-Gate und IP-Blockierung bewerten | Erledigt | Kein direkter Test |
| 13 | Autorisierung | Serverseitige `OwnerUserId`-Filter und die Behandlung benutzerbezogener IDs an stichprobenartigen Controllern/Services bewerten | Erledigt | Kein direkter Test |
| 14 | Autorisierung | Sonderendpunkte `AttachmentsController.DownloadAsync`, `HealthController`, `SecurityTxtController`, Help-Endpunkte und MCP-PAT einordnen | Erledigt | Kein direkter Test |
| 15 | Betrieb und Security-Basics | HTTPS/HSTS, Kestrel-Binding, Forwarded Headers, `AllowedHosts` und deploymentabhängige Transportrisiken bewerten | Erledigt | Kein direkter Test |
| 16 | Betrieb und Security-Basics | Security-Header und CSP einschließlich `'unsafe-inline'` bewerten | Erledigt | Kein direkter Test |
| 17 | Betrieb und Security-Basics | Upload-, Backup- und Restore-Absicherung inklusive Limits, ZIP-Validierung und Pfadbehandlung bewerten | Erledigt | Kein direkter Test |
| 18 | Betrieb und Security-Basics | Logging, Secret-Handling, Health-Endpunkt, Hintergrundprozesse und Updatekonfiguration bewerten | Erledigt | Kein direkter Test |
| 19 | Architektur und Wartbarkeit | Schichtung und Projektverweisrichtung der Produktivprojekte bewerten | Erledigt | Kein direkter Test |
| 20 | Architektur und Wartbarkeit | EF-Migrationen, `SchemaPatcher` und SQLite-/DbContext-Registrierung auf Wartbarkeitsrisiken bewerten | Erledigt | Kein direkter Test |
| 21 | Architektur und Wartbarkeit | Zentrale Erweiterungspunkte `ProgramExtensions` und `ServiceCollectionExtensions` sowie Hintergrundtask-Orchestrierung stichprobenartig bewerten | Erledigt | Kein direkter Test |
| 22 | Testbarkeit | Testpyramide aus Unit-/Integrations-/E2E-Tests anhand der Inventory-Fakten einordnen | Erledigt | Kein direkter Test |
| 23 | Testbarkeit | Beobachtete E2E-Ausführungslücke und Timeout-Befund als Wartbarkeits-/Stabilitätsrisiko einordnen, ohne ein vollständiges E2E-Audit durchzuführen | Erledigt | Kein direkter Test |
| 24 | CI und Automatisierung | Dependabot-Konfiguration auf Zielbranch, Gruppierung, Ökosysteme und Ausschlüsse bewerten | Erledigt | Kein direkter Test |
| 25 | CI und Automatisierung | Security-Scan-Composite-Action und deren Verwendung in PR-, Staging- und Wochenworkflow auf Wirksamkeit und Fail-Verhalten bewerten | Erledigt | Kein direkter Test |
| 26 | CI und Automatisierung | `weekly-nuget-review.yml` und `monthly-architecture-security-review.yml` als Governance-Mechanismen einordnen | Erledigt | Kein direkter Test |
| 27 | Priorisierung | Alle Befunde nach `kritisch`/`hoch`/`mittel`/`niedrig` priorisieren und mit Begründung versehen | Erledigt | Kein direkter Test |
| 28 | Priorisierung | Empfehlungen eindeutig in sofort sicherheitsrelevante Maßnahmen und strategische Modernisierung trennen | Erledigt | Kein direkter Test |
| 29 | Priorisierung | Jede Empfehlung mit Komponente/Paket, Aufwand, Nutzen und Quelle/CVE bzw. Repository-Nachweis issue-reif formulieren | Erledigt | Kein direkter Test |
| 30 | Bericht | Berichtsgerüst mit Snapshot, Scope, Methode, Themenblöcken, Empfehlungen, Annahmen/Lücken und Evidenz erstellen | Erledigt | Kein direkter Test |
| 31 | Bericht | `Docs/maintenance/architecture-security-review-2026-12.md` vollständig auf Deutsch ausformulieren | Erledigt | Kein direkter Test |
| 32 | Qualitätssicherung | Bericht gegen die Pflichtfelder und Akzeptanzkriterien aus Issue #635 prüfen | Erledigt | Kein direkter Test |
| 33 | Qualitätssicherung | Unbelegte Aussagen entfernen oder als Annahme/Bewertungslücke kennzeichnen | Erledigt | Kein direkter Test |
| 34 | Qualitätssicherung | Quellen- und Evidenzverweise im Bericht auf Vollständigkeit und Nachvollziehbarkeit prüfen | Erledigt | Kein direkter Test |
| 35 | Qualitätssicherung | `git diff --check` für die Dokumentationsänderung ausführen und sicherstellen, dass keine Produkt-, Projekt- oder Workflow-Dateien geändert wurden | Erledigt | Kein direkter Test |
| 36 | Kommunikation | Kurzen Kommentar in Issue #635 mit Verweis auf den Bericht absetzen (Umsetzungsschritt 11; obliegt laut Plan dem orchestrierenden Lifecycle-Prozess nach dem Commit) | Offen | Kein direkter Test |

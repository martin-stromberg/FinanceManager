# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory.md und Docs/maintenance/architecture-security-review-2026-12.md (Evidenzverweise)

- **Vollständigkeit des Diffs / Nachvollziehbarkeit** — Die committete Dokumentation verlinkt und zitiert Scan-/Test-Rohlogs unter `inventory/test-results/`, diese Dateien sind aber nicht Teil des Branches. `git ls-tree -r --name-only HEAD Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results` liefert 0 Dateien; die vorhandenen lokalen Logs werden durch `.gitignore:107` (`*.log`) ignoriert. Betroffen sind unter anderem die Markdown-Links in `inventory.md:74-78` und `inventory/dependencies.md:91-94`, die Testnachweise in `inventory/tests.md` sowie die Evidenzangaben im Hauptbericht (`Docs/maintenance/architecture-security-review-2026-12.md:130`, `261`, `266`, besonders `282`). In einem frischen Clone oder im PR sind diese Belege daher nicht erreichbar, obwohl der Bericht sie als repository-interne Evidenz benennt.

  Empfehlung: Entweder die für die Nachvollziehbarkeit erforderlichen Rohlogs ausnahmsweise mit `git add -f` einchecken (mindestens `nuget-*.log` und `e2e.log`) oder die Verweise konsequent entfernen bzw. nicht als Links/Evidenzpfade formulieren und stattdessen Kommando, Stichtag und wesentliche Ergebnisse vollständig in den Markdown-Dateien dokumentieren. Die Entscheidung sollte mit der Anforderung in `requirement.md` abgestimmt sein, umfangreiche Rohdaten nur bei Bedarf einzuchecken; dann aber keine toten Links hinterlassen.

### Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/security-basics.md und inventory/betrieb.md

- **Konsistenz / Faktengenauigkeit** — Die Inventory behauptet an zwei Stellen fälschlich eine Serilog-Nutzung: `security-basics.md:69` („Serilog ist für Konsole und optional Datei-Logging konfiguriert") und `betrieb.md:28` („Serilog wird über `builder.ConfigureLogging()` eingerichtet"). Der geprüfte Code richtet dagegen in `FinanceManager.Web/ProgramExtensions.cs:64-76` ausschließlich `Microsoft.Extensions.Logging` mit Konsole und dem eigenen `FileLoggerProvider` ein; eine Suche nach `using Serilog` bzw. Serilog-Aufrufen in `FinanceManager.Web`, `FinanceManager.Infrastructure` und `FinanceManager.Application` liefert keine Treffer. Der Hauptbericht beschreibt diese Tatsache bereits korrekt (`architecture-security-review-2026-12.md:183`: Serilog-Pakete sind ungenutzt), wodurch die Inventory dem eigenen Endbericht widerspricht.

  Empfehlung: Die beiden Inventory-Aussagen auf `Microsoft.Extensions.Logging` plus eigenen `FileLoggerProvider` korrigieren und die Serilog-Pakete dort ebenfalls als lediglich referenziert/ungenutzt beschreiben.

### Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/logic.md

- **Abnahmevorgabe / Whitespace-Fehler** — `inventory/logic.md:16` enthält zwei abschließende Leerzeichen. `git diff --check $(git merge-base HEAD origin/staging) HEAD` schlägt deshalb mit einem `trailing whitespace`-Fund fehl. Der Plan verlangt in Umsetzungsschritt 10 ausdrücklich die Ausführung von `git diff --check`; die Tasks-Datei markiert diese Qualitätssicherung als erledigt.

  Empfehlung: Die abschließenden Leerzeichen entfernen oder den gewünschten Markdown-Zeilenumbruch ohne trailing whitespace ausdrücken und `git diff --check` erneut fehlerfrei ausführen.

## Verifikation der Alt-Befunde aus Iteration 1

Beide Alt-Befunde sind aufgelöst:

1. **Review-Bericht committet:** `git log --oneline -3` zeigt `ad2f2390 review: Architektur- und Sicherheitsreview 2026-12 durchgeführt (Issue #635)` als neuesten Commit. `git diff --name-only $(git merge-base HEAD origin/staging) HEAD` enthält `Docs/maintenance/architecture-security-review-2026-12.md` ausdrücklich. Der ursprüngliche Zustand „Bericht nur untracked" ist damit behoben. Der zu Beginn dieser Iteration sichtbare Arbeitsstatus (`review-code.md`/`review.md` gelöscht, daneben `review-code.1.md`/`review.1.md` untracked) ist die vom Prozess vorgesehene Archivierung der Voriteration und ändert nichts an dieser Feststellung.
2. **Tasks-Datei-Duplikat synchronisiert:** Die flache Datei `Docs/features/task-issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md` und die verschachtelte Datei `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md` haben im Commit denselben Inhalt (jeweils 6272 Bytes, identischer SHA-256 `654e66518b77517fb023d43dab456e445dc91efb0f15043d95469b367902c9d3`). Der widersprüchliche Bearbeitungsstand ist damit behoben.

## Gesamtdiff

Der committete Diff gegen `origin/staging` (Merge-Base `527aaaf7`, Branch-Basis laut Reflog `origin/staging`) enthält ausschließlich neu hinzugefügte Markdown-Dateien unter `Docs/`; keine Produktcode-, Projekt-, Workflow- oder Konfigurationsdatei wurde geändert. `git diff --name-status` zeigt für alle Dateien den Status `A`. Eine Ausnahme bildet der oben genannte Whitespace-Fehler in einer dieser Markdown-Dateien.

## Verifikation des Berichts: Stichproben gegen den Code

Mindestens fünf Belege sollten stichprobenartig geprüft werden; tatsächlich wurden zehn geprüft. Alle waren im Produktcode bzw. in der Konfiguration zutreffend:

| Behauptung im Bericht | Ergebnis |
|---|---|
| JWT-Validierung prüft Issuer, Audience, Lifetime und Signing Key; `ClockSkew` beträgt 10 Sekunden | Bestätigt in `FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs:35-45` |
| PBKDF2-HMACSHA256 verwendet 100.000 Iterationen und speichert die Iterationszahl im Hash | Bestätigt in `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs:38`, `52-54` sowie Verifikation ab `:67` |
| CSP erlaubt `'unsafe-inline'` für Scripts und Styles | Bestätigt in `FinanceManager.Web/Services/SecurityHeadersPolicy.cs:12-14` |
| Login-Endpunkt besitzt kein Rate-Limiting-Attribut, Registrierung dagegen `AuthSensitive`; Cookie verwendet `Secure = Request.IsHttps` und `SameSite=Lax` | Bestätigt in `FinanceManager.Web/Controllers/AuthController.cs:51-52`, `70-78`, `97-99` |
| Produktivkonfiguration bindet Kestrel an `http://*:5003`, setzt `Updates.Enabled=false` und `AllowedHosts="*"` | Bestätigt in `FinanceManager.Web/appsettings.Production.json:10-15`, `36-53` |
| Einzige gefundene Produktivcode-Nutzung von itext ist `using iText.StyledXmlParser.Jsoup.Nodes;` in `SetupImportService.cs:16`; Paketreferenzen stehen in `FinanceManager.Infrastructure.csproj:22-23` | Bestätigt per Quellcodesuche und Projektdatei |
| Sechs Serilog-Pakete sind referenziert (`FinanceManager.Web.csproj:76-81`), aber keine Serilog-Nutzung existiert im Produktivcode | Bestätigt; diese Tatsache begründet zugleich den oben genannten Widerspruch in der Inventory |
| Forwarded-Headers werden nur nach explizit geleerten und konfiguriert befüllten `KnownProxies`/`KnownIPNetworks` honoriert | Bestätigt in `FinanceManager.Web/ProgramExtensions.cs:655-689` |
| Beim Start laufen `db.Database.Migrate()` und anschließend `SchemaPatcher.RunPostMigrationPatches` | Bestätigt in `FinanceManager.Web/ProgramExtensions.cs:849-860` |
| Dependabot schließt `msTools.*` aus; `global.json` pinnt kein SDK | Bestätigt in `.github/dependabot.yml:43-57` und `global.json` |

## Hinweise ohne eigenen Befund

- Der Hauptbericht ist als Momentaufnahme zum Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` konsistent datiert. Da dieser Branch selbst nur Dokumentation hinzufügt, bleibt der Produktcode dieses Snapshots unverändert prüfbar.
- Die priorisierten Empfehlungen sind intern stimmig gezählt: S-1 bis S-6 und M-1 bis M-13 entsprechen der Übersicht in Abschnitt 8.3.
- Die open verbleibende Aufgabe 36 (Issue-Kommentar) ist in beiden synchronisierten Tasks-Dateien gleichermaßen als `Offen` markiert. Das ist ein noch ausstehender Kommunikationsschritt außerhalb des Repository-Diffs und wurde nicht als Code-Review-Befund gewertet.

## Geprüfte Dateien

Geänderte/neue Dateien des Branch-Diffs:

- `Docs/maintenance/architecture-security-review-2026-12.md`
- `Docs/features/task-issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview-tasks.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/architektur.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/auth.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/betrieb.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/ci.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/dependencies.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/interfaces.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/logic.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/models.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/security-basics.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/tests.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan-check.1.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan-check.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/requirement.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-code.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-usability.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/test-results.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/todo.md`

Zusätzlich als Kontext der zweiten Iteration gelesen:

- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-code.1.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review.1.md`

Gegenprobe im Produktcode bzw. in Konfiguration/Automatisierung (nur gelesen, nicht geändert):

- `FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs`
- `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs`
- `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj`
- `FinanceManager.Web/Services/SecurityHeadersPolicy.cs`
- `FinanceManager.Web/Controllers/AuthController.cs`
- `FinanceManager.Web/Program.cs`
- `FinanceManager.Web/ProgramExtensions.cs`
- `FinanceManager.Web/appsettings.json`
- `FinanceManager.Web/appsettings.Production.json`
- `FinanceManager.Web/FinanceManager.Web.csproj`
- `.github/dependabot.yml`
- `global.json`

# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

## Befunde

### Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/nuget-outdated.log

- **Abnahmevorgabe / Whitespace-Fehler** — Die nachträglich force-addierten Rohlogs erfüllen die geforderte `git diff --check`-Prüfung nicht: `nuget-outdated.log` enthält 64 Zeilen mit abschließendem Whitespace (Zeilen 13-96, darunter beispielsweise 13-28, 34-36, 61-76 und 80-96). `git diff --check origin/staging...HEAD` schlägt daher weiterhin mit zahlreichen `trailing whitespace`-Meldungen fehl. Ein bereichsloses `git diff --check` ist hier keine ausreichende Branch-Abnahme, weil es nur den Arbeitsstand gegen den Index prüft und bereits committete Änderungen nicht erfasst. Der ursprüngliche Befund in `inventory/logic.md` ist zwar behoben, die im Plan geforderte Gesamtprüfung (Umsetzungsschritt 10; Tasks-Datei Aufgabe 35) ist im finalen Branch dennoch nicht erfüllt.

  Empfehlung: Die Whitespace-Problematik nicht stillschweigend als Ausnahme stehen lassen. Entweder die Ausgaben vor dem Einchecken whitespace-normalisieren und diese Normalisierung in der Inventory knapp vermerken, oder — besser für unveränderte Rohdaten — eine bewusste, lokal begrenzte Git-Whitespace-Ausnahme für die Evidenzdateien einführen, etwa `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/.gitattributes` mit `*.log whitespace=-blank-at-eol`. Danach `git diff --check origin/staging...HEAD` erneut nachweisbar fehlerfrei ausführen.

### Docs/maintenance/architecture-security-review-2026-12.md

- **Konsistenz / Nachvollziehbarkeit** — Der Hauptbericht nennt die repository-interne Evidenz in Zeile 13 und Zeile 282 mit klein geschriebenem Pfadpräfix `Docs/features/...`. Im Git-Index existiert jedoch ausschließlich der groß geschriebene Pfad `Docs/features/...` (`git ls-files` zählt 0 Einträge unter `docs/`, aber über 1000 unter `Docs/`). Git-Pfadangaben sind case-sensitiv; auf Linux oder bei exakten `git ls-files`/`git show`-Abfragen wirken die Evidenzpfade dadurch nicht vorhanden. Das ist besonders relevant, weil die Nachvollziehbarkeit der Scan-Rohlogs ein zentraler Bestandteil dieses Berichts ist.

  Empfehlung: Im Hauptbericht die tatsächliche Repository-Schreibweise `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/` verwenden (insbesondere Zeilen 13 und 282) und künftige Evidenzverweise case-sensitiv gegen `git ls-files` prüfen.

## Verifikation der Alt-Befunde aus Iteration 2

1. **Evidenz-Rohlogs versioniert:** Fachlich erfüllt. `git ls-files "Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/"` listet alle sechs erwarteten Dateien: `build-unit-integration.log`, `e2e.log`, `nuget-deprecated.log`, `nuget-outdated.log`, `nuget-restore.log` und `nuget-vulnerable.log`. Die vom Aufruf wörtlich genannte klein geschriebene Pfadvariante `docs/...` liefert wegen der Case-Sensitivität von Git keine Treffer; die Dateien sind aber unter der tatsächlichen Repository-Schreibweise `Docs/...` eindeutig versioniert.
2. **Serilog-Falschaussagen korrigiert:** Erfüllt. `inventory/security-basics.md:69` und `inventory/betrieb.md:28` beschreiben jetzt `Microsoft.Extensions.Logging` mit Konsole und eigenem File-Logger sowie die referenzierten, aber ungenutzten Serilog-Pakete. Die Gegenprobe bestätigt `ConfigureLogging` in `FinanceManager.Web/ProgramExtensions.cs:64-76` mit `ClearProviders`, `AddConfiguration`, `AddConsole` und `AddFile`; eine Suche nach `Serilog` in den Produktivprojekten findet nur die Paketreferenzen in `FinanceManager.Web/FinanceManager.Web.csproj:76-81`, keine Code-Nutzung.
3. **Trailing Whitespace in `inventory/logic.md` entfernt:** Der benannte Einzelbefund ist behoben; `inventory/logic.md` enthält keinen trailing whitespace mehr. Die geforderte Gesamtprüfung ist jedoch wegen des ersten oben genannten neuen Befunds in `nuget-outdated.log` weiterhin nicht bestanden.

## Gesamtdiff

Der committete Diff gegen `origin/staging` (Merge-Base `527aaaf781d61a88420700bb7c82b80b93d5a912`) enthält ausschließlich Dateien unter `Docs/`: 25 Markdown-Dateien und sechs `.log`-Evidenzdateien. Es wurden keine Produktcode-, Testcode-, Projekt-, Workflow- oder Konfigurationsdateien geändert. Damit ist der Branch weiterhin ein Docs-only-Branch im fachlichen Sinn; die `.log`-Dateien sind jedoch keine Markdown-Artefakte und müssen bei der Whitespace-Abnahme berücksichtigt werden.

## Stichproben-Verifikation des Hauptberichts

Die folgenden Belege wurden erneut gegen den unveränderten Produktcode geprüft und waren zutreffend:

| Behauptung im Bericht | Ergebnis |
|---|---|
| JWT-Validierung prüft Issuer, Audience, Lifetime und Signing Key; `ClockSkew` beträgt 10 Sekunden | Bestätigt in `FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs:35-45` |
| PBKDF2-HMACSHA256 verwendet 100.000 Iterationen und speichert die Iterationszahl im Hash-Format | Bestätigt in `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs:38`, `52-58` |
| CSP erlaubt `'unsafe-inline'` für Scripts und Styles; Login hat kein Rate-Limiting-Attribut, Registrierung dagegen `AuthSensitive` | Bestätigt in `FinanceManager.Web/Services/SecurityHeadersPolicy.cs:8-14` und `FinanceManager.Web/Controllers/AuthController.cs:51-52`, `97-99` |
| Serilog ist nur referenziert, nicht verwendet | Bestätigt durch `FinanceManager.Web/ProgramExtensions.cs:64-76` und Quellcodesuche; Treffer nur in `FinanceManager.Web/FinanceManager.Web.csproj:76-81` |

## Hinweise ohne eigenen Befund

- Die in `review.md`, `review-usability.md` und `test-results.md` enthaltenen Formulierungen zum jeweils früheren Arbeitsstand wurden als zeitbezogene Lifecycle-Protokolle gelesen und nicht als zusätzliche Produktartefakt-Befunde gewertet.
- Die offene Aufgabe 36 (Issue-Kommentar) ist ein Kommunikationsschritt außerhalb dieses Code-Reviews.
- Die große `build-unit-integration.log` wurde als Rohprotokoll nicht Zeile für Zeile fachlich bewertet; relevante Endzusammenfassungen und Suchmuster wurden geprüft. Sie enthält keine erkennbaren privaten Schlüssel oder produktiven Zugangsdaten; Treffer zu Passwort/Token betreffen Testausgaben ohne Secret-Material.

## Geprüfte Dateien

Geänderte/neue Dateien des Branch-Diffs:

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
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/build-unit-integration.log`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/e2e.log`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/nuget-deprecated.log`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/nuget-outdated.log`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/nuget-restore.log`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/test-results/nuget-vulnerable.log`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/inventory/tests.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan-check.1.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan-check.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/plan.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/requirement.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-code.1.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-code.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-usability.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review.1.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/test-results.md`
- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/todo.md`
- `Docs/maintenance/architecture-security-review-2026-12.md`

Zusätzlich als Kontext der dritten Iteration gelesen:

- `Docs/features/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview/review-code.2.md`

Gegenprobe im Produktcode bzw. in Konfiguration/Automatisierung (nur gelesen, nicht geändert):

- `FinanceManager.Infrastructure/Auth/JwtTokenValidationParametersFactory.cs`
- `FinanceManager.Infrastructure/Auth/Pbkdf2IdentityPasswordHasher.cs`
- `FinanceManager.Web/Services/SecurityHeadersPolicy.cs`
- `FinanceManager.Web/Controllers/AuthController.cs`
- `FinanceManager.Web/ProgramExtensions.cs`
- `FinanceManager.Web/FinanceManager.Web.csproj`

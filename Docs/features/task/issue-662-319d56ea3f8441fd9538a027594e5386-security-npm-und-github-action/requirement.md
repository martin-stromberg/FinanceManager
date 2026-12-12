# Übersetzte Anforderung: npm- und GitHub-Actions-Ökosysteme ins Security-Gate einbeziehen (Issue #662)

## Fachliche Zusammenfassung

Das Security-Gate des Repositories — umgesetzt als Composite Action `.github/actions/security-scan` und aktuell auf NuGet beschränkt (`dotnet list package --vulnerable`) — wird um das npm-Ökosystem erweitert: Der wöchentliche Workflow `security-scan.yml` scannt künftig zusätzlich die npm-Abhängigkeiten der semantic-release-Kette (`package-lock.json`, inklusive transitiver Abhängigkeiten) per `npm audit` und schlägt ab dem Severity-Schwellwert `high` fehl. Zusätzlich wird der Playwright-Bezug aus den CI-Workflows (`npx playwright@<version>`) in ein gepinntes Paket in `package.json` überführt, damit er unter der Integritätsprüfung der `package-lock.json` liegt, und alle GitHub-Actions-Referenzen der Workflows werden von mutablen Tags auf Commit-SHA-Pinning umgestellt. Fail-Verhalten, Schwellwert, Ausnahmemechanismus und die Entscheidung zum Actions-Umfang werden analog zum bestehenden NuGet-Gate dokumentiert.

## Fachlicher Scope

Verbindliche Klärung durch den Repository-Inhaber (höher priorisiert als die offenen Punkte des Issues):

- **Gate-Platzierung:** Nur der Wochenscan (`security-scan.yml`) — *nicht* die PR-CI und *nicht* die Staging-CI.
- **Schwellwert:** `high` (`npm audit --audit-level=high`).
- **Playwright-Bezug:** Das Pinning `playwright@<version>` wird in `package.json` überführt (statt ad hoc per `npx playwright@1.64.1` in den Workflows).
- **Actions-Umfang:** SHA-Pinning der GitHub Actions gehört verbindlich zu diesem Issue (keine Optionalität).
- **Evidenz-Verweis:** Die Datei `Docs/maintenance/architecture-security-review-2026-12.md` aus dem Branch `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` (PR #648) ist als Referenz heranzuziehen und von dort zu beziehen.

Weitere Scope-Definitionen:

- **Verarbeitungseinheit:** Ein vollständiger wöchentlicher Security-Scan-Lauf über alle deklarierten Abhängigkeits-Ökosysteme des Repositories (NuGet, npm), ausgelöst durch den Schedule des Workflows `security-scan.yml`.
- **Auslösende Ereignisse:** Zeitgesteuerter Trigger (cron, wöchentlich montags 04:00 UTC) sowie manueller `workflow_dispatch` des Workflows `security-scan.yml`.
- **Erwartete Wirkung:** Sicherheitsbefunde (Severity `high` oder höher) in npm-Abhängigkeiten — inklusive des nun gepinnten Playwright-Pakets — lassen den Wochenscan-Workflow sichtbar rot scheitern (rotes Gate); das Scan-Log liegt als Artefakt vor. NuGet-Befunde behalten ihr bestehendes Verhalten. Dependabot-Update-PRs sind nicht mehr das einzige sichtbare Signal für npm-Advisories.
- **Umgang mit fehlenden Objekten:**
  - `package-lock.json` existiert bereits und wird wiederverwendet (`npm audit` arbeitet gegen sie); nach der Playwright-Überführung in `package.json` muss die Lock-Datei aktualisiert/regeneriert werden.
  - Eine dokumentierte Ausnahme-Liste für Advisories ohne verfügbaren Fix existiert noch nicht — sie ist als neues, dokumentiertes Objekt zu erzeugen (Format und Mechanismus im Implementierungsansatz zu wählen), damit das Gate bei nicht behebbaren Befunden nicht dauerhaft blockiert.
- **Scope-Ausschlüsse:**
  - Kein npm-Gate in der PR-CI (`pr-staging-ci.yml`) und der Staging-CI (`staging-ci.yml`) — die Composite Action wird dort weiterhin nur für NuGet genutzt, sofern nicht anders entschieden.
  - Keine automatische Behebung der Befunde (z. B. `npm audit fix` ist nicht Teil des Gates).
  - Keine GHSA-Prüfung der GitHub Actions selbst (kein Advisory-Scan von Actions); der Actions-Umfang beschränkt sich auf das SHA-Pinning.
  - Keine Änderung am Dependabot-Verhalten — Dependabot läuft parallel weiter.
  - Das Issue ist auf GitHub derzeit geschlossen (vermutlich versehentlich per „Close with comment"); die Anforderung wird trotzdem als umzusetzende Entwicklungsaufgabe behandelt — eine Wiedereröffnung des Issues ist organisatorisch, nicht Teil der Implementierung.

## Betroffene Klassen und Komponenten

Infrastruktur-/CI-Artefakte statt Anwendungscode; voraussichtlich betroffen oder neu:

- `.github/actions/security-scan/action.yml` — Composite Action: Erweiterung um den npm-Scan-Schritt oder ergänzende separate Scan-Logik (Entscheidung im Implementierungsansatz, da die Action auch in PR-/Staging-CI eingebunden ist, das npm-Gate aber *nicht* dort gelten soll).
- `.github/workflows/security-scan.yml` — Wochenscan-Workflow: Einbindung des npm-Audit-Gates, Node-Setup, Artefakt-Upload des npm-Scan-Logs.
- `package.json` / `package-lock.json` — Aufnahme von `playwright` als gepinnte devDependency (Version entsprechend dem bisherigen `npx playwright@1.64.1`-Stand, sofern keine Aktualisierung beschlossen wird) sowie Regeneration der Lock-Datei.
- `.github/workflows/pr-staging-ci.yml` und `.github/workflows/staging-ci.yml` — Ersetzung des ad-hoc-Bezugs `npx playwright@1.64.1 install --with-deps` durch den Bezug aus `package.json` (z. B. `npx playwright install --with-deps` nach `npm ci`).
- Sämtliche Workflow-Dateien unter `.github/workflows/` sowie `.github/actions/` — Umstellung aller `uses:`-Referenzen von mutablen Tags (z. B. `actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/upload-artifact@v7`) auf Commit-SHA-Pinning (üblicherweise mit Kommentar des Tag-Namens, damit Dependabot die Pin-Updates weiterhin verarbeiten kann).
- Ausnahme-Liste für npm-Advisories ohne Fix — neues Artefakt (z. B. Konfigurationsdatei oder dokumentierter Abschnitt), dessen Format noch festzulegen ist.
- Dokumentation — neuer bzw. erweiterter Abschnitt (Fail-Verhalten, Schwellwert, Ausnahmemechanismus, Actions-Umfang-Entscheidung), orientiert an der Referenzdatei `Docs/maintenance/architecture-security-review-2026-12.md` aus PR #648 sowie den bestehenden CI-Konventionen (vgl. Verweis auf `ci-target-schema.md` Abschnitt 4.9 in den Workflow-Kommentaren).
- Tests — keine Anwendungstests; Validierung erfolgt über den Workflow-Lauf selbst (manueller `workflow_dispatch` als Nachweis). Die bestehenden Node-Tests in `package.json` (`test:release-version`) bleiben unberührt.

## Implementierungsansatz

- **npm-Gate im Wochenscan:** Da das npm-Gate ausschließlich im Wochenscan gelten soll, die Composite Action `.github/actions/security-scan` aber auch von `pr-staging-ci.yml`/`staging-ci.yml` genutzt wird, ist zu entscheiden (Annahme, zu bestätigen): Entweder wird die Composite Action um einen optionalen npm-Scan-Schritt mit Input-Flag erweitert (nur im Wochenscan aktiviert), oder der npm-Scan wird als eigener Schritt/eigene Action direkt in `security-scan.yml` ergänzt. Ziel bleibt die im Workflow-Kommentar formulierte Regel, dass Scan-Logik nicht dupliziert wird.
- **npm-audit-Auswertung:** `npm audit --audit-level=high` gegen die Lock-Datei; das Exit-Verhalten von `npm audit` (Exit-Code ≠ 0 ab Schwellwert) bildet das Gate. Scan-Log analog zum NuGet-Gate als Artefakt hochladen (`if: always()`), separate Artefakt-Benennung.
- **Ausnahmemechanismus:** Für Advisories ohne verfügbaren Fix ist eine dokumentierte Ausnahme-Liste vorzusehen. `npm audit` selbst kennt keine Ignore-Liste — als Annahme zu kennzeichnen, dass dies über eine nachgelagerte Auswertung der JSON-Ausgabe (`npm audit --json`) mit Filterung der ausgenommenen Advisory-IDs oder über ein dokumentiertes manuelles Verfahren gelöst wird. Das gewählte Verfahren ist zu dokumentieren.
- **Playwright-Überführung:** `playwright` (oder `@playwright/test`, je nach tatsächlichem Test-Setup — zu prüfen) als exakt gepinnte devDependency in `package.json` aufnehmen, Lock-Datei regenerieren, Workflow-Schritte `npx playwright@1.64.1 install --with-deps` auf den lock-geprüften Bezug umstellen.
- **SHA-Pinning der Actions:** Für jede referenzierte Action den zum aktuellen Tag passenden Commit-SHA ermitteln und als `uses: owner/repo@<sha> # <tag>` einsetzen. Dependabot unterstützt die Aktualisierung von SHA-Pins mit Tag-Kommentar nativ; die wöchentlichen Dependabot-Updates bleiben damit funktional.
- **Dokumentation:** Fail-Verhalten (welcher Workflow: nur Wochenscan; welcher Schwellwert: `high`; welche Ausnahmen: Ausnahme-Liste), Scan-Log-Artefakte und die Actions-Umfang-Entscheidung dokumentieren — strukturell an der Referenzdatei `Docs/maintenance/architecture-security-review-2026-12.md` (PR #648) orientiert und diese als Evidenz-Verweis heranziehen. Zielort der Dokumentation nach Projektkonvention (voraussichtlich unter `Docs/maintenance/` oder der CI-Zielschema-Dokumentation — Annahme, im Implementierungsschritt festzulegen).

## Konfiguration

Keine Anwendungs- oder Benutzerkonfiguration. Das Verhalten ist ausschließlich über die Workflow-/Action-Definitionen und die dokumentierte Ausnahme-Liste gesteuert (Schwellwert `high` ist fest vorgegeben und nicht konfigurierbar vorgesehen).

## Offene Fragen

1. **Platzierung der npm-Scan-Logik:** Eigener Schritt in `security-scan.yml` oder optionaler Input der Composite Action `.github/actions/security-scan`? (Annahme: Entscheidung nach dem Duplikatsvermeidungs-Prinzip aus `ci-target-schema.md` Abschnitt 4.9.)
2. **Ausnahmemechanismus im Detail:** Technisches Format der Ausnahme-Liste (gefilterte JSON-Auswertung vs. dokumentiertes manuelles Verfahren) — im Issue nur als Anforderung benannt, nicht als Lösung.
3. **Playwright-Paket und Version:** `playwright` vs. `@playwright/test` (abhängig vom bestehenden E2E-Setup) und ob die Gelegenheit für ein Versions-Update über `1.64.1` hinaus genutzt werden soll oder exakt der bisherige Stand gepinnt wird.
4. **SHA-Pinning auch für eigene Composite Actions?** Lokale Referenzen (`uses: ./.github/actions/security-scan`) benötigen kein Pinning — als Annahme zu bestätigen; das Pinning betrifft nur externe Actions.
5. **Issue-Status:** Das Issue ist geschlossen, obwohl es umgesetzt werden soll — soll es organisatorisch wieder geöffnet werden? (Kein Implementierungsblocker.)
6. **Dokumentationsziel:** Exakter Ablageort der Gate-Dokumentation (`Docs/maintenance/`, `ci-target-schema.md` oder Feature-Dokument) sowie ob die Referenzdatei aus PR #648 in diesen Branch übernommen/kopiert oder nur referenziert werden soll.

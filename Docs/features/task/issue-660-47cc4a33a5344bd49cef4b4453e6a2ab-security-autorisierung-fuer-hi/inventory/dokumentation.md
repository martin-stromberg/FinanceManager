# Dokumentation: bestehender Stand

## `Docs/development.md`

Datei: `Docs/development.md`

Abschnitt **„Standardsymbole (globaler Datenpool)"** (ca. Z. 164–166): beschreibt den `StandardSymbolCatalog` (`FinanceManager.Shared`) als eingebetteten, benutzerübergreifenden Katalog statischer Symbol-Assets unter `FinanceManager.Web/wwwroot/icons/symbols/`. Festgehalten: fest kodierte GUIDs werden direkt als `SymbolAttachmentId` gespeichert; `GET api/attachments/{id}/download` löst Katalog-GUIDs **vor** dem Attachment-Service auf die statische Datei auf; keine Anhangs-Datensätze/Kopien; Katalog ist der einzige definierte globale Datenpool (Verweis auf AGENT.md-Regel „Benutzerbezug der Datensätze").

**Nicht vorhanden:** keinerlei Dokumentation der Autorisierungsentscheidungen — weder zum anonymen Hilfe-Zugriff (`api/help`) noch zum tokenbasierten Attachment-Download, noch zu den Antwortcodes bei verweigertem Zugriff. Der Abschnitt erwähnt die Auflösungsreihenfolge, nicht aber die Anonymität des Endpunkts.

Im selben Dokument: Endpunktliste (um Z. 150–160) ohne `api/help`- oder Attachment-Token-Endpunkte; Testdokumentation (ab Z. ~168) beschreibt die drei Testprojekte und den Befehl `dotnet test FinanceManager.sln`.

## `Docs/maintenance/architecture-security-review-2026-12.md`

**Wichtiger Befund: Die Datei existiert im aktuellen Branch nicht.** Sie liegt in `Docs/maintenance/` weder auf `main` noch auf `staging` noch auf dem Task-Branch. Sie wurde auf dem (unverändert offenen) Review-Branch `origin/task/issue-635-789a0d4cd4ac4d83bf955b76eb1e0dfa-architektur-sicherheitsreview` erzeugt (Commits `ad2f2390` „Architektur- und Sicherheitsreview 2026-12 durchgeführt", `61a85a2a` „Letzte Code-Review-Befunde behoben", jeweils Issue #635) und ist bislang nicht in main/staging gemergt. Die Inhalte von Befund B-6 und Empfehlung S-6 stehen damit nur in jener Branch-Version zur Verfügung.

### Befund B-6 (aus `ad2f2390`, dort Zeilen 167 ff.) — „Sonderendpunkte (repo-belegt, Einordnung)"

- `AttachmentsController.DownloadAsync` (`[AllowAnonymous]`): anonyme Downloads erfordern downloadspezifisches, per Data Protection geschütztes Token mit Attachment-ID, Owner-ID und Ablauf (`AttachmentsController.cs:248-260`, `277-331`); der StandardSymbolCatalog ist dokumentiert global. Design als stimmig bewertet; empfohlen wird eine dokumentierte Obergrenze/Prüfung der Token-Lebensdauer.
- `HelpController` trägt kein `[Authorize]` auf Controllerebene (`HelpController.cs:14`); da keine Fallback-Policy mit `RequireAuthenticatedUser` konfiguriert ist, ist der Hilfeinhalt mutmaßlich anonym abrufbar. Exposition als gering bewertet (statische Dokumentation mit Integritäts-/Sanitizing-Prüfungen), aber die Entscheidung „Hilfe öffentlich ja/nein" sei nicht dokumentiert und solle bewusst getroffen werden.
- `HealthController`/`SecurityTxtController` anonym: fachlich korrekt und üblich.

### Empfehlung S-6 (aus `61a85a2a`, dort Zeile 249) — Priorität niedrig, Aufwand XS

„Autorisierungsentscheidung `HelpController` festlegen: Bewusst entscheiden und dokumentieren, ob Hilfeinhalte anonym abrufbar sein sollen; falls nein, `[Authorize]` ergänzen. Gleiches gilt als Nachweis für die beabsichtigte Token-Lebensdauer bei anonymen Attachment-Downloads. Ergebnis: dokumentierte, geprüfte Exposition." Verweis: `HelpController.cs:14`; `AttachmentsController.cs:277-331`.

**Hinweis zur Anforderung:** Die vorliegende Anforderung geht über S-6 hinaus — statt nur zu dokumentieren, wird der anonyme Token-Pfad vollständig entfernt. Das Review-Dokument selbst muss bei der Umsetzung entweder aus dem Issue-635-Branch übernommen oder dessen Inhalte in `Docs/development.md` nachgezogen werden (je nachdem, ob #635 vorher gemergt wird).

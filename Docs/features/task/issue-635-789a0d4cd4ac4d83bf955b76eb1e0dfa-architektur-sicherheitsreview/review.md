# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Die Implementierung im engeren Sinne (Erstellung des Review-Berichts `Docs/maintenance/architecture-security-review-2026-12.md`) ist vollständig umgesetzt. Einzige offene Aufgabe ist der Issue-Kommentar (Umsetzungsschritt 11), der laut Plan bewusst dem orchestrierenden Lifecycle-Prozess nach dem Commit obliegt — kein Mangel der Implementierung, aber ein noch ausstehender Gesamtschritt.

## Umgesetzte Planelemente

Da die Implementierung ein reines Dokumentationsartefakt ist (keine neuen Klassen, Methoden, Felder, Tests — der Plan definiert ausdrücklich keine), wird gegen die Umsetzungsschritte 1–10 und die Pflichtbestandteile des Berichts geprüft:

- [x] Umsetzungsschritt 1 (Baseline und Ablagekontext) — Bericht Abschnitt 1 dokumentiert ausdrücklich „keine Baseline gefunden" und verzichtet auf „neu seit"-Formulierungen; Zielpfad korrekt, keine vorhandene Datei überschrieben (Datei ist neu/untracked)
- [x] Umsetzungsschritt 2 (Evidenzmatrix Abhängigkeiten) — Bericht Abschnitte 2.1–2.4 konsolidieren direkte, transitive und vendored Pakete inkl. Scan-Einordnung
- [x] Umsetzungsschritt 3 (externe Paket-/Plattformrecherche) — Bericht Abschnitt 9 listet externe Quellen (OWASP, Microsoft Learn, NuGet Gallery, itextpdf.com, Xceed) mit Recherchedatum 2026-12-06
- [x] Umsetzungsschritt 4 (AuthN/AuthZ-Bewertung) — Bericht Abschnitt 4: positive Feststellungen (JWT-Validierung, SecurityStamp, Cookie-Flags, MCP-PAT, Owner-Modell) plus Befunde B-1 bis B-6
- [x] Umsetzungsschritt 5 (Security-Basics/Betrieb) — Bericht Abschnitt 5 inkl. deploymentabhängiger Kennzeichnung (B-2, C-2)
- [x] Umsetzungsschritt 6 (Architektur-/Wartbarkeits-/Testbarkeitsstichprobe) — Bericht Abschnitt 6 (D-1 bis D-3); E2E nur als Inventory-Momentaufnahme eingeordnet, keine endgültige Testgesamtaussage
- [x] Umsetzungsschritt 7 (CI-/Automatisierungsbewertung) — Bericht Abschnitt 7: vorhandene Mechanismen (Dependabot, Security-Scan-Gate, Review-Issues) korrekt als vorhanden gewürdigt, nur echte Lücken als Empfehlung (E-1 bis E-3)
- [x] Umsetzungsschritt 8 (Priorisierung) — Bericht Abschnitt 8: vier Prioritäten kritisch/hoch/mittel/niedrig, Übersichtstabelle 8.3
- [x] Umsetzungsschritt 9 (Bericht schreiben) — alle Pflichtabschnitte vorhanden:
  - [x] Bewertungsstichtag 2026-12-06, Branch und Commit `527aaaf781d61a88420700bb7c82b80b93d5a912` (Abschnitt 1)
  - [x] Eigener, explizit benannter Abschnitt mit der Liste geprüfter Paketversionen (Abschnitt 2 „Geprüfte Paketversionen (Pflichtverzeichnis)": direkt/transitiv/vendored, Quelle der Versionsfeststellung)
  - [x] Priorisierte Empfehlungen mit allen Pflichtfeldern (Priorität, Begründung im Empfehlungstext, Komponente/Paket, Aufwand, Nutzen, Quelle/Beleg) in 8.1/8.2
  - [x] Eindeutige Trennung „sofort sicherheitsrelevant" (8.1, S-1 bis S-6) vs. „strategische Modernisierung" (8.2, M-1 bis M-13)
  - [x] Issue-reife Formulierung je Empfehlung (konkretes Ergebnis und Abgrenzung in jedem Empfehlungstext)
  - [x] Annahmen-/Bewertungslücken-Abschnitt (Abschnitt 10) und Evidenz-/Quellenabschnitt (Abschnitt 9)
- [x] Umsetzungsschritt 10 (Bericht bereinigen) — unbelegte Aussagen sind gekennzeichnet bzw. vermieden; `git status` zeigt neben dem Bericht nur Lifecycle-Dokumente, keine Produkt-/Projekt-/Workflow-Änderungen (Scope-Schutz Akzeptanzszenario 6 eingehalten)

### Stichprobenartige Belegverifikation (alle bestanden)

- `Pbkdf2IdentityPasswordHasher.cs`: `private const int Iterations = 100_000` — Befund B-1/S-2 bestätigt
- `SetupImportService.cs`: `using iText.StyledXmlParser.Jsoup.Nodes;` vorhanden — Befund A-4/M-1 bestätigt
- `FinanceManager.Web.csproj`: sechs Serilog-Referenzen vorhanden; kein einziges `using Serilog` im Produktivcode (grep ohne Treffer) — Befund A-6 bestätigt
- Kein `Org.BouncyCastle`-Verweis im Produktivcode (grep ohne Treffer) — Befund A-5 bestätigt
- `JwtTokenValidationParametersFactory.cs`: alle vier Validate-Flags `true`, `ClockSkew = 10s` — positive Feststellung bestätigt
- `ProgramExtensions.cs:660-661`: `KnownProxies.Clear()`/`KnownIPNetworks.Clear()` — Forwarded-Headers-Härtung korrekt beschrieben (Korrektur der Inventory-Erstlesart ist belegt)
- `SecurityHeadersPolicy.cs`: CSP mit `'unsafe-inline'` bei script-src/style-src — Befund B-3 bestätigt
- `CookieCsrfProtectionMiddleware.cs`: reiner Header-Presence-Check — Befund B-4 bestätigt
- `AuthController.cs`: `login` ohne `[EnableRateLimiting]`, `register` mit `[EnableRateLimiting(RateLimitPolicies.AuthSensitive)]` — Befund B-5/S-4 bestätigt
- `appsettings.Production.json`: Kestrel `http://*:5003` ohne TLS, `AllowedHosts: "*"` — Befund B-2/S-1 bestätigt
- `Migrations/`: exakt 183 `.cs`-Dateien — Befund D-1 bestätigt

## Offene Aufgaben

- [ ] Umsetzungsschritt 11 (kurzer Kommentar in Issue #635 mit Verweis auf den Bericht) — noch nicht ausgeführt. Dies ist **kein Implementierungsmangel**: Laut Plan obliegt dieser Kommunikationsschritt dem orchestrierenden Lifecycle-Prozess bzw. SCM-Agenten nach dem Commit. Er ist als noch ausstehender Gesamtschritt zu vermerken und wurde in der Tasks-Datei als Aufgabe 36 mit Status `Offen` ergänzt.

## Hinweise

- Die Begründung der Empfehlungen ist nicht als eigene Tabellenspalte ausgeführt, sondern in den Empfehlungstext integriert (jede Zeile enthält Ausgangslage, Maßnahme und Ergebnis). Das Pflichtfeld „Begründung" ist damit inhaltlich erfüllt; bei strenger lesender Abnahme könnte dies als formaler Schwachpunkt diskutiert werden — inhaltlich jedoch vollständig.
- Externe Quellen (Abschnitt 9) sind mit URL, aber ohne archivierte Version zitiert; der Bericht kennzeichnet dies selbst transparent („nach bestem Wissen zum Recherchezeitpunkt", Lücke 7 in Abschnitt 10). Angesichts des risikobasierten Aufwandsrahmens vertretbar.
- Die Tasks-Datei wurde im Zuge dieses Reviews aktualisiert: Testnachweis-Spalte auf `Kein direkter Test` gesetzt (Dokumentationsartefakt ohne Testcode) und Aufgabe 36 (Issue-Kommentar) ergänzt.
- Der Bericht und die angepassten Lifecycle-Dokumente sind zum Prüfzeitpunkt noch nicht committet (`git status`: untracked/modified) — der Commit ist Voraussetzung für Umsetzungsschritt 11.

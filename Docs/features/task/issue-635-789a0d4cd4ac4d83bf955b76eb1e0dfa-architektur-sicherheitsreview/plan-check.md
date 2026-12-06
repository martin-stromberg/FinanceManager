# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

Die Anforderung enthält keinen expliziten Abschnitt „Akzeptanzkriterien“; als solche werden die Pflichtbestandteile der „Erwarteten Wirkung“ aus dem Fachlichen Scope sowie die dort genannten Scope-Ausschlüsse und Nicht-Anforderungen behandelt.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Bewertungsstichtag inklusive Datum/Zeitpunkt der Recherche und geprüftem Commit/Branch | Scope-Klärung, Programmablauf „Snapshot- und Evidenzkonsolidierung“, Umsetzungsschritte 1, 9 und 10 verankern Stichtag 2026-12-06, Branch und Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`; externe Quellen werden mit Datum und URL festgehalten | Validierungsregel „Bewertungsstichtag und Snapshot“; Akzeptanzszenario 1 | Abgedeckt |
| Liste der geprüften direkten und relevanten transitiven Paketversionen | Umsetzungsschritte 2–3 erstellen die Evidenzmatrix; Umsetzungsschritt 9 fordert ausdrücklich einen eigenen Berichtsabschnitt mit Paketname, geprüfter Version, Art der Version (`direkt`/`transitiv`/`vendored`) und Versionsquelle | Validierungsregel „Paket-/Versionsbefund“; Akzeptanzszenarien 1 und 4 | Abgedeckt |
| CVE-/Schwachstellenbefunde mit Schweregrad, betroffener Version und Einordnung der tatsächlichen Nutzung | Programmablauf „Abhängigkeits-, CVE- und Versionsbewertung“ ordnet Vulnerability-/Outdated-/Deprecated-Scans, transitive Befunde, Pflegezustand und tatsächliche Projektverwendung ein | Validierungsregeln „Paket-/Versionsbefund“ und „Quelle/Beleg“; Akzeptanzszenario 4 | Abgedeckt |
| Versionskonsistenz- und Obsoleszenzfeststellungen zu `10.0.x`/`11.0.x`, `Portable.BouncyCastle`, `PdfPig` und `itext` | Programmablauf „Abhängigkeits-, CVE- und Versionsbewertung“ und Umsetzungsschritt 3 nennen die Microsoft-Versionsmischung, die `2.3.14`-Linie, JWT/IdentityModel, Serilog, `PdfPig`, `itext`, `Portable.BouncyCastle` und `msTools.*` ausdrücklich | Akzeptanzszenario 1; Validierungsregel „Paket-/Versionsbefund“ | Abgedeckt |
| Bewertung von ASP.NET Core, Blazor Server, .NET 10, EF Core 10/SQLite, JWT/Identity, Logging/Telemetrie und Architekturmustern gegen aktuelle Empfehlungen | Programmabläufe „Authentifizierungs- und Autorisierungsreview“, „Betriebs-, Plattform- und Security-Basics-Review“ und „Architektur-, Wartbarkeits- und Testbarkeitsstichprobe“ decken die genannten Plattform-, Auth-, Betriebs- und Architekturthemen ab | Akzeptanzszenario 1; Validierungsregel „Quelle/Beleg“ | Abgedeckt |
| Priorisierte Handlungsempfehlungen mit Priorität, Begründung, betroffener Komponente oder Paket, Aufwand, Nutzen und Quelle/Beleg | Designentscheidungen „Priorisierungsmodell“ und „Quellenpolitik“; Programmablauf „Berichtserstellung und Abnahme“; Umsetzungsschritt 8 | Validierungsregel „Empfehlung“ mit allen Pflichtfeldern; Akzeptanzszenario 1 | Abgedeckt |
| Klare Trennung zwischen sofort sicherheitsrelevanten Maßnahmen und strategischer Modernisierung | Programmablauf „Berichtserstellung und Abnahme“ Punkt 3; Umsetzungsschritt 8 | Validierungsregel „Empfehlung“ verlangt die Zuordnung sicherheitskritisch/strategisch | Abgedeckt |
| Issue-taugliche Formulierungen für Folge-Issues | Programmablauf „Berichtserstellung und Abnahme“ Punkt 4; Umsetzungsschritt 8 | Akzeptanzszenario 6 | Abgedeckt |
| Ergebnisartefakt als Review-Dokument unter `Docs/` plus kurzer Issue-Kommentar mit Verweis | Dokumentpfad `Docs/maintenance/architecture-security-review-2026-12.md` ist festgelegt; Umsetzungsschritt 11 beschreibt den kurzen Kommentar in Issue #635 einschließlich Fallback bei nicht verfügbarer GitHub-Anbindung | Akzeptanzszenario 1 verlangt sowohl das Dokument als auch den sichtbaren Issue-Kommentar | Abgedeckt |
| Umgang mit fehlender Baseline | Scope-Klärung und Umsetzungsschritt 1: Suche in `Docs/` und Issue-Verlauf; fehlende Baseline wird dokumentiert, unbewiesene Vergleichsformulierungen sind unzulässig | Validierungsregel „Vergleiche zur Baseline“; Akzeptanzszenario 2 | Abgedeckt |
| Scan- und Recherche-Evidenz zitierfähig zusammenfassen | Designentscheidung „Evidenzstrategie“; Programmablauf „Snapshot- und Evidenzkonsolidierung“; Umsetzungsschritte 2–3 | Akzeptanzszenario 5; Validierungsregel „Quelle/Beleg“ | Abgedeckt |
| Fehlenden Deployment-Kontext nicht erfinden, sondern als Annahme/Bewertungslücke dokumentieren | Getroffene Annahme 5, Designentscheidung „Umgang mit unbekanntem Deployment“, Scope-Klärung | Validierungsregel „Deploymentabhängige Risiken“; Akzeptanzszenario 3 | Abgedeckt |
| Keine automatische Erstellung von Folge-Issues | Scope-Ausschluss 5 mit Begründung und Status; Umsetzungsschritt 11 erzeugt ausdrücklich keine Folge-Issues | Akzeptanzszenario 6 | Abgedeckt |
| Keine Paketupdates oder sonstigen Quick Wins, solange der Umfang nicht geklärt ist | Scope-Ausschluss 1 mit Begründung und Status; Annahme 1; keine Produkt-/Projektdateiänderungen | Akzeptanzszenario 6 mit `git diff --name-only` als Nachweis | Abgedeckt |
| Keine Umsetzung von Dependabot-/Renovate-/CI-Gate-Verbesserungen | Scope-Ausschluss 2 mit Begründung und Status; CI-/Automatisierungsbewertung formuliert nur Empfehlungen | Akzeptanzszenario 6 | Abgedeckt |
| Keine vollständige Re-Architektur und kein vollständiger Code-Review aller Komponenten | Scope-Ausschluss 3 mit Begründung und Status; risikobasierte Stichprobe in Annahme 3 | Akzeptanzszenario 1 | Abgedeckt |
| Keine produktive Verhaltensänderung sowie keine UI-/Ribbon-/Backup-/Datenmodelländerung | Scope-Ausschluss 4 mit Begründung und Status; Abschnitte „Neue Klassen“, „Änderungen an bestehenden Klassen“, „Datenbankmigrationen“ und „Konfigurationsänderungen“ sind leer | Akzeptanzszenario 6; `git diff` darf nur Dokumentation zeigen | Abgedeckt |
| Kein vollumfänglicher npm-/GitHub-Actions-CVE-Scan; Betrachtung nur im Kontext der Build-Kette | Scope-Ausschluss 6 mit Begründung und Status; Programmablauf „CI-/Automatisierungsbewertung“ betrachtet die vorhandene Automatisierung ohne Vollscan-Auftrag | Akzeptanzszenario 1 | Abgedeckt |
| Keine Bewertung produktiver Infrastruktur über Repository- und dokumentierte Hinweise hinaus | Scope-Ausschluss 7 mit Begründung und Status; Annahme 5 | Akzeptanzszenario 3 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein Endanwender- oder UI-Benutzerfluss betroffen; Ergebnis ist ein Markdown-Review-Bericht im Repository plus einem Kommunikationsschritt in Issue #635 | Keine E2E-Tests; der Plan begründet den Verzicht nachvollziehbar damit, dass weder Seite, Dialog, API noch Laufzeitverhalten geändert werden | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

- Die harte Lücke aus `plan-check.1.md` ist geschlossen: Der Issue-Kommentar ist jetzt als Umsetzungsschritt 11 einschließlich Voraussetzungen, knappem Inhalt und Fallback bei fehlender GitHub-Anbindung geplant und zusätzlich im Happy Path als sichtbare Wirkung verankert.
- Der erste Hinweis aus `plan-check.1.md` ist geschlossen: `inventory/models.md` ist in der Evidenzkonsolidierung ausdrücklich genannt, einschließlich der Besitzbeziehungen der sicherheitsrelevanten Bestandsmodelle.
- Der zweite Hinweis aus `plan-check.1.md` ist geschlossen: Die Liste der geprüften direkten und relevanten transitiven Paketversionen ist jetzt als eigener, explizit benannter Pflichtabschnitt des Berichts und als Prüfpunkt in Umsetzungsschritt 10 sowie im Happy Path verankert.
- `inventory/querschnitt.md` existiert nicht; der Plan vermerkt dies korrekt, daher entfällt eine Querschnittsfundstellenprüfung.
- Die Scope-Klärung ist vollständig. Alle Scope-Ausschlüsse tragen Begründung und Status. Der Happy Path reicht vom Lifecycle-/Issue-Auslöser bis zur sichtbaren Wirkung, und jedes Akzeptanzszenario benennt den relevanten Ausgangszustand.
- Für die rein dokumentarische Umsetzung sind die manuelle Vollständigkeitsprüfung, die Validierungsregeln, die Akzeptanzszenarien und `git diff`/`git diff --check` als Abnahme ausreichend. Unit-, Integrations- oder E2E-Tests wären ohne Verhaltensänderung nicht aussagekräftig.

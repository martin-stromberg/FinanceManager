# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

Die Anforderung enthält keinen expliziten Abschnitt „Akzeptanzkriterien"; als solche werden die Pflichtbestandteile der „Erwarteten Wirkung" aus dem Fachlichen Scope (`requirement.md`) behandelt.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Bewertungsstichtag inkl. Datum/Zeitpunkt der Recherche und geprüftem Commit/Branch | Scope-Klärung, Programmablauf „Snapshot- und Evidenzkonsolidierung", Umsetzungsschritt 1 und 9; Stichtag 2026-12-06 und Commit `527aaaf7…` fest verankert | Validierungsregel „Bewertungsstichtag und Snapshot"; Akzeptanzszenario 1 (manuelle Dokumentenprüfung) | Abgedeckt |
| Liste der geprüften direkten und relevanten transitiven Paketversionen | Umsetzungsschritte 2–3 (Evidenzmatrix mit direkten Paketversionen, transitiven Scan-Ergebnissen, vendored Paketen); Schritt 9 nennt „Versionen" als Pflichtbestandteil des Berichts | Validierungsregel „Paket-/Versionsbefund"; Akzeptanzszenario 1 und 4 | Abgedeckt |
| CVE-/Schwachstellenbefunde mit Schweregrad, betroffener Version und Einordnung der tatsächlichen Nutzung | Programmablauf „Abhängigkeits-, CVE- und Versionsbewertung" (Punkte 1–2, 4); Einordnung der Scan-Aussage ohne Sicherheitsgarantie | Akzeptanzszenario 4; Validierungsregeln „Paket-/Versionsbefund" und „Quelle/Beleg" | Abgedeckt |
| Versionskonsistenz/Obsoleszenz zu `10.0.x`/`11.0.x`, `Portable.BouncyCastle`, `PdfPig`, `itext` | Programmablauf „Abhängigkeits-, CVE- und Versionsbewertung" Punkt 3; Umsetzungsschritt 3 nennt alle genannten Pakete samt `2.3.14`-Linie und `msTools.*` explizit | Akzeptanzszenario 1 (Bericht enthält Versionsbefunde) | Abgedeckt |
| Bewertung von ASP.NET Core, Blazor Server, .NET 10, EF Core 10/SQLite, JWT/Identity, Logging/Telemetrie, Architekturmustern gegen aktuelle Empfehlungen | Programmabläufe „Authentifizierungs- und Autorisierungsreview", „Betriebs-, Plattform- und Security-Basics-Review" (Punkt 1 und 5 inkl. OpenTelemetry als strategische Empfehlung) und „Architektur-, Wartbarkeits- und Testbarkeitsstichprobe" | Akzeptanzszenario 1; Validierungsregel „Quelle/Beleg" | Abgedeckt |
| Priorisierte Handlungsempfehlungen mit Priorität, Begründung, Komponente/Paket, Aufwand, Nutzen, Quelle | Designentscheidung „Priorisierungsmodell" und „Quellenpolitik"; Umsetzungsschritt 8; Pflichtfelder in den Validierungsregeln | Validierungsregel „Empfehlung" (Pflichtfelder vollständig); Akzeptanzszenario 1 | Abgedeckt |
| Klare Trennung sofort sicherheitsrelevant vs. strategische Modernisierung | Programmablauf „Berichtserstellung und Abnahme" Punkt 3; Umsetzungsschritt 8 | Validierungsregel „Empfehlung" (Zuordnung sicherheitskritisch/strategisch als Pflichtfeld) | Abgedeckt |
| Issue-taugliche Formulierungen für Folge-Issues | Programmablauf „Berichtserstellung und Abnahme" Punkt 4; Umsetzungsschritt 8 | Akzeptanzszenario 6 (Empfehlungen issue-reif statt Umsetzung) | Abgedeckt |
| Ergebnisartefakt als Dokument unter `Docs/` plus kurzer Issue-Kommentar mit Verweis (explizite Arbeitsannahme der Anforderung) | Dokument unter `Docs/maintenance/` ist vollständig geplant; der **Issue-Kommentar mit Verweis fehlt** — weder als Umsetzungsschritt noch als begründeter Scope-Ausschluss. Annahme 1 („nur der Analysebericht") verengt die Arbeitsannahme der Anforderung stillschweigend | — | Lücke |
| Umgang mit fehlender Baseline | Scope-Klärung, Umsetzungsschritt 1, Validierungsregel „Vergleiche zur Baseline" | Akzeptanzszenario 2 | Abgedeckt |
| Umgang mit fehlendem Deployment-Kontext | Scope-Klärung, Designentscheidung „Umgang mit unbekanntem Deployment", Annahme 5 | Validierungsregel „Deploymentabhängige Risiken"; Akzeptanzszenario 3 | Abgedeckt |
| Scan-/Recherche-Evidenz erzeugen und zitierfähig zusammenfassen | Designentscheidung „Evidenzstrategie" (Wiederverwendung der Inventory-Rohdaten, gezielte Ergänzung); Umsetzungsschritte 2–3 | Akzeptanzszenario 5 | Abgedeckt |
| Keine automatische Erstellung von Folge-Issues | Scope-Ausschluss 5 mit Begründung und Status | Akzeptanzszenario 6 | Abgedeckt |
| Keine Paketupdates/Quick Wins, solange ungeklärt | Scope-Ausschluss 1 mit Begründung und Status; Annahme 1 | Akzeptanzszenario 6 (`git diff --name-only` als Nachweis) | Abgedeckt |
| Kein vollumfänglicher npm-/GitHub-Actions-CVE-Scan | Scope-Ausschluss 6 mit Begründung und Status; CI-Automatisierung wird im Kontext der Build-Kette bewertet | Akzeptanzszenario 1 | Abgedeckt |
| Keine Bewertung produktiver Infrastruktur über Repo-Belege hinaus | Scope-Ausschluss 7 mit Begründung und Status | Akzeptanzszenario 3 | Abgedeckt |
| Keine Re-Architektur/kein vollständiger Code-Review | Scope-Ausschluss 3 mit Begründung und Status; Annahme 3 | Akzeptanzszenario 1 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine. Das Vorhaben erzeugt ausschließlich ein Dokumentationsartefakt ohne Verhaltensänderung; die Abnahme über Validierungsregeln, Akzeptanzszenarien mit Nachweisspalte und manuelle Vollständigkeitsprüfung (Umsetzungsschritt 10) ist für diesen Artefakttyp die angemessene Testform. Die Begründung für den Verzicht auf E2E-Tests ist im Plan nachvollziehbar.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein Benutzerfluss betroffen — Ergebnis ist ein Markdown-Bericht im Repository, keine UI-, API- oder Laufzeitänderung | Keine E2E-Tests; Begründung im Plan-Abschnitt „E2E-Tests" explizit und nachvollziehbar ausgeführt | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

- [ ] **Issue-Kommentar mit Verweis auf den Bericht fehlt:** Die Anforderung legt als explizite Arbeitsannahme „ein Review-Dokument unter `Docs/` **plus** ein kurzer Issue-Kommentar mit Verweis" fest (`requirement.md`, Erwartete Wirkung). Der Plan enthält weder einen Umsetzungsschritt für den Issue-Kommentar noch einen Scope-Ausschluss mit Begründung und Status, der diese Verengung der Arbeitsannahme dokumentiert. Annahme 1 („Es wird nur der Analysebericht erstellt") benennt den Verzicht nicht explizit. Entweder Schritt „Kurzen Kommentar in Issue #635 mit Verweis auf den Bericht absetzen" ergänzen oder als Scope-Ausschluss mit Begründung und Status dokumentieren.

## Hinweise

- `inventory/models.md` (sicherheitsrelevante Bestandsmodelle `User`, `BackupRecord`, `Attachment`, `IpBlock`) wird in der Evidenzkonsolidierung (Programmablauf Punkt 3) nicht explizit genannt — anders als `logic.md` und `interfaces.md`, die in späteren Schritten als Voraussetzung auftauchen. Da die Anforderung die Besitzbeziehungen der Bestandsmodelle ausdrücklich als Prüfgegenstand benennt, sollte `models.md` in der Evidenzliste ergänzt werden; inhaltlich ist die Owner-Thematik über `auth.md`/`architektur.md` weitgehend abgedeckt, daher nur Hinweis.
- Die geforderte „Liste der geprüften direkten und relevanten transitiven Paketversionen" ist über Evidenzmatrix und Berichtspflicht implizit abgedeckt; eine explizite Benennung dieser Liste als eigener Berichtsabschnitt in den Pflichtbestandteilen (Umsetzungsschritt 9) würde die Abnahme erleichtern.
- `inventory/querschnitt.md` existiert nicht; der Plan vermerkt dies korrekt, eine Querschnittsprüfung entfällt damit.
- Wartesituationen/asynchrone Prozesse sind für diesen Analyse-Durchlauf nicht relevant; die einzige externe Abhängigkeit (Web-Recherche zu Paketquellen) ist über Risiken und Validierungsregel „Quelle/Beleg" angemessen behandelt.
- Alle Scope-Ausschlüsse tragen Status und Begründung; die Scope-Klärung ist vollständig; der Happy Path (Akzeptanzszenario 1) ist vom Auslöser bis zur sichtbaren Wirkung vollständig, und jedes Szenario benennt den Ausgangszustand.

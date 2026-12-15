# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Storno eines Security-Postings mit Bank-Posting in derselben `GroupId` liefert `200` und kehrt die gesamte Gruppe um. | Vollständig beschrieben über die mehrstufige Owner-Auflösung, Draft-Grundlage aus dem Bank-Posting der Gruppe und transaktionale Gruppenumkehr (`Programmabläufe`, Umsetzungsschritte 1–4 und 8). | Roter Regressionstest vor dem Fix, Service-Unit-Tests, HTTP-Integrationstest `ReversePosting_SecurityPostingWithoutAccountInBankGroup_Returns200` und UI-E2E-Happy-Path. | Abgedeckt |
| Storno eines ungroupierten SavingsPlan-Postings ohne `AccountId` ist möglich oder wird sauber und nachvollziehbar abgelehnt. | Der Plan wählt die zulässige Ablehnung; Scope-Ausschluss 1 ist begründet und bestätigt. Die Ablehnung erfolgt vor Transaktionsbeginn über die fehlende Draft-Grundlage. | Unit-Tests für Validierung und fehlende Teilstornos sowie geplanter sichtbarer UI-E2E-Fehlerfall. | Abgedeckt |
| Storno durch einen fremden Benutzer wird zuverlässig mit korrektem HTTP-Status abgelehnt. | `ReversePostingAsync` soll bei Besitzkonflikt die dokumentierte `UnauthorizedAccessException` werfen; der vorhandene Controller-Zweig bildet sie auf `403` ab. | Service-Test auf `UnauthorizedAccessException`, angepasster HTTP-Integrationstest `ReversePosting_ShouldReturn403_WhenUserIsNotOwner`; zusätzlich Validierungsfall für fremde kontolose Postings. | Abgedeckt |
| `validate-reversal` liefert für Nicht-Account-Postings ein `ReversalValidationDto` statt `500`. | `CanReverseAsync` meldet nicht auflösbare Owner und fehlende Draft-Grundlagen als Validierungsergebnis statt als Ausnahme. | Unit-Tests zum positiven und negativen DTO-Ergebnis sowie HTTP-Integrationstests `ValidateReversal_SecurityPostingWithoutAccountInBankGroup_Returns200WithDto` und `ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto`. | Abgedeckt |
| `PostingReversalServiceTests` enthält Fälle mit produktionsnahen Posting-Shapes ohne `AccountId`, mit und ohne `GroupId`. | Schritt 1 führt produktionsnahe Testdaten-Helfer ein; Schritt 7 stellt bestehende Contact-, SavingsPlan- und Security-Shapes um und ergänzt ungroupierte sowie gruppenbasierte Fälle. | Die neuen und angepassten Tests in `PostingReversalServiceTests` sind konkret benannt; betroffene bestehende Tests sind vollständig aufgeführt. | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] Für das externe MCP-Werkzeug `fm_posting_reverse` fehlt eine konkret eingeplante reale End-to-End-Abnahme über echte Protokollaufrufe (mindestens `tools/call`) gegen produktionsnah geseedete Daten. Der Plan enthält hierzu nur Handler-/Unit-nahe Tests und in Akzeptanzszenario 10 die unverbindliche Formulierung „reale MCP-Abnahme bei Bedarf“. Erforderlich ist ein verbindlicher Nachweis des vollständigen MCP-Ablaufs für ein kontoloses Security-Posting mit Bank-Posting in derselben `GroupId`, einschließlich Enqueue-Vorprüfung, persistentem `pending`-Zustand, Genehmigung/Wiederaufnahme, Statusverfolgung über `fm_task_status` und finaler persistenter Gruppenumkehr. Die Seed-Daten müssen die relevanten Domain-Randbedingungen des produktiven Shapes abbilden (Security-Posting ohne `AccountId`, gruppierte Bankbewegung sowie die im Testdesign genannten Fee-/Tax-Anteile bzw. vorzeichenbehaftete Beträge).

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Angemeldeter Besitzer storniert ein kontoloses Security-Posting über die Ribbon-Aktion der Posting-Karte und wird zur sichtbaren Storno-Wirkung geführt. | `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` in `PostingReversalPlaywrightTests` mit Browser-Aktion, Navigationserwartung und persistenter Prüfung. | Abgedeckt |
| Besitzer löst das Storno einer ungroupierten SavingsPlan-Istmeldung ohne Bank-Posting über die UI aus und erhält eine nachvollziehbare Fehlermeldung ohne Teilstorno. | `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` in `PostingReversalPlaywrightTests`. | Abgedeckt |
| Direkter HTTP-API-Fluss `POST /api/postings/{id}/reverse` und `GET /api/postings/{id}/validate-reversal`. | Vollständige HTTP-Integrationstests über `TestWebApplicationFactory` und echten Statement-Import-Hilfsfluss. | Nicht erforderlich mit Begründung: Für reine HTTP-Endpunkte ohne Browserinteraktion ist der geplante vollständige HTTP-Stack-Test ein End-to-End-Nachweis; zusätzliche Browser-E2E-Tests wären nicht erforderlich. |
| MCP-Benutzerfluss `fm_posting_reverse` einschließlich Genehmigungs- und Wiederaufnahmeweg. | Nur Handler-Tests mit realem Service bzw. Fehlerklassifikationstest; eine echte Protokollabnahme per `tools/call` ist nicht verbindlich eingeplant. | Lücke |

## Fehlende oder unvollständige Planbestandteile

- [ ] Die Umsetzungsreihenfolge enthält keinen eigenen, verbindlichen Schritt für die reale MCP-End-to-End-Abnahme über Protokollaufrufe. Akzeptanzszenario 10 beschreibt den Ablauf zwar fachlich, delegiert den Nachweis aber nur an Handler-Tests und eine optionale spätere Dokumentation („bei Bedarf“). Damit ist der externe Werkzeugpfad nicht als ausführbarer Abnahme- und Testschritt geplant.

## Hinweise

- Der verbindliche Fehlerberichtsprozess ist im Kern eingehalten: Schritt 1 verlangt den produktionsnahen reproduzierenden Regressionstest und seinen Rot-Nachweis vor jeder Produktivcodeänderung; erst Schritt 4 lässt diesen Test grün werden.
- Die Scope-Ausschlüsse sind vollständig begründet und als bestätigt markiert. Die Formulierung „nach Bestätigung von Scope-Ausschluss 1“ beim SavingsPlan-E2E-Test ist redaktionell veraltet, weil die Bestätigung bereits dokumentiert ist; sie ändert die Pflicht jedoch nicht und ist daher keine eigenständige Lücke.
- Die übrigen Pflichtprüfungen sind erfüllt: vollständige Scope-Klärung, vollständiger Happy Path, benannte Ausgangszustände einschließlich fehlender Objekte, Berücksichtigung betroffener bestehender Tests, keine Querschnittsfunde und keine neuen Dialog-/Overlay-Geometrien.

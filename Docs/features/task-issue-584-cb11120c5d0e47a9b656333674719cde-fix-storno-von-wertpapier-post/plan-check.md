# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Storno eines Security-Postings mit Bank-Posting in derselben `GroupId` liefert `200` und kehrt die gesamte Gruppe um. | Mehrstufige Owner-Auflösung, Draft-Grundlage über das Bank-Posting der Gruppe und transaktionale Gruppenumkehr sind in den Designentscheidungen, Programmabläufen und Umsetzungsschritten 2–4 konkret beschrieben. | Roter Regressionstest vor dem Fix in Schritt 1; Service-Tests zum Security-Storno und zur Draft-Spiegelung; HTTP-Integrationstest `ReversePosting_SecurityPostingWithoutAccountInBankGroup_Returns200`; UI-E2E-Test `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates`. | Abgedeckt |
| Storno eines ungroupierten SavingsPlan-Postings ohne `AccountId` ist möglich oder wird sauber und nachvollziehbar abgelehnt. | Der Plan legt mit dem bestätigten Scope-Ausschluss 1 verbindlich die saubere Ablehnung fest, validiert die fehlende Draft-Grundlage vor Transaktionsbeginn und verhindert Teilstornos. | `CanReverseAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_ReturnsInvalid`, `ReversePostingAsync_UngroupedSavingsPlanActualReportWithoutBankPosting_DoesNotCreatePartialReversal`; zusätzlich UI-E2E-Fehlertest `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal`. | Abgedeckt |
| Storno durch einen fremden Benutzer wird zuverlässig abgelehnt, ohne Fehlauskunft über den Owner und mit korrektem HTTP-Status. | `ReversePostingAsync` wirft bei erkanntem Besitzkonflikt `UnauthorizedAccessException`; der vorhandene Controller-Zweig bildet sie auf `403` ab. Die Owner-Auflösung erfolgt serverseitig über vorhandene Entitäten. | Service-Test `ReversePostingAsync_UserIsNotOwner_ThrowsUnauthorizedAccessException`; Umstellung des bestehenden Integrationstests auf `ReversePosting_ShouldReturn403_WhenUserIsNotOwner`; ergänzend `ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto`. | Abgedeckt |
| `validate-reversal` liefert für Nicht-Account-Postings ein `ReversalValidationDto` statt `500`. | `CanReverseAsync` meldet nicht auflösbare Owner und fehlende Draft-Grundlagen als `IsValid=false`; der Endpunkt bleibt ohne pauschalen Exceptionpfad für fachliche Fälle. | `CanReverseAsync_SecurityPostingWithoutAccountInBankGroup_ReturnsValid`, `ValidateReversal_SecurityPostingWithoutAccountInBankGroup_Returns200WithDto`, `ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto` und negative Service-Validierungstests. | Abgedeckt |
| `PostingReversalServiceTests` enthält Fälle mit produktionsnahen Posting-Shapes ohne `AccountId`, mit und ohne `GroupId`. | Schritt 1 führt produktionsnahe Testdaten-Helfer ein; Schritt 7 stellt bestehende Contact-, SavingsPlan- und Security-Tests auf `accountId: null` um und ergänzt gruppierte sowie ungroupierte Fälle. | Neue Hilfsmethoden `CreateSecurity`, `CreateContact`, `CreateSavingsPlan`, `CreateSecurityGroupWithoutAccountOnSecurityPostings`; neue gruppierte Security-/Contact-/SavingsPlan-Tests und ungroupierte SavingsPlan-Tests; vollständig benannte Anpassungen bestehender Tests. | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| UI-Happy-Path: Besitzer öffnet ein kontoloses Security-Posting, löst die Ribbon-Aktion `Reverse` aus, wird zum Storno-Posting navigiert und die Gruppe ist persistent umgekehrt. | `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` in `PostingReversalPlaywrightTests` mit produktionsnah geseedeter Security-/Bank-Gruppe, echter Browseraktion, Navigations- und Persistenzprüfung. | Abgedeckt |
| UI-Fehlerfall: Besitzer löst `Reverse` bei einer ungroupierten SavingsPlan-Istmeldung ohne Bank-Posting aus; die Blockade muss sichtbar und ohne Teilstorno erklärt werden. | `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` in `PostingReversalPlaywrightTests`. | Abgedeckt |
| API-Happy-Path und HTTP-Statusverhalten für Security-Storno, `validate-reversal` und Fremdbenutzer. | `ReversePosting_SecurityPostingWithoutAccountInBankGroup_Returns200`, `ValidateReversal_SecurityPostingWithoutAccountInBankGroup_Returns200WithDto`, `ValidateReversal_SecurityPostingWithoutAccountForForeignUser_ReturnsInvalidDto` sowie der auf `403` umgestellte Fremdbenutzer-Integrationstest. | Abgedeckt |
| MCP-Benutzerfluss einschließlich Enqueue-Vorprüfung, persistentem `pending`-Zustand, Genehmigung, Wiederaufnahme über Queue/Dispatcher, Statusverfolgung und finaler Gruppenumkehr. | `FmPostingReverse_ToolsCall_SecurityPostingWithoutAccount_CompletesApprovalAndReversesGroup` als reale End-to-End-Abnahme über echte `tools/call`-JSON-RPC-Aufrufe gegen `/mcp`, mit PAT, Approval-Endpunkt und `tools/call fm_task_status`; Seed enthält produktionsnahe kontolose Security-/Fee-/Tax-Postings, gruppiertes Bank-Posting und vorzeichenbehaftete Beträge. | Abgedeckt |
| Geometrische Assertions für Dialoge, Overlays oder Panels. | Nicht erforderlich, weil der Plan keinen Dialog, kein Overlay und kein Panel neu einführt oder ändert; die Begründung ist im Plan explizit enthalten. | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

- Der verbindliche Fehlerberichtsprozess ist eingehalten: Umsetzungsschritt 1 verlangt den reproduzierenden Regressionstest und dessen Rot-Nachweis vor jeder Produktivcodeänderung; erst Schritt 4 schließt den Fix mit Grün-Werden dieses Tests ab.
- Die Scope-Klärung ist vollständig; alle vier Scope-Ausschlüsse enthalten Begründung und den Status `bestätigt`. Insbesondere ist die Ablehnung ungroupierter kontoloser Postings ohne Bank-Posting durch den Anwender bestätigt.
- Der Plan enthält vollständige Happy Paths für API und UI sowie Ausgangszustände für fehlende Owner, fehlende Zielentitäten, fehlende Draft-Grundlage und ungroupierte Postings.
- Der asynchrone MCP-Genehmigungsprozess ist mit Zuständen, Übergängen, Wiederaufnahme und Statusverfolgung beschrieben; die reale Protokollabnahme über `tools/call` ist verbindlich eingeplant.
- Ein Querschnittsdokument existiert nicht, weil keine projektweite Konventionsänderung vorliegt; daraus ergeben sich keine zusätzlichen Prüfpunkte.

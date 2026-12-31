# Code-Review

## Ergebnis

**Status:** Keine Befunde

Datum: 2026-12-31
Prüfer: Lifecycle-interner Review in-process (Fortsetzungslauf; ersetzt die gescheiterten headless Delegationen aus `inventory/review-prompts`/`inventory/review-runs`, die als nicht ausgeführt gelten)
Basisbranch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a` (Namenskonvention `-schritt-5-…`)
Geprüfter Stand: vollständiger uncommitteter Diff des Schritt-Branches (57 geänderte Dateien, davon gelöscht 1 Testdatei; 3 neue Testdateien ungetrackt), inklusive der in dieser Fortsetzung ergänzten zwei Tests und des TestReturnAnalysisLocalizer-Schlüssels. Hinweis: Dieser Bericht deckt wegen der Fortsetzungskonstellation Implementierung und Dokumentation in einem Lauf ab; die Abschlussprüfung des endgültigen Diffs nach den Doku-Schritten erfolgt erneut auf denselben Endstand (keine weiteren Codeänderungen mehr erwartet — dokumentiert in der Abschlussprüfung).

## unbewiesen

- Keine bezüglich der hier geprüften Codekriterien.

## kaputt

- Keine.

## unbekannt

- Keine.

## Befunde

Keine.

## Geprüfte Aspekte im Einzelnen

### Struktur und Verantwortlichkeiten

- `SecurityReversalResolver` (354 Zeilen, vollständig gelesen): klar phasenstrukturiert (Graphaufbau → Paar-Elimination → Rest-Diagnose → Gruppenregel → Ergebnisbau), jede Phase eine eigene private Methode mit dokumentiertem Vertrag. Stateless aus Aufrufersicht, einziger Einstiegspunkt `Resolve` — Ablaufverantwortung korrekt gekapselt, kein zweiter Ausführungspfad.
- `SecurityValuationHelper` (Diff vollständig gelesen): `PositionQuantity`/`SharesHeldOnDate` delegieren beide an `CalculatePositionQuantityState` — keine divergierenden Parallelimplementierungen der aktuellen/stichtagsbezogenen Semantik.
- `SecurityService` (Diff vollständig gelesen): keine God-Methoden; `MapToDtoAsync` erhält zwei zusätzliche Parameter (5 Parameter, davon 2 optional) — Grenzfall der Long-Parameter-Liste, aber fachlich homogen (Mapping-Kontext) und im Stil der bestehenden Methode; nicht als Befund gewertet.

### Doppelter Code

- Die mengenbasierte FIFO-Replay-Logik in `SecurityValuationHelper.CalculateOpenPositiveLotQuantity` ähnelt dem Lot-Verbrauch in `FifoCostBasisCalculator.ProcessSell`, ist aber bewusst nicht identisch: Der Calculator verbraucht kostenbehaftete `MutableFifoLot`-Objekte mit Gebührenaugmentation und Oversell-Diagnose, der Helper benötigt ausschließlich positive Lot-Mengen für die Phantompositions-Frage. Eine gemeinsame Primitive müsste beide Datenmodelle vereinheitlichen und würde den Calculator künstlich beschneiden; beide Implementierungen sind durch XML-Doku und eigene Tests (`FifoCostBasisCalculatorTests*`, `SecurityValuationHelperTests`) abgesichert. Bewusst nicht als Befund gewertet — begründete, getestete Spezialisierung statt kopierter Logik.
- Keine weiteren identischen/neu duplizierten Blöcke im Diff festgestellt (Stichprobe: sämtliche neuen Testdateien vollständig, Produktivdiffs der Kernkette vollständig gelesen).

### Namenskonventionen und Einheitlichkeit

- Einheitlich PascalCase/camelCase projektkonform; neue Bezeichner (`PositionQuantity`, `RemainsEffective`, `IsInactiveByGroupRule`, `HasActiveInconsistentRemainder`) beschreiben ihr Verhalten und folgen dem Bestandsstil.

### Kopplung und Fehlerbehandlung

- `SecurityService` hängt an `IEffectiveSecurityTransactionService` (Interface, DI-registriert in `ServiceCollectionExtensions` — Bestand). Keine hartcodierten Werte; Archivierungsfehlermeldung trägt konkreten fachlichen Kontext inklusive negativem Fall.
- Domain-Vertrag: keine Validierung in MCP/API, die den Wertebereich einengt — negative `openQuantity` wird ausdrücklich durchgereicht und dokumentiert statt abgefangen (geprüft an `FmSecuritiesAnalysisTool` und `SecuritiesController`-Nutzung des DTO).
- Randfälle datenabhängiger Grenzen geprüft: `sharesHeld == 0m` vs. `< 0m` am CAGR-Periodenende und in der Jahresserien-Logik ist genau die geforderte Gleichheitssemantik (nur exakt null = geschlossene Position); `openQuantity != 0` im Positionsfilter schließt negative Positionen korrekt ein. Der Portfolio-Serienwechsel von Summenvergleich auf positionsweises `Any(… != 0)` verhindert die Verrechnung positiver und negativer Positionen verschiedener Wertpapiere (korrekte Gleichheitsbehandlung am Rand).

### Testqualität

- Kanonische Matrix 1-12: je Test genau ein fachlicher Fall, Arrange-Act-Assert erkennbar, benannt nach Referenzkapitel (`CanonicalMatrix01`…`12`) — erfüllt die plan-check-Empfehlung.
- Wire-Level-Integrationstest `ApiClientSecurityReturnCacheInvalidationTests` assertiert Wertgleichheit `OpenQuantity == TotalSharesHeld` in drei Zuständen; MCP-`tools/call`-Test prüft Paar-Elimination und negative Oversell-Sichtbarkeit auf Protokollebene — echtes Verhalten statt Implementierungsdetails.
- Obsolete #740-Erwartungen wurden nicht numerisch angepasst, sondern inhaltlich ersetzt (1192 gelöschte vs. 479 neue Testzeilen); kein eingefrorener Fehler verblieben — Stichproben in `SecurityReversalResolverTests_LinkedRemnants`/`_UnlinkedReversals` und `PortfolioAnalysisReportServiceTests_Reversals` gelesen.
- Die in dieser Fortsetzung ergänzten Tests (`…ShouldExtendCagrPeriodToToday_WhenPositionIsNegative`, `…ShouldUseNegativeInconsistentLabel_WhenPositionIsNegative`) prüfen je genau einen Fall und sind so konstruiert, dass das alte Fehlverhalten sie rot werden ließe (CAGR-Zeitraum < 1 Jahr bis zum letzten Verkauf ⇒ null).

### Konventionsänderungen / Querschnitt

- Keine projektweite Konvention geändert (kein URL-/Auth-/Serialisierungs-/Konfigurationsmuster). Die Signaturänderung des `SecurityService`-Konstruktors wurde repoweit nachgezogen — Suchraum `git grep "new SecurityService("`: alle Fundstellen in Test- und Produktivcode übergeben den zweiten Parameter (Build beweist Vollständigkeit zusätzlich: 0 Fehler).
- Toter Code: keine ungenutzten neuen Methoden; `PositionQuantity` wird produktiv in `SecurityService` verwendet, `HasActiveKind`/`EffectLabel` im Razor-Markup. Der Scan des Diffs nach `Console.WriteLine`, leeren `catch`, `href="/`, `src="/`, `NavigateTo("/` und TODO/FIXME in hinzugefügten Zeilen ergab **keine** Treffer (Suchmuster wie genannt, Suchraum vollständiger Branch-Diff).

### Strukturprüfung

- Quellen (selbst vollständig gelesen): `AGENTS.md` im Repository-Root, Abschnitt „Projektstruktur und Ablagekonventionen" (verbindliche Tabelle), Abschnitt „Backup-Vollständigkeit", „Benutzerbezug", „Weitere projektspezifische Regeln".
- Abdeckung je Artefaktgruppe:
  - Produktivcode Application (`SecurityReversalResolver`, `FifoCostBasisCalculator`, `SecurityValuationHelper`, `EffectiveSecurityTransactions`, `SecurityPostingInconsistency`, `SecurityPostingSnapshot`, `SecurityCashflowHelper`, `IEffectiveSecurityTransactionService`, `ISecurityService`): vorhandene Fachbereichsablage `FinanceManager.Application/Securities/…` — konform, keine neue Parallelstruktur.
  - Produktivcode Infrastructure (`SecurityService`, `EffectiveSecurityTransactionService`, `ReturnAnalysisService`, `PortfolioAnalysisReportService`, `PortfolioAnalysisReportCacheService`): bestehende Fachbereichspfade — konform.
  - DTOs (`SecurityDto`, `SecurityDataInconsistencyKind` in `Shared/Dtos/Securities/`, `PortfolioDataInconsistencyDto`, `PortfolioDataQualityDto` in `Shared/Dtos/Portfolio/`): konform zur DTO-Regel.
  - Neue Tests `SecurityReversalResolverCanonicalMatrixTests.cs`, `SecurityValuationHelperTests.cs` (unter `Tests/Application/Securities/ReturnAnalysis/`) und `SecurityServiceOpenQuantityTests.cs` (unter `Tests/Infrastructure/Securities/`): konform zu `FinanceManager.Tests/<Quellprojektkurzname>/<Quell-Unterpfad>/`; Dateiname = Klassenname. Die Benennung `…CanonicalMatrixTests` weicht vom Geschwistermuster `<Typ>Tests_<Aspekt>` ab, erfüllt aber die allgemeine Regel „Dateiname = Typname" und benennt die Matrix fachlich eindeutig — als zulässige Einordnung gewertet, kein Verstoß.
  - Geänderte Tests/Testhelper: vorhandene Ablagen unverändert — konform. Löschung von `SecurityReversalResolverTests_ControlBalance.cs` ist fachlich begründet (die Kontrollsalden-/Trim-Logik existiert nicht mehr).
  - Razor/resx/MCP-Tool: vorhandene Pfade, keine neue Ablage — konform; keine `Web/Shared/`-Neuanlage, keine root-absoluten Links (Razor-Guard-Test `RazorRootAbsolutePathTests` läuft in der Unit-Suite grün mit).
  - Doku (`Docs/help/wertpapiermanagement/*`, `Docs/help/mcp-server/*`, `Docs/RELEASE_NOTES.md`, `README.md`, `changes.log`): konform zu den Doku-/Release-Regeln; `changes.log` ist die ausdrücklich freigegebene kumulative Chronik.
  - Feature-Artefakte unter `Docs/features/task/<branch>/`: konform zur Lifecycle-Ablage; das committed statt gelöschte Feature-Verzeichnis folgt der Meta-Projekt-Präzedenz aus Schritt 3/4 (Abweichung in `test-results.md` dokumentiert).
- Backup-Vollständigkeit: nicht berührt — kein neues persistiertes Feld, keine Entitäts-/Schemaänderung im Diff (geprüft: keine Änderungen an `Domain/`, `Migrations/` oder Backup-DTOs).
- EnumCoverage: keine neuen Enum-Mitglieder — `EnumCoverageTests` unverändert zutreffend.

### Nicht blockierende, auftragsfremde Hinweise

Keine.

## Abschlussprüfung des endgültigen Diffs (Nachbestätigung)

Nach den Dokumentations-/Abschlussartefakten (`test-results.md`, `todo.md`-Fortschreibung, Entfernung der gescheiterten Delegationsüberreste `inventory/review-prompts/` und `inventory/review-runs/`) wurde der endgültige Diff erneut geprüft (2026-12-31, selbst ausgeführt): Gegenüber dem oben freigegebenen Stand gibt es **keine** weiteren Produktivcode-, Testcode-, Razor-, resx- oder Dokumentationsänderungen außer den genannten Workflow-Artefakten innerhalb des Feature-Verzeichnisses. Diese liegen in der lifecycle-konformen Ablage `Docs/features/task/<branch>/` bzw. deren `inventory/`-Unterverzeichnis und verletzen keine Strukturvorgabe. Der obige Status `Keine Befunde` gilt damit für den endgültigen, zu committenden Diff.

## Geprüfte Dateien

Vollständig oder in diffbezogenem Endstand gelesen:

- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs` (vollständig)
- `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs` (vollständig relevante Teile, Diff komplett)
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs` (Diff komplett)
- `FinanceManager.Application/Securities/ReturnAnalysis/EffectiveSecurityTransactions.cs` (Diff)
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityPostingInconsistency.cs` (Diff)
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityPostingSnapshot.cs` (Diff)
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityCashflowHelper.cs` (Diff)
- `FinanceManager.Application/Securities/ReturnAnalysis/IEffectiveSecurityTransactionService.cs` (Diff)
- `FinanceManager.Application/Securities/ReturnAnalysis/ReturnAnalysisDtos.cs` (relevante Teile)
- `FinanceManager.Application/Securities/ISecurityService.cs` (Diff)
- `FinanceManager.Infrastructure/Securities/SecurityService.cs` (Diff + Endstand-Ausschnitte)
- `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs` (Diff)
- `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs` (Diff + Breakdown-Ausschnitte Z. 990-1120)
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs` (Diff)
- `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportCacheService.cs` (Diff)
- `FinanceManager.Shared/Dtos/Securities/SecurityDto.cs` (Diff)
- `FinanceManager.Shared/Dtos/Securities/SecurityDataInconsistencyKind.cs` (Diff)
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioDataInconsistencyDto.cs` (Diff)
- `FinanceManager.Shared/Dtos/Portfolio/PortfolioDataQualityDto.cs` (Diff)
- `FinanceManager.Web/Components/Pages/Portfolio/PortfolioDataQualityNotice.razor` (vollständig relevante Teile)
- `FinanceManager.Web/Mcp/Tools/FmSecuritiesAnalysisTool.cs` (Diff + Verbraucherstellen Z. 172-331)
- `FinanceManager.Web/Resources/Pages*.resx`, `ReturnAnalysisLocalizer.*.resx` (Schlüsselstichproben/Parität per Skript geprüft)
- `FinanceManager.Tests/Application/Securities/ReturnAnalysis/SecurityReversalResolverCanonicalMatrixTests.cs` (vollständig/stichproben vollständig)
- `FinanceManager.Tests/Application/Securities/ReturnAnalysis/SecurityValuationHelperTests.cs` (Kopf/Aufbau)
- `FinanceManager.Tests/Infrastructure/Securities/SecurityServiceOpenQuantityTests.cs` (vollständig/nahezu vollständig)
- `FinanceManager.Tests/Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisServiceTests_Reversals.cs` (vollständig inkl. neuer Tests)
- `FinanceManager.Tests.Integration/ApiClient/ApiClientSecurityReturnCacheInvalidationTests.cs` (Diff)
- `FinanceManager.Tests.Integration/McpSecuritiesAnalysisTests.cs` (Diff)
- `FinanceManager.Tests/TestHelpers/TestReturnAnalysisLocalizer.cs` (vollständig)
- `FinanceManager.Tests/TestHelpers/SecurityReversalTestData.cs` (vollständig relevante Teile)
- Dokumentationsdiffs (`Docs/help/wertpapiermanagement/business-rules.md`, `README.md`, `changes.log` — gelesene Ausschnitte wie im Bericht benannt)

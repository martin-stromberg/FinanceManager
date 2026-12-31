# Plan-Review: openQuantity-Stornokorrektur (Schritt 5, #734)

**Status:** Vollständig umgesetzt

Datum: 2026-12-31
Prüfer: Lifecycle-interner Review in-process (Fortsetzungslauf; ersetzt die gescheiterten headless Delegationen aus `inventory/review-prompts`/`inventory/review-runs`, die als nicht ausgeführt gelten)
Geprüfter Stand: uncommitteter Arbeitsstand auf dem Schritt-Branch, Diff-Basis `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a` (57 geänderte Dateien, 1331+/2046−), zzgl. zwei in dieser Fortsetzung ergänzte Tests in `ReturnAnalysisServiceTests_Reversals.cs` sowie ein neuer Schlüssel in `TestReturnAnalysisLocalizer.cs`.

## unbewiesen

- Die produktiven Kontrollwerte aus #734 (STOXX `168,12989`, MSCI EM `61,30584`, Xtrackers `0`, S&P 500 `107,86266`) sind laut Plan ausdrücklich kein lokaler Beweis und bleiben der späteren produktiven Verifikation vorbehalten — sie werden hier bewusst nicht bewiesen.
- Die synthetischen STOXX-/MSCI-Äquivalenztests liegen in `PortfolioAnalysisReportServiceTests_Reversals.cs`; ihre Grünheit wird dem Testlauf in `test-results.md` entnommen und nicht in diesem Review erneut ausgeführt.

## kaputt

- Keine.

## unbekannt

- Keine neuen; die produktive Restkonstellation-Vielfalt bleibt wie in `plan-check.md` vermerkt der Produktivverifikation vorbehalten.

## Prüfung der Arbeitspakete gegen den Implementierungsstand

### Arbeitspaket 1 — Kanonischer Resolver (`SecurityReversalResolver.cs`) — erfüllt

Selbst gelesen (Datei vollständig, 354 Zeilen):

- Verknüpfungsgraph über beide Referenzfelder inklusive eingehender Referenzen: `BuildReferenceGraph` (Z. 97-140) bildet Counterparties und incidentReferences bidirektional.
- Elimination nur bei isoliertem, wechselseitig korrekt verknüpftem Paar: `IsIsolatedCompletePair` (Z. 181-190) verlangt `ReversalForPostingId == original.Id`, keine Zusatzreferenzen und einzige Gegenpartei beidseitig.
- Wertkonsistenz ist kein Eliminationskriterium: anomale Paare werden eliminiert **und** als `CounterpartMismatch` diagnostiziert (Z. 168-177); wertkonsistente Paare werden neutral in `EliminatedPairCounts` gezählt.
- Preliminary-Replacement-Sonderfall in `IsConsistentPair` (Z. 202-214) erhalten.
- Nicht eliminierte verknüpfte Buchungen bleiben wirksam und werden genau einmal markiert: `MarkLinkedInconsistencies` (Z. 227-259) — `CounterpartMissing`/`CounterpartNotLinkedBack`/`CounterpartMismatch`, ohne Trimmen oder Matching.
- Unverknüpfte negative Buy-Mengen bleiben wirksam und werden `UnlinkedReversal` (Z. 240-243). Kein Menge/Betrag/Datum-Matching mehr vorhanden — die alte Matching-/Trim-Logik ist vollständig entfernt (Diff −2046 Zeilen überwiegend in dieser Datei und den alten Tests; die Datei `SecurityReversalResolverTests_ControlBalance.cs` wurde gelöscht).
- Gruppenregel: Gebühren/Steuern nur dann nicht wirksam, wenn **alle** Hauptbuchungen der Gruppe durch vollständige Paare eliminiert sind: `ApplyGroupInactivityRule` (Z. 281-306).
- `ActiveTransactions` ohne Trim/Ausschluss aus allen wirksamen Buchungen, Originalwerte verbatim (Z. 314-333).

### Arbeitspaket 2 — Positionsmengen (`FifoCostBasisCalculator`, `SecurityValuationHelper`) — erfüllt

- `FifoCostBasisCalculator` (Diff gelesen): `TotalSharesHeld` ist jetzt die vorzeichenrichtige Nettomenge; Phantomregel (`net <= 0` mit offenen Lots) weist `0` aus und verwirft die Lots nur positionsseitig (`DiscardedLots`), Lot-Kostenbasis und realisierte Gewinne unverändert.
- `SecurityValuationHelper` (Diff gelesen): `SharesHeldOnDate` ohne Null-Klemme, mit FIFO-Lot-Replay für die Phantomregel — aktuelle (`PositionQuantity`) und stichtagsbezogene Berechnung teilen dieselbe Semantik über `CalculatePositionQuantityState`. Negative Buy-Mengen legen keine Lots an und kürzen nicht (nur positive Buys erzeugen Lots, nur Sells konsumieren).

### Arbeitspaket 3 — SecurityService — erfüllt

- `IEffectiveSecurityTransactionService` injiziert; direkte SQL-Summenformel vollständig entfernt (Diff `SecurityService.cs`).
- `ListAsync` lädt die effektive Basis einmal gebündelt (`LoadAsync(ownerUserId, null, ct)`) und berechnet je Security `SecurityValuationHelper.PositionQuantity` — kein N+1; Kategorienamen ebenfalls gebündelt.
- `GetAsync`/Archivierung verwenden denselben Wert über `ComputeOpenQuantityAsync`; Archivierung blockiert bei `openQuantity != 0` (Z. 153-161), Fehlmengen → `0`.

### Arbeitspaket 4 — Diagnose und Vertragsdokumentation — erfüllt

- XML-Kommentare von `SecurityDataInconsistencyKind`, `SecurityDto.OpenQuantity`, `EffectiveSecurityTransactions`, `SecurityPostingInconsistency` auf die kanonische Semantik umgeschrieben (Diffs gelesen); kein neues Enum-Mitglied — `EnumCoverageTests` unberührt und weiterhin vollständig.
- `PortfolioDataInconsistencyDto` trägt `RemainsEffective`; `PortfolioAnalysisReportService` gruppiert nach (Kind, RemainsEffective) und sortiert deterministisch.
- `PortfolioDataQualityNotice.razor`: neue Wirkungs-Spalte, drei Zusammenfassungsvarianten, Erklärtexte für wirksame Reste/anomal eliminierte Paare; resx-Schlüssel in neutral/de/en vollständig und paritätisch (je 7 neue Schlüssel, veraltete Schlüssel `Explain_Excluded`/`TrimmedBuysHint` in allen drei Dateien entfernt — selbst per `grep` geprüft).
- MCP-Toolbeschreibung `FmSecuritiesAnalysisTool` erklärt negative `openQuantity`, Elimination, wirksame Reste und Phantomregel.
- Interner Link in `SecurityLink` relativ (`card/securities/{id}?back=…`) — keine root-absoluten Pfade eingeführt.

### Arbeitspaket 5 — Verbraucher- und Pipeline-Tests — erfüllt

- Kanonische Beispielmatrix 1-12 als nummerierte Tests in `SecurityReversalResolverCanonicalMatrixTests.cs` (12 `[Fact]`-Methoden, selbst gezählt) — entspricht der plan-check-Empfehlung zur eindeutigen Benennung.
- `SecurityServiceOpenQuantityTests` (10 Tests) inklusive geforderter Mehr-Wertpapier-Prüfung der gebündelten `ListAsync` (`ListAsync_ShouldCalculateIndependentCanonicalQuantities_ForMultipleSecurities`) — die kritische plan-check-Ergänzung ist umgesetzt.
- Archivierungstests: positiv/negativ blockiert, Phantom `0` erlaubt (Tests Z. 128-166).
- `ReturnAnalysisServiceTests_Reversals`: Negativpositions-, Serien- und IRR-Sichtbarkeitstests vorhanden; in dieser Fortsetzung ergänzt: CAGR-Enddatum (`GetReturnSummaryAsync_ShouldExtendCagrPeriodToToday_WhenPositionIsNegative`) und Breakdown-Label (`GetKpiBreakdownsAsync_ShouldUseNegativeInconsistentLabel_WhenPositionIsNegative`) — die vom Vorgängerlauf gemeldete Testlücke ist geschlossen.
- Obsolete #740-Tests (Matching/Trimmen/Ausschluss) sind ersetzt statt numerisch angepasst: 1192 gelöschte vs. 479 neue Testzeilen im Testdiff; `SecurityReversalResolverTests_ControlBalance.cs` (14 Tests) entfernt.
- MCP-/Statistik-/Positionsfilter-Verbraucher verwenden denselben DTO-Wert (`openQuantity != 0` für positionCount, `valueEur` aus demselben Wert) — `FmSecuritiesAnalysisTool.cs` Z. 172-321 selbst gelesen.

### Arbeitspaket 6 — Hilfe, Doku, Entblockungsvermerk — erfüllt mit Einordnung

- `Docs/help/wertpapiermanagement/business-rules.md`, `api.md`, `ablauf-*.md`, `beschreibung.md`, `datenmodell.md` sowie MCP-Hilfe (`api.md`, `beschreibung.md`, `business-rules.md`) angepasst (Diff-Stichprobe business-rules.md gelesen: kanonische Paar-/Rest-/Gruppen-/Phantomsemantik korrekt beschrieben, Cache-Schemaversion `"9"` konsistent zum Code `PortfolioAnalysisReportCacheService.cs:25`).
- `README.md` und `changes.log` beschreiben die neue Semantik (Diff gelesen).
- Entblockungsvermerk #734: dokumentiert in `test-results.md` (Abschnitt Entblockungsdokumentation) und im Abschlusscommit (`Closes #734`); formale Blocker-Beziehungen werden nicht verändert, kein GitHub-Kommentar wegen No-Push-Constraint — entspricht der in `plan.md` Offene-Punkte vorgeschlagenen Form.

## Akzeptanzszenarien/Vollständigkeitskriterien der Anforderung

| Kriterium | Nachweis | Bewertung |
|---|---|---|
| Vollständige Storno-Paare ohne Positionsbeitrag | Matrix 1-3, `GetAsync_ShouldExcludeConsistentReversalPair` | Erfüllt |
| Negative Storno-Mengen nicht betragsmäßig positiv | `ListAsync_ShouldKeepInconsistentOneSidedReversalEffective` (60−50=10), Matrix 11, `GetAsync_ShouldIncludeUnlinkedNegativeReversalBuy_WithSignedQuantity` | Erfüllt |
| Historische Verkaufsvorzeichen als dokumentierte Kompatibilitätsregel | `CalculatePositionQuantityState` (Sell betragsmäßig), XML-Doku, business-rules.md | Erfüllt |
| Aktuelle/stichtagsbezogene Berechnung gemeinsame Semantik | `PositionQuantity`/`SharesHeldOnDate` teilen `CalculatePositionQuantityState`; `SecurityValuationHelperTests` | Erfüllt |
| Inkonsistenzanzeige über bestehende #740-Diagnose, nicht neu gebaut | Nur `PortfolioDataQualityNotice`/DTO erweitert, keine neue Anwendung | Erfüllt |
| UI/API/MCP-Wertgleichheit | Ein gemeinsamer DTO-Wert aus `ISecurityService`; UI-Renditeanalyse nutzt `TotalSharesHeld` aus derselben FIFO-Nettomenge | Erfüllt |
| Verbraucher-Gegenprobe (Archivierung, Statistik, Marktwerte, valueEur, Positionsfilter, UI) | Testabdeckung siehe oben; MCP-Verbraucher selbst gelesen | Erfüllt |
| Doku zu negativem openQuantity | MCP-Tooltext, help/api.md, business-rules.md | Erfüllt |
| Entblockungsdokumentation #734 | test-results.md + Abschlusscommit | Erfüllt |

## Ergebnis

**Vollständig umgesetzt.** Keine offenen Planelemente. Die beiden in dieser Fortsetzung ergänzten Tests sind selbst implementierte Nachholpflicht aus dem Vorgängerbericht und wurden vor diesem Review in die Bewertung einbezogen (fokussierter Lauf 14/14 bestanden).

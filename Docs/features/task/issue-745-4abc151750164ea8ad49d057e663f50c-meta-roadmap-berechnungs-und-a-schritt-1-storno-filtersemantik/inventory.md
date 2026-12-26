# Inventur: Storno- und Filtersemantik für wirksame Wertpapiertransaktionen

**Schritt:** Meta-Projekt #745, Entwicklungsschritt 1  
**Art des Schritts:** reine Semantik-/Dokumentationsdefinition; keine Produktimplementierung  
**Projektinventur:** `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/inventory.md` sowie `inventory/logic.md` und `inventory/querschnitt.md`

## 1. Ergebnis in Kürze

1. Es existiert bereits ein gemeinsamer #740-Pfad für die Analysekette: `IEffectiveSecurityTransactionService` lädt owner-scharf alle Wertpapierpostings und wendet je Wertpapier `SecurityReversalResolver.Resolve` an. Portfoliobericht und Einzelwertpapier-Renditeanalyse nutzen nur noch dessen `ActiveTransactions`.
2. Der aktuelle Positionspfad für `openQuantity` (`SecurityService`) ist davon getrennt und weiterhin storno-blind. Er summiert alle Buy-/Sell-Postings und normalisiert negative Mengen über den Vorzeichenfaktor; genau dadurch kann eine negative Storno-Menge wie eine positive Kaufmenge wirken.
3. Die bestehende #740-Resolver-Implementierung ist **nicht** deckungsgleich mit der vom Anwender verbindlich bestätigten Zielsemantik für Altbestände:
   - Implementiert: vollständig konsistente Paare werden eliminiert; verlinkte, aber fehlende, einseitige oder widersprüchliche Reste werden aus der Berechnung ausgeschlossen und als Inkonsistenz gemeldet.
   - Verbindlich definiert werden soll: vollständig bidirektional verlinkte Paare werden auch bei Vorzeichen-/Wertanomalien als Ganzes eliminiert und bei anomalen Werten zusätzlich als Dateninkonsistenz ausgewiesen; einseitige, unvollständige oder nicht eindeutig zuzuordnende Reste bleiben dagegen wie aktive Buchungen in der Berechnung und werden nur sichtbar markiert.
4. Die #740-Datenqualitätsdiagnose existiert bereits als kompakte UI-/DTO-Diagnose im Depot-Analysebericht (`PortfolioDataQualityDto`, `PortfolioDataQualityNotice.razor`). Ihre Texte und XML-/DTO-Kommentare beschreiben Reste aktuell überwiegend als „ausgeschlossen“ und müssen deshalb später an die kanonische Zielsemantik angepasst werden. In diesem Schritt wird sie nur als Ausgangsbasis dokumentiert, nicht geändert.
5. Die Geldseite ist bewusst anders entschieden: Für #735 ist die Rohsumme inklusive invertierter Storno-Vorzeichen kanonisch. Die Abstimmungssicht #739 erhält zusätzlich clientseitig wählbare Modi (`excludeReversalPairs`, `includeAll`, `netted`). Diese Regeln dürfen nicht mit der Wertpapier-Mengen-/FIFO-Paarsemantik vermischt werden.

## 2. Verbindliche fachliche Eingangslage

### 2.1 Schrittauftrag

Der Projektplan verlangt eine verbindliche fachliche Referenzdefinition für Auswahl und Bewertung wirksamer Wertpapiertransaktionen und ihre Auffindbarkeit in den betroffenen Einzelissues #734, #740, #741 und #742. Explizit gefordert sind:

- vollständig stornierte Paare haben netto keinen Positionsbeitrag;
- negative Storno-Mengen dürfen nicht betragsmäßig positiv gewertet werden;
- bidirektional verlinkte Paare werden auch bei Vorzeichenanomalien als Ganzes eliminiert und bei anomalen Werten zusätzlich als Inkonsistenz ausgewiesen;
- einseitige, unvollständige oder nicht eindeutig zuzuordnende Reste werden nicht ausgeschlossen oder geraten, sondern zunächst wie aktive Buchungen behandelt und sichtbar markiert;
- die Sichtbarmachung erfolgt über die bestehende kompakte #740-Datenqualitäts-/Storno-Diagnose, ohne neue separate Datenqualitätsanwendung;
- historisch inkonsistente Verkaufsvorzeichen sind eine eigenständige Kompatibilitätsregel;
- Geldseite #735, Wertpapierseite und Abstimmungssicht #739 sind eindeutig abzugrenzen;
- der #740-Stand ist Ausgangsbasis und wird nicht erneut implementiert.

Quelle: `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md`, Schritt 1; `requirement.md` Abschnitt 2.1/2.4/2.5/2.7.

### 2.2 Anwenderbestätigungen

Die für diesen Schritt maßgeblichen Bestätigungen sind im Projektbeleg `clarifications.md` konsolidiert:

- **Geldseite:** Rohsumme inklusive invertierter Storno-Vorzeichen ist kanonisch (Entscheidung zu #735).
- **Wertpapierseite:** Mengen-/FIFO-Paarsemantik bleibt davon unberührt (ebenfalls #735-Entscheidung).
- **Altbestände:** vollständig bidirektional verlinkte Paare werden als Ganzes eliminiert, auch bei Vorzeichenanomalien; unvollständige/widersprüchliche Konstellationen werden nicht geraten, sondern gekennzeichnet und bis zur Klärung wie aktive Buchungen behandelt (#734-Zielrichtung, im Projektbeleg als verbindlich bestätigt).
- **Sichtbarkeit:** keine neue separate Datenqualitätsanwendung; die #740-Diagnose ist der vorgesehene Sichtbarkeitsweg.
- **#739:** `excludeReversalPairs` als Default, `includeAll`, `netted`; unvollständige/widersprüchliche Paare erzeugen einen Warnhinweis statt geratener Korrektur.

## 3. Ist-Architektur und relevante Codebelege

### 3.1 Persistenz und Storno-Erzeugung

| Bereich | Beleg | Ist-Verhalten |
|---|---|---|
| Posting-Modell | `FinanceManager.Domain/Postings/Posting.cs:296-325` | `Quantity`, `ReversedByPostingId` und `ReversalForPostingId` sind persistente Felder; `ReversedByUserId`/`ReversedAtUtc` dokumentieren die Storno-Ausführung. |
| Einzelstorno | `FinanceManager.Infrastructure/Postings/PostingReversalService.cs:479-503` | Die Storno-Buchung erhält denselben Typ und dieselbe Zielreferenz wie das Original, aber `-original.Amount` und bei vorhandener Menge `-original.Quantity`; sie verweist per `SetReversalFor(original)` auf das Original. |
| Gegenmarkierung | `FinanceManager.Infrastructure/Postings/PostingReversalService.cs:450-465` | Das Original wird per `SetReversedBy` und bei relationalen Providern durch einen atomaren guarded Update als storniert markiert. |
| Ersetzung vorläufiger Buchungen | Projektinventur `inventory/querschnitt.md:67-74` | Es existiert zusätzlich eine Ersetzungskodierung mit Betrag `0`/Menge `null`; der Resolver enthält dafür einen eigenen Paar-Sonderfall. |

### 3.2 Gemeinsamer #740-Lade- und Auflösungspfad

| Komponente | Beleg | Ist-Verhalten |
|---|---|---|
| Vertrag | `FinanceManager.Application/Securities/ReturnAnalysis/IEffectiveSecurityTransactionService.cs:3-18` | Gemeinsamer Lader für die „effective security transaction basis“; Ergebnis je Wertpapier. |
| Lader | `FinanceManager.Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionService.cs:29-84` | Owner-scharfer Join über `Securities`, nur Postings mit `SecuritySubType`; lädt Id, BookingDate, Typ, Amount, Quantity, GroupId, beide Storno-Referenzen und `IsPreliminary`; ruft je Wertpapier `SecurityReversalResolver.Resolve`; protokolliert Inkonsistenzen als Warning. |
| Resolver-Einstieg | `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs:5-14` und `37-69` | Reine, datenbankfreie Regel je Wertpapier. Pipeline: konsistente Paare eliminieren → verlinkte Reste ausschließen → unverlinkte negative Buy-Quantities matchen → Kontrollsalden-/Phantomkorrektur → Gruppen vervollständigen. |
| Ergebnisvertrag | `FinanceManager.Application/Securities/ReturnAnalysis/EffectiveSecurityTransactions.cs:5-18` | `ActiveTransactions`, `EliminatedPairCounts` je Subtyp, `Inconsistencies`. |
| Posting-Snapshot | `FinanceManager.Application/Securities/ReturnAnalysis/SecurityPostingSnapshot.cs:5-30` | Resolver-Eingabe inklusive beider Storno-Referenzen und `IsPreliminary`. |
| Inkonsistenzzeile | `FinanceManager.Application/Securities/ReturnAnalysis/SecurityPostingInconsistency.cs:5-18` | PostingId, Typ, Datum und Grund einer ausgeschlossenen oder getrimmten Buchung. |

### 3.3 Aktuelle Resolver-Pipeline im Detail

| Schritt | Beleg | Implementierte Semantik |
|---|---|---|
| Konsistente Paare | `SecurityReversalResolver.cs:75-105` | Gegenseitig verlinkte Paare desselben Subtyps werden eliminiert, wenn Betrag exakt negiert und Mengen exakt entgegengesetzt sind (oder wenn der vorläufige Ersetzungssonderfall mit Betrag `0`/Menge `null` zutrifft). |
| Verlinkte Reste | `SecurityReversalResolver.cs:118-168` | Referenzen ohne vorhandenes Gegenstück erzeugen `CounterpartMissing`; nicht zurückverlinkende Referenzen `CounterpartNotLinkedBack`; gegenseitig verlinkte, aber nicht konsistente Paare `CounterpartMismatch`. Alle diese Buchungen werden aktuell ausgeschlossen. |
| Unverlinkte negative Buy-Mengen | `SecurityReversalResolver.cs:174-204`, `221-271` | Negative Buy-Quantities ohne verwertbare Verknüpfung werden als `UnlinkedReversal` behandelt und anhand exakt gleicher positiver Menge, Datumsnähe und invertiertem Betrag einem Kauf zugeordnet; der Kandidat wird ausgeschlossen. |
| Kontrollsalden/Phantomvermeidung | `SecurityReversalResolver.cs:278-469` | Ein FIFO-artiger Tageslauf vergleicht offene Bestände mit offenen Stornomengen und trimmt oder schließt Käufe newest-first aus, um Phantompositionen zu vermeiden. |
| Gruppenvervollständigung | `SecurityReversalResolver.cs:492-511` | Fees/Taxes einer Gruppe ohne aktive Hauptbuchung werden als `GroupPartiallyReversed` ausgeschlossen. |
| Ergebnisbildung | `SecurityReversalResolver.cs:518-555` | Nur nicht eliminierte und nicht ausgeschlossene Buchungen werden als aktiv ausgegeben; ausgeschlossene oder getrimmte Buchungen erzeugen Inkonsistenzeinträge. |

### 3.4 Verbraucher des #740-Pfads

| Verbraucher | Beleg | Nutzung |
|---|---|---|
| Einzelwertpapier-Renditeanalyse | `FinanceManager.Infrastructure/Securities/ReturnAnalysis/ReturnAnalysisService.cs:1272-1277` | Nutzt ausschließlich `ActiveTransactions` des gemeinsamen Laders. |
| Depot-Analysebericht | `FinanceManager.Infrastructure/Portfolio/PortfolioAnalysisReportService.cs:19-38`, `96-148` | Nutzt denselben Lader; FIFO wird auf `ActiveTransactions` gerechnet; eliminierte Paare und Inkonsistenzen werden im Report aggregiert. |
| FIFO/Phantomposition | `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs:113-125`, `145-152` | Berechnet die Nettomenge aus Käufen minus Absolutwerten der Verkäufe; verbleibende Lots bei nichtpositivem Nettobestand werden als Phantomposition verworfen. |
| Datenqualitätsaggregation | `PortfolioAnalysisReportService.cs:150-212` | Aggregiert `EliminatedPairCounts` und gruppiert Resolver-Inkonsistenzen je Wertpapier/Art; ergänzt FIFO-Phantompositionen. |
| UI-Diagnose | `FinanceManager.Web/Components/Pages/Portfolio/PortfolioDataQualityNotice.razor:7-67`, eingebunden in `PortfolioAnalysisReportPage.razor:54-57` | Kompakte Warnung und Infozeile im Depotbericht; zeigt eliminierte Paare je Subtyp sowie Inkonsistenzarten, Anzahl und Zeitraum. |
| Diagnose-DTO | `FinanceManager.Shared/Dtos/Portfolio/PortfolioDataQualityDto.cs:3-13` | Enthält `EliminatedPairs` und `Inconsistencies`; Kommentar beschreibt Reste aktuell als „remain excluded“. |
| Inkonsistenzarten | `FinanceManager.Shared/Dtos/Securities/SecurityDataInconsistencyKind.cs:3-26` | `CounterpartMissing`, `CounterpartNotLinkedBack`, `CounterpartMismatch`, `GroupPartiallyReversed`, `UnlinkedReversal`, `PhantomPosition`. |

### 3.5 Getrennter Positionspfad `openQuantity`

| Pfad | Beleg | Ist-Verhalten |
|---|---|---|
| Listenabruf | `FinanceManager.Infrastructure/Securities/SecurityService.cs:35-48` | Summe über **alle** Buy-/Sell-Postings ohne Storno-Filter; Formel `Quantity × (Buy:+1/Sell:-1) × signum(Quantity)`. |
| Einzelpositionsberechnung/Archivierung | `SecurityService.cs:146-155`, `238-244` | Dieselbe storno-blinde Formel; positive `openQuantity` blockiert Archivierung. |
| REST/UI/MCP | Projektinventur `inventory/querschnitt.md:43-54` | REST, UI und MCP exponieren denselben Wert; daher sind sie untereinander konsistent, aber gemeinsam von der Analysekette abweichend. |

Die Formel hat zwei verschiedene, nicht zu vermischende Wirkungen:

- Für normale Verkäufe macht sie positive und negative gespeicherte Verkaufs-Mengen kompatibel (`Sell` zieht immer den Absolutbetrag ab).
- Für Storno-Buchungen vom Typ `Buy` mit negativer Menge macht sie dieselbe negative Menge positiv und erhöht dadurch den Bestand, wenn das Paar nicht vorher eliminiert wird.

## 4. Abweichung zwischen Ist-Semantik und bestätigter Zielsemantik

| Fall | Implementierter #740-Stand | Verbindlich zu definierende Zielsemantik | Abweichung |
|---|---|---|---|
| Vollständig bidirektional verlinktes, exakt konsistentes Paar | Als Paar eliminiert | Als Paar eliminiert | keine |
| Vollständig bidirektional verlinktes Paar mit anomalen Vorzeichen/Werten | Beide Seiten als `CounterpartMismatch` ausgeschlossen; **kein** `EliminatedPairCount` | Als Ganzes eliminiert; zusätzlich als Dateninkonsistenz ausweisen | **semantisch abweichend** |
| Einseitig verlinkte Buchung/Paarreste | Beide vorhandenen Seiten als `CounterpartNotLinkedBack` ausgeschlossen | Wie aktive Buchungen behandeln und sichtbar markieren | **semantisch abweichend** |
| Referenz ohne vorhandenes Gegenstück | Verweisende Buchung als `CounterpartMissing` ausgeschlossen | Wie aktive Buchung behandeln und sichtbar markieren | **semantisch abweichend** |
| Negative Buy-Menge ohne verwertbare Verknüpfung | Raten/Matching gegen gleiche Kaufmenge; Ausschluss/Trimmen von Kandidaten; `UnlinkedReversal` | Nicht raten; wie aktive Buchung behandeln und sichtbar markieren | **semantisch abweichend** |
| Gruppen-Fees/Taxes ohne wirksame Hauptbuchung | Als `GroupPartiallyReversed` ausgeschlossen | Zieldefinition muss gruppenbezogene Nebenbuchungen eindeutig einordnen; sie folgen der wirksamen Hauptbuchung und dürfen nicht eigenständig geraten werden | **präzisierungsbedürftig** |
| Phantomposition | FIFO-Lots werden verworfen und als `PhantomPosition` gemeldet | Sichtbarkeitsprinzip bleibt; konkrete Positionswirkung muss aus der aktiven Zielbasis folgen, nicht aus lokaler Raterei | **präzisierungsbedürftig** |

Die Abweichung ist bewusst als zentraler Befund zu dokumentieren: Die Referenzdefinition darf die bestehende Implementierung nicht zur kanonischen Wahrheit erklären, sondern muss die bestätigte Produktsemantik festlegen und die Implementierungslücke benennen.

## 5. Vorzeichen- und Mengenkonventionen

Aus Code und Issue #734 ergibt sich folgende Ausgangslage:

- Neue reguläre Storno-Buchungen werden mit exakt negiertem Betrag und exakt negierter Menge erzeugt (`PostingReversalService.cs:483-501`).
- Ein Buy ist mengenmäßig typischerweise positiv, ein Sell mengenmäßig typischerweise negativ; zumindest historische/manuelle Bestände können aber abweichen.
- `FifoCostBasisCalculator.ProcessSell` dokumentiert ausdrücklich die Kompatibilitätsregel: Verkaufsmengen werden per `Math.Abs` interpretiert, sodass negative Importe und positive manuelle Einträge beide als Abgang funktionieren (`FifoCostBasisCalculator.cs:195-198`).
- Diese Kompatibilität normaler Verkäufe ist **keine** Storno-Regel. Sie darf nicht dazu führen, dass negative Storno-Mengen vom Typ Buy als positive Kaufmengen verstanden werden.
- Der storno-blinde `SecurityService`-Pfad vermischt genau diese beiden Regeln über den Vorzeichenfaktor (`SecurityService.cs:42-47`, `242-244`).

## 6. Geldseite und Abstimmungssicht als Abgrenzung

### Geldseite nach #735

Die bestätigte #735-Entscheidung lautet: Für Salden und Aggregate ist die **Rohsumme inklusive invertierter Storno-Vorzeichen** kanonisch. Das Paar-Matching der Wertpapierseite ist für diese Geldseite nicht erforderlich. Bei vollständigen invertierten Paaren ist die Rohsumme numerisch null; unvollständige Geldbuchungen bleiben als reale Kontowirkung sichtbar.

### Abstimmungssicht nach #739

Für den geplanten serverseitigen Abstimmungsvertrag sind drei clientseitige Modi verbindlich:

- `excludeReversalPairs` (Default): vollständige Storno-Paare einschließlich beider Seiten entfernen, auch über Periodengrenzen hinweg;
- `includeAll`: alle Buchungen ungefiltert liefern;
- `netted`: Rohsumme inklusive invertierter Storno-Vorzeichen bilden.

Bei vollständigen Paaren sind `excludeReversalPairs` und `netted` in der Betragsumme numerisch identisch, unterscheiden sich aber konzeptionell: Der erste Modus benötigt Paarwissen und entfernt Paare, der zweite summiert lediglich vorzeichenrichtig. Unvollständige oder widersprüchliche Paare lösen einen Warnhinweis wie `incompleteReversalsDetected` aus und dürfen nicht geraten werden.

### Wertpapierseite

Die Wertpapierseite benötigt dagegen eine echte Mengen- und Paarsemantik, weil FIFO-Lots, Positionsmengen und Archivierung nicht durch eine reine Betrags- oder Mengenrohsumme korrekt bestimmt werden können. Ihre Zielsemantik ist Gegenstand der zu erstellenden Referenzdefinition.

## 7. Bestehende Dokumentation

| Dokument | Beleg | Einordnung |
|---|---|---|
| `Docs/help/wertpapiermanagement/business-rules.md` | Abschnitt „Storno-Elimination vor der Berechnung (Issue #740)“ | Dokumentiert die implementierte #740-Regel inklusive Ausschluss unvollständiger/widersprüchlicher Reste. Diese Beschreibung entspricht nicht vollständig der bestätigten Zielsemantik und ist nach einer späteren Implementierung bzw. im Rahmen von Doku-Pflege zu aktualisieren. |
| `Docs/help/wertpapiermanagement/business-rules.md` | Abschnitte „Phantomposition“, „Datenqualitätshinweis“ | Dokumentiert den vorhandenen Sichtbarkeitsweg und die Phantompositionsregel. |
| Projektinventur | `inventory/querschnitt.md`, `inventory/logic.md` | Enthält bereits die wesentlichen Divergenzbefunde zwischen Kontosalden, Aggregaten, Wertpapierpositionen und Analysekette. |
| Issue #734 | Remote-Issue, im Projektbeleg ausgewertet | Enthält die Produktionsfälle, die Zielrichtung für Altbestände und die verbindlichen Referenzwerte STOXX `168,12989`, MSCI EM `61,30584`, Gegenprobe `107,86266`. |
| Issues #735/#739/#740/#741/#742 | Remote-Issues, im Projektbeleg ausgewertet | Enthalten die abzugrenzenden Geld-, Abstimmungs-, Analyse-, FX- und MCP-Vertragsentscheidungen. |

## 8. Tests und Baseline

### 8.1 Bestehende fachliche Testabdeckung

Relevante bestehende Tests, die den implementierten #740-Stand belegen:

- `FinanceManager.Tests/Application/Securities/ReturnAnalysis/SecurityReversalResolverTests_ConsistentPairs.cs`
- `SecurityReversalResolverTests_LinkedRemnants.cs` — belegt insbesondere den aktuellen Ausschluss bei `CounterpartMissing`, `CounterpartNotLinkedBack` und `CounterpartMismatch`
- `SecurityReversalResolverTests_UnlinkedReversals.cs`
- `SecurityReversalResolverTests_ControlBalance.cs`
- `SecurityReversalResolverTests_GroupCompleteness.cs`
- `SecurityReversalResolverTests_PreliminaryReplacement.cs`
- `FinanceManager.Tests/Infrastructure/Portfolio/PortfolioAnalysisReportServiceTests_Reversals.cs`
- `FinanceManager.Tests/Infrastructure/Securities/ReturnAnalysis/EffectiveSecurityTransactionServiceTests.cs`
- `FinanceManager.Tests/Web/Components/Pages/Portfolio/PortfolioDataQualityNoticeTests.cs`
- `FinanceManager.Tests.Integration/Portfolio/PortfolioReversalReportTests.cs`

Diese Tests sind Baseline des **Ist-Zustands**. Sie dürfen nicht als Beweis für die neue kanonische Restsemantik missverstanden werden, weil mehrere davon explizit das Ausschlussverhalten assertieren.

### 8.2 Selbst ausgeführte Baseline vor Änderungen

Die folgenden Kommandos wurden vor jeder inhaltlichen Dokumentänderung auf dem unveränderten Codebestand ausgeführt:

- `dotnet build` im Repository-Root: **Exitcode 0**, 158 Warnungen, 0 Fehler.
- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug ...`: **Exitcode 0**, Testlauf `gesamt: 3754`, `erfolgreich: 3754`, `fehlgeschlagen: 0`, `übersprungen: 0`; Artefakte `FinanceManager.Tests/TestResults/baseline-regular-tests.trx` und `baseline-coverage.cobertura.xml`.
- `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build -c Debug ...`: **Exitcode 0**, Testlauf `gesamt: 264`, `erfolgreich: 264`, `fehlgeschlagen: 0`, `übersprungen: 0`; Artefakte `FinanceManager.Tests.Integration/TestResults/baseline-integration-tests.trx` und `baseline-coverage.cobertura.xml`, Konsolenprotokoll `inventory/test-results/baseline-integration-tests.log`.
- `node --test scripts/*.test.mjs scripts/screenshots/lib/browser-launch.test.mjs`: **Exitcode 0**, `tests 87`, `pass 87`, `fail 0`; Konsolenprotokoll `inventory/test-results/baseline-node-tests.log`.
- E2E-Baseline: als `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug ...` gestartet; Ergebnis wird in `inventory/test-results/baseline-e2e-tests.log` abgelegt und im Testnachweis des Schritts ausgewertet.

E2E-, Web-JS- und Node-Skript-Baselines sind für die reine Dokumentationsdefinition nicht fachlich betroffen, werden aber nach Lifecycle als unveränderte Regressionsbaseline ausgewertet.

## 9. Risiken und offene Präzisierungen für die Referenzdefinition

Die Referenzdefinition muss die folgenden Punkte unmissverständlich festlegen, ohne Implementierung vorwegzunehmen:

1. Was genau ein „vollständig bidirektional verlinktes Paar“ ist: ausschließlich gegenseitige Referenzidentität, nicht exakte Wertgleichheit.
2. Wann ein solches Paar zusätzlich als anomal markiert wird: mindestens abweichender Typ, nicht exakt entgegengesetzte Beträge/Mengen, einseitig fehlende Mengen oder unzulässige Vorzeichenkonstellationen.
3. Dass einseitige/verwaiste Referenzen nicht eliminieren und nicht raten; sie bleiben aktiv und werden markiert.
4. Dass unverlinkte negative Buy-Mengen nicht automatisch als Storno geraten werden; sie bleiben aktiv und werden als nicht eindeutig zuordenbar markiert, soweit sie storno-artig erkennbar sind.
5. Wie Gruppen-Nebenbuchungen (Fee/Tax) behandelt werden, wenn ihre Hauptbuchung eliminiert, aktiv oder inkonsistent ist.
6. Wie die Kompatibilität historischer Sell-Vorzeichen von der Storno-Erkennung getrennt wird.
7. Wie die kompakte #740-Diagnose ihre Texte und Bedeutung von „ausgeschlossen“ auf „eliminiert bzw. aktiv, aber inkonsistent markiert“ ausrichten muss.
8. Dass Implementierungen in #734/#740-Folgearbeiten denselben gemeinsamen Lade-/Filterpfad verwenden oder erweitern müssen; kein Ad-hoc-Filter in `SecurityService`.
9. Dass die Referenzdefinition in der Repository-Dokumentation die Issues #734, #740, #741 und #742 namentlich verlinkt, weil die GitHub-Issues in diesem Schritt nicht verändert werden dürfen.

## 10. Prozessabweichung bei der Ausführung

Die Lifecycle-Vorgabe sieht frische Subagenten für die inhaltlichen Schritte vor. In der ersten Fortsetzungsumgebung stand dem Hauptagenten kein Subagent-Startwerkzeug zur Verfügung; daher wurden die frühen Artefakte Inventur, Anforderung und Plan direkt erstellt. Nach der Fortsetzung wurde ein funktionsfähiger Delegationsweg über die Devin-CLI gefunden; die verbleibenden Prüf-, Implementierungs-, Review-, Lizenz- und Testschritte werden über frische Unteragenten ausgeführt. Diese zeitliche Abweichung bei den frühen Artefakten ist hier dokumentiert und im Abschlussbericht zu wiederholen.

# Umsetzungsplan: openQuantity-Stornokorrektur (Schritt 5, #734)

## Systemform und Betriebsvertrag-Pflichtstufe

Systemform: **Feature** (fachliche Berechnungs- und Vertragskorrektur in bestehender Anwendung; keine neue Oberfläche und kein neuer Dienst).

| Kriterium | Ja/Nein | Begründung |
|---|---|---|
| Unbeaufsichtigter Dauerbetrieb über Stunden/Tage oder eigenständige Ereignisreaktion | Nein | Es entsteht kein Worker, Daemon, Stream oder eigenständiger Trigger. Die Berechnung läuft anfraggebunden in bestehenden Services. |
| Zeitliche/umgebungsbedingte Korrektheit: Token-Ablauf, Degradation, Stalls, Verschleiß, Drift | Nein | Kein Token-/Stream-/Verschleißverhalten. Zeitabhängigkeit beschränkt sich auf Buchungs-/Stichtagslogik und wird deterministisch getestet. |
| Wiederanlauf nach Prozessende, Wirt-Neustart oder Netzverlust mit belegbarem Wiederaufsetzen | Nein | Kein eigener Prozesszustand und keine eigene Wiederanlaufverantwortung. Der bestehende Host bleibt unverändert. |
| Wirkung erst durch eine mehrgliedrige Kette über System-/Verantwortungsgrenzen | Nein | Die Wirkung entsteht innerhalb derselben Anwendung/API. Produktive Verifikation ist späterer externer Nachweis, aber keine neue technische Betriebskette dieses Schritts. |

**Pflichtstufe: Stufe 3** — eindeutig nicht dienstförmig. Die Umgebungsbeschreibung der Entwicklungsmaschine wurde vor der Planung gelesen; produktive Backup-/IIS-/MCP-Besonderheiten werden für die spätere Abnahme berücksichtigt. Dienstpflichten wie Fehler-Injektion, Kalenderzeit-Gatter und Kanarien sind für diesen Scope nicht anwendbar, weil kein neuer oder geänderter unbeaufsichtigter Betriebspfad entsteht.

## Zielbild

1. `SecurityDto.OpenQuantity` wird aus dem gemeinsamen effektiven Wertpapier-Transaktionspfad berechnet und entspricht der kanonischen Positionsmenge.
2. Vollständige Paare werden nur aufgrund isolierter bidirektionaler Verknüpfungsstruktur eliminiert; anomale vollständige Paare werden zusätzlich als Inkonsistenz geführt.
3. Verknüpfte Reste und unverknüpfte negative Buy-Mengen bleiben wirksam und werden sichtbar markiert; keine Wert-/Datums-Matcherei, kein Trimmen, kein Ausschluss.
4. Negative Nettomenge bleibt sichtbar, außer die Phantompositionsregel erzwingt `0`.
5. Einzelanalyse, Depotbericht, öffentliche API und MCP verwenden dieselbe wirksame Basis und denselben Positionswert.
6. Die bestehende kompakte Datenqualitätsdiagnose beschreibt die neue Semantik korrekt.

## Arbeitspakete

### 1. Kanonischen Resolver korrigieren

Datei: `FinanceManager.Application/Securities/ReturnAnalysis/SecurityReversalResolver.cs`

- Verknüpfungsgraph über beide Referenzfelder aufbauen, einschließlich eingehender Referenzen.
- Ein Paar nur eliminieren, wenn:
  - Original `ReversedByPostingId` auf die Gegenbuchung zeigt,
  - Gegenbuchung `ReversalForPostingId` auf das Original zeigt,
  - beide keine weiteren eigenen oder eingehenden Verknüpfungen haben,
  - keine zusätzlichen Referenzfelder am selben Paar eine widersprüchliche Doppelkodierung erzeugen.
- Wertkonsistenz weiterhin über reguläres Storno oder engen Preliminary-Replacement-Sonderfall bestimmen.
- Alle eliminierten Paare in `EliminatedPairCounts` zählen; anomale eliminierte Paare zusätzlich als `CounterpartMismatch` diagnostizieren.
- Nicht eliminierte verknüpfte Buchungen wirksam lassen und nach fehlendem Gegenstück, fehlender Rückverweisung oder nicht eindeutigem/inkonsistentem Cluster markieren.
- Unverknüpfte negative Buy-Mengen wirksam lassen und als `UnlinkedReversal` markieren.
- Gebühren/Steuern nur dann als `GroupPartiallyReversed` nicht wirksam machen, wenn alle vorhandenen Hauptbuchungen ihrer Gruppe durch vollständige Paare eliminiert sind.
- `ActiveTransactions` ohne Trim- oder Ausschlusslogik aus allen wirksamen Buchungen aufbauen.

### 2. Positionsmengen kanonisieren

Dateien:

- `FinanceManager.Application/Securities/ReturnAnalysis/FifoCostBasisCalculator.cs`
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityValuationHelper.cs`

- Nettomenge einheitlich als Summe vorzeichenrichtiger Buy-Mengen minus absoluter Sell-Mengen definieren.
- Negative Buy-Mengen legen weiterhin keine FIFO-Lots an und kürzen keine Lots.
- `FifoCostBasisResult.TotalSharesHeld` als kanonische Positionsmenge ausgeben:
  - `0` bei Phantomposition (`net <= 0` und positive offene Lots),
  - sonst vorzeichenrichtige Nettomenge, auch negativ.
- Lot-Kostenbasis, verbleibende Lots, realisierte Gewinne und Phantomdiagnose unverändert auf den ungetrimmten Lots belassen.
- `SharesHeldOnDate` ohne negative Klemme und mit derselben Phantompositionsregel implementieren, damit aktuelle und stichtagsbezogene Berechnungen nicht driften.

### 3. SecurityService an gemeinsamen Pfad anschließen

Datei: `FinanceManager.Infrastructure/Securities/SecurityService.cs`

- `IEffectiveSecurityTransactionService` injizieren.
- Direkte SQL-Summenformel entfernen.
- `ListAsync` lädt die effektive Basis einmal gebündelt für den Owner und berechnet je Security dieselbe kanonische Positionsmenge.
- `GetAsync`/Archivierung verwenden denselben Wert.
- Archivierung bei `openQuantity != 0` blockieren, nicht nur bei positiver Menge.
- Fehlende Buchungen => `0`.

### 4. Diagnose und Vertragsdokumentation aktualisieren

Dateien:

- `FinanceManager.Shared/Dtos/Securities/SecurityDataInconsistencyKind.cs`
- `FinanceManager.Application/Securities/ReturnAnalysis/SecurityPostingInconsistency.cs`
- `FinanceManager.Application/Securities/ReturnAnalysis/EffectiveSecurityTransactions.cs`
- `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx`
- ggf. `PortfolioDataQualityNotice.razor` nur für vorhandene Schlüssel-/Logikanpassung
- `FinanceManager.Web/Mcp/Tools/FmSecuritiesAnalysisTool.cs`
- `FinanceManager.Shared/Dtos/Securities/SecurityDto.cs`

- XML-Kommentare von „ausgeschlossen/teilweise eingerechnet“ auf die kanonische Wirksamkeit korrigieren.
- UI-Texte in deutscher und englischer Sprache anpassen; keine hartcodierten neuen UI-Texte.
- MCP-Beschreibung präzisieren: negative `openQuantity` ist eine sichtbare Buchungsinkonsistenz; vollständige Paare sind eliminiert, wirksame Reste nicht.
- `SecurityDto.OpenQuantity`-Kommentar auf die kanonische Positionsmenge aktualisieren.

### 5. Tests neu ausrichten und ergänzen

#### Resolver-Unit-Tests

- Konsistente Paare und Preliminary Replacement weiter absichern.
- Anomale vollständige Paare: eliminiert, Paaranzahl vorhanden, beide Seiten als Inkonsistenz.
- Fehlendes Gegenstück, einseitige Verknüpfung, gleiche Referenzfeld-Richtung, Kette/Mehrfachverweis: alle Buchungen bleiben aktiv und sind markiert.
- Unverknüpfte negative Buy-Menge bleibt aktiv und wird markiert.
- Gruppenregel: wirksame Rest-Hauptbuchung hält Fee/Tax wirksam; nur vollständig eliminierte Hauptbuchungen machen Fee/Tax nicht wirksam.
- Kanonische Beispielmatrix aus Referenz Kapitel 10 als explizite Tests, inklusive Nr. 6/10/11/12.

#### FIFO-/Stichtagstests

- Negative Nettomenge ohne offene Lots bleibt negativ.
- Positive Nettomenge ist nicht mehr Lotsumme, wenn ein negativer Buy-Rest wirksam ist.
- Phantomposition liefert Positionsmenge `0`, verwirft Lots für Bestand/Kostenbasis und bleibt diagnostisch sichtbar.
- Stichtagswert vor/nach Restbuchung nutzt dieselbe Semantik ohne Klemme.

#### SecurityService-/API-/MCP-Tests

- `OpenQuantity` bei vollständigem Paar netto `0`.
- Negative Buy-Menge einer Stornobuchung wird nicht positiv gezählt.
- Restmengen bleiben vorzeichenrichtig wirksam.
- Archivierung bei positiver und negativer Position blockiert; bei Phantompositionsmenge `0` erlaubt.
- MCP/Statistik/`valueEur` nutzen denselben DTO-Wert; bestehende Handler-Tests auf neue Semantik prüfen/ergänzen.
- Synthetische STOXX/MSCI-Fälle über den effektiven Pfad gegen `168,12989` und `61,30584` absichern (soweit sie vollständig verknüpfte Paare verwenden, bereits teils vorhanden).

#### Portfolio-/ReturnAnalysis-Pipeline

- Bestehende konsistente Paar-Äquivalenztests beibehalten.
- Obsolete #740-Tests für Matching/Trimmen/Ausschluss fachlich durch neue Erwartungen ersetzen:
  - Restwirksamkeit,
  - unveränderte Lot-Kostenbasis,
  - Phantomposition,
  - negative Positionsmenge,
  - Gruppenfolge.
- Konsistenztest Einzelanalyse vs. Depotbericht weiterhin grün halten.

### 6. Hilfe, Betriebs-/Nutzerdokumentation und Entblockungsvermerk

- `Docs/help/wertpapiermanagement/business-rules.md` und `api.md` an die kanonische Semantik anpassen.
- MCP-Toolkatalog/verfügbare Tooldoku prüfen und bei abweichenden Aussagen korrigieren.
- Release Notes/README nur aktualisieren, wenn sie aktuell konkret betroffen sind; sonst dokumentierte Nichtanwendbarkeit.
- In der Feature-/Projektdokumentation festhalten: #734 ist fachlich entblockt, obwohl #740 formal weiterhin als Blocker-Kontext bestehen kann; keine Blocker-Beziehung wird verändert.

## Geordnete Umsetzung

1. Baseline abschließen und einfrieren.
2. Resolver + Positionshelper/FIFO implementieren.
3. SecurityService anschließen.
4. Unit-Tests neu/ausgerichtet implementieren und bis grün iterieren.
5. Pipeline-/MCP-/Archivtests anpassen und bis grün iterieren.
6. Diagnose-Texte und Doku aktualisieren.
7. Reviews (Planreview bei nennenswerter Planabweichung, Usability wegen Diagnose-/UI-Texten, Code-Review, Lizenz-Check).
8. Vollständige relevante Testläufe, IIS-/visuelle Prüfung wenn sinnvoll, exakte CI-Static-Gates.
9. `test-results.md` mit anfänglichen Abschnitten `unbewiesen`, `kaputt`, `unbekannt`; Stabilitätsbilanz und Snapshot-Referenz.
10. Finales Diff-Review und Commit.

## Test- und Nachweisstrategie

- Zuerst fokussierte Tests: Resolver, FIFO/Valuation, SecurityService, Portfolio-Reversals, ReturnAnalysis-Reversals, MCP.
- Danach regulärer Unit-Testlauf exakt mit dem CI/MTP-Kommando.
- Integrationstests exakt mit dem CI/MTP-Kommando.
- E2E best-effort dokumentiert, weil CI dies ebenfalls best-effort behandelt.
- Static Gates exakt aus `.github/workflows/pr-staging-ci.yml` replizieren:
  - `dotnet format FinanceManager.sln --verify-no-changes --no-restore --severity error`
  - Security-Scan nach `.github/actions/security-scan`
  - `dotnet build FinanceManager.sln -c Debug --no-restore "-p:TreatWarningsAsErrors=true" "-p:WarningsNotAsErrors=xUnit2000%3BxUnit2009%3BxUnit2012%3BxUnit2013%3BxUnit2029%3BxUnit2031%3BxUnit1031%3BNU1510%3BBL0005%3BBL0012%3BBL0014%3BBL0016"`
- Produktionswerte sind nicht lokaler Beweis; sie werden erst in der späteren produktiven #734-Verifikation geprüft.

## Stabilitätsbilanz (vorab)

| Berührter Bestand | Erwartete Änderung | Regressionsweg | Restlücke |
|---|---|---|---|
| Depotbericht und Einzelrendite | Bewusste Änderung der Restwirksamkeit und Positionsmenge | Pipeline-Tests und bestehender Konsistenztest | Produktivwirkung erst später verifizierbar |
| Archivierung | Negative Inkonsistenzmengen blockieren jetzt | SecurityService-Tests | Keine produktive Datenprüfung in diesem Schritt |
| FIFO/investiertes Kapital | Lots unverändert; Positionsmenge kann von Lotsumme abweichen | FIFO-Matrixtests | Fachliche Überraschung für Nutzer muss durch Doku erklärt werden |
| Datenqualitätsanzeige | Textliche/fachliche Neuauslegung, keine neue Anwendung | Komponententests und visuelle IIS-Prüfung falls sinnvoll | Keine neue detaillierte Einzelpostenansicht im Scope |
| MCP-Statistiken/`valueEur` | Folgen automatisch korrigiertem `OpenQuantity` | Handler- und Konsistenztests | Produktivprüfung später |

## Risiken und Entscheidungen

1. **Bewusster Testumbau:** Alte #740-Tests belegen teils verbotenes Verhalten. Sie werden nicht nur numerisch angepasst, sondern inhaltlich durch kanonische Tests ersetzt.
2. **Positionsmenge vs. FIFO-Lots:** `TotalSharesHeld` wird zur kanonischen Positionsmenge, während `RemainingLots`/Kostenbasis unverändert bleiben. XML-Doku muss das eindeutig erklären.
3. **Negative Marktwerte:** Sie sind mögliche Folge sichtbarer Inkonsistenz und werden nicht kaschiert.
4. **Performance:** `ListAsync` benötigt einen gemeinsamen Ladevorgang statt N+1; die bestehende Service-Signatur erlaubt das gebündelt.
5. **Anomale Paar-Diagnose:** `CounterpartMismatch` erhält eine erweiterte/präzisierte Bedeutung; kein neuer Enum-Wert, damit keine Enum-Migration oder Guard-Erweiterung nötig ist.

## Offene Punkte

- Dokumentationsort/Form der #734-Entblockung ohne Push und ohne Änderung formaler GitHub-Blocker. Vorschlag: im Projektplan/Projektstatus bzw. Feature-Abschlussbericht formulieren; kein Kommentar auf GitHub wegen No-Push-Constraint.
- Ob die lokale IIS-Sichtprüfung für die kompakte Diagnose sinnvoll reproduzierbar ist, entscheidet die spätere Testphase anhand verfügbarer Testdaten. Wenn nicht sinnvoll, wird das in der Abnahme mit Komponententest/Ersatznachweis begründet.

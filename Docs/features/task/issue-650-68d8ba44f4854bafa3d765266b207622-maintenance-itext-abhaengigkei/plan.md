# Umsetzungsplan: iText-Abhängigkeit entfernen (Issue #650)

## Übersicht

Die AGPLv3/kommerziell duallizenzierten NuGet-Abhängigkeiten `itext` und `itext.bouncy-castle-adapter` werden vollständig aus der Solution entfernt, da die Bestandsaufnahme keine fachliche Nutzung und keinen Beleg für eine kommerzielle Lizenz oder einen konkreten iText-Bedarf gefunden hat. Betroffen sind drei Projektdateien, eine funktionslose using-Direktive in `SetupImportService`, die statische Drittkomponentenliste in `Legal.razor` und ein Kommentar in `.github/dependabot.yml`. Basis ist `origin/staging` bzw. der in der Bestandsaufnahme dokumentierte Stand `527aaaf`; fachliches Verhalten, Datenmodell und Backup-Schema bleiben unverändert.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Die Abhängigkeitskonfiguration der Solution: `PackageReference`-Einträge in `FinanceManager.Infrastructure.csproj`, `FinanceManager.Web.csproj` und `FinanceManager.Tests.csproj`, die using-Direktive `using iText.StyledXmlParser.Jsoup.Nodes;` in `SetupImportService.cs`, die Drittkomponenteneinträge in `Legal.razor` und der Beispielskommentar in `.github/dependabot.yml`. |
| Auslösende Ereignisse | Maintenance-Aufgabe aus dem Architektur- und Sicherheitsreview 2026-12 (#635, PR #648); technisch ausgelöst und geprüft über Änderung, Restore, Build und Testlauf. Es gibt keine Nutzeraktion und kein Laufzeitereignis. |
| Erwartete Wirkung | Restore und Build bleiben erfolgreich; Backup-/Importtests bleiben unverändert grün; der Paketgraph enthält weder `itext` noch `itext.bouncy-castle-adapter` noch `itext.commons`; `Legal.razor` zeigt die entfernten Pakete nicht mehr als verwendete Drittkomponenten an. |
| Umgang mit fehlenden Objekten | Es sind keine neuen fachlichen Objekte, Konfigurationen oder Sitzungen erforderlich. Es wird keine Ersatzbibliothek vorsorglich erzeugt oder referenziert. Die bereits vorhandenen PDF-/HTML-Fähigkeiten (`PdfPig`, `AngleSharp`) werden wiederverwendet und unverändert belassen. Findet die abschließende Suche wider Erwarten eine echte iText-Typnutzung, wird die Entfernung an dieser Stelle nicht erzwungen; stattdessen ist der kleinstmögliche tatsächliche Bedarf zu bestimmen und gezielt durch eine MIT-kompatible Alternative zu ersetzen. Laut Bestandsaufnahme ist dieser Fall nicht zu erwarten. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Einführung von AngleSharp oder einer anderen Ersatzbibliothek ohne belegten Bedarf. | Ausdrückliche Vorgabe im Issue bzw. in `requirement.md`; AngleSharp und PdfPig sind ohnehin bereits für ihre jeweiligen bestehenden fachlichen Zwecke referenziert. | bestätigt |
| 2 | Keine nachträgliche Umschreibung historischer Review- oder Upgrade-Dokumente, insbesondere `.github/upgrades/scenarios/new-dotnet-version_5399b1/assessment.md`. | Ausdrückliche Vorgabe im Issue bzw. in `requirement.md`; historische Dokumente sollen den damaligen Stand unverändert belegen. | bestätigt |
| 3 | Keine Rechtsberatung und keine rechtsverbindliche Lizenzbewertung. | Ausdrückliche Vorgabe im Issue; die Umsetzung ist eine technische Risikobereinigung der Abhängigkeiten. | bestätigt |
| 4 | Keine Dokumentation einer kommerziellen iText-Lizenz und kein Erhalt der Pakete als Lizenznutzungsweg. | Die Bestandsaufnahme fand weder eine fachliche Nutzung noch einen Beleg für eine kommerzielle Lizenz oder konkreten zukünftigen Bedarf. Damit ist die im Issue bevorzugte und bedingt vorgegebene Entfernungsannahme eingetreten; der Alternativweg gilt nur bei einem später neu vorgelegten, konkreten Gegenbeweis und ist nicht Teil dieser Umsetzung. | bestätigt |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Umgang mit der iText-Abhängigkeit | Vollständige Entfernung statt Lizenzdokumentation | Die Pakete werden nachweislich nicht fachlich verwendet; ohne belegte kommerzielle Lizenz oder konkreten Bedarf ist die Entfernung der kleinste, MIT-konsistente und wartungsärmste Weg. |
| Ersatzfunktionalität | Keine neue Abhängigkeit einführen | Es gibt keine zu ersetzende iText-Funktionalität. Die bereits produktiv genutzten Pakete `PdfPig` für PDF-Verarbeitung und `AngleSharp` für HTML-Verarbeitung bleiben unverändert. |
| `dependabot.yml` | Nur den veralteten Beispielskommentar redaktionell aktualisieren, keine Gruppierungslogik ändern | Der Kommentar nennt `itext` lediglich als Beispiel. Da die Pakete entfallen, wird das Beispiel auf verbleibende Drittanbieterpakete umgestellt; die funktionalen `patterns`, `exclude-patterns` und Update-Regeln bleiben unverändert. |

## Programmabläufe

### Entfernung der ungenutzten iText-Abhängigkeit

1. Vor der ersten Änderung wird die tokenbasierte Suche nach echten `iText`-/`itext`-Bezügen über Produktivcode, Testcode, Projektdateien, Razor-Dateien und aktive GitHub-Konfiguration wiederholt. Substring-Treffer in „Freitext“, der AngleSharp-Typ `AngleSharp.Dom.IText` und historische Upgrade-Dokumente werden weiterhin nicht als iText-Nutzung gewertet.
2. In `SetupImportService.cs` wird die funktionslose Direktive `using iText.StyledXmlParser.Jsoup.Nodes;` entfernt. Methoden, Events, Importlogik, ID-Remapping und Fortschrittsverhalten von `SetupImportService` bleiben unverändert.
3. In `FinanceManager.Infrastructure.csproj` werden die direkten `PackageReference`-Einträge auf `itext` und `itext.bouncy-castle-adapter` entfernt.
4. In `FinanceManager.Web.csproj` wird die direkte `PackageReference` auf `itext.bouncy-castle-adapter` entfernt.
5. In `FinanceManager.Tests.csproj` wird die direkte `PackageReference` auf `itext.bouncy-castle-adapter` entfernt.
6. `dotnet restore FinanceManager.sln` und `dotnet build FinanceManager.sln --no-restore -c Debug` prüfen, dass keine verborgene Compile-Zeit-Abhängigkeit verbleibt.

Beteiligte Klassen/Komponenten: `SetupImportService`, `FinanceManager.Infrastructure.csproj`, `FinanceManager.Web.csproj`, `FinanceManager.Tests.csproj`

### Aktualisierung der statischen Lizenz- und Wartungsausweise

1. In `FinanceManager.Web/Components/Pages/Legal.razor` werden die beiden Listeneinträge für `itext` und `itext.bouncy-castle-adapter` entfernt. Alle anderen Drittkomponenteneinträge und Lokalisierungstexte bleiben unverändert.
2. In `.github/dependabot.yml` wird das veraltete Kommentarbeispiel `itext + itext.bouncy-castle-adapter` konkret durch `PdfPig + Markdig` ersetzt. Die Dependabot-Gruppen und Muster werden nicht geändert.
3. Historische Dokumente unter `.github/upgrades/` bleiben ausdrücklich unverändert.

Beteiligte Klassen/Komponenten: `Legal.razor`, `.github/dependabot.yml`

### Verifikation von Paketgraph und unverändertem Backup-/Importverhalten

1. Nach dem Restore wird `dotnet list FinanceManager.sln package --include-transitive` ausgeführt.
2. Die Ausgabe wird auf `itext`, `itext.bouncy-castle-adapter` und `itext.commons` geprüft; keiner dieser Paketnamen darf als direktes oder transitives Paket vorkommen.
3. Die bestehenden `SetupImportServiceTests` und die Backup-/Restore-Tests unter `FinanceManager.Tests/Infrastructure/*Backup*Tests.cs` werden ausgeführt, um die unveränderte Importfunktionalität nachzuweisen.
4. Die Integrations-Tests `ApiClientBackupsTests` werden als API-seitige Backup-Regression ausgeführt.
5. Bei ausreichend verfügbarer Zeit wird zusätzlich die vollständige Unit-/Integrationssuite ausgeführt. Ein optionaler vollständiger E2E-Lauf wird anhand der bekannten Baseline bewertet.

Beteiligte Klassen/Komponenten: `SetupImportServiceTests`, `BackupRestoreCoverageTests`, `BackupServiceTests`, `ApiClientBackupsTests`, NuGet-Paketgraph

## Neue Klassen

Keine.

## Änderungen an bestehenden Klassen

### `SetupImportService` (Service)

- **Neue Eigenschaften:** Keine.
- **Neue Methoden:** Keine.
- **Geänderte Methoden:** Keine. Die einzige Quelltextänderung ist die Entfernung der ungenutzten using-Direktive `using iText.StyledXmlParser.Jsoup.Nodes;`; Importablauf, Signatur von `ImportAsync`, Event `ProgressChanged` und ID-Remapping bleiben unverändert.
- **Neue Events:** Keine.
- **Neue Event-Handler:** Keine.

### Projektdateien und statische Artefakte

- `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj` — Entfernung der `PackageReference`-Einträge `itext` und `itext.bouncy-castle-adapter`; keine sonstige Projektänderung.
- `FinanceManager.Web/FinanceManager.Web.csproj` — Entfernung der `PackageReference` `itext.bouncy-castle-adapter`; keine sonstige Projektänderung.
- `FinanceManager.Tests/FinanceManager.Tests.csproj` — Entfernung der `PackageReference` `itext.bouncy-castle-adapter`; keine sonstige Projektänderung.
- `FinanceManager.Web/Components/Pages/Legal.razor` — Entfernung zweier statischer Listeneinträge; keine Komponentenlogik, keine Localization-Keys und keine Navigation ändern sich.
- `.github/dependabot.yml` — redaktionelle Aktualisierung eines Kommentars ohne Verhaltensänderung der Dependabot-Konfiguration.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine.

## Konfigurationsänderungen

Keine Anwendungskonfiguration (`appsettings`, Optionsklassen oder Laufzeitparameter) wird hinzugefügt oder geändert. Die Aktualisierung in `.github/dependabot.yml` beschränkt sich auf einen Kommentar und ändert keine wirksame Konfiguration.

## Seiteneffekte und Risiken

- **Backup-/Importfunktionalität:** Fachlich ist kein Seiteneffekt zu erwarten, weil `SetupImportService` keinen iText-Typ verwendet. Die Backup-/Restore-Tests dienen als Regressionsschutz.
- **Kryptografiebezogene Pakete:** Das transitive `BouncyCastle.Cryptography` 2.7.0 entfällt zusammen mit `itext.bouncy-castle-adapter`. Das separat direkt referenzierte `Portable.BouncyCastle` 1.9.0 in `FinanceManager.Infrastructure` bleibt bestehen und darf nicht verwechselt oder entfernt werden.
- **Verborgene Compile-Zeit-Nutzung:** Theoretisch könnte eine trotz Volltextsuche übersehene Referenz erst beim Build auffallen. Dieses Risiko wird durch die erneute tokenbasierte Suche vor der Entfernung und den anschließenden vollständigen Solution-Build mitigiert.
- **Lizenzrisiko:** Die zu entfernenden Pakete sind AGPLv3/kommerziell duallizenziert. Ihre Entfernung reduziert das Lizenzrisiko; es wird kein neues Drittanbieterpaket eingeführt. Die endgültige Lizenzprüfung erfolgt im Lifecycle-Schritt `/license-check`.
- **Statische Rechtsseite:** `Legal.razor` muss nach der Entfernung keine iText-Pakete mehr ausweisen. Ein versehentlich verbleibender Eintrag wäre fachlich falsch, aber ohne Laufzeitrisiko; die Sichtprüfung ist Teil der Abnahme.
- **E2E-Baseline:** Im Ausgangszustand schlägt bereits genau ein nicht iText-bezogener E2E-Test fehl: `BudgetReportBackNavigationPlaywrightTests.BudgetReport_ViaBudgetList_ShowsBackAndReturnsToList`. Ein optionaler E2E-Lauf nach der Umsetzung ist daher nicht als „0 Fehler“-Nachweis zu interpretieren; höchstens derselbe identische Fehler gilt als unveränderte Baseline. Jeder zusätzliche oder abweichende Fehler ist ein regressionsverdächtiges Ergebnis.
- **Querschnittsliste:** Es existiert kein `inventory/querschnitt.md`; laut Bestandsaufnahme liegt keine projektweite Konventionsänderung vor. Daher sind keine einzelnen Querschnittsfundstellen zu migrieren oder bewusst unverändert zu lassen.

## Umsetzungsreihenfolge

1. **Aktive iText-Referenzen erneut verifizieren**
   - Voraussetzungen: Repository-Arbeitsstand auf Basis `origin/staging`; keine neuen NuGet-Pakete erforderlich.
   - Beschreibung: Tokenbasierte Suche über Produktivcode, Testcode, Projektdateien, Razor-Dateien und aktive GitHub-Konfiguration ausführen. Erwartung ist, dass nur die in der Bestandsaufnahme genannten aktiven Fundstellen existieren. Bei einem neuen echten Typgebrauch die Umsetzung nicht blind fortsetzen, sondern den minimalen Bedarf gemäß Scope-Klärung bestimmen.

2. **Funktionslose using-Direktive entfernen**
   - Voraussetzungen: Schritt 1 hat keine unerwartete iText-Typnutzung ergeben.
   - Beschreibung: In `FinanceManager.Infrastructure/Setup/SetupImportService.cs` nur die Zeile `using iText.StyledXmlParser.Jsoup.Nodes;` entfernen; keine weitere Umformatierung oder Logikänderung vornehmen.

3. **iText-Paketreferenzen aus den Projektdateien entfernen**
   - Voraussetzungen: Schritt 1 hat keine unerwartete iText-Typnutzung ergeben; Schritt 2 ist abgeschlossen.
   - Beschreibung: Die jeweils genannten `PackageReference`-Einträge aus `FinanceManager.Infrastructure.csproj`, `FinanceManager.Web.csproj` und `FinanceManager.Tests.csproj` entfernen. Keine anderen Paketversionen anfassen.

4. **Statische Ausweise aktualisieren**
   - Voraussetzungen: Schritt 3 ist abgeschlossen.
   - Beschreibung: Die beiden iText-Listeneinträge aus `Legal.razor` entfernen und den iText-Beispielskommentar in `.github/dependabot.yml` konkret durch `PdfPig + Markdig` ersetzen. Historische Dokumente unverändert lassen.

5. **Restore und Build ausführen**
   - Voraussetzungen: Schritte 2 bis 4 sind abgeschlossen; .NET SDK für `net10.0` ist vorhanden.
   - Beschreibung: `dotnet restore FinanceManager.sln` und `dotnet build FinanceManager.sln --no-restore -c Debug` ausführen. Der Build muss erfolgreich sein; die bereits vorhandenen xUnit-/NU1510-Hinweise ohne iText-Bezug sind keine neuen Fehler.

6. **Paketgraph verifizieren**
   - Voraussetzungen: Schritt 5 ist erfolgreich.
   - Beschreibung: `dotnet list FinanceManager.sln package --include-transitive` ausführen und prüfen, dass `itext`, `itext.bouncy-castle-adapter` und `itext.commons` vollständig fehlen.

7. **Fokussierte Backup- und Importregression ausführen**
   - Voraussetzungen: Schritt 5 ist erfolgreich; vorhandene Testinfrastruktur von `FinanceManager.Tests` und `FinanceManager.Tests.Integration` ist unverändert verfügbar.
   - Beschreibung: `SetupImportServiceTests`, die Backup-/Restore-Tests unter `FinanceManager.Tests/Infrastructure/*Backup*Tests.cs` und `ApiClientBackupsTests` ausführen. Alle müssen bestehen.

8. **Erweiterte Regression und Bewertung der E2E-Baseline**
   - Voraussetzungen: Schritte 5 bis 7 sind erfolgreich.
   - Beschreibung: Bei vertretbarem Aufwand die vollständigen Unit- und Integrationstests ausführen. Falls ein vollständiger E2E-Lauf erfolgt, wird er mit der dokumentierten Baseline von 272/273 bestanden und genau einem bekannten, nicht iText-bezogenen `BudgetReportBackNavigationPlaywrightTests`-Fehler verglichen; zusätzliche oder andere Fehler sind zu untersuchen.

## Tests

### Neue Tests

Keine neuen Testmethoden oder Hilfsmethoden. Die Anforderung verlangt keine Verhaltensänderung; die vorhandene Backup-/Importabdeckung sowie Restore-, Build- und Paketgraphprüfung sind der passende Nachweis. Eine zusätzliche technische Schutzregel nur für diese einmalige Paketentfernung wird nicht eingeführt.

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| Keine | Es ändern sich keine Signaturen, Datenstrukturen oder Verhaltensregeln. Die Paketreferenz in `FinanceManager.Tests.csproj` war ungenutzt; Testcode muss nicht angepasst werden. |

### E2E-Tests (primärer Funktionsnachweis)

Es sind keine neuen E2E-Tests erforderlich, weil die Anforderung keinen neuen oder geänderten Benutzerfluss und keine neue Interaktion einführt. Die einzige UI-bezogene Änderung ist das Entfernen zweier statischer Listeneinträge auf der bestehenden Seite `/legal`; es entstehen weder Dialoge, Formulare, Navigationen noch Zustandsübergänge. Die fachliche Hauptwirkung liegt ausschließlich in Restore, Build, Paketgraph und unverändertem Backup-/Importverhalten und wird durch Kommandos sowie vorhandene Unit-/Integrationstests nachgewiesen.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| — | Kein neuer E2E-Test geplant | — | — | Kein neuer oder geänderter Benutzerfluss; statische Listenänderung ohne Interaktion. |

Welche bestehenden E2E-Tests müssen angepasst werden?

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| Keine | Keine UI-Interaktion, Route, Navigation oder Darstellungslogik ändert sich. |

Für den optionalen vollständigen E2E-Regressionstest gilt die dokumentierte Baseline: 272 von 273 Tests bestanden; der einzige Fehler `BudgetReportBackNavigationPlaywrightTests.BudgetReport_ViaBudgetList_ShowsBackAndReturnsToList` ist bereits vorhanden und nicht iText-bezogen. Dieser identische Fehler allein blockiert die fachliche Abnahme dieser Maintenance-Änderung nicht, muss aber im Ergebnis explizit als bekannte Baseline benannt werden. Zusätzliche oder geänderte Fehler sind nicht akzeptabel.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: vollständige Entfernung der iText-Abhängigkeit | Maintenance-Branch wird gebaut und geprüft | Sauberer Stand auf Basis `origin/staging`; keine kommerzielle Lizenz oder konkrete Nutzung belegt; keine neuen Objekte oder Konfigurationen erforderlich | using-Direktive entfernen, drei Projektdateien bereinigen, `Legal.razor` und Dependabot-Kommentar aktualisieren, anschließend restoren und bauen | Restore und Build sind erfolgreich; die Solution enthält keine direkten iText-Paketreferenzen mehr | Exit-Code 0 von `dotnet restore` und `dotnet build`; Diff enthält nur die geplanten Entfernungen/Aktualisierungen |
| 2 | Paketgraph ist MIT-konsistent bereinigt | Paketgraphprüfung nach erfolgreichem Restore | NuGet-Wiederherstellung wurde nach den Projektänderungen ausgeführt | `dotnet list FinanceManager.sln package --include-transitive` ausführen und Ausgabe auf `itext`, `itext.bouncy-castle-adapter`, `itext.commons` prüfen | Keines der drei Pakete erscheint mehr als direkte oder transitive Abhängigkeit | Paketgraph-Ausgabe ohne diese Paketnamen |
| 3 | Backup- und Importverhalten bleibt unverändert | Ausführung der bestehenden Tests | Testdaten werden durch die vorhandenen Tests selbst erzeugt; keine vorbestehende Benutzersitzung oder externe Konfiguration erforderlich | `SetupImportServiceTests`, Backup-/Restore-Tests und `ApiClientBackupsTests` ausführen | Import, ID-Remapping und Backup-API verhalten sich wie zuvor; alle fokussierten Tests bestehen | Erfolgreiche Testergebnisse ohne neue Fehler |
| 4 | Rechtsseite zeigt den finalen Drittkomponentenstand | Nutzer öffnet `/legal` oder die Seite wird im Markup geprüft | Anwendung wurde nach der Änderung gebaut; keine neue Sitzung oder Konfiguration erforderlich | Seite `/legal` aufrufen bzw. das Razor-Markup der Drittkomponentenliste prüfen | `itext` und `itext.bouncy-castle-adapter` werden nicht mehr als verwendete Pakete angezeigt; die übrige Liste bleibt erhalten | Sichtprüfung bzw. Kontrolle des gerenderten/veränderten Markups |
| 5 | Unerwartete echte iText-Nutzung als Abweichung | Die abschließende Volltextsuche oder der Build findet einen nicht dokumentierten `iText`-Typ | Abweichung vom bestätigten Bestand; noch keine Paketentfernung an dieser Stelle abgeschlossen | Fundstelle einordnen, kleinstmöglichen tatsächlichen Bedarf bestimmen, erst dann gezielt durch eine MIT-kompatible Alternative ersetzen oder den Bedarf widerlegen | Keine wirkungslose oder halbfertige Entfernung; jede Ersatzbibliothek entsteht nur aufgrund eines konkret belegten Bedarfs | Dokumentierte Fundstelle und überarbeiteter, minimaler Umsetzungsbeschluss; im erwarteten Normalfall entfällt dieses Szenario |

## Offene Punkte

Keine.

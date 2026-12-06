# Übersetzte Anforderung: iText-Abhängigkeit entfernen bzw. Lizenzlage klären (Issue #650)

## Fachliche Zusammenfassung

Das unter MIT-Lizenz stehende Projekt referenziert die AGPLv3/kommerziell duallizenzierten NuGet-Pakete `itext` und `itext.bouncy-castle-adapter` (Version 9.8.1.1), ohne dass eine fachliche Nutzung von iText-Typen im Produktivcode nachgewiesen ist. Die Lizenzlage soll wieder konsistent zur MIT-Lizenz werden — bevorzugt durch vollständige Entfernung der iText-Pakete inklusive aller Nebenreferenzen (Drittkomponentenliste, dependabot-Kommentar). Nur falls eine kommerzielle Lizenz besteht oder ein belegter zukünftiger Bedarf an iText vorliegt, ist stattdessen die Nutzungsentscheidung zu dokumentieren.

## Fachlicher Scope

- **Verarbeitungseinheit:** Die Abhängigkeitskonfiguration der Solution — konkret die `PackageReference`-Einträge in den drei Projektdateien, die einzige verbliebene `using iText.StyledXmlParser.Jsoup.Nodes;`-Direktive in `FinanceManager.Infrastructure/Setup/SetupImportService.cs` sowie die lizenzbezogenen Ausweise in `FinanceManager.Web/Components/Pages/Legal.razor` und `.github/dependabot.yml`.
- **Auslösende Ereignisse:** Maintenance-Aufgabe aus dem Architektur- & Sicherheitsreview 2026-12 (#635, PR #648); keine Nutzeraktion, kein Laufzeitereignis.
- **Erwartete Wirkung:** Nach Abschluss ist die Lizenzlage des Projekts eindeutig MIT-konsistent: Build, Restore und die Setup-/Backup-/Importtests laufen erfolgreich, der Paketgraph enthält kein `itext`, `itext.bouncy-castle-adapter` oder `itext.commons` mehr, und `Legal.razor` bildet den finalen Zustand korrekt ab.
- **Umgang mit fehlenden Objekten:** Keine neuen fachlichen Objekte erforderlich. Falls die erneute Volltextsuche wider Erwarten doch eine echte iText-Nutzung findet, ist der kleinstmögliche Funktionsumfang zu ermitteln und durch eine MIT-kompatible Alternative zu ersetzen (z. B. AngleSharp für HTML-Parsing — nur bei tatsächlichem Bedarf einführen, nicht präventiv).
- **Scope-Ausschlüsse:**
  - Keine Einführung von AngleSharp oder einer anderen Ersatzbibliothek ohne belegten Bedarf.
  - Keine nachträgliche Umschreibung historischer Review- oder Upgrade-Dokumente.
  - Keine Rechtsberatung; die Lizenzbewertung im Issue ist eine technische Risikoanalyse.
  - Der Alternativweg (Dokumentation einer kommerziellen Lizenz) kommt nur zum Tragen, wenn die offenen Punkte entsprechend beantwortet werden — primärer Weg ist die Entfernung.

## Betroffene Klassen und Komponenten

- `FinanceManager.Infrastructure/FinanceManager.Infrastructure.csproj` — Entfernung der `PackageReference` auf `itext` und `itext.bouncy-castle-adapter`
- `FinanceManager.Web/FinanceManager.Web.csproj` — Entfernung der direkten `PackageReference` auf `itext.bouncy-castle-adapter`
- `FinanceManager.Tests/FinanceManager.Tests.csproj` — Entfernung der direkten `PackageReference` auf `itext.bouncy-castle-adapter`
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs` — Entfernung der using-Direktive `using iText.StyledXmlParser.Jsoup.Nodes;` (kein Datenmodell-, kein Logikumbau; die bestehende Importfunktionalität muss unverändert bleiben)
- `FinanceManager.Web/Components/Pages/Legal.razor` — Anpassung der Drittkomponentenliste (entfernte Pakete nicht mehr ausweisen)
- `.github/dependabot.yml` — Aktualisierung des Beispielskommentars zu `itext`
- Tests: Ausführung (nicht zwingend Änderung) von `SetupImportServiceTests` sowie Backup-/Restore-Tests unter `FinanceManager.Tests/Infrastructure/*Backup*Tests.cs`; bei geringem Zusatzaufwand vollständige Test-Suite

Keine neuen Entitäten, Interfaces, Enums oder UI-Komponenten — reine Wartungsänderung ohne Datenbank- oder Backup-Schema-Auswirkungen.

## Implementierungsansatz

1. Using-Direktive in `SetupImportService.cs` entfernen und per vollständiger Suche über Produktiv- und Testcode bestätigen, dass keine iText-Typen (`iText.*`/`itext`) mehr verwendet werden. Sollte überraschend eine Nutzung gefunden werden, minimalen Umfang ermitteln und durch MIT-kompatible Alternative ersetzen (Annahme laut Issue: nicht zu erwarten).
2. `PackageReference`-Einträge aus allen drei csproj-Dateien entfernen.
3. `Legal.razor` aktualisieren (iText-Einträge entfernen).
4. Nebenreferenzen prüfen und aktualisieren, insbesondere den Kommentar in `.github/dependabot.yml`; historische Dokumente unverändert lassen.
5. `dotnet restore`, `dotnet build` sowie die relevanten Tests (`SetupImportServiceTests`, Backup-/Restore-Tests, möglichst volle Suite) ausführen.
6. Paketgraph verifizieren: `dotnet list package --include-transitive` darf `itext`, `itext.bouncy-castle-adapter` und `itext.commons` nicht mehr enthalten.

Es gibt keine Events, Hooks oder Erweiterungspunkte; die Änderung ist auf Build-Konfiguration, eine using-Direktive und statische UI-/Dokumentationsinhalte beschränkt.

## Konfiguration

Keine Konfiguration erforderlich — das Feature ist nicht konfigurierbar.

## Offene Fragen

- Besteht bereits eine kommerzielle iText-Lizenz oder eine verbindliche Nutzungsentscheidung? (Falls ja: Wechsel auf den Alternativweg mit Dokumentation statt Entfernung.)
- Gibt es konkreten, absehbaren fachlichen Bedarf an iText (insbesondere PDF-Erzeugung/-bearbeitung), den die vorhandene `PdfPig`-Referenz nicht abdeckt? Falls ja, wäre der Erhalt zu prüfen.
- Falls kommerzielle Lizenz vorhanden: Welche nicht vertraulichen Informationen zu Lizenzumfang, Gültigkeit und Verantwortlichkeit dürfen im öffentlichen Repository dokumentiert werden?
- Annahme für die bevorzugte Umsetzung: Sofern bis zur Implementierung keine gegenteilige Antwort vorliegt, gilt der Entfernungspfad als vorgegeben.

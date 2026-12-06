# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

Die `requirement.md` enthält keinen numerierten Abschnitt „Akzeptanzkriterien"; die prüfpflichtigen Kriterien wurden aus `Fachliche Zusammenfassung`, `Fachlicher Scope`, `Betroffene Klassen und Komponenten` und `Implementierungsansatz` abgeleitet.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Entfernung der `PackageReference`-Einträge aus `FinanceManager.Infrastructure.csproj` (`itext`, `itext.bouncy-castle-adapter`) | Programmablauf + Umsetzungsreihenfolge Schritt 3; Änderungen an bestehenden Klassen | Akzeptanzszenario 1 (Restore/Build Exit 0) + Szenario 2 (Paketgraph) | Abgedeckt |
| Entfernung der `PackageReference` aus `FinanceManager.Web.csproj` | Umsetzungsreihenfolge Schritt 3 | Akzeptanzszenarien 1 + 2 | Abgedeckt |
| Entfernung der `PackageReference` aus `FinanceManager.Tests.csproj` | Umsetzungsreihenfolge Schritt 3 | Akzeptanzszenarien 1 + 2 | Abgedeckt |
| Entfernung der using-Direktive in `SetupImportService.cs` ohne Logik-/Modellumbau; Importfunktionalität bleibt unverändert | Umsetzungsreihenfolge Schritt 2; explizit „keine weitere Umformatierung oder Logikänderung" | Akzeptanzszenario 3: `SetupImportServiceTests`, `*Backup*Tests`, `ApiClientBackupsTests` (Schritt 7) | Abgedeckt |
| Erneute Volltextsuche vor Entfernung; bei überraschender Nutzung minimaler Bedarf + MIT-kompatible Alternative statt blinder Entfernung | Umsetzungsreihenfolge Schritt 1 mit Abbruch-/Einordnungsregel; Scope-Klärung „Umgang mit fehlenden Objekten" | Akzeptanzszenario 5 (Abweichungsszenario) | Abgedeckt |
| `Legal.razor`: entfernte Pakete nicht mehr ausweisen | Umsetzungsreihenfolge Schritt 4 | Akzeptanzszenario 4 (Sichtprüfung/Markup-Kontrolle) | Abgedeckt |
| `.github/dependabot.yml`: Kommentarbeispiel aktualisieren, keine Gruppierungslogik ändern | Umsetzungsreihenfolge Schritt 4; Designentscheidung mit konkretem Ersatz (`PdfPig + Markdig`) | Diff-Nachweis in Szenario 1; rein redaktioneller Kommentar ohne Laufzeitwirkung | Abgedeckt |
| `dotnet restore` und `dotnet build` erfolgreich | Umsetzungsreihenfolge Schritt 5 | Akzeptanzszenario 1 (Exit-Code 0) | Abgedeckt |
| Paketgraph ohne `itext`, `itext.bouncy-castle-adapter`, `itext.commons` (inkl. transitiv) | Umsetzungsreihenfolge Schritt 6 (`dotnet list package --include-transitive`) | Akzeptanzszenario 2 | Abgedeckt |
| Ausführung der Backup-/Importtests; bei geringem Zusatzaufwand volle Suite | Umsetzungsreihenfolge Schritte 7 + 8 | Akzeptanzszenario 3; Schritt 8 benennt volle Unit-/Integrationssuite und optionalen E2E-Lauf mit dokumentierter Baseline (272/273, bekannter nicht-iText-Fehler) | Abgedeckt |
| Scope-Ausschluss: keine Ersatzbibliothek ohne belegten Bedarf | Scope-Ausschluss 1 (Status: bestätigt, mit Begründung) | — | Abgedeckt |
| Scope-Ausschluss: keine Umschreibung historischer Dokumente | Scope-Ausschluss 2 (bestätigt); Programmablauf nennt `.github/upgrades/` explizit unverändert | — | Abgedeckt |
| Scope-Ausschluss: keine Rechtsberatung | Scope-Ausschluss 3 (bestätigt) | — | Abgedeckt |
| Alternativweg Lizenzdokumentation nur bei belegter Lizenz; primärer Weg Entfernung | Scope-Ausschluss 4 (bestätigt, mit Begründung aus der Bestandsaufnahme: keine Nutzung, keine Lizenzbelege, kein Bedarf) | — | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Entfernung der Paketreferenzen, using-Direktive, Dependabot-Kommentar | — | Nicht erforderlich mit Begründung: keine Nutzeraktion, kein Laufzeitereignis; Nachweis über Restore, Build, Paketgraph und bestehende Unit-/Integrationstests |
| `Legal.razor` zeigt entfernte Pakete nicht mehr an | Kein neuer E2E-Test; Akzeptanzszenario 4 sieht Sichtprüfung/Markup-Kontrolle vor | Nicht erforderlich mit Begründung: Der Plan begründet nachvollziehbar, dass es sich um das Entfernen zweier statischer Listeneinträge ohne Interaktion, Navigation, Dialog oder Zustandsübergang handelt — kein neuer oder geänderter Benutzerfluss. Zusätzlich ist ein optionaler vollständiger E2E-Regressionslauf mit explizit dokumentierter Baseline (272/273, benannter nicht-iText-bezogener Fehler) geplant, der die unveränderte Renderbarkeit der Anwendung absichert. |
| Keine angepassten bestehenden E2E-Tests nötig | — | Abgedeckt: keine Route, Navigation oder Darstellungslogik ändert sich |

## Hinweise

- `inventory/querschnitt.md` existiert nicht; der Plan benennt dies im Abschnitt „Seiteneffekte und Risiken" explizit und begründet, dass keine Querschnittsfundstellen zu entscheiden sind — die Querschnittsanforderung ist damit erfüllt.
- Die Scope-Klärung ist vollständig gefüllt (Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung, Umgang mit fehlenden Objekten); alle vier Scope-Ausschlüsse tragen Begründung und Status `bestätigt`.
- Die Akzeptanzszenarien enthalten einen vollständigen Happy Path (Szenario 1: von den Änderungsschritten über Restore/Build bis zur sichtbaren Wirkung), benennen jeweils den Ausgangszustand und decken mit Szenario 5 den Abweichungsfall „unerwartete echte iText-Nutzung" inklusive Wiederaufnahmeweg ab.
- Risiken sind vollständig benannt, insbesondere die korrekte Unterscheidung von transitivem `BouncyCastle.Cryptography` (entfällt) und direkt referenziertem `Portable.BouncyCastle` (bleibt) sowie die dokumentierte E2E-Baseline mit dem bereits vorhandenen `BudgetReportBackNavigationPlaywrightTests`-Fehler.
- Wartesituationen, asynchrone Prozesse, Berechtigungs- und Sichtbarkeitsregeln sowie Validierungsfälle sind bei dieser reinen Build-/Wartungsänderung nicht vorhanden und mussten daher nicht geplant werden.
- Zur Nachplanung (nicht blocking): Der Nachweis für Szenario 4 (`Legal.razor`) sollte bei der Umsetzung konkret als gerenderte Sichtprüfung oder Markup-Diff dokumentiert werden, damit die Abnahme reproduzierbar ist.

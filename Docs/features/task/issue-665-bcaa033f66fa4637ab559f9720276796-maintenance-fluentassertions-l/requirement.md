# Anforderung: FluentAssertions vollständig durch xUnit-Bordmittel ersetzen

## Fachliche Zusammenfassung

Die externe Assertion-Bibliothek `FluentAssertions` (aktuell `8.11.0`, Xceed Community License) wird vollständig aus allen Testprojekten (`FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E`) entfernt und durch die von xUnit bereitgestellten Assertions ersetzt. Nur wo xUnit keine semantisch passende Assertion bietet, kommen kleine projekteigene Test-Hilfsfunktionen zum Einsatz. Die Aussagekraft der vorhandenen Tests darf nicht abgeschwächt werden; Produktivcode bleibt unverändert. Ziel ist die Beseitigung der Lizenzunsicherheit der Xceed-Lizenz, ohne eine Ersatzabhängigkeit einzuführen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein Testprojekt mit seinen Testdateien — konkret jede C#-Datei in den drei Testprojekten, die `using FluentAssertions;` oder `.Should()`-Aufrufe enthält, sowie die `PackageReference`-Einträge in den drei `.csproj`-Dateien.
- **Auslösende Ereignisse:** Wartungsaufgabe aus dem Architektur- & Sicherheitsreview 2026-12 (#635, PR #648); verbindliche Entscheidung des Anwenders per Issue-Kommentar, FluentAssertions nicht zu behalten und nicht downzugraden.
- **Erwartete Wirkung:** Das Repository enthält keine direkte oder bewusst eingeführte Abhängigkeit auf `FluentAssertions` mehr. Alle betroffenen Testprojekte bauen erfolgreich, und die projektüblich ausführbaren Tests laufen grün — mit unveränderter fachlicher Testaussage.
- **Umgang mit fehlenden Objekten:** Wo xUnit keine passende Assertion bietet (z. B. komplexe Objektgraph-Vergleiche aus `BeEquivalentTo()`), werden kleine, klar benannte projekteigene Test-Hilfsfunktionen **erzeugt** — im jeweils passenden Testprojekt oder in einem vorhandenen Test-Helper; vorhandene Test-Helper sind vorrangig **wiederzuverwenden**.
- **Scope-Ausschlüsse:**
  - Keine juristische Beratung oder allgemeine Lizenzprüfung aller Abhängigkeiten.
  - Kein Verbleib auf FluentAssertions 8.x und kein Downgrade auf 7.x.
  - Keine Einführung einer anderen externen Assertion-Bibliothek.
  - Keine fachliche Änderung von Produktivcode oder Testfällen, die nicht für die Assertions-Migration erforderlich ist.
  - Die Anzahl/Abdeckung der Testfälle selbst wird nicht erweitert oder fachlich verändert.

## Betroffene Klassen und Komponenten

- **Projektdateien:**
  - `FinanceManager.Tests/FinanceManager.Tests.csproj`
  - `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj`
  - `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`
  - jeweils: Entfernen der `PackageReference` auf `FluentAssertions`
- **Testdateien:** ca. 130 C#-Dateien mit `using FluentAssertions;` und ca. 3.650 `.Should()`-Aufrufe über die drei Testprojekte verteilt (Zahlen aus der Issue-Aufbereitung; bei Umsetzungsbeginn erneut zu erheben). Beispiel-Verzeichnisse in `FinanceManager.Tests`: `Accounts`, `Infrastructure`, `Controllers`, `Domain`, `Securities` u. a.; `GlobalUsings.cs` ist auf globale FluentAssertions-Usings zu prüfen.
- **Test-Helper (neu oder erweitert, nur bei semantischen Lücken):** kleine, klar benannte Hilfsfunktionen im jeweiligen Testprojekt bzw. in vorhandenen Test-Helpern — ohne neue externe Abhängigkeit und ohne Änderung am Produktivcode.
- **Produktivcode:** nicht betroffen (Ausnahme: Verifikation, dass keine versehentliche produktive Nutzung von FluentAssertions existiert — bei der Issue-Aufbereitung wurde keine gefunden).
- **Tests:** die migrierten Tests selbst sind zugleich Artefakt und Nachweis; zusätzliche neue Tests sind nicht erforderlich.

## Implementierungsansatz

1. **Ist-Zustand erneut vollständig erheben:** Paketreferenzen, `using`-Anweisungen, `.Should()`-Vorkommen und die tatsächlich verwendeten FluentAssertions-Features (inkl. `GlobalUsings.cs` und ggf. transitiver Referenzen) in allen drei Testprojekten.
2. **Migration in gut reviewbaren Teilblöcken** (projektweise oder thematisch gestaffelt); die Reihenfolge ist Teil der Implementierungsplanung und berücksichtigt Merge-Konflikte und Reviewumfang.
3. **Semantisch korrekte Übertragung** auf xUnit-Assertions, z. B.:
   - `actual.Should().Be(expected)` → `Assert.Equal(expected, actual)`
   - `.NotBe(...)` → `Assert.NotEqual(...)`, `.BeNull()`/`.NotBeNull()` → `Assert.Null`/`Assert.NotNull`
   - `.BeTrue()`/`.BeFalse()` → `Assert.True`/`Assert.False`
   - `.BeEmpty()`/`.NotBeEmpty()` → `Assert.Empty`/`Assert.NotEmpty`
   - `.ContainSingle()` → `Assert.Single(...)` (passende Überladung)
   - `.Contain(item)`/`.NotContain(item)` → `Assert.Contains`/`Assert.DoesNotContain`
   - `.BeOfType<T>()`/`.BeAssignableTo<T>()` → `Assert.IsType<T>`/`Assert.IsAssignableFrom<T>`
   - `.BeGreaterThan(...)`, `.BeLessThan(...)` inkl. Or-Equal-Varianten → entsprechende explizite Vergleichs-Assertions
   - `.BeSameAs(...)`/`.NotBeSameAs(...)` → `Assert.Same`/`Assert.NotSame`
   - `.MatchRegex(pattern)` → `Assert.Matches(pattern, actual)`
   - `await action.Should().ThrowAsync<T>()` → `await Assert.ThrowsAsync<T>(...)`
4. **Keine mechanische Ersetzung ohne semantische Prüfung.** Besondere Aufmerksamkeit:
   - `BeEquivalentTo()` bei Objektgraphen und Collections (Reihenfolgeempfindlichkeit, Duplikate, null-Werte, Vergleichstiefe),
   - `OnlyContain(...)`, `HaveCount(...)`, verschachtelte Collection-Assertions, `because`-Begründungen,
   - Gleitkomma-, Datums-/Zeit-, Kultur- und String-Vergleiche (Toleranzen!),
   - Assertions auf Ausnahmemeldungen, inner exceptions und asynchrone Operationen.
5. **Hilfsfunktionen nur bei semantischen Lücken**, klar benannt, im passenden Testprojekt oder vorhandenen Test-Helper; keine neue externe Assertion-Abhängigkeit, kein Produktivcode-Eingriff.
6. **Bereinigung:** alle `using FluentAssertions;`-Anweisungen und die drei `PackageReference`-Einträge entfernen; sicherstellen, dass keine transitive oder versehentlich verbleibende Verwendung erforderlich ist.
7. **Verifikation:** betroffene Testprojekte bauen und ausführen. Testfehler nach der Migration sind als mögliche semantische Abweichungen zu analysieren — nicht pauschal durch schwächere Assertions „grün machen".
8. **PR-Dokumentation:** nicht-triviale Übersetzungen, eingeführte Hilfsfunktionen und die Entscheidungen zu semantischen Sonderfällen kurz im Pull Request dokumentieren.

## Konfiguration

Keine Konfiguration erforderlich — reine Build-/Test-Infrastrukturänderung.

## Offene Fragen

- Wie werden komplexe `BeEquivalentTo()`- und `OnlyContain()`-Fälle jeweils abgebildet, ohne die Testaussage zu verändern (z. B. Sortierung + `Assert.Equal` vs. eigener Vergleichs-Helper)?
- Migration in einem einzelnen Pull Request oder in mehreren kleineren, projektbezogenen Pull Requests?
- Welche vorhandenen Test-Helper können wiederverwendet werden, und wo gehören neue Assertion-Hilfen hin?
- Ist die vollständige E2E-Suite in der Umsetzungsumgebung ausführbar; falls nicht, welche Untermenge gilt als ausreichender Nachweis (Einschränkung dann im PR dokumentieren)?

## Akzeptanzkriterien (aus der Anforderung übernommen)

- Keine `PackageReference` auf `FluentAssertions` mehr in `FinanceManager.Tests`, `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E`.
- Keine verbleibenden `using FluentAssertions;`-Anweisungen oder Aufrufe von FluentAssertions-APIs im Repository.
- Keine neue externe Assertion-Bibliothek als Ersatz eingeführt.
- Umstellung auf xUnit-Bordmittel ohne Abschwächung der bisherigen fachlichen Aussagekraft; notwendige semantische Abweichungen sind im Pull Request begründet und sichtbar.
- Semantisch nicht eindeutige Fälle — insbesondere `BeEquivalentTo()`, Collection-Reihenfolgen, Ausnahmen und Vergleiche mit Toleranzen — sind bewusst entschieden und nachvollziehbar umgesetzt.
- Alle betroffenen Testprojekte bauen erfolgreich.
- Die projektüblich ausführbaren Tests der betroffenen Projekte laufen erfolgreich; falls die vollständige E2E-Ausführung in der Umgebung nicht möglich ist, wird dies im Pull Request als Blocker bzw. Einschränkung dokumentiert.
- Keine neue oder erweiterte Nutzung externer Assertion-Bibliotheken im Produktivcode.

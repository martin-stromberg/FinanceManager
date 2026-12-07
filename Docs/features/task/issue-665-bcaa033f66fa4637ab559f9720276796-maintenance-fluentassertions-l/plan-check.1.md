# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Der Plan ist in Tiefe und Struktur weit überdurchschnittlich ausgearbeitet: verbindliche Übersetzungsmatrix, Sonderfallregeln, Querschnittsliste, Scope-Klärung, Akzeptanzszenarien inklusive Happy Path, E2E-Baseline-Strategie und Legal.razor-Entscheidung (Scope-Ausschluss 5, Status `bestätigt` — entspricht der inzwischen getroffenen Entscheidung) sind vorhanden. Die zentralen xUnit-4.0.3-API-Aussagen wurden stichprobenartig gegen die tatsächlich aufgelöste `xunit.v3.assert` `4.0.3` (NuGet-Cache, XML-Dokumentation) verifiziert und sind überwiegend korrekt. Zwei inhaltliche Lücken verhindern den Status „vollständig": die API-Familie `ContainMatch` fehlt vollständig in der Migrationsplanung, und die verbindliche Matrix für Ausnahmen ignoriert den semantischen Unterschied zwischen FluentAssertions-`Throw<T>` (exakter Typ **oder abgeleitet**) und xUnit-`Assert.Throws<T>` (nur exakter Typ).

## Verifizierte xUnit-4.0.3-API-Aussagen (Stichprobe gegen `xunit.v3.assert/4.0.3/lib/net8.0/xunit.v3.assert.xml`)

| Plan-Aussage | Verifikationsergebnis |
|---|---|
| Keine eigenen `Assert.GreaterThan`/`LessThan` in 4.0.3 | Bestätigt — in der XML-Memberliste nicht vorhanden; `TestAssert`-Bedarf für 91 relationale Vergleiche ist real. |
| `Assert.True(bool, string)` / `Assert.False(bool, string)` mit userMessage | Bestätigt — `M:Xunit.Assert.True(System.Boolean,System.String)` (auch `Nullable{Boolean}`-Varianten) existiert; die für die `because`-Strategie tragende Annahme ist korrekt. |
| `Assert.Equal(double, double, double)`-Toleranzüberladung | Bestätigt — existiert (`(Double,Double,Double)`). |
| `Assert.Equal(decimal, decimal, int)` ist Precision/Rundung, keine Toleranz | Bestätigt — nur `(Decimal,Decimal,Int32)` vorhanden, keine decimal-Toleranzüberladung; das Verbot der mechanischen decimal-Übersetzung ist korrekt. |
| `Assert.Throws<T>(string paramName, Action)`-Überladung | Bestätigt — `M:Xunit.Assert.Throws``1(System.String,System.Action)` existiert. |
| `Assert.Throws<T>` prüft exakten Typ | Bestätigt durch XML-Doku: *„Verifies that the exact exception is thrown (and not a derived exception type)."* — siehe Lücke 2. |
| `Assert.Matches`, `Assert.Distinct`, `Assert.InRange`, `Assert.Single`-Rückgabe, `Assert.Equivalent(expected, actual, strict)` | Bestätigt — in Methodenliste/XML vorhanden. |
| `Assert.Equal(string, string, bool …)` mit `ignoreCase` | Bestätigt — `(String,String,Boolean,Boolean,Boolean,Boolean)`-Überladung existiert. |

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Keine `PackageReference` auf `FluentAssertions` mehr in den drei Testprojekten | Schritt 10 (Entfernen + Restore), Querschnittsliste, Validierungsregel Paketscan | Akzeptanzszenario 1 und 2 (Build ohne Wiederherstellung, Scan von `project.assets.json`) | Abgedeckt |
| Keine verbleibenden `using FluentAssertions;`/API-Aufrufe im Repository | Schritte 3–10 (Wellenmigration), Schritt 11 Repo-Scan; Legal.razor begründet ausgenommen (Ausschluss 5, bestätigt) | Akzeptanzszenario 2 und 7 (Scan-Gate, Negativnachweis über Build-Bruch) | Abgedeckt |
| Keine neue externe Assertion-Bibliothek | Designentscheidung, Schritt 11 („keine Ersatz-Assertion-Bibliothek hinzugekommen") | Akzeptanzszenario 2 | Abgedeckt |
| Umstellung ohne Abschwächung; Abweichungen im PR begründet | Validierungsregel „Assertionsstärke", Verbot pauschaler Abschwächung, PR-Tabelle nicht-trivialer Übersetzungen | Akzeptanzszenario 6 | Lücke — die verbindliche Matrix bildet `Throw<T>`/`ThrowAsync<T>` auf exakttypiges `Assert.Throws[T]Async` ab, obwohl FluentAssertions-`Throw<T>` auch abgeleitete Typen akzeptiert (dafür existiert in FA `ThrowExactly<T>`); das verändert die fachliche Testaussage unbewusst statt bewusst und ist gerade bei den `WithParameterName`-/`ArgumentException`-Familien (z. B. `ArgumentNullException` : `ArgumentException`) ein reales Fehlerrisiko. |
| Semantisch nicht eindeutige Fälle (`BeEquivalentTo`, Reihenfolgen, Ausnahmen, Toleranzen) bewusst entschieden | Sonderfallregeln für `BeEquivalentTo` (inkl. `WithStrictOrdering`, Stringfälle, Backup-JSON), `OnlyContain`, `BeApproximately`, `.WithMessage`-Wildcards | Akzeptanzszenario 6, E2E-Vorlauf | Lücke — `ContainMatch` (5 Vorkommen in `FinanceManager.Tests`, laut `inventory/assertion-apis.md`) fehlt weder in der Übersetzungsmatrix noch in den Sonderfallregeln; xUnit 4.0.3 hat kein direktes Gegenstück (Wildcard-Matching über Collection-Strings). |
| Alle betroffenen Testprojekte bauen erfolgreich | Build-Gates nach jeder Welle, Schritt 10/12 | Akzeptanzszenario 1 | Abgedeckt |
| Projektüblich ausführbare Tests laufen; E2E-Einschränkung ggf. dokumentiert | Gestufte Verifikation: Unit (~51 s) als Schnellgate, Integration vollständig, E2E-Vorlauf + Vollverifikation, Baseline-Abgleich 271/273 mit präziser preexisting-Fehler-Definition | Akzeptanzszenarien 3, 4, 5 | Abgedeckt |
| Keine neue/erweiterte Nutzung externer Assertion-Bibliotheken im Produktivcode | Produktivcode unverändert; Inventory belegt, dass Produktivprojekte keine FA-Referenz haben; Scan in Schritt 11 | Akzeptanzszenario 2 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] Keine zusätzliche Testanforderung im klassischen Sinn — die migrierten Tests sind selbst der Nachweis, und der Plan begründet nachvollziehbar, warum keine neuen Testfälle entstehen. Die Lücken liegen in der Übersetzungsvollständigkeit (siehe unten), nicht in fehlenden Testfällen.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein neuer Benutzerfluss — reine Testinfrastruktur-Migration | Plan begründet explizit, warum keine neuen E2E-Testfälle erforderlich sind (kein Benutzerfluss, keine Produktivlogik, keine Datenhaltung betroffen) | Nicht erforderlich mit Begründung |
| Migrierte E2E-Assertions prüfen weiterhin echte Anwendungszustände | Vollständiger Lauf der bestehenden Suite (273 Tests) mit Baseline-Abgleich und präzise definierter preexisting-Fehler-Einordnung (Test-ID + Beobachtungspunkt statt wörtlichem Fehlertext) | Abgedeckt |
| Komplexeste E2E-Sonderfälle (`OnlyContain` im Import, Sprachtests, Layouttoleranzen, Session-Zeitvergleiche) | Gezielter E2E-Vorlauf vor dem 27-minütigen Vollauf | Abgedeckt |
| Wartesituation langer E2E-Lauf | Zustand/Übergang/Wiederaufnahme in Akzeptanzszenario 5 definiert (einmalige gezielte Einzelwiederholung nur bei eindeutigem Timeout-Flake, keine blinden Suite-Wiederholungen) | Abgedeckt |

## Fehlende oder unvollständige Planbestandteile

- [ ] **`ContainMatch` fehlt vollständig:** 5 Vorkommen in `FinanceManager.Tests` (`inventory/assertion-apis.md`, erste Assertion nach `.Should()`). Die API sucht Collection-Elemente per Wildcard-Muster (`*`/`?`) und hat kein xUnit-Gegenstück — sie benötigt eine eigene Zeile in der Übersetzungsmatrix oder den Sonderfallregeln (z. B. `Assert.Contains(collection, item => …)` mit Wildcard-Hilfe in `TestAssert`). Ohne Regel landet sie zwar über den Rescan in der manuellen Restliste, verletzt aber den Plananspruch einer vollständigen verbindlichen Matrix und risikiert ad-hoc-Einzelentscheidungen.
- [ ] **`Throw<T>`/`ThrowAsync<T>`: Exakt- vs. abgeleitete Typsemantik nicht entschieden:** Die verbindliche Regel `Throw<T>()` → `Assert.Throws<T>(act)` ändert die Semantik, denn FluentAssertions-`Throw<T>` akzeptiert abgeleitete Ausnahmetypen (exakte Prüfung wäre dort `ThrowExactly<T>`, das im Repo nicht vorkommt), xUnit-`Assert.Throws<T>` dagegen nur den exakten Typ (verifiziert über XML-Doku 4.0.3). Die semantikerhaltende Übersetzung ist `Assert.ThrowsAny<T>`/`Assert.ThrowsAnyAsync<T>` (in der reflektierten API-Liste vorhanden) — oder eine bewusste, im PR begründete Entscheidung pro Fundstelle. Besonders kritisch bei den `WithParameterName`-Fällen (`ArgumentNullException`/`ArgumentException`-Hierarchie) und bei `HttpRequestException`-Assertions. Der Plan benennt diesen Unterschied weder in der Matrix noch in den Risiken.
- [ ] **Umsetzungsreihenfolge: Schritt-Verweise off-by-one:** Schritt 2 nennt „Rescan/Manifest aus Schritt 2" (gemeint ist Schritt 1), Schritt 11 „Voraussetzungen: Schritt 11 abgeschlossen" (Selbstbezug, gemeint ist Schritt 10), Schritt 14 „Schritte 11–14 abgeschlossen" (gemeint sind 11–13). Inhaltlich eindeutig auflösbar, sollte aber vor dem Planungscommit korrigiert werden, da die Reihenfolge ausführbarer Schritte normativ sein soll.

## Hinweise

- **`strict: true` bei `Assert.Equivalent` ist strenger als der FluentAssertions-Standard:** FA-`BeEquivalentTo` ignoriert standardmäßig zusätzliche Member in `actual`; xUnit mit `strict: true` nicht. Der Plan entscheidet das bewusst zugunsten der nicht abgeschwächten Variante und sieht manuelle Analyse bei Fehlschlägen vor — das ist vertretbar, wird aber bei DTO-Vergleichen mit unterschiedlichen Membermengen (z. B. `ok.Value` vs. `dto` in den Controller-Tests) erwartbar zu Analyseaufwand führen. Die Entscheidung sollte in der PR-Tabelle ausdrücklich als bewusste Stärkung geführt werden.
- **`.WithMessage`-Wildcard-Kleinschreibung:** Die Regel `*literal*` → `Assert.Contains` setzt implizit case-sensitive Ordinal-Übereinstimmung voraus. Ob FA-Wildcard-Matching und xUnit-`Contains`-Default in Groß-/Kleinschreibung übereinstimmen, ist im Inventory nicht belegt; der Plan deckt dies teilweise durch die manuelle Klausel für komplexere Muster ab, ein einmaliger Abgleich an einem konkreten Fall (z. B. `AlphaVantageSecretProtectorTests`) wäre bei der Sonderfallwelle sinnvoll.
- **`Be` auf Collections:** Falls vereinzelt `collection.Should().Be(other)` vorkommt (FA: `Object.Equals`/Referenz semantisch), würde die generische Matrix-Übersetzung zu `Assert.Equal` je nach Überladungsauflösung sequenziell vergleichen — ein Rescan-Klassifikationspunkt für den Codemod (Collection-Typ des Subjekts erkennen und als halbautomatisch markieren) würde dieses seltene Risiko abfangen.
- **Codemod-Machbarkeit:** Die Strategie (Roslyn-basiert, außerhalb der Solution, Whitelist statt Regex, Dry-Run-Manifest, Restpostenliste) ist technisch plausibel und deckt die im Inventory genannten textuellen Fallstricke (Interpolationsstrings, varargs-Positionen, `.Subject`-/`.And`-Ketten) adressiert ab. Größtes verbleibendes Ausführungsrisiko ist der Implementierungsaufwand des Codemods selbst bei ~3.650 Ausgangspunkten; die Alternative „manuelle Migration in Wellen" bleibt als Fallback unbenannt, aber implizit möglich.
- **`HaveCount(n)` → `collection.Count()`:** Bei lazily enumerierten Sequenzen kann die Zählung eine Mehrfachaufzählung bedeuten; in der Praxis (materialisierte Testdaten) unproblematisch, kein Planungsmangel.
- Die Verifikation der xUnit-Aussagen erfolgte gegen `xunit.v3.assert` `4.0.3` aus dem lokalen NuGet-Cache (`~/.nuget/packages/xunit.v3.assert/4.0.3/lib/net8.0/xunit.v3.assert.xml`) — identisch mit der Version, die die Testprojekte referenzieren.

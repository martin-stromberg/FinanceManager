# Umsetzungsplan: FluentAssertions vollständig durch xUnit-Bordmittel ersetzen

## Übersicht

Alle direkten `FluentAssertions`-Paketreferenzen und sämtliche `.Should()`-/Fluent-Assertion-Nutzungen in `FinanceManager.Tests`, `FinanceManager.Tests.Integration` und `FinanceManager.Tests.E2E` werden entfernt und semantisch erhaltend auf xUnit-`Assert`-APIs umgestellt. Für die von xUnit 4.0.3 nicht abgedeckten relationalen Vergleiche, decimal-Toleranzen, Nicht-werfen-Assertions, Fehlerkontexte, Wildcard-Collection-Matches und zwei reihenfolgebezogene Sonderfälle wird eine kleine projekteigene Test-Hilfsklasse geschaffen. Produktivlogik, Testfachlichkeit und Testanzahl bleiben unverändert.

## Scope-Klärung

|| Feld | Festlegung |
||------|------------|
|| Verarbeitungseinheit | Jede C#-Datei in den drei Testprojekten mit `using FluentAssertions;` oder `.Should()` sowie die drei Test-`.csproj`-Dateien. Normative Fundstellenerschließung: `inventory/should-usage-index.md` bei Umsetzungsbeginn erneut maschinell zu verifizieren. |
|| Auslösende Ereignisse | Repository-Scan, Restore/Build und projektübliche Unit-/Integration-/E2E-Testläufe im Rahmen der Wartungsaufgabe #665. |
|| Erwartete Wirkung | Keine direkte oder bewusst eingeführte `FluentAssertions`-Abhängigkeit mehr; keine `.Should()`-/FluentAssertions-API-Nutzung; alle betroffenen Testprojekte bauen; die migrierten Tests laufen mit unveränderter fachlicher Aussage und unveränderter Testfallanzahl. |
|| Umgang mit fehlenden Objekten | Fehlende xUnit-Assertionen werden nicht durch eine externe Bibliothek ersetzt, sondern durch die neue, kleine Test-Hilfsklasse `TestAssert` **erzeugt**. Vorhandene assertionsausführende E2E-Hilfen (`ListPageGateway`, `InitializationVisibilityProbe`, `SessionExpiryProbe`) werden **wiederverwendet** und nur intern auf xUnit/`TestAssert` umgestellt. Nicht benötigte FluentAssertions-Artefakte (Paketreferenzen, Usings, das globale E2E-Using) werden **verworfen**. |

### Scope-Ausschlüsse

|| # | Einschränkung / Ausschluss | Begründung | Status |
||---|----------------------------|------------|--------|
|| 1 | Keine juristische Beratung und keine allgemeine Lizenzprüfung aller Abhängigkeiten. | Explizit in der Anforderung ausgeschlossen. | bestätigt |
|| 2 | Kein Verbleib auf FluentAssertions 8.x, kein Downgrade auf 7.x. | Explizite Anwender- bzw. Issue-Entscheidung. | bestätigt |
|| 3 | Keine andere externe Assertion-Bibliothek. | Ziel ist xUnit plus minimale projekteigene Hilfen. | bestätigt |
|| 4 | Keine fachliche Änderung von Produktivcode oder Testfällen, keine Erweiterung der Testabdeckung. | Die Migration ist eine reine Testinfrastruktur-Umstellung. | bestätigt |
||| 5 | Die dokumentarische Erwähnung `FluentAssertions` in `FinanceManager.Web/Components/Pages/Legal.razor:55` wird nicht entfernt. | Die Anforderung sagt ausdrücklich, Produktivcode bleibe unverändert. Die Textzeile ist keine Assertion- oder Paketnutzung und bleibt daher unverändert; sie wird im PR als bekannter, veralteter Nicht-Code-Treffer erklärt. | bestätigt |

## Designentscheidungen

|| Komponente / Bereich | Gewählter Ansatz | Begründung |
||----------------------|-----------------|------------|
|| PR-Strategie | **Ein einziger PR** mit mehreren kleinen, thematisch getrennten Implementierungscommits und maschinellem Migrationsprotokoll. | Die Paketentfernung ist erst nach vollständiger Migration möglich; mehrere PRs würden den gemischten Zustand verlängern und die jeweils teure Gesamtverifikation mehrfach erfordern. Ein PR bleibt reviewbar, wenn die großen mechanischen Blöcke durch ein reproduzierbares Codemod-Protokoll, kleine thematische Commits und eine kleine Zahl manuell bearbeiteter Sonderfälle nachgewiesen werden. |
|| Codemod | Syntaxbewusster, temporärer Roslyn-/C#-Codemod außerhalb der Solution; kein Regex-only-Massenersatz. | Der große Anteil ist mechanisch, aber Argumentreihenfolgen, verschachtelte Lambdas, Interpolationsstrings und `.Subject`-/`.And`-Ketten sind textuell fehleranfällig. Der Codemod transformiert nur whitelistbare einfache Knoten und lässt alles andere als manuell markiert unverändert. Das Werkzeug wird nicht als Projektabhängigkeit eingeführt und nicht dauerhaft in die Solution aufgenommen. |
|| Gemeinsame Test-Hilfen | Eine neue `public static`-Klasse `TestAssert` in `FinanceManager.Tests/TestHelpers` im Namespace `FinanceManager.Tests.TestHelpers`; globale Test-Using-Einträge in den drei Testprojekten. | `FinanceManager.Tests.Integration` referenziert bereits `FinanceManager.Tests`; `FinanceManager.Tests.E2E` referenziert Integration und damit transitiv das Unit-Testprojekt. Da kein `InternalsVisibleTo` existiert, muss die Hilfe öffentlich und wegen `CS1591` vollständig XML-dokumentiert sein. Eine Duplikation in drei Projekten wäre schlechter wartbar. |
|| Umfang der Hilfsklasse | Nur xUnit-Lücken kapseln: Fehlerkontext, relationale Vergleiche, decimal/double-Toleranz, Nicht-werfen, vollständige Wildcard-Äquivalenz von `ContainMatch`, positionsgenaue strukturelle Äquivalenz, geordnete Teilsequenz und die ordinal vergleichende Negation `DoesNotStartWith` (xUnit besitzt keine negierte StartsWith-Assertion). | xUnit 4.0.3 enthält keine eigenen `Assert.GreaterThan`/`LessThan`, keine decimal-Toleranzüberladung, keine öffentliche NotThrow-API und kein Wildcard-Matching für String-Collections. Die Hilfsklasse ersetzt keine vorhandenen xUnit-Assertions, sondern ruft intern xUnit-`Assert` auf bzw. bricht über xUnit-Fehler ab. |
|| `BeEquivalentTo` | Standardmäßig `Assert.Equivalent(expected, actual, strict: true)` für die bisherigen ungeordneten strukturellen/Collection-Vergleiche; der einzige `WithStrictOrdering()`-Fall erhält `TestAssert.EquivalentInOrder`. Reine Stringfälle werden als Stringgleichheit mit `ignoreCase: true` migriert, der normalisierte Backup-JSON-Fall als exakter `Assert.Equal`. | Die reflektierte xUnit-Implementierung prüft tiefe Äquivalenz ohne Typzwang; bei Collections ist sie reihenfolgeunempfindlich und berücksichtigt Multiplizitäten. Das entspricht dem FluentAssertions-Standardfall ohne `WithStrictOrdering`, nicht aber dem einen ausdrücklich geordneten Fall. `strict: true` verhindert zusätzliche Daten/Member in `actual` und ist damit die nächstliegende nicht abgeschwächte Standardwahl; einzelne Fehlschläge werden manuell analysiert statt pauschal auf `strict: false` zu wechseln. |
|| `because`/positionsgebundene Begründungen | Begründungstexte werden nicht gelöscht. Wo `Assert.True`/`Assert.False` ohnehin die Zielassertion ist, wird der xUnit-`userMessage`-Parameter genutzt. Für andere Assertions wird `TestAssert.WithContext` um die xUnit-Assertion gelegt. Platzhalter-/Interpolationsformen werden manuell erhalten. | xUnit 4.0.3 bietet außerhalb von `True`/`False` keinen allgemeinen Nachrichtenparameter. Die Begründungen sind besonders in E2E-Layout- und Importtests wichtige Fehlerdiagnosen; ihre stille Löschung würde die praktische Aussagekraft der Tests verringern. |
|| `.And`-Ketten | Jede `.And`-Kette wird in separate, sequenziell geordnete Assertions auf dieselbe Subjektsvariable zerlegt. | FluentAssertions `.And` ist nur eine Fortsetzung der Fluent-Syntax und keine eigene logische Semantik. Es gibt nur wenige Vorkommen; die Zerlegung ist explizit und lesbarer. |
||| Produktiver Rechtliches-Verweis | Unverändert lassen. | Er ist keine Assertion- oder Paketnutzung; eine Produktivdatei wird wegen des Produktivcode-Ausschlusses nicht geändert. Der verbleibende Textfund wird im PR erklärt. |

## Programmabläufe

### 1. Ist-Stand erneut einfrieren und Migrationsmanifest erzeugen

1. Vor der ersten Codeänderung werden die drei Testprojekte erneut nach `PackageReference`, `using FluentAssertions`, globalem E2E-Using und `.Should()` durchsucht.
2. Der temporäre Codemod erzeugt ein nicht committetes Migrationsmanifest mit Datei, Zeile, erster Fluent-API, Kettenbestandteilen, Begründungsparameter und Klassifikation `automatisierbar`/`halbautomatisch`/`manuell`.
3. Die Zählsummen werden gegen `inventory/usage.md` und `inventory/assertion-apis.md` geprüft. Abweichungen seit dem Inventory werden zuerst erklärt, nicht still übernommen.

Beteiligte Klassen/Komponenten: temporäres Migrationstool, `FinanceManager.Tests.csproj`, `FinanceManager.Tests.Integration.csproj`, `FinanceManager.Tests.E2E.csproj`, `FinanceManager.Tests.E2E/GlobalUsings.cs`.

### 2. Test-Hilfsklasse bereitstellen

1. `FinanceManager.Tests/TestHelpers/TestAssert.cs` wird angelegt und vollständig XML-dokumentiert.
2. Die Klasse stellt nur die im Abschnitt „Neue Klassen“ genannten Lückenfunktionen bereit.
3. Die drei Testprojekte erhalten einen globalen Using-Eintrag bzw. eine globale Using-Zeile auf `FinanceManager.Tests.TestHelpers`, damit der mechanische Codemod keine dateiweisen Using-Entscheidungen raten muss.
4. Build des Unit-Testprojekts prüft Sichtbarkeit, XML-Dokumentation und xUnit-Verträge, bevor Massenmigration beginnt.

Beteiligte Klassen/Komponenten: `TestAssert`, `GlobalUsings.cs` bzw. `<Using Include="FinanceManager.Tests.TestHelpers" />` in den Testprojekten.

### 3. Mechanische Massenmigration in kontrollierten Wellen

1. Der Codemod läuft zuerst im Dry-Run und listet jede transformierbare Stelle mit Zielregel.
2. Es werden nur einfache, eindeutig erkannte Assertion-Knoten ersetzt; alles mit unklarer Argumentstruktur, mehrstufiger Fluent-Kette, positionsgebundenem String bei varargs oder unbekannter Überladung bleibt unverändert und erscheint als manueller Restposten.
3. Nach jeder Welle werden alle drei Testprojekte gebaut. Buildfehler werden sofort korrigiert; ein späterer Schritt startet nicht auf rotem Build.
4. Die Übersetzung bleibt argumentorientiert korrekt: Fluent-Subjekt ist immer `actual`; Fluent-Argument ist bei Gleichheit meist `expected`. Bei xUnit ist die Parameterreihenfolge je API unterschiedlich und wird nach folgender verbindlicher Matrix angewendet.

Verbindliche Übersetzungsmatrix für mechanische Standards:

|| FluentAssertions | xUnit-/Helper-Ziel | Verbindliche Behandlung |
||---|---|---|
|| `actual.Should().Be(expected)` | `Assert.Equal(expected, actual)` | **Nur mechanisch für Subjekte mit nicht-enumerablem statischem Typ** (Skalare, `string`, Enums, `DateTime`/`DateTimeOffset`/`TimeSpan`, `Guid`, `decimal`/`double` sowie DTOs/Records ohne `IEnumerable`-Implementierung): In diesen Fällen verwenden sowohl FluentAssertions-`Be` (`Object.Equals` bzw. `IEquatable<T>`) als auch xUnit-`Assert.Equal` (`EqualityComparer<T>.Default`) denselben wertbasierten Vergleich — keine Semantikänderung. **Collection-typisierte Subjekte (`IEnumerable<T>` und Implementierungen) sind von der mechanischen Übersetzung ausgeschlossen** und werden als halbautomatische Restposten klassifiziert: FluentAssertions-`Be` vergleicht dort per `Object.Equals` (meist Referenzgleichheit), xUnit-`Assert.Equal` dagegen sequenziell elementweise — die mechanische Übersetzung würde die Testaussage stillschweigend ändern. Pro Fundstelle wird entschieden, ob die bisherige `Equals`-/Referenzsemantik über `Assert.Same` bzw. eine Gleichheitsprüfung erhalten bleiben muss oder ob die sequenzielle Gleichheit die tatsächlich intendierte — und dann im PR als bewusste Entscheidung dokumentierte — Aussage war. Der Codemod bestimmt den statischen Subjekttyp über das Roslyn-Semantic-Model; nicht auflösbare Typen gelten als manuell. Bei Begründung zusätzlich `TestAssert.WithContext` oder — falls bewusst in eine boolesche Bedingung übersetzt — xUnit-`userMessage`. |
|| `NotBe(expected)` | `Assert.NotEqual(expected, actual)` | Argumente vertauschen. |
|| `BeNull()` / `NotBeNull()` | `Assert.Null(actual)` / `Assert.NotNull(actual)` | Nullable-Flow-Operator `!` im bestehenden Folgecode nur entfernen, wenn der Compiler es eindeutig erlaubt; keine fachliche Reflexion. |
|| `BeTrue()` / `BeFalse()` | `Assert.True(actual)` / `Assert.False(actual)` | Vorhandene Begründung direkt als xUnit-`userMessage`. |
|| `BeEmpty()` / `NotBeEmpty()` | `Assert.Empty(collection)` / `Assert.NotEmpty(collection)` | Gilt für Collections und Strings. |
|| `BeNullOrEmpty()` / `NotBeNullOrEmpty()` | `Assert.True(string.IsNullOrEmpty(actual))` / `Assert.False(string.IsNullOrEmpty(actual))` | Nur für String-Fälle mechanisch; Nicht-String-Fälle markiert der Compiler und werden manuell entschieden. Der einzige bekannte Nicht-String-Fall ist verbindlich festgelegt: `postings.Should().NotBeNullOrEmpty("at least one posting must exist after booking")` in `FinanceManager.Tests.Integration/ApiClient/ApiClientPostingsReversalTests.cs:135` (Collection-Subjekt) wird zu zwei Assertions `Assert.NotNull(postings)` und `Assert.NotEmpty(postings)`, eingebettet in `TestAssert.WithContext` mit dem bisherigen Begründungstext — dadurch bleiben sowohl die Null- als auch die Leeraussage sowie der Fehlerkontext exakt erhalten. |
|| `BeNullOrWhiteSpace()` / `NotBeNullOrWhiteSpace()` | `Assert.True(string.IsNullOrWhiteSpace(actual))` / `Assert.False(string.IsNullOrWhiteSpace(actual))` | Begründung wird als `userMessage` übergeben. |
|| `BeOfType<T>()` | `Assert.IsType<T>(actual)` | Rückgabewert nutzen. `actual.Should().BeOfType<T>().Subject` wird zu einer Zuweisung des von `Assert.IsType<T>` zurückgegebenen typisierten Objekts. |
|| `BeAssignableTo<T>()` | `Assert.IsAssignableFrom<T>(actual)` | Rückgabewert bei Bedarf nutzen. |
|| `BeSameAs(expected)` / `NotBeSameAs(expected)` | `Assert.Same(expected, actual)` / `Assert.NotSame(expected, actual)` | Argumente vertauschen. |
|| String-`Contain`/`NotContain` | `Assert.Contains(expectedSubstring, actualString, StringComparison.Ordinal)` / `Assert.DoesNotContain(expectedSubstring, actualString, StringComparison.Ordinal)` | **Verbindlich ordinal:** FluentAssertions 8.11.0 vergleicht bei diesen String-APIs ordinal-zeichengenau; die parameterlosen xUnit-4.0.3-Standardüberladungen vergleichen dagegen `StringComparison.CurrentCulture` (gegen das lokal referenzierte `xunit.v3.assert` 4.0.3 verifiziert). Die `StringComparison.Ordinal`-Überladungen existieren in xUnit 4.0.3 für `Contains` und `DoesNotContain` und sind die einzig zulässige mechanische Zielform — die Standardüberladungen ohne `StringComparison` sind für die Migration verboten, weil sie bei Umlaut-/ß-/Akzentformen kulturabhängig andere Ergebnisse liefern und die bisherige Testaussage verändern würden. Der Codemod unterscheidet String- von Collection-`Contain` über den statischen Subjekttyp im Roslyn-Semantic-Model. |
|| String-`StartWith`/`EndWith` | `Assert.StartsWith(expectedStart, actual, StringComparison.Ordinal)` / `Assert.EndsWith(expectedEnd, actual, StringComparison.Ordinal)` | **Verbindlich ordinal** aus demselben Grund wie bei `Contain`: xUnit 4.0.3 besitzt `StringComparison`-Überladungen für beide APIs, und nur sie erhalten die bisherige ordinal-zeichengenaue FluentAssertions-Semantik; die Standardüberladungen sind verboten. |
|| String-`NotStartWith` | `TestAssert.DoesNotStartWith(actual, expectedStart)` | xUnit besitzt keine negierte StartsWith-Assertion. Das eine Vorkommen wird auf einen ordinal vergleichenden `TestAssert`-Helper migriert, der intern `actual.StartsWith(expectedStart, StringComparison.Ordinal)` negiert und dabei das FluentAssertions-Nullverhalten erhält (`null`-Subjekt ist ein Assertionsfehler mit erhaltenem Kontext, keine `NullReferenceException`) sowie den bisherigen Begründungstext in die Fehlermeldung übernimmt. Eine Ersetzung durch nacktes `Assert.False(actual.StartsWith(...))` ist wegen des Nullverhaltens und des Kontextverlusts nicht zulässig. |
|| `MatchRegex(pattern)` | `Assert.Matches(pattern, actual)` | Regex unverändert übernehmen. Regex-Literalmatching ist kulturunabhängig; hier besteht keine Ordinal-Problematik. |
|| String-`Be(expected)` / `NotBe(expected)` | `Assert.Equal(expected, actual)` / `Assert.NotEqual(expected, actual)` | FluentAssertions-String-`Be` und xUnit-String-`Assert.Equal` vergleichen beide ordinal-zeichengenau; keine `StringComparison`-Anpassung nötig. String-`BeEquivalentTo` ist dagegen ein Sonderfall (case-tolerant) und in den Sonderfallregeln separat festgelegt. |
|| `Match(predicate)` | `Assert.True(predicate(actual))` | Nur ein Vorkommen; manuell prüfen. |
|| Collection-`Contain(item)` / `NotContain(item)` | `Assert.Contains(item, collection)` / `Assert.DoesNotContain(item, collection)` | Prädikatvarianten nutzen die xUnit-Prädikatüberladung mit umgekehrter Parameterfolge. |
|| Collection-`Contain(predicate)` / `NotContain(predicate)` | `Assert.Contains(collection, predicate)` / `Assert.DoesNotContain(collection, predicate)` | Lambda unverändert übernehmen. |
|| Collection-`Contain(new[] { ... })` | `Assert.All(expectedItems, item => Assert.Contains(item, actualCollection))` | Nur fünf bekannte Subset-Fälle; nicht als einzelnes `Assert.Contains` mechanisch ersetzen, weil dort die Elementtypisierung nicht passt. |
|| `ContainKey(key)` | `Assert.Contains(key, dictionary)` | Dictionary-Überladung. |
|| `ContainSingle()` / `ContainSingle(predicate)` | `Assert.Single(collection)` / `Assert.Single(collection, predicate)` | `Assert.Single` liefert das Element zurück. `.Subject` nach `ContainSingle` wird daher durch den Rückgabewert ersetzt, nicht durch die ursprüngliche Collection. |
|| `HaveCount(n)` | `Assert.Equal(n, collection.Count())` | `Count()` wird bewusst als LINQ-unabhängig vom konkreten Collection-Typ nutzbare Standardform verwendet; bei offensichtlich materialisierten `Count`-Properties darf manuell die Propertyform gewählt werden, solange die Aussage gleich bleibt. Begründungen werden über `TestAssert.WithContext` erhalten. |
|| `HaveCountGreaterThanOrEqualTo(n)` | `TestAssert.GreaterThanOrEqualTo(collection.Count(), n)` | Zwei Vorkommen. |
|| `Equal(expectedSequence)` | `Assert.Equal(expectedSequence, actualSequence)` | Reihenfolgeempfindlich; keine Sortierung hinzufügen. |
|| `OnlyHaveUniqueItems()` | `Assert.Distinct(collection)` | Ein Vorkommen. |
|| `BeOneOf(...)` | `Assert.Contains(actual, new[] { erlaubte Werte })` | Sechs Vorkommen; Reihenfolge der erlaubten Werte ist irrelevant. |
|| `ContainMatch(wildcardPattern)` | `TestAssert.ContainsWildcardMatch(collection, wildcardPattern)` | Fünf Vorkommen, alle in `FinanceManager.Tests/Infrastructure/Postings/PostingReversalServiceTests.cs:311,334,360,385,418`. xUnit 4.0.3 hat kein direktes Gegenstück. Der Helper bildet die FluentAssertions-Semantik vollständig nach: vollständiger Stringvergleich statt Teilstringsuche, `*` = null oder mehr beliebige Zeichen, `?` = genau ein Zeichen, keine Regex-Sonderbedeutung der Literalanteile, case-sensitiv und newline-übergreifend (`Singleline`). Die vorhandenen Muster sind zwar alle einfache `*literal*`-Bereiche, werden aber nicht auf eine reine Contains-Teilstringsuche vereinfacht, damit die Wildcard-Semantik erhalten bleibt. |
|| `BeInRange(low, high)` | `Assert.InRange(actual, low, high)` | xUnit erwartet hier `actual` zuerst — Abweichung von der sonstigen expected/actual-Regel. |
|| `BePositive()` / `BeNegative()` | `TestAssert.GreaterThan(actual, 0)` / `TestAssert.LessThan(actual, 0)` | Typ literalkompatibel machen (`0`/`0m` je Fundstelle). |

Beteiligte Klassen/Komponenten: alle in `inventory/should-usage-index.md` gelisteten Testklassen; temporärer Codemod.

### 4. Halbautomatische und manuelle Sonderfallmigration

1. Die Sonderfälle aus `inventory/special-cases.md` werden nach den mechanischen Wellen als kurze, geschlossene Restliste abgearbeitet.
2. Jede Entscheidung wird anhand des vorher grünen Tests geprüft. Neue Testfehler sind semantische Abweichungen oder Codemod-Fehler und werden nicht durch schwächere Assertions überdeckt.
3. Für die PR-Beschreibung wird eine kurze Tabelle nicht-trivialer Übersetzungen erzeugt.

Verbindliche Sonderfallregeln:

|| Sonderfall | Verbindliche Migration |
||---|---|
|| `Be` auf collection-typisiertem Subjekt | Nicht mechanisch. Der Codemod erkennt über das Roslyn-Semantic-Model, ob das statische Subjekt `IEnumerable<T>` implementiert, und klassifiziert solche Fundstellen als halbautomatisch. Pro Fundstelle wird geprüft, was die bisherige `Object.Equals`-Semantik fachlich beabsichtigte: bei Referenzgleichheitsabsicht `Assert.Same(expected, actual)`, bei tatsächlich gemeinter Sequenzgleichheit `Assert.Equal(expectedSequence, actualSequence)` — letzteres ist eine bewusste, im PR zu benennende Präzisierung, keine stille Drift. Die aktuell erkennbaren DTO-Fälle sind überwiegend Records mit wertbasierter Gleichheit und bleiben mechanisch, solange sie nicht enumerable sind. |
|| `BeEquivalentTo` bei DTO-/Objektgraphen | `Assert.Equivalent(expected, actual, strict: true)`. Betroffen u. a. `SecurityTxtControllerTests`, `WellKnownControllerTests`, `ApiClientSecurityTxtTests`, `ApiClientWellKnownTests`, `SetupUpdateViewModelTests`. Bei einem neuen Fehlschlag wird die betreffende Objektstruktur manuell analysiert; `strict: false` ist nur zulässig, wenn nachgewiesen ist, dass FluentAssertions zuvor zusätzliche `actual`-Member ausdrücklich tolerierte und diese Toleranz fachlich Teil der Aussage war. |
|| `BeEquivalentTo` bei ungeordneten scalar/anonymen Collections | `Assert.Equivalent(expected, actual, strict: true)`; keine Sortierungsänderung, weil xUnit Multiplizitäten prüft und reihenfolgeunempfindlich ist. |
|| `BeEquivalentTo(..., options => options.WithStrictOrdering())` in `PortfolioAnalysisReportServiceTests.cs:443-445` | `TestAssert.EquivalentInOrder(report.Structure.AllPositions.Take(10), report.Structure.TopPositions)`; der Helper prüft Anzahl und ruft positionsweise `Assert.Equivalent(..., strict: true)` auf. |
|| `BeEquivalentTo` für Strings in den vier E2E-Sprachtests | `Assert.Equal(expected, actual, ignoreCase: true)`, weil FluentAssertions-String-`BeEquivalentTo` hier Groß-/Kleinschreibung toleriert. Begründung über `TestAssert.WithContext` erhalten. |
|| `beforeJson.Should().BeEquivalentTo(afterJson)` im Backup-Integrationstest | `Assert.Equal(afterJson, beforeJson)`, weil vor der Assertion bereits normalisiert, sortiert und serialisiert wurde. |
|| `OnlyContain(predicate)` | `Assert.All(collection, item => Assert.True(predicate(item)))`; xUnit-`Assert.All` lässt leere Collections im Standard zu und entspricht damit der Fluent-Semantik. Begründungen werden innerhalb der Elementassertion oder um die Gesamtassertion per `TestAssert.WithContext` erhalten. |
|| `NotBeEmpty().And.OnlyContain(...)` | Zuerst `Assert.NotEmpty(collection)`, danach `Assert.All(...)`; die ausdrückliche Nichtleeranforderung darf nicht verloren gehen. |
|| `AllSatisfy` | `Assert.All(collection, item => { ... })`; innere `.Should()`-Assertions werden rekursiv nach derselben Matrix ersetzt. |
|| `ContainInOrder` | `TestAssert.ContainsInOrder(expectedSubsequence, actualSequence)`; der Helper prüft eine geordnete, nicht notwendig lückenlose Teilsequenz. Nur zwei Vorkommen. |
|| `BeInAscendingOrder` / `BeInDescendingOrder` | Materialisierung der Ist-Sequenz und `Assert.Equal` gegen eine per `OrderBy`/`OrderByDescending` sortierte Kopie. Dadurch bleibt die Reihenfolge Teil der Aussage, ohne eine eigene Vergleichslogik für Sortierung zu erfinden. |
|| `BeGreaterThan`, `BeGreaterThanOrEqualTo`, `BeLessThan`, `BeLessThanOrEqualTo` | Generische `TestAssert`-Methoden `GreaterThan`, `GreaterThanOrEqualTo`, `LessThan`, `LessThanOrEqualTo`; kein Ersatz durch nacktes `Assert.True` ohne Vergleichswerte, damit erwartete und tatsächliche Werte im Fehlerfall sichtbar bleiben. |
|| `BeAfter` / `BeBefore` | Ebenfalls die generischen relationalen `TestAssert`-Methoden (`BeAfter` = `GreaterThan`, `BeBefore` = `LessThan`) für `DateTime`/`DateTimeOffset`. |
|| `BeApproximately` mit `decimal` | `TestAssert.EqualWithinTolerance(expected, actual, tolerance)`; die xUnit-decimal-Überladung mit `precision` ist keine Toleranzsemantik und darf nicht verwendet werden. |
|| `BeApproximately` mit `double`/`float` | Bevorzugt xUnit-`Assert.Equal(expected, actual, tolerance)`; bei vorhandener Begründung oder einheitlicher Layoutdiagnostik dieselbe `TestAssert.EqualWithinTolerance`-Überladung mit Kontext. Die Toleranz bleibt exakt numerisch erhalten. |
|| `BeCloseTo` / `BeWithin` | Keine Vorkommen; es wird keine unnötige Hilfsfunktion dafür erstellt. |
|| `Throw<T>()` | `Assert.ThrowsAny<T>(act)`; Rückgabe der Ausnahme speichern, wenn die Fluent-Kette bisher `.Which` oder weitere Prüfungen nutzte. Dies ist die verbindliche Standardübersetzung, weil FluentAssertions-`Throw<T>` den exakten Typ **oder einen abgeleiteten Typ** akzeptiert; xUnit-`Assert.Throws<T>` dagegen nur den exakten Typ. Eine Übersetzung auf `Assert.Throws<T>` ist daher verboten. Bereits vorhandene zusätzliche Laufzeittypprüfungen — etwa `thrown.Which.GetType().Should().Be(exceptionType)` in `UpdateOrchestratorAdapterTests.cs:83-84` — bleiben als eigene Assertions erhalten und werden nicht als Rechtfertigung für eine stillschweigende Exakttypverschärfung entfernt. |
|| `ThrowAsync<T>()` | `await Assert.ThrowsAnyAsync<T>(act)`; Rückgabe der Ausnahme speichern, wenn bisher `.Which` oder `.Where` folgte. Begründung wie bei synchronem `Throw<T>`: `ThrowsAnyAsync<T>` ist die semantikerhaltende Entsprechung für exakte oder abgeleitete Ausnahmen; `Assert.ThrowsAsync<T>` ist exakttypig und keine pauschale Ziel-API. |
|| `NotThrow()` / `NotThrowAsync()` | `TestAssert.DoesNotThrow` bzw. `TestAssert.DoesNotThrowAsync`. Die generische Async-Variante gibt den Ergebniswert der ursprünglichen Funktion zurück, damit der Fall `BudgetImpactEvaluationServiceTests.cs:250` ohne Doppelausführung migriert werden kann. |
|| `.WithMessage("exakt")` | Nach dem xUnit-`ThrowsAny`/`ThrowsAnyAsync` `Assert.Equal(expectedMessage, exception.Message)`. |
|| `.WithMessage("*literal*")` | `Assert.Contains("literal", exception.Message, StringComparison.Ordinal)`, weil alle bekannten Wildcard-Muster führendes und abschließendes `*` ohne innere Wildcards besitzen und FluentAssertions-Wildcard-Literale case-sensitiv bzw. zeichengenau matchen; die xUnit-Standardüberladung würde dagegen current-culture-vergleichen. Falls der Rescan ein komplexeres Muster findet, wird es nicht geraten, sondern als eigener manueller Punkt mit exakter Wildcard-Hilfe entschieden. |
|| `.WithParameterName(name)` | Ausnahme zuerst semantikerhaltend mit `Assert.ThrowsAny<ArgumentException>(action)` bzw. der passenden Async-Variante erfassen, danach `Assert.Equal(expectedParamName, exception.ParamName)`. Die vorhandene xUnit-Überladung `Assert.Throws<ArgumentException>(paramName, action)` bzw. `Assert.ThrowsAsync<ArgumentException>(paramName, ...)` ist für die Standardmigration **nicht** zulässig, weil sie den exakten Ausnahmetyp verlangt, während FluentAssertions auch abgeleitete Typen akzeptiert. Für `ThrowsAny`/`ThrowsAnyAsync` existiert in xUnit 4.0.3 keine `paramName`-Überladung; die zweiteilige Prüfung ist daher die korrekte Form. Betroffen sind `FinanceManager.Tests/Domain/SecurityRegionSectorTests.cs:43` und `:71`. |
|| `.Where(ex => ...)` | Ausnahme aus `Assert.ThrowsAnyAsync` speichern und dieselbe Eigenschaft/dasselbe Prädikat anschließend mit xUnit prüfen. |
|| `.Which.*` an Ausnahmen | Durch direkte Eigenschaftszugriffe auf die von xUnit zurückgegebene Ausnahme ersetzen. |
|| `.Which.*`/`Subject` an Typ- oder Single-Assertions | Durch den typisierten Rückgabewert von `Assert.IsType<T>`/`Assert.IsAssignableFrom<T>`/`Assert.Single` ersetzen. |
|| verschachtelte `ContainSingle().Subject`-Navigationen | Schrittweise in benannte lokale Variablen überführen, z. B. erst Kategorie, dann Purpose. Dadurch bleibt die Navigation lesbar und die xUnit-Rückgabesemantik eindeutig. |
|| benannte und positionsgebundene `because` | Keine Löschung. Benannte `because:` werden in `userMessage`/Kontext übernommen. Positionsgebundene String-Begründungen werden nur dann automatisch erkannt, wenn die API-Signatur eindeutig ist; Stringliterale in varargs-/Collection-Erwartungswerten bleiben unangetastet. Unklare Fälle gehen in die manuelle Restliste. |
|| verkettete `.And` | In aufeinanderfolgende xUnit-Assertions zerlegen; die vier `NotBeEmpty().And.OnlyContain`, zwei `NotBeNull().And.BeEmpty` und eine `NotBeNull().And.BeGreaterThan`-Stelle werden manuell kontrolliert. |

Beteiligte Klassen/Komponenten: `TestAssert`, alle in `inventory/special-cases.md` gelisteten Testklassen, `ListPageGateway`, `InitializationVisibilityProbe`, `SessionExpiryProbe`.

### 5. Bereinigung und Abhängigkeitsentfernung

1. Nach dem Erreichen von null `.Should()`-Treffern werden alle lokalen `using FluentAssertions;`-Zeilen und `global using FluentAssertions;` in `FinanceManager.Tests.E2E/GlobalUsings.cs` entfernt.
2. Die drei `PackageReference`-Einträge auf `FluentAssertions` werden aus den Testprojekten entfernt.
3. `dotnet restore` wird ausgeführt; `project.assets.json` der drei Testprojekte darf kein `FluentAssertions`-Ziel mehr enthalten.
4. Ein Repository-Scan prüft `FluentAssertions`, `.Should()`, `using FluentAssertions` und Paketreferenzen. Der Scan ist **verbindlich auf Code- und Projektdateien begrenzt** (`*.cs`, `*.razor`, `*.csproj` sowie `project.assets.json` der drei Testprojekte); Markdown- und Lifecycle-Dokumente (`*.md`, `Docs/`) werden von der fachlichen Restnutzungsprüfung ausdrücklich ausgenommen, weil die Aufgaben- und Plandokumentation zwingend weiterhin `FluentAssertions`/`.Should()` als beschreibende Begriffe enthält und solche Treffer keine API-Nutzung darstellen. Der bekannte verbleibende Textfund `Legal.razor` wird entsprechend der Entscheidung zu Scope-Ausschluss 5 behandelt.
5. Es wird geprüft, dass keine neue externe Assertion-Bibliothek in irgendeiner Projektdatei hinzugekommen ist.

Beteiligte Klassen/Komponenten: drei Test-`.csproj`, `GlobalUsings.cs`, temporärer Scan, `project.assets.json`.

### 6. Gestufte Verifikation

1. **Build-Gate nach jeder Migrationswelle:** Restore ist nicht jedes Mal nötig, aber alle drei Testprojekte werden mit `--no-restore` gebaut. Erst nach Paketentfernung ist ein erneutes Restore Pflicht.
2. **Schnelle fachliche Rückmeldung:** Nach den Unit-Wellen wird `FinanceManager.Tests` vollständig ausgeführt. Die Suite dauerte in der Baseline etwa 51 Sekunden und ist damit als wiederholtes schnelles Gate geeignet.
3. **Integrationsgate:** Nach Abschluss der Integrationstestmigration läuft `FinanceManager.Tests.Integration` vollständig. Die Baseline dauerte etwa 8 Minuten; dieser Lauf ist wegen der vielen API-/Datenbank-Pfade Pflicht und wird nicht durch Stichproben ersetzt.
4. **E2E-Vorlauf:** Vor dem Vollauf werden gezielt die E2E-Bereiche mit Sonderfällen ausgeführt: Import/Sparkasse/CollectionAccount, ProfileSettingsLanguage, Navigation/LoadingBar und Layout/PathBase, StatementDrafts/SessionExpiry sowie die drei assertionsausführenden Helper. Die konkrete Filterliste wird zum Implementierungszeitpunkt aus den geänderten Dateien abgeleitet.
5. **E2E-Vollverifikation:** Die vollständige E2E-Suite wird einmal mit denselben Umgebungsvariablen wie die Baseline (`PLAYWRIGHT_TRACE=1`, `PLAYWRIGHT_ARTIFACTS=1`) ausgeführt. Erwartete Laufzeit grob 27 Minuten. Sie ist erforderlich, weil die Inventory-Baseline zeigt, dass sie in der Umgebung grundsätzlich ausführbar ist.
6. **Flakiness- und Zeitstrategie:** Keine blinden Wiederholungen der Gesamtsuite. Neue Einzelfehler werden zuerst analysiert; nur ein einzelner, nicht reproduzierbarer Timeout darf einmal gezielt als Einzeltest wiederholt werden. Assertions werden nicht abgeschwächt, um Flakiness zu verdecken. Während langer Läufe wird der Zwischenstand transparent dokumentiert.
7. **Umgang mit den zwei preexisting E2E-Fehlern:** `BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow` und `AuthenticatedUser_ChangesPassword_ViaUi` werden nicht im Rahmen dieser Migration gefixt. Sie gelten nur dann als unverändert preexisting, wenn dieselben Test-IDs am selben fachlichen Beobachtungspunkt scheitern: weiterhin horizontales Overflow in `AssertNoTableHorizontalOverflowAsync` bzw. Playwright-Timeout beim Warten auf den ersten `button.setup-section-toggle`. Da die Fehlermeldung durch xUnit textlich anders aussehen kann, wird nicht der wörtliche FluentAssertions-Text verglichen, sondern Test-ID, Ursprung und beobachtete Bedingung.
8. **Vergleichsmaßstab:** Unit bleibt bei 3.156 ausgeführten und bestandenen Tests, Integration bei 203/203, E2E bei 273 ausgeführten Tests. Testanzahl darf sich nicht ändern. Bei E2E sind 273/273 ideal; 271/273 ist nur akzeptabel, wenn es exakt die beiden dokumentierten preexisting Fehler sind. Jeder andere Fehler ist migrations- oder produktionsbedingt zu klären.

## Neue Klassen

|| Klasse | Typ | Zweck |
||--------|-----|-------|
|| `FinanceManager.Tests.TestHelpers.TestAssert` | `public static` Hilfsklasse im Testprojekt | Kapselt ausschließlich xUnit-Lücken: `WithContext` für Fehlerkontext, generische relationale Vergleiche, `EqualWithinTolerance`, `DoesNotThrow`/`DoesNotThrowAsync`, `ContainsWildcardMatch` für die Fluent-Wildcard-Semantik von `ContainMatch`, `EquivalentInOrder`, `ContainsInOrder`, `DoesNotStartWith` für die ordinal vergleichende Negation von `NotStartWith` mit erhaltenem Nullverhalten und Kontext. Intern werden xUnit-`Assert`-APIs bzw. xUnit-kompatible Failure-Signale verwendet; keine externe Assertion-Bibliothek. |

Das temporäre Roslyn-Codemod-Projekt ist kein dauerhaftes Repo-Artefakt und wird deshalb nicht als neue Projekt-Klasse des endgültigen Stands geführt.

## Änderungen an bestehenden Klassen

### Testdateien der drei Testprojekte (gruppierte Massenänderung)

- **Betroffene Dateien:** alle 186 im Inventory mit `.Should()` gelisteten C#-Dateien; die normative Einzelliste ist `inventory/should-usage-index.md` und wird zu Beginn erneut erzeugt/geprüft.
- **Geänderte Methoden:** keine Methodensignaturen oder fachlichen Abläufe; innerhalb vorhandener Testmethoden werden nur Assertions ersetzt und bei `.Subject`/`.Which` Rückgabewerte in lokale Variablen überführt.
- **Neue Methoden:** keine fachlichen Testmethoden und keine neuen Testfälle.
- **Besondere Anpassungen:** lokale `using FluentAssertions;`-Zeilen entfallen; bei Bedarf bleibt/entsteht nur der Using-Bezug zu `FinanceManager.Tests.TestHelpers` global.

### `FinanceManager.Tests/TestHelpers` (bestehender Helper-Bereich)

- **Neue Elemente:** `TestAssert` als einzige neue assertionsbezogene Hilfsklasse.
- **Geänderte vorhandene Hilfen:** keine der vorhandenen Unit-Test-Hilfen (`CapturingLogger`, `CultureTestHelper`, `TestEntityHelper` usw.) ändert ihr Verhalten.

### `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs`

- **Geänderte Methoden:** `AssertNoHorizontalOverflowAsync` und `AssertNoTableHorizontalOverflowAsync` ersetzen die Fluent-Bool-Assertions durch `Assert.False(hasOverflow, diagnostics)` bzw. eine gleichwertige Kontextform.
- **Zweck:** Diagnosetexte bleiben im Fehlerfall sichtbar; der preexisting Overflow-Fehler bleibt an derselben Beobachtungsstelle erkennbar.

### `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs`

- **Geänderte Methoden:** `AssertVisibleAsync` ersetzt die String-Fluent-Assertion durch `Assert.Equal` mit erhaltenem Fehlerkontext.

### `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs`

- **Geänderte Methoden:** `ExpectApiAsync` und die Statusprüfung ersetzen Fluent-`Be` durch `Assert.Equal` mit erhaltenem Kontext.

### `FinanceManager.Tests/GlobalUsings.cs`, `FinanceManager.Tests.Integration/GlobalUsings.cs`, `FinanceManager.Tests.E2E/GlobalUsings.cs` bzw. Projekt-Using-Einträge

- **Neue Using-Einträge:** globaler Bezug zu `FinanceManager.Tests.TestHelpers`, sofern nicht projektweit per `<Using Include>` gelöst.
- **Entfernte Using-Einträge:** `global using FluentAssertions;` in E2E; keine FluentAssertions-Globalusings in Unit/Integration vorhanden.

### Drei Testprojektdateien

- **`FinanceManager.Tests/FinanceManager.Tests.csproj`:** Entfernen der `PackageReference` `FluentAssertions` `8.11.0`; optionaler projektweiter Using-Eintrag für `FinanceManager.Tests.TestHelpers`.
- **`FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj`:** Entfernen derselben Paketreferenz; optionaler projektweiter Using-Eintrag.
- **`FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj`:** Entfernen derselben Paketreferenz; optionaler projektweiter Using-Eintrag.

### `FinanceManager.Web/Components/Pages/Legal.razor`

- **Geplante Änderung:** keine. Die Zeile ist kein Code-Use von FluentAssertions und bleibt wegen des ausdrücklichen Produktivcode-Ausschlusses unverändert. Der veraltete Bibliotheksverweis wird im PR als bekannter Nicht-Code-Treffer erklärt.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Es gibt keine fachlichen Eingaben. Für die Migration selbst gelten folgende technische Guardrails:

|| Feld / Objekt | Regel | Fehlerfall |
||---------------|-------|------------|
|| Codemod-Transformationskandidat | Nur whitelistbare einfache Syntaxformen automatisch ersetzen. | Unbekannte/mehrdeutige Form bleibt unverändert und wird als manueller Restposten gezählt. |
|| Argumentreihenfolge | Fluent-Subjekt ist `actual`; xUnit-Reihenfolge folgt ausschließlich der verbindlichen Matrix. | Abweichung ist ein Codemod-Fehler; die betroffene Welle wird korrigiert oder verworfen. |
|| Begründungsparameter | Benannte und eindeutige positionsgebundene Begründungen müssen im Ziel erkennbar erhalten bleiben. | Verlust oder versehentliche Interpretation eines erwarteten Stringwerts als Begründung ist ein Review-Fehler. |
|| Testfallanzahl | Unit/Integration/E2E müssen dieselben Testfallzahlen wie die Baseline ausführen. | Geänderte Anzahl bedeutet unbeabsichtigtes Hinzufügen/Entfernen oder Discovery-Bruch. |
|| Paketscan | Keine `FluentAssertions`-Referenz in Testprojekten und kein Assemblyziel in `project.assets.json`. | Restore/Scan schlägt fehl bzw. PR ist nicht abnahmefähig. |
|| Assertionsstärke | Keine Ersetzung durch schwächere Aussagen wie pauschale `Assert.True(true)`-Muster oder entfernte Nebenbedingungen. | Jede Abschwächung muss als Fehler korrigiert werden; begründete semantische Unterschiede sind nicht zulässig, außer sie sind im PR explizit als Stärkung dokumentiert. |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- **Reviewumfang:** 186 Dateien und ca. 3.654 Ausgangspunkte erzeugen einen großen Diff. Risiko wird durch thematische Commits, Codemod-Manifest, hohe Automatisierungsquote und eine kleine manuelle Sonderfallliste reduziert, nicht durch Aufteilung in viele langlaufende PRs.
- **Semantische Drift bei `Assert.Equal` für Collections/DTOs:** `Be` und `BeEquivalentTo` sind nicht austauschbar, und xUnit-`Assert.Equal` vergleicht enumerable Subjekte sequenziell, während FluentAssertions-`Be` dort `Object.Equals` verwendet. Die Matrix trennt Wertgleichheit, sequenzielle Gleichheit und strukturelle Äquivalenz strikt und schließt collection-typisierte `Be`-Subjekte über die typbasierte Codemod-Prüfung (Roslyn-Semantic-Model) von der mechanischen Übersetzung aus.
- **Kulturabhängige String-Vergleiche:** FluentAssertions 8.11.0 vergleicht bei `Contain`/`NotContain`/`StartWith`/`EndWith`/`NotStartWith` ordinal-zeichengenau, die parameterlosen xUnit-4.0.3-Standardüberladungen dagegen `StringComparison.CurrentCulture`. Ohne die verbindlichen `StringComparison.Ordinal`-Überladungen bzw. `TestAssert.DoesNotStartWith` könnten deutsche Umlaut-/ß-/Akzentformen die bisherige Testaussage stillschweigend verändern.
- **xUnit-`Assert.Equivalent` ist reihenfolgeunempfindlich:** Für den einzigen `WithStrictOrdering()`-Fall ist xUnit allein nicht ausreichend; dafür ist `TestAssert.EquivalentInOrder` vorgesehen.
- **Fehlende relationale xUnit-Assertions:** 91 Vorkommen von `BeGreaterThan*`/`BeLessThan*` plus Datum/Vorzeichen/Count-Varianten dürfen nicht in schwer lesbare boolesche Restevergleiche ohne Werteausgabe verwässern; `TestAssert` bildet sie ab.
- **decimal-Toleranzen:** xUnit-decimal-`Assert.Equal` mit `precision` rundet und ist nicht identisch zu `BeApproximately`; falsche mechanische Übersetzung würde Finanztests semantisch verändern.
- **Wildcard-Semantik:** `ContainMatch` und wildcardbasierte `.WithMessage`-Muster sind keine regulären Ausdrücke und keine einfachen xUnit-Standardvergleiche. `*`/`?` müssen case-sensitiv und zeichengenau erhalten bleiben; eine ungeprüfte Ersetzung durch kulturabhängige `Contains`-Standardüberladungen oder Regex-Matching würde die Testaussage verändern.
- **Ausnahmebehauptungen:** FluentAssertions-`Throw<T>`/`ThrowAsync<T>` akzeptiert abgeleitete Ausnahmetypen, xUnit-`Assert.Throws<T>`/`Assert.ThrowsAsync<T>` nicht. Die verbindliche Standardübersetzung ist deshalb `ThrowsAny`/`ThrowsAnyAsync`; die exakttypigen xUnit-`paramName`-Überladungen dürfen die zweiteilige `ThrowsAny` + `ParamName`-Prüfung nicht ersetzen. Zusätzlich verwendet `.WithMessage` Wildcards, und `.Which`/`.Where` prüfen Zusatzinformationen. Eine reine Typprüfung oder unbeabsichtigte Exakttypverschärfung ist verboten.
- **Fehlerdiagnosen:** xUnit unterstützt keinen allgemeinen Nachrichtenparameter. Ohne `WithContext` gingen wichtige Layout-/Importdiagnosen verloren.
- **Kompilierbarkeit durch generische Hilfsmethoden:** Generische relationale Vergleiche können bei nullable oder nicht vergleichbaren Ausdrücken Buildfehler auslösen. Diese Fälle werden manuell typisiert, ohne die Vergleichsregel zu ändern.
- **E2E-Laufzeit und Flakiness:** Ein Vollauf kostet ca. 27 Minuten und hatte bereits vor der Migration zwei Fehler. Die Verifikation vergleicht daher mit der Baseline und dokumentiert preexisting Fehler, statt sie als Migrationserfolg oder -fehler falsch einzuordnen.
- **Öffentliche Test-Hilfsklasse:** `public` ist wegen der bestehenden Projektverweise und fehlendem `InternalsVisibleTo` nötig. Das Risiko einer versehentlichen Produktivnutzung ist gering, weil `FinanceManager.Tests` selbst kein Produktivprojekt ist und keine Produktivprojekte darauf verweisen.
- **Rechtliches-Textfund:** `Legal.razor` nennt FluentAssertions weiterhin. Das ist keine Abhängigkeit, kann aber bei einer reinen Textsuche irritieren und muss im PR erklärt werden.

### Querschnittsliste

|| Fundstelle | Entscheidung | Begründung |
||------------|-------------|------------|
|| Alle 186 C#-Dateien mit `.Should()` aus `inventory/should-usage-index.md` | Migriert | Diese Dateien bilden den eigentlichen projektweiten Querschnitt; die Einzelliste wird zu Beginn erneut maschinell verifiziert und vollständig abgearbeitet. |
|| Alle 91 lokalen `using FluentAssertions;` in `FinanceManager.Tests` | Migriert / entfernt | Lokale Usings entfallen nach vollständiger Übersetzung. |
|| Alle 38 lokalen `using FluentAssertions;` in `FinanceManager.Tests.Integration` | Migriert / entfernt | Lokale Usings entfallen nach vollständiger Übersetzung. |
|| `FinanceManager.Tests.E2E/GlobalUsings.cs:2` (`global using FluentAssertions;`) | Migriert / entfernt | Das einzige globale FluentAssertions-Using wird entfernt; E2E-Dateien benötigen anschließend keine lokalen Fluent-Usings. |
|| `FinanceManager.Tests/FinanceManager.Tests.csproj:42` | Migriert / Paketreferenz entfernt | Direkte Abhängigkeit auf `FluentAssertions` `8.11.0` muss entfallen. |
|| `FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj:22` | Migriert / Paketreferenz entfernt | Direkte Abhängigkeit auf `FluentAssertions` `8.11.0` muss entfallen. |
|| `FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj:14` | Migriert / Paketreferenz entfernt | Direkte Abhängigkeit auf `FluentAssertions` `8.11.0` muss entfallen. |
|| `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs:164` und `:212` | Migriert | Assertionsausführende Hilfsmethode liegt im Nutzungsumfang; Diagnosetext wird über xUnit-`userMessage` erhalten. |
|| `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs:39` | Migriert | Assertionsausführende Hilfsmethode liegt im Nutzungsumfang. |
|| `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs:24` und `:52` | Migriert | Assertionsausführende Hilfsmethode liegt im Nutzungsumfang. |
||| `FinanceManager.Web/Components/Pages/Legal.razor:55` | Bewusst unverändert | Kein Assertion- oder Paket-Use; Produktivcode soll laut Anforderung unverändert bleiben. |

## Umsetzungsreihenfolge

1. **Rescan und Migrationsmanifest erzeugen**
   - Voraussetzungen: Inventory-Dateien liegen vor; Repository baut im Ausgangszustand.
   - Beschreibung: Aktuelle `.Should()`-, Using- und Paketdaten erheben, mit der Baseline abgleichen, Codemod-Dry-Run-Klassifikation erzeugen.

2. **Temporären syntaxbewussten Codemod erstellen**
   - Voraussetzungen: Rescan/Manifest aus Schritt 1; keine dauerhafte Solution- oder Produktivabhängigkeit.
   - Beschreibung: Roslyn-/C#-Werkzeug außerhalb der Solution implementieren, Dry-Run und Apply-Modus einbauen, Whitelist-Regeln und Abbruch bei unbekannten Formen umsetzen. Das Werkzeug ist nur Migrationswerkzeug und wird nicht in den endgültigen Test- oder Produktivcode übernommen.

3. **`TestAssert` und globale Helper-Sichtbarkeit anlegen**
   - Voraussetzungen: Schritt 2 abgeschlossen, damit bekannte Lücken und gewünschte Methoden final sind.
   - Beschreibung: `FinanceManager.Tests/TestHelpers/TestAssert.cs` mit XML-Dokumentation erstellen; globale Using-Sichtbarkeit in den drei Testprojekten einrichten; Build des Unit-Testprojekts prüfen.

4. **Mechanische Welle 1: Wert-, Null-, Bool-, Typ- und String-Assertions in allen drei Projekten**
   - Voraussetzungen: Codemod und `TestAssert` vorhanden; Build grün.
   - Beschreibung: `Be`, `NotBe`, `BeNull`, `NotBeNull`, `BeTrue`, `BeFalse`, String-Null-/Whitespace-Varianten, `BeOfType`, `BeAssignableTo`, `BeSameAs`, einfache String-Contains/Starts/Ends automatisiert ersetzen — bei String-`Contain`/`NotContain`/`StartWith`/`EndWith` verbindlich mit den `StringComparison.Ordinal`-Überladungen gemäß Matrix, bei String-/Collection-Mehrdeutigkeit und collection-typisierten `Be`-Subjekten über den statischen Subjekttyp entscheiden; `.BeOfType<T>().Subject`-Rückgaben korrekt behandeln. Danach alle drei Testprojekte bauen.

5. **Mechanische Welle 2: einfache Collection-Assertions**
   - Voraussetzungen: Welle 1 gebaut.
   - Beschreibung: `BeEmpty`, `NotBeEmpty`, `Contain`, `NotContain`, `ContainKey`, `ContainSingle` inklusive Rückgabewert/`.Subject`, `HaveCount`, `Equal`-Sequenzen und `OnlyHaveUniqueItems` übersetzen. Die fünf Subset-`Contain(new[])`-Fälle und die fünf `ContainMatch`-Fälle separat kontrollieren; `ContainMatch` wird ausschließlich auf `TestAssert.ContainsWildcardMatch` abgebildet. Danach Build und vollständiger Unit-Testlauf.

6. **Halbautomatische Welle 3: relationale, Bereichs- und Toleranzvergleiche**
   - Voraussetzungen: `TestAssert` kompiliert und global sichtbar; Welle 2 grün.
   - Beschreibung: `BeGreaterThan*`, `BeLessThan*`, `BeAfter`, `BeBefore`, `BePositive`, `BeNegative`, `BeInRange`, `HaveCountGreaterThanOrEqualTo` und `BeApproximately` nach Matrix übersetzen; decimal-Fälle manuell gegen Toleranzsemantik prüfen. Danach Build und Unit-Tests.

7. **Sonderfallwelle 4: Collections mit Vollständigkeits- und Reihenfolgesemantik**
   - Voraussetzungen: Welle 3 grün; `TestAssert.EquivalentInOrder` und `ContainsInOrder` vorhanden.
   - Beschreibung: `OnlyContain` inklusive `.And.OnlyContain`, `AllSatisfy`, `ContainInOrder`, `BeInAscendingOrder`, `BeInDescendingOrder`, geordnete `Equal`-Restfälle und die 26 `BeEquivalentTo`-Fälle manuell/halbautomatisch übersetzen. Danach Build, Unit- und Integrationstests.

8. **Sonderfallwelle 5: Ausnahmen und Fluent-Ketten**
   - Voraussetzungen: Wellen 1–4 grün.
   - Beschreibung: `Throw`/`ThrowAsync` auf `ThrowsAny`/`ThrowsAnyAsync`, `NotThrow`, `NotThrowAsync`, `.WithMessage`, `.WithParameterName` zweiteilig über `ParamName`, `.Where`, `.Which`, `.And` und verschachtelte `ContainSingle().Subject`-Navigationen übersetzen. Rückgabewerte in benannte lokale Variablen überführen. Danach Build, Unit- und Integrationstests.

9. **E2E-Hilfen und verbleibende E2E-Assertions migrieren**
    - Voraussetzungen: Unit- und Integrationssonderfälle abgeschlossen; `TestAssert` aus E2E sichtbar.
    - Beschreibung: `ListPageGateway`, `InitializationVisibilityProbe`, `SessionExpiryProbe` sowie alle verbleibenden E2E-Testdateien migrieren; besonderes Augenmerk auf Layouttoleranzen, Sprachtests, Import-`OnlyContain` und Session-Zeitvergleiche. Danach E2E-Projekt bauen und gezielte E2E-Vorlaufgruppe ausführen.

10. **Usings und Paketreferenzen entfernen**
    - Voraussetzungen: Scan zeigt null `.Should()` und null FluentAssertions-API-Verwendungen in C#-Dateien.
    - Beschreibung: Alle lokalen Fluent-Usings und das E2E-Globalusing entfernen; drei Paketreferenzen löschen; `dotnet restore`; Build aller drei Testprojekte.

11. **Repo-Scan und Abhängigkeitsnachweis**
    - Voraussetzungen: Schritt 10 abgeschlossen.
    - Beschreibung: Nach `.Should()`, `using FluentAssertions`, vollqualifizierten `FluentAssertions`-Namen und Paketreferenzen suchen — verbindlich begrenzt auf Code- und Projektdateien (`*.cs`, `*.razor`, `*.csproj`); Markdown-/Lifecycle-Dokumente (`*.md`, `Docs/`) gelten nicht als fachliche Restnutzung und werden aus dem Scan ausgenommen. `project.assets.json` der drei Testprojekte auf `FluentAssertions` prüfen; sicherstellen, dass keine Ersatz-Assertion-Bibliothek hinzukam.

12. **Vollverifikation Unit und Integration**
    - Voraussetzungen: Restore/Build grün, Scan sauber.
    - Beschreibung: Unit- und Integrationstests mit den projektüblichen Kommandos vollständig ausführen; Testanzahl und Ergebnisse gegen Baseline vergleichen.

13. **E2E-Vollverifikation und Baseline-Abgleich**
    - Voraussetzungen: E2E-Vorlauf erfolgreich bzw. nur verstandene preexisting Fehler; Unit/Integration grün.
    - Beschreibung: Vollständige E2E-Suite ausführen; Ergebnis mit 271/273-Baseline vergleichen, neue Fehler analysieren, gezielte Einzelwiederholung nur bei eindeutigem Timeout-Flake. Ergebnis und Einschränkungen dokumentieren.

14. **PR-Dokumentation und finale Review-Daten**
    - Voraussetzungen: Schritte 11–13 abgeschlossen.
    - Beschreibung: PR-Beschreibung mit Migrationsstatistik, Helper-Begründung, nicht-trivialen Übersetzungen, Behandlung der preexisting E2E-Fehler und etwaiger `Legal.razor`-Entscheidung erstellen.

## Tests

### Neue Tests

|| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
||--------------------|------------|-------------------------------------|
|| `TestAssert` | keine neue Testklasse | Stellt nur fehlende Assertion-Infrastruktur bereit. Es werden bewusst keine zusätzlichen Testfälle hinzugefügt, weil die Anforderung die Anzahl/Abdeckung der Tests nicht erweitern soll. Die Korrektheit wird durch Compile-Time-Nutzung und die unveränderten bestehenden Tests nachgewiesen. |

### Betroffene bestehende Tests

|| Test / Testklasse | Grund der Anpassung |
||-------------------|---------------------|
|| Alle 186 in `inventory/should-usage-index.md` gelisteten Testdateien | Ausschließlich Assertions-Migration; keine fachliche Teständerung. |
|| `FinanceManager.Tests.E2E/Helpers/ListPageGateway.cs` | Enthält assertionsausführende Fluent-Nutzung. |
|| `FinanceManager.Tests.E2E/Helpers/InitializationVisibilityProbe.cs` | Enthält assertionsausführende Fluent-Nutzung. |
|| `FinanceManager.Tests.E2E/Helpers/SessionExpiryProbe.cs` | Enthält assertionsausführende Fluent-Nutzung. |

### E2E-Tests (primärer Funktionsnachweis)

|| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
||-----------|----------|------------------------|-------------------------------|-------------------|
|| Pflicht | Bestehende E2E-Suite läuft nach der Migration ohne neue migrationsbedingte Fehler | gesamte `FinanceManager.Tests.E2E`-Suite | Migrierte E2E-Assertions verhalten sich fachlich unverändert; preexisting Fehler bleiben korrekt eingeordnet | Es wird kein neuer Benutzerfluss geschaffen, aber die vorhandenen Browserflows sind der End-to-end-Nachweis dafür, dass die migrierten E2E-Assertions weiterhin echte Anwendungszustände prüfen. |
|| Pflicht | Gezielter Vorlauf der assertionskritischen E2E-Bereiche | Import-/Sparkasse-/CollectionAccount-, ProfileSettingsLanguage-, Navigation/LoadingBar-, Layout/PathBase-, StatementDrafts-/SessionExpiry-Tests | Sonderfälle `OnlyContain`, Toleranzen, Zeitvergleiche, Kontextdiagnosen und Helper sind korrekt übersetzt | Diese Bereiche enthalten die komplexesten E2E-Assertions und geben vor dem 27-minütigen Vollauf eine frühe, fokussierte Fehlerrückmeldung. |

Welche bestehenden E2E-Tests müssen angepasst werden?

|| Test / Testklasse | Grund der Anpassung |
||-------------------|---------------------|
|| Alle 57 E2E-Dateien mit `.Should()` aus `inventory/usage.md` | FluentAssertions-Nutzung wird durch xUnit/`TestAssert` ersetzt. |
|| `BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow` | Nur Assertions-Migration; der preexisting fachliche Fehler wird nicht gefixt. |
|| `AuthenticatedUser_ChangesPassword_ViaUi` | Nur Assertions-Migration; der preexisting Timeout wird nicht gefixt. |

Keine neuen UI- oder Persistenzszenarien werden erfunden: Die Anforderung berührt keinen Benutzerfluss, keine Produktivlogik und keine Datenhaltung. Deshalb sind keine neuen E2E-Testfälle erforderlich; die bestehende E2E-Suite ist ausschließlich Verifikationsinstrument der Infrastrukturmigration.

## Akzeptanzszenarien

|| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|||---|----------|----------|------------------|----------|-------------------|----------|
|| 1 | Happy Path: Vollständig migriertes Repository baut ohne FluentAssertions | Entwickler/CI führt Restore und Build der drei Testprojekte aus | Alle drei Testprojekte sind migriert; Paketreferenzen entfernt; `TestAssert` vorhanden | `dotnet restore`; anschließend Build von `FinanceManager.Tests`, `FinanceManager.Tests.Integration`, `FinanceManager.Tests.E2E` | Restore und Builds enden ohne `FluentAssertions`-Wiederherstellung und ohne die bisherige Xceed-/Fluent-Assertions-Lizenzwarnung; kein Buildfehler durch verbliebene `.Should()`-Aufrufe | Buildlogs; Scan von `project.assets.json` ohne `FluentAssertions` |
|| 2 | Repository-Scan findet keine FluentAssertions-Nutzung | Manueller oder CI-gestützter Repository-Scan | Migration und Bereinigung abgeschlossen | Suche nach `PackageReference Include="FluentAssertions"`, `using FluentAssertions`, vollqualifiziertem `FluentAssertions.` und `.Should()`, begrenzt auf Code- und Projektdateien (`*.cs`, `*.razor`, `*.csproj`, `project.assets.json`); Markdown-/Lifecycle-Dokumente sind ausdrücklich ausgenommen | Keine Treffer in den drei Testprojekten und keine neue externe Assertion-Bibliothek; höchstens der separat entschiedene dokumentarische `Legal.razor`-Textfund bleibt und ist im PR erklärt | Scan-Ausgabe und PR-Beschreibung |
|| 3 | Unit-Tests beweisen unveränderte Testaussage | Entwickler/CI startet `FinanceManager.Tests` | Migrierter Unit-Testbestand; keine neuen oder entfernten Tests | Vollständiger Unit-Lauf mit projektüblichem Kommando | 3.156 Tests werden ausgeführt und bestehen; 0 fehlgeschlagen, 0 übersprungen; keine Lizenzwarnung mehr in der Konsole | Testergebnis/TRX, Konsolenlog |
|| 4 | Integrationstests beweisen unveränderte API-/Datenbankaussagen | Entwickler/CI startet `FinanceManager.Tests.Integration` | Migrierter Integrationstestbestand | Vollständiger Integrationslauf | 203 Tests werden ausgeführt und bestehen; 0 fehlgeschlagen, 0 übersprungen | Testergebnis/TRX, Konsolenlog |
|| 5 | E2E-Suite bleibt gegenüber der Baseline korrekt eingeordnet | Entwickler/CI startet vollständige E2E-Suite mit Trace-/Artefakt-Optionen | Migrierter E2E-Bestand; bekannte Baseline 271/273 mit zwei preexisting Fehlern; während des bis zu ca. 27-minütigen Laufs ist der Zustand „Suite läuft“ und erfordert keine Nutzerinteraktion | E2E-Vorlauf kritischer Bereiche, danach Vollauf; der Übergang in die Auswertung erfolgt durch das Ende des Testprozesses; bei einem einzelnen Timeout-Flake wird nur der betroffene Einzeltest einmal gezielt erneut gestartet, danach Vergleich mit Baseline | 273 Tests werden ausgeführt. Entweder alle bestehen oder nur die zwei dokumentierten preexisting Fehler scheitern am selben fachlichen Beobachtungspunkt; kein neuer Fehler gilt als akzeptabel. Der Wiederaufnahmeweg und das Endresultat sind im PR benannt. | E2E-TRX/Konsole, Vergleichsnotiz im PR |
|| 6 | Semantische Sonderfälle sind nachvollziehbar übersetzt | Reviewer prüft PR-Dokumentation und Diff der Sonderfallwellen | Alle Sonderfälle aus `inventory/special-cases.md` wurden bearbeitet | Review der `BeEquivalentTo`-Entscheidungen, `OnlyContain`/`ContainMatch`/`HaveCount`/Toleranzen, `ThrowsAny`-Ausnahmeketten inklusive `ParamName`, `because`-Kontexte und `.And`-Zerlegungen | Keine stille Abschwächung; `because`/Diagnosetexte sind weiterhin im Fehlerfall verfügbar; nicht-triviale Übersetzungen sind im PR benannt | PR-Beschreibung, Diff der Sonderfallcommits, erfolgreiche Tests |
|| 7 | Verbleibender Fluent-Rest wird durch Gates sichtbar statt still übersehen | Codemod/Scan/Build läuft bei versehentlich unvollständiger Migration | Mindestens eine `.Should()`- oder Using-Stelle wäre noch vorhanden | Paketentfernung, Restore und Scan/Build | Der Scan zeigt den Restfund bzw. der Build bricht mit fehlender FluentAssertions-Referenz; der PR kann in diesem Zustand nicht als grün gelten | Negativnachweis durch Scan-Gate und Pflicht-Build; im finalen Stand null Restfunde |


## Offene Punkte

Keine.

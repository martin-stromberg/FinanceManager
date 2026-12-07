# Tasks: FluentAssertions vollständig durch xUnit-Bordmittel ersetzen

|| # | Bereich | Aufgabe | Status | Testnachweis |
||---|---------|---------|--------|--------------|
|| 1 | Migrationsvorbereitung | Aktuellen Rescan von Paketreferenzen, Fluent-Usings und `.Should()`-Aufrufen durchführen und mit dem Inventory abgleichen | Erledigt | — |
|| 2 | Migrationsvorbereitung | Nicht committetes Migrationsmanifest mit Klassifikation `automatisierbar`/`halbautomatisch`/`manuell` erzeugen | Erledigt | — |
|| 3 | Migrationswerkzeug | Temporären Roslyn-/C#-Codemod außerhalb der Solution mit Dry-Run-Modus erstellen | Erledigt | — |
|| 4 | Migrationswerkzeug | Apply-Modus des Codemods auf whitelistbare einfache Assertion-Knoten begrenzen und unbekannte Formen unverändert melden; statischen Subjekttyp über das Roslyn-Semantic-Model auflösen, um String- von Collection-`Contain` zu unterscheiden und collection-typisierte `Be`-Subjekte von der mechanischen Übersetzung auszuschließen | Erledigt | — |
|| 5 | Testinfrastruktur | `FinanceManager.Tests/TestHelpers/TestAssert.cs` als vollständig XML-dokumentierte öffentliche statische Hilfsklasse anlegen | Erledigt | — |
|| 6 | Testinfrastruktur | `TestAssert.WithContext` für erhaltene Fehlerkontexte implementieren | Erledigt | — |
|| 7 | Testinfrastruktur | Generische relationale Methoden `GreaterThan`, `GreaterThanOrEqualTo`, `LessThan` und `LessThanOrEqualTo` in `TestAssert` implementieren | Erledigt | — |
|| 8 | Testinfrastruktur | `EqualWithinTolerance` für `decimal` und benötigte Gleitkommatypen in `TestAssert` implementieren | Erledigt | — |
|| 9 | Testinfrastruktur | `DoesNotThrow` und `DoesNotThrowAsync` inklusive rückgabewerterhaltender Async-Variante in `TestAssert` implementieren | Erledigt | — |
|| 10 | Testinfrastruktur | `EquivalentInOrder` in `TestAssert` implementieren | Erledigt | — |
|| 11 | Testinfrastruktur | `ContainsInOrder` in `TestAssert` implementieren | Erledigt | — |
|| 12 | Testinfrastruktur | `ContainsWildcardMatch` in `TestAssert` implementieren; die Methode bildet die FluentAssertions-Wildcard-Semantik von `ContainMatch` (`*`, `?`, vollständiger Stringvergleich, case-sensitiv, keine Regex-Literalsonderbedeutung) nach | Erledigt | — |
|| 13 | Testinfrastruktur | `TestAssert.DoesNotStartWith` implementieren; die Methode negiert `actual.StartsWith(expectedStart, StringComparison.Ordinal)`, erhält das FluentAssertions-Nullverhalten (`null`-Subjekt als Assertionsfehler statt `NullReferenceException`) und übernimmt den Begründungskontext | Erledigt | — |
|| 14 | Testinfrastruktur | Globalen Using-Bezug zu `FinanceManager.Tests.TestHelpers` in `FinanceManager.Tests` einrichten | Erledigt | — |
|| 15 | Testinfrastruktur | Globalen Using-Bezug zu `FinanceManager.Tests.TestHelpers` in `FinanceManager.Tests.Integration` einrichten | Erledigt | — |
|| 16 | Testinfrastruktur | Globalen Using-Bezug zu `FinanceManager.Tests.TestHelpers` in `FinanceManager.Tests.E2E` einrichten | Erledigt | — |
|| 17 | Migration Werte/Strings | Wert-, Null-, Bool-, Typ-, Referenz- und einfache String-Assertions in allen drei Testprojekten nach der Planmatrix ersetzen; String-`Contain`/`NotContain`/`StartWith`/`EndWith` verbindlich mit den xUnit-`StringComparison.Ordinal`-Überladungen (nicht die kulturabhängigen Standardüberladungen), String-`NotStartWith` auf `TestAssert.DoesNotStartWith` | Erledigt | — |
|| 18 | Migration Werte/Strings | `.BeOfType<T>().Subject`- und `.BeAssignableTo<T>()`-Rückgaben auf typisierte xUnit-Rückgabewerte umstellen | Erledigt | — |
|| 19 | Migration Collections | Einfache Collection-Assertions (`BeEmpty`, `NotBeEmpty`, `Contain`, `NotContain`, `ContainKey`, `ContainSingle`, `HaveCount`, `Equal`, `OnlyHaveUniqueItems`) ersetzen; den Collection-`NotBeNullOrEmpty`-Fall in `ApiClientPostingsReversalTests.cs:135` verbindlich als `Assert.NotNull(postings)` plus `Assert.NotEmpty(postings)` mit `TestAssert.WithContext`-Begründung umsetzen | Erledigt | — |
|| 20 | Migration Collections | `ContainSingle(...).Subject`-Navigationen in xUnit-`Assert.Single`-Rückgabewerte überführen | Erledigt | — |
|| 21 | Migration Collections | Die fünf Subset-Fälle `Contain(new[] { ... })` einzeln auf elementweise `Assert.Contains`-Prüfungen umstellen | Erledigt | — |
|| 22 | Migration Collections | Die fünf `ContainMatch`-Stellen in `PostingReversalServiceTests` auf `TestAssert.ContainsWildcardMatch` umstellen | Erledigt | — |
|| 23 | Migration Vergleiche | `BeGreaterThan*`, `BeLessThan*`, `BeAfter`, `BeBefore`, `BePositive`, `BeNegative`, `BeInRange` und `HaveCountGreaterThanOrEqualTo` umstellen | Erledigt | — |
|| 24 | Migration Toleranzen | Alle 31 `BeApproximately`-Stellen typabhängig auf xUnit-Toleranz bzw. `TestAssert.EqualWithinTolerance` umstellen | Erledigt | — |
|| 25 | Migration Sonderfälle | Alle 26 `OnlyContain` inklusive `.And.OnlyContain` auf `Assert.All` bzw. zerlegte VorabAssertions umstellen | Erledigt | — |
|| 26 | Migration Sonderfälle | Alle 6 `AllSatisfy`-Stellen auf `Assert.All` mit rekursiv migrierten inneren Assertions umstellen | Erledigt | — |
|| 27 | Migration Sonderfälle | `ContainInOrder`, `BeInAscendingOrder` und `BeInDescendingOrder` gemäß Plan umstellen | Erledigt | — |
|| 28 | Migration Sonderfälle | Alle 26 `BeEquivalentTo`-Stellen einzeln klassifizieren und gemäß Plan auf `Assert.Equivalent`, Stringgleichheit, exakte JSON-Gleichheit oder `EquivalentInOrder` umstellen | Erledigt | — |
|| 29 | Migration Ausnahmen | Alle synchronen `Throw` semantikerhaltend auf `Assert.ThrowsAny<T>` und alle synchronen `NotThrow` umstellen | Erledigt | — |
|| 30 | Migration Ausnahmen | Alle asynchronen `ThrowAsync` semantikerhaltend auf `Assert.ThrowsAnyAsync<T>` und alle asynchronen `NotThrowAsync` umstellen | Erledigt | — |
|| 31 | Migration Ausnahmen | `.WithMessage`, `.Where` und `.Which`-Ausnahmeprüfungen ohne Aussageabschwächung überführen; `.WithParameterName` zweiteilig als `ThrowsAny` plus `ParamName`-Prüfung umsetzen, nicht über die exakttypige xUnit-`paramName`-Überladung | Erledigt | — |
|| 32 | Migration Ketten | Alle `.And`-Ketten in sequenzielle xUnit-Assertions zerlegen und Begründungskontexte erhalten | Erledigt | — |
|| 33 | Migration Kontexte | Alle benannten `because:`-Argumente und eindeutigen positionsgebundenen Begründungen auf `userMessage` oder `TestAssert.WithContext` überführen | Erledigt | — |
|| 34 | Migration E2E | `ListPageGateway.AssertNoHorizontalOverflowAsync` und `AssertNoTableHorizontalOverflowAsync` auf xUnit umstellen | Erledigt | — |
|| 35 | Migration E2E | `InitializationVisibilityProbe.AssertVisibleAsync` auf xUnit umstellen | Erledigt | — |
|| 36 | Migration E2E | `SessionExpiryProbe`-Statusprüfungen auf xUnit umstellen | Erledigt | — |
|| 37 | Migration E2E | Verbleibende E2E-Testdateien einschließlich Import-, Sprach-, Layout-, PathBase- und Session-Sonderfällen migrieren | Erledigt | — |
|| 38 | Bereinigung | Alle lokalen `using FluentAssertions;`-Zeilen in Unit- und Integrationstests entfernen | Erledigt | — |
|| 39 | Bereinigung | `global using FluentAssertions;` aus `FinanceManager.Tests.E2E/GlobalUsings.cs` entfernen | Erledigt | — |
|| 40 | Bereinigung | `PackageReference` `FluentAssertions` aus `FinanceManager.Tests.csproj` entfernen | Erledigt | — |
|| 41 | Bereinigung | `PackageReference` `FluentAssertions` aus `FinanceManager.Tests.Integration.csproj` entfernen | Erledigt | — |
|| 42 | Bereinigung | `PackageReference` `FluentAssertions` aus `FinanceManager.Tests.E2E.csproj` entfernen | Erledigt | — |
|| 43 | Bereinigung | `dotnet restore` ausführen und `project.assets.json` der drei Testprojekte auf verbliebene FluentAssertions-Ziele prüfen | Erledigt | — |
|| 44 | Bereinigung | Repo-Scan auf `.Should()`, `using FluentAssertions`, vollqualifizierte `FluentAssertions`-Namen, Paketreferenzen und neue externe Assertion-Bibliotheken ausführen; Scan verbindlich auf Code-/Projektdateien (`*.cs`, `*.razor`, `*.csproj`, `project.assets.json`) begrenzen, Markdown-/Lifecycle-Dokumente gelten nicht als Restnutzung | Erledigt | — |
|| 45 | Verifikation | Alle drei Testprojekte nach der finalen Bereinigung erfolgreich bauen | Erledigt | — |
|| 46 | Verifikation | Vollständigen Unit-Testlauf ausführen und Ergebnis 3.156/3.156 sowie fehlende Lizenzwarnung nachweisen | Erledigt | — |
|| 47 | Verifikation | Vollständigen Integrationstestlauf ausführen und Ergebnis 203/203 nachweisen | Erledigt | — |
|| 48 | Verifikation | Gezielten E2E-Vorlauf der assertionskritischen Bereiche ausführen | Erledigt | — |
|| 49 | Verifikation | Vollständigen E2E-Lauf ausführen und mit den zwei dokumentierten preexisting Fehlern der Baseline abgleichen | Erledigt | — |
|| 50 | Dokumentation | PR-Beschreibung mit Migrationsstatistik, Hilfsmethodenbegründung, Sonderfallentscheidungen, E2E-Baseline-Abgleich und `Legal.razor`-Entscheidung erstellen | Erledigt | — |

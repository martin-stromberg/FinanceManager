# Verwendete FluentAssertions-APIs und repo-intern erkennbare xUnit-APIs

Die erste Tabelle zählt die jeweils erste Assertion unmittelbar nach `.Should()`. Fortsetzungen wie `.And.*`, `.Which.*` und `.WithMessage(...)` sind separat ausgewiesen, damit die Summen den 3.654 syntaktischen `.Should()`-Aufrufen entsprechen.

## Erste Assertion nach `.Should()`

| API | FinanceManager.Tests | Integration | E2E | Summe |
|---|---:|---:|---:|---:|
| `AllSatisfy` | 5 | 1 | 0 | 6 |
| `Be` | 794 | 400 | 224 | 1418 |
| `BeAfter` | 0 | 2 | 3 | 5 |
| `BeApproximately` | 24 | 0 | 7 | 31 |
| `BeAssignableTo` | 5 | 0 | 0 | 5 |
| `BeBefore` | 0 | 0 | 2 | 2 |
| `BeEmpty` | 55 | 20 | 7 | 82 |
| `BeEquivalentTo` | 15 | 4 | 7 | 26 |
| `BeFalse` | 121 | 31 | 20 | 172 |
| `BeGreaterThan` | 8 | 6 | 20 | 34 |
| `BeGreaterThanOrEqualTo` | 11 | 3 | 15 | 29 |
| `BeInAscendingOrder` | 2 | 1 | 0 | 3 |
| `BeInDescendingOrder` | 2 | 0 | 0 | 2 |
| `BeInRange` | 1 | 0 | 0 | 1 |
| `BeLessThan` | 6 | 0 | 5 | 11 |
| `BeLessThanOrEqualTo` | 0 | 0 | 17 | 17 |
| `BeNegative` | 1 | 0 | 0 | 1 |
| `BeNull` | 103 | 37 | 2 | 142 |
| `BeNullOrEmpty` | 2 | 0 | 0 | 2 |
| `BeNullOrWhiteSpace` | 0 | 0 | 2 | 2 |
| `BeOfType` | 45 | 1 | 0 | 46 |
| `BeOneOf` | 0 | 1 | 5 | 6 |
| `BePositive` | 1 | 0 | 0 | 1 |
| `BeSameAs` | 5 | 0 | 0 | 5 |
| `BeTrue` | 112 | 119 | 40 | 271 |
| `Contain` | 105 | 37 | 99 | 241 |
| `ContainInOrder` | 2 | 0 | 0 | 2 |
| `ContainKey` | 7 | 4 | 0 | 11 |
| `ContainMatch` | 5 | 0 | 0 | 5 |
| `ContainSingle` | 63 | 50 | 12 | 125 |
| `EndWith` | 0 | 1 | 6 | 7 |
| `Equal` | 13 | 3 | 0 | 16 |
| `HaveCount` | 68 | 30 | 7 | 105 |
| `HaveCountGreaterThanOrEqualTo` | 1 | 1 | 0 | 2 |
| `Match` | 0 | 0 | 1 | 1 |
| `MatchRegex` | 0 | 0 | 2 | 2 |
| `NotBe` | 10 | 5 | 5 | 20 |
| `NotBeEmpty` | 7 | 21 | 4 | 32 |
| `NotBeNull` | 154 | 274 | 91 | 519 |
| `NotBeNullOrEmpty` | 9 | 10 | 1 | 20 |
| `NotBeNullOrWhiteSpace` | 2 | 5 | 14 | 21 |
| `NotBeSameAs` | 1 | 0 | 0 | 1 |
| `NotContain` | 46 | 5 | 35 | 86 |
| `NotStartWith` | 0 | 0 | 1 | 1 |
| `NotThrow` | 1 | 0 | 0 | 1 |
| `NotThrowAsync` | 4 | 0 | 0 | 4 |
| `OnlyContain` | 8 | 4 | 10 | 22 |
| `OnlyHaveUniqueItems` | 1 | 0 | 0 | 1 |
| `StartWith` | 8 | 1 | 4 | 13 |
| `Throw` | 25 | 0 | 0 | 25 |
| `ThrowAsync` | 25 | 26 | 0 | 51 |
| **Summe** | **1883** | **1103** | **668** | **3654** |

## Fluent-Kettenbestandteile außerhalb der ersten Assertion

| Kettenbestandteil | FinanceManager.Tests | Integration | E2E |
|---|---:|---:|---:|
| `And.BeEmpty` | 0 | 2 | 0 |
| `And.BeGreaterThan` | 1 | 0 | 0 |
| `And.OnlyContain` | 0 | 4 | 0 |
| `Which.FailureSource` | 4 | 0 | 0 |
| `Which.GetType` | 1 | 0 | 0 |
| `Which.InnerException` | 2 | 0 | 0 |
| `Which.Kind` | 5 | 0 | 0 |
| `Which.LockCreatedAt` | 1 | 0 | 0 |
| `Which.Message` | 1 | 0 | 0 |
| `Which.Pattern` | 0 | 2 | 0 |
| `Which.Should` | 4 | 1 | 0 |
| `Which.StatusCode` | 0 | 6 | 0 |
| `Which.Username` | 0 | 1 | 0 |
| `Which.Value` | 1 | 0 | 0 |
| `WithMessage` | 10 | 0 | 0 |
| `WithParameterName` | 2 | 0 | 0 |

`.Which.*` greift entweder auf das von einer Typ- oder Collection-Assertion zurückgegebene Objekt oder auf die tatsächlich geworfene Ausnahme zu. `.Where(ex => ...)` kommt zusätzlich dreimal als Filter einer `ThrowAsync<HttpRequestException>()`-Kette in `FinanceManager.Tests.Integration/ApiClient/ApiClientAuthTests.cs:434-482` vor. Es existieren keine eigenen Erweiterungsmethoden namens `Should` im Repository.

## Bereits verwendete xUnit-`Assert`-APIs

Diese Tabelle erfasst nur bereits im Repository vorhandene Aufrufe und ist kein vollständiger API-Katalog.

| API | FinanceManager.Tests | Integration | E2E |
|---|---:|---:|---:|
| `All` | 65 | 1 | 0 |
| `Collection` | 1 | 0 | 0 |
| `Contains` | 393 | 40 | 1 |
| `DoesNotContain` | 137 | 12 | 0 |
| `Empty` | 142 | 1 | 0 |
| `EndsWith` | 18 | 0 | 0 |
| `Equal` | 3014 | 45 | 9 |
| `False` | 510 | 1 | 0 |
| `InRange` | 2 | 0 | 0 |
| `IsAssignableFrom` | 15 | 0 | 0 |
| `IsType` | 152 | 0 | 0 |
| `Matches` | 1 | 0 | 0 |
| `NotEmpty` | 35 | 0 | 0 |
| `NotEqual` | 41 | 0 | 0 |
| `NotNull` | 363 | 3 | 0 |
| `Null` | 277 | 0 | 0 |
| `Same` | 13 | 0 | 0 |
| `Single` | 392 | 7 | 0 |
| `StartsWith` | 23 | 1 | 0 |
| `Throws` | 22 | 0 | 1 |
| `ThrowsAnyAsync` | 1 | 0 | 0 |
| `ThrowsAsync` | 146 | 2 | 0 |
| `True` | 792 | 13 | 4 |

## Andere bereits vorhandene assertionsnahe APIs

- `Microsoft.Playwright.Assertions.Expect(...)` kommt in `FinanceManager.Tests.E2E` 193-mal in 22 Dateien vor. Das ist eine bestehende Playwright-API unabhängig von FluentAssertions; diese Zählung ist nicht in den 3.654 `.Should()`-Aufrufen enthalten.
- Für bUnit wurde kein `MarkupMatches(...)`-Aufruf gefunden. `Moq.Verify(...)` kommt als Mocking-Interaktionsprüfung vor, ist aber keine separate Assertion-Bibliothek im Sinne dieser Anforderung.

## In der geladenen `xunit.v3.assert.dll` sichtbare statische `Assert`-Methodennamen

`All`, `AllAsync`, `Collection`, `CollectionAsync`, `Contains`, `Distinct`, `DoesNotContain`, `DoesNotMatch`, `Empty`, `EndsWith`, `Equal`, `Equals`, `Equivalent`, `EquivalentWithExclusions`, `Fail`, `False`, `InRange`, `IsAssignableFrom`, `IsNotAssignableFrom`, `IsNotType`, `IsType`, `Matches`, `Multiple`, `MultipleAsync`, `NotEmpty`, `NotEqual`, `NotInRange`, `NotNull`, `NotRaisedAny`, `NotRaisedAnyAsync`, `NotSame`, `NotStrictEqual`, `Null`, `OverrideMaxEnumerableLength`, `OverrideMaxObjectDepth`, `OverrideMaxObjectMemberCount`, `OverrideMaxStringLength`, `ProperSubset`, `ProperSuperset`, `PropertyChanged`, `PropertyChangedAsync`, `Raises`, `RaisesAny`, `RaisesAnyAsync`, `RaisesAsync`, `ReferenceEquals`, `Same`, `Single`, `Skip`, `SkipUnless`, `SkipWhen`, `StartsWith`, `StrictEqual`, `Subset`, `Superset`, `Throws`, `ThrowsAny`, `ThrowsAnyAsync`, `ThrowsAsync`, `True`.

Die Reflexion stammt aus dem lokal gebauten Artefakt `FinanceManager.Tests/bin/Debug/net10.0/xunit.v3.assert.dll`. In dieser Methodenliste sind keine eigenen `GreaterThan`/`LessThan`-Assertions enthalten. Relevante vorhandene Signaturen:

- `Assert.Equal<T>(T expected, T actual)` sowie zahlreiche Überladungen für Sequenzen, Strings, `decimal` mit Nachkommastellen, Gleitkommawerte mit Toleranz/Nachkommastellen und `DateTime`/`DateTimeOffset` mit `TimeSpan`-Toleranz.
- Für Strings existiert zusätzlich `Assert.Equal(string, string, ignoreCase, ignoreLineEndingDifferences, ignoreWhiteSpaceDifferences, ignoreAllWhiteSpace)`; `ignoreCase` verwendet laut XML-Dokumentation die Invariant Culture.
- `Assert.Equivalent(object expected, object actual, bool strict = false)`; die XML-Dokumentation der Version beschreibt tiefe Äquivalenz über öffentliche Properties/Felder. Bei `strict = false` dürfen `actual`-Objekte zusätzliche öffentliche Member und `actual`-Collections zusätzliche Daten enthalten; bei `strict = true` sind exakte Member- bzw. Datenmengen erforderlich.
- `Assert.EquivalentWithExclusions(...)` in vier Überladungen mit string- oder expressionsbasierten Ausschlüssen.
- `Assert.Contains`/`DoesNotContain` für Strings, Collections, Prädikate, Sets und Dictionary-Schlüssel.
- `Assert.Single(...)` mit und ohne Prädikat, jeweils rückgabewertbehaftet.
- `Assert.Throws<T>`/`Assert.ThrowsAsync<T>` mit Rückgabe der Ausnahme.
- `Assert.All`/`Collection` für elementweise bzw. positionsbezogene Collection-Prüfungen.
- `Assert.InRange`/`NotInRange`, `Assert.Matches`, `Assert.Distinct`, `Assert.Subset`/`Superset`, `Assert.Same`/`NotSame`, `Assert.IsType`/`IsAssignableFrom`.

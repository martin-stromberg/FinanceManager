# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Dritte Prüfrunde. Sämtliche Befunde der Runden 1 und 2 sind im aktuellen Plan nachweislich behoben und wurden in dieser Runde erneut verifiziert:

- **Ordinal-Stringsemantik (Runde-2-Hauptbefund):** Die Matrix schreibt jetzt für String-`Contain`/`NotContain`/`StartWith`/`EndWith` verbindlich die `StringComparison.Ordinal`-Überladungen vor und verbietet die parameterlosen xUnit-Standardüberladungen (`plan.md:79-80`); `NotStartWith` wird über den ordinal vergleichenden `TestAssert.DoesNotStartWith` mit erhaltenem Nullverhalten und Kontext abgebildet (`plan.md:81`). Die Prämisse wurde in dieser Runde unabhängig verifiziert: Die IL der lokal referenzierten `xunit.v3.assert` 4.0.3 lädt bei den parameterlosen `Contains`/`DoesNotContain`/`StartsWith`/`EndsWith` den Enum-Wert `0` = `StringComparison.CurrentCulture` und delegiert an die 3-Argument-Überladungen (IL `02-03-16-28-…`); die StringComparison-Überladungen existieren für alle vier APIs. FluentAssertions 8.11.0 verwendet dagegen nachweislich `StringComparer.Ordinal` für `Be`/`StartWith`/`EndWith`/`Contain` und `StringComparer.OrdinalIgnoreCase` für String-`BeEquivalentTo` (IL der `net6.0`-Assembly). Die verbindliche Entscheidung des Plans ist damit korrekt und notwendig.
- **ContainMatch:** Vollständige Wildcard-Zielsemantik (Vollstring-Match, `*`/`?`, case-sensitiv, keine Contains-Vereinfachung) in `plan.md:95` und Welle 5 enthalten.
- **ThrowsAny-Semantik:** Verbindliche Standardübersetzung `ThrowsAny`/`ThrowsAnyAsync` mit Verbot der exakttypigen `Throws`/`ThrowsAsync`-Übersetzung (`plan.md:127-128`); die verbotene `paramName`-Überladung ist explizit durch die zweiteilige `ThrowsAny` + `ParamName`-Prüfung ersetzt (`plan.md:132`). Verhalten verifiziert: FluentAssertions-`Throw<ArgumentException>` akzeptiert die abgeleitete `ArgumentNullException` (Laufzeittest), xUnit 4.0.3 besitzt `ThrowsAny`/`ThrowsAnyAsync`.
- **Schrittverweise:** konsistent (Schritte 1–14 in `plan.md:266-322`).
- **Scan-Begrenzung:** verbindlich auf `*.cs`, `*.razor`, `*.csproj` und `project.assets.json` begrenzt, Markdown/Docs ausgenommen (`plan.md:147`, `plan.md:310`, Akzeptanzszenario 2).
- **NotBeNullOrEmpty-Sonderfall:** Der einzige Collection-Fall ist mit konkreter Zielform (`Assert.NotNull` + `Assert.NotEmpty` in `TestAssert.WithContext`) festgelegt (`plan.md:74`).
- **Typbasierte Be-Entscheidung:** Collection-typisierte `Be`-Subjekte sind über das Roslyn-Semantic-Model von der mechanischen Übersetzung ausgeschlossen und werden pro Fundstelle entschieden (`plan.md:69`, `plan.md:111`).

Weitere in dieser Runde verifizierte Semantikbehauptungen des Plans:

- xUnit-`Assert.All(collection, action)` lässt leere Collections im Standard zu (Laufzeittest gegen `xunit.v3.assert` 4.0.3) und entspricht damit der verifiziert vakuum-wahren FluentAssertions-`OnlyContain`-Semantik auf leeren Collections (`plan.md:117`).
- `Assert.Equal(string, string, ignoreCase: true)` kompiliert, weil die übrigen Bool-Parameter optional sind; `Assert.Single(collection, predicate)` ist rückgabewertbehaftet; `Assert.Distinct`, `Assert.Equivalent(object, object, bool strict)`, `Assert.InRange(actual, low, high)` und die double-Toleranzüberladung `Equal(double, double, double tolerance)` existieren; eine decimal-Toleranzüberladung existiert nicht (nur rundenbasierter `precision`) — die entsprechenden Plan-Verbote bzw. Helper sind korrekt begründet.
- Die Projektverweiskette `Integration → Tests` und `E2E → Integration` existiert tatsächlich in den `.csproj`-Dateien; die Platzierung der öffentlichen `TestAssert`-Klasse in `FinanceManager.Tests` ist damit für alle drei Projekte sichtbar. `CS1591` ist im Unit-Testprojekt als Fehler konfiguriert — die geforderte XML-Dokumentation ist notwendig.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Keine `PackageReference` auf `FluentAssertions` mehr in den drei Testprojekten | Schritt 10 entfernt alle drei Referenzen inkl. Restore (`plan.md:304-306`); Querschnittsliste enthält alle drei Projektdateien (`plan.md:258-260`) | Akzeptanzszenario 1 (Restore/Build ohne Wiederherstellung, keine Lizenzwarnung); Scan von `project.assets.json` in Schritt 11 und Szenario 2 | Abgedeckt |
| Keine verbleibenden `using FluentAssertions;` oder FluentAssertions-API-Aufrufe im Repository | Vollständige Migration aller 186 Dateien, Entfernen der 91+38 lokalen Usings und des E2E-Globalusings, Repo-Scan mit Negativnachweis (`plan.md:142-150`, `plan.md:304-310`); `Legal.razor` als bestätigter dokumentarischer Nicht-Code-Ausschluss | Akzeptanzszenarien 2 und 7 | Abgedeckt |
| Keine neue externe Assertion-Bibliothek als Ersatz | Scope-Ausschluss 3 bestätigt; `TestAssert` ruft intern nur xUnit auf; Schritt 11 prüft auf Ersatzbibliotheken in allen Projektdateien | Akzeptanzszenario 2 | Abgedeckt |
| Umstellung ohne Abschwächung der fachlichen Aussagekraft; Abweichungen im PR begründet | Guardrail „Assertionsstärke" (`plan.md:228`), verbindliche Matrix mit Ordinal-Stringsemantik, typbasierter `Be`-Entscheidung, `ThrowsAny`-Regel, erhaltenen `because`-Kontexten; PR-Tabelle nicht-trivialer Übersetzungen (Schritte 4 und 14) | Akzeptanzszenario 6 plus vollständige Unit-/Integrations-/E2E-Läufe | Abgedeckt |
| Semantisch nicht eindeutige Fälle (`BeEquivalentTo`, Collection-Reihenfolgen, Ausnahmen, Toleranzen) bewusst entschieden | Vollständige Sonderfalltabelle (`plan.md:110-138`): `Assert.Equivalent(strict: true)` mit analysierter Fallback-Regel, `EquivalentInOrder` für den `WithStrictOrdering`-Fall, String- und Backup-JSON-`BeEquivalentTo` separat entschieden, `OnlyContain`/`ContainInOrder`/Sortierungsfälle, decimal-Toleranz-Helper, `.WithMessage`/`.WithParameterName`/`.Where`/`.Which`/`.And`-Regeln | Akzeptanzszenario 6, gezielter E2E-Vorlauf, vollständige Suiten | Abgedeckt |
| Alle betroffenen Testprojekte bauen erfolgreich | Build-Gate nach jeder Welle, finaler Restore/Build nach Paketentfernung (`plan.md:154`, `plan.md:304-306`) | Akzeptanzszenario 1 | Abgedeckt |
| Projektüblich ausführbare Tests laufen erfolgreich; E2E-Einschränkung ggf. dokumentiert | Vollständige Unit- und Integrationsläufe, E2E-Vorlauf und E2E-Vollauf mit Baseline-Umgebungsvariablen; präzise Definition der zwei preexisting Fehler über Test-ID und Beobachtungspunkt (`plan.md:152-161`) | Akzeptanzszenarien 3, 4 und 5 | Abgedeckt |
| Keine neue oder erweiterte Nutzung externer Assertion-Bibliotheken im Produktivcode | Produktivcode unverändert; Scan-Schritt 5/11 projektdateiübergreifend; `Legal.razor` entschieden | Akzeptanzszenario 2 | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein neuer Benutzerfluss; reine Testinfrastruktur-Migration | Plan begründet nachvollziehbar, warum keine neuen E2E-Testfälle erfunden werden (`plan.md:356`) | Nicht erforderlich mit Begründung |
| Migrierte E2E-Assertions prüfen weiterhin echte Anwendungszustände | Vollständige bestehende E2E-Suite mit 273 Ausführungen und Baseline-Umgebungsvariablen (Schritt 13, Akzeptanzszenario 5) | Abgedeckt |
| Assertionskritische E2E-Bereiche (`OnlyContain` im Import, Sprachtests, Layouttoleranzen, Session-Zeitvergleiche, Helper-Diagnosen) | Gezielter E2E-Vorlauf vor dem 27-minütigen Vollauf (`plan.md:157`, `plan.md:346`) | Abgedeckt |
| Preexisting E2E-Fehler `BudgetPurposeCard_EmbeddedRulesTable_NoTableHorizontalOverflow` und `AuthenticatedUser_ChangesPassword_ViaUi` | Vergleich über Test-ID und fachlichen Beobachtungspunkt statt wörtlichem Fehlertext (`plan.md:160`) | Abgedeckt |
| Wartesituation des ca. 27-minütigen E2E-Laufs | Zustand, Übergang, einmalige gezielte Einzelwiederholung nur bei eindeutigem Timeout-Flake, Dokumentationspflicht (Akzeptanzszenario 5, `plan.md:159`) | Abgedeckt |

## Hinweise

- **`NotBe` ohne Collection-Typguard:** Die Matrixzeile für `NotBe` (`plan.md:70`) enthält nicht die typbasierte Schutzregel, die für `Be` eingeführt wurde. Dieselbe Semantikdrift (FluentAssertions `Object.Equals` vs. xUnit-Sequenzvergleich) wäre bei collection-typisierten Subjekten denkbar. Stichprobe der aktuellen 20 `NotBe`-Vorkommen zeigt ausschließlich skalare Subjekte (`Guid`, `string`), sodass heute keine Lücke besteht; bei der Nachplanung/Implementierung sollte der Codemod dieselbe Typprüfung auch auf `NotBe` anwenden, falls der Rescan collection-typierte Fälle neu findet.
- **String-`BeEquivalentTo` → `ignoreCase: true`:** FluentAssertions verwendet verifiziert `StringComparer.OrdinalIgnoreCase`; die xUnit-`ignoreCase`-Überladung verwendet laut XML-Dokumentation die Invariant Culture. Für die vier betroffenen E2E-Sprachtests (deutsche/englische UI-Texte ohne Unicode-Exoten) ist der Unterschied praktisch irrelevant; die Entscheidung ist im Plan bewusst getroffen und dokumentationspflichtig. Bei Bedarf wäre `string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase)` die exakt äquivalente, aber diagnostisch schwächere Form.
- **Backup-JSON-`BeEquivalentTo` → exaktes `Assert.Equal` (`plan.md:116`):** Technisch eine leichte Stärkung, weil FluentAssertions String-`BeEquivalentTo` Groß-/Kleinschreibung toleriert hätte. Praktisch folgen beide Seiten demselben Serialisierer, sodass kein Risiko besteht; die Stärkung sollte in der PR-Tabelle nicht-trivialer Übersetzungen auftauchen (dafür existiert die Dokumentationspflicht in Schritt 14).
- Der Scan-Ausschluss von `*.props`/`*.targets` ist unbedenklich: Die vorhandene `Directory.Build.props` enthält keine Paketreferenzen, und die Ersatzbibliothek-Prüfung in Schritt 5/11 ist projektdateiübergreifend formuliert.
- `Assert.Equivalent(..., strict: true)` bleibt wie in Runde 2 festgestellt eine bewusste, teils strengere Standardwahl; der Plan sieht die Analyse einzelner Fehlschläge statt pauschalem Wechsel vor — das ist keine Vollständigkeitslücke.

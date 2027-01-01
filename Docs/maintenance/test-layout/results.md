# Issue #712 – Umsetzungsstand der freigegebenen E3-Pakete

> Aktualisierung vom 20.12.2026: E3-01/#723 und E3-02/#724 sind bereits in staging integriert. Auf ausdrücklichen Auftrag des Inhabers sind E3-03, E3-04 und E3-06 jetzt gemeinsam in [PR #725](https://github.com/martin-stromberg/FinanceManager/pull/725) enthalten; #726 und #727 wurden als ersetzt geschlossen. Die Konflikte sind kumulativ aufgelöst. [Aktueller Konsolidierungs- und Prüfbeleg](https://github.com/martin-stromberg/FinanceManager/blob/d73ddfd4da249367270ac18de9fa40709b9e9517/Docs/maintenance/test-layout-consolidation-results.md). Die nachfolgende Tabelle dokumentiert den historischen Einzelpaketstand; E3-05/#728 bleibt separat.

Stand: 20.12.2026. **16 inhaltlich unveränderte Datei-Umzüge in sechs getrennten Paket-PRs gegen staging; kein Merge vorgenommen.** Ein offener E2E-Nachweis wird nicht als erfolgreicher Abschluss gewertet.

[Analyse](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874294076) · [Paketfreigabe](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874443268) · [Entscheidung zur GUID-Normalisierung](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7880268379).

Basis aller Paketstände: `c89a260a6aa83ea129e03ea2c34f3ae2bfd0a69d`, nach #714/#716. Während der Prüfung wurde unabhängig davon AngleSharp 1.11.1 → 1.11.2 über #721 nach staging gemergt (b177bc14). Die lokalen Nachweise beziehen sich auf die dokumentierte Startbasis; GitHub-CI prüft die jeweilige Zusammenführung mit dem aktuellen staging.

| Paket | PR gegen staging | Paketcommit | Umzüge | Lokal ausgeführte Suites | Stand |
|---|---|---|---:|---|---|
| E3-01 | [#723](https://github.com/martin-stromberg/FinanceManager/pull/723) | `cd14e485` | 2 | Tests: 3595 bestanden / 0 Fehler / 0 übersprungen | lokal vollständig geprüft; PR-Review/CI separat |
| E3-02 | [#724](https://github.com/martin-stromberg/FinanceManager/pull/724) | `ed794cee` | 2 | Tests: 3595 bestanden / 0 Fehler / 0 übersprungen | lokal vollständig geprüft; PR-Review/CI separat |
| E3-03 | [#725](https://github.com/martin-stromberg/FinanceManager/pull/725) | `b24b8ee4` | 2 | Tests.Integration: 250 bestanden / 0 Fehler / 0 übersprungen; Tests: 3595 bestanden / 0 Fehler / 0 übersprungen | lokal vollständig geprüft; PR-Review/CI separat |
| E3-04 | [#726](https://github.com/martin-stromberg/FinanceManager/pull/726) | `c459587c` | 3 | Tests.Integration: 250 bestanden / 0 Fehler / 0 übersprungen; Tests: 3595 bestanden / 0 Fehler / 0 übersprungen | lokal vollständig geprüft; PR-Review/CI separat |
| E3-05 | [#728](https://github.com/martin-stromberg/FinanceManager/pull/728) | `ef69968e` | 6 | Tests.Integration: 250 bestanden / 0 Fehler / 0 übersprungen; Tests.E2E: 320 bestanden / 1 Fehler / 0 übersprungen | Draft; E2E-Abnahme offen |
| E3-06 | [#727](https://github.com/martin-stromberg/FinanceManager/pull/727) | `477d80c9` | 1 | Tests.E2E: 321 bestanden / 0 Fehler / 0 übersprungen | lokal vollständig geprüft; PR-Review/CI separat |

## Unveränderte Testentdeckung und Inhalte

- Für jeden der sechs Paketstände: Solution-Build erfolgreich, 0 Fehler; Discovery aller drei Testprojekte erfolgreich mit 3.585 / 250 / 321 Fällen.
- Sortierte Namensmultimengen sind vollständig gleich, abgesehen von der ausdrücklich dokumentierten Normalisierung genau der vier zufälligen GUID-Werte in `PostingReferenceInvariantTests.Constructor_Succeeds_WhenExactlyOneReferenceSet`. Alle anderen Parameter, null-Belegungen, Typ- und Methodennamen bleiben erhalten. Keine Testdaten geändert.
- SHA-256 der verglichenen Listen: Unit `0313075344a461a886acc48da329b8331563a3e1a4aac2b58faed0964633d51f`; Integration `d7c9afec085848401aff422b65cb9b8eb891ef59f89efc02b806ff22704abbf3`; E2E `0ad31a0a6f25e9c159cc769aa9fb55ffa1ab2acabf2449c8bfe9259e68544bf8`.
- Abschließender Git-Objektvergleich: alle 16 Zielinhalte sind exakt gleich ihren ursprünglichen Git-Blobs. Pro Paket sind ausschließlich die genehmigten Vorher-/Nachherpfade, AGENTS.md und der jeweilige Verifikationsbeleg geändert. Keine Namespace-, Using-, Projektverweis-, CI-Filter-, Assertion- oder fachliche Änderung.
- Die Unit-Ausgangssuite und die Paketprüfungen führen jeweils 3.595 Fälle aus; die 3.585 Discoveryeinträge und die ausgeführten Theoryfälle werden getrennt dokumentiert. Die Ausgangs-Integrationssuite bestand mit 250 Fällen.

## Noch offene E2E-Abnahme

- `BudgetReportBackNavigationPlaywrightTests.BudgetReport_ViaBudgetList_ShowsBackAndReturnsToList` scheitert auch beim gezielten Lauf auf dem unveränderten Ausgangs-Quellstand: erste Ribbon-Gruppe erwartet 1 Back-Aktion, tatsächlich 0; 1 Fall, 1 Fehler, Exitcode 2.
- Dieser Ausgangsbefund erklärt genau den genannten Fehler. Weitere gegebenenfalls gemeldete E2E-Fehler sind nicht automatisch als Bestandsfehler anerkannt. Die vollständigen Paketläufe und offenen Punkte stehen im jeweiligen PR-Nachweis.
- Fachliche Reparaturen und geänderte Assertions bleiben außerhalb dieses Migrationsauftrags. Ein Draft ist keine erfüllte E2E-Abnahme und kein freigegebener Merge. Für offene Fehler ist eine gesonderte Behebung oder ausdrückliche Entscheidung des Repository-Inhabers erforderlich.

## E3 und verbleibende Ablage

- Jeder Paket-PR aktualisiert E3 mit seiner genau abgegrenzten Restbestandsformel (Einzelinventur abzüglich eigener Umzüge), Gründen, Prüfanlässen und Freigabelink. Die PRs sind unabhängig; beim späteren Zusammenführen überlappen sich die AGENTS-Abschnitte und müssen die bereits integrierten Paketabzüge übernehmen. Es wurde kein Konflikt durch ungeprüftes automatisches Zusammenführen verdeckt.
- Nach Integration aller sechs Pakete entfallen 4 Unit-, 11 Integrations- und 1 E2E-Altpfade aus der Inventur. 563 der 579 ursprünglichen C#-Pfadzeilen bleiben unverändert; bereits kanonische Zeilen begründen keine weitere Migrationspflicht.
- Historische Integration-Roottests verbleiben für Attachments, Auth/CSRF, Produktionsschalter, die sechs MCP-Testdateien, Updates und WellKnown (12 Dateien). GlobalUsings.cs bleibt zulässiger Projekteinstieg.
- Übrige gemischte Unit-Fachordner und unklare Budget-/MCP-/Report-/ViewModel-/ApiClient-Partial-Zuordnungen bleiben bis zum suitebezogenen Umbau bzw. einem eigenen Paket bestehen. Keine Klasse wurde künstlich aufgeteilt oder zusammengelegt.
- Gemeinsame Unit-TestHelpers, die projektübergreifend verwendete UpdateStatusTestData, andere Datenfabriken und beide CSP-JSON-Baselines bleiben wegen Konsumenten und festen Pfadbindungen bestehen. Prüfanlass: eigenes Entkopplungs-/Daten-/Guardpaket.
- Die bestehende E2E-Bereichsablage, Browserhilfen und Host-Fixtures bleiben erhalten; gemischte Seederrollen werden erst beim jeweiligen Fixture-/Datenumbau entschieden.
- Neue Automatisierung und Monatsreview-Erweiterungen bleiben bei #707. Die lokalen Ausführungshilfen und Rohlogs liegen ausschließlich unter ignoriertem artifacts/issue-712/.

## Nachweise

- [E3-01: Pfade, Build, Discovery und Suites](https://github.com/martin-stromberg/FinanceManager/blob/cd14e48587e190e8f5f3d598637ead8d3e45a78b/Docs/maintenance/test-layout-e3-01-results.md)
- [E3-02: Pfade, Build, Discovery und Suites](https://github.com/martin-stromberg/FinanceManager/blob/ed794ceeba42820f36167cdf03cd3ce9612a6f3d/Docs/maintenance/test-layout-e3-02-results.md)
- [E3-03: Pfade, Build, Discovery und Suites](https://github.com/martin-stromberg/FinanceManager/blob/b24b8ee47548f25a107ef11137b69bb1091f5fe1/Docs/maintenance/test-layout-e3-03-results.md)
- [E3-04: Pfade, Build, Discovery und Suites](https://github.com/martin-stromberg/FinanceManager/blob/c459587c7b79248ce9a5f40dfdf50bfdcfd8f1a8/Docs/maintenance/test-layout-e3-04-results.md)
- [E3-05: Pfade, Build, Discovery und Suites](https://github.com/martin-stromberg/FinanceManager/blob/ef69968ef06a01d2701c7704dcbbd64051f1c85d/Docs/maintenance/test-layout-e3-05-results.md)
- [E3-06: Pfade, Build, Discovery und Suites](https://github.com/martin-stromberg/FinanceManager/blob/477d80c9503862ad6cb092590379644878fede88/Docs/maintenance/test-layout-e3-06-results.md)

Die CI-/Reviewzustände der PRs bleiben gesonderte Live-Ergebnisse; dieser Beleg behauptet weder einen Merge noch pauschal grüne externe Prüfungen.

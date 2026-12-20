# E3-04 – CSP rendering and headers: Umsetzung und Nachweise

> Historischer Einzelpaket-Nachweis vor der Zusammenführung. Aktueller gemeinsamer PR ist #725; Konfliktauflösung und erneute Verifikation: [Konsolidierungsbeleg](test-layout-consolidation-results.md).

Datum: 20.12.2026. Basis: staging `c89a260a6aa83ea129e03ea2c34f3ae2bfd0a69d`. Paketbranch: `task/issue-712-e3-04-csp-integration`.

[Analyse und Paketumfang](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874294076), [schriftliche Freigabe](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7874443268), [Fortsetzungsentscheidung zur Zufalls-GUID-Ausnahme](https://github.com/martin-stromberg/FinanceManager/issues/712#issuecomment-7880268379).

## Umsetzung

3 reine Datei-Umzüge, 15 Testmethoden / 15 bei der Analyse entdeckte Fälle. Original- und Zieldateien wurden vor dem Commit byteweise über SHA-256 verglichen. Namespaces, Typen, Methoden, Attribute, Assertions, Daten, Projektverweise und Ausgabepfade bleiben unverändert. Eingebettete/partielle Typen bleiben in ihrer Datei.

| Vorher | Nachher |
|---|---|
| `FinanceManager.Tests.Integration/CspRenderTests.cs` | `FinanceManager.Tests.Integration/Csp/CspRenderTests.cs` |
| `FinanceManager.Tests.Integration/ReconnectModalRenderTests.cs` | `FinanceManager.Tests.Integration/Csp/ReconnectModalRenderTests.cs` |
| `FinanceManager.Tests.Integration/SecurityHeadersTests.cs` | `FinanceManager.Tests.Integration/Csp/SecurityHeadersTests.cs` |

E3 in AGENTS.md benennt diese abgezogenen Dateien sowie den verbleibenden Bestand mit Grund und Prüfanlass. CSP-Baselines, gemeinsame Unit-Hilfen, Datenfabriken und globale usings bleiben an ihrem bisherigen Ort. Die notwendige E3-Dokumentation und dieser Nachweis sind die einzigen zusätzlichen Änderungen. Keine neue Automatisierung; #707 bleibt separat.

## Verifikation

- `dotnet build FinanceManager.sln -v minimal`: Exitcode 0, 0 Fehler, 158 Warnungen (Bestandswarnungen, keine Bereinigung).
- `dotnet test --project <Projekt>/<Projekt>.csproj --no-build --no-restore --list-tests`: alle drei Projekte erfolgreich entdeckt. Anzahl und sortierte Namensmultimenge vor/nach unverändert, mit der ausdrücklich dokumentierten Normalisierung ausschließlich der vier zufälligen GUID-Werte in `PostingReferenceInvariantTests.Constructor_Succeeds_WhenExactlyOneReferenceSet`. Parametername, null-Belegung und Methodennamen bleiben erhalten. Die Testdaten selbst wurden nicht verändert.

| Projekt | Vorher | Nachher | SHA-256 der verglichenen Namensliste |
|---|---:|---:|---|
| FinanceManager.Tests | 3585 | 3585 | `0313075344a461a886acc48da329b8331563a3e1a4aac2b58faed0964633d51f` |
| FinanceManager.Tests.Integration | 250 | 250 | `d7c9afec085848401aff422b65cb9b8eb891ef59f89efc02b806ff22704abbf3` |
| FinanceManager.Tests.E2E | 321 | 321 | `0ad31a0a6f25e9c159cc769aa9fb55ffa1ab2acabf2449c8bfe9259e68544bf8` |

| Ausgeführte Suite | Bestanden | Fehler | Übersprungen |
|---|---:|---:|---:|
| FinanceManager.Tests.Integration | 250 | 0 | 0 |
| FinanceManager.Tests | 3595 | 0 | 0 |

- Die Unit-Ausgangssuite hatte ebenfalls 3.595 ausgeführte Fälle gegenüber 3.585 bei der Entdeckung. Die Integrations-Ausgangssuite hatte 250 erfolgreiche Fälle. Diese runnerbedingte Unterscheidung zwischen Entdeckung und Ausführung wird nicht als Migrationseffekt gewertet.
- Die vollständige Integrationssuite schließt das betroffene Paket ein. Die vorhandenen CSP-/Razor-/Schema-Quellpfadguards werden zusätzlich separat nachgewiesen.
- Lokale vollständige Logs, Discoverylisten und TRX-Dateien: ignoriertes `artifacts/issue-712/`, mit Paketpräfix. E2E-Läufe benötigen Windows-Profil-/TLS-Zugriff außerhalb der Sandbox; ein vor dem Umzug ausgeführter Smoke schlug innerhalb der Sandbox fehl und bestand bei unverändertem Code außerhalb. Keine TLS- oder Testcodeänderung.

## Review und Integration

- Eigenprüfung: ausschließlich freigegebene Vorher-/Nachherpfade, AGENTS.md und dieser Nachweis; alle Umzüge inhaltsgleich. `git diff --check` ohne Befund. Keine Namespace-, Using-, Projekt- oder CI-Filteranpassung erforderlich.
- Jeder Paket-PR richtet sich unabhängig gegen denselben staging-Basiscommit. Die E3-Restbestandsabschnitte überlappen sich zwischen den PRs; nach dem ersten Merge müssen folgende PRs deren tatsächlich integrierte Abzüge übernehmen und erneut geprüft werden. Keine automatische Auflösung oder Merge in staging vorgenommen.
- Seit der Analyse sind Dependabot-PRs #717–#722 geöffnet; sie ändern Paket-/npm-Konfiguration, keine der Umzugsdateien. CI-Ergebnisse des jeweiligen PRs sind gesondert zu prüfen.

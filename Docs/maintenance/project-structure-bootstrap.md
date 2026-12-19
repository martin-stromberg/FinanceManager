# Struktur-Governance: Einführung (Issue #706)

## Beschluss und Umsetzung

Die [Analyse](https://github.com/martin-stromberg/FinanceManager/issues/706#issuecomment-7872164377) und der [Vorschlag v1](https://github.com/martin-stromberg/FinanceManager/issues/706#issuecomment-7872167954) basieren auf staging `7d99dd048d78e3456c448244b8535517701ddf03`. Die [schriftliche Freigabe mit Änderungen zu v2](https://github.com/martin-stromberg/FinanceManager/issues/706#issuecomment-7872462992) umfasst R + K1–K3 sowie E1–E7, bewusst ohne Lifecycle bis zum Abschluss und mit gemeinsamem PR gegen staging.

Die einzige verbindliche Regelquelle ist [AGENTS.md](../../AGENTS.md#projektstruktur-und-ablagekonventionen). AGENT.md wurde migriert, die allgemeinen Copilot-Regeln wurden übernommen und ihre alte Datei entfernt. Abweichende generische Ablageangaben wurden durch Verweise auf die Konvention ersetzt; README bleibt beschreibender Projekteinstieg. Historische Lifecycle-Belege nennen weiterhin die damals gültigen Dateinamen. Aktuelle Dokumentation und zwei Razor-Kommentare wurden angepasst; das ändert kein UI-Verhalten.

K1 entfernt zwei ungebundene DTO-Kopien außerhalb des Shared-Projekts; die aktiven DTOs bleiben unverändert. K2 entfernt die leere, ungebundene Testdatei außerhalb des Integrationstestprojekts; der implementierte Test bleibt erhalten. K3 entfernt historische Build-/Testtranskripte aus dem Root und ignoriert genau diese Dateinamen. Vorherige Referenzprüfung ergab keinen Verwendungsbedarf für die Transkripte.

## Verifikation am 19.12.2026

- Alle Commit-Hooks erfolgreich (Ressourcen/Übersetzungen, XML-Dokumentation, Razor-Lokalisierung/-Verwendung, Stub-, Enum- und Replacement-Character-Prüfung).
- `dotnet build FinanceManager.sln -v minimal`: erfolgreich, 0 Fehler, 157 Warnungen. Der erste Lauf mit `--no-restore` war wegen fehlender project.assets.json nicht möglich; regulärer Build einschließlich Restore anschließend erfolgreich.
- `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build --filter 'FullyQualifiedName~Budget|FullyQualifiedName~Dto|FullyQualifiedName~RazorRootAbsolutePath' -v minimal`: 340 bestanden, 0 fehlgeschlagen, 0 übersprungen.
- `dotnet test FinanceManager.Tests.Integration/FinanceManager.Tests.Integration.csproj --no-build --filter 'FullyQualifiedName~ApiClientBudgetReportUnbudgetedMirrorTests' -v minimal`: 4 bestanden, 0 fehlgeschlagen, 0 übersprungen. Der aktive Test wird weiterhin entdeckt und ausgeführt.
- `git diff --check`: erfolgreich. Keine produktiven Implementierungen oder Projektverweise geändert. Kein vollständiger E2E-Lauf erforderlich: keine aktiven UI-/Assetpfade oder Laufzeitlogik verschoben.

## Bewusst verbleibender Bestand

E1–E7 sind mit Bereich, Grund und Prüfanlass in AGENTS.md dokumentiert. Größere Konsolidierungen werden separat geplant und freigegeben: [UI/Assets #711](https://github.com/martin-stromberg/FinanceManager/issues/711), [Testablage #712](https://github.com/martin-stromberg/FinanceManager/issues/712), [Dokumentation/Metadaten #713](https://github.com/martin-stromberg/FinanceManager/issues/713). Migrationshistorien, Basistypen und externe Quellen werden hier nicht umgestellt. Die automatisierte Monatsreview-Erweiterung bleibt beim bestehenden [Issue #707](https://github.com/martin-stromberg/FinanceManager/issues/707); dieses Issue ändert keine Reviewworkflows und führt keinen Guard ein.

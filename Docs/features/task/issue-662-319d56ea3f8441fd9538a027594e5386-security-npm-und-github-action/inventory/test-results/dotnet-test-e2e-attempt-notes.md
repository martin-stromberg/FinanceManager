# Notizen zu den E2E-Laufversuchen vom 2026-12-11

Diese Datei dokumentiert verworfene bzw. abgebrochene E2E-Aufrufe, damit sie nicht mit den gültigen Testergebnissen verwechselt werden.

1. `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --configuration Release --no-build --results-directory ... -- --report-trx --report-trx-filename test-results-e2e.trx`
   - Ergebnis: Exit-Code 1, 0 ausgeführte Tests.
   - Grund: Es existierten nur Debug-Binaries; die erwartete Datei `FinanceManager.Tests.E2E/bin/Release/net10.0/FinanceManager.Tests.E2E.exe` fehlte.
   - Bewertung: Aufruf-/Konfigurationsfehler des Inventurlaufs, kein Anwendungs- oder Testfehler.

2. `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj -c Debug --no-build --results-directory ... -- --report-trx --report-trx-filename test-results-e2e.trx`
   - Ergebnis: Exit-Code 5, 0 ausgeführte Tests.
   - Grund: Das E2E-Projekt nutzt xUnit v3/MTP ohne die generische TRX-Erweiterung; `--report-trx` und `--report-trx-filename` wurden als unbekannte Optionen abgelehnt. Die funktionierenden xUnit-spezifischen Optionen sind `--report-xunit-trx` und `--report-xunit-trx-filename`.
   - Bewertung: Aufruffehler, kein Anwendungs- oder Testfehler.

3. Vollständiger E2E-Lauf mit korrekten xUnit-Optionen:
   - Kommando: `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory .../e2e -- --report-xunit-trx --report-xunit-trx-filename test-results-e2e.trx`
   - Start: 2026-12-11 06:18:47 +0100.
   - Manuell abgebrochen: ca. 2026-12-11 06:21 +0100, bevor ein Exit-Code oder TRX entstand.
   - Grund des Abbruchs: Die Discovery zeigte 261 Testfälle. Die große Mehrheit der Playwright-Klassen ist über `PlaywrightCollection` an eine gemeinsame xUnit-Collection gebunden und läuft damit innerhalb dieser Collection seriell; zusätzlich enthalten die Session-Expiry-Suites bewusst mehrminütige Zeitabläufe. Der Referenzbericht aus PR #648 dokumentiert für einen früheren vollständigen E2E-Versuch ebenfalls einen Abbruch nach mehr als 20 Minuten mit mindestens einem Timeout. Für die Bestandsaufnahme wurde daher zusätzlich ein gezielter Browser-Smoke-Test ausgeführt.
   - Nachweis des Starts: `dotnet-test-e2e.log` (nur Runner-Startlaut, kein Abschluss).
   - Bewertung: keine Aussage über Bestehen oder Scheitern der Gesamtsuite.

Der gültige Smoke-Lauf und sein TRX-Artefakt sind in `../tests.md` dokumentiert.

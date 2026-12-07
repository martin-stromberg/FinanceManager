# Querschnitt: projektweite Assertion-Nutzung

Die Anforderung betrifft eine projektweite Testkonvention: dieselbe externe Fluent-Syntax wird in allen drei Testprojekten und damit quer durch sämtliche fachlichen Testbereiche verwendet. Die vollständige Verteilung steht in [usage.md](usage.md); jeder syntaktische `.Should()`-Aufruf ist in [should-usage-index.md](should-usage-index.md) mit Datei und Zeile erfasst.

## Befundumfang

- 186 C#-Dateien enthalten mindestens einen syntaktischen `.Should()`-Aufruf.
- 130 Dateien enthalten eine lokale oder globale `using FluentAssertions;`-Anweisung.
- 3654 syntaktische `.Should()`-Aufrufe wurden gezählt.
- Außerhalb der drei Testprojekte wurden keine `using FluentAssertions;`-Zeilen und keine `PackageReference` auf FluentAssertions gefunden.
- Die drei Testprojekte referenzieren einander teilweise (`Integration` → `Tests`, `E2E` → `Integration`); dadurch sind gemeinsame Test-Hilfen und Fixtures ebenfalls Teil des Querschnitts.
- Einziger Fund außerhalb von Testcode und Projektdateien ist der dokumentarische Bibliotheksverweis `FinanceManager.Web/Components/Pages/Legal.razor:55` unter `ThirdParty_TestPackages`.

## Indexe

- [Verteilung und Datei-Tabelle](usage.md)
- [Vollständiger Zeilenindex aller `.Should()`-Aufrufe](should-usage-index.md)
- [Assertion-API-Häufigkeiten](assertion-apis.md)
- [Sonderfälle mit Fundstellen](special-cases.md)

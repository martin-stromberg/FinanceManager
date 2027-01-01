# FinanceManager

[![Tests](https://img.shields.io/github/actions/workflow/status/martin-stromberg/FinanceManager/pr-staging-ci.yml?label=Tests)](https://github.com/martin-stromberg/FinanceManager/actions/workflows/pr-staging-ci.yml)
[![Release](https://img.shields.io/github/actions/workflow/status/martin-stromberg/FinanceManager/release.yml?label=Release)](https://github.com/martin-stromberg/FinanceManager/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/martin-stromberg/FinanceManager)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Node.js](https://img.shields.io/badge/node-26.x-339933?logo=nodedotjs)](https://nodejs.org/)

`FinanceManager` ist eine Blazor-Server-Anwendung zur Verwaltung persönlicher Finanzen.  
Die Anwendung bündelt Stammdatenverwaltung, Kontoauszugsimport, Budget- und Reporting-Funktionen, Portfolio-Auswertungen sowie Setup- und Admin-Funktionen in einer gemeinsamen Weboberfläche.

## Überblick

Die Anwendung bietet unter anderem:

- **Authentifizierung und Benutzerverwaltung** über JWT-geschützte API-Endpunkte und ASP.NET Core Identity, inklusive Selbstbedienungs-Seite zum Ändern des eigenen Passworts (`/change-password`); aktive Navigation und Eingaben in Quick Edit halten die Sitzung, bei echter Inaktivität darf sie auslaufen (ohne periodischen Keepalive); bei abgelaufener Sitzung leitet die Anwendung zentral zum Login weiter und kehrt anschließend zur ursprünglichen Seite zurück
- **Konten, Kontakte, Sparpläne und Wertpapiere** mit Listen-, Detail- und Bearbeitungsbereichen sowie Verteilungen in der Bankübersicht; die Bankkonto-Detailansicht bietet ein strukturiertes Stammdatenpanel, Kennzahl- und Symbol-Infoboxen (aktueller Saldo mit Vormonatsvergleich, Symbol-Upload oder Auswahl aus einem Standardbild-Katalog) sowie ein Monatsdiagramm der Kontobewegung des Kalenderjahres mit Jahressummen für Einnahmen und Ausgaben — der Kontotyp ist nachträglich änderbar, bei regelgebundenen Typen (Kreditkarte) nach Sicherheitsabfrage; Kursstatistiken pro Wertpapier (Goldenes Kreuz, bärische Umkehrsignale mit Trendstatus) inkl. optionaler Startseiten-Benachrichtigungen
- **Kontoauszugsverarbeitung** mit Upload, Massenimport, Klassifizierung, Schnellbearbeitung und Buchung sowie CSV-/Excel-Export der Einträge eines Kontoauszugs; die Kontaktautomatik ordnet nur bei eindeutigem Namen-/Alias-Treffer zu — bei mehreren passenden Kontakten bleibt die Entwurfszeile offen, die Kandidaten werden im leeren Kontakt-Auswahlfeld der Zeilenkarte angeboten, und eine manuell gewählte Kontaktzuordnung bleibt bei erneuter Klassifizierung erhalten; Bankposten tragen eine Postenart (Eingang, Ausgang, Zins, Steuer), die bei der Klassifizierung automatisch über am Bankkonto verwaltete Kontierungsregeln — mit Vorzeichen-Fallback — bestimmt wird, in der Entwurfszeile manuell korrigierbar ist und per Ribbon-Aktion am Konto in einem Hintergrundtask für alle gebuchten Posten neu bewertet werden kann; Kreditkarten-Abrechnungskonten (`AccountType` `CreditCard`) werden dabei als Aufteilung (Split) über die Abbuchungszeile des Girokontos indirekt gebucht; die Verbuchung schreibt die erzeugten Posten, Kontosalden und Auswertungsaggregate — einschließlich des automatischen Ersetzens vorläufiger Buchungen — atomar in einer gemeinsamen Alles-oder-nichts-Ausführung fort und meldet konkurrierende Buchungen als wiederholbaren Konflikt, statt Teilzustände zu hinterlassen; die Umsatz-CSV-, MT940-Text- und camt.052-ZIP-Exporte der Sparkasse werden automatisch erkannt und unverändert importiert — Details in der [Anwenderdokumentation](Docs/help/kontoauszuege-und-import/beschreibung.md)
- **Budget- und Reporting-Funktionen** inklusive Budget-Kategorien, -Zwecken, -Regeln und Berichten; der Filterdialog der Berichte bietet je Buchungsart (Bank, Kontakt, Sparplan, Wertpapier) beliebig viele Freitext-Filter (ODER-verknüpft, Groß-/Kleinschreibung ignorierend, je max. 500 Zeichen) auf Verwendungszweck und Buchungsbeschreibung — in Berichtsfavoriten gespeicherte Textfilter wirken automatisch auch auf die KPI-Kacheln der Startseite; jede Betragszelle der Berichtsspalten Betrag, Vorperiode und Vorjahr öffnet per Symbolbutton ein Overlay mit den zugrunde liegenden Einzelposten (Drill-down ohne Verlassen des Berichts); die Vergleichsoption „Hochrechnung“ projiziert wiederkehrende Vorjahresposten aller Buchungsarten (Bank, Kontakt, Sparplan, Wertpapier) in die aktuelle Periode und listet die erwarteten Posten je Entität im Detail-Overlay — einzelne Erwartungen lassen sich pro Berichtsfavorit ausblenden und wieder einbeziehen
- **Portfolio-Analyse** mit Bericht und benutzerspezifischer KPI-Konfiguration; die Kacheln umfassen Depotstruktur, Performance, Cashflow (Dividenden-Kachel zeigt Netto-Dividenden nach Steuerabzug), Risikoanalyse sowie „Depotentwicklung Jahreswechsel" (kombiniertes Linien-/Balkendiagramm aus Depotwert und Netto-Dividenden je Kalenderjahr, Jahrestabelle, Zeitraum-Filter und umschaltbare Rendite-Basis Jahresanfangswert/Yield on Cost) — Portfoliobericht, Einzelwertpapier-Renditeanalyse und das positionsbezogene `openQuantity` der Wertpapier-API/MCP-Auskünfte verwenden denselben kanonisch stornoaufgelösten Buchungsbestand: vollständig verknüpfte Storno-Paare werden als Ganzes eliminiert (werthaltig anomale Paare zusätzlich als Datenqualitätsbefund), unvollständige oder widersprüchliche Restbuchungen bleiben wirksam und werden kompakt mit ihrer Wirkung ausgewiesen; negative Bestandsgrößen bleiben als Buchungsinkonsistenz sichtbar statt still begrenzt oder als Leerverkauf interpretiert zu werden, und positive FIFO-Restlots ohne rechnerischen Nettobestand werden als Phantompositionsbefund statt als Position ausgewiesen; aktuelle und historische Marktwerte werden positionsweise in EUR umgerechnet, FX-Ersatz-/Manualkurse und unvollständige Bewertungen werden sichtbar ausgewiesen, und manuelle benutzerbezogene FX-Kurse können direkt im Bericht gepflegt werden
- **Kontenintegrität** mit einmaligem, nicht blockierendem Kontenabgleich beim ersten Start nach dem Update inklusive persistentem Abgleichsprotokoll (alter/neuer Kontostand, Differenz und berichtigte Periodenwerte je Konto) sowie laufendem stündlichen Integritätsmonitor; Befunde erscheinen als Startseiten-Benachrichtigungen an den Kontobesitzer, Monitor-Störungen als Warnung an Administratoren — Details in der [Anwenderdokumentation](Docs/help/kontenintegritaet/beschreibung.md)
- **Responsive Datentabellen** in allen Listen-Übersichten: die Tabellen füllen in der Desktop-Ansicht die verfügbare Breite ohne horizontale Scrollleiste, Spalten schrumpfen proportional, zu breite Zellinhalte werden einzeilig mit „…“ gekürzt und bleiben per Mouse-Over-Tooltip vollständig lesbar; unter 900 px zeigt sich unverändert die mobile Kartenansicht
- **Betriebsfunktionen** wie Backups, Update-Steuerung, Help-System und Well-Known-Endpunkte (`security.txt`, `/.well-known/change-password` mit administrierbarem Weiterleitungsziel)
- **MCP-Server** (`/mcp`, Streamable HTTP) für den benutzerbezogenen Zugriff externer KI-Systeme: Personal-Access-Tokens, 5 Freigabestufen mit feingranularen Scopes und Filtern, genehmigungspflichtige Aktionen über eine persistente Queue mit Genehmigungscenter sowie revisionssichere, hash-verkettete Audit-Protokollierung

Bei der Erstregistrierung, wenn noch kein Benutzer vorhanden ist, wird der Start auf die Registrierungsseite umgeleitet. Nur der erste Benutzer sieht dort die Checkbox `Demodaten anlegen`; ist sie aktiviert, erstellt ein Hintergrundtask nach der Registrierung den vollständigen Demo-Datenbestand. Der Fortschritt ist auf der Startseite in der Background-Task-Anzeige sichtbar.

Die Selbstregistrierung ist auf den ersten Benutzer beschränkt: Sobald ein Konto existiert, werden weitere Benutzer von einem Administrator angelegt. Über die Konfiguration `Auth:AllowSelfRegistration` lässt sich die offene Registrierung wieder aktivieren.

## Screenshots

Die Screenshots zeigen die Anwendung nach einer Erstregistrierung mit aktivierter Demodaten-Option:

![Demo-GIF](Docs/screenshots/demo.gif)

## Tech-Stack

- **.NET 11 / ASP.NET Core**
- **Blazor Server** mit interaktiven Razor Components
- **Entity Framework Core 11** mit **SQLite**
- **ASP.NET Core Identity** und **JWT-Bearer-Authentifizierung**
- **xUnit v3** und **bUnit** für Unit-/Komponententests
- **Microsoft.Playwright** für End-to-End-Tests
- **Node.js 26.x** für Release-/Versionsskripte und GitHub-Workflows

Zusätzlich wird die lokale Paketquelle `external/msTools.Updater` für das Update-Paket verwendet.

## Projektstruktur

Verbindliche Ablage- und Benennungsregeln einschließlich Bestandsausnahmen stehen ausschließlich in [AGENTS.md](AGENTS.md#projektstruktur-und-ablagekonventionen). Diese Übersicht beschreibt die Zuständigkeiten der Projekte.

Die Solution `FinanceManager.sln` enthält aktuell diese Projekte:

```text
FinanceManager.Web                      Blazor Server UI, API-Controller, Hosting
FinanceManager.Application              Anwendungslogik und Services
FinanceManager.Domain                   Domänenmodelle
FinanceManager.Infrastructure           Persistenz, Integrationen, Auth- und Setup-Infrastruktur
FinanceManager.Shared                   Gemeinsame DTOs und API-Client-Typen

FinanceManager.Tests                    Unit- und Komponenten-Tests
FinanceManager.Tests.Integration        Integrationstests
FinanceManager.Tests.E2E                End-to-End-Tests mit Playwright

tools/FinanceManager.HelpSearchIndexGenerator
                                        Build-Tool für Help-Suchindizes
```

## Voraussetzungen

Für die lokale Ausführung der Webanwendung:

- .NET SDK **11.0** oder neuer innerhalb der .NET-11-Linie (mindestens `11.0.100`)

Das Repository pinnt die SDK-Linie über `global.json` (`11.0.100`, `rollForward: latestFeature`, keine Vorabversionen). Dadurch verwenden `dotnet`-Befehle lokal reproduzierbar ein `11.0.*`-SDK, auch wenn zusätzlich ein neueres Haupt-SDK installiert ist. Neuere Patches und Feature-Bänder innerhalb von .NET 11 sind zulässig; die CI installiert entsprechend `11.0.x`. Ohne installiertes .NET-11-SDK schlägt der Start der `dotnet`-CLI mit einem SDK-Auflösungsfehler fehl.

Zusätzlich für Release-/CI-nahe Aufgaben:

- Node.js **26.x**

## Lokal starten

```bash
dotnet restore
dotnet build FinanceManager.sln
dotnet run --project FinanceManager.Web
```

Entwicklungsprofile aus `FinanceManager.Web/Properties/launchSettings.json`:

- `http://localhost:5208`
- `https://localhost:7013`

Details zu Demodaten, Konfiguration, Authentifizierung, API-Endpunkten, Tests und Git-Hooks finden sich in [Docs/development.md](Docs/development.md).

Die zeitabhängigen Session-E2E-Tests verwenden regulär drei Minuten Tokenlaufzeit mit proportionalem Erneuerungsfenster; die vier langen Pflichtfälle benötigen zusammen etwa 14 Minuten statt über 40 Minuten. Mit `E2E_SESSION_LIFETIME_MINUTES=30` bleibt der Referenzlauf mit produktiven Zeitwerten verfügbar. Details stehen in der [Testdokumentation](Docs/development.md#tests).

## Weitere Informationen

- [Entwickler- und Betriebsdokumentation](Docs/development.md) — Lokale Entwicklung, Demodaten, Konfiguration, Authentifizierung, API-Endpunkte, Tests und Git-Hooks
- [Help-Dokumentation](Docs/help/index.md) — Anwenderdokumentation für alle Funktionsbereiche
- [Screenshot-Erzeugung](Docs/screenshot-generation.md) — Anleitung zur Erneuerung der README-Screenshots
- [CI/CD und Branch-Strategie](CI-CD.md) — Workflows, Quality Gates und Release-Prozess
- [Contributing](CONTRIBUTING.md) — Richtlinien für Mitwirkende
- [Bekannte Einschränkungen](Docs/known-issues.md) — Aktuell bekannte Probleme
- [Changelog](CHANGELOG.md)
- [Kumulative Lifecycle-Historie](changes.log) — Änderungen seit Einführung dieses Protokolls
- [Release Notes](Docs/RELEASE_NOTES.md) — Änderungen gegenüber der aktuellen Releaseversion
- [Lizenz](LICENSE)

## Repository

- GitHub: `martin-stromberg/FinanceManager`
- Issues: bitte über die GitHub-Issue-Verwaltung des Repositories melden

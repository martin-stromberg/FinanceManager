# Test-Ergebnisse

Unabhängige Verifikation durch den Tests-Schritt des Lifecycles, 2026-12-19 (fünfter Lauf, erster Lauf für den erweiterten Umfang mit Kontoauszug-Hinweis im Dialogtext, `statementDraft`-Query-Parameter, Linked-Aktion `OpenStatementDraft` und zentralisierter E2E-Stabilitätswarte), Branch `task/issue-584-cb11120c5d0e47a9b656333674719cde-fix-storno-von-wertpapier-post` (Arbeitsstand = Planungscommit `4b45a09b` + uncommittete Implementierung). Alle Zähler stammen aus selbst ausgeführten Läufen dieser Verifikation (Nachweise im Abschnitt `Ausführungsnachweise`); keine Angaben wurden aus Implementierungs- oder Vorberichten übernommen.

## Ergebnis

**Status:** Keine Fehler

Alle Suiten vollständig grün: Unit/bUnit **3512/3512**, Integration **249/249**, E2E-Gesamtsuite **314/314**, Node-Skripttests **45/45**. Alle sechs Pflicht-E2E-Szenarien des erweiterten Plans existieren, liefen innerhalb der E2E-Gesamtsuite und sind bestanden — darunter die beiden neuen Tests `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` und `ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkStaysDisabled`. Die reale Browser-Abnahme mit DB-Gegenproben und Pflicht-Sichtprüfung der vier frischen Abnahme-Screenshots ist ohne Defekt.

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Happy Path komplett: Dialog mit neuem Text inkl. Kontoauszug-Hinweis (assertiert: enthält „Kontoauszug"/„statement draft" und „verworfen"/„discard", enthält nicht „Buchungsgruppe"/„posting group"), geometrische Assertions, Modalität, Navigation mit `statementDraft=`-Query-Parameter, aktivierter Link, DB-Vorab-Gegenprobe (keine Stornierung vor Bestätigung) und Gruppen-Gegenprobe | `PostingReversalPlaywrightTests.ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Bestanden |
| Linknavigation: `#OpenStatementDraft` → anwendungsrelative URL `card/statement-drafts/{draftId}` (gleiche Draft-ID wie im Query-Parameter), stabile Kontoauszug-Karte, DB-Gegenprobe `OriginalFileName` `REVERSAL_…` | `PostingReversalPlaywrightTests.ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` | Bestanden |
| Direktaufruf ohne Query-Parameter: `#OpenStatementDraft` deaktiviert, kein Fehler | `PostingReversalPlaywrightTests.ReverseSecurityPosting_DirectAccessWithoutQueryParam_LinkStaysDisabled` | Bestanden |
| Abbrechen zustandsneutral | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | Bestanden |
| Deaktivierte Dialoge → sofortige Ausführung ohne Dialog | `PostingReversalPlaywrightTests.ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` | Bestanden |
| Serverseitige Ablehnung nach Bestätigung ohne Teilstornierung | `PostingReversalPlaywrightTests.ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Bestanden |
| Verhaltensgleichheit der zentralisierten Stabilitätswarte (`BlazorServerSync.WaitForStableElementAsync`) in listenbasierten Klassen über `ListPageGateway` | `ListTableLayoutPlaywrightTests` (5/5), `ListNavigationPlaywrightTests` (9/9), `ConfirmationDialogE2ETests` (4/4) — alle in der Gesamtsuite | Bestanden |
| Malformed `statementDraft`-Parameter (Parsing-Pfad) | bUnit `CardPageBackNavigationTests.CardPage_MalformedStatementDraftQueryParam_IsIgnored` — plangemäß bewusst bUnit statt E2E, in der Unit-Suite grün | Bestanden (bUnit) |
| Unterbrechung bei offenem Dialog | laut `plan-check.md` nicht als automatisierter E2E-Test erforderlich (kein mutierender Aufruf vor der Entscheidung, kein fortsetzbarer Prozess) | Nicht erforderlich mit Begründung |

Alle Pflicht-E2E-Szenarien wurden im selbst ausgeführten Gesamtlauf ausgeführt und sind grün (TRX-verifiziert, siehe Ausführungsnachweise).

## Reale End-to-End-Abnahme

Die `PlaywrightWebAppFixture` startet die reale Anwendung `FinanceManager.Web` als eigenen Server-Prozess (beobachtet als separate `dotnet.exe`-Prozesse während des Laufs) gegen eine reale SQLite-Datenbank und steuert sie über einen echten Chromium-Browser — kein Mock, kein simulierter Host. Die Akzeptanzszenarien aus `plan.md` wurden dadurch real vom Nutzerklick (`#Reverse`-Ribbon) über den modalen Dialog bis zur sichtbaren und persistierten Wirkung durchgespielt; die Datenbank-Gegenproben (keine Storno-Marker solange der Dialog wartet; vollständige Gruppen-Gegenbuchungen nach Bestätigung; `REVERSAL_…`-Entwurf als Linkziel) sind in den realen Browserfluss eingebettet. Der Plan selbst benennt in der Nachweis-Spalte der Akzeptanzszenarien genau diese E2E-Tests plus Screenshots als Abnahme-Nachweis. Die Abnahme-Screenshots wurden während dieses realen Laufs frisch erzeugt (Dateizeitstempel 2026-12-19 02:14, mitten im Suite-Zeitfenster 01:47–02:42) und einzeln gesichtet (nächster Abschnitt).

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| 1 — Happy Path: `#Reverse` → lokalisierter modaler Dialog mit neuem Kontoauszug-Hinweistext → Bestätigen → Navigation zur Storno-Buchung mit `statementDraft`-Query-Parameter → Linked-Aktion `Kontoauszug` aktiviert → Klick → Kontoauszug-Karte des serverseitig erzeugten Entwurfs (`REVERSAL_…`), dort verwerfen/erneut kontieren möglich | Real gestartete Anwendung, echte Browser-Session, DB-Gegenproben, Screenshots `posting-reversal-confirmation-dialog.png` / `posting-reversal-confirmed-card.png` / `posting-reversal-statement-draft.png` | Bestanden |
| 2 — Abbruch zustandsneutral: keine Storno-Marker, keine Gegenbuchungen, Karte unverändert | Real gestartete Anwendung, Browser-Session, DB-Gegenprobe, Screenshot `posting-reversal-cancelled-card.png` | Bestanden |
| 3 — Deaktivierte Bestätigungen: kein Dialog, direkte Stornierung inkl. Navigation | Real gestartete Anwendung, Browser-Session, DOM-/DB-Gegenprobe | Bestanden |
| 4 — Direktaufruf ohne Query-Parameter: Linked-Aktion deaktiviert, kein Fehler; malformed Parameter ohne Fehler ignoriert | Real gestartete Anwendung (fehlender Parameter, E2E) plus bUnit (malformed GUID) | Bestanden |
| 5 — Unterbrechung bei offenem Dialog | Kein fortsetzbarer Prozess; laut Plan/plan-check kein eigener automatisierter Nachweis erforderlich | Nicht erforderlich mit Begründung |
| 6 — Serverseitige Ablehnung nach Bestätigung: Fehlermeldung auf der Karte, keine Teilstornierung | Real gestartete Anwendung, Browser-Session, DB-Gegenprobe | Bestanden |

## Sichtprüfung der Abnahme-Screenshots

**Status:** Alle geprüft, keine Defekte

Jeder der vier frischen, in diesem Lauf erzeugten Abnahme-Screenshots (2026-12-19 02:14, 1280 px breit, FullPage) wurde einzeln visuell geöffnet und auf Überlauf, abgeschnittene Texte, falsche Breiten, leere Großflächen und Überlagerungen geprüft.

| Screenshot | Szenario | Ergebnis |
|------------|----------|----------|
| `posting-reversal-confirmation-dialog.png` | 1 — geöffneter Bestätigungsdialog | Unauffällig — Hintergrund über den gesamten Viewport abgedunkelt (Modalität sichtbar), Dialog zentral und vollständig im sichtbaren Bereich; Titel „Stornierung bestätigen", der neue mehrzeilige Text ist vollständig lesbar inklusive des Kontoauszug-Hinweises („…wird ein offener Kontoauszug erstellt, in dem sie verworfen oder erneut kontiert und gebucht werden kann…"), ohne den Modellbegriff „Buchungsgruppe"; `Abbrechen`/`Bestätigen` und Schließen-`×` klar erkennbar, nichts abgeschnitten, kein Überlauf. |
| `posting-reversal-confirmed-card.png` | 1 — Storno-Buchung nach Bestätigung | Unauffällig — Karte der Storno-Buchung mit positivem Betrag `1.000,00`, Datum/Valuta `01.05.2025`, Art `Security-Buy`, Verwendungszweck `REVERSAL: ETF Kauf` vollständig sichtbar; Ribbon mit Gruppen NAVIGIEREN/AKTIONEN/VERKNÜPFTE INFORMATIONEN, darunter die Linked-Aktion `Kontoauszug` aktiv dargestellt; keine Fehlermeldung, keine Layout-Defekte. Der Seitenkopf „Kontoauszüge" ist designkonform (`MainLayout.razor`:280 ordnet `postings`/`statement-drafts` diesem Navigationsabschnitt zu). |
| `posting-reversal-statement-draft.png` | 1 — Kontoauszug-Karte nach Linknavigation | Unauffällig — Kontoauszug-Karte mit Datei `REVERSAL_45fb06eb-…`, Bankkonto `E2E Reversal Account`, Status `Draft`, Einträge `1 (1)`, Summe `-1.050,00`; Eintragsliste mit der offenen Originalbuchung `ETF Kauf` (Wertpapier `E2E Test ETF`, Status `Offen`) vollständig und ohne abgeschnittene Inhalte; „Listenende" sichtbar. Randnotiz außerhalb der Bewertung: Das Label der aktiven Ribbon-Schaltfläche `Schnellbearbeitung` ist breiter als die teal farbene Aktiv-Markierung um das Icon; der Text ist vollständig lesbar, nicht abgeschnitten und überlappt kein Nachbarelement — bei inaktiven Small-Ribbon-Aktionen derselben Karte wird gar keine Box gezeichnet, die Markierung ist ein Akzent um das Icon und keine Container-Grenze (Vergleichssichtung gegen `s1-securities-view-ribbon-filtered.png`). Diese Darstellung gehört zur unveränderten Kontoauszug-Karte und ist kein Befund dieser Änderung; sie wird den frischen Review-Befunden zur Kenntnisnahme mitgegeben. |
| `posting-reversal-cancelled-card.png` | 2 — Zustand nach Abbruch | Unauffällig — Originalkarte `ETF Kauf` mit `-1.000,00` vollständig und unverändert, kein Dialog, keine Fehlermeldung, kein Layout-Überlauf; die Aktion `Stornieren` ist wieder aktiv dargestellt. |

## Ausführungsnachweise

| Behauptung / Nachweis | Selbst ausgeführter Befehl oder geprüftes Artefakt | Ergebnis / Beleg |
|------------------------|----------------------------------------------------|------------------|
| Build der gesamten Solution vor den Tests, 0 Fehler | `dotnet build FinanceManager.sln --no-restore` (Log `build_rt.log`) | `0 Fehler`, 39 bestehende Warnungen, Exit 0, 9 s |
| Unit/bUnit-Suite vollständig | `dotnet test FinanceManager.Tests/FinanceManager.Tests.csproj --no-build -c Debug --results-directory TestResults/rt-unit -- --filter-not-trait "Category=OsInterface" --report-xunit-trx … --coverage --coverage-output-format cobertura …` (Log `rt_unit.log`, TRX `TestResults/rt-unit/test-results-regular-tests.trx`) | Testlaufzusammenfassung „Bestanden!": gesamt **3512**, fehlgeschlagen **0**, erfolgreich **3512**, übersprungen **0**, Dauer 58 s 700 ms, Exit 0 |
| Geplante neue Unit-/bUnit-Tests einzeln verifiziert | TRX-Auswertung `TestResults/rt-unit/test-results-regular-tests.trx` | `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam`, `GetRibbonRegisters_OpenStatementDraft_Disabled_WhenNoStatementDraftId`, `GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl`, `CardPage_MalformedStatementDraftQueryParam_IsIgnored`, `GetRibbonRegisters_GroupOrder_PlacesLinkedLast_WithOpenStatementDraft`, `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn`, `ReversePostingRibbonResources_Exist_DeAndEn`, `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` — alle `Passed` |
| Integrations-Suite vollständig | `dotnet test FinanceManager.Tests.Integration/… --coverage …` (Log `rt_it.log`) | „Bestanden!": gesamt **249**, fehlgeschlagen **0**, erfolgreich **249**, übersprungen **0**, Dauer 7 min 27 s 391 ms, Exit 0 |
| E2E-Gesamtsuite vollständig | `dotnet test FinanceManager.Tests.E2E/FinanceManager.Tests.E2E.csproj --no-build -c Debug --results-directory TestResults/rt-e2e -- --report-xunit-trx …` (Log `rt_e2e.log`, TRX `TestResults/rt-e2e/test-results-e2e-tests.trx`) | „Bestanden!": gesamt **314**, fehlgeschlagen **0**, erfolgreich **314**, übersprungen **0**, Dauer **34 min 47 s 288 ms**, Exit 0 |
| Pflicht-E2E-Szenarien im Lauf enthalten und bestanden | TRX-Auswertung (314 Einträge, 314 `Passed`, 0 `Failed`): alle sechs `PostingReversalPlaywrightTests`-Szenarien einzeln namentlich verifiziert; `ListTableLayout` 5/5, `ListNavigation` 9/9, `ConfirmationDialogE2E` 4/4 `Passed` | Bestanden |
| Node-Skripttests | `npm run test:release-version` (Log `rt_node.log`) | `tests 45`, `pass 45`, `fail 0`, Exit 0 (2,9 s) |
| Reale Abnahme und Screenshots | Suite-Lauf mit realem Server-Prozess (prozessweise beobachtet), Dateizeitstempel der vier Screenshots 2026-12-19 02:14 innerhalb des Laufzeitfensters; jedes Bild mit dem Lesewerkzeug geöffnet und gesichtet | 6/6 Abnahmeszenarien bestanden bzw. begründet nicht erforderlich; Sichtprüfung ohne Defekt |
| Coverage-Auswertung | Eigene Python-Auswertung (`TestResults/cov_analyze.py`) der beiden selbst erzeugten Cobertura-Dateien `TestResults/rt-unit/coverage.cobertura.xml` + `TestResults/rt-it/coverage.cobertura.xml`, Max-Merge pro Datei/Zeile | Gesamt 71,4 % (214.848/300.923) inkl. Testassemblys; **Produktiv 88,9 %** (214.817/241.508) |
| Ressourcen-Symmetrie de/en/neutral | Eigene Auswertung der drei `Pages*.resx` | Je 1.513 Keys, keine Duplikate; `Confirmation_ReversePosting_Message`/`_Title` und `Ribbon_OpenStatementDraft` in allen drei Dateien vorhanden; deutscher Text ohne „Buchungsgruppe" und mit Kontoauszug-Hinweis |

Hinweis zur Ausführungsumgebung: Die drei dotnet-Suiten laufen über Microsoft.Testing.Platform; die VSTest-Option `--logger` wird abgelehnt — verwendet wurde die CI-identische MTP-Syntax aus `.github/workflows/pr-staging-ci.yml`. Unit- und Integrationstests liefen parallel zur E2E-Suite, nach deren Ende verblieb die E2E-Suite allein; die E2E-Gesamtdauer (34 min 47 s) liegt im Bereich des Vorlaufs (33 min 46 s), ein parallelitätsbedingter Einfluss auf das Ergebnis ist nicht erkennbar (0 Fehlschläge, keine Flakes).

## Zusammenfassung

- Gesamt (Unit/bUnit + Integration + E2E + Node): **4120**
- Bestanden: **4120**
- Fehlgeschlagen: **0**
- Übersprungen: **0**

Einzelläufe:

| Lauf | Ergebnis |
|------|----------|
| `dotnet build FinanceManager.sln --no-restore` | 0 Fehler (39 bestehende Warnungen) |
| `FinanceManager.Tests` (Unit/bUnit, mit Coverage) | **3512/3512 bestanden** (58 s 700 ms) |
| `FinanceManager.Tests.Integration` (mit Coverage) | **249/249 bestanden** (7 min 27 s 391 ms) |
| `FinanceManager.Tests.E2E` Gesamtsuite | **314/314 bestanden** (34 min 47 s 288 ms) |
| Node-Skripttests (`npm run test:release-version`) | **45/45 bestanden** (2,9 s) |

## Testabdeckung

**Abdeckung:** Produktivabdeckung **88,9 %** (214.817/241.508 coverable lines, Max-Merge der Cobertura-Daten aus Unit- und Integrationstests, Testassemblys und `tools/` ausgenommen). Gesamt inkl. instrumentierter Testassemblys: 71,4 % (214.848/300.923). E2E-Tests sind nicht coverage-instrumentiert; rein browserseitig ausgeübte Razor-/Controller-Pfade erscheinen daher schlechter abgedeckt, als sie real durch die 314 grünen E2E-Tests ausgeübt werden. Detailartefakte: `TestResults/rt-zero-files.txt`, `TestResults/rt-low-files.txt`.

| Datei | Abdeckung |
|-------|-----------|
| `FinanceManager.Web/ViewModels/Postings/Common/PostingsCardViewModel.cs` (geänderte Produktivdatei) | 77,5 % (100/129) — die neuen Storno-/Query-Parameter-/Linked-Pfade sind durch die dedizierten neuen Tests und die E2E-Browserausübung abgedeckt |
| `FinanceManager.Web/Services/ConfirmationService.cs` | 87,1 % (88/101) |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` | 84,0 % (21/25) |
| `FinanceManager.Web/Components/Shared/ConfirmationDialogHost.razor` | 100,0 % (12/12) |
| `FinanceManager.Infrastructure/Postings/PostingReversalService.cs` (unverändert) | 93,3 % (334/358) |
| `FinanceManager.Web/Controllers/PostingsController.cs` (unverändert) | 31,9 % (88/276) — pre-existing; browserseitig ausgeübte Pfade sind ohne E2E-Instrumentierung unsichtbar |

## Fehlende Tests

Quelle: Coverage-Daten der Unit- und Integrationstests; E2E ist nicht instrumentiert. Wie in den Vorberichten zählen für die Nullabdeckungsliste nur Dateien mit mindestens drei coverable lines.

Die Auswertung enthält **69 Produktivdateien mit 0 % Zeilenabdeckung** (70 einschließlich `tools/`). Verteilung: `FinanceManager.Application` 2, `FinanceManager.Domain` 1, `FinanceManager.Infrastructure` 7, `FinanceManager.Shared` 13, `FinanceManager.Web` 46 (vollständige Liste: `TestResults/rt-zero-files.txt`). Das ist pre-existing projektweiter Bestand, kein Befund dieser Änderung: Die geänderte zentrale Produktivdatei `PostingsCardViewModel.cs` besitzt dedizierte Testdateien und 77,5 % Abdeckung; `CardPage.razor` und die geänderten Ressourcen werden durch die grünen E2E-, bUnit- und Ressourcentests ausgeübt. Für diese Anforderung entstehen keine ungetesteten neuen Produktivdateien.

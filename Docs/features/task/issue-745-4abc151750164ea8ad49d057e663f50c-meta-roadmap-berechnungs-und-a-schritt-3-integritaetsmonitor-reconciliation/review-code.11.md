# Code-Review der Befundschließung aus Durchgang `.10` (fokussierte Gegenprüfung)

Unabhängige technische Nachprüfung des uncommitteten Arbeitsstands nach der Korrektur der drei
kleinen Befunde aus `review-code.10.md`: InnerException-Erhalt beim Kontext-Rethrow im
`SetupImportService`, Präzisierung der widersprüchlichen Before-Texte in den Ressourcen sowie
Verstärkung des Executor-Lokalisierungsguards mit Laufzeit-Regressionsschutz für parametrisierte
Schlüssel. Dieses Review ersetzt die vorherige Kopie dieser Datei; die früheren Durchgänge bleiben
als `review-code.1.md` bis `review-code.10.md` archiviert. Produkt- und Testcode wurden nicht
geändert; kein Commit, kein Push, kein Branchwechsel. Dies ist kein Gatter und keine Gesamtabnahme,
sondern die von `.10` selbst empfohlene kurze fokussierte Gegenprüfung.

## Status

**Status:** Keine Befunde

Alle drei Befunde aus `review-code.10.md` sind geschlossen, die fokussierten Nachweise sind grün,
und die kleine Änderungsfläche der Korrekturen zeigt keine neuen Risiken. Die bekannten, bereits in
früheren Durchgängen benannten Restlücken (kleine Race-Lücke des optimistischen Capture-Modells,
pre-existing Kulturvererbung der Hintergrundtasks, Fallback-Schere für künftig unbekannte
ErrorCodes) bleiben als dokumentierte Follow-ups bestehen, sind aber keine neuen Befunde dieses
Stands und waren auch in den früheren grünen Durchgängen bewusst akzeptiert.

**Abnahme-Empfehlung: Die formale erneute Abnahme der Tasks 175/178 kann jetzt starten.**

Begründung siehe Abschnitt „Gesamteinordnung für die Abnahme 175/178".

## Prüfumfang

- `FinanceManager.Application/Accounts/AccountBaselineCaptureIncompleteException.cs` — neuer
  InnerException-Konstruktor und Bestandskonstruktor.
- `FinanceManager.Infrastructure/Setup/SetupImportService.cs` — Rethrow des eingebetteten
  Final-Rebuild-Abbruchs (Zeilen 1791-1802) sowie die beiden direkten Wurfstellen (Zeilen 248,
  1777).
- `FinanceManager.Infrastructure/Aggregates/PostingAggregateService.cs:165` — innerer Erzeuger.
- Ressourcen `FinanceManager.Web/Resources/Pages.resx`, `Pages.de.resx`, `Pages.en.resx` sowie
  `Resources/Controllers/Controller.de.resx` und `Controller.en.resx` — die finalen Texte der Keys
  `Err_Backup_RestoreAbortedBeforeChanges` / `Err_Backup_RestoreInterruptedAfterImport` (Pages,
  Zeilen 4072-4077) bzw. `API_Backup_Err_Backup_*` (Controller, Zeilen 134-143).
- `FinanceManager.Tests/Web/Services/TaskExecutorLocalizationTests.cs` — verstärkter Regex,
  Verengungs-Invariante und neuer Laufzeittest.
- `FinanceManager.Tests/Infrastructure/Accounts/AccountBaselineCaptureCompletenessTests.cs`
  (Zeilen 517-586) — Inner-Chain-Assertion des Substitutionstests.
- Alle produktiven Konstruktionsstellen der Capture-Exception (Volltextsuche) und die
  Argumentzahlen der parametrisierten Executor-Aufrufe in `BookingTaskExecutor.cs`,
  `ClassificationTaskExecutor.cs`, `PostingTypeReevaluationTaskExecutor.cs`.

## Altbefundschließung

### Befund 1 aus `.10` (fehlende InnerException beim Kontext-Rethrow) — geschlossen

`AccountBaselineCaptureIncompleteException.cs:39-45` enthält den neuen Konstruktor mit
`Exception? innerException`, der an `base(BuildMessage(...), innerException)` weiterreicht. Der
Bestandskonstruktor (Zeile 24-27) delegiert mit `null` — die API bleibt für die drei bestehenden
Wurfstellen unverändert, die Änderung ist rein additiv. Der Rethrow im `SetupImportService`
(Zeile 1801) übergibt die gefangene Exception `captureEx` als Inner-Exception und kopiert `UserId`
und `MissingAccountCount` aus dem Original; nur die `AbortStage` wird bewusst auf
`AfterDataImport` korrigiert. Damit bleibt der tatsächliche innere Wurfort des Rebuilds samt
Stack in der Diagnose erhalten, während die äußere, zustandswahre Stufe die Lokalisierung steuert.

Prüfung auf Serialisierungs-/Property-Verluste: Die Exception ist `sealed`, erbt von
`InvalidOperationException` und hat keine eigenen serialisierungsrelevanten Member; unter
modernem .NET ist die klassische `ISerializable`-Exception-Serialisierung obsolet, ein Verlust
entsteht nicht. Alle drei get-only Properties (`UserId`, `MissingAccountCount`, `AbortStage`)
werden im neuen Konstruktor vollständig gesetzt; der Wrap verliert keinen Zustand, weil die
kopierten Werte identisch zum Original sind und die beabsichtigt geänderte Stufe der ganze Zweck
des Wraps ist. Die Message wird aus denselben Parametern neu gebaut und beschreibt durch die
korrigierte Stufe jetzt zutreffend den Post-Import-Zustand — die innere Message bleibt als
Inner-Exception-Diagnose erhalten. Die API ist sinnvoll: optionaler Inner-Parameter als letztes
Argument entspricht dem .NET-Exception-Idiom, die Dokumentation (Zeilen 29-38) begründet den
Einsatzzweck.

Testseitig assertiert `AccountBaselineCaptureCompletenessTests.cs:582-586` den Typ der Inner-
Exception, deren ursprüngliche (kontextblinde) Stufe `BeforeDataChanges` sowie die Identität von
`UserId` und `MissingAccountCount` zwischen innen und außen. Das belegt die Kette hinreichend.

### Befund 2 aus `.10` (widersprüchliche Before-Texte) — geschlossen

Die finalen Texte (hier de, en sinngemäß identisch):

- **Before (de, Pages.de.resx:4073 / Controller.de.resx:135):** „Die Wiederherstellung wurde
  abgebrochen, bevor Finanz- oder abgeleitete Auswertungsdaten verändert wurden, weil parallel
  laufende Schreibvorgänge den vollständigen Nachweis der Ausgangswerte verhindert haben.
  Allenfalls interne Abgleichsnachweise wurden ergänzt. Bitte starten Sie die Wiederherstellung
  erneut, sobald die parallelen Vorgänge abgeschlossen sind."
- **Before (en, Pages.en.resx:4073 / Controller.en.resx:139):** „The restore was aborted before
  any financial or derived evaluation data was changed because concurrent write operations
  prevented the complete evidence of the initial values. At most internal reconciliation evidence
  entries were added. Please start the restore again once the concurrent operations have finished."

Der frühere Widerspruch — pauschale „keine Daten verändert"-Aussage, obwohl der Pre-Capture
interne Abgleichsnachweise ergänzen kann — ist beseitigt: Die Aussage ist jetzt auf „Finanz- oder
abgeleitete Auswertungsdaten" qualifiziert und benennt die allenfalls ergänzten internen
Abgleichsnachweise ausdrücklich. Das ist zustandswahr: `SetRestoreStarted`/Capture-Ergänzungen am
Abgleichprotokoll sind interne Nachweise, keine Finanzdaten. Die After-Texte
(Pages:4076 / Controller:138,142) sind unverändert konsistent und beschreiben den
teilweise angewendeten Zustand korrekt.

Äquivalenz de/en: Beide Sprachen sind strukturell und inhaltlich parallel (Abbruchgrund,
qualifizierte Datenkategorie, Abgleichsnachweis-Vorbehalt, Wiederholungsempfehlung). Die neutrale
`Pages.resx` trägt den englischen Text — konsistent mit dem Projekt-Fallback-Muster. Die
Platzhalterfreiheit ist hier korrekt, da die Schlüssel unparametrisiert aufgelöst werden.
Pages- und Controller-Varianten sind absichtlich textgleich; die technische englische
Exception-Message bleibt davon unberührt und dient nur der Diagnose.

### Befund 3 aus `.10` (parametrisierte Localizer-Aufrufe ohne Regressionsschutz) — geschlossen, mit Klarstellung zur Implementierer-Behauptung

Prüfung der Implementierer-Behauptung: Sie stimmt. Der Extraktions-Regex endet am schließenden
Anführungszeichen des Schlüssels (`_localizer\[\s*"([A-Za-z0-9_]+)"`) und erfasst damit auch
parametrisierte Aufrufe wie `_localizer["BK_ErrorEntry", entry.Id]`, weil das Schlüssel-Literal
bereits vor dem Komma vollständig gematcht ist. Die reine Schlüssel-Existenzprüfung in de/en
galt also auch zuvor schon für parametrisierte Schlüssel — hier entstand keine neue Abdeckung.

Die echte neue Abdeckung der Verstärkung liegt woanders und ist substanziell:

1. **Verengungs-Invariante** (`ExecutorKeys_ShouldExistInGermanAndEnglishResources`): Der Zähler
   aller `_localizer[`-Vorkommen wird gegen die erfassten Literal-Indexer-Aufrufe gegengeprüft.
   Ein künftiger nicht-literaler oder ungewöhnlich formatierter Aufruf (z. B. über Variable oder
   Verkettung) würde den Guard jetzt laut scheitern lassen statt still aus der Prüfung zu
   fallen — genau die in `.10` beanstandete Silent-Narrowing-Falle ist damit geschlossen.
2. **Laufzeittest** `ParameterizedExecutorKeys_ShouldResolveAndFormatAtRuntime`: Sieben
   parametrisierte Schlüssel (BK_Progress/2, BK_ErrorEntry/1, BK_WarnDraft/1, CL_Progress/2,
   CL_Error/1, PTR_Progress/2, PTR_Completed/1) werden über den kompilierten `ResourceManager`
   in de und en aufgelöst und mit der am Aufrufort gepinnten Argumentzahl formatiert. Ein
   Platzhalter-/Argument-Mismatch (z. B. `{1}` im Text bei nur einem übergebenen Argument) wirft
   eine `FormatException` und lässt den Test fehlschlagen. Das ist der eigentliche
   Regressionsschutz, der in `.10` fehlte.

Stichproben-Verifikation der gepinnten Argumentzahlen gegen die Aufruforte: `BK_Progress` wird
mit zwei Argumenten (`processedDrafts, totalDrafts`, BookingTaskExecutor.cs:171),
`BK_ErrorEntry`/`BK_WarnDraft` mit je einem (Zeilen 101, 159), `CL_Progress` mit zwei und
`CL_Error` mit einem (ClassificationTaskExecutor.cs:58, 64), `PTR_Progress` mit zwei und
`PTR_Completed` mit einem (PostingTypeReevaluationTaskExecutor.cs:107, 110) aufgerufen — alle
Pins stimmen. Der Test läuft grün (siehe unten), die Formatierung ist also zur Laufzeit
tatsächlich möglich.

Kleine verbleibende Beobachtung ohne Befundcharakter: `string.Format` wirft nur bei zu wenig
Argumenten, nicht bei zu vielen; ein künftig versehentlich überzähliger Argumentübergang würde
nicht erkannt. Das ist eine theoretische Restschwäche des Prüfmusters, aktuell liegt kein solcher
Fall vor, und der geschützte Fehlerfall (fehlende Argumente/Platzhalter) ist der praktisch
relevante.

## Stichprobe neue Risiken der Änderungen

Die Änderungsfläche seit `.10` ist klein und klar abgegrenzt: ein additiver Exception-Konstruktor,
ein veränderter Rethrow, Textänderungen in fünf resx-Dateien, reine Test-Verstärkungen. Geprüfte
Risikopunkte:

- **Alle Konstruktionsstellen der Capture-Exception** (Volltextsuche): `PostingAggregateService.cs:165`,
  `SetupImportService.cs:248`, `:1777` und der Wrap `:1801` — die drei unveränderten Stellen nutzen
  weiterhin den Bestandskonstruktor mit eindeutiger Stufenangabe; keine Mehrdeutigkeit durch den
  neuen Overload, da die Parameterlisten disjunkt sind (vier vs. drei Argumente, der optionale
  Default-Parameter des Bestandskonstruktors kann nicht versehentlich an den neuen Overload
  binden, weil `Exception?` nicht mit `AccountBaselineCaptureAbortStage` verwechselbar ist).
- **Konsumenten der geänderten Texte**: Die Keys werden weiterhin über denselben
  `ErrorCode`-Transport (`RestoreErrorCode`, `MapApplyResult`, Executor-Fallback) aufgelöst; die
  Textänderung berührt keine Schlüsselnamen, keine Platzhalter und keinen Vertrag.
- **Test-Verstärkungen** sind ohne Produktwirkung; der neue Regex ist whitespace-toleranter
  (`\s*`), was keine bestehende Erfassung verlieren kann, sondern nur strenger prüft.
- Keine neuen root-absoluten Pfade, keine Bestätigungs-/Löschpfade, keine API-Vertragsänderung —
  die Querschnittsregeln sind von dieser Korrektur nicht betroffen.

Keine neuen Risiken festgestellt.

## Tests und Prüfhandlungen dieser Review-Sitzung

| Lauf / Prüfung | Ergebnis | Bemerkung |
|---|---:|---|
| `dotnet build FinanceManager.Tests/FinanceManager.Tests.csproj --nologo -v:minimal` | **0 Fehler**, Exit 0, 19,6 s | 150 Warnungen (bestehende Analyzer-/NU1510-/BL-Baseline), kein Fehler |
| `dotnet test --filter "FullyQualifiedName~AccountBaselineCaptureCompletenessTests"` | **5/5 grün**, Exit 0, 46,0 s | vollständige Capture-Completeness-Suite inkl. Inner-Chain-Substitutionstest |
| `dotnet test --filter "FullyQualifiedName~TaskExecutorLocalizationTests\|FullyQualifiedName~BackupsControllerApplyErrorTests"` | **8/8 grün**, Exit 0, 1,4 s | jetzt 8 statt 7 Tests — der neue parametrisierte Laufzeittest ist enthalten und grün |
| `dotnet test --filter "FullyQualifiedName~AccountReconciliationRestoreInterruptionTests"` | **8/8 grün**, Exit 0, 11,6 s | Restore-/Wiederanlauf-Fokussuite |
| `dotnet test --filter "FullyQualifiedName~SetupImportServiceTests"` (Stichprobe) | **7/7 grün**, Exit 0, 3,1 s | Import-Service-Basissuite als kleine Fokus-Stichprobe |
| Volltextprüfung Konstruktionsstellen, Argumentzahlen, resx-Parallelität de/en/neutral | abgeschlossen | keine Abweichungen; siehe Befundschließung oben |

Die vom Implementierungsbericht genannte 104/104-Fokussuite wurde nicht erneut vollständig
ausgeführt; die vier obigen gezielten Läufe (28 Tests) decken den gesamten Änderungsbereich dieser
Korrekturrunde ab. Vollständige Integrations- und E2E-Suiten bleiben der formalen Abnahme
vorbehalten.

## Gesamteinordnung für die Abnahme 175/178

Seit dem letzten grünen Gesamtreview-Zustand (`.3`) sind erhebliche Produktänderungen erfolgt
(DEFERRED-only, optimistische Korrektur, Capture-Umbau, Vollständigkeitsinvariante,
Fehlerlokalisierung). Diese wurden nicht ungeprüft akkumuliert, sondern jede Stufe in den
Folgereviews `.4` bis `.10` dediziert nachgeprüft; die verbleibenden Mängel waren zuletzt klein,
lokal und sind mit diesem Stand nachweislich geschlossen. Aus technischer Sicht spricht nichts
mehr gegen den Start der formalen erneuten Abnahme:

1. Alle in der Review-Historie je erhobenen Befunde sind entweder geschlossen oder als bewusst
   akzeptierte, dokumentierte Restlücken/Follow-ups eingestuft (siehe unten).
2. Der Build ist fehlerfrei, und alle fokussierten Nachweise der Änderungsbereiche sind grün.
3. Die verbleibenden Unsicherheiten (probabilistischer Concurrency-Writer, Kulturvererbung der
   Hintergrundtasks, Race-Fenster des optimistischen Modells) sind nicht regressionsgefährdend
   für die Abnahmeprüfung; sie sind teils pre-existing, teils bewusst akzeptiertes Design.

**Empfehlung: Die formale erneute Abnahme der Tasks 175/178 kann jetzt starten.** Die dort
üblicherweise geforderten vollständigen Integrations- und E2E-Läufe sollten dann als Teil der
Abnahme erfolgen, da sie bewusst nicht Teil der Review-Fokusläufe waren.

## Restlücken und unbewiesene Punkte (unverändert, dokumentiert)

- `BackgroundTaskRunner` erbt keine benutzerspezifische Kulturumsetzung; `DemoDataTaskExecutor`
  setzt die Sprache selbst, andere Executor nicht. Pre-existing Architekturfrage, eigener
  Follow-up — betrifft die neuen lokalisierten Statustexte nur insoweit, als ihre Sprache von der
  Server-/Thread-Kultur abhängen kann, nicht von ihrer Korrektheit.
- Kleine Race-Lücke zwischen letzter Vollständigkeitsabfrage und Start der Rebuild-Mutation im
  optimistischen Capture-Modell; die Korrektur sorgt für die zustandswahre Stufe, schließt die
  Race selbst nicht. Bereits in früheren Durchgängen akzeptiert.
- Der echte Concurrency-Writer der direkten Post-Import-Capture bleibt probabilistisch; der
  eingebettete Rebuild ist über den dokumentierten Moq-Substitutionstest abgesichert.
- `BackupRestoreTaskExecutor` hat für künftige unbekannte `ErrorCode`-Werte eine technische
  Fallback-Schere über `result.Message`; der Produktcode erzeugt aktuell nur bekannte lokalisierte
  Codes.
- `string.Format` erkennt keine überzähligen Argumente — theoretische Restschwäche des neuen
  parametrisierten Tests, aktuell ohne Befund.
- Die AutoInitialization protokolliert Importfehler weiterhin nur; eine operative Härtung kann
  später separat erfolgen.

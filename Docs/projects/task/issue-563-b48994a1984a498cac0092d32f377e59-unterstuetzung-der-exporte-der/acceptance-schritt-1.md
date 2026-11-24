# Abnahmeprüfung – Entwicklungsschritt 1

## Ergebnis

**Status:** Anforderung vollständig erfüllt

## Abweichungen

- Keine.

## Hinweise

**Prüfumfang:** Diff `task/…-unterstuetzung-der-exporte-der...HEAD` (Feature-Commit `130c44ff`), Quellsichtung aller neuen/geänderten Dateien, Vergleich der Test-Fixtures mit den Beispieldateien unter `_scraptchpad/`, Plausibilitäts-Testläufe.

**Prüfnachweise je Akzeptanzkriterium:**

- **Upload der vier belegten CSV-Dateien → `StatementDraft` mit allen drei Umsätzen:** Alle drei Header-Varianten (18-, 17-, 11-Spalten; die tatsächlichen Beispieldateien haben 18/17/17/11 Spalten — die im Plan genannten 17/16 sind um eins vergriffen, für die headernamenbasierte Auflösung irrelevant) sind durch Parser-Tests (`Sparkasse_CSV_StatementFileParserTests_FieldMapping`) abgedeckt: Daten 2026 via Pivotregel (26→2026; Grenzen 49→2049, 50→1950 getestet), `139,00` positiv und `-206,44` negativ, `SONST.GUTSCHRIFT` als Buchungstext, `Verwendungszweck` unverändert als `Subject` (inkl. `MREF+…`-Token der MT940-Variante), Gegenpartei, `EUR`. Header- und Zeilenstruktur der Test-Fixtures sind inhaltlich identisch zu den `_scraptchpad`-Dateien (Spaltenzahl und -namen geprüft; Datenzeilen aller vier Dateien konsistent quotiert mit passender Feldzahl). UI-Pfad durch `SparkasseCsvImportPlaywrightTests` belegt (Upload via `#Import`-Widget → Draft mit 3 Entries → Buchen → Postings); der dokumentierte Lifecycle-Lauf (E2E 4/4 inkl. realer UI-Upload-Abnahme) ist plausibel.
- **Automatische Kontozuordnung über IBAN `DE60400501500454091869`; Fallback:** `Auftragskonto` → `Header.IBAN`/`AccountNumber` (`Sparkasse_CSV_StatementFileParser.cs:246-250`), Zuordnung unverändert über `StatementDraftService` (`Account.Iban`-Abgleich). Nachgewiesen durch `StatementDraftServiceTests_SparkasseCsv` (DetectedAccountId gesetzt bzw. `null` ohne passendes Konto → bestehender Zuordnungsdialog greift).
- **Re-Import → Duplikatmarkierung:** `StatementDraftServiceTests_SparkasseCsv.CreateDraftAsync_ShouldMarkAlreadyBooked_WhenMatchingEntryExists` (Kriterium `BookingDate` + `Subject` + `Amount`) und E2E `UploadSparkasseCsv_Reimport_ShouldMarkDuplicates` (alle 3 Entries `AlreadyBooked`).
- **Fremdformate unberührt in beide Richtungen:** `Sparkasse_Csv_StatementFileTests_Load`: ING-CSV, Backup-NDJSON, PDF-Binär, generische und unquotierte CSV → `Load` = `false`; `FactoryLoad_*` in Produktions-Reihenfolge belegt beide Richtungen (Sparkasse-CSVs → `Sparkasse_Csv_StatementFile`, ING/Backup → ihre Typen). DI-Registrierung appended (`ServiceCollectionExtensions.cs:147`), Bestandsreihenfolge unverändert; ING beansprucht nur `Bank;ING`, Backup-Parser verlangt JSON-Headerzeile — keine Kollision.
- **Massenimport zeigt Bank „Sparkasse":** `MassImportOrchestrator.ResolveStatementService` (Klassennamen `Sparkasse_Csv_StatementFile` enthält „Sparkasse" → `sparkasse`/`Sparkasse`); neuer Test `MassImportOrchestratorTests.ProcessAsync_ShouldReportAccountStatement_WithBankSparkasse_ForSparkasseCsv` — `AccountStatement` + DisplayName „Sparkasse".
- **Klassifizier-/buchbar; Tests grün; Hilfedoku:** Buchung E2E belegt (`book`-Endpoint → Bankpostings). Selbst ausgeführt: `dotnet test FinanceManager.Tests --filter "FullyQualifiedName~Sparkasse"` → 42/42 grün; erweitert `~StatementFile|~StatementParser|~MassImport` → 75/75 grün. Hilfedoku in `ablauf-anwender.md`, `ablauf-technisch.md`, `beschreibung.md`, `business-rules.md` (Statusfilter, Pivotregel inkl. 2050-Grenze, Duplikat-Reichweite) sowie `RELEASE_NOTES.md`/`changes.log` ergänzt.

**Einschätzung der Bestandslogik-Änderung (`TextStatementFile.Load`, BOM vor NUL-Heuristik):** vertretbar — behebt einen realen Defekt (UTF-16-Dateien mit BOM wurden trotz anderslautender Dokumentation nie erkannt, da ihre NUL-Bytes vor der BOM-Prüfung abgelehnt wurden) und ist Voraussetzung für die im Schritt geforderte Encoding-Abdeckung; binäre Falschpositive entstehen nicht, weil die formatspezifischen Signaturprüfungen der abgeleiteten Typen weiterhin greifen. Änderung ist in Code-Kommentar, Hilfedoku und `changes.log` dokumentiert; keinerlei weitere Bestandslogik angefasst (Draft-Service-Ergänzung betrifft nur die interne Fallback-Parserliste).

**Weitere Beobachtungen (keine Abweichungen):**
- Test-Konstantennamen `Header17`/`Header16` folgen der Plan-Spaltenzählung, die realen Dateien haben 18/17 Spalten — Benennungs-Schönheitsfehler ohne fachliche Wirkung.
- Strukturell beschädigte `Vorgemerkt`-Zeilen (Feldzahl ≠ Header) verwerfen die gesamte Datei statt nur die Zeile — der Statusfilter greift bewusst erst nach der Strukturprüfung; in Code und `business-rules.md` dokumentiert, für die echte Sparkasse-Exportstruktur unproblematisch.
- `Subject` ist bei den Varianten ohne `Verwendungszweck`-Inhalt der Leerstring; Duplikaterkennung funktioniert damit innerhalb desselben Exportformats zuverlässig (belegt), formatübergreifend ist sie per `business-rules.md` dokumentiert nicht gewährleistet.
- `steps.md` führt Schritt 1 noch als „In Arbeit" — Tracking-Stand, kein Akzeptanzkriterium.
- `_scraptchpad/` ist via `.gitignore` vor dem Committen geschützt (reale Bankdaten); `git ls-files` zeigt 0 getrackte Dateien daraus.

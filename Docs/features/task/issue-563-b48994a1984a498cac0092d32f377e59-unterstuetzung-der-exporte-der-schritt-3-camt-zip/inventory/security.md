# Sicherheit & Kollisionen — Bestandsaufnahme Schritt 3 (camt-ZIP)

## 1. Schutzlimit-Vorbild: `BackupService`

`FinanceManager.Infrastructure/Backups/BackupService.cs` — einzige bisherige ZIP-Verarbeitung (`System.IO.Compression.ZipArchive`, BCL; Erstellung Z. 131, Restore-Validierung Z. 366–471).

### Ablauf `ValidateAndReadBackupAsync(Stream, …)` (Z. 372–421)

1. `zipStream.Length > MaxCompressedZipBytes` → `BackupValidationException("Err_Backup_TooLarge")`.
2. `new ZipArchive(stream, Read)` — `InvalidDataException` → `Err_Backup_InvalidZip` (kaputtes Archiv sicher abgelehnt).
3. `zip.Entries.Count == 0` → `Err_Backup_EmptyZip`; `> MaxZipEntries` → `Err_Backup_TooManyEntries`; `zip.Entries.Single()`.
4. `ValidateEntry(entry)` (Z. 423–454):
   - `IsAllowedEntryName` (Z. 456–471): `Path.GetFileName(name) != name` → `false` (**Path-Traversal-/Verzeichnis-Check**); danach Whitelist `AllowedEntryNames`/`AllowedEntryPrefixes` + `.ndjson`-Suffix.
   - `CompressedLength < 0 || Length < 0` → `Err_Backup_InvalidZipMetadata`.
   - `CompressedLength > MaxCompressedZipBytes` → `Err_Backup_TooLarge`.
   - `Length <= 0` → `Err_Backup_EmptyPayload`; `> MaxUncompressedNdjsonBytes` → `Err_Backup_UncompressedTooLarge`.
   - `CompressedLength == 0 || Length/(double)CompressedLength > MaxCompressionRatio` → `Err_Backup_CompressionRatio` (**Zip-Bomben-Schutz**).
5. `CopyBoundedAsync` (Z. 536 ff.): kopiert mit hartem Byte-Cap `MaxUncompressedNdjsonBytes` — deklarierte vs. tatsächliche Größe wird zusätzlich verglichen (`outMs.Length != entry.Length` → `Err_Backup_SizeMismatch`, Z. 410–413).
6. NDJSON-Schema (`ValidateNdjsonSchemaAsync`, Z. 473–534): Meta `Type=="Backup"`, `AllowedBackupVersions`, `RequiredDataProperties`-Arrays.

### `BackupSecurityOptions` (Z. 870–891) — konkrete Werte

| Option | Wert | Bedeutung für camt |
|--------|------|--------------------|
| `MaxUploadBytes` | 100 MB | nicht anwendbar — Statement-Upload-Decke ist 10 MB (`RequestSizeLimit`, `MassImportOptions.MaxBytesPerFile`) |
| `MaxCompressedZipBytes` | 100 MB | analog sinnvoll; Statement-Decke 10 MB liegt bereits darunter |
| `MaxUncompressedNdjsonBytes` | 250 MB | → „max. unkomprimierte XML-Bytes je Eintrag/Gesamt" |
| `MaxZipEntries` | **1** | **nicht übertragbar** — camt-Archive haben legitimerweise viele Einträge (je Buchungstag einer; Beleg: 3) → formatbezogener Wert in der Planung festlegen |
| `MaxCompressionRatio` | 25 | übertragbar (Belegarchive ≈ 2,3) |
| `AllowedEntryNames`/`AllowedEntryPrefixes` | `backup.ndjson`, `backup-` | nicht übertragbar als Whitelist — camt-Einträge heißen `JJJJ.MM.TT.xml`; relevant bleibt der Verzeichnis-Check (`Path.GetFileName(name) != name`) bzw. die Frage, ob Unterverzeichnis-Einträge toleriert werden |
| `AllowedBackupVersions` | `[3]` | n. a. — stattdessen Namespace-Whitelist `camt.052.001.*` |
| Fehlerweg | `BackupValidationException` mit resx-Codes (`Err_Backup_*`) | **nicht** die Statement-Konvention: dort ist `Load=false`/`Parse=null` die Ablehnung; Schutzverletzungen → sicher `false`/`null` (Requirement: „Schutzlimit-Überschreitungen werden sicher abgelehnt", „nicht erkannt" ohne Draft) |

Konfig-Bindung: `ProgramExtensions.cs:114` (`Backups:Security`), `appsettings.json:159–174`; Upload-Body-Limit via `BackupUploadSizeLimitAttribute` (`FinanceManager.Web/Infrastructure/Backups/…:47`). Für camt ist kein Options-Block gefordert — Konstanten im Format-Helper oder ein eigenes Options-Objekt sind Planungsentscheidung.

## 2. XML-Verarbeitung / XXE

- Bisherige `System.Xml`-Nutzung: ausschließlich `XmlDocument.LoadXml` auf **interne Template-Konstanten** im `TemplateStatementFileParser` (`…/Parsers/TemplateStatementFileParser.cs:52, 63, 226`; `using System.Xml` dort + `ING_PDF_`/`Sparkasse_PDF_`/`Wuestenrot_` Parsern für Templates). **Kein** bestehender Code parst nutzerhochgeladenes XML.
- `System.Xml.Linq`/`XDocument`: bisher ungenutzt im Repo; `XmlReaderSettings`/`DtdProcessing`/`XmlResolver`: **keine Treffer** — XXE-Härtung ist Neuland und Pflichtdesign (`DtdProcessing.Prohibit`, `XmlResolver = null`; camt-Belege sind DTD-frei).
- `DocumentFormat.OpenXml` nur für XLSX-Exporte; kein ISO-20022-NuGet vorhanden — Parsing per BCL (`System.Xml.Linq` empfohlen).
- `System.IO.Compression` (ZipArchive/ZipArchiveEntry): BCL in `net10.0`, bereits in `FinanceManager.Infrastructure` (`BackupService.cs`) und E2E (`PlaywrightWebAppFixture.cs`).

## 3. Kollisionsmatrix

| Dateiart | Wer erkennt (Soll) | Befund |
|----------|--------------------|--------|
| camt.052-ZIP (v2/v8) | neuer camt-Typ | `PK\x03\x04` + ≥1 Eintrag mit `urn:iso:std:iso:20022:tech:xsd:camt.052.001.*` + `BkToCstmrAcctRpt` |
| **Backup-ZIP** (erzeugt/hochgeladen; `backup.ndjson`, `backup-*.ndjson`) | **kein** Statement-Typ (Backup-Import läuft über eigene API) | `PK` matchen würde → camt-Typ darf **nicht** auf reine PK-Signatur claimen; Namespace-Prüfung ist die Trennschärfe. Umgekehrt: Backup-JSON als `.ndjson`-Einzeldatei bleibt `Backup_JSON_StatementFile` (Text-Pfad). |
| Beliebiges Fremd-ZIP | `Unknown` | Namespace-Prüfung → `Load=false` → fällt durch → Massenimport „nicht erkannt", kein Draft. |
| Leeres ZIP | `Unknown` | `Entries.Count==0` → `false` (analog `Err_Backup_EmptyZip`, aber als `false`). |
| Kaputtes Archiv | `Unknown` | `new ZipArchive` wirft `InvalidDataException` → fangen → `false` (Muster `BackupService.cs:379–387`). |
| Fremd-XML (los, nicht gezippt) | `Unknown` | textbasiert → `TextStatementFile`-Pfad; kein bestehender Typ claimt XML; camt-Typ (PK-Check) greift nicht. Ein XML **im** ZIP ohne camt-Namespace → `false`. |
| Sparkasse-CSV / ING-CSV / MT940-TXT / PDFs | bestehende Typen | camt-Typ prüft PK-Magic zuerst → Texte/PDFs fallen sofort durch; umgekehrt claimt kein Bestandstyp Binäres (NUL-Heuristik/`%PDF`). |
| Security-Preis-CSV (ING) | `SecurityPrices`-Fallback | `IngSecurityPriceImportService.TryInspectContent` (`…/IngSecurityPriceImportService.cs:71–77, 99–139`) ist CSV-basiert (`Zeit;`-Header Zeile 2) — Binärinhalt kann nicht matchen; Fallback bleibt `Unknown` statt Fehlzuordnung. |
| camt-ZIP im Wertpapier-Pfad | — | tritt nur auf, wenn `factory.Load` null liefert oder kein Parser-Result — dann `TryResolveByContent`, siehe Zeile zuvor. |

**Erkennungs-Design (aus Requirement):** `PK\x03\x04`-Bytes + mindestens ein ZIP-Eintrag, dessen XML-Dokument den `camt.052.001.*`-Namespace trägt (`BkToCstmrAcctRpt`-Struktur). Reihenfolgefrage: PK-Magic zuerst (billig, schließt >99 % aller Uploads aus), dann Archiv öffnen + Einträge prüfen. Eintragsprüfung ggf. früh abbrechen (erster camt-Eintrag genügt) — aber Schutzlimits (Eintragszahl, Gesamtgröße, Ratio, Namen) müssen über **alle** Einträge laufen, bevor claimed wird, damit Limit-Brüche sicher `false` ergeben statt halb gelesener Archive.

## 4. Weitere Rahmenbedingungen

- **Doppel-Load:** `AddStatementDetailsAsync` (`StatementDraftService.cs:366`) lädt die Datei erneut via Factory — camt-Typ muss `Load` idempotent/nebenwirkungsfrei halten (fresh instance je Factory-Aufruf ist ohnehin gegeben: DI scoped, `GetServices` liefert Instanzen je Scope; dasselbe Objekt kann aber mehrfach `Load` bekommen, wenn Factory zweimal läuft — faktisch neue Instanz je Aufruf nicht garantiert, daher `Load` re-entrant programmieren, Muster: `TextStatementFile` setzt `DetectedEncoding` je Lauf).
- **Im-Speicher-Entpacken:** `entry.Open()` → `MemoryStream` (bounded copy-Muster `CopyBoundedAsync`, `BackupService.cs:536`); keine Dateiablage.
- **Große Auswirkung kleiner Details:** `entry.Length`/`CompressedLength` aus ZIP-Metadaten können falsch deklariert sein — Ratio-Check und Ist-vs.-Soll-Vergleich nach dem Entpacken wie im Backup-Vorbild.
- **Sync-Contract:** `Load` ist synchron — ZIP öffnen + Einträge lesen blockierend in `Load`; Größenlimits halten den Aufwand klein (10-MB-Upload-Decke ohnehin).
</content>

# Upgrade-Matrix SQLite/EF-Migrationen (#661)

Diese Matrix dokumentiert die für das Maintenance-Bundle relevanten Ausgangszustände. Sie verwendet repräsentative Stützstellen statt aller historischen Release-Tags, weil die Schema-Historie durch Migrationen und nicht durch Release-Zahlen bestimmt wird.

| Ausgangszustand | Erkennung | Bisheriges Verhalten | Zielverhalten nach #661 | Datenrisiko / Grenze |
|---|---|---|---|---|
| Frische Installation | keine vorhandene DB-Datei | vollständige EF-Migrationskette | unverändert: vollständige EF-Migrationskette, danach Post-Migration-Tasks | kein bekanntes Restrisiko |
| Aktuelle Installation v1.20+ | verwertbare `__EFMigrationsHistory`; `FixUserImportSplitSettings` enthalten | reguläre Migration; SchemaPatcher-Spaltenpatches sind erwartete No-op-Fehler | reguläre Migration; keine schemaändernden Runtime-Patches mehr | kein bekanntes Restrisiko |
| Installation v1.0.0–v1.19.x mit Migrationshistorie | verwertbare `__EFMigrationsHistory` vor `FixUserImportSplitSettings` | `FixUserImportSplitSettings` läuft beim Upgrade; Schema ist danach EF-konform | reguläre Migration plus neuem Datenpreserve-Guard: vor dem Rebuild vorhandene Benutzereinstellungen werden gelesen, zusätzlich wird eine Pre-Migration-DB-Kopie angelegt, nach der Migration werden die Werte zurückgeschrieben | Installationen, die bereits früher auf v1.20+ aktualisiert wurden und deren Werte damals bereits überschrieben wurden, können nicht nachträglich rekonstruiert werden; künftige Upgrades von Pre-v1.20-Ständen verlieren diese Einstellungen nicht mehr |
| EnsureCreated-/Altbestand ohne Migrationshistorie | Benutzertabellen vorhanden, aber keine/keine verwertbare `__EFMigrationsHistory` | `Migrate()` scheitert mit SQLite ErrorCode 1; App startet nicht | DB-Datei wird umbenannt/erhalten, neue DB wird per EF-Migrationen erzeugt, gemeinsame Tabellen/Spalten werden übernommen | Best-Effort-Recovery: unbekannte Altartefakte ohne Zielschema werden nicht übernommen; Ergebnis und kopierte Tabellen werden protokoliert; Legacy-Datei bleibt erhalten |
| Datenbank vor Identity-Umstellung ohne Historie | `Users`/`Username` statt `AspNetUsers`/`UserName` | nicht migrierbar | Recovery mit explizitem Mapping `Users`→`AspNetUsers`, `Username`→`UserName`; übrige Tabellen nach gemeinsamen Namen/Spalten | entfallene Legacy-Spalten werden bewusst nicht rekonstruiert; Legacy-Datei bleibt erhalten |
| Inkonsistente/manipulierte Historie | Migrationen schlagen trotz vorhandener Historie mit SQLite ErrorCode 1 fehl | App startet nicht | derselbe Recovery-Pfad nach erfolglosem Migrationsversuch | nur gemeinsame Spalten werden übernommen; schwerwiegende Kopierfehler werden nicht stillschweigend ignoriert |

## Verbleibende Post-Migration-Sonderfälle

1. **Backup-Dateimigration:** Dateisystem-/Datenumzug flacher Backup-Dateien in Besitzer-Unterverzeichnisse. Kein Schema-Eingriff. Idempotent, durch bestehende Tests abgesichert.
2. **Aggregate-Rebuild-Enqueue:** Hintergrundinitialisierung für fehlende Valuta-Aggregate. Kein Schema-Eingriff. Bleibt als Start-/Post-Migration-Task, weil langlaufende Hintergrundarbeit nicht in EF-Migrationen ausgeführt werden soll.

## Schutzregeln

- Neue Schemaänderungen werden ausschließlich per `dotnet ef migrations add` erzeugt.
- Der `SchemaPatcher` darf kein schemaänderndes SQL (`ALTER TABLE`, `CREATE INDEX`, vergleichbare DDL) enthalten.
- Bereits veröffentlichte Migrationshistorie wird nicht umgeschrieben, squashed oder gelöscht.
- Recovery ersetzt keine reguläre EF-Migration; er ist nur der kontrollierte Rettungspfad für nicht migrierbare Dateien.

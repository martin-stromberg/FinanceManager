# Plan-Check – maintenance bundle

## Prüfungsergebnis

Der Plan ist fachlich tragfähig, enthielt aber vor dieser Präzisierung einen kritischen Umsetzungsleerraum: Die geforderte Datenübernahme aus nicht migrierbaren historischen SQLite-Datenbanken war zwar als Ziel formuliert, aber noch nicht als implementierbarer Mechanismus beschrieben. Diese Lücke wird hier als verbindliche Planergänzung festgehalten.

## Kritische Probleme und Auflösung

1. **EnsureCreated-/inkompatible Datenbanken brauchen einen konkreten Recovery-Algorithmus.**  
   Auflösung: Beim Start wird vor `Database.Migrate()` geprüft, ob die SQLite-Datei bereits Benutzertabellen enthält, aber keine verwertbare `__EFMigrationsHistory` besitzt oder anderweitig nicht migrierbar ist. In diesem Fall wird die Datei nach Schließen aller Verbindungen unter einem eindeutigen Backup-Namen im selben Verzeichnis umbenannt. Danach wird die neue Datenbank regulär per EF-Migrationen erzeugt. Anschließend werden Daten tabellenweise aus der Backup-Datei in die neue Datenbank kopiert: nur gemeinsame Spalten, in einer fremdschlüsselverträglichen Reihenfolge, mit deaktivierten SQLite-Foreign-Keys während des Kopiervorgangs und anschließender Integritätsprüfung. Fehlschläge führen nicht zum stillen Verlust: Die Backup-Datei bleibt erhalten, und der Fehler wird mit klarem Hinweis protokolliert.

2. **Bereits veröffentlichte Migrationshistorie darf nicht repariert werden.**  
   Auflösung: `FixUserImportSplitSettings` und spätere No-op-Migrationen bleiben unverändert. Für Installationen, die bereits den bekannten Einstellungsverlust erlitten haben, ist keine nachträgliche Reparatur möglich. Diese Grenze wird in der Upgrade-Matrix dokumentiert. Neue Schutzmechanismen verhindern nur künftige unentdeckte Verluste.

3. **Kein neues EF-Migrationsschema ohne konkreten Diff.**  
   Auflösung: Es wird keine manuell geschriebene Migration erzeugt. Nur wenn der Vergleich aktuelles Modell/Snapshot eine fehlende Änderung zeigt, wird eine neue Migration per `dotnet ef migrations add` erzeugt. Andernfalls besteht die Umsetzung aus Entfernen der schemaändernden Runtime-Patches, Recovery-Fallback und Tests.

## Wesentliche Schwächen und Auflösung

- **Upgrade-Matrix über alle 169 Tags ist praktisch nicht vollständig automatisierbar.** Der Plan wird dahin präzisiert, dass repräsentative Stützstellen abgesichert werden: frische Installation, reguläre Migrationshistorie v1.20+, Pre-v1.20-Migrationshistorie, EnsureCreated-Bestand ohne Historie sowie mindestens ein inkonsistenter/manipulierter Fall. Das erfüllt die Schutzintention, ohne 169 fragile Fixtures zu erfinden.
- **Generische Datenübernahme kann fachliche Invarianten verletzen.** Die Datenübernahme ist ausdrücklich ein Best-Effort-Recovery für Altbestände, kein Schema-Migrationsersatz. Sie muss transaktional protokolliert, testbar und auf gemeinsame Spalten begrenzt sein. Unbekannte/inkompatible Tabellen werden übersprungen und dokumentiert.
- **Die Entzerrung von `ProgramExtensions` ist groß und fehleranfällig.** Die Implementierung muss mechanisch erfolgen, ohne Umformatierung fachlicher Logik; anschließend sind diffbasierte Kontrolle und Pipeline-/Security-Tests Pflicht.

## Nicht offene Anwenderfragen

Es gibt keine unbeantworteten Scope-Fragen. PR #644 ist durch das abgehakte Klärungskästchen in Issue #675 bestätigt.

## Urteil

Nach diesen Präzisierungen existieren keine kritischen Blocker mehr. Der Plan darf umgesetzt werden; Schritt 3 muss die oben beschriebene Recovery-Architektur und die repräsentative Upgrade-Matrix enthalten.

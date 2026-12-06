# Bestandsaufnahme: Sicherheitsrelevante Datenmodellklassen

Stand der Faktenaufnahme: 2026-12-06, Commit `527aaaf781d61a88420700bb7c82b80b93d5a912`.

## `User`

Datei: `FinanceManager.Domain/Users/User.cs`

`User` erweitert `IdentityUser<Guid>` und implementiert `IAggregateRoot` (`User.cs:6-10`). Neben den Identity-Basisfeldern (u. a. `Id`, `UserName`, `PasswordHash`, `SecurityStamp`, Lockout-Felder) existieren folgende anwendungsspezifischen persistierten oder gemappten Eigenschaften:

| Eigenschaft | Typ | Beschreibung / Zweck |
|---|---|---|
| `PreferredLanguage` | `string?` | Bevorzugte UI-Sprache (`User.cs:96-100`). |
| `LastLoginUtc` | `DateTime` | UTC-Zeitpunkt des letzten erfolgreichen Logins (`User.cs:102-106`). |
| `Active` | `bool` | Aktivstatus; deaktivierte Benutzer können sich nicht authentifizieren (`User.cs:108-112`). |
| `ImportSplitMode` | `ImportSplitMode` | Modus für Importaufteilung (`User.cs:116-120`). |
| `ImportMaxEntriesPerDraft` | `int` | Maximale Einträge je Importentwurf (`User.cs:122-126`). |
| `ImportMonthlySplitThreshold` | `int?` | Schwellenwert für monatliche Aufteilung (`User.cs:128-132`). |
| `ImportMinEntriesPerDraft` | `int` | Mindesteinträge je Entwurf (`User.cs:134-138`). |
| `MassImportDialogPolicy` | `MassImportDialogPolicy` | Dialogverhalten bei Massenimporten (`User.cs:140-143`). |
| `KnownContactAutoCreateEnabled` | `bool` | Automatische Erstellung bekannter Kontakte (`User.cs:145-148`). |
| `CacheKpisInLocalStorage` | `bool` | Nutzeroption für KPI-Cache im Browser-LocalStorage (`User.cs:150-153`). |
| `ShowConfirmations` | `bool` | Bestätigungsdialoge für destruktive Aktionen (`User.cs:155-159`). |
| `IsAdmin` | `bool` | Persistiertes Admin-Flag zusätzlich zur Identity-Rolle (`User.cs:161-165`). |
| `SymbolAttachmentId` | `Guid?` | Optionaler Verweis auf ein Benutzersymbol (`User.cs:167-171`). |

`User` ist als `partial` implementiert. Weitere persistierte Benutzerpräferenzen befinden sich in separaten Dateien: `TimeZoneId` in `FinanceManager.Domain/Users/User.TimeZone.cs:11-32` sowie `BenchmarkSecurityId`, `ShowSharpeRatio` und `RiskFreeRate` in `FinanceManager.Domain/Users/User.ReturnAnalysis.cs:9-34`.

Die Klasse enthält Methoden zur kontrollierten Änderung dieser Felder, u. a. `SetAdmin`, `MarkLogin`, `Deactivate`, `Activate`, `Rename`, `SetPasswordHash` und `SetTimeZoneId` (`User.cs:175-316`, `User.TimeZone.cs:19-32`).

## `BackupRecord`

Datei: `FinanceManager.Infrastructure/Backups/BackupRecord.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|---|---|---|
| `Id` | `Guid` | Primärschlüssel (`BackupRecord.cs:9-13`). |
| `OwnerUserId` | `Guid` | Besitzer des Backups (`BackupRecord.cs:15-18`). |
| `CreatedUtc` | `DateTime` | Erstellungszeitpunkt (`BackupRecord.cs:20-23`). |
| `FileName` | `string` | Angezeigter/originaler Dateiname (`BackupRecord.cs:25-28`). |
| `SizeBytes` | `long` | Größe der gespeicherten Datei (`BackupRecord.cs:30-33`). |
| `Source` | `string` | Quelle, typischerweise `Upload` oder `System` (`BackupRecord.cs:35-38`). |
| `StoragePath` | `string` | Relativer Speicherpfad unterhalb des Backup-Roots (`BackupRecord.cs:40-44`). |

## `Attachment`

Datei: `FinanceManager.Domain/Attachments/Attachment.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|---|---|---|
| `OwnerUserId` | `Guid` | Besitzer des Anhangs (`Attachment.cs:28`). |
| `EntityKind` / `EntityId` | Enum/`Guid` | Fachlicher Parent des Anhangs (`Attachment.cs:33-38`). |
| `FileName` | `string` | Dateiname (`Attachment.cs:43`). |
| `ContentType` | `string` | MIME-Typ (`Attachment.cs:48`). |
| `SizeBytes` | `long` | Größe (`Attachment.cs:53`). |
| `Sha256` | `string?` | Hash des Inhalts (`Attachment.cs:58`). |
| `CategoryId` | `Guid?` | Optionale Kategorie (`Attachment.cs:63`). |
| `UploadedUtc` | `DateTime` | Upload-Zeitpunkt (`Attachment.cs:68`). |
| `Content` | `byte[]?` | Inhalt bei datenbankgespeicherten Anhängen (`Attachment.cs:73`). |
| `Url` / `ReferenceAttachmentId` | `string?`/`Guid?` | Alternative Referenzformen (`Attachment.cs:78-83`). |
| `Note` | `string?` | Notiz (`Attachment.cs:88`). |
| `Role` | `AttachmentRole` | Rolle des Anhangs (`Attachment.cs:93`). |

## `IpBlock`

Datei: `FinanceManager.Domain/Security/IpBlock.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|---|---|---|
| `IpAddress` | `string` | Erfasste IP-Adresse (`IpBlock.cs:33`). |
| `IsBlocked` | `bool` | Blockierstatus (`IpBlock.cs:39`). |
| `BlockedAtUtc` | `DateTime?` | Blockierzeitpunkt (`IpBlock.cs:45`). |
| `BlockReason` | `string?` | Grund der Blockierung (`IpBlock.cs:51`). |
| `UnknownUserFailedAttempts` | `int` | Zähler für Logins unbekannter Benutzer (`IpBlock.cs:57`). |
| `UnknownUserLastFailedUtc` | `DateTime?` | Letzter Fehlversuch unbekannter Benutzer (`IpBlock.cs:63`). |

## Globale bzw. systemweite Einstellungs-/Referenzmodelle

| Klasse | Datei | Zentrale Eigenschaften | Feststellung zum Datenbezug |
|---|---|---|---|
| `CurrencyExchangeRate` | `FinanceManager.Domain/Securities/CurrencyExchangeRate.cs` | `CurrencyCode`, `Date`, `RatePerEur`, `Source` (`CurrencyExchangeRate.cs:43-61`) | Im DbContext als globaler Referenzpool ohne `OwnerUserId` kommentiert (`FinanceManager.Infrastructure/AppDbContext.cs:748`). |
| `McpSettings` | `FinanceManager.Domain/Mcp/McpSettings.cs` | `Enabled`, `WriteAccessEnabled` (`McpSettings.cs:49-58`) | System-/integrationsbezogene Einstellung, kein normaler Fachdatensatz eines Benutzers. |
| `SecurityTxtSettings` | `FinanceManager.Domain/Security/SecurityTxtSettings.cs` | `Contact`, `Expires`, `Encryption`, `Acknowledgments`, `PreferredLanguages`, `Policy`, `Hiring`, `Canonical` (`SecurityTxtSettings.cs:44-58`) | Systemweite Well-known/security.txt-Konfiguration. |
| `WellKnownSettings` | `FinanceManager.Domain/WellKnown/WellKnownSettings.cs` | `ChangePasswordUrl` (`WellKnownSettings.cs:45`) | Systemweite Well-known-URL-Konfiguration. |

## OwnerUserId im Gesamtmodell

`AppDbContext` enthält zahlreiche `OwnerUserId`-Pflichtfelder und zusammengesetzte Indizes für fachliche Entitäten. Beispiele und weitere Nachweise stehen in [architektur.md](architektur.md) im Abschnitt „Mandanten-/Benutzerbezug“.

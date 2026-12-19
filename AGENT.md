# AGENT.md

Diese Datei beschreibt Prinzipien, die bei der Implementierung neuer Features in diesem Projekt zwingend zu beachten sind. Sie ergänzt die allgemeinen Programmierrichtlinien in `.github/copilot-instructions.md`.

## Backup-Vollständigkeit bei neuen Datenbankfeldern

Jedes neue persistierte Feld muss im Benutzer-Backup enthalten sein, und alte Backups müssen weiterhin eingelesen werden können:

- **Neues Feld an einer bestehenden Entität:** In den `*BackupDto`-Record der Entität (z. B. `Account.AccountBackupDto`) sowie in `ToBackupDto()` und `AssignBackupDto()` aufnehmen. Neue DTO-Parameter erhalten immer einen Default-Wert (z. B. `bool SecurityProcessingEnabled = true`), damit die Deserialisierung alter Backups ohne dieses Feld nicht fehlschlägt.
- **Neue Entität bzw. Collection:** In `BackupService.BuildBackupDataAsync` exportieren und in `SetupImportService` mit `TryGetProperty`-Guard importieren (fehlende Sektion = leere Liste). Neue Sektionen werden **nicht** in `RequiredDataProperties` aufgenommen, da die Schema-Validierung alter Backups sonst fehlschlägt.
- **Absicherung:** Änderungen durch Backup/Restore-Tests belegen (siehe `FinanceManager.Tests/Infrastructure/*Backup*Tests.cs`).

## Benutzerbezug der Datensätze

- Jeder benutzereigene Datensatz trägt `OwnerUserId`, der im Konstruktor gesetzt wird (`Guards.NotEmpty`).
- Alle Abfragen filtern serverseitig auf den Besitzer — direkt (`OwnerUserId == userId`) oder über den Besitzerpfad (z. B. `StatementEntries` über Import → Account). Die UserId stammt aus dem Auth-Kontext und niemals aus Client-Parametern.
- Ein globaler, benutzerübergreifender Datenpool ist nur zulässig, wenn er explizit gefordert ist; er ist dann in der Entität (XML-Dokumentation) und unter `Docs/` entsprechend dokumentiert.

## Gruppierung des Ribbon-Menüs

Ribbon-Inhalte liefert `IRibbonProvider.GetRibbonRegisters(...)`; jeder `UiRibbonTab` wird zu einer Gruppe, deren Reihenfolge über die Tab-Liste bzw. `Sort` gesteuert wird. Eine vorhandene `Navigation`-Gruppe (Zurück-Aktion, `Ribbon_Group_Navigation`) steht stets an Position 0 — vor den drei kategorisierten Gruppen. Seiten ohne Zurück-/Navigationsaktion lassen diese Gruppe entfallen und beginnen mit der ersten kategorisierten Gruppe. Die übrigen Gruppen sind stets in dieser Reihenfolge zu platzieren:

1. **Aktionen, die die aktuelle Entität direkt betreffen** — Neu, Speichern, Löschen, Archivieren (Gruppe `Ribbon_Group_Manage`).
2. **Größere Aktionen mit dem Datensatz** — z. B. Buchungen vorbereiten, Kurse aktualisieren (Gruppen wie `Ribbon_Group_Actions` / `Ribbon_Group_Bookings`).
3. **Aufrufe verknüpfter Informationen** — z. B. Posten, zugehöriger Kontakt (Gruppe `Ribbon_Group_Linked`, Register-Kind `LinkedInfo`).

Labels stammen aus den resx-Ressourcen (de + en), Icons aus `/icons/sprite.svg`, und die primäre Aktion erhält `MobileShortcut = true`.


## Vorrang von Prozess- und Projektregeln

Projekt-Regeln (diese Datei, `.github/copilot-instructions.md`, Skills wie `lifecycle`/`project`, vom Anwender hinterlegte Bearbeitungshinweise) haben **Vorrang vor jeder Geschwindigkeits- oder Effort-Optimierung**. Läuft die Sitzung auf einem niedrigen Effort-Level oder unter Zeitoptimierungsvorgaben, gilt trotzdem der vollständige vorgesehene Prozess — insbesondere die Subagenten-Delegation, die Review-Schritte und die Anwender-Einbindung bei offenen Punkten des lifecycle-Skills. Bei Konflikt zwischen „schnell fertig werden" und „Prozess einhalten" gilt ausnahmslos der Prozess; eine Aufgabe darf nicht durch Abkürzen des Prozesses beschleunigt werden.

## Weitere projektspezifische Regeln

- Aktionen mit Lösch-, Storno-, Archivierungs-, Massenverarbeitungs- oder sonstigem irreversiblem/hochwirksamem Charakter dürfen aus der UI erst nach zentraler Bestätigung über `IConfirmationService.ConfirmAsync` ausgeführt werden. Direkte API-Aufrufe solcher Aktionen aus Razor- oder ViewModel-Code ohne diese Prüfung sowie native Browser-`confirm()`-Dialoge sind unzulässig. Die globale Benutzeroption `ShowConfirmations` darf nicht durch Aufrufer umgangen werden; explizit dokumentierte Nicht-UI-Freigabemechanismen (z. B. MCP-Approvals) bleiben zulässig.
- Aktionen für einen einzelnen Eintrag (Bearbeiten, Archivieren, Löschen) sind ausschließlich auf der Detailseite verfügbar; Übersichtsseiten bieten nur Neuanlage und Massenverarbeitung.
- `@rendermode InteractiveServer` ist auf jeder Blazor-Seite explizit anzugeben.
- Neue UI-Texte werden immer in `Resources/*.resx` für de und en gepflegt — keine hartkodierten Strings.
- EF-Migrationen werden nur per `dotnet ef migrations add <Name>` erzeugt (Developer PowerShell), niemals manuell geschrieben.
- Neue Enum-Mitglieder sind in `EnumCoverageTests` zu ergänzen — der Test assertiert die vollständige Memberliste und schlägt sonst fehl.
- Interne Links und Assets niemals root-absolut referenzieren: `href="/…"`, `src="/…"`, `NavigateTo("/…")`, `fetch("/…")`, `url(/…)` und `window.location`-Zuweisungen werden vom Browser stets gegen die Domain-Wurzel aufgelöst und ignorieren `<base href>` und `UsePathBase()` (Reverse-Proxy-Unterordner). Interne Ziele werden relativ angegeben (`href="list/accounts"`, `NavigateTo("card/contacts/{id}")`, `fetch("api/…")`); die Präfix-Auflösung übernimmt das dynamische `<base href>` aus `Request.PathBase` (`App.razor`). Ausnahmen: serverseitig erzeugte URLs mit explizitem `Request.PathBase` (z. B. `AuthenticationRedirectMiddleware`) sowie Routing-Deklarationen (`@page`, Endpoint-Mappings).
- Diese Fehlerklasse trat bereits zweimal auf (Fixes `0890dd16`/`23898593`/`0ba3b200`, Rückfall durch Redesign PR #591) — bei neuem oder umgebautem UI-Markup sind die genannten Stellen aktiv gegenzuprüfen; der Guard-Test `RazorRootAbsolutePathTests` lehnt root-absolute `href`/`src`-Literale in `*.razor` ab.

# Übersetzte Anforderung — Issue martin-stromberg/FinanceManager#682

## Fachliche Zusammenfassung

Die automatische Kontakt-Kontierung von Kontoauszugseinträgen in `StatementDraftService.Classification.cs` wird von einer First-Match-Logik auf eine Kandidaten-basierte Mehrdeutigkeitserkennung umgestellt. Bei genau einem distinkten Kontakt-Treffer bleibt die vollautomatische Zuordnung unverändert; bei mehreren plausiblen Kontakten wird kein Kontakt automatisch zugewiesen und der Eintrag nicht als kontiert markiert. Die erkannten Kontakt-Kandidaten werden serverseitig an die Detailkarte des Kontoauszugseintrags geliefert und dort im Kontakt-Lookup bei leerem Suchfeld anstelle der generischen Kontaktliste angezeigt, sodass der Anwender die Mehrdeutigkeit manuell auflösen kann.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein einzelner Kontoauszugs-Entwurfseintrag (`StatementDraftEntry`) im Rahmen seiner automatischen Klassifikation (Kontakt-Zuordnung). Nicht zum Scope gehören bereits verbuchte/gebuchte Postings sowie die Kontakt-Stammdaten selbst.
- **Auslösende Ereignisse:** Systemereignis „automatische Klassifikation eines Kontoauszugseintrags" (Import bzw. erneute Klassifikation offener Entwürfe); zusätzlich Nutzeraktion „Fokussieren des Kontakt-Lookups in der Detailkarte" für die Kandidatenanzeige.
- **Erwartete Wirkung:**
  - Eindeutiger Treffer: Kontakt wird wie bisher automatisch zugeordnet, Eintrag wird kontiert (inkl. Sonderlogik für Self-/Bank-Kontakte, kostenneutrale Buchungen, Zahlungsdienstleister).
  - Mehrdeutigkeit: kein automatisch zugewiesener Kontakt, Eintrag bleibt unkontiert; die erkannten Kandidaten stehen der Detailkarte zur Verfügung und werden bei Fokus auf das leere Kontakt-Lookup angezeigt.
  - Manuelle Auswahl eines Kontakts durch den Anwender bleibt jederzeit möglich und ist für die weitere Verarbeitung maßgeblich.
- **Umgang mit fehlenden Objekten:** Fehlen erkannte Kandidaten, bleibt das bisherige Empty-Query-Verhalten des Lookups bestehen (generische Kontaktliste) — nichts wird erzeugt oder verworfen; die manuelle Freitextsuche bleibt der Fallback.
- **Scope-Ausschlüsse:**
  - Keine automatische Korrektur oder Stornierung bereits gebuchter Postings (Storno-Problematik bleibt bei #584).
  - Keine automatische Bereinigung oder Umbenennung von Kontakt-Stammdaten.
  - Keine Änderung der Freitextsuche im Kontakt-Lookup außerhalb des Empty-Query-Falls.
  - Keine fachliche Trefferpriorisierung durch Listen-/Dictionary-Reihenfolge mehr — implizite First-Match-Entscheidungen entfallen ersatzlos.

## Betroffene Klassen und Komponenten

- **Logikklassen / Services:**
  - `FinanceManager.Infrastructure/Statements/StatementDraftService.Classification.cs` — Kernänderung: `TryAutoAssignContact` und `AssignContact` (Contains-Matching, `FirstOrDefault()`, Alias-Wildcard-Matching) werden auf duplikatfreie Kandidatenermittlung umgestellt.
  - `FinanceManager.Web/Mcp/McpSuggestionMatching.cs` — repliziert aktuell die First-Match-Logik; muss an die neue Kandidatenlogik angeglichen werden bzw. eine gemeinsame Implementierung nutzen.
  - Ggf. neuer gemeinsamer Matching-Service/Helper, der von Pipeline, UI-Endpunkt und MCP gemeinsam genutzt wird (abhängig von der Entscheidung Persistenz vs. Neuberechnung).
- **Datenmodell / DTOs:**
  - `FinanceManager.Shared/Dtos/Statements/StatementDraftEntryDetailDto.cs` — Erweiterung um die Kontakt-Kandidaten (mindestens Kontakt-Id und Anzeigename, sinnvollerweise Match-Art bzw. gefundenes Namens-/Alias-Muster), alternativ neuer separater Endpunkt.
  - Bei gewählter Persistenz: neue Felder an `StatementDraftEntry` (EF-Migration, `BackupDto`/`ToBackupDto()`/`AssignBackupDto()` mit Default-Werten, Backup-/Restore-Tests — vgl. `AGENT.md`-Regel zur Backup-Vollständigkeit).
- **API-Client:**
  - `FinanceManager.Shared/IApiClient.cs` und `FinanceManager.Shared/ApiClient.StatementDrafts.cs` — ggf. Übertragung der Kandidaten.
- **UI-Komponenten:**
  - `FinanceManager.Web/ViewModels/StatementDrafts/StatementDraftCardViewModel.cs` sowie das Kontakt-Lookup in der Detailkarte (`CardPage.razor`-Kontext) — Empty-Query-Verhalten: eintragsspezifische Kandidaten statt generischer Kontaktliste.
- **Enums:** keine neuen Enum-Mitglieder erkennbar; falls eine Match-Art als Enum modelliert wird, ist `EnumCoverageTests` zu ergänzen.
- **Tests:**
  - `FinanceManager.Tests` — neue Unit-Tests zum Otto.de/Westlotto-Muster (zwei Teilstring-Treffer, keine Auto-Zuordnung), zu kollidierenden Alias-Pattern, zum Name-plus-Alias-Doppeltreffer desselben Kontakts; Absicherung, dass bestehende Klassifikations- und Zahlungsdienstleister-Tests grün bleiben.
  - Bestehende Tests in `FinanceManager.Tests/ViewModels/StatementDraftCardViewModelTests.cs` für das Lookup-Verhalten.

## Implementierungsansatz

- **Erweiterung bestehender Klassen**, keine neue Entität im Grundsatz: `AssignContact` wird so umgebaut, dass statt des ersten Treffers alle zutreffenden Kontakt-Ids gesammelt und duplikatfrei zusammengeführt werden (derselbe Kontakt über Name und Alias zählt einmal). `TryAutoAssignContact` entscheidet anschließend: genau ein distinkter Kandidat → bisheriges Verhalten inkl. `MarkAccounted(...)` / `AssignContactWithoutAccounting(...)` und Sonderlogik für Self-/Bank-Kontakte sowie Zahlungsdienstleister-Zweiphasenlogik (`RecipientName`, dann `Subject`); mehrere Kandidaten → keine Zuordnung, keine Kontierung.
- **Kandidatentransport:** offen, ob on-the-fly beim Laden der Detailkarte (im `StatementDraftEntryDetailDto` oder über separaten Endpunkt) oder persistiert. Persistenz erfordert EF-Migration (nur per `dotnet ef migrations add`) und Backup-/Restore-Behandlung; Neuberechnung erfordert eine gemeinsame oder nachweislich gleichwertige Matching-Implementierung in Pipeline, UI und MCP (`McpSuggestionMatching`).
- **UI-Hook:** Das Kontakt-Lookup führt beim Fokussieren bereits eine Empty-Query-Suche aus; dieser bestehende Erweiterungspunkt wird genutzt, um bei leerem Query die eintragsspezifischen Kandidaten anzuzeigen. Sobald getippt wird, greift unverändert die bestehende Freitextsuche.
- **Abhängigkeiten:** `Contact`-Entität und Alias-Wildcards (Alias-Dictionary), normalisierte Textfelder `RecipientName`/`Subject` (ggf. `BookingDescription`), `StatementDraftEntryDetailDto`, API-Client, `StatementDraftCardViewModel`.

## Konfiguration

Aus der Anforderung ist kein Konfigurationsbedarf ableitbar; das Verhalten ist nicht als konfigurierbar gefordert. (Annahme: Die Strenge des Matchings — insb. der Umgang mit kurzen/generischen Mustern — ist ein fachlich festzulegendes Regelwerk, keine Benutzereinstellung.)

## Offene Fragen

Die folgenden Punkte sind im Issue selbst als zu klärende Entscheidungen markiert und müssen vor der Implementierung entschieden werden:

1. **Matching-Stufen:** Zählen Treffer aus Namens- und Alias-Matching gemeinsam als Mehrdeutigkeit, oder bleiben die Stufen priorisiert (zuerst Namen, Aliase nur wenn kein Namenstreffer)?
2. **Zahlungsdienstleister-Zweiphasenlogik:** Gilt Mehrdeutigkeit getrennt für `RecipientName` und `Subject`? Darf bei mehrdeutigem Recipient das Subject ausgewertet werden? Was gilt bei eindeutigem Zahlungsdienstleister im Recipient und mehrdeutigem Subject?
3. **Auswertungsgrundlage:** Welche Felder gehören fachlich zum Kontakt-Matching (`RecipientName`, `Subject`, ggf. `BookingDescription`)?
4. **Transport/Persistenz der Kandidaten:** On-the-fly-Neuberechnung (DTO oder separater Endpunkt) vs. Persistenz des Klassifikationsergebnisses (EF-Migration + Backup/Restore); Neuberechnung kann Ergebnisse nach Stammdatenänderungen verändern.
5. **Historische Daten:** Gilt das Verhalten nur für künftige Klassifikationen oder auch für erneut klassifizierte offene Entwürfe? (Bereits gebuchte Postings bleiben jedenfalls unverändert.)
6. **Randfall manuell gesetzte Kontakte:** Darf eine spätere erneute Klassifikation manuell gesetzte Kontakte verändern?
7. **Sortierung der Kandidaten:** alphabetisch oder nach Treffer-Spezifität (längster/spezifischster Treffer zuerst)?
8. **Kurze/generische Muster:** Bleibt das MVP streng, oder braucht es Mindestregeln gegen sehr kurze Kontaktnamen/Aliasmuster, damit die Automatik nicht übermäßig oft ausgesetzt wird?
9. **Sichtbarkeit außerhalb der Detailkarte:** Genügt der offene/nicht kontierte Zustand plus Vorschlagsliste, oder soll Mehrdeutigkeit zusätzlich in Liste, Ribbon oder Log erkennbar sein?

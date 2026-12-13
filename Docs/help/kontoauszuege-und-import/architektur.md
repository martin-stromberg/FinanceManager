← [Zurück zur Übersicht](index.md)

# Kontoauszüge und Import — Architektur

## Gesamtbild

Der Bereich folgt einer geschichteten Pipeline: Die Weboberfläche ruft die Web-API, Parser erzeugen Entwürfe und Entwurfszeilen, die Infrastruktur klassifiziert und persistiert sie, und die Buchungslogik überführt validierte Zeilen in Postings. Fachliche Entscheidungen sind möglichst in reine Domänenlogik ausgelagert, damit Oberfläche, API und Integrationskanäle keine divergierenden Regelrepliken bilden.

Die Kontaktauflösung ist als gemeinsame, reine Domänenlogik angelegt. Alle produktiven Auswerter — Schreibpipeline, Detail-API und MCP-Vorschläge — verwenden denselben `ContactMatcher`, damit keine abweichenden Matching-Repliken entstehen. Diese Seite beschreibt diesen architektonisch relevanten Ausschnitt; der vollständige Verarbeitungsfluss steht im [technischen Ablauf](ablauf-technisch.md).

## Beteiligte Komponenten

| Komponente | Typ | Rolle |
|------------|-----|-------|
| `ContactMatcher` | Domain-Service (statisch, zustandslos) | Normalisierung, Kandidatensammlung, Deduplizierung und eindeutigkeitsbasierte `ContactAssignmentDecision` |
| `ContactMatchSource` / `ContactMatchCandidate` / `ContactAssignmentDecision` | Domain-Value-Objekte | Entkoppelte Eingabe und Ergebnis der Kontaktauflösung ohne `DbContext` oder Entity-Mutation |
| `StatementDraftService.Classification` | Infrastructure-Service | Orchestriert die Klassifikation, lädt owner-gefilterte Stammdaten und wendet die Entscheidung persistent auf `StatementDraftEntry` an |
| `StatementDraftEntry` | Domain-Entity | Persistiert `ContactId`, `IsContactManual`, Status und Kostenneutralität; kapselt die Provenienzregel der Kontaktzuordnung |
| `StatementDraftService.GetEntryContactCandidatesAsync` | Application/Infrastructure-Service | Read-only-Neuberechnung der aktuellen Mehrdeutigkeitskandidaten für die Detailkarte |
| `StatementDraftsController.GetEntryAsync` | Web-API | Transportiert `ContactCandidates` im `StatementDraftEntryDetailDto` an die Oberfläche |
| `StatementDraftEntryCardViewModel` / `GenericCardPage` | UI | Zeigt die Kandidaten bei leerem Kontakt-Lookup und delegiert getippte Suchen an die generische Kontaktsuche |
| `FmStatementDraftAnalyzeTool` / `FmContactsSuggestTool` | MCP-Werkzeuge | Read-only Pipeline-Prognose beziehungsweise Kontaktauflösung über denselben Matcher; Mehrdeutigkeit erzeugt nur niedrigkonfidente Kandidatenvorschläge |
| `ParentAssignmentService` / `ContactService` / `SetupImportService` | Infrastructure-Services | Setzen beziehungsweise erhalten die Provenienz bei create-and-assign, Kontakt-Merge und Backup-Restore |

## Abhängigkeiten

Es entsteht keine neue externe Systemabhängigkeit und kein zusätzlicher Konfigurationsschalter. Die Laufzeitabhängigkeiten sind die bestehende EF-Core-Datenbank (Kontakte, Alias-Muster, Konten, Entwurfszeilen) sowie der vorhandene MCP-Endpunkt. Die Schreibrichtung ist klar getrennt:

- `ContactMatcher` ist rein und hat keine Datenbank- oder Service-Abhängigkeit.
- Die Klassifikation ist der einzige automatische Persistenzpfad der Zuordnungsentscheidung.
- Detail-API und MCP-Analyse lesen nur; sie verändern keine Kontakt-, Alias- oder Entwurfsdaten.
- Explizite Schreibaufträge laufen über die bestehenden Endpunkte beziehungsweise Services und setzen ihre Provenienz je Mutationspfad.

## Datenfluss

1. Beim Import oder bei einer Reklassifikation lädt `StatementDraftService.ClassifyInternalAsync` die owner-gefilterten Kontakte, deren Alias-Muster, das Bankkonto und den Self-Kontakt.
2. `ContactMatchSource.CreateMany` bildet die Entitäten auf matcher-fähige Eingaben ab. `ContactMatcher.ResolveAssignment` liefert eine reine Entscheidung einschließlich etwaiger `AmbiguityCandidates`.
3. Die Pipeline persistiert nur eindeutige Entscheidungen. Mehrdeutigkeit entfernt nicht manuelle Altbelegungen, kontiert nicht und unterdrückt die Known-Contact-Automatik.
4. Beim Öffnen der Detailkarte ruft `StatementDraftsController.GetEntryAsync` `GetEntryContactCandidatesAsync` auf. Dieselbe Match-Entscheidung wird gegen die aktuellen Stammdaten erneut berechnet; nur die Mehrdeutigkeitskandidaten werden als `ContactCandidateDto` im Detail-DTO transportiert.
5. Das UI-ViewModel ersetzt mit diesen Daten ausschließlich die leere Kontakt-Lookup-Abfrage. Eine Auswahl wird über den bestehenden atomaren Speicherpfad oder den Kontakt-Einzelendpunkt geschrieben und dadurch je Pfad als manuell markiert.
6. MCP-Analyse und MCP-Kontaktauflösung verwenden denselben Matcher read-only. Sie liefern bei Mehrdeutigkeit je Kandidat `confidence = "low"` und `ambiguous = true`, aber keinen hochkonfidenten Einzelvorschlag und keinen Neuanlagevorschlag.

```mermaid
graph TD
    C[(Kontakte und Aliase)] --> S[StatementDraftService.Classification]
    E[(StatementDraftEntries)] --> S
    S --> M[ContactMatcher]
    M --> D[ContactAssignmentDecision]
    D -->|eindeutig| P[Kontakt persistent zuordnen oder kontieren]
    D -->|mehrdeutig| U[Entry offen; keine Auto-Zuordnung]

    C --> Q[GetEntryContactCandidatesAsync]
    E --> Q
    Q --> M
    Q --> API[StatementDraftEntryDetailDto.ContactCandidates]
    API --> UI[StatementDraftEntryCardViewModel Kontakt-Lookup]
    UI --> SAVE[Expliziter Speicherpfad mit IsContactManual-Provenienz]

    C --> MCP[MCP-Analyse und Kontaktauflösung]
    E --> MCP
    MCP --> M
    MCP --> OUT[low-confidence Kandidatenvorschläge]
```

## Skalierung und Zuverlässigkeit

Die Kandidaten werden nicht persistiert und benötigen keinen Invalidierungsmechanismus; Stammdatenänderungen wirken deshalb beim nächsten Lesen sofort. Der Matcher ist zustandslos und damit parallel sicher. Die zusätzliche Detailermittlung bleibt owner-scoped und read-only. Langfristige Konsistenz entsteht nicht durch gespeicherte Kandidaten, sondern durch die Persistenz der Provenienz `IsContactManual` und die zentrale Wiederverwendung desselben Matchings in allen Kanälen.

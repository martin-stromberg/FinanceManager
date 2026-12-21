# Anforderung

## Anforderungstyp

Fehlerbericht

**Beobachtetes Fehlverhalten:** Ein Kreditkarten-Kontoauszug mit `DetectedAccountId` wird im Zuordnungsdialog `AssignStatementOverlay.razor` für die Abrechnungsposition eines Girokontoauszugs nicht angeboten. Die Aktion `AssignStatement` in `StatementDraftEntryCardViewModel.GetRibbonRegisterDefinition` entfernt durch `d.DetectedAccountId == null` jeden bereits einem Bankkonto zugeordneten Kandidaten, unabhängig vom Kontotyp.

**Erwartetes Verhalten:** Kontoauszüge ohne Bankkontozuordnung sowie mit Bankkonto vom Typ `AccountType.CreditCard` stehen zur Auswahl. Kontoauszüge mit anderen Bankkontotypen und der eigene Kontoauszug stehen nicht zur Auswahl. Diese Regel wird zusätzlich beim Assign/Speichern und beim Prüfen/Buchen serverseitig durchgesetzt.

## Fachliche Zusammenfassung

Eine Kontoauszugzeile kann einen vorhandenen Kontoauszug ohne Bankkonto oder einen Kreditkartenkontoauszug zugeordnet bekommen. Die Kandidaten werden durch einen dedizierten Endpunkt serverseitig gefiltert geladen. Bereits unzulässig gespeicherte Zuordnungen verhindern eine Buchung bei erneuter Prüfung.

## Fachlicher Scope

- **Verarbeitungseinheit:** Zuordnung eines bestehenden Statement Draft zu einer Zeile eines anderen Statement Draft einschließlich erneuter Validierung dieses Verweises beim Prüfen/Buchen des übergeordneten Auszugs.
- **Auslösende Ereignisse:** Öffnen der Aktion `AssignStatement`, Auswahl und Speichern eines Kandidaten, Prüfen oder Buchen des übergeordneten Auszugs.
- **Erwartete Wirkung:** Der Kreditkartenauszug ist im Dialog auswählbar und kann indirekt über die Giro-Auszugposition verarbeitet werden. Unzulässige Zuordnungen werden serverseitig abgelehnt; historische unzulässige Zuordnungen können nicht gebucht werden.
- **Umgang mit fehlenden Objekten:** Vorhandene Konten, Auszüge und Zeilen werden wiederverwendet; diese Aufgabe erzeugt keine fehlenden Konten oder Auszüge. Eine fehlende Bankkontozuordnung am Kandidaten ist ausdrücklich zulässig. Verhalten bei nicht vorhandenen referenzierten Datensätzen folgt dem bestehenden Servicevertrag und wird in der Bestandsaufnahme geprüft.
- **Scope-Ausschlüsse:** Kein zusätzlicher Ausschluss bereits anderweitig zugeordneter Split-Drafts über `IsSplitDraft` oder `ParentDraftId != null` (durch Repository-Inhaber entschieden). Keine weiteren fachlichen Ausschlüsse.
- **Auswahl/Identifikation:** Anwender wählen einen vorhandenen benannten Auszug im bestehenden Zuordnungsdialog aus; interne Kennungen sind keine neue Benutzereingabe.

## Betroffene Klassen und Komponenten

- `StatementDraftEntryCardViewModel`, insbesondere Aktion `AssignStatement`.
- `AssignStatementOverlay.razor` als vorhandener Auswahlfluss.
- Statement-Draft-Service und dessen Vertrag sowie bestehende Assign-/Speicher- und Prüf-/Buchungspfade (konkrete Symbole durch Bestandsaufnahme).
- Statement-Draft-HTTP-Controller und `IApiClient` / zugehöriger `ApiClient`-Teil für den dedizierten Kandidatenendpunkt.
- `StatementDraftDto`, `DetectedAccountId`, Bankkonto und `AccountType.CreditCard` als vorhandene Daten/Verträge. Neue persistierte Felder oder Enum-Mitglieder sind nicht gefordert.
- ViewModel-Unit-Test zur Reproduktion, Service-/API-Integrationstests für zulässige und unzulässige Varianten und E2E-Test des Happy Path.

## Implementierungsansatz

1. Zuerst einen ViewModel-Unit-Test schreiben und ausführen, der den fehlenden Kreditkartenkandidaten reproduziert. Erst nach dokumentiertem fachlichem Fehlschlag darf Produktivcode geändert werden.
2. Einen dedizierten Kandidatenendpunkt einführen, der serverseitig ohne Selbstbezug Auszüge ohne Konto und mit Kreditkartenkonto liefert. Der Kontotyp wird serverseitig anhand des Kontos geprüft, da `StatementDraftDto` nur `DetectedAccountId` enthält. Die bisherige Verwendung von `StatementDrafts_ListOpenAsync` mit `take: 200` und clientseitigem Filter wird ersetzt; eine etwaige Begrenzung ist im Plan bewusst zu gestalten.
3. Dieselbe fachliche Zulässigkeit serverseitig beim Assign/Speichern absichern. Ein zugeordnetes Konto anderen Typs, etwa `Giro` oder `Savings`, führt zur Ablehnung.
4. Beim Prüfen/Buchen die Zuordnung erneut validieren. Historische oder nachträglich unzulässig gewordene Referenzen dürfen keine Buchung ermöglichen.
5. Service-/API-Varianten und den E2E-Happy-Path ergänzen. Selbstbezug bleibt ausgeschlossen; Split-Drafts werden nicht zusätzlich ausgeschlossen. Besitzerfilterung gemäß `AGENTS.md` bleibt verbindlich.

## Konfiguration

Keine neue Konfiguration gefordert.

## Offene Fragen

Keine. Serverseitige Validierung, Split-Draft-Verhalten, ViewModel-Reproduktion und dedizierter Endpunkt sind vom Repository-Inhaber entschieden. Endpunktsignatur und Fehlersemantik werden im Implementierungsprozess festgelegt.

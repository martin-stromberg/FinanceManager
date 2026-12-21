# Umsetzungsplan: Kreditkarten-Auszugzuordnung

## Übersicht

Der Zuordnungsdialog lädt seine Kandidaten über einen neuen besitzerbezogenen Endpunkt. Auszüge ohne Konto und mit Kreditkartenkonto sind auswählbar; serverseitige Speicherung und erneute Prüfung vor Buchung sichern dieselbe Kontotypregel ab, auch für historische Verweise unabhängig vom Kontakttyp.

Basisbranch: `staging`. Modellwahl: aktuelles Modell gemäß Fallback geerbt.

## Scope-Klärung

| Feld | Festlegung |
|---|---|
| Verarbeitungseinheit | Bestehender Auszug als Split einer Zeile eines anderen Auszugs; einschließlich seiner bei Buchung verarbeiteten Uploadgruppe und verschachtelten Verweise |
| Auslösende Ereignisse | AssignStatement öffnen; Auswahl speichern; Auszug prüfen und buchen |
| Erwartete Wirkung | Kreditkartenauszug erscheint und kann über Giroauszug gebucht werden; unzulässige Kontotypen verhindern Speicherung bzw. Buchung |
| Fehlende Objekte | Konten, Kontakte, Auszüge und Zeilen werden wiederverwendet; kein automatisches Erzeugen. Fehlende Kontozuordnung ist zulässig. Fehlende/fremde Parent- oder Child-Datensätze werden nach bestehendem 404/409-Vertrag abgelehnt; referenziertes, nicht zum Besitzer auflösbares Konto darf keine Freigabe bewirken. |
| Asynchronität | Kandidaten laden und Speichern werden abgewartet; bestehende Overlay-Interaktion verwenden. Keine Hintergrundverarbeitung oder neuen Wartezustände. Wiederöffnen lädt aktuelle Kandidaten. |

### Scope-Ausschlüsse

Keine zusätzlichen Ausschlüsse. Bereits vom Inhaber am 21.12.2026 bestätigt: Kandidaten werden nicht aufgrund `IsSplitDraft`/`ParentDraftId` ausgeschlossen. Die vorhandene Speicherungssperre gegen doppelte Verknüpfung wird dadurch nicht aufgehoben; der Auftrag verlangt keine Mehrfachbuchung eines Drafts. Bestehende Uploadgruppen- und Kontaktregeln bleiben wirksam.

## Designentscheidungen

| Bereich | Ansatz | Grund |
|---|---|---|
| Kandidaten | Service Layer mit serverseitiger EF-Abfrage und besitzergefilterter Account-Existenzprüfung | DTO enthält bisher keinen Kontotyp; alle Clients erhalten dieselbe Auswahlregel |
| API | `GET api/statement-drafts/{draftId}/assignment-candidates`, `GetAssignmentCandidatesAsync(draftId, ownerUserId, ct)` und `StatementDrafts_GetAssignmentCandidatesAsync(draftId, ct)` | Parent wird besitzergefiltert geprüft; UserId ausschließlich Auth-Kontext |
| Rückgabe | Kleiner `StatementDraftAssignmentCandidateDto(DraftId, OriginalFileName)` in Shared/Dtos/Statements | Overlay braucht nur ID und lesbaren Namen; keine umfangreichen Entries für alle Kandidaten übertragen |
| Umfang | Alle offenen passenden Auszüge, stabil sortiert wie vorhandene offene Liste, ohne stillen take-Cap | Bisherige 3/200-Grenzen dürfen geeignete Kandidaten nicht verstecken. Keine neue Pagination-UI erforderlich. |
| Validierung | Existierende Assign- und ValidateCore-Regeln erweitern, gemeinsamer Prüfpfad für Validate und Book | BookCore ruft ValidateCore bereits vor Persistenz auf; fachliche Prüfung gehört in Service, nicht Controller |
| Fehler | Assign-Verstoß wie bisher InvalidOperationException → HTTP 409; fehlender Parent 404; Validate/Book Kontotypverstoß Error `SPLIT_DRAFT_HAS_ACCOUNT` | Bestehende lokalisierte Fehlerdarstellung wiederverwenden |

## Programmabläufe

### Auswahl

1. `StatementDraftEntryCardViewModel` führt AssignStatement aus.
2. Neuer Client ruft dedizierten Endpoint auf; Controller liest Owner aus `ICurrentUserService`.
3. Service prüft Parent-Besitz und liefert offene Auszüge desselben Besitzers, außer Parent, mit keinem Konto oder eigenem CreditCard-Konto. Keine Parent-/Split-Filter und kein Bezug auf Kontakt-Typ des Kandidaten.
4. ViewModel mappt Rückgabe ohne Kontotypfilter in LookupItems und öffnet unverändert `AssignStatementOverlay`. Benannte Auswahl und bestehende Such-/Auswahldarstellung bleiben erhalten.

### Assign/Speichern

1. Overlay nutzt bestehenden `SetEntrySplitDraftAsync`-Pfad.
2. Service prüft Parent/Zeile/Child-Besitz und explizit fehlenden Selbstbezug, vor jeder Mutation.
3. Bereits vorhandene kontobezogene CreditCard-Ausnahme bleibt bestehen und wird getestet; Konten anderer Besitzer oder fehlende referenzierte Konten dürfen nicht freigeben. Alle alternativen Entry-Update-/MCP-Pfade delegieren weiterhin hierher.
4. Persistenz erst nach erfolgreicher Prüfung. Kontozuweisung am bereits verknüpften Child (`SetAccountAsync`) darf die Regel weiterhin nicht umgehen.

### Prüfen/Buchen

1. `ValidateCoreAsync` untersucht jede tatsächlich zu verarbeitende Split-Verknüpfung einschließlich Uploadgruppen und verschachtelter Verweise, unabhängig davon, ob die Zeile einen PaymentIntermediary-Kontakt hat.
2. Konten werden ausschließlich über den Besitzer aufgelöst. Nicht-CreditCard-Konto am Child oder einem verarbeiteten Gruppenteil erzeugt `SPLIT_DRAFT_HAS_ACCOUNT` mit Error-Schwere. Kein Konto und eigenes CreditCard-Konto bestehen diese Regel.
3. Die Kontotypprüfung muss vor kontaktabhängigen Abbrüchen erfolgen; andere bestehende Validierungen und ihre Kontaktvoraussetzungen werden nicht unnötig verändert. Rekursion gegen Selbstbezüge/Zyklen absichern, damit historische Daten keine Endlosrekursion auslösen; ungültige Verweise dürfen nie als buchbar gelten.
4. `BookCoreAsync` verwendet dieselbe Prüfung vor Postingerzeugung. Auch `forceWarnings` übergeht Errors nicht. Tests weisen ausbleibende Buchungen bei Ablehnung nach.

## Neue Klassen

| Typ / Zielort | Zweck |
|---|---|
| Shared/Dtos/Statements/StatementDraftAssignmentCandidateDto.cs | Kleiner öffentlicher Kandidatenvertrag, XML-Dokumentation |
| Tests/Web/ViewModels/StatementDrafts/StatementDraftEntryCardAssignmentTests.cs | ViewModel-Reproduktion und Kandidatenübergabe; vorhandene Moq-/DI-Muster wiederverwenden |
| Tests/Infrastructure/Statements/StatementDraftAssignmentTests.cs | SQLite-Servicevarianten der Abfrage, Speicherung und Revalidierung |
| Tests.Integration/Statements/StatementDraftAssignmentTests.cs | Echter HTTP-/Auth-/Statusvertrag, isolierte Seeds |
| Tests.E2E/Tests/StatementDrafts/StatementDraftAssignmentE2ETests.cs | UI-Happy-Path, Kandidatensichtbarkeit, Layoutnachweis und Screenshots |

Neue Hilfstypen nur falls notwendig, als eigene Dateien im jeweiligen TestHelpers-/Infrastructure-Bereich. Keine neuen Produktbibliotheken oder Drittanbieterpakete.

## Änderungen an bestehenden Klassen

- `IStatementDraftService`: neue dokumentierte asynchrone Kandidatenmethode, nullable Rückgabe für unbekannten Parent, CancellationToken.
- `StatementDraftService`: Kandidatenabfrage AsNoTracking, Ownerfilter und stabile Sortierung; expliziter Self-Guard beim Assign; kontotypbezogene Graphprüfung in ValidateCore unabhängig von Kontakt. Bestehende Kontozuweisungssperre prüfen und nur bei nachgewiesener Lücke ändern.
- `StatementDraftsController`: neuer autorisierter GET-Endpoint mit 200/404; keine fachliche Kontotypprüfung im Controller.
- `IApiClient`, `ApiClient.StatementDrafts`: neuer Kandidatenvertrag und relativer API-Pfad, CT durchreichen.
- `StatementDraftEntryCardViewModel.GetRibbonRegisterDefinition`: statt ListOpenAsync den Kandidatenclient verwenden; Filter DetectedAccountId == null entfernen; bestehendes Overlay und Ribbon wiederverwenden.
- Vorhandene ViewModel-Testmocks nur bei Nutzung des geänderten Assign-Pfads anpassen. Keine neue UI-Eingabe und keine neuen Events/Eigenschaften nötig.

## Datenbankmigrationen

Keine. Keine neuen persistierten Felder, Backup-DTOs oder Enum-Mitglieder.

## Validierungsregeln

| Objekt | Regel | Ergebnis |
|---|---|---|
| Kandidaten-Parent | Eigener existierender Parent | Fremd/unbekannt 404, kein Datenleck |
| Kandidat | Eigener offener Draft, nicht Parent; kein Konto oder eigenes CreditCard-Konto | Andere Kontotypen fehlen; fremde Kontoauflösung gibt nicht frei |
| Split-Flags | Nicht als Kandidatenausschluss verwenden | Bereits zugeordnete offene Drafts bleiben sichtbar |
| Assign | Kein Selbstbezug; Owner- und Kontotypprüfung vor Speicherung | 409, Zuordnung unverändert |
| Historische Verweise | Kontotypregel auf allen verarbeiteten Zweigen und Uploadgruppenteilen | Error verhindert Buchung ohne Seiteneffekte, auch bei forceWarnings |
| Andere Konten | Giro und Savings exemplarisch ablehnen, generell nur CreditCard zulassen | Keine feste Positivliste anderer Typen erforderlich |

## Konfigurationsänderungen

Keine.

## Seiteneffekte und Risiken

- Unbegrenzte, schlanke Kandidatenliste ist bewusst gewählt; SQL filtert vor Projektion, kein N+1-Kontoladen.
- Neue Prüfung historischer Daten kann bisher buchbare, unzulässige Verweise sperren; dies ist erwartetes Verhalten.
- Kontaktunabhängige Graphprüfung darf existierende Summen-/Security-/Kontaktvalidierung nicht mehrfach ausführen oder verändern. Zyklische Altverweise benötigen begrenzte Traversierung.
- Neue Tests kanonisch ablegen. Bestehende Testablage E3 und vorhandenes Overlay E1/E5 nicht umziehen. Neue UI-Texte nur falls erforderlich in passenden de/en-resx; vorhandenen Fehlerkey bevorzugen. Alle neuen Clientpfade relativ; RootAbsolutePath-Guard mitlaufen lassen.
- Keine projektweite Konventionsänderung; keine Querschnittsliste erforderlich.
- Testausführung benötigt genehmigten Zugriff auf globale NuGet.Config wie Baseline; für E2E zusätzlich Edge und lokale Webprozesse. Blockaden ehrlich dokumentieren; reale Abnahme erfordert bei Nichtdurchführbarkeit Anwenderentscheidung.

## Umsetzungsreihenfolge

1. **Reproduktion vor Produktivcode.** Voraussetzungen: vorhandene Moq-/ViewModel-Hilfen, Unitbaseline. Neuen ViewModel-Test gegen aktuellen ListOpen-Aufruf mit kontoabhängigem Kreditkarten-Draft schreiben, Assign-Aktion auslösen und Overlay-Candidates auf dessen ID prüfen. Ausführen und fachlichen Assertion-Fehlschlag dokumentieren (Befehl/Exit/Erwartung). Build-/Setupfehler zählen nicht. Bis dahin keine Produktivänderung.
2. **Kandidatenvertrag und Abfrage.** Voraussetzungen: belegtes Rot aus Schritt 1. DTO und Servicevertrag, Serviceabfrage, Controller und Client in Abhängigkeitsreihenfolge ergänzen, Tests dazu.
3. **ViewModel umstellen.** Voraussetzungen: neuer Client. Reproduktion auf neue Datenquelle umstellen, dieselbe fachliche Kreditkarten-Erwartung behalten; Test muss grün werden. Selbstbezug/andere Konten werden serverseitig nachgewiesen; ViewModel reicht autoritative Kandidaten unverändert durch.
4. **Persistenz und Revalidierung absichern.** Voraussetzungen: Bestandsregeln und SQLite-Hilfen. Service-/API-Tests für bestehende und historische Varianten schreiben; notwendige Guards und kontaktunabhängige Prüfung implementieren.
5. **UI-End-to-End.** Voraussetzungen: neue API, lauffähiger Fixturehost/Browser, vorhandene Auth-/Seed-Helfer. Eigenständige E2E-Tests und reale Happy-Path-Abnahme mit Screenshots und BoundingBox-Assertions.
6. **Prüfung und Dokumentation.** Voraussetzungen: implementierte Tests. Reviews, Build, Unit-/Integrations-/E2E-Prüfungen; Befehle, exakte Ergebnisse und Artefakte protokollieren. Bestehende Hilfe, changes.log, README bei Bedarf und Release Notes pflegen; keine zusätzliche Chronik.

## Tests

### Neue Tests

| Test | Klasse | Nachweis |
|---|---|---|
| `AssignStatement_ShouldOfferCreditCardDraft_WhenAccountIsAssigned` | StatementDraftEntryCardAssignmentTests | Erster Regressionstest: alter Filter entfernt erwartete ID aus Overlay; erst rot ausführen |
| `GetAssignmentCandidatesAsync_ShouldReturnEligibleDrafts_WhenAccountsDiffer` | StatementDraftAssignmentTests (Service) | Kein Konto/CreditCard enthalten, Giro/Savings/Parent/fremde/gebuchte nicht enthalten; bereits verknüpfter offener Draft enthalten |
| `GetAssignmentCandidatesAsync_ShouldReturnAllEligibleDrafts_WhenMoreThanOldLimitExist` | Service/API | Mehr als 3 und mehr als 200 passende Drafts werden nicht abgeschnitten |
| `SetEntrySplitDraftAsync_ShouldEnforceAccountRule_WhenAssigningChild` | Service/API | null/CreditCard akzeptiert; Giro/Savings abgelehnt, unveränderte Persistenz |
| `SetEntrySplitDraftAsync_ShouldRejectSelfReference_WhenParentIsEligible` | Service/API | Eigenes konto-freies/CreditCard-Parent kann nicht sein eigenes Child werden |
| `AssignmentEndpoints_ShouldPreserveOwnerIsolation_WhenIdsBelongToOtherUser` | API | Candidate-Parent und Assign-Child fremd: kein Datenleck/keine Mutation; fehlende IDs gemäß Vertrag |
| `ValidateAndBook_ShouldRejectInvalidChildAccount_WhenReferenceAlreadyExists` | Service/API | Historischer Domain-Seed mit Giro/Savings; Intermediary und normaler Kontakt; Validate Error und Book verweigert, auch forceWarnings; keine Postings |
| `ValidateAndBook_ShouldCheckNestedAndGroupedDrafts_WhenInvalidAccountIsIndirect` | Service | Unzulässiger Uploadgruppenteil bzw. Enkel unter regulärem Kontakt gesperrt; gültiges Pendant null/CreditCard besteht |
| `ValidateAndBook_ShouldNotApproveUnresolvableReferences_WhenDataIsInvalid` | Service | Self/Zyklus bzw. fremdes/nicht auflösbares referenziertes Konto dürfen weder hängen noch Buchung freigeben |
| `SetAccountAsync_ShouldRejectNonCardAccount_WhenDraftAlreadyLinked` | Service | Bestehender Schutz gegen nachträgliche Umgehung bleibt erhalten |
| `AssignmentCandidatesClient_ShouldUseDedicatedRelativeEndpoint_WhenLoading` | API-Client | Routing und DTO-Deserialisierung; kein ListOpen/take-Fallback |

Parametrisierte Fälle statt unnötiger Testduplikate. XML-Kommentare und AAA, bestehende SQLite-/WebApplicationFactory-Hilfen nutzen. Testnamen bei Umsetzung an vorhandene Vertragstypen anpassen.

### Betroffene bestehende Tests

Vorhandene `StatementDraftEntryCardViewModelTests`-Moq-Setups bei Assign-Ausführung auf neuen Aufruf umstellen; bestehende SplitLink-/Bookingtests bleiben Regressionen und werden mit ausgeführt. Keine Massenumzüge oder fachfremden Reparaturen.

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Datei/Klasse | Akzeptanzkriterium / Zweck |
|---|---|---|---|
| Pflicht | Konto-freien und CreditCard-Draft anbieten, Giro/Savings/Selbst ausblenden | StatementDraftAssignmentE2ETests | Echte Kandidatenanzeige nach Ribbon-Aktion; Auswahl anhand Dateiname/Klartext |
| Pflicht | CreditCard-Auszug auswählen, speichern, Giroauszug prüfen/buchen | dieselbe | Vollständiger Happy Path bis sichtbarem Buchungserfolg und persistierter indirekter Verarbeitung |
| Pflicht | Historische unzulässige Zuordnung prüfen/buchen | dieselbe | Sichtbarer Validierungsfehler, kein Buchungserfolg; API-/Servicevarianten ergänzen Detailmatrix |

Authentifizierung, AccountsApiSeedHelper, BrowserApiHelper und echte PlaywrightWebAppFixture aus PreliminaryStatementDraftE2ETests wiederverwenden. Vorhandene E2E-Tests müssen fachlich nicht geändert werden. Overlay und sichtbare Inhalte auf BoundingBox-Einschluss prüfen; Screenshots von Kandidatenoverlay, gespeicherter Zuordnung und Buchungsergebnis unter ignoriertem artifacts-Pfad sichern und jedes Bild sichtbar öffnen/prüfen. Reale Abnahme denselben Ablauf gegen echten Host durchführen und separat dokumentieren; wenn automatisierter Browserlauf zugleich reale Abnahme ist, die tatsächlich sichtbaren Stationen mit Artefaktpfaden explizit belegen.

## Akzeptanzszenarien

| # | Szenario | Ausgangszustand/Auslöser | Schritte / sichtbare Wirkung | Nachweis |
|---|---|---|---|---|
| 1 | Happy Path | Eigener Giroauszug mit Abrechnungszeile und Zahlungspartner; CreditCard-Auszug gleicher Summe, gültige Child-Zeilen; noch keine Verknüpfung | Zeile öffnen → Assign → benannten CreditCard-Auszug wählen → speichern → Zuordnung nach Neuladen sichtbar → Giroauszug prüfen/buchen → Erfolg und indirekte Child-Verarbeitung sichtbar | ViewModel, API, E2E, reale Abnahme/Screenshots |
| 2 | Auswahl ohne Konto | Zusätzlich offener Draft ohne Konto | Assign öffnen → konto-freier Draft angeboten; Giro/Savings/Parent fehlen; bereits verknüpftes offenes Child nicht pauschal ausgefiltert | Service/API + UI-Auswahlnachweis |
| 3 | Historisch ungültig | Direkt persistierter Split mit Nicht-CreditCard-Konto, auch unter normalem Kontakt | Prüfen zeigt Error; Buchen mit/ohne forceWarnings verweigert, keine Postings | Service/API-Matrix + E2E-Fehlerfluss |
| 4 | Fehlende/fremde Objekte | Parent/Child fehlt oder gehört anderem Benutzer; Konto nicht zum Besitzer auflösbar | API lehnt ab ohne Daten anderer Benutzer zu liefern; kein automatisches Erzeugen und keine Mutation | API-/Servicetests |
| 5 | Wiederaufnahme | Dialog geschlossen oder Kontotyp zwischen Anzeige und Speichern geändert | Wiederöffnen lädt aktuell; serverseitiges Speichern verweigert inzwischen unzulässige Wahl; nach Korrektur neu auswählen | Service/API stale-state-Test, bestehender Dialogfluss |

## Offene Punkte

Keine. Die Inhaberentscheidungen sind übernommen; Signatur, Rückgabe und Fehlersemantik sind oben festgelegt.

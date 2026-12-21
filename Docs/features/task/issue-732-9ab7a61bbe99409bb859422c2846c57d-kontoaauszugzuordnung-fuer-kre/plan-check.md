# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|---|---|---|---|
| Reproduktion auf ViewModel-Ebene vor jedem Fix | Umsetzungsreihenfolge 1 verlangt fachlichen Assertion-Fehlschlag vor Produktivänderungen; spätere Datenquellenanpassung behält dieselbe Erwartung | `AssignStatement_ShouldOfferCreditCardDraft_WhenAccountIsAssigned` | Abgedeckt |
| Ohne Konto und mit CreditCard anbieten | Auswahl 3, EF-Owner-/Accountprüfung | Kandidatenmatrix Service/API, ViewModel und E2E-Auswahlnachweis | Abgedeckt |
| Giro/Savings und Selbstbezug ausschließen | Kandidatenregel und expliziter Assign-Self-Guard | Kandidatenmatrix, SelfReference Service/API, E2E-Sichtbarkeit | Abgedeckt |
| Split-Drafts nicht zusätzlich ausschließen | Scope und Auswahl verbieten Parent-/Split-Filter ausdrücklich | Bereits verknüpfter offener Draft in Kandidatenmatrix enthalten | Abgedeckt |
| Dedizierter Endpoint statt ListOpen mit Cap | GET assignment-candidates, schlankes DTO, neuer Client, alle offenen geeigneten Kandidaten ohne stilles Limit | Clientvertrag und mehr als 3/200 Kandidaten auf Service/API-Ebene | Abgedeckt |
| Servervalidierung beim Assign/Speichern | Bestehende Kontotypprüfung beibehalten, Ownerauflösung/Selfschutz vor Mutation; weitere Pfade delegieren dorthin | null/CreditCard/Giro/Savings-Matrix mit Persistenzprüfung, SetAccount-Regression und Ownerfälle | Abgedeckt |
| Erneute Prüfung beim Prüfen/Buchen | ValidateCore prüft jeden verarbeiteten Zweig kontaktunabhängig, Book verwendet Prüfung vor Postings; Error auch bei forceWarnings | Historische Referenzen mit normalen und Intermediary-Kontakten, verschachtelte/gruppierte Fälle, keine Postings | Abgedeckt |
| Besitzerisolation und ungültige Referenzen | Parent/Child/Account besitzergefiltert; fehlende/fremde Objekte und begrenzte Traversierung | Service-/API-Ownerfälle, fehlende IDs, unauflösbare Referenzen und Zyklen | Abgedeckt |
| Erfolgreiche indirekte Kreditkartenbuchung | Happy Path Auswahl, Speichern, Neuladen, Prüfen/Buchen des Giroauszugs | E2E-Happy-Path plus reale Abnahme und Screenshots | Abgedeckt |
| Vollständiger Scope und Wiederaufnahme | Scope-Tabelle, Akzeptanzszenarien 1–5, Wiederöffnen lädt neu; keine automatischen Objektneuanlagen | API-/Service-Stale-State-Test und reale UI-Abnahme | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|---|---|---|
| Ribbon öffnet benannte Kandidatenauswahl; konto-frei/CreditCard sichtbar, Giro/Savings/Parent verborgen | `StatementDraftAssignmentE2ETests`, Kandidatenanzeige | Abgedeckt |
| CreditCard auswählen und speichern, Zuordnung nach Neuladen, Giroauszug prüfen/buchen und indirekte Verarbeitung | dieselbe Klasse, vollständiger Happy Path | Abgedeckt |
| Historisch unzulässige Zuordnung sperrt sichtbare Prüfung/Buchung | dieselbe Klasse, historischer Fehlerfluss | Abgedeckt |
| Dialoglayout und sichtbares Ergebnis | BoundingBox-Einschluss; Screenshots von Overlay, gespeicherter Zuordnung und Buchungsergebnis einzeln öffnen und prüfen | Abgedeckt |
| Gefälschte fremde/fehlende IDs, beschädigte historische Graphen und Detailmatrix forceWarnings | Service-/API-Tests; diese Manipulationen werden nicht als neue UI-Aktion angeboten | Nicht erforderlich mit Begründung |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

Prüfbasis: `requirement.md`, `inventory.md`, alle drei verlinkten Detaildokumente `inventory/logic.md`, `inventory/models.md`, `inventory/tests.md`, `plan.md` und `tasks.md`, am 21.12.2026 vollständig per Get-Content gelesen. Die Tabelle referenziert konkrete Abschnitte und geplante Tests; sie bescheinigt Planvollständigkeit, keine bereits erfolgte Implementierung oder Testausführung. Keine projektweite Konventionsänderung laut Inventur; deshalb keine Querschnittsliste erforderlich.

Die bestehende Speicherungssperre gegen doppelte Verknüpfung wird im Scope ausdrücklich beibehalten; sie erzeugt keinen zusätzlichen Kandidatenfilter. Der vorhandene Zahlungspartnervertrag beim Assign bleibt wirksam. Diese Unterscheidung ist mit der Inhaberentscheidung vereinbar, Split-Drafts in der Auswahl nicht zusätzlich auszuschließen.

Neue Tests und DTOs folgen den kanonischen Zielorten. `tasks.md` liegt gemäß AGENTS.md innerhalb des Featureverzeichnisses; historische Skill-Pfadkonventionen wurden hierfür übersteuert. Keine neuen persistierten Felder, Enum-Mitglieder oder Abhängigkeiten geplant. Modell gemäß Fallback geerbt.

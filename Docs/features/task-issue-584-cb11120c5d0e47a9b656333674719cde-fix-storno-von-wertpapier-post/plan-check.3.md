# Plan-Gegenprüfung

> Zweite Gegenprüfung (2026-12-18) nach Überarbeitung des Plans. Die erste Prüfung (`plan-check.2.md`) beanstandete drei Lücken: unvollständige Querschnittsliste, fehlender Negativtest für malformed `statementDraft`, unklare Bestätigungsevidenz der Scope-Ausschlüsse 6–8. Alle drei Punkte wurden im überarbeiteten Plan geschlossen und hier erneut vollständig geprüft.

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Bestätigungsdialog zentral über `IConfirmationService.ConfirmAsync` vor der Stornierung | Bereits implementiert (uncommitted), im Plan als Ausgangszustand verankert; `ReverseAsync` mit `ConfirmationRequest`, Severity `Warning` | `ReverseAsync_CancelledConfirmation_DoesNotCallReverseApi` (bestehend), E2E Happy Path | Abgedeckt |
| Dialogtext verständlich (ohne „Buchungsgruppe") inkl. Hinweis auf offenen Kontoauszug (verwerfen oder erneut kontieren und buchen), de/en | Umsetzungsschritt 1: `Confirmation_ReversePosting_Message` in allen drei resx-Dateien jargonfrei umformuliert inkl. Kontoauszug-Hinweis; Zieltexte sinngemäß benannt | `ReversePostingConfirmationResources_ContainStatementDraftHint_DeAndEn` (inhaltliches Pinning: enthält „Kontoauszug"/„statement draft", „verworfen"/„discard", „erneut kontiert"/„re-assign"; enthält nicht mehr „Buchungsgruppe"/„posting group"); E2E-Dialogtext-Assertion im Happy Path | Abgedeckt |
| Bestätigen → API-Aufruf und Navigation zur Storno-Buchung | Schritt 3/Programmablauf: `Postings_ReverseAsync` erst nach Bestätigung; Navigation mit `statementDraft`-Query-Parameter | `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam`; E2E Happy Path | Abgedeckt |
| Abbruch → kein API-Aufruf, keine Zustandsänderung | Unverändert implementiert (Reentrancy-Sperre, zustandsneutraler Abbruch) | E2E `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` (weiterlaufend); Akzeptanzszenario 2 | Abgedeckt |
| Deaktivierte Option `ShowConfirmations` → sofortige Ausführung ohne Dialog; kein Browser-`confirm()`, keine unumgängliche Abfrage | Scope-Ausschluss 5 (bestätigt); Wiederverwendung des zentralen Dienstes mit Fallback | E2E `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog` (um Link-Assertion ergänzt); Akzeptanzszenario 3 | Abgedeckt |
| Link zum Kontoauszug (`StatementDraft`) in der Stornobuchung; Klick navigiert zur Kontoauszug-Ansicht | Designentscheidung Query-Parameter-Transport + Linked-Ribbon-Aktion `OpenStatementDraft` (`Ribbon_Group_Linked`, `RequestOpenLinkedCard`, anwendungsrelative Route); Umsetzungsschritte 2–3 | Unit `GetRibbonRegisters_OpenStatementDraft_Enabled_AndRaisesOpenPostingsUrl` (URL-Pinning ohne führenden Slash); E2E `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` inkl. Datenbank-Gegenprobe (`REVERSAL_…`) | Abgedeckt |
| Kein Fehler bei fehlendem/ungültigem Kontoauszug-Bezug — Link entfällt (deaktiviert) | Validierungsregel: GUID-Parsing, ungültige Werte werden ignoriert; Linked-Aktion deaktiviert; Programmablauf „Direktes Öffnen ohne Query-Parameter" | Negativtest bUnit `CardPage_MalformedStatementDraftQueryParam_IsIgnored` (malformed GUID) mit begründeter Teststufen-Wahl; E2E Direktaufruf ohne Parameter (deaktivierter Link, kein Fehler); Akzeptanzszenario 4 | Abgedeckt |
| Zentralisierung der duplizierten E2E-Stabilitätswarte | `BlazorServerSync.WaitForStableElementAsync` zentral; `ListPageGateway` und `PostingReversalPlaywrightTests` als parametrisierte Hüllen; Umsetzungsschritt 5; auf die zwei Review-Duplikate begrenzt (Scope-Ausschluss 8, bestätigt) | Verhaltensgleichheits-Nachweis: gezielter Lauf von `PostingReversalPlaywrightTests` plus mindestens einer listenbasierten E2E-Klasse mit `ListPageGateway`-Nutzung | Abgedeckt |
| Dauerhafte Projektregel in `AGENT.md` (zentrale Bestätigung für irreversible/hochwirksame Aktionen) | Bereits implementiert (uncommitted); Querschnittsliste „Migriert (erledigt)" | Querschnitts-/Review-Nachweis; keine Testanforderung (Dokumentationsregel) | Abgedeckt |
| Keine Datenmodell-/API-/Migrations-/Backup-Änderung | Explizit im Plan: keine Migrationen, keine Vertragsänderung, Backup unberührt | Nicht erforderlich — keine persistierten Felder | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Happy Path komplett: Security-Buchung öffnen → `#Reverse` → Dialog mit neuem Text inkl. Kontoauszug-Hinweis → geometrische Assertions (BoundingBox) → Bestätigen → Navigation mit `statementDraft`-Query → Linked-Aktion aktiviert → Screenshot | Erweiterung `ReverseSecurityPosting_WithoutAccountViaCardRibbon_ReversesGroupAndNavigates` | Abgedeckt |
| Linknavigation: Klick auf `#OpenStatementDraft` → anwendungsrelative URL `card/statement-drafts/{id}` → Kontoauszug-Karte lädt stabil → Datenbank-Gegenprobe des serverseitig erzeugten Entwurfs → Screenshot | Neuer Test `ReverseSecurityPosting_StatementDraftLink_NavigatesToCreatedDraft` | Abgedeckt |
| Abbruch bleibt zustandsneutral | Bestehender Test `ReverseSecurityPosting_ConfirmationCancel_KeepsGroupUnchanged` | Abgedeckt |
| Deaktivierte Dialoge → sofortige Ausführung, Link dennoch verfügbar | Bestehender Test `ReverseSecurityPosting_ConfirmationsDisabled_ExecutesWithoutDialog`, um Link-Assertion ergänzt | Abgedeckt |
| Direktaufruf ohne Query-Parameter → deaktivierter Link, kein Fehler | Neuer E2E-Direktaufruf-Test | Abgedeckt |
| Malformed `statementDraft`-Parameter (reiner Parsing-Pfad) | bUnit `CardPage_MalformedStatementDraftQueryParam_IsIgnored` — begründet als kleinste belastbare Stufe (GUID-Validierung liegt in `CardPage.OnParametersSetAsync`; bUnit-Infrastruktur für Query-Parameter-Fälle vorhanden); der fehlende-Parameter-Pfad bleibt zusätzlich E2E-abgedeckt | Abgedeckt (Begründung nachvollziehbar) |
| Serverseitiger Fehler nach Bestätigung | Bestehender E2E `ReverseUngroupedSavingsPlanActualReport_ShowsValidationErrorWithoutPartialReversal` | Abgedeckt |
| Verhaltensgleichheit der zentralisierten Stabilitätswarte | Gezielter Lauf listenbasierter E2E-Klasse(n) mit `ListPageGateway` plus `PostingReversalPlaywrightTests` | Abgedeckt |
| Dialoggeometrie (BoundingBox) bei längerem Text | Vorhandene geometrische Assertions werden im Happy-Path-Test weiter ausgeführt (Risikoabschnitt benennt dies explizit) | Abgedeckt |
| Abnahme-Screenshots für Sichtprüfung | `posting-reversal-confirmation-dialog.png`, `posting-reversal-confirmed-card.png`, `posting-reversal-statement-draft.png` in `acceptance-shots/` | Abgedeckt |
| Unterbrechung während offenem Dialog (Reload/Circuit-Abbruch) | Kein neuer E2E-Test — begründet: kein mutierender Aufruf vor der Entscheidung, kein fortzusetzender Hintergrundprozess; durch Aufbau des zentralen Mechanismus abgesichert (Akzeptanzszenario 5) | Nicht erforderlich mit Begründung |

## Geprüfte Querschnittsvollständigkeit

Stichproben-/Vollabgleich der Fundstellen aus `inventory/querschnitt.md` gegen die Querschnittsliste des Plans: alle 30+ Fundstellen sind mit Entscheidung (migriert/bewusst unverändert) und nachvollziehbarer Begründung enthalten — u. a. `AGENT.md`:34–42, `PostingsCardViewModel.cs`:198–230, Browser-`confirm()`-Suche, `HttpClientExtensions.cs`:157–158, `BaseViewModel.cs`/`ViewModelBase.cs`, `NullConfirmationService`, Host-Einbindungen (`CardPage`/`ListPage`/`Home`/`ReportDashboard`), `ConfirmDialog`/`ConfirmationDialogHost`, `app.css`-Geometrie, alle drei resx-Dateien (Storno-Keys und `Ribbon_Reverse`), `Ribbon.razor`, `sprite.svg`, die 44 produktiven `ConfirmAsync`-Verwendungen (Sammelzeile mit Verweis auf die vollständige Inventurliste), `PostingsController`, `FmPostingReverseTool`, `Home.razor`:52 (`alert-link`-Muster — begründet verworfen zugunsten der Ribbon-Konvention), `BankAccountCardViewModel.cs`:616–617, `CardPage.razor`:102–103 und :234–236, Guard/Präzedenzfall `f3b477e5` (inkl. begründeter Kompensation der Guard-Reichweitenlücke über URL-Pinning im Unit-Test und E2E-Assertion), Kontoauszug-Routen-Links, `ListPageGateway.cs`:236–251 und `PostingReversalPlaywrightTests.cs`:477–503 (beide „Migriert"). Keine fehlende Fundstelle, keine Entscheidung ohne Begründung.

## Geprüfte Scope-Klärung und Ausschlüsse

- `Scope-Klärung` vollständig: Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung und Umgang mit fehlenden Objekten sind konkret gefüllt (inkl. Fallback `ShowConfirmations`, serverseitig garantierter Entwurfserzeugung, malformed/fehlendem Parameter, `Posting == null`, bereits stornierten Buchungen).
- Scope-Ausschlüsse 1–8 tragen alle eine Begründung und den Status `bestätigt` mit Datum.
- Bestätigungsevidenz der Ausschlüsse 6–8: im Plan wörtlich dokumentiert („Die drei Ausschlüsse sind bestätigt.", 2026-12-18) und inhaltlich auf alle drei Ausschlüsse bezogen — die frühere Lücke ist geschlossen.

## Hinweise

- Der Negativtest für malformed `statementDraft` ist bewusst als bUnit- statt E2E-Test angesetzt; die Begründung (Validierung liegt in `CardPage`, vorhandene bUnit-Query-Parameter-Infrastruktur, fehlender-Parameter-Pfad bleibt E2E-abgedeckt) ist nachvollziehbar und verletzt keine Testanforderung, da kein eigener sichtbarer Benutzerfluss für malformed URLs existiert.
- Der veraltete-`statementDraft`-Fall (Lesezeichen auf inzwischen gebuchten/gelöschten Entwurf) ist bewusst kein neuer Fehlerpfad; er sollte bei der Umsetzung im gezielten E2E-Lauf zumindest stichprobenartig beobachtet werden (bestehende Leer-/Fehlerzustände der Kontoauszug-Karte greifen).
- `ReverseAsync_ConfirmedConfirmation_NavigatesWithStatementDraftQueryParam` und die Anpassung von `ReverseAsync_ShouldRaiseNavigateToPostingAction_OnSuccess` überlappen sich; die im Plan genannte Option „ausrichten bzw. ersetzen" ist bei der Umsetzung eindeutig zu entscheiden, damit keine doppelte Payload-Pinnung entsteht.

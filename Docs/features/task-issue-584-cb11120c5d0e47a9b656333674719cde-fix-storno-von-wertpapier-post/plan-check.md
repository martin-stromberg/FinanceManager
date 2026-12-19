# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig und umsetzungsreif

Die drei in `plan-check.6.md` beanstandeten Lücken zum realen Ausnahmeverhalten von `Postings_ValidateReversalAsync`, zur Behandlung von `ApiAuthenticationRequiredException` und zum Validierungs-Wartefenster sind in Iteration 4 des Plans (`plan.md`, Stand 2026-12-19) sowie in der Aufgabenliste (Aufgaben 79, 84, 92–94) vollständig, widerspruchsfrei und testbar geschlossen. Die im Plan getroffenen technischen Aussagen wurden gegen den realen Code verifiziert und sind zutreffend.

## Verifikation der früheren Lücken gegen den realen Code

### 1. Realer Fehlschlagmodus von `Postings_ValidateReversalAsync` — geschlossen

- **Verifiziert:** `FinanceManager.Shared/ApiClient.Postings.cs:151–156` ruft `EnsureSuccessOrSetErrorAsync` **ohne** Catch auf — im Gegensatz zu `Postings_ReverseAsync` (Zeilen 137–141 mit `try/catch` und `null`-Rückgabe). Die Plan-Aussage „wirft statt `null` zu liefern" ist damit zutreffend.
- **Verifiziert:** `FinanceManager.Shared/ApiClient.cs:50–58` — `EnsureSuccessOrSetErrorAsync` wirft bei Authentifizierungsfehlern `ApiAuthenticationRequiredException` und sonst über `EnsureSuccessStatusCode` eine `HttpRequestException`.
- **Verifiziert:** `FinanceManager.Shared/ApiAuthenticationRequiredException.cs:11` — `ApiAuthenticationRequiredException` erbt von `HttpRequestException`; die im Plan geforderte vorangestellte Ausnahme (`catch (ApiAuthenticationRequiredException) { throw; }` vor der generischen Behandlung) ist damit technisch zwingend und korrekt beschrieben.
- Der Plan trifft nun eine verbindliche Entscheidung (Designentscheidung „Fehlschlag des Validierungsaufrufs", `plan.md` Zeile 48): enges lokales `try/catch` ausschließlich um den Validierungsaufruf im ViewModel, Auth-Rethrow vorangestellt, `HttpRequestException`/`TaskCanceledException`/`JsonException` sowie `null` auf den generischen lokalisierten Key ohne Dialog/Reverse/Navigation, Freigabe der Sperre im `finally`. Shared-Client, Endpunkt und Serververtrag bleiben unverändert — konsistent mit Scope-Ausschluss 9.
- Die Begründung gegen eine Änderung des Shared-Clients (alle Verbraucher betroffen, Vertragsrand) ist nachvollziehbar; die lokale Behandlung ist minimal-invasiv und entspricht dem etablierten Projektmuster (`McpAccessCardViewModel` verwendet denselben Filter `when (ex is not OperationCanceledException and not ApiAuthenticationRequiredException)`).

### 2. `ApiAuthenticationRequiredException` — geschlossen

- Das Verhalten ist verbindlich festgelegt: weitergeworfen, nicht in die generische Kartenrückmeldung übersetzt, kein Dialog, kein Reverse-Aufruf.
- **Verifiziert:** Der Login-Umleitungsmechanismus ist real zweigleisig vorhanden — `AuthenticationRedirectMiddleware` (`FinanceManager.Web/Infrastructure/Auth/AuthenticationRedirectMiddleware.cs:49`) für den Prerender und das `AuthenticationRequired`-Event (`FinanceManager.Web/Components/AuthRedirect.razor:19–27`) im interaktiven Circuit. Das Event wird in `TrySetErrorFromResponseAsync` (`ApiClient.cs:136–139`) noch vor dem Wurf ausgelöst, sodass die Umleitung unabhängig vom Rethrow ausgelöst wird; der Rethrow entspricht dem dokumentierten Projektmuster (vgl. `McpAccessCardViewModel.cs:504`: „Propagated so the authentication redirect machinery can handle the expired session").
- **Testbar:** Aufgabe 93 / `ReverseAsync_ValidationThrowsAuthenticationRequiredException_RethrowsWithoutFeedback` pinnt Rethrow, fehlende Kartenrückmeldung, kein Dialog und keinen Reverse-Aufruf.
- Die aktuelle `ReverseAsync`-Struktur (`PostingsCardViewModel.cs:229–281`) hat im äußeren `try` kein `catch` — ein weitergeworfener Validierungs-Auth-Fehler propagiert also tatsächlich aus dem Callback, statt versehentlich vom bestehenden inneren `catch (Exception)` um den Reverse-Aufruf verschluckt zu werden, da die Validierung vor diesem Block liegt. Plan und Ist-Struktur sind kompatibel.

### 3. Validierungs-Wartefenster — geschlossen

- Der Plan beschreibt das transiente Fenster „Validierung läuft" nun explizit als eigenen Zustand (`plan.md` Zeilen 45, 67): Die Reentrancy-Sperre wird bewusst **vor** dem Validierungs-GET gesetzt; ein erneuter Klick endet sofort ohne zweite Validierung/Dialog/Reverse; der vorhandene transiente Tooltip `Ribbon_Reverse_Tooltip_InProgress` wird begründet wiederverwendet (kein neuer Key nötig); nach negativem/fehlerhaftem Abschluss wird die Sperre im `finally` freigegeben und die Aktion wieder aktiv.
- **Testbar und direkt gatebar:** Aufgabe 94 / `ReverseAsync_PendingValidation_BlocksRetriggerAndReenablesAfterNegativeCompletion` hält die Validierung per `TaskCompletionSource` ausstehend und prüft Deaktivierung währenddessen, Retrigger-Blockade (keine zweite Validierung) sowie Wiederaktivierung und erneute Auslösbarkeit nach negativem Abschluss. Damit ist der erste neue asynchrone Zustand unmittelbar — nicht nur indirekt über die spätere Bestätigungsphase — abgesichert. Die bisherigen InProgress-Tests bleiben für die spätere Ausführungsphase benannt (`plan.md` Zeile 242).
- **Verifiziert:** Die vorhandene Implementierung setzt die Sperre bereits vor dem Bestätigungsblock und gibt sie im äußeren `finally` mit explizitem `RaiseStateChanged` frei (`PostingsCardViewModel.cs:232–280`); die geplante Erweiterung fügt sich in diese Struktur ein.

## Abgleich Akzeptanzkriterien

||| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|||--------------------|-------------------|----------------------|--------|
||| Ribbon-Aktion `Reverse` in allen fachlichen Dauerzuständen sichtbar und aktiv; keine Deaktivierung bei `IsReversed`/`IsReversal`, keine tooltip-only-Dauerblockade | `actionsDisabled` ohne `IsReversed`/`IsReversal`; Tooltip-Keys entfallen aus Code und resx; Deaktivierung nur transient (`Posting == null`, laufender Gesamtvorgang inkl. Validierungsfenster) | Enabled-Pinning-Tests für beide Dauerzustände (Aufgabe 86), E2E prüft aktive `#Reverse`-Aktion in den nicht stornierbaren Flüssen | Abgedeckt |
||| Klick prüft zuerst `Postings_ValidateReversalAsync`, erst danach bei positivem Ergebnis `IConfirmationService.ConfirmAsync` | Erster fachlicher Schritt nach `Posting == null`-Guard und Reentrancy-Sperre; keine Validierung beim Kartenladen | `ReverseAsync_ValidValidation_RequestsConfirmationBeforeReverse` (Aufgabe 85) pinnt die Aufrufreihenfolge | Abgedeckt |
||| Nicht stornierbar: sofortige verständliche lokalisierte Rückmeldung mit Grund, ohne Dialog und ohne Reverse-API-Aufruf | Kind-spezifische Keys für die vier handhabbaren Klassen, generischer Fallback; Ausgabe über `SetError`-Resource-Key-Mechanismus (verifiziert in `BaseViewModel.cs`: `Localizer?[LastErrorCode]`-Auflösung vorhanden) | Theory über alle `ErrorKinds` inkl. unklassifiziertem Fall (Aufgabe 83, als Rot-Nachweis vor dem Fix), Ressourcen-Pinning de/en (Aufgabe 87), zwei E2E-Flüsse (Aufgaben 88–89) | Abgedeckt |
||| `null`, unbekannte `ErrorKinds` oder Fehlschlag des Validierungsaufrufs: generische verständliche Rückmeldung, kein Dialog, kein Reverse-Aufruf | Vollständig: `null`-Fall, unbekannte/unklassifizierte/leere `ErrorKinds`, `HttpRequestException`, `TaskCanceledException`/Timeout, `JsonException` — alle auf denselben generischen Key; Auth-Ausnahme ausgenommen und begründet | `ReverseAsync_ValidationReturnsNull_...` (Aufgabe 84), `ReverseAsync_ValidationThrowsHttpRequestException_...` mit realem Nicht-Erfolgsstatus wie ihn `EnsureSuccessStatusCode` erzeugt (Aufgabe 92), Auth-Rethrow-Test (Aufgabe 93) | Abgedeckt |
||| Valid stornierbar + `ShowConfirmations` aktiv: zentraler lokalisierter Dialog mit Kontoauszug-Hinweis; Reverse erst nach Bestätigung | Unveränderter implementierter Bestand | Bestehende ViewModel-/bUnit-/E2E-Tests laufen über positiv gemockte Standardvalidierung weiter (Aufgabe 82) | Abgedeckt |
||| Abbruch: kein API-Aufruf, keine Zustandsänderung | Unverändert; Validierung ist lesender GET | E2E-Abbruchtest und ViewModel-Abbruchtest bleiben benannt | Abgedeckt |
||| Deaktivierte Dialoge: sofortige Ausführung bei valid stornierbarer Buchung | Unverändert, Validierung bleibt vorgeschaltet | E2E- und ViewModel-Tests benannt | Abgedeckt |
||| Kontoauszug-Link, anwendungsrelative Navigation, kein Link ohne validen `statementDraft`-Parameter | Unveränderter Bestand (Query-Parameter, `Guid.Empty`-Validierung, `Hidden`) | Bestehende Unit-/bUnit-/E2E-Nachweise bleiben | Abgedeckt |
||| Übergangsverhalten Loading/InProgress: keine Doppelausführung, verständlicher transienter Zustand, Freigabe nach Abschluss | Wartefenster jetzt explizit modelliert; Sperre umschließt Validierung + Dialog + Ausführung; Freigabe im `finally` | Neuer direkter Gate-Test (Aufgabe 94) plus bestehende transiente Tests | Abgedeckt |
||| Keine Änderung an Server-Fachlogik, Validierungsvertrag, API-Endpunkten, Datenmodell, EF-Schema, MCP-Tool | Konsistent ausgeschlossen; lokale ViewModel-Behandlung statt Client-Vertragsänderung | Controller-/Integrationstests unverändert als Bestandsschutz | Abgedeckt |
||| Keine vorab sichtbare Storno-Warnlogik beim Laden der Karte | Validierung ausschließlich im Klick-Handler | Indirekt durch Aufbau der Tests; Aufrufpunkt eindeutig festgelegt | Abgedeckt |

## E2E-Abdeckung

||| Benutzerfluss | Geplanter E2E-Test | Status |
|||---------------|--------------------|--------|
||| Valid stornierbar: aktive Aktion → positive Validierung → Dialog → Navigation mit `statementDraft` | Happy-Path-Bestandstest läuft weiter (zusätzlicher GET transparent) | Abgedeckt |
||| Abbrechen zustandsneutral / deaktivierte Dialoge / Linknavigation / Direktaufruf ohne Parameter | Bestandstests weiterlaufen lassen | Abgedeckt |
||| Fachlich nicht stornierbar: aktive Aktion → Klick → kein Dialog, lokalisierte Sofortrückmeldung, keine DB-Änderung | Umbau des SavingsPlan-Tests (Aufgabe 88) | Abgedeckt |
||| Bereits storniert / Storno-Buchung: aktive Aktion → Klick → kein Dialog, lokalisierte Rückmeldung | Neuer Test (Aufgabe 89) plus Abnahme-Screenshot (Aufgabe 90) | Abgedeckt |
||| Validierungs-Transport-/Serverfehler vor dem Dialog | Bewusst kein eigener E2E-Test — jetzt ausreichend **begründet**: Das Rendering derselben generischen Kartenrückmeldung ist im negativen Validierungs-E2E-Fluss abgedeckt; der transportseitige Auslöser ist Infrastrukturverhalten, nur invasiv und flakeanfällig im Browserlauf erzeugbar, und die Ausnahmebehandlung selbst ist deterministisch unit-testbar (Aufgaben 92–93, 84). Die frühere Lücke bestand in der fehlenden realitätsnahen Ausnahmeabdeckung — diese ist nun im Unit-Test mit echtem Nicht-Erfolgsstatus gegeben | Abgedeckt |

## Verbleibende Beobachtungen (nicht planblockierend)

- Die Catch-Aufzählung (`HttpRequestException`, `TaskCanceledException`, `JsonException`) deckt alle realistischen Fehlschläge eines GET-JSON-Endpunkts ab. Theoretisch verbleiben exotische Ausnahmen (z. B. `NotSupportedException` bei einer Erfolgsantwort mit Nicht-JSON-Content-Type) unbehandelt; sie würden statt der generischen Rückmeldung propagieren. Angesichts des festen Serververtrags ist das praktisch irrelevant und als fail-fast-Verhalten für Programmierfehler vertretbar — bei der Umsetzung kann optional das projektübliche Filtermuster (`catch (Exception ex) when (ex is not ApiAuthenticationRequiredException)`) erwogen werden; eine Planänderung ist nicht erforderlich.
- Der Auth-Rethrow aus dem Ribbon-Callback stützt sich im interaktiven Circuit auf das vor dem Wurf ausgelöste `AuthenticationRequired`-Event; dies entspricht exakt dem dokumentierten Bestandsmuster (`McpAccessCardViewModel`) und der Middleware im Prerender. Konsistent, keine Abweichung.
- `EnumCoverageTests` benötigen keine Anpassung (kein neues Enum-Mitglied) — korrekt im Plan benannt.
- Aufgabenliste und Plan sind synchron: Aufgabe 79 trägt die konkretisierte Ausnahmebehandlung inklusive Auth-Rethrow, Aufgabe 84 den verbleibenden `null`-Fall, Aufgaben 92–94 die drei neuen Tests; die Umsetzungsreihenfolge (resx → ViewModel → Tests mit Rot-Nachweis der Regressionstests → E2E → Verifikation) enthält die Behandlung geworfener Validierungsausnahmen nun explizit.

## Hinweise

- Die fachliche Interaktionsentscheidung bleibt widerspruchsfrei: aktive Daueraktion, klickzeitbasierte serverseitige Validierung, kein Dialog bei negativer Validierung, keine tooltip-only-Dauerblockade, spezifische/generische lokalisierte Rückmeldungen, unveränderte Serververträge.
- Die Serverseite liefert pro negativem Ergebnis genau einen `ErrorKinds`-Eintrag (verifiziert an `PostingReversalService.CanReverseAsync`, Zeilen 307 ff.: jeder `Invalid(...)`-Aufruf mit genau einem Kind) — die Plan-Annahme „erster Eintrag" ist damit zutreffend und der Fallback für leere/unbekannte Listen zusätzlich abgesichert.
- Keine offenen Punkte; die Umsetzung kann mit Aufgabe 75 beginnen.

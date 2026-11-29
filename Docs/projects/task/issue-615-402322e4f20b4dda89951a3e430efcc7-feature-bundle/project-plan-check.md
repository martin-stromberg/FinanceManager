# Projektplan-Prüfung

## Ergebnis

**Status:** Projektplan vollständig

Die im Vorbericht (`project-plan-check.1.md`) gemeldete Lücke „Dokumentationspflicht" ist geschlossen: `Docs/RELEASE_NOTES.md`, `CHANGELOG.md` („Unreleased") und der `Docs/help/*`-Abgleich sind jetzt auf vier Ebenen verankert — in den Auftrags-Deliverables (Übersicht), in Vorgehensentscheidung 11 („Dokumentationspflicht als fester Lieferumfang"), in den „Betroffene Bereiche" aller drei Schritte sowie je Schritt als eigenes Umfangs-Bullet **und** als prüfbares Akzeptanzkriterium. Die Repo-Konvention ist korrekt wiedergegeben (Release-Notes-Eintrag mit Issue-Bezügen, manueller CHANGELOG ohne Plugin — verifiziert: `Docs/RELEASE_NOTES.md` enthält zahlreiche `issue #N`-Bezüge, `CHANGELOG.md` hat eine „Unreleased"-Sektion). Die Behauptung, die Hilfedoku beschreibe das Ansicht-Ribbon bereits generisch, stimmt (`Docs/help/benutzeroberflaeche/beschreibung.md:17,48`). Alle übrigen Befunde des Vorberichts bleiben gültig; die fachliche Abdeckung, die Ist-Stand-Behauptungen und die verbindlichen Bundle-Entscheidungen wurden erneut gegengeprüft — keine neuen Lücken oder Widersprüche gefunden.

## Abgleich Anforderung ↔ Entwicklungsschritte

| Anforderung | Schritt | Abgedeckt? | Anmerkung |
|---|---|---|---|
| Auftrags-Deliverables (Push, EIN PR gegen `staging`, Closing-Tags `Closes #594`/`#595`/`#596`/`#598`/`#625`/`#628`, Status-Kommentar je Issue, Screenshots, fail-fast Check-Überwachung, Dokumentationsartefakte) | Abschlussphase | ja | Vollständig in den Auftrags-Deliverables der Übersicht verankert; Dokumentationspflicht neu aufgenommen. |
| #594 Ansicht-Gruppe auf `/list/savings-plans/categories` (Sort 30, `Reload` Large/`#refresh`/`MobileShortcut`, `ClearSearch` Small/`#clear`, `Disabled` an `Search`; Navigation Sort 0 + Verwalten Sort 10 bleiben) | 1 | ja | Fachlicher Umfang deckt Gruppe, Aktionen, IDs, Icons, Sizes, Disabled-Bindung und Bestandsschutz ab. |
| #595 Ansicht-Gruppe hinter „Verwalten" auf `/list/users`, kompatibel mit clientseitiger Filterung | 1 | ja | Client-Filter in `LoadAsync` explizit adressiert; Test-Fallstrick `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` (Gegenassertion Z. 272/277 verifiziert) benannt. |
| #596 `ClearSearch` in **bestehender** Ansicht-Gruppe auf `/list/mcp-accesses`, keine parallele Gruppe | 1 | ja | Einreihung in den vorhandenen View-Tab (Sort 30, enthält `Reload`) gefordert; Auslösung via `RaiseUiActionRequested("ClearSearch")` konsistent zum generischen Pfad. |
| #598 `Reload` + `ClearSearch` in bestehenden Ansicht-Gruppen von `/list/savings-plans` und `/list/securities`; `ToggleActive`/„Berichte"-Gruppe (Sort 70) bleiben | 1 | ja | Beide View-Tabs korrekt als „enthält heute nur `ToggleActive`" beschrieben; Suchbegriff-Erhalt bei Reload explizit als Akzeptanzkriterium. |
| #625 Bildwahl markiert Pending-Changes (Speichern wird aktiv) | 2 | ja | Bildwahl über den Pending-Mechanismus (`ValidateFieldValue`-Analog; `ApplyPendingValues` kennt `SymbolId` bereits) → `HasPendingChanges`/`Save`/`Reset` aktiv. |
| #625 Upload + `SetSymbol` beim Speichern über `AttachmentEntityKind.SecurityCategory`/`AttachmentRole.Symbol`; `SymbolAttachmentId` persistiert | 2 | ja | Zwei zulässige Varianten (Puffer-bis-Save / Upload-bei-Auswahl-ohne-Zuordnung) benannt, Festlegung im Schritt — beide erfüllen das Ziel. |
| #625 Neuanlage-Fall, Abbruch/Reset, Fehlersichtbarkeit | 2 | ja | `Guid.Empty`-Parent explizit behandelt (Zuordnung erst nach Create mit `created.Id`); Reset ohne Persistierung; stilles `catch` wird zu sichtbarer Fehlermeldung. |
| #628 Integration ins Anwendungslayout inkl. Programm-Menüleiste + Rücknavigation | 3 | ja | Layout-Umstieg auf `MainLayout`; `Nav_Help`-Mapping und `_useFullWidth`-Ergänzung (`"help"`) benannt. |
| #628 Erhalt der Hilfefunktionen (Suche `help-search.js`, Themenliste, Detail/Breadcrumb/Artikel-Navigation, Skip-Link, Styles) | 3 | ja | Vollständig aufgezählt inkl. relativer Fetch-/Link-Pfade und `RazorRootAbsolutePathTests`-Gegenprüfung. |
| #628 öffentlicher Zugriff / Gast-Fall | 3 | ja | `IsPublicPath`-Öffentlichkeit darf nicht verloren gehen; Guest-Chrome-Problem benannt, Festlegung + Dokumentation im Issue-Kommentar gefordert. |
| #628 SSR-/Interaktivitäts-Entscheidung (`_isHelpSurface`, `blazor.web.js`, `LoginStatus`-Island, `@rendermode`-Regel) | 3 | ja | Beide Varianten (statisches SSR vs. `InteractiveServer`) mit fachlichem Maßstab benannt. |
| Querschnitt Dependabot #622/#623/#624 | Übersicht Pkt. 7 | ja | Merge-Commits `9f91cf34`/`aeefe2fb`/`36e6989a` im Branch verifiziert — korrekt kein eigener Schritt. |
| Nicht-Ziele: `ListPage.razor` unverändert | Pkt. 3 + Schritt 1 (Einheitlichkeit + Akzeptanz) | ja | Als Entscheidung und Akzeptanzkriterium doppelt abgesichert. |
| Nicht-Ziele: keine Re-Implementierung #593/#597/#599/#601/#614/#590, kein Umbau `ClearFilter` in `ContactListViewModel`, keine Titeländerungen | Pkt. 2 + 8 | ja | Explizit als „bereits erledigt"/„unangetastet" verankert; kein Schritt berührt Titel oder fremde Übersichten. |
| Verbindliche Entscheidungen: IDs `Reload`/`ClearSearch`, kein `ClearFilter` neu, gemeinsame resx-Schlüssel, `Disabled`-Bindung, `MobileShortcut` primäre Aktion, VM-Tests | Pkt. 1, 2, 9 + Schritt 1 | ja | resx-Bestand `Ribbon_Group_View`/`Ribbon_Reload`/`Ribbon_ClearSearch` in `Pages.{de,en}.resx` verifiziert; Einheitlichkeit als bindende Bundle-Entscheidung im Schrittumfang wiederholt. |
| Dokumentationspflicht `Docs/RELEASE_NOTES.md` / `CHANGELOG.md` / `Docs/help`-Abgleich | Deliverables, Pkt. 11, Schritte 1–3 (Umfang + Akzeptanz + Bereiche) | ja | Vorberichts-Lücke geschlossen: Eintragspflicht je Schritt mit konkreten Issue-Bezügen; `Docs/help`-Prüfung in Schritt 1 und Update-Pflicht in Schritt 3 benannt; für den Bugfix (Schritt 2) begründete Nur-bei-Bedarf-Regel. |
| Testbedarf: ViewModel-Tests, E2E, Guards | Pkt. 9 + Schritte 1–3 | ja | Konkrete Vorlagen (`CardResetRibbonConsistencyTests`, `ContactsViewModelTests`, `McpAccessListNewActionTests`, `RibbonConfigTests`; `ListFilterPlaywrightTests`, `CardResetPlaywrightTests`, `HelpPagePlaywrightTests`) benannt und existieren alle im Repo; Guards `RazorRootAbsolutePathTests`/`EnumCoverageTests` zutreffend eingeordnet. |

## Abhängigkeitsprüfung

Azyklisch und konsistent: Schritt 1 deklariert „Keine"; Schritt 2 „Keine (unabhängiges Subsystem; zeitlich nach Schritt 1 geplant)"; Schritt 3 „Keine fachlichen; zeitlich nach Schritt 2 geplant". Es gibt keine Abhängigkeit auf spätere Schritte und keinen Zyklus; die Übersichtstabelle ist deckungsgleich mit den Schritt-Blöcken. Die fachliche Unabhängigkeit ist plausibel — die Schritte berühren disjunkte Bereiche (List-ViewModels / Karten-Save-Fluss / Layout-Shell). Jeder Schritt trägt fachlichen Umfang, prüfbare Akzeptanzkriterien, Abhängigkeiten und betroffene Bereiche und ist als eigenständige Lifecycle-Eingabe verständlich und testbar; die Risiko-basierte Reihenfolge (klein → Bugfix → größter Umbau) ist nachvollziehbar begründet.

## Fehlende oder unvollständige Punkte

Keine.

## Hinweise

- Der Plan verweist `UsersViewModelTests.GetRibbon_ShouldComposeGroups_ByState` mit „Z. 265–278"; die tatsächlichen Assertions stehen in Z. 272/277 — Bereichsangabe trifft den Test, keine inhaltliche Abweichung.
- Die im Vorbericht genannten, nicht blockierenden Punkte bleiben schrittintern klärbar: `MobileShortcut`-Entscheidung für die neue `ClearSearch`-Aktion in `McpAccessListViewModel` (#596) und die Transparenz, dass `/list/savings-plans/categories` `Search` serverseitig nicht filtert (Bestand).
- Das Nicht-Ziel „keine Änderung der Titel" ist im Plan nicht wörtlich wiederholt, aber implizit abgedeckt — kein Schritt berührt Seiten- oder Issue-Titel. Kein Blocker.
- Umsetzungsvarianten in Schritt 2 (Puffer- vs. Upload-bei-Auswahl) und Schritt 3 (statisches SSR vs. `InteractiveServer`, Gast-Chrome) sind bewusst offen gelassen und mit fachlichem Maßstab versehen — dokumentiert werden sie im Status-Kommentar je Issue, wie gefordert.

# Integrationsziel und Upstream-Abgleich

- Projekt-Basisbranch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a`
- Zielintegrationsbranch: `staging`
- Quelle: Projektanforderung in `issue.md` (fachliche Einzelissues sollen jeweils per PR gegen `staging` in das Pre-Release einfließen) sowie dokumentierter Repository-Staging-Workflow in `.github/workflows/staging-to-main-promotion.yml` und `CI-CD.md`.

## Upstream-Abgleiche

| Datum | Prüfung / Aktion | Ergebnis | Nachweis |
|-------|------------------|----------|----------|
| 2026-12-26 | Ausgangszustand vor erstem Entwicklungsschritt | Projekt-Basisbranch, `staging` und `origin/staging` stehen auf demselben Commit `e1dc59c596a4419472272feb6abf91e4a270330e`; kein Upstream-Nachzug erforderlich. | `git rev-list --left-right --count origin/staging...HEAD` → `0 0` |
| 2026-12-26 | Nach Merge von Schritt 1: `git fetch origin --prune`, Vergleich `HEAD...origin/staging` | `origin/staging` ist nicht fortgeschritten; Projekt-Basisbranch ist um 11 Commits voraus, Upstream-Differenz 0. Kein Merge erforderlich. | `git rev-list --left-right --count HEAD...origin/staging` → `11 0`; `origin/staging` weiterhin `e1dc59c5` |
| 2026-12-28 | Nach Merge von Schritt 2: `git fetch origin --prune`, Vergleich `HEAD...origin/staging` | `origin/staging` ist nicht fortgeschritten; Projekt-Basisbranch ist um 17 Commits voraus, Upstream-Differenz 0. Kein Merge erforderlich. | `git rev-list --left-right --count HEAD...origin/staging` → `17 0`; `origin/staging` weiterhin `e1dc59c5` |
| 2026-12-30 | Nach Merge von Schritt 3: `git fetch origin --prune`, Vergleich `HEAD...origin/staging` | `origin/staging` war durch Dependabot-PRs #748/#749 fortgeschritten (`ad3a1056`); die Softwareschmiede-Orchestrierung hatte staging bereits in den Projekt-Basisbranch gemergt (`779afe5b`). Nachzug in den lokalen Stand (Merge ohne Konflikte, nur csproj-Versionshebungen), Integrationsbuild 0 Fehler. Anschließend Push aller Schritt-3-Commits; drei Pre-Push-Gate-Befunde behoben (Stub-Check-Umstellungen, EmbeddedPanelHost-Registrierung, Whitespace-Formatierung) sowie Hook-Bugfix der Testprojekt-Erkennung im Enum-Coverage-Check. | `git rev-list --left-right --count HEAD...origin/staging` vor Nachzug → `99 5`; Push `779afe5b..85034378` |

## Gemeinsamer Draft-PR

- PR: [#756](https://github.com/martin-stromberg/FinanceManager/pull/756)
- Head: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a`
- Zielbranch: `staging`
- Zweck: ein gemeinsamer, ausdrücklich als Draft geführter PR zur frühen CI-, Coverage- und Integrationsprüfung des Meta-Projekts. Der PR wird nach jedem erfolgreich integrierten Entwicklungsschritt erneut aktualisiert; es werden keine Einzel-PRs pro Entwicklungsschritt erzeugt. Er ist nicht als Ready zu markieren und nicht zu mergen, solange diese Projektregel gilt. Der Body verlinkt Einzelissues nur referenzierend und enthält keine Closing-Keywords.
- Erstellt: 2026-12-28, verifiziert als offener Draft mit Ziel `staging`.

## Draft-PR-Prüfläufe

| Datum | Lauf | Ergebnis | Befund und nächste Aktion |
|-------|------|----------|---------------------------|
| 2026-12-28 | `52378719328` für PR #756 auf `627c30ba` | erfolgreich | Alle PR-Checks erfolgreich; Coverage-Gate 88,9 % gegen 70 %. Damit ist die registrierte Schritt-2-Coverage-Verifikation erfüllt. Der best-effort-E2E-Schritt enthielt einen nicht projektverursachten sprachabhängigen Einzelfehler (340/341); kein neuer Fehler in den blockierenden Checks. Keine weitere Aktion vor Schritt 3 erforderlich. |


## 2026-12-31 – Upstream-Abgleich vor Schritt 4

`git fetch origin staging`: origin/staging ist gegenüber dem Projekt-Basisbranch nicht fortgeschritten (`git rev-list --count HEAD..origin/staging` = 0). Kein Merge erforderlich. CI-Stand des Basisbranches: PR-CI-Lauf 52854756663 vollständig grün (build & test 51m31s pass, static checks pass).


## 2026-12-31 – Merge Schritt 4

Schritt 4 nach finaler Abnahme „Anforderung vollständig erfüllt" (dritte Runde, zwei vorangegangene Korrekturrunden: Rechte-Leck T40, Zukunftsstorno-Horizont, Warnhinweis betragsanomaler Paare, Zeitzonen-Tests, Valuta-Sentinel-Fallback) mit `--no-ff` gemergt. Integrationsbuild auf dem Basisbranch: 0 Fehler. Vollregression des Schrittstands vor Merge: 4317/4317 Unit, 307/307 Integration. Schritt-Branch gelöscht. Verifikation: abgeschlossen (alle Akzeptanzkriterien lokal verifizierbar und belegt, keine externen Verifikationen offen).


## 2026-12-31 – Merge Schritt 5

Schritt 5 nach Abnahme „Anforderung erfüllt – externe Verifikation ausstehend" mit `--no-ff` gemergt. Integrationsbuild auf dem Basisbranch: 0 Fehler. Vollregression des Schrittstands: 4312/4312 Unit, 308/308 Integration (beide in der Abnahme selbst erneut ausgeführt). Schritt-Branch gelöscht. Verifikation: ausstehend — die externen Referenzbestände (STOXX/MSCI EM/Xtrackers, Gegenprobe ohne Storno) sind bereits in pending-verification.md registriert und Verifikationsschritt 7 zugeordnet. **Projektleiter-Entscheidung:** Fortsetzung des Projekts trotz ausstehender Verifikation, weil die externe Verifikation per Projektplan ausdrücklich dem Verifikationsschritt 7 vorbehalten ist und alle lokal prüfbaren Kriterien erfüllt sind; sie erscheint nicht als vollständige Verifikation.


## 2026-12-31 – Merge Schritt 6

Schritt 6 nach Abnahme „Anforderung erfüllt – externe Verifikation ausstehend" mit `--no-ff` gemergt (ohne vorherige Korrekturrunde — einziger Schritt bisher ohne Abweichungsbefund). Integrationsbuild auf dem Basisbranch: 0 Fehler. Vollregression in der Abnahme selbst ausgeführt: 4339/4339 Unit, 308/308 Integration. Schritt-Branch gelöscht. Verifikation: ausstehend — EUR-Referenzrechnung produktiv in pending-verification.md registriert, Verifikationsschritt 7 zugeordnet. **Projektleiter-Entscheidung:** Fortsetzung trotz ausstehender Verifikation, da das Kriterium per Projektplan ausdrücklich Schritt 7 vorbehalten ist.

Zusätzlich am selben Tag: CI-Testinfrastruktur-Härtung `3facc3bb` (UserMaintenanceGate-Tests gegen Thread-Scheduling-Race, dritte Instanz dieser Fehlerklasse — Prozesslehre: neue Konkurrenztests verwenden Bedingungs-Polling statt Timing-Annahmen).


## 2026-12-31 – Integration des Phase-1-Gesamtstands nach staging (PR #756)

Im Rahmen der Schritt-7-Verifikation hat der Anwender (martin-stromberg) den gemeinsamen Projekt-PR #756 um 21:32 UTC **per Admin-Merge** nach `staging` gemergt (Merge-Commit `ad6319565359cf7adc6ea656e978acda1eb905f4`). Der Merge erfolgte auf ausdrückliche Anweisung des Anwenders zur Auflösung des Merge-Blockers C3 — die ursprüngliche Projektregel „Draft, nicht mergen" wurde durch den Anwender für diesen Phase-1-Abschluss aufgehoben. Alle PR-Checks waren zuvor erfolgreich (build & test 58m55s, static checks, Coverage-Gate).

Der Pre-Release-Workflow (Run 53041687385) generierte um 22:38 UTC erfolgreich **Pre-Release v1.40.0-rc.15**; der Tag zeigt exakt auf den Merge-Commit (targetCommitish deckungsgleich). Assets: linux-x64/win-x64 zip + update.json — die produktive Auto-Update-Kette (includePrereleases=true, Installationsfenster 03:00 Serverlokalzeit) wird den Stand übernehmen. Die Schritt-7-Verifikation wurde auf dem originalen win-x64-Release-Artefakt wiederholt und bestätigte die Dress-Rehearsal-Ergebnisse numerisch identisch. Details: Schritt-7-Verzeichnis, integration-evidence.md.

**Konsequenz für das Projekt:** staging enthält nun den integrierten Stand der Schritte 2, 3, 5, 6 und 4 (Phase 1 + Abstimmungsaggregation). Für die verbleibenden Schritte 8–12 ist ein neuer gemeinsamer Draft-PR zu eröffnen, sobald der nächste Schritt-Branch push-reif ist — die Projektregel (ein gemeinsamer Draft-PR) gilt fort.

## 2026-12-31 – Befund: Closing-Keywords unvollständig (Anwender-Nachfrage)

Prüfung auf Anwenderanfrage: Auf dem Projekt-Basisbranch tragen nur die Commits zu #734, #739 und #741 Closing-Keywords (`Closes #N`). **#735 (Schritte 2/3) und #740 (vorprojektlich erledigt, PR #744) haben kein Closing-Keyword** — #740s Commits tragen nur Referenzen `(#740)`/`(Issue #740)`, die nichts schließen. Da GitHub Keywords nur bei Erreichen des Default-Branches (main, d. h. erst bei der Promotion) auswertet, sind aktuell alle Issues noch offen — das ist im Staging-Workflow erwartbar, aber für #735/#740 würde auch die Promotion nichts schließen.

**Festgelegte Abhilfe:**
1. Der Merge-Commit des Schritt-7-Branches auf den Basisbranch (oder ein späterer Merge auf diesem Pfad) trägt `Closes #735` und `Closes #740` in seiner Message — Merge-Commit-Messages werden von GitHub ebenfalls ausgewertet, sobald sie main erreichen. Voraussetzung für #740: die Blocker-Harmonisierung aus Schritt 7 ist abgeschlossen (dann ist der fachliche Abschluss ehrlich).
2. **Projektende-Checkliste:** Der letzte Projektschritt bzw. die Projektabnahme muss explizit verifizieren, dass jedes im Projektscope bearbeitete Issue entweder ein Closing-Keyword auf dem Weg nach main trägt oder nach der Promotion manuell mit Release-Verweis geschlossen wurde. Dieser Punkt wird in steps.md bei der finalen Abnahme vermerkt. Für #737/#742 gilt: Keywords bei der Implementierung in ihren Schritten mitführen (Prozesslehre für die Lifecycle-Aufträge).


## 2027-01-01 – Produktive Installation des Phase-1-Pre-Releases

Die produktive Auto-Update-Kette hat `v1.40.0-rc.15` im konfigurierten Fenster installiert. Maschineller MCP-Nachweis des Schritt-7-Verifikationslaufs: letzter rc.14-Adminstatus **02:00:18 UTC**, erster rc.15-Adminstatus **02:01:20 UTC** mit `commitSha ad6319565359cf7adc6ea656e978acda1eb905f4`, `runtimeIdentifier linux-x64`, `status NoUpdate`, `lastError null`. Die extern beobachtbare Umstellungsdauer ist damit kleiner als 62 Sekunden; der exakte interne Installationsbeginn ist über MCP nicht sichtbar. Die Installation entspricht dem konfigurierten 03:00-Fenster bei serverlokaler UTC+1-Zeit.

Damit ist der Phase-1-Integrationsstand der Schritte 2, 3, 5, 6 und 4 nicht nur in `staging` und im Release-Artefakt, sondern auch produktiv auf dem Zielsystem wirksam. Die produktive fachliche Verifikation und die verbleibenden Befunde sind im Schritt-7-Verzeichnis dokumentiert (`test-results.md`, `verification-prerelease.md`, `verification-reconciliation.md`).


## 2027-01-01 – Merge Schritt 7

Schritt 7 nach unabhängiger Abnahme „erfüllt – externe Verifikation ausstehend" mit `--no-ff` gemergt. Der Abnahmebericht liegt als acceptance-schritt-7.md vor; die Abweichungsliste der Abnahme wurde vor dem Merge teilweise aufgenommen (Superseded-Markierung des Referenzwerts 21.421,80 in requirement.md, project-plan.md und Issue #745 inkl. erklärendem Kommentar). Verifikation „ausstehend": ausstehende Anwenderentscheidungen Orion-Datenbestand, C7 FX-Lazy-Fill, Gebührenkennzahl, Xtrackers-Interpretation sowie Watchdog-Dauerbetrieb/EF-Migrationssperren-Beobachtung/produktive Protokoll-Direktsichtung — alle in pending-verification.md weitergeführt. Der Merge-Commit trägt gemäß Closing-Keyword-Abhilfe `Closes #735` und `Closes #740` (wirksam bei Main-Promotion). Branch gelöscht. Diff ist dokumentationsrein (kein Produktcode), Integrationsbuild dennoch ausgeführt.

## Prozesslehre 2027-01-01: Statusartefakte bei jedem Übergang mitführen

`status.html`, `steps.md` und `step-progress.md` dürfen nicht auseinanderlaufen: Bei jedem Schrittübergang (Start, Abnahme, Korrekturrunde, Merge, Scope-Änderung) sind alle drei Artefakte im selben Vorgang zu aktualisieren. Der Anwender nutzt status.html als primäre Schau — ein veralteter Stand untergräbt die Steuerungsfähigkeit. Ergänzend gilt: Branch-Namen für neue Schritte sind aus steps.md zu übernehmen oder Abweichungen dort sofort nachzuziehen.

## Registrierter Folgepunkt 2027-01-01: Wire-Serialisierung klassifizierter MCP-Fehler

Die Schritt-9-Abnahme fand eine systemweit vorbestehende Präzisierungslücke (niedrig, nicht schritt-9-verursacht): Bei `isError`-Werkzeugfehlern serialisiert `McpEndpointExtensions` nur die Meldung auf die Wire, nicht den stabilen `Err_*`-Code; `api.md` (Zeile ~195) behauptet jedoch, Code und Meldung stünden dort. Die Tests assertieren das maximal Mögliche. Folgepunkt für einen späteren Katalogschritt: entweder Doku präzisieren oder Protokoll erweitern (den stabilen Code maschinenlesbar ausliefern) — Produktentscheidung, kein Defekt dieses Projekts.

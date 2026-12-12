# Plan-Gegenprüfung – npm- und GitHub-Actions-Ökosysteme ins Security-Gate einbeziehen (Issue #662)

Geprüft: `requirement.md`, `inventory.md`, Inventurdetaildateien und `plan.md` in diesem Feature-Verzeichnis gegen den aktuellen Repository-Ist-Stand auf Branch `task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action`. Zusätzlich wurden npm-Audit-JSON-Struktur, npm-Registry-Metadaten, GitHub-Action-Tag-Auflösung, `release.config.js`, Projektverweise und die PR-#648-Evidenz stichprobenartig erneut verifiziert.

## Ergebnis

**Status:** Plan vollständig

Die verbindlichen Inhaberentscheidungen und alle sechs offenen Fragen der `requirement.md` sind entschieden. Die zentralen technischen Annahmen sind plausibel und größtenteils empirisch belegt. Es gibt keine blockierenden Lücken oder Widersprüche. Die während dieser Prüfung gefundenen redaktionellen bzw. präzisierenden Punkte wurden bereits in `plan.md` eingearbeitet (siehe Abschnitt „Bereits eingearbeitete Präzisierungen").

## Abgleich der verbindlichen Anforderungen

| Anforderung / Inhaberentscheidung | Umsetzung im Plan | Test- bzw. Abnahmenachweis | Status |
|-----------------------------------|-------------------|----------------------------|--------|
| npm-Gate nur im Wochenscan, nicht in PR-/Staging-CI | Composite Input `scan-npm` mit Default `'false'`; nur `security-scan.yml` aktiviert ihn (`plan.md:37`, Scope-Ausschluss `plan.md:25`) | Guard-Test `npm gate is weekly-only` (`plan.md:358`); realer PR-Check ohne npm-Artefakt im `static-checks`-Job (`plan.md:392`) | Abgedeckt |
| Schwellwert `high` | `npm audit --audit-level=high --json`; Exit 1 nur bei verbleibendem high/critical oder Konfigurationsfehler (`plan.md:60-62`) | Unit-Tests für high/critical, moderate-only und Fehlerfälle (`plan.md:348-354`) | Abgedeckt |
| Scan-Logs auch bei Fehlschlag als Artefakt | Fehlerpfad schreibt `npm-audit-scan.log`; Upload läuft mit `if: always()` und `retention-days: 14` (`plan.md:59`, `plan.md:63`) | Realer grüner Workflow bis zu beiden Artefakten (`plan.md:387`); Fehlerlogik zusätzlich per Unit-/Fixture-Tests (`plan.md:388-391`) | Abgedeckt |
| Dokumentierter Ausnahmemechanismus für nicht fixbare Advisories | Repo-eigenes Node-Skript, exakte `(package, GHSA)`-Paare, keine Wildcards, rekursive Neubewertung der Abhängigkeitskette (`plan.md:38`, `plan.md:305`) | Unit-Tests zu exakter/ falscher Ausnahme, Propagation, moderate-only und Zyklen (`plan.md:349-352`) | Abgedeckt |
| Befristung der Ausnahmen | Pflichtfelder `createdAt`/`expiresAt`, Zukunft und maximal 90 Tage; Erneuerung setzt `createdAt` neu (`plan.md:39`, verbindliches Schema `plan.md:180-198`) | Negative Schema-/Datums-Tests (`plan.md:347`) | Abgedeckt |
| Playwright-Bezug aus `package.json`/Lock-Datei | `playwright` exakt `1.65.1` als Root-devDependency; kein `@playwright/test`; direkter Aufruf `node node_modules/playwright/cli.js install --with-deps` (`plan.md:43-44`, `plan.md:81-86`) | Guard-Test gegen `npx playwright@` (`plan.md:357`); reale PR-/Staging-CI als Browserinstallationsnachweis (`plan.md:375`, `plan.md:392`) | Abgedeckt |
| SHA-Pinning aller externen GitHub Actions | Vollständiger 40-stelliger Commit-SHA plus exakter `# vX.Y.Z`-Kommentar; Auflösung unmittelbar vor Umsetzung mit Dereferencing annotierter Tags (`plan.md:45`, `plan.md:92-97`); vollständige Querschnittsliste (`plan.md:235-287`) | Textual Guard über alle `.github/workflows/*.yml` und `.github/actions/*/action.yml` (`plan.md:355-356`); Diff-/Grep-Prüfung (`plan.md:393`) | Abgedeckt |
| Lokale Composite Actions nicht pinnen | Lokale `uses: ./.github/actions/...` bleiben unverändert und explizit erlaubt (`plan.md:45`, `plan.md:95`) | Guard-Test `local uses remain allowed` (`plan.md:356`) | Abgedeckt |
| Keine GHSA-Prüfung der Action-Repositories selbst | Expliziter Scope-Ausschluss (`plan.md:27`) | Nicht zutreffend; Ausschluss | Abgedeckt |
| Kein Dependabot-Verhalten ändern | Keine Konfigurationsänderung; exakte Tag-Kommentare sind das Dependabot-kompatible Pinning-Muster (`plan.md:28`, `plan.md:97`) | Diff-Review; langfristiger vorhandener Dependabot-Wochenmechanismus (`plan.md:393`) | Abgedeckt |
| NuGet-Befunde behalten bestehendes Verhalten | Scanner-/Fail-Logik bleibt unverändert; lediglich patchbare Baseline wird bereinigt, damit der Endzustand validierbar ist (`plan.md:30`, `plan.md:70-75`) | Restore/Build/.NET-Tests und erneuter `dotnet list package --vulnerable --include-transitive` (`plan.md:295-297`, `plan.md:333`) | Abgedeckt |
| PR-#648-Evidenz verwenden | Neues Betreiberdokument `Docs/maintenance/security-scan-gate.md`; keine Vollkopie des ungemergten Reviews, sondern präzise Branch-/Commit-/Blob-Evidenz mit inhaltlichem Bezug auf Befund E-1 und Empfehlung M-9 (`plan.md:46`, `plan.md:327-329`) | Dokumentationsaufgabe und Review des finalen Dokuments | Abgedeckt |
| Geschlossenes Issue nicht technisch wiedereröffnen | Organisatorischer Ausschluss (`plan.md:31`) | Nicht zutreffend | Abgedeckt |
| Keine UI-/Anwendungstests, Workflow als Systemnachweis | Keine Browser-/UI-E2E-Tests; reale GitHub-Actions-Abnahme per `workflow_dispatch` plus PR-/Staging-CI (`plan.md:368-381`) | Pflichtszenarien in den Akzeptanzszenarien (`plan.md:387`, `plan.md:392`) | Abgedeckt |

## Auflösung der offenen Fragen aus `requirement.md`

| Offene Frage | Entscheidung im Plan | Bewertung |
|--------------|----------------------|-----------|
| 1. Platzierung der npm-Scanlogik | Optionaler Input in der vorhandenen Composite Action (`plan.md:37`) | Sinnvoll: vermeidet Scan-Duplikate und erhält zugleich die Weekly-only-Grenze. |
| 2. Ausnahmemechanismus im Detail | Maschinenlesbare JSON-Datei plus eigenes Auswertungsskript und exakte GHSA-Filterung (`plan.md:38`, `plan.md:180-203`) | CI-wirksam, befristet und nachvollziehbar. |
| 3. Playwright-Paket und Version | `playwright` `1.65.1`, abgestimmt auf NuGet `Microsoft.Playwright` `1.65.1`; kein `@playwright/test` (`plan.md:43`) | Fachlich korrekt für das .NET/xUnit-Setup; npm-Registry bestätigt Version, Apache-2.0-Lizenz und `bin.playwright = cli.js`. |
| 4. Lokale Composite Actions pinnen? | Nein; nur externe Actions (`plan.md:45`, `plan.md:95`) | Korrekt, da lokale Actions aus demselben Commit/Checkout stammen. |
| 5. Issue-Status | Keine technische Implementierungsaufgabe (`plan.md:31`) | Zulässiger organisatorischer Ausschluss. |
| 6. Dokumentationsziel und PR-#648-Bezug | `Docs/maintenance/security-scan-gate.md`; PR #648 nicht kopieren, sondern immutable Git-Evidenz mit Branch/Commit/Blob zitieren (`plan.md:46`) | Nachvollziehbare, scope-begrenzte Interpretation von „als Referenz heranziehen"; die konkret relevanten Inhalte E-1/M-9 werden inhaltlich benannt. |

## Verifizierte kritische Annahmen

- **npm-Audit-JSON-Struktur:** Eine erneute Live-Prüfung des aktuellen Reports zeigt für `tar` 23 Objekt-Advisories, davon 22 high und 1 moderate. Das `npm`-Finding enthält `tar` als String-`via`-Abhängigkeit. Die geplante rekursive Auswertung ist daher nicht nur theoretisch, sondern für die reale npm-Reportstruktur geeignet. Die Berichtsdaten sind zeitabhängig; der Plan verlangt deshalb zutreffend eine erneute Erzeugung der finalen GHSA-Liste bei Implementierung (`plan.md:42`).
- **Reale Root-Ursache:** `cross-spawn`, `handlebars` und `undici` sind zum Prüfzeitpunkt nicht-brechend fixbar; die verbleibende high-Kette läuft über `semantic-release` → `@semantic-release/npm` → `npm` → `tar`. Der von npm angebotene Pfad auf `semantic-release@21.1.2` ist als Major-/Breaking-Downgrade korrekt ausgeschlossen.
- **Inaktiver npm-Packaging-Pfad:** `release.config.js:13-53` definiert die Release-Pluginliste explizit mit commit-analyzer, lokalem Verifier, release-notes-generator und github; `@semantic-release/npm` ist dort nicht aktiv. Die transitive Abhängigkeit bleibt scanbar, aber der tar-basierte Packaging-Pfad wird im konfigurierten Release-Lauf nicht ausgeführt. Diese Begründung ist stichhaltig, muss aber im Ausnahme-Eintrag knapp und nicht als absolute Risiko-Negation formuliert werden.
- **Node-Engine:** Root-`package.json:4-6` verlangt Node `>=26.13`; das geplante Node-26-Setup im Wochenscan ist daher notwendig und keine Willkür (`plan.md:54`).
- **NuGet-Scanlage:** Das Inventur-Log zeigt die fünf benannten GHSAs an genau den im Plan adressierten Paketen. `Microsoft.AspNetCore.Identity` `2.3.14` wird dort nicht als verwundbar gemeldet; seine Nicht-Aktualisierung ist daher kein Planungsfehler. `Microsoft.AspNetCore.Mvc.Core` `2.3.14` ist dagegen direkt in `FinanceManager.Tests.csproj:38` referenziert und wird über Projektverweise auch in Integration/E2E sichtbar — der geplante Patch auf `2.3.15` am direkten Referenzort ist der richtige Hebel.
- **Transitive NuGet-Pins:** `FinanceManager.Tests.Integration` referenziert `FinanceManager.Tests` (`FinanceManager.Tests.Integration.csproj:28`), und `FinanceManager.Tests.E2E` referenziert `FinanceManager.Tests.Integration` (`FinanceManager.Tests.E2E.csproj:34`). Dadurch ist plausibel, dass gezielte Pins in `FinanceManager.Tests` auch die verwundbaren transitiven Auflösungen der abhängigen Testprojekte anheben; die im Plan zitierte kontrollierte Probe deckt dies zusätzlich empirisch ab.
- **Action-Tag-Ziele:** Die zum Planungsstand genannten exakten Release-Tags `actions/checkout` `v7.0.1`, `actions/setup-dotnet` `v6.1.0`, `actions/setup-node` `v7.2.0` und `actions/upload-artifact` `v7.0.2` existieren und zeigen auf denselben Ziel-Commit wie ihr jeweiliger Major-Tag. Der Plan verlangt dennoch zutreffend eine erneute Auflösung bei Umsetzung (`plan.md:92`), weil Major-Tags mutabel sind.
- **Playwright-Paket:** npm meldet für `playwright@1.65.1` die Lizenz Apache-2.0 und den CLI-Bin-Eintrag `playwright -> cli.js`; der gewählte direkte `node node_modules/playwright/cli.js`-Aufruf ist damit technisch vorhanden.
- **PR-#648-Evidenz:** Der angegebene Blob ist lokal abrufbar. Befund E-1 beschreibt wörtlich die fehlende npm-/Actions-Abdeckung des Security-Gates; Empfehlung M-9 schlägt die Einbeziehung von npm/Actions in das Security-Gate vor. Die Planinterpretation ist korrekt.
- **Bestehende Composite Action:** `.github/actions/security-scan/action.yml:3-8` dokumentiert bereits die No-Duplication-Absicht; `:36-42` lädt das NuGet-Log mit `if: always()` und `retention-days: 14`. Die geplante Erweiterung ist daher konventionskonform.
- **Bestehender Wochenscan:** `.github/workflows/security-scan.yml:8-13` hat Schedule und `workflow_dispatch`; `:37-41` ruft die lokale Composite Action auf. Die Platzierungsannahmen stimmen.

## Testbedarf und E2E-/Systemabdeckung

| Benutzer-/Systemfluss | Geplanter Nachweis | Bewertung |
|-----------------------|--------------------|-----------|
| Manueller Wochenscan bis zu NuGet- und npm-Artefakten | Pflichtiger realer `workflow_dispatch` auf dem Taskbranch inklusive Run-URL, Schrittstatus und Artefaktprüfung (`plan.md:335-337`, `plan.md:387`) | Ausreichend als realer System-End-to-end-Nachweis der GitHub-Actions-Integration. |
| Nicht ausgenommener npm-high/critical-Befund macht das Gate rot | Unit-Test `high advisory without exception fails`; lesbarer Report und Exit 1 (`plan.md:348`, `plan.md:388`) | Ausreichend für die Geschäftslogik. Optional kann zusätzlich ein temporärer Negativlauf auf einem Wegwerf-Validation-Branch die Composite-/Upload-Verkabelung im roten Pfad zeigen; dies ist empfohlen, aber kein Blocker, weil `if: always()` und Exit-Verhalten klein und textual guard-/diff-prüfbar sind. |
| Exakte, befristete Ausnahme mit rekursiver Kettenpropagation | Unit-Tests `exact exception passes`, `wrong package/advisory does not pass`, `dependency-chain propagation`, `dependency-cycle remains conservative` (`plan.md:349-352`) | Vollständig für die fehleranfällige Kernlogik. |
| Ungültige/abgelaufene/fehlende Konfiguration | Negative Schema- und Output-Tests (`plan.md:347`, `plan.md:354`) sowie Voraussetzungsprüfung im Composite-Schritt (`plan.md:59`) | Abgedeckt. |
| Weekly-only-Grenze und kein npm-Gate in PR-/Staging-CI | Guard-Test (`plan.md:358`) plus realer PR-Check (`plan.md:392`) | Abgedeckt. |
| Lockfile-basierte Playwright-Installation | Guard-Test (`plan.md:357`) plus realer PR-/Staging-CI-Lauf (`plan.md:375`, `plan.md:392`) | Abgedeckt. |
| Projektweites SHA-Pinning | Guard-Tests für externe und lokale `uses:` (`plan.md:355-356`), Grep/Diff (`plan.md:393`) | Abgedeckt. |
| Anwendungs-UI | Keine Änderung; keine Browser-/UI-E2E-Tests und keine Screenshots (`plan.md:368-381`) | Zutreffend, da kein UI-Benutzerfluss entsteht. |

## Bereits eingearbeitete Präzisierungen

Die folgenden Punkte wurden während dieser Prüfung als Klarstellungen erkannt und sind bereits im aktuellen `plan.md` korrigiert; sie sind keine offenen Mängel mehr:

1. **Tag-Objekt vs. Commit:** Die SHA-Pinning-Beschreibung unterscheidet jetzt korrekt zwischen Tag-Objekt und dereferenziertem Ziel-Commit (`plan.md:45`, `plan.md:92`, `plan.md:293`). Das ist wichtig für den Fall annotierter Tags.
2. **Rekursive Auswertung präzisiert:** Objekt-`via`-Einträge sind eigene Advisories; String-`via`-Einträge sind Abhängigkeitsverweise. Ausnahmen wirken nur auf eigene Objekt-Advisories des exakt benannten Pakets; Zyklen werden konservativ behandelt (`plan.md:305`). Ein zusätzlicher Zyklus-Test ist vorgesehen (`plan.md:352`).
3. **Verbindliches Ausnahme-Schema:** Das JSON-Format ist jetzt als Beispiel mit Pflichtfeldern und Datumssemantik konkretisiert (`plan.md:180-198`).
4. **npm-Artefakt-Retention:** Der npm-Upload erhält analog zum NuGet-Log `retention-days: 14` (`plan.md:63`).
5. **Markdown-Tabellenform:** Eine Leerzeile innerhalb der Designentscheidungs-Tabelle wurde entfernt; Header-/Zellzählung von `plan.md` und der Tasks-Datei ist jetzt konsistent.

## Hinweise ohne Blockercharakter

1. **`test:release-version`-Erweiterung:** Die `requirement.md` sagt, die bestehenden Node-Tests blieben unberührt. Der Plan interpretiert das als „die bestehenden 26 Testfälle und ihre Dateien bleiben inhaltlich unverändert", erweitert aber den aggregierenden npm-Script um die neuen Infrastruktur-Tests (`plan.md:364`). Das ist vertretbar und zweckmäßig; bei der Implementierung darf kein bestehender Release-Test fachlich geändert werden.
2. **Advisory-Zeitabhängigkeit:** Die Zahl „22 high-`tar`-GHSAs" ist ein Planungsstand, keine Konstante. Der Implementierungslauf muss die Liste aus dem dann aktuellen Audit-JSON erzeugen; zusätzliche oder entfallene GHSAs sind kein Planverstoß, sondern erwartete Advisory-Dynamik (`plan.md:42`).
3. **NuGet-Baseline ist keine Modernisierung:** Der Plan bleibt bewusst bei patchbegrenzten 10.0.x-/2.3.x-Ständen und lehnt 11.x-/Major-Sprünge ab. Das ist angesichts des Infrastrukturscopes richtig, auch wenn das Architektur-Review langfristig weitere Dependency-Hygiene empfiehlt.
4. **Red-Gate-Fernnachweis:** Für maximale Beweisstärke kann vor dem finalen grünen Lauf ein temporärer Validation-Branch mit bewusst ungültiger/nicht passender Ausnahme per `workflow_dispatch` rot laufen gelassen werden. Der Plan verlangt das nicht zwingend; die Kombination aus Exit-Unit-Tests, `if: always()`-Konfiguration und finalem grünem Integrationstest ist als Abnahme ausreichend.
5. **Node 26 lokal:** Lokale Node-24-Warnungen sind bereits als Risiko dokumentiert. Verbindlich bleibt die CI-/Node-26-Ausführung (`plan.md:232`, `plan.md:333`).

## AGENT.md-Prüfung

- **Backup-/Datenbankregeln:** Nicht betroffen; keine persistierten Felder, keine Entitäten, keine EF-Migrationen.
- **Benutzerbezug:** Nicht betroffen; keine fachlichen Datensätze oder Abfragen.
- **Ribbon/UI/resx/`@rendermode`:** Nicht betroffen; keine Blazor- oder UI-Änderung.
- **Root-absolute interne Links/Assets:** Nicht betroffen; keine Razor-/Frontend-Änderung.
- **Enum-Coverage:** Nicht betroffen; keine Enum-Änderung.
- **Projektspezifische Testpflicht:** Durch Node-Unit-/Guard-Tests, .NET-Regressionstests und reale Workflow-Abnahme erfüllt; UI-E2E ist hier nicht aussagekräftig und zutreffend nicht vorgesehen.

## Gesamturteil

Der Plan ist umsetzungsreif. Er erfüllt den verbindlichen fachlichen Scope, entscheidet alle offenen Punkte, benennt konkrete Dateien und Reihenfolgen, sichert die riskante Audit-Filterlogik mit automatisierten Tests ab und enthält einen realen Systemnachweis über GitHub Actions. Die Implementierung kann nach dem Planungscommit beginnen.

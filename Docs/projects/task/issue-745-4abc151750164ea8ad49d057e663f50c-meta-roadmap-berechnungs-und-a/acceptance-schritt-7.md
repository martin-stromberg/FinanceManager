# Unabhängige Abnahme Schritt 7 — Phase-1-Pre-Release-Verifikation und erster Phasenabschluss

Prüfdatum: 2027-01-01  
Prüfer: unabhängiger Abnahme-Unteragent, read-only gegen das Repository  
Geprüfter Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-7-phase-1-verifikation`  
Maßstab: `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md`, Schritt 7, Zeilen 122-135, zuzüglich der dokumentierten Anwenderentscheidungen C4/C5/C6.

## Statusurteil

**erfüllt – externe Verifikation ausstehend**

Die technische Pre-Release-Verifikation ist überwiegend stark und nachvollziehbar belegt: Der Nachweis lief gegen das originale rc.15-Artefakt und zusätzlich produktiv nach dem Auto-Update; die vier Positionswerte sind exakt, die Cashflow-Zerlegung ist rechnerisch weitgehend konsistent, der Reconciliations-Erstlauf ist produktiv nachgewiesen, und der Branch enthält nachweisbar keine Berechnungs- oder Datenkorrektur.

Der Schritt ist jedoch **nicht vollständig** im strengen Sinn des Projektplans abgeschlossen, weil es tatsächliche Abweichungen beziehungsweise offene Produkt-/Datenbefunde gibt, für die keine ausdrückliche abschließende Anwenderakzeptanz dokumentiert ist. Zusätzlich ist der produktive Reconciliations-Protokollnachweis nur zusammengesetzt, nicht direkt am Zielsystem gesichtet. Diese Einschränkungen werden in den Artefakten überwiegend ehrlich ausgewiesen und sind nicht kaschiert.

## Bewertung der Verifikationskriterien aus Projektplan Schritt 7

| Kriterium | Bewertung | Begründung |
|---|---|---|
| Verifikation gegen den tatsächlich im Pre-Release verfügbaren Stand; PR-Integrationsnachweise gegen `staging` verknüpft | **vollständig erfüllt** | PR #756 wurde am 2026-12-31 21:32:17 UTC durch `martin-stromberg` nach `staging` gemergt; Merge-Commit `ad6319565359cf7adc6ea656e978acda1eb905f4`. Der Pre-Release-Workflow 53041687385 endete erfolgreich, `v1.40.0-rc.15` hat denselben `targetCommitish`; Assets linux-x64/win-x64 und `update.json` existieren. Die Verifikation wurde auf dem originalen win-x64-Artefakt wiederholt und produktiv nach dem Auto-Update auf rc.15 fortgeführt. Belege: `integration-evidence.md` Zeilen 31-34 und 52-57, `test-results.md` Zeilen 82-92. Live-Stichprobe mit `gh` bestätigte PR, Release, Workflow und Commit-Zuordnung. |
| Fachliche Entblockung von #734/#741 und formale #740-Blockerlage harmonisiert, ohne #740 erneut zu implementieren | **vollständig erfüllt** | `blocker-harmonisierung.md` erklärt die Asymmetrie zwischen fachlicher Erledigung und formalem GitHub-Zustand vollständig und ohne Blocker-Manipulation. Die Live-Stichprobe bestätigt, dass #734/#735/#740/#741 formal weiterhin offen sind; dies ist mit der Release-Prozess-Erklärung konsistent. |
| Maschinell reproduzierbarer Abgleich gegen `Depotanalyse_2026.xlsx` und `repliziere_bericht.py`; alle sechs Referenzwerte stimmen oder jede Abweichung ist fachlich erklärt | **erfüllt mit dokumentierter Einschränkung** | Die Positionswerte STOXX/MSCI EM/Xtrackers/S&P-500 und die Nettodividenden sind am Referenzdatenstand exakt. Der ursprüngliche Nettoeinzahlungswert 21.421,80 wurde durch Anwenderentscheidung C6 als fehlerhafter Referenzwert verworfen; die xlsx-kanonische Nettoinvestition 19.283,22 und die gebührenexklusive Systemkennzahl 19.221,80 sind mit exakt 61,42 Gebühren erklärt. Die Kursperformance ist nicht gleich der Referenz, aber vollständig in Orion-Datenbestand, FX-Lazy-Fill und FX-Zeitdrift zerlegt. Einschränkungen: Die Kursperformance ist produktiv nicht direkt per MCP abrufbar, und die tiefe Zerlegung hängt an unversionierten Scratchpad-/Temp-Artefakten; zudem sind die dokumentierten Cent-Beträge stellenweise gerundet und nicht wörtlich centgenau additive (Details unten). |
| Nur falls Abweichungen auftreten: jede Abweichung ausdrücklich vom Anwender akzeptiert | **nicht erfüllt / extern ausstehend** | C6 akzeptiert den kanonischen Referenzrahmen, aber nicht sämtliche verbleibenden fachlichen Konsequenzen. Orion 350/149, C7 FX-Lazy-Fill, die Gebühren-Kennzahldefinition und die Xtrackers-Fachinterpretation sind weiterhin offene Produkt-/Datenfragen. `pending-verification.md` Zeile 9 führt den Status zutreffend als „offen — Abweichungen fachlich zerlegt, Produkt-/Datenentscheidungen ausstehend“. Das ist ehrlich dokumentiert, erfüllt aber das Akzeptanzkriterium noch nicht. |
| Checkboxen in #745 entsprechend tatsächlichem Stand aktualisiert; Folgeissue zur FX-/Kurseffekt-Trennung angelegt oder bewusst zurückgestellt | **vollständig erfüllt** | Live-Stichprobe von Issue #745: #735 und #734 sind mit Verweisen auf PR #756, rc.15 und Schritt-7-Nachweis als erledigt markiert; #741 ist bewusst nicht erledigt, sondern als „INTEGRIERT, Klärung ausstehend“ markiert. Das ist konservativ und ehrlich. Folgeissue #762 existiert und ist thematisch korrekt sowie als nicht im Meta-Projekt zu implementieren beschrieben. |

## Bewertung der weiteren verbindlichen Schritt-7-Anforderungen

### Reconciliationsnachweis

**erfüllt mit dokumentierter Einschränkung, nicht vollständig im strengen Wortlaut**

Positiv und belastbar:

- Produktiver `AccountReconciliation`-Task `dd225295-e324-409d-9b23-68e82f9d46e1`: Completed, 1/1, keine Warnungen/Fehler.
- Zeitstempel reproduziert: Start 02:01:04.4303322Z bis Ende 02:01:16.2692917Z ergibt 11,838959 Sekunden; die dokumentierten 11,839 s sind korrekt. Enqueue bis Ende sind 12,910 s.
- Die Benachrichtigung wurde um 02:01:15.8746546Z erstellt und liegt damit 0,394637 s vor der finalen Task-Endmarkierung; die dokumentierten 0,395 s sind korrekt.
- Die unabhängige Kontensalden-Gegenprobe ist mit 11/11 exakt dokumentiert; die Scratchpad-Rohauswertung bestätigt die behaupteten Werte und die Zukunftsbuchungsformel des Girokontos.
- Die Artefakte behaupten nicht mehr als belegt: `verification-reconciliation.md` Zeilen 81-85 nennt die fehlende parallele Health-Sonde und die MCP-Beschränkung ausdrücklich.

Einschränkungen:

- Die persistenten Protokolleinträge alt/neu/Differenz wurden am produktiven Zielsystem **nicht direkt gesichtet**, weil der Endpunkt über MCP nicht erreichbar ist. Der Nachweis ist zusammengesetzt aus produktivem Taskstatus, persistenter Benachrichtigung, Saldenverifikation sowie direkter Protokollsichtung in Generalprobe/Original-Artefakt. Das ist transparent, aber streng genommen nicht die in der Schritt-3-Präzisierung verlangte Direktsichtung am Zielsystem.
- Watchdog-Dauerbetrieb/24h-Wiederholregel sind ausdrücklich offen.
- Das EF-Migrationssperren-Risiko aus der Schritt-3-Präzisierung wird in `pending-verification.md` als offen erwähnt, fehlt aber in den Feature-Nachweisen weitgehend; es ist weder als „beim Update nicht aufgetreten“ noch als weiterhin zu beobachten sauber im Schritt-7-Hauptprotokoll bewertet.

### Kein Eingriff in Berechnungslogik oder reale Depotdaten

**vollständig erfüllt**

Der Branch-Diff gegen `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a` enthält ausschließlich Markdown-Dokumentation:

- 16 geänderte/neue Dateien, alle unter `Docs/`
- `git diff <basis>...HEAD --stat`: 895 Einfügungen, 6 Löschungen, keine `.cs`-, `.razor`-, `.json`- oder sonstigen Produktivdateien

Die dokumentierten Eingriffe betreffen nur die Wegwerf-Verifikationsinstanz (FX-BaseUrl-Konfiguration, Bootstrap-Marker-Reset) und sind ausdrücklich als solche gekennzeichnet. Es gibt keinen Hinweis auf produktive Datenkorrekturen. `_scratchpad` ist nicht versioniert; `git check-ignore` bestätigt den Ausschluss, `git ls-files _scratchpad` ist leer.

### Abweichungs- und Entscheidungsdisziplin

**überwiegend erfüllt, mit einer dokumentarischen Konsistenzabweichung**

Positiv:

- C4, C5 und C6 sind in `clarifications.md` Zeilen 64-80 und 83-92 klar als Anwenderentscheidungen dokumentiert.
- Es wurden keine stillen Produktivkorrekturen vorgenommen; C4 wurde in einen separaten PR #763 ausgelagert und nicht in diesem Schritt vermischt.
- Offene Punkte werden wiederholt als offen bezeichnet, unter anderem in `verification-prerelease.md` Zeile 3, `test-results.md` Zeilen 7-18 und `clarifications.md` Zeilen 83-92.
- Die frühere zirkuläre Bestätigung des Werts 21.421,80 wird ausdrücklich korrigiert und nicht vertuscht.

Abweichung: Der verworfene Referenzwert 21.421,80 steht weiterhin ohne inline-Widerruf als verbindlicher Sollwert in `requirement.md` Zeile 16, im Projektplan Schritt 7 und im Issue-Body #745. Die spätere C6-Entscheidung ist zwar in `clarifications.md` und `pending-verification.md` eindeutig dokumentiert, aber die verbindlichen Ausgangsdokumente sind nicht konsistent nachgezogen. Das ist keine stille Korrektur, jedoch eine mittelschwere Dokumentationsinkonsistenz mit Risiko für spätere Nachvollziehbarkeit.

## Stichproben und numerische Gegenprüfung

1. **Positionsoracle reproduziert.** Ausführung von `python _scratchpad/verify_reference_positions.py` ergab exakt:
   - STOXX 168,12989
   - MSCI EM 61,30584
   - Xtrackers 0,00000
   - S&P 500 107,86266

2. **NetFlow/Gebühren reproduziert.** Ausführung von `python _scratchpad/analyse_netflow.py` ergab exakt `total sys 19221.80`, `total x 19283.22`, Differenz `-61.42`. Die dokumentierte Gebührensumme 16,29 + 11,44 + 11,34 + 8,53 + 7,42 + 6,40 ist exakt 61,42. Damit ist 19.283,22 - 61,42 = 19.221,80 korrekt.

3. **xlsx-Performanceformel reproduziert.** 93.466,69 - 68.655,59 - 19.283,22 = 5.527,88 exakt.

4. **Original-Artefakt-Cache geprüft.** Der produktiv nicht per MCP abrufbare Bericht liegt in der Verifikationsdatenbank des Original-rc.15-Artefakts mit exakten Werten vor:
   - YearStartValue 67.771,915916964...
   - YearEndValue 93.163,943775513...
   - NetFlow 19.221,80
   - Rohperformance 6.170,227858..., gerundet 6.170,23
   Die Dokumentation ist damit in den Kernzahlen konsistent.

5. **FX-Lazy-Fill-Komponente unabhängig nachgerechnet.** USD 13.505,71 und GBP 1.329,60 ergeben bei den alten Cache-Kursen statt der xlsx-Stichtagskurse einen Effekt von exakt -429,4121729; die behaupteten 429,41 sind korrekt. Die recherchierten Cache-Zeilen in der Verifikationsdatenbank bestätigen USD 1,2271 vom 31.12.2020 und GBP 0,84028 vom 31.12.2021.

6. **Rundungs-/Zerlegungspräzision.** Die ausgewiesenen Cent-Komponenten sind nicht immer wörtlich additive:
   - `-302,75 + 883,67 + 61,42 = 642,34`, während die Rohdifferenz 642,35 beträgt; das Artefakt selbst schreibt hier zutreffend „≈“.
   - Für den Endwert ergibt die unabhängige exakte Rechnung FX-Zeitdrift +152,500649 und Orion -455,265, zusammen -302,764351. Die tatsächliche Endwertdifferenz des gerundeten xlsx-Summenstands beträgt -302,746224. Der Rest von etwa 0,018 Euro ist ein positionsweiser Rundungs-/Rekonstruktionseffekt und wird im Artefakt nicht explizit als solcher benannt.
   - Das ist finanziell immaterial und widerlegt die Zerlegung nicht. Die wiederholte Formulierung „centgenau“ ist jedoch strenger als die veröffentlichten Nachweise; präziser wäre „auf Cent gerundet, unter Verwendung ungerundeter Zwischenwerte bzw. mit kleinem Rundungsrest“.

7. **Reconciliation-Zeitstempel reproduziert.** Die dokumentierten 11,839 s, 12,910 s und 0,395 s stimmen mit den Rohzeitstempeln überein. Die extern beobachtbare Update-Umstellung zwischen 02:00:18 und 02:01:20 beträgt exakt 62 Sekunden.

8. **GitHub-Stichprobe.** `gh` bestätigte: PR #756 merged, Merge-Commit `ad631956...`; Workflow 53041687385 completed/success; Release `v1.40.0-rc.15` hat denselben `targetCommitish` und die drei behaupteten Assets. Hinweis am Rand: 22:38:43 ist technisch `publishedAt`, nicht `createdAt` des Release-Objekts; die Substanz ist korrekt.

## Abweichungen und Schweregrade

1. **Hoch für den formalen Schritt-Abschluss — externe Anwenderakzeptanz der Abweichungen/Produktfragen ausstehend.** Keine dokumentierte abschließende Akzeptanz zu Orion-Datenbestand, C7, Gebührenkennzahl und Xtrackers-Interpretation. Die Artefakte stellen das ehrlich als offen dar; daher ist dies kein Dokumentationsmangel, aber ein fachlicher Abschlussblocker im strengen Kriterienwortlaut.

2. **Mittel — Reconciliations-Protokoll am produktiven Zielsystem nicht direkt gesichtet.** Der zusammengesetzte Nachweis ist stark und transparent, ersetzt aber die in der Schritt-3-Präzisierung geforderte Direktsichtung der persistenten alt/neu/diff-Einträge am Zielsystem nicht vollständig. Watchdog-Dauerbetrieb und EF-Migrationssperren-Beobachtung bleiben ebenfalls offen.

3. **Mittel — kanonischer Referenzrahmen nicht in allen verbindlichen Ausgangsdokumenten nachgezogen.** 21.421,80 wird in `requirement.md`, Projektplan und #745 weiterhin als Referenzwert gezeigt, obwohl C6 ihn verworfen hat. Die Entscheidung ist anderweitig dokumentiert, aber die widersprüchlichen Altstellen sollten wenigstens als superseded markiert werden.

4. **Niedrig — Reproduzierbarkeit der Tiefenzerlegung ist nicht vollständig als geschlossener Befehl/Output dokumentiert.** Zentrale Skripte existieren und Stichproben laufen reproduzierbar. Für die 429,41-/152,50-Zerlegung sind jedoch nicht alle behaupteten Ausgabedateien oder exakten Befehle als zusammenhängende, finale kanonische Rechnung im Scratchpad auffindbar; `verify_report_values.py` enthält zudem noch die alten Erwartungswerte 21.421,80 und die naive Performanceformel. Historisch nachvollziehbar, aber als finaler reproduzierbarer Nachweis unsauber.

5. **Niedrig — „centgenau“ ist bei den veröffentlichten zweistelligen Komponenten etwas überzogen.** Die substanzielle Zerlegung stimmt, aber es gibt kleine Rundungsreste von etwa 0,01 bis 0,02 Euro, die nicht explizit als Rundungsrest ausgewiesen sind.

6. **Niedrig — EF-Migrationssperren-Beobachtung im Feature-Hauptnachweis unterrepräsentiert.** Sie steht in `pending-verification.md` als offen, fehlt aber in den zentralen Schritt-7-Feature-Artefakten weitgehend.

## Bewertung der ehrlichen Deklaration der Einschränkungen

Die Einschränkungen werden überwiegend **ehrlich und sichtbar** deklariert. Besonders positiv ist, dass `unbewiesen`, `kaputt` und `unbekannt` in den Artefakten geführt werden und dass der produktive MCP-Nachweis nicht überinterpretiert wird. Es wurde kein Beleg gefunden, dass produktive DepotDevelopment-/Kursperformance oder der Reconciliations-Protokoll-Endpunkt fälschlich als direkt per MCP abrufbar behauptet würden. Die Formulierungen „BESTANDEN mit dokumentierter MCP-Nachweisbeschränkung“ und „zusammengesetzter Nachweis“ sind angemessen transparent.

## Merge-Empfehlung

**Merge fachlich empfohlen, aber nicht als vollständig abgeschlossene Phase-1-Abnahme interpretieren.**

Der Branch ist dokumentationsrein, enthält keine Berechnungs- oder Datenkorrektur und bildet den tatsächlichen Verifikationsstand einschließlich seiner Grenzen überwiegend ehrlich ab. Ein Merge ist daher vertretbar, sofern `pending-verification.md` den extern offenen Akzeptanz- und Nachweisstatus weiterführt.

Vor der formalen Erklärung „Anforderung vollständig erfüllt“ sollten mindestens folgende Punkte erledigt werden:

1. ausdrückliche Anwenderentscheidungen zu Orion, C7, Gebührenkennzahl und Xtrackers-Interpretation einholen oder die Abweichungen ausdrücklich akzeptieren;
2. die veraltete Referenz 21.421,80 in den verbindlichen Artefakten/Issue-Text als superseded markieren oder korrigieren;
3. Watchdog-/EF-Migrationssperren-Status sowie die produktive Protokoll-Direktsichtungslücke als eigene verbleibende externe Verifikation weiterverfolgen;
4. optional die finale Zerlegungsrechnung mit ungerundeten Werten und explizitem Rundungsrest als reproduzierbaren Befehl/Output ergänzen.

Wenn der Merge dagegen selbst den formalen Abschluss von Schritt 7 als „vollständig erfüllt“ belegen soll, ist er **derzeit nicht empfohlen**, weil die externe Akzeptanz und Teile der Zielsystem-Nachweise noch ausstehen.

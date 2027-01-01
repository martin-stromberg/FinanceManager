# Prozessnachweise – Korrektur des Entwicklungsschritts 1

Erstellt am: 2026-12-26
Branch: `task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik`
Ausgangsstand der Korrektur: `48e4133201e9d98f9d55981199357997f6e3d632` (`docs: Abnahmebefund für Schritt 1 sichern`)

## 1. Anlass und ehrlicher Ausgangsbefund

Die unabhängige Projektabnahme in `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/acceptance-schritt-1.md` hat den Status **„Abweichungen gefunden“** festgestellt. Diese Datei wird in dieser Korrektur nicht verändert.

Die beiden Abweichungen waren:

1. Die Referenzdefinition war in den GitHub-Issues #734, #740, #741 und #742 nicht auffindbar.
2. Die verbleibende Tasks-Datei verwies für mehrere Prüf- und Lifecycle-Nachweise auf `review.md`, `review-code.md`, `review-usability.md`, `license-check.md` und `test-results.md` im gelöschten Feature-Verzeichnis. Diese fünf Dateien wurden vor der Löschung nicht committed und sind weder im Arbeitsbaum noch in der Git-Historie vorhanden.

Diese Prozessnachweise stellen die verlorenen Originalartefakte **nicht** wieder her und rekonstruieren deren Inhalt **nicht**. Die früher im Abschlussbericht genannten Review-/Teststatus werden hier nicht als selbst geprüfte Tatsachen übernommen. Maßgeblich sind ausschließlich:

- die tatsächlich in der Git-Historie vorhandenen Planungsartefakte,
- die persistenten Projekt-Inventur-Testnachweise,
- die in dieser Korrektur erneut selbst ausgeführten, unten dokumentierten Prüfungen,
- die tatsächlich erzeugten GitHub-Issue-Kommentare.

## 2. Verlust der transienten Review-/Testartefakte

Feature-Verzeichnis:

`Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik`

Selbst ausgeführter Nachweis am 2026-12-26:

```bash
fd='Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik'
for f in review.md review-code.md review-usability.md license-check.md test-results.md; do
  hits=$(git log --all --format='%h' -- "$fd/$f" | wc -l | tr -d ' ')
  rc=$?
  echo "$f history_hits=$hits git_log_exit=$rc"
done
if [ -d "$fd" ]; then echo 'feature_dir_exists=true'; else echo 'feature_dir_exists=false'; fi
```

Beobachtete Ausgabe:

```text
review.md history_hits=0 git_log_exit=0
review-code.md history_hits=0 git_log_exit=0
review-usability.md history_hits=0 git_log_exit=0
license-check.md history_hits=0 git_log_exit=0
test-results.md history_hits=0 git_log_exit=0
feature_dir_exists=false
```

Damit ist der Abnahmebefund bestätigt: Die fünf transienten Dateien sind nicht wiederherstellbar. Diese Datei ersetzt sie nicht durch angebliche Kopien, sondern dokumentiert den Verlust und legt neue, nachprüfbare Nachweise offen.

## 3. Tatsächlich in der Historie vorhandene Planungsartefakte

Selbst ausgeführter Befehl:

```bash
fd='Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik'
git show --name-status --format='%h %s' 9161a2ce -- "$fd"
```

Beobachtete Ausgabe, Exit-Code `0`:

```text
9161a2ce plan: kanonische storno- und filtersemantik

A	.../inventory.md
A	.../plan-check.1.md
A	.../plan-check.2.md
A	.../plan-check.3.md
A	.../plan-check.md
A	.../plan.md
A	.../requirement.md
A	.../todo.md
```

Die ausgekürzten Pfade liegen alle in dem oben genannten Feature-Verzeichnis. Diese Planungsartefakte sind also im Commit `9161a2ce` persistent vorhanden, auch wenn das Verzeichnis im aktuellen Arbeitsbaum gelöscht ist. Sie können bei Bedarf mit `git show 9161a2ce:<pfad>` eingesehen werden.

## 4. Persistente Testbaseline der Projektinventur

Die persistente Bestandsaufnahme liegt in `Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/inventory/tests.md`. Dort sind in Zeilen 18–24 die Testläufe mit Befehlen, Exit-Codes und Zählern dokumentiert; die zugehörigen Konsolenlogs und TRX-Dateien liegen unter `.../inventory/test-results/`.

Selbst ausgeführte Gegenprüfung der persistenten TRX-/Log-Artefakte am 2026-12-26:

```bash
python - <<'PY'
import sys, xml.etree.ElementTree as ET
from pathlib import Path
base = Path('Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/inventory/test-results')
files = [
    ('regular', base/'regular/test-results-regular-tests.trx'),
    ('integration', base/'integration/test-results-regular-integration.trx'),
    ('e2e', base/'e2e/test-results-e2e-tests.trx'),
]
for name, path in files:
    root = ET.parse(path).getroot()
    ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
    counters = root.find('.//t:ResultSummary/t:Counters', ns)
    if counters is None:
        counters = root.find('.//ResultSummary/Counters')
    print(f"{name}: total={counters.get('total')} executed={counters.get('executed')} passed={counters.get('passed')} failed={counters.get('failed')} error={counters.get('error')} notExecuted={counters.get('notExecuted')}")
node_log = (base/'node-tests-console-run2.log').read_text(encoding='utf-8', errors='replace')
print('node_log_contains_pass_54=' + str('pass 54' in node_log).lower())
print('node_log_contains_fail_0=' + str('fail 0' in node_log).lower())
missing = [str(p) for _, p in files if not p.exists()]
print('trx_files_missing=' + str(len(missing)))
sys.exit(0)
PY
```

Beobachtete Ausgabe, Exit-Code `0`:

```text
regular: total=3754 executed=3754 passed=3754 failed=0 error=0 notExecuted=0
integration: total=264 executed=264 passed=264 failed=0 error=0 notExecuted=0
e2e: total=340 executed=340 passed=340 failed=0 error=0 notExecuted=0
node_log_contains_pass_54=true
node_log_contains_fail_0=true
trx_files_missing=0
```

Die Inventurbaseline wurde auf Commit `e1dc59c596a4419472272feb6abf91e4a270330e` erstellt. Die Schritt-Basis ist `9702f583a56e2d805f8211ec22a5d25178d6c8d5`. Selbst ausgeführter Vergleich:

```bash
files=$(git diff --name-only e1dc59c596a4419472272feb6abf91e4a270330e..9702f583a56e2d805f8211ec22a5d25178d6c8d5)
rc=$?
echo "diff_inventorybaseline_to_stepbase_exit=$rc"
total=$(printf '%s\n' "$files" | sed '/^$/d' | wc -l | tr -d ' ')
prod=$(printf '%s\n' "$files" | grep -E '\.(cs|razor|cshtml|resx|csproj|sln|json|ya?ml|js|ts|css)$|(^|/)Migrations?/|(^|/)Controllers/|(^|/)wwwroot/' || true)
echo "total=$total"
if [ -z "$prod" ]; then echo 'keine ausfuehrbaren/produktiven Dateien zwischen Inventur-Baseline und Schritt-Basis'; else echo 'produktivtreffer:'; printf '%s\n' "$prod"; fi
```

Beobachtung: Der Befehl `git diff --name-only ...` endete mit Exit-Code `0`; die anschließende Produktivdatei-Suche lieferte keine Treffer. Ausgegeben wurden 26 geänderte Dateien, sämtlich unter `Docs/projects/task/...`; die dokumentierte Beobachtung war:

```text
total=26
keine ausfuehrbaren/produktiven Dateien zwischen Inventur-Baseline und Schritt-Basis
```

Da auch der Implementierungsdiff von Schritt 1 keine ausführbaren Dateien enthält (siehe Abschnitt 5.1), ist diese persistente Testbaseline für den dokumentationsonly-Schritt tragfähig. Eine erneute Volltestsuite wurde nicht ausgeführt, weil sich keine Produktiv-, Test-, UI-, API-, MCP-, Migrations- oder Konfigurationsdatei geändert hat und damit kein ausführbares Verhalten geändert wurde. Zusätzlich wurde ein aktueller Build als statischer Nachweis ausgeführt (Abschnitt 5.5).

## 5. In dieser Korrektur erneut selbst ausgeführte Nachweise

### 5.1 Git-Diff-Umfang und Ausschluss von Produktivdateien

Für den ursprünglichen Implementierungsstand bis Commit `07680baa66d594febbca112264327f60e0e93cb4` wurde ausgeführt:

```bash
base='task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a'
impl='07680baa66d594febbca112264327f60e0e93cb4'
git diff --name-status "$base...$impl"
rc=$?
echo "implementation_diff_exit=$rc"
files=$(git diff --name-only "$base...$impl")
total=$(printf '%s\n' "$files" | sed '/^$/d' | wc -l | tr -d ' ')
outside=$(printf '%s\n' "$files" | grep -Ev '^(Docs/|changes\.log$)' | sed '/^$/d' | wc -l | tr -d ' ')
echo "implementation_total=$total ausserhalb=$outside"
prod=$(printf '%s\n' "$files" | grep -E '\.(cs|razor|cshtml|resx|csproj|sln|json|ya?ml|js|ts|css)$|(^|/)Migrations?/|(^|/)Controllers/|(^|/)wwwroot/' || true)
if [ -z "$prod" ]; then echo 'implementierungsdiff: keine Produktiv-/Migrations-/API-/MCP-/UI-Dateien'; else printf 'produktivtreffer:\n%s\n' "$prod"; fi
```

Beobachtete Ausgabe, `git diff` Exit-Code `0`:

```text
A	Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik-tasks.md
M	Docs/help/wertpapiermanagement/business-rules.md
M	Docs/help/wertpapiermanagement/index.md
A	Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md
M	Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md
M	changes.log
implementation_total=6 ausserhalb=0
implementierungsdiff: keine Produktiv-/Migrations-/API-/MCP-/UI-Dateien
```

Für den Abnahmeausgangsstand `48e4133201e9d98f9d55981199357997f6e3d632` vor dieser Korrektur wurde zusätzlich der aktuelle Diff zur Basis geprüft. Er enthielt sieben Dateien: die sechs oben genannten plus die neu persistierte Abnahmedatei `acceptance-schritt-1.md`. Beobachtung:

```text
total=7 ausserhalb=0
keine Produktiv-/Migrations-/API-/MCP-/UI-Dateien im Diff
grep_738_exit=1
```

Wichtige Präzisierung zu `grep_738_exit=1`: Dieser Wert stammte aus einer Suche in der Liste geänderter Dateipfade und bedeutet nur, dass kein Dateipfad `#738` enthält. Er bedeutet **nicht**, dass die Zeichenfolge `#738` im vollständigen Diff-Inhalt nicht vorkommt. Nach einer unabhängigen Korrekturprüfung wurde deshalb erneut selbst präzisiert:

```bash
set -o pipefail
base='task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a'
impl='07680baa66d594febbca112264327f60e0e93cb4'
git diff "$base...$impl" | grep -F '#738' >/dev/null
echo "full_diff_contains_738_grep_exit=$?"
git diff "$base...$impl" | grep -E '^\+' | grep -F '#738' >/dev/null
echo "added_lines_contains_738_grep_exit=$?"
git diff --name-only "$base...$impl" | grep -F '#738' >/dev/null
echo "filenames_contain_738_grep_exit=$?"
```

Beobachtete Ausgabe für den Implementierungsdiff bis `07680baa66d594febbca112264327f60e0e93cb4`:

```text
full_diff_contains_738_grep_exit=0
added_lines_contains_738_grep_exit=1
filenames_contain_738_grep_exit=1
```

Das bedeutet präzise: `#738` kommt im vollständigen Diff als unveränderte Kontextzeile der Schrittanforderung vor; es kommt weder in hinzugefügten Diff-Zeilen noch in geänderten Dateipfaden vor. Die fachliche Schlussfolgerung bleibt damit bestehen: Schritt 1 enthält keine Implementierung oder sonstige inhaltliche Aufnahme von #738.

### 5.2 Markdown-Linkziele der geänderten Dokumente

Geprüft wurden die drei verlinkenden Dokumente, die im Implementierungsdiff geändert wurden. Zusätzlich wurde die Referenzdefinition selbst geprüft; sie enthält keine relativen Markdown-Links.

Selbst ausgeführter Befehl:

```bash
python - <<'PY'
import re, sys
from pathlib import Path
files = [
    Path('Docs/help/wertpapiermanagement/index.md'),
    Path('Docs/help/wertpapiermanagement/business-rules.md'),
    Path('Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a/project-plan.md'),
]
total = 0
missing = 0
for path in files:
    text = path.read_text(encoding='utf-8')
    rel = []
    for m in re.finditer(r'(?<!!)\[[^\]]+\]\(([^)\s]+)(?:\s+"[^"]*")?\)', text):
        target = m.group(1).strip('<>')
        if target.startswith(('http://', 'https://', 'mailto:', '#')):
            continue
        target = target.split('#', 1)[0]
        if not target:
            continue
        rel.append(target)
    miss = []
    for target in rel:
        if not (path.parent / target).resolve().exists():
            miss.append(target)
    total += len(rel)
    missing += len(miss)
    print(f'{path}: relative_links={len(rel)} missing={len(miss)}' + ((' missing_targets=' + ','.join(miss)) if miss else ''))
print(f'total_relative_links={total} total_missing={missing}')
sys.exit(1 if missing else 0)
PY
```

Beobachtete Ausgabe, Exit-Code `0`:

```text
Docs\help\wertpapiermanagement\index.md: relative_links=9 missing=0
Docs\help\wertpapiermanagement\business-rules.md: relative_links=2 missing=0
Docs\projects\task\issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a\project-plan.md: relative_links=1 missing=0
total_relative_links=12 total_missing=0
```

Nach Erstellung dieser Prozessnachweise und Aktualisierung der Tasks-Datei wurde dieselbe Prüfung final auf sechs Dokumente ausgeweitet: die drei oben genannten verlinkenden Dateien, die Referenzdefinition, die Tasks-Datei und diese Prozessnachweise. Der Befehl entsprach dem oben gezeigten Python-Skript mit entsprechend erweiterter `files`-Liste. Beobachtete Ausgabe, Exit-Code `0`:

```text
Docs\help\wertpapiermanagement\index.md: relative_links=9 missing=0
Docs\help\wertpapiermanagement\business-rules.md: relative_links=2 missing=0
Docs\projects\task\issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a\project-plan.md: relative_links=1 missing=0
Docs\planung\wertpapier-storno-filtersemantik\referenzdefinition.md: relative_links=0 missing=0
Docs\features\task\issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik-tasks.md: relative_links=0 missing=0
Docs\features\task\issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik-process-nachweise.md: relative_links=0 missing=0
total_relative_links=12 total_missing=0
```

### 5.3 Pflichtbegriffe und Issue-Bezüge der Referenzdefinition

Selbst ausgeführter Befehl:

```bash
python - <<'PY'
import sys
from pathlib import Path
p = Path('Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md')
text = p.read_text(encoding='utf-8')
patterns = [
    'als Ganzes eliminiert',
    'Wertgleichheit ist kein Eliminationskriterium',
    'trotzdem eliminiert und zusätzlich als Dateninkonsistenz ausgewiesen',
    'weder ausgeschlossen noch geraten',
    'wie aktive Buchungen behandelt',
    'sichtbar als Inkonsistenz markiert',
    'niemals betragsmäßig positiv',
    'betragsmäßig als Abgang',
    'niemals für Buy',
    'keine Storno-Erkennung',
    'PortfolioDataQualityDto',
    'PortfolioDataQualityNotice',
    'Rohsumme inklusive invertierter Storno-Vorzeichen',
    'excludeReversalPairs',
    'includeAll',
    'netted',
]
failed = []
for pat in patterns:
    ok = pat in text
    print(f'{"OK" if ok else "FEHLT"}: {pat}')
    if not ok:
        failed.append(pat)
print(f'lines={len(text.splitlines())}')
for issue in ['#734','#740','#741','#742','#735','#739','#738']:
    print(f'{issue}_count={text.count(issue)}')
print(f'patterns_total={len(patterns)} patterns_missing={len(failed)}')
sys.exit(1 if failed or text.count('#738') else 0)
PY
```

Beobachtete Auswertung, Exit-Code `0`:

```text
patterns_total=16 patterns_missing=0
lines=235
#734_count=5
#740_count=9
#741_count=2
#742_count=2
#735_count=3
#739_count=4
#738_count=0
```

Alle 16 Muster wurden mit `OK` gefunden. Die Konsole stellte einzelne Umlaute in der Musterwiedergabe wegen der Windows-Codepage verzerrt dar; die Prüfung selbst erfolgte in Python als UTF-8-Vergleich und war erfolgreich.

Zusätzlich geprüft:

```bash
git ls-files -s -- 'Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md'
wc -l 'Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md'
```

Beobachtung, beide Exit-Codes `0`:

```text
100644 de8322eb0e76f57f45c2c7567a41849602f7bdc5 0	Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md
235 Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md
```

### 5.4 Whitespace-/Patch-Plausibilitätsprüfung

Selbst ausgeführter Befehl am Abnahmeausgangsstand:

```bash
git diff --check task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a...HEAD
```

Beobachtung: keine Ausgabe, Exit-Code `0`.

### 5.5 Aktueller Build als statischer Nachweis

Selbst ausgeführter Befehl:

```bash
dotnet build FinanceManager.sln --no-restore > /tmp/fm745-correction-build.log 2>&1
```

Beobachtung: Exit-Code `0`. Die Auswertung des Logs ergab:

```text
150 Warnung(en)
0 Fehler
Verstrichene Zeit 00:00:30.82
```

Die Warnungen sind bestehende Compiler-/Analyzer-Warnungen in unveränderten Quell- und Testdateien; dieser Schritt ändert keine dieser Dateien. Für den dokumentationsonly-Diff ist dieser Build zusammen mit der persistenten Testbaseline ausreichend. Eine erneute Volltestsuite wurde sachlich nicht gefordert, weil kein ausführbarer Code, keine Testdatei und keine Laufzeitkonfiguration geändert wurde.

### 5.6 Abgleich der Inventur-Abweichungstabelle mit der Referenzdefinition

Die Inventur ist im Planungscommit `9161a2ce` persistent. Ihr Abschnitt 4 enthält sieben Ausgangsfälle. Selbst ausgeführter Abgleich dieser sieben Fälle mit der aktuellen Referenzdefinition:

```bash
python - <<'PY'
import sys, subprocess
from pathlib import Path
fd = 'Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik'
inv_text = subprocess.check_output(['git','show',f'9161a2ce:{fd}/inventory.md'], text=True, encoding='utf-8')
ref_text = Path('Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md').read_text(encoding='utf-8')
checks = [
    ('konsistentes Paar', 'Vollständig bidirektional verlinktes, exakt konsistentes Paar' in inv_text, 'Wertkonsistentes vollständiges Paar' in ref_text),
    ('anomales Paar', 'anomalen Vorzeichen/Werten' in inv_text, 'Anomales vollständiges Paar' in ref_text),
    ('einseitig verlinkte Reste', 'Einseitig verlinkte Buchung/Paarreste' in inv_text, 'Einseitige Verknüpfung' in ref_text),
    ('fehlendes Gegenstück', 'Referenz ohne vorhandenes Gegenstück' in inv_text, 'Verknüpfung ohne Gegenstück' in ref_text),
    ('negative Buy-Menge ohne verwertbare Verknüpfung', 'Negative Buy-Menge ohne verwertbare Verknüpfung' in inv_text, 'Negative Buy-Menge ohne verwertbare Verknüpfung' in ref_text),
    ('Gruppen-Fees/Taxes', 'Gruppen-Fees/Taxes ohne wirksame Hauptbuchung' in inv_text, 'Gruppenvervollständigung' in ref_text),
    ('Phantomposition', '| Phantomposition |' in inv_text, '| Phantomposition |' in ref_text),
]
missing=[]
for name, inv_ok, ref_ok in checks:
    print(f'{name}: inventory={str(inv_ok).lower()} reference={str(ref_ok).lower()}')
    if not (inv_ok and ref_ok):
        missing.append(name)
print(f'deviation_cases_checked={len(checks)} uncovered={len(missing)}')
sys.exit(1 if missing else 0)
PY
```

Beobachtete Auswertung, Exit-Code `0`:

```text
deviation_cases_checked=7 uncovered=0
```

Für alle sieben Fälle waren sowohl der Inventur- als auch der Referenzbeleg vorhanden (`inventory=true`, `reference=true`). Die Referenz enthält darüber hinaus weitere präzisierte Fälle, insbesondere Ketten/Mehrfachverweise, Kontrollsalden-/Trim-Logik und ersetzte vorläufige Buchungen.

### 5.7 Umfang der Korrekturänderungen

Nach Erstellung dieser Datei und Aktualisierung der Tasks-Datei wurde der uncommitted Korrekturumfang selbst geprüft:

```bash
git status --porcelain=v1
git diff --name-status HEAD
git ls-files --others --exclude-standard
git diff --exit-code HEAD -- 'Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md' >/dev/null
echo "reference_unchanged_exit=$?"
git diff --exit-code HEAD -- 'Docs/projects/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a' >/dev/null
echo "project_docs_unchanged_exit=$?"
(git diff --name-only HEAD; git ls-files --others --exclude-standard) | sort -u | grep -E '\.(cs|razor|cshtml|resx|csproj|sln|json|ya?ml|js|ts|css)$|(^|/)Migrations?/|(^|/)Controllers/|(^|/)wwwroot/' || echo 'keine produktiven/ausfuehrbaren Dateien in der Korrektur'
```

Beobachtung:

```text
reference_unchanged_exit=0
project_docs_unchanged_exit=0
keine produktiven/ausfuehrbaren Dateien in der Korrektur
```

Die einzigen beiden Dateien der Korrektur sind:

```text
Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik-process-nachweise.md
Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik-tasks.md
```

Zusätzlich wurde geprüft, dass die Tasks-Zeilen 8–11 keine der fünf verlorenen transienten Artefakte mehr als Beleg nennen:

```bash
sed -n '12,15p' 'Docs/features/task/issue-745-4abc151750164ea8ad49d057e663f50c-meta-roadmap-berechnungs-und-a-schritt-1-storno-filtersemantik-tasks.md' | grep -E '`(review|review-code|review-usability|license-check|test-results)\.md`' || echo 'keine transienten Artefaktreferenzen in Zeilen 8-11'
```

Beobachtung: keine Treffer; die Kontrollausgabe lautete `keine transienten Artefaktreferenzen in Zeilen 8-11`.

## 6. Korrektur der Issue-Auffindbarkeit

### 6.1 Read-only-Vorprüfung

Vor dem Kommentieren wurden die vier Issues read-only gelesen:

```bash
for n in 734 740 741 742; do
  gh issue view "$n" --repo martin-stromberg/FinanceManager --json number,title,body,comments > "/tmp/fm745-issue-$n-before.json"
done
```

Alle vier `gh issue view`-Aufrufe endeten mit Exit-Code `0`. Für jede gespeicherte JSON-Datei wurde folgende Auswertung ausgeführt (`<wp>` ist der mit `cygpath -w` umgewandelte Pfad der jeweiligen `/tmp/fm745-issue-<nr>-before.json`):

```bash
python - "$n" "$wp" <<'PY'
import json,sys
n,p=sys.argv[1:3]
d=json.load(open(p,encoding='utf-8'))
text=(d.get('body') or '')+'\n'+'\n'.join((c.get('body') or '') for c in d.get('comments',[]))
needles=['wertpapier-storno-filtersemantik','referenzdefinition.md','Kanonische Storno- und Filtersemantik','#745','Meta-Roadmap']
print('issue=%s comments=%d %s' % (n,len(d.get('comments',[])),' '.join(f'{k}={str(k in text).lower()}' for k in needles)))
PY
```

Beobachtete Ausgabe, jeweils Auswertungs-Exit-Code `0`:

```text
issue=734 comments=4 wertpapier-storno-filtersemantik=false referenzdefinition.md=false Kanonische Storno- und Filtersemantik=false #745=false Meta-Roadmap=false
issue=740 comments=6 wertpapier-storno-filtersemantik=false referenzdefinition.md=false Kanonische Storno- und Filtersemantik=false #745=false Meta-Roadmap=false
issue=741 comments=5 wertpapier-storno-filtersemantik=false referenzdefinition.md=false Kanonische Storno- und Filtersemantik=false #745=false Meta-Roadmap=false
issue=742 comments=5 wertpapier-storno-filtersemantik=false referenzdefinition.md=false Kanonische Storno- und Filtersemantik=false #745=false Meta-Roadmap=false
```

Es existierte daher kein entsprechender Kommentar; es wurden keine Duplikate erzeugt.

### 6.2 Verwendeter Kommentartext

In allen vier Issues wurde jeweils genau dieser eine deutsche Kommentar erstellt:

```text
Im Meta-Projekt #745 wurde die verbindliche Zielsemantik für wirksame Wertpapiertransaktionen repositoryintern dokumentiert: `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`. Sie ist für die weitere Bearbeitung dieses Issues maßgeblich; der mit #740 bestehende Ausgangsbestand bleibt als Baseline zu respektieren und wird nicht erneut implementiert.
```

Erstellt wurde mit:

```bash
gh issue comment <nr> --repo martin-stromberg/FinanceManager --body-file /tmp/fm745-issue-comment.md
```

Beobachtete Rückgaben, jeweils Exit-Code `0`:

```text
issue=734 output=https://github.com/martin-stromberg/FinanceManager/issues/734#issuecomment-8095533472
issue=740 output=https://github.com/martin-stromberg/FinanceManager/issues/740#issuecomment-8095533802
issue=741 output=https://github.com/martin-stromberg/FinanceManager/issues/741#issuecomment-8095534131
issue=742 output=https://github.com/martin-stromberg/FinanceManager/issues/742#issuecomment-8095534456
```

### 6.3 Read-only-Nachprüfung

Nach dem Kommentieren wurden die Issues erneut read-only gelesen:

```bash
for n in 734 740 741 742; do
  gh issue view "$n" --repo martin-stromberg/FinanceManager --json number,title,body,comments > "/tmp/fm745-issue-$n-after.json"
done
```

Alle vier Aufrufe endeten mit Exit-Code `0`. Für jede gespeicherte JSON-Datei wurde folgende Auswertung ausgeführt (`<wp>` ist der mit `cygpath -w` umgewandelte Pfad der jeweiligen `/tmp/fm745-issue-<nr>-after.json`):

```bash
python - "$n" "$wp" <<'PY'
import json,sys
n,p=sys.argv[1:3]
d=json.load(open(p,encoding='utf-8'))
needle='Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md'
comments=d.get('comments',[])
matches=[c.get('url','<no-url>') for c in comments if needle in (c.get('body') or '')]
print('issue=%s comments=%d matching_reference_comments=%d urls=%s' % (n,len(comments),len(matches),';'.join(matches)))
PY
```

Beobachtete Auswertung, jeweils Exit-Code `0`:

```text
issue=734 comments=5 matching_reference_comments=1 urls=https://github.com/martin-stromberg/FinanceManager/issues/734#issuecomment-8095533472
issue=740 comments=7 matching_reference_comments=1 urls=https://github.com/martin-stromberg/FinanceManager/issues/740#issuecomment-8095533802
issue=741 comments=6 matching_reference_comments=1 urls=https://github.com/martin-stromberg/FinanceManager/issues/741#issuecomment-8095534131
issue=742 comments=6 matching_reference_comments=1 urls=https://github.com/martin-stromberg/FinanceManager/issues/742#issuecomment-8095534456
```

Damit ist in jedem der vier Issues genau ein Kommentar mit dem repositoryinternen Referenzpfad nachgewiesen.

### 6.4 Vergleich der Issue-Bodies vor und nach dem Kommentieren

Zusätzlich wurden die vor und nach dem Kommentieren gespeicherten JSON-Dokumente verglichen. Selbst ausgeführter Vergleich je Issue:

```bash
python - "$n" "$(cygpath -w "/tmp/fm745-issue-$n-before.json")" "$(cygpath -w "/tmp/fm745-issue-$n-after.json")" <<'PY'
import json,sys
n,bp,ap=sys.argv[1:4]
b=json.load(open(bp,encoding='utf-8'))
a=json.load(open(ap,encoding='utf-8'))
print('issue=%s title_unchanged=%s body_unchanged=%s' % (n,str(a.get('title')==b.get('title')).lower(),str(a.get('body')==b.get('body')).lower()))
PY
```

Beobachtete Ausgabe, jeweils Exit-Code `0`:

```text
issue=734 title_unchanged=true body_unchanged=true
issue=740 title_unchanged=true body_unchanged=true
issue=741 title_unchanged=true body_unchanged=true
issue=742 title_unchanged=true body_unchanged=true
```

Damit ist für Titel und Body der vier Issues die Unverändertheit unmittelbar belegt. Die einzige schreibende GitHub-Operation dieser Korrektur war das oben dokumentierte `gh issue comment`; es wurden keine weiteren Issue-Schreiboperationen ausgeführt.

## 7. Bewertung der beiden Abweichungen

### Abweichung 1 – Auffindbarkeit in den Einzelissues

Aus Sicht dieser Korrektur **behoben**: Die Vorprüfung zeigte keinen vorhandenen Verweis; anschließend wurde in jedem der vier Issues genau ein sachlicher deutscher Kommentar erstellt und read-only verifiziert. Die Kommentare verweisen auf Meta-Projekt #745 und den repositoryinternen Pfad `Docs/planung/wertpapier-storno-filtersemantik/referenzdefinition.md`, ohne eine Verfügbarkeit in `staging` oder `main` zu behaupten.

### Abweichung 2 – Persistente Prozessnachvollziehbarkeit

Aus Sicht dieser Korrektur **behoben**: Der Verlust der transienten Originalartefakte ist hier transparent dokumentiert; es werden keine rekonstruierten Originalartefakte behauptet. Die verbleibende Tasks-Datei wird so aktualisiert, dass die Zeilen 8–11 auf diese persistente Datei sowie auf die tatsächlich vorhandenen Planungs- und Inventur-Testbelege verweisen. Die für den dokumentationsonly-Diff sinnvollen Nachweise wurden erneut selbst ausgeführt und mit Befehlen, Exit-Codes und Beobachtungen dokumentiert.

## 8. Scope-Begrenzung

Im Rahmen dieser Korrektur wurden keine Produktivcode-, Test-, UI-, API-, MCP-, Migrations- oder Konfigurationsdateien geändert. Die fachliche Referenzdefinition wurde nicht verändert. `acceptance-schritt-1.md` und andere Projektartefakte unter `Docs/projects/...` wurden nicht verändert. Die GitHub-Eingriffe beschränkten sich auf je genau einen neuen Kommentar in #734, #740, #741 und #742; Titel und Bodies der vier Issues sind durch den Vorher/Nachher-Vergleich in Abschnitt 6.4 als unverändert belegt, und es wurden keine weiteren Issue-Schreiboperationen ausgeführt.

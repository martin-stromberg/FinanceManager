# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Checked on 21 December 2026 against requirement.md, inventory.md and its seven detail files, plan.md and preimplementation-list.md. Branch: `chore/issue-713-e6-cleanup`; preservation baseline: `53dc9ab293a05850d6d91ad165e54b3280c59045`. This is a planning check, not implementation acceptance.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Remove approved historical task containers only | Steps 1–5 enumerate 36 directories / 381 files and 21 standalone files; changed or genuinely unproven cases remain | Baseline blob comparison, exact deletion-set comparison, drift/recovery checks | Abgedeckt |
| Remove four obsolete metadata files | Steps 5–7 name exact files and ignore/governance changes | Exact 406-file deletion set and tracked-file checks | Abgedeckt |
| Preserve historical discovery and project evidence | Four compact project indexes before deletion; permanent 402-path/blob record; immutable full-hash sources | Verify every linked Git object and compare project tables with original evidence | Abgedeckt |
| Handle historical tracking contradictions honestly | #590/#616 unchecked rows, #675 cleanup and limited E2E, #682 open issue explicitly disclosed; merge classification is not fresh acceptance | Archive/report inspection against original evidence; retain concrete uncertainty | Abgedeckt |
| Repair surviving references without rewriting frozen evidence | Step 4 covers literal, standalone, relative Markdown/backtick and metadata references; frozen search output bound to baseline | Actual relative-target inspection, Git-object verification and residual classification; preexisting failures reported separately | Abgedeckt |
| Local ignored MCP configuration with usable help | Anchored ignore; manually create directory/file from masked existing example | JSON parsing, tracked-file absence, exact ignore rule and other-filename check; established Help generator | Abgedeckt |
| Preserve 15 direct tasks, 13 MCP concepts, 18 fix-security files | Exact retained groups and active lifecycle evidence outside deletion set | Baseline path/blob-set comparison | Abgedeckt |
| Keep cumulative changes.log and release-relative notes | Steps 7–8 explicitly authorize distinction and retain historical log content | Historical-content preservation and established documentation review | Abgedeckt |
| Correct E6 ownership and regular review triggers | Step 7 removes March deadline and obsolete metadata allowance; preserves unrelated exceptions | Governance diff inspection | Abgedeckt |
| No skill, automation, dependency or product changes | Explicit boundaries and stop/review if product behavior unexpectedly changes | Scope/diff review; product suites and screenshots inapplicable with explanation | Abgedeckt |
| Safe deletion and reviewable delivery | Exact allowlist, resolved paths immediately before every recursive removal, reparse/traversal rejection, no force; archives and associated removals committed together | Manifest/staging/status inspection and independent reviews; PR against staging | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

None.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Historical retrieval after cleanup | Resolve all original paths and archive evidence against immutable Git objects; inspect permanent discovery indexes | Abgedeckt |
| Local MCP setup documentation | Parse supplied JSON; verify ignored local path and generated help entry/assets without credentials | Abgedeckt |
| Product UI, API or MCP protocol behavior | No product interface or behavior changes; live connection, app suites and screenshots provide no relevant cleanup evidence | Nicht erforderlich mit Begründung |
| Interrupted cleanup | Classify pending, verified prior deletion and unexpected drift; independently recheck help/ignore/governance | Abgedeckt |

## Fehlende oder unvollständige Planbestandteile

None.

## Hinweise

Read-only checks executed during this review: imported all manifest/decision CSV rows; compared manifest objects with `git ls-tree -r` at the preservation baseline and standalone objects with `git rev-parse`. Results: 381 directory-file mappings, 36 directory decisions, 21 standalone decisions, zero blob mismatches, zero duplicate directory-file paths, zero directory-count mismatches. The precise preimplementation Markdown includes all 402 path/blob rows. Independently counted baseline retention groups: 15 direct task files, 13 MCP concept files, 18 fix-security files. Inspected the established Help generator invocation in the Web project. Implementation verification has not yet run.

The 402-item allowlist is intentionally composed of the 381-row file manifest plus the 21-row standalone decision file, also consolidated in preimplementation-list.md. No additional permanent script or process test is required. The plan requires meaningful reference-target inspection and historical-context classification, rather than treating a literal search hit count as link validity. GitHub merged-state evidence is inherited from the recorded inventory/API snapshot; this check does not claim a fresh GitHub or functional acceptance.

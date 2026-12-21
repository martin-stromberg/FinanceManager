# Implementation plan review — issue #713

Status: Offene Aufgaben vorhanden

Reviewed 21 December 2026 against requirement.md, plan.md, implementation.md, the inventory manifests/classifications and baseline `53dc9ab293a05850d6d91ad165e54b3280c59045`. This review includes staged deletions, working-tree edits and untracked permanent/archive additions. No implementation corrections or commits were made.

## Open task

- R7-1 — Complete the German current release-note entry in `Docs/RELEASE_NOTES.md`. Plan step 8 requires the normal established release-note update; the file maintains English and German sections. The current diff adds #713 only under the first English `What's New` (line 9), with no equivalent under the current German `Neuerungen` (line 46). Add its German counterpart with the same scope and historical limitations. This is a documentation-completeness finding, not a request for expanded cleanup or product tests.

## Verified plan coverage

- A single `git ls-tree -r <baseline>` batch supplied the original path/blob map. All 402 CSV entries match their original blobs: zero mismatch. `git diff --name-only --diff-filter=D <baseline>` contains exactly the same 402 files plus the four named obsolete files (406; zero set delta).
- The permanent report contains every one of the 402 paths and blobs, the 36 directory classifications, standalone tasks and metadata preservation evidence. Four new archive indexes exist and label merge dates as merge dates. All 450 full-hash blob links in the permanent report plus those indexes resolve against the baseline batch; zero missing original blobs.
- The 15 direct task files, 13 MCP concepts and 18 fix-security baseline files still exist. Exact retained blob/working-content comparison is independently assigned to the validation step; no success is invented here.
- `changes.log` still ends with its entire original baseline content after the new entry. No product, dependency, skill or automation change appears in the baseline diff or untracked additions inspected.
- The local MCP help explicitly documents creating `.vscode/mcp.json`; `.gitignore` adds only the anchored file rule. Reference repairs bind the development upgrade matrix, CSP plan and frozen search output to the full preservation hash. No unknown external-link validation is claimed.
- E6 assigns maintained concepts, historical material and the cumulative log to their respective owners and regular review triggers. The March 2027 deadline is removed. E2/E4/E7 are unchanged.
- Historical limitations for #590, #616, #675 and #682 remain explicit. #675's archive names the actual plan/final-verification sources and absence of steps.md, local full-E2E limitation, unconfirmed PR644 assumption and historical pending cleanup tracking. #615 preserves inherited acceptance limitations; #540/#560 link child verification without inventing separate acceptance documents.
- `git diff --check` passes. The later dedicated test agent still owns Help generation, JSON/ignore checks, complete reference/retention checks and final result recording. Their pending execution is not an additional plan-review finding.

## Governance wording observation

E6 names active *canonical* lifecycle/project evidence in its exception title even though canonical paths already satisfy the structure rules. Its body explains normal process ownership, so this review does not infer a newly granted structural exemption or a scope violation. Clarifying that these are retained normal-process artifacts, rather than structural deviations, would improve precision; it is not an additional blocking task.

## Applicable repository rules

New permanent records use `Docs/maintenance/`; retrospective indexes use the explicitly planned project archive; active lifecycle evidence uses the canonical branch path. No mass move or new product artifact is introduced. Existing historical exceptions E1–E7 are not otherwise broadened. Backup, migration, ownership and UI confirmation rules are unaffected because the change modifies documentation/tree metadata only.

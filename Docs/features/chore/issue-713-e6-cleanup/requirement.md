# Initial E6 documentation and metadata cleanup

## Requirement type

Repository maintenance following issue #713 and the owner's interview decisions of 21 December 2026. This is an initial cleanup, not a change to Lifecycle or project skills.

## Authority and baseline

- Owner decisions: https://github.com/martin-stromberg/FinanceManager/issues/713#issuecomment-7906143081.
- Branch: `chore/issue-713-e6-cleanup`; integration target: `staging`.
- Reported starting commit: `53dc9ab293a05850d6d91ad165e54b3280c59045`.
- Interview decisions supersede conflicting alternatives in the earlier approval proposal. The existing inventory is input to be refreshed, not proof that every task is complete.

## Required outcome

1. Remove unused root files `task.json`, `.task-init` and `refactoring-checklist.md`.
2. Remove `.vscode/mcp.json` from version control and ignore that exact local configuration path. Update the current MCP help to explain local creation, without assuming the repository still supplies the file or exposing credentials.
3. Keep `changes.log` and continue maintaining it through Lifecycle's `update-docs` step as the cumulative history since its introduction. Release notes separately describe changes relative to the current release version. Clarify AGENTS so its prohibition of additional parallel chronicles does not prohibit this explicitly approved distinction.
4. Preserve task Markdown files directly under `Docs/features/`.
5. Identify existing task working directories under `Docs/features/task…` and `Docs/projects/task…`. Remove directories only after demonstrating that their associated work is complete. Retain active or unresolved cases pending evidence, and list them with reasons in the permanent result.
6. Preserve historical evidence through Git history. Before removal, inventory repository references and recognizable issue/PR references. Adjust references remaining in the repository to durable commit-bound evidence when their targets are removed. Document the treatment of historical external links without rewriting historical discussions silently.
7. Preserve `Docs/planung/mcp-integration/` at its existing path as maintained concepts; relevant MCP changes must continue to update those concepts.
8. Update E6 in AGENTS in the same PR: remaining scope, purpose, responsible process and next regular review trigger for each retained constituent. Remove the artificial March 2027 deadline; perform the initial cleanup now and then use the regular review cycle.
9. Record the approved cleanup and its evidence in the canonical maintenance documentation. Use separate, reviewable commits and a PR against `staging`.

## Acceptance scenarios

### Approved obsolete metadata

Given the interview confirms no use of the two task metadata files and the root checklist, after cleanup they are absent from the tracked tree. References in retained current documentation accurately describe their removal or point to historical evidence.

### Private editor configuration

Given a developer needs MCP in VS Code, the repository does not track `.vscode/mcp.json`, Git ignores a locally created file at that path, and the help provides sufficient instructions for creating it locally. No embedded secret is introduced.

### Completed historical task

Given a task working directory whose completion is supported by checked evidence, after cleanup it is absent from the current tree. The permanent record identifies its prior path and preservation commit, and retained repository references continue to reach the intended historical evidence.

### Incomplete or uncertain task

Given completion cannot be demonstrated, its working directory remains intact. The cleanup report names the directory, evidence gap and regular review trigger. An unchecked todo alone is neither proof of completion nor proof that a merged task remains active.

### Preserved long-term material

Given direct task Markdown files, MCP concepts and the cumulative log exist before cleanup, their historical contents remain available at the same paths afterward. Newly appended documentation accurately distinguishes cumulative history from release-specific notes.

### Final governance state

Given cleanup and checks have completed, E6 describes the actual remaining exceptions and ownership, without a March 2027 deadline. The report distinguishes changes performed now from retained unresolved items. Only the repository has changed; skills and review automation have not.

## Scope boundaries confirmed in the interview

- Repository cleanup only: no fixes to Lifecycle/project skills and no new structure-check automation for #707.
- Preserve Help publishing inputs and avoid unrelated changes to E2, E4, E7, external packages, migration histories or base types.
- No blanket deletion of historical evidence; Git preservation and reference checks accompany approved cleanup.
- Other legacy names, such as `Docs/features/fix-security-450-461/`, are inventoried as existing exceptions; their names do not extend the approved removal scope automatically.
- No new arbitrary deadline or new parallel changelog.

## Open decisions

None requiring another owner decision at this point. Completion classification, precise file lists and reference repairs must be established by inventory and planning. Unresolved completion evidence results in retention, as explained and accepted during the interview.

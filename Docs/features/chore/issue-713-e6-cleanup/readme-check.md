# README check — issue #713

Status: Complete (Lifecycle step 12b), 21 December 2026.

Read `README.md`, `requirement.md` and `documentation.md`. The existing “Weitere Informationen” list linked only `CHANGELOG.md`; it did not explain the expressly approved distinction between cumulative Lifecycle history and release-specific notes.

Added two entries to that existing list: `changes.log` as the cumulative Lifecycle history since its introduction, and `Docs/RELEASE_NOTES.md` as changes relative to the current release version. Kept the existing changelog entry and all other README content. No new section, badge or general rewrite was necessary.

Direct verification: both added relative link targets exist; `git diff --check` passes. Inspected the README diff: exactly two added lines. This documentation-only change requires no application tests. Updated todo step 12b; no commit or subagent was created.

# Correction evidence — iteration 2

21 December 2026; branch `chore/issue-713-e6-cleanup`.

- R7-1: added the German counterpart to the existing English #713 entry under the first current `Neuerungen` section in `Docs/RELEASE_NOTES.md`. Both entries describe archived evidence of merged historical work, immutable Git links, obsolete task/editor metadata removal and local Git-ignored VS Code MCP configuration. Neither claims fresh historical acceptance.
- Removing exactly the inserted German entry and its blank separator reproduces the complete pre-correction release-note text byte-for-character at the decoded string level; no other release content changed.
- Clarified the nonblocking E6 observation by removing active canonical lifecycle/project evidence from the exception title in `AGENTS.md`. Its existing normal-process responsibility statement remains; no exception was added or broadened.
- `git diff --check -- AGENTS.md Docs/RELEASE_NOTES.md` passed. The first whole-working-tree check reported a new blank line at EOF in the lifecycle `todo.md:31`; removed only that trailing blank line on coordinator instruction. The subsequent whole-working-tree `git diff --check` passed.
- No product code, tests, other release content or commits were changed by this correction. Product tests are inapplicable to these documentation-only corrections.

# Targeted validation and acceptance — issue #713

Status: Keine Fehler (Passed). Independently executed 21 December 2026 by the fresh step-10 validation agent against `53dc9ab293a05850d6d91ad165e54b3280c59045`. These are current executions, not results inherited from historical task reports. Product UI, screenshots and application full suites are inapplicable to this documentation/tree/ignore change.

## Executed checks

| Check / command | Actual result |
|---|---|
| Batch `git ls-tree -r <baseline>` parsed into path/blob map; `Import-Csv` file-manifest and standalone-decisions | 381 + 21 = 402 original task blobs, zero mismatches |
| `git diff <baseline> --diff-filter=D --name-only`; `Compare-Object` against 402 rows plus four named metadata files | Exactly 406 deletions, zero set differences |
| Baseline enumerate direct `Docs/features/*tasks.md`, MCP concepts and fix-security files; `git diff <baseline> --name-only -- <exact paths>` | 15 / 13 / 18 files, zero changed paths in each group |
| Parse immutable blob URLs in permanent report and four archive indexes against batch tree map | Four indexes; 450 full-hash blob-link instances, zero missing Git objects |
| Compare normalized `git show <baseline>:changes.log` against current complete text suffix | Entire old log preserved as suffix |
| `git diff <baseline> --name-only --diff-filter=ACMRT` plus `git ls-files --others --exclude-standard` scope inspection | No product/tool/script/skill/workflow/asset/dependency changes; only approved documentation, AGENTS, ignore/log and metadata removals |
| `git diff --check <baseline>` | Exit 0 |
| `git check-ignore -v --no-index .vscode/mcp.json` | Exit 0, exact anchored `/.vscode/mcp.json` at .gitignore:468 |
| Same command for `.vscode/example.json` | Exit 1, sibling not ignored |
| `git ls-files --error-unmatch .vscode/mcp.json` | Expected exit 1, config not tracked; no real local config written |
| Extract both fenced JSON examples from MCP help and `ConvertFrom-Json` | Two valid examples; VS Code promptString input has password=true, placeholder URL and literal input-variable Authorization header; no real token |
| Relative Markdown target scan of 198 surviving tracked Markdown files; targeted scan of new report/indexes | Zero links to deleted targets; zero missing relative targets in new report/indexes. Two preexisting CI-CD links listed below |
| Inspect repaired development/CSP references and frozen UI-asset transcript with `rg -n 'task[-/]|task.json|\.task-init|refactoring-checklist|\.vscode/mcp.json'` | Current navigation uses full-hash blobs. Frozen HEAD output remains historical evidence with explicit preservation context; manifest rows, historical branches and removal/config explanations are intentional mentions, not current navigation |

Full-hash validation checks local Git objects, not HTTP availability or external issue discussion contents. No remote or historical functional acceptance is claimed. The working-tree comparisons include staged deletions and unstaged modifications; untracked archive/report additions were inspected explicitly.

## Real Help generation acceptance

Executed `dotnet run --no-restore --project tools/FinanceManager.HelpSearchIndexGenerator/FinanceManager.HelpSearchIndexGenerator.csproj --no-launch-profile -- Docs/help <TEMPoutput> de,en FinanceManager.Web/wwwroot/help`.

Initial execution exited 1 with NETSDK1004 because the tool's obj/project.assets.json was absent. Executed `dotnet restore tools/FinanceManager.HelpSearchIndexGenerator/FinanceManager.HelpSearchIndexGenerator.csproj`: exit 0. Repeated the exact generator command: exit 0. No dependency versions or source were changed.

Parsed generated de/search-index.json and en/search-index.json using ConvertFrom-Json: each has 13 documents and exactly one mcp-server entry with title MCP-Server. The unchanged generator currently emits the same German MCP excerpt in both indexes; this cleanup does not introduce that behavior. Verified all 101 help-assets.sha256 entries using Get-FileHash SHA256, resolving generated search indexes against TEMP output and static/document sources against the Web project: zero mismatches. Output stayed in TEMP; tool build outputs remain ignored.

## Preexisting findings and limits

CI-CD.md links to `.github/workflows/test.yml` and `.github/workflows/staging-to-master.yml`. Both targets are absent in the preservation tree too (`git cat-file -e <baseline>:<path>` exit 128 for each). These are preexisting broken links, unrelated to the cleanup; zero new broken navigation links were found in the checked scope. Git's known global-ignore access and LF/CRLF normalization warnings did not invalidate explicit repository checks.

No live MCP credentials, external connection, deployment or renewed historical E2E acceptance was needed. Original #590/#616/#675/#682 caveats remain in permanent archival evidence. No blocking finding requires iteration.

# Preimplementation list — authorized cleanup

This precise list documents the [owner interview authorization](https://github.com/martin-stromberg/FinanceManager/issues/713#issuecomment-7906143081), applied using merged-PR evidence. It does not request new approval or invent functional acceptance. Read [plan.md](plan.md) for ordering, safety, verification and explicit historical limits.

Preservation commit: `53dc9ab293a05850d6d91ad165e54b3280c59045`; target: `staging`.

## Directory removals — 36 directories, 381 tracked files

| Exact directory | Files | Merged PR |
|---|---:|---|
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage` | 6 | [#350](https://github.com/martin-stromberg/FinanceManager/pull/350) |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten` | 13 | [#591](https://github.com/martin-stromberg/FinanceManager/pull/591) |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl` | 13 | [#671](https://github.com/martin-stromberg/FinanceManager/pull/671) |
| `Docs/features/task/issue-1-cb94fe2798bd46b3-b83572b6ca290f03-nfa-usab-003-einheitliche-best` | 5 | [#378](https://github.com/martin-stromberg/FinanceManager/pull/378) |
| `Docs/features/task/issue-1-cb94fe2798bd46b3b83572b6ca290f03-nfa-usab-003-einheitliche-best` | 5 | [#378](https://github.com/martin-stromberg/FinanceManager/pull/378) |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge` | 7 | [#351](https://github.com/martin-stromberg/FinanceManager/pull/351) |
| `Docs/features/task/issue-406-7de2de9b679a4021-b6f3-ea939f184692-analyse-von-todeskreuz-und-wei` | 1 | [#436](https://github.com/martin-stromberg/FinanceManager/pull/436) |
| `Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei` | 3 | [#436](https://github.com/martin-stromberg/FinanceManager/pull/436) |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul` | 11 | [#495](https://github.com/martin-stromberg/FinanceManager/pull/495) |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte` | 34 | [#504](https://github.com/martin-stromberg/FinanceManager/pull/504) |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup` | 28 | [#505](https://github.com/martin-stromberg/FinanceManager/pull/505) |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht` | 14 | [#511](https://github.com/martin-stromberg/FinanceManager/pull/511) |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat` | 9 | [#537](https://github.com/martin-stromberg/FinanceManager/pull/537) |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet` | 9 | [#535](https://github.com/martin-stromberg/FinanceManager/pull/535) |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay` | 7 | [#545](https://github.com/martin-stromberg/FinanceManager/pull/545) |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration` | 6 | [#545](https://github.com/martin-stromberg/FinanceManager/pull/545) |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter` | 6 | [#545](https://github.com/martin-stromberg/FinanceManager/pull/545) |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz` | 8 | [#587](https://github.com/martin-stromberg/FinanceManager/pull/587) |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics` | 6 | [#587](https://github.com/martin-stromberg/FinanceManager/pull/587) |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert` | 6 | [#587](https://github.com/martin-stromberg/FinanceManager/pull/587) |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval` | 6 | [#587](https://github.com/martin-stromberg/FinanceManager/pull/587) |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b` | 5 | [#591](https://github.com/martin-stromberg/FinanceManager/pull/591) |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation` | 8 | [#619](https://github.com/martin-stromberg/FinanceManager/pull/619) |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter` | 7 | [#619](https://github.com/martin-stromberg/FinanceManager/pull/619) |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons` | 6 | [#619](https://github.com/martin-stromberg/FinanceManager/pull/619) |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern` | 7 | [#619](https://github.com/martin-stromberg/FinanceManager/pull/619) |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung` | 6 | [#619](https://github.com/martin-stromberg/FinanceManager/pull/619) |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen` | 9 | [#629](https://github.com/martin-stromberg/FinanceManager/pull/629) |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie` | 8 | [#629](https://github.com/martin-stromberg/FinanceManager/pull/629) |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout` | 8 | [#629](https://github.com/martin-stromberg/FinanceManager/pull/629) |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action` | 43 | [#690](https://github.com/martin-stromberg/FinanceManager/pull/690) |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von` | 27 | [#679](https://github.com/martin-stromberg/FinanceManager/pull/679) |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern` | 7 | [#545](https://github.com/martin-stromberg/FinanceManager/pull/545) |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we` | 8 | [#587](https://github.com/martin-stromberg/FinanceManager/pull/587) |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle` | 15 | [#629](https://github.com/martin-stromberg/FinanceManager/pull/629) |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle` | 14 | [#677](https://github.com/martin-stromberg/FinanceManager/pull/677) |

## Nested standalone removals — 21 files

| Exact file | Merged PR |
|---|---|
| `Docs/features/task/1782b0bc161b4806b1fcc5e756a81fef-csv-excel-export-im-kontoauszu-tasks.md` | [#438](https://github.com/martin-stromberg/FinanceManager/pull/438) |
| `Docs/features/task/893f55ec07bc440f8d906b4f0ef259a9-berichtsfilter-fuer-postenart-tasks.md` | [#546](https://github.com/martin-stromberg/FinanceManager/pull/546) |
| `Docs/features/task/8fe0b9cee72c42b7a287a1b7d0f81835-reparatur-des-kontoauszugimpor-tasks.md` | [#415](https://github.com/martin-stromberg/FinanceManager/pull/415) |
| `Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei-tasks.md` | [#436](https://github.com/martin-stromberg/FinanceManager/pull/436) |
| `Docs/features/task/issue-407-6649a26ae4f64584a4d63cb840b22d7d-bug-anhaenge-lassen-sich-nicht-tasks.md` | [#408](https://github.com/martin-stromberg/FinanceManager/pull/408) |
| `Docs/features/task/issue-440-c369169baecf4101a642aea9908a0a86-anmeldetoken-wird-waehrend-der-tasks.md` | [#441](https://github.com/martin-stromberg/FinanceManager/pull/441) |
| `Docs/features/task/issue-512-792bcd2ce213443da09c8fc1af79b660-dashboard-kachel-depotentwickl-tasks.md` | [#513](https://github.com/martin-stromberg/FinanceManager/pull/513) |
| `Docs/features/task/issue-530-6dab6e93f3f44d72a525ae3779e369c5-hochrechnung-fuer-posten-im-be-tasks.md` | [#532](https://github.com/martin-stromberg/FinanceManager/pull/532) |
| `Docs/features/task/issue-541-46e10511d26f483c98ea388f27436ac2-postenart-zinsen-tasks.md` | [#542](https://github.com/martin-stromberg/FinanceManager/pull/542) |
| `Docs/features/task/issue-558-ce44a555bc694e4783611de94b0638b6-installationsdokumentation-pru-tasks.md` | [#566](https://github.com/martin-stromberg/FinanceManager/pull/566) |
| `Docs/features/task/issue-559-621c44d4f058485e9906f3f18e8cfede-mcp-aktuellen-kurs-inkl-datum-tasks.md` | [#580](https://github.com/martin-stromberg/FinanceManager/pull/580) |
| `Docs/features/task/issue-588-92619fa847e2461ab57da4accbd6e357-update-fuer-den-updater-tasks.md` | [#589](https://github.com/martin-stromberg/FinanceManager/pull/589) |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b-tasks.md` | [#591](https://github.com/martin-stromberg/FinanceManager/pull/591) |
| `Docs/features/task/issue-616-9ef8b7ae7bb445478d2a3cccee591c51-fix-ux-der-datentabellen-verbe-tasks.md` | [#636](https://github.com/martin-stromberg/FinanceManager/pull/636) |
| `Docs/features/task/issue-620-cf29348040334c94a6dc91d09fe5a7a5-ux-der-bankkontodetailansicht-tasks.md` | [#633](https://github.com/martin-stromberg/FinanceManager/pull/633) |
| `Docs/features/task/issue-626-f1b0d7306f804f03ac3507b36d0c09dd-kreditkartenkonto-dokumentiere-tasks.md` | [#630](https://github.com/martin-stromberg/FinanceManager/pull/630) |
| `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri-tasks.md` | [#673](https://github.com/martin-stromberg/FinanceManager/pull/673) |
| `Docs/features/task/issue-658-ea71307f49c24bef8015ad1da28194ac-security-rate-limiting-auf-den-tasks.md` | [#678](https://github.com/martin-stromberg/FinanceManager/pull/678) |
| `Docs/features/task/issue-660-47cc4a33a5344bd49cef4b4453e6a2ab-security-autorisierung-fuer-hi-tasks.md` | [#695](https://github.com/martin-stromberg/FinanceManager/pull/695) |
| `Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l-tasks.md` | [#674](https://github.com/martin-stromberg/FinanceManager/pull/674) |
| `Docs/features/task/issue-682-b992db9af18a455196da51c3d1443398-feat-kontierung-bei-mehrdeutig-tasks.md` | [#700](https://github.com/martin-stromberg/FinanceManager/pull/700) |

## Separate obsolete metadata removals — four files

- `task.json`
- `.task-init`
- `refactoring-checklist.md`
- `.vscode/mcp.json`

## Preservation and associated edits

Retain 15 direct task Markdown files, 13 MCP concepts, 18 fix-security baseline files, active lifecycle evidence and cumulative changes.log. Explicit path/blob preservation is verified against the baseline. Fresh contradictory evidence means retain the exact case and document the gap, never broaden deletion.

Before project deletion create four canonical indexes: `Docs/projects/archiv/540-berichte-erweitern.md`, `560-mcp-portfolio.md`, `615-feature-bundle.md`, `675-maintenance-bundle.md`. Preserve source-derived dates, actual step evidence and inherited limitations. #675 lacks steps.md and retains original full-E2E limitation. #590 screenshot and #616 open tracking rows stay disclosed; #682 issue remains open despite merged PR700. Historical cleanup classification does not create acceptance.

Create `Docs/maintenance/documentation-metadata-cleanup-results.md`, carrying the permanent directory/standalone matrix and all 402 path/blob mappings below. Repair surviving references with full-hash links, including development upgrade matrix, CSP guide and frozen search output context. External comments remain untouched.

Update exact .gitignore rule `/.vscode/mcp.json`, existing MCP help for local creation, AGENTS root/E6 ownership and regular review triggers without March deadline, cumulative changes.log and established Docs/RELEASE_NOTES.md. README only if inspection finds an affected current reference. No new chronology, skills, structure automation or product/dependency changes.

## Exact task-file removal manifest — 402 files

| Exact file | Baseline blob |
|---|---|
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage/inventory.md` | `d847239820a1e6618500ca858b7c10baf2a9073b` |
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage/plan-check.md` | `db7281b53964757a58907a57e10574399e214984` |
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage/plan.md` | `8a2eabcf9345dd8391f3a76c7618213d76ff4005` |
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage/requirement.md` | `299b1095002a6179b5aa9abf8da3aa21fdc9accc` |
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage/review-code.md` | `9affa5c7687cc398d492b34529c10410fe195633` |
| `Docs/features/task-issue-348-b8396597df0a46229181bcc0c01891b0-kpi-daten-im-localstorage/todo.md` | `103bec9294779fb08d4ccf8a2fbde8f84f9f7509` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory.md` | `a3f7be85faf956159dfdcc7bb3b0370208f55789` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/e2e.md` | `d93a2f14a393f1aeafcaa94a8ec590c503710d08` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/local-run.md` | `6332fdff238b253221c0e8af2a44dd01a45156e1` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/styles.md` | `0ce4408fac45990f074d3b5b80a19053ec0fc5f3` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/test-results/e2e/test-results-e2e.trx` | `dc0bb81c0f31ee01f63a745cc92bcf331aaec16c` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/test-results/integration/test-results-integration.trx` | `a42d1c8c987b16605a299b76bff99292e9dc1010` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/test-results/unit/test-results-unit.trx` | `fd6d4e81f09e9f6d405c54f552edd4fc09a2fd83` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/tests.md` | `04eac8ab63ca25af971cb93e9c9c9ca743b04655` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/inventory/views.md` | `8116df296becf6b2dafd0670b42450988acd4504` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/plan-check.md` | `3aabdf47c2c878b0c8d33cdacd104d6c06ccb019` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/plan.md` | `a0c5741830ce2e26a234ed61ca819354804ca8a7` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/requirement.md` | `88a265850470eb4e66f381dad9864e11a7447085` |
| `Docs/features/task-issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten/todo.md` | `f7e3acc276ef8dfd69c9780a364f596e2d424677` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/inventory.md` | `371d0ba5c22908879a797baddb7433de5aa9eef7` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/license-check.md` | `8fcf22b44f808a07fe74a299a446971adcf10c7d` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/plan-check.1.md` | `3b085feeb57aca83f84e3a1c53e951a6e2e2a2af` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/plan-check.md` | `ddad9252f7fef3a5e3f7e6ea85d4d2802ad194cd` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/plan.md` | `7aaefc2e62c0aa10dd39e5344a8210f135bb2efb` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/requirement.md` | `7f7dcd9a28fe90cbde7cd8ef5271761d92e17b58` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/review-code.1.md` | `12829731369179d4dd96dabdf0887c3d8e13391d` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/review-code.md` | `43c6d58c1d8fae1606f9fd54d411d003c9277df7` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/review-usability.md` | `5588f789b57051ad77459b059ad14f2d1702e4e2` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/review.1.md` | `074a7157547e5ddd4971b6ebde28d70ea0af5d4f` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/review.md` | `f22246464e301d2ff8fc8d9adf76b8e8247cf56f` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/test-results.md` | `681d42c5aaa1bbf4af9fba40a6058a87f341e2c4` |
| `Docs/features/task-issue-652-19005dbca473420d965a9f7d494b191d-security-pbkdf2-iterationszahl/todo.md` | `31f304fa5e9ddddbe17966c5bbf78f341aadabda` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3-b83572b6ca290f03-nfa-usab-003-einheitliche-best/review-code.md` | `bf6631410d94df79023b37de0775d3e6fc6907e0` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3-b83572b6ca290f03-nfa-usab-003-einheitliche-best/review-usability.md` | `fa10e7e06d28127929a173e840da0aa2052b62ea` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3-b83572b6ca290f03-nfa-usab-003-einheitliche-best/review.md` | `b5a3515dbf4b60664ee0ab14c20fde6b11340216` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3-b83572b6ca290f03-nfa-usab-003-einheitliche-best/test-results.md` | `c472afa885588bd9716dad043a10e9c169dcffa5` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3-b83572b6ca290f03-nfa-usab-003-einheitliche-best/todo.md` | `4c8b2273ef6301cb7d7f4759c5abdb23a09a684c` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3b83572b6ca290f03-nfa-usab-003-einheitliche-best/inventory.md` | `10d367ad50543980374d724f258dabd56da513d5` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3b83572b6ca290f03-nfa-usab-003-einheitliche-best/plan-check.md` | `28dddd7d6e2fdfd0884fda3e681144cd04bc3285` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3b83572b6ca290f03-nfa-usab-003-einheitliche-best/plan.md` | `7117b2a1d64a23645ae1262d8547d5b3619c634c` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3b83572b6ca290f03-nfa-usab-003-einheitliche-best/requirement.md` | `5bc3139aaa0a106cbd23dea2c3881c7dcdbbc989` |
| `Docs/features/task/issue-1-cb94fe2798bd46b3b83572b6ca290f03-nfa-usab-003-einheitliche-best/todo.md` | `b06d5ab6ba2968a339713f41574f8d3f17e3dd89` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/inventory.md` | `e74c2a8eb75c51062632f0dca4b938580907a109` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/plan-check.md` | `febb793fb90d06ca8a6636dea19e2d9452c045da` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/plan.md` | `ec2ac8de042f3829e67c0f996482c96bd9fe1d46` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/requirement.md` | `1b8521791463010430142aca884685f9281e8a50` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/review-code.md` | `8a8d7d0689e909a1d549928098985cb5f1e200db` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/test-results.md` | `fa5971edd1769ce2b107587c7e1e8b1a7fa7f922` |
| `Docs/features/task/issue-349-c02f99639a7f41fa91dab7e9fee6c9e7-speichern-von-massenaenderunge/todo.md` | `13efc5a5948b0a6711a14f011bf2a2dd25d4c0af` |
| `Docs/features/task/issue-406-7de2de9b679a4021-b6f3-ea939f184692-analyse-von-todeskreuz-und-wei/review-usability.md` | `42a1bde904fd19e40a92af274074389616b8604c` |
| `Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei/review-code.md` | `4a71e19a236cf35c323b4cd1f6c018a423a82c16` |
| `Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei/review.md` | `be478731ff946012d57bf25eb994bc79befdbba7` |
| `Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei/test-results.md` | `45aaeaccb71175f0fc481ea9f4417a2f55048a81` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/continue.md` | `145b7b2277e37b894985257b251a8ed774ea94e5` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/inventory.md` | `70a96a53b1efaacc82942910a191bf50582fae14` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/inventory/tests.md` | `8ef57fd84aad5c10a5821d5b9d2512f59b31b7c3` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/plan-check.md` | `9ea1b278e455b45696073abed79a1d2f1ce85d3a` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/plan.md` | `57c256daa554d3192880a1cd2efcec56354feb02` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/requirement.md` | `ad273d3c19d725feefe7e3e1bfceb0360a22fb95` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/review-code.md` | `7150810fed76d107ac0007aec8eea2ec2649cae5` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/review-usability.md` | `c70d49fbf9d11b231c88579ae6005afd1c794f74` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/review.md` | `744da060fbb5a492ee8daaca3c5c777a8de70484` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/test-results.md` | `9d47585673b389678a19f40a20bf2282cd2d2d97` |
| `Docs/features/task/issue-492-b898a44234f44e3a8bd0070c8fcdbe29-sparplankonto-verknuepfung-mul/todo.md` | `3554c589d8d9884bf810ecdb021423c7d2634202` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/continue.md` | `0d328ceb971ca94165c7a7d321ba4e7d48e83ce6` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory.md` | `c550cbcb55c996e9a6bbf8cc20fe598956fed2a4` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/enums.md` | `ade2074c95d26c61d6480187bbd354ac9e0289f3` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/interfaces.md` | `7c6ae48dc13ab6f3d903199ebd7a5e118f580ec8` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/logic.md` | `f8ccf3a4b7e6d7a501b65f61c1adea44a498d5a0` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/models.md` | `5b51e6737b652b83aab6eafa7b2334c1faa70f5a` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/acceptance-bankaccount-card.png` | `2ed06a1b9416fc7c36d4cd97ba5cfdbd723c6ae8` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/acceptance-postings-card.png` | `470e6951ed304d74b9e9e89f6da4da17e280c45c` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/acceptance-savingsplan-card.png` | `9189215b43892ed44f2356f8ea22c4becda4ee76` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/baseline-e2e-tests.trx` | `44509a3700401b0696f67775c56f10bc2a64e333` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/baseline-integration-tests.trx` | `0f192fefc2dfffc36732c71a016bec72c4982e96` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/baseline-unit-tests.trx` | `8d67b5251abc2269a7b95b07c9bbfbf9ffab84aa` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/post-change-e2e-ribbonorder.trx` | `978e0d8d08e5388bb3e6baa67a876b56b444fef0` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/post-change-integration-tests.trx` | `c2cf6a1a2557c4b79275b4070532688c3d1cb515` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/test-results/post-change-unit-tests.trx` | `4f7873d3d7f18c352368828cf2da6722cc1fdeea` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/inventory/tests.md` | `a95f08ad5fae6b94dcdd8cf92e9928771b691254` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/plan-check.md` | `17a468980d9c9610312e348afb92f8de529817ba` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/plan.md` | `fcff625045f66277a757f988052c3cd26907c085` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/readme-check.md` | `198f331ce5f9860e3c9b2e68a4b43ebcf83a2dee` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/requirement.md` | `84683d8c58b4e7e7fa17148cee239c9d3bbcc8fa` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review-code.1.md` | `02b20c61aea1ed1639f57b13aa6b72de140be7dc` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review-code.2.md` | `13471ab22cc66a95473e619967060a70e8aeb6c0` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review-code.md` | `fbe74c6da1da75f82b3878706e2a757298480711` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review-usability.1.md` | `1a9be61631aa03da7875c2a9d8738af0d0802be2` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review-usability.2.md` | `f8d3dad27a61e8bafb170c2e4e5a7dbe93bb155f` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review-usability.md` | `ccaf0e58f974ab412f321a93a4966fe9aa0b7a6e` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/review.md` | `ba061995af4e1ebb6badd66f10930eb9f71b9110` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results.md` | `b18adfedc537d4c4bd3cae91383240e4d19f8b77` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results/e2e-tests.trx` | `fece00a7934ed1e347a119e7392d8eeac599b401` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results/integration-tests.trx` | `8b43125d6e8664ccd5caf6bef4d3f61a34f7ad8f` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results/iteration2-renamed-tests.trx` | `49d1a7e0e9fdf8d6a79d628a3853e2284ce18b3f` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results/unit-coverage.cobertura.xml` | `4bafbe217123747685c6bbf039e28bb4eacfae94` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/test-results/unit-tests.trx` | `11ebab652f3293503db2e6661518412896d7a955` |
| `Docs/features/task/issue-498-dd574583f8fe40a79651dc73562ca20f-ribbon-gruppierung-verknuepfte/todo.md` | `8c1dd00fdc90aabe8a3e07a7456b2ef2fa505e28` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/continue.md` | `d2d16c52388d7aa4a25d19e5938f9e8bd1eda7e3` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory.md` | `e6864817bb0c04318339e513ce493ef19f0338ea` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/enums.md` | `3c98b81b15257dbb503961031b7c20a9b1bff3c0` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/interfaces.md` | `c1fec961f26e8e3fcf12d8b911852c594eb729b2` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/logic.md` | `ab21273453dbf3f33b215e88e9abea7a24a98317` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/models.md` | `da40a889644cba9553064db4e7e6fb8252c90da7` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/test-results/e2e/test-results-e2e.trx` | `c8bb850fa6c5ce5b9e19d97bd023586433776de5` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/test-results/integration/test-results-integration.trx` | `7dcb7ac0d4968d4562803ee4de222d8caea78f1b` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/test-results/unit/test-results-unit.trx` | `17582339ea70a29d4190b5622d4a92baa21afb81` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/inventory/tests.md` | `f610ce2ca0ac1af443b54c8214dd2b7a19be0c30` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/plan-check.1.md` | `06dd077c3bc7cdfa08d86f59ce9054811f93b6da` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/plan-check.md` | `7bb79076bbda06555c6266c7288eeeda74e915c9` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/plan.md` | `8e7ae9dd2cbbcb35fe7a433507f753922f236ed7` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/requirement.md` | `cc828656f4f736993403e4ac2f3e91c313d503ba` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/review-code.1.md` | `dc750fd867048339d550cc1d3c3d535e2e7ccc53` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/review-code.md` | `68da3f6b61c4c106a28337a1adcf4a1dd1204d34` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/review-usability.1.md` | `5c0a4d16781d8dfb5ce4deb8e6575f4fd8c92fec` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/review-usability.md` | `95597156df6fc242399a043cd57e23c35108b8e5` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/review.md` | `501044f0b6cba9de44a00bca35e1628ae235b8e3` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results.md` | `b07a41249796edbdfe63146dad5948f122da29f9` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/e2e-linked/test-results-e2e-linked.trx` | `e4e7a5ea02e2a234bf2300725e75e48ef32f63a4` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/e2e-rerun/test-results-e2e-rerun.trx` | `d085b835d1b2976bba1fb2696ba14edb6a070662` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/e2e/test-results-e2e.trx` | `d8c9726182f83b0fdf68c5366f6462f8547288cb` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/integration/b71ed205-bde2-4862-8d50-286ebf722016.cobertura.xml` | `da086c2161a02aa7f10c2d0a3b75bff1367b31f6` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/integration/test-results-integration.trx` | `4a48fd113f36e06d6848764dbca8005884243a82` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/unit/f20db443-5111-4a05-a7d0-417e8f35fe40.cobertura.xml` | `7e0e49fe76858305fe6a14789bfd5aba94feccae` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/test-results/unit/test-results-unit.trx` | `0899ee0c4ef78b6c7228545ae961fa9ec485f749` |
| `Docs/features/task/issue-502-f67f552efe2144b18241b6cd392952ff-posten-karte-aktionen-der-grup/todo.md` | `8748180a4912bb146d1fc5e5a234abbdf3b54833` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/continue.md` | `7330d53fdc4073b1cdf965972a5083d2df466980` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/inventory.md` | `13205e88d1315e7c3a155af80aad0404d23d5e0c` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/inventory/aggregation-semantics.md` | `83e56f476140f4503026c1c7ad537fabd70d1623` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/inventory/dataflow.md` | `0086935a886b4159ca9118d69d47bcddc4de07c3` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/inventory/ui-and-tests.md` | `90e505ab27436aaffbb8bdf2ee970a95279028b4` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/manual-acceptance.md` | `3abd2e59470ad40c0e990496bb898772d2eb2825` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/plan.md` | `fddcbb82e057e9b81604579fbacec6509b96711b` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/requirement.md` | `2a0ca02c9f284081e2caa404a7b0ac77211fd271` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/review-code.1.md` | `b8a010f89cc3709ce9ca8e1d2b76aa7927ad7a60` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/review-code.md` | `2bd39ac0265563c591658d52b10138606978d062` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/review.1.md` | `4ec56be36accb3ee7b653e37e2466fc4d6b6d216` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/review.md` | `99c48761d321368a301261d2e7f5c011ed648ef7` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/test-results.md` | `b904d764777b9460e6454b830ac8862563b28d2f` |
| `Docs/features/task/issue-510-1a83242df1754b8398e1339f3e2f19e4-posteneinsicht-im-bericht/todo.md` | `1a24818c1e91490d93f2209a0c1a3020d249bf4e` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/inventory.md` | `946026eae6a4555fe594633a87af74406ac9da0c` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/plan.md` | `f1e4eed5fbdc315c83adfb49db8b658b02402476` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/requirement.md` | `d7c60ec61f2c63e3ba0a0914903bf7dd5c20c11d` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/review-code.md` | `4101befc3b38ee8b61e499482f7cda76b0a251f6` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/review-usability.md` | `078153a4c6e1e477710bba86645501dd42b60cb7` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/test-results.md` | `4dcaef9e0be36b581a0dfe46d3d3a63e8cd7d6ee` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/todo.md` | `6416e2560a5515c578043c5a44b9c05b8f1ec0fe` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/verification/home.png` | `68ee050e62fa072da08d847d7d3677228a2ddfa6` |
| `Docs/features/task/issue-533-428ee7293d444f488e3a59c55a62aa1a-sonderzeichen-werden-als-ersat/verification/reports.png` | `ad0962a21cf19a8f17505fff39bc8704d0c35fa4` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/inventory.md` | `53f38f5c447e833ee6100dd3b520a90a5cab2c5f` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/inventory/persistence-backup.md` | `3466ad28c8bf39921469a83a18dca555b001f43c` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/inventory/projection.md` | `443d62118fd908c18e2c26d93310cae2059e3d74` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/inventory/ui-api.md` | `34c43d179a5abafb68946627f8e7ec8a50dc87df` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/plan.md` | `9d5f575dd02bd561ce990c640e412b8389230b5f` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/requirement.md` | `0298e2af7ca37a8c9052092c9ac2b39a6b25bc29` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/review-code.md` | `0569fc50fadf53b926b29c19c1ba9b9247714b8a` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/test-results.md` | `7e796fbe2be00d1c38d9b36b384cffd866e430f5` |
| `Docs/features/task/issue-534-2b0dd12ba5f947289f5242312784ef24-hochrechnung-einzelne-erwartet/todo.md` | `4f045b0566c6ce13f139cd75b049f49ecb4949d9` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/inventory.md` | `d725dea7cc8474c97e1b9175f9aafaf03349ff56` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/plan-check.md` | `db95bb46e619eb2484a1f094f8d3bf3937250619` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/plan.md` | `be2d47741ddaf2f30e7021b0d171802100bbd818` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/requirement.md` | `787dd9e88912d606dda0f1d397d2bbaa8d07ddc3` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/review-code.md` | `b5454713b79a503025fb36405aa73ac0b2b42b69` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/test-results.md` | `ce9d7a7180212f7b1ac4b54382eebe245520dc35` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-1-hochrechnung-overlay/todo.md` | `6af43548c8407df89bc005d9a17be010cb6bfc4a` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration/plan-check.md` | `c6c7c45bdfaff7d523be602ff43a6d22bc53d93a` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration/plan.md` | `c12bd01f435734646141a8462d4258e91f639259` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration/requirement.md` | `33dc0d53392cfabc8dee05615a2b8b04337a0554` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration/review-code.md` | `bdcc343de11d310372d044cecb69349bff2388d8` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration/test-results.md` | `e939dfe1ce2714f3c6410f547864f890150286fa` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-2-diagramm-konfiguration/todo.md` | `141c534f49b16f67df47fc885984e0141d3c4c18` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter/plan-check.md` | `2143a80851f458c3260f8a6db1d409b04934b618` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter/plan.md` | `9a246076cb784692449599baed4983b0aba9bf2c` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter/requirement.md` | `f0492bc11e72cc588f80cc7492d5dc52bf00a70a` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter/review-code.md` | `9c6e58c1270c1237d1b1dfce1ad0fe03d29185a0` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter/test-results.md` | `84bd1ae5bbdd370f14a18e7fc4767f95268ff160` |
| `Docs/features/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern-schritt-3-bankpostenart-filter/todo.md` | `b2ad42913618b8ddd25c6f1b6b64a3c0edd406f7` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/inventory.md` | `c603d3a171fe8c472634718382d1402dad2174a8` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/plan-check.md` | `d7481a6df1636b45524089f429990773e7d87372` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/plan.md` | `4c42f3f68f7fc9e007f211f3a3e809db4fbddc74` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/requirement.md` | `a2262029f2fe1651ce587bcdc1fe96c0fa0ae5e9` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/review-code.md` | `6f6e52bc740fc81396ecbb584389f822a0a3ca37` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/review.md` | `2194690b84a9f55fed9b325b27c83ba0cf7b2153` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/test-results.md` | `e08ae92bcecc0b0373105c3e73d4b2491acf48ea` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-1-preisfehler-transparenz/todo.md` | `89979cedadfc19dced7e206f5f35687552c2b49b` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics/plan.md` | `1eb1c774db295d33624b069642e091e85d8f4cd7` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics/requirement.md` | `fa49b443746596a1c86b7dbdca3d63ba80a88dde` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics/review-code.md` | `70279132f5674b3947f85babfc890f0abf7908b3` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics/review.md` | `79ba8511e18522fdd375fe94c74273c43c2ad527` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics/test-results.md` | `bf56fd2681620d2f11d1c9293b6e0eb0a0f876a7` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-2-include-statistics/todo.md` | `26675fa6b33d72cbfdfe559ca4d497b7e9b97ded` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert/plan.md` | `0c9d8908fbedfbdade3b83933480c361e057ec62` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert/requirement.md` | `8ca3262c94e2c26ba7ddeb490b2688c3dcaa1928` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert/review-code.md` | `262d99cf5d062e43ac351cd1b976911794e489c3` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert/review.md` | `15b1556bfc378d01470a6ba0633c03a68d2facdc` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert/test-results.md` | `c87566020ee1c17a649ddb2e13993202d98ef563` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-3-eur-gegenwert/todo.md` | `3890a13e3169b0d33adf3dfd0a41cb532c215a8c` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval/plan.md` | `2a4d4b5d6d1b3530c21d8b624a69a2fea3994727` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval/requirement.md` | `af6be7746d16e10ead28f4d64cf536ebecfd6b13` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval/review-code.md` | `3f80b02c93dd227aea4be84402abc6a42c09f14c` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval/review.md` | `f9089c54b86ebb059e1f706196fc68ad65581f25` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval/test-results.md` | `c9e21e0fdba0a91379ec40e4cebb9a5d680263de` |
| `Docs/features/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we-schritt-4-granular-approval/todo.md` | `178013e29e983537fa7fab5ad1b5625c0af32f3e` |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b/plan.md` | `01ba93be78279e2d8c169d93e842b1e2671aa39d` |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b/requirement.md` | `ffc9bbac3e97ee59b27e35dd3228e48d4ab8d0cc` |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b/ribbon-inventory.md` | `04c4e201afe57f301b3614216dd169a59a6b1073` |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b/test-results.md` | `f523fc492a6e37269c3a8ab428de3df4d817da82` |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b/todo.md` | `6ab7586afb50c5ebabbbf823435501deaf099135` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/inventory.md` | `66b22913105d6a649fc53d46ff14a9066929de11` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/plan-check.md` | `152dc732337e72cad19e057b982f814d2823aa02` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/plan.md` | `c3b35b4e4123bcfba68f8825caa6907ef8899c12` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/requirement.md` | `b06ad71f9f02180448207e2373812103d3aa2ad0` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/review-code.md` | `c1d9b29077aee76182d8cd824ea16166a18b02c4` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/review-usability.md` | `8b9de041f240904bbb44d4670bb73f0b68ed34cf` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/review.md` | `2756637002dda1e13885badbaac1c92192ff07c7` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-1-back-navigation/todo.md` | `0f6c79645b95cdd0586ca31c95948a42db20d499` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/inventory.md` | `c7e8e11c9f3e4b0ed2a84f402ff60c43d3d1d333` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/plan-check.md` | `4caa2e4233804590e8f0ecbf6131a1f98b02ba4b` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/plan.md` | `5f1874b9281c64a3b9977af97f0fee69eb8e7efe` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/requirement.md` | `0a87cbf06241ce19151346501f78678a2118d71b` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/review-code.md` | `fb4ef5842be9ef53d665637de2922cc63aee8cc8` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/review-usability.md` | `3f5c9c3b1ac7eb653e9f330154a5175e8f95422a` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-2-listenfilter/review.md` | `36cef0e7f1b31b9d0482a47c9713d0f2331f1686` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons/inventory.md` | `9714bbd29a1da5f3d7fd116c1322a274791a0e1c` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons/plan-check.md` | `338deec0a98f6f6a7cec7d4468cd25e915717696` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons/plan.md` | `3d3fbdec41e943e01afe3ef75893931e6b45b52b` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons/requirement.md` | `4e03c041a37a195c23674fb88c6026eb5e6b9961` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons/review-code.md` | `c9f41d9b6da8ff126a6013cbedc9ac6a0b06b6f1` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-3-analyse-buttons/review-usability.md` | `b47b0b759ee685d07731ef4307e4cc354180c281` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/acceptance.md` | `45f2e05b18354fd9a82500dbc94450d673fcdd8c` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/inventory.md` | `2ad50679121950d6925fb0d158cc6b7bfa564564` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/plan-check.md` | `0fdf9b444f0b3c1a4b612b1aae0a6d797ef05d00` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/plan.md` | `c840fb65e03ed045bedc5a9cb47bf8401918ee8b` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/requirement.md` | `418dfdb34842c8011f4cdd9dd39325688ebbb9e6` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/review-code.md` | `01c11e32206a18b5502a7f2779098a809f8ab3d2` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-4-neu-aktionen-absichern/review-usability.md` | `cb949045fb39ac47d4a97d660529afb0a4a56dfe` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung/inventory.md` | `8746d6169108579722f780eab168b05e52f9efce` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung/plan-check.md` | `146c33dddac3a4e222a3d65167dda060f26c2cdc` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung/plan.md` | `2e4dd1e4f41af22ffe925344f8605acbd6ec0c77` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung/requirement.md` | `68afb1eecc314ca1aa8942d83f08856cdfa743f2` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung/review-code.md` | `3e4b596a943a1c9ae434ae406ab641cbd556587b` |
| `Docs/features/task/issue-614-29b2b395092048f2a48ecae3be9fff77-bugfix-projekt-schritt-5-chart-beschriftung/review-usability.md` | `d2914e321f788e7cfa9407cbba1b8fd471731b01` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/inventory.md` | `7012e08f01886bb88eda9516b3c90a381e6f2a9f` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/plan-check.md` | `a3d425aad5fc26ce6d4f46a68ce606fcb5960886` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/plan.md` | `224d374ae40a583ff33f6cfc74af8f4bb1a959c2` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/requirement.md` | `1ce744794ae2978a6a786628c8a751a2e10f8f74` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/review-code.md` | `214e2ee9f92909943db22f5cfd2cffbcd922ed99` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/review-usability.md` | `fe6e689ddf5e61af7a653a093a79d52288486162` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/review.md` | `be8441c7b3fcae7810b3df188f5f015d8655cc53` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/test-results.md` | `b6f6e13f7fde274c65376a67b88e5b5739317711` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-1-ansicht-gruppe-listen/todo.md` | `6a1383a09b914718f02c4efef8f4b375bbe603d1` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/inventory.md` | `b2b529888e5c32a0b9dfe4b595b56bdc27f12350` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/plan-check.md` | `58ff66905253c9fb45afc1d817418b4615209b25` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/plan.md` | `3db9ff738643ea318aef63cf8462e1f078356301` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/requirement.md` | `888a6f887b9fe8aad1ee60a62691a20947b060c1` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/review-code.md` | `0a2e36d3e32c9a01e886d3843851a8c33a46e3c7` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/review-usability.md` | `3afa2d5ef040d1e59d899f83756cd01e2b638d13` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/review.md` | `32b2e31c7b0c1ee15f43209bf75851608b23ac44` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-2-symbolupload-kategorie/test-results.md` | `3b693c4df008be2630f900eb55f20561c3d4ecb9` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/inventory.md` | `117a486b481ff7a4250cb9d65c2405d712206c45` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/plan-check.md` | `b66cf375f529067e69069bbaa54125c2f295acf8` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/plan.md` | `4da3f1e188fd9cd8239e09eaf12691fe4eaeb084` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/requirement.md` | `9aa33e6a280ad0cd2e4f121c4081ce37f7c9dac6` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/review-code.md` | `87b18e0dd65bd5d402152cc58065412215862999` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/review-usability.md` | `f4f0120fb0349c933a69f58ab5e895ef1f6233e0` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/review.md` | `652bfaa442768edd4b6f2cdb27f57b7bfd24b844` |
| `Docs/features/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle-schritt-3-hilfe-layout/test-results.md` | `3f0624ca7e712a95d399c555483a51f23577e959` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory.md` | `cc735b226b600d7671ed2081de581b57c2ce570c` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/dependabot.md` | `d116359baad103b2f61185fc54d8de18b4d73841` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/documentation.md` | `25de9c42459cd7488c13a5fe6749cd44060cdbf3` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/github-actions.md` | `6df469610b1421072d15361c47342dfce4ba0a7f` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/npm-playwright.md` | `4c07220f5372359e7caf2ef628321b4183a47084` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/querschnitt.md` | `05bd11ac85fa80e1eca90ac69760d2b49cf6ef75` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/security-scan.md` | `0aaee41ec1853d1f3ca9fe75892490e6b9ff7108` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-build-tests.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-restore.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-test-e2e-attempt-notes.md` | `6d89b92a465e475e2be7aa06fa5fdd50ef027e15` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-test-e2e-discovery.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-test-e2e-smoke.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-test-integration.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/dotnet-test-regular.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/e2e-smoke/test-results-e2e-smoke.trx` | `62dc739068bf2aac553d79cd3e9539b77a20511b` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/environment.txt` | `5c188fb4104512bd606f0b0866a74518e79a7c0a` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/gh-extension-list.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/integration/test-results-regular-integration.trx` | `91848f04d9d21e6ef2dfbe52609ba679d9f38fcf` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/node-release-version-tests.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/npm-audit-baseline.exitcode.txt` | `b61e701a67762970a3a935fa9ed115f42ae897c3` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/npm-audit-baseline.json` | `b632607e548c78d820e02023e8bc8464cd47c1c2` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/npm-audit-baseline.json.stderr` | `e69de29bb2d1d6434b8b29ae775ad8c2e48c5391` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/npm-audit-exact-baseline.exitcode.txt` | `b61e701a67762970a3a935fa9ed115f42ae897c3` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/npm-audit-json.exitcode.txt` | `eecede76737bb326fd6de8466530822205d738cb` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/npm-ci-dry-run.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/nuget-vulnerable-baseline.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/pr-648-state.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/pr-648-state.json` | `542a7f3d51a48f3db87dd028379b2016915e58fa` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/regular/test-results-regular-tests.trx` | `55db906696ddbb88ad4364ad4837d6f82cd8445d` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/test-results/yaml-syntax-validation.exitcode.txt` | `6c8dbb7517db7894371f81d8b66f3de371365eed` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/tests.md` | `c7673657225e8e0dd91fc4920a64156bca75220c` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/inventory/validation.md` | `fe3dfba3b56621efc05a114c0f0ab28f7ac4baa4` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/license-check.md` | `ab40df6c0a2e754f9e0585f3517b001ce4717590` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/plan-check.md` | `9b1c4174f87d5a5459f289aa3f0f92fdde0e02c5` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/plan.md` | `c76eae41d33f39d727cfe8f65cfd24159e07f3ea` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/requirement.md` | `9a01834c74f973aea9d2ca55084726309dcc6450` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/review-code.1.md` | `f45aa69a1920ec43208c89e00ea0bd2515e6267a` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/review-code.2.md` | `3bac04136650041ecec7fa317e7e6aca504eb250` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/review-code.md` | `13779bf6c03f995ac7f37817a0d17dc3b9fe4a40` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/review-usability.md` | `0e2bf93a0c2292b814125c1eede1b808f904df9e` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/review.md` | `8b108f28cdcc7b66759c81ea31e681e3dadcacf2` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/test-results.md` | `8d90769a4172457c8999a466430ae825f9760274` |
| `Docs/features/task/issue-662-319d56ea3f8441fd9538a027594e5386-security-npm-und-github-action/todo.md` | `9c3e569e24cd144647b6667d703f7908d28ab1be` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/final-evidence.md` | `6e544f1a0e08a027ba2c0ee7ce1023112c7377f9` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/implementation-notes-final.md` | `12dc66e69d1da31aa0151f8ce6b3f8594ed6c88a` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/implementation-notes-p0-p1.md` | `07de8c68b05b52c59e38f3db96131626b9f121da` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/implementation-notes-p10.md` | `2e70c46b5f7c3f746f713bb083c78cf67b833474` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/implementation-notes-p3.md` | `aa93637ae12fd564575a0ec7acb9a5ce9d9ae880` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory.md` | `f492fb21db7e1a7efb776e433ffc89ca099b14a4` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/build-test-abhaengigkeiten.md` | `e7cd2f205f2416cdf55c576d2fc0ffa05f4874cd` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/cluster.md` | `368ccc1df8c431ec409326579739b3dc5c398501` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/csp-und-nonce.md` | `bd2fb18eae7260b86cabc037576bd989a7293d7b` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/css-infrastruktur.md` | `a3e2b8b3ef4da5c3fd96a9ba207c5b8655cd98ed` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/e2e-und-browsermatrix.md` | `5aba195505c705b209653471ee439e6b13079deb` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/guard-und-baseline.md` | `7826cc00ae93a211e327046dcccb55997208727d` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/inline-artefakte.md` | `f85af305968703b69b062f2882469d415a020440` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/loadingbar.md` | `36020d160845e023b9c16ba081bc1aec7d9e6957` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/inventory/repoweite-funde.md` | `c2b1628a3ab95366be4455bf662eea94ac2c94f2` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/license-check.md` | `6914715f7879419d25b3d5713e4f9f5b49dec10d` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/plan-check.1.md` | `38d6864a8f234cbf3d20a57da2d3a011a5084df1` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/plan-check.2.md` | `3095354ca76bb5331e5bb3d86806cb88e5fe02af` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/plan-check.md` | `bec801253e3bd6576b4d0c6b2ce364e28fe18bff` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/plan.md` | `00ae30b31bd8123a6a9c41275debfeec6cac3da7` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/requirement.md` | `e61e2815387d70fd8ffcb39b07427d1552b4361a` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/review-code.md` | `de7f249d080c1d00be4cd6d15a384413ea8c16c6` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/review-usability.md` | `04b4e7ba4f6b45f087a14d3dd01145a8b34ebdd3` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/review.md` | `8e6fddb5f4ff5c2931be2eccda4c5a09366faa7b` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/todo.md` | `5063da8b436e1ce9417cef2487c4eb8063c76ce7` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/visual-comparison-final.md` | `7077c365ca8075633932ad9d4a3b36b2c5f0ad92` |
| `Docs/features/task/issue-672-74e51b308fa24b13b02e36663106090d-csp-style-src-vollstaendig-von/width-token-inventory.md` | `3d59bdcea2c6bbb193d8a08dfa5864064c288ed8` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/inventory.md` | `b94123d394a1de3685e090096298fad78737ee73` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/project-plan-check.md` | `1962b9fe5751bbd70d853218efb1f85ff1b13b81` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/project-plan.md` | `549b41b3a82fe07f2a8960951740fa4b845a8ac4` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/requirement.md` | `f779f366ffbdceb5be194fca6eed3aa5fcd05f37` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/status.html` | `ade04d8601e0cb91a82eb745405ab0927efa337d` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/steps.md` | `ecc8df2b13ad99c08ab81aa040f610b6b276b3a9` |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/todo.md` | `567d352a5958b7541e2cf62be8bce32c197011df` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/inventory.md` | `383984adec5901300a04076c81969795971c385d` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/project-plan-check.1.md` | `cfb8bc04876753913d9a37a61aa956c7971da346` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/project-plan-check.md` | `cc98094d7783df6eca37027258519821ad8ae712` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/project-plan.md` | `8821cc5930334e7eb7de8a8e7e6e597d872b924d` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/requirement.md` | `00535a1d8153b808972c02ef92f3d3da0e5c12c9` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/status.html` | `66cd2399c198b008fda8067194c831a4826bc7e9` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/steps.md` | `de01c617462e283f0686cbc6491a1ce1cf9c3d25` |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/todo.md` | `d9c010d87f8bf9d1d94fe091df2784151d5871ab` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/acceptance-schritt-1.md` | `1ae5cc9ede26f9d7ed26ba15c2a0995f9e4b76c4` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/acceptance-schritt-2.md` | `3a8431ad54c65b3a01395610c41d9b573ed75878` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/acceptance-schritt-3.md` | `46388767dd20d9f645a5bd6fbec423029e180efa` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory.md` | `7790c50ee4d48432d282fa60038ca06a17684061` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/hilfe-layout.md` | `b5042c4f9302c3b602be3783dd5ec05ac821420d` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/prozess-und-tests.md` | `b233a006ca3433dcaaa9c691ac37b0406e0d9f8d` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/ribbon-architektur.md` | `b77bea6b95d2b58b5832aed79848c77a5b4e72a6` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/inventory/symbol-upload.md` | `008f9165ef8121d9bd1a6b93ce941f0678bbb92e` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/project-plan-check.1.md` | `ea09e87db2ef0c0e178c9a5c52640a6ebc515ddd` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/project-plan-check.md` | `7d7231a58a7819e6bef9a001b244b681695d02a6` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/project-plan.md` | `74cabb03852dc3e3552edcab66be934c67c5a140` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/requirement.md` | `926485c58b7ec1afcbea29587c9e3c30481b458e` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/status.html` | `d32f6146469c1b4413711f83df6ecbde24129400` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/steps.md` | `09f99e45a60f0753b1605c01f02c824fde0e79cb` |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/todo.md` | `9d92184d742f82e7e3086c1e9b2dd77918891785` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/final-verification.md` | `9eb728fabe6610a75f192875eed4545ee9a760df` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/inventory.md` | `2acf32b817226c69b61e9eb1b1414caaa6d7888b` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/inventory/01-startup-programextensions.md` | `95df490f5006a13f264742406c3267ee3cae7b4f` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/inventory/02-migrations-schemapatcher.md` | `df2afa7076bdf47106cfecb33d64d476f1d28a43` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/inventory/03-dependencies.md` | `c1df752dfdfd7bc8f5573ad03312169782449f1a` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/plan-review.md` | `dee43186038b49099de21bee661aeba87dc7997c` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/project-plan.md` | `dcdf2108842785f2d66d92835867a21c5e8f15cd` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/requirement.md` | `353f20605cb00a15e9ace7fe6aaf644180138828` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/steps/01-sdk-pinning.md` | `444f1b96ab1f99842e0c01b786b31a9b281b2363` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/steps/02-programextensions.md` | `8513c9fa5ce1f50778922f85f8f6074765b8bdbf` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/steps/03-schemapatcher-recovery.md` | `5dd298893362b8101b85633bb95e58d28a41e35d` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/steps/04-06-dependencies.md` | `bd98f9e6e3d64e3eb269e3e1cd4a6dad41a42170` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/todo.md` | `973508f224a311d679e1f75bc04d1cdbc0c27afe` |
| `Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/upgrade-matrix.md` | `3acc4cd9c67c80448950db6b49f42786d422650b` |
| `Docs/features/task/1782b0bc161b4806b1fcc5e756a81fef-csv-excel-export-im-kontoauszu-tasks.md` | `b3d87ea100f1b80d83cee9e041255622ef2d4513` |
| `Docs/features/task/893f55ec07bc440f8d906b4f0ef259a9-berichtsfilter-fuer-postenart-tasks.md` | `93a3c6f916dfe7af1cc2e1daf1cd7b01237fe9e4` |
| `Docs/features/task/8fe0b9cee72c42b7a287a1b7d0f81835-reparatur-des-kontoauszugimpor-tasks.md` | `a484a576587526656e1ea7dff023e57d7685f8ee` |
| `Docs/features/task/issue-406-7de2de9b679a4021b6f3ea939f184692-analyse-von-todeskreuz-und-wei-tasks.md` | `1e9bc0babe41a1472514bbc27ee8327f95c734b0` |
| `Docs/features/task/issue-407-6649a26ae4f64584a4d63cb840b22d7d-bug-anhaenge-lassen-sich-nicht-tasks.md` | `dcebfec1e0f2b0dfb389a1b1ad1402512d01c419` |
| `Docs/features/task/issue-440-c369169baecf4101a642aea9908a0a86-anmeldetoken-wird-waehrend-der-tasks.md` | `edef27ad2ec949bf40d269ed4f8fafa933ad34b4` |
| `Docs/features/task/issue-512-792bcd2ce213443da09c8fc1af79b660-dashboard-kachel-depotentwickl-tasks.md` | `804c625dd798a6b618b6f95bcf172495bea89c25` |
| `Docs/features/task/issue-530-6dab6e93f3f44d72a525ae3779e369c5-hochrechnung-fuer-posten-im-be-tasks.md` | `5fd34660354d203c623ccfd54b95342ec23a8cdb` |
| `Docs/features/task/issue-541-46e10511d26f483c98ea388f27436ac2-postenart-zinsen-tasks.md` | `07e5a1ba40c7da160e6462027d4046066e425a3a` |
| `Docs/features/task/issue-558-ce44a555bc694e4783611de94b0638b6-installationsdokumentation-pru-tasks.md` | `2a3ffcc88e86d385b2f8b760c649267f37413a0a` |
| `Docs/features/task/issue-559-621c44d4f058485e9906f3f18e8cfede-mcp-aktuellen-kurs-inkl-datum-tasks.md` | `b50251598750c8124688e7c408cafddf5c130c8f` |
| `Docs/features/task/issue-588-92619fa847e2461ab57da4accbd6e357-update-fuer-den-updater-tasks.md` | `63a1c3f1737374480cbd6a4a54c45f05b687097a` |
| `Docs/features/task/issue-590-c1454f4ac23246f98840e1a8c7175f1e-design-ueberarbeiten-schritt-2-variante-b-tasks.md` | `54b5096cd81c952f5bc836a984fe7235f27de41b` |
| `Docs/features/task/issue-616-9ef8b7ae7bb445478d2a3cccee591c51-fix-ux-der-datentabellen-verbe-tasks.md` | `6cc8b8cfb906daa4991373441edd8a803bfd2924` |
| `Docs/features/task/issue-620-cf29348040334c94a6dc91d09fe5a7a5-ux-der-bankkontodetailansicht-tasks.md` | `33ced827d9393b3a641cbee16e1d6dfbaa3c2ece` |
| `Docs/features/task/issue-626-f1b0d7306f804f03ac3507b36d0c09dd-kreditkartenkonto-dokumentiere-tasks.md` | `96298ab3783d0450c73dd2035f35fd1343fefd01` |
| `Docs/features/task/issue-653-6b4b9cb75bc24dd591c80fed72bab11e-security-csp-gegen-inline-scri-tasks.md` | `94bdf9de096093515c065c02eede2990b63fba83` |
| `Docs/features/task/issue-658-ea71307f49c24bef8015ad1da28194ac-security-rate-limiting-auf-den-tasks.md` | `9236cf060cca22339aec7ec15d52c282dde88ee3` |
| `Docs/features/task/issue-660-47cc4a33a5344bd49cef4b4453e6a2ab-security-autorisierung-fuer-hi-tasks.md` | `e39247481e87a463975c3164f8965b87fccebb4d` |
| `Docs/features/task/issue-665-bcaa033f66fa4637ab559f9720276796-maintenance-fluentassertions-l-tasks.md` | `998c0b0eebcf2e52113267bf66d57e7f0e28a75e` |
| `Docs/features/task/issue-682-b992db9af18a455196da51c3d1443398-feat-kontierung-bei-mehrdeutig-tasks.md` | `4cec666bfde7af38c7561a884ddeeb2c0a3c2e44` |

# Historical project #675 — maintenance-bundle

Historical branch: `task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle`.
Merge date (not a newly established acceptance date): 12/08/2026 03:10:28; [PR #677](https://github.com/martin-stromberg/FinanceManager/pull/677).
Preservation commit: `53dc9ab293a05850d6d91ad165e54b3280c59045`.

## Original evidence

[final-verification.md](https://github.com/martin-stromberg/FinanceManager/blob/53dc9ab293a05850d6d91ad165e54b3280c59045/Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/final-verification.md) · [project-plan.md](https://github.com/martin-stromberg/FinanceManager/blob/53dc9ab293a05850d6d91ad165e54b3280c59045/Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/project-plan.md) · [todo.md](https://github.com/martin-stromberg/FinanceManager/blob/53dc9ab293a05850d6d91ad165e54b3280c59045/Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/todo.md) · [upgrade-matrix.md](https://github.com/martin-stromberg/FinanceManager/blob/53dc9ab293a05850d6d91ad165e54b3280c59045/Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/upgrade-matrix.md)

Retrieve with `git show 53dc9ab293a05850d6d91ad165e54b3280c59045:Docs/projects/task/issue-675-6199ee8ece17477898cd7c1e08733b0d-maintenance-bundle/project-plan.md`.

## Steps and verification

Source: original project-plan.md step headings; verification is documented in final-verification.md.

| Step | Evidence |
|---|---|
| Schritt 1: .NET SDK reproduzierbar pinnen (#663) | See historical final verification and todo |
| Schritt 2: `ProgramExtensions` in benannte Erweiterungsmodule entzerren (#666) | See historical final verification and todo |
| Schritt 3: Schema-Patches und historische Datenbanken in einen kontrollierten EF-/Recovery-Pfad überführen (#661) | See historical final verification and todo |
| Schritt 4: Ungenutzte Paketreferenzen entfernen und Logging-Option A umsetzen (#654) | See historical final verification and todo |
| Schritt 5: Legacy-ASP.NET-Core-2.3-Pakete durch geprüfte aktuelle Referenzform ersetzen (#656) | See historical final verification and todo |
| Schritt 6: Dependabot-Updates aus PR #643 und PR #644 integrieren | See historical final verification and todo |
| Schritt 7: Gesamtverifikation, Dokumentation und PR-Abschluss | See historical final verification and todo |

## Inherited limitations

Full E2E was not run locally; final-verification delegates it to PR CI. PR #644 was an explicitly documented assumption without subsequent express confirmation. Already lost pre-v1.20 settings cannot be reconstructed. Historical todo still leaves screenshot/cleanup/PR tracking unchecked. No steps.md exists; the table above is derived from project-plan.md, with todo.md and final-verification.md as status evidence.

## Retrospective

The associated task branch was merged. This compact index preserves discovery while removing obsolete working files; it does not reassess historical product behavior or complete new project gates. [Permanent cleanup record](../../maintenance/documentation-metadata-cleanup-results.md) lists every original file and blob.

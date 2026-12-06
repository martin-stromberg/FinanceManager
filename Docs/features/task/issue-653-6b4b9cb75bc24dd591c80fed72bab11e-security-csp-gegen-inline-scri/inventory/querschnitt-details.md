# Querschnittliche Detailfunde im Repository

Maschinell erzeugte Sicht über `*.razor`, `*.html`, `*.htm` und `*.js` ohne `bin/`, `obj/`, `node_modules/`, Testergebnisse und temporäre Arbeitsverzeichnisse. Mehrere gleiche Vorkommen in derselben Zeile sind mit einem Vorkommenszähler zusammengefasst; bei den einzeilig generierten HTML-Inventaren ist die Zeilenangabe ohnehin nur bedingt trennscharf. Einzelne JavaScript-Identifier wie `only =` wurden als Regex-Fehlpositive verworfen. Die Funde sind nicht alle produktive Anwendungsoberfläche: `Docs/design/**` enthält gespeicherte HTML-Inventare und Prototypen, `Docs/projects/**` Statusberichte, `scripts/**` Werkzeuge und Test-/Hilfsassets teils bewusste XSS-Testpayloads. Die produktive Webanwendung ist zusätzlich in [inline-artefakte.md](inline-artefakte.md) vollständig aufgeschlüsselt.

## Aggregat nach Datei

| Datei | Artefakte | Gesamt |
|---|---|---:|
| `Docs/design/inventory/html/desktop/card-account.html` | script-Element: 6, style-Attribut: 111, style-Element: 1 | 118 |
| `Docs/design/inventory/html/desktop/card-budget-category.html` | script-Element: 6, style-Attribut: 17, style-Element: 1 | 24 |
| `Docs/design/inventory/html/desktop/card-budget-purpose.html` | script-Element: 6, style-Attribut: 39, style-Element: 1 | 46 |
| `Docs/design/inventory/html/desktop/card-budget-rule.html` | script-Element: 6, style-Attribut: 26, style-Element: 1 | 33 |
| `Docs/design/inventory/html/desktop/card-contact-category.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/desktop/card-contact.html` | script-Element: 6, style-Attribut: 94, style-Element: 1 | 101 |
| `Docs/design/inventory/html/desktop/card-mcp-access-new.html` | script-Element: 6, style-Attribut: 5, style-Element: 1 | 12 |
| `Docs/design/inventory/html/desktop/card-mcp-access.html` | script-Element: 6, style-Attribut: 33, style-Element: 1 | 40 |
| `Docs/design/inventory/html/desktop/card-mcp-approvals.html` | script-Element: 6, style-Attribut: 7, style-Element: 1 | 14 |
| `Docs/design/inventory/html/desktop/card-mcp-audit.html` | script-Element: 6, style-Attribut: 7, style-Element: 1 | 14 |
| `Docs/design/inventory/html/desktop/card-mcp-security.html` | script-Element: 6, style-Attribut: 31, style-Element: 1 | 38 |
| `Docs/design/inventory/html/desktop/card-posting.html` | script-Element: 6, style-Attribut: 20, style-Element: 1 | 27 |
| `Docs/design/inventory/html/desktop/card-savings-plan-category.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/desktop/card-savings-plan.html` | script-Element: 6, style-Attribut: 122, style-Element: 1 | 129 |
| `Docs/design/inventory/html/desktop/card-security-category.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/desktop/card-security.html` | script-Element: 6, style-Attribut: 62, style-Element: 1 | 69 |
| `Docs/design/inventory/html/desktop/card-setup.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/desktop/card-statement-draft-entry.html` | script-Element: 6, style-Attribut: 37, style-Element: 1 | 44 |
| `Docs/design/inventory/html/desktop/card-statement-draft.html` | script-Element: 6, style-Attribut: 283, style-Element: 1 | 290 |
| `Docs/design/inventory/html/desktop/card-user.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/desktop/change-password.html` | script-Element: 6, style-Attribut: 8, style-Element: 1 | 15 |
| `Docs/design/inventory/html/desktop/error.html` | script-Element: 6, style-Attribut: 3, style-Element: 1 | 10 |
| `Docs/design/inventory/html/desktop/help-hub.html` | script-Element: 3, style-Attribut: 1 | 4 |
| `Docs/design/inventory/html/desktop/help-view.html` | script-Element: 3 | 3 |
| `Docs/design/inventory/html/desktop/home.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/desktop/legal.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/desktop/list-accounts.html` | script-Element: 6, style-Attribut: 61, style-Element: 1 | 68 |
| `Docs/design/inventory/html/desktop/list-budget-categories.html` | script-Element: 6, style-Attribut: 37, style-Element: 1 | 44 |
| `Docs/design/inventory/html/desktop/list-budget-purposes.html` | script-Element: 6, style-Attribut: 125, style-Element: 1 | 132 |
| `Docs/design/inventory/html/desktop/list-budget.html` | script-Element: 6, style-Attribut: 125, style-Element: 1 | 132 |
| `Docs/design/inventory/html/desktop/list-contacts-categories.html` | script-Element: 6, style-Attribut: 64, style-Element: 1 | 71 |
| `Docs/design/inventory/html/desktop/list-contacts.html` | script-Element: 6, style-Attribut: 201, style-Element: 1 | 208 |
| `Docs/design/inventory/html/desktop/list-mcp-accesses.html` | script-Element: 6, style-Attribut: 19, style-Element: 1 | 26 |
| `Docs/design/inventory/html/desktop/list-postings-account.html` | script-Element: 6, style-Attribut: 318, style-Element: 1 | 325 |
| `Docs/design/inventory/html/desktop/list-postings-contact.html` | script-Element: 6, style-Attribut: 282, style-Element: 1 | 289 |
| `Docs/design/inventory/html/desktop/list-postings-savings-plan.html` | script-Element: 6, style-Attribut: 294, style-Element: 1 | 301 |
| `Docs/design/inventory/html/desktop/list-postings-security.html` | script-Element: 6, style-Attribut: 55, style-Element: 1 | 62 |
| `Docs/design/inventory/html/desktop/list-savings-plans-categories.html` | script-Element: 6, style-Attribut: 24, style-Element: 1 | 31 |
| `Docs/design/inventory/html/desktop/list-savings-plans.html` | script-Element: 6, style-Attribut: 110, style-Element: 1 | 117 |
| `Docs/design/inventory/html/desktop/list-securities-categories.html` | script-Element: 6, style-Attribut: 23, style-Element: 1 | 30 |
| `Docs/design/inventory/html/desktop/list-securities-prices.html` | script-Element: 6, style-Attribut: 309, style-Element: 1 | 316 |
| `Docs/design/inventory/html/desktop/list-securities.html` | script-Element: 6, style-Attribut: 36, style-Element: 1 | 43 |
| `Docs/design/inventory/html/desktop/list-statement-drafts.html` | script-Element: 6, style-Attribut: 47, style-Element: 1 | 54 |
| `Docs/design/inventory/html/desktop/list-users.html` | script-Element: 6, style-Attribut: 19, style-Element: 1 | 26 |
| `Docs/design/inventory/html/desktop/login.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/desktop/overlay-budget-settings.html` | script-Element: 6, style-Attribut: 35, style-Element: 1 | 42 |
| `Docs/design/inventory/html/desktop/overlay-confirm-dialog.html` | script-Element: 6, style-Attribut: 96, style-Element: 1 | 103 |
| `Docs/design/inventory/html/desktop/overlay-dashboard-filters.html` | script-Element: 6, style-Attribut: 62, style-Element: 1 | 69 |
| `Docs/design/inventory/html/desktop/overlay-home-mass-import.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/desktop/overlay-mcp-access-wizard.html` | script-Element: 6, style-Attribut: 30, style-Element: 1 | 37 |
| `Docs/design/inventory/html/desktop/portfolio-analysis-report.html` | script-Element: 6, style-Attribut: 19, style-Element: 1 | 26 |
| `Docs/design/inventory/html/desktop/register.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/desktop/reports-budget.html` | script-Element: 6, style-Attribut: 20, style-Element: 1 | 27 |
| `Docs/design/inventory/html/desktop/reports-dashboard.html` | script-Element: 6, style-Attribut: 47, style-Element: 1 | 54 |
| `Docs/design/inventory/html/desktop/reports.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/desktop/security-performance-benchmark.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/desktop/security-performance-cashflows.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/desktop/security-performance-metrics.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/desktop/security-performance-overview.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/desktop/security-performance-timeseries.html` | script-Element: 6, style-Attribut: 30, style-Element: 1 | 37 |
| `Docs/design/inventory/html/desktop/security-performance.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/desktop/setup-section-01-profil.html` | script-Element: 6, style-Attribut: 14, style-Element: 1 | 21 |
| `Docs/design/inventory/html/desktop/setup-section-02-benachrichtigungen.html` | script-Element: 6, style-Attribut: 24, style-Element: 1 | 31 |
| `Docs/design/inventory/html/desktop/setup-section-03-kontoauszuege.html` | script-Element: 6, style-Attribut: 11, style-Element: 1 | 18 |
| `Docs/design/inventory/html/desktop/setup-section-04-anhaenge.html` | script-Element: 6, style-Attribut: 12, style-Element: 1 | 19 |
| `Docs/design/inventory/html/desktop/setup-section-05-sicherung.html` | script-Element: 6, style-Attribut: 14, style-Element: 1 | 21 |
| `Docs/design/inventory/html/desktop/setup-section-06-sicherheit.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/desktop/setup-section-07-security-txt.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/desktop/setup-section-08-well-known.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/desktop/setup-section-09-renditeanalyse.html` | script-Element: 6, style-Attribut: 10, style-Element: 1 | 17 |
| `Docs/design/inventory/html/mobile/card-account.html` | script-Element: 6, style-Attribut: 111, style-Element: 1 | 118 |
| `Docs/design/inventory/html/mobile/card-budget-category.html` | script-Element: 6, style-Attribut: 17, style-Element: 1 | 24 |
| `Docs/design/inventory/html/mobile/card-budget-purpose.html` | script-Element: 6, style-Attribut: 39, style-Element: 1 | 46 |
| `Docs/design/inventory/html/mobile/card-budget-rule.html` | script-Element: 6, style-Attribut: 26, style-Element: 1 | 33 |
| `Docs/design/inventory/html/mobile/card-contact-category.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/mobile/card-contact.html` | script-Element: 6, style-Attribut: 94, style-Element: 1 | 101 |
| `Docs/design/inventory/html/mobile/card-mcp-access-new.html` | script-Element: 6, style-Attribut: 5, style-Element: 1 | 12 |
| `Docs/design/inventory/html/mobile/card-mcp-access.html` | script-Element: 6, style-Attribut: 33, style-Element: 1 | 40 |
| `Docs/design/inventory/html/mobile/card-mcp-approvals.html` | script-Element: 6, style-Attribut: 7, style-Element: 1 | 14 |
| `Docs/design/inventory/html/mobile/card-mcp-audit.html` | script-Element: 6, style-Attribut: 7, style-Element: 1 | 14 |
| `Docs/design/inventory/html/mobile/card-mcp-security.html` | script-Element: 6, style-Attribut: 31, style-Element: 1 | 38 |
| `Docs/design/inventory/html/mobile/card-posting.html` | script-Element: 6, style-Attribut: 20, style-Element: 1 | 27 |
| `Docs/design/inventory/html/mobile/card-savings-plan-category.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/mobile/card-savings-plan.html` | script-Element: 6, style-Attribut: 122, style-Element: 1 | 129 |
| `Docs/design/inventory/html/mobile/card-security-category.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/mobile/card-security.html` | script-Element: 6, style-Attribut: 62, style-Element: 1 | 69 |
| `Docs/design/inventory/html/mobile/card-setup.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/mobile/card-statement-draft-entry.html` | script-Element: 6, style-Attribut: 37, style-Element: 1 | 44 |
| `Docs/design/inventory/html/mobile/card-statement-draft.html` | script-Element: 6, style-Attribut: 283, style-Element: 1 | 290 |
| `Docs/design/inventory/html/mobile/card-user.html` | script-Element: 6, style-Attribut: 16, style-Element: 1 | 23 |
| `Docs/design/inventory/html/mobile/change-password.html` | script-Element: 6, style-Attribut: 8, style-Element: 1 | 15 |
| `Docs/design/inventory/html/mobile/error.html` | script-Element: 6, style-Attribut: 3, style-Element: 1 | 10 |
| `Docs/design/inventory/html/mobile/help-hub.html` | script-Element: 3, style-Attribut: 1 | 4 |
| `Docs/design/inventory/html/mobile/help-view.html` | script-Element: 3 | 3 |
| `Docs/design/inventory/html/mobile/home.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/mobile/legal.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/mobile/list-accounts.html` | script-Element: 6, style-Attribut: 61, style-Element: 1 | 68 |
| `Docs/design/inventory/html/mobile/list-budget-categories.html` | script-Element: 6, style-Attribut: 37, style-Element: 1 | 44 |
| `Docs/design/inventory/html/mobile/list-budget-purposes.html` | script-Element: 6, style-Attribut: 125, style-Element: 1 | 132 |
| `Docs/design/inventory/html/mobile/list-budget.html` | script-Element: 6, style-Attribut: 125, style-Element: 1 | 132 |
| `Docs/design/inventory/html/mobile/list-contacts-categories.html` | script-Element: 6, style-Attribut: 64, style-Element: 1 | 71 |
| `Docs/design/inventory/html/mobile/list-contacts.html` | script-Element: 6, style-Attribut: 201, style-Element: 1 | 208 |
| `Docs/design/inventory/html/mobile/list-mcp-accesses.html` | script-Element: 6, style-Attribut: 19, style-Element: 1 | 26 |
| `Docs/design/inventory/html/mobile/list-postings-account.html` | script-Element: 6, style-Attribut: 318, style-Element: 1 | 325 |
| `Docs/design/inventory/html/mobile/list-postings-contact.html` | script-Element: 6, style-Attribut: 282, style-Element: 1 | 289 |
| `Docs/design/inventory/html/mobile/list-postings-savings-plan.html` | script-Element: 6, style-Attribut: 294, style-Element: 1 | 301 |
| `Docs/design/inventory/html/mobile/list-postings-security.html` | script-Element: 6, style-Attribut: 55, style-Element: 1 | 62 |
| `Docs/design/inventory/html/mobile/list-savings-plans-categories.html` | script-Element: 6, style-Attribut: 24, style-Element: 1 | 31 |
| `Docs/design/inventory/html/mobile/list-savings-plans.html` | script-Element: 6, style-Attribut: 110, style-Element: 1 | 117 |
| `Docs/design/inventory/html/mobile/list-securities-categories.html` | script-Element: 6, style-Attribut: 23, style-Element: 1 | 30 |
| `Docs/design/inventory/html/mobile/list-securities-prices.html` | script-Element: 6, style-Attribut: 309, style-Element: 1 | 316 |
| `Docs/design/inventory/html/mobile/list-securities.html` | script-Element: 6, style-Attribut: 36, style-Element: 1 | 43 |
| `Docs/design/inventory/html/mobile/list-statement-drafts.html` | script-Element: 6, style-Attribut: 47, style-Element: 1 | 54 |
| `Docs/design/inventory/html/mobile/list-users.html` | script-Element: 6, style-Attribut: 19, style-Element: 1 | 26 |
| `Docs/design/inventory/html/mobile/login.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/mobile/overlay-budget-settings.html` | script-Element: 6, style-Attribut: 35, style-Element: 1 | 42 |
| `Docs/design/inventory/html/mobile/overlay-confirm-dialog.html` | script-Element: 6, style-Attribut: 96, style-Element: 1 | 103 |
| `Docs/design/inventory/html/mobile/overlay-dashboard-filters.html` | script-Element: 6, style-Attribut: 62, style-Element: 1 | 69 |
| `Docs/design/inventory/html/mobile/overlay-home-mass-import.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/mobile/overlay-mcp-access-wizard.html` | script-Element: 6, style-Attribut: 30, style-Element: 1 | 37 |
| `Docs/design/inventory/html/mobile/portfolio-analysis-report.html` | script-Element: 6, style-Attribut: 19, style-Element: 1 | 26 |
| `Docs/design/inventory/html/mobile/register.html` | script-Element: 6, style-Attribut: 9, style-Element: 1 | 16 |
| `Docs/design/inventory/html/mobile/reports-budget.html` | script-Element: 6, style-Attribut: 20, style-Element: 1 | 27 |
| `Docs/design/inventory/html/mobile/reports-dashboard.html` | script-Element: 6, style-Attribut: 47, style-Element: 1 | 54 |
| `Docs/design/inventory/html/mobile/reports.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/mobile/security-performance-benchmark.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/mobile/security-performance-cashflows.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/mobile/security-performance-metrics.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/mobile/security-performance-overview.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/mobile/security-performance-timeseries.html` | script-Element: 6, style-Attribut: 30, style-Element: 1 | 37 |
| `Docs/design/inventory/html/mobile/security-performance.html` | script-Element: 6, style-Attribut: 4, style-Element: 1 | 11 |
| `Docs/design/inventory/html/mobile/setup-section-01-profil.html` | script-Element: 6, style-Attribut: 14, style-Element: 1 | 21 |
| `Docs/design/inventory/html/mobile/setup-section-02-benachrichtigungen.html` | script-Element: 6, style-Attribut: 24, style-Element: 1 | 31 |
| `Docs/design/inventory/html/mobile/setup-section-03-kontoauszuege.html` | script-Element: 6, style-Attribut: 11, style-Element: 1 | 18 |
| `Docs/design/inventory/html/mobile/setup-section-04-anhaenge.html` | script-Element: 6, style-Attribut: 12, style-Element: 1 | 19 |
| `Docs/design/inventory/html/mobile/setup-section-05-sicherung.html` | script-Element: 6, style-Attribut: 14, style-Element: 1 | 21 |
| `Docs/design/inventory/html/mobile/setup-section-06-sicherheit.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/mobile/setup-section-07-security-txt.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/mobile/setup-section-08-well-known.html` | script-Element: 6, style-Attribut: 6, style-Element: 1 | 13 |
| `Docs/design/inventory/html/mobile/setup-section-09-renditeanalyse.html` | script-Element: 6, style-Attribut: 10, style-Element: 1 | 17 |
| `Docs/design/proposals/variantA/desktop/card-account.html` | HTML-Inline-Eventhandler: 1, script-Element: 3, style-Attribut: 13, style-Element: 3 | 20 |
| `Docs/design/proposals/variantA/desktop/card-budget-category.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/card-budget-purpose.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/card-budget-rule.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/card-contact-category.html` | HTML-Inline-Eventhandler: 1, script-Element: 3, style-Attribut: 1, style-Element: 3 | 8 |
| `Docs/design/proposals/variantA/desktop/card-contact.html` | script-Element: 2, style-Attribut: 13, style-Element: 3 | 18 |
| `Docs/design/proposals/variantA/desktop/card-mcp-access-new.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/card-mcp-access.html` | HTML-Inline-Eventhandler: 5, script-Element: 3, style-Attribut: 12, style-Element: 3 | 23 |
| `Docs/design/proposals/variantA/desktop/card-mcp-approvals.html` | script-Element: 3, style-Attribut: 4, style-Element: 3 | 10 |
| `Docs/design/proposals/variantA/desktop/card-mcp-audit.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/card-mcp-security.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/card-posting.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantA/desktop/card-savings-plan-category.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/card-savings-plan.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/card-security-category.html` | script-Element: 3, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantA/desktop/card-security.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/card-setup.html` | HTML-Inline-Eventhandler: 5, script-Element: 3, style-Attribut: 2, style-Element: 3 | 13 |
| `Docs/design/proposals/variantA/desktop/card-statement-draft-entry.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/card-statement-draft.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/card-user.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/change-password.html` | HTML-Inline-Eventhandler: 9, script-Element: 4, style-Attribut: 2, style-Element: 3 | 18 |
| `Docs/design/proposals/variantA/desktop/error.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 4, style-Element: 3 | 10 |
| `Docs/design/proposals/variantA/desktop/help-hub.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/help-view.html` | HTML-Inline-Eventhandler: 2, script-Element: 3, style-Attribut: 1, style-Element: 3 | 9 |
| `Docs/design/proposals/variantA/desktop/home.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/legal.html` | HTML-Inline-Eventhandler: 2, script-Element: 2, style-Attribut: 3, style-Element: 3 | 10 |
| `Docs/design/proposals/variantA/desktop/list-accounts.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/list-budget-categories.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-budget-purposes.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/list-budget.html` | HTML-Inline-Eventhandler: 6, script-Element: 3, style-Attribut: 7, style-Element: 3 | 19 |
| `Docs/design/proposals/variantA/desktop/list-contacts-categories.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-contacts.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-mcp-accesses.html` | HTML-Inline-Eventhandler: 12, script-Element: 3, style-Attribut: 1, style-Element: 3 | 19 |
| `Docs/design/proposals/variantA/desktop/list-postings-account.html` | HTML-Inline-Eventhandler: 13, script-Element: 3, style-Attribut: 2, style-Element: 3 | 21 |
| `Docs/design/proposals/variantA/desktop/list-postings-contact.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-postings-savings-plan.html` | HTML-Inline-Eventhandler: 12, script-Element: 3, style-Attribut: 1, style-Element: 3 | 19 |
| `Docs/design/proposals/variantA/desktop/list-postings-security.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-savings-plans-categories.html` | script-Element: 2, style-Attribut: 7, style-Element: 3 | 12 |
| `Docs/design/proposals/variantA/desktop/list-savings-plans.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-securities-categories.html` | script-Element: 3, style-Attribut: 7, style-Element: 3 | 13 |
| `Docs/design/proposals/variantA/desktop/list-securities-prices.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-securities.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-statement-drafts.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/list-users.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/login.html` | HTML-Inline-Eventhandler: 6, script-Element: 3, style-Attribut: 8, style-Element: 3 | 20 |
| `Docs/design/proposals/variantA/desktop/overlay-budget-settings.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/overlay-confirm-dialog.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/overlay-dashboard-filters.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/overlay-home-mass-import.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/overlay-mcp-access-wizard.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/portfolio-analysis-report.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/register.html` | script-Element: 3, style-Attribut: 3, style-Element: 3 | 9 |
| `Docs/design/proposals/variantA/desktop/reports-budget.html` | script-Element: 3, style-Attribut: 22, style-Element: 3 | 28 |
| `Docs/design/proposals/variantA/desktop/reports-dashboard.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/reports.html` | script-Element: 3, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantA/desktop/security-performance-benchmark.html` | script-Element: 2, style-Attribut: 3, style-Element: 3 | 8 |
| `Docs/design/proposals/variantA/desktop/security-performance-cashflows.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/security-performance-metrics.html` | script-Element: 2, style-Attribut: 9, style-Element: 3 | 14 |
| `Docs/design/proposals/variantA/desktop/security-performance-overview.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/desktop/security-performance-timeseries.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/desktop/security-performance.html` | script-Element: 3, style-Attribut: 3, style-Element: 3 | 9 |
| `Docs/design/proposals/variantA/desktop/setup-sections.html` | HTML-Inline-Eventhandler: 4, script-Element: 3, style-Attribut: 2, style-Element: 3 | 12 |
| `Docs/design/proposals/variantA/mobile/card-account.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/mobile/card-setup.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantA/mobile/home.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantA/mobile/list-accounts.html` | script-Element: 3, style-Attribut: 5, style-Element: 3 | 11 |
| `Docs/design/proposals/variantA/mobile/login.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 4, style-Element: 3 | 10 |
| `Docs/design/proposals/variantA/mobile/reports-dashboard.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/card-account.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/card-budget-category.html` | HTML-Inline-Eventhandler: 1, script-Element: 2, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantB/desktop/card-budget-purpose.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/card-budget-rule.html` | script-Element: 2, style-Attribut: 3, style-Element: 3 | 8 |
| `Docs/design/proposals/variantB/desktop/card-contact-category.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/card-contact.html` | HTML-Inline-Eventhandler: 2, script-Element: 3, style-Attribut: 2, style-Element: 3 | 10 |
| `Docs/design/proposals/variantB/desktop/card-mcp-access-new.html` | HTML-Inline-Eventhandler: 1, script-Element: 3, style-Attribut: 2, style-Element: 3 | 9 |
| `Docs/design/proposals/variantB/desktop/card-mcp-access.html` | HTML-Inline-Eventhandler: 3, script-Element: 2, style-Attribut: 4, style-Element: 3 | 12 |
| `Docs/design/proposals/variantB/desktop/card-mcp-approvals.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/card-mcp-audit.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/card-mcp-security.html` | script-Element: 2, style-Attribut: 4, style-Element: 3 | 9 |
| `Docs/design/proposals/variantB/desktop/card-posting.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/card-savings-plan-category.html` | script-Element: 2, style-Attribut: 3, style-Element: 3 | 8 |
| `Docs/design/proposals/variantB/desktop/card-savings-plan.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/card-security-category.html` | HTML-Inline-Eventhandler: 2, script-Element: 2, style-Attribut: 20, style-Element: 3 | 27 |
| `Docs/design/proposals/variantB/desktop/card-security.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/card-setup.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/card-statement-draft-entry.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/card-statement-draft.html` | script-Element: 2, style-Attribut: 2, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/card-user.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/change-password.html` | HTML-Inline-Eventhandler: 6, script-Element: 3, style-Attribut: 1, style-Element: 3 | 13 |
| `Docs/design/proposals/variantB/desktop/error.html` | HTML-Inline-Eventhandler: 1, script-Element: 3, style-Attribut: 4, style-Element: 3 | 11 |
| `Docs/design/proposals/variantB/desktop/help-hub.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/help-view.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/home.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/legal.html` | script-Element: 2, style-Attribut: 4, style-Element: 3 | 9 |
| `Docs/design/proposals/variantB/desktop/list-accounts.html` | script-Element: 3, style-Attribut: 4, style-Element: 3 | 10 |
| `Docs/design/proposals/variantB/desktop/list-budget-categories.html` | HTML-Inline-Eventhandler: 12, script-Element: 3, style-Attribut: 1, style-Element: 3 | 19 |
| `Docs/design/proposals/variantB/desktop/list-budget-purposes.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/list-budget.html` | HTML-Inline-Eventhandler: 10, script-Element: 3, style-Attribut: 11, style-Element: 3 | 27 |
| `Docs/design/proposals/variantB/desktop/list-contacts-categories.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/list-contacts.html` | HTML-Inline-Eventhandler: 8, script-Element: 2, style-Attribut: 1, style-Element: 3 | 14 |
| `Docs/design/proposals/variantB/desktop/list-mcp-accesses.html` | HTML-Inline-Eventhandler: 14, script-Element: 3, style-Attribut: 1, style-Element: 3 | 21 |
| `Docs/design/proposals/variantB/desktop/list-postings-account.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/list-postings-contact.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/list-postings-savings-plan.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/list-postings-security.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/list-savings-plans-categories.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/list-savings-plans.html` | script-Element: 3, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantB/desktop/list-securities-categories.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/list-securities-prices.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/list-securities.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/list-statement-drafts.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/list-users.html` | HTML-Inline-Eventhandler: 12, script-Element: 3, style-Attribut: 1, style-Element: 3 | 19 |
| `Docs/design/proposals/variantB/desktop/login.html` | HTML-Inline-Eventhandler: 1, script-Element: 3, style-Attribut: 4, style-Element: 3 | 11 |
| `Docs/design/proposals/variantB/desktop/overlay-budget-settings.html` | script-Element: 4, style-Attribut: 5, style-Element: 3 | 12 |
| `Docs/design/proposals/variantB/desktop/overlay-confirm-dialog.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/overlay-dashboard-filters.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/overlay-home-mass-import.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/overlay-mcp-access-wizard.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/portfolio-analysis-report.html` | script-Element: 2, style-Attribut: 8, style-Element: 3 | 13 |
| `Docs/design/proposals/variantB/desktop/register.html` | HTML-Inline-Eventhandler: 1, script-Element: 3, style-Attribut: 5, style-Element: 3 | 12 |
| `Docs/design/proposals/variantB/desktop/reports-budget.html` | script-Element: 3, style-Attribut: 9, style-Element: 3 | 15 |
| `Docs/design/proposals/variantB/desktop/reports-dashboard.html` | script-Element: 3, style-Attribut: 13, style-Element: 3 | 19 |
| `Docs/design/proposals/variantB/desktop/reports.html` | script-Element: 2, style-Attribut: 5, style-Element: 3 | 10 |
| `Docs/design/proposals/variantB/desktop/security-performance-benchmark.html` | script-Element: 3, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantB/desktop/security-performance-cashflows.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/desktop/security-performance-metrics.html` | script-Element: 3, style-Attribut: 4, style-Element: 3 | 10 |
| `Docs/design/proposals/variantB/desktop/security-performance-overview.html` | script-Element: 3, style-Attribut: 5, style-Element: 3 | 11 |
| `Docs/design/proposals/variantB/desktop/security-performance-timeseries.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/design/proposals/variantB/desktop/security-performance.html` | script-Element: 2, style-Attribut: 5, style-Element: 3 | 10 |
| `Docs/design/proposals/variantB/desktop/setup-sections.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/mobile/card-account.html` | script-Element: 2, style-Attribut: 38, style-Element: 3 | 43 |
| `Docs/design/proposals/variantB/mobile/card-setup.html` | script-Element: 3, style-Attribut: 2, style-Element: 3 | 8 |
| `Docs/design/proposals/variantB/mobile/home.html` | script-Element: 2, style-Attribut: 1, style-Element: 3 | 6 |
| `Docs/design/proposals/variantB/mobile/list-accounts.html` | script-Element: 4, style-Attribut: 1, style-Element: 4 | 9 |
| `Docs/design/proposals/variantB/mobile/login.html` | HTML-Inline-Eventhandler: 2, script-Element: 3, style-Attribut: 3, style-Element: 3 | 11 |
| `Docs/design/proposals/variantB/mobile/reports-dashboard.html` | script-Element: 3, style-Attribut: 1, style-Element: 3 | 7 |
| `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/status.html` | style-Element: 1 | 1 |
| `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/status.html` | style-Attribut: 1, style-Element: 1 | 2 |
| `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/status.html` | style-Attribut: 1, style-Element: 1 | 2 |
| `FinanceManager.Web/Components/App.razor` | script-Element: 5 | 5 |
| `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Layout/MainLayout.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/BudgetReport.razor` | style-Attribut: 62 | 62 |
| `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor` | style-Attribut: 3 | 3 |
| `FinanceManager.Web/Components/Pages/CardPage.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Pages/ChangePassword.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Pages/ContactDetail.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Pages/GenericCardPage.razor` | style-Attribut: 17 | 17 |
| `FinanceManager.Web/Components/Pages/GenericListPage.razor` | style-Attribut: 23 | 23 |
| `FinanceManager.Web/Components/Pages/Home.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/ListPage.razor` | style-Attribut: 3 | 3 |
| `FinanceManager.Web/Components/Pages/Login.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Pages/Portfolio/PortfolioRiskCard.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Pages/Register.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/ReportDashboard.razor` | style-Attribut: 75 | 75 |
| `FinanceManager.Web/Components/Pages/Securities/TimeSeriesTab.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor` | style-Attribut: 7 | 7 |
| `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor` | style-Attribut: 10 | 10 |
| `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor` | style-Attribut: 11 | 11 |
| `FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor` | style-Attribut: 17 | 17 |
| `FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor` | style-Attribut: 5 | 5 |
| `FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor` | style-Attribut: 8 | 8 |
| `FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/AggregateBarChart.razor` | style-Attribut: 8 | 8 |
| `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor` | style-Attribut: 27 | 27 |
| `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor` | style-Attribut: 25 | 25 |
| `FinanceManager.Web/Components/Shared/ConfirmDialog.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/ContactMergePanel.razor` | style-Attribut: 11 | 11 |
| `FinanceManager.Web/Components/Shared/DonutChart.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/EmbeddedPanelHost.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor` | style-Attribut: 10 | 10 |
| `FinanceManager.Web/Components/Shared/MassBookingOptionsPanel.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/McpAccessCreateWizard.razor` | style-Attribut: 30 | 30 |
| `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor` | style-Attribut: 53 | 53 |
| `FinanceManager.Web/Components/Shared/McpApprovalsPanel.razor` | style-Attribut: 56 | 56 |
| `FinanceManager.Web/Components/Shared/McpAuditPanel.razor` | style-Attribut: 68 | 68 |
| `FinanceManager.Web/Components/Shared/McpRightsEditor.razor` | style-Attribut: 57 | 57 |
| `FinanceManager.Web/Components/Shared/McpSecurityOverviewPanel.razor` | style-Attribut: 33 | 33 |
| `FinanceManager.Web/Components/Shared/McpTokenDisplayPanel.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/MiniBarChart.razor` | style-Attribut: 3 | 3 |
| `FinanceManager.Web/Components/Shared/MonthlyBudgetKpi.razor` | style-Attribut: 10 | 10 |
| `FinanceManager.Web/Components/Shared/OverlayHost.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/PortfolioBarLineChart.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/PortfolioGroupedBarChart.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/PostingRulesPanel.razor` | style-Attribut: 20 | 20 |
| `FinanceManager.Web/Components/Shared/ReportKpiTile.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Shared/Ribbon.razor` | style-Attribut: 5 | 5 |
| `FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Shared/SavingsPlanLinkedAccountsPanel.razor` | style-Attribut: 15 | 15 |
| `FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/SetupPanel.razor` | style-Attribut: 1 | 1 |
| `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor` | style-Attribut: 4 | 4 |
| `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor` | style-Attribut: 2 | 2 |
| `FinanceManager.Web/Components/Shared/UploadStatus.razor` | style-Attribut: 9 | 9 |
| `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor` | style-Attribut: 8 | 8 |
| `FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor` | style-Attribut: 12 | 12 |
| `FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor` | style-Attribut: 12 | 12 |
| `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor` | style-Attribut: 18 | 18 |
| `FinanceManager.Web/wwwroot/js/attachments.js` | JavaScript CSSOM/style-Schreibzugriff: 2 | 2 |
| `FinanceManager.Web/wwwroot/js/financeManager.js` | JavaScript CSSOM/style-Schreibzugriff: 4 | 4 |
| `scripts/screenshots/fm-verify-iter5.js` | JavaScript CSSOM/style-Schreibzugriff: 2 | 2 |
| `scripts/screenshots/lib/app-harness.js` | script-Element: 1 | 1 |
| `scripts/screenshots/mcp-granular-shots.js` | script-Element: 1 | 1 |

## Zeilenfunde


### `Docs/design/inventory/html/desktop/card-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVmNl2vQ1wfwTE1GOi7YlB0xHjtpGv-kBkWX_PVGMU_BkwzaRsVQpCLviLL9a0Lc0VzaPEUp9_lkI` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7539b9d2d74e4ec8b2becc519e034409","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 163 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 164 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Bausparkonto" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;f` |
| 165 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="DE98500105170000112233" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5r` |
| 166 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Sparkonto</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Saldo</th>` |
| 167 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">4.628,02 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Symbol</th>` |
| 168 | style-Attribut | 7 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 169 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Musterbausparkasse" class="card-input" style=""></div></td></tr><tr><` |
| 170 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Keine"><option value="Keine" selected="">Keine</option><option value="Optional">Optional</option><option value="P` |
| 171 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="checkbox" checked="" class="card-input-checkbox" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;paddin` |
| 172 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="checkbox" class="card-input-checkbox" style=""></td></tr></tbody></table></div><div style="margin-top:1.25rem;"><div class="aggregate-` |
| 177 | style-Attribut | 39 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 179 | style-Attribut | 36 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-05-01: Betrag 200,0" title="01.05.2025 (200,00)" style="height:0px;"></div><div class="bar bar` |
| 187 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 188 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 189 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-budget-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVF5uGImVvpL7W2jRvezkTPT5jgRYevaZHivHA5wO-LYkZkumD5ZBYtyjeR53ud4FuU8_21tg-JNG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"b42adb2f1270464098599445b397ab53","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 148 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 149 | style-Attribut | 8 | `<td style="padding:.5rem .6rem;"><input value="Arbeit" class="card-input" style=""></td></tr></tbody></table></div><div class="card-embedded-list" style="margin-top:1.25rem;"><div` |
| 151 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><span style="opacity:.6;font-size:.75rem;">Keine Einträge</span></div></div></div><!--Blazor:{"prerenderId":"b42adb2f1270464098599445b397ab53"}--></d` |
| 157 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 158 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 159 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-budget-purpose.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU1W_Br4Q8Afg4wnqR7Tz9YuymAbsTUDuHtVRejf9TC_NoMM7JNMWLY0CMshXWYKVIQRxBMvaxHKq` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a612846dd4024fa2b9082d1e549a45f8","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 154 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 155 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Gehalt" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-we` |
| 156 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Kontakt"><option value="Kontakt" selected="">Kontakt</option><option value="Kontaktgruppe">Kontaktgruppe</option>` |
| 157 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Arbeitgeber GmbH" class="card-input" style=""></div></td></tr><tr><th` |
| 158 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Arbeit" class="card-input" style=""><button class="icon-btn" style="p` |
| 159 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Exakte Buchungen"><option value="Exakte Buchungen" selected="">Exakte Buchungen</option><option value="Gesamtbudg` |
| 160 | style-Attribut | 14 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr></tbody></table></div><div class="card-embedded-list" style="margin-top:1.25rem;"><div class=` |
| 162 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div></div></div><!--Blazor:{"prerenderId":"a612846dd4024fa2b9082d1e54` |
| 168 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 169 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 170 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-budget-rule.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWzPZFhnRSzGy045DWc3WA-I0ozugrodjnxz3Q2ICdXWQPBXMVLOB3uJQMFzDCTjaf0uDegnL0bdj` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"028c5c965c744637b5dc3b703543964e","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 147 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 148 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="3642,5" class="card-input numeric" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem` |
| 149 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Monatlich"><option value="Monatlich" selected="">Monatlich</option><option value="Quartalsweise">Quartalsweise</o` |
| 150 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Start</th>` |
| 151 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="date" value="2024-12-01" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5r` |
| 152 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="date" value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;f` |
| 153 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9r` |
| 154 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><input type="checkbox" class="card-input-checkbox" style=""></td></tr></tbody></table></div></div><!--Blazor:{"prerenderId":"028c5c965c744637b5dc3b` |
| 160 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 161 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 162 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-contact-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWu1T9BeFSp2MhGwF-1c0edX94eBpVsQ3fm-QQa-0-QtfY_1-Do4p8VlE3H_0Y9h4X_xAgLN-9aWH` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"d94f95cd3cb549caa7aaacc0987d673e","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 142 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 143 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Arbeit" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-we` |
| 144 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 150 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 151 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 152 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWsiFbjHwsTEl86ZXhmco9Uv28qqtsXvwoYnEzQ4dPrvEv-w_VffbOW68au7okn_wDkAcWMofj9HW` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"cea27ca8908147bf8a828c6de99c2009","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 151 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 152 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Adeka" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-wei` |
| 153 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Unternehmen"><option value="Benutzer">Benutzer</option><option value="Bank">Bank</option><option value="Person">P` |
| 154 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Supermärkte &amp; Einzelhandel" class="card-input" style=""></div></t` |
| 155 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 156 | style-Attribut | 7 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 157 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Nein"><option value="Ja">Ja</option><option value="Nein" selected="">Nein</option></select></td></tr></tbody></ta` |
| 159 | style-Attribut | 2 | `<div style="display:flex;gap:.5rem;align-items:center;margin-bottom:.75rem;"><input value="" placeholder="Neuer Alias" style="flex: 1 1 0%; min-width: 12rem; padding: 0.45rem; bord` |
| 160 | style-Attribut | 2 | `<button class="btn">Alias hinzufügen</button></div><div style="opacity:.7;">Keine</div></div></div></div><div style="margin-top:1.25rem;"><div class="aggregate-chart-wrapper"><h4 c` |
| 165 | style-Attribut | 31 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 167 | style-Attribut | 28 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-01-01: Betrag -54,04" title="01.01.2025 (-54,04)" style="height:29px;"></div><div class="bar b` |
| 175 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 176 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 177 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-mcp-access-new.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXS47KPE_EdTkYn3y6NIOZ7sOmNuXAE_S8yw5h-cTZFp8toXudEqJZbK08pFIjqZ26ZgUBfhV9fB7` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7d7953ce05a047dca7a6d81363343668","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 140 | style-Attribut | 1 | `<div class="error-msg" style="color:#e66;margin:.5rem 0;padding:.5rem;border:1px solid rgba(230,102,102,.2);background:rgba(230,102,102,.04);border-radius:4px;">Nicht gefunden.</di` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-mcp-access.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWIeqQUD1E1D-UE-n7xX3h4-qeBZVIJl1qUurCGCUjiuBsfnL9GcvgJ_SDs_-zsGkLu9W00CMhPSP` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7cca2064e24744af951a126e23dbe308","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 140 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 141 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Beschreibung</th>` |
| 142 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Wofür wird dieser Zugang verwendet (wel` |
| 143 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">EnumType_McpAccessLevel_</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Genehmigungsmod` |
| 144 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;">EnumType_McpApprovalMode_</td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Einzeln genehm` |
| 145 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Optional. Nach diesem Zeitpunkt wird da` |
| 146 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Optional: kommagetrennte Liste von IP-A` |
| 147 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Zuletzt genutzt</th>` |
| 148 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">nie</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Token ausgestellt</th>` |
| 149 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">-</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Erstellt</th>` |
| 150 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;">-</td></tr></tbody></table></div><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="KI-Zug` |
| 156 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 157 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 158 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-mcp-approvals.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXSBl4EcA9pk2Ulw4NG1pX3ixHwN8BmPXZHsk-9rj8HGstUW0xDEP6NHOT89LtzZ7VBaNq6Sv_-2H` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"5c6567cd4bf14db39c70af8d8631cf6a","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 141 | style-Attribut | 3 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="McpApprovalsPanel"><div class="mcp-approvals" style="display:flex;flex-d` |
| 147 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 148 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 149 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-mcp-audit.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXlbYLL2TR12d1gdfr7lAdBnt8rJRyhS7A438AbBSWqgWm_gih2wHssUmkITzusSdDG-gmPeABkLh` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"b9613a60f41a4de88cd045baa1711d45","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 141 | style-Attribut | 3 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="McpAuditPanel"><div class="mcp-audit" style="display:flex;flex-direction` |
| 147 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 148 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 149 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-mcp-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWkLdwOXOPgeokHvz_Six_A13uGnzgLFV-TMYy3U-_S9IRIFs3nzPKLoowbaLn3GwbQBVhEcnGxym` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"3dc6da4cd01b4c1aab1431c651aae5ff","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 141 | style-Attribut | 4 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="McpSecurityOverviewPanel"><div class="mcp-security" style="display:flex;` |
| 142 | style-Attribut | 3 | `<div style="display:flex;flex-direction:column;gap:.5rem;"><label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;"><input type="checkbox" style="">` |
| 144 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">Aktiviert den /mcp-Endpunkt. Ist der Schalter aus, werden alle MCP-Aufrufe mit 503 abgelehnt.</small></span></label>` |
| 145 | style-Attribut | 2 | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;"><input type="checkbox" style="">` |
| 147 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">Erlaubt schreibende und genehmigungspflichtige Werkzeuge. Lesende und vorschlagende Werkzeuge bleiben davon unberührt.</small></spa` |
| 149 | style-Attribut | 3 | `<div style="font-size:.85rem;color:var(--muted);margin-top:.4rem;">Die Schalter sind datenbankgespeichert und wirken sofort — der Schreibzugriff ist ein separater Opt-in-Schalter.<` |
| 150 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1rem;"><span>Zugänge: <b>1</b> (1 aktiv)</span>` |
| 155 | style-Attribut | 4 | `<span>Fehlgeschlagene Aufrufe: <b>0</b></span></div></section><section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;"><h4 st` |
| 156 | style-Attribut | 1 | `<th style="text-align:left;">Besitzer</th>` |
| 157 | style-Attribut | 1 | `<th style="text-align:left;">Freigabestufe</th>` |
| 158 | style-Attribut | 1 | `<th style="text-align:left;">Status</th>` |
| 159 | style-Attribut | 1 | `<th style="text-align:left;">Zuletzt genutzt</th>` |
| 160 | style-Attribut | 1 | `<th style="text-align:left;">Offen</th></tr></thead>` |
| 166 | style-Attribut | 3 | `<td>—</td></tr></tbody></table></section><section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;"><h4 style="margin:0 0 .5rem` |
| 172 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 173 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 174 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-posting.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV1d9PJMCYZdPXkDgktchMfIeOP2gjzZWvRRz3HxVRbV2LhXg2wWUGvqBOw9hVEEsZOvWYOVOosQ1` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"5b5488ca79444af0b5de8265bd03f4f8","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 154 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 155 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">01.10.2026</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Valuta</th>` |
| 156 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">01.10.2026</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Betrag</th>` |
| 157 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">200,00 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Art</th>` |
| 158 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Bank</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Empfänger</th>` |
| 159 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Verwendungszweck</th>` |
| 160 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Bauspareinlage</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Beschreibung</th>` |
| 161 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;"></td></tr></tbody></table></div></div><!--Blazor:{"prerenderId":"5b5488ca79444af0b5de8265bd03f4f8"}--></div></main>` |
| 167 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 168 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 169 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-savings-plan-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV3iMIzkySe6f4kMEuVmaUBg9BsVMjcvP3eEcCLQVhgO3ykT5fXoZ-THKajN3j2K0CvesvHbPZmm3` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"cf89d9e11c824bc19bf998ba6d2be9bd","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 142 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 143 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Wiederkehrende Ausgaben" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5` |
| 144 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 150 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 151 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 152 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX-4pJn0lTyfJN9D1_Ep4FvfQm5_FYNMGG4U9GgMx9J9zfChwongEtYbT_v6-DFE1ZvITE3RoZezH` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"633dbfa7d71746798c50ccaa0de04993","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 165 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 166 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Auto" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weig` |
| 167 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Anlage" class="card-input" style=""><button class="icon-btn" style="p` |
| 168 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Einmalig"><option value="Einmalig" selected="">Einmalig</option><option value="Wiederkehrend">Wiederkehrend</opti` |
| 169 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="14000,0" class="card-input numeric" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6re` |
| 170 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="date" value="2036-07-06" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5r` |
| 171 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">1.610,00 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Restbetrag</th>` |
| 172 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">12.390,00 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Benötigter Monatsbetrag</th>` |
| 173 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">106,81 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Vertragsnummer</th>` |
| 174 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 175 | style-Attribut | 9 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 176 | style-Attribut | 1 | `<button type="button" class="icon-btn small" style="margin-left:.5rem;vertical-align:middle;" title="Wozu dient die Verknüpfung?"><svg><use href="icons/sprite.svg#info"></use></svg` |
| 177 | style-Attribut | 2 | `<tbody><tr><td colspan="3" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">Keine Konten verknüpft. Der Saldo wird aus den Plan-Buchungen berechnet.</td></tr><tr><` |
| 178 | style-Attribut | 3 | `<td colspan="2" style="padding:.5rem .6rem;text-align:right;white-space:nowrap;"><button class="btn btn-sm btn-primary" style="font-size:.8rem;padding:.2rem .6rem;" disabled="">Ver` |
| 183 | style-Attribut | 39 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 185 | style-Attribut | 36 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-05-01: Betrag 70,0" title="01.05.2025 (70,00)" style="height:0px;"></div><div class="bar bar-n` |
| 193 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 194 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 195 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-security-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX8QmMCb83GUTNkwxLplikLTl9FJtDeiAGLl4fT9gF3trIYIB3m8wbk6UUdmRBHaKi-EpBxc9u4D0` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a30598e5b93b4876aca0232ce0058b61","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 142 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 143 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Aktien" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-we` |
| 144 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 150 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 151 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 152 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUAbamN_PSbtTZ7fJT_SgmTKfiebyge0FxNxXYdoDYx9fKsv3ZleYL6T8MshqaU6YapkHCCRgD8o9` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7299d1c0e8794b75af426ba4a60e32f4","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 155 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 156 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Inländische Post AG" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem` |
| 157 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="DE0001112026" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;f` |
| 158 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 159 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="EUR" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weigh` |
| 160 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Aktien" class="card-input" style=""></div></td></tr><tr><th style="wi` |
| 161 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 162 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="DE" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight` |
| 163 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Logistik" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-` |
| 164 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 195 | style-Attribut | 1 | `<div style="margin-top:1.25rem;"><div class="aggregate-chart-wrapper"><h4 class="chart-title">Bewegungen</h4><div class="interval-selector"><label class="lbl-int">Intervall:</label` |
| 200 | style-Attribut | 13 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 202 | style-Attribut | 10 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-05-01: Betrag -3343,66" title="01.05.2025 (-3.343,66)" style="height:90px;"></div><div class="` |
| 210 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 211 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 212 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-setup.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVU8KiLUd-32gzjhjHenBpZa7bBSdzyfv3ZzqdUDobR6uRyWrKS0UCoOkWqWjh3eggssUqE8V6lKm` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"9ba8276003ea48209357bd19bf47f502","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 170 | style-Attribut | 2 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><div class="setup-panel" role="region" aria-label="Einste` |
| 188 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 189 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 190 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-statement-draft-entry.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWirUxKjNQEs3hfYyF6CPqZnuoqL-_hexzByWcMU4MHW8WeSlRYk0DiElxLxABxT40XFvu2DMGYRn` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"48171b847a864a25945dca065abf88a5","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 167 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 168 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">02.11.2026</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Valuta</th>` |
| 169 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Betrag</th>` |
| 170 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">-5,22 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Buchungsbeschreibung</th>` |
| 171 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Empfänger</th>` |
| 172 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Verwendungszweck</th>` |
| 173 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Rückstellung Hausratversicherung</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Angekün` |
| 174 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Nein</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Status</th>` |
| 175 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Kontiert</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Kontakt</th>` |
| 176 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="demomwvmokky" class="card-input" style=""><button class="icon-btn" st` |
| 177 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Hausratversicherung" class="card-input" style=""><button class="icon-` |
| 178 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="checkbox" class="card-input-checkbox" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6r` |
| 179 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Ausgang"><option value="Eingang">Eingang</option><option value="Ausgang" selected="">Ausgang</option><option valu` |
| 185 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 186 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 187 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-statement-draft.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVdxy35UGSh97RKUzlxlH1KbKDejcPrtqbGe26rifzmvBurZ7yC8img34UAPaIMniZ5g_2RezmtN9` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"1a2c165610ac479c837462deff084389","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 180 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 181 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Girokonto (DE12500105170648489890)" class="card-input" style=""><butt` |
| 182 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Girokonto-2026-11.csv</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Beschreibung</th>` |
| 183 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Girokonto-2026-11</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Status</th>` |
| 184 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Draft</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Vorläufig</th>` |
| 185 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Einträge</th>` |
| 186 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">19 (19)</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Summe der Einträge</th>` |
| 187 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;">-1.573,38 ¤</td></tr></tbody></table></div><div class="card-embedded-list" style="margin-top:1.25rem;"><div class="list-filters"><input class="list` |
| 188 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 190 | style-Attribut | 255 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 192 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div></div></div><!--Blazor:{"prerenderId":"1a2c165610ac479c837462deff` |
| 198 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 199 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 200 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/card-user.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWp6R1ZTtTxNaTxqAEZwre3KuaPjiZtOEaE3XrkZjOEQj5p4bPmTqWHpCUzZ6ZpXbZs-wNK34kGdA` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"1808ae489e2e4e36b5d59c1234788bf1","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 144 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 145 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">demomwvmokky</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Administrator</th>` |
| 146 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Ja</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Aktiv</th>` |
| 147 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Ja</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Gesperrt bis</th>` |
| 148 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Letzte Anmeldung</th>` |
| 149 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;"></td></tr></tbody></table></div></div><!--Blazor:{"prerenderId":"1808ae489e2e4e36b5d59c1234788bf1"}--></div></main>` |
| 155 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 156 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 157 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/change-password.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW0TeS-_WQpDfjNqXt7C5LzHOanZ0c-ydOmiM8ESKSgulpRYBVdW18OGae0J9u6I8UmOEbPygPltB` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 123 | style-Attribut | 1 | `<h1>Passwort ändern</h1><form method="post" action="/change-password"><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWW0TeS-_WQpDfjNqXt7C5Lz` |
| 126 | style-Attribut | 1 | `<input id="change-password-current" type="password" autocomplete="current-password" name="_model.CurrentPassword" class="valid" value="" style="">` |
| 129 | style-Attribut | 1 | `<input id="change-password-new" type="password" autocomplete="new-password" name="_model.NewPassword" class="valid" value="" style="">` |
| 132 | style-Attribut | 1 | `<input id="change-password-confirm" type="password" autocomplete="new-password" name="_model.ConfirmPassword" class="valid" value="" style="">` |
| 134 | style-Attribut | 1 | `<div style="margin-top:1.25rem;"><button type="submit">Passwort ändern</button></div></form><!--Blazor:{"prerenderId":"4fc39d23f111413499f2cee3cc4af58a"}--></div></main>` |
| 140 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 141 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 142 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/error.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX6bdrv6X2kgMxLC0ByB0f9mCR1Ct0HV723jEQWMxKK5mWR8RFy01GgZ5YAmF3EGTfxwkXcwzAk6q` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 123 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 124 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 125 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/help-hub.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 69 | style-Attribut | 1 | `<div class="input-group input-group-lg help-search-control"><input type="search" class="form-control" id="helpSearch" placeholder="Thema suchen..." aria-label="Hilfethemen suchen"` |
| 120 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="help/js/help-search.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/help-view.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 100 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="help/js/help-search.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/home.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXB6AmwuvovaIgjMiQHyhOlMTJaPnHXqF-V_sFRMuzOfzIwGOpVFY4u1SA_2X12mjQzbaobv3meED` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 123 | style-Attribut | 1 | `<div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-ribbon-content" role="tabpanel" id="ribbon-panel-0" aria-labelledby="ribbon-tab-0"><d` |
| 124 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text">Importieren</span><input multiple="" style="position: absolute;` |
| 126 | style-Attribut | 1 | `<div class="fm-ribbon-mobile-group-panel"><div class="fm-ribbon-mobile-group-header"><button type="button" class="fm-ribbon-mobile-group-title-toggle" aria-controls="ribbon-mobile-` |
| 127 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><input multiple="" style="position: absolute; left: 0px; top: 0px; width: 100%; he` |
| 128 | style-Attribut | 1 | `<div id="ribbon-mobile-menu-0-0" class="fm-ribbon-mobile-menu "><button id="Import-mobile" aria-label="Importieren" title="Importieren" type="button" class="fm-ribbon-mobile-menu-i` |
| 129 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text-inline">Importieren</span><input multiple="" style="position: ab` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/legal.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVC1HccSPgZ52yMLvaBjiB9_vjW32ZtSzeCwkJrtolba87vjFS2-GdSDtyvgPAC5famubpAJeSLv4` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 113 | style-Attribut | 1 | `<h1>Registrierung</h1><!--!--><form method="post"><!--!--><!--!--><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWVC1HccSPgZ52yMLvaBjiB9_vjW` |
| 116 | style-Attribut | 1 | `<!--!--><input id="username" autocomplete="username" name="_model.Username" class="valid" _bl_c053cd6f-ba03-428f-bda7-a7e84de8533c="" style=""><!--!-->` |
| 119 | style-Attribut | 1 | `<!--!--><input id="password" type="password" autocomplete="new-password" name="_model.Password" class="valid" _bl_f2942366-d694-4bee-b413-a53ad1bf297e="" style=""><!--!-->` |
| 120 | style-Attribut | 2 | `<!--!--></div><div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;"><!--!--><input id="create-demo-data" type="checkbox" name="_model.CreateDemoData" class="valid` |
| 121 | style-Attribut | 1 | `<label for="create-demo-data">Demodaten anlegen</label></div><div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;"><button type="submit">Registrieren</button><` |
| 127 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 128 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 129 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-accounts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUHxelU-n06Zn7nqLEG2xyHJWlwLkqt_Y3uJxUqqku69F01DwS2j0LU4h9TYd9zqL1rIEFrmhPsyT` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"d677fd0748a24bae83071766264983b7","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 46 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#clear"></use></svg></span><span class="text-inline">Suche zurücksetzen</span></button></div></div></div></div` |
| 134 | style-Attribut | 8 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 135 | style-Attribut | 3 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><div style="margin-top:.5rem; display:flex;flex-direction:column;` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-budget-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXECAs5j8CRJ0i_fTauXSfgrF_72xIWz_QIt8FrCVi4g3tJ0Kkh0iEbt-4czDsMy41Fen6Qy5IuVh` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"25ae847dbfa34ffeb255ef1ae63e97d9","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 134 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="2026-11-01" style="">` |
| 136 | style-Attribut | 29 | `<input type="date" name="_to" class="" value="2026-11-30" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th>Na` |
| 138 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"25ae847dbfa34ffeb255ef1ae63e97d9"}--><` |
| 144 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 145 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 146 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-budget-purposes.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX-zdZQ_31d8hw6rHNHS6pzkzHaNcRhuJbALw5JHsA6CaECsU_IXvfLCJHr5hNhZlf-p1vPGzocdz` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"372e79a5317b410ca1a67e037615c108","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 151 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#chart"></use></svg></span><span class="text-inline">Bericht</span></button></div></div></div></div></div><h3` |
| 152 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="2026-11-01" style="">` |
| 154 | style-Attribut | 117 | `<input type="date" name="_to" class="" value="2026-11-30" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thea` |
| 156 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"372e79a5317b410ca1a67e037615c108"}--><` |
| 162 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 163 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 164 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUHdCUvhU5JTMca8G7-P4NxLtdIpiHcUyWvsThBihacB6UhuBLnC0QHOwGLeA7nARxxFxebrxlK3k` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7e67b5f5b2ff44a0899e6e43494b534d","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 151 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#chart"></use></svg></span><span class="text-inline">Bericht</span></button></div></div></div></div></div><h3` |
| 152 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="2026-11-01" style="">` |
| 154 | style-Attribut | 117 | `<input type="date" name="_to" class="" value="2026-11-30" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thea` |
| 156 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"7e67b5f5b2ff44a0899e6e43494b534d"}--><` |
| 162 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 163 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 164 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-contacts-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW1tvXIPkUahfnSghB7DPlC9PEJODur6wKyGrqpIhL7LYNcI90DL-DNhWSh1SL5tPZlMr7JZyRm9J` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"0b053d89764d4978b8eadef6d33629ed","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 128 | style-Attribut | 44 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#back"></use></svg></span><span class="text-inline">Zurück</span></button></div></div></div></div></div><h3 cl` |
| 129 | style-Attribut | 14 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 130 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"0b053d89764d4978b8eadef6d33629ed"}--><` |
| 136 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 137 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 138 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-contacts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXCL0a6xb5ffzJOyP7hONac6St4W13UBnNw7b5fhdP7uoMtc5Mk_lAQtK8zveAwULKcuiRf29rXh4` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"46f95025429c482ca7544a7f17075720","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 157 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#clear"></use></svg></span><span class="text-inline">Suche zurücksetzen</span></button></div></div></div></div` |
| 135 | style-Attribut | 38 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 136 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"46f95025429c482ca7544a7f17075720"}--><` |
| 142 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 143 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 144 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-mcp-accesses.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW8akIy13V-NsrhrWgaFeJpKECJ9DsTa8aPwkvhyn6tmuUGRPniDiLV3EJ0qlFcfKDnTDOQSC0z_D` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"c9cb99594ce94fe2940e0e569e7578c3","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 135 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#refresh"></use></svg></span><span class="text-inline">Neu laden</span></button></div></div></div></div></div>` |
| 136 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 138 | style-Attribut | 11 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th>` |
| 140 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><span style="opacity:.6;font-size:.75rem;">Keine Einträge</span></div><!--Blazor:{"prerenderId":"c9cb99594ce94fe2940e0e569e7578c3"}--></div></main>` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-postings-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX6EGzbNyP1GZwG4OuhiL1l5YYq444GJvOpfoTi0cXR6Rv3b-ezWfueax7vQobt2InPvYaBMZrgvy` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7b8d6f82c91f4eeabafa2d5775ca19c6","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 310 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"7b8d6f82c91f4eeabafa2d5775ca19c6"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-postings-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW4EpoA_R5nip3UT26yKxLcGLl-Q2EHQdfuIPGo41xkM87NzfDMIxROr9jNX3UnRKr_WLfHUjU5WM` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a6a223d0406b44a8b5bc4f7599adcd4a","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 274 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"a6a223d0406b44a8b5bc4f7599adcd4a"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-postings-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX6dMbG0Ame4peKs5N6ZXCgGoI49gft76xcxgwFfWNzySUkYpg52eH7UNDCLiqZt_HEVgznpPjDj9` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"550ec74075c94584962aef9d92a94bec","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 286 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"550ec74075c94584962aef9d92a94bec"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-postings-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU5TFzE1mwHIIElaFRvajeBx5vKaiqlF19k6MBgPrP_A9lo5KQPJx_nmzrfTXzcU4_SjA1Xe6EbhZ` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a93c07fccf5a486088d2cf8299d63ba7","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 47 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"a93c07fccf5a486088d2cf8299d63ba7"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-savings-plans-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWfaf_vmck33hAIQPCMdYCyjvkzN9Mh2VbNacqF24Dg2xm1NJw42IYCaJobMuuTXND8-FS9xQf9sm` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"66ee9205d55b47718bf05be62594e08b","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 14 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 134 | style-Attribut | 4 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 135 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"66ee9205d55b47718bf05be62594e08b"}--><` |
| 141 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 142 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 143 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-savings-plans.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXudKvC_6gKPts8Dz-szfRPynKg73Xsqqpbsdxgwjuf9osLX09KBMf3FdG5hdQNgk2ieq_D0Y5xLL` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"f3dc5f4f818d4f50ad764a34ab16ce4c","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 135 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#refresh"></use></svg></span><span class="text-inline">Nur aktive</span></button></div></div></div></div></div` |
| 136 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 138 | style-Attribut | 19 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th` |
| 142 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 172 | style-Attribut | 1 | `</svg></td><td style="width:12%"><svg width="32" height="32" viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">` |
| 176 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 206 | style-Attribut | 1 | `</svg></td><td style="width:12%"><svg width="32" height="32" viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">` |
| 210 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 212 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 242 | style-Attribut | 1 | `</svg></td><td style="width:12%"><svg width="32" height="32" viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">` |
| 246 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 248 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 251 | style-Attribut | 8 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 253 | style-Attribut | 4 | `</svg></div></div></div><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;height:32px;border` |
| 255 | style-Attribut | 2 | `</svg></div></div></div><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;height:32px;border` |
| 258 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"f3dc5f4f818d4f50ad764a34ab16ce4c"}--><` |
| 264 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 265 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 266 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-securities-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX1RHK_GhLriEEvJ-ZzP8s1qJcPY-arC0plx5U1Abk1F32TcyOYFYQAaEd4kS769v0FpZBENUXxkJ` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"29f1363926584b5687896176c79fe99e","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 13 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 134 | style-Attribut | 4 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 135 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"29f1363926584b5687896176c79fe99e"}--><` |
| 141 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 142 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 143 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-securities-prices.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU4vjBTSNWgnNsOzg2SUBCg7wqeQsD_8zbccRk6ULi0YFFhQvNi_MYiX3uGUOlqI9jbJ4PpdEVWC2` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"00cb428029014c7d82bcc0cbd23a89ca","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 303 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th` |
| 139 | style-Attribut | 1 | `<div style="margin-top:.5rem;"><div class="infinite-sentinel" aria-hidden="true"></div></div><!--Blazor:{"prerenderId":"00cb428029014c7d82bcc0cbd23a89ca"}--></div></main>` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-securities.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXM_Jgm2p-T5shwk8NcWqgshRpn3yjd5IvhYUDBsJ2ANEcbOYhfPAFHHxtOquufk2mitbsGZZfrUJ` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"f729018f43e040388b15d8887799b59e","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 141 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#check"></use></svg></span><span class="text-inline">Nur aktive</span></button></div></div></div></div></div><` |
| 142 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 144 | style-Attribut | 24 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th` |
| 145 | style-Attribut | 4 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 146 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"f729018f43e040388b15d8887799b59e"}--><` |
| 152 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 153 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 154 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-statement-drafts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVydtwF4Q0ylHIhSgpiEkv0yxiedgP9qEXuSZJCIm0j64ofsbA5i1UHfPBRAY3BDq12nx7Tx18Kr5` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"ca9ed6376aa64de4b4825eec9d10ea08","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 125 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#save"></use></svg></span><span class="text">Stapelbuchung</span></button><button id="Import" aria-label="Impo` |
| 126 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text">Importieren</span><input multiple="" style="position: absolute;` |
| 130 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#save"></use></svg></span></button><button id="Import-mobile-shortcut" aria-label="Importieren" title="Importi` |
| 131 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><input multiple="" style="position: absolute; left: 0px; top: 0px; width: 100%; he` |
| 136 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#save"></use></svg></span><span class="text-inline">Stapelbuchung</span></button><button id="Import-mobile" ar` |
| 137 | style-Attribut | 31 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text-inline">Importieren</span><input multiple="" style="position: ab` |
| 138 | style-Attribut | 6 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 139 | style-Attribut | 1 | `<div style="margin-top:.5rem;"><div class="infinite-sentinel" aria-hidden="true"></div></div><!--Blazor:{"prerenderId":"ca9ed6376aa64de4b4825eec9d10ea08"}--></div></main>` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/list-users.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUT-seQ1-dIjqZ_VJ-aotnFJ5gCP2H1siDoonIdeTmBbzsZ8_4raDhAO7chEwOqQU7JCUObZlceNJ` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"cd0c69badb18497c96657ea955c20032","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 127 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 128 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 130 | style-Attribut | 11 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th>` |
| 132 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"cd0c69badb18497c96657ea955c20032"}--><` |
| 138 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 139 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 140 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/login.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV-GRWzf6PHUA8v3c3s9dapKhpunAgLXfOkgWmVDyrvZs0en94dlGMtOyQMLhbYCA1ccgpfFrP57W` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 113 | style-Attribut | 1 | `<h1>Registrierung</h1><!--!--><form method="post"><!--!--><!--!--><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWV-GRWzf6PHUA8v3c3s9dapKhpu` |
| 116 | style-Attribut | 1 | `<!--!--><input id="username" autocomplete="username" name="_model.Username" class="valid" _bl_379aab32-427d-400f-b1af-02ba1bb32ed9="" style=""><!--!-->` |
| 119 | style-Attribut | 1 | `<!--!--><input id="password" type="password" autocomplete="new-password" name="_model.Password" class="valid" _bl_d49d3e76-1017-4b5e-af15-88adf20c0317="" style=""><!--!-->` |
| 120 | style-Attribut | 2 | `<!--!--></div><div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;"><!--!--><input id="create-demo-data" type="checkbox" name="_model.CreateDemoData" class="valid` |
| 121 | style-Attribut | 1 | `<label for="create-demo-data">Demodaten anlegen</label></div><div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;"><button type="submit">Registrieren</button><` |
| 127 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 128 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 129 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/overlay-budget-settings.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUqNs6L0KZ5o_EG7E7eORCbeqiTEpP_t9CIRnqHlJnrkosdIfZbjK91UDAsGvDzoUQ9iEGzUWZSgf` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><!--!--><!--!--><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-r` |
| 144 | style-Attribut | 2 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div><` |
| 145 | style-Attribut | 1 | `<div class="budget-report-period" style="font-size:.875rem;color:var(--text-muted,#666);margin-top:-.25rem;margin-bottom:1rem;">01.12.2025<!--!--> – 30.11.2026</div><!--!--><div cl` |
| 154 | style-Attribut | 2 | `<div class="budget-table-wrap table-responsive"><table class="table budget-report-table" style="width:100%;"><thead><tr><th style="text-align:left;">Zeitraum</th><!--!-->` |
| 155 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th><!--!-->` |
| 156 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th><!--!-->` |
| 157 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th><!--!-->` |
| 158 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th></tr></thead><!--!-->` |
| 159 | style-Attribut | 2 | `<tbody></tbody></table></div><h3 class="budget-report-section-title">Kategorien und Zwecke</h3><div class="budget-table-wrap table-responsive"><table class="table budget-report-tab` |
| 160 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th><!--!-->` |
| 161 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th><!--!-->` |
| 162 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th><!--!-->` |
| 163 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th><!--!-->` |
| 164 | style-Attribut | 1 | `<th style="width:1%;"></th></tr></thead><!--!-->` |
| 165 | style-Attribut | 3 | `<tbody></tbody></table></div></div></div><div class="split-center"><div class="split-dialog" style="max-width:600px;"><div style="display:flex;align-items:center;justify-content:sp` |
| 168 | style-Attribut | 1 | `<!--!--><div><div style="display:grid;grid-template-columns: 1fr 1fr;gap:.75rem;"><div><label>ab</label><!--!-->` |
| 169 | style-Attribut | 1 | `<input type="month" class="form-control" style=""></div><!--!-->` |
| 171 | style-Attribut | 1 | `<input type="number" min="1" max="60" class="form-control" style=""></div><!--!-->` |
| 182 | style-Attribut | 1 | `<div><label><input type="checkbox" style=""> Überschrift</label><!--!--><br>` |
| 183 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Verlaufsdiagramm</label><!--!--><br>` |
| 184 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Monatswertetabelle</label><!--!--><br>` |
| 185 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Kategorietabelle</label></div><!--!-->` |
| 190 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Budgeteinträge</label><!--!--><br>` |
| 191 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Summenberechnung für Monatswerte</label><!--!--><br>` |
| 192 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Summenberechnung für Kategorien</label><!--!--><br>` |
| 194 | style-Attribut | 1 | `<div style="margin-top:.5rem;"><label>Betrachtungszeitraum für Kategorien</label><!--!-->` |
| 198 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;margin-top:1rem;"><button class="btn btn-primary">Anwenden</button></div></div></div></div></div></main>` |
| 204 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 205 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 206 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/overlay-confirm-dialog.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVcljAlk7m4GDS9fEkq64qDFB3TTs-a7fnFzHUBCEFTFR5JNTInL3O9B-PzEtNSNJ0tqtxlmHGnvk` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 146 | style-Attribut | 1 | `<!--!--><!--!--><div class="split-center confirm-dialog-layer"><div class="split-dialog confirm-dialog confirm-severity-critical" role="dialog" aria-modal="true" aria-labelledby="c` |
| 149 | style-Attribut | 1 | `<div class="confirm-dialog-actions" style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;"><button class="btn secondary" _bl_76a6abb4-f4fc-4a23-8235-a4fabf65fa48=` |
| 153 | style-Attribut | 3 | `<!--!--><div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:3` |
| 154 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Art<` |
| 155 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input"><option value="Benutzer">Benutzer</option><option value="Bank">Bank</option><option value="Person">Person</option><optio` |
| 156 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input class="card-input" style=""></div></td></tr><tr><th style="width:30%;text-al` |
| 157 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Symb` |
| 158 | style-Attribut | 7 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 159 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><select class="card-input"><option value="Ja">Ja</option><option value="Nein" selected="">Nein</option></select></td></tr></tbody></table></div><!-` |
| 161 | style-Attribut | 2 | `<div style="display:flex;gap:.5rem;align-items:center;margin-bottom:.75rem;"><input placeholder="Neuer Alias" style="flex: 1 1 0%; min-width: 12rem; padding: 0.45rem; border: 1px s` |
| 162 | style-Attribut | 2 | `<button class="btn">Alias hinzufügen</button></div><div style="opacity:.7;">Keine</div></div></div></div><div style="margin-top:1.25rem;"><!--!--><div class="aggregate-chart-wrappe` |
| 167 | style-Attribut | 31 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 169 | style-Attribut | 28 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-01-01: Betrag -54,04" title="01.01.2025 (-54,04)" style="height:29px;"></div><div class="bar b` |
| 177 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 178 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 179 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/overlay-dashboard-filters.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXIqAtnZuVnlTxVO8mY952M6hE9ZnU5kmQmDhfl29ESgDL4oZVL2gIjZQqU8uOr3SbyJp0SGls-_7` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><!--!--><!--!--><!--!-->` |
| 152 | style-Attribut | 25 | `<div class="report-dashboard-page"><h2 class="report-dashboard-heading">Berichts-Dashboard</h2><div class="result-box"><div class="report-chart-layout "><div class="mini-chart" ari` |
| 153 | style-Attribut | 1 | `<th>Gruppe</th><th class="th-current" style="text-align:right;">Betrag</th></tr></thead><!--!-->` |
| 155 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 156 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 157 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 158 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 159 | style-Attribut | 7 | `<td>Summe</td><td class="amt-current" style="text-align:right;"><span>0,00</span><button type="button" class="icon-btn small" title="Posten anzeigen"><!--!--><svg><use href="icons/` |
| 160 | style-Attribut | 1 | `<div class="scroll-box option-list"><label class="mk-item line"><input type="checkbox" style=""> Eingang</label><!--!-->` |
| 161 | style-Attribut | 1 | `<label class="mk-item line"><input type="checkbox" style=""> Ausgang</label><!--!-->` |
| 162 | style-Attribut | 1 | `<label class="mk-item line"><input type="checkbox" style=""> Zinsen</label><!--!-->` |
| 163 | style-Attribut | 5 | `<label class="mk-item line"><input type="checkbox" style=""> Steuern</label></div></div><div class="subtype-list" style="margin-top:.5rem;"><div class="group-title" style="margin-b` |
| 165 | style-Attribut | 1 | `<div class="small-empty" style="margin-top:.25rem;">Wirkt auf Verwendungszweck und Buchungsbeschreibung der Buchungen (ODER-verknüpft).</div></div><div class="dialog-actions"><butt` |
| 173 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 174 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 175 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/overlay-home-mass-import.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU30k-HtCzOysFYzL83EQs-jnMfC06u0-Yx2L06xxpklPluIP3yCRTN35GUfBimRTYbjLLTDOEqAB` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-ribbon-content" role="tabpanel" id="ribbon-panel-0" aria-labelledby="ribbon-t` |
| 122 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text">Importieren</span><!--!--><input multiple="" style="pos` |
| 124 | style-Attribut | 1 | `<div class="fm-ribbon-mobile-group-panel"><div class="fm-ribbon-mobile-group-header"><button type="button" class="fm-ribbon-mobile-group-title-toggle" aria-controls="ribbon-mobile-` |
| 125 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#upload"></use></svg></span><!--!--><input multiple="" style="position: absolute; left: 0px; top: 0px;` |
| 126 | style-Attribut | 1 | `<div id="ribbon-mobile-menu-0-0" class="fm-ribbon-mobile-menu "><button id="Import-mobile" aria-label="Importieren" title="Importieren" type="button" class="fm-ribbon-mobile-menu-i` |
| 127 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text-inline">Importieren</span><!--!--><input multiple="" sty` |
| 143 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 144 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 145 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/overlay-mcp-access-wizard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVn8ncCvR0uZ_F2GAggONXD30f91Gu0wRMDoM2si8SJTcIdrGKJ-jJI8mNtvih4D2MnuD9idZEkjy` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><!--!--><!--!--><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-r` |
| 133 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#refresh"></use></svg></span><span class="text-inline">Neu laden</span></button></div></div></div></di` |
| 134 | style-Attribut | 1 | `<!--!--><input type="date" name="_from" class="" _bl_3736da93-9adc-4cd8-b050-a3b06aa421db="" style=""><!--!-->` |
| 136 | style-Attribut | 1 | `<!--!--><input type="date" name="_to" class="" _bl_6df37b79-81c7-49bd-b5ab-42401098786e="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="` |
| 138 | style-Attribut | 5 | `<div style="margin-top:.5rem;"><span style="opacity:.6;font-size:.75rem;">Keine Einträge</span></div><!--!--><div class="split-center list-overlay"><div class="split-dialog list-ov` |
| 139 | style-Attribut | 3 | `<button class="icon-btn" title="Schließen"><!--!--><svg><use href="icons/sprite.svg#clear"></use></svg></button></div><!--!--><!--!--><!--!--><!--!--><div class="mcp-wizard" style=` |
| 140 | style-Attribut | 1 | `<span style="opacity:.7;">2. Freigabestufe</span><!--!-->` |
| 141 | style-Attribut | 4 | `<span style="opacity:.7;">3. Token</span></div><div style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">Warnung: D` |
| 142 | style-Attribut | 1 | `<input class="card-input" style=""></label><!--!-->` |
| 143 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;"><span>Beschreibung (optional)</span><!--!-->` |
| 144 | style-Attribut | 1 | `<input class="card-input" style=""></label><!--!-->` |
| 147 | style-Attribut | 2 | `<div style="display:flex;flex-direction:column;gap:.6rem;margin-top:.5rem;"><label style="display:flex;flex-direction:column;gap:.25rem;"><span>Ablaufdatum (optional)</span><!--!--` |
| 148 | style-Attribut | 1 | `<input class="card-input" type="date" style=""></label><!--!-->` |
| 149 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;"><span>IP-Bindung (optional)</span><!--!-->` |
| 150 | style-Attribut | 1 | `<input class="card-input" style=""><!--!-->` |
| 151 | style-Attribut | 2 | `<small style="color:var(--muted);">Optional: kommagetrennte Liste von IP-Adressen oder CIDR-Bereichen, von denen der Zugang genutzt werden darf.</small></label></div></details></di` |
| 157 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 158 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 159 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/portfolio-analysis-report.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWaOSqhqvvKOGoi0ADEpRkzs4w1SGKgEnbkG9K7eXZSYi5lQtSu-kZr5hB8kVxZXQpcJh0SST9De3` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"0c337297cc2f4b8faa228fc25d5d90c5","key":{"locationHash":"3670965B5B332ACE30B5F5A60F50` |
| 133 | style-Attribut | 1 | `<div class="portfolio-tile-body"><div class="donut-chart"><div class="donut-chart-ring" role="img" aria-label="Ringdiagramm der Asset Allocation nach Kategorie"><svg viewBox="0 0 3` |
| 135 | style-Attribut | 1 | `<span class="donut-legend-value">60,3%</span></li><li class="donut-legend-item"><span class="donut-swatch" style="background:var(--chart-2)"></span>` |
| 156 | style-Attribut | 3 | `<div class="portfolio-tile-body"><div class="mini-bar-chart" role="img" aria-label="Balkendiagramm der jährlichen Renditen"><div class="mini-bar-chart-bars" style="height:90px;"><d` |
| 158 | style-Attribut | 2 | `<div class="mini-bar-chart-row neg"><div class="mini-bar-chart-bar-wrap" title="2025: 23,5%"><div class="mini-bar-chart-bar negative" style="height:0px;"></div></div><div class="mi` |
| 170 | style-Attribut | 4 | `<div class="portfolio-tile-body"><div class="mini-bar-chart" role="img" aria-label="Balkendiagramm mit Netto-Einzahlungen, Dividenden und realisierten Gewinnen des laufenden Jahres` |
| 172 | style-Attribut | 3 | `<div class="mini-bar-chart-row neg"><div class="mini-bar-chart-bar-wrap" title="Netto-Einzahlungen (dieses Jahr): 0,00"><div class="mini-bar-chart-bar negative" style="height:0px;"` |
| 193 | style-Attribut | 1 | `<option value="InvestedCapital">Eingezahltes Kapital (Yield on Cost)</option></select></div><div class="portfolio-bar-line-chart"><svg viewBox="0 0 1000 325" preserveAspectRatio="n` |
| 224 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 225 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 226 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/register.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXmX1m0BgTjUdPJgRR0VTqnvOS5WGyGkJz1bR_4EiKvHaOaPAK7ntRdlCNnDBkJNADPwJpFI9gX5v` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 113 | style-Attribut | 1 | `<h1>Registrierung</h1><!--!--><form method="post"><!--!--><!--!--><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWXmX1m0BgTjUdPJgRR0VTqnvOS5` |
| 116 | style-Attribut | 1 | `<!--!--><input id="username" autocomplete="username" name="_model.Username" class="valid" _bl_c742c975-fa83-4855-837f-16e87b5da769="" style=""><!--!-->` |
| 119 | style-Attribut | 1 | `<!--!--><input id="password" type="password" autocomplete="new-password" name="_model.Password" class="valid" _bl_a1a3046d-63b6-425f-897c-b0b1a2ad0c89="" style=""><!--!-->` |
| 120 | style-Attribut | 2 | `<!--!--></div><div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;"><!--!--><input id="create-demo-data" type="checkbox" name="_model.CreateDemoData" class="valid` |
| 121 | style-Attribut | 1 | `<label for="create-demo-data">Demodaten anlegen</label></div><div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;"><button type="submit">Registrieren</button><` |
| 127 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 128 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 129 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/reports-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUJVBH9ciwnEcyqzoS3uMmBTtvdYWl4YAeXeWob0TwLBt5EjLrQz1NJh4eiFbbYJcCuHYSSIhM4jU` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"63bf58df7a2e4fd5b6be180891201e5c","key":{"locationHash":"B495229B2AFE13E1BF724555F118` |
| 146 | style-Attribut | 2 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 147 | style-Attribut | 1 | `<div class="budget-report-period" style="font-size:.875rem;color:var(--text-muted,#666);margin-top:-.25rem;margin-bottom:1rem;">01.12.2025 – 30.11.2026</div><div class="budget-line` |
| 156 | style-Attribut | 2 | `<div class="budget-table-wrap table-responsive"><table class="table budget-report-table" style="width:100%;"><thead><tr><th style="text-align:left;">Zeitraum</th>` |
| 157 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th>` |
| 158 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th>` |
| 159 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th>` |
| 160 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th></tr></thead>` |
| 161 | style-Attribut | 2 | `<tbody></tbody></table></div><h3 class="budget-report-section-title">Kategorien und Zwecke</h3><div class="budget-table-wrap table-responsive"><table class="table budget-report-tab` |
| 162 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th>` |
| 163 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th>` |
| 164 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th>` |
| 165 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th>` |
| 166 | style-Attribut | 1 | `<th style="width:1%;"></th></tr></thead>` |
| 173 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 174 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 175 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/reports-dashboard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWRWfkHageVBMECgRiBwHfttw_CQPCGbxo8lKUa-mwGPZ1OA64AXzlAG1oBuA4VkrkTKaLUu55a9g` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"37c48df6bae148b09d41666fa1843ed0","key":{"locationHash":"AEB7189B51D60082E8030A261EE0` |
| 154 | style-Attribut | 25 | `<div class="report-dashboard-page"><h2 class="report-dashboard-heading">Berichts-Dashboard</h2><div class="result-box"><div class="report-chart-layout "><div class="mini-chart" ari` |
| 155 | style-Attribut | 1 | `<th>Gruppe</th><th class="th-current" style="text-align:right;">Betrag</th></tr></thead>` |
| 157 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 158 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 159 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 160 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 161 | style-Attribut | 1 | `<td>Summe</td><td class="amt-current" style="text-align:right;"><span>0,00</span><button type="button" class="icon-btn small" title="Posten anzeigen"><svg><use href="icons/sprite.s` |
| 167 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 168 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 169 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/reports.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWSqQNGtcz5Rrd4JgPvqrtzbdgpUCrE9AodmkKUqvLb86evpiFHy0RygT10-oThvby0OfwjICWsZg` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"ac2a99a376b9457e92ab07a26741d92e","key":{"locationHash":"99D91CCBD6ECEF078A5A1C3F3439` |
| 143 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 144 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 145 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/security-performance-benchmark.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVlCqFefUFSF1vggUwTAWPqGGMB923mjD92AqDULLBubF_PVnPxnBV0WwaaDGFcNHCSQUQjkJDppR` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"49ed40d0c5804924ac36dd00c89319ff","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/security-performance-cashflows.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUO5ORssXwA9rqQzU_0t0bL9E3ShR26Je-aegQbniBpI9DCnQRRj2ApM1N4HLKarK8Bpx-iT9YxqP` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"ae7e4aeb55fc48f3b2a58c9eade2345d","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 191 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 192 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 193 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/security-performance-metrics.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUhbWR_bbok8NoK1X_pOljWi8Pr7bFPOqQ8-jzL2ks75EVdtnuCgKf6mEf3vyq0OStcEQl5W_VBUW` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a88af62ad39b4e5ebb299b438aa22470","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 154 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 155 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 156 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/security-performance-overview.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWhlazsb4ILSeNXKWgCNl5EodgAZrMlUK3x-NJSro2BQpYrcSn_btzelC8bouvvOVa7J3j1h6Qdbm` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"0c47b413781c41c6a07197eea11f045d","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 158 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 159 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 160 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/security-performance-timeseries.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVBEgGydBqHok6OA9dcDFh0EB1bzBhsDYe6I993IfFlPDtrwZiOH2_ueozz-zr2KfRBClT7gmG0sg` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"94728093f62243ddba99a39395ec68f3","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 134 | style-Attribut | 1 | `<div class="bar-wrap" b-7k4bvvhqav=""><div class="bar pos " style="height:85%" b-7k4bvvhqav=""></div></div>` |
| 136 | style-Attribut | 1 | `<div class="bar-wrap" b-7k4bvvhqav=""><div class="bar pos ytd" style="height:100%" b-7k4bvvhqav=""></div></div>` |
| 138 | style-Attribut | 24 | `<p class="ytd-note" b-7k4bvvhqav="">* Bis Ende Analysezeitraum</p></section><section aria-label="Monatsrenditen-Heatmap" b-7k4bvvhqav=""><h3 b-7k4bvvhqav="">Monatliche Renditen</h3` |
| 158 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 159 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 160 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/security-performance.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU5ynMGIXiaIWfr-xqg86p3EFavFJvqK9OpR2AACIRvYSoCP2mrITomdOWAkhFvXPr8WEzHlpglYY` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"f307d1c7f54c48b7b7981ca0e5004221","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 158 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 159 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 160 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-01-profil.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 151 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-profile-tab"><h4 style="m` |
| 156 | style-Attribut | 1 | `<input id="tz" type="text" placeholder="Europe/Berlin" style=""></div><!--!-->` |
| 159 | style-Attribut | 2 | `<div style="display:flex;gap:.5rem;align-items:center;flex-wrap:wrap;"><input type="password" placeholder="AlphaVantage API-Schlüssel eingeben" style="min-width: 280px;"><!--!-->` |
| 160 | style-Attribut | 1 | `<small style="opacity:.8;">Kein Schlüssel vorhanden</small></div></div><!--!-->` |
| 162 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="share-key" type="checkbox" style=""><!--!-->` |
| 165 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="cache-kpis" type="checkbox" style=""><!--!-->` |
| 168 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="show-confirmations" type="checkbox" style=""><!--!-->` |
| 184 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 185 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 186 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-02-benachrichtigungen.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 152 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-notifications-tab"><h4 st` |
| 153 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="notif-monthly" type="checkbox" style=""><!--!-->` |
| 157 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="notif-golden-cross" type="checkbox" style=""><!--!-->` |
| 161 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="notif-trend-reversal" type="checkbox" style=""><!--!-->` |
| 164 | style-Attribut | 2 | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;"><label style="min-width:10rem;">Feiertags-Quelle</label><!--!-->` |
| 165 | style-Attribut | 1 | `<select style="width:12rem;"><option value="Memory">Memory</option><!--!-->` |
| 167 | style-Attribut | 1 | `<span style="opacity:.7;">Quelle für den Feiertagskalender: Memory (einfach, nur Land) oder Nager.Date (Land + Region/Counties).</span></div><!--!-->` |
| 169 | style-Attribut | 2 | `<div class="form-row time-row" style="display:flex;align-items:flex-start;gap:.5rem;justify-content:flex-start;flex-wrap:nowrap;"><label style="min-width:10rem;">Uhrzeit (lokal)</l` |
| 170 | style-Attribut | 2 | `<div class="time-group" style="display:flex;align-items:center;gap:.25rem;flex-wrap:nowrap;"><input type="number" min="0" max="23" style="width: 5rem;"><!--!-->` |
| 172 | style-Attribut | 1 | `<input type="number" min="0" max="59" style="width: 5rem;"></div><!--!-->` |
| 173 | style-Attribut | 1 | `<span style="opacity:.7;">Bevorzugte Uhrzeit für die Erinnerung (HH:mm). Standard 09:00.</span></div><!--!-->` |
| 175 | style-Attribut | 2 | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;"><label style="min-width:10rem;">Feiertags-Region</label><!--!-->` |
| 176 | style-Attribut | 2 | `<input placeholder="DE" style="width: 6rem;"><span style="opacity:.7;">Land (z.B. DE) und optional Bundesland/Region (z.B. DE-BY) zur Berücksichtigung gesetzlicher Feiertage.</span` |
| 190 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 191 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 192 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-03-kontoauszuege.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 153 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-statement-tab"><h4 class=` |
| 159 | style-Attribut | 1 | `<input type="number" min="1" style=""></div><!--!-->` |
| 161 | style-Attribut | 1 | `<input type="number" min="1" style=""></div><!--!-->` |
| 163 | style-Attribut | 1 | `<input type="number" min="1" style=""></div><!--!-->` |
| 168 | style-Attribut | 1 | `<input type="checkbox" style=""></div></div><!--!-->` |
| 191 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 192 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 193 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-04-anhaenge.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 154 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-attachment-categories-tab` |
| 155 | style-Attribut | 1 | `<input type="text" maxlength="100" style=""><!--!-->` |
| 156 | style-Attribut | 1 | `<button type="button" class="icon-btn" disabled="" title="Btn_Add"><!--!--><svg class="icon"><use href="icons/sprite.svg#plus"></use></svg></button></div></div><div class="table-re` |
| 157 | style-Attribut | 1 | `<th style="width:10rem;">System</th><!--!-->` |
| 158 | style-Attribut | 1 | `<th style="width:8rem;">Aktionen</th></tr></thead><!--!-->` |
| 159 | style-Attribut | 1 | `<tbody><tr><td colspan="3" style="opacity:.7;">Keine Kategorien</td></tr></tbody></table></div><!--!-->` |
| 172 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 173 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 174 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-05-sicherung.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 155 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-backup-tab"><h4 style="ma` |
| 157 | style-Attribut | 2 | `<div style="display:none;"><!--!--><input id="backupFileInput" type="file" _bl_0bbe05f2-abe7-4e68-9083-3180c9c883af="" style=""><!--!-->` |
| 158 | style-Attribut | 2 | `<button>Sicherung erstellen</button></div><div class="table-responsive" style="margin-top:.75rem;"><table class="fm-table"><thead><tr><th style="width:11rem;">Erzeugt am</th><!--!-` |
| 160 | style-Attribut | 1 | `<th style="width:6rem;">Größe</th><!--!-->` |
| 161 | style-Attribut | 1 | `<th style="width:6rem;">Herkunft</th><!--!-->` |
| 162 | style-Attribut | 1 | `<th style="width:1%;white-space:nowrap;">Aktionen</th></tr></thead><!--!-->` |
| 175 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 176 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 177 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-06-sicherheit.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 166 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 167 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 168 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-07-security-txt.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 166 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 167 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 168 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-08-well-known.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 166 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 167 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 168 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/desktop/setup-section-09-renditeanalyse.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNG1pQxIV_Bh2IOAf4kEVtTP-IkfR8FxHoqWgJiGkZR-wPD-p3lGs9EQCIDYJDPZy516l2WqxsPr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 159 | style-Attribut | 2 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-return-analysis-tab"><h4` |
| 163 | style-Attribut | 1 | `<input id="show-sharpe" type="checkbox" style=""></div><!--!-->` |
| 166 | style-Attribut | 1 | `<input id="risk-free" type="number" step="0.01" min="0" style=""><!--!-->` |
| 174 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 175 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 176 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU0OQcp-gYlO-1XxC6UD2uvnWc8Io3y4B0iEZKDGszvdYFQ-VJXdbdbAUvohY45n8wwjAF2GtL42f` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"e9710176580540d1868ec31c047fd40f","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 163 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 164 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Bausparkonto" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;f` |
| 165 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="DE98500105170000112233" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5r` |
| 166 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Sparkonto</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Saldo</th>` |
| 167 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">4.628,02 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Symbol</th>` |
| 168 | style-Attribut | 7 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 169 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Musterbausparkasse" class="card-input" style=""></div></td></tr><tr><` |
| 170 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Keine"><option value="Keine" selected="">Keine</option><option value="Optional">Optional</option><option value="P` |
| 171 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="checkbox" checked="" class="card-input-checkbox" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;paddin` |
| 172 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="checkbox" class="card-input-checkbox" style=""></td></tr></tbody></table></div><div style="margin-top:1.25rem;"><div class="aggregate-` |
| 177 | style-Attribut | 39 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 179 | style-Attribut | 36 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-05-01: Betrag 200,0" title="01.05.2025 (200,00)" style="height:0px;"></div><div class="bar bar` |
| 187 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 188 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 189 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-budget-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVkXumHBVctKgBiWz8XdDsX81zIBNorISKAsTHppuSJYwvDbz8jiIMfHfiRP7NrjeiZx0nh_iXOP5` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a54ded7b7ddb43daae37155b4c80b94b","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 148 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 149 | style-Attribut | 8 | `<td style="padding:.5rem .6rem;"><input value="Arbeit" class="card-input" style=""></td></tr></tbody></table></div><div class="card-embedded-list" style="margin-top:1.25rem;"><div` |
| 151 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><span style="opacity:.6;font-size:.75rem;">Keine Einträge</span></div></div></div><!--Blazor:{"prerenderId":"a54ded7b7ddb43daae37155b4c80b94b"}--></d` |
| 157 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 158 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 159 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-budget-purpose.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWN_97X6T4n88iRKVYN-4na3aeehine4-K4TcwvYh54nHPL6ZFz9hUDKnXhu1Pj_4gY5g6WSBUQYM` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"74daa915e4e94a54a20cdbf8aaf497c8","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 154 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 155 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Gehalt" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-we` |
| 156 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Kontakt"><option value="Kontakt" selected="">Kontakt</option><option value="Kontaktgruppe">Kontaktgruppe</option>` |
| 157 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Arbeitgeber GmbH" class="card-input" style=""></div></td></tr><tr><th` |
| 158 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="" class="card-input" style=""><button class="icon-btn" style="positio` |
| 159 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Exakte Buchungen"><option value="Exakte Buchungen" selected="">Exakte Buchungen</option><option value="Gesamtbudg` |
| 160 | style-Attribut | 14 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr></tbody></table></div><div class="card-embedded-list" style="margin-top:1.25rem;"><div class=` |
| 162 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div></div></div><!--Blazor:{"prerenderId":"74daa915e4e94a54a20cdbf8aa` |
| 168 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 169 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 170 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-budget-rule.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXNvXiwTcJtFpfGVH0rb-uvQEMV2oEHRrEkB1G7Y7MekLK27tiXDXz8ebFLciPUMq6H5-sR2eNlyP` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"8c0ff6d2f3214ea9a1aaa606961caf51","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 147 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 148 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="3642,5" class="card-input numeric" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem` |
| 149 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Monatlich"><option value="Monatlich" selected="">Monatlich</option><option value="Quartalsweise">Quartalsweise</o` |
| 150 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Start</th>` |
| 151 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="date" value="2024-12-01" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5r` |
| 152 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="date" value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;f` |
| 153 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9r` |
| 154 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><input type="checkbox" class="card-input-checkbox" style=""></td></tr></tbody></table></div></div><!--Blazor:{"prerenderId":"8c0ff6d2f3214ea9a1aaa6` |
| 160 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 161 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 162 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-contact-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVKx8TwtUGiXeJGnmZdUU4OeYHHOHTtne0dWsX-Aqb9KusidiBvvTEzzwyhCaeOQngA3sRlHm4h3u` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"fe469e3291254d0195a242714440a97b","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 142 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 143 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Arbeit" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-we` |
| 144 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 150 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 151 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 152 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVAnXUpyl_nVcGDZCrt0vBIIYAlB-gcd1oFq5aW7Xm0U7vwq9YLyvEuR_a90l1RlCFa8uC5ePt7Qe` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7d0648f15eba4202b241389c5bcbaa3b","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 151 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 152 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Adeka" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-wei` |
| 153 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Unternehmen"><option value="Benutzer">Benutzer</option><option value="Bank">Bank</option><option value="Person">P` |
| 154 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Supermärkte &amp; Einzelhandel" class="card-input" style=""></div></t` |
| 155 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 156 | style-Attribut | 7 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 157 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Nein"><option value="Ja">Ja</option><option value="Nein" selected="">Nein</option></select></td></tr></tbody></ta` |
| 159 | style-Attribut | 2 | `<div style="display:flex;gap:.5rem;align-items:center;margin-bottom:.75rem;"><input value="" placeholder="Neuer Alias" style="flex: 1 1 0%; min-width: 12rem; padding: 0.45rem; bord` |
| 160 | style-Attribut | 2 | `<button class="btn">Alias hinzufügen</button></div><div style="opacity:.7;">Keine</div></div></div></div><div style="margin-top:1.25rem;"><div class="aggregate-chart-wrapper"><h4 c` |
| 165 | style-Attribut | 31 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 167 | style-Attribut | 28 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-01-01: Betrag -54,04" title="01.01.2025 (-54,04)" style="height:29px;"></div><div class="bar b` |
| 175 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 176 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 177 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-mcp-access-new.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVaoscNNmM1X3m6AyhaRh5X2C4CqJrmVsiHbqDYMYadpagqccESfZVQyFQuBEPj-tRZF2S4zGLJi2` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"10bb7b8581914c67836f5c7af105ccb9","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 140 | style-Attribut | 1 | `<div class="error-msg" style="color:#e66;margin:.5rem 0;padding:.5rem;border:1px solid rgba(230,102,102,.2);background:rgba(230,102,102,.04);border-radius:4px;">Nicht gefunden.</di` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-mcp-access.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUPjWQvTClHnNVx58zP6SCDsd39_X_wisaHg3u1TO5D4g_e6InorEs0ZTYDMyzCM27EW6yHVksYXC` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"88762e508fd8434a844d101ae3a5f68f","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 140 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 141 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Beschreibung</th>` |
| 142 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Wofür wird dieser Zugang verwendet (wel` |
| 143 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">EnumType_McpAccessLevel_</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Genehmigungsmod` |
| 144 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;">EnumType_McpApprovalMode_</td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Einzeln genehm` |
| 145 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Optional. Nach diesem Zeitpunkt wird da` |
| 146 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"></td></tr><tr><td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">Optional: kommagetrennte Liste von IP-A` |
| 147 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Zuletzt genutzt</th>` |
| 148 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">nie</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Token ausgestellt</th>` |
| 149 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">-</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Erstellt</th>` |
| 150 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;">-</td></tr></tbody></table></div><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="KI-Zug` |
| 156 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 157 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 158 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-mcp-approvals.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWKSYAlEEoA7z_sRGWCMg2yQJJq5AW0aUnbvbXyRT00qxlHseC8oQ8wDPkW_zZLjyUCTGW0Yi3wPI` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"51c95477fc784b3cb4ff8d7c83c306ca","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 141 | style-Attribut | 3 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="McpApprovalsPanel"><div class="mcp-approvals" style="display:flex;flex-d` |
| 147 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 148 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 149 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-mcp-audit.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVVFk0l9g5qwiAENHERG98L5bwxfLWKTWftIA4mKAMCNSc4YT6KJU1Rv7OQa1wFcc-ezKtNA1Clnl` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"735f2fdf881244b2bade43d53354b954","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 141 | style-Attribut | 3 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="McpAuditPanel"><div class="mcp-audit" style="display:flex;flex-direction` |
| 147 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 148 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 149 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-mcp-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWX5mWf2AvWi45h8ErN-6iPVSalX1jJ-KKE3xrGIuSNpNE9kbSYtDho9AsBk7Wh6A4JdvPc563Ax5` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"ea9a3d079c0749e5996a3ccf57a9e836","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 141 | style-Attribut | 4 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="McpSecurityOverviewPanel"><div class="mcp-security" style="display:flex;` |
| 142 | style-Attribut | 3 | `<div style="display:flex;flex-direction:column;gap:.5rem;"><label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;"><input type="checkbox" style="">` |
| 144 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">Aktiviert den /mcp-Endpunkt. Ist der Schalter aus, werden alle MCP-Aufrufe mit 503 abgelehnt.</small></span></label>` |
| 145 | style-Attribut | 2 | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;"><input type="checkbox" style="">` |
| 147 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">Erlaubt schreibende und genehmigungspflichtige Werkzeuge. Lesende und vorschlagende Werkzeuge bleiben davon unberührt.</small></spa` |
| 149 | style-Attribut | 3 | `<div style="font-size:.85rem;color:var(--muted);margin-top:.4rem;">Die Schalter sind datenbankgespeichert und wirken sofort — der Schreibzugriff ist ein separater Opt-in-Schalter.<` |
| 150 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1rem;"><span>Zugänge: <b>1</b> (1 aktiv)</span>` |
| 155 | style-Attribut | 4 | `<span>Fehlgeschlagene Aufrufe: <b>0</b></span></div></section><section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;"><h4 st` |
| 156 | style-Attribut | 1 | `<th style="text-align:left;">Besitzer</th>` |
| 157 | style-Attribut | 1 | `<th style="text-align:left;">Freigabestufe</th>` |
| 158 | style-Attribut | 1 | `<th style="text-align:left;">Status</th>` |
| 159 | style-Attribut | 1 | `<th style="text-align:left;">Zuletzt genutzt</th>` |
| 160 | style-Attribut | 1 | `<th style="text-align:left;">Offen</th></tr></thead>` |
| 166 | style-Attribut | 3 | `<td>—</td></tr></tbody></table></section><section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;"><h4 style="margin:0 0 .5rem` |
| 172 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 173 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 174 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-posting.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWJHocVcU_EbG1u223aMxGxkTa0XdcEkLsNjXizZBRogwLRV0KHfuw0jaZteds1zTLKGIQNBW2Mpi` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"8cd0a6c8df0f4cdc9a38c46f4c10a43d","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 154 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 155 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">01.10.2026</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Valuta</th>` |
| 156 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">01.10.2026</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Betrag</th>` |
| 157 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">200,00 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Art</th>` |
| 158 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Bank</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Empfänger</th>` |
| 159 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Verwendungszweck</th>` |
| 160 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Bauspareinlage</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Beschreibung</th>` |
| 161 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;"></td></tr></tbody></table></div></div><!--Blazor:{"prerenderId":"8cd0a6c8df0f4cdc9a38c46f4c10a43d"}--></div></main>` |
| 167 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 168 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 169 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-savings-plan-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX3cg_LPA4KtKVc7rFftnVgcEG7W8W7r10gm2QD6wPWgYPUrSCHthA13FfRsnrC1k8QNJv5mODnWN` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"d4f2b77ccaae4384a5ebab22c1dadee3","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 142 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 143 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Wiederkehrende Ausgaben" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5` |
| 144 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 150 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 151 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 152 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXWlWzbQ_2aDiXKaZI5rhSc2qMqdWbkjNkCC2nSLOTgnmKk1tVcCJT2GsX5I_3kEAPK2jHsSVH2D8` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"f6f7176710844f1eb7c5139b57525684","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 165 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 166 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Auto" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weig` |
| 167 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Anlage" class="card-input" style=""><button class="icon-btn" style="p` |
| 168 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Einmalig"><option value="Einmalig" selected="">Einmalig</option><option value="Wiederkehrend">Wiederkehrend</opti` |
| 169 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="14000,0" class="card-input numeric" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6re` |
| 170 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="date" value="2036-07-06" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5r` |
| 171 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">1.610,00 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Restbetrag</th>` |
| 172 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">12.390,00 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Benötigter Monatsbetrag</th>` |
| 173 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">106,81 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Vertragsnummer</th>` |
| 174 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 175 | style-Attribut | 9 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 176 | style-Attribut | 1 | `<button type="button" class="icon-btn small" style="margin-left:.5rem;vertical-align:middle;" title="Wozu dient die Verknüpfung?"><svg><use href="icons/sprite.svg#info"></use></svg` |
| 177 | style-Attribut | 2 | `<tbody><tr><td colspan="3" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">Keine Konten verknüpft. Der Saldo wird aus den Plan-Buchungen berechnet.</td></tr><tr><` |
| 178 | style-Attribut | 3 | `<td colspan="2" style="padding:.5rem .6rem;text-align:right;white-space:nowrap;"><button class="btn btn-sm btn-primary" style="font-size:.8rem;padding:.2rem .6rem;" disabled="">Ver` |
| 183 | style-Attribut | 39 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 185 | style-Attribut | 36 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-05-01: Betrag 70,0" title="01.05.2025 (70,00)" style="height:0px;"></div><div class="bar bar-n` |
| 193 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 194 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 195 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-security-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVIcrunlPsgjHTzgi7tKJUSx7VdZfGIJLoXirDe2Sk7gthmXSBD3vHDkRB-t1-4ciBCauak8XGJZP` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"3840ad1912844536bc5fa66712d4795c","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 142 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 143 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Aktien" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-we` |
| 144 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 150 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 151 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 152 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW4JoDRygs2PdejwT58PRDDW4mejogsBfT1Q6wzvCVjvr0039eMfqoFB-_x0TpVYfhqUd_rPYDB8I` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"dfb18cf44b1747daab9c3eed21624699","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 155 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 156 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Inländische Post AG" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem` |
| 157 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="DE0001112026" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;f` |
| 158 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 159 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="EUR" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weigh` |
| 160 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Aktien" class="card-input" style=""></div></td></tr><tr><th style="wi` |
| 161 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:6` |
| 162 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="DE" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight` |
| 163 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input value="Logistik" class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-` |
| 164 | style-Attribut | 6 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 195 | style-Attribut | 1 | `<div style="margin-top:1.25rem;"><div class="aggregate-chart-wrapper"><h4 class="chart-title">Bewegungen</h4><div class="interval-selector"><label class="lbl-int">Intervall:</label` |
| 200 | style-Attribut | 13 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 202 | style-Attribut | 10 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-05-01: Betrag -3343,66" title="01.05.2025 (-3.343,66)" style="height:90px;"></div><div class="` |
| 210 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 211 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 212 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-setup.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUEm8pP7QIPINt0D2Li2m0Nh0BIWXkJhEV9bUEKnOrce78N1dU2IW0Yon3FGw_9aHuAaqdjUU9O6Q` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"4bbe3510e96a409d9f942dc1a7349f88","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 170 | style-Attribut | 2 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><div class="setup-panel" role="region" aria-label="Einste` |
| 188 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 189 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 190 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-statement-draft-entry.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVVHNgBL9e29HThZPF60faNmwaMwzIEJ-pwBcWY5fYppjSZB0epRmvvh_gFYMRFS_uqpeVnn5lvYf` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"d37fa5622e034b2587b030384de35434","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 167 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 168 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">02.11.2026</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Valuta</th>` |
| 169 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Betrag</th>` |
| 170 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">-5,22 ¤</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Buchungsbeschreibung</th>` |
| 171 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Empfänger</th>` |
| 172 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Verwendungszweck</th>` |
| 173 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Rückstellung Hausratversicherung</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Angekün` |
| 174 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Nein</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Status</th>` |
| 175 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Kontiert</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Kontakt</th>` |
| 176 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="demomwvmokky" class="card-input" style=""><button class="icon-btn" st` |
| 177 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Hausratversicherung" class="card-input" style=""><button class="icon-` |
| 178 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input type="checkbox" class="card-input-checkbox" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6r` |
| 179 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;"><select class="card-input" value="Ausgang"><option value="Eingang">Eingang</option><option value="Ausgang" selected="">Ausgang</option><option valu` |
| 185 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 186 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 187 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-statement-draft.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUQCpFpB-MOIdv_OxXR_fZiOt0isnKskWPZ2FNTWwF3eOAuuy_O4nR0vFz1MRPEujUSIq1NDmePC5` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"df11d8a2c9a247b2ac7593e005beea0d","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 180 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 181 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input value="Girokonto (DE12500105170648489890)" class="card-input" style=""><butt` |
| 182 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Girokonto-2026-11.csv</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Beschreibung</th>` |
| 183 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Girokonto-2026-11</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Status</th>` |
| 184 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Draft</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Vorläufig</th>` |
| 185 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Einträge</th>` |
| 186 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">19 (19)</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Summe der Einträge</th>` |
| 187 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;">-1.573,38 ¤</td></tr></tbody></table></div><div class="card-embedded-list" style="margin-top:1.25rem;"><div class="list-filters"><input class="list` |
| 188 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 190 | style-Attribut | 255 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 192 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div></div></div><!--Blazor:{"prerenderId":"df11d8a2c9a247b2ac7593e005` |
| 198 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 199 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 200 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/card-user.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVgqdFcWEX5YEiKESFIHBZSS8QfMkvgO2hNfcYItpSZKTj0S7Jscxwrl13vEPc7fwktIClvH3c58s` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"657e6659482842adb42e77d1e3eaa9ae","key":{"locationHash":"D86A8D382061858281B7A328C315` |
| 144 | style-Attribut | 3 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:30%;text-` |
| 145 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">demomwvmokky</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Administrator</th>` |
| 146 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Ja</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Aktiv</th>` |
| 147 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;">Ja</td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Gesperrt bis</th>` |
| 148 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Letzte Anmeldung</th>` |
| 149 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;"></td></tr></tbody></table></div></div><!--Blazor:{"prerenderId":"657e6659482842adb42e77d1e3eaa9ae"}--></div></main>` |
| 155 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 156 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 157 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/change-password.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXcVASbVMeKFnKu_OyZlpfy3P5-rcCjcMS1vMOEOBRsofSIR5H6zBKajHv_Ot448NdTbXDWWzBqPM` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 123 | style-Attribut | 1 | `<h1>Passwort ändern</h1><form method="post" action="/change-password"><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWXcVASbVMeKFnKu_OyZlpfy` |
| 126 | style-Attribut | 1 | `<input id="change-password-current" type="password" autocomplete="current-password" name="_model.CurrentPassword" class="valid" value="" style="">` |
| 129 | style-Attribut | 1 | `<input id="change-password-new" type="password" autocomplete="new-password" name="_model.NewPassword" class="valid" value="" style="">` |
| 132 | style-Attribut | 1 | `<input id="change-password-confirm" type="password" autocomplete="new-password" name="_model.ConfirmPassword" class="valid" value="" style="">` |
| 134 | style-Attribut | 1 | `<div style="margin-top:1.25rem;"><button type="submit">Passwort ändern</button></div></form><!--Blazor:{"prerenderId":"7bff11fc9967415ba8348235d98f2d09"}--></div></main>` |
| 140 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 141 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 142 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/error.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUYd3f4Mc2dJrp5CbN-wRhde7uLAYGfA49Chh49yNCBYZHhJXT8Wtz8bYP9aqsg5y2ap2KvoJOEPy` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 123 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 124 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 125 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/help-hub.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 69 | style-Attribut | 1 | `<div class="input-group input-group-lg help-search-control"><input type="search" class="form-control" id="helpSearch" placeholder="Thema suchen..." aria-label="Hilfethemen suchen"` |
| 120 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="help/js/help-search.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/help-view.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 100 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="help/js/help-search.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/home.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWi9SXruv0MIR9fyoE5DxCZot6CXkW0L1s_HjgaytVTYPU8QAuN339pYmcCeB0hvWrmJNv87XZ5o1` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 123 | style-Attribut | 1 | `<div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-ribbon-content" role="tabpanel" id="ribbon-panel-0" aria-labelledby="ribbon-tab-0"><d` |
| 124 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text">Importieren</span><input multiple="" style="position: absolute;` |
| 126 | style-Attribut | 1 | `<div class="fm-ribbon-mobile-group-panel"><div class="fm-ribbon-mobile-group-header"><button type="button" class="fm-ribbon-mobile-group-title-toggle" aria-controls="ribbon-mobile-` |
| 127 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><input multiple="" style="position: absolute; left: 0px; top: 0px; width: 100%; he` |
| 128 | style-Attribut | 1 | `<div id="ribbon-mobile-menu-0-0" class="fm-ribbon-mobile-menu "><button id="Import-mobile" aria-label="Importieren" title="Importieren" type="button" class="fm-ribbon-mobile-menu-i` |
| 129 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text-inline">Importieren</span><input multiple="" style="position: ab` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/legal.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU5zkebSU0DSd8NwDiSO3YdIA70NHriWpolovbNqSB7FvwP4cehNhvoBb9lHPC9aJaOp2XhRz361O` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 113 | style-Attribut | 1 | `<h1>Registrierung</h1><!--!--><form method="post"><!--!--><!--!--><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWU5zkebSU0DSd8NwDiSO3YdIA70` |
| 116 | style-Attribut | 1 | `<!--!--><input id="username" autocomplete="username" name="_model.Username" class="valid" _bl_90e2b97c-0eb2-4cab-b587-7b89c447eb8d="" style=""><!--!-->` |
| 119 | style-Attribut | 1 | `<!--!--><input id="password" type="password" autocomplete="new-password" name="_model.Password" class="valid" _bl_c1f72d48-b8b3-432c-b5dc-3fb09b561e2e="" style=""><!--!-->` |
| 120 | style-Attribut | 2 | `<!--!--></div><div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;"><!--!--><input id="create-demo-data" type="checkbox" name="_model.CreateDemoData" class="valid` |
| 121 | style-Attribut | 1 | `<label for="create-demo-data">Demodaten anlegen</label></div><div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;"><button type="submit">Registrieren</button><` |
| 127 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 128 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 129 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-accounts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU9RUUU0R-XXyqjU1jelGKvATVfLBv7_0zH8mIiPkEeXJFXzqN0IK72AQocz77F1G2Tz9Zgh2QXjn` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"ca32d90ad75343dfb02aa8a5a6004072","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 46 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#clear"></use></svg></span><span class="text-inline">Suche zurücksetzen</span></button></div></div></div></div` |
| 134 | style-Attribut | 8 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 135 | style-Attribut | 3 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><div style="margin-top:.5rem; display:flex;flex-direction:column;` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-budget-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWD2yJElFMBwuC84NB9OFYPDC6RpQFReUqlPh8zZtkik1lt7Cku7henNie2HnctCCYREid1TI3yxT` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"e24c9801642445cf8993e675c726bae2","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 134 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="2026-11-01" style="">` |
| 136 | style-Attribut | 29 | `<input type="date" name="_to" class="" value="2026-11-30" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th>Na` |
| 138 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"e24c9801642445cf8993e675c726bae2"}--><` |
| 144 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 145 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 146 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-budget-purposes.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV_wN0pL9-DcrlAgns6jo-dqDwtMEmGpzL_g63PXWYWrpVeJgYIuHqGGz-ydUh0zp_BuJJy_uY5Wr` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"1951a4e0626b4dd68f3800dc1131d0e9","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 151 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#chart"></use></svg></span><span class="text-inline">Bericht</span></button></div></div></div></div></div><h3` |
| 152 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="2026-11-01" style="">` |
| 154 | style-Attribut | 117 | `<input type="date" name="_to" class="" value="2026-11-30" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thea` |
| 156 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"1951a4e0626b4dd68f3800dc1131d0e9"}--><` |
| 162 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 163 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 164 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVUCAnPtONJcwKAI1SnoB210TmhKuVnGGzSDHEY12QFsj38SGWH_2TfPzxexPX32hUyklBh0hH74A` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"f753fe5a77334216b0c1cac8014a8299","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 151 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#chart"></use></svg></span><span class="text-inline">Bericht</span></button></div></div></div></div></div><h3` |
| 152 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="2026-11-01" style="">` |
| 154 | style-Attribut | 117 | `<input type="date" name="_to" class="" value="2026-11-30" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thea` |
| 156 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"f753fe5a77334216b0c1cac8014a8299"}--><` |
| 162 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 163 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 164 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-contacts-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV7T8uZzX7oPkqdqfCvudNdCKwy-_MKMWCumXSZcdUyyV9iq9r3sUc4seLzNoMNQaOuXEJt0m0TDh` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"7aa8592385094733b80b4404cee7db98","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 128 | style-Attribut | 44 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#back"></use></svg></span><span class="text-inline">Zurück</span></button></div></div></div></div></div><h3 cl` |
| 129 | style-Attribut | 14 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 130 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"7aa8592385094733b80b4404cee7db98"}--><` |
| 136 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 137 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 138 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-contacts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWX_R59mS4p51PKQAf8rZOAK6GTq_nWxx_Vbe3mBG8xwSQrTjvox89dlXDqIuOwR_JmXP76OA5m8v-` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"5b8e8f46322140d4b980c48eae2a7b4a","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 157 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#clear"></use></svg></span><span class="text-inline">Suche zurücksetzen</span></button></div></div></div></div` |
| 135 | style-Attribut | 38 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 136 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"5b8e8f46322140d4b980c48eae2a7b4a"}--><` |
| 142 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 143 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 144 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-mcp-accesses.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW2Jf69DDgbqLBnuwEUxhl-lG61QZKXg5jUnGVt403YR_6Iuv-HvjOcY3dqpjbh0RwSPPwgr9BD-W` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a8e7de2f7c5b45c1b4491db2aa62f9d9","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 135 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#refresh"></use></svg></span><span class="text-inline">Neu laden</span></button></div></div></div></div></div>` |
| 136 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 138 | style-Attribut | 11 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th>` |
| 140 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><span style="opacity:.6;font-size:.75rem;">Keine Einträge</span></div><!--Blazor:{"prerenderId":"a8e7de2f7c5b45c1b4491db2aa62f9d9"}--></div></main>` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-postings-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXcJEWPQ6VDruyc9G6uM1or3cBwJu-AJDQf9k_Wzq2ALsesJ1vCqeuKlfYamLJK-CIAB30Zy-c8Dn` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"00c0460cbefb4b9eb76ce4fec8b5f706","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 310 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"00c0460cbefb4b9eb76ce4fec8b5f706"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-postings-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXb9T1O69IlgOEF1sVTtXrCVI37mc2phO2g6PV7tTGqQoO3xlBrrg3dKI3TJpV4vMmGlc6N2R9zrH` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"0a95fc4d8d5b4205aaa429016e45a07c","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 274 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"0a95fc4d8d5b4205aaa429016e45a07c"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-postings-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUiVSgkrHplBdadUCsvsgs5tX5J3A5BHTHBpbLL40JlQl3B9xZwvglRuMcZLO4XlLsi1rpbN1yk1m` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"89033993e35843588def8c1cea537aac","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 286 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"89033993e35843588def8c1cea537aac"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-postings-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWU1Tjg9lA5iT03mGg_7Cpu1KNhJGYublKzaWLj8cfkKf3VPJxRN2rLYSbj1rCaTV79_v8ZFlV_Uz9` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"4952eec87fdc42b386d8b940dc939374","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 134 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 47 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide "><thead><tr><th style="width` |
| 139 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"4952eec87fdc42b386d8b940dc939374"}--><` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-savings-plans-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV4uMcLrVpdQ8sfN3yMmSUUej8z9791uO0IwysG1u5HanTUj4-MK2nB7P5ji0WcnO5YDtwioIYJ-D` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"6fe413dc91584d6f8974e0b74ef4bf72","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 14 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 134 | style-Attribut | 4 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 135 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"6fe413dc91584d6f8974e0b74ef4bf72"}--><` |
| 141 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 142 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 143 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-savings-plans.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW6OxJstgE8NYAlx6GPg7GMNxj5nqdJjqAAKs1l8qlFWAY5ljZtBqA3B3JXPSuhSzWFvwdUEX5cWB` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"20499322ba5f4c4db21c4d68e1096771","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 135 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#refresh"></use></svg></span><span class="text-inline">Nur aktive</span></button></div></div></div></div></div` |
| 136 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 138 | style-Attribut | 19 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th` |
| 142 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 172 | style-Attribut | 1 | `</svg></td><td style="width:12%"><svg width="32" height="32" viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">` |
| 176 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 206 | style-Attribut | 1 | `</svg></td><td style="width:12%"><svg width="32" height="32" viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">` |
| 210 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 212 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 242 | style-Attribut | 1 | `</svg></td><td style="width:12%"><svg width="32" height="32" viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">` |
| 246 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 248 | style-Attribut | 11 | `</svg></td></tr><tr style="cursor:pointer;"><td style="width:48px"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:28px;height:28px;border-radius:6px;bord` |
| 251 | style-Attribut | 8 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 253 | style-Attribut | 4 | `</svg></div></div></div><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;height:32px;border` |
| 255 | style-Attribut | 2 | `</svg></div></div></div><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;height:32px;border` |
| 258 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"20499322ba5f4c4db21c4d68e1096771"}--><` |
| 264 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 265 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 266 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-securities-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWDQgeDvh5X50EVz8iXSJR7c1vJU2OnTWqFuvXNF3xdoJndR_pBqO9u2JJE-zxOSUKtEDq2aE6Up8` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"9554c42cf30f4cd899b82ca5d9a45907","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 133 | style-Attribut | 13 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 134 | style-Attribut | 4 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 135 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"9554c42cf30f4cd899b82ca5d9a45907"}--><` |
| 141 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 142 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 143 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-securities-prices.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXrX3Cv-kTQP7lDHGOG3ABHc2HcVSJqOCsAms8OYPhYKg9J_TAUrdG6uWdhILztiJz0lRG1jxDSEB` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"18ea5df01bed4c878dbfb9036eb49851","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 135 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 137 | style-Attribut | 303 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th` |
| 139 | style-Attribut | 1 | `<div style="margin-top:.5rem;"><div class="infinite-sentinel" aria-hidden="true"></div></div><!--Blazor:{"prerenderId":"18ea5df01bed4c878dbfb9036eb49851"}--></div></main>` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-securities.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWTK74KQmsr3_jhavRC8UJlM7iiCphsLA184fHfc4QW5_OeHyDuyYP38n08qV1sfJuWry01FqwoVQ` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"129695f6db904aa1939faeaa4d2422a8","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 141 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#check"></use></svg></span><span class="text-inline">Nur aktive</span></button></div></div></div></div></div><` |
| 142 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 144 | style-Attribut | 24 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th` |
| 145 | style-Attribut | 4 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 146 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"129695f6db904aa1939faeaa4d2422a8"}--><` |
| 152 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 153 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 154 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-statement-drafts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUcBFbnTEVtgAAP3YTis4vzZy_MNeIi3wUyla8w63F_XcavuukZKxhXrHJWryTv3tiTV4Ndk4y6sw` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"4e02398ec3a04ddba91439bc7da326be","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 125 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#save"></use></svg></span><span class="text">Stapelbuchung</span></button><button id="Import" aria-label="Impo` |
| 126 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text">Importieren</span><input multiple="" style="position: absolute;` |
| 130 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#save"></use></svg></span></button><button id="Import-mobile-shortcut" aria-label="Importieren" title="Importi` |
| 131 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><input multiple="" style="position: absolute; left: 0px; top: 0px; width: 100%; he` |
| 136 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#save"></use></svg></span><span class="text-inline">Stapelbuchung</span></button><button id="Import-mobile" ar` |
| 137 | style-Attribut | 31 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text-inline">Importieren</span><input multiple="" style="position: ab` |
| 138 | style-Attribut | 6 | `<div class="generic-list-mobile-cards"><div class="generic-list-mobile-card "><div class="generic-list-mobile-row"><div class="generic-list-mobile-value"><div style="width:32px;hei` |
| 139 | style-Attribut | 1 | `<div style="margin-top:.5rem;"><div class="infinite-sentinel" aria-hidden="true"></div></div><!--Blazor:{"prerenderId":"4e02398ec3a04ddba91439bc7da326be"}--></div></main>` |
| 145 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 146 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 147 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/list-users.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWV_ZxKxEZa1H9XrKbJ52zqdiFQsan0gT1RdssQzILA5c0JRh-LUKrv1GadS2CozEJCY5sfHq2p2dd` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"5f0c30823d454251bf1ec5b4dfa4fc85","key":{"locationHash":"18771C199CDED87DD5A243539664` |
| 127 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#plus"></use></svg></span><span class="text-inline">Neu</span></button></div></div></div></div></div><h3 class` |
| 128 | style-Attribut | 1 | `<input type="date" name="_from" class="" value="" style="">` |
| 130 | style-Attribut | 11 | `<input type="date" name="_to" class="" value="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="fm-table wide fixed-layout"><thead><tr><th>` |
| 132 | style-Attribut | 2 | `<div style="margin-top:.5rem;"><div class="end-of-list" style="opacity:.6;font-size:.65rem;">Listenende</div></div><!--Blazor:{"prerenderId":"5f0c30823d454251bf1ec5b4dfa4fc85"}--><` |
| 138 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 139 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 140 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/login.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXdVWuQyyHhmaIVgKiwShYqKewQVNU9hK1wG-G67FiIfdEZ9Of7n2ciIMgrJG2tE4pC3_yOR6DZ1M` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 113 | style-Attribut | 1 | `<h1>Registrierung</h1><!--!--><form method="post"><!--!--><!--!--><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWXdVWuQyyHhmaIVgKiwShYqKewQ` |
| 116 | style-Attribut | 1 | `<!--!--><input id="username" autocomplete="username" name="_model.Username" class="valid" _bl_e5779189-9c95-48c3-a9ad-63655001cccb="" style=""><!--!-->` |
| 119 | style-Attribut | 1 | `<!--!--><input id="password" type="password" autocomplete="new-password" name="_model.Password" class="valid" _bl_52b259ed-1354-4857-9a69-f43f34b42aa5="" style=""><!--!-->` |
| 120 | style-Attribut | 2 | `<!--!--></div><div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;"><!--!--><input id="create-demo-data" type="checkbox" name="_model.CreateDemoData" class="valid` |
| 121 | style-Attribut | 1 | `<label for="create-demo-data">Demodaten anlegen</label></div><div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;"><button type="submit">Registrieren</button><` |
| 127 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 128 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 129 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/overlay-budget-settings.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWxswLsAuhyPqOcdUTO0RCDvwZT3OK_MdJKZzniedOm6Tpms7vTvVi7riFbvJZ104pNzasXr238PY` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><!--!--><!--!--><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-r` |
| 144 | style-Attribut | 2 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div><` |
| 145 | style-Attribut | 1 | `<div class="budget-report-period" style="font-size:.875rem;color:var(--text-muted,#666);margin-top:-.25rem;margin-bottom:1rem;">01.12.2025<!--!--> – 30.11.2026</div><!--!--><div cl` |
| 154 | style-Attribut | 2 | `<div class="budget-table-wrap table-responsive"><table class="table budget-report-table" style="width:100%;"><thead><tr><th style="text-align:left;">Zeitraum</th><!--!-->` |
| 155 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th><!--!-->` |
| 156 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th><!--!-->` |
| 157 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th><!--!-->` |
| 158 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th></tr></thead><!--!-->` |
| 159 | style-Attribut | 2 | `<tbody></tbody></table></div><h3 class="budget-report-section-title">Kategorien und Zwecke</h3><div class="budget-table-wrap table-responsive"><table class="table budget-report-tab` |
| 160 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th><!--!-->` |
| 161 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th><!--!-->` |
| 162 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th><!--!-->` |
| 163 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th><!--!-->` |
| 164 | style-Attribut | 1 | `<th style="width:1%;"></th></tr></thead><!--!-->` |
| 165 | style-Attribut | 3 | `<tbody></tbody></table></div></div></div><div class="split-center"><div class="split-dialog" style="max-width:600px;"><div style="display:flex;align-items:center;justify-content:sp` |
| 168 | style-Attribut | 1 | `<!--!--><div><div style="display:grid;grid-template-columns: 1fr 1fr;gap:.75rem;"><div><label>ab</label><!--!-->` |
| 169 | style-Attribut | 1 | `<input type="month" class="form-control" style=""></div><!--!-->` |
| 171 | style-Attribut | 1 | `<input type="number" min="1" max="60" class="form-control" style=""></div><!--!-->` |
| 182 | style-Attribut | 1 | `<div><label><input type="checkbox" style=""> Überschrift</label><!--!--><br>` |
| 183 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Verlaufsdiagramm</label><!--!--><br>` |
| 184 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Monatswertetabelle</label><!--!--><br>` |
| 185 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Kategorietabelle</label></div><!--!-->` |
| 190 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Budgeteinträge</label><!--!--><br>` |
| 191 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Summenberechnung für Monatswerte</label><!--!--><br>` |
| 192 | style-Attribut | 1 | `<label><input type="checkbox" style=""> Summenberechnung für Kategorien</label><!--!--><br>` |
| 194 | style-Attribut | 1 | `<div style="margin-top:.5rem;"><label>Betrachtungszeitraum für Kategorien</label><!--!-->` |
| 198 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;margin-top:1rem;"><button class="btn btn-primary">Anwenden</button></div></div></div></div></div></main>` |
| 204 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 205 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 206 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/overlay-confirm-dialog.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUJBck3RYzWYFiky_gbB-PhG8qxXmKNLswPoknO-7XaaBenjWEA19d6pnwKq4hqQg5PoYBYu3QBWl` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 146 | style-Attribut | 1 | `<!--!--><!--!--><div class="split-center confirm-dialog-layer"><div class="split-dialog confirm-dialog confirm-severity-critical" role="dialog" aria-modal="true" aria-labelledby="c` |
| 149 | style-Attribut | 1 | `<div class="confirm-dialog-actions" style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;"><button class="btn secondary" _bl_4e9bd5ac-48d1-443a-8af9-93a2edd6754c=` |
| 153 | style-Attribut | 3 | `<!--!--><div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;"><table class="fm-table card card-table" style="width:100%;"><tbody><tr><th style="width:3` |
| 154 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Art<` |
| 155 | style-Attribut | 2 | `<td style="padding:.5rem .6rem;"><select class="card-input"><option value="Benutzer">Benutzer</option><option value="Bank">Bank</option><option value="Person">Person</option><optio` |
| 156 | style-Attribut | 4 | `<td style="padding:.5rem .6rem;"><div style="position:relative;display:inline-block;width:100%;"><input class="card-input" style=""></div></td></tr><tr><th style="width:30%;text-al` |
| 157 | style-Attribut | 3 | `<td style="padding:.5rem .6rem;"><input class="card-input" style=""></td></tr><tr><th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">Symb` |
| 158 | style-Attribut | 7 | `<td style="padding:.5rem .6rem;"><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:36px;height:36px;border:1px solid var(--border);display:flex;align-items:` |
| 159 | style-Attribut | 5 | `<td style="padding:.5rem .6rem;"><select class="card-input"><option value="Ja">Ja</option><option value="Nein" selected="">Nein</option></select></td></tr></tbody></table></div><!-` |
| 161 | style-Attribut | 2 | `<div style="display:flex;gap:.5rem;align-items:center;margin-bottom:.75rem;"><input placeholder="Neuer Alias" style="flex: 1 1 0%; min-width: 12rem; padding: 0.45rem; border: 1px s` |
| 162 | style-Attribut | 2 | `<button class="btn">Alias hinzufügen</button></div><div style="opacity:.7;">Keine</div></div></div></div><div style="margin-top:1.25rem;"><!--!--><div class="aggregate-chart-wrappe` |
| 167 | style-Attribut | 31 | `<option value="AllHistory">Gesamte Historie</option></select></div><div class="chart" style="--bar-color:#2d6cdf;--bar-neg:#c94;--axis:#555;"><div class="bars-scroll"><div class="b` |
| 169 | style-Attribut | 28 | `<div class="bar-row neg"><div class="bar bar-neg" role="img" aria-label="Periode 2025-01-01: Betrag -54,04" title="01.01.2025 (-54,04)" style="height:29px;"></div><div class="bar b` |
| 177 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 178 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 179 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/overlay-dashboard-filters.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUO9wRcxB67QVB8D6hbVv-wmqWqY2nrDk4rcVY1lTYybuAPitBTqVwJ8PXfIoRgV9CRS5rEo82UjA` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><!--!--><!--!--><!--!-->` |
| 152 | style-Attribut | 25 | `<div class="report-dashboard-page"><h2 class="report-dashboard-heading">Berichts-Dashboard</h2><div class="result-box"><div class="report-chart-layout "><div class="mini-chart" ari` |
| 153 | style-Attribut | 1 | `<th>Gruppe</th><th class="th-current" style="text-align:right;">Betrag</th></tr></thead><!--!-->` |
| 155 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 156 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 157 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 158 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><!--!--><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:ce` |
| 159 | style-Attribut | 7 | `<td>Summe</td><td class="amt-current" style="text-align:right;"><span>0,00</span><button type="button" class="icon-btn small" title="Posten anzeigen"><!--!--><svg><use href="icons/` |
| 160 | style-Attribut | 1 | `<div class="scroll-box option-list"><label class="mk-item line"><input type="checkbox" style=""> Eingang</label><!--!-->` |
| 161 | style-Attribut | 1 | `<label class="mk-item line"><input type="checkbox" style=""> Ausgang</label><!--!-->` |
| 162 | style-Attribut | 1 | `<label class="mk-item line"><input type="checkbox" style=""> Zinsen</label><!--!-->` |
| 163 | style-Attribut | 5 | `<label class="mk-item line"><input type="checkbox" style=""> Steuern</label></div></div><div class="subtype-list" style="margin-top:.5rem;"><div class="group-title" style="margin-b` |
| 165 | style-Attribut | 1 | `<div class="small-empty" style="margin-top:.25rem;">Wirkt auf Verwendungszweck und Buchungsbeschreibung der Buchungen (ODER-verknüpft).</div></div><div class="dialog-actions"><butt` |
| 173 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 174 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 175 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/overlay-home-mass-import.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXunG3fwHiiyZKsReHZiW7gySAWXuYanr2xAKkxPu_HMT_3u02mxZifyg4HbTuNNqwiJsqk3Me88W` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-ribbon-content" role="tabpanel" id="ribbon-panel-0" aria-labelledby="ribbon-t` |
| 122 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text">Importieren</span><!--!--><input multiple="" style="pos` |
| 124 | style-Attribut | 1 | `<div class="fm-ribbon-mobile-group-panel"><div class="fm-ribbon-mobile-group-header"><button type="button" class="fm-ribbon-mobile-group-title-toggle" aria-controls="ribbon-mobile-` |
| 125 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#upload"></use></svg></span><!--!--><input multiple="" style="position: absolute; left: 0px; top: 0px;` |
| 126 | style-Attribut | 1 | `<div id="ribbon-mobile-menu-0-0" class="fm-ribbon-mobile-menu "><button id="Import-mobile" aria-label="Importieren" title="Importieren" type="button" class="fm-ribbon-mobile-menu-i` |
| 127 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#upload"></use></svg></span><span class="text-inline">Importieren</span><!--!--><input multiple="" sty` |
| 143 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 144 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 145 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/overlay-mcp-access-wizard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW72-2hAKvNJ1ykQoyq7yVDyQe8_lA6nJ-C8R2Nu_-4gSeaKo1luV-ZDARNqsmXN80kCxqYmRNEQw` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height: 3px; --mst-loading-bar-top: 0; --mst-loading-bar-mobile-top: 54px; --mst-l` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><!--!--><!--!--><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><div class="fm-r` |
| 133 | style-Attribut | 1 | `<span class="icon" aria-hidden="true"><!--!--><svg><use href="icons/sprite.svg#refresh"></use></svg></span><span class="text-inline">Neu laden</span></button></div></div></div></di` |
| 134 | style-Attribut | 1 | `<!--!--><input type="date" name="_from" class="" _bl_830813d2-ac71-4594-b488-81decb2517a6="" style=""><!--!-->` |
| 136 | style-Attribut | 1 | `<!--!--><input type="date" name="_to" class="" _bl_25543a06-1c60-4d84-b823-9c5a3766dd13="" style=""></div></div><div class="table-responsive generic-list-table-wrap"><table class="` |
| 138 | style-Attribut | 5 | `<div style="margin-top:.5rem;"><span style="opacity:.6;font-size:.75rem;">Keine Einträge</span></div><!--!--><div class="split-center list-overlay"><div class="split-dialog list-ov` |
| 139 | style-Attribut | 3 | `<button class="icon-btn" title="Schließen"><!--!--><svg><use href="icons/sprite.svg#clear"></use></svg></button></div><!--!--><!--!--><!--!--><!--!--><div class="mcp-wizard" style=` |
| 140 | style-Attribut | 1 | `<span style="opacity:.7;">2. Freigabestufe</span><!--!-->` |
| 141 | style-Attribut | 4 | `<span style="opacity:.7;">3. Token</span></div><div style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">Warnung: D` |
| 142 | style-Attribut | 1 | `<input class="card-input" style=""></label><!--!-->` |
| 143 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;"><span>Beschreibung (optional)</span><!--!-->` |
| 144 | style-Attribut | 1 | `<input class="card-input" style=""></label><!--!-->` |
| 147 | style-Attribut | 2 | `<div style="display:flex;flex-direction:column;gap:.6rem;margin-top:.5rem;"><label style="display:flex;flex-direction:column;gap:.25rem;"><span>Ablaufdatum (optional)</span><!--!--` |
| 148 | style-Attribut | 1 | `<input class="card-input" type="date" style=""></label><!--!-->` |
| 149 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;"><span>IP-Bindung (optional)</span><!--!-->` |
| 150 | style-Attribut | 1 | `<input class="card-input" style=""><!--!-->` |
| 151 | style-Attribut | 2 | `<small style="color:var(--muted);">Optional: kommagetrennte Liste von IP-Adressen oder CIDR-Bereichen, von denen der Zugang genutzt werden darf.</small></label></div></details></di` |
| 157 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 158 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 159 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/portfolio-analysis-report.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUc5oEQWIX665YxqoICqocqjmliLVsCpU6BIALi_G4cSjU_h-XLopqJI3KsEVVV6p__wCS9SOUdL3` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"c59e95ffd13e4320babd50885c4b211d","key":{"locationHash":"3670965B5B332ACE30B5F5A60F50` |
| 133 | style-Attribut | 1 | `<div class="portfolio-tile-body"><div class="donut-chart"><div class="donut-chart-ring" role="img" aria-label="Ringdiagramm der Asset Allocation nach Kategorie"><svg viewBox="0 0 3` |
| 135 | style-Attribut | 1 | `<span class="donut-legend-value">60,3%</span></li><li class="donut-legend-item"><span class="donut-swatch" style="background:var(--chart-2)"></span>` |
| 156 | style-Attribut | 3 | `<div class="portfolio-tile-body"><div class="mini-bar-chart" role="img" aria-label="Balkendiagramm der jährlichen Renditen"><div class="mini-bar-chart-bars" style="height:90px;"><d` |
| 158 | style-Attribut | 2 | `<div class="mini-bar-chart-row neg"><div class="mini-bar-chart-bar-wrap" title="2025: 23,5%"><div class="mini-bar-chart-bar negative" style="height:0px;"></div></div><div class="mi` |
| 170 | style-Attribut | 4 | `<div class="portfolio-tile-body"><div class="mini-bar-chart" role="img" aria-label="Balkendiagramm mit Netto-Einzahlungen, Dividenden und realisierten Gewinnen des laufenden Jahres` |
| 172 | style-Attribut | 3 | `<div class="mini-bar-chart-row neg"><div class="mini-bar-chart-bar-wrap" title="Netto-Einzahlungen (dieses Jahr): 0,00"><div class="mini-bar-chart-bar negative" style="height:0px;"` |
| 193 | style-Attribut | 1 | `<option value="InvestedCapital">Eingezahltes Kapital (Yield on Cost)</option></select></div><div class="portfolio-bar-line-chart"><svg viewBox="0 0 1000 325" preserveAspectRatio="n` |
| 224 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 225 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 226 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/register.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXc-lfv2u-BTMDU5AsM_hAihv-rXgsKWU5ycr9xBOEfMTQFXk_SllNazJuLuqU1p10-gIuxUn1AuG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 106 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 113 | style-Attribut | 1 | `<h1>Registrierung</h1><!--!--><form method="post"><!--!--><!--!--><input type="hidden" name="__RequestVerificationToken" value="CfDJ8A01FDFIdqJEllLlLrlmLWXc-lfv2u-BTMDU5AsM_hAihv-r` |
| 116 | style-Attribut | 1 | `<!--!--><input id="username" autocomplete="username" name="_model.Username" class="valid" _bl_9cd9cc21-b656-4964-8297-d588345b0aeb="" style=""><!--!-->` |
| 119 | style-Attribut | 1 | `<!--!--><input id="password" type="password" autocomplete="new-password" name="_model.Password" class="valid" _bl_a0d81daa-d6fd-4ad9-91ba-ca7c5c3a9065="" style=""><!--!-->` |
| 120 | style-Attribut | 2 | `<!--!--></div><div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;"><!--!--><input id="create-demo-data" type="checkbox" name="_model.CreateDemoData" class="valid` |
| 121 | style-Attribut | 1 | `<label for="create-demo-data">Demodaten anlegen</label></div><div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;"><button type="submit">Registrieren</button><` |
| 127 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 128 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 129 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/reports-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXSDevRHdwRIh8n2-_wBgQ8HVw_oK-cR89ns7J6jjVAWrAaiYsNWwrEgV-octsxd5sjVOhp1PGaGt` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a64c806ef2f246579a67691d9c9010fa","key":{"locationHash":"B495229B2AFE13E1BF724555F118` |
| 146 | style-Attribut | 2 | `<span class="icon" aria-hidden="true"><svg><use href="icons/sprite.svg#download"></use></svg></span><span class="text-inline">Excel exportieren</span></button></div></div></div></d` |
| 147 | style-Attribut | 1 | `<div class="budget-report-period" style="font-size:.875rem;color:var(--text-muted,#666);margin-top:-.25rem;margin-bottom:1rem;">01.12.2025 – 30.11.2026</div><div class="budget-line` |
| 156 | style-Attribut | 2 | `<div class="budget-table-wrap table-responsive"><table class="table budget-report-table" style="width:100%;"><thead><tr><th style="text-align:left;">Zeitraum</th>` |
| 157 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th>` |
| 158 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th>` |
| 159 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th>` |
| 160 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th></tr></thead>` |
| 161 | style-Attribut | 2 | `<tbody></tbody></table></div><h3 class="budget-report-section-title">Kategorien und Zwecke</h3><div class="budget-table-wrap table-responsive"><table class="table budget-report-tab` |
| 162 | style-Attribut | 1 | `<th style="text-align:right;">Budget</th>` |
| 163 | style-Attribut | 1 | `<th style="text-align:right;">Istwert</th>` |
| 164 | style-Attribut | 1 | `<th style="text-align:right;">Abweichung</th>` |
| 165 | style-Attribut | 1 | `<th style="text-align:right;">Abw. %</th>` |
| 166 | style-Attribut | 1 | `<th style="width:1%;"></th></tr></thead>` |
| 173 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 174 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 175 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/reports-dashboard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW065bsUXhznVHU4-DvkBv4QsMWkposqHeUXFFaJRMNsUeuYsfgCucfIxV4XNQMt2_QqWAKMr0o6U` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"389a729397e9422c8cb64787bb733474","key":{"locationHash":"AEB7189B51D60082E8030A261EE0` |
| 154 | style-Attribut | 25 | `<div class="report-dashboard-page"><h2 class="report-dashboard-heading">Berichts-Dashboard</h2><div class="result-box"><div class="report-chart-layout "><div class="mini-chart" ari` |
| 155 | style-Attribut | 1 | `<th>Gruppe</th><th class="th-current" style="text-align:right;">Betrag</th></tr></thead>` |
| 157 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 158 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 159 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 160 | style-Attribut | 4 | `<td><div style="display:flex;align-items:center;gap:.5rem;"><div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;jus` |
| 161 | style-Attribut | 1 | `<td>Summe</td><td class="amt-current" style="text-align:right;"><span>0,00</span><button type="button" class="icon-btn small" title="Posten anzeigen"><svg><use href="icons/sprite.s` |
| 167 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 168 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 169 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/reports.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWZOS4fRCbvtubYlxNIc-Y3_Mx4AsVwGkevEpgnDGyO9cAZu8bzUVVq2vLZcU8sYYvIqvFt7PoKLh` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"6470094850f44917954759ee87f6a270","key":{"locationHash":"99D91CCBD6ECEF078A5A1C3F3439` |
| 143 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 144 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 145 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/security-performance-benchmark.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWVB75Dxy-PzHfVh4kKTNHQl0H07Ht4nUMPVwh-_rnyHmQLfKnsyL1mE6gKVcfy46ZmRjgcXKXlJsR` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"a6fff833b7a344e989560765e47f4c98","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 146 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 147 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 148 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/security-performance-cashflows.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWsgTFB9Q1tSm1Z2PjwqvFe2EiG5IKMcfEB4M-Wm9nWhrQcWOU980XFc--uY7qc6A0DSFCsmS6lDG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"fd2b980c280f4d588ff9e51d11cde66c","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 191 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 192 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 193 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/security-performance-metrics.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWWjnUzHDtSzIum3bZKPMidcaJNLPmfrUQP3pG2O4CGS-AtBTlijoakGb-XZnwMgB_xu_eg8c4urSg` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"10573e609822423fb7a297684d1952c9","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 154 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 155 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 156 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/security-performance-overview.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXMSJy82--gJRCuvFpPUaDvfExOiGpLP2PhAMjOK7NUZq_mGlPd7g4SFXpTWbafgJ_vET662zqLwq` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"45222d5c78ba4d6bafc69cff88c6e420","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 158 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 159 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 160 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/security-performance-timeseries.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWXFAWeXyXGdD-E9w8flMZ6SDTVQRNtan84u1fnojhJqdnqDo1-ToUoI9OJxLt3Leea33O9bohhsfV` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"3a6eabaa4b0540879b82c9b87f828958","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 134 | style-Attribut | 1 | `<div class="bar-wrap" b-7k4bvvhqav=""><div class="bar pos " style="height:85%" b-7k4bvvhqav=""></div></div>` |
| 136 | style-Attribut | 1 | `<div class="bar-wrap" b-7k4bvvhqav=""><div class="bar pos ytd" style="height:100%" b-7k4bvvhqav=""></div></div>` |
| 138 | style-Attribut | 24 | `<p class="ytd-note" b-7k4bvvhqav="">* Bis Ende Analysezeitraum</p></section><section aria-label="Monatsrenditen-Heatmap" b-7k4bvvhqav=""><h3 b-7k4bvvhqav="">Monatliche Renditen</h3` |
| 158 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 159 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 160 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/security-performance.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWW_qnaWIGMTmpUa917FlQ0QYvV85gHUgtQOcQdj0yAEkO8O5XjXVGL2PmWi2gRVPI78pe5kx-PbUN` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 121 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--Blazor:{"type":"server","prerenderId":"029bc347d6974c7ca09a3b86be9e6822","key":{"locationHash":"EEE1E5D0C4EC32004AFFF70148CC` |
| 158 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 159 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 160 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-01-profil.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 151 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-profile-tab"><h4 style="m` |
| 156 | style-Attribut | 1 | `<input id="tz" type="text" placeholder="Europe/Berlin" style=""></div><!--!-->` |
| 159 | style-Attribut | 2 | `<div style="display:flex;gap:.5rem;align-items:center;flex-wrap:wrap;"><input type="password" placeholder="AlphaVantage API-Schlüssel eingeben" style="min-width: 280px;"><!--!-->` |
| 160 | style-Attribut | 1 | `<small style="opacity:.8;">Kein Schlüssel vorhanden</small></div></div><!--!-->` |
| 162 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="share-key" type="checkbox" style=""><!--!-->` |
| 165 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="cache-kpis" type="checkbox" style=""><!--!-->` |
| 168 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="show-confirmations" type="checkbox" style=""><!--!-->` |
| 184 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 185 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 186 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-02-benachrichtigungen.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 152 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-notifications-tab"><h4 st` |
| 153 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="notif-monthly" type="checkbox" style=""><!--!-->` |
| 157 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="notif-golden-cross" type="checkbox" style=""><!--!-->` |
| 161 | style-Attribut | 1 | `<div class="setup-checkbox-control"><input id="notif-trend-reversal" type="checkbox" style=""><!--!-->` |
| 164 | style-Attribut | 2 | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;"><label style="min-width:10rem;">Feiertags-Quelle</label><!--!-->` |
| 165 | style-Attribut | 1 | `<select style="width:12rem;"><option value="Memory">Memory</option><!--!-->` |
| 167 | style-Attribut | 1 | `<span style="opacity:.7;">Quelle für den Feiertagskalender: Memory (einfach, nur Land) oder Nager.Date (Land + Region/Counties).</span></div><!--!-->` |
| 169 | style-Attribut | 2 | `<div class="form-row time-row" style="display:flex;align-items:flex-start;gap:.5rem;justify-content:flex-start;flex-wrap:nowrap;"><label style="min-width:10rem;">Uhrzeit (lokal)</l` |
| 170 | style-Attribut | 2 | `<div class="time-group" style="display:flex;align-items:center;gap:.25rem;flex-wrap:nowrap;"><input type="number" min="0" max="23" style="width: 5rem;"><!--!-->` |
| 172 | style-Attribut | 1 | `<input type="number" min="0" max="59" style="width: 5rem;"></div><!--!-->` |
| 173 | style-Attribut | 1 | `<span style="opacity:.7;">Bevorzugte Uhrzeit für die Erinnerung (HH:mm). Standard 09:00.</span></div><!--!-->` |
| 175 | style-Attribut | 2 | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;"><label style="min-width:10rem;">Feiertags-Region</label><!--!-->` |
| 176 | style-Attribut | 2 | `<input placeholder="DE" style="width: 6rem;"><span style="opacity:.7;">Land (z.B. DE) und optional Bundesland/Region (z.B. DE-BY) zur Berücksichtigung gesetzlicher Feiertage.</span` |
| 190 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 191 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 192 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-03-kontoauszuege.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 153 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-statement-tab"><h4 class=` |
| 159 | style-Attribut | 1 | `<input type="number" min="1" style=""></div><!--!-->` |
| 161 | style-Attribut | 1 | `<input type="number" min="1" style=""></div><!--!-->` |
| 163 | style-Attribut | 1 | `<input type="number" min="1" style=""></div><!--!-->` |
| 168 | style-Attribut | 1 | `<input type="checkbox" style=""></div></div><!--!-->` |
| 191 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 192 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 193 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-04-anhaenge.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 154 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-attachment-categories-tab` |
| 155 | style-Attribut | 1 | `<input type="text" maxlength="100" style=""><!--!-->` |
| 156 | style-Attribut | 1 | `<button type="button" class="icon-btn" disabled="" title="Btn_Add"><!--!--><svg class="icon"><use href="icons/sprite.svg#plus"></use></svg></button></div></div><div class="table-re` |
| 157 | style-Attribut | 1 | `<th style="width:10rem;">System</th><!--!-->` |
| 158 | style-Attribut | 1 | `<th style="width:8rem;">Aktionen</th></tr></thead><!--!-->` |
| 159 | style-Attribut | 1 | `<tbody><tr><td colspan="3" style="opacity:.7;">Keine Kategorien</td></tr></tbody></table></div><!--!-->` |
| 172 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 173 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 174 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-05-sicherung.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 155 | style-Attribut | 1 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-backup-tab"><h4 style="ma` |
| 157 | style-Attribut | 2 | `<div style="display:none;"><!--!--><input id="backupFileInput" type="file" _bl_2cdde094-45b3-4c27-b56c-e93d4eb1b98c="" style=""><!--!-->` |
| 158 | style-Attribut | 2 | `<button>Sicherung erstellen</button></div><div class="table-responsive" style="margin-top:.75rem;"><table class="fm-table"><thead><tr><th style="width:11rem;">Erzeugt am</th><!--!-` |
| 160 | style-Attribut | 1 | `<th style="width:6rem;">Größe</th><!--!-->` |
| 161 | style-Attribut | 1 | `<th style="width:6rem;">Herkunft</th><!--!-->` |
| 162 | style-Attribut | 1 | `<th style="width:1%;white-space:nowrap;">Aktionen</th></tr></thead><!--!-->` |
| 175 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 176 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 177 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-06-sicherheit.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 166 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 167 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 168 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-07-security-txt.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 166 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 167 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 168 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-08-well-known.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 166 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 167 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 168 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/inventory/html/mobile/setup-section-09-renditeanalyse.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 1 | script-Element | 1 | `<!DOCTYPE html><html lang="en" data-culture="de"><head><script type="importmap">{"imports":{"js/profile.js":"/js/profile.js","js/financeManager.js":"/js/financeManager.js","js/atta` |
| 5 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 60 | script-Element | 1 | `<link rel="manifest" href="manifest.json"><meta name="fm-xsrf-token" content="CfDJ8A01FDFIdqJEllLlLrlmLWUxXyVIlbUovW_9s27GaoVvCaFO-Gw_oiG89hu1eT9Ae8PXWbB-Gqwgxcsi6htVFhdmDKBvabr_jG` |
| 91 | style-Attribut | 1 | `<body class="dark-mode"><div id="fm-loading-bar" class="mst-loading-bar" style="--mst-loading-bar-height:3px;--mst-loading-bar-top:0;--mst-loading-bar-mobile-top:54px;--mst-loading` |
| 93 | style-Element | 1 | `<style b-w8317ziaus="">@media (max-width: 900px) {` |
| 102 | style-Attribut | 1 | `<div class="app-shell dark-mode"><input type="checkbox" id="nav-toggle" class="nav-toggle" style="">` |
| 114 | style-Attribut | 1 | `<div class="user-area"><div style="margin-bottom:.35rem; font-size:.85rem;"><a href="legal">Impressum</a></div>` |
| 119 | style-Attribut | 1 | `<div class="inner app-inner" style="max-width:none"><!--!--><div class="card-page-content"><!--!--><div class="fm-ribbon single-tab" role="region" aria-label="Application ribbon"><` |
| 150 | style-Attribut | 2 | `<!--!--><div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;"><div role="region" aria-label="Einstellungen"><!--!--><!--!--><!--!--><!--!--><div class="setup` |
| 159 | style-Attribut | 2 | `<span class="setup-section-toggle-icon" aria-hidden="true">−</span></button><div class="setup-section-content"><!--!--><!--!--><div class="setup-tab setup-return-analysis-tab"><h4` |
| 163 | style-Attribut | 1 | `<input id="show-sharpe" type="checkbox" style=""></div><!--!-->` |
| 166 | style-Attribut | 1 | `<input id="risk-free" type="number" step="0.01" min="0" style=""><!--!-->` |
| 174 | script-Element | 1 | `<blazor-focus-on-navigate selector="h1"></blazor-focus-on-navigate><script src="auth.js"></script>` |
| 175 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 176 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script></body></html>` |

### `Docs/design/proposals/variantA/desktop/card-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 110 | HTML-Inline-Eventhandler | 1 | `<form class="space-y-space-md" onsubmit="event.preventDefault();">` |
| 256 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 60.7%;"></div>` |
| 267 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 30.0%;"></div>` |
| 280 | style-Attribut | 1 | `<div class="w-full bg-error/90 hover:bg-error transition-all rounded-b-md" style="height: 18px;"></div>` |
| 292 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 78.5%;"></div>` |
| 303 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 45.0%;"></div>` |
| 315 | style-Attribut | 1 | `<div class="w-full bg-error/90 hover:bg-error transition-all rounded-b-md" style="height: 32px;"></div>` |
| 327 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 67.8%;"></div>` |
| 338 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 34.2%;"></div>` |
| 349 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 85.7%;"></div>` |
| 360 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 53.5%;"></div>` |
| 372 | style-Attribut | 1 | `<div class="w-full bg-error/90 hover:bg-error transition-all rounded-b-md" style="height: 22px;"></div>` |
| 384 | style-Attribut | 1 | `<div class="w-full max-w-[42px] bg-primary-container hover:bg-primary transition-all rounded-t-md" style="height: 100%;"></div>` |
| 412 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-budget-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 8 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 73 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 73 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 243 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 82.6%"></div>` |

### `Docs/design/proposals/variantA/desktop/card-budget-purpose.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/card-budget-rule.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 8 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 73 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 73 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 75 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-contact-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 125 | HTML-Inline-Eventhandler | 1 | `<form class="grid grid-cols-1 md:grid-cols-12 gap-x-gutter gap-y-space-md" onsubmit="event.preventDefault()">` |
| 317 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 323 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 98%;"></div>` |
| 331 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 89%;"></div>` |
| 339 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 84%;"></div>` |
| 347 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 80%;"></div>` |
| 355 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 74%;"></div>` |
| 363 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 70%;"></div>` |
| 371 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 68%;"></div>` |
| 379 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 69%;"></div>` |
| 387 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 77%;"></div>` |
| 395 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 82%;"></div>` |
| 403 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 88%;"></div>` |
| 411 | style-Attribut | 1 | `<div class="w-full bg-primary-container rounded-t transition-all group-hover:bg-primary" style="height: 92%;"></div>` |

### `Docs/design/proposals/variantA/desktop/card-mcp-access-new.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 255 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-mcp-access.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 205 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-2 top-2 text-outline hover:text-on-surface transition-colors" id="btn-toggle-view" onclick="toggleKeyVisibility()" title="Schlüssel anzeigen/verbergen` |
| 209 | HTML-Inline-Eventhandler | 1 | `<button class="h-9 px-space-md rounded-lg bg-surface-container hover:bg-surface-container-high text-on-surface font-label-md text-label-md flex items-center gap-space-xs transition` |
| 258 | HTML-Inline-Eventhandler | 1 | `<button class="w-full h-10 px-space-md rounded-lg bg-surface-container hover:bg-error hover:text-on-error text-error font-label-md text-label-md font-semibold flex items-center jus` |
| 283 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 35%;"></div>` |
| 284 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 50%;"></div>` |
| 285 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 25%;"></div>` |
| 286 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 60%;"></div>` |
| 287 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 80%;"></div>` |
| 288 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 45%;"></div>` |
| 289 | style-Attribut | 1 | `<div class="flex-1 bg-surface-container-high rounded-t" style="height: 90%;"></div>` |
| 290 | style-Attribut | 1 | `<div class="flex-1 bg-primary-container rounded-t" style="height: 65%;"></div>` |
| 291 | style-Attribut | 1 | `<div class="flex-1 bg-primary-container rounded-t" style="height: 100%;"></div>` |
| 292 | style-Attribut | 1 | `<div class="flex-1 bg-primary rounded-t" style="height: 75%;"></div>` |
| 302 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 29.6%"></div>` |
| 344 | HTML-Inline-Eventhandler | 1 | `<button class="px-space-md py-space-xs rounded-lg bg-surface-container hover:bg-surface-container-high text-on-surface font-label-md text-label-md transition-colors" onclick="close` |
| 347 | HTML-Inline-Eventhandler | 1 | `<button class="px-space-md py-space-xs rounded-lg bg-error hover:opacity-90 text-on-error font-label-md text-label-md font-semibold transition-opacity flex items-center gap-space-x` |
| 355 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-mcp-approvals.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 384 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 50.1%;"></div>` |
| 394 | style-Attribut | 1 | `<div class="h-full bg-secondary rounded-full" style="width: 36.9%;"></div>` |
| 404 | style-Attribut | 1 | `<div class="h-full bg-tertiary rounded-full" style="width: 13.0%;"></div>` |
| 441 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-mcp-audit.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/card-mcp-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script>` |
| 37 | style-Element | 1 | `<style>` |
| 59 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style id="fm-canonical">` |
| 124 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 127 | style-Attribut | 1 | `<aside class="fm-aside"><div class="fm-brand"><span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http` |

### `Docs/design/proposals/variantA/desktop/card-posting.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 160 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col gap-space-md" onsubmit="return false;">` |
| 368 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full transition-all duration-500" style="width: 80%"></div>` |

### `Docs/design/proposals/variantA/desktop/card-savings-plan-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 181 | HTML-Inline-Eventhandler | 1 | `<form class="p-space-lg grid grid-cols-1 md:grid-cols-2 gap-space-lg" onsubmit="event.preventDefault();">` |

### `Docs/design/proposals/variantA/desktop/card-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 178 | HTML-Inline-Eventhandler | 1 | `<form class="grid grid-cols-1 md:grid-cols-2 gap-x-space-xl gap-y-space-md" onsubmit="event.preventDefault()">` |

### `Docs/design/proposals/variantA/desktop/card-security-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 193 | style-Attribut | 1 | `<div class="bg-primary h-full transition-all duration-500" style="width: 51%;"></div>` |
| 262 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/card-setup.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 142 | HTML-Inline-Eventhandler | 1 | `<button class="w-full px-space-lg py-space-md flex items-center justify-between bg-surface-container/60 hover:bg-surface-container text-left transition-colors cursor-pointer border` |
| 198 | HTML-Inline-Eventhandler | 1 | `<button class="w-full px-space-lg py-space-md flex items-center justify-between bg-surface-container/60 hover:bg-surface-container text-left transition-colors cursor-pointer border` |
| 236 | HTML-Inline-Eventhandler | 1 | `<button class="w-full px-space-lg py-space-md flex items-center justify-between bg-surface-container/60 hover:bg-surface-container text-left transition-colors cursor-pointer border` |
| 262 | HTML-Inline-Eventhandler | 1 | `<button class="w-full px-space-lg py-space-md flex items-center justify-between bg-surface-container/60 hover:bg-surface-container text-left transition-colors cursor-pointer border` |
| 294 | HTML-Inline-Eventhandler | 1 | `<button class="w-full px-space-lg py-space-md flex items-center justify-between bg-surface-container/60 hover:bg-surface-container text-left transition-colors cursor-pointer border` |
| 357 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 16.8%;"></div>` |
| 394 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/card-statement-draft-entry.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 273 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 74%"></div>` |

### `Docs/design/proposals/variantA/desktop/card-statement-draft.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/card-user.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 153 | HTML-Inline-Eventhandler | 1 | `<form class="space-y-space-md" onsubmit="event.preventDefault();">` |

### `Docs/design/proposals/variantA/desktop/change-password.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 8 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 73 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 73 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 75 | script-Element | 1 | `<script>` |
| 100 | HTML-Inline-Eventhandler | 1 | `<button class="flex items-center gap-x-1.5 px-3 py-1.5 rounded text-on-surface-variant hover:bg-surface-container-high hover:text-on-surface transition-colors font-label-sm text-la` |
| 115 | style-Attribut | 1 | `<span class="material-symbols-outlined text-primary text-[16px]" style="font-variation-settings: 'FILL' 1;">verified_user</span>` |
| 148 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col gap-6" id="passwordChangeForm" onsubmit="event.preventDefault(); showSuccessFeedback();">` |
| 159 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-2.5 p-1 rounded text-on-surface-variant hover:text-on-surface transition-colors" onclick="toggleVisibility('currentPassword', this)" title="Passwort a` |
| 170 | HTML-Inline-Eventhandler | 1 | `<input class="w-full h-10 px-3 pr-10 rounded-lg bg-surface-container-lowest text-on-surface font-data-mono-md text-data-mono-md placeholder:text-outline focus:outline-none focus:bg` |
| 171 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-2.5 p-1 rounded text-on-surface-variant hover:text-on-surface transition-colors" onclick="toggleVisibility('newPassword', this)" title="Passwort anzei` |
| 215 | HTML-Inline-Eventhandler | 1 | `<input class="w-full h-10 px-3 pr-10 rounded-lg bg-surface-container-lowest text-on-surface font-data-mono-md text-data-mono-md placeholder:text-outline focus:outline-none focus:bg` |
| 216 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-2.5 p-1 rounded text-on-surface-variant hover:text-on-surface transition-colors" onclick="toggleVisibility('confirmPassword', this)" title="Passwort a` |
| 237 | HTML-Inline-Eventhandler | 1 | `<button class="w-full h-10 rounded-lg bg-surface-container text-on-surface-variant hover:text-on-surface hover:bg-surface-container-high font-headline-sm text-headline-sm font-medi` |
| 251 | HTML-Inline-Eventhandler | 1 | `<button class="px-5 py-2 rounded-lg bg-surface-container-high text-on-surface font-headline-sm text-headline-sm hover:bg-surface-container transition-colors" onclick="document.getE` |
| 269 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/error.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 84 | style-Attribut | 1 | `<span class="material-symbols-outlined text-error text-[32px] relative z-10" style="font-variation-settings: 'FILL' 1;">` |
| 107 | HTML-Inline-Eventhandler | 1 | `<button class="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-space-lg py-2.5 rounded-lg bg-surface-container text-on-surface font-label-md text-label-md font-me` |

### `Docs/design/proposals/variantA/desktop/help-hub.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 295 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/help-view.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 363 | HTML-Inline-Eventhandler | 1 | `<button class="flex items-center gap-1.5 px-4 py-2 rounded-lg bg-surface-container-high hover:bg-surface-container hover:text-on-surface text-on-surface-variant font-label-md text-` |
| 367 | HTML-Inline-Eventhandler | 1 | `<button class="flex items-center gap-1.5 px-4 py-2 rounded-lg bg-surface-container-high hover:bg-surface-container hover:text-on-surface text-on-surface-variant font-label-md text-` |
| 386 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/home.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/legal.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | HTML-Inline-Eventhandler | 1 | `<a class="inline-flex items-center gap-space-xs text-primary hover:text-surface-tint font-label-md text-label-md transition-colors group" href="#" onclick="window.history.back(); r` |
| 214 | HTML-Inline-Eventhandler | 1 | `<a class="text-primary hover:text-surface-tint inline-flex items-center gap-1" href="#" onclick="window.history.back(); return false;">` |

### `Docs/design/proposals/variantA/desktop/list-accounts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script>` |
| 46 | style-Element | 1 | `<style>` |
| 69 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style id="fm-canonical">` |
| 134 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 137 | style-Attribut | 1 | `<aside class="fm-aside"><div class="fm-brand"><span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http` |

### `Docs/design/proposals/variantA/desktop/list-budget-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 426 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-budget-purposes.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/list-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 135 | HTML-Inline-Eventhandler | 1 | `<tr class="group cursor-pointer bg-surface hover:bg-surface-container-low transition-colors duration-150" onclick="navigateToDetail('b-101')">` |
| 157 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full transition-all duration-300" style="width: 83%"></div>` |
| 166 | HTML-Inline-Eventhandler | 1 | `<tr class="group cursor-pointer bg-surface hover:bg-surface-container-low transition-colors duration-150" onclick="navigateToDetail('b-102')">` |
| 188 | style-Attribut | 1 | `<div class="bg-error h-full rounded-full transition-all duration-300" style="width: 100%"></div>` |
| 197 | HTML-Inline-Eventhandler | 1 | `<tr class="group cursor-pointer bg-surface hover:bg-surface-container-low transition-colors duration-150" onclick="navigateToDetail('b-103')">` |
| 219 | style-Attribut | 1 | `<div class="bg-tertiary-container h-full rounded-full transition-all duration-300" style="width: 96%"></div>` |
| 228 | HTML-Inline-Eventhandler | 1 | `<tr class="group cursor-pointer bg-surface hover:bg-surface-container-low transition-colors duration-150" onclick="navigateToDetail('b-104')">` |
| 250 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full transition-all duration-300" style="width: 69%"></div>` |
| 259 | HTML-Inline-Eventhandler | 1 | `<tr class="group cursor-pointer bg-surface hover:bg-surface-container-low transition-colors duration-150" onclick="navigateToDetail('b-105')">` |
| 281 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full transition-all duration-300" style="width: 81%"></div>` |
| 290 | HTML-Inline-Eventhandler | 1 | `<tr class="group cursor-pointer bg-surface hover:bg-surface-container-low transition-colors duration-150" onclick="navigateToDetail('b-106')">` |
| 312 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full transition-all duration-300" style="width: 54%"></div>` |
| 354 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-contacts-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 12 | script-Element | 1 | `<script id="tailwind-config">` |
| 117 | style-Element | 1 | `<style>` |
| 145 | style-Element | 1 | `<style id="fm-canonical">` |
| 210 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 212 | style-Attribut | 1 | `<aside class="fm-aside"><div class="fm-brand"><span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http` |
| 677 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-contacts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script id="tailwind-config">` |
| 116 | style-Element | 1 | `<style>` |
| 144 | style-Element | 1 | `<style id="fm-canonical">` |
| 209 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 211 | style-Attribut | 1 | `<aside class="fm-aside"><div class="fm-brand"><span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http` |
| 621 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-mcp-accesses.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 155 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container transition-colors cursor-pointer" onclick="window.__selectRow?.(this)">` |
| 186 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container transition-colors cursor-pointer" onclick="window.__selectRow?.(this)">` |
| 217 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container transition-colors cursor-pointer" onclick="window.__selectRow?.(this)">` |
| 248 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container transition-colors cursor-pointer" onclick="window.__selectRow?.(this)">` |
| 279 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container transition-colors cursor-pointer" onclick="window.__selectRow?.(this)">` |
| 310 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container transition-colors cursor-pointer" onclick="window.__selectRow?.(this)">` |
| 346 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container p-space-md rounded-lg flex flex-col gap-space-xs active:bg-surface-container-high cursor-pointer transition-colors" onclick="window.__selectRow?.(t` |
| 369 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container p-space-md rounded-lg flex flex-col gap-space-xs active:bg-surface-container-high cursor-pointer transition-colors" onclick="window.__selectRow?.(t` |
| 392 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container p-space-md rounded-lg flex flex-col gap-space-xs active:bg-surface-container-high cursor-pointer transition-colors" onclick="window.__selectRow?.(t` |
| 415 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container p-space-md rounded-lg flex flex-col gap-space-xs active:bg-surface-container-high cursor-pointer transition-colors" onclick="window.__selectRow?.(t` |
| 438 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container p-space-md rounded-lg flex flex-col gap-space-xs active:bg-surface-container-high cursor-pointer transition-colors" onclick="window.__selectRow?.(t` |
| 461 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container p-space-md rounded-lg flex flex-col gap-space-xs active:bg-surface-container-high cursor-pointer transition-colors" onclick="window.__selectRow?.(t` |
| 496 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-postings-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 12 | script-Element | 1 | `<script id="tailwind-config">` |
| 47 | style-Element | 1 | `<style>` |
| 70 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 135 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 137 | style-Attribut | 1 | `<aside class="fm-aside"><div class="fm-brand"><span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http` |
| 190 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 35.4%"></div>` |
| 218 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-28-01')">` |
| 246 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-27-02')">` |
| 271 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-25-03')">` |
| 296 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-22-04')">` |
| 321 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-18-05')">` |
| 346 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-15-06')">` |
| 371 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-12-07')">` |
| 396 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-08-08')">` |
| 421 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-04-09')">` |
| 446 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-02-10')">` |
| 471 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-01-11')">` |
| 496 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-01-12')">` |
| 521 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container cursor-pointer transition-colors" onclick="openDetail('B-2024-10-01-13')">` |
| 584 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-postings-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 345 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-postings-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 178 | HTML-Inline-Eventhandler | 1 | `<button class="h-9 px-3 flex items-center gap-1.5 rounded bg-primary text-on-primary font-label-md text-label-md hover:bg-primary-container transition-colors shadow-sm" onclick="al` |
| 199 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 229 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 259 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group bg-primary/5" onclick="toggleDetails(this)">` |
| 289 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 319 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 349 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 379 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 409 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 439 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-surface-container-high/60 transition-colors cursor-pointer group" onclick="toggleDetails(this)">` |
| 501 | HTML-Inline-Eventhandler | 1 | `<button class="w-7 h-7 rounded hover:bg-surface-container-high text-outline hover:text-on-surface flex items-center justify-center transition-colors" onclick="closeModal()" type="b` |
| 538 | HTML-Inline-Eventhandler | 1 | `<button class="px-4 py-1.5 rounded bg-surface-container-high text-on-surface hover:bg-surface-variant font-label-md transition-colors" onclick="closeModal()" type="button">` |
| 545 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-postings-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-savings-plans-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 206 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 45.7%;"></div>` |
| 243 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 28.6%;"></div>` |
| 280 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 22.9%;"></div>` |
| 317 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 2.8%;"></div>` |
| 354 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 0%;"></div>` |
| 391 | style-Attribut | 1 | `<div class="h-full bg-outline rounded-full" style="width: 0%;"></div>` |

### `Docs/design/proposals/variantA/desktop/list-savings-plans.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 602 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-securities-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 207 | style-Attribut | 1 | `<div class="bg-primary-container h-1.5 rounded-full" style="width: 51.0%"></div>` |
| 251 | style-Attribut | 1 | `<div class="bg-primary-container h-1.5 rounded-full" style="width: 28.3%"></div>` |
| 295 | style-Attribut | 1 | `<div class="bg-primary-container h-1.5 rounded-full" style="width: 10.0%"></div>` |
| 339 | style-Attribut | 1 | `<div class="bg-primary-container h-1.5 rounded-full" style="width: 6.7%"></div>` |
| 383 | style-Attribut | 1 | `<div class="bg-primary-container h-1.5 rounded-full" style="width: 2.9%"></div>` |
| 427 | style-Attribut | 1 | `<div class="bg-primary-container h-1.5 rounded-full" style="width: 1.1%"></div>` |
| 458 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-securities-prices.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 111 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 81%;"></div>` |

### `Docs/design/proposals/variantA/desktop/list-securities.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 499 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-statement-drafts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 370 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/list-users.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 360 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/login.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 73 | style-Attribut | 1 | `<div class="w-full bg-[#10131a] rounded-[10px] p-8 md:p-10 shadow-2xl relative overflow-hidden" style="border: 1px solid #232a36; box-shadow: 0 12px 36px rgba(0, 0, 0, 0.55);">` |
| 79 | style-Attribut | 1 | `<div class="w-10 h-10 rounded-[10px] bg-[#161b24] flex items-center justify-center shadow-inner transition-transform duration-300 group-hover:scale-105" style="border: 1px solid #2` |
| 98 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col space-y-5" id="loginForm" onsubmit="event.preventDefault(); handleLogin();">` |
| 105 | HTML-Inline-Eventhandler | 2 | `<input autocomplete="email" class="w-full h-11 px-3.5 bg-[#161b24] text-[#f3f4f6] placeholder-[#4b5563] text-body-md font-body-md rounded-[8px] outline-none transition-all duration` |
| 105 | style-Attribut | 1 | `<input autocomplete="email" class="w-full h-11 px-3.5 bg-[#161b24] text-[#f3f4f6] placeholder-[#4b5563] text-body-md font-body-md rounded-[8px] outline-none transition-all duration` |
| 116 | HTML-Inline-Eventhandler | 2 | `<input autocomplete="current-password" class="w-full h-11 px-3.5 pr-11 bg-[#161b24] text-[#f3f4f6] placeholder-[#4b5563] text-body-md font-body-md rounded-[8px] outline-none transi` |
| 116 | style-Attribut | 1 | `<input autocomplete="current-password" class="w-full h-11 px-3.5 pr-11 bg-[#161b24] text-[#f3f4f6] placeholder-[#4b5563] text-body-md font-body-md rounded-[8px] outline-none transi` |
| 117 | HTML-Inline-Eventhandler | 1 | `<button aria-label="Passwort anzeigen oder ausblenden" class="absolute right-3 text-[#9ca3af] hover:text-[#f3f4f6] transition-colors p-1 flex items-center justify-center focus:outl` |
| 130 | style-Attribut | 1 | `<div class="mt-8 pt-5 text-center" style="border-top: 1px solid #1c222c;">` |
| 145 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/overlay-budget-settings.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 336 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/overlay-confirm-dialog.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 188 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/overlay-dashboard-filters.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 388 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/overlay-home-mass-import.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 297 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/overlay-mcp-access-wizard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/portfolio-analysis-report.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/register.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{width:100%;mi` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{width:100%;mi` |
| 69 | script-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/reports-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 135 | style-Attribut | 1 | `<div class="h-full bg-primary" style="width: 100%"></div>` |
| 151 | style-Attribut | 1 | `<div class="h-full bg-secondary-fixed-dim" style="width: 77.7%"></div>` |
| 170 | style-Attribut | 1 | `<div class="h-full bg-tertiary" style="width: 77.7%"></div>` |
| 192 | style-Attribut | 1 | `<div class="h-full bg-primary-container" style="width: 77.7%"></div>` |
| 233 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full transition-all duration-500" style="width: 100%"></div>` |
| 259 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full transition-all duration-500" style="width: 83.1%"></div>` |
| 285 | style-Attribut | 1 | `<div class="bg-error h-full rounded-full transition-all duration-500" style="width: 100%"></div>` |
| 311 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full transition-all duration-500" style="width: 70%"></div>` |
| 337 | style-Attribut | 1 | `<div class="bg-secondary-fixed-dim h-full rounded-full transition-all duration-500" style="width: 86%"></div>` |
| 363 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full transition-all duration-500" style="width: 30%"></div>` |
| 389 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full transition-all duration-500" style="width: 100%"></div>` |
| 415 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full transition-all duration-500" style="width: 40%"></div>` |
| 475 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 100%"></div>` |
| 503 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 83.1%"></div>` |
| 531 | style-Attribut | 1 | `<div class="bg-error h-full rounded-full" style="width: 100%"></div>` |
| 559 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 70%"></div>` |
| 587 | style-Attribut | 1 | `<div class="bg-secondary-fixed-dim h-full rounded-full" style="width: 86%"></div>` |
| 615 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 30%"></div>` |
| 643 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 100%"></div>` |
| 671 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 40%"></div>` |
| 698 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 77.7%"></div>` |
| 716 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/reports-dashboard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 575 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/reports.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 8 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 73 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 73 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 191 | style-Attribut | 1 | `<div class="h-full bg-tertiary rounded-full" style="width: 78.4%;"></div>` |
| 303 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/security-performance-benchmark.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 208 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 72%;"></div>` |
| 237 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 98%;"></div>` |

### `Docs/design/proposals/variantA/desktop/security-performance-cashflows.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/security-performance-metrics.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 207 | style-Attribut | 1 | `<div class="bg-outline h-full" style="width: 78%;" title="Benchmark Anteil"></div>` |
| 208 | style-Attribut | 1 | `<div class="bg-tertiary h-full" style="width: 22%;" title="Alpha Anteil"></div>` |
| 232 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded-full" style="width: 86%;"></div>` |
| 255 | style-Attribut | 1 | `<div class="bg-secondary h-full rounded-full" style="width: 48%;"></div>` |
| 278 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 100%;"></div>` |
| 582 | style-Attribut | 1 | `<div class="bg-error h-full" style="width: 25%;" title="Ungenügend (&lt; 0.5)"></div>` |
| 583 | style-Attribut | 1 | `<div class="bg-secondary h-full" style="width: 35%;" title="Akzeptabel (0.5 - 1.0)"></div>` |
| 584 | style-Attribut | 1 | `<div class="bg-tertiary h-full" style="width: 40%;" title="Hervorragend (&gt; 1.0)"></div>` |

### `Docs/design/proposals/variantA/desktop/security-performance-overview.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/desktop/security-performance-timeseries.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 80 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[16px] text-primary" style="font-variation-settings: 'FILL' 1;">show_chart</span>` |

### `Docs/design/proposals/variantA/desktop/security-performance.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 491 | style-Attribut | 1 | `<div class="bg-primary-container h-full rounded" style="width: 33.1%" title="iShares Core MSCI World (33,1 %)"></div>` |
| 492 | style-Attribut | 1 | `<div class="bg-surface-container-highest h-full" style="width: 66.9%" title="Restliches Portfolio (66,9 %)"></div>` |
| 518 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/desktop/setup-sections.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padding:0;}body{overscroll-behavio` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 146 | HTML-Inline-Eventhandler | 1 | `<button class="w-full h-14 px-gutter flex items-center justify-between text-left bg-surface-container-low hover:bg-surface-container transition-colors cursor-pointer select-none" o` |
| 322 | HTML-Inline-Eventhandler | 1 | `<button class="w-full h-14 px-gutter flex items-center justify-between text-left bg-surface-container-low hover:bg-surface-container transition-colors cursor-pointer select-none" o` |
| 348 | HTML-Inline-Eventhandler | 1 | `<button class="w-full h-14 px-gutter flex items-center justify-between text-left bg-surface-container-low hover:bg-surface-container transition-colors cursor-pointer select-none" o` |
| 371 | HTML-Inline-Eventhandler | 1 | `<button class="w-full h-14 px-gutter flex items-center justify-between text-left bg-surface-container-low hover:bg-surface-container transition-colors cursor-pointer select-none" o` |
| 423 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 16.8%;"></div>` |
| 452 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/mobile/card-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 132 | HTML-Inline-Eventhandler | 1 | `<button class="text-on-surface-variant hover:text-primary transition-colors" onclick="navigator.clipboard.writeText('DE89370501980001234567')" title="In Zwischenablage kopieren" ty` |

### `Docs/design/proposals/variantA/mobile/card-setup.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 327 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/mobile/home.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantA/mobile/list-accounts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script id="tailwind-config">` |
| 46 | style-Element | 1 | `<style>` |
| 69 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 134 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 136 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-m"></aside><header class="fm-topbar fm-topbar-m"><div style="display:flex;align-items:center;gap:10px"><button class="fm-burger"><span class="materi` |
| 165 | style-Attribut | 1 | `<div class="bg-primary h-full" style="width: 70%;" title="Depot (70.7%)"></div>` |
| 166 | style-Attribut | 1 | `<div class="bg-tertiary h-full" style="width: 20%;" title="Tagesgeld (21.4%)"></div>` |
| 167 | style-Attribut | 1 | `<div class="bg-secondary h-full" style="width: 9%;" title="Girokonten (9.0%)"></div>` |
| 168 | style-Attribut | 1 | `<div class="bg-error h-full" style="width: 1%;" title="Kreditkarte (-1.1%)"></div>` |
| 530 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantA/mobile/login.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{width:100%;mi` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{width:100%;mi` |
| 68 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 76 | style-Attribut | 1 | `<span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><rect x="3" y="12" wid` |
| 83 | HTML-Inline-Eventhandler | 1 | `<form class="w-full flex flex-col gap-space-md" onsubmit="event.preventDefault();">` |

### `Docs/design/proposals/variantA/mobile/reports-dashboard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0b0e13;--fm-bg2:#10131a;--fm-bg3:#151922;--fm-border:#232a36;--fm-text:#e1e2ea;--fm-muted:#8e9aa8;--fm-accent:#6d8dff;--fm-active:#1c2333;--fm-hover:#` |

### `Docs/design/proposals/variantB/desktop/card-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 173 | HTML-Inline-Eventhandler | 1 | `<button class="text-on-surface-variant hover:text-primary transition-colors p-1" id="copy-iban-btn" onclick="navigator.clipboard?.writeText('DE89 3704 0044 0532 0130 00')" title="I` |

### `Docs/design/proposals/variantB/desktop/card-budget-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 88 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[36px]" style="font-variation-settings: 'FILL' 1;">shopping_basket</span>` |
| 125 | HTML-Inline-Eventhandler | 1 | `<form class="space-y-space-md" onsubmit="event.preventDefault();">` |

### `Docs/design/proposals/variantB/desktop/card-budget-purpose.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/card-budget-rule.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 7 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 72 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 72 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 125 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[18px]" style="font-variation-settings: 'FILL' 1;">save</span>` |
| 317 | style-Attribut | 1 | `<div class="bg-gradient-to-r from-primary-container to-primary h-full rounded-full transition-all duration-500 shadow-[0_0_12px_rgba(87,241,219,0.5)]" style="width: 82%;"></div>` |

### `Docs/design/proposals/variantB/desktop/card-contact-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 348 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 98.4%;"></div>` |

### `Docs/design/proposals/variantB/desktop/card-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 8 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 73 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 73 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 111 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[30px]" style="font-variation-settings: 'FILL' 1;">bolt</span>` |
| 250 | HTML-Inline-Eventhandler | 1 | `<button class="px-2.5 py-1.5 rounded-lg bg-surface-container-high hover:bg-surface-container-highest text-on-surface font-label-sm text-label-sm flex items-center gap-1 transition-` |
| 367 | HTML-Inline-Eventhandler | 1 | `<button class="px-space-md py-2.5 rounded-lg bg-surface-container-high hover:bg-primary hover:text-on-primary-container text-on-surface font-label-md text-label-md transition-all f` |
| 633 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/card-mcp-access-new.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 107 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[32px] text-primary" style="font-variation-settings: 'FILL' 1;">smart_toy</span>` |
| 384 | HTML-Inline-Eventhandler | 1 | `<button class="w-full py-2.5 px-space-md rounded-lg bg-primary hover:bg-primary-fixed-dim text-on-primary font-label-md font-bold flex items-center justify-center gap-2 shadow-[0_0` |
| 459 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/card-mcp-access.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 80 | style-Attribut | 1 | `<span class="material-symbols-outlined text-primary text-[28px]" style="font-variation-settings: 'FILL' 1;">smart_toy</span>` |
| 142 | HTML-Inline-Eventhandler | 1 | `<form class="space-y-space-md" onsubmit="event.preventDefault();">` |
| 181 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[16px] text-primary" style="font-variation-settings: 'FILL' 1;">check_circle</span>` |
| 256 | HTML-Inline-Eventhandler | 1 | `<button class="flex items-center gap-1 px-3 py-1.5 rounded-lg bg-surface-container-high hover:bg-surface-container-highest text-on-surface font-label-md transition-colors" id="btn-` |
| 260 | HTML-Inline-Eventhandler | 1 | `<button class="flex items-center gap-1 px-3 py-1.5 rounded-lg bg-surface-container-high hover:bg-surface-container-highest text-primary font-label-md transition-colors" onclick="na` |
| 343 | style-Attribut | 1 | `<div class="h-full bg-gradient-to-r from-primary to-secondary rounded-full" style="width: 41.28%;"></div>` |

### `Docs/design/proposals/variantB/desktop/card-mcp-approvals.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 355 | style-Attribut | 1 | `<div class="h-full bg-secondary rounded-full" style="width: 98.7%"></div>` |

### `Docs/design/proposals/variantB/desktop/card-mcp-audit.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/card-mcp-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 94 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[20px]" style="font-variation-settings: 'FILL' 1;">security</span>` |
| 171 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[20px]" style="font-variation-settings: 'FILL' 1;">policy</span>` |
| 183 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[20px]" style="font-variation-settings: 'FILL' 1;">tips_and_updates</span>` |

### `Docs/design/proposals/variantB/desktop/card-posting.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;family=JetBrains+Mono:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{mar` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;family=JetBrains+Mono:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{mar` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/card-savings-plan-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 217 | style-Element | 1 | `}</script><style id="fm-canonical">` |
| 282 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 282 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 370 | style-Attribut | 1 | `<div class="bg-primary h-full transition-all duration-500 rounded-l-full" style="width: 68.3%;"></div>` |
| 371 | style-Attribut | 1 | `<div class="bg-secondary-container h-full" style="width: 31.7%;"></div>` |

### `Docs/design/proposals/variantB/desktop/card-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/card-security-category.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 16 | script-Element | 1 | `<script id="tailwind-config">` |
| 109 | style-Element | 1 | `<style>` |
| 150 | style-Element | 1 | `<style id="fm-canonical">` |
| 215 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 217 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 232 | style-Attribut | 1 | `<span class="material-symbols-outlined text-outline group-hover:text-primary transition-colors" style="font-size: 18px;">arrow_back</span>` |
| 242 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 18px;">save</span>` |
| 246 | style-Attribut | 1 | `<span class="material-symbols-outlined text-outline" style="font-size: 18px;">restart_alt</span>` |
| 250 | style-Attribut | 1 | `<span class="material-symbols-outlined text-error" style="font-size: 18px;">delete</span>` |
| 258 | style-Attribut | 1 | `<span class="material-symbols-outlined text-primary-fixed-dim" style="font-size: 17px;">filter_alt</span>` |
| 262 | style-Attribut | 1 | `<span class="material-symbols-outlined text-outline" style="font-size: 17px;">table_chart</span>` |
| 266 | style-Attribut | 1 | `<span class="material-symbols-outlined text-secondary" style="font-size: 17px;">receipt_long</span>` |
| 290 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col gap-5" onsubmit="event.preventDefault();">` |
| 302 | style-Attribut | 1 | `<span class="material-symbols-outlined absolute right-3 text-primary-container" style="font-size: 20px;">check_circle</span>` |
| 330 | style-Attribut | 1 | `<span class="material-symbols-outlined absolute right-3 top-1/2 -translate-y-1/2 text-outline pointer-events-none" style="font-size: 20px;">expand_more</span>` |
| 367 | style-Attribut | 1 | `<span class="material-symbols-outlined text-primary-fixed-dim" style="font-size: 18px;">terminal</span>` |
| 389 | HTML-Inline-Eventhandler | 1 | `<input class="w-full h-2 bg-surface-container-lowest rounded-lg appearance-none cursor-pointer accent-teal-400" id="allokation-slider" max="100" min="0" oninput="document.getElemen` |
| 421 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 16px;">arrow_forward</span>` |
| 457 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 18px;">open_in_new</span>` |
| 480 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 18px;">open_in_new</span>` |
| 503 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 18px;">open_in_new</span>` |
| 526 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 18px;">open_in_new</span>` |
| 559 | style-Attribut | 1 | `<span class="material-symbols-outlined" style="font-size: 15px;">trending_up</span>` |
| 650 | style-Attribut | 1 | `<div class="h-full bg-primary-container" style="width: 45%;"></div>` |
| 651 | style-Attribut | 1 | `<div class="h-full bg-tertiary" style="width: 2.9%;"></div>` |
| 660 | style-Attribut | 1 | `<span class="material-symbols-outlined text-secondary" style="font-size: 20px;">insights</span>` |

### `Docs/design/proposals/variantB/desktop/card-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 132 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 85%;"></div>` |

### `Docs/design/proposals/variantB/desktop/card-setup.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 464 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/card-statement-draft-entry.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base { html, body { margin:` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base { html, body { margin:` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/card-statement-draft.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 17 | script-Element | 1 | `<script id="tailwind-config">` |
| 110 | style-Element | 1 | `<style>` |
| 151 | style-Element | 1 | `<style id="fm-canonical">` |
| 216 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 218 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 314 | style-Attribut | 1 | `<div class="bg-gradient-to-r from-primary to-secondary h-full rounded-full transition-all duration-500" style="width: 95.2%;"></div>` |

### `Docs/design/proposals/variantB/desktop/card-user.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 333 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/change-password.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 12 | script-Element | 1 | `<script id="tailwind-config">` |
| 33 | style-Element | 1 | `<style>` |
| 77 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 142 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 144 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 200 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col gap-5" id="password-form" onsubmit="event.preventDefault();">` |
| 212 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-3.5 text-on-surface-variant hover:text-on-surface p-1 flex items-center justify-center" onclick="togglePasswordVisibility('current-password', 'eye-cur` |
| 225 | HTML-Inline-Eventhandler | 1 | `<input class="w-full bg-surface-container-lowest text-on-surface text-body-md font-body-md rounded-xl pl-11 pr-12 py-3 placeholder:text-outline focus:outline-none focus:bg-surface-` |
| 226 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-3.5 text-on-surface-variant hover:text-on-surface p-1 flex items-center justify-center" onclick="togglePasswordVisibility('new-password', 'eye-new')"` |
| 270 | HTML-Inline-Eventhandler | 1 | `<input class="w-full bg-surface-container-lowest text-on-surface text-body-md font-body-md rounded-xl pl-11 pr-12 py-3 placeholder:text-outline focus:outline-none focus:bg-surface-` |
| 271 | HTML-Inline-Eventhandler | 1 | `<button class="absolute right-3.5 text-on-surface-variant hover:text-on-surface p-1 flex items-center justify-center" onclick="togglePasswordVisibility('confirm-password', 'eye-con` |
| 298 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/error.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 92 | style-Attribut | 1 | `<span class="material-symbols-outlined text-error text-[32px] select-none" style="font-variation-settings: 'FILL' 1;">` |
| 120 | HTML-Inline-Eventhandler | 1 | `<button class="w-full py-3 px-space-lg rounded-lg bg-surface-container-high/60 hover:bg-surface-container-highest text-on-surface-variant hover:text-on-surface font-label-lg text-l` |
| 136 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/help-hub.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 286 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/help-view.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script>` |
| 32 | style-Element | 1 | `<style>` |
| 76 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style id="fm-canonical">` |
| 141 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 144 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/home.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script id="tailwind-config">` |
| 32 | style-Element | 1 | `<style>` |
| 76 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 141 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 143 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/legal.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 252 | style-Attribut | 1 | `</div></main><footer class="w-full bg-surface-container-lowest py-space-xl"><div class="max-w-7xl mx-auto px-6 lg:px-12 flex flex-col md:flex-row items-center justify-between gap-s` |

### `Docs/design/proposals/variantB/desktop/list-accounts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 17 | script-Element | 1 | `<script id="tailwind-config">` |
| 38 | style-Element | 1 | `<style>` |
| 82 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 147 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 149 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 189 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[14px]" style="font-variation-settings: 'FILL' 1;">trending_up</span>` |
| 223 | style-Attribut | 1 | `<div class="bg-tertiary h-1.5 rounded-full" style="width: 32%"></div>` |
| 251 | style-Attribut | 1 | `<div class="bg-secondary h-1.5 rounded-full" style="width: 68%"></div>` |
| 554 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-budget-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 6 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 71 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 71 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 226 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Haushalt &amp; Lebenshaltung" onclick="window.loc` |
| 250 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Haushalt &amp; Lebenshaltung" onclick="window.loc` |
| 274 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Wohnen &amp; Nebenkosten" onclick="window.locatio` |
| 298 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Wohnen &amp; Nebenkosten" onclick="window.locatio` |
| 322 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Mobilität &amp; Pendeln" onclick="window.location` |
| 346 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Mobilität &amp; Pendeln" onclick="window.location` |
| 370 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Technik &amp; Büroausstattung" onclick="window.lo` |
| 394 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Technik &amp; Büroausstattung" onclick="window.lo` |
| 418 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Gesundheit &amp; Sport" onclick="window.location.` |
| 442 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="ausgabe" data-zweck="Altersvorsorge &amp; Sparrücklage" onclick="windo` |
| 466 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="einnahme" data-zweck="Keine Zuordnung / Einnahmenpool" onclick="window` |
| 490 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container/60 cursor-pointer transition-colors duration-150" data-postenart="einnahme" data-zweck="Keine Zuordnung / Einnahmenpool" onclick="window` |
| 546 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-budget-purposes.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/list-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 202 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/20 hover:bg-surface-container/70 transition-all duration-150" data-category="Lebensmittel, Supermarkt, Drogerie" dat` |
| 236 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full transition-all duration-500 shadow-[0_0_8px_rgba(45,212,191,0.5)]" style="width: 80.5%;"></div>` |
| 246 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/40 hover:bg-surface-container/80 transition-all duration-150" data-category="Hotel, Flüge, Restaurants" data-period=` |
| 280 | style-Attribut | 1 | `<div class="h-full bg-secondary rounded-full transition-all duration-500 shadow-[0_0_8px_rgba(208,188,255,0.4)]" style="width: 53.3%;"></div>` |
| 290 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/20 hover:bg-surface-container/70 transition-all duration-150" data-category="Leasing, Tanken, ÖPNV" data-period="Apr` |
| 327 | style-Attribut | 1 | `<div class="h-full bg-error rounded-full transition-all duration-500 shadow-[0_0_10px_rgba(255,180,171,0.6)]" style="width: 100%;"></div>` |
| 337 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/40 hover:bg-surface-container/80 transition-all duration-150" data-category="Hardware, Cloud-Abos" data-period="Apri` |
| 369 | style-Attribut | 1 | `<div class="h-full bg-tertiary rounded-full transition-all duration-500 shadow-[0_0_8px_rgba(175,224,255,0.4)]" style="width: 94.1%;"></div>` |
| 379 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/20 hover:bg-surface-container/70 transition-all duration-150" data-category="Miete, Strom, Internet" data-period="Ap` |
| 412 | style-Attribut | 1 | `<div class="h-full bg-primary rounded-full transition-all duration-500 shadow-[0_0_8px_rgba(87,241,219,0.5)]" style="width: 97.9%;"></div>` |
| 422 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/40 hover:bg-surface-container/80 transition-all duration-150" data-category="ETF-Depot, Tagesgeld" data-period="Q2 2` |
| 454 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full transition-all duration-500 shadow-[0_0_8px_rgba(45,212,191,0.3)]" style="width: 33.3%;"></div>` |
| 464 | HTML-Inline-Eventhandler | 1 | `<tr class="budget-row group cursor-pointer bg-surface-container/20 hover:bg-surface-container/70 transition-all duration-150" data-category="Fitness, Apotheke" data-period="April 2` |
| 496 | style-Attribut | 1 | `<div class="h-full bg-secondary-container rounded-full transition-all duration-500" style="width: 75%;"></div>` |
| 511 | HTML-Inline-Eventhandler | 1 | `<div class="budget-card p-space-md rounded-xl bg-surface-container/50 active:bg-surface-container-high transition-colors cursor-pointer" data-category="Lebensmittel, Supermarkt, Dr` |
| 542 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 80.5%;"></div>` |
| 551 | HTML-Inline-Eventhandler | 1 | `<div class="budget-card p-space-md rounded-xl bg-surface-container/50 active:bg-surface-container-high transition-colors cursor-pointer" data-category="Hotel, Flüge, Restaurants" d` |
| 582 | style-Attribut | 1 | `<div class="h-full bg-secondary rounded-full" style="width: 53.3%;"></div>` |
| 591 | HTML-Inline-Eventhandler | 1 | `<div class="budget-card p-space-md rounded-xl bg-surface-container/50 active:bg-surface-container-high transition-colors cursor-pointer" data-category="Leasing, Tanken, ÖPNV" data-` |
| 622 | style-Attribut | 1 | `<div class="h-full bg-error rounded-full" style="width: 100%;"></div>` |
| 657 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-contacts-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script id="tailwind-config">` |
| 44 | style-Element | 1 | `<style>` |
| 75 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 140 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 142 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 364 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-contacts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script>` |
| 44 | style-Element | 1 | `<style>` |
| 75 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style id="fm-canonical">` |
| 140 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 143 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 202 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 232 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 262 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 292 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 322 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 352 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 382 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |
| 412 | HTML-Inline-Eventhandler | 1 | `<tr class="hover:bg-teal-500/[0.04] transition-colors cursor-pointer group" onclick="void(0)">` |

### `Docs/design/proposals/variantB/desktop/list-mcp-accesses.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 214 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer relative" data-mode="manual" data-stage="stufe2" data-status="active" onclic` |
| 255 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer relative" data-mode="auto_limit" data-stage="stufe2" data-status="limited" o` |
| 296 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer relative" data-mode="full" data-stage="stufe3" data-status="limited" onclick` |
| 337 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer relative" data-mode="audit_only" data-stage="stufe1" data-status="active" on` |
| 378 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer relative" data-mode="manual" data-stage="stufe2" data-status="limited" oncli` |
| 419 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer relative" data-mode="audit_only" data-stage="stufe1" data-status="active" on` |
| 460 | HTML-Inline-Eventhandler | 1 | `<tr class="group bg-surface-container-low hover:bg-surface-container-high transition-all cursor-pointer opacity-75 relative" data-mode="auto_limit" data-stage="stufe2" data-status=` |
| 507 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer" data-mode="manual" data-stage="st` |
| 542 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer" data-mode="auto_limit" data-stage` |
| 577 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer" data-mode="full" data-stage="stuf` |
| 612 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer" data-mode="audit_only" data-stage` |
| 644 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer" data-mode="manual" data-stage="st` |
| 676 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer" data-mode="audit_only" data-stage` |
| 708 | HTML-Inline-Eventhandler | 1 | `<div class="bg-surface-container-low p-space-md rounded-xl flex flex-col gap-space-md shadow-sm active:scale-[0.99] transition-all cursor-pointer opacity-70" data-mode="auto_limit"` |
| 764 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-postings-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 12 | script-Element | 1 | `<script id="tailwind-config">` |
| 45 | style-Element | 1 | `<style>` |
| 76 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 141 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 143 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/list-postings-contact.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script id="tailwind-config">` |
| 44 | style-Element | 1 | `<style>` |
| 75 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 140 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 142 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/list-postings-savings-plan.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 12 | script-Element | 1 | `<script id="tailwind-config">` |
| 105 | style-Element | 1 | `<style>` |
| 146 | style-Element | 1 | `<style id="fm-canonical">` |
| 211 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 213 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 711 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-postings-security.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 13 | script-Element | 1 | `<script id="tailwind-config">` |
| 106 | style-Element | 1 | `<style>` |
| 147 | style-Element | 1 | `<style id="fm-canonical">` |
| 212 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 214 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 222 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-savings-plans-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 14 | script-Element | 1 | `<script id="tailwind-config">` |
| 107 | style-Element | 1 | `<style>` |
| 148 | style-Element | 1 | `<style id="fm-canonical">` |
| 213 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 215 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 556 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-savings-plans.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 13 | script-Element | 1 | `<script id="tailwind-config">` |
| 106 | style-Element | 1 | `<style>` |
| 147 | style-Element | 1 | `<style id="fm-canonical">` |
| 212 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 214 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 697 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 72%;"></div>` |
| 716 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-securities-categories.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 15 | script-Element | 1 | `<script id="tailwind-config">` |
| 108 | style-Element | 1 | `<style>` |
| 149 | style-Element | 1 | `<style id="fm-canonical">` |
| 214 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 216 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/list-securities-prices.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 15 | script-Element | 1 | `<script id="tailwind-config">` |
| 108 | style-Element | 1 | `<style>` |
| 149 | style-Element | 1 | `<style id="fm-canonical">` |
| 214 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 216 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/list-securities.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 14 | script-Element | 1 | `<script id="tailwind-config">` |
| 107 | style-Element | 1 | `<style>` |
| 148 | style-Element | 1 | `<style id="fm-canonical">` |
| 213 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 215 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 223 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/list-statement-drafts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 16 | script-Element | 1 | `<script id="tailwind-config">` |
| 109 | style-Element | 1 | `<style>` |
| 150 | style-Element | 1 | `<style id="fm-canonical">` |
| 215 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 217 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/list-users.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;family=Plus+Jakarta+Sans:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;family=Plus+Jakarta+Sans:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 160 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer" onclick="navigateToDetail('max.weber')">` |
| 193 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer" onclick="navigateToDetail('sarah.lindemann')">` |
| 226 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer" onclick="navigateToDetail('felix.baumgartner')">` |
| 259 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer" onclick="navigateToDetail('katja.sommerfeld')">` |
| 292 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer" onclick="navigateToDetail('tobias.krueger')">` |
| 325 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer bg-error-container/5" onclick="navigateToDetail('elena.vancea')">` |
| 358 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer" onclick="navigateToDetail('marcus.bergmann')">` |
| 391 | HTML-Inline-Eventhandler | 1 | `<tr class="group hover:bg-surface-container-high/50 transition-colors cursor-pointer bg-error-container/5" onclick="navigateToDetail('jessica.richter')">` |
| 429 | HTML-Inline-Eventhandler | 1 | `<div class="p-4 flex flex-col gap-3 hover:bg-surface-container-high/40 transition-colors cursor-pointer" onclick="navigateToDetail('max.weber')">` |
| 455 | HTML-Inline-Eventhandler | 1 | `<div class="p-4 flex flex-col gap-3 hover:bg-surface-container-high/40 transition-colors cursor-pointer" onclick="navigateToDetail('sarah.lindemann')">` |
| 481 | HTML-Inline-Eventhandler | 1 | `<div class="p-4 flex flex-col gap-3 hover:bg-surface-container-high/40 transition-colors cursor-pointer" onclick="navigateToDetail('felix.baumgartner')">` |
| 507 | HTML-Inline-Eventhandler | 1 | `<div class="p-4 flex flex-col gap-3 hover:bg-surface-container-high/40 transition-colors cursor-pointer bg-error-container/5" onclick="navigateToDetail('elena.vancea')">` |
| 559 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/login.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 77 | style-Attribut | 1 | `<span class="fm-logo" style="background:#1c2333;color:#6d8dff"><svg width="22" height="22" viewbox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><rect x="3" y="12" wid` |
| 85 | HTML-Inline-Eventhandler | 1 | `<form class="space-y-space-md relative z-10" onsubmit="event.preventDefault();">` |
| 124 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/overlay-budget-settings.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 18 | script-Element | 1 | `<script id="tailwind-config">` |
| 111 | style-Element | 1 | `<style>` |
| 152 | style-Element | 1 | `<style id="fm-canonical">` |
| 217 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 219 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 227 | script-Element | 1 | `<script>` |
| 305 | style-Attribut | 1 | `<div class="h-full bg-tertiary-container rounded-full" style="width: 98%;"></div>` |
| 314 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 74%;"></div>` |
| 323 | style-Attribut | 1 | `<div class="h-full bg-secondary rounded-full" style="width: 69%;"></div>` |
| 332 | style-Attribut | 1 | `<div class="h-full bg-primary-container rounded-full" style="width: 61%;"></div>` |
| 428 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/overlay-confirm-dialog.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 228 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/overlay-dashboard-filters.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 351 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/overlay-home-mass-import.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 17 | script-Element | 1 | `<script id="tailwind-config">` |
| 110 | style-Element | 1 | `<style>` |
| 151 | style-Element | 1 | `<style id="fm-canonical">` |
| 216 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 218 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/overlay-mcp-access-wizard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;family=JetBrains+Mono:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{mar` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Inter:wght@100..900&amp;family=JetBrains+Mono:wght@100..900&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{mar` |
| 69 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/desktop/portfolio-analysis-report.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 13 | script-Element | 1 | `<script id="tailwind-config">` |
| 34 | style-Element | 1 | `<style>` |
| 78 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 143 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 145 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 390 | style-Attribut | 1 | `<div class="bg-primary h-1.5 rounded-full" style="width: 40.59%"></div>` |
| 423 | style-Attribut | 1 | `<div class="bg-primary h-1.5 rounded-full" style="width: 12.16%"></div>` |
| 456 | style-Attribut | 1 | `<div class="bg-primary h-1.5 rounded-full" style="width: 8.47%"></div>` |
| 489 | style-Attribut | 1 | `<div class="bg-secondary h-1.5 rounded-full" style="width: 18.00%"></div>` |
| 522 | style-Attribut | 1 | `<div class="bg-secondary-fixed-dim h-1.5 rounded-full" style="width: 12.00%"></div>` |
| 555 | style-Attribut | 1 | `<div class="bg-tertiary-container h-1.5 rounded-full" style="width: 8.00%"></div>` |
| 588 | style-Attribut | 1 | `<div class="bg-primary h-1.5 rounded-full" style="width: 2%"></div>` |

### `Docs/design/proposals/variantB/desktop/register.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 5 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 70 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 70 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 81 | style-Attribut | 1 | `<span class="material-symbols-outlined text-primary text-2xl" style="font-variation-settings: 'FILL' 1;">account_balance_wallet</span>` |
| 96 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col gap-4 relative z-10" onsubmit="event.preventDefault();">` |
| 163 | style-Attribut | 1 | `<span class="material-symbols-outlined text-primary text-base" style="font-variation-settings: 'FILL' 1;">verified_user</span>` |
| 170 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/reports-budget.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 12 | script-Element | 1 | `<script id="tailwind-config">` |
| 33 | style-Element | 1 | `<style>` |
| 77 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 142 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 144 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 217 | style-Attribut | 1 | `<div class="h-full rounded-full bg-primary" style="width: 97.9%"></div>` |
| 257 | style-Attribut | 1 | `<div class="h-full rounded-full bg-primary" style="width: 89.3%"></div>` |
| 300 | style-Attribut | 1 | `<div class="h-full rounded-full bg-gradient-to-r from-secondary to-error" style="width: 100%"></div>` |
| 340 | style-Attribut | 1 | `<div class="h-full rounded-full bg-primary" style="width: 68.9%"></div>` |
| 380 | style-Attribut | 1 | `<div class="h-full rounded-full bg-primary" style="width: 68.8%"></div>` |
| 420 | style-Attribut | 1 | `<div class="h-full rounded-full bg-primary" style="width: 93.5%"></div>` |
| 460 | style-Attribut | 1 | `<div class="h-full rounded-full bg-primary" style="width: 97.5%"></div>` |
| 501 | style-Attribut | 1 | `<div class="h-full rounded-full bg-secondary" style="width: 100%"></div>` |
| 507 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/reports-dashboard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script>` |
| 46 | style-Element | 1 | `<style>` |
| 85 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style id="fm-canonical">` |
| 150 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 153 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 309 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-teal-500/40 to-teal-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125 group-hover:w-4.5" style="height: 65%;">` |
| 313 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-violet-600/40 to-violet-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125 group-hover:w-4.5" style="height: 48%;">` |
| 323 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-teal-500/40 to-teal-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 72%;"></div>` |
| 324 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-violet-600/40 to-violet-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 52%;"></div>` |
| 332 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-teal-500/40 to-teal-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 60%;"></div>` |
| 333 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-violet-600/40 to-violet-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 58%;"></div>` |
| 341 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-teal-500/40 to-teal-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 84%;"></div>` |
| 342 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-violet-600/40 to-violet-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 44%;"></div>` |
| 350 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-teal-500/40 to-teal-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 68%;"></div>` |
| 351 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-violet-600/40 to-violet-400 rounded-t-lg transition-all duration-300 group-hover:brightness-125" style="height: 50%;"></div>` |
| 360 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-teal-500/50 to-teal-300 rounded-t-lg shadow-lg shadow-teal-500/30" style="height: 92%;"></div>` |
| 361 | style-Attribut | 1 | `<div class="w-4 bg-gradient-to-t from-violet-600/50 to-violet-400 rounded-t-lg shadow-lg shadow-violet-500/30" style="height: 56%;"></div>` |
| 751 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/reports.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 164 | style-Attribut | 1 | `<div class="h-full rounded-full bg-gradient-to-r from-secondary-container to-secondary" style="width: 68%;"></div>` |
| 215 | style-Attribut | 1 | `<div class="h-full bg-primary" style="width: 55%;" title="ETFs 55%"></div>` |
| 216 | style-Attribut | 1 | `<div class="h-full bg-tertiary-container" style="width: 30%;" title="Aktien 30%"></div>` |
| 217 | style-Attribut | 1 | `<div class="h-full bg-secondary" style="width: 15%;" title="Krypto 15%"></div>` |

### `Docs/design/proposals/variantB/desktop/security-performance-benchmark.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 16 | script-Element | 1 | `<script id="tailwind-config">` |
| 37 | style-Element | 1 | `<style>` |
| 81 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 146 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 148 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 276 | style-Attribut | 1 | `<circle class="animate-ping" cx="920" cy="64" fill="none" opacity="0.5" r="11" stroke="#57f1db" stroke-width="1.5" style="animation-duration: 3s;"></circle>` |
| 398 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/security-performance-cashflows.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 17 | script-Element | 1 | `<script id="tailwind-config">` |
| 38 | style-Element | 1 | `<style>` |
| 82 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 147 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 149 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/desktop/security-performance-metrics.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 16 | script-Element | 1 | `<script id="tailwind-config">` |
| 37 | style-Element | 1 | `<style>` |
| 81 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 146 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 148 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 187 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 78%"></div>` |
| 215 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 71%"></div>` |
| 240 | style-Attribut | 1 | `<div class="bg-secondary h-full rounded-full" style="width: 64%"></div>` |
| 651 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/security-performance-overview.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 15 | script-Element | 1 | `<script id="tailwind-config">` |
| 36 | style-Element | 1 | `<style>` |
| 80 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 145 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 147 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 161 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[18px]" style="font-variation-settings: 'FILL' 1;">analytics</span>` |
| 299 | style-Attribut | 1 | `<div class="bg-primary h-full rounded-full" style="width: 78%"></div>` |
| 316 | style-Attribut | 1 | `<div class="bg-secondary h-full rounded-full" style="width: 94%"></div>` |
| 333 | style-Attribut | 1 | `<div class="bg-tertiary h-full rounded-full" style="width: 28%"></div>` |
| 457 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/security-performance-timeseries.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 16 | script-Element | 1 | `<script id="tailwind-config">` |
| 37 | style-Element | 1 | `<style>` |
| 81 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 146 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 148 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 589 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/desktop/security-performance.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 14 | script-Element | 1 | `<script id="tailwind-config">` |
| 35 | style-Element | 1 | `<style>` |
| 79 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 144 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 146 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |
| 501 | style-Attribut | 1 | `<div class="w-full bg-primary/70 rounded-t transition-all hover:bg-primary" style="height: 65%;"></div>` |
| 509 | style-Attribut | 1 | `<div class="w-full bg-primary/80 rounded-t transition-all hover:bg-primary" style="height: 72%;"></div>` |
| 517 | style-Attribut | 1 | `<div class="w-full bg-primary rounded-t shadow-lg shadow-primary/30" style="height: 85%;"></div>` |
| 525 | style-Attribut | 1 | `<div class="w-full bg-secondary/40 rounded-t border-t border-dashed border-secondary" style="height: 78%;"></div>` |

### `Docs/design/proposals/variantB/desktop/setup-sections.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 8 | script-Element | 1 | `<script>` |
| 47 | style-Element | 1 | `<style>` |
| 85 | style-Element | 1 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style id="fm-canonical">` |
| 150 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 153 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-b"><div class="fm-brand"><span class="fm-logo" style="background:linear-gradient(135deg,rgba(45,212,191,.18),rgba(139,92,246,.18));color:#2dd4bf"><s` |

### `Docs/design/proposals/variantB/mobile/card-account.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 128 | style-Attribut | 1 | `<span class="material-symbols-outlined text-[18px]" style="font-variation-settings: 'FILL' 1;">save</span>` |
| 343 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 75%;"></div>` |
| 344 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 55%;"></div>` |
| 345 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 40%;"></div>` |
| 352 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 80%;"></div>` |
| 353 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 60%;"></div>` |
| 354 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 45%;"></div>` |
| 361 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 72%;"></div>` |
| 362 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 52%;"></div>` |
| 363 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 38%;"></div>` |
| 394 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary shadow-[0_0_12px_rgba(87,241,219,0.5)] rounded-t-sm" style="height: 88%;"></div>` |
| 395 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error shadow-[0_0_12px_rgba(255,180,171,0.4)] rounded-t-sm" style="height: 64%;"></div>` |
| 396 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary shadow-[0_0_12px_rgba(208,188,255,0.4)] rounded-t-sm" style="height: 52%;"></div>` |
| 403 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 70%;"></div>` |
| 404 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 48%;"></div>` |
| 405 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 42%;"></div>` |
| 412 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 85%;"></div>` |
| 413 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 62%;"></div>` |
| 414 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 46%;"></div>` |
| 421 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 78%;"></div>` |
| 422 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 56%;"></div>` |
| 423 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 44%;"></div>` |
| 430 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 68%;"></div>` |
| 431 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 50%;"></div>` |
| 432 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 36%;"></div>` |
| 439 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 82%;"></div>` |
| 440 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 54%;"></div>` |
| 441 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 56%;"></div>` |
| 448 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 74%;"></div>` |
| 449 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 58%;"></div>` |
| 450 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 32%;"></div>` |
| 457 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 86%;"></div>` |
| 458 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 61%;"></div>` |
| 459 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 50%;"></div>` |
| 466 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-primary/80 group-hover:bg-primary rounded-t-sm transition-all" style="height: 94%;"></div>` |
| 467 | style-Attribut | 1 | `<div class="w-2.5 sm:w-3.5 bg-error/70 group-hover:bg-error rounded-t-sm transition-all" style="height: 70%;"></div>` |
| 468 | style-Attribut | 1 | `<div class="w-2 sm:w-2.5 bg-secondary/80 group-hover:bg-secondary rounded-t-sm transition-all" style="height: 48%;"></div>` |

### `Docs/design/proposals/variantB/mobile/card-setup.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 315 | style-Attribut | 1 | `<div class="h-full bg-primary rounded-full transition-all duration-500 shadow-[0_0_12px_rgba(45,212,191,0.5)]" style="width: 16.8%"></div>` |
| 393 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/mobile/home.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 68 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 68 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |

### `Docs/design/proposals/variantB/mobile/list-accounts.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{width:100%;ma` |
| 3 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{width:100%;ma` |
| 8 | style-Element | 1 | `<style id="fm-canonical">` |
| 73 | style-Attribut | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 73 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 240 | script-Element | 1 | `<script>` |
| 322 | script-Element | 1 | `</script></main><nav class="fixed bottom-0 inset-x-0 z-40 pb-safe bg-surface/90 backdrop-blur-2xl shadow-[0_-1px_16px_rgba(0,0,0,0.5)]" data-active-classes="text-primary font-semib` |

### `Docs/design/proposals/variantB/mobile/login.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | script-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 4 | style-Element | 2 | `<link href="https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:wght,FILL@100..700,0..1&amp;display=swap" rel="stylesheet"><style>@layer base{html,body{margin:0;padd` |
| 69 | style-Attribut | 3 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 69 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 103 | HTML-Inline-Eventhandler | 1 | `<form class="flex flex-col gap-space-md" id="loginForm" onsubmit="event.preventDefault(); handleLoginSubmit();">` |
| 126 | HTML-Inline-Eventhandler | 1 | `<button aria-label="Passwort anzeigen oder verbergen" class="absolute right-3.5 text-on-surface-variant hover:text-on-surface transition-colors focus:outline-none flex items-center` |
| 159 | script-Element | 1 | `<script>` |

### `Docs/design/proposals/variantB/mobile/reports-dashboard.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | script-Element | 1 | `<script src="https://cdn.tailwindcss.com"></script>` |
| 11 | script-Element | 1 | `<script id="tailwind-config">` |
| 46 | style-Element | 1 | `<style>` |
| 85 | style-Element | 1 | `<meta content="web_dashboard" name="shell-type"><style id="fm-canonical">` |
| 150 | style-Element | 1 | `</style><style>:root{--fm-bg:#0a0d12;--fm-bg2:#0e1219;--fm-bg3:#141a24;--fm-border:rgba(255,255,255,.09);--fm-text:#e8eef7;--fm-muted:#94a3b8;--fm-accent:#2dd4bf;--fm-active:rgba(4` |
| 152 | style-Attribut | 1 | `<aside class="fm-aside fm-aside-m"></aside><header class="fm-topbar fm-topbar-m"><div style="display:flex;align-items:center;gap:10px"><button class="fm-burger"><span class="materi` |
| 673 | script-Element | 1 | `<script>` |

### `Docs/projects/task/issue-540-af7eca7062884f85af725658f05055ca-berichte-erweitern/status.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 3 | style-Element | 1 | `<style>body{font-family:sans-serif;max-width:900px;margin:2rem auto;padding:0 1rem}.bar{height:1rem;background:#ddd;border-radius:999px}.bar>div{height:1rem;width:100%;background:#` |

### `Docs/projects/task/issue-560-72333cb9afeb4780a8f17327dd7e744c-mcp-portfolio-aggregat-fuer-we/status.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | style-Element | 1 | `<style>` |
| 23 | style-Attribut | 1 | `<div class="bar"><div style="width:0%"></div></div>` |

### `Docs/projects/task/issue-615-402322e4f20b4dda89951a3e430efcc7-feature-bundle/status.html`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | style-Element | 1 | `<style>` |
| 21 | style-Attribut | 1 | `<div class="progress"><div style="width:100%">100% (3/3 Schritte fertig)</div></div>` |

### `FinanceManager.Web/Components/App.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 10 | script-Element | 1 | `<script src="js/financeManager.js"></script>` |
| 86 | script-Element | 1 | `<script src="auth.js"></script>` |
| 87 | script-Element | 1 | `<script src="scroll.js"></script>` |
| 88 | script-Element | 1 | `<script src="_framework/blazor.web.js"></script>` |
| 92 | script-Element | 1 | `<script src="help/js/help-search.js"></script>` |

### `FinanceManager.Web/Components/BackgroundTaskStatusPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 194 | style-Attribut | 1 | `<div class="bgt-bar" title="@pct%"><div class="bgt-bar-fill" style="width:@pct%"></div></div>` |
| 206 | style-Attribut | 1 | `<div class="bgt-bar" title="@subPct%"><div class="bgt-bar-fill bgt-bar-fill-sub" style="width:@subPct%"></div></div>` |

### `FinanceManager.Web/Components/Layout/MainLayout.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 135 | style-Attribut | 1 | `<div class="inner app-inner" style="@(_useFullWidth ? "max-width:none" : null)">` |
| 296 | style-Attribut | 1 | `// style="max-width:none" attribute would be blocked by the restrictive help CSP` |

### `FinanceManager.Web/Components/Pages/BudgetReport.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 111 | style-Attribut | 1 | `<div class="budget-report budget-report-page" style="margin:1rem auto;max-width:900px;">` |
| 133 | style-Attribut | 1 | `<h2 class="budget-report-title" style="margin-top:0;">@(Localizer?["Budget_Report_Title"].Value ?? "Budget report")</h2>` |
| 134 | style-Attribut | 1 | `<div class="budget-report-period" style="font-size:.875rem;color:var(--text-muted,#666);margin-top:-.25rem;margin-bottom:1rem;">` |
| 159 | style-Attribut | 1 | `<table class="table budget-report-table" style="width:100%;">` |
| 162 | style-Attribut | 1 | `<th style="text-align:left;">@(Localizer?["Budget_Report_Th_Period"].Value ?? "Period")</th>` |
| 163 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Budget"].Value ?? "Budget")</th>` |
| 164 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Actual"].Value ?? "Actual")</th>` |
| 165 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Delta"].Value ?? "Delta")</th>` |
| 166 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["Budget_Report_Th_DeltaPct"].Value ?? "Delta %")</th>` |
| 174 | style-Attribut | 1 | `<td style="text-align:right;">@row.Budget.ToString("N2")</td>` |
| 175 | style-Attribut | 1 | `<td style="text-align:right;">@row.Actual.ToString("N2")</td>` |
| 176 | style-Attribut | 1 | `<td style="text-align:right;">@(row.Delta == 0 ? string.Empty : row.Delta.ToString("N2"))</td>` |
| 177 | style-Attribut | 1 | `<td style="text-align:right;">@(row.DeltaPct == 0 ? string.Empty : row.DeltaPct.ToString("P0"))</td>` |
| 188 | style-Attribut | 1 | `<tr style="font-weight:600;">` |
| 190 | style-Attribut | 1 | `<td style="text-align:right;">@sumBudget.ToString("N2")</td>` |
| 191 | style-Attribut | 1 | `<td style="text-align:right;">@sumActual.ToString("N2")</td>` |
| 192 | style-Attribut | 1 | `<td style="text-align:right;">@(sumDelta == 0 ? string.Empty : sumDelta.ToString("N2"))</td>` |
| 193 | style-Attribut | 1 | `<td style="text-align:right;">@(sumPct == 0 ? string.Empty : sumPct.ToString("P0"))</td>` |
| 206 | style-Attribut | 1 | `<table class="table budget-report-table" style="width:100%;margin-bottom:1rem;">` |
| 209 | style-Attribut | 1 | `<th style="text-align:left;">@(Localizer?["List_Th_Name"].Value ?? "Name")</th>` |
| 210 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Budget"].Value ?? "Budget")</th>` |
| 211 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Actual"].Value ?? "Actual")</th>` |
| 212 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Delta"].Value ?? "Delta")</th>` |
| 213 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["Budget_Report_Th_DeltaPct"].Value ?? "Delta %")</th>` |
| 214 | style-Attribut | 1 | `<th style="width:1%;"></th>` |
| 234 | style-Attribut | 1 | `<tr style="font-weight:600;">` |
| 236 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Budget == 0m ? string.Empty : cat.Budget.ToString("N2"))</td>` |
| 237 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && actual == 0m ? string.Empty : actual.ToString("N2"))</td>` |
| 238 | style-Attribut | 1 | `<td style="text-align:right;">@(delta == 0m ? string.Empty : delta.ToString("N2"))</td>` |
| 239 | style-Attribut | 1 | `<td style="text-align:right;">@(pct == 0m ? string.Empty : pct.ToString("P0"))</td>` |
| 248 | style-Attribut | 1 | `<td style="padding-left:1.5rem;">@p.Name</td>` |
| 249 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && p.Budget == 0m ? string.Empty : p.Budget.ToString("N2"))</td>` |
| 250 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && p.Actual == 0m ? string.Empty : p.Actual.ToString("N2"))</td>` |
| 251 | style-Attribut | 1 | `<td style="text-align:right;">@(p.Delta == 0m ? string.Empty : p.Delta.ToString("N2"))</td>` |
| 252 | style-Attribut | 1 | `<td style="text-align:right;">@(p.DeltaPct == 0m ? string.Empty : p.DeltaPct.ToString("P0"))</td>` |
| 253 | style-Attribut | 1 | `<td style="text-align:right;white-space:nowrap;">` |
| 282 | style-Attribut | 1 | `<tr style="font-weight:600;">` |
| 284 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Budget == 0m ? string.Empty : cat.Budget.ToString("N2"))</td>` |
| 285 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Actual == 0m ? string.Empty : cat.Actual.ToString("N2"))</td>` |
| 286 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && cat.Delta == 0m ? string.Empty : cat.Delta.ToString("N2"))</td>` |
| 287 | style-Attribut | 1 | `<td style="text-align:right;">@(showZeroAsEmpty && cat.DeltaPct == 0m ? string.Empty : cat.DeltaPct.ToString("P0"))</td>` |
| 288 | style-Attribut | 1 | `<td style="text-align:right;white-space:nowrap;">` |
| 309 | style-Attribut | 1 | `<td style="padding-left:1.5rem;">@p.Name</td>` |
| 310 | style-Attribut | 1 | `<td style="text-align:right;">@p.Budget.ToString("N2")</td>` |
| 311 | style-Attribut | 1 | `<td style="text-align:right;">@p.Actual.ToString("N2")</td>` |
| 312 | style-Attribut | 1 | `<td style="text-align:right;">@p.Delta.ToString("N2")</td>` |
| 313 | style-Attribut | 1 | `<td style="text-align:right;">@p.DeltaPct.ToString("P0")</td>` |
| 314 | style-Attribut | 1 | `<td style="text-align:right;white-space:nowrap;">` |
| 334 | style-Attribut | 1 | `<div class="split-dialog" style="max-width:900px;" @onclick:stopPropagation="true">` |
| 335 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 336 | style-Attribut | 1 | `<h3 style="margin:0;font-size:1rem;">@(_vm.PurposePostingsPurpose?.Name ?? (Localizer?["Budget_Report_Postings"].Value ?? "Postings"))</h3>` |
| 350 | style-Attribut | 1 | `<div class="budget-table-wrap table-responsive" style="max-height:60vh;overflow:auto;border:1px solid var(--border-color,#ddd);border-radius:.25rem;">` |
| 351 | style-Attribut | 1 | `<table class="table" style="width:100%;margin:0;">` |
| 354 | style-Attribut | 1 | `<th style="text-align:left;">@(Localizer?["List_Th_Date"].Value ?? "Date")</th>` |
| 355 | style-Attribut | 1 | `<th style="text-align:left;">@(Localizer?["List_Th_Origin"].Value ?? "Origin")</th>` |
| 356 | style-Attribut | 1 | `<th style="text-align:left;">@(Localizer?["List_Th_Description"].Value ?? "Description")</th>` |
| 357 | style-Attribut | 1 | `<th style="text-align:right;">@(Localizer?["List_Th_Amount"].Value ?? "Amount")</th>` |
| 368 | style-Attribut | 1 | `<td style="white-space:nowrap;">` |
| 380 | style-Attribut | 1 | `<td style="text-align:right;">@posting.Amount.ToString("N2")</td>` |
| 394 | style-Attribut | 1 | `<div class="split-dialog" style="max-width:600px;" @onclick:stopPropagation="true">` |
| 395 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 396 | style-Attribut | 1 | `<h3 style="margin:0;font-size:1rem;">@(Localizer?["Budget_Report_Settings"].Value ?? "Settings")</h3>` |

### `FinanceManager.Web/Components/Pages/BudgetReportPostingOriginCell.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | style-Attribut | 1 | `<img src="api/attachments/@_symbolAttachmentId/download" alt="" style="width:18px;height:18px;object-fit:contain;vertical-align:middle;margin-right:.35rem;" />` |

### `FinanceManager.Web/Components/Pages/BudgetReportSettingsOverlay.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | style-Attribut | 1 | `<div style="display:grid;grid-template-columns: 1fr 1fr;gap:.75rem;">` |
| 49 | style-Attribut | 1 | `<div style="margin-top:.5rem;">` |
| 58 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Pages/CardPage.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 45 | style-Attribut | 1 | `<div class="card-layout" style="display:flex;flex-wrap:wrap;gap:1.25rem;align-items:flex-start;">` |
| 46 | style-Attribut | 1 | `<div class="card-layout-main" style="flex:2 1 28rem;min-width:min(28rem,100%);">` |
| 51 | style-Attribut | 1 | `<div class="card-layout-side" style="flex:1 1 16rem;min-width:min(16rem,100%);margin-top:1.25rem;">` |
| 81 | style-Attribut | 1 | `<div style="margin-top:1.25rem;">` |

### `FinanceManager.Web/Components/Pages/ChangePassword.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 40 | style-Attribut | 1 | `<div style="margin-top:1.25rem;">` |

### `FinanceManager.Web/Components/Pages/ContactDetail.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 9 | style-Attribut | 1 | `<div class="contact-aliases" style="padding:1rem;border:1px solid var(--border);border-radius:.5rem;background:var(--panel-bg);margin-top:.75rem;">` |
| 10 | style-Attribut | 1 | `<div style="display:flex;justify-content:space-between;align-items:center;gap:.75rem;margin-bottom:.75rem;">` |
| 11 | style-Attribut | 1 | `<div style="font-weight:600;">@Localizer["LabelAliases"]</div>` |
| 14 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;align-items:center;margin-bottom:.75rem;">` |
| 15 | style-Attribut | 1 | `<input value="@_newAlias" @oninput="OnAliasInput" placeholder="@Localizer["PlaceholderNewAlias"]" style="flex:1;min-width:12rem;padding:.45rem;border:1px solid var(--border);backgr` |
| 21 | style-Attribut | 1 | `<div class="error" style="margin-bottom:.75rem;">@_error</div>` |
| 30 | style-Attribut | 1 | `<div style="opacity:.7;">@Localizer["None"]</div>` |
| 34 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.35rem;">` |
| 37 | style-Attribut | 1 | `<div style="display:flex;justify-content:space-between;align-items:center;gap:.75rem;padding:.4rem .5rem;border:1px solid var(--border);border-radius:.4rem;">` |

### `FinanceManager.Web/Components/Pages/GenericCardPage.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 16 | style-Attribut | 1 | `<p style="opacity:.7;">@(Localizer?["Generic_NoProvider"].Value ?? "No provider")</p>` |
| 22 | style-Attribut | 1 | `<div class="error-msg" style="color:#e66;margin:.5rem 0;padding:.5rem;border:1px solid rgba(230,102,102,.2);background:rgba(230,102,102,.04);border-radius:4px;">@Provider.LastError` |
| 31 | style-Attribut | 1 | `<div class="card-view card-view-responsive" style="margin-top:1.25rem;width:100%;">` |
| 34 | style-Attribut | 1 | `<div class="card-dirty-badge-wrap" style="margin-bottom:.35rem;">` |
| 38 | style-Attribut | 1 | `<table class="fm-table card card-table" style="width:100%;">` |
| 48 | style-Attribut | 1 | `<td class="card-row-cell" style="padding:.5rem .6rem;vertical-align:top;width:@(row.Fields.Count == 1 ? "100%" : "50%");">` |
| 49 | style-Attribut | 1 | `<div class="card-cell-label" style="font-weight:600;display:flex;align-items:center;gap:.35rem;">` |
| 52 | style-Attribut | 1 | `<div class="card-cell-value" style="margin-top:.25rem;">` |
| 56 | style-Attribut | 1 | `<svg class="icon card-field-icon" style="width:16px;height:16px;flex:none;" aria-hidden="true"><use href="icons/sprite.svg#@f.Icon"></use></svg>` |
| 65 | style-Attribut | 1 | `<div class="card-cell-info" style="margin-top:.15rem;color:var(--muted);font-size:.85rem;">@((Localizer != null) ? LocalizeInline(Localizer?[f.InfoText] ?? f.InfoText) : LocalizeIn` |
| 73 | style-Attribut | 1 | `<td colspan="@row.Fields.Count" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">` |
| 91 | style-Attribut | 1 | `<th style="width:30%;text-align:left;vertical-align:top;padding:.5rem .6rem;font-weight:600;">@(Localizer?[f.LabelKey] ?? f.LabelKey)</th>` |
| 92 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;">@RenderEditableField(f)</td>` |
| 97 | style-Attribut | 1 | `<td colspan="2" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">@((Localizer != null) ? LocalizeInline(Localizer?[f.Hint] ?? f.Hint) : LocalizeInline(` |
| 112 | style-Attribut | 1 | `<div class="card-embedded-list" style="margin-top:1.25rem;">` |
| 373 | style-Attribut | 2 | `builder.AddMarkupContent(8, "<div style=\"width:100%;height:100%;display:flex;align-items:center;justify-content:center;color:var(--muted);\"><svg style=\"width:18px;height:18px;op` |

### `FinanceManager.Web/Components/Pages/GenericListPage.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 9 | style-Attribut | 1 | `<p style="opacity:.7;">@(Localizer?["Generic_NoProvider"].Value ?? "No provider")</p>` |
| 45 | style-Attribut | 1 | `<th style="@(string.IsNullOrWhiteSpace(col.Width) ? alignStyle : (alignStyle + $"width:{col.Width}"))" title="@(string.IsNullOrWhiteSpace(col.Title) ? null : col.Title)">@col.Title` |
| 56 | style-Attribut | 1 | `<tr class="@(isMuted ? "muted-row" : null)" style="@rowStyle" @onclick="(()=> OnItemClicked(rec.Item))">` |
| 68 | style-Attribut | 1 | `<td style="@cellStyle" title="@GetCellTitle(cell)">` |
| 87 | style-Attribut | 1 | `<div class="cell-symbol" style="display:flex;align-items:center;gap:.5rem;">` |
| 88 | style-Attribut | 1 | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:28px;height:28px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 97 | style-Attribut | 1 | `<div class="cell-symbol" style="display:flex;align-items:center;gap:.5rem;">` |
| 98 | style-Attribut | 1 | `<div style="width:28px;height:28px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 99 | style-Attribut | 1 | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 119 | style-Attribut | 1 | `<td colspan="@rec.Cells.Count" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;" title="@hintText">@hintText</td>` |
| 125 | style-Attribut | 1 | `<tr><td colspan="99" style="opacity:.6;">@LoadingText</td></tr>` |
| 169 | style-Attribut | 1 | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:32px;height:32px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 173 | style-Attribut | 1 | `<div style="width:32px;height:32px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 174 | style-Attribut | 1 | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 216 | style-Attribut | 1 | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:32px;height:32px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 220 | style-Attribut | 1 | `<div style="width:32px;height:32px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 221 | style-Attribut | 1 | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 265 | style-Attribut | 1 | `<img src="@($"api/attachments/{cell.SymbolId}/download")" alt="symbol" style="width:32px;height:32px;object-fit:contain;border-radius:6px;border:1px solid var(--border);" />` |
| 269 | style-Attribut | 1 | `<div style="width:32px;height:32px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 270 | style-Attribut | 1 | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 289 | style-Attribut | 1 | `<div style="margin-top:.5rem;">` |
| 299 | style-Attribut | 1 | `<span style="opacity:.6;font-size:.75rem;">@EmptyText</span>` |
| 304 | style-Attribut | 1 | `<div class="end-of-list" style="opacity:.6;font-size:.65rem;">@EndOfListText</div>` |

### `FinanceManager.Web/Components/Pages/Home.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 37 | style-Attribut | 1 | `<div class="bar"><div class="bar-inner" style="width:@_vm.UploadPercent%"></div></div>` |
| 151 | style-Attribut | 1 | `<div class="mass-import-actions" style="display:flex;gap:.5rem;justify-content:flex-end;margin-top:.75rem;">` |

### `FinanceManager.Web/Components/Pages/ListPage.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 63 | style-Attribut | 1 | `<div class="split-dialog list-overlay-dialog" style="max-width:@GetOverlayMaxWidth();" @onclick:stopPropagation="true">` |
| 64 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 65 | style-Attribut | 1 | `<h3 style="margin:0;font-size:1rem;">@GetOverlayTitle()</h3>` |

### `FinanceManager.Web/Components/Pages/Login.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 33 | style-Attribut | 1 | `<div style="margin-top:1.25rem;">` |

### `FinanceManager.Web/Components/Pages/Portfolio/PortfolioRiskCard.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 16 | style-Attribut | 1 | `<div class="portfolio-risk-gauge-fill" style="width:@(Data.Volatility.HasValue ? Math.Min(100, (double)(Data.Volatility.Value * 100m)) : 0)%;"></div>` |
| 29 | style-Attribut | 1 | `<div class="portfolio-risk-gauge-fill negative" style="width:@(Data.MaxDrawdown.HasValue ? Math.Min(100, (double)(Math.Abs(Data.MaxDrawdown.Value) * 100m)) : 0)%;"></div>` |
| 42 | style-Attribut | 1 | `<div class="portfolio-risk-gauge-fill" style="width:@(Data.SharpeRatio.HasValue ? Math.Min(100, Math.Max(0, (double)Data.SharpeRatio.Value) * SharpeRatioGaugeScale) : 0)%;"></div>` |
| 55 | style-Attribut | 1 | `<div class="portfolio-risk-gauge-fill" style="width:@(Data.Beta.HasValue ? Math.Min(100, Math.Max(0, (double)Data.Beta.Value) * BetaGaugeScale) : 0)%;"></div>` |

### `FinanceManager.Web/Components/Pages/Register.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 50 | style-Attribut | 1 | `<div style="margin-top:1rem;display:flex;align-items:center;gap:.6rem;">` |
| 55 | style-Attribut | 1 | `<div style="margin-top:1.25rem;display:flex;gap:.5rem;align-items:center;">` |

### `FinanceManager.Web/Components/Pages/ReportDashboard.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 81 | style-Attribut | 1 | `<label class="chk" style="margin-left:1rem;"><input type="checkbox" @bind="_includeDividendRelated" @bind:after="OnIncludeDividendRelatedChanged" /> @Localizer["Label_IncludeDivide` |
| 83 | style-Attribut | 1 | `<div class="row inline" style="margin-top:.5rem;align-items:center;">` |
| 84 | style-Attribut | 1 | `<label style="margin-right:.5rem;">@Localizer["Label_DateKind"]</label>` |
| 92 | style-Attribut | 1 | `<div class="row inline" style="margin-top:.5rem;align-items:center;">` |
| 93 | style-Attribut | 1 | `<label style="margin-right:.5rem;">@Localizer["Label_SavingsPlanPostingSource"]</label>` |
| 154 | style-Attribut | 1 | `<th style="text-align:right;">@Localizer["ProjectionDetails_Amount"]</th>` |
| 169 | style-Attribut | 1 | `<td style="text-align:right;">@item.Amount.ToString("N2")</td>` |
| 199 | style-Attribut | 1 | `<th style="text-align:right;">@Localizer["ProjectionDetails_Amount"]</th>` |
| 211 | style-Attribut | 1 | `<td style="text-align:right;">@(item.Amount?.ToString("N2") ?? "-")</td>` |
| 256 | style-Attribut | 1 | `<th style="text-align:right;">@Localizer["Postings_Th_Amount"]</th>` |
| 266 | style-Attribut | 1 | `<td style="text-align:right;">@p.Amount.ToString("N2")</td>` |
| 272 | style-Attribut | 1 | `<td colspan="3" style="font-weight:600;">@Localizer["Postings_Total"]</td>` |
| 273 | style-Attribut | 1 | `<td style="text-align:right;font-weight:600;">@_vm!.PostingsOverlayTotalAmount.ToString("N2")</td>` |
| 309 | style-Attribut | 1 | `<div class="bar-inner @(bp.Sum>=0?"pos":"neg")" style="height:@(h)px"></div>` |
| 324 | style-Attribut | 1 | `<div class="allocation-track"><div class="allocation-bar @(item.Amount>=0?"pos":"neg")" style="width:@width%"></div></div>` |
| 334 | style-Attribut | 1 | `<div class="pie" style="background:@BuildPieGradient(slices)"></div>` |
| 338 | style-Attribut | 1 | `<div class="pie-legend-item"><span class="pie-color" style="background:@PieColors[i % PieColors.Length]"></span><span>@slices[i].Label</span><strong>@slices[i].Amount.ToString("N2"` |
| 349 | style-Attribut | 1 | `<th style="width:24px;"></th>` |
| 352 | style-Attribut | 2 | `@if(ShowPreviousColumns){<th class="th-prev" style="text-align:right;">@PreviousHeaderLabel</th><th class="th-prev" style="text-align:right;">@Localizer["Th_DeltaPrev"]</th>}` |
| 353 | style-Attribut | 2 | `@if(_compareYear){<th class="th-year" style="text-align:right;">@YearHeaderLabel</th><th class="th-year" style="text-align:right;">@Localizer["Th_DeltaYear"]</th>}` |
| 354 | style-Attribut | 1 | `<th class="th-current" style="text-align:right;">@Localizer["Th_Amount"]</th>` |
| 355 | style-Attribut | 1 | `@if(ShowProjectionColumn){<th class="th-projection" style="text-align:right;">@Localizer["Th_Projection"]</th>}` |
| 375 | style-Attribut | 1 | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 378 | style-Attribut | 1 | `<div style="width:24px;height:24px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;">` |
| 379 | style-Attribut | 1 | `<img src="@($"api/attachments/{symTop}/download")" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 384 | style-Attribut | 1 | `<div style="width:24px;height:24px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 385 | style-Attribut | 1 | `<svg style="width:16px;height:16px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 392 | style-Attribut | 2 | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(top.PreviousAmount.HasValue? top.PreviousAmount.Value.ToString("N2") : "-")</span>@if(top.PreviousAm` |
| 393 | style-Attribut | 2 | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(top.YearAgoAmount.HasValue? top.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(top.YearAgoAmount.HasVa` |
| 394 | style-Attribut | 1 | `<td class="amt-current" style="text-align:right;"><span>@top.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick="` |
| 397 | style-Attribut | 1 | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 426 | style-Attribut | 1 | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 429 | style-Attribut | 1 | `<div style="width:20px;height:20px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;">` |
| 430 | style-Attribut | 1 | `<img src="@($"api/attachments/{symChild}/download")" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 435 | style-Attribut | 1 | `<div style="width:20px;height:20px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 436 | style-Attribut | 1 | `<svg style="width:14px;height:14px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 443 | style-Attribut | 2 | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(child.PreviousAmount.HasValue? child.PreviousAmount.Value.ToString("N2") : "-")</span>@if(child.Prev` |
| 444 | style-Attribut | 2 | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(child.YearAgoAmount.HasValue? child.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(child.YearAgoAmount` |
| 445 | style-Attribut | 1 | `<td class="amt-current" style="text-align:right;"><span>@child.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick` |
| 448 | style-Attribut | 1 | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 468 | style-Attribut | 1 | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 471 | style-Attribut | 1 | `<div style="width:20px;height:20px;border:1px solid var(--border);display:flex;align-items:center;justify-content:center;overflow:hidden;border-radius:6px;">` |
| 472 | style-Attribut | 1 | `<img src="@($"api/attachments/{symGrand}/download")" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 477 | style-Attribut | 1 | `<div style="width:20px;height:20px;border-radius:6px;border:1px dashed var(--border);display:flex;align-items:center;justify-content:center;color:var(--muted);">` |
| 478 | style-Attribut | 1 | `<svg style="width:14px;height:14px;opacity:.6;"><use href="icons/sprite.svg#image" /></svg>` |
| 485 | style-Attribut | 2 | `@if(ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(grand.PreviousAmount.HasValue? grand.PreviousAmount.Value.ToString("N2") : "-")</span>@if(grand.Prev` |
| 486 | style-Attribut | 2 | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(grand.YearAgoAmount.HasValue? grand.YearAgoAmount.Value.ToString("N2") : "-")</span>@if(grand.YearAgoAmount` |
| 487 | style-Attribut | 1 | `<td class="amt-current" style="text-align:right;"><span>@grand.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclick` |
| 490 | style-Attribut | 1 | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 515 | style-Attribut | 2 | `@if(_vm!.ShowPreviousColumns){<td class="amt-prev" style="text-align:right;"><span>@(totals.Prev.HasValue ? totals.Prev.Value.ToString("N2") : "-")</span>@if(totals.Prev.HasValue){` |
| 516 | style-Attribut | 2 | `@if(_compareYear){<td class="amt-year" style="text-align:right;"><span>@(totals.Year.HasValue ? totals.Year.Value.ToString("N2") : "-")</span>@if(totals.Year.HasValue){<button type` |
| 517 | style-Attribut | 1 | `<td class="amt-current" style="text-align:right;"><span>@totals.Amount.ToString("N2")</span><button type="button" class="icon-btn small" title="@Localizer["Postings_Open"]" @onclic` |
| 520 | style-Attribut | 1 | `<td class="amt-projection projection-cell" style="text-align:right;">` |
| 603 | style-Attribut | 1 | `<div class="subtype-list" style="margin-top:.5rem;">` |
| 604 | style-Attribut | 1 | `<div class="group-title" style="margin-bottom:.25rem;">@Localizer["FilterGroup_BankTypes"]</div>` |
| 615 | style-Attribut | 1 | `<div class="subtype-list" style="margin-top:.5rem;">` |
| 616 | style-Attribut | 1 | `<div class="group-title" style="margin-bottom:.25rem;">@Localizer["FilterGroup_SecurityTypes"]</div>` |
| 626 | style-Attribut | 1 | `<div class="subtype-list" style="margin-top:.5rem;">` |
| 627 | style-Attribut | 1 | `<div class="group-title" style="margin-bottom:.25rem;">@Localizer["FilterGroup_TextFilters"]</div>` |
| 631 | style-Attribut | 1 | `<div class="mk-item line" style="display:flex;justify-content:space-between;align-items:center;gap:.5rem;">` |
| 633 | style-Attribut | 2 | `<button type="button" class="btn secondary" style="padding:.1rem .4rem;" title="@Localizer["TextFilter_Remove"]" aria-label="@Localizer["TextFilter_Remove"]" @onclick="(()=> _vm!.R` |
| 636 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;align-items:center;margin-top:.25rem;">` |
| 637 | style-Attribut | 1 | `<input type="text" maxlength="@TextFilterList.MaxEntryLength" style="flex:1;" placeholder="@Localizer["TextFilter_Placeholder"]" @bind="_vm!.NewTextFilterInput" @bind:event="oninpu` |
| 640 | style-Attribut | 1 | `<div class="small-empty" style="margin-top:.25rem;">@Localizer["TextFilter_Hint"]</div>` |

### `FinanceManager.Web/Components/Pages/Securities/TimeSeriesTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 37 | style-Attribut | 1 | `style="height:@(height.ToString("F0"))%"></div>` |
| 75 | style-Attribut | 1 | `<span class="heatmap-cell" role="cell" style="background:@bg" title="@year/@m: @label"` |

### `FinanceManager.Web/Components/Pages/Setup/SecurityTxtSettingsTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 14 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["SetupSecurityTxt_Title"]</h4>` |
| 26 | style-Attribut | 1 | `<fieldset class="form-grid" disabled="@_vm.Busy" style="border:0;padding:0;margin:0;min-width:0;">` |

### `FinanceManager.Web/Components/Pages/Setup/SetupAttachmentCategoriesTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 10 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["AttachmentCategories_TabTitle"]</h4>` |
| 30 | style-Attribut | 1 | `<div class="error" style="margin:.5rem 0;">@_vm!.LastError</div>` |
| 34 | style-Attribut | 1 | `<div class="success" style="margin:.5rem 0;">@Localizer["AttachmentCategories_ActionSuccess"]</div>` |
| 37 | style-Attribut | 1 | `<div class="table-responsive" style="margin-top:.5rem;">` |
| 42 | style-Attribut | 1 | `<th style="width:10rem;">@Localizer["AttachmentCategories_Th_IsSystem"]</th>` |
| 43 | style-Attribut | 1 | `<th style="width:8rem;">@Localizer["AttachmentCategories_Th_Actions"]</th>` |
| 49 | style-Attribut | 1 | `<tr><td colspan="3" style="opacity:.7;">@Localizer["AttachmentCategories_NoEntries"]</td></tr>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupBackupTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 9 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["SetupBackup_Titel"]</h4>` |
| 12 | style-Attribut | 1 | `<div style="display:none;">` |
| 19 | style-Attribut | 1 | `<div class="error" style="margin-top:.5rem;">@_vm!.LastError</div>` |
| 22 | style-Attribut | 1 | `<div class="table-responsive" style="margin-top:.75rem;">` |
| 26 | style-Attribut | 1 | `<th style="width:11rem;">@Localizer["SetupBackup_Th_Created"]</th>` |
| 28 | style-Attribut | 1 | `<th style="width:6rem;">@Localizer["SetupBackup_Th_Size"]</th>` |
| 29 | style-Attribut | 1 | `<th style="width:6rem;">@Localizer["SetupBackup_Th_Source"]</th>` |
| 30 | style-Attribut | 1 | `<th style="width:1%;white-space:nowrap;">@Localizer["SetupBackup_Th_Actions"]</th>` |
| 51 | style-Attribut | 1 | `<td style="white-space:nowrap;display:flex;gap:.25rem;">` |
| 131 | style-Attribut | 1 | `<div style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Pages/Setup/SetupMcpTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 13 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;margin-bottom:.75rem;">` |
| 14 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Settings"]</h4>` |
| 15 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 16 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 21 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_Enabled_Hint"]</small>` |
| 24 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 29 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_WriteAccess_Hint"]</small>` |
| 37 | style-Attribut | 1 | `<div style="font-size:.85rem;color:var(--muted);margin-top:.4rem;">@L["McpSecurity_Switches_Hint"]</div>` |
| 49 | style-Attribut | 1 | `<div class="mcp-disabled-hint" style="color:var(--muted);">@L["McpSetup_DisabledHint"]</div>` |
| 53 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;gap:.75rem;margin-bottom:.5rem;">` |
| 54 | style-Attribut | 1 | `<h4 style="margin:0;">@L["McpSetup_Section_Accesses"]</h4>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupNotificationsTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["Notifications_TabTitle"]</h4>` |
| 53 | style-Attribut | 1 | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;">` |
| 54 | style-Attribut | 1 | `<label style="min-width:10rem;">@Localizer["Notifications_Holidays_Provider"]</label>` |
| 55 | style-Attribut | 1 | `<select @bind="_vm.Model.HolidayProvider" @bind:after="(()=> _vm.OnProviderChanged())" style="width:12rem;">` |
| 59 | style-Attribut | 1 | `<span style="opacity:.7;">@Localizer["Notifications_Holidays_Provider_Help"]</span>` |
| 62 | style-Attribut | 1 | `<div class="form-row time-row" style="display:flex;align-items:flex-start;gap:.5rem;justify-content:flex-start;flex-wrap:nowrap;">` |
| 63 | style-Attribut | 1 | `<label style="min-width:10rem;">@Localizer["Notifications_MonthlyReminder_Time"]</label>` |
| 64 | style-Attribut | 1 | `<div class="time-group" style="display:flex;align-items:center;gap:.25rem;flex-wrap:nowrap;">` |
| 65 | style-Attribut | 1 | `<input type="number" min="0" max="23" style="width:5rem;" @bind="_vm.Hour" @bind:after="(()=> _vm.OnTimeChanged())" />` |
| 67 | style-Attribut | 1 | `<input type="number" min="0" max="59" style="width:5rem;" @bind="_vm.Minute" @bind:after="(()=> _vm.OnTimeChanged())" />` |
| 69 | style-Attribut | 1 | `<span style="opacity:.7;">@Localizer["Notifications_MonthlyReminder_Time_Help"]</span>` |
| 72 | style-Attribut | 1 | `<div class="form-row" style="display:flex;align-items:center;gap:.4rem;justify-content:flex-start;">` |
| 73 | style-Attribut | 1 | `<label style="min-width:10rem;">@Localizer["Notifications_Holidays_Region"]</label>` |
| 74 | style-Attribut | 1 | `<input placeholder="@Localizer["Notifications_Holidays_Region_Placeholder"]" style="width:6rem;" @bind="_vm.Model.HolidayCountryCode" @bind:after="(()=> _vm.OnCountryChanged())" />` |
| 77 | style-Attribut | 1 | `<select style="width:10rem;" @bind="_vm.Model.HolidaySubdivisionCode" @bind:after="(()=> _vm.OnChanged())">` |
| 88 | style-Attribut | 1 | `<span style="opacity:.7;">@Localizer["Notifications_Holidays_Region_Help"]</span>` |
| 95 | style-Attribut | 1 | `<div class="error" style="margin-top:.5rem;">@_vm.SaveError</div>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupProfileTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 10 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["SetupProfile_Title"]</h4>` |
| 45 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;align-items:center;flex-wrap:wrap;">` |
| 46 | style-Attribut | 1 | `<input type="password" placeholder="@Localizer["SetupProfile_Placeholder_AlphaVantageKey"]" @bind="_vm.KeyInput" @bind:after="(() => _vm.OnChanged())" style="min-width:280px;" />` |
| 47 | style-Attribut | 1 | `<small style="opacity:.8;">@(_vm.HasKey? Localizer["SetupProfile_Msg_KeyPresent"] : Localizer["SetupProfile_Msg_KeyMissing"])</small>` |
| 75 | style-Attribut | 1 | `<div class="error" style="margin-top:.5rem;">@_vm.SaveError</div>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupReturnAnalysisTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["SetupReturnAnalysis_Title"]</h4>` |
| 22 | style-Attribut | 1 | `<p style="margin-top:0;opacity:.8;">@Localizer["SetupReturnAnalysis_Description"]</p>` |
| 50 | style-Attribut | 1 | `<div class="success-text" style="margin-top:1rem;">@Localizer["Msg_SavedSuccessfully"]</div>` |
| 54 | style-Attribut | 1 | `<div class="error" style="margin-top:1rem;">@_vm.SaveError</div>` |

### `FinanceManager.Web/Components/Pages/Setup/SetupSecurityTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 16 | style-Attribut | 1 | `<h4 style="margin-top:0;">@L["SetupSecurity_Title"]</h4>` |
| 55 | style-Attribut | 1 | `<td style="white-space:nowrap;">` |

### `FinanceManager.Web/Components/Pages/Setup/SetupUpdateTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 18 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["SetupUpdate_Titel"]</h4>` |
| 22 | style-Attribut | 1 | `<div class="error" style="margin-top:.5rem;">@_vm!.LastError</div>` |
| 31 | style-Attribut | 1 | `<div class="info" style="margin-bottom:.75rem;">@Localizer[_vm.InstallPhase ?? "Msg_Update_Installing"]</div>` |
| 35 | style-Attribut | 1 | `<div class="setup-form-grid" style="display:grid;grid-template-columns:repeat(auto-fit,minmax(16rem,1fr));gap:.75rem;">` |
| 68 | style-Attribut | 1 | `<dl style="display:grid;grid-template-columns:max-content 1fr;gap:.35rem .75rem;margin-top:1rem;">` |
| 80 | style-Attribut | 1 | `<div style="margin-top:1rem;">` |
| 101 | style-Attribut | 1 | `<td style="font-family:monospace;word-break:break-all;">@asset.Sha256</td>` |
| 107 | style-Attribut | 1 | `<p style="white-space:pre-wrap;">@_vm.Status.AvailableUpdate.ReleaseNotes</p>` |

### `FinanceManager.Web/Components/Pages/Setup/WellKnownSettingsTab.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 14 | style-Attribut | 1 | `<h4 style="margin-top:0;">@Localizer["SetupWellKnown_Title"]</h4>` |

### `FinanceManager.Web/Components/Shared/AggregateBarChart.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 39 | style-Attribut | 1 | `<span class="legend-item"><span class="legend-swatch" style="background:@l.Color;"></span>@l.Title</span>` |
| 44 | style-Attribut | 1 | `<div class="chart" style="--bar-color:@(ViewModel?.PositiveColor ?? "#2d6cdf");--bar-neg:@(ViewModel?.NegativeColor ?? "#c94");--axis:@(ViewModel?.AxisColor ?? "#555");">` |
| 47 | style-Attribut | 1 | `<div class="chart-skeleton" role="status" aria-live="polite" style="height:@(ViewModel?.BarsHeightPx ?? (ViewModel?.Compact == true ? 100 : 180))px;">` |
| 50 | style-Attribut | 1 | `<div class="skeleton-bar" style="animation-delay:@(i*0.06)s"></div>` |
| 77 | style-Attribut | 1 | `<div class="bars-track" style="@(thinBars ? null : $"min-width:{GetBarTrackMinWidth()}px;")">` |
| 78 | style-Attribut | 1 | `<div class="bars-wrapper" style="height:@(barsHeight)px;">` |
| 99 | style-Attribut | 1 | `style="height:@(h)px;@SeriesColorStyle(i)"></div>` |
| 111 | style-Attribut | 1 | `style="height:@(h)px;"></div>` |

### `FinanceManager.Web/Components/Shared/AssignStatementOverlay.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 13 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 26 | style-Attribut | 1 | `<div style="display:flex;justify-content:flex-end;gap:.5rem;">` |

### `FinanceManager.Web/Components/Shared/AttachmentsPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 12 | style-Attribut | 1 | `<div style="opacity:.7;font-size:.8rem;">@Localizer["Loading"]</div>` |
| 16 | style-Attribut | 1 | `<div style="display:flex;gap:.6rem;align-items:center;flex-wrap:wrap;margin-bottom:.5rem;">` |
| 17 | style-Attribut | 1 | `<label style="margin:0;">@Localizer["Filter_Category"]</label>` |
| 18 | style-Attribut | 1 | `<select @bind="_selectedCategoryId" @bind:after="OnCategoryChanged" style="min-width:220px;">` |
| 25 | style-Attribut | 1 | `<span style="font-size:.75rem;opacity:.7;">@string.Format(Localizer["Count"], Filtered.Count)</span>` |
| 28 | style-Attribut | 1 | `<div id="@_dropId" data-category="@_selectedCategoryId" class="drop-upload" style="margin:.5rem 0 1rem 0;padding:1rem;border:1px dashed #555;border-radius:6px;background:#1c1c1c;di` |
| 29 | style-Attribut | 1 | `<div style="display:flex;align-items:center;gap:.5rem;">` |
| 30 | style-Attribut | 1 | `<svg class="icon" style="width:20px;height:20px;opacity:.8;"><use href="icons/sprite.svg#upload" /></svg>` |
| 31 | style-Attribut | 1 | `<div style="opacity:.9;">` |
| 32 | style-Attribut | 1 | `<div style="font-size:.9rem;">@Localizer["Upload_Hint"]</div>` |
| 33 | style-Attribut | 1 | `<div style="font-size:.75rem;opacity:.8;">@Localizer["Upload_SubHint"]</div>` |
| 36 | style-Attribut | 1 | `<label class="icon-btn" style="padding:.35rem .7rem;cursor:pointer;">` |
| 37 | style-Attribut | 1 | `<InputFile OnChange="OnFilesSelected" multiple accept="@AcceptAttr" style="display:none;" />` |
| 39 | style-Attribut | 1 | `<span style="margin-left:.35rem;">@Localizer["Btn_Upload"]</span>` |
| 45 | style-Attribut | 1 | `<div class="error" style="margin-bottom:.75rem;">@_uploadError</div>` |
| 49 | style-Attribut | 1 | `<div style="margin-bottom:.75rem;opacity:.8;">` |
| 55 | style-Attribut | 1 | `<div id="@_listContainerId" class="table-responsive" style="max-height: 440px; overflow: auto;">` |
| 59 | style-Attribut | 1 | `<th style="width:10rem;">@Localizer["Th_Uploaded"]</th>` |
| 61 | style-Attribut | 1 | `<th style="width:8rem;text-align:right;">@Localizer["Th_Size"]</th>` |
| 62 | style-Attribut | 1 | `<th style="width:12rem;">@Localizer["Th_Category"]</th>` |
| 63 | style-Attribut | 1 | `<th style="width:10rem;">@Localizer["Th_Actions"]</th>` |
| 69 | style-Attribut | 1 | `<tr><td colspan="6" style="opacity:.6;">@Localizer["NoEntries"]</td></tr>` |
| 88 | style-Attribut | 1 | `<td style="text-align:right;">@FormatSize(a.SizeBytes)</td>` |
| 92 | style-Attribut | 1 | `<div style="display:flex;gap:.35rem;align-items:center;">` |
| 93 | style-Attribut | 1 | `<select @bind="_editCategoryId" style="min-width:180px;">` |
| 110 | style-Attribut | 1 | `<td style="white-space:nowrap;display:flex;gap:.25rem;">` |
| 131 | style-Attribut | 1 | `<div id="@_sentinelId" style="height:1px;"></div>` |

### `FinanceManager.Web/Components/Shared/CardInfoBoxes.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 10 | style-Attribut | 1 | `<div class="card-infoboxes" style="display:flex;flex-direction:column;gap:.75rem;">` |
| 13 | style-Attribut | 1 | `<section class="card-infobox" style="border:1px solid var(--border);border-radius:6px;padding:.75rem;background:var(--panel-bg);">` |
| 17 | style-Attribut | 1 | `<h5 class="card-infobox-title" style="margin:0 0 .5rem 0;font-size:.9rem;font-weight:600;">@(Localizer?[box.TitleResourceKey] ?? box.TitleResourceKey)</h5>` |
| 24 | style-Attribut | 1 | `<div class="card-infobox-main-label" style="font-size:.75rem;color:var(--muted);margin-bottom:.15rem;">@kv.MainValueLabel</div>` |
| 28 | style-Attribut | 1 | `<div class="card-infobox-main" style="font-size:1.6rem;font-weight:600;@ToneStyle(kv.MainValueTone)">@kv.MainValue</div>` |
| 32 | style-Attribut | 1 | `<div class="card-infobox-info" style="font-size:.8rem;margin-top:.15rem;@ToneStyle(kv.InfoTextTone)">@kv.InfoText</div>` |
| 36 | style-Attribut | 1 | `<ul class="card-infobox-entries" style="list-style:none;margin:.5rem 0 0 0;padding:.5rem .6rem;display:flex;flex-direction:column;gap:.25rem;background:var(--bg-alt);border:1px sol` |
| 39 | style-Attribut | 1 | `<li style="display:flex;justify-content:space-between;gap:.75rem;font-size:.8rem;">` |
| 40 | style-Attribut | 1 | `<span class="entry-label" style="color:var(--muted);">@e.Label</span>` |
| 41 | style-Attribut | 1 | `<span class="entry-value" style="font-weight:500;@ToneStyle(e.Tone)">@e.Value</span>` |
| 51 | style-Attribut | 1 | `<div class="card-infobox-symbol" style="position:relative;width:fit-content;margin:0 auto;">` |
| 56 | style-Attribut | 1 | `style="width:64px;height:64px;padding:0;border:1px solid var(--border);border-radius:8px;background:transparent;display:flex;align-items:center;justify-content:center;overflow:hidd` |
| 59 | style-Attribut | 1 | `<img src="api/attachments/@sym.SymbolAttachmentId/download" alt="symbol" style="max-width:100%;max-height:100%;display:block;" />` |
| 63 | style-Attribut | 1 | `<svg class="icon" style="width:24px;height:24px;opacity:.6;" aria-hidden="true"><use href="icons/sprite.svg#@sym.PlaceholderSymbol"></use></svg>` |
| 69 | style-Attribut | 1 | `style="position:absolute;right:-.35rem;bottom:-.35rem;width:1.15rem;height:1.15rem;border-radius:50%;background:var(--panel-bg);border:1px solid var(--border);display:flex;align-it` |
| 70 | style-Attribut | 1 | `<svg class="icon" style="width:.65rem;height:.65rem;"><use href="icons/sprite.svg#edit" /></svg>` |
| 77 | style-Attribut | 1 | `style="position:fixed;inset:0;z-index:20;"></div>` |
| 80 | style-Attribut | 1 | `style="position:absolute;left:0;top:calc(100% + .25rem);z-index:30;min-width:11rem;background:var(--panel-bg);border:1px solid var(--border);border-radius:6px;padding:.25rem;box-sh` |
| 83 | style-Attribut | 1 | `<button type="button" class="menu-item" role="menuitem" style="@MenuItemStyle" @onclick="() => InvokeViewAsync(sym)">` |
| 84 | style-Attribut | 1 | `<svg class="icon" style="width:14px;height:14px;"><use href="icons/sprite.svg#search" /></svg>` |
| 94 | style-Attribut | 1 | `<button type="button" class="menu-item" role="menuitem" style="@MenuItemStyle"` |
| 96 | style-Attribut | 1 | `<svg class="icon" style="width:14px;height:14px;"><use href="icons/sprite.svg#upload" /></svg>` |
| 101 | style-Attribut | 1 | `accept="image/*" style="display:none;" />` |
| 105 | style-Attribut | 1 | `<button type="button" class="menu-item" role="menuitem" style="@MenuItemStyle" @onclick="() => InvokeStandardAsync(sym)">` |
| 106 | style-Attribut | 1 | `<svg class="icon" style="width:14px;height:14px;"><use href="icons/sprite.svg#image" /></svg>` |

### `FinanceManager.Web/Components/Shared/ConfirmDialog.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 9 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |
| 16 | style-Attribut | 1 | `<div class="confirm-dialog-actions" style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Shared/ContactMergePanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 10 | style-Attribut | 1 | `<div class="contact-merge-panel" style="width:100%;box-sizing:border-box;">` |
| 11 | style-Attribut | 1 | `<div class="hint" style="font-size:.92rem;opacity:.85;margin-bottom:.5rem;">@Localizer["Merge_Hint"]</div>` |
| 13 | style-Attribut | 1 | `<div class="field" style="width:100%;margin-bottom:.5rem;">` |
| 14 | style-Attribut | 1 | `<label style="display:block;font-size:.85rem;margin-bottom:.25rem;">@Localizer["Merge_Preference_Label"]</label>` |
| 15 | style-Attribut | 1 | `<div style="display:flex;gap:.75rem;align-items:center;margin-bottom:.5rem;">` |
| 16 | style-Attribut | 1 | `<label style="display:flex;align-items:center;gap:.35rem;">` |
| 20 | style-Attribut | 1 | `<label style="display:flex;align-items:center;gap:.35rem;">` |
| 27 | style-Attribut | 1 | `<div class="field" style="width:100%;margin-bottom:.5rem;">` |
| 28 | style-Attribut | 1 | `<input type="text" @bind="_filter" @bind:event="oninput" @bind:after="ApplyFilter" placeholder="@Localizer["Merge_FilterPlaceholder"]" style="width:100%;box-sizing:border-box;paddi` |
| 37 | style-Attribut | 1 | `<div style="max-height:360px;overflow:auto;">` |
| 54 | style-Attribut | 1 | `<div class="error" style="margin-top:.5rem;">@_error</div>` |

### `FinanceManager.Web/Components/Shared/DonutChart.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 52 | style-Attribut | 1 | `<span class="donut-swatch" style="background:@GetColor(entry.Index)"></span>` |

### `FinanceManager.Web/Components/Shared/EmbeddedPanelHost.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 13 | style-Attribut | 1 | `<div style="margin-top:.5rem; display:flex;flex-direction:column;gap:.5rem;">` |

### `FinanceManager.Web/Components/Shared/LinkedIbansPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | style-Attribut | 1 | `<div class="linked-ibans-panel" style="margin-top:1.25rem;">` |
| 5 | style-Attribut | 1 | `<table class="fm-table card card-table" style="width:100%;">` |
| 8 | style-Attribut | 1 | `<th colspan="2" style="text-align:left;padding:.5rem .6rem;font-weight:700;font-size:1rem;border-bottom:1px solid var(--border);">` |
| 17 | style-Attribut | 1 | `<td colspan="2" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">` |
| 28 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;font-family:monospace;">@iban</td>` |
| 29 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 31 | style-Attribut | 1 | `style="font-size:.8rem;padding:.2rem .6rem;"` |
| 41 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;">` |
| 50 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;text-align:right;white-space:nowrap;">` |
| 52 | style-Attribut | 1 | `style="font-size:.8rem;padding:.2rem .6rem;"` |

### `FinanceManager.Web/Components/Shared/MassBookingOptionsPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | style-Attribut | 1 | `<div style="padding:1rem;min-width:320px;">` |
| 6 | style-Attribut | 1 | `<h3 style="margin-top:0;margin-bottom:0.5rem;">@((OverlayTitle != null) ? OverlayTitle : (Localizer?["MassBooking_Title"] ?? "Mass booking options"))</h3>` |
| 8 | style-Attribut | 1 | `<div style="margin-top:.75rem;">` |
| 9 | style-Attribut | 1 | `<label style="display:flex;align-items:center;gap:.5rem;">` |
| 15 | style-Attribut | 1 | `<div style="margin-top:.5rem;">` |
| 16 | style-Attribut | 1 | `<label style="display:flex;align-items:center;gap:.5rem;">` |
| 22 | style-Attribut | 1 | `<div style="margin-top:.5rem;">` |
| 23 | style-Attribut | 1 | `<label style="display:flex;align-items:center;gap:.5rem;">` |
| 29 | style-Attribut | 1 | `<div style="display:flex;justify-content:flex-end;gap:.5rem;margin-top:1rem;">` |

### `FinanceManager.Web/Components/Shared/McpAccessCreateWizard.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | style-Attribut | 1 | `<div class="mcp-wizard" style="display:flex;flex-direction:column;gap:.9rem;max-width:44rem;">` |
| 11 | style-Attribut | 1 | `<div style="padding:.6rem .75rem;border:1px solid var(--border,#444);border-radius:6px;color:var(--muted);">` |
| 14 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |
| 20 | style-Attribut | 1 | `<div class="mcp-wizard-steps" style="display:flex;gap:.75rem;font-size:.9rem;color:var(--muted);">` |
| 21 | style-Attribut | 1 | `<span style="@(StepStyle(0))">1. @L["McpWizard_Step_MasterData"]</span>` |
| 22 | style-Attribut | 1 | `<span style="@(StepStyle(1))">2. @L["McpWizard_Step_Level"]</span>` |
| 23 | style-Attribut | 1 | `<span style="@(StepStyle(2))">3. @L["McpWizard_Step_Token"]</span>` |
| 28 | style-Attribut | 1 | `<div style="color:#e66;padding:.5rem;border:1px solid rgba(230,102,102,.2);background:rgba(230,102,102,.04);border-radius:4px;">@_error</div>` |
| 33 | style-Attribut | 1 | `<div style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">` |
| 40 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.6rem;">` |
| 41 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 45 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 52 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.6rem;margin-top:.5rem;">` |
| 53 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 57 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.25rem;">` |
| 60 | style-Attribut | 1 | `<small style="color:var(--muted);">@L["Mcp_Card_AllowedIpRanges_Hint"]</small>` |
| 68 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 74 | style-Attribut | 1 | `style="text-align:left;padding:.6rem .75rem;border-radius:6px;border:1px solid @(selected ? "var(--accent,#6cf)" : "var(--border,#444)");background:@(selected ? "rgba(100,160,255,.` |
| 76 | style-Attribut | 1 | `<div style="font-weight:600;color:var(--text,#e2e6ea);">@LevelName(lvl)</div>` |
| 77 | style-Attribut | 1 | `<div style="font-size:.9rem;color:var(--muted);margin-top:.15rem;">@LevelDescription(lvl)</div>` |
| 83 | style-Attribut | 1 | `<fieldset style="border:1px solid var(--border,#444);border-radius:6px;padding:.6rem .75rem;">` |
| 84 | style-Attribut | 1 | `<legend style="padding:0 .4rem;">@L["McpWizard_ApprovalMode"]</legend>` |
| 85 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;margin-bottom:.35rem;">` |
| 89 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["Mcp_ApprovalModeDesc_PerAction"]</small>` |
| 92 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;">` |
| 96 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["Mcp_ApprovalModeDesc_PreApproved"]</small>` |
| 99 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;">` |
| 103 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["Mcp_ApprovalModeDesc_Granular"]</small>` |
| 106 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);margin-top:.4rem;">@L["Mcp_Approval_KillSwitchHint"]</small>` |
| 120 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/McpAccessExtrasPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | style-Attribut | 1 | `<div class="mcp-access-extras" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 9 | style-Attribut | 1 | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 16 | style-Attribut | 1 | `<div class="mcp-access-extras" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 21 | style-Attribut | 1 | `<div role="alert" style="padding:.6rem .9rem;border:1px solid rgba(230,160,60,.5);background:rgba(230,160,60,.08);border-radius:6px;">` |
| 26 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 27 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Token"]</h4>` |
| 30 | style-Attribut | 1 | `<div style="padding:.5rem .75rem;margin-bottom:.5rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">` |
| 34 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1rem;font-size:.95rem;">` |
| 36 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Token_IssuedUtc"]</span>` |
| 40 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Token_Status"]</span>` |
| 44 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);font-size:.9rem;">@L["Mcp_Token_NoPlaintext"]</div>` |
| 47 | style-Attribut | 1 | `<div style="margin-top:.5rem;">` |
| 53 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 54 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Rights"]</h4>` |
| 55 | style-Attribut | 1 | `<div style="margin-bottom:.4rem;">` |
| 56 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Rights_Level"]</span>` |
| 59 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.9rem;margin-bottom:.5rem;">` |
| 65 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 66 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_StatusActions"]</h4>` |
| 67 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;">` |
| 81 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_StatusActions_Hint"]</div>` |
| 84 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 85 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Usage"]</h4>` |
| 86 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1rem;font-size:.95rem;">` |
| 88 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Card_LastUsedUtc"]</span>` |
| 96 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_Usage_Empty"]</div>` |
| 100 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1.25rem;margin-top:.6rem;font-size:.95rem;">` |
| 102 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Usage_TotalCalls"]</span>` |
| 106 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Usage_Success"]</span>` |
| 110 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Usage_Failed"]</span>` |
| 114 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Usage_FailureRate"]</span>` |
| 120 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Usage_LastCall"]</span>` |
| 127 | style-Attribut | 1 | `<div style="margin-top:.6rem;">` |
| 128 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Usage_TopTools"]</span>` |
| 129 | style-Attribut | 1 | `<div style="margin-top:.2rem;">` |
| 132 | style-Attribut | 1 | `<span style="display:inline-block;margin:.1rem .3rem .1rem 0;padding:.1rem .45rem;border:1px solid var(--border,#555);border-radius:10px;font-size:.8rem;">` |
| 141 | style-Attribut | 1 | `<div style="margin-top:.6rem;">` |
| 142 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Usage_RecentCalls"]</span>` |
| 143 | style-Attribut | 1 | `<div style="margin-top:.2rem;font-size:.85rem;">` |
| 146 | style-Attribut | 1 | `<div style="display:flex;gap:.6rem;padding:.15rem 0;border-top:1px solid var(--border,#333);">` |
| 147 | style-Attribut | 1 | `<span style="color:var(--muted);min-width:8.5rem;">@r.Utc.ToString("g")</span>` |
| 149 | style-Attribut | 1 | `<span style="color:@(r.ResultStatus == "Success" ? "var(--muted)" : "#e6a03c");">@McpAuditText.Result(L, r.ResultStatus)</span>` |
| 157 | style-Attribut | 1 | `<div style="margin-top:.6rem;">` |
| 162 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 163 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["Mcp_Section_Monitoring"]</h4>` |
| 166 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1.25rem;font-size:.95rem;">` |
| 168 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Monitor_Pending"]</span>` |
| 172 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Monitor_Approved"]</span>` |
| 178 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Monitor_OldestPending"]</span>` |
| 183 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Monitor_Last24h"]</span>` |
| 186 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.8rem;">(@mon.FailureRateLast24h.ToString("P0"))</span>` |
| 190 | style-Attribut | 1 | `<div style="margin-top:.35rem;color:var(--muted);font-size:.8rem;">` |
| 196 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;">@L["Mcp_Monitor_Empty"]</div>` |

### `FinanceManager.Web/Components/Shared/McpApprovalsPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 9 | style-Attribut | 1 | `<div class="mcp-approvals" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 13 | style-Attribut | 1 | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 24 | style-Attribut | 1 | `<div role="alert" style="padding:.6rem .9rem;border:1px solid rgba(230,160,60,.5);background:rgba(230,160,60,.08);border-radius:6px;">` |
| 30 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 31 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.75rem;align-items:end;">` |
| 32 | style-Attribut | 1 | `<div style="display:flex;gap:.4rem;">` |
| 33 | style-Attribut | 1 | `<button type="button" class="btn" style="@(!Provider.ShowHistory ? "border-color:var(--accent,#4c8dff);" : string.Empty)"` |
| 35 | style-Attribut | 1 | `<button type="button" class="btn" style="@(Provider.ShowHistory ? "border-color:var(--accent,#4c8dff);" : string.Empty)"` |
| 40 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 41 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpApproval_Filter_Status"]</span>` |
| 42 | style-Attribut | 1 | `<select class="card-input" style="min-width:10rem;" value="@(Provider.FilterStatus?.ToString() ?? string.Empty)" @onchange="OnStatusChanged">` |
| 51 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 52 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_Access"]</span>` |
| 53 | style-Attribut | 1 | `<select class="card-input" style="min-width:11rem;" value="@(Provider.FilterAccessId?.ToString() ?? string.Empty)" @onchange="OnAccessChanged">` |
| 61 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 62 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_Tool"]</span>` |
| 63 | style-Attribut | 1 | `<input class="card-input" style="width:12rem;" placeholder="fm_*" value="@Provider.FilterToolName" @onchange="OnToolChanged" />` |
| 73 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.6rem 1rem;display:flex;gap:.5rem;align-items:center;">` |
| 81 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.6rem 1rem;font-size:.85rem;">` |
| 85 | style-Attribut | 1 | `<div style="color:#e66;"><code>@item.RequestId</code>: @ErrText(item.ErrorCode)</div>` |
| 91 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 94 | style-Attribut | 1 | `<div style="color:var(--muted);">@L["General_Loading"]</div>` |
| 98 | style-Attribut | 1 | `<div style="color:var(--muted);">@(Provider.ShowHistory ? L["McpApproval_History_Empty"].Value : L["McpApproval_Inbox_Empty"].Value)</div>` |
| 107 | style-Attribut | 1 | `<div style="border-top:1px solid var(--border,#333);padding:.4rem 0;">` |
| 108 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 113 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;min-width:8rem;">@r.RequestedUtc.ToString("g")</span>` |
| 114 | style-Attribut | 1 | `<span style="font-size:.75rem;padding:.05rem .4rem;border:1px solid var(--border,#555);border-radius:10px;color:@StatusColor(r.Status);">` |
| 119 | style-Attribut | 1 | `<span style="font-size:.75rem;padding:.05rem .4rem;border:1px solid #a33;border-radius:10px;color:#e88;">@L["McpApproval_Destructive"]</span>` |
| 124 | style-Attribut | 1 | `<span>@r.McpAccessName · @ToolText(r.ToolName): <span style="color:var(--muted);">@EffectText(r)</span></span>` |
| 127 | style-Attribut | 1 | `<span style="font-size:.8rem;color:@(remaining < TimeSpan.FromHours(24) ? "#e6a03c" : "var(--muted)");">` |
| 131 | style-Attribut | 1 | `<span style="margin-left:auto;color:var(--muted);font-size:.8rem;cursor:pointer;" @onclick="@(() => Provider.ToggleDetailsAsync(r.Id))">` |
| 140 | style-Attribut | 1 | `<div style="margin:.4rem 0 .4rem 2rem;font-size:.9rem;">` |
| 141 | style-Attribut | 1 | `<table style="border-collapse:collapse;">` |
| 143 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_RequestId"]</td><td><code>@d.Id</code></td></tr>` |
| 144 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Access"]</td><td>@d.McpAccessName</td></tr>` |
| 145 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Tool"]</td><td><code>@d.ToolName</code> · @d.ActionKey</td></tr>` |
| 146 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Kind"]</td><td>@KindText(d.EffectPreview?.Kind ?? "generic")</td></tr>` |
| 149 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["Mcp_Card_ExpiresUtc"]</td><td>@d.ExpiresUtc.ToString("g")</td></tr>` |
| 153 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_DecisionNote"]</td><td>@d.DecisionNote</td></tr>` |
| 157 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpApproval_Detail_Failure"]</td><td>@ErrText(d.FailureReason)</td></tr>` |
| 159 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_CorrelationId"]</td>` |
| 166 | style-Attribut | 1 | `<div style="margin-top:.5rem;">` |
| 167 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpApproval_Detail_ReasonText"]</span>` |
| 168 | style-Attribut | 1 | `<div style="border-left:3px solid #e6a03c;padding:.2rem .6rem;font-style:italic;">@d.ReasonText</div>` |
| 174 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpApproval_Detail_Effect"]</div>` |
| 175 | style-Attribut | 1 | `<table class="fm-table" style="margin-top:.25rem;">` |
| 179 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;"><code>@f.Name</code></td><td>@(f.Value ?? "—")</td></tr>` |
| 184 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpAudit_Detail_Payload"]</div>` |
| 185 | style-Attribut | 1 | `<pre style="margin:.25rem 0 0;padding:.5rem;border:1px solid var(--border,#444);border-radius:6px;overflow:auto;max-height:12rem;font-size:.8rem;">@d.ParameterSnapshot</pre>` |
| 189 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpApproval_Detail_Result"]</div>` |
| 190 | style-Attribut | 1 | `<pre style="margin:.25rem 0 0;padding:.5rem;border:1px solid var(--border,#444);border-radius:6px;overflow:auto;max-height:10rem;font-size:.8rem;">@d.ExecutionResult</pre>` |
| 195 | style-Attribut | 1 | `<div style="margin-top:.6rem;display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 199 | style-Attribut | 1 | `<input class="card-input" style="flex:1;min-width:14rem;" placeholder="@L["McpApproval_Comment_Placeholder"].Value"` |
| 202 | style-Attribut | 1 | `<div style="font-size:.8rem;color:var(--muted);margin-top:.25rem;">@L["McpApproval_Comment_Hint"]</div>` |
| 208 | style-Attribut | 1 | `<div style="margin:.4rem 0 .4rem 2rem;color:var(--muted);">@L["General_Loading"]</div>` |
| 215 | style-Attribut | 1 | `<div style="margin-top:.6rem;">` |

### `FinanceManager.Web/Components/Shared/McpAuditPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 10 | style-Attribut | 1 | `<div class="mcp-audit" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 14 | style-Attribut | 1 | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 21 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 22 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpAudit_Section_Filters"]</h4>` |
| 23 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.75rem;align-items:end;">` |
| 24 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 25 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_Access"]</span>` |
| 26 | style-Attribut | 1 | `<select class="card-input" style="min-width:11rem;" value="@(Provider.FilterAccessId?.ToString() ?? string.Empty)" @onchange="OnAccessChanged">` |
| 38 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 39 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_Category"]</span>` |
| 40 | style-Attribut | 1 | `<select class="card-input" style="min-width:10rem;" value="@(Provider.FilterCategory?.ToString() ?? string.Empty)" @onchange="OnCategoryChanged">` |
| 48 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 49 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_Result"]</span>` |
| 50 | style-Attribut | 1 | `<select class="card-input" style="min-width:9rem;" value="@(Provider.FilterResult ?? string.Empty)" @onchange="OnResultChanged">` |
| 58 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 59 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_Tool"]</span>` |
| 60 | style-Attribut | 1 | `<input class="card-input" style="width:11rem;" placeholder="fm_*" value="@Provider.FilterToolName" @onchange="OnToolChanged" />` |
| 62 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 63 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_From"]</span>` |
| 66 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 67 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_To"]</span>` |
| 70 | style-Attribut | 1 | `<label style="display:flex;flex-direction:column;gap:.2rem;font-size:.9rem;">` |
| 71 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["McpAudit_Filter_CorrelationId"]</span>` |
| 72 | style-Attribut | 1 | `<input class="card-input" style="width:15rem;" value="@_correlationText" @onchange="OnCorrelationChanged" />` |
| 75 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;margin-top:.6rem;align-items:center;">` |
| 78 | style-Attribut | 1 | `<button type="button" class="btn" style="@(Provider.OnlyDenied ? "border-color:var(--accent,#4c8dff);" : string.Empty)" @onclick="ToggleDeniedAsync">@L["McpAudit_Filter_OnlyDenied"` |
| 83 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 84 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpAudit_Section_Integrity"]</h4>` |
| 85 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 96 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:#7cc37c;">@string.Format(L["McpAudit_Integrity_Intact"].Value, v.EntriesChecked)</div>` |
| 100 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:#e66;">` |
| 105 | style-Attribut | 1 | `<div style="margin-top:.25rem;color:#e66;font-size:.9rem;">` |
| 118 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 119 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpAudit_Section_Timeline"]</h4>` |
| 122 | style-Attribut | 1 | `<div style="color:var(--muted);">@L["General_Loading"]</div>` |
| 126 | style-Attribut | 1 | `<div style="color:var(--muted);">@L["McpAudit_Empty"]</div>` |
| 132 | style-Attribut | 1 | `<div style="margin:.6rem 0 .25rem;color:var(--muted);font-size:.85rem;font-weight:600;">` |
| 138 | style-Attribut | 1 | `<div style="border-top:1px solid var(--border,#333);padding:.35rem 0;">` |
| 139 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.5rem;align-items:baseline;cursor:pointer;"` |
| 141 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;min-width:4.5rem;">@e.Utc.ToString("T")</span>` |
| 142 | style-Attribut | 1 | `<span style="font-size:.75rem;padding:.05rem .4rem;border:1px solid var(--border,#555);border-radius:10px;color:@McpAuditText.CategoryColor(e.Category);">` |
| 146 | style-Attribut | 1 | `<span style="font-size:.8rem;color:@(e.ResultStatus == "Success" ? "var(--muted)" : "#e6a03c");">` |
| 149 | style-Attribut | 1 | `<span style="margin-left:auto;color:var(--muted);font-size:.8rem;">` |
| 157 | style-Attribut | 1 | `<div style="margin:.4rem 0 .4rem 5rem;font-size:.9rem;">` |
| 158 | style-Attribut | 1 | `<table style="border-collapse:collapse;">` |
| 162 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">Tool</td><td><code>@d.ToolName</code>@(d.CatalogVersion is not null ? $" ({d.CatalogVersion})" : string.Empty)</td><` |
| 166 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Filter_Access"]</td>` |
| 181 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_CorrelationId"]</td><td><code>@corr</code></td></tr>` |
| 185 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_SourceIp"]</td><td>@d.SourceIp</td></tr>` |
| 189 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Duration"]</td><td>@dur ms</td></tr>` |
| 193 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Affected"]</td><td>@aff</td></tr>` |
| 199 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Request"]</td><td><code>@req</code></td></tr>` |
| 203 | style-Attribut | 1 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;vertical-align:top;">@L["McpAudit_Detail_References"]</td>` |
| 212 | style-Attribut | 2 | `<tr><td style="color:var(--muted);padding:.1rem .6rem .1rem 0;">@L["McpAudit_Detail_Hash"]</td><td><code style="word-break:break-all;">@d.EntryHash</code></td></tr>` |
| 217 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpAudit_Detail_Changes"]</div>` |
| 218 | style-Attribut | 1 | `<table class="fm-table" style="margin-top:.25rem;width:100%;">` |
| 221 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpAudit_Changes_EntityType"]</th>` |
| 222 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpAudit_Changes_EntityId"]</th>` |
| 223 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpAudit_Changes_Field"]</th>` |
| 224 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpAudit_Changes_Old"]</th>` |
| 225 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpAudit_Changes_New"]</th>` |
| 244 | style-Attribut | 1 | `<td style="word-break:break-all;">@(c.OldValue ?? "—")</td>` |
| 245 | style-Attribut | 1 | `<td style="word-break:break-all;">@(c.NewValue ?? "—")</td>` |
| 253 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);">@L["McpAudit_Detail_Payload"]</div>` |
| 254 | style-Attribut | 1 | `<pre style="margin:.25rem 0 0;padding:.5rem;border:1px solid var(--border,#444);border-radius:6px;overflow:auto;max-height:16rem;font-size:.8rem;">@d.PayloadJson</pre>` |
| 260 | style-Attribut | 1 | `<div style="margin:.4rem 0 .4rem 5rem;color:var(--muted);">@L["General_Loading"]</div>` |
| 268 | style-Attribut | 1 | `<div style="margin-top:.6rem;">` |

### `FinanceManager.Web/Components/Shared/McpRightsEditor.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 31 | style-Attribut | 1 | `<div style="margin-bottom:.6rem;">` |
| 32 | style-Attribut | 1 | `<span style="color:var(--muted);">@L["Mcp_Rights_ApprovalMode"]</span>` |
| 34 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;margin-top:.15rem;">` |
| 37 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;margin-top:.15rem;">` |
| 45 | style-Attribut | 1 | `<div class="mcp-grants-section" style="margin-bottom:1rem;border:1px solid var(--border,#444);border-radius:6px;padding:.6rem .75rem;">` |
| 46 | style-Attribut | 1 | `<h5 style="margin:0 0 .4rem 0;">` |
| 53 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.4rem;">` |
| 56 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.5rem;">` |
| 61 | style-Attribut | 1 | `<div class="mcp-grants-mode-conflict" style="color:var(--warning,#b58900);font-size:.85rem;margin-bottom:.5rem;">` |
| 65 | style-Attribut | 1 | `<div style="overflow-x:auto;">` |
| 66 | style-Attribut | 1 | `<table class="fm-table" style="font-size:.85rem;border-collapse:collapse;">` |
| 69 | style-Attribut | 1 | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_DataType"]</th>` |
| 72 | style-Attribut | 1 | `<th style="text-align:center;padding:.25rem .4rem;">@McpAccessText.RightKind(L, r)</th>` |
| 85 | style-Attribut | 1 | `<td style="padding:.25rem .4rem;">@McpAccessText.DataType(L, dt.DataType)</td>` |
| 88 | style-Attribut | 1 | `<td style="text-align:center;padding:.15rem .3rem;">` |
| 100 | style-Attribut | 1 | `<span style="opacity:.35;">—</span>` |
| 111 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_Grants_EditHint"]</div>` |
| 122 | style-Attribut | 1 | `<div style="margin-bottom:.35rem;">` |
| 126 | style-Attribut | 1 | `<div style="overflow-x:auto;">` |
| 127 | style-Attribut | 1 | `<table class="fm-table" style="font-size:.85rem;border-collapse:collapse;">` |
| 130 | style-Attribut | 1 | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_DataType"]</th>` |
| 133 | style-Attribut | 1 | `<th style="text-align:center;padding:.25rem .4rem;">` |
| 134 | style-Attribut | 2 | `@McpAccessText.RightKind(L, r)<span class="icon-btn" role="img" aria-label="@McpAccessText.RightKind(L, r)" title="@McpAccessText.RightKindInfo(L, r)" style="display:inline-block;v` |
| 143 | style-Attribut | 1 | `<td style="padding:.25rem .4rem;">@McpAccessText.DataType(L, dt.DataType)</td>` |
| 147 | style-Attribut | 1 | `<td style="text-align:center;padding:.15rem .3rem;">` |
| 159 | style-Attribut | 1 | `<span title="@L[LockedReasonKey(dt.DataType, r)]" style="opacity:.35;">—</span>` |
| 169 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">` |
| 172 | style-Attribut | 1 | `<div style="margin-top:.25rem;color:var(--muted);font-size:.85rem;">` |
| 178 | style-Attribut | 1 | `<div class="mcp-matrix-level-conflict" style="margin-top:.5rem;color:var(--warning,#b58900);font-size:.85rem;">` |
| 183 | style-Attribut | 1 | `<div style="margin-top:.6rem;display:flex;flex-wrap:wrap;gap:.5rem;align-items:center;">` |
| 189 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Matrix_ReadOnly"]</span>` |
| 193 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Matrix_EditHint"]</span>` |
| 197 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;">@L["Mcp_Matrix_ReadOnly"]</span>` |
| 207 | style-Attribut | 1 | `<table class="fm-table" style="width:100%;font-size:.9rem;">` |
| 210 | style-Attribut | 1 | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_DataType"]</th>` |
| 211 | style-Attribut | 1 | `<th style="text-align:left;padding:.25rem .4rem;">@L["Mcp_Rights_Right"]</th>` |
| 218 | style-Attribut | 1 | `<td style="padding:.25rem .4rem;">@McpAccessText.DataType(L, scope.DataType)</td>` |
| 219 | style-Attribut | 1 | `<td style="padding:.25rem .4rem;">@McpAccessText.RightKind(L, scope.Right)</td>` |
| 227 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.9rem;">@L["Mcp_Rights_Empty"]</div>` |
| 229 | style-Attribut | 1 | `<div style="margin-top:.5rem;color:var(--muted);font-size:.85rem;">@L["Mcp_Rights_CapHint"]</div>` |
| 233 | style-Attribut | 1 | `<div class="mcp-filters-section" style="margin-top:1rem;">` |
| 234 | style-Attribut | 1 | `<h5 style="margin:0 0 .4rem 0;">` |
| 241 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.4rem;">` |
| 244 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.85rem;margin-bottom:.5rem;">` |
| 249 | style-Attribut | 1 | `<div class="mcp-filters-newscopes-hint" style="color:var(--muted);font-size:.85rem;margin-bottom:.5rem;">` |
| 259 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.9rem;">@L["Mcp_Filters_NeedsIndividual"]</div>` |
| 270 | style-Attribut | 1 | `<details data-mcp-removed-row="@rowRemovedText" style="border:1px solid var(--border,#444);border-radius:6px;padding:.5rem .75rem;margin-bottom:.4rem;opacity:@rowOpacity;">` |
| 271 | style-Attribut | 1 | `<summary style="cursor:pointer;">` |
| 273 | style-Attribut | 1 | `<span style="color:var(--muted);font-size:.85rem;">(@filterCount @L["Mcp_Filters_Set"])</span>` |
| 276 | style-Attribut | 1 | `<span class="mcp-filter-row-removed" style="color:var(--warning,#b58900);font-size:.85rem;margin-left:.4rem;">` |
| 281 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.5rem;margin-top:.5rem;">` |
| 284 | style-Attribut | 1 | `<fieldset style="border:none;padding:0;margin:0;">` |
| 285 | style-Attribut | 1 | `<legend style="font-size:.85rem;color:var(--muted);padding:0;">` |
| 288 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:.35rem .9rem;">` |
| 291 | style-Attribut | 1 | `<label style="display:flex;gap:.3rem;align-items:center;font-size:.9rem;color:@(opt.Known ? "inherit" : "var(--muted)");">` |
| 305 | style-Attribut | 1 | `<div style="color:var(--muted);font-size:.8rem;">@L["Mcp_Filters_Unclassified"]</div>` |

### `FinanceManager.Web/Components/Shared/McpSecurityOverviewPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 8 | style-Attribut | 1 | `<div class="mcp-security" style="display:flex;flex-direction:column;gap:.75rem;margin-top:1.25rem;">` |
| 11 | style-Attribut | 1 | `<div class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;color:var(--muted);">` |
| 18 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 19 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Settings"]</h4>` |
| 20 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.5rem;">` |
| 21 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 26 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_Enabled_Hint"]</small>` |
| 29 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:flex-start;cursor:pointer;">` |
| 34 | style-Attribut | 1 | `<small style="display:block;color:var(--muted);">@L["McpSecurity_Settings_WriteAccess_Hint"]</small>` |
| 42 | style-Attribut | 1 | `<div style="font-size:.85rem;color:var(--muted);margin-top:.4rem;">@L["McpSecurity_Switches_Hint"]</div>` |
| 46 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 47 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Aggregates"]</h4>` |
| 48 | style-Attribut | 1 | `<div style="display:flex;flex-wrap:wrap;gap:1rem;">` |
| 59 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 60 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Accesses"]</h4>` |
| 63 | style-Attribut | 1 | `<div style="color:var(--muted);">@L["McpSecurity_Accesses_Empty"]</div>` |
| 67 | style-Attribut | 1 | `<table class="fm-table" style="width:100%;">` |
| 70 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpList_Th_Name"]</th>` |
| 71 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpSecurity_Col_Owner"]</th>` |
| 72 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpList_Th_Level"]</th>` |
| 73 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpList_Th_Status"]</th>` |
| 74 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpList_Th_LastUsed"]</th>` |
| 75 | style-Attribut | 1 | `<th style="text-align:left;">@L["McpSecurity_Col_Pending"]</th>` |
| 96 | style-Attribut | 1 | `<section class="mcp-section" style="border:1px solid var(--border,#444);border-radius:6px;padding:.75rem 1rem;">` |
| 97 | style-Attribut | 1 | `<h4 style="margin:0 0 .5rem 0;">@L["McpSecurity_Section_Events"]</h4>` |
| 100 | style-Attribut | 1 | `<div style="color:var(--muted);">@L["McpSecurity_Events_Empty"]</div>` |
| 106 | style-Attribut | 1 | `<div style="display:flex;gap:.6rem;font-size:.9rem;border-top:1px solid var(--border,#333);padding:.25rem 0;">` |
| 107 | style-Attribut | 1 | `<span style="color:var(--muted);min-width:9rem;">@e.Utc.ToString("g")</span>` |
| 108 | style-Attribut | 1 | `<span style="min-width:9rem;">@e.EventType</span>` |
| 109 | style-Attribut | 1 | `<span style="color:var(--muted);">@e.ResultStatus</span>` |
| 110 | style-Attribut | 1 | `<span style="color:var(--muted);">@e.McpAccessName</span>` |
| 113 | style-Attribut | 1 | `<span style="color:var(--muted);"><code>@e.SourceIp</code></span>` |
| 122 | style-Attribut | 1 | `<div style="color:var(--muted);">@L["General_Loading"]</div>` |

### `FinanceManager.Web/Components/Shared/McpTokenDisplayPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | style-Attribut | 1 | `<div class="mcp-token-panel" style="display:flex;flex-direction:column;gap:.75rem;max-width:36rem;">` |
| 8 | style-Attribut | 1 | `<div class="mcp-token-warning" style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.45);background:rgba(230,160,60,.08);border-radius:6px;">` |
| 10 | style-Attribut | 1 | `<div style="margin-top:.25rem;">@L["McpToken_OnceWarning_Message"]</div>` |
| 15 | style-Attribut | 1 | `<div class="mcp-token-tls" style="padding:.6rem .75rem;border:1px solid rgba(230,160,60,.35);background:rgba(230,160,60,.05);border-radius:6px;">` |
| 20 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;align-items:center;">` |
| 21 | style-Attribut | 1 | `<input class="card-input" style="flex:1;font-family:monospace;" readonly value="@PlainTextToken" />` |
| 25 | style-Attribut | 1 | `<label style="display:flex;gap:.5rem;align-items:center;">` |
| 30 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |
| 37 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/MiniBarChart.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 14 | style-Attribut | 1 | `<div class="mini-bar-chart-bars" style="height:@(HeightPx)px;">` |
| 20 | style-Attribut | 1 | `<div class="mini-bar-chart-bar positive" style="height:@(h)px;"></div>` |
| 30 | style-Attribut | 1 | `<div class="mini-bar-chart-bar negative" style="height:@(h)px;"></div>` |

### `FinanceManager.Web/Components/Shared/MonthlyBudgetKpi.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 304 | style-Attribut | 1 | `<div class="budget-kpi" @onclick="OnClick" @onkeydown="OnKeyDown" tabindex="0" role="link" style="@(EditMode ? string.Empty : "cursor:pointer;")">` |
| 307 | style-Attribut | 1 | `<div class="error" style="margin-bottom:0;">@Localizer["Error_Unhandled"]</div>` |
| 333 | style-Attribut | 1 | `<div class="budget-side income" style=@($"width:{(IncomePct * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%") @onmouseenter="OnIncomeEnter" @onmousele` |
| 336 | style-Attribut | 1 | `<div class="budget-fill" style=@($"width:{(IncomeProgress * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%")></div>` |
| 367 | style-Attribut | 1 | `<div class="budget-side expense" style=@($"width:{(ExpensePct * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%") @onmouseenter="OnExpenseEnter" @onmous` |
| 370 | style-Attribut | 1 | `<div class="budget-fill" style=@($"width:{(ExpenseProgress * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%")></div>` |
| 377 | style-Attribut | 1 | `<div class="@SaldoMarkerClass" style="left:@((MarkerPos * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;"></div>` |
| 378 | style-Attribut | 1 | `<div class="@SollMarkerClass" style="left:@((SollMarkerPos * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;"></div>` |
| 379 | style-Attribut | 1 | `<label class="@SollMarkerLabelClass" style="left:@((SollMarkerLabelPos * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;">@SollErgebnisText€ (@Localize` |
| 392 | style-Attribut | 1 | `<div class="kpi-amount budget-result @ResultTextClass" style="left:@((ResultLabelLeft * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%;">` |

### `FinanceManager.Web/Components/Shared/OverlayHost.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 11 | style-Attribut | 1 | `<div class="split-dialog" style="max-width:@GetOverlayMaxWidth();" @onclick:stopPropagation="true">` |
| 12 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.5rem;">` |

### `FinanceManager.Web/Components/Shared/PortfolioBarLineChart.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 12 | style-Attribut | 1 | `role="img" aria-label="@AriaLabel" style="height:@(HeightPx)px;">` |

### `FinanceManager.Web/Components/Shared/PortfolioGroupedBarChart.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 12 | style-Attribut | 1 | `role="img" aria-label="@AriaLabel" style="height:@(HeightPx)px;">` |

### `FinanceManager.Web/Components/Shared/PostingRulesPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | style-Attribut | 1 | `<div class="posting-rules-panel" style="overflow-x:auto;">` |
| 7 | style-Attribut | 1 | `<table class="fm-table card card-table" style="width:100%;">` |
| 12 | style-Attribut | 1 | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_Field"] ?? "Field")</th>` |
| 13 | style-Attribut | 1 | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_Pattern"] ?? "Pattern")</th>` |
| 14 | style-Attribut | 1 | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_PostingType"] ?? "Posting type")</th>` |
| 15 | style-Attribut | 1 | `<th style="text-align:left;padding:.4rem .6rem;">@(Localizer?["PostingRules_Th_OrderIndex"] ?? "Order")</th>` |
| 16 | style-Attribut | 1 | `<th style="text-align:right;padding:.4rem .6rem;"></th>` |
| 24 | style-Attribut | 1 | `<td colspan="5" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">` |
| 35 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;">@FieldLabel(ruleCapture.Field)</td>` |
| 36 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;font-family:monospace;">@ruleCapture.Pattern</td>` |
| 37 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;">@PostingTypeLabel(ruleCapture.PostingType)</td>` |
| 38 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;">@ruleCapture.OrderIndex</td>` |
| 39 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 57 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;">` |
| 68 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;">` |
| 77 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;">` |
| 88 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;width:5rem;">` |
| 91 | style-Attribut | 1 | `style="width:5.5rem;"` |
| 99 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;text-align:right;white-space:nowrap;">` |
| 122 | style-Attribut | 1 | `<td colspan="5" style="padding:.4rem .6rem;color:var(--danger,#c00);">` |

### `FinanceManager.Web/Components/Shared/ReportKpiTile.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 28 | style-Attribut | 1 | `<div class="bar-top"><div class="bar-inner pos" style=@($"height:{posH}px")></div></div>` |
| 29 | style-Attribut | 1 | `<div class="bar-bottom"><div class="bar-inner neg" style=@($"height:{negH}px")></div></div>` |
| 47 | style-Attribut | 1 | `<div class="bar-top"><div class="bar-inner pos" style=@($"height:{posH}px")></div></div>` |
| 48 | style-Attribut | 1 | `<div class="bar-bottom"><div class="bar-inner neg" style=@($"height:{negH}px")></div></div>` |

### `FinanceManager.Web/Components/Shared/Ribbon.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 77 | style-Attribut | 1 | `style="@GetItemStyle(item)">` |
| 108 | style-Attribut | 1 | `style="@GetItemStyle(item)">` |
| 138 | style-Attribut | 1 | `style="@GetItemStyle(item)">` |
| 347 | style-Attribut | 1 | `<InputFile OnChange="@(async (e) => { await item.FileCallback(e); })" multiple style="@FileOverlayInputStyle" />` |
| 355 | style-Attribut | 1 | `<InputFile OnChange="@(async (e) => { await item.FileCallback(e); })" multiple style="@FileOverlayInputStyle" />` |

### `FinanceManager.Web/Components/Shared/SavingsPlanActualReportPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:0.5rem;">` |
| 6 | style-Attribut | 1 | `<p style="margin:0;color:var(--muted);">` |
| 11 | style-Attribut | 1 | `<p style="margin:0;color:var(--danger, #c00);">@_error</p>` |
| 20 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/SavingsPlanLinkedAccountsPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 4 | style-Attribut | 1 | `<div class="linked-accounts-panel" style="margin-top:1.25rem;">` |
| 5 | style-Attribut | 1 | `<table class="fm-table card card-table" style="width:100%;">` |
| 8 | style-Attribut | 1 | `<th colspan="3" style="text-align:left;padding:.5rem .6rem;font-weight:700;font-size:1rem;border-bottom:1px solid var(--border);">` |
| 12 | style-Attribut | 1 | `style="margin-left:.5rem;vertical-align:middle;"` |
| 25 | style-Attribut | 1 | `<td colspan="3" style="padding:.5rem .6rem;color:var(--muted);font-size:.85rem;">` |
| 26 | style-Attribut | 1 | `<ul style="margin:0;padding-left:1.1rem;">` |
| 39 | style-Attribut | 1 | `<td colspan="3" style="padding:.5rem .6rem;color:var(--muted);font-style:italic;">` |
| 51 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;">` |
| 55 | style-Attribut | 1 | `<span style="color:var(--muted);font-family:monospace;margin-left:.5rem;">@account.Iban</span>` |
| 60 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 63 | style-Attribut | 1 | `<td style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 82 | style-Attribut | 1 | `<td colspan="2" style="padding:.4rem .6rem;text-align:right;white-space:nowrap;">` |
| 103 | style-Attribut | 1 | `<td style="padding:.5rem .6rem;">` |
| 122 | style-Attribut | 1 | `<td colspan="2" style="padding:.5rem .6rem;text-align:right;white-space:nowrap;">` |
| 124 | style-Attribut | 1 | `style="font-size:.8rem;padding:.2rem .6rem;"` |

### `FinanceManager.Web/Components/Shared/SecurityPriceImportPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 6 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:.75rem;">` |
| 7 | style-Attribut | 1 | `<div style="font-size:.9rem;opacity:.85;">` |
| 11 | style-Attribut | 1 | `<label class="icon-btn" style="align-self:flex-start;cursor:pointer;">` |
| 12 | style-Attribut | 1 | `<InputFile OnChange="OnFileSelected" accept=".csv,text/csv" style="display:none;" />` |
| 14 | style-Attribut | 1 | `<span style="margin-left:.4rem;">@Localizer["SecurityPricesImport_SelectFile"]</span>` |
| 19 | style-Attribut | 1 | `<div style="font-size:.85rem;">@_fileName</div>` |
| 22 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;">` |
| 34 | style-Attribut | 1 | `<div style="border:1px solid var(--border);border-radius:6px;padding:.65rem;">` |
| 42 | style-Attribut | 1 | `<ul style="margin:.4rem 0 0 1rem;">` |

### `FinanceManager.Web/Components/Shared/SecurityPricesBackfillPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | style-Attribut | 1 | `<div style="min-width:320px;">` |

### `FinanceManager.Web/Components/Shared/SetPasswordOverlay.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 11 | style-Attribut | 1 | `<div style="display:flex;flex-direction:column;gap:0.5rem;">` |
| 14 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Shared/SetupPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | style-Attribut | 1 | `<div class="setup-panel" role="region" aria-label="@(InnerComponentType == typeof(SetupSections) ? PanelLocalizer["Panel_Label_Setup"].Value : InnerComponentType?.Name)" style="bac` |

### `FinanceManager.Web/Components/Shared/StandardSymbolPickerPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 7 | style-Attribut | 1 | `<div class="standard-symbol-grid" style="display:grid;grid-template-columns:repeat(auto-fill,minmax(5.5rem,1fr));gap:.75rem;padding:.25rem;">` |
| 12 | style-Attribut | 1 | `style="display:flex;flex-direction:column;align-items:center;gap:.35rem;padding:.6rem .4rem;border:1px solid var(--border);border-radius:6px;background:transparent;color:inherit;cu` |
| 13 | style-Attribut | 1 | `<img src="api/attachments/@entry.Id/download" alt="@entry.Key" style="width:40px;height:40px;object-fit:contain;" />` |
| 14 | style-Attribut | 1 | `<span style="font-size:.7rem;opacity:.85;text-align:center;">@Localizer[entry.TitleResourceKey]</span>` |

### `FinanceManager.Web/Components/Shared/SymbolPreviewPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 5 | style-Attribut | 1 | `<div class="symbol-preview" style="display:flex;align-items:center;justify-content:center;padding:.5rem;">` |
| 7 | style-Attribut | 1 | `style="max-width:min(60vw,32rem);max-height:60vh;object-fit:contain;border-radius:8px;" />` |

### `FinanceManager.Web/Components/Shared/UploadStatus.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 13 | style-Attribut | 1 | `<div class="upload-progress" role="status" aria-live="polite" style="margin:0.5rem 0;">` |
| 14 | style-Attribut | 1 | `<div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:.25rem;">` |
| 18 | style-Attribut | 1 | `<div style="background:#222;border:1px solid var(--border);height:8px;border-radius:6px;overflow:hidden;">` |
| 19 | style-Attribut | 1 | `<div style="background:linear-gradient(90deg,#2d6cdf,#2da3df);height:100%;width:@ViewModel.UploadPercent%"></div>` |
| 23 | style-Attribut | 1 | `<div class="file" title="@ViewModel.CurrentFileName" style="margin-top:.25rem;font-size:.85rem;opacity:.9;">@ViewModel.CurrentFileName</div>` |
| 30 | style-Attribut | 1 | `<div class="alert alert-success import-success" style="margin:0.5rem 0;">` |
| 32 | style-Attribut | 1 | `<div style="margin-top:.25rem;">@string.Format(Localizer?["Import_Result_Count"]?.Value ?? "{0} drafts created.", CreatedCount)</div>` |
| 42 | style-Attribut | 1 | `<div class="error" style="margin:0.5rem 0;">@Error</div>` |
| 46 | style-Attribut | 1 | `<div class="error" style="margin:0.5rem 0;">@ViewModel.LastError</div>` |

### `FinanceManager.Web/Components/Shared/ValidationResultPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 15 | style-Attribut | 1 | `<div style="padding:.5rem;border:1px solid var(--border);border-radius:6px;background:var(--panel-bg);">` |
| 16 | style-Attribut | 1 | `<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:.4rem;">` |
| 17 | style-Attribut | 1 | `<div style="font-weight:600;">@Localizer["Validation_Header"]</div>` |
| 22 | style-Attribut | 1 | `<div style="margin-bottom:.5rem;">@((ValidationResult.IsValid) ? (Localizer?["Validation_Valid"] ?? "No errors found") : (Localizer?["Validation_Invalid"] ?? "Issues found"))</div>` |
| 23 | style-Attribut | 1 | `<ul style="margin:0;padding-left:1.25rem;">` |
| 26 | style-Attribut | 1 | `<li style="margin:.25rem 0;">` |
| 33 | style-Attribut | 1 | `<a href="@relatedRecordUrl" style="margin-left:.5rem;">@(Localizer?["Validation_OpenRelatedRecord"] ?? "Open record")</a>` |
| 42 | style-Attribut | 1 | `<div style="display:flex;gap:.5rem;margin-top:.6rem;justify-content:flex-end;">` |

### `FinanceManager.Web/Components/Statements/BudgetImpactSummaryPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 11 | style-Attribut | 1 | `<details style="margin-top:1rem;padding:.75rem;border:1px solid var(--border);border-radius:6px;background:var(--panel-bg);">` |
| 12 | style-Attribut | 1 | `<summary style="cursor:pointer;font-weight:600;list-style:none;">` |
| 14 | style-Attribut | 1 | `<span style="font-weight:400;opacity:.8;">(@BudgetImpact.Items.Count)</span>` |
| 16 | style-Attribut | 1 | `<div style="margin-top:.75rem;display:flex;flex-direction:column;gap:.5rem;">` |
| 34 | style-Attribut | 1 | `<div style="display:flex;align-items:start;gap:.5rem;@colorClass">` |
| 35 | style-Attribut | 1 | `<svg style="width:1.25rem;height:1.25rem;flex-shrink:0;margin-top:.125rem;"><use href="icons/sprite.svg#@iconName" /></svg>` |
| 36 | style-Attribut | 1 | `<div style="flex:1;">` |
| 37 | style-Attribut | 1 | `<div style="font-weight:600;">@hint.BudgetPurposeName (@hint.BudgetPeriod)</div>` |
| 38 | style-Attribut | 1 | `<div style="margin-top:.25rem;">` |
| 40 | style-Attribut | 1 | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_After"] ?? "After"): @hint.ActualAfter.ToString("C")</span>` |
| 41 | style-Attribut | 1 | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_FulfillmentChange"] ?? "Change in target fulfillment"): @hint.Delta.ToString("P0")</span>` |
| 45 | style-Attribut | 1 | `<div style="margin-top:.25rem;font-size:.9rem;opacity:.85;">@GetLocalizedMessage(hint.Reason)</div>` |

### `FinanceManager.Web/Components/Statements/BudgetImpactValidationPanel.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 11 | style-Attribut | 1 | `<details style="margin-top:1rem;padding:.75rem;border:1px solid var(--border);border-radius:6px;background:var(--panel-bg);">` |
| 12 | style-Attribut | 1 | `<summary style="cursor:pointer;font-weight:600;list-style:none;">` |
| 14 | style-Attribut | 1 | `<span style="font-weight:400;opacity:.8;">(@ValidationResult.BudgetImpact.Items.Count)</span>` |
| 16 | style-Attribut | 1 | `<div style="margin-top:.75rem;display:flex;flex-direction:column;gap:.5rem;">` |
| 34 | style-Attribut | 1 | `<div style="display:flex;align-items:start;gap:.5rem;@colorClass">` |
| 35 | style-Attribut | 1 | `<svg style="width:1.25rem;height:1.25rem;flex-shrink:0;margin-top:.125rem;"><use href="icons/sprite.svg#@iconName" /></svg>` |
| 36 | style-Attribut | 1 | `<div style="flex:1;">` |
| 37 | style-Attribut | 1 | `<div style="font-weight:600;">@hint.BudgetPurposeName (@hint.BudgetPeriod)</div>` |
| 38 | style-Attribut | 1 | `<div style="margin-top:.25rem;">` |
| 40 | style-Attribut | 1 | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_After"] ?? "After"): @hint.ActualAfter.ToString("C")</span>` |
| 41 | style-Attribut | 1 | `<span style="margin-left:.75rem;">@(Localizer?["BudgetImpact_FulfillmentChange"] ?? "Change in target fulfillment"): @hint.Delta.ToString("P0")</span>` |
| 45 | style-Attribut | 1 | `<div style="margin-top:.25rem;font-size:.9rem;opacity:.85;">@GetLocalizedMessage(hint.Reason)</div>` |

### `FinanceManager.Web/Shared/QuickEdit/QuickEditTable.razor`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 345 | style-Attribut | 1 | `<th style="text-align:right;">@(localizer != null ? localizer["List_Th_Amount"].Value : "Amount")</th>` |
| 351 | style-Attribut | 1 | `<th style="width:6rem">@(localizer != null ? (localizer["List_Th_Actions"].ResourceNotFound ? "Actions" : localizer["List_Th_Actions"].Value) : "Actions")</th>` |
| 368 | style-Attribut | 1 | `<tr id="qe_row_@item.Id" @key="item.Id" class="@rowClass" style="@rowStyle">` |
| 370 | style-Attribut | 1 | `<td style="text-align:left;vertical-align:middle;">` |
| 373 | style-Attribut | 1 | `<span style="color:#ffc107;margin-right:.25rem;font-weight:bold;cursor:help;" title="@rec.Hint">!</span>` |
| 391 | style-Attribut | 1 | `<td style="text-align:left;vertical-align:middle;">` |
| 413 | style-Attribut | 1 | `<td style="text-align:right;vertical-align:middle;">` |
| 425 | style-Attribut | 1 | `<td style="vertical-align:middle;">` |
| 437 | style-Attribut | 1 | `<td style="vertical-align:middle;">` |
| 449 | style-Attribut | 1 | `<td style="vertical-align:middle;">` |
| 473 | style-Attribut | 1 | `<span class="budget-impact-badge" style="display:inline-flex;vertical-align:middle;margin-left:.25rem;@budgetColorStyle" title="@GetBudgetTooltip(item.BudgetImpact)">` |
| 474 | style-Attribut | 1 | `<svg style="width:1rem;height:1rem;" aria-hidden="true"><use href="icons/sprite.svg#@budgetIconName" /></svg>` |
| 481 | style-Attribut | 1 | `<td class="qe-posting-type" style="vertical-align:middle;">` |
| 485 | style-Attribut | 1 | `<td class="qe-status" style="vertical-align:middle;">` |
| 489 | style-Attribut | 1 | `<td style="vertical-align:middle;display:flex;gap:.25rem;align-items:center;">` |
| 511 | style-Attribut | 1 | `<button type="button" class="btn btn-sm btn-outline-secondary" title="@(localizer != null ? localizer["Ribbon_ResetDuplicate"].Value : "Reset duplicate status")" style="pointer-eve` |
| 519 | style-Attribut | 1 | `<td colspan="@renderedCols" style="padding:.25rem .6rem .75rem .6rem;color:var(--muted);font-size:.9rem;">@((localizer != null) ? (localizer[rec.Hint] ?? rec.Hint) : rec.Hint)</td>` |
| 526 | style-Attribut | 1 | `<tr><td colspan="99" style="opacity:.6;">@("Loading...")</td></tr>` |

### `FinanceManager.Web/wwwroot/js/attachments.js`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 17 | JavaScript CSSOM/style-Schreibzugriff | 1 | `const highlight = () => { el.style.background = '#222'; el.style.borderColor = '#777'; };` |
| 18 | JavaScript CSSOM/style-Schreibzugriff | 1 | `const unhighlight = () => { el.style.background = '#1c1c1c'; el.style.borderColor = '#555'; };` |

### `FinanceManager.Web/wwwroot/js/financeManager.js`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 53 | JavaScript CSSOM/style-Schreibzugriff | 1 | `el.style.setProperty("--mst-loading-bar-color", randomColor(el));` |
| 305 | JavaScript CSSOM/style-Schreibzugriff | 1 | `a.style.display = "none";` |
| 552 | JavaScript CSSOM/style-Schreibzugriff | 1 | `ta.style.position = "absolute";` |
| 553 | JavaScript CSSOM/style-Schreibzugriff | 1 | `ta.style.left = "-9999px";` |

### `scripts/screenshots/fm-verify-iter5.js`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 92 | JavaScript CSSOM/style-Schreibzugriff | 1 | `document.querySelector('.fm-ribbon').style.maxWidth = '130px';` |
| 134 | JavaScript CSSOM/style-Schreibzugriff | 1 | `document.querySelector('.fm-ribbon').style.maxWidth = '';` |

### `scripts/screenshots/lib/app-harness.js`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 117 | script-Element | 1 | `body = body.replace(/<head([^>]*)>/i, `<head$1><script type="importmap">${importmap}</script>`);` |

### `scripts/screenshots/mcp-granular-shots.js`

| Zeile | Artefakt | Anzahl in Zeile | Nachweis (gekürzt) |
|---:|---|---:|---|
| 69 | script-Element | 1 | `body = body.replace(/<head([^>]*)>/i, `<head$1><script type="importmap">${importmap}</script>`);` |

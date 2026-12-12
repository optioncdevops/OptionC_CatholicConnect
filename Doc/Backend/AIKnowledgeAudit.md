# AI Knowledge Audit: menu path, buttons, row actions and fields (2026-12-11)

The owner found the published Diocese and Parish packs too thin: no menu path, no buttons and where they lead, no row actions and their routes, no word on which list page opens an add, edit, import or detail page. This is the audit of the published version 3 against the source code, what was changed in the extractor (`scripts/ai-knowledge/Build-AIKnowledge.ps1`) and what is still missing. How the catalog is built: `Doc/Backend/AIKnowledgeExtractor.md`; the numbers: `Doc/Backend/AIKnowledgeCoverage.md`.

## Method

- **Before** is the extraction of the extractor at the start of the work (the text that became published version 3 of both portals), reproduced offline with the script-replay menu: Diocese 169 pages, Parish 208 pages. **After** is the same offline run with the extractor of this change. The shared development database has more menu rows than the scripts replay (Diocese 171 and Parish 230 pages in the Draft loaded with `-MenuDatabase`, 22 more pages for Parish), so the counts below are a floor for the live catalog, not the live catalog.
- Every page was compared with the source: the page file and the components it imports (buttons, row-menu items, `navigate(...)` targets, `FormSection`, tabs, filters, `DataTable` props, the form controls) against the P line and the F lines of the pack. The counts come from the machine comparison of all pages (`coverage.json` of the extractor against the old `pages.json`); the sample tables were read by hand against the source files.
- "Buttons the user can press" leaves out Cancel, Close, Yes, No, OK, Retry, Clear, Reset, Apply, Search, Continue, Previous, Next, Done, Dismiss, Refresh, Reload and Remove (the generic labels the extractor never lists). For a sub-page (add, edit, import, detail, print) "menu path" means the statement of where it opens from, because it has no menu row.

## Counts (offline run, script-replay menu)

| Measure | Diocese before | Diocese after | Parish before | Parish after |
|---|---|---|---|---|
| Pages compared (menu pages + sub-pages) | 169 (52 + 117) | 169 | 208 (84 + 124) | 208 |
| Pages with an empty menu-path column in the P line (the column is the `ParentId` chain; unchanged, the full path is now also written in the text) | 24 | 24 | 27 | 27 |
| Pages that do not state the sidebar path `Main Menu > section > group > page` or the page they open from | 168 | 1 (`/profile`, opened from the account menu; its text says so) | 207 | 0 |
| Pages whose source has a button the user can press | 157 | | 188 | |
| ...of these, pages whose pack lists no button | 157 | 0 | 186 | 0 (1 page, `/liturgy-calendar`, has only a Cancel in a dialog) |
| Pages whose source has a row menu | 70 | | 97 | |
| ...of these, pages without the row menu or the click-a-row line in the pack | 18 | 0 | 10 | 3 (`/add-institution`, `/add-member`, `/add-staff`: the two row items are in a dialog of the form, not listed on it; not checked one by one) |
| ...of these, pages whose row menu named no route and no right | 52 | 0 (every item with a navigate target shows it; an item that opens a dialog or acts in place has none) | 87 | same |
| Pages with a form (controls in the source) | 108 | | 108 | |
| ...of these, pages with fewer fields than controls | 39 | 2 | 41 | 12 |
| Add, edit, import, detail, print or certificate pages | 100 | | 105 | |
| ...of these, pages whose text names the page and the button or row action that opens it | 0 (a generic sentence: "Open it with the add button on the Institutions page") | 85 | 0 | 102 |
| Pages whose pack states where a button or row item leads (a route) | 0 | 71 | 0 | 85 |

The 15 Diocese and 3 Parish sub-pages that do not name the button are record pages of the congregation family (`/add-religious-men-congregation-absence` and its siblings), `/add-meeting`, `/add-custom-report`, `/edit-my-ministry` and `/store-item-print`: no single list button opens them (they open from a tab or an embedded grid of the owner), so the text says "It belongs to {page} ({menu path})" and the owner's menu path. The two "fewer fields" numbers left (2 and 12) are labels the code builds at run time (below).

## What the pages looked like, kind by kind

Twenty-three Diocese and twenty-nine Parish pages, three of every kind that exists (add, edit, import, detail, print, certificate, report, settings, list, dashboard and "other" pages that no menu row owns), were read against the source. "controls / buttons / row items" is the source, then the old pack, then the new one.

### Diocese

| Page | Kind | Source (controls / buttons / row items) | Old pack (fields / buttons / row menu / routes / opener) | New pack (the same) | Old pack gaps found by the comparison |
|---|---|---|---|---|---|
| `/add-activity` | add | 12 / 1 / 0 | 12 / no / no / no / yes | 12 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/add-ad-hoc-report` | add | 18 / 4 / 0 | 6 / no / no / no / yes | 18 / yes / no / yes / yes | menu path or opener, buttons missing, fields missing, no target routes of buttons |
| `/add-announcement` | add | 5 / 1 / 0 | 5 / no / no / no / yes | 5 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/` | dashboard | 0 / 10 / 0 | 0 / no / no / no / no | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/catholic-school-details` | detail | 0 / 1 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/view-circular` | detail | 0 / 5 / 2 | 0 / no / no / no / yes | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, row menu missing, no target routes of buttons |
| `/view-custom-report` | detail | 0 / 3 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/edit-ad-hoc-report` | edit | 18 / 4 / 0 | 6 / no / no / no / yes | 18 / yes / no / yes / yes | menu path or opener, buttons missing, fields missing, no target routes of buttons |
| `/edit-announcement` | edit | 5 / 1 / 0 | 5 / no / no / no / yes | 5 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/import-institutions` | import | 0 / 3 / 0 | 0 / no / no / no / no | 0 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/import-parish` | import | 0 / 3 / 0 | 0 / no / no / no / no | 0 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/import-staff` | import | 2 / 3 / 0 | 2 / no / no / no / no | 2 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/announcements` | list | 0 / 2 / 3 | 0 / no / yes / no / no | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/associations` | list | 0 / 1 / 1 | 0 / no / no / no / no | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, row menu missing, no target routes of buttons |
| `/bishop-message` | list | 1 / 2 / 3 | 1 / no / yes / no / no | 1 / yes / yes / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/circular-acknowledgments` | other | 0 / 2 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/data-request-submissions` | other | 1 / 4 / 4 | 1 / no / yes / no / yes | 1 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/institutes` | other | 0 / 1 / 3 | 0 / no / yes / no / no | 0 / yes / yes / yes / no | menu path or opener, buttons missing, no target routes of buttons |
| `/ad-hoc-reports` | report | 0 / 2 / 1 | 0 / no / yes / no / yes | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/reports/congregations` | report | 0 / 1 / 0 | 0 / no / no / no / no | 0 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/reports/custom` | report | 0 / 1 / 3 | 0 / no / yes / no / no | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/settings` | settings | 7 / 2 / 0 | 6 / no / no / no / no | 7 / yes / no / no / yes | menu path or opener, buttons missing, fields missing, no target routes of buttons |
| `/user-rights` | settings | 0 / 1 / 0 | 0 / no / no / no / no | 0 / yes / no / no / yes | buttons missing, no target routes of buttons |

### Parish

| Page | Kind | Source (controls / buttons / row items) | Old pack | New pack | Old pack gaps found by the comparison |
|---|---|---|---|---|---|
| `/add-anointing` | add | 15 / 1 / 0 | 15 / no / no / no / yes | 15 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/baptism-certificate` | certificate | 0 / 2 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/` | dashboard | 0 / 1 / 0 | 0 / no / no / no / no | 0 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/store-item-details` | detail | 0 / 2 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/view-circular` | detail | 0 / 5 / 2 | 0 / no / no / no / yes | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, row menu missing, no target routes of buttons |
| `/view-event` | detail | 1 / 9 / 0 | 1 / no / no / no / yes | 1 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/edit-anointing` | edit | 15 / 1 / 0 | 15 / no / no / no / yes | 15 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/import-baptism` | import | 0 / 5 / 0 | 0 / no / no / no / no | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/import-confirmation` | import | 0 / 5 / 0 | 0 / no / no / no / no | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/import-eucharist` | import | 0 / 5 / 0 | 0 / no / no / no / no | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/activities` | list | 0 / 1 / 1 | 0 / no / yes / no / no | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/announcements` | list | 0 / 1 / 3 | 0 / no / yes / no / no | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/anointing-sick` | list | 0 / 1 / 1 | 0 / no / yes / no / no | 0 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/answer-survey` | other | 3 / 2 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, fields missing, no target routes of buttons |
| `/bulk-edit-families` | other | 8 / 1 / 0 | 8 / no / no / no / yes | 8 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/clone-worship-service` | other | 16 / 7 / 2 | 16 / no / yes / no / yes | 16 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/custom-report-print` | print | 0 / 1 / 0 | 0 / no / no / no / yes | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/print-meeting` | print | 0 / 2 / 0 | 0 / no / no / no / no | 0 / yes / no / yes / yes | menu path or opener, buttons missing, no target routes of buttons, opener not stated |
| `/audit-report` | report | 3 / 1 / 0 | 3 / no / no / no / no | 3 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/baptism-report` | report | 2 / 3 / 1 | 2 / no / yes / no / no | 2 / yes / yes / yes / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/birthday-report` | report | 2 / 3 / 0 | 2 / no / no / no / no | 2 / yes / no / no / yes | menu path or opener, buttons missing, no target routes of buttons |
| `/general-settings` | settings | 11 / 1 / 0 | 10 / no / no / no / no | 11 / yes / no / no / yes | menu path or opener, buttons missing, fields missing, no target routes of buttons |
| `/store-settings` | settings | 15 / 2 / 2 | 13 / no / yes / no / no | 13 / yes / yes / no / yes | menu path or opener, buttons missing, fields missing, no target routes of buttons |
| `/user-rights` | settings | 0 / 1 / 0 | 0 / no / no / no / no | 0 / yes / no / no / yes | buttons missing, no target routes of buttons |

### What the owner's complaint got right and wrong

- **Right:** the menu path was missing in the text (the column held only the group, empty for a top-level page), no pack listed a button, no row action had its route or right, and the opener of a sub-page was a generic sentence. 157 of 157 Diocese and 186 of 188 Parish pages with a button said nothing about it.
- **Not right as stated:** the published packs already carried most form fields (the F lines: 108 pages) and a row menu without routes for most list pages. The thinness was in the text around the fields, not in the fields. Fields were short on 39 Diocese and 41 Parish pages (checkbox and radio groups named by `legend=`, labels written as a template or as two alternatives, table-driven fields, kind tables).

## What changed in the extractor (static analysis first)

All of the following is read from the source by the extractor and needs no curation: the menu path (the `ParentId` chain of the menu, `Main Menu > Section > Group > Page`); for a sub-page the opener found by the routes (`navigate(...)`, `to=`, row-menu `onSelect`, `onRowClick`, one level of handler functions, the kind tables `addPath`, `addLabel`, `paths.add`); buttons with their target and right; row-menu items with target, right (`[Write]`) and "asks to confirm"; click-a-row targets; tabs, steps (`Stepper`), form sections, filters, table tools (search, print, export, selection, bulk actions), embedded grids; fields from `legend=`, template labels (`Add ${config.single}`), two-way labels ("A / B") and table-driven field lists. Curation (`scripts/ai-knowledge/curation/*.json`) is still used only where the code cannot say it: the purpose sentence, the Spanish title, the owner of a sub-page that no route names, and the Spanish of the labels.

## What is still incomplete

Source of the numbers: `coverage.json` of the final run.

| Portal | Page | What is short | Why |
|---|---|---|---|
| Diocese | `/profile` | 5 of 10 fields | the field labels come from a table of template strings with a run-time part |
| Diocese | `/data-acquisition` | the one field of the add-a-role dialog | `label={node.label}`, a label from data |
| Diocese | `/student-search` | the Search button | a generic label the extractor never lists (the page's Filters line names the search) |
| Diocese | `/diocese-calendar` | no button | the source has no button besides a generic one |
| Diocese | `/institutes`, `/profile` | no `Menu:` line | a record page and the account page: they are not menu rows, the text says where they open from |
| Parish | `/virtual-store` | 36 of 40 fields, four labels built at run time; the pack is 5,190 characters | the largest page of the portal (the store screens in one page) |
| Parish | `/store-settings` | 13 of 15 fields | two labels built at run time |
| Parish | `/answer-survey` | 0 of 3 fields | the survey questions are data |
| Parish | `/add-custom-report`, `/edit-custom-report`, `/add-matrimony`, `/edit-matrimony`, `/add-survey`, `/edit-survey`, `/edit-my-ministry`, `/data-acquisition`, `/virtual-store/payment-return` | one or two fields each | one label each is built at run time |
| Parish | `/liturgy-calendar` | no button | only a Cancel in a dialog |
| Parish | `/profile` | no `Menu:` line | the account page |
| Parish | `/prayer-reading-plans` ("Reading Plans") | not available | a menu row with no screen of its own; the pack says so ("not available in the portal yet") |

What no static reading can tell: a label that is data (a survey question, a role name), a rule that depends on the user's role beyond `canWrite` (the pack states Read or Write only), and a button a page shows only for some records (the pack lists the button without the condition).

## Spanish

The new segments follow `labels-es.json` (`uiEs`): the menu line, the buttons, row menu, tabs, steps, sections, filters and table lines are in Spanish; the on-screen labels (a button's name, a field's label) stay in English because the portal screens are English only. 8 Diocese and 59 Parish pages still have no Spanish purpose (the curated Spanish text is missing; the numbers equal published version 3).

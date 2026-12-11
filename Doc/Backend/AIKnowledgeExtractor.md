# AI Knowledge Extractor

The AI chat assistant (AIAssistant service) never reads the developer notes at run time: it learns each portal from the **knowledge catalog** in the database, one compact "page pack" at a time (`Source/Database/AIAssistant/README.md`, `.claude/architecture/AIAssistant/database.md` section 2a). The catalog is filled by a script, not by the API: `scripts/ai-knowledge/Build-AIKnowledge.ps1` (PowerShell, 2026-12-07). Staff then review, edit and publish the Draft on the AI Knowledge page of the Acutis portal.

## What it does

It reads the source code of one portal (`Diocese` or `Parish`), builds the catalog as three JSON files and, only when asked, loads them into the **open Draft** of that portal through `AIAssistant.usp_Knowledge_Manage`. **It never publishes** (publishing is a staff decision) and nothing is executed against a live API; no appsettings file is read. A text a source does not give is left empty. Spanish: the curated Spanish purpose and title are used as they are, and the segments the extractor adds to the purpose (menu path, buttons, row menu, tabs and so on, see "What the pack text carries") are written in Spanish from `labels-es.json` (`uiEs`); a page without a curated Spanish purpose keeps an empty Spanish purpose (staff add it).

| Source | Read from | Gives |
|---|---|---|
| 1 Menu | the seed statements of `{Portal}.ModuleFeature` in `Source/Database/2.Script` (replayed in script order, text only), or with `-MenuDatabase` a read-only `SELECT` on a live database | modules, pages, routes, titles, the menu hierarchy |
| 2 Routes | every `routes.tsx` / `routes/index.tsx` of `Source/Frontend/{diocese or parish}/src/modules` (lazy imports, aliases, `X_PATHS.key.slice(1)`, kind tables, the congregation record forms, `PENDING_PATHS` placeholders) | every route of the app: a menu route is a page, any other route is a **sub-page** (form, details, print, import) owned by a menu page |
| 3 Frontend | the page file of the route and the components it imports (`pages`, `components`, `partials`), the zod schemas of `validators/` named in them, the hooks and services | form fields (label, type, required, maximum length, pattern or options; labels from `legend=`, template literals of a kind table, two-way labels and table-driven field lists), tabs, steps, form sections, list columns, filters, table tools, buttons and row-menu items with the route they lead to and the right they need (`canWrite`), where a click on a row leads, the page and button or row action that opens a sub-page; the call graph page -> hook -> service -> controller action |
| 4 Backend | the controllers of the portal API **including abstract base controllers** (each concrete controller serves the base actions under its own name): verb, route, action name, `[FeatureAccess]`, body DTO, Swagger summary and description; the FluentValidation validators of the service and of `Shared/Common` | actions, endpoints, the required flag and limits of each field (merged into the field; the API wins on required, the smaller limit is kept) |
| 5 Messages | the `{Portal}Messages` constants of the Application message catalogs | glossary terms (English; the XML summary is the meaning) |
| 6 Files | the file limit constants (`*_FILE_LIMITS`, `*_SIGNATURE_LIMITS`, `*_IMPORT_LIMITS`, any `*_LIMITS` with `maxSizeMb`) of the validators a page reaches | file rules of a page |
| 7 Curation | `scripts/ai-knowledge/curation/{portal}.json` (key = route for pages, module code for modules, sub-page kind for templates) and `labels-es.json` | the texts the code cannot give: Spanish titles, the purpose of a page in English and Spanish, the owner of a sub-page, extra related pages, the Spanish of common field labels |

`.claude/architecture/{Portal}/pages.md` and `endpoints.md` are used only as a cross-check (what they name that the extraction did not find).

## How to run it

```powershell
# a dry run (the default): writes pages.json, endpoints.json and terms.json outside the repository and prints the counts, the gaps and the cross-check
powershell -NoProfile -File scripts\ai-knowledge\Build-AIKnowledge.ps1 -Portal Diocese -DryRun

# load into the open Draft of a SCRATCH database (Windows authentication; there is no password parameter and no default server)
powershell -NoProfile -File scripts\ai-knowledge\Build-AIKnowledge.ps1 -Portal Parish -Load -Server .\SQLEXPRESS -Database aiassistant_scratch
```

- **Load the Draft of a shared database with `-MenuDatabase <database>` (and `-SqlUser`)** when its menu holds rows no script has (the replay of `2.Script` cannot see them): the Draft then covers every live menu row, so freshness Uncovered stays 0.
- `-Load` needs `-Server` and `-Database`. **A database whose name does not end in `_scratch` is refused** unless `-AllowNonScratch` is passed on purpose. The connection is made with `Encrypt=True;TrustServerCertificate=True` and Windows authentication, or, with **`-SqlUser <login>`**, a SQL login whose password is read only from the environment variable `SQLCMDPASSWORD` (never a parameter or a file; the option also serves a `-MenuDatabase` read). On the shared development database `optionccom_parish` **the Diocese and Parish catalogs were loaded into it and published there as version 1 on 2026-12-08** (the scripts 001 to 046 were applied first, `scripts/Apply-AIAssistantScripts.ps1`; the publish is the staff decision on the AI Knowledge page).
- `-OutDir` (default: the temp folder, `ai-knowledge-{portal}`) **must be outside the repository**.
- `-BuildLabel` is stored on the Draft (default: `extractor` and the short git commit).
- It creates the Draft (`usp_Knowledge_Manage` ActionId 1) or reuses the open one, then upserts endpoints (4), pages (2) and terms (5) with `@ReplaceAll`, renders the packs (6) and prints the diff against the Published version (7).
- `-WriteSnapshot` (with `-SnapshotDir`, default `scripts/ai-knowledge/snapshots`) also writes the drift snapshot of the portal; `-PackReport` also renders every menu page pack in PowerShell exactly like `usp_Knowledge_RenderPacks` and writes the packs to `packs.txt` of `-OutDir` (`=== route` followed by the pack) and prints one `PACK|route|characters|tokens` line per page with the size distribution (used by `scripts/ai-knowledge/Measure-AIPromptSize.ps1`, `Doc/Backend/AIAssistantTokenMeasurement.md`). Both are read only and need no database.
- **A re-run overwrites staff edits of a Draft** (the pages it writes are replaced as a set): load into a fresh Draft, or copy the Published version into a Draft on the AI Knowledge page when the aim is to edit by hand.

## Real counts (2026-12-11, offline run with the script-replay menu)

| Portal | Pages (menu + sub-pages) | Fields | Actions | Endpoints | Terms |
|---|---|---|---|---|---|
| Diocese | 169 (52 + 117) | 1,618 | 863 | 482 | 382 |
| Parish | 208 (84 + 124) | 1,576 | 1,155 | 744 | 868 |

The 2026-12-09 extraction had 1,395 fields and 894 actions (Diocese) and 1,374 and 1,400 (Parish); the first (2026-12-07) 52 / 351 / 269 / 290 and 84 / 467 / 579 / 606. The fields rose because of the legend, template and table-driven labels. The action lines of the packs are then thinned (`Limit-PackSize`, below), so the Draft of the shared database loads fewer actions than this table (Diocese 822, Parish 1,117 with the live menu). The audit that raised the numbers, the coverage before and after and what stays thin are in `Doc/Backend/AIKnowledgeCoverage.md`. The extractor prints the same figures ("Coverage (strict)") and writes `coverage.json` (one record per page) in its output folder.

## What the pack text carries

The pack is rendered in SQL (`usp_Knowledge_RenderPacks`, script 017) from the catalog rows, so a new fact that has no column lives in the **purpose text** of the P line (`PurposeEn`, `PurposeEs`, 1,000 characters at most). The pack format is unchanged: `P`, `F`, `A`, `X` and `L` lines as before, `P|route|title|title_es|menu group|purpose`. **No C# code parses the lines**: the only reader of the purpose text is `AIPageFinder.IsAvailable`, which looks for the phrases "not available in the portal yet", "not built yet" and "no screen of its own" (kept as they were); the finder ranks pages on title, route and parent titles. The purpose is the curated sentence (at most 480 characters) followed by segments the extractor writes, in this order, cut at an item boundary when the 1,000 characters are used up:

| Segment | Example |
|---|---|
| `Menu:` the sidebar path, or for a sub-page how to reach it | `Menu: Main Menu > Parish > People > Families.` / `Menu: not a menu item. Open it from Families (Main Menu > Parish > People > Families) with the Add Family button.` / `It belongs to X (path)` when no static opener exists |
| `Buttons:` label, `[Write]` when it needs the write right, `-> /route` | `Buttons: Import [Write] -> /import-families; Add Family [Write] -> /add-family.` |
| `Row menu:` items with right, route and "(asks to confirm)"; `Clicking a row opens /route.` | `Row menu: History [Write] -> /family-history; Delete [Write] (asks to confirm).` |
| `Tabs:`, `Steps:`, `Sections:`, `Filters:` | `Sections: Basic Information, Physical Address.` |
| `Table:` search, print, export, selection, bulk actions; `Columns:` | `Table: search, print, export to Excel or Word.` |
| `Embedded grid columns:` / `Embedded grid row menu:` | for a form that holds a grid |

Where each segment comes from is in the table above (source 3); curation is used only for what the code cannot say (the purpose sentence, Spanish titles, the owner of a sub-page no route names). A page that opens only from a record (detail, edit) says "It needs the record chosen in the list". The Spanish text carries the same segments from `uiEs` of `labels-es.json`; the on-screen labels (button names, field labels, column names) stay in English because the portal screens are English only. The audit that led to this and what is still short: `Doc/Backend/AIKnowledgeAudit.md`.

**Pack size.** `Limit-PackSize` keeps a pack within about 3,000 characters by thinning only its action lines (shorter notes, then none, then at most two read actions, then none); fields, the menu path, buttons and the row menu are never cut. A page whose fields and change actions alone exceed that stays over it (2026-12-11, Draft with the live menu: Diocese 171 pages, largest 3,293 characters, 6 over 3,000; Parish 230, largest the Virtual Store at 5,190, 5 over 3,000). In action notes only the text that adds at least four words to the action title is kept.
## Known gaps

The sensitivity of a field comes from a keyword table and needs staff review; an endpoint's procedure and ActionId are not filled; Spanish purposes are missing for 7 Diocese and 56 Parish curated pages and the glossary is English only; services whose controller is chosen at run time and named by no kind table fall back to the feature endpoints of the menu page; the generated routes of the kind tables and of the congregation record forms are read by rule (`Get-FrontendRoutes`), so a new generator needs a new rule there. The rest is listed in `Doc/Backend/AIKnowledgeCoverage.md`.

## Curation file

`scripts/ai-knowledge/curation/{diocese,parish}.json` is committed and merged on every run (UTF-8, real Spanish characters). Keys: `pages` (route -> `titleEn` for a sub-page, `titleEs`, `purposeEn`, `purposeEs`, `owner` = the route of the page that opens it, `related` = routes), `modules` (module code such as `group-people` -> `titleEs`), `templates` (`placeholder`, `unavailable` = a menu row with no route in the app and no endpoint, `add`, `edit`, `details`, `print`, `import` -> `en`, `es`, `titleEs` with `{entity}` and `{owner}`). A page with no curated text takes the template of its sub-page kind, else the Swagger text of its controller (listed as `PagesNotCurated`). **Write only what the code does.** The text is followed by what the code shows (Columns, Filters, Tabs, Buttons, Row menu), at most 1,000 characters. A new page or sub-page needs a curated entry or falls back as above; the drift check shows it.

## Tests

- `Source/Tests/Database/AIAssistant/phase-1/test-knowledge-extractor.ps1` (69 checks against a scratch database with scripts 001 to 018 or more applied, 11 per portal of them on the new segments: menu path, add button with its route, row actions, opener text of add and edit pages, the import page, purpose at most 1,000 characters, every menu page states its menu path, a pack at most 9,000 characters; it loads the real sources into the open Draft of each portal, never publishes, and proves that the extractor refuses a database not named `*_scratch`).
- `Source/Tests/Database/AIAssistant/phase-1/test-knowledge-drift.ps1` (32 checks per portal, `-Portal Diocese` or `Parish`, no database, nothing written in the repository, about 2 minutes: eleven extractor runs): the snapshot is deterministic (two runs give byte-identical files, in a stable layout, with no timestamp, machine path or secret), the committed snapshots equal what the code gives now (exit 0), a new, removed or changed page, endpoint, glossary or total is reported (exit 1) with the next steps, `-Update` rewrites a snapshot byte for byte, a missing snapshot is a difference, and an extractor that cannot run ends with exit 2.
- `Source/Tests/Database/AIAssistant/phase-2-token-savings/db-test-knowledge-freshness.ps1` (52 checks of `usp_Knowledge_Freshness`, scripts 034 and 070, on a scratch database).
- `Source/Tests/Database/AIAssistant/phase-6-knowledge-coverage/db-test-knowledge-coverage.ps1` (34 checks on a scratch database with 001 to 070: sub-pages and Spanish titles in the Draft, a purpose on every page, portal separation of endpoints and routes and of the rules pack, publish in scratch and a re-run that creates a NEW Draft with the same page count and no duplicated rows, no sub-page reported as an orphan).
- The committed snapshots `scripts/ai-knowledge/snapshots/{diocese,parish}.json` (Diocese 169 pages and 482 endpoints, Parish 208 and 744) equal the code: `Test-AIKnowledgeDrift.ps1` ended with exit 0 on 2026-12-09 (about 2 to 3 minutes per portal now: the extractor reads the call graph and the validators). **On 2026-12-10 version 2 was published on the shared development database (Diocese 180 pages, Parish 231 pages, Status 2 Published; v1 with 62 and 99 pages is Archived); the snapshots were deliberately not updated after that live-menu publish, so they hold 169 and 208 pages against 180 and 231 published. On 2026-12-11 a fresh Diocese Draft was loaded with `-MenuDatabase` and published as v3 (181 pages: the two announcement form pages now list the text as `RichText 20000`, plus the Institution Report menu row); the snapshot was again not updated. The Parish Draft 6 (242 pages, 11 more than v2) was published the same day at 05:51 UTC as Parish version 3 through `usp_Knowledge_Manage` ActionId 8 with `@UserId` 1; the Parish freshness check now shows 0 uncovered pages and 1 thin page (Worship Settings). The published catalog covers every menu page of both portals.** **On 2026-12-11 the extractor was extended (menu path, buttons, row menu and the other segments, "What the pack text carries") and the snapshots were rewritten for it: Diocese 169 pages and 482 endpoints, Parish 208 and 744; `Test-AIKnowledgeDrift.ps1` ends with exit 0 for both. A Draft of each portal was loaded into the shared development database with `-MenuDatabase` (Diocese Draft 7 with 181 pages, Parish Draft 8 with 243 pages, the live menu, `Reading Plans` now present with the unavailable text); the extractor run does not publish; they were published the same day, 2026-12-11 09:23 UTC, as **Diocese version 4 (id 7, 181 pages; freshness Uncovered 0, Thin 0, up to date) and Parish version 4 (id 8, 243 pages)**, and the versions 3 were closed. The Parish freshness now shows Uncovered 1 (`/sacrament-applications`), Orphaned 1 (`/my-parish-profile`) and Thin 1 (`/worship-settings`): the first two come from a change of the shared development database menu rows that no script or frontend page matches. Pack sizes of version 4: Diocese average 1,492 characters (largest 3,293, was 5,402), Parish average 1,289 (largest 5,190 `/virtual-store`, was 13,182).** The prompt-size estimate built on the extractor is `scripts/ai-knowledge/Measure-AIPromptSize.ps1` (65 checks of its tool in `Source/Tests/E2E/AIAssistant/token-savings/Test-MeasureAITokens.ps1`).

## Keeping the catalog current

The chat answers only from the **Published** catalog. A change to the Diocese or Parish portals that the catalog does not know makes the chat answer from stale knowledge, and nothing else notices. Three checks make it visible; the rule is in the root `CLAUDE.md` ("Working agreements").

### What triggers the work

A new or changed **page, menu row (`{Portal}.ModuleFeature`), form field or tab (Diocese and Parish frontends), action, endpoint, `[FeatureAccess]`, Swagger text or `{Portal}Messages` constant** of those two portals. Also: a page that becomes inactive or changes route.

### The procedure (in the same change as the code)

1. Finish the code and its notes as usual, then run `powershell -NoProfile -File scripts\ai-knowledge\Test-AIKnowledgeDrift.ps1` (add `-Portal Diocese` or `-Portal Parish` to limit it). It exits 1 and lists each NEW, REMOVED or CHANGED page (what changed: route, title, fields, actions, endpoints, file rules, purpose text), endpoint and the glossary. If it reports nothing, the change did not reach the catalog (a style-only change): stop.
2. Load a fresh Draft: `Build-AIKnowledge.ps1 -Portal X -Load -Server <server> -Database <scratch database>` (rules above: a scratch database unless `-AllowNonScratch`; never publishes; `-SqlUser` for a SQL login). For the shared database, create the Draft on the AI Knowledge page ("Create Draft", empty) and let the extractor fill it; a re-run overwrites staff edits of that Draft.
3. On the AI Knowledge page (`/ai-knowledge`) open the Draft, read **Review Changes** (the pages that differ from the Published version), fix what the code cannot give (the purpose text of a new page, Spanish titles, the sensitivity of a new field) and **Publish**.
4. Answer the FAQ entries that now **Need Review** (AI FAQ page: an Active entry written against an older Published version). Re-save an entry that is still right; edit or retire one that is not.
5. Run `Test-AIKnowledgeDrift.ps1 -Update` (rewrites `scripts/ai-knowledge/snapshots/{portal}.json`), run it once more without `-Update` (exit 0) and commit the snapshot with the change.

### The three checks

| Check | Needs | Says |
|---|---|---|
| `scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1` (offline; `-Portal`, `-Update`, `-SnapshotDir`) | the repository only; about 30 s per portal (62 s for both on 2026-12-08); exit 0 equal, 1 drift, 2 the extractor could not run | the code differs from the snapshot taken when the catalog was last published. `Build-AIKnowledge.ps1 -WriteSnapshot` writes the snapshot (per page: code, route, title, parent, counts and a content hash of its fields, actions, endpoints and file rules; the endpoints and the glossary as hashes; the totals; stable order, no timestamp, no machine path, no secret). Use it before a commit and in a pipeline. |
| The **freshness strip** on the AI Knowledge page and **Out Of Date Pages** (`/ai-knowledge-freshness`; API `GetAIKnowledgeFreshness` and `GetAIKnowledgeFreshnessList`, `AIAssistant.usp_Knowledge_Freshness`, script 034) | the live database | per active portal: **Not covered** = an active menu page with a route that no Published page covers (matched by menu id, then by route); **Orphaned** = a Published page whose menu row was removed, switched off or moved to another route; **Thin** (strict since script 070) = a Published page with no purpose text, or fields of which none states a required flag, a maximum length or a pattern, or an action whose endpoint has no summary (a page with no action is not thin); a **sub-page** (no menu id, a page as parent) is never an orphan; and the Active FAQ entries written against an older Published version. Green only when all four counts are 0. It reads the live menu table named in `AIAssistant.KnowledgePortal.MenuTable`. |
| `Source/Tests/Database/AIAssistant/phase-1/test-knowledge-drift.ps1` (and `phase-2-token-savings/db-test-knowledge-freshness.ps1`) | the repository; a scratch database for the second | prove the two checks above. |

The drift check says **the code moved**; the freshness strip says **the database is behind**. A release is ready only when both are clean.

### Adding a new portal to the catalog (Event, Congregation, Donor, Seminary)

1. **Portal row.** `AIAssistant.KnowledgePortal` already holds the code. A numbered script in `Source/Database/AIAssistant` sets `IsActive = 1` and, when the portal has a menu table, its `MenuTable` (for example `Event.ModuleFeature`); the table needs `Id`, `Title`, `RoutePath` and `IsActive`, or the freshness check reports the menu as not readable.
2. **Extractor.** Add the portal to the `ValidateSet` of `Build-AIKnowledge.ps1` and `Test-AIKnowledgeDrift.ps1`, and check its three source conventions: the menu rows (`Get-MenuFromScripts`), the frontend app `Source/Frontend/{portal}/src/modules`, and the API (`{Portal}Feature.cs`, `ApiActionName.{Portal}`, `{Portal}SwaggerOperationDocs.cs`, the `{Portal}MessageCatalog.cs` files). Run the dry run and read the gaps.
3. **Staff screens.** Add the code to `AI_KNOWLEDGE_PORTAL_VALUES` and the label to `PORTAL_LABELS` in the `ai-knowledge` module of `parish-acutis` (and to the AI FAQ and AI Rules screens' portal pickers).
4. **Chat icon.** The portal app gets the `ai-assistant` chat module and its entry in the layout, as `diocese` and `parish` have, and the AI Customer is switched on for the portal's accounts.
5. **Snapshot.** Load, review and publish the first Draft, then `Test-AIKnowledgeDrift.ps1 -Portal X -Update` and commit `scripts/ai-knowledge/snapshots/{portal}.json`. Add the portal to the loop of the freshness harness only if its menu table differs.

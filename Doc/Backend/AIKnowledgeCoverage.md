# AI Knowledge Coverage

Offline audit of the knowledge catalog the AI chat answers from (2026-12-09). Numbers come from `scripts/ai-knowledge/Build-AIKnowledge.ps1 -DryRun` (printed under "Coverage (strict)", also `coverage.json` in the output folder); nothing here needs a database. The procedure is in `Doc/Backend/AIKnowledgeExtractor.md`.

## What was wrong before

The first extractor (2026-12-07) built one page pack per **menu row** only, from the `[FeatureAccess]` link of a controller. Consequences:

- Every route that is not a menu row had **no pack**: the add and edit forms, details, print, import and certificate pages. The chat sends the router path, so on those pages it answered "no help for this page". Diocese 117 and Parish 124 such routes.
- Controllers that derive from an abstract base class (`ActivityControllerBase`, the congregation, meeting and other bases) were not read: **192 Diocese and 138 Parish endpoints were missing** from the catalog.
- Fields were read from the page files of the whole module, so shared modules and forms in a separate page had none; `required` came from the JSX attribute only (no zod schema, no FluentValidation).
- The purpose of a page was the Swagger text of its controller (code words), and 16 Diocese and 10 Parish pages had none; "thin" in the freshness strip was 17 (Diocese) and 14 (Parish): no purpose text or no action.

## Numbers, before and after

| | Diocese before | Diocese after | Parish before | Parish after |
|---|---|---|---|---|
| Routes in the app (menu rows with a route + sub-routes + Coming Soon placeholders) | 170 | 170 | 200 | 200 |
| Pages in the catalog (routes with a pack) | 52 | **169** (52 menu + 117 sub-pages) | 84 | **208** (84 menu + 124 sub-pages) |
| Routes covered | 52 of 169 (31%) | 169 of 169 | 84 of 208 (40%) | 208 of 208 |
| Endpoints in the API / in the catalog | 482 / 290 | 482 / 482 | 744 / 606 | 744 / 744 |
| Endpoints tied to a page (actions) | 269 on 35 pages | 464 endpoints, 863 actions on 162 pages (2026-12-11; the packs then carry fewer, see below) | 579 on 75 pages | 665 endpoints, 1,155 actions on 196 pages (2026-12-11; 733 and 1,400 on 2026-12-09) |
| Form fields | 351 on 22 pages | 1,618 on 107 pages (2026-12-11; 1,395 on 2026-12-09) | 467 on 36 pages | 1,576 on 107 pages (2026-12-11; 1,374 on 2026-12-09) |
| Fields that state required | not counted (JSX attribute only) | 737 | not counted | 709 |
| Fields with a limit, pattern or options | maximum length only | 695 | maximum length only | 820 |
| Fields matched to a FluentValidation rule | none | 910 | none | 955 |
| Pages with a purpose text | 36 of 52 | **169 of 169** (71 curated, the rest from a template) | 74 of 84 | **208 of 208** (127 curated) |
| Spanish page titles / purposes | 0 / 0 | 169 / 162 | 0 / 0 | 208 / 152 |
| Thin (strict) pages | 17 (shared DB: no purpose or no action) | **0** | 14 | **1** |

"Routes in the app" counts every lazy route of every `routes` file of the portal's modules plus the `PENDING_PATHS` placeholders, and the generated routes (the kind tables of the ministries and congregations, the congregation record forms `/{mode}-{detail path}-{form}`).

## How a page is built now

- **Page and sub-page.** Every menu row with a route is a page; every other route of the app is a **sub-page**: Kind 1, `SourceFeatureId` NULL, its parent is the menu page that opens it (words of the route against the menu routes of the same routes file; `owner` in the curation file overrides). Its pack path is therefore "Menu group > Owner page".
- **Fields** come from the page file and the components it imports (not the whole module): label, type, required (JSX `required`, `required={!isEdit}`; conditional ones are marked "required in some cases"), maximum length (`maxLength`, `*_FIELD_LIMITS`), the zod schema named in the page (min 1 = required, max, format message, options) and the **FluentValidation rules of the body DTO of the page's endpoints** (required, `MaximumLength`, `Length`, `InclusiveBetween`, `EmailAddress`; validators of the service and of `Shared/Common`, `Include` followed, DTO parents followed). The API wins on required; for a longer limit the smaller one is kept.
- **Actions and endpoints** come from the call graph page -> hook -> service method -> `route('Action')` -> controller action, so a page lists what it really calls. Kind-driven services (`route(kind, 'GetPeople')`) are resolved by the words of the route against the controller names; calls that several controllers of one family share (Council, Commission, ... Activity) are listed once with "Same call for: ...". Feature endpoints that no route of the module claims stay on the menu page. The legacy school system calls are shown as the four forwarder endpoints.
- **Purpose.** Curated English and Spanish text in `scripts/ai-knowledge/curation/{portal}.json` (key = route; modules by code), else a template for the sub-page kind (add, edit, details, print, import), else the Swagger text. The extractor appends what the code shows: Columns, Filters, Tabs, Buttons and Row menu, so the purpose says what is on the screen. Coming Soon routes get a fixed text.
- **Related pages.** An owner lists its sub-pages (at most eight) and a sub-page lists its owner, so the model may name `/add-vicariate` from `/vicariates`.
- **Shared text lives in the rules pack:** script 070 adds one staff rule per portal (`PORTAL_ONLY_DIOCESE`, `PORTAL_ONLY_PARISH`): the assistant serves only the portal it is on, and a role sees a page only when User Rights grant it (Read Only views, Read/Write changes). A page pack never repeats it.

## Portal separation

A catalog version belongs to one portal (`KnowledgeVersion.PortalCode`); every page, field, action, relation, file rule, endpoint and term hangs from its version, so there are no shared rows, and the page pack is read by `(PortalCode, RoutePath)` of the Published version only. `Source/Tests/Database/AIAssistant/phase-6-knowledge-coverage/db-test-knowledge-coverage.ps1` proves it on a scratch database (the endpoints of a Draft are all of the portal's own service, a route is unique per version, the rules pack of a portal holds its own `PORTAL_ONLY_*` rule and never the other's). The locked rule TENANT_ISOLATION and rule 3 of the fixed instructions stay as they were.

## What stays thin or open, and why

- **`/worship-settings` (Parish), thin:** its four fields are time pickers with no `required`, no limit and no API rule; nothing in the source states a rule. The purpose is present.
- **Fields with no limit known (text fields): 23 Diocese, 44 Parish.** Free text the form and the API leave unlimited (or limited in the stored procedure only).
- **API differences found while merging** (listed as `API NOTE` by the extractor, for a developer): 8 Diocese and 3 Parish fields have a form limit different from the API limit (the smaller is kept), and a few fields are optional in the form and required by the API.
- **Spanish.** Page titles are complete. Spanish purposes are complete for every page since knowledge version 6 (2026-12-11: the 7 Diocese and 54 Parish pages that had English only got a curated Spanish title and purpose). Field label translations exist for the 150 most frequent labels (`curation/labels-es.json`); the pack has no Spanish field column, so they are stored for staff only. Glossary terms stay English.
- **Endpoints not tied to a page (they are in the endpoint table):** Diocese 8 (Authentication x7, `LegacyDiocese.ForwardLegacyPut`), Parish 11 (Authentication x5, `Notification.GetNotificationSummary`, the public registration x3, the payment callback and webhook).
- **Parish `/virtual-store/*` rows** (inventory, sales, returns, reports, orders, shop, delivery, payments) are access-right rows of tabs of the one Virtual Store page: they have no route in the app, so their packs are never read; the Virtual Store pack carries every tab and is the largest pack.
- **Menu rows that exist only in the live database** (shared Parish menu: Id 58 now Parish Calendar, 300 My Family group, 301 Family Profile, 302 Sacramental Records, 303 Households): no numbered script holds them and the app has no route for them, so the replay of the scripts does not see them. Load with `-MenuDatabase <database>` (read-only SELECT of `{Portal}.ModuleFeature`) and the Draft follows the live menu: a menu row with no route in the app, no curated text and no endpoint gets the short pack "listed in the menu but not available in the portal yet" (template `unavailable`, no fields, no actions); a route of the app the live menu does not list becomes a sub-page. Spanish titles for these five rows are in `curation/parish.json`. Without `-MenuDatabase` the strict freshness view reports them Uncovered.
- **Not read statically:** services whose controller is a run-time value that no kind table names; they fall back to the feature endpoints of the menu page.
- **No-rule pages by nature:** Coming Soon pages (Diocese 6 sacramental reports, Parish `/institutes`; `/alerts` was one until 2026-12-16) have a purpose and nothing else.

## Menu path, buttons and row actions (2026-12-11)

The owner found the published packs thin on the menu path, the buttons and where they lead, the row actions and their routes, and the page that opens an add, edit or import page. The audit (23 Diocese and 29 Parish pages read against the source, every page compared by machine) is `Doc/Backend/AIKnowledgeAudit.md`; the extractor now reads these from the code and writes them into the purpose text (`Doc/Backend/AIKnowledgeExtractor.md`, "What the pack text carries").

| Measure (offline run, 169 Diocese and 208 Parish pages) | Diocese before | Diocese after | Parish before | Parish after |
|---|---|---|---|---|
| Pages that do not state the sidebar path or the page they open from | 168 | 1 | 207 | 0 |
| Pages with a button the user can press whose pack lists no button | 157 of 157 | 0 | 186 of 188 | 0 |
| Pages with a row menu in the source whose pack has none | 18 of 70 | 0 | 10 of 97 | 3 |
| Pages that state where a button or row item leads | 0 | 71 | 0 | 85 |
| Pages with fewer fields than form controls | 39 | 2 | 41 | 12 |

**Pack size, Kind-1 packs** (published version 3 against the Draft of the same day loaded with the live menu: Diocese 171 pages, Parish 230):

| | Diocese before | Diocese after | Parish before | Parish after |
|---|---|---|---|---|
| Average `PackText` (characters) | 1,372 | 1,492 | 1,313 | 1,289 |
| Average `PackTokenEstimate` | 343 | 373 | 329 | 323 |
| Largest `PackText` (characters) | 5,402 | 3,293 (`/edit-priest`) | 13,182 | 5,190 (`/virtual-store`) |
| Largest `PackTokenEstimate` | 1,351 | 824 | 3,296 | 1,298 |
| Packs over 3,000 characters | 6 | 6 | 6 | 5 |

The averages of the published versions are over the 171 and 229 pages that were published; the Parish Draft has one page more (`/prayer-reading-plans`, "Reading Plans", with the unavailable text). The action lines were thinned for this (`Limit-PackSize`): the Draft loads 822 Diocese and 1,117 Parish actions where the extraction finds 863 and 1,155 (and 1,400 on 2026-12-09 for Parish), so the packs list fewer read calls and shorter notes of the large pages. The large packs left are pages whose fields alone are long (the forms of a priest, a religious or a seminarian: 62 to 65 fields) and the Virtual Store. **These Drafts were published on 2026-12-11 09:23 UTC as Diocese version 4 (181 pages) and Parish version 4 (243 pages); the "after" columns above are the pack sizes now published.** The Parish freshness then showed Uncovered 1 (`/sacrament-applications`), Orphaned 1 (`/my-parish-profile`) and Thin 1 (`/worship-settings`), the first two from shared development database menu rows that no script or frontend page matches (see `AIKnowledgeExtractor.md`).

**Prompt size** (`Measure-AIPromptSize.ps1`, offline, same tool as the table above):

| | 2026-12-09 | 2026-12-11 |
|---|---|---|
| Diocese page packs (tokens) | median 295, p90 636, max 1,351 | median 338, p90 669, max 824 |
| Diocese stable prefix below the 1,024 minimum | 90 of 169 | 72 of 169 (42.6%) |
| Parish page packs (tokens) | median 306, p90 628, max 3,296 | median 286, p90 637, max 1,300 |
| Parish stable prefix below the 1,024 minimum | 105 of 208 | 110 of 208 (52.9%) |

So the median grew by about 43 tokens for Diocese and shrank by 20 for Parish; the largest pack fell by 527 (Diocese) and 1,996 (Parish) tokens.
## Prompt size

See "Prompt size" in `Doc/Backend/AIAssistantTokenMeasurement.md` and the figures printed by `scripts/ai-knowledge/Measure-AIPromptSize.ps1`; the numbers of this audit are in the final section below.

### Measured (offline, 2026-12-09)

| | Before (2026-12-08) | After |
|---|---|---|
| Fixed prefix (instructions 316 + locked rules block 387 tokens) | 703 tokens | 703 tokens; the staff rule `PORTAL_ONLY_*` of script 070 adds about 60 tokens to the rules pack of its portal (the tool reads only the locked seed) |
| Diocese page packs (tokens) | 52 pages: min 11, median 199, p90 686, max 912 | 169 pages: min 41, median 295, p90 636, max 1,351 (`/religious-women-congregation`) |
| Parish page packs (tokens) | 84 pages: min 7, median 227, p90 762, max 1,077 | 208 pages: min 30, median 306, p90 628, max 3,296 (`/virtual-store`, one page for every tab of the store) |
| Stable prefix below the 1,024 caching minimum | Diocese 36 of 52, Parish 48 of 84 | Diocese 90 of 169 (53%), Parish 105 of 208 (50%): the small forms and Coming Soon pages |

Packs stay compact: the median pack grew by about 100 tokens while the pages with a pack tripled, the p90 fell (the duplicated feature endpoints moved to the page that calls them), and the text every page shares (portal scope, access by role) is written once in the rules pack. The add and edit form of a record carry the same fields, but the chat sends only the pack of the page the user is on, so nothing is sent twice.

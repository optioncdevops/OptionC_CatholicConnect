# Phase 9 - Communication

State: Testing (started 2026-11-13; built and tested 2026-11-13, the owner's browser check open) | Depends on: phase 0 (rights), phase 3 (families, members: the family head), phase 7 (ministries: the ministries head), phase 1 (`dbo.Role` of the parish) | Legacy pages: `pastor-message`, `announcement`, `add-announcement`, `edit-announcement`, `newsletter`, `connect-cards`, `add-connect-card`, `view-connect-card`, `view-blog-details`, `show-blog-details`, `add-blog-details`, `view-forum-details`, `show-forum-details`, `add-forum-details`, `alerts`, `add-alert`, `edit-alert`, `alert-list`, `alert-status`, `settings`, `alert-preference` | New objects: about 14 tables, 8 procedures, 45 endpoints, 5 modules (planned)

This file is the plan. The legacy behaviour is in `Doc/Migration/ParishPortal/Inventory/E_communication_facility_accounts_health.md` sections 0 to 5 and 9 to 13; the defaults P54 to P56 are recorded in `Doc/Migration/ParishPortal/README.md` (questions 38 to 40). Owner instruction 2026-11-13: keep going without blocking; questions are collected for the owner.

## 1. Scope (items)

| Item | Legacy | New | Step | State |
|---|---|---|---|---|
| 9.8 | Pastor Message `pastor-message` | `/pastor-message` -> `PastorMessage/*` | A | Tested |
| 9.7 | Announcements `announcement`, `add-announcement`, `edit-announcement` | `/announcements`, `/add-announcement`, `/edit-announcement` -> `Announcement/*` | A | Tested |
| 9.9 | Newsletters `newsletter` | `/newsletters` -> `Newsletter/*` | B | Tested |
| 9.10 | Connect Cards `connect-cards`, `add-connect-card`, `view-connect-card` | `/connect-cards`, `/add-connect-card`, `/edit-connect-card`, `/connect-card` -> `ConnectCard/*` | C | Tested |
| 9.11 | Blogs and Forums (six legacy routes) | `/blogs`, `/forums`, `/add-post`, `/edit-post`, `/post` -> `Blog/*`, `Forum/*`, `BlogInteraction/*`, `ForumInteraction/*` | D | Tested |
| 9.1 to 9.6 | Alerts (pages, sending jobs) | not built in this phase | - | Blocked (P55: the provider, Inventory E Q1) |

## 2. Design

### Step A - pastor message and announcements (script 092)
`Parish.PastorMessage` (one row per parish, plain text, P56) with `Parish.usp_PastorMessage_Manage` (1 save, 2 get); `PastorMessageController` (91). Announcements over the shared `dbo.Announcement` (DioceseId, ParishId NULL for a diocese announcement, title unique in its scope, plain-text content, DateFrom, DateTo) and `dbo.AnnouncementAudience` (the audience codes of the legacy: -1 All, -2 Diocese, -3 Parish, -4 Family Head, -5 Diocese Ministries Head, -6 Ministries Head, or a `dbo.Role` id), created by this script because the Diocese service has not built its announcements yet (P54); `Parish.usp_Announcement_Manage` (1 insert, 2 update, 3 delete (the author only, as in the legacy), 4 get (only when visible), 5 paged list of the visible announcements: the parish's own and the diocese's addressed to the parish level, current by default or inside a date range, 6 options: the audiences a parish may address). The visibility rule of the legacy is copied and runs on the server with the role and user of the token; the date rule is fixed (`DateFrom <= today`). `AnnouncementController` (21).

### Step B - newsletters (script 093)
`Parish.Newsletter` (name unique per parish, DateFrom, DateTo, the stored file name, the original name, the content type, the size); the file (PDF, JPEG, PNG by signature, a size limit) under `ParishFilePaths` of `Doc_BasePath`, downloaded through the API; an edit action added (the legacy dialog said "Edit" and only inserted). `NewsletterController` (20).

### Step C - connect cards (script 094)
`Parish.ConnectCardType` (the four active legacy types 1 Page, 2 Link, 6 Quote, 8 Gallery), `Parish.ConnectCard` (type, name unique per parish, DateFrom, DateTo, link, content, footer, the background image), `Parish.ConnectCardAudience` (roles), `Parish.ConnectCardImage` (the gallery); the audience and the date range applied on the list (the legacy stored and ignored them); images under `Doc_BasePath`. `ConnectCardController` (18).

### Step D - blogs and forums (script 095)
`Parish.Post` (Kind 1 blog, 2 forum; title unique per parish and kind, date, content, media link, category, active status, the image of a blog), `Parish.PostCategory` and `Parish.PostTag` with `Parish.PostTagLink`, `Parish.PostComment` (published at once; the author, the pastor and the admin delete), `Parish.PostReaction` (like or dislike, one per user and post); counts scoped to the parish; categories and tags maintained on the page. Controllers per kind on one base (109 Blogs, 110 Forums).

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Anonymous controllers, parish, user and role from the browser | the menu right on every action; parish, user and role from the token |
| Audience stored as CSV and again in an xref; connect card audience and dates never applied | one audience table; applied on the server |
| Dates as `MM/dd/yyyy` text sorted as strings; non-SARGable `FORMAT` predicates | `date` columns, SARGable range predicates |
| Files under the public `wwwroot/Attachments`, client file names in paths | files under `Doc_BasePath`, server-chosen names, type by signature, authenticated download |
| Heaps without keys, WHILE loops over CSVs, no transactions | keys, table-valued parameters, one transaction per save |
| Unpaged lists | server paging, search and sort |

## 4. Work breakdown

- [x] Step A: script 092, backend, tests, e2e, frontend, notes (2026-11-13: 092 applied twice, `check_092` passed, plan restructured and checked; 2 controllers, 8 actions; +127 API and +63 Application tests; e2e 7 / 7 direct and through the gateway; `modules/pastor-message`, `modules/announcements`; the shared `intToText`; MAPPING 9.7, 9.8 Tested)
- [x] Step B: script 093, backend, tests, e2e, frontend, notes (2026-11-13: 093 applied twice, `check_093` passed, plan checked; 6 actions; e2e 7 / 7 both ways; `modules/newsletters`; MAPPING 9.9 Tested)
- [x] Step C: script 094, backend, tests, e2e, frontend, notes (2026-11-13: 094 applied twice, `check_094` passed, plan checked; 10 actions; e2e 7 / 7 both ways; `modules/connect-cards`; MAPPING 9.10 Tested)
- [x] Step D: script 095, backend, tests, e2e, frontend, notes (2026-11-13: 095 applied twice, `check_095` passed, plan checked; 12 action names, 24 endpoints; e2e 7 / 7 both ways; `modules/posts`; MAPPING 9.11 Tested; tests of B to D +565 API and +311 Application)
- [-] Alerts: Blocked (P55)
- [x] `TEST.md`, `SUMMARY.md` (2026-11-13)

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/SKILL.md` section 6: every item with a final MAPPING state; scripts applied twice with plan checks on 100,000 rows; build 0 / 0 and every test passing with tests for each new controller, action, service and validator; `npm run check` in every app touched; the e2e cases passing direct and through the gateway; `TEST.md`, `SUMMARY.md`, `LOG.md`, `PHASES.md`, `MAPPING.md`, the notes in both places and `Doc/` updated; no secret in any file.
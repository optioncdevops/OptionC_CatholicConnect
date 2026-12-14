# Job Portal UI/UX standardization report (2026-12-10)

Branch `dev_event_theme_design`. Scope: `Source/Frontend/job-portal`. Reference app for shared code: `parish` (rule F-15); module patterns from Diocese, Parish and Seminary. Nothing was committed, pushed or deployed.

## A. Summary

| Item | Value |
|---|---|
| Status | Code changes done; `npm run check` passes; **not browser-verified** (see section H) |
| State found | The working tree was clean. `src/app` was **not** in sync with `parish`: 53 shared files differed or were missing. The earlier report of a completed 53-file sync was not reflected in the repository, so it was redone. |
| Shared files synchronized | 53 files (list: `git status`, all under `src/app`), 9 of them new. After the sync `diff -rq parish/src/app job-portal/src/app` lists only the 4 exempt files (`config/apiRoutes.ts`, `config/app.config.ts`, `components/layout/nav.ts`, `routes/index.tsx`). |
| Page and partial files changed | 33 under `src/modules` |
| Title-band pages reviewed | 31 (plus the sign-in screens, which are not panel pages) |
| Validation | `npm run check` (tsc, ESLint with no warnings, Vite build): pass. The app has no unit tests (frontend standard). |

Reports for the other apps: Diocese, Parish, Seminary (same folder). There is no earlier Job Portal report; this is the first.

## B. Environment blockers (verified 2026-12-10)

| Reported blocker | Current state |
|---|---|
| Disk space on D: | Resolved: 294 GB free. |
| `npm install` / `npm run dev` | `node_modules` exists on D: but one package was truncated by the earlier failed install (`@fortawesome/free-solid-svg-icons` lacked `index.d.ts`, so `tsc` failed). The 77 missing files were restored from the identical version 7.3.1 in `institution/node_modules`; no dependency was changed. The other missing lockfile entries are optional platform binaries. |
| Backend sign-in | **Still open.** The gateway is not running, and the committed Development connection strings point to a LAN SQL Server. No database credential was entered or changed and authentication was not bypassed. A signed-in browser pass needs the owner to start the API with a reachable database (User Secrets). |

## C. What was applied

| # | Standard | Result |
|---|---|---|
| 1 | Shared components equal to `parish` (header, sidebar, title band, tables, row actions in the theme colour with Delete last, modals, ConfirmDialog No / Yes, alerts, tooltips, file drop zone, US date pickers and typing mask, radio, checkbox, switch, buttons) | Applied by the sync. Every `FormTextField type="date" / "time" / "datetime-local"` in the app already maps to the shared DatePicker / TimePicker, so all date fields now use the US `MM/dd/yyyy` picker; values still serialize as `yyyy-MM-dd`. |
| 2 | Dashboard KPI cards: compact soft-tone `KpiCard`, outline View All | `DashboardTile` takes a `tone` (`success`, `info`, `warning`, `primary`) and draws View All as the outline link; 12 tiles in the Poster and Seeker dashboards were given a tone. Values, hints and links are unchanged. |
| 3 | One page panel per page, secondary cards and tables inside | Reports, Applicants, My Invitations, Applicant Details, Job Details, Application Details, Talent Profile, My Profile. Embedded tables use `level="secondary"`; cards inside a panel are secondary, those inside them tertiary. |
| 4 | Confirmation dialogs: sentence case, "Are you sure to ...", No / Yes | 17 dialogs reworded (delete job, close job, delete form template, delete logo, delete cover photo / job description, replace questions, withdraw invitation, withdraw application, accept interview, unblock employer, delete job alert, delete résumé). Each keeps its own meaning (close is not delete, withdraw is not delete). |
| 5 | Save first, Cancel last | Already true in every form footer (26 files checked); no change needed. |
| 6 | Table action icons theme-coloured, View, Edit, Delete order, one-line cells | Via the shared `RowActions`, `DataTable` (sync). |

## D. Page-level coverage

Status classes: PA = Previously Approved - Retained; UC = Updated - Code Verified Only; RN = Reviewed - No Changes Required; NA = Not Applicable; PE = Pending. "Browser Validation" is Pending for every row (section H).

| S.No. | Application | Module | User Role | Page / Component | Reference Application / Pattern | Existing Issue | Changes Implemented | Code Validation | Browser Validation | Status | Remarks |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Job Portal | dashboard | Poster | Dashboard (`PosterDashboardView`, `DashboardTile`) | Parish KPI cards | Neutral cards, text View All | Soft tones, outline View All | check pass | Pending | UC | |
| 2 | Job Portal | dashboard | Seeker | Dashboard (`SeekerDashboardView`) | Parish KPI cards | Same | Same | check pass | Pending | UC | |
| 3 | Job Portal | hiring/jobs | Poster | Job list | Diocese list | Close / delete wording | Dialog wording | check pass | Pending | UC | Row click kept (opens details) |
| 4 | Job Portal | hiring/jobs | Poster | Job details | Parish single panel | Loose cards | One panel, secondary cards, dialog wording | check pass | Pending | UC | Read views take `level="secondary"` |
| 5 | Job Portal | hiring/jobs | Poster | Job add / edit (steps, files, template modals) | Parish forms | Wording | Dialog wording | check pass | Pending | UC | Date fields use the shared picker |
| 6 | Job Portal | hiring/applicants | Poster | Applicants | Parish single panel | Loose job card, tabs, table | One panel; job card secondary; table secondary | check pass | Pending | UC | |
| 7 | Job Portal | hiring/applicants | Poster | Applicant details (+ profile snapshot, messages, interviews, notes) | Parish single panel | Loose cards | One panel, demoted cards | check pass | Pending | UC | |
| 8 | Job Portal | hiring/reports | Poster | Reports (job, applicant, interview tabs) | Parish tabs in a panel | Loose tabs and tables | One panel, secondary tables | check pass | Pending | UC | Filters and export untouched |
| 9 | Job Portal | hiring/talent | Poster | Talent search | Parish list | None found | None | check pass | Pending | RN | |
| 10 | Job Portal | hiring/talent | Poster | Talent profile | Parish single panel | Loose cards | One panel | check pass | Pending | UC | |
| 11 | Job Portal | hiring/talent | Poster | Sent invitations | Parish list | Withdraw wording | Dialog wording | check pass | Pending | UC | |
| 12 | Job Portal | hiring/form-templates | Poster | Template list / form | Parish | Delete wording | Dialog wording | check pass | Pending | UC | |
| 13 | Job Portal | hiring/employer-profile | Poster | Employer profile | Parish form | Logo delete wording | Dialog wording | check pass | Pending | UC | |
| 14 | Job Portal | seeker/applications | Seeker | Application list | Parish list | None found | None | check pass | Pending | RN | |
| 15 | Job Portal | seeker/applications | Seeker | Application details | Parish single panel | Loose cards, wording | One panel; wording | check pass | Pending | UC | |
| 16 | Job Portal | seeker/applications | Seeker | Apply | Parish form | Summary card above a form | Not changed (see section G) | check pass | Pending | RN | Decision recorded |
| 17 | Job Portal | seeker/invitations | Seeker | My Invitations (+ blocked employers) | Parish tabs in a panel | Loose tabs and tables | One panel; unblock wording | check pass | Pending | UC | |
| 18 | Job Portal | seeker/job-search | Seeker | Job alerts (list, form, jobs) | Parish | Delete wording | Dialog wording | check pass | Pending | UC | |
| 19 | Job Portal | seeker/job-search | Public / Seeker | Find jobs, jobs for you, job page, employer page, saved, recently viewed | Not an administration page | Listing cards | None, by design | check pass | Pending | NA | Public listing cards are not KPI or panel pages |
| 20 | Job Portal | seeker/profile | Seeker | My Profile | Parish single panel | Loose section cards | One panel, secondary sections, secondary edit form | check pass | Pending | UC | |
| 21 | Job Portal | seeker/resumes | Seeker | Résumé list | Parish | Delete wording | Dialog wording | check pass | Pending | UC | |
| 22 | Job Portal | seeker/preferences | Seeker | Preferences | Parish form | None found | None | check pass | Pending | RN | |
| 23 | Job Portal | notices | Both | Notice list | Parish list | None found | None | check pass | Pending | RN | |
| 24 | Job Portal | sign-in | Public | Sign in, choose account, forgot / reset password | Login redesign | Not panel pages | None | check pass | Pending | NA | |
| 25 | Job Portal | placeholder | Both | Coming soon | Parish | None | None | check pass | Pending | RN | |

## E. Validation

| Check | Result |
|---|---|
| Baseline before changes | `tsc` failed on the truncated FontAwesome package (environment); after repair, check passed |
| After changes | `npm run check` passes (tsc, ESLint 0 warnings, Vite build) |
| F-15 identity with `parish` | Verified with `diff -rq` (only the 4 exempt files differ) |
| Unit and regression tests | None exist in the frontend |
| Browser (light, dark, mobile, tablet) | **Not performed** |
| Date and time round-trip, deadlines, interview scheduling | **Not exercised in a browser.** No code that builds, parses or compares dates in the modules was edited. |
| Cross-app | The sync only copies `parish` files into this app; no reference app was edited. Institution was checked on its own. |

## F. Files

Shared: the 53 files under `src/app` shown by `git status` (components, utilities, hooks, API helper). Modules: the 33 files under `src/modules` listed by `git status` (dashboard tiles, hiring and seeker pages above).

## G. Decisions and open items

- The shared `KpiCard` offers a `secondary` tone whose colour tokens (`secondary-50/500/700`) do not exist in any app's theme. It is the same in `parish`; no page here uses it, and it was not changed because the file is shared.
- `ApplyPage` keeps its summary card above the form: the form draws its own panel, and merging them would change the structure of a submission flow.
- Public and seeker job-listing pages were left as listing cards on purpose.
- Remaining: signed-in browser review of both themes and the mobile widths, then screenshots.

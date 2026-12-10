# Institution UI/UX standardization report (2026-12-10)

Branch `dev_event_theme_design`. Scope: `Source/Frontend/institution`. Reference app for shared code: `parish` (rule F-15). Nothing was committed, pushed or deployed.

## A. Summary

| Item | Value |
|---|---|
| Status | Code changes done; `npm run check` passes; **not browser-verified** (no backend or sign-in available) |
| State found | The working tree was clean, but `src/app` was **behind** `parish`: 60 files differed or were missing, so the "approved" standardization was not fully in the shared code. |
| Shared files synchronized | 60 files (10 new). `diff -rq parish/src/app institution/src/app` now lists only the 4 exempt files (`config/apiRoutes.ts`, `config/app.config.ts`, `components/layout/nav.ts`, `routes/index.tsx`). |
| Page and partial files changed | 15 under `src/modules` |
| Pages reviewed | 13 title-band pages plus the authentication screens |
| Validation | `npm run check` passes before (baseline) and after |

There is no earlier Institution report; this is the first. Approved page designs were not replaced: only the gaps below were closed.

## B. What was applied

| # | Standard | Result |
|---|---|---|
| 1 | Shared components equal to `parish` | Applied by the sync (header, sidebar, title band, tables, row actions, modals, ConfirmDialog, alerts, tooltips, drop zone, US date pickers, radio, checkbox, switch). All `type="date"` fields use the shared DatePicker (`MM/dd/yyyy`, value kept as `yyyy-MM-dd`). |
| 2 | KPI cards | The Dashboard counts and the Compliance Renewals summary moved from `StatCard` to the compact soft-tone `KpiCard` with an outline View All (dashboard). Figures, hints, permissions and destinations are unchanged. |
| 3 | One page panel | Staff Details (tabs and their tables and cards inside one panel), Staff Import (single panel), Institution Profile and My Profile (the read-only details are now a section inside the form panel instead of a loose card). |
| 4 | Confirmation dialogs | Documents, Job Roles, Staff (delete, sign-in, admin), Recognition, Safe Environment and Staff Credentials rewritten in sentence case, "Are you sure to ...", with `recordName` for the record title; person names and the job role were removed from the Staff dialogs (the staff name is shown as the record line). |
| 5 | Save first, Cancel last | Already true in all 15 form footers; no change. |

## C. Page-level coverage

Status classes: PA = Previously Approved - Retained; UC = Updated - Code Verified Only; RN = Reviewed - No Changes Required. Browser validation is Pending for every row.

| S.No. | Application | Module | User Role | Page / Component | Reference Application / Pattern | Existing Issue | Changes Implemented | Code Validation | Browser Validation | Status | Remarks |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Institution | dashboard | Admin / Staff | Dashboard | Parish KPI cards | Neutral stat cards | Soft-tone KPI cards, outline View All | check pass | Pending | UC | |
| 2 | Institution | institution/compliance-renewals | Admin | Compliance Renewals | Parish At a Glance | Neutral stat cards | Soft-tone KPI cards | check pass | Pending | UC | |
| 3 | Institution | institution/staff | Admin | Staff list | Parish list | Names in dialogs | Dialog wording, `recordName` | check pass | Pending | UC | |
| 4 | Institution | institution/staff | Admin | Staff details (8 tabs) | Parish tabs in a panel | Loose tabs, cards, tables | One panel; secondary tables and cards | check pass | Pending | UC | |
| 5 | Institution | institution/staff | Admin | Staff add / edit | Parish form | None found | None | check pass | Pending | RN | |
| 6 | Institution | institution/staff | Admin | Staff import | Parish single panel | Loose card | Panel | check pass | Pending | UC | |
| 7 | Institution | institution/documents | Admin | Document list / form | Parish | Title Case dialog | Dialog wording | check pass | Pending | UC | |
| 8 | Institution | institution/job-roles | Admin | Job role list | Parish | Title Case dialog | Dialog wording | check pass | Pending | UC | |
| 9 | Institution | institution/institution-profile | Admin | Institution profile | Parish form | Loose owner card | Owner details are a form section | check pass | Pending | UC | Read-only facts |
| 10 | Institution | profile | All | My Profile | Parish form | Loose card | Institution details inside the form | check pass | Pending | UC | |
| 11 | Institution | profile | All | Change password | Parish form | None found | None | check pass | Pending | RN | |
| 12 | Institution | authentication | Public | Sign in, forgot / set password | Login redesign | Not panel pages | None | check pass | Pending | PA | |
| 13 | Institution | placeholder | All | Coming soon | Parish | None | None | check pass | Pending | RN | |

## D. Validation and open items

- Baseline and final `npm run check`: pass. The app has no unit tests.
- F-15 identity with `parish`: verified.
- Not done: browser pass (both themes, mobile and tablet), screenshots, date round-trips. The Institution API and sign-in were not available.
- The shared `KpiCard` has a `secondary` tone with no matching theme tokens in any app; unused here, not changed (shared file).
- Files: the 60 shared files under `src/app` and the 15 module files listed by `git status`.

# Phase 5 - Donor Feedback and Donor Surveys - tests

## Scope and environment

- **Database:** `optionccom_ed` on the development server, through the Donor API user-secrets `ConnectionStrings:ConnString` (the password only in `SQLCMDPASSWORD` for the run, never printed or stored).
- **APIs** (started by the helper agent from the artifacts build in its scratchpad, then stopped by their PIDs): `http://localhost:5196` (Development), plus `5197` (`PaymentGateway__Stub__Outcome=Rejected`) and `5198` (`PaymentGateway__Stub__Ready=false`) for the phase 3 regression. The gateway was not started.
- **Close-out (coordinator, 2026-11-19):** `https://localhost:5086` behind the gateway `http://localhost:5080`, from a fresh `--no-incremental` build (0 / 0); the `donor` app on `http://localhost:5186` (Vite). All three stopped afterwards.
- **Frontend:** the `donor` app: `npm run check`, then the headless-Chrome pass at close-out.
- **Mail:** off. Survey sharing logs "would send" (count and user id only).
- **Date:** 2026-11-18 (build and direct runs), 2026-11-19 (close-out).

## Automated tests

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental --artifacts-path <scratch>\build` | 0 warnings, 0 errors |
| `dotnet test`: Donor API tests | 988 passed (826 before phase 5) |
| `dotnet test`: Donor Application tests | 553 passed (498 before phase 5) |
| `dotnet test CatholicConnect.slnx`: every other project | all passed |
| `npm run check` in `donor` (from PowerShell) | exit 0: tsc, eslint 0 warnings, vite build OK (vite still notes that the existing `esm-*.js` chunk is above 700 kB) |
| F review greps of the frontend standards over `modules/feedback`, `modules/surveys`, `modules/giving` | nothing printed |

## Database

| Id | Required | Case | Actual | Status |
|---|---|---|---|---|
| DB-1 | Yes | Scripts `028` to `032` applied twice with `sqlcmd -C -I -b`, exit 0 | each run twice, exit 0; `031` re-applied twice the same day after ActionId 3 got its survey result set, before any other use (`LOG.md`) | Pass |
| DB-2 | Yes | Unique indexes on legacy tables only after a duplicate check | `UX_SurveySetting_OrgId` (1 row, no organisation twice), `UX_DonorSurveySharedDetails_SurveyId_DonorId` and `UX_GroupSurveySharedDetails_SurveyId_GroupId` (0 rows) | Pass |
| DB-3 | Yes | One-time conversion of the legacy Donor choice options and answers is exact and re-runnable | 57 options of 16 questions; 12 of 12 choice answers matched an option by position; the second run changed nothing (57 / 12) | Pass |
| DB-4 | Yes | Legacy rows and EMS rows unchanged by the tests | `e2e-phase5.ps1` compares a checksum of `Donor.Feedback`, the six `Survey` tables and the two option tables before and after; cleanup leaves 0 rows | Pass |
| DB-5 | Yes | List plans on real rows (`SET STATISTICS IO`) | in `LOG.md` (feedback, survey list, editor, answered surveys, Default Survey tab, report summary / respondents / export, share pickers): all reads small, no scan of a large table | Pass |
| DB-6 | No | List plans on 100,000 rows (rule 0.28) | Waived by the owner | N/A (Waived by the owner) |

## End to end (`Source/Tests/E2E/Donor/phase-5-feedback-and-donor-surveys/e2e-phase5.ps1`, direct on `http://localhost:5196`)

| Id | Case | Status |
|---|---|---|
| E5-00 | Setup: organisations A and B, Admins, donors, a SuperAdmin, a group, events (Active, Completed, Planning, plain, deleted, of B) | Pass |
| E5-01 | Feedback refusals (anonymous 401; wrong role 403) | Pass |
| E5-02 | Organisations 0/0 included; events picker (fund-raising, not deleted); another organisation 404; the Admin gets his own | Pass |
| E5-03 | Save with and without an event (NULL, trimmed, posted today with a time) | Pass |
| E5-04 | Save refusals: other organisation, other / plain / deleted event, type, length, empty | Pass |
| E5-05 | My feedback: newest first, names, paging, organisation filter | Pass |
| E5-06 | Admin donor picker, summary with the dates applied to the counts, list and filters, end before start refused, Admin B sees none | Pass |
| E5-07 | Reply once (409 on a second), Admin B 404, 501 characters 400, donor sees the reply, 1/2 header | Pass |
| E5-10 | Survey refusals (anonymous, wrong roles) | Pass |
| E5-11 | Event picker (Active, Completed only) and create | Pass |
| E5-12 | Create refusals: event has a survey, title used, Planning, other organisation, no event, one option, default exists | Pass |
| E5-13 | Editor reads by role (Admin own survey, SuperAdmin default survey only) | Pass |
| E5-14 | Update without answers: in place, removed question deleted, new question; foreign question id 404; Admin B 404 | Pass |
| E5-15 | Survey Details list with counts and Delete offered; Admin B sees none | Pass |
| E5-16 | Image upload (server name), renamed file refused, reads by role (Admin, donor of the event; not B, not anonymous) | Pass |
| E5-17 | Survey Settings: no row = both enabled, nothing written by a read; exactly one; upsert | Pass |
| E5-18 | Survey of an event by the event switch and the organisation setting; donor of B and deleted event 404 | Pass |
| E5-19 | Answer refusals: two options on a Single Choice, foreign option, text on a choice, survey not offered, none, too long | Pass |
| E5-20 | Answer once (409 on a second), rows by option id, '' in the legacy column, no longer offered | Pass |
| E5-21 | Donor Survey page and read-only answers; another donor 404 | Pass |
| E5-22 | Versioning of answered questions (new question, old soft-deleted, removed answered question soft-deleted), Delete refused 409 | Pass |
| E5-23 | Default survey path and the Admin's Default Survey tab | Pass |
| E5-24 | Soft delete of an unanswered survey; Admin B 404; event back in the picker | Pass |
| E5-30 | Report and share refusals; empty token 400 with the generic text | Pass |
| E5-31 | Report picker by role | Pass |
| E5-32 | Summary: counts and percentages by option id, removed questions marked, filters; Admin B and SuperAdmin 404 for an event survey | Pass |
| E5-33 | Respondents and the option filter; option without question 400; Admin B 404 | Pass |
| E5-34 | Default survey report: Admin limited to his events; SuperAdmin all events | Pass |
| E5-35 | Excel export (a real .xlsx); Admin B 404; SuperAdmin default survey | Pass |
| E5-36 | Send Survey pickers (Donor members of the organisation, its groups) | Pass |
| E5-37 | Send Survey: refusals, one link per new recipient (group expanded), already shared, pickers updated | Pass |
| E5-38 | Survey link: anonymous resolve (two names only, generic 404), open by the recipient only, marked read | Pass |
| E5-39 | Answering a shared survey for its event; a donor it was not shared with 404 | Pass |
| E5-99 | Cleanup 0 rows (and the uploaded image files); legacy checksum unchanged | Pass |

Result: 34 / 34 Pass (first runs failed on faults of the script, fixed and re-run, `LOG.md`).

| Id | Required | Case | Status |
|---|---|---|---|
| E5-GW | Yes | `e2e-phase5.ps1` through the gateway (`http://localhost:5080/donor`) | Pass: 34 / 34, cleanup 0 rows, legacy checksum unchanged (2026-11-19) |

## Regressions through the gateway (close-out, 2026-11-19, `http://localhost:5080/donor`)

| Script | Result | Status |
|---|---|---|
| `e2e-phase4.ps1` | 28 / 28 | Pass |
| `e2e-phase3.ps1` | 33 / 37: the 4 Not Run cases need the Rejected and Not-Ready stub instances (they pass directly, below), as at the phase 4 close | Pass (4 Not Run, covered directly) |
| `e2e-phase2.ps1` | 77 / 77 | Pass |
| `e2e-phase1.ps1` | 90 / 91: D1-O18 again (`Operand type clash: Donor.OrganizationAccessRightList is incompatible with Donor.OrganizationAccessList` in the API log). The live `Donor.usp_Organization_Manage` takes a new type with an `IsEMSAccess` column and writes Event access (`dbo.UserDetails`, `dbo.Ref_EventManagerDetails`); neither is in any script of this repository | Fail at close (outside change, not caused by phase 5); settled 2026-11-19 by script `033`: 91 / 91 |
| `e2e-phase0.ps1` | 52 / 52 | Pass |

## Regressions (same build, own instances)

| Script | Result | Status |
|---|---|---|
| `e2e-phase4.ps1` (5196) | 28 / 28 | Pass |
| `e2e-phase3.ps1` (5196, `-RejectedBaseUrl` 5197, `-NotReadyBaseUrl` 5198) | 37 / 37 | Pass |
| `e2e-phase2.ps1` (5196) | 77 / 77 | Pass |
| `e2e-phase1.ps1` (5196) | 90 / 91: D1-O18 (Organization/SaveAccessRights) 500 "Operand type clash: Donor.OrganizationAccessRightList is incompatible with Donor.OrganizationAccessList", twice. `Donor.usp_Organization_Manage` was altered in `optionccom_ed` on 2026-11-18 11:57 outside this repository (no script here creates that type); phase 5 does not touch it | Fail (not caused by phase 5) |
| `e2e-phase0.ps1` (5196) | 52 / 52 | Pass |

## Security

| Id | Case | Status |
|---|---|---|
| S-1 | `[Authorize]` on every new controller; `SurveyShare/Resolve` the only anonymous action, token in the body, one generic 404 (unit + e2e) | Pass |
| S-2 | Every id from the token or checked against it (feedback organisation, survey scope, answers, reports, shares): other organisation 404 (e2e) | Pass |
| S-3 | No state change by GET (verbs checked by the controller tests) | Pass |
| S-4 | Survey image: type, content signature and size checked, server name, folder under `Doc_BasePath`, read through `Survey/GetImage` with a scope check | Pass |
| S-5 | Share token: 32 random bytes, only the SHA-256 hash stored; no token or address logged (recording-logger unit test) | Pass |
| S-6 | No SQL text built from input (the legacy check-exist-survey injection is gone: the title check is in the procedure) | Pass |
| S-7 | Rate limit on the anonymous `SurveyShare/Resolve` | N/A (no rate limiter exists in the Donor service, as phase 4; recorded for phase 8) |

## Browser (headless Chrome, scratch Playwright script, close-out 2026-11-19)

Fixture: the set-up and clean-up of `e2e-phase5.ps1` (fictional organisations and accounts, random passwords), one Active event with its Event Survey switch on, one donor feedback, one Multiple Choice survey answered by the donor. Cleanup left 0 rows; the legacy checksum was unchanged.

| Id | Role | Case | Status |
|---|---|---|---|
| UI-1 | Donor | `/feedback` shows Add Feedback and the Feedback List with the donor's organisation (0/1) | Pass |
| UI-2 | Donor | `/surveys` shows the donor's answered survey card, not the Admin page | Pass |
| UI-3 | Admin | `/feedback` shows the filters and the donor card "E2E Donor 0/1" | Pass |
| UI-4 | Admin | `/surveys` shows Survey Details with the survey | Pass |
| UI-5 | Admin | `/survey-settings` opens | Pass |
| UI-6 | Admin | `/survey-report` shows the summary "Mon - 1 (100.00%)" | Pass |
| UI-7 | SuperAdmin | `/default-survey` and `/default-survey-report` open | Pass |
| UI-8 | SuperAdmin | Survey Answered Details: Back returns to `/default-survey-report` (fixed at close-out; it went to `/surveys`, the donor page for a SuperAdmin) | Pass |
| UI-9 | Anonymous | `/survey/<invalid>` shows the one generic message "This Link Is Not Valid Or Has Expired." | Pass |
| - | All | Page errors or 5xx answers | none |

**Not exercised in the browser** (the e2e cases cover them through the API): Reply, the survey editor with an image, Delete, Send Survey, Export To Excel, the post-donation dialog, a valid survey link.

## Coverage check (skill section 11)

- **Endpoints and procedures:** `Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md` extracted every route literal of the phase pages by search: 24 JWT API routes (4 feedback, 20 survey; 4 dropped as dead), 2 anonymous upload actions, 1 non-existing prototype route. Each has a new endpoint (33) or a Dropped reason there.
- **Pages and routes:** 16 page routes (11 built, Survey Settings built by the owner's Q1 answer, 4 static mock pages Dropped as D-B.12) plus the post-donation dialog and the survey-link landing.
- **Mapping:** `MAPPING.md` D-B.10, D-B.11, D-B.13 to D-B.19: all 9 `Tested`.
- **Fields, grids, messages, permissions, side effects:** recorded per item in the recheck file and `PHASE.md`; the legacy defects fixed are listed in `SUMMARY.md`; mail stays off (logged "would send").
- **Quality:** build 0 / 0, every test passes, `npm run check` 0 warnings, F review greps clean.

## Manual (owner, browser)

| Id | Case | Status |
|---|---|---|
| M-1 | Donor: Add Feedback, the Feedback List per organisation | Not Run |
| M-2 | Admin: Feedback filters, Reply | Not Run |
| M-3 | Admin: Survey Details (both tabs), Create / Edit Survey with an image, Delete, Send Survey | Not Run |
| M-4 | SuperAdmin: Default Survey editor, Default Survey Report | Not Run |
| M-5 | Admin: Survey Settings, Survey Report (filters, option filter, Export To Excel, Print), Survey Answered Details | Not Run |
| M-6 | Donor: the post-donation Survey dialog on Make Donation, the Survey page and its read-only view, the `/survey/{token}` landing | Not Run |

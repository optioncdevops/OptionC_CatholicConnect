# Diocese migration - phases

Source: legacy Diocese Portal (`D:\Project\OptionC_CHMS`: `Frontend/optionc-diocese` + `Backend/OptionC_CHMS/CHMS.API/Areas/Diocese` and the shared controllers it calls). (`CLAUDE.md` and the skill name the folder `D:\Project\CHMS_SRC`; on this machine it is `D:\Project\OptionC_CHMS`.)
Target: service `Diocese` (`Source/Backend/src/Services/Diocese`, port 5083, gateway `/diocese`), app `diocese` (`Source/Frontend/diocese`, port 5183), schema `Diocese` and shared `dbo` objects in `Source/Database/2.Script`, database `optionccom_parish`.
Rules: `.claude/skills/legacy-migration/SKILL.md` (read first). Analysis, decisions D1 to D11 and the item checklist: `Doc/Migration/DiocesePortal/` (`README.md`, `MAPPING.md`, `Inventory/A to D`).

## Status board

Created: 2026-11-13 (the Diocese migration started on 2026-11-09 and was tracked in `Doc/Migration/DiocesePortal/README.md` section 5 until now). The state words are the ones of the skill (section 3.1). "Closed" means every gate of skill section 6 holds; no Diocese phase is Closed yet.

| Phase | Name | Items (MAPPING) | State | Started | Closed | Folder |
|---|---|---|---|---|---|---|
| 0 | Foundation: sign-in with JWT, session, role switch, menu features and rights, server-side permission check | 0.1 to 0.4, 0.6, 0.9 (0.5 and 0.7 Blocked) | **Testing**: scripts 001 to 011 and 014, 5 endpoints, 42 end-to-end checks passed by hand on 2026-11-09; no scripted e2e, no `TEST.md` / `SUMMARY.md` yet; the owner's click-through is open | 2026-11-09 | - | [phase-0-foundation](phase-0-foundation) |
| 1 | Church profile 1: Diocese details, Vicariates | 2.1, 2.4, 2.5 | **Testing**: scripts 010, 011, 015, 9 endpoints, tested by hand on 2026-11-09; the pages are on the old frontend layout (see phase 2 item 2.0); the owner's click-through is open | 2026-11-09 | - | [phase-1-church-profile](phase-1-church-profile) |
| 2 | Church profile completion: Parishes, Mission Parishes (built), General Settings, Import Vicariate, Import Parish, standards alignment of phases 0 to 2 | 2.0, 2.2, 2.3, 2.6 to 2.14 | **In Progress**: parishes and mission parishes built, API-tested (30 checks, 2026-11-09) and rows `Migrated`; **2.0 alignment Migrated 2026-11-13** (frontend F-1 rework, `npm run check` and the backend build pass; pages not run against the live API); **General Settings (2.2, 2.3) Tested 2026-11-13** (script 077 applied twice to the shared development database `optionccom_parish` and to a local copy, 9 endpoints, API 216 + Application 201 tests, `e2e-phase2-settings.ps1` 32 / 32 against the real API on both, `/settings` page built and `npm run check` passes; not run through the gateway, not clicked through); **Import Vicariate (2.7) Tested 2026-11-13** (script 078 applied twice to the shared development database and to a local copy, 3 endpoints, API 252 + Application 260 tests in all, `e2e-phase2-vicariate-import.ps1` 21 / 21 on both, `/import-vicariate` built and `npm run check` passes; not run through the gateway, not clicked through); **Import Parish (2.11) Tested 2026-11-13** (decision D12: the legacy 14 columns plus four administrator login columns; script 079 applied twice to the shared development database and to a local copy, 3 endpoints, API 288 + Application 349 tests in all, `e2e-phase2-parish-import.ps1` 27 / 27 on both, `/import-parish` built and `npm run check` passes; not run through the gateway, not clicked through) | 2026-11-09 | - | [phase-2-church-profile-completion](phase-2-church-profile-completion) |
| 3 | Clergy, religious, institutes, pastor transfer | 4.8, 3.1, 3.2, 3.6 (Tested 2026-11-14), 3.10; 3.3 to 3.5 are on origin/rea_diocese | In Progress | 2026-11-13 | - | [phase-3-clergy-religious-institutes](phase-3-clergy-religious-institutes) |
| 4 | Staff (list, form, import) | 3.7, 3.8, 3.9 (Tested 2026-11-14) | Testing | 2026-11-14 | - | [phase-4-staff](phase-4-staff) |
| 5 | Ministry bodies: Council, Commissions, Communities, Associations (+ process) | 4.1 to 4.5 (database and API Tested 2026-11-14; the four pages and the process tab Migrated 2026-11-14 in one module `ministries`, `npm run check` passes; not run through the gateway, not clicked through) | Testing | 2026-11-14 | - | [phase-5-ministry-bodies](phase-5-ministry-bodies) |
| 6 | Ministry activity: Activities, Minutes of Meeting, Programs, Groups | 4.6, 4.7, 4.9, 4.10 (4.11 Blocked) | **Testing**: database and API Tested 2026-11-14; frontend Migrated 2026-11-16 (Activities and Minutes Of Meeting tabs, Programs in `modules/ministries`, Groups in `modules/ministry-groups`; `npm run check` passes; not run against the live API, not through the gateway, not clicked through) | 2026-11-14 | - | [phase-6-ministry-activity](phase-6-ministry-activity) |
| 7 | Administration: User Rights, Data Acquisition, My Profile, forgot / reset password (User Role and Support Data pages dropped, D17) | 5.1, 5.5, 5.7, 0.8 (5.2 and 5.6 Dropped) | **Testing**: scripts 094 to 099, 16 endpoints, about 338 new tests, `e2e-phase7.ps1` 83 / 83 on the shared development database; four modules in the diocese app, `npm run check` passes; not run through the gateway, not clicked through | 2026-11-16 | - | [phase-7-administration](phase-7-administration) |
| 8 | Communication: Announcements, Bishop's Message | 5.3, 5.4 | **Testing**: script 100, 8 endpoints, 117 new tests, `e2e-phase8.ps1` 51 / 51 on the shared development database; two modules in the diocese app, `npm run check` passes; not run through the gateway, not clicked through | 2026-11-16 | - | [phase-8-communication](phase-8-communication) |
| 9 | Dashboard and general reports (directory, institutes, pastor transfer, custom reports, print and export) | 1.1, 1.4, 6.2 to 6.6 | **Testing**: scripts 101 to 108, 17 endpoints, 202 new tests, `e2e-phase9.ps1` 64 / 64 on the shared development database; two modules in the diocese app, `npm run check` passes; not run through the gateway, not clicked through; scripts 101 and 103 need `dbo.ReligiousPerson` from `origin/rea_diocese` | 2026-11-16 | - | [phase-9-dashboard-and-reports](phase-9-dashboard-and-reports) |
| 10 | Sacramental reports | 6.1 | **Blocked** (needs Parish phase 5, Not Started) | - | - | [phase-10-sacramental-reports](phase-10-sacramental-reports) |
| 11 | OptionC Diocese API: analysis and HTTP sync (second source, `Doc/Migration/OptionCDioceseApi/`) | A1 to A4 of the phase file | **Analysing**: inventory of the 155 legacy endpoints written 2026-11-18; gap analysis and HTTP sync design wait for the owner (Q1 to Q6) | 2026-11-18 | - | [phase-11-optionc-diocese-api](phase-11-optionc-diocese-api) |
| later | Integrations of D4: EDV / SSO sync and SSO login, Google Calendar, daily gospel, saint of the day | 0.5, 0.7, 1.2, 1.3, 4.11 | Deferred (no folder until the owner asks) | - | - | - |

### Coverage of `MAPPING.md` (every row has a phase)

0.1 to 0.4, 0.6, 0.9 -> 0; 0.5, 0.7 -> later; 0.8 -> 7; 1.1, 1.4 -> 9; 1.2, 1.3 -> later; 2.1, 2.4, 2.5 -> 1; 2.2, 2.3, 2.6 to 2.13 -> 2; 3.1 to 3.6 -> 3; 3.7 to 3.9 -> 4; 4.1 to 4.5 -> 5; 4.6, 4.7, 4.9, 4.10 -> 6; 4.8 -> 3; 4.11 -> later; 5.1, 5.2, 5.5 to 5.7 -> 7; 5.3, 5.4 -> 8; 6.1 -> 10; 6.2 to 6.6 -> 9. New rows: 2.14 and 3.10 (dead legacy calls, Dropped). Menu features 1 to 44 of `Diocese.ModuleFeature` map to these phases through the "Feature" column of each `PHASE.md`.

## Changes against the old plan (`Doc/Migration/DiocesePortal/README.md` section 5, 2026-11-09)

| Old phase | New phase(s) | Why |
|---|---|---|
| 0, 1, 2 | 0, 1, 2 (+ item 2.0) | same scope; item 2.0 added because the Diocese app predates the frontend standards of 2026-11-10 (see below) |
| 3 Members | 3 Clergy, religious, institutes, pastor transfer; 4 Staff | one phase of nine items was too large to test and close at once; religious men and women need the Institutes list (their `DioInstituteId`), so Institutes (4.8) moved from Ministries into phase 3 |
| 4 Ministries | 5 Ministry bodies; 6 Ministry activity | activities and minutes are tabs of the bodies, so they follow them; members of the bodies are the accounts of phases 3 and 4 |
| 5 Administration | 7 Administration; 8 Communication | Announcements and the Bishop's Message are independent of rights and profile; the Parish portal will consume them (Q5) |
| 6 Dashboard and reports | 9 Dashboard and general reports; 10 Sacramental reports | the sacramental reports are Blocked by the Parish registers; the rest can close without them |

The `Phase n` mentions in the notes column of `MAPPING.md` were renumbered to this table on 2026-11-13.

## Cross-check of the analysis (2026-11-13)

Done before writing the phases, so the plan does not rest on an unchecked analysis:

| Check | Result |
|---|---|
| Every API literal of the legacy frontend (`axiosInstance` calls and thunk strings, `Controller/Action` pattern over `optionc-diocese/src`) against `MAPPING.md` and `Inventory/` | 169 distinct strings; 158 real endpoints per the README. 11 strings were not in the documents: 4 are thunk names that label calls already covered (`GetMinistriesGroupsByUserId`, `GetMinistriesGroupDetails` and the two `...byDioceseId` report thunks), 6 belong to dead redux files no page or component uses (`Institution/GetInstitutionAsync`, `GetInstitutionByIdAsync`, `SaveInstitutionAsync`, `DeleteInstitutionAsync`, `NonOrdainedMember/GetReligiousBrothersAsync`, `Common/GetCommunitiesById`), and `Parish/GetDioceseDetailsbyId` is an unused thunk. They are recorded as Dropped (rows 2.14 and 3.10). **No live endpoint is missing from the analysis.** |
| Legacy routes (`AppRouting.jsx`, `PrivateRoutes.jsx`, 95 path strings) against the documents | 23 route strings differ from the documents only by naming (case, `:id` forms) or are sub-routes of documented pages (custom report details, add / edit announcement, add communities, add group association, mom and activity routes, the six sacramental report routes, `view-program-details`); each is listed in the `PHASE.md` of the phase that owns it. No page without an owner |
| Legacy Diocese-area controllers | 13 controllers, 91 attributed actions in `Areas/Diocese`; the other controllers the portal calls (`Announcement`, `UserRole`, `CustomReports`, `Profile`, `Common`, `UserAuthentication`, `UserRights`, `SupportData`, `RDLCReport`, `UserProfile`, `ParishMinistries`, `Activities`, `MinutesOfMeeting`, `GroupsAndAssociation`) are covered by the rows of `MAPPING.md` |
| The built code against the notes | `dotnet test` of `CatholicConnect.Diocese.API.Tests` = 133 passed, `CatholicConnect.Diocese.Application.Tests` = 147 passed, 0 failed (run 2026-11-13; the note said 125 + 132). 26 endpoints in 5 controllers; `QueryText.cs` empty; no `inheritdoc`, no `#pragma` / `SuppressMessage` / `NoWarn` under `Services/Diocese` |
| The Diocese app against the frontend standards | 3 mock files, `useMockApi` branches in the 4 Diocese services (the shared auth service keeps its own, as F-9 allows), 3 feature test files in `modules/`, services and types in `src/app` instead of in the modules: does not meet F-1, F-7, F-9. Item 2.0 |
| The documents against the code | `MAPPING.md` rows 0.1 and 2.1 named procedures that do not exist (`usp_Authentication_Manage`, `usp_Diocese_Manage`); corrected |

Not done in this cross-check (to say it plainly): the legacy procedures were not re-read from the database (the analysis of 2026-11-09 is trusted for them); `dotnet build` of the whole solution and `npm run check` were not run; no API was started; nothing in the legacy source was changed.

## Open questions for the owner (defaults proposed; the work stops at the phase that needs the answer)

| # | Question | Needed by | Proposed default |
|---|---|---|---|
| Q1 | Accept the split into phases 0 to 10 above (instead of the old 0 to 6)? | now | **Decided 2026-11-13: yes** (owner delegated the choice to the recommendation) |
| Q2 | Item 2.0 (alignment of the Diocese app to the current frontend standards) first, before General Settings and the imports? | phase 2 | **Decided 2026-11-13: yes**, new modules are not built on the old layout (owner delegated the choice to the recommendation) |
| Q3 | `Parish.StudyLevel` and `Parish.Program` (script 058) are needed by the pastor education tab: move them to `dbo` (rule 0.25) or copy? | phase 3 | **Decided 2026-11-13: move to `dbo`**; a script moves both lists and the Parish procedures, service code and tests follow in the same change (owner delegated the choice to the recommendation) |
| Q4 | `PriestHistory` in `dbo` (the Parish "Our Pastors" page reads it) instead of `Diocese` (D2)? | phase 3 | **Decided 2026-11-13: `dbo.PriestHistory`**; D2 of the README gets this exception, and Parish open item 10 closes when it exists (owner delegated the choice to the recommendation) |
| Q5 | Announcements and the Bishop's Message in `dbo` because the Parish portal will show them? | phase 8 | `dbo` |
| Q6 | Forgot / reset password: build now with mail off (as ParishAcutis phase 9) or keep Blocked? | phase 7 | build with mail off |
| Q7 | Confirm D5 (`int IDENTITY` keys) and D6 (audit columns, soft delete) | phase 2 | as taken |
| Q8 | Promote Religious Man to Pastor: keep, one transaction, history row | phase 3 | keep |
| Q9 | PDF output (directory, institutes, minutes of meeting): browser print views first, server PDF only on request? | phase 6 and 9 | print views |
| Q10 | Where do the sacramental registers live (`dbo` or `Parish`)? Decided in Parish phase 5 with Diocese phase 10 in mind | Parish phase 5 | `dbo` or a `dbo` read view |

## Where work stands (2026-11-13) and how to resume

- **Nothing in this folder is built by this plan**; it only records and organises. Phases 0 to 2 are built (see the board). Nothing was committed by this session.
- Latest script in `Source/Database/2.Script`: **093** (`093_Diocese_Ministry_DeleteGuard.sql`, the delete refusal of a ministry with activities or minutes; 092 `092_Diocese_MinistryGroup.sql` Groups; 091 `091_Diocese_Meeting.sql` Minutes of Meeting; 090 `090_Diocese_Activity.sql` Programs and Activities; 089 is `089_Diocese_Ministry.sql`, Council, Commissions, Communities, Associations and the association process; 088 is a guarded copy of dbo.ManagementRole; 087 is `087_Diocese_StaffImport.sql`, Import Staff; 086 is `086_Diocese_Staff.sql`, Staff; 085 is `085_Diocese_PersonFile.sql`, pastor photo and signature names; 084 Pastor Transfer, 083 Pastors, 082 person tables, 081 shared lookups copied from origin/rea_diocese, 080 Institutes; 079 is Import Parish, 078 Import Vicariate, 077 General Settings); next free number **109** (101 to 108 are phase 9: dashboard, reports, custom reports and their plan-check fixes) (100 is phase 8: Announcements and the Bishop's Message) (094 to 099 are phase 7: User Rights, Data Acquisition and its two plan-check fixes, Profile, Password reset) (one flat sequence shared by all services: re-check the folder before taking it).
- **Update 2026-11-16:** phase 6 now has its frontend (see the board). The next unbuilt phase is 7 (Administration); before it, the owner's click-through of phases 5 and 6 and a first run of the new pages against the live API are still open.
- **Update 2026-11-16 (later):** phases 7, 8 and 9 are built and API-tested (see the board); every Diocese phase now has its code, and none is Closed. Phase 10 (Sacramental reports) stays Blocked on Parish phase 5. What is open everywhere is the same: the owner's browser click-through, a run through the gateway, and the merge of items 3.3 to 3.5 from `origin/rea_diocese` (scripts 101 and 103 need its `dbo.ReligiousPerson`).
- Resume: read `.claude/skills/legacy-migration/SKILL.md` section 13, then start with **phase 2 item 2.0** (`phase-2-church-profile-completion/PHASE.md` section 2.1), then General Settings, then the imports. Verify before trusting: `dotnet build CatholicConnect.slnx --no-incremental` (0 / 0), `dotnet test`, and `npm run check` in `Source/Frontend/diocese`.
- The `parish` app is the reference for the pages of Diocese phase 2 and 7 (`general-settings`, `user-rights`, `data-acquisition`, `profile`); ParishAcutis phase 7 is the reference for an Excel import.

## Rules in force

- One phase at a time; a later phase does not start while an earlier phase has a failing gate unless the owner says so and the log records it. Phases 0 and 1 are not `Closed` yet (open: scripted e2e, `TEST.md`, `SUMMARY.md`, the owner's click-through); the owner may allow phase 2 to continue meanwhile (it already did).
- Every new object goes into `optionccom_parish` through a numbered script in `Source/Database/2.Script`, applied twice and checked with `sqlcmd -C -I -b`.
- No secret in any file (the connection string is in the Diocese API user-secrets); no legacy data is copied (D3).
- Backend: `dotnet build CatholicConnect.slnx --no-incremental` 0 errors / 0 warnings, `dotnet test` all pass. Frontend: `npm run check` in `diocese`; a shared file changes in all six apps and stays byte-identical (F-15).
- Architecture notes in both places and `Doc/` in the same change (CLAUDE.md "Working agreements").

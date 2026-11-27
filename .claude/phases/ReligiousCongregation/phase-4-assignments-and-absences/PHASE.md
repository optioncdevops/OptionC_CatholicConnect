# Phase RC4 - Assignments and away / abroad

State: **Closed** 2026-11-20 (the owner click-through T17 is the owner's review) | Depends on: RC1 (houses), RC2 (members, Members tab, Member Details with `MEMBER_TABS`), RC3 (`DETAIL_TABS` with Formation) | Legacy pages: none (new module) | New objects: 4 tables (2 lookups), 2 procedures (one with a second version), new versions of 3 applied procedures, 28 Diocese routes (14 actions x 2 menus), 4 tabs in `diocese`

Design reference: `Doc/Migration/ReligiousCongregation/README.md` decisions RC7, RC8, owner answers Q1 (diocesan institution as free text) and Q2 (absences record only); sections 5.1 (`CongregationRole`, `AbsencePurpose`), 5.3 (`CongregationAssignment`, `CongregationAbsence`), 5.4, 6.2, 7.1.

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC4.1 | (dialogs) | role and purpose options inside `GetTargetOptions`, `GetAbsenceOptions` | `dbo.CongregationRole` (19 rows), `dbo.AbsencePurpose` (8 rows) (302) | Built |
| RC4.2 | Assignments tab of Congregation Details and of Member Details (Kind, Status filters; Add / Edit with kind-driven place; End Assignment; Delete; status chips) | `{Men|Women}CongregationAssignment/GetAssignments`, `GetAssignment`, `GetTargetOptions`, `SaveAssignment`, `UpdateAssignment`, `EndAssignment`, `DeleteAssignment` | `dbo.CongregationAssignment` (302), `dbo.usp_CongregationAssignment_Manage` (303, v2 307) | Built |
| RC4.3 | Away & Abroad tab of Congregation Details and of Member Details (Status filter; Add / Edit; Record Return; Delete; status and Abroad chips) | `{Men|Women}CongregationAbsence/GetAbsences`, `GetAbsence`, `GetAbsenceOptions`, `SaveAbsence`, `UpdateAbsence`, `RecordReturn`, `DeleteAbsence` | `dbo.CongregationAbsence` (302), `dbo.usp_CongregationAbsence_Manage` (303) | Built |
| RC4.4 | Houses tab: Local Superior, Residents; delete refused with current residents | `GetHouses`, `DeleteHouse` (outputs) | `dbo.usp_CongregationHouse_Manage` v2 (304) | Built |
| RC4.5 | Members tab: House, House Role, Away columns, House filter; the unlink ends open assignments | `GetMembers` (`houseId`), `DeleteMember` (side effect) | `dbo.usp_CongregationMember_Manage` v4 (305) | Built |
| RC4.6 | Congregations list and Profile tab: Away Now | `GetCongregations`, `GetCongregation` (outputs) | `dbo.usp_CongregationPresence_Manage` v4 (306) | Built |

## 2. Design

### 2.1 Scripts

| Script | Content |
|---|---|
| `302_dbo_CongregationAssignment.sql` | lookups by `MERGE`; `dbo.CongregationAssignment` (kinds 1 to 6; `CK_CongregationAssignment_Target`: exactly the target columns of the kind; temporary and end-date CHECKs; `UX_CongregationAssignment_CurrentResidence`; `WorkId` without a foreign key until RC5); `dbo.CongregationAbsence` (return dates not before the start; `IX_CongregationAbsence_Open`) |
| `303_dbo_CongregationAssignment_Manage.sql` | the two procedures below |
| `304_dbo_CongregationHouse_Manage_V2.sql` | house v2: delete -4 with current residents; list + `LocalSuperiorName`, `ResidentCount` |
| `305_dbo_CongregationMember_Manage_V4.sql` | member v4: `@HouseId`; list + `HouseId`, `HouseName`, `HouseRoleName`, `IsAway`; sort `house`; the unlink ends the open assignments on the server date (absences untouched) |
| `306_dbo_CongregationPresence_Manage_V4.sql` | presence v4: `AwayNowCount` in the list and the get |
| `307_dbo_CongregationAssignment_Manage_V2.sql` | found by the plan check: the list / get no longer join the place names of every row first (v1 scanned `dbo.CongregationHouse`) |

### 2.2 Procedures (ActionIds in order, no gap)

| Procedure | Actions and codes |
|---|---|
| `dbo.usp_CongregationAssignment_Manage` | 1 insert, 2 update, 3 end, 4 delete, 5 get, 6 list (`@PresenceId` or `@MemberId`; `@AssignmentKind`; `@Status` 1 Current, 2 Ending In 30 Days, 3 Overdue, 4 Ended; search member name / place prefix; sort member, kind, place, role, startDate, expectedEndDate, endDate, status), 7 target options (kind 1 houses of the presence, kind 3 parish institutions and kind 4 parishes of the diocese by prefix (at most 20), the roles of the kind, the countries for kind 6). Codes: 0 not found, -5 place not valid (columns of another kind, a house of another presence, an institution / parish outside the diocese, an unknown country), -6 role not of the kind or Other without a note, -7 dates, -9 kind 2 until RC5, -97 already ended, -98 member already has a current residence. Row status derived: 1 Current, 2 Ending Soon, 3 Overdue, 4 Ended |
| `dbo.usp_CongregationAbsence_Manage` | 1 insert, 2 update, 3 record return, 4 delete, 5 get, 6 list (`@PresenceId` or `@MemberId`; `@Status` 1 Planned, 2 Away Now (Away or Overdue), 3 Overdue, 4 Returned; search member name / city / host institution prefix; sort member, purpose, country, city, startDate, expectedReturnDate, returnDate, status), 7 options (purposes, countries, the diocese's country; added: the design lists 1 to 6). Codes: 0, -5 country, -6 purpose, -7 a return date before the start, -97 already returned, -98 overlap. Row status 1 Planned, 2 Away, 3 Overdue, 4 Returned; `IsAbroad` = country differs from `dbo.Diocese.CountryId` |

Overlap: two live absences of a member overlap when each starts on or before the other's end (the return, else the expected return, else open). "Today" is `CAST(GETDATE() AS date)` of the database server.

### 2.3 Endpoints (Diocese API, `[Authorize]`, features 71 / 72 by the derived controller, RC11)

`{Men|Women}CongregationAssignment` (7) and `{Men|Women}CongregationAbsence` (7). Code in DPCommon (services, repositories, DTOs, results, form validators, enums, limits, messages); base and derived controllers and the three query validators (presence xor member, kinds, statuses) in the Diocese API. Kind 2 is refused by the service (422) before the database and again by the procedure (-9).

### 2.4 Pages (`diocese`, module `congregations`)

- Congregation Details: **Assignments** and **Away & Abroad** appended to `DETAIL_TABS` after Formation; Member Details: the same two in `MEMBER_TABS`. One list component per feature (`AssignmentsTab.tsx`, `AbsencesTab.tsx`) serves both scopes (the Member column only on Congregation Details; the dialogs ask for the member there, searched on the server among the members).
- Dialogs: `AssignmentFormModal` (Kind (Congregation Work hidden until RC5), place by kind, City / Country for typed places, Role of the kind, Role Note for Other, Start Date, Temporary + Expected End Date, Notes), `EndAssignmentModal`, `AbsenceFormModal` (Country defaults to the diocese's), `RecordReturnModal`.
- Members tab: House, House Role, Away columns and the House filter; Houses tab: Local Superior, Residents; list and Profile tab: Away Now.

## 3. Optimisations

- No status is stored: the assignment and absence statuses and "abroad" are derived on read against the server date, so they never go stale.
- One filtered unique index keeps one current residence per member; the open-absence filtered index serves the Away column, the Away Now count and the overlap check.
- The lists read the members of one presence through `IX_CongregationMember_List`, then the assignments / absences per member by index; the place names are joined for the page rows only (script 307).

## 4. Work breakdown

1. [x] Scripts 302 to 307 applied twice to `optionccom_parish`
2. [x] `db-test-302-assignment-absence.sql` (88 / 88), `db-plan-302-assignment-absence.sql` (100,000 members)
3. [x] DPCommon: services, repositories, DTOs, results, validators, enums, limits, messages; house / member / presence outputs; `Params` moves
4. [x] Diocese API: base and derived controllers, query validators, Swagger docs, action names
5. [x] Unit tests; `dotnet build --no-incremental` 0 warnings; `dotnet test` all pass
6. [x] `diocese`: four tabs, dialogs, Members / Houses / list columns; `npm run check`
7. [x] `e2e-rc4.ps1` (and `e2e-rc1.ps1` to `e2e-rc3.ps1` regression)
8. [x] Notes and documents (BUILD-BRIEF section 6)
9. [x] `TEST.md`, self-review; `SUMMARY.md` text in the build report

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to RC4: scripts applied twice and database-tested, list plans checked at 100,000 rows, build with 0 warnings, all tests pass, the end-to-end script passes, `npm run check` passes in `diocese`, notes updated in both places, `TEST.md` without a Required case Fail or Not Run except the owner's browser case, `SUMMARY.md` text written.

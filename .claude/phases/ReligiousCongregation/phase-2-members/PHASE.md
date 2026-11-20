# Phase RC2 - Members

State: **Closed** 2026-11-19 (the owner click-through T19 is the owner's review) | Depends on: RC0 (presence, requests, RC11 controllers), RC1 (details page with `DETAIL_TABS`, RC10 script 152 with `LegacyInstituteId`) | Legacy pages: none (new module); RC10 moves the pastors' `Diocese.Person.InstituteId` into memberships | New objects: 1 table, 1 procedure (3 versions), new versions of 4 applied procedures, 12 Diocese routes (6 actions x 2 menus), 1 tab and 1 page in `diocese`, a Congregation column on 4 lists in 2 apps

Design reference: `Doc/Migration/ReligiousCongregation/README.md` decisions RC5, RC9, RC10; sections 5.3 (`CongregationMember`), 5.4, 6.2, 7.1.

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC2.1 | Members tab of Congregation Details (list, Status filter, Add Member, Delete) | `{Men|Women}CongregationMember/GetMembers`, `GetPersonOptions`, `SaveMember`, `DeleteMember` | `dbo.CongregationMember` (153), `dbo.usp_CongregationMember_Manage` (154, versions 159 and 160) | Built |
| RC2.2 | `/religious-{men|women}-congregation-member` Member Details (id in `location.state`), tab Details (person summary read only, member fields edit); tab list extendable for RC3 / RC4 | `GetMember`, `UpdateMember` | (154) | Built |
| RC2.3 | Congregations list: Members column; presence delete refused with members | (presence list) | `dbo.usp_CongregationPresence_Manage` version 3 (155) | Built |
| RC2.4 | (RC10) Approval of a request with `LegacyInstituteId` moves the institute's pastors in as members | ParishAcutis `ApproveRequest` unchanged (contract unchanged) | `dbo.usp_CongregationRequest_Manage` version 3 (156) | Built |
| RC2.5 | Congregation column on Religious Men, Religious Women, Seminarians (Diocese and Parish apps) and Pastors (Diocese) | the existing list actions (one more column each) | `dbo.usp_ReligiousPerson_Manage` version 2 (157), `Diocese.usp_Person_Manage` version 2 (158) | Built |

## 2. Design

### 2.1 Scripts

| Script | Content |
|---|---|
| `153_dbo_CongregationMember.sql` | `dbo.CongregationMember`: `ReligiousPersonId` or `UserId` (CHECK exactly one), computed persisted `PersonKey` = `ISNULL(ReligiousPersonId, -UserId)`, dates in order (CHECK), `MemberStatus` 1 to 7 (CHECK), `StatusDate`, `Notes` nvarchar(2000), soft delete, audit; `UX_CongregationMember_PersonKey` (one live congregation per person), `IX_CongregationMember_List (PresenceId, MemberStatus)`, indexes on `ReligiousPersonId` and `UserId` |
| `154_dbo_CongregationMember_Manage.sql` | the procedure (actions below) |
| `155_dbo_CongregationPresence_Manage_V3.sql` | presence v3: `MemberCount` in actions 4 and 5; delete -4 also with live members |
| `156_dbo_CongregationRequest_Manage_V3.sql` | request v3: approve also inserts the pastors of the legacy institute (same diocese, roles 4 / 6 / 11 / 12, men only, already-members skipped) in the same transaction; result row and every other action unchanged |
| `157_dbo_ReligiousPerson_Manage_Congregation.sql` | `dbo.usp_ReligiousPerson_Manage` v2: action 5 rows also carry `CongregationName`, `CongregationAbbreviation` |
| `158_Diocese_Person_Manage_Congregation.sql` | `Diocese.usp_Person_Manage` v2: action 5 rows also carry `CongregationName`, `CongregationAbbreviation` |
| `159_dbo_CongregationMember_Manage_V2.sql`, `160_dbo_CongregationMember_Manage_V3.sql` | found by the plan check: action 6 chooses the candidates on the diocese indexes first (v1 and v2 scanned `dbo.ReligiousPerson`) |

### 2.2 Procedure `dbo.usp_CongregationMember_Manage` (ActionIds in order, no gap)

1 insert, 2 update (member fields only; the person never changes), 3 delete (unlink, soft delete; the assignments are ended here in RC4), 4 get (member + person summary + congregation), 5 list (presence; `@MemberStatus` filter; search first / last name prefix; sort name, kind, status, entryDate, firstProfessionDate, perpetualProfessionDate; the House filter comes with RC4), 6 person options (persons of the diocese not yet live members; Men: `ReligiousPerson` RoleId 8 or 35 and the pastors of `dbo.UserDetails` with PrimaryRoleId 4, 6, 11, 12 (the Priests feature's roles, `Diocese.usp_Person_Manage`); Women: RoleId 9; name prefix; at most 20).
Codes: 0 not found (presence or member of another diocese or type), -5 person not a live person of the diocese (or both / neither id), -6 person not of the menu's type (RC5), -7 dates out of order, -99 already a live member of a congregation.
`MemberKind` is computed on read: 1 Priest (a pastor, or a religious man with an ordination date in `dbo.ReligiousPersonSacrament`), 2 Brother, 3 Seminarian, 4 Sister.

### 2.3 Endpoints (Diocese API, `[Authorize]`, features 71 / 72 by the derived controller, RC11)

`{Men|Women}CongregationMember`: `GetMembers` (GET, paged), `GetMember` (GET `id`), `GetPersonOptions` (GET `search`), `SaveMember` (POST), `UpdateMember` (PUT), `DeleteMember` (DELETE `id`). A pastor on the Women menu is refused by the service (422) and again by the procedure (-6). Code in DPCommon (service, repository, DTOs, results, form validators, limits, enums, messages); base and derived controllers and the query validators in the Diocese API.

### 2.4 Pages (`diocese`, module `congregations`)

- Congregation Details: tab **Members** appended to `DETAIL_TABS` (Name, Kind, Status, Entry Date, First Profession, Perpetual Profession; Status filter; Add Member dialog with a server-side person search and a hint to add a new person on the Religious Men / Seminarians (Men) or Religious Women (Women) page; row actions View, Delete).
- `/religious-{men|women}-congregation-member` Member Details (member id in `location.state`): tabs from one definition array `MEMBER_TABS` (RC2: Details; RC3 / RC4 append Formation, Assignments, Away & Abroad). Details: person summary read only, member fields (Entry Date, First Profession Date, Perpetual Profession Date, Status, Status Date, Notes) edit.
- Congregations list: Members column.
- Person lists: Congregation column ("Diocesan" when none) on Religious Men, Religious Women, Seminarians (`diocese` and `parish`) and Pastors (`diocese`).

## 3. Optimisations

- One unique filtered index on the computed `PersonKey` keeps a religious person and a pastor in one congregation without two indexes or a trigger.
- The kind is derived (pastor, role, ordination date), never stored, so it cannot go stale when the person form changes.
- The person search chooses its 20 candidates on the diocese indexes first (scripts 159, 160).

## 4. Work breakdown

1. [x] Scripts 153 to 160, applied twice to `optionccom_parish`
2. [x] `db-test-153-member.sql`, `db-plan-153-member.sql` (100,000 people and members)
3. [x] DPCommon: service, repository, DTOs, results, validators, limits, enums, messages; presence `MemberCount`; `ReligiousPersonBaseResult` Congregation columns
4. [x] Diocese API: base and derived controllers, query validators, Swagger docs, action names; `PriestSummaryResult` Congregation columns
5. [x] Unit tests; `dotnet build --no-incremental` 0 warnings; `dotnet test` all pass
6. [x] `diocese`: Members tab, Member Details, Members column, Congregation column (religious people, pastors); `parish`: Congregation column; `npm run check` in both
7. [x] `e2e-rc2.ps1`
8. [x] Notes and documents (BUILD-BRIEF section 6)
9. [x] `TEST.md`, self-review; `SUMMARY.md` text in the build report

## 5. Definition of done

The gates of `.claude/skills/legacy-migration/references/gates.md` applied to RC2: scripts applied twice and database-tested, list plans checked at 100,000 rows, build with 0 warnings, all tests pass, the end-to-end script passes, `npm run check` passes in `diocese` and `parish`, notes updated in both places, `TEST.md` without a Required case Fail or Not Run except the owner's browser case, `SUMMARY.md` text written.

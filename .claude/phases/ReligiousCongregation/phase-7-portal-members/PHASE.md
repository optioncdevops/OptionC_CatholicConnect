# Phase RC7 - Congregation portal: managing members

State: **Closed** 2026-11-20 (the owner click-through T20 is the owner's review) | Depends on: RC0 to RC5 (presences, houses, parish links, members, formation, assignments, absences, works), RC6 (the `Congregation` scheme, `CongregationAccessFilter`, the token claims in `UserContextData`, `PortalHouse/GetHouseOptions`) | Legacy pages: none (new module, option C) | New objects: 1 table, 8 columns, 1 function, 7 procedures (one with three later versions), 2 new versions of Diocese procedures, 39 Diocese portal routes | Worktree `D:\Nelson\Official\wt-rc7`, branch `rc7-portal-screens` (script numbers 390 to 419 reserved for RC7; RC9 420 to 439 ran in parallel and is merged; RC8 runs in parallel in `wt-rc8` on the approval columns)

Design reference: `Doc/Migration/ReligiousCongregation/README.md` section 10 (RC14 to RC20), 10.1, 10.2; `Doc/Migration/ReligiousCongregation/PORTAL-FRONTEND-SHAPES.md` items 4 to 10.

## 1. Scope (items)

| Id | Portal page | API (Diocese, scheme `Congregation`) | DB | State |
|---|---|---|---|---|
| RC7.1 | Houses | `PortalHouse/GetHouses`, `GetHouse`, `SaveHouse`*, `UpdateHouse`, `DeleteHouse`* (+ RC6 `GetHouseOptions`) | `dbo.usp_CongregationPortalHouse_Manage` (393) | Built |
| RC7.2 | Members, Member Details, Transfer | `PortalMember/GetMembers`, `GetMember`, `GetTransferHistory`, `SaveMember`*, `UpdateMember`, `TransferMember`*, `DeleteMember`* | `dbo.CongregationMemberTransfer` (391), `dbo.usp_CongregationPortalMember_Manage` (394, v2 402, v3 404, v4 405) | Built |
| RC7.3 | Formation | `PortalFormation/GetFormation`, `GetMemberFormation`, `GetFormationStageOptions`, `SaveMemberFormation`, `DeleteMemberFormation` | `dbo.usp_CongregationPortalFormation_Manage` (395) | Built |
| RC7.4 | Assignments | `PortalAssignment/GetAssignments`, `GetAssignment`, `GetTargetOptions`*, `SaveAssignment`*, `UpdateAssignment`*, `EndAssignment`*, `DeleteAssignment`* | `dbo.usp_CongregationPortalAssignment_Manage` (396) | Built |
| RC7.5 | Away & Abroad | `PortalAbsence/GetAbsences`, `GetAbsence`, `GetAbsenceOptions`, `SaveAbsence`, `UpdateAbsence`, `RecordReturn`, `DeleteAbsence` | `dbo.usp_CongregationPortalAbsence_Manage` (397) | Built |
| RC7.6 | Works | `PortalWork/*` (6 actions, Provincial only) | `dbo.usp_CongregationPortalWork_Manage` (398) | Built |
| RC7.7 | Parishes | `PortalParish/GetParishes`, `ProposeParish` (Provincial only) | `dbo.usp_CongregationPortalParish_Manage` (399) | Built |
| RC7.8 | - | - | approval columns (RC19) on `dbo.CongregationAssignment` and `dbo.CongregationParish` (390, CHECK v2 403); Parish view v3 (400), presence v6 (401) | Built |
| RC7.9 | `congregation` app joined to the API | - | - | Built |

`*` = Provincial only (403 "Only A Provincial May Perform This Action." for a Local Superior, from `CongregationAccessFilter`).

## 2. Design

### 2.1 Scripts (all `dbo`)

| Script | Content |
|---|---|
| 390 | `ApprovalStatus` tinyint null (1 Pending, 2 Approved, 3 Declined), `ApprovalNote` nvarchar(1000), `ApprovedBy` (FK `dbo.UserDetails`), `ApprovedAt` datetime2 on `dbo.CongregationAssignment` and `dbo.CongregationParish`; filtered indexes `IX_..._Pending` |
| 391 | `dbo.CongregationMemberTransfer` (history of RC18) |
| 392 | `dbo.fn_CongregationPortalScope(@CongregationId, @ProvinceId, @HouseId)` (inline TVF: the presences in scope with diocese, diocese country, congregation type) |
| 393 to 399 | the seven portal procedures: they resolve the scope, take the presence's diocese and the congregation's type and run the Diocese procedure of RC1 to RC5 for every write (its rules and codes apply unchanged); lists span every presence in scope and add `DioceseName` |
| 400 | `dbo.usp_CongregationParishView_Get` v3: Pending / Declined links and kind 3 / 4 assignments are not current |
| 401 | `dbo.usp_CongregationPresence_Manage` v6: `ParishCount` counts approved / no-approval links only |
| 402 | member v2: e-mail required and unique among live religious persons (-9), found by the db-test (`UX_ReligiousPerson_Email`) |
| 403 | approval CHECK v2: value 1 to 3 only (v1 also tied it to kinds 3 to 5 and refused a kind change of a Pending row with 547) |
| 404, 405 | member v3 / v4 from the plan check: the get reads one member by key; the page statement recompiles with the real page size (6,768 -> 50 reads) |

### 2.2 Rules (decided in RC7)

- Scope only from the token (RC17); the procedures also refuse a Provincial-only write when `@HouseId` is given (defence in depth behind the 403 of the filter).
- Local Superior: the own house (read, update), the current residents (an open kind 1 assignment to the house): members (read, update), formation (read, write), absences (read, write), assignments (read only); no works, parishes, users.
- SaveMember creates `dbo.ReligiousPerson` in the presence's diocese: RoleId by kind (1, 2 -> 8; 3 -> 35; 4 -> 9; a kind of the other type -6 / 422), country of the diocese, e-mail required and unique, empty text for the other NOT NULL columns, DesignationId = the lowest active designation for religious (open item). UpdateMember writes the person too (a pastor member: the membership only). DeleteMember unlinks (the person row stays).
- TransferMember (RC18): to a present presence in scope of the same congregation; one transaction: open assignments of kinds 1 to 5 end on the transfer date (or their start), kind 6 and the absences stay, `ReligiousPerson.DioceseId` = new diocese (ParishId, MissionParishId cleared), membership `PresenceId` = new presence, a `dbo.CongregationMemberTransfer` row. A pastor member cannot move (-6).
- Approval (RC19): a portal assignment of kind 3, 4 or 5 and a portal parish proposal start `ApprovalStatus` 1; a portal update that changes kind, target, role or start of a kind 3 to 5 assignment sets it back to 1 and clears note / by / at; a change to kind 1, 2 or 6 clears the status. Diocese entries keep NULL; Diocese writes never touch the columns.
- "Current" (RC19): `ISNULL(ApprovalStatus, 2) = 2`. Applied in RC7 to the Parish view (links and kind 3 / 4 serving) and the Diocese presence `ParishCount`. Not applied (RC8 / later): the Diocese assignment and parish link lists (they still list Pending rows without the status), `usp_CongregationPortal_Manage` (presence `ParishCount`, `PendingApprovalCount` 0) because RC9 / RC8 own its next version.
- Unique indexes: a Pending link occupies `UX_CongregationParish_Open` / `UX_CongregationParish_Entrusted` (a second proposal of the same parish -99, an Entrusted proposal blocks another Entrusted link -98) until RC8 ends or deletes a declined row.

## 3. Work breakdown

- [x] Phase folder, RC7 In Progress; remote branches checked (390 to 419 free)
- [x] Scripts 390 to 405 applied twice; db-test 84 / 84; plan check at 100,000 members (two fixes: 404, 405)
- [x] Diocese Infrastructure: DTOs, results, 7 repositories, StoredProcedure, Params (PresenceId, Phone, DateFrom, DateTo moved to Common), reference to DPCommon.Infrastructure
- [x] Diocese Application: 6 new services + PortalHouseService, contracts, catalog
- [x] Diocese API: 7 controllers (39 new routes), validators, Swagger docs, DI
- [x] Unit tests (Application and API, security list), `dotnet build` 0 / 0, `dotnet test` all pass
- [x] `congregation` app aligned; `npm ci` + `npm run check`
- [x] e2e-rc7 41 / 41; regression e2e-rc6 58 / 58, e2e-rc4 29 / 29, e2e-rc5 21 / 21
- [x] Notes, TEST.md, LOG.md, PHASES.md RC7 row; commit on `rc7-portal-screens`

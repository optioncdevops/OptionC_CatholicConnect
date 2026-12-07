# Phase IN1 - The switch-over

State: **Built** (2026-12-01; started with IN0 still In Progress at the owner's request, `LOG.md`; nothing applied to a database yet) | Depends on: IN0 (register, procedures 623 to 625 applied and tested) | Design: `Doc/Migration/Institution/README.md` section 5.4, decisions IN1, IN5, IN23, IN24, IN25

The Parish and Congregation pages stop using their own lists (`Parish.Institution`, `Parish.InstitutionMember`, `dbo.CongregationWork`) and read and write the register `dbo.Institution`. The old rows are test data (owner, 2026-11-25): nothing is copied. The old tables are dropped by a later script once nothing reads them.

## 1. Scope (items)

| Id | Item | Pages | API | DB | State |
|---|---|---|---|---|---|
| IN1-1 | Owner scope for the Parish portal: kind 2 (the parish or one of its missions, IN24) is written by the parish; the parish reads the institutions located in it or supported by it | `parish` app: Institutions page (feature 100) keeps its menu place, tabs Owned, Lies In, Supported; add / edit page; details | Parish API `Institution`, `InstitutionParish` controllers over the DPCommon services | new version of `dbo.usp_Institution_Manage` with `@ParishId` (the token's) | Migrated |
| IN1-2 | Owner scope for the Congregation portal: kind 3, only where the congregation is present (IN23, "Add The Congregation To This Diocese First.") | `congregation` app: the Works menu becomes Institutions (list, add / edit, details) | Congregation API `Institution` controller | same procedure, `@PresenceId` checked against the congregation's active presences | Migrated |
| IN1-3 | The Diocese pages: a parish- or congregation-owned institution stays read only (IN6) | none (IN0 pages) | none | none | Migrated |
| IN1-4 | Assignments: kinds 2 (congregation work) and 3 (parish institution) become one kind "Institution" with `dbo.CongregationAssignment.InstitutionId`; the test rows of kinds 2 and 3 are removed | Diocese and Congregation assignment pages: one Institution select (the register, searched on the server) | assignment DTOs and validators (kind values) | new column + FK + index; new versions of the assignment procedures | Migrated |
| IN1-5 | A current assignment of kind Institution adds a staff row (IN25: `CongregationAssignmentId`, the job role picked from that institution's list); ending the assignment ends the row | role select in the assignment form | `GetInstitutionJobRoles` option (per institution) | assignment procedures write `dbo.InstitutionStaff` in the same transaction | Migrated |
| IN1-6 | Every other procedure that reads the old lists reads the register (list below) | Parish 360, dashboards, reports, Parish view of congregations, approvals | unchanged contracts where possible | one new version script per procedure | Migrated |
| IN1-7 | Office bearers of a parish institution (`Parish.InstitutionMember`) | removed from the Parish page (staff of an institution are kept by the institution portal from IN3) | the member endpoints of the Parish `Institution` controller are retired | - | Migrated |
| IN1-8 | Drop `Parish.Institution`, `Parish.InstitutionMember`, `dbo.CongregationWork` and their procedures | - | the old controllers and their tests removed | last script of the phase, after a search shows nothing reads them | Migrated |

## 2. Procedures that still read the old lists (inventory 2026-11-27)

Found by reading the **latest** script that defines each procedure in `Source/Database/2.Script` (PI = `Parish.Institution`, PIM = `Parish.InstitutionMember`, CW = `dbo.CongregationWork`). Scripts 512, 545 and 548 define several procedures in one file, so the match is per file: confirm per procedure before writing its new version.

| Procedure | Latest script | Reads | Plan |
|---|---|---|---|
| `Parish.usp_Institution_Manage` | 512 | PI, PIM | retired: the Parish pages call `dbo.usp_Institution_Manage` |
| `Parish.usp_InstitutionMember_Manage` | 074 | PI, PIM | retired (IN1-7) |
| `Parish.usp_Dashboard_Get` | 150 | PI | count from the register (kind 2 of the parish, located in, supported) |
| `Parish.usp_BaseCommunity_Manage`, `Parish.usp_MinistryMember_Manage`, `Parish.usp_MissionParish_Manage`, `Parish.usp_ParishProgram_Manage` | 512 | per file | confirm; the mission delete guard reads the register (a mission that owns an institution) |
| `Diocese.usp_Report_Manage` | 104 | PI, PIM | the institution report reads the register (IN4 rewrites it fully) |
| `dbo.usp_CongregationWork_Manage` | 331 | PI, CW | retired: the Diocese Works tab becomes the presence's institutions (kind 3) |
| `Congregation.usp_Work_Manage`, `Congregation.usp_Parish_Manage` | 545 | PI, CW | `usp_Work_Manage` retired (portal Institutions page); `usp_Parish_Manage` confirm |
| `dbo.usp_CongregationAssignment_Manage` | 376 | PI, CW | IN1-4, IN1-5 |
| `Congregation.usp_Assignment_Manage` | 548 | PI, CW | IN1-4, IN1-5 (portal) |
| `dbo.usp_CongregationAbsence_Manage` | 303 | per file | confirm (the file also defines the assignment procedure) |
| `dbo.usp_CongregationApproval_Manage` | 375 | PI | approval of a kind Institution assignment |
| `dbo.usp_CongregationParishView_Get` | 400 | PI, CW | institutions of the congregation in the parish from the register |
| `dbo.usp_CongregationPresence_Manage` | 473 | CW | delete guard: a presence that owns institutions |
| `dbo.usp_CongregationPresence_PortalManaged` | 371 | CW | the read-only switch checks institutions of kind 3 |
| `dbo.usp_CongregationReport_Get` | 423 | PI, CW | works section reads the register |
| `dbo.usp_CongregationPortalAssignment_Manage`, `dbo.usp_CongregationPortalWork_Manage` | 396, 398 | PI, CW | check they were dropped with the old portal procedures (2026-11-23); drop if still there |

## 3. Design notes

- **One procedure, three callers.** `dbo.usp_Institution_Manage` gets a new version (next free script number, checked on every branch) with `@ParishId` and `@PresenceId` taken from the token; the owner rules of IN6 / IN22 become: the diocese writes kinds 1 and 4, the parish kind 2 of itself or its missions, the congregation kind 3 of its presences; everyone else reads. The DPCommon services take the caller's portal from `UserContextData` (no client value).
- **Missions (IN24):** a main parish sees the institutions of its missions; a mission user sees its own.
- **Assignment kind values:** the C# enum and the frontend option lists change in the same change; the API refuses the retired kind values.
- **Order:** database scripts (new versions), then the DPCommon services and the three APIs, then the `parish`, `congregation` and `diocese` pages, then the drop script last.
- **Tests:** a db test per new procedure version; `e2e-in1.ps1` (parish owner, mission owner, congregation owner where present and refused where not, assignment adds and ends a staff row, the old endpoints gone); `npm run check` in `parish`, `congregation`, `diocese`.

## 4. Work breakdown

- [x] Confirm the inventory per procedure (section 2); take the script numbers
- [x] Database: register procedure v2, assignment column and procedures, the other new versions, drop script
- [x] Backend: DPCommon owner scope by portal; Parish and Congregation controllers; assignment DTOs; retire the old controllers; tests
- [x] Frontend: `parish` Institutions page on the register; `congregation` Works → Institutions; assignment forms in `diocese` and `congregation`
- [x] Tests: `TEST.md`, db tests, `e2e-in1.ps1`
- [x] Notes: Parish, Congregation, Diocese, Platform notes; the module README

## 5. As built (2026-12-01)

- **Scripts:** 698, 699 (register scope), 700 (Congregation menu), 701 to 705 (assignments, staff rows IN25, approval), 706 to 715 (the other procedures), 716 (drop, last). Detail and results: `LOG.md`, `TEST.md`, `Source/Database/2.Script/README.md`.
- **Inventory corrections (section 2):** `dbo.usp_CongregationPresence_Manage` latest was 401 (not 473: the religious-congregation scripts run in the order of `ReligiousCongregation-RunScripts.ps1`); `Parish.fn_ParishCounts` (150) was missing and now reads the register; 396 and 398 were already dropped by 454; `Parish.usp_BaseCommunity_Manage`, `usp_MinistryMember_Manage`, `usp_ParishProgram_Manage` (512), `Congregation.usp_Parish_Manage` (545) and `dbo.usp_CongregationAbsence_Manage` (303) do not read the old lists.
- **Decisions taken while building (owner to confirm at the review):** assignment kind numbers kept (2 = Institution, 3 retired); a portal kind 2 assignment is Pending unless the institution is the congregation's own; the congregation role of a kind 2 assignment is derived from the job role with fixed ids (open, `LOG.md`); new delete guards: a parish or mission that owns or houses an institution, a presence that owns one (same code as the old works guard); withdrawing a presence ends the staff rows of its members' assignments.
- **Not built (open):** the Institutions import for the Parish and Congregation portals (IN28); `e2e-in1.ps1`; the rewrite of six older E2E scripts that use the retired objects (list in `LOG.md`).

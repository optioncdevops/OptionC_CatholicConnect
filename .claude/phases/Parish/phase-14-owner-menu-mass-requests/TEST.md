# Phase 14 - test plan and results

## 1. Scope and environment

- Items P14-A (the owner's Parish menu and the role 10 Member defaults), P14-B (Mass Requests and the Mass Request report 75) and P14-C (the Parish 360 View) of `PHASE.md`, with the review fix pack (script 151 and the code changes of the last `LOG.md` entry).
- Database `optionccom_parish` on the shared development server; the connection string comes from the Parish API user-secrets (`ConnectionStrings:ConnString`; the password only through `SQLCMDPASSWORD`) and is never written to a file. Scripts 148 to 151 were each applied twice with `sqlcmd -C -I -b` (exit 0 each time).
- Database checks in `Source/Tests/Database/Parish/phase-14-owner-menu-mass-requests/`: every row check runs in one transaction that is rolled back with fictional data; every plan check inserts 100,000 rows per table and rolls them back.
- End to end: `Source/Tests/E2E/Parish/phase-14-owner-menu-mass-requests/` against a running Parish API on the development database (fictional diocese, parishes, roles and accounts created and removed by each script; random passwords; nothing secret printed). `LOG.md` records the runs against the API; a run through the gateway is not recorded.
- Frontend: the `parish` app (`modules/mass-requests`, `modules/parish-360`, `/mass-request-report` in `modules/reports`, the routes); no shared file changed.

## 2. Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings after each step and after the fix pack (2026-11-19) |
| `dotnet test CatholicConnect.slnx` | 15,825 passed in 16 projects, 0 failed (the full run before the security fix; Parish API 4,524, Parish Application 2,253). The security fix and the fix pack then added 5 Parish Application tests: Parish API 4,524, Parish Application 2,258 (the full solution was not measured again: 15,825 then +5, about 15,830) |
| Phase 14 share of the Parish tests | +114 API and +76 Application against the 4,410 / 2,182 before the phase (P14-C +11 / +14; P14-B and the fixes the rest; `LOG.md`) |
| `npm run check` in `parish` | tsc, ESLint with zero warnings, build: pass (after P14-C, after P14-B and after the fix pack) |

New test files (`Source/Backend/tests/Services/Parish/`): API `Controllers/{MassRequest,Parish360}/*ControllerTests.cs`, `Controllers/Report/MassRequestReportControllerTests.cs`, `Controllers/MassRequestFakes.cs`, `Validators/MassRequest/`, `Security/{MassRequest,Parish360}AccessTests.cs`; Application `Services/{MassRequest,Parish360}/`, `Services/{MassRequestFakes,Parish360Fakes}.cs`; role 10 cases added to `Services/{Dashboard,InstitutionMember,ParishProfile}/*ServiceTests.cs`.

## 3. Cases

### Database

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| DB-1 | Yes | P14-A | Script 148 runs twice without error | `sqlcmd -C -I -b -i 148_Parish_ModuleFeature_OwnerMenu.sql`, twice | exit 0 twice | exit 0, exit 0 | Pass | `LOG.md` [database] |
| DB-2 | Yes | P14-A | Menu rows after the script | count `Parish.ModuleFeature` | 83 rows, 81 active (59 and 64 hidden) | 83 / 81 | Pass | `LOG.md` [database] |
| DB-3 | Yes | P14-A | New rows get the rights of their source feature (script 148) | compare the rights of 62, 75, 111, 112 with 57, 74, 1, 21 | 62, 111, 112 for roles 1, 6, 7, 11, 12 (+10); 75 for 1, 6, 7, 11, 12 | as expected (all Read/Write for the staff roles) | Pass | `LOG.md` [database]; 62 and 75 changed by script 151, DB-7 |
| DB-4 | Yes | P14-A | Role 10 defaults | read the default rows of role 10 | 17 rows, Read/Write on 62 and 90 only | 17 rows, 2 Read/Write | Pass | `LOG.md` [database] |
| DB-5 | Yes | P14-B | `Parish.usp_MassRequest_Manage` actions 1 to 8 and every result code (script 149, again after 151) | `db-test-149-mass-request.sql` (rolled back): insert (staff family request, duplicate, member not of the family, visitor without names or contacts, two visitors on one date (MR-2), church or member of another parish, second date not after the first, unknown kind, role 10 always kind 3 with the own contacts, role 10 not a member), update (staff, another member's for role 10, another parish, own), get (staff, another member, another parish), decide (role 10, another parish, approve with the mail values, reject after approve, reject with the reason and no amount (MR-3)), delete (approved refused, another member's, own, again), the list counts; then the two THROW cases | 32 / 32 Pass and both THROW raised | 32 / 32 and 2 THROW after 149; the same after 151 | Pass | `LOG.md` [P14-B], [fix] |
| DB-6 | Yes | P14-C | `Parish.usp_Parish360_Get` and `Parish.fn_ParishCounts` (script 150, again after 151) | `db-test-150-parish360.sql` (rolled back), read the printed sets | A staff: every section, the counts, the 5 latest baptisms, the 2 future activities; B role 10 defaults: counts, no sacrament row; C role 10 with Read Only on 9 and 12: only the own family's entries; D no parish: every set empty; E (after 151) role 10 whose member row is in another parish: no sacrament row | as expected; E added after 151 (before 151 it listed the family's baptism) | Pass | `LOG.md` [P14-C], [fix] |
| DB-7 | Yes | Fix pack | Rights of 62 and 75 follow 6 Members (script 151 section 1) | `db-test-151-rights.sql` (rolled back, fictional parish rows) | role 1 takes Read Only from 6; role 7 without a row on 6 loses its 62 row; role 11 with Deny on 6 gets Deny on 75; role 12 already equal is unchanged; role 10 untouched | 5 / 5 | Pass | `LOG.md` [fix] |
| DB-8 | Yes | P14-A to C | Scripts 149, 150 and 151 run twice without error | `sqlcmd -C -I -b`, twice each | exit 0 twice | exit 0 twice each | Pass | `LOG.md` |
| DB-9 | Yes | P14-B | Plan check of the mass requests (script 149) | `db-plan-149-mass-request.sql`: 10,000 families, 100,000 members, 100,000 requests, rolled back | under 200 ms (rule 0.28) | list page 1 62 ms, page 5,000 78 ms, role 10 list 167 ms; search 854 ms, report shape 276 ms, member lookup search 562 ms (first calls) | Fail, fixed by DB-10 | header of script 149; `LOG.md` [review] |
| DB-10 | Yes | Fix pack | Plan check after script 151 | `db-plan-151-mass-request.sql`, each shape 12 times, the warm average of the last 10 | every shape well under 200 ms | list page 1 41 ms, page 5,000 97 ms, report shape 34 ms, search 17 to 120 ms, role 10 list 27 ms, member lookup 2 to 46 ms; a cold first call 150 to 900 ms (compile and statistics update, recorded) | Pass | header of script 151 |
| DB-11 | Yes | P14-C | Plan check of the Parish 360 View | `db-plan-150-parish360.sql`: 100,000 families, members, baptisms, marriages and activities, rolled back, after a warm-up | no register scan for role 10 | staff 2,955 reads, 62 to 78 ms; role 10 with register rights 2,923 reads, 79 ms (the first version read 601,378 pages and was rewritten) | Pass | header of script 150 |
| DB-12 | Yes | P14-C | The dashboard over `Parish.fn_ParishCounts` answers the same rows as script 105 | `usp_Dashboard_Get` before and after script 150 on Development, every role | identical rows | identical | Pass | header of script 150; e2e phase 13 dashboard 8 / 8 |

### API (end to end)

`e2e-phase14-mass-requests.ps1`: 11 / 11 after the fix pack (10 / 10 before E14B-10 was added).

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| E14B-01 | Yes | Setup | Two administrators, a reader (Read Only on 62) and two parishioners (role 10) sign in | `Authentication/SignIn` five times | 200 x5 | 200 x5 | Pass | script output |
| E14B-02 | Yes | Rights | No token; the reader lists and tries to save; an invalid visitor body; a parishioner on report 75 | the list, the save, the report | 401; 200; 403; 400 with the visitor, intention and date messages; 403 | as expected | Pass | script output |
| E14B-03 | Yes | Staff save | A family request (contacts from the member); the same member and date; a visitor at the mission parish; a member of another family; a church of another parish; parish two asks for a member of parish one | `SaveMassRequest`, `GetMassRequest` | 201 "Saved Successfully."; 409 duplicate; 201; 422 requester; 404; 404; the saved names, mobile, family and e-mail | as expected | Pass | script output |
| E14B-04 | Yes | Role 10 save | A parishioner sends a visitor body naming another member; a second parishioner asks for herself | `SaveMassRequest`, the stored row | 201, 201; the row holds kind 3 and the caller's own member, family, name, login e-mail and mobile | as expected | Pass | script output |
| E14B-05 | Yes | Lists | Staff list (4, newest first); each parishioner (own only); parish two; the mission parish; search with status; an unknown status; the options of staff and of a parishioner | `GetMassRequests`, `GetMassRequestOptions` | 4; 1; 1; 0; 1; 1; 400; staff 2 churches, `isMemberView` false; the parishioner true with the own member | as expected | Pass | script output |
| E14B-06 | Yes | Role 10 own-only | A parishioner reads another's request, updates and deletes another's, updates and reads her own; the member search for her and for staff | get, update, delete, `SearchMassRequestMembers` | 404; 404; 404; 200 "Updated Successfully."; the new values; 403; 200 with 2 members | as expected | Pass | script output |
| E14B-07 | Yes | Decisions | Role 10 approves her own; the reader; parish two; no amount; the approval; again; a rejection without and with a reason; role 10 rejects; the decided rows | `ApproveMassRequest`, `RejectMassRequest`, get | 403; 403; 404; 400; 200 "Mass Request Approved Successfully."; 409; 400; 200 "Mass Request Rejected Successfully."; 403; status 2 with 25.5 and the decider, no reason; status 3 with the reason, no amount (MR-3) | as expected | Pass | script output |
| E14B-08 | Yes | Status rules | Update and delete of the approved request; the same member again on the approved date; a parishioner deletes her Requested request, again; her list | update, delete, save, list | 409; 409; 409; 200 "Deleted Successfully."; 404; 0 | as expected | Pass | script output |
| E14B-09 | Yes | Report 75 | The reader lists the range, approved only, prints, exports; parish two sees none of parish one; reversed dates | `GetMassRequestReport`, `PrintMassRequestReport`, `ExportMassRequestReport` | 3; 1; 200 with the title, letterhead and 3 rows; 200 .xlsx; 0; 400 | as expected | Pass | script output |
| E14B-10 | Yes | Security fix | The staff people picker of Institutions (role 10 reads 100 since script 148) | `InstitutionMember/SearchPeople` as a parishioner and as an administrator | 403 "You Do Not Have Permission To Perform This Action."; 200 | as expected | Pass | script output (added by the fix pack) |
| E14B-99 | Yes | Cleanup | Everything the script created is removed | the `finally` block | 0 rows left | 0 rows left | Pass | script output |

`e2e-phase14-parish-360.ps1`: 8 / 8 after the fix pack (7 / 7 before E14C-07 was added).

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| E14C-01 | Yes | Setup | An administrator, a member (role 10 defaults), a reader (360 View and Baptism Read Only) and a Dashboard-only user sign in | `Authentication/SignIn` four times | 200 x4 | 200 x4 | Pass | script output |
| E14C-02 | Yes | Rights | No token; a role without the 360 View right; role 10 Member | `Parish360/GetParish360` | 401; 403; 200 "Data Retrieved Successfully." | as expected | Pass | script output |
| E14C-03 | Yes | Header, counts | The administrator's header (no file name sent) and the counts of live rows (the archived member left out) | `GetParish360` | the header; 1 2 3 1 0 0 0 0 0 | as expected | Pass | script output |
| E14C-04 | Yes | Sections | The administrator sees the pastor, the mission parish, the latest entries of each register (latest first), the next activities (past and deleted left out) | `GetParish360` | every section as seeded | as expected | Pass | script output |
| E14C-05 | Yes | Role 10 | Role 10 with the defaults: counts, clergy, cluster, activities; no register entry and no register name anywhere in the answer | `GetParish360` | as stated | as expected | Pass | script output |
| E14C-06 | Yes | Register rights | A role with Read Only on the 360 View and Baptism only: the counts and the baptisms; no marriage, funeral, clergy, cluster or activity | `GetParish360` | as stated | as expected | Pass | script output |
| E14C-07 | Yes | Security fix | The pastor's mobile: sent to the administrator in the 360 View and the Dashboard, blanked for role 10 in both (the pastor's e-mail and the parish phone stay) | `GetParish360`, `Dashboard/GetDashboard` | as stated | as expected | Pass | script output (added by the fix pack) |
| E14C-99 | Yes | Cleanup | Everything the script created is removed | the `finally` block | 0 rows left | 0 rows left | Pass | script output |

Regression: `phase-13-dashboard-reports/e2e-phase13-dashboard.ps1` 8 / 8 after script 150 and again after the fix pack (`LOG.md`).

### Browser (owner)

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| UI-1 | Yes | P14-A | A role 10 member signs in and sees only the granted menu | sign in as a parishioner with portal access | the member menu of plan section 4.3 | | Not Run (owner, browser) | |
| UI-2 | Yes | P14-A | A staff role sees the owner's menu | sign in as the parish administrator | the tree of script 148 (`Doc/Frontend/MENUS.md` section 4); Notifications opens `/notifications`; Institute and Alerts show Coming Soon | | Not Run (owner, browser) | |
| UI-3 | Yes | P14-B | Staff Mass Requests | `/mass-requests`: filters, search, sort, Add for a family member and a visitor, Edit, Approve with an amount, Reject with a reason, Delete | the API messages in a toast titled with the page; Edit and Delete only while Requested | | Not Run (owner, browser) | |
| UI-4 | Yes | P14-B | Member view of Mass Requests | sign in as a parishioner, `/mass-requests`, add and edit the own request | only the own requests, the member form with `ddlChurch` focused, no decision | | Not Run (owner, browser) | |
| UI-5 | Yes | P14-B | Mass Request Report | `/mass-request-report`: range, status, Print, Export To Excel | the parish's requests; the print sheet with the letterhead; the .xlsx with the Amount column and the church line | | Not Run (owner, browser) | |
| UI-6 | Yes | P14-C | Parish 360 View | `/parish-360` as the administrator and as a parishioner | every section for the administrator; counts, clergy, cluster and activities without any register name for the parishioner; links only to pages of the menu | | Not Run (owner, browser) | |

## 4. Coverage check (legacy against new)

| Legacy endpoint or screen | New | Cases |
|---|---|---|
| `MassRequest/GetMassRequestDetailsAsync` (staff and member list) | `MassRequest/GetMassRequests` (action 5) | DB-5, E14B-05, E14B-06, UI-3, UI-4 |
| `MassRequest/GetMassRequestDetailByIdAsync` | `GetMassRequest` (action 4) | DB-5, E14B-03, E14B-06 |
| `MassRequest/SaveMassRequestDetailsAsync` (add and edit) | `SaveMassRequest`, `UpdateMassRequest` (actions 1, 2) | DB-5, E14B-02 to E14B-04, E14B-06, E14B-08 |
| `MassRequest/DeleteMassRequestDetailsAsync` | `DeleteMassRequest` (action 3) | DB-5, E14B-06, E14B-08 |
| `MassRequest/CheckReadingMemberExist` (the duplicate check; the legacy refused any other request of the user) | inside actions 1 and 2 (-99, 409; the same member and first choice date only, a rejected request not counted) | DB-5, E14B-03, E14B-08 |
| `MassRequest/GetUserDetailMassRequestAsync`, `GetMassRequestSupportDataAsync` | `GetMassRequestOptions` (action 7), `SearchMassRequestMembers` (action 8) | DB-5, E14B-05, E14B-06 |
| `MassRequest/SaveMassRequestApprovalStatusAsync` (the New Registrations tab) | `ApproveMassRequest`, `RejectMassRequest` (action 6) on the Mass Requests list | DB-5, E14B-07 |
| `GeneralReports/GetMassCardRequestReport` (report 75) | `MassRequestReport/GetMassRequestReport`, `PrintMassRequestReport`, `ExportMassRequestReport` | E14B-09, UI-5 |
| Legacy screens `mass-requests`, `add-mass-request`, `mass-request` | `/mass-requests`, `/add-mass-request`, `/edit-mass-request`, `/mass-request-report` | UI-3 to UI-5 |
| Legacy menu `Parish.ModuleFeatures` | `Parish.ModuleFeature` of script 148, the role 10 defaults | DB-1 to DB-4, DB-7, UI-1, UI-2 |
| none (a new page, O5) | `Parish360/GetParish360`, `/parish-360` | DB-6, DB-11, E14C-01 to E14C-07, UI-6 |

## 5. Defects found while testing

| # | Found by | Defect | Fix |
|---|---|---|---|
| 1 | security-reviewer | Role 10 reads 100 Institutions since script 148, and `InstitutionMember/SearchPeople` listed every member, religious person and priest with contacts | `InstitutionMemberService.SearchPeopleAsync` refuses role 10; E14B-10 |
| 2 | security-reviewer | The rights of 62 and 75 were copied from 57 and 74, features without personal data | script 151 section 1 (they follow 6 Members); DB-7 |
| 3 | security-reviewer | The pastor's mobile reached role 10 in the Dashboard and the 360 View; the parish profile Notes reached role 10 | blanked in the services; E14C-07 and service tests |
| 4 | security-reviewer | The 360 own-family lookup did not check the parish | script 151 section 2; DB-6 case E |
| 5 | standards-reviewer | Mass request search 854 ms, report 276 ms, member search 562 ms (first calls) | script 151 section 3; DB-10 |
| 6 | standards-reviewer | No first-control focus, no mass request result base class, the report controller outside `Controllers/Report`, no Amount column and church line in the Excel export, `Parish360ListCard` ids | fixed in the fix pack, except the staff-view focus (the shared `RadioGroup` and `OptionPicker` have no `autoFocus` prop: open) |
| 7 | Legacy (not reproduced) | MR-1 the member view and "only while Requested" checked in the browser only; MR-2 visitors compared in the duplicate check; MR-3 a paid date on a rejection; MR-4 the mail not detached and not logged; report 75 listed every parish | fixed by design (DB-5, E14B-03, E14B-07, E14B-09) |

## 6. Result

Every database, unit and end-to-end case passes against the development database (2026-11-19). The phase is in `Testing`: the six browser cases are Not Run (owner), and nothing is Verified. Open: the schools card of the 360 View and the staff-view focus of the mass request form (`PHASE.md`, `SUMMARY.md`).

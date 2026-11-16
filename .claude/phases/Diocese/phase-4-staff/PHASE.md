# Phase 4 - Staff

State: Built and Tested through the API on the shared development database (items 3.7, 3.8 and 3.9 Tested 2026-11-14); not Closed: no gateway run and no owner click-through | Depends on: phase 3 (person tables, photo handling) | Legacy pages: Staff list, Add / Edit Staff, Import Staff | New objects: 1 script (086), 2 objects (Diocese.Staff, Diocese.usp_Staff_Manage), 9 endpoints, 3 routes (the import adds endpoints and a route later)

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 3.7 | Staff list `/staff` -> `StaffDetails/GetStaffDetailsAsync`, `UserProfile/DeleteUserProfileAsync` | `[Diocese].[GetStaffDetails]`, `[Parish].[DeleteUserProfileDetails]` | `/staff` -> `Staff/GetStaffMembers` (paged), `DeleteStaff`; `Diocese.usp_Staff_Manage` | 17 | Tested (2026-11-14) |
| 3.8 | Add / Edit Staff `/add-staff[/:id]` -> `StaffDetails/GetStaffDetailByIdAsync`, `SaveStaffDetailsAsync`, `Common/*` lists | `[Diocese].[SaveStaffDetails]` | `/add-staff`, `/edit-staff` -> `Staff/GetStaff`, `GetStaffOptions`, `SaveStaff`, `UpdateStaff`, `GetStaffPhoto`, `SaveStaffPhoto`, `DeleteStaffPhoto` | 17 | Tested (2026-11-14) |
| 3.9 | Import Staff `/import-user` -> `StaffDetails/GetUserTemplateAsync`, `ImportUserDataAsync`, ... | `Diocese.DataImport_User` | `/import-staff` -> `StaffImport/GetStaffTemplate`, `ValidateStaffImport`, `CommitStaffImport`; `Diocese.usp_StaffImport_Manage` (script 087) | 17 | Tested (2026-11-14) |

## 2. Design

- **Account and profile.** A staff member is a `dbo.UserDetails` row (`HasDiocesePortalAccess = 1`, `ParishId` NULL so the account stays a diocese user, the password encrypted in SQL Server) with every role in `dbo.UserRole`, the profile in `Diocese.Person` (script 082: prefix, middle name, birth date, blood group, contact e-mail, mobile, both addresses, photo name, notes, mission parish) and the staff record in the new `Diocese.Staff` (script 086: `UserId` as the key, `DioceseId`, `Code`, `ParishId`, `IsDeleted`, audit). Decision D13 of the module README.
- **Roles.** The roles a diocese may give staff are the global Staff role (7) and the roles the diocese added itself (`dbo.Role` RoleType 1 with its DioceseId); Admin is never given from this page; the primary role is one of the selected roles. The list therefore also shows staff whose primary role is a diocese role (the legacy hid them) and no Admin account (the legacy mixed them in).
- **Code.** Typed (required, at most 15 characters) when General Settings says so, otherwise the staff prefix plus the next number of `Diocese.CodeCounter` kind 4 (never reused); unique per diocese among the live rows; an update never changes it.
- **Own account.** The caller (from the token) cannot lock, disable or delete their own account (409).
- **Parish.** The parish a staff member works at is informational (`Diocese.Staff.ParishId`); it does not make the account a parish-portal user. The mission parish must belong to the chosen parish.
- **Procedure.** `Diocese.usp_Staff_Manage`: 1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 options, 7 set photo, 8 clear photo, 9 photo name (the pastors' file procedure only accepts pastor roles, so the staff photo has its own actions); one transaction per save. A generated code that collides with an existing code answers -98 without a rollback inside the procedure (a rollback inside an `INSERT ... EXEC` capture dooms the caller's transaction, which the database test found).
- **Legacy defects fixed** (MAPPING rows 3.7 and 3.8): state and country were swapped on insert, the photo was erased on every edit, every save returned the whole user table, parish ids were Int16, the "same as physical address" flag was inverted, automatic codes were `prefix + count of every user + 1` (not unique), the delete took any user id of any diocese, custom-role staff were invisible.
- **Frontend.** `modules/staff` (list, form with photo, roles multi-select, primary role, addresses, access and security, notes); routes `/staff`, `/add-staff`, `/edit-staff` (the id in `location.state`).
- **Import (3.9).** Not started: Excel through the shared helper (decision D11), template, validate, commit with per-row errors; the password handling follows decision D12 of the parish import (a password column read in memory only, never stored, returned or logged).

## 3. Optimisations

Paged, sorted and searched in SQL (100,000-row plan check recorded in the script header: first page 211 ms including the compile, sort by code 11 ms, search with no match 380 ms); one transaction per save; the list and detail rows are different classes (Dapper caches the parameter reader per type).

## 4. Work breakdown

- [x] Database: script 086 applied twice to a local copy and to the shared development database; `db-test-086-staff.sql` 69 cases; plan check on 100,000 rows
- [x] Backend: `StaffController` (9 endpoints), service, repository, validators, messages, tests (API 498 -> 570, Application 471 -> 531), build 0 / 0
- [x] Frontend: `modules/staff`, `npm run check` in `diocese`
- [x] `e2e-phase4-staff.ps1`: 66 / 66 on a local copy, 68 / 68 on the shared development database (temporary fictional diocese, removed afterwards)
- [x] Notes in both places (Diocese service notes + Platform), `MAPPING.md` rows 3.7 and 3.8, README D13
- [x] Item 3.9 Import Staff: script 087 applied twice to a local copy and to the shared development database, `db-test-087-staff-import.sql` (38 cases, 3 throw cases, 1 race case), backend (3 endpoints; Diocese API 570 -> 620, Application 531 -> 627), frontend (`/import-staff`, `npm run check` passes), `e2e-phase4-staff-import.ps1` 30 / 30 on both databases, README D14
- [ ] Gateway run, owner click-through, `SUMMARY.md`, coverage check (phase stays In Progress until 3.9 and these gates)

## 5. Definition of done

Gates 1 to 8 for items 3.7 to 3.9. Items 3.7, 3.8 and 3.9 meet gates 1 to 4 and 6 to 8; gate 5 holds for the direct end-to-end cases, which are run against the API on a local copy and on the shared development database, not through the gateway. The phase is therefore not Closed: the gateway run and the owner click-through (item state Verified) are open. SUMMARY.md is not written yet: the file write was refused for the build agent (its content is in the agent report of 2026-11-14); the coordinator writes it.
# Phase IN3 - test plan and results

## Scope and environment

The screens of the Institution portal (items IN3-1 to IN3-7 of `PHASE.md`, decisions A1 to A9 and B1 / B2 of `LOG.md`): scripts 724 to 730 (`Institution.usp_InstitutionProfile_Manage`, `usp_JobRole_Manage`, `usp_InstitutionDocument_Manage`, `usp_Staff_Manage`, `usp_StaffAccess_Manage`, `usp_StaffImport_Manage`, `usp_Dashboard_Get`), the Institution service controllers `Institution` (4 actions, feature 2), `JobRole` (7, feature 5; options feature 3), `InstitutionDocument` (7, feature 4), `Staff` (9, feature 3), `StaffImport` (3, feature 3), `StaffAccess` (2, feature 3 + Admin) and `Dashboard` (1, feature 1) under `Source/Backend/src/Services/Institution`, and the pages of `Source/Frontend/institution` (`/institution-profile`, `/job-roles`, `/documents`, `/add-document`, `/edit-document`, `/staff`, `/add-staff`, `/edit-staff`, `/staff-details` with the Access tab, `/import-staff`, `/`). No database is reachable from the build session: every database, API and browser case is **Not Run** until the owner applies 619 to 730 in number order and runs the checks named here.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `dotnet build CatholicConnect.slnx --no-incremental` (2026-12-04, artifacts in the scratch folder) | 0 warnings, 0 errors |
| `dotnet test CatholicConnect.slnx` (2026-12-04, after the IN4 / IN5 review fixes; IN3 tests included) | Institution API 309 passed, Institution Application 267 passed (the counts hold the IN3, IN4 and IN5 tests of the service). Known failures elsewhere: Gateway.Tests 16 and Core.Tests 4, both from the artifacts path (`.claude/architecture/Platform/backend.md` section 7 item 20) |
| IN3 test classes | API: `InstitutionControllerTests`, `JobRoleControllerTests`, `InstitutionDocumentControllerTests`, Staff / StaffImport / StaffAccess / Dashboard controller tests, `InstitutionDTOValidatorTests`, `JobRoleValidatorsTests`, `InstitutionDocumentValidatorsTests`, `StaffValidatorsTests`, `Validators/StaffImport/*`, `Validators/StaffAccess/*`, `Security/PortalScreenAccessTests`, `InstitutionSecurityTests`; Application: `InstitutionServiceTests`, `JobRoleServiceTests`, `InstitutionDocumentServiceTests`, `StaffServiceTests`, `StaffAccessServiceTests`, `StaffImportServiceTests` (real in-memory workbooks), `DashboardServiceTests`; fakes in `PortalScreenFakes.cs` (both projects) |
| `npm run check` in `Source/Frontend/institution` (2026-12-04) | typecheck, ESLint (0 warnings), build: pass |
| Standards and security review (2026-12-02, helper in3-fix) | findings fixed in 727, 729, the backend and the frontend (`LOG.md` [review] lines); re-run after the fixes not recorded as a separate review |
| `Source/Tests/Database/Institution/phase-3-portal-screens/db-test-724-730-screens.sql` | Not Run (scripts not applied). Part 1 in one rolled-back transaction, part 2 the refusals that roll back inside the procedure (725 -2 / 0 / -7, 727 -7 / -11, each with its own fixture), part 3 the unknown ActionId / bad JSON THROWs |
| E2E script | none for IN3 (`Source/Tests/E2E/Institution/` holds only `phase-0-register-and-diocese`) |

## Cases

| Id | Required | Area | Case | Steps | Expected | Actual | Status | Evidence |
|---|---|---|---|---|---|---|---|---|
| D1 | Yes | Database | Scripts 724 to 730 apply twice, in order, after 723 | `sqlcmd -C -I -b -i` each, twice | no error (CREATE OR ALTER) | | Not Run | |
| D2 | Yes | Database | Profile, job roles, documents, staff, access, import, dashboard procedures | `db-test-724-730-screens.sql` | every line PASS, nothing left (rolled back) | | Not Run | |
| D3 | Yes | Database | Plan check of 727 actions 5 (list) and 10 (person search) on 100,000 rows (required before release, 727 header) | owner, realistic volume | seeks on `IX_InstitutionStaff_List`, `IX_Member_List`, `IX_ReligiousPerson_Diocese` | | Not Run | |
| A1 | Yes | API | Institution Profile (IN3-1): get, options, update of the IN22 fields only (owner fields have no parameter), country / state rules -4 / -5 / -6; logo PNG or JPEG by extension and first bytes, 1 MB, replaced file deleted; `GetInstitutionLogo` authorized | e2e (to write) / Swagger | as `PHASE.md` A1 to A4 | | Not Run | |
| A2 | Yes | API | Job Roles (IN3-2): add / edit, unique live name -2, category -3, display order 0 to 9999, delete refused while a current staff row or an open congregation assignment holds the role -7; `GetJobRoleOptions` needs the Staff right | e2e / Swagger | as `PHASE.md` A5, A6 | | Not Run | |
| A3 | Yes | API | Documents (IN3-3): upload PDF / JPEG / PNG by extension and first bytes, 5 MB; download through `GetDocumentFile`; edit details; soft delete removes the file | e2e / Swagger | as `PHASE.md` A7, A8 | | Not Run | |
| A4 | Yes | API | Staff (IN3-4): list (status, job role, source filters), add / edit / end / delete, role change = end + new row, -19 future Date From, -20 e-mail read only, -21 person exists, -1 non-Admin on an Admin row, Can Sign In on / off, one active Admin remains (-11) | e2e / Swagger | as `LOG.md` [review] | | Not Run | |
| A5 | Yes | API | Person picker `GetStaffPeople`: Manage right only, prefix search, 3 characters, adult, living, Id / Name / ParishName / Kind only | e2e | no contact data in the answer | | Not Run | |
| A6 | Yes | API | Import Staff (IN3-5): template, upload (50 MB uncompressed limit, 50 sign-in rows at most), staged rows, confirm (409 on a duplicate at commit) / discard | e2e with workbook | as stated | | Not Run | |
| A7 | Yes | API | Access tab (IN3-6): View / Manage per grantable feature, Admin only; a non-Admin refused | e2e | as stated | | Not Run | |
| A8 | Yes | API | Dashboard (IN3-7): counts of README section 9 for the token's institution only | e2e | as stated | | Not Run | |
| S1 | Yes | Security | Every action has its feature and write flag through the real `FeatureAccessFilter`; a refusal does not run the action; institution and user from the token only | unit tests (`PortalScreenAccessTests`, `InstitutionSecurityTests`) | pass | pass (unit) | Pass (unit) | test run 2026-12-04 |
| S2 | Yes | Security | Another institution's row id answers "not found" (profile, job role, document, staff, access) | e2e / `db-test-724-730-screens.sql` | not found, nothing changed | | Not Run | |
| S3 | Yes | Security | File uploads (logo, document, import workbook) refused on a wrong extension, wrong first bytes or size; files served only through the authorized endpoints, never from `wwwroot` | unit tests + e2e | refused | | Not Run | |
| M1 | Yes | Browser | `/institution-profile`: owner fields read only, institution fields and logo editable with Manage, read only with View | owner | as stated | | Not Run | |
| M2 | Yes | Browser | `/job-roles`: server-bound list, status filter, Add / Edit dialog, Delete disabled while current staff hold the role | owner | as stated | | Not Run | |
| M3 | Yes | Browser | `/documents`, `/add-document`, `/edit-document`: type filter, upload, download, edit, delete | owner | as stated | | Not Run | |
| M4 | Yes | Browser | `/staff`, `/add-staff`, `/edit-staff`, `/staff-details`: row actions, person picker (parish and kind, 3 characters), Profile tab, Access tab (Admin only, Cancel resets) | owner | as stated | | Not Run | |
| M5 | Yes | Browser | `/import-staff` from the Staff list: template, upload, staged rows, confirm / discard | owner | as stated | | Not Run | |
| M6 | Yes | Browser | `/` dashboard: counts and cards per right; toasts show the page title and the API message unchanged | owner | as stated | | Not Run | |

## Coverage check

Not a legacy migration: there is no legacy endpoint or screen to cover. Every IN3 endpoint (Institution 4, JobRole 7, InstitutionDocument 7, Staff 9, StaffImport 3, StaffAccess 2, Dashboard 1) has a controller test and a case above; every service and validator has unit tests; every page has a browser case. Gap: no e2e script for IN3, and the database check script is not run.

## Defects found

- Review findings of 2026-12-02 (standards and security): fixed in place in 727 and 729 (unapplied), the backend and the frontend; see the `LOG.md` [review] lines.
- During the in3-fix run the build had errors only in other helpers' work in progress (IN4 / IN5), none in IN3 files; the clean run of 2026-12-04 above has 0 warnings and 0 errors.

## Result

**Built, not tested on a database or in a browser.** Build, unit tests and `npm run check` pass (2026-12-04). Open before the close: apply the scripts (D1), run the check script (D2) and the plan check (D3), write and run an e2e script, the API, security and browser cases.

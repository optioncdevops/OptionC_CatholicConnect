# 01 - Inventory of the old OptionCSIS Diocese Portal (Phase 1, read only)

Written 2026-11-18. Source: `D:\Devops_Projects\OptionC_SRC_PATH\Source\OptionCSIS\OptionC.DiocesePortal` (ASP.NET Core 2.2 MVC, Razor views + jQuery, ADO.NET through `OptionCSIS.DBEngine`, stored procedures inline in the repositories) and the legacy database `optionccom` (read-only catalogue queries on the development server copy). Nothing in the legacy source or database was changed. Figures are counts from the code or from `COUNT(*)`/catalogue queries of this session; no row values, secrets or personal data are recorded.

This file is the summary. The detail (every action with route, verb, permission, tables, procedures, rules, side effects, file:line references) is in `Inventory/`:

| File | Scope | Lines |
|---|---|---|
| [A_login_permissions_shared.md](Inventory/A_login_permissions_shared.md) | Login, session, permissions, school grants, access-check matrix of all 31 controllers, Dashboard, Supports, settings, mail / blob / error log | 469 |
| [B_administration.md](Inventory/B_administration.md) | Certification Periods, Diocese Profile, File Library, Personnel List (users), School Groups, Staff Directory, Training, User Rights | 353 |
| [C_organization_people_communication.md](Inventory/C_organization_people_communication.md) | Parishes, Catholic / Religious Ed schools, login to school, People directory, Notifications, Data Request categories and requests | 277 |
| [D_report_manager.md](Inventory/D_report_manager.md) | Report catalogue (41 reports), Ad Hoc reports, School Info, Student Statistics, Staff Info, Education Standards, Financial Info, User Demographics | 553 |
| [E_scholarship.md](Inventory/E_scholarship.md) | Scholarship students, donors, files, Excel import, manual match | 338 |

## 1. Feature list by module

| Module (area) | Endpoints (actions + AJAX) | Writing | What it is | Owner of the data it shows |
|---|---|---|---|---|
| Login / profile (root) | 11 | sign in (last login, audit), profile, change password, login-to-school token | diocese user sign-in, auto-login token, demo login, profile | Diocese (users), OptionC |
| Dashboard (root) | 7 | - | school / enrolment / clergy / parish counts, active notifications, saint of the day | School system (counts), Diocese |
| Administration | 43 | 22 | PD certification periods, diocese profile, file library (Azure blob), diocesan users and their permissions, school groups, OptionC staff directory, PD training events (sessions, registrations, attendance -> PD credit in the school system), module rights | Diocese, except PD credit (school) and staff directory (OptionC) |
| Organization | 13 | 2 | parish list (save, delete), Catholic schools, Religious Ed schools, school details, "login to school" | Diocese (parishes), School system (schools) |
| People | 13 | 2 | clergy directory (save, delete), staff / student / parent / alumni directories of the schools, US diocese directory, student search (broken: procedure missing) | Diocese (clergy), School system (the rest) |
| Communication | 7 | 5 | notifications to diocese users and schools (in-app, no mail), read receipts | Shared: written by the portal, read by the school system |
| Data Requests | 21 | 9 | categories; requests sent to schools of the diocese; school submissions (file in blob) accepted / rejected / withdrawn; archive | Shared: diocese writes requests and dispositions, schools write submissions |
| Report Manager | 78 | 3 | 41 catalogued reports (39 enabled) + 4 Ad Hoc report types over student, family, enrolment, attendance, grades, staff, admissions, immunisation data; Excel / CSV / print; 8 reports open the old report server | School system (all report data); Diocese (Ad Hoc definitions, school groups) |
| Scholarship | 27 | 9 | scholarship students, donors, donor PDF / ZIP, student documents (Azure blob), Excel award import (broken), enrolment verification, manual match | Shared with Family / School / Billing systems; last data school year 2021 |
| Supports | 4 | - | static FAQ, contact page, "secure message" (open mail relay) | - |

About 220 actions in 31 controllers in all; the per-area counts include AJAX endpoints and dead actions (marked in each file). Dead or broken today, recorded so they are not migrated blindly: student search (missing procedure), Scholarship import (wrong procedure), donor ZIP (always empty), NYS Regents export (wrong method), Prospect Export (wrong output), Brooklyn student data route (no view, no procedure), report 41 link (404), religious-ed login link (dead URL), `ContactSupport` (no view), module rights (saved, never read).

## 2. Database objects the portal touches

All objects are in `optionccom`; no procedure of the portal reads another database. Full lists with read / write and "referenced by N other procedures" counts are in section 5 of A and in the "Tables and procedures" section of B to E.

| Group | Tables (examples) | Portal R/W | Also used by the school system |
|---|---|---|---|
| Diocese users and permissions | `Diocese.Users` (6,926 rows), `Access.Logins` (632), `Access.SiteLogins` (625), `Access.Permissions`, `Access.Groups`, `Access.GroupPermissions`, `Access.GroupMembers` (1,980), `Access.SiteLoginPermissions` (9,392), `DioceseNew.ModuleFeatures` / `ModuleRights` | R/W | `Diocese.Users` 78 refs; `Access.GroupMembers` shared with Viper (by `UserID`); module rights only by the portal |
| Diocese master | `dbo.Diocese` (174 refs), `Diocese.ParishList`, `Diocese.Clergy`, `Diocese.SchoolGroups` / `SchoolGroupSchools` / `SchoolGroupMembers` | R/W | `dbo.Diocese` heavily |
| Files | `dbo.FileUploads` (11,948 rows, 44 refs) | R/W | yes |
| Training / PD | `PD.Events`, `PD.EventSessions`, `PD.Registrations`, `PD.Attendance`, `PD.UserCertificationPeriods`, `SMS.ProfessionalDevelopmentEvents_BASE` | R/W | yes (20 to 24 refs each); PD credit is a school record |
| Communication | `dbo.Notifications`, `dbo.NotificationTargets`, `dbo.NotificationReceipts` | R/W | yes, the school system reads them |
| Data requests | categories, requests, `...Submission` tables | R/W | yes, schools submit |
| Reports | `Diocese.AdHocReports` (78), `DioceseNew.Reports` (41), `dbo.SchoolDaysApprovals`, `dbo.NCEAProfile` | R/W (3 write paths) | `SchoolDaysApprovals` and `NCEAProfile` are school tables |
| Scholarship | `ScholarshipStudent` (31,657), `StudentDocument` (19,404), `Document` | R/W | 10 to 13 refs each |
| School data (display only) | `dbo.Organization(_BASE)` (19,626 rows, view 1,090 refs), users, families, classes, registrations, enrolment, attendance, grades, staff, admissions, immunisation (up to tens of millions of rows; 10 to 1,189 refs) | R only | owned by the school system |
| Internal staff | `dbo.I_Logins` (82 refs) | R/W | OptionC internal |

Procedures: about 130 distinct procedures and functions are called (A 5.2, B to E). They live mainly in the schemas `Diocese`, `DioceseNew`, `Access`, `SIS`, `PD`. Writes are spread over about 45 procedures.

## 3. How login works today (A section 1)

- The login page lists the dioceses; the user picks one, types a user name and a password; an AJAX POST to `/DioceseLogin/LoginAuthentication` calls `DioceseNew.DioceseLogin` (site 1, `AffiliationID` = the chosen diocese).
- Users are `Diocese.Users` rows joined to `Access.Logins` / `Access.SiteLogins`. Passwords are **reversibly encrypted** (`EncryptByPassPhrase`, one passphrase hard-coded in `dbo.EncryptUserPassword`, `dbo.DecryptUserPassword`, `Diocese.System_getLoginKey`), not hashed. The login query also accepts **any** password for a user whose stored password equals a fixed default word (verified in the procedure text; 0 users have that value today). 200 users have no password and 29 do not decrypt (A 9).
- The procedure returns three result sets: the user, the effective permission ids (groups UNION direct grants UNION 5000), and module rights. Every value becomes a key in an in-memory ASP.NET session (cookie `OptionC.DiocesePortal`, 30-day idle timeout). "Signed in" means "the session has keys".
- Other entries: `/auto-login?token=` (single-use token from `Access.LoginTransfer`, no expiry), `/demo-login` (hard-coded administrator of demo diocese 177, live in every environment), profile and change password (no current-password check).
- No server-side check exists anywhere: no `[Authorize]`, filter or base controller; the layout redirects to `/` in JavaScript after the action has already run (A section 3).

## 4. How permissions are granted and enforced (A section 2)

The master prompt assumes the school grants permissions to the diocese. The code shows two different mechanisms:

1. **Feature permissions (ids 5000 to 5038) are diocese-owned.** OptionC creates a diocese's first administrator by hand (`Diocese.CreateDioceseadministration`, no caller in code, grants every permission). After that the diocese's own administrators grant and revoke permissions in this portal (`UserRight` / `PersonnelList` -> `Diocese.administration_updateUserPermissions`). No school-system screen writes them. Module rights (`DioceseNew.ModuleRights`) are saved but have no effect.
2. **Access to a school's data is school-owned**, through two flags on `dbo.Organization` set on the school's SMS Options page (`SIS.SP_Organization_UpdateOptions`):
   - `ShareDataWithDiocese` (default on; 8,424 diocese schools on): enrolment, student search, report data. Enforced inside individual procedures, not centrally; non-sharing schools still appear in lists.
   - `AllowDioceseLogin` (default off; 201 schools on): shows the "Login to School" link. Enforced only in a Razor view; the token endpoint `/adminportallogin?UserId=` checks nothing.
   - The diocese can further narrow what its own users see with School Groups (`Diocese.getSchools`).

Enforcement today: only menu hiding. Of about 220 actions, 6 read a permission and only 1 does it correctly (`AdHocReportsAdd`, 5035). Nine permissions are defined but never checked anywhere.

## 5. Data the school system changes that the portal displays

Schools and their flags (`dbo.Organization`: name, address, type, `DioID`, `IsDioceseSchool`, `OptionCSMS`, `OptionCCustomer`, `ShareDataWithDiocese`, `AllowDioceseLogin`), school staff and principals, students, parents, families, alumni, classes, registrations, school years, grade levels, enrolment, attendance, grades, admissions, immunisations, bus and meal data, school days (all report sources, D), data-request submissions and withdrawals (C), notification read receipts on the school side (C), PD credits (B), and scholarship documents uploaded by families or schools (E). Volumes run to tens of millions of rows; nothing is paged today.

## 6. Security defects (must not be reproduced; detail in section 8 of each file)

Critical: no server-side authentication or authorisation; `/adminportallogin?UserId=` signs anyone into a school site as any user; `/demo-login` with hard-coded credentials; `/ErrorLog` reads and deletes files by path (anonymous); `FileLibrary.SaveFile` and Scholarship helpers write arbitrary files into `wwwroot`; password backdoor and reversible passwords with a hard-coded passphrase; self-elevation of permissions; about 14 report endpoints read another diocese's school data from ids in the request. High: open mail relay (`SendMessage`), stored XSS (notifications, directory HTML, training, Ad Hoc descriptions, categories), concatenated SQL (2 notification queries), no CSRF and state changes on GET, file update / delete not scoped by diocese, staff directory passwords in plain text, decrypted immunisation data without a right check, report server links over plain HTTP with ids in the URL, non-expiring login tokens.

## 7. Open questions (consolidated; each file has its own full list)

| # | Question | Source |
|---|---|---|
| Q1 | Which modules are still in use? Scholarship data stops in 2021 and submissions in 2021-12; the Brooklyn / Philadelphia / diocese-24 reports are diocese-specific | D, E, C |
| Q2 | Is "Login to School" (impersonating a school administrator) kept, and with what audit and token expiry? Which site does `OptionCBaseURL` point to? | A, C |
| Q3 | Users: migrate all 6,926 `Diocese.Users` rows or only the ones with a site login (625)? How are the reversibly encrypted passwords moved (or are users asked to reset)? | A |
| Q4 | Which permission guards each endpoint (several checks use the wrong id; 9 permissions are never checked)? Keep the 5000-series ids? | A, B, C, D |
| Q5 | Drop the OptionC Staff Directory (`dbo.I_Logins`) and module rights (no effect)? | B |
| Q6 | Who owns the shared tables after the move: notifications, data-request submissions, PD credit, scholarship documents? | B, C, E |
| Q7 | Reports: keep all 41, or only the used ones? What happens to the 8 external report-server reports? Migrate the 64 live Ad Hoc definitions? | D |
| Q8 | File storage: keep Azure Blob (containers per diocese) or move to the service `Doc_BasePath`? Limits and authorised downloads? | B, C, E |
| Q9 | Who maintains `dbo.Organization` diocese fields (`DioID`, `IsDioceseSchool`, `OptionCSMS`)? | A |
| Q10 | Hard-coded diocese special cases (24, 119, 176, 177; site login 301): keep as settings or drop? | B, C, D |

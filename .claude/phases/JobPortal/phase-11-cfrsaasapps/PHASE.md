# JP11 - Move Job Portal to the CFRSaaSApps database

Status: **Built** (2026-12-18: C0 to C5 done on dev and tested, section 6; open: C-Q4 launch client, the Staging and Live URLs). Owner request: "we need to change all to the CFRSaaSApps db under a new schema; since we currently use the parish db only parish is benefitted but SMS is left behind; CFRSaaSApps is connected with both."

## 1. Decisions (owner, 2026-12-17)

| # | Decision |
|---|---|
| C-D1 | Every Job Portal object lives in `CFRSaaSApps`, schema `JobPortal`. No read of `optionccom_parish` or `optionccom_ed` remains. |
| C-D2 | Users: CFR users only (`auth.User` + `auth.UserProduct`). The parish-site password sign-in, Forgot Password and Reset Password (JP0b) are removed. |
| C-D3 | "Who Can See It" places: Everyone, Diocese (`core.Diocese`), Parish (`core.Parish`), School (`core.Organization`). The deanery level is dropped (CFRSaaSApps has only `core.Parish.VicariateName`, a text). |
| C-D4 | Audience groups: the user's product role only. Ministry Body and Congregation are dropped. |
| C-D5 | Start empty. The old `JobPortal` schema in `optionccom_parish` is left as it is and removed in a later change. |

## 2. What CFRSaaSApps offers (read on the development server, 2026-12-17)

- `auth.User` (CFRUserId uniqueidentifier, Email, names, ...): the person.
- `auth.UserProduct` (CFRUserDetailId, CFRUserId, ProductId, OrgId, OrgName, RoleId, OrgEntityType, IsActive, IsLoginDisabled, IsDeleted): one row per person, product and organization. `OrgEntityType` 1 = organization (school) -> `core.Organization.ID`, 2 = diocese -> `core.Diocese.DioceseId`, 3 = parish -> `core.Parish.ParishId`. On dev: OptionC SMS roles 2, 3, 4, 9 (type 1); OptionC Diocese role 9 (type 2); OptionC Parish role 9 (type 3). Role names live in each product's own database.
- `lic.OrganizationProduct` (CFROrgId, ProductId, AssignStatus, ActiveStartDate, ActiveEndDate): which organization bought which product.
- `core.Organization` (ID, OrgName, OrgType, DioceseId, ParishId, ...), `core.Diocese`, `core.Parish` (ParishId, DioceseId, ParishName, VicariateName, ...), `core.State`.
- `core.Product`: 20 products, plus **"Job Portal" since 2026-12-17** (script 001, ProductId `D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8`).
- **The CFR master is `CFRPortal`**, not CFRSaaSApps: products, environments (`core.ProductEnvironment`), product roles (`core.ProductRole`), licences, API clients (`sec.ApiClient`) and the access rule `auth.HasProductAccess` live there; triggers copy Product, Diocese, Parish, Organization, User, UserProduct and OrganizationProduct to CFRSaaSApps with the same keys, and CFRSaaSApps sends User and UserProduct changes back.
- **Role names (CFRPortal `core.ProductRole`):** OptionC SMS and AI Lesson Plan 2 Parent, 3 Student, 4 Staff, 5 Volunteer, 9 Administrator; ArcAlerts 1 Administrator; OptionC Diocese and OptionC Parish have no ProductRole rows (their users carry RoleId 9, administrator). Dev counts: SMS 2:86, 3:64, 4:29, 9:8; Diocese 9:66; Parish 9:2.
- Other databases on the server keep their own role tables (`optionccom_parish` `dbo.Role`, `optionccom_ed` `dbo.Roles`, `optionccom` `NewViper.UserRoles`) and are not linked to the CFR role ids: the Job Portal uses only the CFR (ProductId, RoleId) pair.

## 3. What changes (106 objects today: 58 tables, 28 procedures, 20 functions in `optionccom_parish.JobPortal`)

| Area | Today (parish database) | After |
|---|---|---|
| Account | `JobPortal.Account` synced from `dbo.UserDetails`, parishioners (`Parish.Member`/`Family`) and Donor organization users (`optionccom_ed`) | synced from `auth.UserProduct` rows of the e-mail (any product the person has), keyed by `CFRUserDetailId`; source = the org of that row |
| Poster | `JobPortal.PosterRole` maps `dbo.Role` ids | maps (ProductId, RoleId) of `auth.UserProduct` (C-Q2) |
| Hiring unit | parish, diocese, organization (Donor org), institution sponsorship | the org of the poster's product row: diocese, parish or school |
| Places | Everyone, Diocese, Vicariate, Parish | Everyone, Diocese, Parish, School; a seeker matches through the org of each of their product rows (a school's diocese/parish also counts when `core.Organization` has them) |
| Groups | role kinds (`dbo.Role`), Ministry body, Congregation | role kinds of (ProductId, RoleId) only |
| Job category | `dbo.InstitutionRoleCategory` | own lookup `JobPortal.JobCategory`, seeded with the same names and ids |
| Passwords | `dbo.fn_PasswordEncrypt` / `fn_PasswordMatches` (JP0b) | removed with the password sign-in |
| Files | `Doc_BasePath`/JobPortal (unchanged) | unchanged |

## 4. Steps

1. **C0 Foundation**: script folder `Source/Database/CFRSaaSApps/JobPortal/` with its own numbering (001...), schema `JobPortal`; setting `ConnectionStrings:CfrSaaSConnString` (user secrets / environment only); the JobPortal API's `IDapperHandler` points at it; `EdConnString` and the `optionccom_ed` read are removed. **Done 2026-12-17 on dev:** `001_CFRPortal_JobPortalProduct.sql` (run on CFRPortal: product, ProductAccess 3 entity licence, LicenceType 2 bought, environments Development/Staging/Pilot/Live) and `002_JobPortal_Schema.sql` (CFRSaaSApps), each applied twice. **The connection switch is moved to the end of C4:** the API still runs every call on the parish database, and pointing it at an empty schema would stop the Job Portal on dev; the switch, the removal of `EdConnString` and the `CfrLaunch:ProductId` value are one change once the new objects exist.
2. **C1 Accounts and sign-in**: `usp_Account_Manage` rebuilt on `auth.UserProduct`; the licence check on `lic.OrganizationProduct` once the product exists; password sign-in pages and endpoints removed (backend, frontend `sign-in` module keeps only the CFR launch screen). **Database part done 2026-12-17 on dev** (each applied twice, tested with rollback on real dev users: staff, student, diocese, parish, multi-product, unknown user, re-run, licence on, licence expired, ActionIds 2, 3 and an unknown one):
   - `003_JobPortal_RoleLookups.sql`: `PosterRole` (ProductId, RoleId, UnitKind) seeded SMS 9 and 4 (school), Diocese 9, Parish 9; `AudienceGroupKind` 1 Parent, 2 Student (TreatAsMinor), 3 School Staff, 4 Volunteer, 5 School Administrator, 6 Diocese Staff, 7 Parish Staff; `AudienceGroupRole` (GroupKindId, ProductId, RoleId).
   - `004_JobPortal_Account.sql`: one account per CFR person and place (UX CFRUserId, UnitKind, UnitId), SourceId = CFRUserDetailId, no password, no vicariate.
   - `005_JobPortal_AccountFunctions.sql`: `fn_UnitLicensed`, `fn_AccountCurrent`, `fn_SeekerAccount`, `fn_AccountUnderAge`, `fn_AccountGroup`, `fn_PosterUnit`, `fn_UnitPosterAccount` (same names and shapes as before).
   - `006_JobPortal_Account_Manage.sql`: ActionId 1 sync by `@CfrUserId` (the CFR launch result), 2 get one, 3 the person's accounts.
   - **Project manager decision 2026-12-18 (script 007, CFRPortal, applied on dev twice):** every CFR user may open the Job Portal and look for jobs, like Support Center (`ProductAccess` 3 -> 4; `LicenceType` stays 2, bought, so CFR keeps recording sales, payment and expiry); only a place that bought it may post, each place for itself (a diocese purchase does not let its parishes post); who sees a job follows the place hierarchy, not the purchase (a member of a parish that did not buy sees its diocese's jobs: C2). Checked on dev: all 66 Diocese, 2 Parish and 187 SMS users can open it.
   - Rules settled here: **a poster needs a live Job Portal licence on its place** (else it signs in as a Job Seeker; the licence is read live, so a purchase or an expiry takes effect at once); **any CFR user may be a Job Seeker** at each of their places (the CFR hub decides who may open the product); a student with no CFR date of birth counts as under 18.
   - **Backend part waits for the connection switch (end of C4):** `IAuthenticationRepository` and `AccountResult` move to `@CfrUserId` and the new columns (CFRUserId, ProductId, UnitKind, UnitId; Vicariate removed), the password sign-in, forgot and reset endpoints and pages go, and the `optionccom_ed` read goes.
3. **C2 Places and hiring units**: place kinds 0/1/3/4, `fn_VisibleJob`, `fn_PosterUnit`, `fn_PosterHiringUnit`, `fn_AudiencePlaceAllowed`, the place picker; the job form's Who Can See It step (no deanery, School added).
4. **C3 Groups**: role kinds from (ProductId, RoleId).
5. **C4 The rest**: jobs, application forms, applications, profiles, resumes, alerts, invitations, talent search, reports, dashboards re-created against the new account and place keys (logic unchanged).
6. **C5 Proof**: every script applied twice on the dev `CFRSaaSApps`; db tests and the e2e scripts re-pointed; `dotnet test`; `npm run check`; a CFRSaaSApps all-in-one script for pilot.

## 5. Open questions

| # | Question | Blocks |
|---|---|---|
| C-Q1 | Settled 2026-12-17 (owner: add a new product): script 001, sold per organization (ProductAccess 3, `lic.OrganizationProduct`). The Staging and Live URLs follow the OptionC Parish host pattern and are to be confirmed. | - |
| C-Q2 | **Settled 2026-12-17 (owner: go ahead with the proposal), scripts 003 to 006.** Was: which (product, role) pairs may post jobs (proposal: SMS 9 Administrator and 4 Staff, Diocese 9, Parish 9) and which form the groups (proposal: one group per SMS role: Parent, Student, Staff, Volunteer, Administrator; plus Diocese Staff and Parish Staff). | posters (C1), groups (C3) |
| C-Q3 | Settled 2026-12-17 (owner: use a separate schema): schema created on dev; pilot and live get it from the CFRSaaSApps all-in-one script. | - |
| C-Q4 | The launch API client: CFR adds a `sec.ApiClient` row for the Job Portal (for example `job-portal-client`); its secret goes into the API's user secrets / environment, never a file. | the CFR launch (C1) |

## 6. Progress and test results (2026-12-18)

- **Database (dev CFRSaaSApps):** scripts 001 to 014 applied, each twice. `014_JobPortal_Fixes_JobLeaseSchoolAudience.sql` seeds the `JobLease` row `JobPortalWorker` (it was missing, so the alert run answered -12) and gives a new school job its own school as the default audience (`usp_Job_Manage` 1).
- **Backend:** the API's `ConnectionStrings:ConnString` points at `CFRSaaSApps` in every environment (no second setting; `EdConnString` and `PasswordReset` removed). The sign-in is the CFR launch only, synced by `CfrUserId` (`usp_Account_Manage` 1). `SignIn`, `ForgotPassword` and `ResetPassword` are removed. `AccountResult` carries CfrUserId, ProductId, UnitKind and UnitId (Vicariate and SourceKind removed). The enums are AudienceKind 0/1/3/4, HiringKind 1 to 3, ProfileBadgeKind 1 to 7 (the groups) and PlaceMatch 2 = own school. The validators use `AudienceLimits.PlaceKinds`.
- **Frontend (job-portal):**
  - The sign-in page now only sends the person to CFR; the Forgot Password and Reset Password pages and routes are removed.
  - Deanery is replaced by School in every place picker, label and validator.
  - The hiring kind Institution is removed, and Organization is shown as School.
  - The Jobs for You place reason 2 reads "Your School".
  - Poster role 4 is "School Poster".
- **Tests:**

  | Check | Result |
  |---|---|
  | `dotnet build CatholicConnect.slnx --no-incremental` | 0 errors, 0 warnings |
  | `dotnet test` (JobPortal) | API.Tests 759 and Application.Tests 579 passed, 0 failed |
  | `npm run check` (job-portal) | passed with 0 warnings |
  | `Source/Tests/Database/JobPortal/phase-11-cfrsaasapps/db-test-jp11-visibility.sql` | 18 of 18 cases pass, rolled back. Covers the PM rule: a member of an unlicensed parish sees its diocese's job, and the unlicensed parish's poster is refused. |
  | `db-test-jp11-smoke.sql` | 41 procedure calls, 0 errors, rolled back |
  | `Source/Tests/E2E/JobPortal/phase-11-cfrsaasapps/e2e-jp11.ps1` | 11 of 11 pass against the API on :5090 and dev CFRSaaSApps; test rows removed |

  The e2e cases:
  - The password endpoints answer 404.
  - An anonymous call answers 401.
  - A launch is refused with a message and no token. On dev, CFR is out of reach, so the answer is 500.
  - A student is a seeker of its school and can use the seeker pages, the school places among them; it gets 403 on the poster pages.
  - The staff of an unlicensed parish stays a seeker and gets 403.
  - The administrator of a licensed school is a School Poster whose picker offers its own school only.
- **Pilot scripts:** two files in `Source/Database/CFRSaaSApps/JobPortal/Combined/`, generated from the numbered scripts.

  | File | Run on | Scripts |
  |---|---|---|
  | `JobPortal_CFRPortal_Setup.sql` | CFRPortal, first | 001, 007 |
  | `JobPortal_CFRSaaSApps_Setup.sql` | CFRSaaSApps, second | 002-006, 008-014 |

  Each file refuses to run on another database. Both were re-applied on dev: EXIT 0.
- **Open:**
  - C-Q4: the CFR `sec.ApiClient` row for the launch, with the CfrSync secret in user secrets or the environment. The real launch is not tested until then.
  - The Staging and Live URLs.


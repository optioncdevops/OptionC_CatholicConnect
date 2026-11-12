# Diocese Portal migration (legacy CHMS -> Catholic Connect)

The migration of the old **Diocese Portal** (`D:\Project\CHMS_SRC`, app `Frontend/optionc-diocese` + `Backend/OptionC_CHMS`) into the Diocese service of this repository (`Source/Backend/src/Services/Diocese`, `Source/Frontend/diocese`, schema `Diocese` and shared `dbo` objects in `Source/Database/2.Script`). The old application defines **what** must work; the skills in `.claude/skills` and the existing code define **how** it is built.

| Document | What it holds |
|---|---|
| this file | sources, decisions, legacy facts that shape the design, process, phases, risks |
| [`MAPPING.md`](MAPPING.md) | the migration checklist: every old page -> old API -> old database object -> new page -> new API -> new database object, with permission, status, build, test and notes |
| [`Inventory/`](Inventory) | the legacy analysis, page by page: fields, validations, grids, actions, API calls, backend rules, procedure behaviour, permissions, defects (A dashboard and profile, B members, C ministries, D authentication, menus, administration, reports) |

## 1. Sources analysed (2026-11-09)

| Source | How it was analysed |
|---|---|
| Old frontend `optionc-diocese` (React 18, Redux, 454 files) | source read page by page; every `"/Controller/Action"` literal extracted (161 literals, 158 real endpoints); static analysis with REA (`rea-agents analyze-javascript-application`): 46 endpoints and 36 browser-storage keys found, all already in the source extraction |
| Old backend `OptionC_CHMS` (.NET 10, ADO.NET/Dapper over procedures) | 552 actions mapped controller -> service -> repository -> `StroredProc` constant -> procedure; the 158 endpoints of the portal resolve to 136 procedures |
| Old database `optionccom_chms` (connection from the old `appsettings.json`, read only) | definitions of the 136 procedures, their dependencies, the 83 tables they use (columns, keys, indexes, foreign keys, row counts) and the 4 triggers of `dbo.UserDetails`. A near-identical copy of the database is on the development server and is used for old-versus-new comparisons |
| New database `optionccom_parish` (development server; the connection string is in the Diocese API user-secrets) | empty at the start: no table, procedure or service schema |

REA was used where static source reading is weakest (JavaScript call sites and browser storage). The backend was analysed from source, because the compiled assemblies add nothing the source does not show.

## 2. Decisions

| # | Topic | Decision | By |
|---|---|---|---|
| D1 | Token issuing | The **Diocese service issues the JWT** for diocese users: `JwtTokenGenerator` in the Diocese API project (implementation, reads `JWTSetting`), `IJwtTokenGenerator` in the Diocese Application project (contract). Same key, issuer and audience as every service, so the other services accept the token | owner |
| D2 | Table ownership | Master data every service needs is created in **`dbo`** (diocese, vicariate, parish, user account, roles and user roles, countries, states and similar lists); everything only the Diocese portal uses is created in the **`Diocese`** schema (settings, menu features and rights, announcements, bishop messages, councils, commissions, communities, associations, institutes, minutes of meeting, programs, priest history, imports) | owner |
| D3 | Existing data | **Start empty**: no legacy rows are copied. The first administrator is created with the one-time script in `Source/Database/1.GoLiveScript` | owner |
| D4 | Integrations | Left as now, implemented later: the EDV / SSO user sync (legacy triggers on `dbo.UserDetails`), Google Calendar, the Evangelizo daily gospel, saint of the day, Acutis auto-login | owner |
| D5 | Keys | `int IDENTITY` primary keys (the legacy keys are `int`; `UserContextData.UserId` is `int`) | default taken, change on request |
| D6 | Common columns | `CreatedBy`, `CreatedAt`, `UpdatedBy`, `UpdatedAt` (`datetime2`, UTC, set on the server), `IsDeleted` soft delete where the legacy screen deletes | default taken |
| D7 | Passwords | **Revised 2026-11-10 by the owner:** administrators must be able to read a user's password, so passwords are encrypted in SQL Server (AES-256 `PasswordKey`, `2.Script/042_dbo_PasswordEncryption.sql`), checked by the procedures (`dbo.fn_PasswordMatches`) and readable by an administrator with `dbo.fn_PasswordDecrypt`; no hashing in C#. Accepted risk: anyone with control of the key (db_owner, sysadmin) or a copy of the database with its master key password can read every password. Until 2026-11-10 they were PBKDF2 hashes made in C#; those hashes were removed (script 049) and the accounts got new passwords. Since 2026-11-11 the password is mandatory (script 050: accounts without one got the default password, `PasswordEncrypted` NOT NULL) and the accounts table is `dbo.UserDetails`. No screen shows a password yet | owner decision |
| D8 | Scope | The diocese of every request is the `DioceseId` claim of the token (`UserContextData.DioceseId`), never a value sent by the browser | security fix |
| D9 | Permissions | The legacy model is kept (features x roles x diocese, access 1 Read/Write, 2 Read Only, 0 Deny) and **enforced on the server** as well as in the menu | security fix |
| D10 | Routes | Action routes follow the backend standard (`api/v1/{Controller}/{Action}`, ids in the query string), not the `GetById/{id}` proposal of the sample parish service | standard |
| D11 | Excel | Every Excel import, export and template uses the company package **BSoft.XlsxForge** (NuGet), behind a small shared helper in `CatholicConnect.Unified` so features never call the library directly; no GemBox, no ACE OLEDB driver | owner |

## 3. Legacy facts that shape the design

- **Size.** About 90 routes in 9 areas, 158 endpoints on 35 controllers, 136 procedures (12 with dynamic SQL, 12 with loops, 9 with `SELECT *`, 1 that pages on the server), 83 tables (no foreign keys; `dbo.Diocese` and `Diocese.Vicariate` have no primary key). Volumes are small: 12 dioceses, 15 vicariates, 67 parishes, 729 users.
- **Security.** Only 33 of the 158 endpoints carry `[Authorize]`; `PriestController`, `SettingsController`, `ParishController` and the profile password reset are explicitly anonymous. Every `DioceseId`, `UserId` and audit id comes from the browser. `[Diocese].[UserAuthentication]` signs anyone in without a password when `TransferSSOToken` holds a user id, and accepts any role the client asks for. Passwords are reversibly encrypted and some screens show them. Uploaded files sit in the public `wwwroot`. None of this is carried over (decisions D7 to D9).
- **Permissions.** The menu is data (`Diocese.ModuleFeatures` x `Diocese.ModuleRights` per role and diocese); the static `menuItems.js` of the old app is dead. The UI only disables buttons for Read Only and nothing is checked on the server.
- **Hidden integrations.** Triggers on `dbo.UserDetails` copy every user change into the EcoSystem and SSO databases (single-row logic). Deferred by D4.
- **Broken in the legacy system** (each one is listed in `MAPPING.md` with the decision taken): seminarians are saved with role 35, which does not exist, so they never list; the parish list delete never reaches the server; the vicariate start date is never saved; the vicar-forane template check has `DioceseId=1` hard-coded; `[Parish].[SaveCouncilMembers]` and `[Content].[GetCHMSSaintofTheDay]` are missing from the database; staff save swaps state and country and erases the photo on edit; several pages crash (`new date()`, missing imports).
- **Lists.** All lists are loaded whole and paged in the browser. The new lists page, sort and search in SQL (backend 0.28, frontend F-14).

## 4. Process (per module)

Analyse (inventory) -> map (`MAPPING.md`) -> check the skills and the shared code -> design the tables and procedures -> script in `Source/Database/2.Script` and apply to the development database -> backend (constants, DTOs, repository, service, validator, controller, tests) -> frontend (types, service, mock, hooks, pages, routes, menu) -> `dotnet build` (0 warnings), `dotnet test`, `npm run check` -> compare with the legacy behaviour on the development copy -> update `MAPPING.md` and the architecture notes.

## 5. Phases

| Phase | Content | State |
|---|---|---|
| 0 | Foundation: schemas, shared master tables, roles, users, menu features and rights, sign-in with JWT, server-side permission check, user context from the token, grouped and permission-driven sidebar | tested on development (2026-11-09); forgot / reset password moves to phase 5 |
| 1 | Church profile: Diocese details, Vicariates (list, add, edit, delete) | tested on development (2026-11-09); vicariate import and the parish grid of the vicariate move to phase 2 |
| 2 | Church profile: General Settings, Parishes, Mission Parishes, Parish profile, Vicariate and Parish import | not started |
| 3 | Members: Pastors, Religious Men, Religious Women, Seminarians, Staff (+ import), Pastor Transfer | not started |
| 4 | Ministries: Council, Commissions, Communities, Associations (+ process), Institutes, Programs, Activities, Minutes of Meeting, Groups | not started |
| 5 | Administration: User Rights, User Roles, Announcements, Bishop's Message, Data Acquisition, Support Data, User Profile, password reset by mail | not started |
| 6 | Dashboard and reports: dashboard, sacramental reports, directory, institute report, pastor transfer report, custom reports, print and export | not started; the sacramental reports need the Parish service's sacrament registers |
| later | Integrations of D4 | deferred |

## 6. Development environment

- Database: `optionccom_parish` on the development server; the connection string is in the Diocese API user-secrets.
- First diocese and administrator: created with `Source/Database/1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql` (fictional "Development Diocese", `admin@dev.catholicconnect.local`); a fictional pastor account `pastor@dev.catholicconnect.local` (no password) exists to choose a vicar. Give the administrator a password of your own with `dbo.usp_Password_Encrypt` and an `UPDATE` of `dbo.UserDetails.PasswordEncrypted` (`Source/Database/README.md`, rule 10), or sign in and use Change Password.
- Run: `dotnet run` the Diocese API (5083) and the gateway (5080), then in `Source/Frontend/diocese` set `VITE_DATA_SOURCE=api` (for example in `.env.development.local`) and `npm run dev` (5183).

## 7. Risks and open dependencies

1. **Sacramental reports** read baptism, eucharist, confirmation, matrimony, anointing and funeral registers that belong to the Parish portal, which is not migrated. They stay Blocked until those tables exist (Parish service).
2. **Shared user records.** Priests, religious and staff are `dbo` user accounts also used by the Parish portal; the Parish migration must reuse `dbo.UserDetails`, not create its own.
3. **Mail is off** (`SMTPMailConfig:SendMailFlag = 0`), so the password reset mail of phase 5 needs SMTP values from the environment.
4. **Audit log database.** `AuditLogDB` still points at the committed Development default; set it in user-secrets to get the audit tables.
5. **Excel import** in the legacy app uses GemBox (licensed) and the ACE OLEDB driver (Windows only). Settled by D11: BSoft.XlsxForge; the vicariate and parish imports (phase 2) are the first users.
6. **Connection secret.** The development connection string is kept in the Diocese API user-secrets (`dotnet user-secrets`, UserSecretsId in the project file), never in a committed file.

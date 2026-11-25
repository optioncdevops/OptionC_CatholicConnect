# Phase RC6 - Congregation portal: foundation (backend and Acutis onboarding)

State: **Closed** 2026-11-20 (the owner click-through T22 is the owner's review) | Depends on: RC0 (master, provinces, presences), RC1 (houses), RC2 (members), RC4 (residence assignments, absences) | Legacy pages: none (new module, option C) | New objects: 2 tables, 1 column, 4 procedures (one with a second version), 15 Diocese portal routes, 5 ParishAcutis routes, 1 tab in `parish-acutis` | Worktree `D:\Nelson\Official\wt-rc6`, branch `rc6-portal` (built in parallel with RC5; script numbers 350 to 369 reserved for RC6)

Design reference: `Doc/Migration/ReligiousCongregation/README.md` section 10 (decisions RC14 to RC20), 10.1 (owner answers), 10.2 (portal API contract); `Doc/Migration/ReligiousCongregation/PORTAL-FRONTEND-SHAPES.md` (main folder, written from the finished `congregation` app) items 1, 2, 3 and 11. The `congregation` app itself is built by another agent in the main folder (not part of this phase folder's work).

## 1. Scope (items)

| Id | New page | New API | New DB | State |
|---|---|---|---|---|
| RC6.1 | - | - | `dbo.UserDetails.HasCongregationPortalAccess` (350); `dbo.CongregationUser`, `dbo.CongregationPasswordReset` (351) | Built |
| RC6.2 | (portal app: sign-in, forgot / reset, My Profile) | Diocese `CongregationAuthentication/SignIn`, `ForgotPassword`, `ResetPassword`, `GetProfile`, `ChangePassword`; scheme `Congregation` | `dbo.usp_CongregationAuthentication_Manage`, `dbo.usp_CongregationPasswordReset_Manage` (352, v2 355) | Built |
| RC6.3 | (portal Dashboard, Dioceses, house picker) | `PortalDashboard/GetDashboard`, `PortalPresence/GetPresences`, `GetPresence`, `PortalHouse/GetHouseOptions` | `dbo.usp_CongregationPortal_Manage` (354) | Built |
| RC6.4 | (portal Users) | `PortalUser/GetUsers`, `GetUser`, `SaveUser`, `UpdateUser`, `DeactivateUser`, `ResetUserPassword` (Provincial only) | `dbo.usp_CongregationUser_Manage` (353) | Built |
| RC6.5 | `parish-acutis` congregation form: Users tab (Add Provincial, Edit, Reset Password, Deactivate) | ParishAcutis `CongregationUser/GetUsers`, `SaveUser`, `UpdateUser`, `DeactivateUser`, `ResetUserPassword` (feature 10) | same procedure (353) | Built |
| RC6.6 | - | `UserContextData` + `SessionField`: `CongregationId`, `ProvinceId`, `HouseId`, `PortalRole` (Unified, additive) | - | Built |

## 2. Design

### 2.1 Scripts

| Script | Content |
|---|---|
| `350_dbo_UserDetails_CongregationPortalAccess.sql` | flag column, default 0 (the Parish / Event pattern) |
| `351_dbo_CongregationUser.sql` | `dbo.CongregationUser` (UX UserId; PortalRole 1 / 2; CHECK house only and always for a Local Superior; IsActive; LastSignInAt) and `dbo.CongregationPasswordReset` (hash, expiry, used) |
| `352_dbo_CongregationAuthentication.sql` | authentication procedure (1 account by e-mail or id with PasswordMatches, 2 record sign-in, 3 change password) and reset procedure (1 token for an e-mail with the rate limit, 2 reset) |
| `353_dbo_CongregationUser_Manage.sql` | 1 insert, 2 update, 3 deactivate, 4 get, 5 list, 6 reset password; codes -1 congregation, -2 e-mail used, -3 province, -4 house, 0 not found |
| `354_dbo_CongregationPortal_Manage.sql` | 1 dashboard, 2 presence list, 3 presence get, 4 house options (house types, houses in scope, 20 parishes of the presence's diocese) |
| `355_dbo_CongregationPasswordReset_Manage_V2.sql` | from the db test: a refused token commits its empty transaction instead of ROLLBACK (which ended the caller's transaction) |

### 2.2 Rules

- An account is a `dbo.UserDetails` row (PrimaryRoleId 8 for a men's congregation, 9 for a women's; no diocese, no parish; `HasCongregationPortalAccess` 1) plus its `dbo.CongregationUser` row. The e-mail is unique among all accounts (409). A staff account cannot sign in to the portal and the reverse (the flags).
- Provincial: a congregation with active provinces needs one of them (422); without provinces, none (whole congregation). Local Superior: a house of a presence of the congregation, inside the Provincial's province (422); the row copies the presence's province.
- Scope (RC17) always from the token: Provincial = congregation (+ province); Local Superior = the presence of the house, the house, its current residents (open residence assignment).
- Every portal request re-reads the account (`CongregationAccessFilter`, backend 0.21): inactive -> 401; role / congregation / province / house changed since the token -> 401 "Your Access Has Changed. Please Sign In Again."; a Local Superior on a Provincial action -> 403 "Only A Provincial May Perform This Action.".
- Invite (portal `SaveUser`) and Provincial reset: a random password nobody knows and a 32-byte one-time token (only its SHA-256 hash stored, 7 days), mailed to `CongregationPasswordReset:ResetUrl` + `?token=`; mail is off in Development (logged). Forgot password: the Diocese limits (30 minutes, 3 per 15 minutes), neutral answer.
- Acutis onboarding: the administrator types the starting password (mail is off), and can reset it with a typed password; it manages every account of the congregation (no portal scope).
- Dashboard (portal): DioceseCount (active presences), HouseCount (active houses), MemberCount (status 1 to 5; Local Superior: current residents), InFormationCount (the RC3 rule), AwayNowCount, OverdueCount (open absence past its expected return), PendingApprovalCount 0 until RC8. "Today" is the database server's date (RC4).

### 2.3 Endpoints and shapes (the `congregation` app matches them)

See TEST.md section "Implemented shapes" and the build report. Differences from 10.2 / PORTAL-FRONTEND-SHAPES: the sign-in answer also carries `expiresAt`; the `houses` of `GetHouseOptions` also carry `presenceId` and `dioceseName`; user rows also carry `provinceId`, `provinceName`, `presenceId`; PortalHouse has only `GetHouseOptions` in RC6.

## 3. Work breakdown

- [x] Phase folder, RC6 In Progress; remote branches checked for 350 to 369 (free)
- [x] Scripts 350 to 355 applied twice; db-test 67 / 67 (+ printed lists, unknown ActionIds); db-plan at 100,000 members
- [x] Unified: SessionField + UserContextData congregation claims, tests
- [x] Diocese API: Congregation scheme, token generator, access filter, 5 controllers (15 routes), validators, services, repositories, Params / StoredProcedure, catalog, Swagger docs, settings, tests (controllers, validators, security both ways, services)
- [x] ParishAcutis: CongregationUser controller (5 routes), service, repository, validators, catalog, Swagger docs, tests
- [x] parish-acutis: Users tab; `npm ci` + `npm run check`
- [x] e2e-rc6 58 / 58 (Diocese API :5093, ParishAcutis :5091); regression e2e-rc4 29 / 29, e2e-rc0 31 / 31, e2e-rc0-diocese 30 / 30
- [x] Notes (BUILD-BRIEF section 6, Platform backend.md 2.5), module README "Built in RC6"
- [x] TEST.md, LOG.md, PHASES.md RC6 row; commit on `rc6-portal`

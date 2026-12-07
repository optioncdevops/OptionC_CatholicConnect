# Phase IN2 - Institution service and portal foundation

State: **Built** (2026-12-02; backend, database, security fixes and the `institution` app built; nothing applied to a database; owner review pending) | Depends on: IN0 (register, `dbo.InstitutionStaff.IsPortalAdmin`), IN1 (`dbo.usp_Institution_Manage` v2, script 635) | Design: `Doc/Migration/Institution/README.md` decisions IN2, IN8, IN9, IN10, IN13, IN15, IN19, IN20, IN21, sections 5.3, 6, 7, 8, 9 | New objects (planned): 1 column, 5 tables, 6 procedures + 1 new version, 1 service (3 projects, 2 test projects), 3 controllers with 11 endpoints, 1 app (next helper)

The ninth service `CatholicConnect.Institution` (port 5089, gateway `/institution`) with the portal's own sign-in, built like the Congregation portal (RC6 to RC10): its own token audience, the account in `dbo.UserDetails` with a portal flag, a one-time token table, the menu and rights from the database checked on every request. The institution is chosen before the portal opens (IN19): the CFR launch names it, a direct sign-in with more than one institution shows Choose Your Institution. The first Admin named on the owner's create form (IN0 staff row with `IsPortalAdmin = 1`) gets the account and the invitation when the institution is created (IN8).

## 1. Scope (items)

| Id | Item | Pages (app `institution`, next helper) | API (Institution service unless named) | DB | State |
|---|---|---|---|---|---|
| IN2-1 | The ninth service: 3 projects, 2 test projects, solution entries, gateway route `/institution` in the four gateway files, Swagger document `Institution`, port 5089, settings, launch profiles; own audience `CatholicConnect.Clients.Institution` | - | skeleton feature `Institution` (filled in IN3: Institution Profile) | schema `Institution` exists (621) | Built |
| IN2-2 | Accounts: one account per e-mail (IN19), a row per institution, role 1 Institution Admin / 2 Staff, IsActive, staff row it comes from | - | - | `dbo.UserDetails.HasInstitutionPortalAccess` (654), `Institution.InstitutionUser`, `Institution.PasswordReset` (655) | Built |
| IN2-3 | Menu and rights (IN9): features, the default right of each role, the access the Admin gives a staff member per module (View / Manage) | sidebar from the session menu | `Menu/GetMenu`, the menu in the sign-in and session answers, `FeatureAccess` filter for every later feature | `Institution.ModuleFeature`, `ModuleRight`, `UserModuleAccess` + seed (656), `Institution.usp_ModuleRight_Manage` (657) | Built |
| IN2-4 | Sign-in with e-mail and password; Choose Your Institution when the account has more than one (IN19); the token carries the chosen institution | Sign In, Choose Your Institution | `Authentication/SignIn`, `GetInstitutions`, `SelectInstitution`, `GetSession` | `Institution.usp_Authentication_Manage` (658) | Built |
| IN2-5 | CFR launch by the proved e-mail and the institution id of the launch (IN19, mirrors 605) | CFR launch `/sso/authorization` | `Authentication/AuthenticateLaunch` | 658 action 6 | Built (CFR side is another developer's, IN13) |
| IN2-6 | Forgot password, set password with the one-time token (invite and forgot use the same page `/set-password?token=`) | Forgot Password, Set Password | `Authentication/ForgotPassword`, `SetPassword` | `Institution.usp_PasswordReset_Manage` (659) | Built |
| IN2-7 | Change Password and My Profile (IN20) | Change Password, My Profile | `Authentication/ChangePassword`, `Profile/GetProfile`, `Profile/UpdateProfile` | 658 action 5, `Institution.usp_Profile_Manage` (660) | Built |
| IN2-8 | Invitation of the IN0 Admin when the Diocese, Parish or Congregation portal creates an institution with an Admin (IN8): account created or reused (IN19), InstitutionUser row, `InstitutionStaff.AccountUserId`, set-password token, mail through `MailContents` (off by `SendMailFlag 0`) | - | DPCommon `InstitutionService.AddAsync` -> `InstitutionInvitationService` | `Institution.usp_Invitation_Manage` (661) | Built |
| IN2-9 | Closing or deleting an institution switches all its logins off in the same transaction (IN21); reopening does not switch them on | - | none (owner pages of IN0 / IN1) | `dbo.usp_Institution_Manage` v3 (662) | Built |
| IN2-10 | The `institution` app (F-15 set): pages of IN2-4 to IN2-7, placeholder pages for the menu entries of IN3 / IN5 | all of the above | - | - | Built (not run against the API) |

## 2. Design

### 2.1 Decisions taken in this phase (copy of the Congregation portal; section 9 proposals where the README leaves something open)

| # | Decision | Why |
|---|---|---|
| D1 | **Own token audience** `CatholicConnect.Clients.Institution` (the shared audience plus `.Institution`); the host refuses to start without it (`InstitutionAudience`, as `CongregationAudience`). Staff tokens are refused by this service and its tokens by every other service. | Congregation RC10 pattern; institution staff must see only their institution. |
| D2 | **Accounts in `dbo.UserDetails`** with `HasInstitutionPortalAccess` (README 5.3); a new account has no diocese, no parish, `PrimaryRoleId` 7 Staff and no other portal flag, so it opens no staff portal. An e-mail that already has a live account gets the flag on that account and no second account (IN19). | One e-mail is one account. |
| D3 | **One row per account and institution** in `Institution.InstitutionUser` (unique `UserId, InstitutionId`), `PortalRole` 1 Institution Admin / 2 Staff, `IsActive`, `StaffId`, `LastSignInAt`. A person may sign in only when the account is live, active, not locked, has the flag and holds at least one active row of a live, active, open institution. | IN19, IN21. |
| D4 | **The institution in the token**: claims `UserId`, `UserName`, `Email`, `FirstName`, `LastName`, `InstitutionId`, `PortalRole`. A sign-in of an account with several institutions answers a **choice token** (`InstitutionId` 0, `PortalRole` 0) plus the list; `SelectInstitution` issues the real token. Every guarded action needs `InstitutionId` > 0 and re-reads the row (role, active) from the database; a token whose role no longer matches answers 401 "Your Access Has Changed. Please Sign In Again.". | IN19: chosen before the portal opens; "every request is checked against it". |
| D5 | **`UserContextData.InstitutionId`** (new member, claim `SessionField.InstitutionId`); `PortalRole` is reused (its comment now names both portals). `OrganizationId` is the Donor organisation and did not fit. | Rule 0.9: one current-user class. |
| D6 | **Rights** (IN9): `Institution.ModuleRight` holds the default of each role (`InstitutionId` NULL) or an institution's own row; `Institution.UserModuleAccess` holds what the Admin gives one staff member (`CanView`, `CanManage`, Manage includes View) on a feature marked `IsGrantable`. Effective right = the better of the two (1 Read/Write, 2 Read Only, 0 Deny). Admin: Read/Write everywhere. Staff: My Profile, Change Password and the My Account header only. GET needs 1 or 2, any other verb 1. The Access tab that writes `UserModuleAccess` is IN3. | README 9 open item 1 settled (PL 2026-11-26). |
| D7 | **Menu** (README 9 proposal, task list): 1 Dashboard `/`, 9 header Institution, 2 Institution Profile `/institution-profile`, 3 Staff `/staff`, 4 Documents `/documents`, 5 Job Roles `/job-roles`, 6 Compliance Renewals `/compliance-renewals`, 10 header My Account, 7 My Profile `/profile`, 8 Change Password `/change-password`. Entries 2 to 6 are placeholders until IN3 / IN5 build their pages; all active. | Section 9 item 2 plus IN32 and IN29. |
| D8 | **One token table** `Institution.PasswordReset` for the invite and forgot password (SHA-256 of a 32-byte token made in C#, the token never stored; forgot: 30 minutes, 3 per 15 minutes; invite: 7 days). A separate table, so an institution token can never reset a staff or congregation password. Passwords only in SQL Server (`dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`). | Congregation pattern; DB README rules 9 to 11. |
| D9 | **Invitation trigger in DPCommon**: after `dbo.usp_Institution_Manage` action 1 commits, `InstitutionService.AddAsync` calls the new `IInstitutionInvitationService.InviteAsync(institutionId)`, which runs `Institution.usp_Invitation_Manage` action 1 (the shared database) and mails through `ISmtpMailService` with new `MailContents.InstitutionInvitation` / `InstitutionAccessGranted`. A failed invitation is logged and never undoes the institution or changes the "Saved Successfully." answer. The links come from the typed setting `InstitutionPortal` (`SetPasswordUrl`, `SignInUrl`) in every host that sends the mail (Diocese, Parish, Congregation, Institution). | Layering: the owner portals stay the only writers of the register; no service-to-service call. |
| D10 | **An existing account invited** gets the access mail with the sign-in link and no token (its password is not touched); a new account gets the set-password link valid 7 days. | IN19; the Forgot Password page covers an account that does not know its password. |
| D11 | **CFR launch** (IN19, mirror of 605): CFR proves the e-mail; the account is the one live account with that e-mail and the flag. The launch body carries `entityId` (the institution the person clicked in the CFR hub); the account must hold an active row for it (else 403). No `entityId`: one institution goes straight in, several answer the choice token. The CFR client and its settings come from DPCommon (`AddDPCfrLaunchSetup`, sections `CfrSync` / `CfrLaunch`), empty until the CFR developer supplies the client (IN13): a launch then answers 500 (logged). | The Institution Application project references `DPCommon.Application` (as Congregation does) for the CFR client and, from IN3, the shared register. |
| D12 | **IN21 in a new version** `662_dbo_Institution_Manage_PortalLogins.sql` (v3) instead of editing 635 in place: the table it writes (655) is created after 635, so a v3 after it keeps the run order valid. Close (action 8) and delete (action 3) set `IsActive = 0` on every `Institution.InstitutionUser` row of the institution in the same transaction; reopen (9) does not. | Run order. |
| D13 | **Rate limit** on the anonymous credential endpoints (SignIn, AuthenticateLaunch, ForgotPassword, SetPassword): 20 calls per client address per 60 s (`InstitutionRateLimit`, the Parish / Donor pattern). | Security checklist 1. |
| D14 | **Dev port of the app 5189** (scaffold rule: API port + 100) in the dev links; the README section 7 says 5188: to settle (reported). | Conflict reported, not chosen silently. |
| D15 | **The live link decides the sign-in** (security review, 2026-12-02): 658 actions 1 and 6 find an account only when it holds an active `InstitutionUser` row of a live, active, open institution (the rule of action 2 and of 659); otherwise exactly the unknown e-mail answer. An unknown e-mail does the same `dbo.fn_PasswordMatches` work (572 pattern). The flag `HasInstitutionPortalAccess` stays a first filter and is cleared, set-based and in the same transaction, wherever the last active row of an account is switched off (662 close / delete, 661 revoke / replace). | Finding: an adopted account kept the flag for ever; timing oracle on the sign-in. |
| D16 | **Short choice token**: the Choose Your Institution token (`InstitutionId` 0) lives `InstitutionPortal:ChoiceTokenMinutes` (typed setting, default 10, set in the four Institution settings files); a token of one institution keeps `JWTSetting:AccessTokenMinutes`. | Security review: the choice token only lists and opens; it needs no long life. |
| D17 | **Owner side revoke and replace of the Admin** (security review): `Institution.usp_Invitation_Manage` action 2 revokes (the current Admin rows, or one staff row: login off, unused tokens used, `AccountUserId` cleared, flag cleared when no login is left) and action 3 replaces (revoke and end the current Admin rows, add the new Admin row with the same job role; the service then runs action 1 to invite it). The owner scope is checked **inside the procedure** with the caller parameters of 635 / 662 and the same read and write rule (0 not found, -3 not owned), so the check and the write are one call with no gap. Exposed by `IInstitutionInvitationService.RevokeAdminAsync` / `ReplaceAdminAsync` and two PUT actions on the Institution controllers of the Diocese, Parish and Congregation APIs (`RevokeInstitutionAdministrator`, `ReplaceInstitutionAdministrator`; Read/Write on the Institutions feature). | Without it an owner could not take the portal back from a wrong or departed Admin. |

### 2.2 Tables

| Table | Columns | Keys and indexes |
|---|---|---|
| `dbo.UserDetails` (+) | `HasInstitutionPortalAccess bit NOT NULL DEFAULT 0` | none new (sign-in by `UX_UserDetails_Email` / PK) |
| `Institution.InstitutionUser` | Id, UserId, InstitutionId, StaffId NULL, PortalRole (1, 2), IsActive, LastSignInAt, audit | `UX_InstitutionUser_UserId_InstitutionId`, `IX_InstitutionUser_InstitutionId` (INCLUDE UserId, PortalRole, IsActive), `IX_InstitutionUser_StaffId` (filtered) |
| `Institution.PasswordReset` | Id, UserId, TokenHash char(64), ExpiresAt, UsedAt, CreatedAt | `UX_PasswordReset_TokenHash`, `IX_PasswordReset_UserId_CreatedAt` |
| `Institution.ModuleFeature` | Id, ParentId, Title, Kind (0 header, 1 item, 2 child), RoutePath, Icon, SortOrder, IsGrantable, IsActive | PK, FK self |
| `Institution.ModuleRight` | Id, InstitutionId NULL, PortalRole, FeatureId, AccessRight (0, 1, 2), audit | `UX_ModuleRight_InstitutionId_PortalRole_FeatureId`, `IX_ModuleRight_FeatureId` |
| `Institution.UserModuleAccess` | Id, InstitutionUserId, ModuleFeatureId, CanView, CanManage (CHECK Manage implies View), audit | `UX_UserModuleAccess_InstitutionUserId_ModuleFeatureId`, `IX_UserModuleAccess_ModuleFeatureId` |

### 2.3 Procedures (ActionIds)

| Procedure | Actions |
|---|---|
| `Institution.usp_ModuleRight_Manage` | 1 access right (int), 2 menu |
| `Institution.usp_Authentication_Manage` | 1 account (by id or e-mail, password checked in SQL), 2 institutions of the account, 3 account in one institution, 4 record sign-in, 5 change password, 6 find the CFR launch account |
| `Institution.usp_PasswordReset_Manage` | 1 create a token for an e-mail, 2 set the password with a token |
| `Institution.usp_Profile_Manage` | 1 get, 2 update (names) |
| `Institution.usp_Invitation_Manage` | 1 invite (the institution's portal Admin, or a given staff row for IN3), 2 revoke (owner side, D17), 3 replace the Admin (owner side, D17) |
| `dbo.usp_Institution_Manage` v3 | unchanged actions 1 to 10; 3 and 8 switch the logins off (IN21) and clear the portal flag of an account with no login left (D15) |

### 2.4 Endpoints (gateway `/institution/api/v1/{Controller}/{Action}`)

`Authentication`: `SignIn` (POST, anonymous), `AuthenticateLaunch` (POST, anonymous), `ForgotPassword` (POST, anonymous), `SetPassword` (POST, anonymous), `GetInstitutions` (GET), `SelectInstitution` (POST), `GetSession` (GET), `ChangePassword` (POST, feature 8). `Profile`: `GetProfile` (GET, feature 7), `UpdateProfile` (PUT, feature 7). `Menu`: `GetMenu` (GET). The contract (fields, codes, messages) is in `LOG.md` of this phase and in the helper's report.

## 3. Optimisations

New module, no legacy. Every read is a seek on a unique key (`UX_UserDetails_Email`, `UX_InstitutionUser_UserId_InstitutionId`, `UX_PasswordReset_TokenHash`); the menu reads at most 10 features; no list in this phase needs paging (the institutions of one account are a handful, said in the procedure header).

## 4. Work breakdown

- [x] Phase files, `PHASES.md` IN2 row In Progress
- [x] Scaffold: projects, tests, solution, gateway (4 files), `SwaggerModuleDoc` / `LogName` / `ApiActionName.Institution`, settings, launch profiles, publish profile
- [x] Database 654 to 662, check script `Source/Tests/Database/Institution/phase-2-portal-foundation/db-test-654-662-portal.sql` (rolled back, not run)
- [x] Unified: `UserContextData.InstitutionId`, `SessionField.InstitutionId`, `InstitutionPortalSetting`, `MailContents` invitation and access mails (+ tests)
- [x] Institution service: Authentication, Profile, Menu, security (audience, token, feature filter, rate limit) + tests
- [x] DPCommon invitation (repository, service, call from `InstitutionService.AddAsync`) + tests; hosts bind `InstitutionPortal`
- [x] Build 0 / 0, tests of the touched projects
- [ ] Apply 654 to 662 on a development database (twice), run the check script, plan check (owner / next session with a database)
- [x] The `institution` app (`Source/Frontend/institution`, port 5189; `npm run check` passes; not clicked through against the API)
- [x] Architecture notes and `Doc/` (2026-12-02); skill and CLAUDE.md wording waits for the owner's approval
- [x] `TEST.md` written and security review done (2026-12-02); close waits for the database run and the owner's review

## 5. Definition of done

Legacy-migration section 6 gates as they apply to a new module: scripts applied twice and the check script passing; build 0 warnings 0 errors; tests of every new controller, validator and service; security tests (anonymous refused, another institution refused, audience); `npm run check` in the app; notes updated in both places; owner review.

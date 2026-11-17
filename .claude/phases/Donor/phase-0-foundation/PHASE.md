# Phase 0 - Donor Foundation

State: Closed (2026-11-16; owner waived the 100,000-row check and delegated the click-through, `TEST.md`) | Depends on: - (copies the Parish phase 0 pattern) | Scope: donor-app sign-in, roles, session and scope, password flows, menu rights, access filter, link-share protocol, layout and menu | Items: 10 to build (rows of `Doc/Migration/Donor/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| D-A.1 | Sign-in page validates the password in the browser against a password returned by the API; universal fallback password in script. Replace... | Build | Tested |  |
| D-A.2 | `ecosystem-auth` token bypass via static configured token; hard-coded header literals and GemBox licence in source. Remove; use secrets s... | Build | Tested |  |
| D-A.5 | MVC session forgery: anonymous `SetSessionStorage` and `AutoLogin`; no `[Authorize]`, no antiforgery. | Dropped | Dropped | Session forgery action: replaced by token |
| D-A.6 | Anonymous mail relay (`SentPasswordTo*`, `ShareEventsToEmail`) and plain-password emails. | Build | Tested | Mail relay removed; mail off until SMTP supplied |
| D-A.7 | `CHMSAutoLogin` SSO: TLS validation disabled, ~30 session values including password and Zoom key/secret. | Dropped | Dropped | No CHMS link (owner 2026-11-14); its procedure no longer exists |
| D-A.8 | State-changing GET endpoints with secrets in URLs (list in section 4 item 8). | Build | Tested |  |
| D-A.9 | No authorisation/ownership checks on any `DMS_*` API (IDOR); JWT only carries Name; no role guard on super-admin actions. | Build | Tested |  |
| D-A.10 | Role model: 1 SuperAdmin / 2 Admin / 3 Donor, `RoleId 9 -> 2` remap, `HaveDMSOrgAccess`, `IsOptionCOrgEVDEnable`, per-org EMS/VMS/DMS acc... | Build | Tested |  |
| D-A.11 | Dual identity: OptionC external auth plus local non-OptionC users; `UserAuthentication`, `IsNonOptionCUser`, `ValidatePublicUser`, `Valid... | Build | Tested |  |
| D-A.13 | Forgot/reset/change password flow (`UserPasswordUpdation` ActionIds 1/3, 24 h token, strength rule: min 8 chars with number, letter, spec... | Build | Tested |  |
| D-A.14 | Organisation chooser/landing (`Check-Admin-Access`, `auto-login` redirects, SuperAdmin/Admin/Donor/VMS/EMS/eForms targets). | Build | Tested |  |
| D-A.47 | Message catalogue: all user messages are hard-coded in page JS with typos ("Falied", "Stoped", "Anually"); the API returns only Success/F... | Merged | Merged | Message catalogue in each phase |
| D-B.30 | Shared infrastructure: Framework (ConversionHelper, DataValue, ResultArgs, EnumCommand, CommonVariable, MessageCatalog), SQLServerHandler... | Merged | Merged | Shared infrastructure: replaced by existing Catholic Connect shared projects |
| D-B.31 | Authentication: login -> `ecosystem-auth` JWT (HS256, 1 h, name claim only), session keys, DMS/VMS/EMS access flags and role ids, DB-driv... | Build | Tested |  |
| D-B.32 | Mail sending: `MailService.SendMail` SMTP (Office 365), `SendMailFlag`, HTML template with "URL" button replacement; callers survey share... | Merged | Merged | Mail: existing shared mail service, off |

## 1.1 Recheck against the legacy source (2026-11-14)

The legacy code (`OptionC_CHMS/Backend/EcoSystem`) and the procedure bodies in `optionccom_catholicsoft` were read again. The main facts below were checked twice. Corrections to the rows above:

- **D-A.1:** the universal password is also on the **server**: a hard-coded `@DefaultPassword` in `dbo.UserAuthentication` and `dbo.IsNonOptionCUser` accepts any account. The sign-in reply returns the **decrypted** password. Change Password checks the current password in the browser.
- **D-A.5:** add `switch-role`, which switches to SuperAdmin with no role check.
- **D-A.7:** Dropped (no CHMS link; `dbo.GetUserDetailsbyTransferId` does not exist).
- **D-A.8, D-A.9:** the anonymous `checkexists-donor?ActionId=2` creates and **returns** a reset token, and `Update-password?UserId=&Password=` sets any user's password **with no token check**: account takeover. In `Donor.DonorRegister` the role comes from the client (posting 9 makes the caller an organisation Admin).
- **D-A.10:** `dbo.Roles` holds 1 Admin / 2 Volunteer / 3 Event Manager, **not** the Donor roles. The Donor roles (1 SuperAdmin, 2 Admin, 3 Donor) are hard-coded with no lookup table. `Donor.GetUserRoleAndAccess` works out one global role across all organisations. `IsOptionCOrgEVDEnable` is a constant; drop it. `HaveDMSOrgAccess` only hides the "In Hand" menu entry.
- **D-A.13:** the 24-hour expiry is checked, but the token is never consumed and never re-checked on update. The strength rule is **client-only**: 8 to 50 characters, upper, lower, digit and one of `!@#$%&`. `EncryptUserPassword(varchar(50))` truncates longer values. Change Password reports success even when the current password is wrong.
- **D-A.14:** the chooser lists only the organisations where the user is **Admin**. A donor never chooses; their scope is the home `UserDetails.OrgId`. The Event, Volunteer and eForms targets are dropped.
- **D-B.31 (menu):** `Donor.Menu_List` and `Donor.Org_Menu_List` have **0 rows**, and the database-driven menu is broken. The real menu is **static per role** in `_LayoutMenu.cshtml`; `_LayoutDMSMenu.cshtml` is dead. "Menu rights" therefore means a role menu plus the `HaveDMSOrgAccess` gate.
- **Link-share protocol:** D-A.12 is phase 4. Phase 0 supplies only the return-URL after sign-in (deep links to an event, a survey or a group invitation).

**Data facts (`optionccom_ed`):**
- **Users:** 571 in `dbo.UserDetails`. Roles: 1 SuperAdmin, 118 Admin, 349 Donor, 103 with none. One duplicate e-mail, so the sign-in key is not unique yet. 13 OptionC admins have no local password.
- **Passwords:** stored with `EncryptByPassPhrase` (reversible), so they can be converted to the new scheme.
- **Membership:** `dbo.UserOrganizationsAndAccess` and `Donor.Ref_DonorDetails`. 53 users are in more than one organisation, 44 membership rows are duplicates and 25 have a NULL role.
- **Licences:** 99 organisations have `IsDMSAccess = 1`, and every `DMSEndDate` is on or before 2025-04-30. The legacy sign-in switches DMS off for expired organisations, as `optionccom_catholicsoft` already shows (0 left).
- **Reset tokens:** `Access.PasswordResetRequests`.

**Missed by the item list:**
- sign-out
- token lifetime (legacy: a 30-minute session against a 1-hour JWT)
- role switch Admin ↔ Donor
- the deactivated-account message
- the return URL after sign-in
- the sign-in side effects: the licence expiry switch-off, the chat purge and setting `JoinedDate`
- public self sign-up (`validate-publicuser-email`, `donor-registration`, `ValidateUserViaEmail`, with a generated 6-character password sent by mail)
- organisation and first-Admin creation (D-A.17, deferred), which a standalone system needs

Dead or out of scope (drop): `mobileapp-user`, `DonorRegsiter` (static form), `AuthorizeEVUser`, `donor-auth`, `get-user-accessinfo`, the OptionC external sign-in and sync, the Zoom keys in the sign-in reply.

**Owner rule (2026-11-14): follow the legacy.** The points above are settled in `PHASES.md` open item 8.

## 2. Design

All objects are in **`optionccom_ed`**. Scripts go in `Source/Database/Optionccom_ed/`, numbered from `001`. Existing legacy tables are reused under the rules of `.claude/architecture/Donor/database/SKILL.md` section 1.1. The legacy behaviour is kept (owner rule "follow the legacy", `PHASES.md` open item 8), with only the security fixes of section 1.1. The pattern to copy is Parish phase 0 (`.claude/phases/Parish/phase-0-foundation`, `Source/Backend/src/Services/Parish/*/Authentication`, scripts `042`, `050`, `053` to `055`, `075` of `2.Script`).

### 2.1 Database (5 scripts)

| Script | Objects |
|---|---|
| `001_dbo_PasswordEncryption.sql` | Copy of `2.Script/042` for this database: the database master key (password from the environment variable `DbMasterKeyPassword`, kept in the Donor API's user-secrets as `Database:DbMasterKeyPassword` so the owner can move it to the vault), `PasswordCertificate`, the AES-256 `PasswordKey`, `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt`. Plus `dbo.UserDetails.PasswordEncrypted varbinary(512) NULL` (guarded ADD) |
| `002_dbo_UserDetails_PasswordConvert.sql` | Fills `PasswordEncrypted` for every row where it is NULL. A row with a legacy `Password` gets its own password, decrypted with the existing legacy `dbo.DecryptUserPassword`, so no passphrase appears in the script. A row without one gets the environment variable `DefaultUserPassword`, as in `2.Script/050`. The legacy `Password` column is left in place (rule 1.1.2). Adds `IX_UserDetails_Email` (non-unique: one legacy e-mail appears twice), with the key columns the sign-in reads in INCLUDE. Re-runnable: it touches only NULL rows |
| `003_Donor_Menu.sql` | Seeds the **reused** `Donor.Menu_List` (0 rows today) with the static legacy menu of `_LayoutMenu.cshtml`, one set of rows per role (1 SuperAdmin, 2 Admin, 3 Donor): `Menu_Name` (Title Case), `Routing` (the new route path), `M_P_Id` (parent), `Menu_Id` (sort), `Icons` (lucide icon name), `IsDeleted = 0`, `Live_Flag = 1`. The legacy ids are kept where they exist; a `MERGE` on (`RoleId`, `Menu_Id`) makes it re-runnable. `Donor.Org_Menu_List` is not used: the legacy has no per-organisation menu data |
| `004_Access_PasswordReset.sql` | Reuses `Access.PasswordResetRequests` and adds guarded columns `TokenHash char(64) NULL`, `ExpiresAt datetime NULL`, `UsedAt datetime NULL`, plus `UX_PasswordResetRequests_TokenHash` (filtered on NOT NULL) and `IX_PasswordResetRequests_UserID_Inserted`. The legacy rows stay. New rows store only the SHA-256 hash of the token and a NEWID in `PasswordResetRequestID`. Procedure `Donor.usp_PasswordReset_Manage`, ActionIds 1 to 3 as `2.Script/075`: 1 create (24-hour expiry as in the legacy, earlier tokens invalidated, rate limit), 2 read, 3 reset (consumes the token once, encrypts with `dbo.usp_Password_Encrypt`). Only users that are not deleted and may sign in |
| `005_Donor_Authentication.sql` | `Donor.usp_Authentication_GetUser`, `Donor.usp_Authentication_GetAccess`, `Donor.usp_Authentication_ChangePassword`, `Donor.usp_Registration_Manage` (below) |

**Sign-in and access rules (from `dbo.UserAuthentication`, `Donor.GetUserRoleAndAccess`, `dbo.SelectAdminRoleInMultipleOrganization`, `dbo.UserOrganizationsAndAccess`; legacy kept, security fixes in bold)**
- An account can sign in when it is not deleted, its `PasswordEncrypted` matches (**checked in SQL Server; no default password, no bypass; the same answer for an unknown e-mail and a wrong password**), and it has at least one active membership.
- **Memberships** are the home organisation (`dbo.UserDetails.OrgId`, `DMSRoleId`, `IsDMSAccess`) plus `Donor.Ref_DonorDetails` (`OrgId`, `DMSRoleId`, `IsDMSAccess`, `IsDeleted = 0`). Volunteer and EMS rows are ignored.
- **Licence:** an organisation is active when `dbo.Organizations.IsDMSAccess = 1` and today is between `DMSStartDate` and `DMSEndDate`. This is **read at sign-in and on every call**; the legacy update of the flags at sign-in is not done.
- **Role:** as the legacy global role. 1 SuperAdmin if any membership has 1; else 2 Admin if any active membership has 2; else 3 Donor. A user with all access flags off gets "Your Account Has Been Deactivated, Please Contact Administrator." (legacy text, Title Case).
- **Organisation scope:** an Admin chooses among the active organisations where they are Admin (the legacy chooser), and with only one it is chosen automatically. A Donor works in the home `OrgId`. A SuperAdmin has no organisation scope.
- **Role switch:** Admin or SuperAdmin to Donor and back (legacy `switch-role`). **Allowed only to a role the user really holds**, and it issues a new token.
- **Side effects not reproduced:** the chat purge (a chat feature, not sign-in) and the flag switch-off. `JoinedDate` is set at the first sign-in when it is NULL, as in the legacy. `LastLoginDate` is written (it existed in the legacy but was never written).

**Procedures** (distinct jobs, `usp_{Feature}_{Purpose}`; `Donor.usp_Registration_Manage` takes `@ActionId`)
- `Donor.usp_Authentication_GetUser(@Email, @Password, @UserId, @OrgId, @RoleId)`. Result 1: the account (UserId, FirstName, LastName, Email, the global role, home OrgId, PasswordMatches, IsDeactivated). Result 2: the user's active memberships (OrgId, OrganizationName, RoleId, Logo). Result 3: the menu of the active role from `Donor.Menu_List`. With `@UserId` (switch role, session) it reads by id without a password.
- `Donor.usp_Authentication_GetAccess(@UserId, @OrgId, @RoleId)`: 1 when the account is still active, holds the role in that organisation and the licence is active; otherwise 0. Called on every guarded action.
- `Donor.usp_Authentication_ChangePassword(@UserId, @CurrentPassword, @NewPassword)`: **checks the current password** (the legacy reported success even when it was wrong), then encrypts the new one.
- `Donor.usp_Registration_Manage`:
  - ActionId 1: the organisations open for sign-up (active licence; legacy `GetVMSOrVMSOrganizations` with `Isdms`)
  - ActionId 2: check an e-mail (legacy `validate-publicuser-email`: new, existing, or already a member)
  - ActionId 3: sign up. A new e-mail creates a `dbo.UserDetails` row with `DMSRoleId = 3`, `IsPublicUserSignUp = 1`, `IsDMSAccess = 1`, `OrgId` = the chosen organisation and the password the user typed. An existing account must give its correct password, and then gets a `Donor.Ref_DonorDetails` row with role 3, as the legacy `ValidateUserViaEmail` status 4 did. **The role is always 3, never from the client; a deleted account is not reactivated.** One transaction.

### 2.2 Backend (`CatholicConnect.Donor.*`, mirrored from Parish Authentication)

- **Settings:** `UserSecretsId` added to the API project. The connection string goes in user-secrets. `JWTSetting:AccessTokenMinutes` as in Parish.
- **Endpoints, `api/v1/Authentication`:**
  - `SignIn` (anonymous)
  - `SelectOrganization` (an Admin with several organisations, new token)
  - `SwitchRole` (new token)
  - `GetSession`
  - `ChangePassword`
  - `ForgotPassword` (anonymous; the same neutral answer always; mail off, so it is logged as "would send", and in Development only the reset link is written to the log)
  - `ResetPassword` (anonymous, token)
- **Endpoints, `api/v1/Registration`** (all anonymous): `GetOrganizations`, `CheckEmail`, `SignUp`.
- **Token claims:** UserId, UserName, Email, FirstName, LastName, RoleId and OrganizationId. A shared `SessionField.OrganizationId` claim and `UserContextData.OrganizationId` are added in `CatholicConnect.Unified` (shared change: the notes of every service).
- **Security:** `[Authorize]` on everything else. `[DonorRoleAccess(DonorRole.Admin, ...)]` attribute and filter re-check `usp_Authentication_GetAccess` on every call (the menu is per role, so access is per role).
- **Other parts, each with its own validator:** `DonorRole` enum, `DonorMessages` / `DonorLogMessages`, `AuthenticationLimits` (password 8 to 50 characters, upper, lower, digit and one of `!@#$%&`, as the legacy `change-password.js`, now enforced on the server too), `PasswordResetLimits` (24 hours, 3 requests per 15 minutes).
- **Tests** in the mirrored folders: service, controller, validator, security.

### 2.3 Frontend (`donor`)

1. **Shared code synced to `parish`, byte-identical (rule F-15).** That covers every `src/app` and `src/designSystem` file except the app's own `nav.ts`, `apiRoutes.ts`, `app.config.ts` and `routes/index.tsx`, the brand-theme font packages, and `main.tsx`.
2. **App wiring:** `app.config.ts` with `authApi = 'donor'` and `moduleTitle = 'Donor'`; `.env.development` set to `VITE_DATA_SOURCE=api`.
3. **Pages:**
   - sign-in, and the organisation chooser for an Admin with several organisations
   - forgot password and reset password
   - public sign-up: organisation list, e-mail check, name, e-mail, password and confirm
   - change password
   - the role switch in the header
   - the menu from the API, with "Coming Soon" for every entry not built yet
   - sign-out

### 2.4 Test

- `e2e-phase0.ps1` against the real API (port 5086) and through the gateway (5080). It uses temporary fictional accounts and organisations with future licence dates, created and removed by the script.
- Unit tests and `npm run check`.
- The browser cases stay `Not Run` for the owner.

## 3. Work breakdown

- [x] Design written (2026-11-14; owner rule "follow the legacy", no further confirmation asked)
- [x] Database: scripts 001 to 006 applied twice to `optionccom_ed` (plan check on 571 real rows only; the 100,000-row check is open, TEST.md DB-6)
- [x] Backend, tests, build 0 / 0 (Donor Application 55, Donor API 74)
- [x] End to end: `e2e-phase0.ps1` 52 / 52 direct (after 006) and 52 / 52 through the gateway (before 006)
- [x] Frontend: `donor` synced to `parish`, pages built, `npm run check` passes in the six apps
- [x] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`
- [ ] Owner: browser click-through (`TEST.md` UI-1 to UI-7); 100,000-row plan check (DB-6)

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.


# Phase 0 - Donor Foundation - summary

## Result

**State: Closed (2026-11-16).** Built and tested through the API (e2e 52/52, re-run through the gateway on 2026-11-16).
- The owner waived the 100,000-row plan check (`TEST.md` DB-6).
- The owner delegated the browser click-through. It was run as a headless-Chrome pass: UI-1 and UI-7 Pass; the rest are covered through the API.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | 6 scripts in `Source/Database/Optionccom_ed/` (001 to 006), applied twice to `optionccom_ed`. Details below |
| Backend | 10 endpoints: `Authentication` (SignIn, SelectOrganization, SwitchRole, GetSession, ChangePassword, ForgotPassword, ResetPassword) and `Registration` (GetOrganizations, CheckEmail, SignUp). Details below |
| Tests | Donor Application 55, Donor API 74, Unified 640; `e2e-phase0.ps1` 52 cases |
| Frontend | `donor` synced to `parish`, wired to the API, with new pages. Details below |

**Database objects:**
- Password encryption objects: master key, certificate, AES key, `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt`.
- Column `dbo.UserDetails.PasswordEncrypted`.
- 4 indexes.
- 45 menu rows in the reused `Donor.Menu_List`.
- 3 columns added to the reused `Access.PasswordResetRequests`.
- `Donor.fn_UserMembership`, and 5 `Donor.usp_*` procedures (`PasswordReset_Manage`, `Authentication_GetUser`, `Authentication_GetAccess`, `Authentication_ChangePassword`, `Registration_Manage`).

**Backend parts:**
- `DonorRoleAccess` attribute and filter: built and tested, but on no phase 0 action yet.
- `JwtTokenGenerator`.
- Shared `SessionField.OrganizationId` and `UserContextData.OrganizationId`.
- `UserSecretsId` on the Donor API. Its user-secrets hold the connection string, the master-key password and the default password, never in a file.

**Frontend:**
- `donor` is synced to `parish`: only the per-app files and modules differ.
- One shared change in all six apps: `organizationId` and `organizationName` on the session user.
- New pages: sign-in with the organisation chooser, forgot and reset password, sign-up, change password, and Coming Soon pages from the menu.

## Commands and results

See `TEST.md`. These were re-run by the coordinator after the helper agents finished:
- the build: 0 warnings, 0 errors
- `dotnet test`: all pass
- `e2e-phase0.ps1` direct: 52 / 52
- `npm run check` in `donor`: 67 tests

## Differences from the plan

- Passwords are up to 50 characters, not 40 as in `optionccom_parish`, because legacy passwords go up to 50.
- `usp_Authentication_GetUser` returns 4 result sets (account, roles, organisations to choose, menu), and the shared membership logic sits in an inline function.
- The organisation chooser gives a token with organisation 0, which fails every role check until `SelectOrganization` replaces it.
- A donor whose home organisation is inactive works in the lowest active organisation.
- Script 006 was added during verification to match the shared menu shape.

## Legacy defects fixed or not reproduced

- the universal default password (client and server)
- the decrypted password in the sign-in reply
- the static-token bypass
- the reset token returned to an anonymous caller
- password set with no token
- reset tokens that are never consumed
- the role taken from the client at sign-up
- deleted accounts reactivated at sign-up
- Change Password "success" with a wrong current password
- the password rule enforced only in the browser
- the switch-role to SuperAdmin with no check
- the licence flags switched off at sign-in

## Not done or deferred

- the 100,000-row plan check
- the owner's browser cases
- the gateway e2e run after script 006, which is a database-only change
- mail: forgot password and sign-up log "would send"

## Open items

- **Weak legacy passwords.** 300 legacy passwords are shorter than 8 characters. Those users sign in normally, but must change their password before they can join another organisation through sign-up, because the new password rule applies there.
- **Legacy trigger.** `dbo.EDV_SSOUserInsert` fires when `Email`, `FirstName`, `LastName`, `Password`, `OrgId` or `IsDeleted` of `dbo.UserDetails` change, and may write to other legacy databases. Phase 0 changes none of these columns; phase 1 (donor edit) must decide whether to keep it.
- **Expired licences.** Every licence in `optionccom_ed` has expired, so real accounts cannot sign in until their organisation has current dates.
- **Committed password outside this phase.** Parish's `appsettings.Development.json` contains a committed database connection string with a password (reported, not changed).

## Next phase

Phase 1, Directory: donors, groups, organisations (including D-A.17, organisation and first-Admin creation by the SuperAdmin), import and subscription.

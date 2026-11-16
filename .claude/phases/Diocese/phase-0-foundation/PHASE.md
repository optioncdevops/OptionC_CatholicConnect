# Phase 0 - Foundation: sign-in, menu, rights

State: Testing (built 2026-11-09; API and database proven end to end; the owner's browser click-through is open) | Depends on: nothing | Legacy pages: Login, role switch (header), sidebar, logout | Objects: scripts 001 to 011 and 014 (applied), `Diocese.usp_Authentication_GetUser`, `usp_Authentication_ChangePassword`, `usp_ModuleRight_GetAccess`, 5 endpoints (4 + the anonymous `ConsumeLoginTransfer` added by the Acutis migration), the sign-in, session and sidebar of the `diocese` app

This file records what exists (read from `MAPPING.md` and the architecture notes on 2026-11-13); it is not a plan to build again.

## 1. Scope (items)

| Item | Old page / API | Old DB | New | State |
|---|---|---|---|---|
| 0.1 | Login `/` -> `UserAuthentication/DioceseAuthenticateAsync` | `[Diocese].[UserAuthentication]` | `/login` -> `Authentication/SignIn` (anonymous); `Diocese.usp_Authentication_GetUser` | Tested |
| 0.2 | Role switch (header) -> `UserAuthentication/FetchDioceseRoleBaseMenus` | `[Diocese].[FetchRoleBaseMenus]` | `Authentication/SwitchRole` | Tested |
| 0.3 | Sidebar access lookup -> `UserRights/GetAccessRights` | `[Diocese].[FetchAccessRights]` | menu from `SignIn` / `SwitchRole`, `Authentication/GetSession`; `FeatureAccessFilter` on every action; `Diocese.usp_ModuleRight_GetAccess` | Tested |
| 0.4 | Logout (client only) | - | header Sign Out, token dropped | Migrated |
| 0.5 | SSO login `/`, `/diochms` | `[Diocese].[UserAuthentication]` | - | Blocked (D4) |
| 0.6 | Auto-login from Acutis `/auto-login` | `acutis.LoginTransfer` | `/auto-login` -> `Authentication/ConsumeLoginTransfer` (built by ParishAcutis phase 9, script 076) | Migrated (not clicked through) |
| 0.7 | Session timeout (SSO cookie) | - | the app signs out on a 401 | Blocked (D4) |
| 0.8 | Forgot / reset password | `UserAuthentication/SendResetEmail`, `CheckMailLink`, `Profile/ChangeUserPasswordById` | moved to phase 7 | Analyzed |
| 0.9 | First administrator | none | `Source/Database/1.GoLiveScript/001_dbo_FirstDioceseAdministrator.sql` | Tested |
| extra | Change password (not a legacy page of the login) | `Profile/ChangeUserPasswordById` | `Authentication/ChangePassword` (current password required) | Tested |

## 2. Design (as built)

- Tables: `dbo.Diocese`, `dbo.Role`, `dbo.UserDetails`, `dbo.UserRole`, `dbo.Vicariate`, `dbo.Country`, `dbo.State` (shared, rule 0.25), `Diocese.ModuleFeature` (menu, 44 features with the legacy ids plus 43 Seminarians and 44 Pastor Transfer report), `Diocese.ModuleRight` (role x feature x diocese; 1 Read/Write, 2 Read Only, 0 Deny, no row = Deny), `Diocese.DioceseSetting` (code prefixes; the screen is phase 2).
- Token: the Diocese service issues the JWT (D1), claims `UserId`, `DioceseId`, `RoleId`; the diocese of every request is the token's (D8); the right is read from the database before every action (D9).
- Passwords: encrypted and checked in SQL Server (D7); one message for an unknown user and a wrong password.
- Not reproduced: password-less sign-in by `TransferSSOToken`, a role chosen by the client, the anonymous reset-any-password call.

## 3. Optimisations

The legacy checked rights only in the browser (33 of 158 endpoints had `[Authorize]`); the new service checks every action on the server and scopes every query by the token.

## 4. Work breakdown

- [x] Database: scripts 001 to 011 and 014 applied twice
- [x] Backend: Authentication feature, `FeatureAccessFilter`, `JwtTokenGenerator`, tests
- [x] Frontend: login, session, role switch, grouped sidebar from the API menu
- [x] End to end: 42 scenario checks 2026-11-09 (`MAPPING.md` header)
- [ ] `TEST.md` and `SUMMARY.md` of this phase (the evidence is only in `MAPPING.md` and the notes; write the files from a re-run of the checks)
- [ ] Owner's browser click-through
- [ ] A scripted `e2e-phase0.ps1` for the Diocese API (the other services have one per phase; the Diocese checks were run by hand)

## 5. Definition of done

Gates 1 to 8 of the skill (section 6). Open for `Closed`: gate 5 (a recorded end-to-end script and `TEST.md`), gate 7 (`SUMMARY.md`), the owner's click-through; 0.5 and 0.7 stay Blocked by decision D4.

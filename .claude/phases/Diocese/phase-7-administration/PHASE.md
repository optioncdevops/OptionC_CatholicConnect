# Phase 7 - Administration: User Rights, User Roles, Data Acquisition, User Profile, password reset

State: Testing (built and API-tested 2026-11-16; the owner's click-through and a run through the gateway are open; decisions D17 in IMPLEMENTATION-BRIEF.md) | Depends on: phase 2 (alignment) and phases 3 and 4 (the accounts the rights are given to); can move earlier if the owner wants | Legacy pages: User Rights, User Role (no menu), Data Acquisition, Support Data (no menu), User Profile, Forgot / reset password | New objects (planned): 1 to 2 scripts, 1 to 2 tables, ~20 endpoints, ~6 routes in 4 modules

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Feature | State |
|---|---|---|---|---|---|
| 5.1 | User Rights `/user-rights` -> `UserRights/GetRoleAndModuleAsync`, `GetUserRightsAsync`, `SaveUserRightsAsync` | `[Diocese].[ManageUserRights]`, `Diocese.ModuleRights` | `/user-rights` -> `UserRight/GetRightRoles`, `GetRights`, `SaveRights`; `Diocese.ModuleRight` (exists), `Diocese.usp_UserRight_Manage` | 3 | Tested |
| 5.2 | **Dropped** (duplicate of Data Acquisition > User Role, as Parish phase 1; defects in the brief). User Role `/user-role` (no menu) -> `UserRole/GetUserRoleDetailsAsync`, `SaveUserRole`, `DeleteUserRole` (a GET) | `[dbo].[FetchUserRoles]`, `[SaveUserRole]`, `[DeleteUserRole]` | `/user-roles` -> `UserRole/*`; `dbo.Role` | 3 | Tested |
| 5.5 | Data Acquisition `/data-acquisition` + modal -> `DioceseDataAcquisition/*` (4 actions) | `[Diocese].[GetSupportData]`, `[SaveandUpdateSupportData]` (dynamic SQL) | `/data-acquisition` -> `DataAcquisition/*`; one list per table | 36 | Tested |
| 5.6 | Support Data `/support-data` (no diocese menu) -> `SupportData/*` (5 actions) | `[dbo].[GetSupportData]` and siblings | merged into 5.5 | 36 | Tested |
| 5.7 | User Profile `/user-profile` (details, photo, change password) -> `Profile/GetUserProfile`, `UpdateUserProfile`, `UpdateUserImage`, `ChangeUserPasswordById` | `[dbo].[GetUserProfile]`, `[UpdateUserProfile]`, `[Parish].[UpdatePassword]` | `/profile` -> `Profile/*`; `Authentication/ChangePassword` (exists) | signed in | Tested |
| 0.8 | Forgot / reset password (login page) -> `UserAuthentication/SendResetEmail`, `CheckMailLink`, `Profile/ChangeUserPasswordById` (anonymous) | `[Parish].[CheckValidUserEmail]`, `[Parish].[UpdatePassword]` | `/forgot-password`, `/reset-password` -> `Authentication/ForgotPassword`, `ResetPassword` | anonymous | Analyzed (built with mail off, see Q6) |

## 2. Design

**The design, the decisions D17 (User Rights as a port of Parish 057; User Role dropped; Data Acquisition with one editable node and four read-only global lists; Profile on `Diocese.Person`; reset password as a port of ParishAcutis phase 9), the scripts 094 to 097 and the split of work are in [IMPLEMENTATION-BRIEF.md](IMPLEMENTATION-BRIEF.md).** The text below is the earlier plan and is superseded where they differ.

- **Reuse before building.** The ParishAcutis service already administers the rights of the Diocese portal (its phase 5 `UserRight/*` writes `Diocese.ModuleRight`, and phase 8 added the Parish portal), and ParishAcutis phase 9 built forgot / reset password (`ParishAcutis.PasswordReset`, script 075). The Diocese portal's own pages are for the diocese administrator and must write the same tables with the same rules (no second copy of the rules: read the ParishAcutis `UserRight` feature and `.claude/phases/ParishAcutis/phase-5-user-rights/API-CONTRACT.md` first). The `parish` app has the page patterns (`modules/user-rights`, `data-acquisition`, `profile`).
- **User Rights.** The signed-in administrator edits only the roles and rights of the own diocese (the diocese from the token); the legacy saved new rows as Read/Write whatever was chosen; the server refuses an unknown feature and cannot be told which diocese.
- **User Roles.** A diocese renames or deletes only its own roles (`dbo.Role` with the diocese); a role in use cannot be deleted (409); the legacy delete was a GET.
- **Data Acquisition.** One typed procedure per list instead of SQL built from table names (12 legacy procedures use dynamic SQL); which lists belong to the Diocese portal (study level, program, occupation and the like) is settled at the Designed step together with Q3 of phase 3 (shared lists in `dbo`).
- **User Profile.** Details, photo (file handler), change password with the current password.
- **Forgot / reset (0.8).** Single-use, hashed, expiring token; the reset mail leaves only when `SMTPMailConfig` has values (`SendMailFlag` stays 0); the anonymous "reset any password" call of the legacy is not reproduced. Question Q6: build it now with mail off (recommended, as ParishAcutis phase 9 did) or keep Blocked.

## 3. Optimisations

Rights enforced on the server, not only in the menu (D9); lists paged; no dynamic SQL.

## 4. Work breakdown

- [x] Read the ParishAcutis `UserRight` and `PasswordReset` features and their contracts; design so the rules exist once
- [x] Database scripts 094 to 099, applied twice to the shared development database; plan check at 100,000 rows (it found two defects, fixed by 098 and 099)
- [x] Backend: UserRight, SupportData (Data Acquisition), Profile, password reset in Authentication; tests (Diocese API 1,378, Application 988); build 0 / 0 (UserRole dropped, D17)
- [x] Frontend: `modules/user-rights`, `data-acquisition`, `profile`, `password-reset`; `npm run check` (no `user-roles` module: item 5.2 dropped)
- [x] `e2e-phase7.ps1` (83 of 83), `TEST.md`, coverage check, `SUMMARY.md`
- [x] Notes in both places, `MAPPING.md`, `Doc/`

## 5. Definition of done

Gates 1 to 8 for items 5.1, 5.5 and 5.7 and 0.8; 5.2 and 5.6 are Dropped with their reasons. Open for Closed: the run through the gateway and the owner's click-through (a gate-5 case is only `Pass` for what ran against the real API; every browser case is `Not Run`).

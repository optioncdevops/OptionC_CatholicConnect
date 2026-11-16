# Phase 7 - summary (written 2026-11-16, phase in `Testing`)

## Result

Items 5.1 User Rights, 5.5 Data Acquisition, 5.7 My Profile and 0.8 Forgot / reset password are built and tested through the API against the shared development database (83 of 83 end-to-end cases); the diocese app has their four modules and passes `npm run check`. Items 5.2 (User Role) and 5.6 (Support Data) are Dropped with their reasons (D17). The owner's click-through and a run through the gateway are open, so the phase is `Testing`, not `Closed`.

## What exists (counts)

| Kind | Count | Detail |
|---|---|---|
| Scripts | 6 | 094 User Rights, 095 Data Acquisition, 096 Profile, 097 Password reset, 098 and 099 (plan-check fixes of the User Role list); each applied twice to the shared development database |
| Procedures | 4 | `Diocese.usp_UserRight_Manage`, `usp_SupportData_Manage` (replaced twice), `usp_Profile_Manage`, the password reset procedure(s) of 097; `Diocese.UserRightType`; table `Diocese.PasswordReset` |
| Endpoints | 16 | UserRight 3, SupportData 5, Profile 6, Authentication 2 new (ForgotPassword, ResetPassword anonymous) plus the existing ChangePassword used by the profile |
| Backend tests | about 338 new | Diocese API 1,378 and Application 988 in all (re-run by the orchestrator: all pass, build 0 warnings, 0 errors) |
| End to end | 83 cases | `e2e-phase7.ps1`, two temporary fictional dioceses, cleanup counts equal the baseline (agent report) |
| Frontend | 4 modules | `user-rights`, `data-acquisition`, `profile`, `password-reset`; `npm run check` exit 0 (19 files, 70 tests) |

## Commands and results

- `dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors (orchestrator).
- `dotnet test CatholicConnect.slnx --no-build`: every project passes (orchestrator): Diocese API 1,378, Diocese Application 988, Parish 598 + 327, ParishAcutis 826 + 439, Core 231, Unified 649, Gateway 85.
- `npm run check` in `Source/Frontend/diocese`: exit 0 (orchestrator).
- Scripts 094 to 099 twice each; plan check at 100,000 rows; `e2e-phase7.ps1 -UseUserSecrets` 83 of 83: backend agent report, evidence in `TEST.md`; the orchestrator did not re-run them.

## Differences from the plan

- The User Role page (5.2) and the Support Data page (5.6) are not built (duplicates; D17). Data Acquisition has one editable list (User Role, the diocese's own roles) and four read only lists (Designation, Education Level, Program, Ministries Role): they are shared global lookups.
- Two scripts beyond the plan (098, 099): the plan check at 100,000 roles found the User Role list computing `InUse` before cutting the page and a scan of `dbo.UserDetails` in the in-use test. Script 099 was edited twice on the day it was written after the agent applied it to the shared database; it is the one departure from "never edit an applied script".
- The profile writes the contact columns of `Diocese.Person` (no second contact table); a minimal row is made for an account without one. The photo goes to the Pastors folder for roles 4, 6, 11 and 12 and to the Staff folder for every other account.

## Legacy defects fixed / not reproduced

Anonymous `UserRights`, `UserRole`, `SupportData` and `UserAuthentication` controllers; the diocese and user ids from the browser everywhere; new rights rows saved as Read/Write whatever was chosen; the Pastor and Member roles hidden; a role renamed or deleted without ownership check (Admin included), the delete over GET and the rights copied with a NULL diocese; Data Acquisition built with `EXEC(@Sql)`; any user's profile readable and writable, and a photo stored in the public folder under the client's name without a type or size check; the anonymous `Profile/ChangeUserPasswordById` that reset any password; the "Email does not exist" answer (user enumeration) and the reusable, unstored reset link.

## Not done / deferred

- A run through the gateway and the owner's browser click-through (`TEST.md` UI-1 to UI-6, all `Not Run`).
- Mail: `SMTPMailConfig:SendMailFlag` stays 0; the reset link leaves only when the owner provides the SMTP values.
- A re-run of the end-to-end script by the orchestrator.

## Open items

- Question for the owner: make Designation, Education Level, Program and Ministries Role editable per diocese (a `DioceseId` column on tables whose ids are not identities and a change to every picker)?
- `appsettings.Development.json` is tracked in git with the shared database password in clear text (already reported; not changed).
- The API returns `isDefault` on a support data row as a get-only copy of `isSystem`; the page does not use it (candidate for removal).
- `parish-acutis` still carries its dead placeholder `ForgotPasswordPage` and `forgotPasswordRoute`.
- Next free script number: 100.

## Next phase

Phase 8 Communication (Announcements, Bishop's Message); brief in `../phase-8-communication/IMPLEMENTATION-BRIEF.md`.

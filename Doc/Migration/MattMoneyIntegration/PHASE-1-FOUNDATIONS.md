# Donor -> MattMoney, phase 1: Foundations (plan, 2026-12-15)

Branches: MattMoney `feature/donor-to-mattmoney` (from `master` 69bd9523; `origin` could not be fetched: GitHub sign-in needed), CatholicConnect `dev_donor_mattmoney` (from `origin/dev` e408aa1c6, no upstream). Work is in the MattMoney repo and follows its `CLAUDE.md`. Decisions: `GAP-ANALYSIS.md` section 3.

## What the database shows (MM dev DB `optioncmm`, read only)

- The schema is complete (595 procedures; every procedure this phase needs exists), but the data is thin: 3 organizations (1 church, 1 Platform), 2 rows in `dbo.Users_BASE`. Tests need seeded `QA-` records.
- `dbo.Users_BASE` has none of Donor's extra profile fields (only generic `MiscText1..9`, not reused for named data).
- No `Donor` schema, no password-reset token table.
- Role 5 (non-school user) gets layout `NUser`: menu "Bills & Payments" only, landing `/Event-BillingSummary` (`MattMoneyMenuBuilder`). Login refuses role 3 (Student).

## Scope

| # | Item | How |
|---|---|---|
| F1 | **Donor = role 5 user of a church org** (Platform, SchoolType 2). Donor admin = the church org admin (role 1 / 9) or staff with a new "Donors" right. | Role mapping for later migration: Donor Admin (2) -> org admin / staff right; Donor Donor (3) -> MM role 5. Menu: role 5 in a church org keeps "Bills & Payments" and gets the donor items as each phase lands. |
| F2 | **Extra donor profile fields**: EducationLevel, CollegeAttended, HighSchoolAttended, Interests, ReferredBy, ReferredOn, ReferredThrough, JoinedOn. | New schema `Donor`, table `Donor.UserProfile` (UserID PK, one row per MM user, no FK as in `ACH`). Read and saved with the existing profile (`StudentRegister` get/save, `IsMyProfile` too), shown as a "Donor Details" section for church orgs only. |
| F3 | **Organization chooser.** A person can be a donor of several churches (one MM user row per org). After sign-in or CFR launch with more than one matching row, the person picks the church. | Login and CFR launch return the list when there is more than one row; a select step issues the token for the chosen row. Today MM takes the first row. |
| F4 | **Public donor sign-up**: pick a church that allows it, register with e-mail and password, or join with an existing account. | New anonymous endpoint, rate limited, turned on per org by `RegistrationSetting`; creates a role 5 user (through `SIS.profile_updateUserProfile`); outcomes as Donor (Created, Joined, AlreadyMember, ...). |
| F5 | **Lookups endpoint**: states, countries, relation types. | One read-only controller over the lists the bootstrap procedures already return. |
| F6 | **Password reset with a token** (24 h, single use, 3 requests per 15 minutes, hashed token). | New table for reset tokens; implements `Auth/resetPasswordAsync`, which MM's `ResetPassword.tsx` already calls (today it does not exist). **Changes MM's forgot-password for every user**: today it e-mails a new plain password. |

Not in this phase: events, giving, groups, reports, surveys (later phases); data migration from `optionccom_ed` (last phase).

## Order and checks

F2 + F5 (additions only) -> F1 (menu and right) -> F3 -> F4 -> F6. Each item: dated script in `database/` (guarded, re-runnable, applied to dev and run twice), controller -> service -> repository -> procedure, gateway route, xUnit tests in the matching `backend/Tests` project, frontend page, `npm run lint` + `npm run build`. Build with the .NET 10 SDK (MM's `CLAUDE.md` names `E:\tools\dotnet10\dotnet.exe`; there is no E: drive on this machine: to locate).

## Status (2026-12-15)

**Separation (2026-12-16, owner: existing MattMoney code and objects are not changed).** The Acutis and frontend sign-in / forgot-password files, both `Program.cs` / `appsettings.json` and `UserRightsService` / `AdministrationStaffAccess` are back to their original state, and MattMoney's forgot password works as before. The changes below supersede what this section says about F3, F4 and F6:
- Staff access is now `Donor.StaffAccess`, granted by the org admin on the Donor Administration hub. The ModuleFeatures "Donors" row was removed.
- Rate limiting is now `Donor.RequestThrottle`, checked by `DonorThrottleAttribute`; `[EnableRateLimiting]` is off the Donor controllers.
- Donors get their own password reset: `Donor.PasswordResetToken`, a single-use 24 h hashed token, throttled, neutral answers. It covers church Platform donors (role 5) only and sets the password through `dbo.ChangePassword_MM`, which caps it at 30 characters.
- The SIS organization-chooser procedures and `dbo.PasswordResetToken` were dropped (`2026-12-16_Donor_Restore_MattMoney.sql`; new objects in `2026-12-16_Donor_Separation.sql`).
- **One church per donor:** a sign-up join, membership join or respond, or share accept for an e-mail that already has a user in another organization is refused with "A donor account can belong to one church only."
- Role 5 landing is back to `/Event-BillingSummary`.
- The donor pages My Donor Profile and Notifications are separate pages; MattMoney's own pages are unchanged.
- `Login_RemoveMasterPassword.sql` is kept.
- Staff menu (2026-12-16, limits fix 6): church staff (role 4) whose MattMoney rights deny Administration now get a top-level "Donor Administration" entry to `/donor-admin` (additive block in `MattMoneyMenuBuilder`). Limit: the menu is built at sign-in without the user or org id, so it cannot read `Donor.StaffAccess`; every such staff member sees the entry, and the hub page and the API decide from the grant (no grant: the no-access message). The route guard already lets them open the pages.

All six items built on `feature/donor-to-mattmoney`, uncommitted. Scripts (git-ignored folder: commit with `git add -f`): `database/2026-12-15_Donor_Foundations.sql` (F1, F2, F5) and `2026-12-15_Donor_Foundations_Auth.sql` (F3, F4, F6), both applied to dev twice. Backend 0 errors / 746 warnings (= baseline); frontend lint 3471 warnings (unchanged), build passes. New tests all pass (50 + the two auth/sign-up files). Pre-existing failures, also on clean `master`: 4 `PaymentServiceTests.SaveVoidRefundPaymentAsync_*`, `OrganizationSetupServerValidationTests.Validate_CompleteAnnualPlanSetup_IsValid`, `PlatformBillingTests.SetupValidator_ValidUatFeeConfiguration_IsValid`. Not run end to end in a browser yet.

**Security finding:** `[SIS].[Login_UserAuthenticate_Test]` (the procedure the app signs in with) accepts the literal password `'admin'` for any account, MM platform admins included, and returns the decrypted password. Fix written: `database/2026-12-15_Login_RemoveMasterPassword.sql` (removes only the five `OR 'admin'=@Password` conditions; diffed against the dev definition). Applied to dev twice on 2026-12-15 (owner approved); the stored definition mentions `'admin'` only in its header comment. **Not on staging, pilot or production** (compare each environment's definition before running it there). `SIS.Login_UserAuthenticate` and `SIS.Login_UserAuthenticate2` (not called by the code) carry the same backdoor.

**Security fix (2026-12-16), F4 sign-up:** the anonymous `Donor.usp_SignUp` compared the password of every MattMoney user with that e-mail and answered with distinct outcomes (password-guessing oracle outside the login lockout, account enumeration) and enabled a new e-mail's login without verification. Replaced by `database/2026-12-16_Donor_SignUp_Verify.sql` (applied to dev twice, verified with a rolled-back script; drops `Donor.usp_SignUp`): the sign-up form takes no password and always answers "Check your e-mail to finish signing up." (only a closed organization is told apart); a single-use 24 h link (SHA-256 stored, throttled per e-mail and IP) opens `/donor-sign-up/confirm` (new account: the password is chosen there) or `/donor-sign-up/join` (existing account: normal sign-in, then "Join This Church" for the signed-in user, through `Donor.usp_Member_Join`, only for the e-mail the link was sent to). Nothing anonymous decrypts a password any more.

Known limits: password reset does not end existing sessions (up to 1 day); rate limits key on the gateway IP unless `RateLimiting:Payment:TrustForwardedHeaders` / KnownProxies are set per environment.

## Questions

1. F6 changes forgot-password for all MattMoney users (plain password by mail -> reset link). Do it now, or keep the old way for non-donors?

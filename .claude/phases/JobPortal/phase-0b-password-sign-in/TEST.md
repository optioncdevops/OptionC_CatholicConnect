# Phase JP0b - tests

## Scope and environment

- **Database:** the development database `optionccom_parish` on the team server.
- **How the API ran:** the JobPortal API and the gateway were started per run from the solution build (`dotnet run --no-build`) by the helper outside the repo (`%LOCALAPPDATA%\jp2-helpers\run-e2e.ps1`):
  - direct runs: the API on `http://localhost:5090` (http profile);
  - gateway runs: the API (https profile) with the gateway on `http://localhost:5080`.
- **Connection strings:** given to the API and the scripts as environment variables, never written to a file.
- **Test data:** fictional `dbo.UserDetails` users at `example.invalid` with a known test password, created and removed by each script. The database test does not run inside one transaction, for the reason in its header; it removes its rows at the end, also after a failure.

## Automated tests (commands, counts)

| Command | Result |
|---|---|
| `sqlcmd -C -I -b -i Source/Database/2.Script/699_JobPortal_PasswordSignIn.sql` (twice) | exit 0 twice |
| `sqlcmd -C -I -b -i Source/Database/2.Script/700_JobPortal_PasswordReset_RefusalCommit.sql` (twice) | exit 0 twice |
| `sqlcmd -C -I -b -i Source/Database/2.Script/701_JobPortal_PasswordSignIn_ReviewFixes.sql` (twice) | exit 0 twice |
| `sqlcmd -C -I -b -i Source/Database/2.Script/702_JobPortal_Account_PasswordSignIn.sql` (twice) | exit 0 twice; `usp_Account_Manage @ActionId = 4` then THROW 50001 |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-0b-password-sign-in/db-test-701-review-fixes.sql` | after 701: K1 to K17 PASS; after 702: K1 to K18 PASS, P1 PASS (two sign-ins 110 ms, a token look-up 0 ms); test rows removed. Replaces db-test-699 |
| `sqlcmd -C -I -b -i Source/Tests/Database/JobPortal/phase-0b-password-sign-in/db-test-699-password-sign-in.sql` (before 701; superseded) | 14 PASS (K1 to K14), P1 PASS; test rows removed (0 throttle, 0 token rows left). The first run stopped at K10 (Msg 3915, fixed by 700), LOG 15:52 |
| plan (P1, 100,000 throttle rows and 100,000 token rows, removed afterwards) | two sign-ins 88 ms; a token look-up 0 ms (16 ms on the run before); seeks on `PK_SignInThrottle` and `UX_PasswordReset_TokenHash` |
| `dotnet build Source/Backend/CatholicConnect.slnx --no-incremental` | 0 warnings, 0 errors |
| `dotnet test Source/Backend/CatholicConnect.slnx` | before the review: 21 projects, 24,082 passed. After the review fixes: 21 projects, **24,093 passed**, 0 failed (JobPortal API 356, JobPortal Application 202, Unified 872) |
| `Source/Tests/E2E/JobPortal/phase-0b-password-sign-in/e2e-phase0b.ps1 -BaseUrl http://localhost:5090` | after the review fixes **20 / 20** passed (before: 17 / 17; first run 16 / 17, a test-data fault, LOG 16:05) |
| `e2e-phase0b.ps1 -BaseUrl http://localhost:5080/job-portal` (through the gateway) | **20 / 20** passed |
| regression, directly, after the review fixes: `e2e-phase0.ps1`, `e2e-phase1a.ps1`, `e2e-phase1b.ps1`, `e2e-phase1c.ps1`, `e2e-phase2.ps1` | 13 / 13, 31 / 31, 30 / 30, 11 / 11, 27 / 27 |
| `npm run check` (Source/Frontend/job-portal) | exit 0, zero warnings |

## Cases

### Database (`db-test-699-password-sign-in.sql`)

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| K1 | Yes | Right password of a live user | Outcome 1, no throttle row | Pass |
| K2 | Yes | Wrong password, e-mail typed with capitals and outer spaces | Outcome 0, one failure counted on the same hash | Pass |
| K3 | Yes | Right password after a failure | Outcome 1, count cleared | Pass |
| K4 | Yes | Five wrong passwords, then the right one | 0, 0, 0, 0, -1, then -1 | Pass |
| K5 | Yes | Lock moved into the past | Right password Outcome 1 | Pass |
| K6 | Yes | Unknown e-mail, five times | Counted and locked like a known e-mail (fifth -1) | Pass |
| K7 | Yes | User with `IsLocked = 1`, right password | Outcome 0 | Pass |
| K8 | Yes | Reset token for a live user, an unknown e-mail, a locked user | The user; no row and no token for the other two | Pass |
| K9 | Yes | Second token, fourth request in the window | First token marked used; fourth makes nothing | Pass |
| K10 | Yes | Used token | 0 | Pass |
| K11 | Yes | Expired token | 0 | Pass |
| K12 | Yes | Fresh token, e-mail locked, reset | 1; new password matches; lock removed; new password signs in, old refused | Pass |
| K13 | Yes | Same token again | 0 | Pass |
| K14 | Yes | Unknown ActionId | THROW 50001 | Pass |
| P1 | Yes | 100,000 rows in each table | Under 500 ms | Pass (88 ms, 0 ms) |

### Database after the review (`db-test-701-review-fixes.sql`)

K1 to K14 as above on the 701 contract, with these changes and additions (all Pass):

| Id | Required | Case | Expected | Status |
|---|---|---|---|---|
| K1 | Yes | Right password | Outcome 1 and the user's id | Pass |
| K9 | Yes | Second token, fourth request | The first token stays usable; the fourth makes nothing | Pass |
| K12 | Yes | Reset | Also every other token of the user marked used | Pass |
| K15 | Yes | E-mail typed with a control character | Counted on the stored e-mail when the collation finds the user, else nothing to bypass | Pass |
| K16 | Yes | `usp_Account_PasswordSignIn` (702) with an organization account on the e-mail | Only the kind-1 account returned; the organization account stays active | Pass |
| K17 | Yes | `usp_Account_PasswordSignIn` for a locked user | No row, no account | Pass |
| K18 | Yes | `usp_Account_Manage` ActionId 4 after 702 | THROW 50001 (no reuse) | Pass |
| P1 | Yes | 100,000 rows in each table | Under 500 ms | Pass (89 ms, 0 ms) |

### End to end (`e2e-phase0b.ps1`)

| Id | Required | Case | Expected | Direct | Gateway |
|---|---|---|---|---|---|
| E0B-01 | Yes | SignIn with an empty body | 400 with "E-mail is required." and "Password is required." | Pass | Pass |
| E0B-02 | Yes | The right password | 200, token, the account, `requiresChoice` false, no password and no CFR value in the answer | Pass | Pass |
| E0B-17 | Yes | An organization account on the same e-mail, then the right password | 200 with one account (not the organization one), `requiresChoice` false | Pass | Pass |
| E0B-18 | Yes | GetAccounts with that password token | Only its own account | Pass | Pass |
| E0B-19 | Yes | ChooseAccount to the organization account with that token | 404 "Account not found.", no token | Pass | Pass |
| E0B-03 | Yes | GetSession with that token | 200, the account | Pass | Pass |
| E0B-04 | Yes | Wrong password | 401 "The e-mail or password is incorrect.", no data | Pass | Pass |
| E0B-05 | Yes | Unknown e-mail | The same 401 text | Pass | Pass |
| E0B-06 | Yes | Locked parish-site user, right password | The same 401 text | Pass | Pass |
| E0B-07 | Yes | Fifth wrong password in 15 minutes, then the right one | Lock text on the fifth, then lock text for the right password | Pass | Pass |
| E0B-08 | Yes | ForgotPassword, unknown and known e-mail | The same 200 text for both | Pass | Pass |
| E0B-09 | Yes | ForgotPassword, known e-mail | One unused token, stored as a 64-character hexadecimal hash | Pass | Pass |
| E0B-10 | Yes | ForgotPassword, invalid e-mail | 400 "Enter a valid e-mail address." | Pass | Pass |
| E0B-11 | Yes | ResetPassword, weak password | 400, the token not used | Pass | Pass |
| E0B-12 | Yes | ResetPassword, unknown token | 422 "The reset link is invalid or has expired." | Pass | Pass |
| E0B-13 | Yes | ResetPassword, expired token | 422, same text | Pass | Pass |
| E0B-14 | Yes | ResetPassword, valid token | 200; the lock is removed and the new password signs in | Pass | Pass |
| E0B-15 | Yes | Old password after the reset | 401 | Pass | Pass |
| E0B-16 | Yes | Same token again | 422 | Pass | Pass |
| E0B-CL | Yes | Test rows removed | 0 left | Pass | Pass |

### Backend unit tests (`dotnet test`)

- **AuthenticationServiceTests**, 17 new cases:
  - SignIn: the launch answer without CFR values; several accounts ask for a choice; a wrong password does not sync; the lock text; the same text when the e-mail has no account; session not started; non-ASCII e-mail looked up nowhere; a repository exception gives 500.
  - ForgotPassword: the mailed token matches the stored hash; unknown e-mail gets no mail; non-ASCII e-mail; ResetUrl not set; a failed mail still gets the neutral text; a repository exception gives 500.
  - ResetPassword: the hash of the trimmed token is used; a refused token gives 422; a repository exception gives 500.
- **After the review (+10 service cases, +4 validator cases, +1 Unified case):** SignIn signs in only the user's own account as a password session and never reaches the other accounts of the e-mail; a match without a user id is refused; the lock text carries `SignInLimits.LockMinutes`; GetAccounts and ChooseAccount of a password session (and of a token without the claim) reach only the own account, a CFR session keeps its method; the mailed link uses `#token=`; Forgot Password takes at least the minimum answer time; the validator refuses a control character, a look-alike letter and an inner space in the e-mail and accepts outer spaces; `JwtTokenGeneratorTests` checks the `SignInMethod` claim; `UserContextDataTests` reads it.
- **AuthenticationControllerTests**: SignIn, ForgotPassword and ResetPassword are anonymous and use the credentials rate limit; each passes its body through; the status mapping.
- **PasswordSignInValidatorsTests**: every text and limit.

### Owner click-through (Not Run until the owner runs it)

| Id | Steps | Expected | Status |
|---|---|---|---|
| M0B-1 | `/login`, a parish-site user's e-mail and password, Sign In | Home page; the account switch of the header offers no other account | Not Run |
| M0B-2 | `/login`, a wrong password | "The e-mail or password is incorrect." below the form, password cleared | Not Run |
| M0B-3 | Forgot Password?, the e-mail, Send Reset Link; open the link (`...#token=`) from the API log (Development, mail off) | Reset Password page; the token is gone from the address bar | Not Run |
| M0B-4 | Set a new password, then sign in with it on Job Portal and on the parish site | Both accept the new password | Not Run |

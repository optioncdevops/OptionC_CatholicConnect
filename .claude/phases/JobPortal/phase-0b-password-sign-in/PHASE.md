# Phase JP0b - Password sign-in (next to the CFR launch)

State: **In Progress** (started 2026-12-04) | Depends on: JP0 | Legacy pages: the Parish portal sign-in (`Parish.usp_Authentication_GetUser`) as the credential source | New objects: 2 tables, 2 procedures, 3 endpoints, 3 pages

Owner decision 2026-12-04 (JP-Q7, PHASES open item 8): "do whatever, refer other products". Donor (CFR launch + password sign-in + forgot / reset) and the Event participant portal (own sign-in) pair the CFR launch with a password sign-in, so Job Portal does too.

## 1. Who can sign in with a password (evidence, 2026-12-04)

| Person | Password today | JP0b |
|---|---|---|
| Staff, clergy, diocese and parish admins; a parishioner given sign-in access by the parish (`dbo.UserDetails`, account source kind 1) | `dbo.UserDetails.PasswordEncrypted` (parish database), checked by `dbo.fn_PasswordMatches` | **Signs in with that password** (the same password as the parish site) |
| Parish member without sign-in access, family e-mail (source kind 2) | none anywhere | No password path: the page says to ask the parish office for sign-in access, or to use CFR. No password store is invented for them |
| Organization user (source kind 3, `optionccom_ed`) | Donor / Event password | Keeps the CFR launch (organization users are CFR users); not accepted by the password page |

## 2. Design

- **Sign in** `POST Authentication/SignIn { email, password }` (anonymous, `[EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]`): the e-mail's live, unlocked `dbo.UserDetails` rows are checked with `dbo.fn_PasswordMatches`; a matching password proves **only that `dbo.UserDetails` user, not the e-mail** (an administrator can type any e-mail into a user row; security review 2026-12-04, LOG 16:10), so only the user's own kind-1 account is refreshed and signed in (`JobPortal.usp_Account_PasswordSignIn`, script 702; first written as `usp_Account_Manage` ActionId 4 in 701, a reuse moved out by 702: nothing else of the e-mail is touched or switched off) and the answer has that one account (`token`, `expiresAt`, `account`, `accounts` = [account], `requiresChoice` false). The token carries `SignInMethod = 2` (password); `GetAccounts` and `ChooseAccount` offer the other accounts of the e-mail only to a CFR launch session (`SignInMethod = 1`), so a parishioner or organization account is reached only through CFR. Every failure (unknown e-mail, wrong password, kind 2 or kind 3 only, no Job Portal account) answers **401 with one text** ("The e-mail or password is incorrect."), so the page does not reveal which e-mails exist.
- **Lockout** (new: this branch has no lockout to copy; LOG 15:45): 5 wrong passwords for one e-mail within 15 minutes lock that e-mail for 15 minutes; the locked answer is the same for a known and an unknown e-mail (401 with "Too many attempts. Try again in 15 minutes.", the minutes from `SignInLimits.LockMinutes`). The failure is counted on the hash of the stored e-mail when the user is found (script 701), and the API takes printable ASCII e-mails only, so a variant of the e-mail cannot open a second counter. **Accepted (owner rule: fix the gap, record the rest):** anyone can lock an e-mail for 15 minutes by typing wrong passwords; the CFR launch is not locked and stays the way in, and Forgot Password still works. Kept in `JobPortal.SignInThrottle` (SHA-256 of the lower-case e-mail, counts, window), cleaned by the procedure; a reset removes the lock. Procedure `JobPortal.usp_Authentication_SignIn` (one purpose, no ActionId).
- **Forgot password** `POST Authentication/ForgotPassword { email }` (anonymous, rate limited): always 200 with one neutral text ("If the e-mail belongs to an account with a password, a reset link has been sent."). For a kind-1 user a one-time token is created (`JobPortal.PasswordReset`: user id, SHA-256 token hash only, expires in 24 hours, used once; at most 3 requests per user per 60 minutes, counted under a lock per user; an earlier token stays usable until one is used (script 701); `usp_PasswordReset_Manage` 1), and the link `PasswordReset:ResetUrl#token=...` is mailed (the token in the fragment never reaches a server log or a Referer; mail is off: in Development only, the link of a mail that was not sent is logged, as Donor does). Every answer takes at least `PasswordResetLimits.MinimumAnswerMilliseconds` (1,500 ms), so the time does not tell a known e-mail either.
- **Reset password** `POST Authentication/ResetPassword { token, newPassword }` (anonymous, rate limited): a valid unused token sets `dbo.UserDetails.PasswordEncrypted` through `dbo.usp_Password_Encrypt` and marks the token used; invalid, used or expired answers 422 with one text ("The reset link is invalid or has expired."; as Diocese); a weak password 400. Scripts 699, 700, 701 (the review fixes), 702 (the password account sync as its own procedure). **One account, one password:** the reset changes the password the person uses on the parish site too; the page says so. Password rule: the Parish and Diocese rule of the same `dbo.UserDetails` password (8 to 40 characters, a lower-case and an upper-case letter, a digit and a special character); at sign-in only required and at most 40 characters, so an older password still signs in.
- Settings: `PasswordReset:ResetUrl` (Development `http://localhost:5190/reset-password`, other environments `<set-at-deployment>`), the existing `RateLimit` settings.
- Tokens: the same Job Portal token as the launch (audience JP-D8, the account id) plus the claim `SignInMethod` (1 CFR launch, 2 password; `Constant.SessionField.SignInMethod`, `UserContextData.SignInMethod`); a token without the claim is treated as a password session. The session refresh is unchanged; Choose Your Account lists the other accounts only for a CFR session, and a switch keeps the method.
- Open item (deployment): the credential rate limit keys on the client address the API sees; if the API port is reachable without the gateway, a caller can set `X-Forwarded-For` and spread its attempts. The e-mail lockout still holds; the deployment must keep the service ports closed to the outside (Platform backend note, open items).

## 3. API contract

```
POST Authentication/SignIn          <- { email, password }          -> 200 { token, account, accounts: [account], requiresChoice: false } | 401 | 429
POST Authentication/ForgotPassword  <- { email }                    -> 200 (always)
POST Authentication/ResetPassword   <- { token, newPassword }        -> 200 | 400 | 422
```

Frontend: `/login` shows the password form again (E-mail, Password, Sign In, Forgot Password link, and the existing "Open Job Portal from the CFR app hub" note and Go To CFR button when set); `/forgot-password`; `/reset-password#token=` (the token read once from the fragment and removed from the address bar). After sign-in the app goes to `/` (a password session has one account).

## 4. Work breakdown

- [x] Database: script (tables `JobPortal.SignInThrottle`, `JobPortal.PasswordReset`, procedures `JobPortal.usp_Authentication_SignIn` or an ActionId on an existing procedure, `JobPortal.usp_PasswordReset_Manage`), applied twice, database test
- [x] Backend, tests, e2e (`e2e-phase0b.ps1`: success, wrong password, unknown e-mail same answer, kind 2 refused, lockout after 5, forgot always 200, reset with a valid / used / expired token, new password works)
- [x] Frontend: Sign In, Forgot Password, Reset Password pages
- [x] Reviews (security and standards, 2026-12-04): findings fixed by script 701 and the review fixes (LOG 16:10 to 16:24)
- [ ] Notes (doc-sync), owner click-through, SUMMARY

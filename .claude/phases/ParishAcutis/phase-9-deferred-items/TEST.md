# Phase 9 - test plan and results (forgot / reset password, Sign In As)

Audit round 2, 2026-11-13. Items 7.4, 3.5 and 4.5 of `Doc/Migration/ParishAcutis/MAPPING.md`. Backend and database are built and tested; the frontend pages (reset page, Sign In row actions, auto-login pages) belong to the frontend fork and its cases are listed in section 4 as `Not Run`.

## 1. Scope and environment

Development database `optionccom_parish` (SQL Server 2022), the ParishAcutis API on the `http` profile (port 5081, Development settings), the Diocese API (5083) and the Parish API (5084) started by the script itself with `--no-build` (the connection string of each child process is taken from the SQLCMD variables of the shell, put in the environment of that child only and removed again, as `e2e-phase3.ps1` does; nothing is stored), Windows PowerShell 5.1. Mail is off (`SMTPMailConfig:SendMailFlag = 0`): no mail is sent, the tokens the script uses are inserted by the script (a random token, its SHA-256 stored like the service stores it). Scripts 075 and 076 were applied twice. Secrets: none in any file or answer.

## 2. Automated tests

| Project | Command | Result |
|---|---|---|
| Full solution build | `dotnet build CatholicConnect.slnx --no-incremental` | 0 Warning(s), 0 Error(s) |
| Full solution tests | `dotnet test CatholicConnect.slnx --no-build` | all 14 projects pass: ParishAcutis API 826 (+49) and Application 439 (+34), Diocese API 133 (+7) and Application 147 (+10), Parish API 598 (+7) and Application 327 (+10), Unified 639 (+15), Core 231, Gateway 85, the group libraries and the four skeleton projects as before |
| End-to-end, phase 9 | `e2e-phase9.ps1` against `http://localhost:5081/api/v1` and the two portal APIs | **33 cases, 33 passed, 0 failed** (first run 31 / 33: two mistakes of the script, section 5) |
| End-to-end, every phase, one at a time | `e2e-phase0..9.ps1` | 0: 27, 1: 73, 2: 79, 3: 55, 4: 61, 5: 65, 6: 54, 7: 43, 8: 16, 9: 33, all passed, 0 failed (direct to the API, not through the gateway) |

New unit tests: `PasswordResetServiceTests` (the neutral answer for known and unknown e-mails, only the hash stored and the token only in the mail, the link with and without a query, mail off or throwing, repository exception, the exact status and message of the check and of the reset), `LoginTransferServiceTests` (the id and the address of each portal, each refusal with its own status and message, a missing portal address creates nothing, no user is refused), `PasswordResetControllerTests` and `PasswordResetValidatorTests` (anonymous POST, catalog names, the password rules equal those of ChangePassword), `CreateLoginTransfer` in the Diocese and Parish controller and access tests (Read Only and no right refused), `ConsumeLoginTransferServiceTests` + controller + validator tests in each of the Diocese and Parish projects, and in Unified the mail body, both settings and the portal enum.

## 3. Cases (`e2e-phase9.ps1`, results of the run of 2026-11-13)

| Id | Result | Case and actual |
|---|---|---|
| SETUP | Pass | Temporary accounts (Acutis Admin, Read Only on Diocese and Parish, no right), seven dioceses (open, closed, no administrator, locked, inactive and no-access administrators, deleted), four parishes and a mission parish created  diocese=4202981 parish=3032608 |
| API-1.1 | Pass | ForgotPassword needs no token and answers 200 with the neutral message for an account that can reset  status=200 |
| API-1.2 | Pass | The answer is identical (same status, same message, no data) for an existing account, an unknown e-mail, a deactivated account, a locked account and a deleted account: it never says which e-mails exist  200 200 200 200 200 |
| API-1.3 | Pass | A token row appears for the existing account only (none for the unknown, deactivated, locked and deleted e-mails); it holds a 64-character lower-case hexadecimal hash, expires 30 minutes after it was made and is unused  new=1 others=0 row=1800/64/0/0 |
| API-1.4 | Pass | No answer holds a token, a token hash or a link (no 64-character hexadecimal text in any answer so far, no token field)   |
| API-1.5 | Pass | A new request marks the earlier unused tokens of the account as used: after the second request (typed in capitals: the e-mail is not case sensitive) there are two rows and exactly one of them is still unused  after1=1/1 after2=2/1 |
| API-1.6 | Pass | Rate limit: at most 3 tokens within 15 minutes per account; the fourth and fifth request create no token and still answer the same 200 neutral message  rows=3 unused=1 |
| API-1.7 | Pass | A bad body is refused with 400 and the validator text (invalid, empty and too-long e-mail); extra fields such as userId and token in the body are ignored  400 400 400 200 |
| API-2.1 | Pass | ValidateResetToken needs no token and answers 200 "The Reset Link Is Valid." for a usable token, with no side effect (the token is still unused)  status=200 |
| API-2.2 | Pass | An unknown, an expired, a used and a malformed token all answer 422 with the same message "The Reset Link Is Invalid Or Has Expired."; an empty token is 400  422 422 422 422 |
| API-2.3 | Pass | A bad body is refused with 400 (weak password, confirmation that differs, empty token, token over 256 characters) and the token is NOT consumed  400 400 400 400 |
| API-2.4 | Pass | ResetPassword with a usable token answers 200 "Password Reset Successfully." with no data; afterwards the old password no longer signs in (401), the new one does (200), the stored value changed, is not the plain text, and UpdatedBy is the account itself  reset=200 old=401 new=200 meta=2335/1 |
| API-2.5 | Pass | The token works once: the same token again answers 422 with the invalid-link message; and every other unused token of the account was marked used by the reset  unused=0 |
| API-2.6 | Pass | An expired, an unknown and a used token each answer 422 "The Reset Link Is Invalid Or Has Expired." (the same text as the check) and change nothing  422 422 422 |
| API-2.7 | Pass | A usable token of an account that was deactivated, locked or deleted after the request is refused with 422 and the password is unchanged  422 422 422 |
| API-2.8 | Pass | Two concurrent resets with the same token: exactly one wins (200) and the other is refused (422); the password is the winner's  200 422 |
| API-3.1 | Pass | Anonymous calls answer 401, a role without the Diocese / Parish right 403, and Read Only 403 (creating a transfer is a Read/Write action); nothing is created  anon=401,401 none=403,403 ro=403,403 |
| API-3.2 | Pass | A Read/Write user creates the transfer for a diocese: 200 with a transferId (a guid) and the portalUrl of the Diocese portal; the row is for portal 2, the diocese administrator, created by the signed-in Acutis user, valid for two minutes and unused  status=200 row=2/5102072/2332/120/1 |
| API-3.3 | Pass | The same for a parish: 200, a guid, the portalUrl of the Parish portal, a row for portal 3 and the parish administrator, created by the Acutis user, two minutes, unused  status=200 row=3/5102078/2332/120/1 |
| API-3.4 | Pass | The creator and the target are never taken from the request: createdBy, userId, targetUserId and transferId in the query string are ignored; every call makes a new transfer id  row=5102072/2332 |
| API-3.5 | Pass | An unknown id, a deleted diocese or parish and a mission parish (it has no administrator) answer 404 "No Record Found." and create nothing  404 404 404 404 404 404 |
| API-3.6 | Pass | Typed refusals with 409 and their own message, no data and no transfer made: a closed diocese, a diocese or parish without an administrator account, an administrator that is locked, deactivated or has no portal access  409 409 409 409 409 409 409 |
| DB-2.1 | Pass | Consume: a transfer made for the Diocese portal is neither consumed nor burned by the Parish portal, is consumed once by the Diocese portal (the account id comes back), a second consume returns nothing, and the row is kept as the audit trail  wrong=0 first=5102072 second=0 |
| DB-2.2 | Pass | An expired transfer and an unknown id return nothing; an unknown ActionId is raised with THROW 50001  expired=0 unknown=0 |
| DB-2.3 | Pass | No answer of this run holds a transfer id that was consumed or a password (no secret leaks into the answers)   |
| HTTP-4.1 | Pass | The Diocese API signs in with a transfer made for it (anonymous call): 200 with a token, the administrator of that diocese and the menu, and the token opens the session; a transfer made for the Parish portal is refused (401) here  consume=200 session=200 wrongPortal=401 |
| HTTP-4.2 | Pass | The Parish transfer refused by the Diocese API was not burned: the Parish API signs in with it (200, a token, the administrator of that parish) and the token opens the session  consume=200 session=200 |
| HTTP-4.3 | Pass | A transfer works once on each API (the second use answers 401), and an unknown transfer gives the very same 401 answer (status, message, no data)  401 401 401 |
| HTTP-4.4 | Pass | An administrator deactivated after the transfer was made is refused (401, the transfer is spent); an empty id and a text that is not a guid are refused with 400  401 400 400 |
| DB-1.1 | Pass | Every call of the two procedures answers within 400 ms with 100,000 reset tokens (1,000 accounts) and 100,000 transfers in the tables (read, create, reset, consume, consume again), and the seeded rows are rolled back (row counts back to the start)  reset read a token=0ms; reset read an unknown token=0ms; reset create a token=74ms; reset create for an unknown e-mail=0ms; reset the password=31ms; transfer create for... |
| DB-1.2 | Pass | The rolled-back seed left nothing behind (no seed account, no seed token, the transfer count equals the count before the run plus what the run made)   |
| MSG-1 | Pass | Every message of the run is a Title Case sentence that ends with a period   |
| CLEAN | Pass | After the run no temporary account, diocese, parish, right or transfer is left (the transfer count is the count before the run), the rights of the Acutis Admin role are as they were, and ports 5083 and 5084 are free  accounts=0 orgs=0 rights=0 transfers=0 admin=7/37->7/37 |

Unit-level and database-level coverage that the script cannot reach: the HTML encoding of the link and the name in the mail (`MailContentsPasswordResetLinkTests`), the trimming of the typed e-mail (`PasswordResetServiceTests`), the typed refusal of a transfer whose portal address is not configured (500, nothing created, `LoginTransferServiceTests`).

## 4. Browser cases (for the owner, `Not Run`)

| Id | Case | Steps | Expected | Status |
|---|---|---|---|---|
| UI-1 | Forgot password page | open the Acutis sign-in, choose Forgot Password, type an e-mail | the neutral toast "If The E-Mail Belongs To An Account, A Reset Link Has Been Sent." for any e-mail; no mail while the flag is off | Not Run |
| UI-2 | Reset password page | open `/reset-password?token=...` with a token made for a test account | an expired or used link says so before the form; a good link accepts a strong new password and goes to the sign-in; the same link then fails | Not Run |
| UI-3 | Sign In row action | sign in as a Read/Write Acutis user, open Diocese Details and Parish Details, choose Sign In | the portal opens in a new tab already signed in as the administrator; Read Only users have no such action; a closed diocese or an administrator who cannot sign in shows the API text | Not Run |
| UI-4 | Auto-login pages | open a used or expired link of `/auto-login?transferId=` | the 401 text and a way to the sign-in page | Not Run |

## 5. Defects found

| # | Where | Defect | Action |
|---|---|---|---|
| 1 | `e2e-phase9.ps1` first run | API-2.3 took its "unused tokens" baseline before it created an expired unused token, so the count differed by one | Fixed in the script (baseline taken right before the bad bodies) |
| 2 | `e2e-phase9.ps1` first run | DB-1.1 expected ten timing lines, the block prints nine | Fixed in the script |
| 3 | Unified `LoginTransferPortal` | `public enum LoginTransferPortal : byte` broke the formatting rule (no space before the colon of a base list, IDE0055) | Fixed (the build is the check) |
| 4 | Design note, not a defect | Hard-deleting a user that was impersonated is blocked by the foreign key of `dbo.LoginTransfer` on purpose (the audit trail); the application only soft-deletes users, the e2e scripts delete their transfers first | Recorded in the database note |

No product defect was found in phases 0 to 8 by the full re-run.

## 6. Result

Backend and database of items 7.4, 3.5 and 4.5: **Tested** (33 / 33 end-to-end cases direct and through the real Diocese and Parish APIs, 117 new unit tests in the four service test projects (ParishAcutis API +49, Application +34, Diocese +17, Parish +17) plus 15 in Unified (132 in all), build 0 / 0). Not run: the browser cases (section 4) and a run through the gateway. The reset MAIL itself was not sent (mail is off by design; the owner's SMTP values and `SendMailFlag = 1` switch it on).

# Phase 9 - summary (status at 2026-11-13)

**State: Testing.** Not Closed: the pages are not run against the live APIs and not clicked through (owner), a real reset mail was never sent (needs the owner's SMTP values), and 6.7 and 4.6 are still deferred.

## Result

Items 7.4, 3.5 and 4.5, which phase 7 left Blocked or Deferred, are built. Forgot / reset password works end to end through the API with single-use, hashed, expiring tokens and a neutral answer that never reveals whether an account exists; the mail leaves only when the flag and the SMTP values are set. An Acutis administrator can Sign In As a diocese or parish administrator: a single-use transfer that lives 2 minutes, kept for audit, consumed by the Diocese or Parish API, opened by the frontend in a new tab on `/auto-login`.

## What exists (counts)

| Kind | Count | Names |
|---|---|---|
| Scripts | 2 | `075_ParishAcutis_PasswordReset.sql`, `076_dbo_LoginTransfer.sql` (applied twice each) |
| Tables / procedures | 2 / 2 | `ParishAcutis.PasswordReset`, `dbo.LoginTransfer`, `usp_PasswordReset_Manage`, `dbo.usp_LoginTransfer_Manage` |
| Endpoints | 5 | ParishAcutis `Authentication/ForgotPassword`, `ValidateResetToken`, `ResetPassword`, `Diocese/CreateLoginTransfer`, `Parish/CreateLoginTransfer`; Diocese and Parish `Authentication/ConsumeLoginTransfer` (2 more) |
| Tests (coordinator run) | | ParishAcutis API 826, Application 439; Diocese 133 / 147; Parish 598 / 327; Unified 639; Core 231; Gateway 85 |
| End-to-end (coordinator run) | | `e2e-phase9` 33 / 33; the agent also reported phases 0 to 8 passing: 27, 73, 79, 55, 61, 65, 54, 43, 16 (phases 1 and 5 re-run by the coordinator) |
| Frontend | | `modules/password-reset`, Sign In row actions, `/auto-login` (diocese, parish), `openInNewTab`; `npm run check` in the six apps |

## Not done / open

- Browser click-through of the new pages (every `TEST.md` UI case is Not Run); a run through the gateway; actually sending a reset mail (SMTP values).
- 6.7 saint of the day (other database) and 4.6 EDV access import (other system): still Deferred until the owner asks.
- The Diocese and Parish APIs were edited additively (`ConsumeLoginTransfer`); the Parish service is also worked on by another session, so check for merge conflicts before committing.
- Owner decisions: Sign In As refused for a closed diocese; impersonated users cannot be hard-deleted.

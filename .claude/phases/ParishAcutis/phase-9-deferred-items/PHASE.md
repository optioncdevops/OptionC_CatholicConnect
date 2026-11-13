# Phase 9 - Deferred items built (2026-11-13)

State: Testing (backend and database built and tested through the APIs; frontend built, not run against the live APIs, not clicked through) | Depends on: phases 3, 4, 7, 8 | MAPPING items: 7.4, 3.5, 4.5 | Still deferred: 6.7 saint of the day, 4.6 EDV access import

The owner asked to implement the items that phase 7 had left Blocked or Deferred. Mail stays OFF by default (`SMTPMailConfig:SendMailFlag = 0`): the flows are complete, the reset mail leaves only when the owner sets the SMTP values.

## 1. Scope

| Item | Built |
|---|---|
| 7.4 Forgot / reset password | script 075: `ParishAcutis.PasswordReset` (token stored as SHA-256 hex, 30-minute expiry, single use, rate limit of 3 per user per 15 minutes) and `usp_PasswordReset_Manage`; anonymous `Authentication/ForgotPassword` (always the same neutral answer, never reveals an account), `ValidateResetToken`, `ResetPassword` (one message for unknown, expired or used token; password rules as ChangePassword; other tokens of the user invalidated); Acutis reset mail content; frontend `/forgot-password` and `/reset-password` (`modules/password-reset`) |
| 3.5 / 4.5 Sign In As diocese / parish administrator | script 076: shared `dbo.LoginTransfer` and `dbo.usp_LoginTransfer_Manage` (single use, 2 minutes, the row is kept as the audit trail, creator from the token); `POST Diocese/CreateLoginTransfer?id=` and `Parish/CreateLoginTransfer?id=` (Read/Write only); anonymous `Authentication/ConsumeLoginTransfer` added to the Diocese and Parish APIs (reuses their sign-in token code); frontend Sign In row action on the diocese and parish lists, public `/auto-login` in the diocese and parish apps |

`portalUrl` of a transfer is the full address of the auto-login page (typed settings `LoginTransfer:DioceseUrl` / `ParishUrl`, set per environment); the frontend opens `portalUrl?transferId=...` in a new tab.

## 2. Decisions taken (owner may change)

- Sign In As is refused for a closed diocese (even though its administrator can sign in normally).
- A user who was impersonated cannot be hard-deleted (foreign key of the audit table); the application only soft-deletes users.
- The reset token hash is stored as `char(64)` hex text (reuses `HashEncryption.Sha256Hex`).
- The legacy flaws are not copied: the reset link in the HTTP response, resetting any password, the user id and time in the link, the transfer id deleted after use (now kept for audit).

## 3. Definition of done

Scripts 075 and 076 applied twice and checked in the live database; build 0 / 0; all tests pass; `e2e-phase9.ps1` passes; `npm run check` in the six apps.

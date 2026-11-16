# Phase 9 - API contract: forgot / reset password and Sign In As

Items 7.4 (forgot / reset password), 3.5 and 4.5 (Sign In As a diocese or parish administrator) of `Doc/Migration/ParishAcutis/MAPPING.md`, built in audit round 2 (2026-11-13) and tested by `e2e-phase9.ps1` (33 cases, see `TEST.md`). Base URL of the Acutis API through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`); the Diocese and Parish APIs answer the consume action on `http://localhost:5083/api/v1/` and `http://localhost:5084/api/v1/` (gateway `/diocese` and `/parish`). The envelope is the usual one (`statusCode`, `statusMessage`, `resultData`, `errors`); the toast rule F-11 applies: show `statusMessage` unchanged, titled with the page title.

## 1. Forgot password and reset password (Acutis API, no token needed)

The three actions are **anonymous**: the user cannot sign in. Mail is switched off by default (`SMTPMailConfig:SendMailFlag = 0`): no mail leaves the system until the owner sets the SMTP values and the flag; with the flag off a reset request still creates its token row, only the mail is not sent. The token is **never** part of an answer; the only place that carries it is the link in the mail: `{PasswordReset:ResetUrl}?token={token}` (a 64-character lower-case hexadecimal text). `PasswordReset:ResetUrl` is the address of the frontend page `/reset-password` of the Acutis app (`http://localhost:5181/reset-password` in Development; `<set-at-deployment>` in Pilot, Staging and Live).

### `POST Authentication/ForgotPassword`  body `{ "email": "user@example.org" }`

- **200**, always, the same answer whether or not the e-mail belongs to an account that may sign in: `statusMessage` = **"If The E-Mail Belongs To An Account, A Reset Link Has Been Sent."**, no `resultData`. An unknown, deactivated, locked or deleted account gets the same answer and no token. Show the message unchanged.
- **400** `statusMessage` "Invalid Request." with `errors[{ field: "Email", message }]`: "Email Is Required.", "Email Is Too Long." (more than 255), "Enter A Valid Email Address." (see `ParishAcutisMessages.EmailInvalid`; the same texts as the sign-in).
- **500** "An Internal Server Error Occurred." (the same 500 for every e-mail).
- Rate limit (server side, invisible to the page): at most 3 tokens per account within 15 minutes; a 4th request creates no token and answers the same 200. A new request marks the earlier unused tokens of the account as used (only the newest link works). The token is valid for 30 minutes.

### `POST Authentication/ValidateResetToken`  body `{ "token": "<64 hex characters from the link>" }`

For the reset page: call it when the page opens with `?token=`, to show "link expired" before the user types a password.

- **200** "The Reset Link Is Valid." (no data; nothing is consumed).
- **422** "The Reset Link Is Invalid Or Has Expired." for an unknown, used, expired or malformed token, and for an account that was deactivated, locked or deleted since the request (one message for every reason).
- **400** "Reset Token Is Required." / "Reset Token Is Too Long." (empty, or more than 256 characters).

### `POST Authentication/ResetPassword`  body `{ "token": "...", "newPassword": "...", "confirmPassword": "..." }`

- **200** "Password Reset Successfully." (no data). The token is spent, every other unused token of the account is spent, the old password stops working and the new one signs in. The user is **not** signed in by the reset: send them to the sign-in page.
- **422** "The Reset Link Is Invalid Or Has Expired." (the same text as the check; also when two requests use one token at the same moment: exactly one wins).
- **400** `errors[]` with the field texts (the same rules as `Authentication/ChangePassword`): `Token` ("Reset Token Is Required." / "Reset Token Is Too Long."), `NewPassword` ("Password Is Required.", "New Password Must Be At Least 8 Characters.", "Password Is Too Long." for more than 40, "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character."), `ConfirmPassword` ("New Password And Confirm Password Do Not Match."). A 400 does **not** consume the token.
- The new password may equal the old one (the reset does not know it).

## 2. Sign In As (Acutis API, token needed, Read/Write)

An Acutis administrator opens the Diocese or the Parish portal as the administrator of one diocese or parish. The frontend asks the Acutis API for a **transfer**, then opens `{portalUrl}?transferId={transferId}` in a new tab; the portal's auto-login page posts the id to its own API (section 3) and receives the sign-in answer. A transfer works **once**, expires after **2 minutes**, and only for the portal it was made for. The row is kept as the audit trail (who signed in as whom, when).

### `POST Diocese/CreateLoginTransfer?id={dioceseId}` and `POST Parish/CreateLoginTransfer?id={parishId}`

The id is in the **query string**, there is no body. Rights: the feature right of the page (**Diocese** feature 3, **Parish** feature 4): Read/Write only; Read Only and no right answer **403** "You Do Not Have Permission To Perform This Action."; no token 401. Hide the Sign In row action when `accessRight` of the menu entry is not 1. Never send `createdBy`, `userId` or any id of a user: the creator is the token user.

- **200** "Transfer Created Successfully." with `resultData` = `{ "transferId": "11111111-2222-3333-4444-555555555555", "portalUrl": "http://localhost:5183/auto-login" }`. `portalUrl` is the FULL address of the auto-login page of the portal, the `/auto-login` path included (the frontend appends only the query string, never a path), taken from `LoginTransfer:DioceseUrl` or `LoginTransfer:ParishUrl` of the API (Development: `http://localhost:5183/auto-login` and `http://localhost:5184/auto-login`; `<set-at-deployment>` elsewhere). Open `portalUrl + "?transferId=" + transferId`.
- **404** "No Record Found." for an unknown id, a deleted diocese or parish, and a **mission parish** (only a main parish has an administrator).
- **409**, nothing is created, each with its own text: "A Closed Diocese Cannot Be Signed In To." (diocese only), "There Is No Administrator Account To Sign In As.", "The Administrator Account Cannot Sign In Now." (the administrator is deleted, deactivated, locked, has no portal access, or belongs to another diocese or parish).
- **500** "An Internal Server Error Occurred." (also when the portal address is not configured).

## 3. Consume the transfer (Diocese API and Parish API, anonymous)

### `POST Authentication/ConsumeLoginTransfer`  body `{ "transferId": "<guid>" }`

Called by the **auto-login page of the Diocese app** (port 5183, route `/auto-login`) and of the **Parish app** (port 5184, route `/auto-login`) on `Diocese` and `Parish` API respectively. Anonymous (the page has no token yet).

- **200** "Signed In Successfully." with the same `resultData` as that API's `Authentication/SignIn`: `{ user, roles, menu, token, expiresAt }`; the user is the administrator of the diocese or parish, signed in with the primary role. Store the session exactly as after a normal sign-in, then go to the dashboard.
- **401** "Unauthorized Access." for **every** failure and nothing else: unknown id, a transfer already used, expired, made for the other portal (it is neither consumed nor burned by the wrong portal), or an account that cannot sign in now. The page shows the message and offers the sign-in page.
- **400** "Transfer Id Is Required." for an empty guid; a text that is not a guid is a 400 from the framework (the page never sends one: it reads the id from the query string and posts it as it is only when it looks like a guid).

## 4. Not in the answers, never

No token, token hash, password, encrypted password, transfer id of a refused call, or user id of the target appears in any answer except the 200 of the sign-in itself (token and user) and the transfer id returned to its creator. Mail content is built in `CatholicConnect.Unified/MailService/MailContents.cs` (`PasswordResetSubject`, `PasswordResetLink`).

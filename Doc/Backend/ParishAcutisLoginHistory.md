# ParishAcutis login history and Last Login

Added on 2026-12-01 (script `639_ParishAcutis_UserLoginHistory.sql`) at the owner's request: the Acutis portal records who signed in, when, from which address and browser, and the User Details grid shows each user's latest sign-in.

## What is stored

| Where | What |
|---|---|
| `ParishAcutis.UserLoginHistory` | One row per allowed sign-in: `UserId` (foreign key to `ParishAcutis.UserDetails`, deleted with the account), `LoginOn` (UTC), `IpAddress` (up to 45 characters), `Browser` (the User-Agent, up to 300 characters). Index on (`UserId`, `LoginOn` descending). |
| `ParishAcutis.UserDetails.LastLoginOn` | The time (UTC) of the latest allowed sign-in; empty for a user who never signed in. |

## When a row is written

- Only after `Authentication/SignIn` accepted the password and the account is active and not locked. A wrong password, a disabled account and a locked account write nothing.
- The procedure `ParishAcutis.usp_Authentication_RecordLogin` inserts the history row and sets `LastLoginOn` in one transaction.
- If writing the history fails, the error is logged and the user is still signed in.
- Sign In As (Diocese and Parish) and the password reset create no Acutis session, so they record nothing.

## Where the address and browser come from

The API reads them from the request (never from the body): the address is the last valid `X-Forwarded-For` value (the entry the gateway appends; earlier values are written by the caller and are ignored), else the connection's remote address; the browser is the `User-Agent` header without control characters. Both are cut to the column sizes.

## In the User Details grid

`User/GetUsers` and `User/GetUser` return `lastLoginOn`; the list sorts on it (`sortBy=lastLoginOn`, a user who never signed in comes last when descending). The grid column is "Last Login" (the browser's time zone, a dash when empty).

Check script: `Source/Tests/Database/ParishAcutis/user-login-history/db-test-639-login-history.sql`.

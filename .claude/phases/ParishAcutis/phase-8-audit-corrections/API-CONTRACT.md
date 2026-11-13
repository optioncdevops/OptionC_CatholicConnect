# Phase 8 - API contract for the frontend (`parish-acutis`): audit corrections (2026-11-12)

What the re-audit of the Acutis portal against the legacy system (`D:\Project\OptionC_CHMS`) changed in the ParishAcutis API. Built and tested against the real API and the development database: `e2e-phase8.ps1` (16 / 16), plus the extended `e2e-phase5.ps1` (65 / 65), `e2e-phase2.ps1` (79 / 79) and `e2e-phase4.ps1` (61 / 61), all direct on 2026-11-12. Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. The envelope, the toast rule (page title + `statusMessage` unchanged, Title Case) and the 401 / 403 rules are those of phases 1 to 7.

## 1. Own profile: `GET Authentication/GetProfile` (new, script 071)

Any signed-in Acutis user may call it: **no feature right is needed** (a role with no right on any page still reads it) and the user is the one in the token, never a value of the request (a `userId`, `id` or `email` in the query string is ignored). 401 for no token, a bad token, or an account that was deactivated or locked after sign-in (the account is re-read from the database). 200 `resultData`:

```json
{ "firstName": "Ada", "middleName": "Marie", "lastName": "Lovelace", "gender": 1, "email": "ada@example.org", "roleName": "Clerical",
  "homePhone": "5550000001", "cellPhone": "5550000002", "officePhone": "5550000003", "address1": "1 Analytical Way", "address2": "Suite 2",
  "city": "Londonville", "stateName": "Alabama", "countryName": "United States", "zipCode": "12345", "hasPhoto": true }
```

- Exactly these 16 fields. `gender` is `0` male, `1` female or `null`; every field except `firstName`, `lastName`, `email`, `roleName` and `hasPhoto` is `null` until the user form has saved it (the go-live administrator has none). No password, encrypted password, hash, photo file name, identifier or audit column is ever sent.
- 404 "No Record Found." when the user has no row (not expected for a valid token).
- Use it for the **read-only contact panel of `/profile`** (the legacy page showed the photo, name, role and these fields) and `hasPhoto` to decide whether to fetch the photo. Keep the existing profile content (name, e-mail, role from `GetSession`) working while the call loads.

## 2. Own photo: `GET Authentication/GetMyPhoto` (new, script 071)

Same access rules as `GetProfile` (no feature right; the token user only). 200 returns the **image file itself** (`image/png` or `image/jpeg`, `X-Content-Type-Options: nosniff` as for `User/GetPhoto`), not the envelope; it needs the bearer token, so fetch it like `User/GetPhoto` (blob + object URL, shared `useObjectUrl`), never as an `<img src>` link. **404 "No Record Found."** (envelope) when the user has no photo or the recorded file is missing: show initials. 401 as above. Use it for the **header avatar** and the profile page. `User/GetPhoto?id=` of **another** user still needs the User Details right.

## 3. Country list: `GET Lookup/GetCountries` (changed, script 072)

The answer is the same shape; the **United States (id 1) is the first item** and the other active countries follow by name (the legacy order). `GetStates` is unchanged. Nothing to change in the forms except that the default country select now opens on the first item as before.

## 4. Data Acquisition: the Parish Role node no longer shows the parish portal's roles (script 069)

`SupportData/GetSupportData?supportDataId=2` (and 1) lists only the global roles; a role that a **parish added in the Parish portal** is not listed, not found by id, cannot be renamed or deleted from this screen (404 "No Record Found.") and its name no longer blocks a global role of the same name. The `inUse` flag of a **role**, a **country** and a **state** is also true when the Parish portal refers to it (rights of the Parish portal, a family or a user profile address): the Delete action stays disabled for those rows, as before for other uses; a direct delete answers 409 "This Role / Country / State Is In Use And Cannot Be Deleted.". Script 074 also lets two different parishes have a role of the same name (a unique index had wrongly covered parish roles).

## 5. Parish delete: families and members (script 070)

`DELETE Parish/DeleteParish?id=` answers **409 "This Parish Still Has Families Or Members And Cannot Be Deleted."** while the parish has a family or a member of the Parish portal (after the existing mission-parish, pastor / clergy and other-users refusals); the parish list's `inUse` is true for such a parish, so the Delete menu item is disabled by the existing rule (`disabled: inUse`). No new field. The Users page of a parish still lists every live account of the parish (the audit's proposal to list only accounts with portal access was not applied, see the audit decisions in `PHASE.md`).

## 6. User Rights, Parish portal

New `portalId = 3` and the `GetRightParishes` action: see the addendum at the end of `.claude/phases/ParishAcutis/phase-5-user-rights/API-CONTRACT.md`.

## Not changed on purpose (decisions, not defects)

- **Search** of the grids stays a **prefix** match (SARGable, backend rule 0.28); the legacy "contains" over every column is not reproduced.
- **Export**: the shared `DataTable` exports the current page as CSV; Excel / PDF / print exports of the legacy grids and the "export every matching row" need a decision (see `PHASE.md`).
- Diocese motto stays 50 characters (legacy 100), codes 20, landline 20: the validators already use the new limits, no silent truncation.

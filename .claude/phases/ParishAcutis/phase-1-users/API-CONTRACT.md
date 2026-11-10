# Phase 1 - API contract for the frontend (`parish-acutis`)

Built and tested against the real API and database (`e2e-phase1.ps1`, 73 / 73). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `{Controller}/{Action}`, ids and filters go in the **query string**, bodies are JSON camelCase except the two multipart actions.

## Envelope (every answer except the photo file)

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast (frontend F-11); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` = "Invalid Request.", `errors` = `[{ "field": "FirstName", "message": "First Name Is Required." }]`. `field` is the PascalCase property name of the DTO (`FirstName`, `CellPhone`, `ConfirmPassword`, `Photo`, `PageSize`, ...); map it to the camelCase form field. Use `errors[].message` for the field text.
- 401: no or bad token ("Unauthorized Access."). 403: the role has no right on User Details, or has Read Only and the action writes ("You Do Not Have Permission To Perform This Action."). 500: "An Internal Server Error Occurred.".
- Rights: menu feature **User Details** (feature 5). Read Only: `GetUsers`, `GetUser`, `GetRoles`, `GetPhoto` allowed, `SaveUser`, `UpdateUser`, `DeleteUser` answer 403 (hide or disable the buttons when the menu entry has `accessRight` 2). `Lookup/*` needs only a signed-in user.

## Lookup (signed in is enough)

| Call | Answer `resultData` |
|---|---|
| `GET Lookup/GetCountries` | `[{ "countryId": 1, "countryName": "United States", "countryCode": "US", "hasStates": true }]` (about 230, ordered by name; `countryCode` may be null). `hasStates` tells the form whether the state select is required (United States, Canada: true; most others false) |
| `GET Lookup/GetStates?countryId=1` | `[{ "stateId": 5, "stateName": "California", "stateCode": "CA" }]` ordered by name; `[]` for a country without states or an unknown country (still 200). US 56 rows (includes Armed Forces entries), Canada 13 |

Both lists are small: fetch once and cache (TanStack Query, long `staleTime`); fetch states when the country changes.

## User

### `GET User/GetUsers` (paged list)

Query: `pageNumber` (default 1, >= 1), `pageSize` (default 10, 1 to 100), `search` (optional, max 100), `sortBy` (optional), `sortDescending` (`true` / `false`, default false).

- **`sortBy` whitelist**: `name` (default: last name, then first name), `email`, `role` (role name), `status` (`isActive`). Any other letters-and-digits value is ignored (sorted by name); a value with other characters is 400. Every order ends with the id, so pages never overlap.
- **`search`**: prefix match (the start of the last name, the first name or the e-mail), not "contains". Empty / omitted = no search.
- Answer 200, `resultData`:

```json
{ "items": [ { "userId": 9, "firstName": "Eve", "lastName": "Tester", "email": "eve@example.org", "roleId": 37, "roleName": "Member Service", "isActive": true, "officePhone": "(555) 123-4568" } ],
  "totalCount": 42, "pageNumber": 1, "pageSize": 10 }
```

`officePhone` is null for a user whose profile was never saved (the first administrator). The legacy grid columns map to: Name = `lastName, firstName` (build "Last, First" in the table cell), Email, Phone = `officePhone`, Role = `roleName`, Status = `isActive` (Active / Inactive). No password, hash or address is ever in a row.

### `GET User/GetUser?id=9`

200 `resultData`: the list row fields plus

```json
{ "middleName": "Mid", "gender": 1, "homePhone": "(555) 100-2000", "cellPhone": "(555) 123-4567", "address1": "1 Main Street", "address2": "Suite 2",
  "city": "Springfield", "stateId": 5, "countryId": 1, "zipCode": "12345-6789", "hasPhoto": true }
```

Profile fields (`middleName`, `gender`, phones, address, `stateId`, `countryId`, `zipCode`) are null for a user without a saved profile. `gender`: 0 male, 1 female. 404 "No Record Found." for an unknown or deleted id. Never a password, hash or photo file name.

### `GET User/GetRoles`

200 `resultData`: `[{ "roleId": 36, "roleName": "Acutis Admin" }, ... 37 Member Service, 38 Developer PM, 39 Developer, 40 Clerical ]` (only these five; use it for the Role select, never a hard-coded list).

### `GET User/GetPhoto?id=9`

200: the **image file itself** (`Content-Type: image/png` or `image/jpeg`, `X-Content-Type-Options: nosniff`), not the envelope. 404 with the envelope ("No Record Found.") when the user is unknown or has no photo (`hasPhoto` false). It needs the bearer token, so an `<img src>` cannot be used: fetch it with `httpClient` as a blob and use `URL.createObjectURL` (revoke it on unmount). The caller needs the User Details right (read).

### `POST User/SaveUser` (multipart/form-data)

Content type `multipart/form-data` (let the browser set the boundary; do **not** send JSON). Field names are the camelCase names below (matched case-insensitively). Send an optional field only when it has a value (an empty string is read as "not given").

| Field | Required | Rule (server, authoritative) |
|---|---|---|
| `firstName` | yes | max 100 |
| `middleName` | no | max 50 |
| `lastName` | yes | max 100 |
| `gender` | yes | `0` male or `1` female |
| `homePhone` | no | if given: digits, spaces, `+ ( ) - .`, max 20, at least 10 digits |
| `cellPhone` | yes | same as home phone (label "Mobile Number") |
| `officePhone` | yes | same (label "Work Phone") |
| `address1` | yes | max 150 |
| `address2` | no | max 150 |
| `city` | yes | max 50 |
| `countryId` | yes | an active `countryId` of `GetCountries` |
| `stateId` | when the country `hasStates` | must be a state of that country; omit for a country without states |
| `zipCode` | yes | max 20; for the United States (`countryId` 1) `12345` or `12345-6789`; free text for other countries |
| `email` | yes | valid address, max 255, unique among live users (also the sign-in name) |
| `roleId` | yes | one of the `GetRoles` ids |
| `isActive` | no | `true` (default) / `false`; honoured on create |
| `password` | yes | 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character |
| `confirmPassword` | yes | equal to `password` |
| `photo` (file part) | no | PNG or JPEG only (`.png`, `.jpg`, `.jpeg`; the file content must really be that type), at most 1,048,576 bytes (1 MB) |

Never send `createdBy`, a user id, flags or a diocese: they are ignored; the creator is the signed-in user.

Answers: **201** `"Saved Successfully."`, `resultData` = the new user id. 400 validation (field messages, e.g. "Mobile Number Is Required.", "Photo Must Be 1 MB Or Smaller.", "Photo Must Be A PNG Or JPEG Image."). **409** "A User With This Email Already Exists.". **422** "The Role Must Be An Acutis Role." / "The Selected Country Is Not Valid." / "State Is Required For The Selected Country." / "The Selected State Does Not Belong To The Country.". 403, 401, 500 as above.

### `PUT User/UpdateUser` (multipart/form-data)

Same fields as `SaveUser` **except** `password` and `confirmPassword` (the password is not changed here; an admin password reset belongs to phase 7), plus:

| Field | Required | Meaning |
|---|---|---|
| `id` | yes | the user id (> 0) |
| `removePhoto` | no | `true` removes the current photo (ignored when a new `photo` is sent, which replaces it) |

Without a `photo` part and without `removePhoto` the current photo stays. It changes only what the form edits (never the password, the creator or the flags). Answers: **200** `"Updated Successfully."`; 404 "No Record Found."; 409 "A User With This Email Already Exists." or "The Last Active Acutis Administrator Cannot Be Deleted, Deactivated Or Given Another Role." (the last active Acutis Admin cannot be set inactive or moved to another role); 422 and 400 as for `SaveUser`; 403, 401, 500.

### `DELETE User/DeleteUser?id=9`

200 `"Deleted Successfully."` (soft delete; the photo file is removed). 404 "No Record Found." (unknown or already deleted). **409** "You Cannot Delete Your Own Account." (the signed-in user) or "The Last Active Acutis Administrator Cannot Be Deleted, Deactivated Or Given Another Role.". The list should refetch after a 200 and show the API message for the others (toast type from the status code).

## Notes for the pages

- **List** (`/user-details`): `DataTable` with the `server` prop; send `pageNumber`, `pageSize`, `search` (debounced), `sortBy` (`name`, `email`, `role`, `status`), `sortDescending`. Row actions Edit / Delete (confirm before delete).
- **Form** (`/user-details/new`, `/user-details/:id`): load `GetRoles` and `GetCountries` once; `GetStates` when the country changes and `hasStates`; on edit load `GetUser`. Edit mode has no password fields. Photo: preview with a blob URL; the client may check type and size but the server answers are authoritative (show them unchanged). Build the multipart body with `FormData` and `append` only non-empty values; booleans as `'true'` / `'false'`.
- **Profile / change password** (item 1.5): no new API; use `Authentication/GetSession` and `Authentication/ChangePassword` from phase 0 (the session has no photo or phone, so the read-only profile shows what the session has).
- The e-mail is unique across all live accounts of every portal; the 409 message covers it.
- Mock mode needs these exact texts and shapes (frontend F-9).

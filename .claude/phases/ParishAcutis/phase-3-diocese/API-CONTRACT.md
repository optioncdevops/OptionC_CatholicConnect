# Phase 3 - API contract for the frontend (`parish-acutis`): Diocese management

Built and tested against the real API and database (`e2e-phase3.ps1`, 54 / 54 direct and 54 / 54 through the gateway). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `{Controller}/{Action}` (the controller is `Diocese`), ids and filters go in the **query string**. Add and edit are **multipart/form-data** (the logo is a file part), the other calls have no body.

## Envelope and rights (same as phases 1 and 2)

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled with the page name ("Diocese Details" for the form, "Diocese Users" for the users page); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` = "Invalid Request.", `errors` = `[{ "field": "Code", "message": "Diocese Code Is Required." }]` (`field` is the PascalCase DTO property). Do not compare messages against the raw body: JSON escapes `+` as `+`.
- 401 only signs the user out. 403: the role has no right on the **Diocese** feature (menu feature 3) or has Read Only and the action writes. 500: "An Internal Server Error Occurred.".
- Rights: Read Only may call `GetDioceses`, `GetDiocese`, `GetDioceseOptions`, `GetDioceseUsers`, `GetLogo`; `SaveDiocese`, `UpdateDiocese`, `DeleteDiocese` answer 403 (hide or disable Add / Edit / Delete when the menu entry has `accessRight` 2). Role 36 (Acutis Admin) has Read/Write.
- **Never send** `createdBy`, `updatedBy`, a user id, `adminUserId`, `roleId`, `dioceseId`, a hash or a flag: they are not part of the request and are ignored. The administrator account is addressed through the diocese.
- **No password, hash, account id or stored file name is ever returned.** The edit form is never pre-filled with a password.
- Dates: send `yyyy-MM-dd` (no time zone); results hold dates as `2000-01-15T00:00:00`: cut the date part.

## Calls

### `GET Diocese/GetDioceses` (paged list)

Query: `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100), `sortBy`, `sortDescending`, `isClosed` (`true` only closed, `false` only open, omitted all).

- **`sortBy` whitelist**: `name` (default), `code`, `startedOn`, `establishedOn`; any other letters-and-digits value falls back to `name`; a value with other characters is 400. Every order ends with the id.
- **`search`**: prefix match on the **code or the name** (start of the text, not "contains").
- 200 `resultData`: `{ "items": [ { "id": 2, "code": "DIO/AOAJ/0001", "name": "...", "startedOn": "2000-01-15T00:00:00", "establishedOn": "...", "mobile": "(555) 123-4567", "addressLine1": "...", "addressLine2": null, "city": "...", "email": "...", "isClosed": false, "inUse": false } ], "totalCount": 9, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }`.
- `inUse` **true** = the diocese has parishes, vicariates or users other than its administrator: **disable Delete** (the server refuses it, 409). Legacy columns: Id (`code`), Diocese Name, Start Date, Establishment Date, Mobile, Address (`addressLine1, addressLine2, city`); added: e-mail and the closed flag. Bind the `DataTable` `server` prop with debounced search.

### `GET Diocese/GetDiocese?id=2`

200 `resultData`: `{ "id", "code", "name", "motto", "startedOn", "establishedOn", "addressLine1", "addressLine2", "city", "stateId", "zipCode", "countryId", "email", "mobile", "phone", "fax", "website", "isClosed", "hasLogo", "adminEmail", "adminFirstName", "adminLastName", "adminGender" }` (`adminGender` 0 male, 1 female; the admin fields are null when the diocese has no administrator account, then an update needs a password). 404 "No Record Found.". Fills the edit form; show the logo with `GetLogo` when `hasLogo`.

### `GET Diocese/GetDioceseOptions`

200 `resultData`: `{ "countries": [ { "countryId": 1, "countryName": "United States", "countryCode": "US", "hasStates": true } ], "states": [ { "stateId": 5, "countryId": 1, "stateName": "California" } ] }`: the active countries by name (about 232) and every active state (69) with its country, in one call (long `staleTime`). **Filter the State select by the selected country** (the legacy listed all states); a country with `hasStates` false needs no state (`stateId` omitted).

### `GET Diocese/GetDioceseUsers?id=2` (paged)

Query: `id` (**required**), `pageNumber`, `pageSize`, `search` (prefix of last name, first name or e-mail), `sortBy` (`name` default = last name then first name, `email`, `role`, `status`; unknown falls back to name), `sortDescending`.

- 200 `resultData`: `{ "dioceseName": "...", "items": [ { "userId": 7, "firstName": "Ada", "lastName": "Admin", "email": "...", "roleId": 1, "roleName": "Admin", "isActive": true, "isLocked": false, "isAdministrator": true } ], "totalCount": 3, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }`. Only the diocese's Diocese-portal users (not parish users, not deleted). Columns: Name (`lastName, firstName`), Role, Email, Active, Locked (the legacy "Disabled" has no column; **no Password column**). Use `dioceseName` for the page title. 404 "No Record Found." for an unknown diocese, 400 for `id` < 1. No sign-in button (Deferred).

### `GET Diocese/GetLogo?id=2`

200 the image file (`image/png` or `image/jpeg`, `X-Content-Type-Options: nosniff`); 404 JSON envelope when the diocese has no logo or does not exist. Fetch it as a blob with the token (an `<img src>` cannot send it), as the user photo.

### `POST Diocese/SaveDiocese` (multipart/form-data)

| Field (form key) | Required | Rule (server, authoritative) |
|---|---|---|
| `code` | yes | max **20**, unique among dioceses |
| `name` | yes | max 250, unique among dioceses |
| `motto` | no | max **50** |
| `startedOn`, `establishedOn` | yes | not in the future; establishment not before start |
| `addressLine1` | yes | max 255 |
| `addressLine2` | no | max 255 |
| `city` | yes | max **50** |
| `countryId` | yes | an active country |
| `stateId` | **only when the country has states** (`hasStates` of `GetDioceseOptions`) | a state of that country; omit it for a country without states (the State select is then hidden or disabled and `stateId` is not sent); sent for a country without states, or with a state of another country, it answers 422 "The Selected State Does Not Belong To The Country."; missing for a country with states: 422 "State Is Required For The Selected Country.". `stateId` is **null** in `GetDiocese` for a country without states (proven by `e2e-phase3.ps1` API-2.10, 2026-11-10) |
| `zipCode` | yes | max 10; for the United States (`countryId` 1) `12345` or `12345-6789` |
| `email` | yes | e-mail, max 255 |
| `mobile` | yes | at least 10 digits, digits and `+ ( ) - . space` only, max 20 |
| `phone` | no | same rule when given |
| `fax` | no | digits only, max 15 |
| `website` | no | `http` or `https` URL, max 255 |
| `isClosed` | no | `true` / `false` (the "Temporarily Closed" switch) |
| `adminFirstName`, `adminLastName` | yes | max 100, any characters (no "letters only") |
| `adminGender` | yes | `0` male, `1` female |
| `adminEmail` | yes | e-mail, max 255, unique among all accounts |
| `password`, `confirmPassword` | yes | 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and **any** special character; both equal |
| `logo` (file part) | no | PNG or JPEG by content **and** extension (`.png`, `.jpg`, `.jpeg`), at most 1 MB |

One transaction creates the diocese, its administrator account (role 1, Diocese portal access, password stored only as a hash), its settings row and its default rights. Answers: **201** "Saved Successfully.", `resultData` = the new id (go back to the list). 400 validation. **409** "A Diocese With This Code Already Exists." / "A Diocese With This Name Already Exists." / "A User With This Email Already Exists." (any letter case; concurrent double submits give one 201 and one 409). **422** "The Selected Country Is Not Valid." / "State Is Required For The Selected Country." / "The Selected State Does Not Belong To The Country.". 401, 403, 500.

### `PUT Diocese/UpdateDiocese` (multipart/form-data)

The same fields plus `id` (> 0) and `removeLogo` (`true` removes the current logo; ignored when a new `logo` is sent). **`password` and `confirmPassword` are optional: leave them empty to keep the password**; when typed they follow the policy above and the hash is replaced. The administrator account is changed through the diocese (first and last name, gender, e-mail). Fields the form does not edit (bishop, secretary, vicar general, category, history, notes) are never touched.

Answers: **200** "Updated Successfully.". 404 "No Record Found.". 409 / 422 as above, plus **422** "A Password Is Required To Create The Administrator Account Of This Diocese." (the diocese has no administrator account and no password was sent). 400, 401, 403, 500. Replacing or removing the logo deletes the old file on the server.

### `DELETE Diocese/DeleteDiocese?id=2`

**200** "Deleted Successfully." (the diocese and its administrator account are soft deleted, nothing else; the logo file is removed). 404 "No Record Found.". **409** "This Diocese Cannot Be Deleted Because It Still Has Parishes, Vicariates, Mission Parishes Or Users." (no change made). Confirm before delete; refetch the list after a 200; show the API message for the others.

## Notes for the pages

- Routes of the legacy: list `/diocese-details`, form `/add-diocese-details/:id` (here `/diocese-details/new` and `/diocese-details/:id` as in the users module), users `/diocese-users/:id`; remove `diocese-details` from `PENDING_PATHS`. Page titles "Diocese Details", "Diocese Users" (Title Case labels everywhere).
- Form panels as the legacy: Basic Information (logo, code, name, motto, start date, establishment date), Address Details, User Account (administrator), and the "Temporarily Closed" switch. On edit the code stays editable (Acutis administrators may change it). No password is shown on edit; label the password pair "New Password" / "Confirm New Password" with a hint "Leave empty to keep the current password".
- Mock mode needs these texts and shapes (frontend F-9) including the refusals above.
- The legacy "Sign In" button (sign in as the diocese administrator) is **Deferred** (phase 7): do not build it.

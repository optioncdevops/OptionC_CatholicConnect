# Phase 4 - API contract for the frontend (`parish-acutis`): Parish management

Built and tested against the real API and a database (`e2e-phase4.ps1`, 58 / 58 direct and 58 / 58 through the gateway, on a local copy of the schema: scripts 033 to 035 are still to be applied to the development database, see `LOG.md`). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `{Controller}/{Action}` (the controller is `Parish`), ids and filters go in the **query string**. Add and edit are **multipart/form-data** (the logo is a file part), the other calls have no body. The shapes follow `phase-3-diocese/API-CONTRACT.md` (same envelope, same rights, same logo handling): only the differences are repeated.

## Envelope and rights (same as phases 1 to 3)

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled with the page name ("Parish Details" for the form, "Parish Users" for the users page); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` = "Invalid Request.", `errors` = `[{ "field": "Email", "message": "Parish Email Is Required." }]` (`field` is the PascalCase DTO property). 401 only signs the user out. 403: the role has no right on the **Parish** feature (menu feature 4) or has Read Only and the action writes. 500: "An Internal Server Error Occurred.".
- Rights: Read Only may call `GetParishes`, `GetParish`, `GetParishOptions`, `GetParishUsers`, `GetLogo`; `SaveParish`, `UpdateParish`, `DeleteParish` answer 403 (hide or disable Add / Edit / Delete when the menu entry has `accessRight` 2). Role 36 (Acutis Admin) has Read/Write.
- **Never send** `createdBy`, `updatedBy`, a user id, `adminUserId`, `userId`, `roleId`, a hash or a flag: they are not part of the request and are ignored. **The administrator account is addressed through the parish**: no account id exists in any request or result.
- **No password, hash, account id or stored file name is ever returned.** The edit form is never pre-filled with a password.
- Dates: send `yyyy-MM-dd`; results hold dates as `1990-03-01T00:00:00`: cut the date part.

## Calls

### `GET Parish/GetParishes` (paged list across every diocese)

Query: `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100), `sortBy`, `sortDescending`, `dioceseId` (omitted = every diocese, > 0 when given).

- **`sortBy` whitelist**: `name` (default), `code`, `dioceseName`, `startedOn`, `establishedOn`; any other letters-and-digits value falls back to `name`; a value with other characters is 400. Every order ends with the id. `dioceseName` orders by the diocese then the parish name.
- **`search`**: prefix match on the **parish name or the code** (start of the text, not "contains"), any letter case.
- Only **main parishes** are listed (mission parishes belong to the Diocese portal; each row carries their count).
- 200 `resultData`: `{ "items": [ { "id": 12, "dioceseId": 2, "dioceseName": "...", "code": "PAR/0001", "name": "...", "startedOn": "1990-03-01T00:00:00", "establishedOn": "1991-05-02T00:00:00", "mobile": "(555) 222-3333", "addressLine1": "...", "addressLine2": null, "city": "...", "email": "...", "missionParishCount": 2, "inUse": true } ], "totalCount": 31, "pageNumber": 1, "pageSize": 10, "totalPages": 4 }`.
- `inUse` **true** = the parish has mission parishes, a pastor or clergy, or accounts other than its administrator: **disable Delete** (the server refuses it with 409). Legacy columns: Id (`code`), Parish (`name`, link to the users page), Diocese (`dioceseName`), Start Date, Establishment Date, Mobile Number, Address (`addressLine1, addressLine2, city`). Add a **Diocese filter** select (from `GetParishOptions`) and bind the `DataTable` `server` prop with debounced search. Not listed: the legacy sign-in and EDV buttons (Deferred).

### `GET Parish/GetParish?id=12`

200 `resultData`: `{ "id", "dioceseId", "dioceseName", "code", "name", "patron", "startedOn", "establishedOn", "addressLine1", "addressLine2", "city", "stateId", "zipCode", "countryId", "mobile", "landline", "email", "website", "isMemberRegistrationEnabled", "hasLogo", "pastorName", "missionParishCount", "clergyCount", "adminEmail", "adminFirstName", "adminLastName", "adminGender" }` (`adminGender` 0 male, 1 female; the admin fields are null when the parish has no administrator account, then an update needs a password). 404 "No Record Found." (unknown, deleted, or a mission parish). Fills the edit form; show the logo with `GetLogo` when `hasLogo`. **The diocese is shown read-only on edit** (it cannot be changed); the pastor and clergy are shown as text (`pastorName`, `clergyCount`): they are changed in the Diocese portal (Pastor Transfer).

### `GET Parish/GetParishOptions?dioceseId=2` (`dioceseId` optional)

200 `resultData`: `{ "dioceses": [ { "dioceseId": 2, "dioceseCode": "DIO/0001", "dioceseName": "..." } ], "countries": [ { "countryId": 1, "countryName": "United States", "countryCode": "US", "hasStates": true } ], "states": [ { "stateId": 5, "countryId": 1, "stateName": "California" } ], "pastors": [ { "personId": 9, "personName": "Paul Pastor" } ], "clergy": [ { "personId": 10, "personName": "Anne Associate" } ] }`: the dioceses that are not deleted, the active countries (about 232) and every active state (69) in one call (long `staleTime`); `pastors` = active pastors of the chosen diocese who have no parish yet, `clergy` = its pastors, associate pastors and assistant pastors; **both are empty when `dioceseId` is omitted**, so on the add form call it once without the diocese (for the three static lists) and again with the diocese the user picks (refetch only the two person lists). On edit the person lists are not needed. **Filter the State select by the selected country**; the State select is shown (and `stateId` sent) only for a country with `hasStates`; a country without states saves a parish without a state (`stateId` is then optional, see `SaveParish`).

### `GET Parish/GetParishUsers?id=12` (paged)

Query: `id` (**required**), `pageNumber`, `pageSize`, `search` (prefix of last name, first name or e-mail), `sortBy` (`name` default = last name then first name, `email`, `role`, `status`; unknown falls back to name), `sortDescending`.

- 200 `resultData`: `{ "parishName": "...", "dioceseName": "...", "items": [ { "userId": 7, "firstName": "Pat", "lastName": "Parish", "email": "...", "roleId": 1, "roleName": "Admin", "isActive": true, "isLocked": false, "isAdministrator": true } ], "totalCount": 5, "pageNumber": 1, "pageSize": 10, "totalPages": 1 }`. Every live account of the parish (administrator, staff, priests placed in it, members). Columns: Name (`lastName, firstName`), Role, Email, Active, Locked (**no Password column**; the legacy "Disabled" has no column). Use `parishName` (and `dioceseName`) for the page title. 404 "No Record Found." for an unknown or deleted parish, 400 for `id` < 1. No sign-in button (Deferred).

### `GET Parish/GetLogo?id=12`

As `Diocese/GetLogo`: 200 the image file (`image/png` or `image/jpeg`, `X-Content-Type-Options: nosniff`); 404 JSON envelope when the parish has no logo or does not exist. Fetch it as a blob with the token.

### `POST Parish/SaveParish` (multipart/form-data)

| Field (form key) | Required | Rule (server, authoritative) |
|---|---|---|
| `dioceseId` | yes | an existing diocese (chosen here, **cannot be changed later**) |
| `code` | yes | max **20**, unique **within the diocese** (parishes and mission parishes) |
| `name` | yes | max 250, any characters (no "letters only") |
| `patron` | yes | max 250, any characters |
| `startedOn`, `establishedOn` | yes | not in the future; establishment not before start |
| `addressLine1` | yes | max 255 |
| `addressLine2` | no | max 255 |
| `city` | yes | max **100**, any characters |
| `countryId` | yes | an active country |
| `stateId` | **only when the country has states** (`hasStates` of `GetParishOptions`) | a state of that country; **changed on 2026-11-10: it was required for every country**, but only some countries have states. Omit it for a country without states (hide or disable the State select and do not send `stateId`); for a country without states, or with a state of another country, it answers 422 "The Selected State Does Not Belong To The Country."; missing for a country with states: 422 "State Is Required For The Selected Country."; `stateId` 0 or negative: 400 "Enter A Valid State.". `GetParish` returns `stateId` **null** for such a parish (`dbo.Parish.StateId` is nullable since script 037; the Diocese portal still reads it, script 039). Proven by `e2e-phase4.ps1` API-3.11 and 3.12 |
| `zipCode` | yes | max 10; for the United States (`countryId` 1) `12345` or `12345-6789` |
| `mobile` | yes | at least 10 digits, digits and `+ ( ) - . space` only, max 20 |
| `landline` | no | same rule when given (checked now; the legacy never checked it) |
| `email` | **yes** | parish e-mail, format, max 255, **unique among all parishes** (legacy: optional) |
| `website` | no | `http` or `https` URL, max 255 |
| `isMemberRegistrationEnabled` | no | `true` / `false` (the "Enable Online Registration Link" switch; saved on add **and on edit**) |
| `adminFirstName`, `adminLastName` | yes | max 100, any characters |
| `adminGender` | yes | `0` male, `1` female |
| `adminEmail` | yes | e-mail, max 255, unique among all accounts |
| `password`, `confirmPassword` | yes | 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and **any** special character; both equal |
| `pastorId` | no | an active pastor of the diocese who has no parish yet (from `pastors`) |
| `associatePastorIds`, `assistantPastorIds` | no | repeat the field once per person (`associatePastorIds=10&associatePastorIds=11`); each from `clergy`; at most 100 per list; nobody chosen twice across the three fields |
| `logo` (file part) | no | PNG or JPEG by content **and** extension (`.png`, `.jpg`, `.jpeg`), at most 1 MB |

One transaction creates the parish, its administrator account (role 1, **no Diocese portal access**: it cannot sign in to the Diocese portal, password stored only as a hash), the clergy rows and moves the pastor's account to the parish. Answers: **201** "Saved Successfully.", `resultData` = the new id (go back to the list). 400 validation. **409** "A Parish Or Mission Parish With This Code Already Exists In The Diocese." / "A Parish Or Mission Parish With This Email Already Exists." / "A User With This Email Already Exists." (any letter case; concurrent double submits give one 201 and one 409). **422** "The Selected Diocese Is Not Valid." / "The Selected Country Is Not Valid." / "The Selected State Does Not Belong To The Country." / "The Selected Pastor, Associate Pastors Or Assistant Pastors Are Not Valid For This Diocese.". 401, 403, 500.

### `PUT Parish/UpdateParish` (multipart/form-data)

The same fields **except** `dioceseId`, `pastorId`, `associatePastorIds`, `assistantPastorIds` (not changed by an update, ignored if sent), plus `id` (> 0) and `removeLogo` (`true` removes the current logo; ignored when a new `logo` is sent). **`password` and `confirmPassword` are optional: leave them empty to keep the password**; when typed they follow the policy above and the hash is replaced. The state and the registration switch are saved. The administrator account is changed through the parish (first and last name, gender, e-mail).

Answers: **200** "Updated Successfully.". 404 "No Record Found.". 409 / 422 as above (no diocese or clergy refusal), plus **422** "A Password Is Required To Create The Administrator Account Of This Parish." (the parish has no administrator account and no password was sent). 400, 401, 403, 500. Replacing or removing the logo deletes the old file on the server.

### `DELETE Parish/DeleteParish?id=12`

**200** "Deleted Successfully." (the parish and its administrator account are soft deleted, nothing else; the logo file is removed). 404 "No Record Found." (also for a mission parish id). **409**, nothing changed, one of: "This Parish Has Mission Parishes And Cannot Be Deleted." / "This Parish Has A Pastor Or Clergy And Cannot Be Deleted." / "This Parish Still Has Users Other Than Its Administrator And Cannot Be Deleted.". Confirm before delete; refetch the list after a 200; show the API message for the others.

## Notes for the pages

- Routes of the legacy: list `/parish-details`, add `/add-parish-details`, edit `/edit-parish-details/:id`, users `/parish-users/:id` (here `/parish-details/new`, `/parish-details/:id` and `/parish-details/:id/users` as in the diocese module); remove `parish-details` from `PENDING_PATHS`. Page titles "Parish Details" (also on edit: the legacy always showed "Add Parish Details"), "Parish Users" (Title Case labels everywhere).
- Form panels as the legacy: Basic Information (logo, code, parish name, patron, diocese, start date, establishment date), Contact Details (address lines, city, country, state, zip, mobile, landline, parish e-mail, website), User Account (administrator), Settings ("Enable Online Registration Link"), and, on add only, Pastor and Clergy (the three person selects, filled after the diocese is picked). The legacy defaults both dates to today: do not (the user must choose them). No password is shown on edit; label the password pair "New Password" / "Confirm New Password" with a hint "Leave empty to keep the current password".
- Mock mode needs these texts and shapes (frontend F-9) including the refusals above.
- The legacy "Sign In" and "EDV Access" actions are **Deferred** (phase 7): do not build them.

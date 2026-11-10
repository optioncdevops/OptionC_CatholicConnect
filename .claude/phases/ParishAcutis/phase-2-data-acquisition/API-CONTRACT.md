# Phase 2 - API contract for the frontend (`parish-acutis`): Data Acquisition

Built and tested against the real API and database (`e2e-phase2.ps1`, 75 / 75 direct and 75 / 75 through the gateway). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `{Controller}/{Action}` (the controller is `SupportData`), ids and filters go in the **query string**, bodies are JSON camelCase.

## Envelope and rights (same as phase 1)

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled with the page name ("Data Acquisition"); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` = "Invalid Request.", `errors` = `[{ "field": "Name", "message": "Name Is Required." }]` (`field` is the PascalCase DTO property: `Name`, `CountryId`, `SupportDataId`, `Id`, `PageSize`, `SortBy`, ...).
- 401: no or bad token (only this status signs the user out). 403: the role has no right on the **Data Acquisition** feature (menu feature 8), or has Read Only and the action writes ("You Do Not Have Permission To Perform This Action."), or the row is a read-only system role (see below). 500: "An Internal Server Error Occurred.".
- Rights: Read Only may call `GetSupportData`, `GetSupportDataById`, `GetCountryOptions`; `SaveSupportData`, `UpdateSupportData`, `DeleteSupportData` answer 403 (hide or disable Add / Edit / Delete when the menu entry has `accessRight` 2). Role 36 (Acutis Admin) has Read/Write.

## The four nodes (`supportDataId`)

| `supportDataId` | Node (tree label) | Table | What the list shows |
|---|---|---|---|
| 1 | Diocese Role | `dbo.Role` | roles of type 1 (diocese) plus the roles of type 0 ("every portal": Admin, Pastor, Staff ...), global ones only; **the type 0 roles and Bishop / Vicar General are `isSystem` (read only)** |
| 2 | Parish Role | `dbo.Role` | roles of type 2 (parish) plus the same type 0 roles (read only); the diocese-only roles (Bishop, Vicar General) are **not** listed |
| 3 | Country | `dbo.Country` | all countries (about 232) |
| 4 | State | `dbo.State` | all states / provinces (69 now: US 56 incl. the three Armed Forces entries, Canada 13), each with its country |

A `supportDataId` other than 1 to 4 is 400 "Support Data Type Is Invalid.". Ministry roles (type 3) and Acutis roles (type 4) are never listed or changeable here. The tree is fixed (four nodes, labels above); the page title and the "Add {node}" button follow the selected node.

## Row shape

List rows and the edit-modal row share the shape:

```json
{ "id": 6, "name": "Pastor", "countryId": null, "countryName": null, "isSystem": true, "inUse": true }
```

- `countryId` / `countryName`: filled for the State node only (null for the other nodes).
- `isSystem` **true** = read only: the role cannot be renamed or deleted (the server answers 403). Roles: the 11 seeded roles of types 0 and 1 (Admin, Bishop, Vicar General, Pastor, Staff, Religious Men, Religious Women, Member, Associate Pastor, Assistant Pastor, Seminarian) and any other `IsSystem` row. A country or state is never `isSystem`.
- `inUse` **true** = other records refer to the row, so **Delete is refused** (409). Rename is still allowed. In use means: a role held by a user, user-role, parish clergy or a menu right; a country used by a state, diocese, parish or user address; a state used by a diocese, parish or user address.
- UI rule: Edit disabled when `isSystem`; Delete disabled when `isSystem` or `inUse`. (This fixes the legacy bug where Edit was always disabled for roles.) The server enforces both anyway.

## Calls

### `GET SupportData/GetSupportData` (paged list of the selected node)

Query: `supportDataId` (**required**, 1 to 4), `pageNumber` (default 1, >= 1), `pageSize` (default 10, 1 to 100), `search` (optional, max 100), `sortBy` (optional), `sortDescending` (`true` / `false`), `countryId` (optional, State node only: list the states of one country).

- **`sortBy` whitelist**: `name` (default, every node) and `country` (State node: country name, then state name). Any other letters-and-digits value is ignored (sorted by name); a value with other characters is 400. Every order ends with the id, so pages never overlap.
- **`search`**: prefix match on the name (the start of the name), not "contains". Empty / omitted = no search. An injection-looking text is only a prefix that matches nothing.
- Answer 200, `resultData`:

```json
{ "items": [ { "id": 6, "name": "Pastor", "countryId": null, "countryName": null, "isSystem": true, "inUse": true } ],
  "totalCount": 11, "pageNumber": 1, "pageSize": 10, "totalPages": 2 }
```

Bind the `DataTable` with the `server` prop (`PageQuery` / `PagedResult<T>`, debounced search). Grid columns of the legacy screen: an actions column (Edit, Delete) and one column named after the node (`name`); for the State node add a Country column (`countryName`, sortable with `sortBy=country`).

### `GET SupportData/GetSupportDataById?supportDataId=3&id=5`

200 `resultData`: one row (shape above). 404 "No Record Found." for an unknown or deleted id, or a role the node does not show (a ministry role through node 1, a parish role through node 1 ...). 400 for a bad node or `id` < 1. Use it to fill the edit modal.

### `GET SupportData/GetCountryOptions`

200 `resultData`: `[{ "id": 1, "name": "United States" }, ...]` (the active countries by name, about 232, no paging, no flags). Fill the **Country** select of the State modal and the country filter of the State list once (long `staleTime`).

### `POST SupportData/SaveSupportData` (JSON)

```json
{ "supportDataId": 1, "name": "Deacon" }
{ "supportDataId": 4, "name": "Ontario", "countryId": 2 }
```

| Field | Required | Rule (server, authoritative) |
|---|---|---|
| `supportDataId` | yes | 1 to 4 |
| `name` | yes | not blank; max **50** for a role (nodes 1 and 2), max **60** for a country or a state (the column sizes; the legacy form said 100 and the column silently refused more). Leading and trailing spaces are trimmed by the server. Any characters are allowed ("St. Mary's" is a valid name) |
| `countryId` | State node only | an active country of `GetCountryOptions` ("Country Is Required For A State." when missing or 0); ignored for the other nodes |

Never send `createdBy`, a role type or `isSystem`: they are not part of the request and are ignored; the creator is the signed-in user.

Answers: **201** `"Saved Successfully."`, `resultData` = the new id. 400 validation. **409** the name already exists **in that node**: "Diocese Role Already Exists." / "Parish Role Already Exists." / "Country Already Exists." / "State Already Exists In This Country." (comparison ignores letter case; for roles it also includes the read-only type 0 roles of the node, so "Pastor" is refused; the same role name may exist once as a Diocese Role and once as a Parish Role; the same state name may exist in two countries). **422** "The Selected Country Is Not Valid." (state with an unknown or inactive country). 401, 403, 500.

### `PUT SupportData/UpdateSupportData` (JSON)

Same body plus `"id"` (> 0): `{ "supportDataId": 4, "id": 12, "name": "Ontario", "countryId": 2 }`. It changes the name (and, for a state, the country) only.

Answers: **200** `"Updated Successfully."`. 404 "No Record Found.". **403** "A System Role Is Read Only And Cannot Be Renamed Or Deleted." (an `isSystem` role: Pastor through node 1 or 2, Bishop through node 1 ...). **422** "This Role Belongs To Another Role Type And Cannot Be Changed Here." (a role id of another type sent through the node, e.g. a parish role through node 1, or a ministry / Acutis role: the legacy let any role id be renamed through node 1 or 2). **409** a duplicate name (texts above) or "The Country Of A State That Is In Use Cannot Be Changed." (a state that a diocese, parish or user refers to cannot move to another country; renaming it is fine). **422** "The Selected Country Is Not Valid.". 400, 401, 403 (rights), 500.

### `DELETE SupportData/DeleteSupportData?supportDataId=3&id=5`

200 `"Deleted Successfully."` (a role is soft deleted and its name can be used again; a country or state is removed). 404 "No Record Found." (unknown or already deleted: the legacy always said success). **403** system role (same text as above). **422** role of another type (same text). **409** the row is in use: "This Role Is In Use And Cannot Be Deleted." / "This Country Is In Use And Cannot Be Deleted." / "This State Is In Use And Cannot Be Deleted.". The grid should refetch after a 200 and show the API message for the others (toast type from the status code). Confirm before delete.

## Notes for the page (`modules/data-acquisition`, route `/data-acquisition`)

- **Layout**: left panel "Data Acquisition" with the four fixed nodes (selected node highlighted, default node 1 Diocese Role); right: the title = node name, an "Add {node name}" button (hidden when the menu entry is Read Only), the server-bound grid.
- **Modal** "Add {node}" / "Edit {node}": a required text field labelled with the node name (max 50 for roles, 60 for country / state, mirrored by zod; the API text wins), plus a **Country** select for the State node (options from `GetCountryOptions`; on edit keep the row's country selected). Buttons Save Changes / Cancel (Title Case). The modal closes on 201 / 200 and the toast shows the API message; on 409 / 422 / 403 keep the modal open and show the API message.
- **State list**: optional country filter select (options from `GetCountryOptions`) mapped to `countryId`.
- Switching node resets the page, search and sort. Query keys include `supportDataId`, the paging, the search, the sort and the country filter.
- The legacy had no export (disabled button): none is built.
- Mock mode needs these exact texts and shapes (frontend F-9): the statuses above, the four lists with some `isSystem` / `inUse` rows, and the duplicate / system / in-use refusals.

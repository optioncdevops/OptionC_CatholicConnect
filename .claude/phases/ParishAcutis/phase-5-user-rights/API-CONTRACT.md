# Phase 5 - API contract for the frontend (`parish-acutis`): User Rights

Built and tested against the real API and the development database (`e2e-phase5.ps1`, 49 / 49 direct and 49 / 49 through the gateway, 2026-11-10). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `UserRight/{Action}`; filters go in the **query string**, the save has a **JSON body**. The envelope, the rights rules and the toast rule are those of phases 1 to 4.

## Envelope and rights (same as phases 1 to 4)

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled "User Rights"; it is Title Case and ends with a period.
- 400 (validation): `statusMessage` = "Invalid Request.", `errors` = `[{ "field": "Rights[0].AccessRight", "message": "Access Right Must Be Deny, Read Only Or Read/Write." }]`. 401 only signs the user out. **403**: the role has no right on the **User Rights** feature (menu feature 7), or has Read Only and the action writes: hide or disable Save when the menu entry has `accessRight` 2. 500: "An Internal Server Error Occurred.".
- Rights: Read Only may call the three GET actions; `SaveRights` (PUT) needs Read/Write. Role 36 (Acutis Admin) has Read/Write.
- **Never send** `createdBy`, `updatedBy`, a user id or the signed-in user's role: they are not part of any request and are ignored; the creator and updater are taken from the token.

## Portals

| `portalId` | Portal | Rights table | Scope of a right |
|---|---|---|---|
| 1 | Acutis | `ParishAcutis.ModuleRight` | the role only (`dioceseId` is ignored) |
| 2 | Diocese | `Diocese.ModuleRight` | the diocese **and** the role (`dioceseId` required) |

The legacy numbers were Diocese 1 and Parish 2; the new ones are Acutis 1 and Diocese 2. The **Parish portal is not available** (the Parish service has no rights table yet; MAPPING 5.2 is Blocked): do not offer it, or show it disabled with the text "Not Available". The page title is "User Rights"; the legacy route `/user-rights` stays; remove `user-rights` from `PENDING_PATHS`.

## Calls

### `GET UserRight/GetRightRoles?portalId=1` (or `portalId=2&dioceseId=5`)

200 `resultData`: `[ { "id": 36, "name": "Acutis Admin" } ]` by name, a bounded list (return whole, no paging). Portal 1: exactly the five Acutis roles (36 to 40). Portal 2: the global roles of the diocese role types (Admin, Bishop, Vicar General, Pastor, Staff, ...) plus the roles that diocese added (without `dioceseId`, only the global ones); refetch when the diocese changes and clear the role when it is no longer in the list. 400 for `portalId` other than 1 or 2 ("Portal Must Be Acutis Or Diocese.") or a non-positive `dioceseId` ("Diocese Is Invalid."). 403.

### `GET UserRight/GetRightDioceses` (paged selector for portal 2)

Query: `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100). `sortBy` and `sortDescending` are accepted but ignored: the page is always by name then id. **`search` is a prefix match on the diocese name** (any letter case; "Spring" finds "Springfield", not "North Springfield"). Debounce the input and bind the select to the server (rule F-14); a dropdown that loads more on scroll or a combobox with search is fine, never load every diocese.

200 `resultData`: `{ "items": [ { "id": 5, "code": "DIO/0005", "name": "..." } ], "totalCount": 12, "pageNumber": 1, "pageSize": 10, "totalPages": 2 }` (`code` may be null). Deleted dioceses are not listed. 400 for a page size over 100. 403.

### `GET UserRight/GetRights?portalId=1&roleId=37` (or `portalId=2&roleId=7&dioceseId=5`)

200 `resultData`:

```json
{ "portalId": 2, "roleId": 7, "roleName": "Staff", "dioceseId": 5, "dioceseName": "...",
  "features": [ { "featureId": 9, "parentId": null, "title": "Vicariate", "kind": 1, "canGrant": true, "accessRight": 1 } ] }
```

- `features` is the **whole menu of the portal in menu order** (Acutis 9 rows, Diocese 43), always returned, one call: the tree is small, do not page it. `accessRight` is the **effective** access: **0 Deny** (also when no right is stored, the legacy showed such a row as Read/Write: do not copy that), 1 Read/Write, 2 Read Only.
- `kind`: 0 section header, 1 top-level item (a page, or a group when it has no route), 2 child of a group (`parentId`). **`canGrant` false** = a header or a group: show it as a label (a section row, or a group row whose children are the pages) with no radio group; **never send a right for it** (the save refuses it with 422). Build the tree from `parentId`; sections (kind 0) group the items that follow them in the order given.
- Radios: a page offers **Read/Write (1), Read Only (2), Deny (0)**. The legacy "Access / Denied" two-radio rows are not needed: every page has the three.
- **Parent-to-children cascade** is a UI helper only: choosing a value on a group row (a row with `canGrant` false that has children) sets the same value on its children in the form; what is sent is the list of the page rows. The server does not cascade.
- 422 "The Selected Role Does Not Belong To This Portal." (the role is not of the portal, or a diocese-added role of another diocese), 422 "The Selected Diocese Is Not Valid." (unknown or deleted diocese); `resultData` is null then. 400 for a missing role ("Role Is Required.") or a missing diocese on portal 2 ("Diocese Is Required For The Diocese Portal."). 403.
- Fetch it again after every successful save and whenever the portal, diocese or role changes (a changed role is a new query key); the legacy did not refresh the grid after a save.

### `PUT UserRight/SaveRights` (JSON)

```json
{ "portalId": 2, "roleId": 7, "dioceseId": 5, "rights": [ { "featureId": 9, "accessRight": 2 }, { "featureId": 8, "accessRight": 0 } ] }
```

| Field | Required | Rule (server, authoritative) |
|---|---|---|
| `portalId` | yes | 1 or 2 |
| `roleId` | yes | > 0; a role of the portal (see `GetRightRoles`) |
| `dioceseId` | portal 2 | an existing diocese that is not deleted; ignored for portal 1 |
| `rights` | yes | 1 to **200** entries; each `featureId` > 0 once only; `accessRight` 0, 1 or 2; every feature must be a **page** (`canGrant` true) of the portal |

One transaction checks everything first and then writes: **a refused save writes nothing**. A feature that is not in the list keeps its current right, so the page can send only the rows the user changed or the whole tree (both work; the whole tree is simpler and idempotent). A Deny with no stored row writes no row. The rows are always written with the role and the diocese (the legacy wrote rows without the diocese).

Answers: **200** "Updated Successfully." with `resultData` = the number of rights inserted or updated (0 when nothing changed: saving the same thing again is harmless; show the same toast). **422**: "The Selected Role Does Not Belong To This Portal." / "The Selected Diocese Is Not Valid." / "One Or More Features Are Not Valid For This Portal." (a header, a group, an unknown feature) / "Access Right Must Be Deny, Read Only Or Read/Write.". **409** (the lock-out guards, nothing written): "You Cannot Remove Your Own Access To User Rights." (the saved role is the role of the signed-in user and the list sets User Rights (feature 7) to anything but Read/Write) and "The Acutis Admin Role Must Keep Read/Write Access To User Rights." (the saved role is 36 and the list sets feature 7 below Read/Write). The page should **not** let the user lower these in the UI (disable the User Rights row of his own role and of role 36 on portal 1) and still show the API text if a 409 comes. 400 with the field messages ("At Least One Right Is Required.", "A Save Can Carry At Most 200 Rights.", "A Feature Can Appear Only Once.", "Feature Is Required.", ...). 401, 403, 500.

**A saved change reaches signed-in users at their next request** (the server reads the rights from the database on every call, not from the token): a user of that role whose page is already open gets 403 on his next action, and his menu changes at the next `Authentication/GetSession` (Acutis portal) or `GetSession` of the Diocese API (Diocese portal). If the user changed the rights of **his own role**, refetch his session (`Authentication/GetSession`) after the save so his own menu follows.

## Notes for the page

- Layout of the legacy: a filter bar (Portal, Diocese for portal 2, Role) and a grid with a Save button when rows exist; the new page: **Portal** select (Acutis, Diocese), **Diocese** searchable select (portal 2 only), **Role** select, then the feature tree with the three radios per page and a **Save Changes** button (Title Case labels everywhere; the legacy "Filter" button is not needed because the tree loads when the three selectors are chosen). Empty state text "No Data Available" when no role is chosen. Dirty-state guard when the user changes a selector with unsaved changes is optional.
- Users of the Read Only right see the tree with the radios disabled and no Save button.
- Mock mode (frontend F-9) needs these texts and shapes, including the 409 and 422 refusals above, role 36 and the signed-in user's own role.
- The legacy "main menu" filter is dropped (the tree is returned whole).
- **Also changed in phase 5 (affects the Change Password page):** `Authentication/ChangePassword` now answers **422 "The New Password Must Be Different From The Current Password."** when the new password equals the current one (after the current password has been verified; a wrong current password still answers "The Current Password Is Incorrect." first). The client warning stays as a preview; show the API text unchanged.

## Addendum 2026-11-12: portal 3, the Parish portal (script 068, MAPPING row 5.2)

The Parish portal's rights (`Parish.ModuleRight`, rights per **parish** and role; a row with no parish is the default of a role in every parish) are now edited from the same screen. Tested by `e2e-phase5.ps1` (65 / 65 direct, cases API-9.x and DB-3.x). Everything above stays as it is; what is new:

- **`portalId = 3`** is accepted by `GetRightRoles`, `GetRights` and `SaveRights`. It needs the new query / body field **`parishId`** (the id of a **main** parish: a mission parish, a deleted parish or an unknown id is refused). A missing `parishId` for portal 3 is a 400 "Parish Is Required For The Parish Portal." (`errors[0].field` = `ParishId`); a `parishId` that is not a positive number is a 400 "Parish Is Invalid."; `portalId = 4` is a 400 "Portal Must Be Acutis, Diocese Or Parish.". For portals 1 and 2 the field is ignored.
- **`GET UserRight/GetRightRoles?portalId=3&parishId=11`**: the roles a parish can have, by name: the global roles (`dbo.Role` type 0, no diocese, no parish) **plus the roles that parish added**. Without `parishId` only the global roles are listed. Items are `{ "id": 7, "name": "Staff" }`.
- **`GET UserRight/GetRightParishes`** (new action, same right as the other readers: Read Only may call it): the selector of the Parish portal, **paged and searched on the server** like `GetRightDioceses`. Query: `pageNumber`, `pageSize` (1 to 100), `search` (prefix of the **name or the code**, max 100), optional `dioceseId` (positive). Answer `resultData`: `{ "items": [ { "id": 11, "name": "Saint Mary", "code": "PAR/11", "dioceseName": "Alpha" } ], "totalCount": 120, "pageNumber": 1, "pageSize": 20 }`, by name then id; only main parishes that are not deleted. Debounce the search (rule F-14).
- **`GET UserRight/GetRights?portalId=3&roleId=7&parishId=11`**: `resultData` = `{ "portalId": 3, "roleId": 7, "roleName": "Staff", "dioceseId": null, "dioceseName": null, "parishId": 11, "parishName": "Saint Mary", "features": [ ...the same entries as the other portals... ] }`. `features` are the **active Parish menu** entries in menu order (`featureId`, `parentId`, `title`, `kind`, `canGrant`, `accessRight`). The access is the **effective** one: the parish's own row when there is one, else the role's default row, else 0 (Deny). Section headers and groups have `canGrant = false`. A role that is not one of that parish's roles (for example the parish role of another parish) is 422 "The Selected Role Does Not Belong To This Portal."; an unknown or mission parish is 422 "The Selected Parish Is Not Valid." (no `resultData`).
- **`PUT UserRight/SaveRights`** body for portal 3: `{ "portalId": 3, "roleId": 7, "parishId": 11, "rights": [ { "featureId": 16, "accessRight": 1 } ] }`. Same rules as the other portals (one transaction, 1 to 200 rights, no duplicate feature, 0 / 1 / 2, only pages with a route are accepted, 422 "One Or More Features Are Not Valid For This Portal." for a header; nothing is saved when any entry is refused). **200 "Updated Successfully."** with `resultData` = the number of rights changed. The table stays sparse: an existing parish row is updated (even back to the default value), a new parish row is written **only where the value differs from the role's default**, so saving the default for a page the parish never changed answers `0` changed. `createdBy`, `updatedBy` and `userId` are ignored (the creator is the token user). **409 "The Admin Role Must Keep Read/Write Access To User Rights In Every Parish."** when role 1 (Admin) would be lowered below Read/Write on the Parish **User Rights** page (feature 16); there is no own-access rule for this portal (the signed-in user is not an account of the parish).
- **Plan check** (100,000 parishes and 100,000 Parish rights of other parishes in the tables, rolled back): every call under 400 ms (parish page 1: 63 ms, deep page 78 ms, name search 172 ms, tree 0 ms, save of 30 rights 15 ms); recorded in `TEST.md` and in the header of script 068.
- **UI**: the Portal select offers **Parish**; a Parish portal shows a searchable **Parish** select (server-bound like the Diocese one; the diocese filter is optional and not required), then the Role select (reloaded by parish, cleared when the role is no longer listed). Message and toast rules as above (titled "User Rights").

# Phase 9 - API contract: Dashboard, general reports and custom reports

Items 1.1, 1.4, 6.2, 6.3, 6.4, 6.5 and 6.6 of `Doc/Migration/DiocesePortal/MAPPING.md` (legacy analysis: inventory A section 1, inventory D sections 4.0 to 4.4) (decision D19 in `IMPLEMENTATION-BRIEF.md`), written by the backend agent on 2026-11-16 right after the code compiled and before the long test work, so that the frontend agent can build the pages from it. The shapes below are what the code returns (`DashboardController`, `ReportController`, `CustomReportController`, scripts `101_Diocese_Dashboard.sql`, `102_Diocese_Report.sql`, `103_Diocese_CustomReport.sql`); where the code and this file ever differ the code wins and this file is corrected.

Base URL of the Diocese API through the gateway: `http://localhost:5080/diocese/api/v1/` (direct: `http://localhost:5083/api/v1/`). Routes are `{Controller}/{Action}`; ids, paging, filters and column ids are in the **query string**; bodies are JSON (camelCase). The envelope is the usual one: `statusCode`, `statusMessage`, `resultData`, `errors[]` (`{ field, message }`), `traceId`, `timestamp`. Toast rule F-11: show `statusMessage` unchanged, titled with the page title. A 400 is "Invalid Request." with `errors[]` (`field` is the PascalCase property name, for example `ToDate`, `ColumnIds`); a 401 is a missing or invalid token (the only status that signs the user out); a 403 is "You Do Not Have Permission To Perform This Action."; a 500 is "An Internal Server Error Occurred.". Dates in answers are ISO date-times (`2026-11-16T00:00:00`); dates in requests are `yyyy-MM-dd`.

**Rights** (menu features of `Diocese.ModuleFeature`, re-read from the database on every request; any right, Read/Write or Read Only, reads; only Read/Write changes): Dashboard = feature **1** (route `/`); Directory (menu "Parish Details") = **32** (`/reports/directory`); Institute Report = **37** (`/reports/institutes`); Pastor Transfer report = **44** (`/reports/pastor-transfer`); Custom Report = **42** (`/reports/custom`). The diocese, the user, the role and the audit columns always come from the token, never from a request. Everything answered is of the signed-in user's diocese.

**Paging rules of every list** (same as the other lists): `pageNumber` >= 1 (default 1), `pageSize` 1 to **100** (default 10), `search` at most 100 characters, `sortBy` at most 50 characters made of letters, digits and underscores, `sortDescending` true/false; an unknown `sortBy` falls back to the default order. Paged answers are `resultData = { "items": [ row ], "totalCount": 37, "pageNumber": 1, "pageSize": 10 }`. A 400 on these values has the field `PageNumber`, `PageSize`, `Search` or `SortBy`.

**Export and print (item 6.6, nothing new on the server).** Export = the CSV export of the shared `DataTable` over the WHOLE filtered list (`exportAll` with `fetchAllPages`: it calls the same list endpoint page after page with `pageSize` 100 and the current filters). Print = the browser print of the page (`print:hidden` on the shell). No endpoint writes or returns a file; the server keeps no copy of a report.

## 1. Dashboard (`DashboardController`, feature 1)

### `GET Dashboard/GetDashboard`

No parameters. **200** "Data Retrieved Successfully."; **403** no right on feature 1.

```json
{
  "counts": {
    "parishes": 12, "missionParishes": 4, "vicariates": 3, "pastors": 30, "staff": 8,
    "religiousMen": 5, "religiousWomen": 9, "seminarians": 2, "institutes": 6,
    "ministryBodies": 11, "programs": 3, "families": 1200, "members": 4800
  },
  "canSeePeople": true,
  "birthdays": [ { "name": "Anna Zed", "roleName": "Pastor", "birthDate": "1970-03-01T00:00:00", "nextBirthday": "2026-11-20T00:00:00", "turningAge": 56 } ],
  "jubilees": [ { "name": "Bob Yan", "roleName": "Pastor", "ordinationDate": "2001-06-01T00:00:00", "anniversaryDate": "2026-06-01T00:00:00", "years": 25, "jubileeName": "Silver" } ],
  "bishopMessage": { "message": "Plain text.", "postedOn": "2026-11-16T10:20:30.123" },
  "announcements": [ { "id": 12, "title": "Lenten Retreat", "content": "Plain text.", "dateFrom": "2026-11-16T00:00:00", "dateTo": null, "postTo": "All, Staff" } ]
}
```

- **counts**: every count is of the diocese and shown to every role that can open the dashboard (the legacy did). `pastors` = live accounts of Bishop, Pastor, Associate Pastor and Assistant Pastor; `ministryBodies` = ACTIVE councils, commissions, associations and communities; `families` and `members` are the active families and members of the diocese's parishes and are **`null`** when the Parish portal tables do not exist (show "-", never 0). Cards: Parishes, Mission Parishes, Vicariates, Pastors, Staff, Religious Men, Religious Women, Seminarians, Institutes, Ministry Bodies, Programs, Families, Members (use the shared `StatCard`).
- **canSeePeople**: true when the signed-in role has Read/Write or Read Only on at least one of the Pastors, Religious Men, Religious Women, Staff or Seminarians pages. When false, `birthdays` and `jubilees` are **empty arrays**: hide those two cards (or show an empty state), do not treat it as an error.
- **birthdays** (the "Wishes" card): the next 10 birthdays within the next 30 days (today included), by date then name, of live pastors, staff, religious men, religious women and seminarians. `nextBirthday` is the date of the next occurrence (29 February is on 28 February in a non-leap year), `turningAge` the age reached that day.
- **jubilees**: the ordination anniversaries of pastors in the CURRENT calendar year at exactly 25 (`jubileeName` "Silver"), 40 ("Ruby") and 50 ("Golden") years, at most 50, by `anniversaryDate`; `years` is 25, 40 or 50.
- **bishopMessage**: the diocese's current message, **plain text** (show as text with `white-space: pre-wrap`, never as HTML); `null` when none is saved yet (show "No Bishop Message"). `postedOn` is UTC.
- **announcements**: the latest 5 announcements the signed-in user may see (the one visibility rule of `Announcement/GetAnnouncements`: Admin and Bishop see all, others those they wrote, posted to All, to their roles, or to Diocese Ministries Head when they head a body), newest first, without the ones whose Date From is still in the future; `content` is **plain text** (show as text); `dateTo` is `null` for no end; `postTo` is the audience names joined with ", ". An empty array is a normal answer.
- Not on the dashboard, by decision: Today's Gospel and Saint of the Day (Blocked, items 1.2 and 1.3), Upcoming Events (Blocked with the Diocese Calendar, item 4.11). Do not build those cards.

## 2. Reports (`ReportController`)

All are `GET`, paged as above, answer **200** "Data Retrieved Successfully." with `resultData = { items, totalCount, pageNumber, pageSize }` (except the options list), **400** on bad values, **403** no right on the report's feature. The tabs are separate endpoints (one request per tab). Nothing here changes data.

### 2.1 Directory (feature 32): four tabs

Query for the four: `pageNumber`, `pageSize`, `search` (prefix of the name), `sortBy`, `sortDescending`.

| Tab | Route | Row | `sortBy` values (default first) |
|---|---|---|---|
| Parishes | `GET Report/GetDirectoryParishes` | `{ "id", "name", "code", "city", "stateName": null, "phone", "email", "vicariateName": null, "pastors": "Fr A (Pastor); Fr B (Associate Pastor)" }` (`pastors` is one text, or `null`) | `name`, `code`, `city`, `vicariate` |
| Mission Parishes | `GET Report/GetDirectoryMissionParishes` | `{ "id", "name", "code", "parishName", "city" }` (`parishName` is the main parish) | `name`, `parish`, `city` |
| Associations | `GET Report/GetDirectoryAssociations` | `{ "id", "name", "memberCount", "officeBearers": "Director: A B; President: C D, E F" }` (the ACTIVE associations; office-bearers are the active Director, President, Vice President, Secretary and Treasurer; `null` when none) | `name` |
| Communities | `GET Report/GetDirectoryCommunities` | `{ "id", "name", "memberCount", "president": "C D" }` (the ACTIVE communities; `president` is the active President(s), or `null`) | `name` |

Columns (headers, Title Case): Parishes: Name, Code, City, State, Phone, E-mail (Email), Vicariate, Pastors. Mission Parishes: Name, Code, Parish, City. Associations: Name, Office Bearers, Active Members. Communities: Name, President, Active Members.

### 2.2 Institute Report (feature 37): three tabs

| Tab | Route | Query | Row | `sortBy` |
|---|---|---|---|---|
| Institutes | `GET Report/GetInstituteReport` | paging; `search` = prefix of the name or code | `{ "id", "name", "code", "manageByName": "Religious Men", "isActive": true, "memberCount": 4 }` (`memberCount` = live pastors whose institute it is) | `name`, `code`, `manageBy`, `isActive` |
| Members | `GET Report/GetInstituteMemberReport` | paging; `search` = prefix of the first or last name; optional `instituteId` (> 0; 400 field `InstituteId` "The Selected Filter Is Not Valid.") | `{ "id", "name", "roleName", "instituteName", "parishName": null, "mobile": null, "email": null }` (the pastors who belong to an institute) | `name`, `institute` |
| Institutions | `GET Report/GetInstitutionReport` | paging; `search` = prefix of the name | `{ "id", "name", "code", "parishName": "Name, City", "city", "isManagedByParish": true, "mobile": null, "memberCount": 7 }` (the institutions of the diocese's parishes; an empty page when the Parish portal tables do not exist) | `name`, `parish` |

The institute filter of the Members tab can be filled from the Institutes tab rows (or from `Institute/GetInstitutes`, which needs feature 12).

### 2.3 Pastor Transfer report (feature 44)

- `GET Report/GetPastorTransferReport?parishId=&fromDate=&toDate=&pageNumber=&pageSize=&sortBy=&sortDescending=`
  - A posting is listed when its period **overlaps** the range (it started on or before `toDate` and has no end or ended on or after `fromDate`); a posting still in force is listed and has `dateTo: null` (show it as empty or "Present").
  - `fromDate` and `toDate` (`yyyy-MM-dd`): **both or neither**. With neither, the last 12 months ending today (UTC). 400: field `ToDate` or `FromDate` "Both From Date And To Date Are Required."; field `ToDate` "To Date Cannot Be Before From Date.". The page should send its default range explicitly (today minus 12 months to today) and show it in the filter.
  - `parishId` (optional, > 0; 400 field `ParishId` "The Selected Filter Is Not Valid.") filters one parish.
  - `search` is not used. `sortBy`: `dateFrom` (default, **newest first**), `pastor`, `role`, `parish`, `dateTo`.
  - Row: `{ "id", "pastorName", "roleName", "parishName": "Name, City", "dateFrom": "2025-01-01T00:00:00", "dateTo": null }`. Columns: Pastor, Role, Parish, Date From, Date To.
- `GET Report/GetPastorTransferReportOptions` -> **200** `resultData = [ { "id": 5, "name": "Name, City" } ]`: the diocese's main parishes by name (a bounded list returned whole), for the Parish filter.

## 3. Custom reports (`CustomReportController`, feature 42)

Report types (`typeId`): **4 Pastor, 5 Staff, 6 Religious Men, 7 Religious Women** (the legacy Family, Member and Family And Member types belong to the Parish portal). The columns a report can show are a fixed, server-owned **catalogue** per type (ids are stable: type x 100 + a number): Pastor 401 to 455 (55 columns), Staff 501 to 528 (28), Religious Men 601 to 656 (56), Religious Women 701 to 756 (56). Categories: Personal Details, Contact Information, Physical Address, Mailing Address, and for Pastor and the two religious types Baptism, Holy Eucharist, Confirmation, Holy Orders, Anointing Of The Sick, Burial, Education And Formation. A report holds 1 to 40 columns. The code of a report is built by the server: `CR/{PR|SR|RMR|RWR}/DIO-{dioceseId}/{id}`.

### 3.1 `GET CustomReport/GetCustomReports?pageNumber=&pageSize=&search=&sortBy=&sortDescending=`

- **200** `items` of `{ "id": 3, "code": "CR/PR/DIO-1/3", "typeId": 4, "typeName": "Pastor", "name": "Pastors Contacts", "description": "text or null" }`. `search` = prefix of the name or of the code. `sortBy`: `code` (default), `name`, `type`, `description`. List columns: Code, Report Name, Report Type, Report Description, and row actions View, Edit, Delete (Edit and Delete only with Read/Write).

### 3.2 `GET CustomReport/GetCustomReport?id=3`

- **200** `{ "id", "code", "typeId", "typeName", "name", "description", "columnIds": [402, 404, 417] }` (`columnIds` in display order). **404** "No Record Found." for an unknown id, a deleted one or **another diocese's** (the legacy answered any id).

### 3.3 `GET CustomReport/GetCustomReportColumns?typeId=4`

- **200** `resultData = [ { "category": "Personal Details", "columns": [ { "id": 401, "category": "Personal Details", "label": "Prefix", "valueKind": 0 } ] } ]`: the ACTIVE columns of the type grouped by category, categories and columns in catalogue order. `valueKind`: 0 text, 1 date (`yyyy-MM-dd`), 2 number (right-align). Use it for the grouped column picker. **400** field `TypeId` "Report Type Is Not Valid.".

### 3.4 `POST CustomReport/SaveCustomReport` body `{ "typeId": 4, "name": "Pastors Contacts", "description": "optional", "columnIds": [402, 404, 417] }`

- **201** "Saved Successfully." `resultData` = the new id.
- **400** `errors[]`: `Name` "Report Name Is Required." / "Report Name Is Too Long." (> **100**); `Description` "Report Description Is Too Long." (> **500**); `ColumnIds` "At Least One Column Is Required." / "Too Many Columns Were Selected." (> **40**) / "Every Column Can Be Selected Once."; `TypeId` "Report Type Is Not Valid.".
- **403** no Read/Write on feature 42. **409** "A Report With This Name Already Exists." (same type, same diocese, live reports; compared after trimming). **422** "One Or More Selected Columns Are Not Valid For This Report Type." (an id that is not an active catalogue column of the type).

### 3.5 `PUT CustomReport/UpdateCustomReport` body `{ "id": 3, "name": "...", "description": null, "columnIds": [404, 402] }`

- The type never changes (it is not in the body); the columns are replaced in the order sent. **200** "Updated Successfully.". **400** as for save plus `Id` "Report Is Required.". **403** no Read/Write. **404** "No Record Found." (unknown, deleted or another diocese's). **409** name exists (the row itself excluded). **422** column not valid.

### 3.6 `DELETE CustomReport/DeleteCustomReport?id=3`

- **200** "Deleted Successfully." (soft delete). **403** no Read/Write. **404** "No Record Found.".

### 3.7 `GET CustomReport/RunCustomReport` (read; the viewer and the builder Preview)

Query: the paging fields (`pageNumber`, `pageSize` <= 100, `search` = prefix of the first or last name, `sortBy` = `lastName` (default), `firstName` or `email`, `sortDescending`) and **either**
- a saved report: `reportId=3` (and no `typeId` or `columnIds`), **or**
- the builder preview: `typeId=4&columnIds=402&columnIds=404&columnIds=417` (repeat `columnIds`; 1 to 40, each > 0, none twice).

- **200** `resultData`:
```json
{
  "columns": [ { "id": 402, "category": "Personal Details", "label": "First Name", "valueKind": 0 }, { "id": 407, "category": "Personal Details", "label": "Date Of Birth", "valueKind": 1 } ],
  "rows": [ [ "Anna", "1970-03-01" ], [ "Bob", null ] ],
  "totalCount": 37,
  "pageNumber": 1,
  "pageSize": 10
}
```
  `columns` are the headers in display order; each row is an array of values **aligned with `columns`** (text, dates as `yyyy-MM-dd`, or `null` when the person has no value). There is no per-type DTO: build the `DataTable` columns from `columns` and map each row array to them. The people are the diocese's own (Pastor: accounts of Bishop, Pastor, Associate and Assistant Pastor; Staff; Religious Men; Religious Women), paged, searched and sorted on the server; nothing is returned whole. Export-all = `fetchAllPages` over this endpoint.
- **400** `errors[]`: paging fields; `ReportId` "Report Is Required." (<= 0); `TypeId` or `ColumnIds` "Choose Either A Saved Report, Or A Report Type With Its Columns." (a saved report sent together with a type or columns); `TypeId` "Report Type Is Not Valid." and `ColumnIds` "At Least One Column Is Required." / "Too Many Columns Were Selected." / "Every Column Can Be Selected Once." (preview).
- **403** no right on feature 42. **404** "No Record Found." (saved report not in the diocese). **422** "One Or More Selected Columns Are Not Valid For This Report Type." for a preview with a column id that does not belong to the type, is inactive or is not in the catalogue: **refused before anything is read** (the legacy ignored it and returned an empty set). A saved report silently drops columns deactivated since it was saved and gives 422 only when none is left.

## 4. Pages and routes (for the frontend agent)

| Route | Page | Calls |
|---|---|---|
| `/` | Dashboard | `Dashboard/GetDashboard` |
| `/reports/directory` | Directory, four tabs | `Report/GetDirectoryParishes`, `GetDirectoryMissionParishes`, `GetDirectoryAssociations`, `GetDirectoryCommunities` |
| `/reports/institutes` | Institute Report, three tabs | `Report/GetInstituteReport`, `GetInstituteMemberReport`, `GetInstitutionReport` |
| `/reports/pastor-transfer` | Pastor Transfer report | `Report/GetPastorTransferReport`, `GetPastorTransferReportOptions` |
| `/reports/custom` | Custom report list | `CustomReport/GetCustomReports`, `DeleteCustomReport` |
| `/add-custom-report`, `/edit-custom-report`, `/view-custom-report` | builder (type chooser on Add) and viewer; id and type in `location.state` (F-22) | `GetCustomReportColumns`, `GetCustomReport`, `SaveCustomReport`, `UpdateCustomReport`, `RunCustomReport` |

## 5. Limits to mirror in the forms (named constants in the frontend)

Report name 100, description 500, at most 40 columns, at least 1, each column once; page size at most 100; transfer report dates both or neither, end not before start. The report type chooser offers Pastor (4), Staff (5), Religious Men (6), Religious Women (7).

## 6. Not in the answers, never

No file, path or URL of a generated report; no user id, role or diocese accepted from a request; no HTML (the Bishop's message and the announcement texts are plain text); no whole-table result (every list and run is paged); no data of another diocese.

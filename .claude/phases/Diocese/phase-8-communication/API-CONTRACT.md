# Phase 8 - API contract: Announcements and the Bishop's Message

Items 5.3 and 5.4 of `Doc/Migration/DiocesePortal/MAPPING.md` (legacy analysis: inventory D sections 3.1 and 3.2) (decision D18 in `IMPLEMENTATION-BRIEF.md`), written by the backend agent on 2026-11-16 right after the code compiled and before the long test work, so that the frontend agent can align to it. The shapes below are what the code returns (`AnnouncementController`, `BishopMessageController`, script `100_dbo_Announcement.sql`); where the code and this file ever differ the code wins and this file is corrected. Base URL of the Diocese API through the gateway: `http://localhost:5080/diocese/api/v1/` (direct: `http://localhost:5083/api/v1/`). Routes are `{Controller}/{Action}`; ids, paging and filters are in the **query string**; bodies are JSON (camelCase). The envelope is the usual one: `statusCode`, `statusMessage`, `resultData`, `errors[]` (`{ field, message }`), `traceId`, `timestamp`. Toast rule F-11: show `statusMessage` unchanged, titled with the page title ("Announcements", "Bishop's Message"). A 400 is "Invalid Request." with `errors[]` (the `field` is the PascalCase property name, for example `Title`, `AudienceIds`); a 401 is a missing or invalid token (the only status that signs the user out); a 403 is "You Do Not Have Permission To Perform This Action." unless a message below says otherwise; a 500 is "An Internal Server Error Occurred.".

Rights: `AnnouncementController` needs the menu right on **feature 5 (Announcements, route `/announcements`)** and `BishopMessageController` on **feature 6 (Bishop's Message, route `/bishop-message`)**; both are already in `Diocese.ModuleFeature` (script 008) so the sign-in menu needs no change. Any right (Read/Write or Read Only) reads; only Read/Write changes (POST, PUT, DELETE). The diocese, the user and the audit columns always come from the token, never from a request. The text of an announcement and the message are **plain text**: show them as text (a `<pre>`-like block, `white-space: pre-wrap`), never as HTML.

## 1. Announcements (`AnnouncementController`, feature 5)

The announcements of the signed-in user's diocese (the table `dbo.Announcement` is shared with the Parish portal, which writes its own rows with a parish; the Diocese API only ever reads and writes the rows with no parish).

**Visibility, decided by the server from the token** (never from the browser, as the legacy did): a user who holds the **Admin** (1) or **Bishop** (4) role sees every announcement of the diocese. Any other user sees the announcements he or she wrote, those posted to **All**, those posted to a role the user holds (the primary role and the added roles), and, when the user is an active Director, President or Vice President of an active diocese ministry body (council, association, commission, community), those posted to **Diocese Ministries Head**. An announcement the user may not see answers 404, as if it did not exist.

**Author rule, enforced on the server:** only the user who wrote an announcement can edit or delete it (403 "Only The Author Can Edit Or Delete This Announcement." for anyone else, even an Admin). `isAuthor` tells the page which rows it may offer Edit and Delete on: show them only when `isAuthor` is true **and** the user has Read/Write on the feature (a Read Only user is refused anyway).

**Audience option shape** (the Post To select, `GET AnnouncementOptions`, and the audience of a read announcement): `{ "id": number, "name": string }`. A positive `id` is a role; the negative ids are the special audiences **-1 All, -3 Parish, -5 Diocese Ministries Head, -6 Parish Ministries Head** (these four always come first, in that order, then the roles by name). Send the chosen ids as `audienceIds`.

### `GET Announcement/GetAnnouncements?pageNumber=1&pageSize=20&search=&sortBy=&sortDescending=false&fromDate=&toDate=`

- **200** "Data Retrieved Successfully." `resultData` = `{ "items": [ row ], "totalCount": 37, "pageNumber": 1, "pageSize": 20 }` with `row` = `{ "id": 12, "title": "Lenten Retreat", "dateFrom": "2026-11-16T00:00:00", "dateTo": "2026-12-01T00:00:00", "isAuthor": true, "postTo": "All, Parish, Staff" }`. `dateTo` is `null` for an announcement with no end. `postTo` is the audience names joined with ", " (the list column **Post To**). The row has no text (open it with `GetAnnouncement`).
- Paged, sorted and searched on the server: `search` is a **prefix of the title**; `sortBy` is `title`, `dateFrom` or `dateTo` (anything else, or empty, sorts by `dateFrom` with the latest first); `sortDescending` true/false. Page size 1 to the shared maximum.
- **Current announcements** (no dates): those whose Date To is **today (the server's UTC date) or later, or empty**, whatever the Date From (a scheduled one shows).
- **Previous announcements** (`fromDate` and `toDate` both sent, `yyyy-MM-dd`): those whose Date From is inside the range and whose Date To is empty or not after `toDate`. Offer the switch only to users with Read/Write on the feature: a **Read Only user who sends a range gets 403 "You Do Not Have Permission To View Previous Announcements."** (re-checked on the server). The legacy list also lost the Edit and Delete buttons in the filtered results; here `isAuthor` is always right.
- **400** `errors[]`: the paging rules of every list (page >= 1, page size 1 to the maximum, search and sort length); `ToDate` or `FromDate` "Both From Date And To Date Are Required." (only one of the two sent); `ToDate` "To Date Cannot Be Before From Date.".
- **403** no right on feature 5, or the range case above.

### `GET Announcement/GetAnnouncement?id=12`

- **200** "Data Retrieved Successfully." `resultData` = `{ "id": 12, "title": "Lenten Retreat", "content": "Text of the announcement.", "dateFrom": "2026-11-16T00:00:00", "dateTo": null, "isAuthor": true, "audiences": [ { "id": -1, "name": "All" }, { "id": 7, "name": "Staff" } ] }`. Use it for the read-only dialog (**View**, shows the text as text) and for the edit form (`audiences` are the selected options: send their ids back as `audienceIds`). The date rule does not apply: a past announcement can be opened.
- **404** "No Record Found." for an unknown id, a deleted one, another diocese's, a Parish-portal one, or one the user may not see.

### `GET Announcement/GetAnnouncementOptions`

- **200** "Data Retrieved Successfully." `resultData` = `[ { "id": -1, "name": "All" }, { "id": -3, "name": "Parish" }, { "id": -5, "name": "Diocese Ministries Head" }, { "id": -6, "name": "Parish Ministries Head" }, { "id": 5, "name": "Vicar General" } ]`: the four special audiences, then the roles the diocese can address (the global roles of types 0 and 1 and the diocese's own roles, minus Admin, Bishop, Associate Pastor and Assistant Pastor). A bounded list returned whole (not paged).

### `POST Announcement/SaveAnnouncement`  body `{ "title": "Lenten Retreat", "content": "Plain text.", "dateFrom": "2026-11-16", "dateTo": "2026-12-01", "audienceIds": [-1, 7] }`

`dateTo` may be `null` (no end). The author is the signed-in user.

- **201** "Saved Successfully." `resultData` = the new id.
- **400** `errors[]`: `Title` "Announcement Title Is Required.", "Announcement Title Is Too Long." (more than **200** characters); `Content` "Announcement Is Required.", "Announcement Is Too Long." (more than **4,000** characters); `DateFrom` "Date From Is Required."; `DateTo` "Date To Cannot Be Before Date From."; `AudienceIds` "Post To Is Required." (none), "Too Many Audiences Were Selected." (more than 100), "Every Audience Must Be A Valid Role Or Group, Once." (a code that is 0, below -6, or listed twice).
- **403** no Read/Write right on feature 5.
- **409** "An Announcement With This Title Already Exists." (the title is compared without case, after trimming, among the diocese's live announcements). Warn, keep the form.
- **422** "One Or More Selected Audiences Are Not Valid." (a code that the diocese does not offer, for example a deleted role, Admin, or a role of another diocese).

### `PUT Announcement/UpdateAnnouncement`  body `{ "id": 12, "title": "...", "content": "...", "dateFrom": "2026-11-16", "dateTo": null, "audienceIds": [-1] }`

The audience is replaced by the list sent; the author and the diocese never change.

- **200** "Updated Successfully.".
- **400** as for save plus `Id` "Announcement Is Required." (id <= 0).
- **403** no Read/Write right, or **"Only The Author Can Edit Or Delete This Announcement."** (the user did not write it).
- **404** "No Record Found." (unknown, deleted, another diocese's, or a Parish-portal announcement).
- **409** "An Announcement With This Title Already Exists." (the row itself is excluded). **422** "One Or More Selected Audiences Are Not Valid.".

### `DELETE Announcement/DeleteAnnouncement?id=12`

- **200** "Deleted Successfully." (a soft delete). **404** "No Record Found.". **403** no Read/Write right, or "Only The Author Can Edit Or Delete This Announcement.".

## 2. Bishop's Message (`BishopMessageController`, feature 6)

One current message per diocese, plain text. Read Only users see the text and no Save button.

### `GET BishopMessage/GetMessage`

- **200** "Data Retrieved Successfully." `resultData` = `{ "message": "Dear brothers and sisters..." }`; a diocese with no message yet answers 200 with `{ "message": "" }` (not 404).

### `PUT BishopMessage/SaveMessage`  body `{ "message": "Plain text." }`

Inserts the first message and replaces the current one (saving the same text again is a success). The author is the signed-in user.

- **200** "Saved Successfully.".
- **400** `errors[]`: `Message` "Message Is Required.", "Message Is Too Long." (more than **4,000** characters). The message cannot be cleared.
- **403** no Read/Write right on feature 6.

## 3. Limits to mirror in the form (named constants in the frontend)

Title 200, announcement text 4,000, Bishop's message 4,000, at most 100 audiences (the options are a few dozen). Date From required, Date To optional and not before Date From; Post To required (at least one); the previous-announcements range needs both dates, the end not before the start.

## 4. Not in the answers, never

No stored HTML: the legacy rich text (and its stored XSS) is replaced by plain text. No user id, role or diocese is accepted from a request: the visibility rule and the author rule use the token only. The Parish-portal announcements (a row with a parish) never appear in, and cannot be changed through, these endpoints. The legacy `Announcement/GetBishopMessageDetailsAsync` route (a second feature on the announcement controller) is replaced by the two actions of `BishopMessageController`.

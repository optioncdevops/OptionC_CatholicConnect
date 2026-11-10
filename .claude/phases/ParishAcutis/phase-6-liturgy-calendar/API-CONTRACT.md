# Phase 6 - API contract for the frontend (`parish-acutis`): Liturgy Calendar

Built and tested against the real API and the development database (`e2e-phase6.ps1`, 54 / 54 direct and 54 / 54 through the gateway, 2026-11-10). Base URL through the gateway: `http://localhost:5080/parish-acutis/api/v1/` (direct: `http://localhost:5081/api/v1/`; behind the gateway the API must run with the `https` launch profile). Every call needs `Authorization: Bearer <token>` from `Authentication/SignIn`. Routes are `LiturgyReading/{Action}`; filters and identifiers go in the **query string**, the add and the update have a **JSON body** (`Content-Type: application/json`, UTF-8). The envelope, the rights rules and the toast rule are those of phases 1 to 5.

## Envelope and rights (same as phases 1 to 5)

```json
{ "statusCode": 200, "statusMessage": "Data Retrieved Successfully.", "resultData": {}, "errors": [], "traceId": "...", "timestamp": "..." }
```

- The HTTP status equals `statusCode`. Show `statusMessage` **unchanged** in the toast titled "Liturgy Calendar" (the title of the page); it is Title Case and ends with a period.
- 400 (validation): `statusMessage` = "Invalid Request.", `errors` = `[{ "field": "LiturgyTitle", "message": "Title Is Required." }]`. 401 only signs the user out. **403**: the role has no right on the **Liturgy Calendar** feature (menu feature 9), or has Read Only and the action writes: hide or disable Add, Edit and Delete when the menu entry has `accessRight` 2. 500: "An Internal Server Error Occurred.".
- Rights: Read Only may call the three GET actions (`GetReadings`, `GetCalendar`, `GetReading`); `SaveReading` (POST), `UpdateReading` (PUT) and `DeleteReading` (DELETE) need Read/Write. Role 36 (Acutis Admin) has Read/Write.
- **Never send** `createdBy`, `updatedBy`, `userId`, `isDeleted` or any audit column: they are not part of any request and are ignored; the creator and updater are taken from the token. The answers carry no audit column either.
- **Dates are `yyyy-MM-dd` strings, both ways** (request and answer): `"2026-12-25"`, never a time, never `MM/dd/yyyy`. A value that is not exactly that (a time part, a word, `2026-13-45`) is answered 400. The year must be 1900 to 2100: any date in that range is allowed, **including a future date** (the legacy refused one). There is no time zone: the date a user picks is the date stored; do not convert through `Date` objects with a time zone (use the date text, or a date-only parser).

## The reading (what a reading holds)

| Field | Type | Required | Rule (server, authoritative) |
|---|---|---|---|
| `liturgyDate` | `yyyy-MM-dd` | yes | year 1900 to 2100; **one reading per date** (409 when the date is taken, on add **and** on update); the date of a deleted reading is free again |
| `liturgyTitle` | text | yes | 1 to **500** characters, not blank; free text: digits, punctuation, quotes are all allowed (the legacy accepted letters only and 50 characters) |
| `firstReading` | text | yes | not blank, at most **20,000** characters |
| `alleluia` | text | yes | not blank, at most 20,000 (the legacy page and template require it; the owner may relax it for Lent later, decision D-C8) |
| `gospel` | text | yes | not blank, at most 20,000 |
| `psalms` | text | no | at most 20,000; empty or only white space (spaces, tabs, new lines) is stored as `null` |
| `secondReading` | text | no | same |
| `dayOfSpecial` | text | no | same |
| `notes` | text | no | same |

- **Line breaks are kept** (CRLF, LF and tabs round trip exactly) and so is every Unicode character (accents, Greek, Cyrillic, Hebrew, Japanese, emoji): the columns are `nvarchar`. Show the texts with `white-space: pre-line` (or pre-wrap) so the line breaks show (the legacy popup lost them); the textareas must keep them.
- The limits are `LiturgyReadingLimits` in the API (title 500, text 20,000); the zod schema mirrors them and the messages below; the server answer is the authority.

## Calls

### `GET LiturgyReading/GetReadings` (the grid, server-paged)

Query: `pageNumber` (default 1), `pageSize` (default 10, 1 to 100), `search` (max 100), `sortBy` (`date` or `title`; anything else falls back to `date`; a value that is not a plain name such as `date;drop` or `1date` is 400), `sortDescending` (default false), and the optional range `fromDate` and `toDate` (`yyyy-MM-dd`, **inclusive**, either or both; `toDate` before `fromDate` is 400 "To Date Must Not Be Before From Date.").

- **`search` is a prefix match on the title**, any letter case (`Sunday` finds "Sunday 2 - Ordinary Time", not "Second Sunday"); `%` and `_` are LIKE wildcards. Debounce the input (rule F-14).
- **Default order is by date ascending** (no `sortBy`). The legacy list showed the newest first: send `sortBy=date&sortDescending=true` for the first load if the page should do the same. A title order breaks ties by the reading id, so pages never overlap.
- 200 `resultData`: `{ "items": [ { "liturgyId": 12, "liturgyDate": "2026-12-25", "liturgyTitle": "The Nativity Of The Lord", "firstReading": "Isaiah 9:1-6 ...", "gospel": "Luke 2:1-14 ..." } ], "totalCount": 365, "pageNumber": 1, "pageSize": 10, "totalPages": 37 }`.
- **`firstReading` and `gospel` in a row are cut to 200 characters in SQL** (a longer text ends with the ellipsis character `U+2026`, so a cut text is exactly 200 characters long and ends with `…`; a shorter text is whole). They are for the grid cells only: use `GetReading` for the full text. No other text column is in a row. Deleted readings are not listed.
- A page past the end answers 200 with no item and the unchanged `totalCount`. 400 for a page size over 100, page 0, a search over 100 characters. 403.

### `GET LiturgyReading/GetCalendar?from=2026-11-01&to=2026-11-30` (the calendar view)

Both dates are required, `yyyy-MM-dd`, **inclusive**; `to` not before `from`; the window covers **at most 62 days** (both ends counted: 2026-11-01 to 2026-12-31 is allowed, one more day is 400 "The Calendar Window Can Cover At Most 62 Days."); years 1900 to 2100.

- 200 `resultData`: a plain **list** (no paging, no wrapper), by date: `[ { "liturgyId": 12, "liturgyDate": "2026-12-25", "liturgyTitle": "The Nativity Of The Lord" } ]`; `[]` when the window has no reading. Only these three fields (the legacy sent every long text of every reading, twice): the popup loads the detail with `GetReading` when an event is clicked.
- Map each item to a FullCalendar event `{ id: liturgyId, title: liturgyTitle, start: liturgyDate, allDay: true }`. Load by the visible range in `datesSet` (`info.startStr` and `info.endStr` cut to the date part): a month view shows at most 6 weeks (42 days), well inside the limit. FullCalendar's `endStr` is **exclusive**; sending it as `to` simply reads one extra day, which is harmless (the extra day is outside the grid). Key the query by `[from, to]`, keep the previous data while the new range loads, refetch after every add, update and delete.
- There is at most one reading per date, so a day cell has at most one event.
- 400 for a missing date ("From Date Is Required." / "To Date Is Required."), a window ending before it starts, a window over 62 days, a date outside 1900 to 2100 ("From Date Must Be Between The Years 1900 And 2100."), a value that is not a date (`The value 'x' is not valid for From.`). 403.

### `GET LiturgyReading/GetReading?id=12` (the popup and the edit form)

200 `resultData`: `{ "liturgyId": 12, "liturgyDate": "2026-12-25", "liturgyTitle": "...", "firstReading": "...", "psalms": null, "secondReading": null, "alleluia": "...", "gospel": "...", "dayOfSpecial": null, "notes": null }` (all nine content fields; an unset optional text is `null`: show no block for it, the legacy showed empty blocks). **404 "No Record Found."** for an unknown or deleted reading. 403.

### `POST LiturgyReading/SaveReading` (JSON)

```json
{ "liturgyDate": "2026-12-25", "liturgyTitle": "The Nativity Of The Lord", "firstReading": "Isaiah 9:1-6", "psalms": "Psalm 96", "secondReading": null, "alleluia": "Alleluia, alleluia.", "gospel": "Luke 2:1-14", "dayOfSpecial": null, "notes": null }
```

Answers: **201** "Saved Successfully." with `resultData` = the new `liturgyId`. **409** "A Reading Already Exists For This Date." (the date is taken by a reading that is not deleted; also when two users save the same date at the same moment: exactly one wins). **400** with the field messages below. 401, 403, 500. Navigate back to the Liturgy Calendar after a save (the legacy went to `/user-details`).

### `PUT LiturgyReading/UpdateReading` (JSON)

The same body plus `"id": 12` (the reading to change; it replaces **all nine** content fields, so send the whole form; a field sent as `null` or empty is cleared). Answers: **200** "Updated Successfully."; **404** "No Record Found." (unknown or deleted id); **409** "A Reading Already Exists For This Date." when **another** reading has the date (a reading may keep its own date; the legacy allowed two readings on one date after an edit); **400** ("Reading Id Is Required." for a missing id, plus the same field messages as the add). 401, 403, 500.

### `DELETE LiturgyReading/DeleteReading?id=12`

Answers: **200** "Deleted Successfully." (a soft delete: the reading disappears from every list; its date can be given to a new reading); **404** "No Record Found." when there is no such reading or it is already deleted (the legacy answered 200 for anything). 401, 403, 500. Ask for a confirmation in the UI first (the legacy grid delete was a stub with no dialog).

## Messages of the 400 answers (Title Case, from the server)

| Field | Message |
|---|---|
| `LiturgyDate` | "Date Is Required." / "Date Must Be Between The Years 1900 And 2100." |
| `LiturgyTitle` | "Title Is Required." / "Title Must Be At Most 500 Characters." |
| `FirstReading` | "First Reading Is Required." / "First Reading Must Be At Most 20,000 Characters." |
| `Psalms`, `SecondReading`, `DayOfSpecial`, `Notes` | "Psalms Must Be At Most 20,000 Characters." (and the same for the other three) |
| `Alleluia` | "Alleluia Is Required." / "Alleluia Must Be At Most 20,000 Characters." |
| `Gospel` | "Gospel Is Required." / "Gospel Must Be At Most 20,000 Characters." |
| `Id` (update) | "Reading Id Is Required." |
| `FromDate`, `ToDate` (grid), `From`, `To` (calendar) | "From Date Is Required." / "To Date Is Required." (calendar only) / "From Date Must Be Between The Years 1900 And 2100." / "To Date Must Be Between The Years 1900 And 2100." / "To Date Must Not Be Before From Date." / "The Calendar Window Can Cover At Most 62 Days." |

**Known gap of the shared pipeline (not this phase's code):** a body whose **date is not a date** (or that is not JSON at all) is refused with 400 by the JSON reader **before** the validator runs, and its `errors[].message` is the framework's text, for example `The JSON value could not be converted to System.Nullable`1[System.DateOnly]. Path: $.liturgyDate ...`, with the field `$.liturgyDate`. The date picker never sends such a value, so the page need not handle it; if it shows up in a toast, it is a client bug. The defect is reported in `TEST.md` section 5 (the fix belongs in `CatholicConnect.Core`).

## Notes for the page

- Route `/liturgy-calendar` (title "Liturgy Calendar"): a **Choose View** switch (Calendar, Grid; default Calendar), buttons **Add Reading** (to `/add-liturgy-calendar`) and, in phase 7, Import Reading (keep it hidden until phase 7). Remove `liturgy-calendar` from `PENDING_PATHS`. The routes follow rule F-22 of the frontend standards: the list `/liturgy-calendar` (the legacy route stays), add `/add-liturgy-calendar` (the legacy route stays) and edit `/edit-liturgy-calendar` with the reading id in `location.state` (the legacy `/add-liturgy-calendar/:liturgyId` had a third segment and never worked); the edit form fetches the reading with `GetReading` by that id.
- Calendar view: month grid only (day-grid and interaction plugins), `GetCalendar` per visible range, a click on an event opens the popup (Date, First Reading, Psalms, Second Reading, Alleluia, "Today Gospel" label as in the legacy, Day Of Special, Notes; hide a block whose value is `null`) with **Edit** (Read/Write only) and **Delete** and **Close** buttons. A click on a free day may open the add form with that date (nice to have; the legacy did not).
- Grid view: server-bound `DataTable` (rule F-14) with the columns Date, Title, First Reading, Gospel (the cut texts), row actions Edit and Delete (Read/Write only); search box (prefix of the title), sort by Date and Title, optional From and To date filters. Show the date with the app's date formatter from the `yyyy-MM-dd` text; sort on the server, never on the formatted text.
- Form: **Date** (a date picker, required, any date from 1900 to 2100, default today, **no `maxDate`**), **Title** (text, 500, no letters-only filter), **First Reading**, **Psalms**, **Second Reading**, **Alleluia**, **Gospel**, **Day Of Special**, **Notes** (textareas, 20,000, line breaks kept), buttons **Cancel** then **Save** (rule F-21; Title Case labels, rule F-12; placeholders `Enter ...` / `Select ...`; the form states once that required fields are marked). The legacy title "Add Reading Details" / "Edit Reading Details" stays the page title; the toast is titled with it.
- On a 409 keep the form open and show the API text on the toast (the field error is not needed); on a 404 after an edit load (the reading was deleted by someone else) show the API text and go back to the calendar.
- Users of the Read Only right see the calendar, the popup and the grid, with no Add, Edit or Delete.
- Frontend rule F-9 allows no mock branch in a feature service: the pages are tested against the real API (and the hooks and schema in unit tests); the cases to cover are the 409 duplicate date (on add and on update), the 404 of a deleted reading, the 62-day refusal of the calendar and the cut grid texts.

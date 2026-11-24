# Events - design and API contract (Diocese phase 11 / Parish phase 15, step B)

Builds on step A (News): read `API-CONTRACT.md` first. **Everything not stated here works exactly as News does** and mirrors the News code: the `DPCommon` placement, the explicit `NewsPortal`-style portal per controller with a 403 for a token of the other portal, `@CanManage` read by portal, the targeting (AllParishes / parishes / roles), the visibility rule ("live", "role match", diocese items read-only in the parish), status / publish / expiry / featured, files under the shared `Doc_BasePath` (folder `Events/`), the type checked on the bytes, the edit check before writing bytes, the rich text through `ConversionHelper.ToSafeRichText`, the messages in `DPCommonMessageCatalog`, and the tests and e2e coverage.

Owner decisions (2026-11-23), on top of those of step A:
1. The **Diocese Calendar** menu item (Diocese feature 40, `/diocese-calendar`, today a "Coming Soon" placeholder for a postponed Google Calendar embed) shows the Events **Month view** instead. The Google Calendar embed stays postponed.
2. No public-site features, as in News: no .ics file and no anonymous endpoints. "Add to Calendar (.ics)" from the document is not built.
3. The separate **Event** service (`Source/Backend/src/Services/Event`, schema `Event`, the ticketed events of the ED products) is **not** touched. To avoid any confusion with it, the objects here are named **`ChurchEvent`**.

## 1. Fields

| Field | Rule |
|---|---|
| CategoryId | a master list, as News categories: `dbo.ChurchEventCategory` (system rows Diocesan, Parish, Liturgical, Charities, Youth, Other + the diocese's own), the Diocese Data Acquisition list **node 7** "Event Category" (name 100) |
| Title | required, 200 |
| StartDate, EndDate | dates; EndDate >= StartDate, EndDate - StartDate <= 31 days |
| IsAllDay | when 1, TimeFrom and TimeTo are NULL |
| TimeFrom, TimeTo | `time(0)`, optional when not all-day; TimeTo after TimeFrom on a one-day event |
| ScheduleNote | optional, 200 ("Doors 5:45 / Dinner 6:45") |
| VenueName 200, Address 500, MapUrl 500, OnlineMeetingUrl 500 | optional; URLs absolute http / https |
| Recurrence | 0 None, 1 Weekly (same weekday as StartDate), 2 Monthly (same day of month as StartDate; a month without that day is skipped) |
| RecurrenceUntil | required when Recurrence > 0, after StartDate and at most 1 year after it; NULL when 0 |
| ShortDescription 500 (required), Description (rich text, 100,000) | as News |
| IsRegistrationRequired, RegistrationUrl 500, RegistrationDeadline (date, not after StartDate), CostInfo 500 | optional; URL and deadline are allowed only when registration is required |
| ContactName 150, ContactEmail 256 (valid e-mail), ContactPhone 30 | optional |
| Status, PublishAt, ExpiresAt, IsFeatured, AllParishes, ParishIds, RoleIds | as News (no tags on events) |
| Files | banner (JPEG/PNG 5 MB), gallery images (kind 1, JPEG/PNG 5 MB, at most 20), **flyer** (kind 2, one file: JPEG, PNG or PDF, 10 MB; uploading a new flyer replaces the old one) |

## 2. Database (next free script, 161 at 2026-11-23: re-check)

`dbo.ChurchEventCategory`, `dbo.ChurchEvent`, `dbo.ChurchEventParish`, `dbo.ChurchEventRole`, `dbo.ChurchEventFile`. Reuse the News table types (`dbo.NewsIdListType`) or add equivalents; indexes created with the tables (including every foreign key column, as review found for `NewsRole`). `dbo.usp_ChurchEvent_Manage`, ActionId in ascending order with no gaps:

| ActionId | Action |
|---|---|
| 1 to 10 | as News 1 to 10 (insert, update, delete, get by id, list, options, add file, remove file, file info, set banner); action 4 also returns a sixth result set **related events**: up to 5 other visible, live, upcoming (EndDate >= today) events of the same category, nearest first (Id, Title, StartDate, EndDate) |
| 11 | **calendar**: `@FromDate`, `@ToDate` (at most 62 days), optional `@CategoryId`. One row per **occurrence** inside the range of every visible event whose Status is Published (for a caller without `@CanManage`, also inside the publish window): EventId, Title, CategoryId, CategoryName, OccurrenceStart (date), OccurrenceEnd (date), IsAllDay, TimeFrom, TimeTo, IsDiocese. The occurrences of a recurring event are generated set-based (a tally or date list, no loop), each with the event's length. Order: OccurrenceStart, TimeFrom, Title, EventId |

List (5) filters: `@Search` (title prefix), `@CategoryId`, `@Status`, `@IsFeatured`, `@Source` (Parish portal 0 all, 1 own, 2 diocese), `@When` (0 all, 1 upcoming: EndDate >= today or RecurrenceUntil >= today, 2 past). Sort whitelist `startDate` (default: upcoming first, ascending, for `@When` 1; latest first otherwise), `title`, `status`, `publishAt`; Id tie-breaker. List row: Id, Title, CategoryName, StartDate, EndDate, IsAllDay, TimeFrom, TimeTo, Recurrence, VenueName, Status, PublishAt, IsFeatured, IsDiocese, IsEditable, HasBanner.

Menu: Diocese "Events" next free feature id, a top-level item after News under the Communication section (icon from `navIcons.ts`, e.g. `CalendarDays` if present), route `/events`; Parish "Events" next free id, child of 17 Communication after News, route `/events`. Rights copied from Announcements, as News. Diocese feature 40 Diocese Calendar keeps its id and route; its existing rights stay.

## 3. API (controller `ChurchEvent` in Diocese and Parish, route `ChurchEvent/{Action}`)

| Action | Verb | Notes |
|---|---|---|
| `GetEventList` | GET | `ChurchEventQueryDTO` (paging, search, sort, categoryId?, status?, isFeatured?, source?, when?) |
| `GetEventById` | GET | `id`: `{ item, parishes, roles, files, related }` |
| `GetEventOptions` | GET | `{ categories, roles, parishes }` |
| `GetEventCalendar` | GET | `fromDate`, `toDate` ("yyyy-MM-dd", at most 62 days), `categoryId?`: `CalendarOccurrenceResult[]`. **Diocese portal: allowed with a read right on Events OR on feature 40 Diocese Calendar** (the same for `GetEventById`, `GetBanner` and `GetFile`, so a calendar user can open an event; such a caller is never a manager, so `@CanManage` is 0 and they see live items only); Parish portal: a read right on Events |
| `SaveEvent` POST, `UpdateEvent` PUT, `DeleteEvent` DELETE (`id`) | | as News |
| `UploadBanner` POST, `RemoveBanner` DELETE, `GetBanner` GET | | as News (`newsId` becomes `eventId`) |
| `UploadFile` POST (`eventId`, `kind` 1 image / 2 flyer, `file`), `DeleteFile` DELETE, `GetFile` GET (`eventId`, `fileId`) | | as News; a flyer replaces the previous flyer in the same transaction and the service deletes the old file |

JSON camelCase; `startDate`, `endDate`, `recurrenceUntil`, `registrationDeadline` as "yyyy-MM-dd"; `timeFrom` / `timeTo` "HH:mm" or null; `publishAt` / `expiresAt` UTC "...Z". `SaveEvent` returns the new id in the standard data field.

## 4. Frontend (module `src/modules/events` in `diocese` and `parish`)

- Routes `/events`, `/add-event`, `/edit-event`, `/view-event` (id in the navigation state, F-22). Page title "Events".
- `/events` has two views, **List** and **Month** (shared tabs or a toggle). List: server `DataTable` (Title, Category, Start, End, Time / "All Day", Recurrence, Venue, Status, Featured) with filters Category, Status, Featured, When (Upcoming default, Past, All) and, in the parish, Source with the "Diocese" badge. Month: the shared `MonthCalendar` over `GetEventCalendar` for the visible grid range, a Category filter; a click on an occurrence opens `/view-event`.
- Form: every field of section 1. All Day hides the times; Recurrence shows Repeat Until; Registration Required shows the URL, deadline and cost; the Audience section as News. Banner, gallery and flyer cards appear after the first save, reusing the News card patterns (with `validate...Files` in the validator and `resetOptions: { keepDirtyValues: true }` on the form).
- View: banner, title, date line (with times or "All Day", the recurrence text), the schedule note, a side card Location / Date / Time / Registration / Contact, map and online links through `openInNewTab`, short description, `RichTextView`, flyer (image shown, PDF downloaded), gallery, and "More {Category} Events" from `related`.
- **Diocese app only:** replace the `diocese-calendar` placeholder (remove it from `PENDING_PATHS`) with a read-only page titled "Diocese Calendar" showing the same Month view (reuse the events Month component), linking each occurrence to `/view-event`. The view page opened from it has no Edit for a user without an Events write right.
- Everything else as News: shared components only, Title Case, server messages, shared loaders, no shared `src/app` change without telling the coordinator.

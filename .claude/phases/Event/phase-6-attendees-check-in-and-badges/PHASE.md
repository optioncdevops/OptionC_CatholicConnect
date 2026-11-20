# Phase 6 - Event Attendees, Check-in and Badges

State: In Progress (design, database and backend done 2026-11-14; end to end and frontend next) | Depends on: 5 | Scope: attendees, check-in, import and export, badge templates and printing | Items: 28 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Started on 2026-11-14 by the owner's instruction ("just start next phase implement"; phase 4 and 5 still wait for scripts and click-through, rule "one phase at a time" waived as before). The legacy pages and procedures were read again (`Inventory/A_event_registration_orders.md` sections 2.11, 2.15, 3 procedures 25, 26, 30 to 32, defects 5, 11, 12, 16, 19, 21, 22, 28, 31). The procedure bodies are not available; every rule below is re-specified from the callers and recorded as a decision P6-n (defaults, owner to confirm).

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-A.25 | Print badges attendee selection with role filter (`view-event-badges`). | Build | Analyzed |  |
| E-A.26 | Badge template collections (`view-event-badge-templates`, use/delete). | Build | Analyzed |  |
| E-A.27 | Add custom badge: background image + CKEditor text + preview (`add-custom-badge`). | Build | Analyzed |  |
| E-A.28 | Static badge pages one/two/three (`badge-one`, `badge-two`, `badge-three`). | Build | Analyzed |  |
| E-A.29 | Generate and print dynamic badges (`generate-dynamic-event-badges`). | Build | Analyzed |  |
| E-A.30 | Check-in attendees list with filters (`view-checkin-attendees`). | Build | Analyzed |  |
| E-A.31 | Check-in attendee entry page, scan/manual (`check-in-attendees`). | Build | Analyzed |  |
| E-A.32 | Manage attendees list with ticket type filter (`manage-attendees`). | Build | Analyzed |  |
| E-A.33 | Add / view attendee detail form (`add-attendees`, save unwired). | Build | Analyzed |  |
| E-A.34 | Import attendees: template, upload parse, editable review, import (`import-attendees`, `/EMS/Attendees/UploadFiles`). | Build | Analyzed |  |
| E-A.35 | Export blank attendee Excel template (`export-attendees`). | Build | Analyzed |  |
| E-A.79 | `get-attendees-details` check-in list. | Build | Analyzed |  |
| E-A.80 | `get-manage-attendees-details`. | Build | Analyzed |  |
| E-A.81 | `get-attendees-details-by-id`. | Build | Analyzed |  |
| E-A.82 | `delete-attendees`. | Build | Analyzed |  |
| E-A.83 | `set-checkin`. | Build | Analyzed |  |
| E-A.84 | `import-attendees` (API). | Build | Analyzed |  |
| E-A.85 | `save-eventregistration-details` (staff registration, no caller). | Build | Analyzed | Staff registration, no caller: decide in phase |
| E-A.91 | `get-event-badges-details`. | Build | Analyzed |  |
| E-A.92 | `upload-files` (badge image). | Build | Analyzed |  |
| E-A.93 | `save-badges-info`. | Build | Analyzed |  |
| E-A.94 | `customize-template-badges`. | Build | Analyzed |  |
| E-A.95 | `preview-badges`. | Build | Analyzed |  |
| E-A.96 | `update-preview-badges`. | Build | Analyzed |  |
| E-A.97 | `generate-dynamic-badges`. | Build | Analyzed |  |
| E-A.98 | `view-template`. | Build | Analyzed |  |
| E-A.99 | `delete-event-template`. | Build | Analyzed |  |
| E-A.117 | Attendee check-in flow. | Build | Analyzed |  |

## 2. Design

### 2.1 Decisions (defaults in force until the owner changes them)

| Id | Decision | Why |
|---|---|---|
| P6-1 | Three new features in `Event.ModuleFeature` (script 096): 28 **Attendees** (`/attendees`), 29 **Check-In** (`/check-in`), 30 **Badges** (`/badges`); same rights seeding rule as phase 0 (Admin ReadWrite, other roles Deny until the owner grants). Add / edit / delete / import need ReadWrite, lists need Read. The staff orders page keeps feature 5 (P5-16) | the legacy "Registrations" and "During & After Event" menu groups |
| P6-2 | A staff-added or imported attendee belongs to a **staff booking**: `Event.Booking.ParticipantId` becomes NULL, new columns `Source` (1 participant, 2 staff add, 3 import) and `CreatedBy`; a staff booking has one item per ticket, amounts 0, status Confirmed (2), no discount. Capacity, ticket numbers and the sold count keep working unchanged (they count attendees of bookings that are not Cancelled). Staff bookings are not in "my bookings" and not in the staff Orders list (they are not orders) | legacy `save-eventregistration-details` had no caller; the attendee table needs a booking (phase 5) |
| P6-3 | An attendee is the phase 5 attendee (ticket, first name, last name, optional e-mail, answers to the event's registration questions). The legacy fixed import columns (middle name, DOB, gender, physically challenged, phone, referred by) were registration questions in the legacy system; here they are whatever questions the event's registration form (phase 4) has. The import template is generated per event: `Ticket`, `First Name`, `Last Name`, `Email`, then one column per question of the form | fixes the fixed 9-column template that did not match the form (legacy defect 22) |
| P6-4 | Staff add and import use the same sale rules as a participant booking except price: the ticket must be live (not deleted), within the event capacity, ticket quantity and max registrations; the sales period and the per-order limits are not applied (staff may add after sales close); the event must not be Completed (-6); required questions must be answered (-18, -19 as phase 5) | staff override of the sales window |
| P6-5 | **Delete attendee** is allowed only for staff-added or imported attendees (source 2 or 3) that are not checked in; an attendee of a participant booking is refused with 409 (the booking is the participant's order; cancelling bookings is not in this phase). When the last attendee of a staff booking goes, the empty booking is removed | legacy deleted any attendee (money lost); no cancel flow yet |
| P6-6 | **Check-in:** each attendee has a stable code (`AT` + 10 characters, phase 5). Check-in is by code (a scanner types it like a keyboard, as in the legacy; the code typed is really checked, legacy defect) or by the row action; `CheckedInAt` and `CheckedInBy` are stamped by the server; checking in twice is refused (409), an Undo Check-In action exists; a Completed event refuses both (-6). No camera scan (owner question 7 of the inventory: keyboard-wedge scanner only) | fixes legacy defect "typed value only tested for non-empty" |
| P6-7 | **Import:** `.xlsx` only, at most 2 MB and 500 data rows, read with the shared BSoft.XlsxForge helper (D11), parsed and validated entirely on the server (names 1 to 50, e-mail format, ticket name must be one of the event's tickets, questions as phase 5); all rows or none: any error answers 422 with the list of `row` + `message` and nothing is written; the file is never stored. Duplicate e-mail in the same event is allowed (a family shares one) but is reported as a warning count in the answer | legacy header check accepted nearly any file, comma-joined lists, Gender defaulted to Male |
| P6-8 | **Badges are structured, not HTML:** a template is a title, up to 500 characters of plain text with the placeholders `[NAME]`, `[EVENTNAME]`, `[LOCATION]`, `[USERROLE]` (every occurrence replaced), a text colour (`#rrggbb`), a font size (12 to 48 pt), an alignment (left, centre, right) and an optional background image (`.jpg`, `.jpeg`, `.png`, 1 MB, stored under the service's `Doc_BasePath`, never a public folder). Two system templates (ids 1 and 2, `EventId` NULL, plain, centred) replace the legacy predefined ones. CKEditor and stored HTML are dropped (legacy defect 12, XSS) | security |
| P6-9 | **Printing:** `PrintBadges` answers a complete printable HTML document (`text/html`, built on the server with every value HTML-encoded, A6 page per badge, print stylesheet, no script) for at most 200 people; the page fetches it with the staff token as a blob and opens it in a new tab where the person uses the browser's Print. `PreviewBadge` answers the same document for one sample badge (the template with sample values). The legacy "save selection" calls (`save-badges-info`, `save-badges-list`) and the template activation (`update-preview-badges`) are dropped: the selection and the template travel in the print request | the legacy stored the selection in localStorage and rendered raw HTML client side |
| P6-10 | Badge people: participants = the attendees of the event (name, e-mail, role "Participant"); speakers = the event's speakers (phase 3; name, role "Speaker", no e-mail); the key of a person is `A{id}` or `S{id}`; the list is paged and searched on the server (name prefix), filtered by role 0 / 1 / 2 | legacy `get-event-badges-details` |
| P6-11 | Static prototype pages `badge-one/two/three` and the "Export Orders" placeholder are Dropped (non-functional, EV14); "Export Attendees" (an anchor without behaviour) is the DataTable CSV export of the list the shared table already offers | inventory 2.11, 2.15 |
| P6-12 | A custom template belongs to one event and its parish; it may be deleted by a ReadWrite role while no print is running (nothing references it: the template is chosen at print time); system templates cannot be deleted | |
| P6-14 | An attendee of a **Cancelled booking** (`Event.Booking.Status = 3`) is treated as not found by `usp_Attendee_Manage` ActionIds 2 (by id), 4 (update), 7 (check in) and 8 (undo) and is left out of the print data of `usp_Badge_Manage` ActionId 6 (the lists already excluded it); delete (ActionId 5) is unchanged. Scripts 121 (`optionccom_parish`, not applied) and 122 (`optionccom_ed`, applied 2026-11-17). P6-13 was never used | e2e E6-46, E6-84 |

### 2.2 Database (schema `Event`, rule 0.25; scripts from 096)

- **Script `096_Event_Attendee_Staff.sql`**: re-runnable `ALTER`s (`Event.Booking`: `ParticipantId` NULL, `Source tinyint NOT NULL DEFAULT 1`, `CreatedBy int NULL`; `Event.Attendee`: `CheckedInAt datetime2(3) NULL`, `CheckedInBy int NULL`, filtered index `IX_Attendee_EventId_CheckedIn (EventId) INCLUDE (CheckedInAt)` if the plan needs it); `Event.ModuleFeature` rows 28 to 30 and the default rights; procedure **`Event.usp_Attendee_Manage`** (one per feature, `@ActionId` first, in order, `DefaultNumber` members): 1 list of the event's attendees (page, count; header with event name, `IsCompleted`; filters ticket id, free / paid, check-in status; search by name / e-mail / code prefix; sort whitelist `name`, `ticket`, `checkedInAt`, `email`), 2 attendee by id (row + answers + the questions), 3 add (staff, creates the staff booking), 4 update (names, e-mail, answers), 5 delete (P6-5), 6 import (JSON array, all or none), 7 check in by code or id, 8 undo check-in, 9 import template (ticket names and questions for the template). Result codes: 0 not found (also another parish), -6 Completed, -14 not allowed to delete (participant booking), -15 already checked in, -16 ticket not found or deleted, -17 sold out, -18 required answer missing, -19 answer not an option, -21 not checked in (undo), -22 import row error (per-row result set). Writes: `SET XACT_ABORT ON`, one transaction, `UPDLOCK` on the event row before the capacity checks (as 093).
- **Script `097_Event_Badge.sql`**: table **`Event.BadgeTemplate`** (Id, EventId NULL FK `dbo.Event`, Title nvarchar(100), BodyText nvarchar(500), TextColor char(7), FontSize tinyint, Alignment tinyint (1 left, 2 centre, 3 right), BackgroundFile nvarchar(260) NULL, IsSystem bit, CreatedBy, CreatedAt, UpdatedAt; `IX_BadgeTemplate_EventId`), seed of the two system templates; procedure **`Event.usp_Badge_Manage`**: 1 people (page, count; role filter, search), 2 templates of an event (system + own), 3 template by id, 4 add template, 5 delete template, 6 print data (the people of a key list joined to the event: name, event name, location, role), 7 file name of a template background. Codes: 0 not found, -6 not used, -23 title exists in the event, -24 system template cannot be deleted.
- Plan checks on a scratch database with 100,000 attendees of one event (first page, page 2,500, search by name prefix, check-in by code, the check-in status filter) rolled back; header of each script records it (backend 0.28).

### 2.3 Backend (Event service)

| Controller | Feature (right) | Actions |
|---|---|---|
| `AttendeeController` | Attendees (28) | `GET GetAttendees?eventId` (paged, filters), `GET GetAttendeeById?eventId&id`, `POST SaveAttendee?eventId`, `PUT UpdateAttendee?eventId&id`, `DELETE DeleteAttendee?eventId&id`, `POST ImportAttendees?eventId` (multipart `.xlsx`), `GET GetImportTemplate?eventId` (xlsx file) |
| `CheckInController` | Check-In (29) | `GET GetCheckIns?eventId` (the same list with the check-in status filter), `POST CheckIn?eventId` (body `{ attendeeCode }`), `PUT CheckInAttendee?eventId&id`, `PUT UndoCheckIn?eventId&id` |
| `BadgeController` | Badges (30) | `GET GetBadgePeople?eventId` (paged), `GET GetBadgeTemplates?eventId`, `GET GetBadgeTemplateById?eventId&id`, `POST SaveBadgeTemplate?eventId` (multipart, optional image), `DELETE DeleteBadgeTemplate?eventId&id`, `GET GetBadgeTemplateImage?eventId&id`, `POST PrintBadges` (body `{ eventId, templateId, keys[] }`, `text/html`), `GET PreviewBadge?eventId&templateId` (`text/html`) |

Layers as phase 5: Controller (one return line) -> Service (only try/catch, `ResultArgs`, `AppLogger`, messages in `EventMessageCatalog`) -> Repository (Dapper through `IDapperHandler`, names in `QueryText.cs`, `StoredProcedure.cs`, `Params.cs`) -> procedures; FluentValidation before the action; the parish, the user and the event scope come from `UserContextData` and the event row, never from the request. Tests with the code: controller, validator and service tests in the mirrored folders (and the missing phase 5 controller and validator tests are added in this phase, the gap found at the phase 5 close). Import parsing and the badge HTML builder are services with their own tests.

### 2.4 Frontend (app `event`)

Modules `attendees` (`/attendees` list with ticket and free / paid filters, `/add-attendee`, `/edit-attendee`, `/import-attendees` three steps: Download Template, Upload, Result), `check-in` (`/check-in`: a scan box "Scan Or Enter Attendee Code" above the paged list with the check-in status filter, row actions Check In / Undo Check-In), `badges` (`/badges`: role filter, people table with row selection (at most 200), template picker, Preview and Print Badges; `/badge-templates` list; `/add-badge-template` form with the image upload and a live text preview using the shared components only). Each module to the frontend standards (F-1 to F-27). Event picker as the tickets module (`?eventId=`). Sidebar entries come from the API menu (features 28 to 30).

### 2.5 Optimisations

The legacy loaded every attendee with dynamic columns into a client-paged grid and printed from `localStorage`; here every list is paged, sorted and searched in SQL, check-in is one indexed update by code (`UX_Attendee_AttendeeCode`), the import is one set-based `OPENJSON` insert, the badge document is built from one page of keys.

## 3. Work breakdown

- [x] Design written (defaults in force; owner to confirm P6-1 to P6-12)
- [x] Database: scripts 096 and 097 applied twice to the scratch database; hand tests; plan check on 100,000 attendees (not yet on `optionccom_parish`)
- [x] Backend: 3 controllers (19 endpoints), services, repositories, validators, import and badge builders; tests (API 897, Application 647); build 0 / 0 (2026-11-14)
- [ ] Backend tests carried over: the phase 5 controller and validator tests (5 controllers) and a phase 6 security test of the filter
- [ ] End to end: `e2e-phase6.ps1` direct and through the gateway
- [ ] Frontend: modules `attendees`, `check-in`, `badges` in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`
## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.



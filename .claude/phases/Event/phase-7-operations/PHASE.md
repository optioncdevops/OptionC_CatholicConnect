# Phase 7 - Event Operations

State: In Progress (design, database and backend done 2026-11-14; end-to-end script and frontend next) | Depends on: 2 (and 5 for the participant join links) | Scope: budgets and expenses, checklist, contact directory, live streaming | Items: 39 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Started on 2026-11-14 by the owner's instruction ("start with next phase"; phase 6 still needs its end-to-end script and frontend, rule "one phase at a time" waived as for phases 3 to 6). The legacy pages and API were read again from `Inventory/B_event_support_modules.md` sections 2.3, 2.4, 2.5, 2.7, 2.12, 3 (procedures 4 to 8, 11, 20) and the defects 1, 3, 4, 7, 11, 14 to 16, 18. The procedure bodies are not available (open question 1 of the inventory); every rule that lived only in SQL is re-specified from the callers and recorded as a decision P7-n (defaults, owner to confirm). Module decisions in force: EV7 (Zoom link-only), EV9 (volunteers replaced by users of the parish), EV12 (files under `Doc_BasePath`), EV13 (start empty).

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-B.17 | View Budgets: summary cards, grid, multi delete. | Build | Analyzed | `/budgets` |
| E-B.18 | Add/Edit Budget with the expense grid and modal, attachment. | Build | Analyzed | `/add-budget`, `/edit-budget` |
| E-B.22 | Expense attachment upload. | Build | Analyzed | `Budget/UploadExpenseAttachment` (P7-5) |
| E-B.23 | `get-budget-details` 1. | Build | Analyzed | `Budget/GetBudgets` |
| E-B.24 | `get-budget-detail-by-id` 5. | Build | Analyzed | `Budget/GetBudgetById` |
| E-B.25 | `save-budget` 2. | Build | Analyzed | `Budget/SaveBudget`, `UpdateBudget` |
| E-B.26 | `get-budget` 4 (all budgets, dropdown). | Build | Analyzed | merged: the expense belongs to the budget being edited; the all-budgets list is not rebuilt (legacy defect 14) |
| E-B.27 | `delete-budget` 3 (csv ids). | Build | Analyzed | `Budget/DeleteBudgets` (JSON ids) |
| E-B.28 | `save-payment` 2 (over-balance rule -1). | Build | Analyzed | `Budget/SaveExpense`, `UpdateExpense` (P7-4) |
| E-B.29 | `get-payment-details` 1. | Build | Analyzed | `Budget/GetExpenses` |
| E-B.30 | `get-payment-details-by-id` 5. | Build | Analyzed | `Budget/GetExpenseById` |
| E-B.31 | `delete-payment` 3. | Build | Analyzed | `Budget/DeleteExpense` |
| E-B.32 | Checklist page: pending / completed lists, drag order, side panel, quick add. | Build | Analyzed | `/checklist` |
| E-B.36 | `get-check-list-details` 1 (DataSet). | Build | Analyzed | `Checklist/GetTasks` |
| E-B.37 | `get-check-list-by-id` 5. | Build | Analyzed | `Checklist/GetTaskById` |
| E-B.38 | `save-check-list` 2 (-1 / -99 / N volunteers). | Build | Analyzed | `Checklist/SaveTask`, `UpdateTask`; the volunteer availability check is dropped (EV9) |
| E-B.39 | `delete-check-list` 3. | Build | Analyzed | `Checklist/DeleteTask` |
| E-B.40 | `set-priority-check-list` 6. | Build | Analyzed | `Checklist/SetTaskImportant` |
| E-B.41 | `setas-completed` 7 / 8. | Build | Analyzed | `Checklist/SetTaskCompleted` |
| E-B.42 | `save-sort-order`. | Build | Analyzed | `Checklist/SaveTaskOrder` |
| E-B.43 | `get-checklist-by-filter` (dashboard widget). | Build | Analyzed | deferred to phase 10 (the dashboard reads the checklist table of this phase) |
| E-B.44 | Contact Directory: grid, search, favourites, volunteers merged. | Build | Analyzed | `/contact-directory` with the tabs Contacts and Parish Users (P7-9) |
| E-B.45 | Add/Edit Contact. | Build | Analyzed | `/add-contact`, `/edit-contact` |
| E-B.47 | `get-directory-details` 1 / 5. | Build | Analyzed | `Contact/GetContacts`, `GetContactById`, `GetParishUsers` |
| E-B.48 | `save-contact-directory` 2. | Build | Analyzed | `Contact/SaveContact`, `UpdateContact` |
| E-B.49 | `get-category-details-contact`. | Build | Analyzed | merged into `Contact/GetContactById?id=0` (the form options) |
| E-B.50 | `delete-contact` 3. | Build | Analyzed | `Contact/DeleteContact` |
| E-B.51 | `set-priority-contact-list` 6. | Build | Analyzed | `Contact/SetContactFavourite` |
| E-B.52 | `set-priority-volunteer-contact-list` 6. | Build | Analyzed | `Contact/SetUserFavourite` (users of the parish instead of volunteers, EV9) |
| E-B.68 | View Live Streaming: grid, add/edit modal, join. | Build | Analyzed | `/live-streaming` (link-only, EV7) |
| E-B.69 | `ZoomIndex` Web SDK join page. | Build | Analyzed | merged: Join opens the stored join link in a new tab; no SDK, no signature (EV7, defect 3) |
| E-B.70 | `ZoomMeeting` SDK meeting page. | Build | Analyzed | merged into the join link (EV7) |
| E-B.71 | `CreateZoom` server-side meeting creation. | Build | Analyzed | merged: no Zoom API call, no credentials (EV7, defect 3) |
| E-B.72 | `NewLiveStreaming` legacy full-page form. | Build | Analyzed | merged into the add / edit form (EV7) |
| E-B.73 | `DeleteZoom` legacy delete. | Build | Analyzed | merged into `LiveStream/DeleteLiveStream` |
| E-B.74 | `get-ems-live-streaming` 1. | Build | Analyzed | `LiveStream/GetLiveStreams` |
| E-B.75 | `savezoom-live-stream` (Zoom API then row) 2. | Build | Analyzed | `LiveStream/SaveLiveStream`, `UpdateLiveStream` (link-only) |
| E-B.76 | `delete-zoom-meetings` 4. | Build | Analyzed | `LiveStream/DeleteLiveStream` |
| E-B.77 | `get-zoommeeting-by-id` 3. | Build | Analyzed | `LiveStream/GetLiveStreamById` |

Phase 5 left one item for this phase: E-A.42 "the Zoom join link comes with phase 7" (`event-portal` `/my-events`): built here as `ParticipantBooking/GetMyLiveStreams` (P7-12).

## 2. Design

### 2.1 Decisions (defaults in force until the owner changes them)

| Id | Decision | Why |
|---|---|---|
| P7-1 | The existing menu features are used: 11 **Checklist** (`/checklist`), 12 **Budgets** (`/budgets`), 15 **Contact Directory** (`/contact-directory`). A new feature 39 **Live Streaming** (`/live-streaming`, icon `Video`) is added after Contact Directory in the Event Operations group (script 101 restates the SortOrder of the menu); default rights as script 078 (roles 1, 6, 7, 11, 12 Read/Write). GET needs Read, every other verb Read/Write | the legacy event menu groups (2.12) |
| P7-2 | Budgets, expenses, tasks and live streams belong to **one event of the token's parish**; contacts belong to the **parish** (the legacy `OrgId`), not to an event. Every write of an event feature is refused for a Completed event (-6); budget and expense writes when the event's **Budget** switch is off, task writes when the **Checklist** switch is off (-9), as phase 3 does with its switches. Live streams and contacts have no switch | legacy "disabled when status = 3" and the per-event settings; defect 1 (no scope check) fixed |
| P7-3 | **Budget**: name 1 to 100, unique among the event's budgets in any letter case (-1); category = a row of the parish's Support Data node 2 Category (-2) (the legacy label "Event Type" is renamed "Category", defect 14); estimated cost and fund allotted 0 to 99,999,999.99 (`decimal(18,2)`, currency = the event's `CurrencyCode`); notes 0 to 500. The fund allotted cannot go below the total of the budget's expenses (-25). Computed on the server, never sent: `ExpenseTotal` (all expenses), `PaidTotal` (paid ones), `ExpenseCount`, `BalanceAmount = FundAllotted - ExpenseTotal`, `Status` 1 In Progress / 2 Completed (`PaidTotal >= EstimatedAmount` and `EstimatedAmount > 0`). The list header carries the four summary cards: total estimated, total allotted, total expenses, total paid. The legacy "Fund Raised" card (donation income) comes with phase 8 (donations) | legacy cards and grid; the balance was computed in the browser with `parseInt` (defect 14) |
| P7-4 | **Expense** (the legacy "payment"; renamed because phase 5 has real payments): "Payment For" 1 to 150, amount 0.01 to 99,999,999.99, status 1 Pending / 2 Paid, payment date required for Paid and empty for Pending, **not in the future** (the legacy picker allowed only today onward: defect 14 fixed). An expense may not make the balance negative: the total of the budget's expenses (pending and paid) cannot exceed the fund allotted (-26, the legacy -1 "Balance" rule; a pending expense is a commitment). The expense belongs to the budget of the page; no budget picker | legacy modal and the over-balance rule |
| P7-5 | **Expense attachment**: optional, one per expense, `.pdf`, `.png`, `.jpg`, `.jpeg` by extension and first bytes, at most 2 MB, declared name at most 100; stored under `Doc_BasePath` `Events/Expenses` with a server-chosen name, the original name kept for the download; uploaded after the expense is saved (`UploadExpenseAttachment`, replaces the previous file), removable (`DeleteExpenseAttachment`), downloaded with the token (`GetExpenseAttachment`). Deleting an expense or a budget removes the files after the rows (row first, file second, as phase 3). Any file type and a public folder were allowed in the legacy (defect 4) | security |
| P7-6 | **Delete budgets**: 1 to 100 ids of the event in one call (the legacy multi delete); hard delete of the budgets with their expenses in one transaction; ids not of the event are ignored, none left = 0 | legacy multi delete; no other table refers to a budget |
| P7-7 | **Checklist task**: title 1 to 200, unique among the event's tasks in any letter case (-1, the legacy -99); due date optional, not after the event's last day in its time zone and, when set or changed, not before today (-5, the legacy picker); task category = a row of node 7 Task Category of the parish, optional (-2); assigned to = an active user of the parish, optional (-3; EV9 replaces the volunteer assignment, which the legacy page never sent: defect 15); status Pending / Completed with `CompletedAt` / `CompletedBy` stamped; important flag (the legacy "priority" star); `SortOrder` for the pending list (a new task goes last). At most 500 tasks per event (-8): the list is returned whole (bounded, rule 0.28.2), pending by `SortOrder` then completed newest first, with the counts. The volunteer availability check (-1 / N / 0 codes), the "Volunteers Required" field and the "Send Donation Request" modal are **dropped** (EV9; the modal had no code) | legacy page; EV9 |
| P7-8 | **Task order**: `SaveTaskOrder` takes the ids of the event's pending tasks in the new order (1 to 500, each once); ids not of the event or not pending answer -2 and nothing changes | legacy csv `DisplayOrder` |
| P7-9 | **Contact**: first name 1 to 50, last name 0 to 50 (letters, spaces, `'`, `-`, `.`; the legacy "letters only" broke names like O'Brien), category = node 2 Category of the parish (-2), company 1 to 50, job title 1 to 50, e-mail required, valid, at most 255 (legacy 50), unique among the parish's contacts in any letter case (-1, the legacy "Already Exists"), phone 10 to 15 digits after removing spaces, `(`, `)`, `-`, `.` and a leading `+` (stored as typed, at most 20), notes 0 to 500, favourite flag. Hard delete (nothing refers to a contact). The legacy merged grid of contacts and volunteers becomes **two tabs**: Contacts (the table) and Parish Users (read only: the active users of the parish with name, e-mail, phone, role; a per-parish favourite flag in `Event.ContactUserFavourite`); each tab is paged, sorted (favourites first, then name) and searched in SQL (prefix of first name, last name, company or e-mail) | EV9; a merged paged union over two tables is slow and the edit rules differ; defect 16 (search box cleared) fixed by server search |
| P7-10 | **Live stream** (link-only, EV7): title 1 to 100, description 0 to 500 (the legacy never saved it: defect 18), join link required, an absolute `https` URL of at most 500, meeting id 0 to 50, passcode 0 to 50 (a meeting passcode the attendees need, not a credential of a user: shown to staff and to participants with a confirmed booking only), start and end as local date-times in the event's time zone (stored UTC), end after start, both within the event's start and end (-5). Only an **online** event (`ModeOfEvent = 1`) can have live streams (-27; the legacy menu showed the page only then). At most 50 per event (-8): the list is bounded and returned whole by start time. No Zoom API, no API key or secret, no SDK signature anywhere (defect 3); editing changes the row only (defect 18: edit created a second meeting) | EV7, security |
| P7-11 | **Join**: the staff page and the participant page open the stored join link in a new tab (`rel="noopener"`); nothing is put in a query string | defect 3 |
| P7-12 | **Participant join links** (phase 5 item E-A.42): `GET ParticipantBooking/GetMyLiveStreams?id` returns the live streams of the event of the participant's own booking when the booking is Confirmed (not Pending Payment, not Cancelled); otherwise 404 | owner decision EV7 and the phase 5 note |
| P7-13 | The dashboard checklist widget (`get-checklist-by-filter`, E-B.43) is deferred to phase 10, which builds the dashboard on these tables | phase 10 scope |

### 2.2 Database (schema `Event`, rule 0.25; scripts 098 to 101)

- **`098_Event_Budget.sql`**: `Event.Budget` (Id, EventId FK `dbo.Event`, Name nvarchar(100), CategoryId FK `Event.SupportData`, EstimatedAmount and FundAllotted decimal(18,2) with `CK` 0 to 99,999,999.99, Notes nvarchar(500) NULL, audit columns; `IX_Budget_EventId_Name` (EventId, Name) INCLUDE (CategoryId, EstimatedAmount, FundAllotted), `IX_Budget_CategoryId`); `Event.Expense` (Id, BudgetId FK, EventId (for the scope and the totals), Name nvarchar(150), Amount decimal(18,2) `CK` > 0, Status tinyint `CK` 1 / 2, PaymentDate date NULL (`CK`: Paid has a date, Pending none), AttachmentFile nvarchar(260) NULL, AttachmentName nvarchar(100) NULL, audit columns; `IX_Expense_BudgetId` INCLUDE (Amount, Status), `IX_Expense_EventId`). Procedure **`Event.usp_Budget_Manage`**: 1 insert budget, 2 update budget, 3 delete budgets (JSON id list; returns the attachment files), 4 budget by id (`@Id = 0`: the blank form with the categories), 5 list (header with the event name, `IsCompleted`, `IsModuleEnabled`, `CurrencyCode` and the four totals; page, count; sort name / estimated / allotted / balance; prefix search on the name), 6 insert expense, 7 update expense, 8 delete expense (returns the file), 9 expense by id, 10 expenses of a budget (page, count; sort date / name / amount), 11 set attachment (returns the previous file), 12 attachment file of an expense. Codes: 1 / new id, 0 not found, -1 name used, -2 category not of the parish, -6 Completed, -9 Budget switch off, -25 allotted below expenses, -26 over balance.
- **`099_Event_Checklist.sql`**: `Event.ChecklistTask` (Id, EventId, Title nvarchar(200), DueDate date NULL, CategoryId FK `Event.SupportData` NULL, AssignedUserId FK `dbo.UserDetails` NULL, IsCompleted, CompletedAt, CompletedBy, IsImportant, SortOrder int, audit columns; `UX_ChecklistTask_EventId_Title`, `IX_ChecklistTask_EventId_SortOrder` INCLUDE the list columns, `IX_ChecklistTask_CategoryId`, `IX_ChecklistTask_AssignedUserId`). Procedure **`Event.usp_Checklist_Manage`**: 1 insert, 2 update, 3 delete, 4 by id (`@Id = 0`: the blank form with the task categories and the active users of the parish), 5 list (header with counts, the whole list), 6 set completed, 7 set important, 8 save order (JSON id list). Codes: 0, -1, -2, -3, -5, -6, -8 (500 tasks), -9.
- **`100_Event_Contact.sql`**: `Event.Contact` (Id, ParishId FK `dbo.Parish`, FirstName, LastName, CategoryId, Company, JobTitle, Email nvarchar(255), Phone nvarchar(20), Notes, IsFavourite, audit columns; `UX_Contact_ParishId_Email`, `IX_Contact_ParishId_Favourite_Name` (ParishId, IsFavourite DESC, FirstName, LastName, Id) INCLUDE the list columns, prefix-search indexes on LastName and Company); `Event.ContactUserFavourite` (PK (ParishId, UserId)). Procedure **`Event.usp_Contact_Manage`**: 1 insert, 2 update, 3 delete, 4 by id (`@Id = 0`: the categories), 5 contacts (page, count), 6 parish users (page, count), 7 set contact favourite, 8 set user favourite. Codes: 0, -1, -2, -3 (user not an active user of the parish).
- **`101_Event_LiveStream.sql`**: `Event.LiveStream` (Id, EventId, Title nvarchar(100), Description nvarchar(500) NULL, JoinUrl nvarchar(500), MeetingId nvarchar(50) NULL, Passcode nvarchar(50) NULL, StartsAtUtc, EndsAtUtc datetime2(0), audit columns; `IX_LiveStream_EventId_StartsAtUtc`); feature 39 with its rights and the menu order. Procedure **`Event.usp_LiveStream_Manage`**: 1 insert, 2 update, 3 delete, 4 by id, 5 list of the event (header with the time zone and the event start and end), 6 the streams of a participant's confirmed booking. Codes: 0, -5, -6, -8 (50 streams), -27 not an online event.
- Writes: `SET XACT_ABORT ON`, one transaction, `UPDLOCK` on the event row before the limit and total checks (as 093). Plan checks on the scratch database with 100,000 rows (budgets of one event, expenses of one budget, tasks of one event above the 500 limit by direct insert, contacts of one parish) rolled back; figures in each script header (backend 0.28).

### 2.3 Backend (Event service)

| Controller | Feature (right) | Actions |
|---|---|---|
| `BudgetController` | Budgets (12) | `GET GetBudgets?eventId` (paged + totals), `GET GetBudgetById?eventId&id` (`id=0` blank form), `POST SaveBudget?eventId`, `PUT UpdateBudget?eventId&id`, `DELETE DeleteBudgets?eventId` (body `{ ids }`), `GET GetExpenses?eventId&budgetId` (paged), `GET GetExpenseById?eventId&id`, `POST SaveExpense?eventId&budgetId`, `PUT UpdateExpense?eventId&id`, `DELETE DeleteExpense?eventId&id`, `POST UploadExpenseAttachment?eventId&id` (multipart `file`), `DELETE DeleteExpenseAttachment?eventId&id`, `GET GetExpenseAttachment?eventId&id` (file) |
| `ChecklistController` | Checklist (11) | `GET GetTasks?eventId`, `GET GetTaskById?eventId&id` (`id=0` blank form), `POST SaveTask?eventId`, `PUT UpdateTask?eventId&id`, `DELETE DeleteTask?eventId&id`, `PUT SetTaskCompleted?eventId&id&isCompleted`, `PUT SetTaskImportant?eventId&id&isImportant`, `PUT SaveTaskOrder?eventId` (body `{ ids }`) |
| `ContactController` | Contact Directory (15) | `GET GetContacts` (paged), `GET GetParishUsers` (paged), `GET GetContactById?id` (`id=0` form options), `POST SaveContact`, `PUT UpdateContact?id`, `DELETE DeleteContact?id`, `PUT SetContactFavourite?id&isFavourite`, `PUT SetUserFavourite?userId&isFavourite` |
| `LiveStreamController` | Live Streaming (39) | `GET GetLiveStreams?eventId`, `GET GetLiveStreamById?eventId&id`, `POST SaveLiveStream?eventId`, `PUT UpdateLiveStream?eventId&id`, `DELETE DeleteLiveStream?eventId&id` |
| `ParticipantBookingController` (phase 5) | Participant token | `GET GetMyLiveStreams?id` (the booking id) |

35 endpoints. Layers as phase 6; messages in `EventMessageCatalog`; limits in `BudgetLimits`, `ChecklistLimits`, `ContactLimits`, `LiveStreamLimits`; tests with the code (controller, validator, service).

### 2.4 Frontend (app `event`; `event-portal` for the join links)

Modules `budgets` (`/budgets`: the four summary cards, paged table with multi-select Delete; `/add-budget`, `/edit-budget`: the form and, once saved, the Expenses table with an expense form dialog, attachment upload and download), `checklist` (`/checklist`: quick add box, pending list with up / down ordering and Save Order (drag and drop is not in the shared components), completed list, side form for add and edit, complete and important toggles), `contacts` (`/contact-directory`: tabs Contacts / Parish Users, favourite toggle; `/add-contact`, `/edit-contact`), `live-streaming` (`/live-streaming`: table with Join, add / edit form). `event-portal` `/my-events`: a Join button per live stream of a confirmed booking. Event picker as the other event modules (`?eventId=`). To the frontend standards F-1 to F-27.

## 3. Optimisations

The legacy loaded whole budget, payment and contact lists into client grids (twice for the budget cards), computed balances in the browser and sent saves as GET query strings; here every list is paged, sorted and searched in SQL with the totals in the same call, the balance and the status are computed in the procedure, the checklist and live stream lists are bounded and read in one call each, the reorder is one set-based `OPENJSON` update, and the contact search is a prefix seek per column.

## 4. Work breakdown

- [x] Design written (defaults in force; owner to confirm P7-1 to P7-13)
- [x] API contract (`API-CONTRACT.md`)
- [x] Database: scripts 098 to 101 applied twice to the scratch database; hand tests; plan checks on 100,000 rows (2026-11-14; not yet on `optionccom_parish`)
- [x] Backend: 4 controllers and the participant action (35 endpoints), services, repositories, validators; tests (Event API 1,049, Application 841); build 0 / 0 (2026-11-14)
- [ ] End to end: `e2e-phase7.ps1` direct and through the gateway
- [ ] Frontend: modules `budgets`, `checklist`, `contacts`, `live-streaming` in `event`, the join links in `event-portal`, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 5. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.

# Phase 7 - API contract for the frontend (`event`, `event-portal`): Budgets, Checklist, Contacts, Live Streaming

Written from the design (`PHASE.md` section 2, decisions P7-1 to P7-13) before the code, then kept in step with it; a change of a name after this point is logged in `LOG.md` and here. Base URL through the gateway: `http://localhost:5080/event/api/v1/` (direct: `http://localhost:5085/api/v1/`). Every staff call needs `Authorization: Bearer <token>` of a **staff** sign-in; `ParticipantBooking/GetMyLiveStreams` needs the **participant** token. Routes are `{Controller}/{Action}`; the event and row ids go in the query string; add and update take a JSON body; the attachment upload is `multipart/form-data`.

## Envelope, rights and common rules

Same as phase 6 (`../phase-6-attendees-check-in-and-badges/API-CONTRACT.md`): the envelope `{ statusCode, statusMessage, resultData, errors, traceId, timestamp }`, the HTTP status equals `statusCode`, `statusMessage` is Title Case and shown **unchanged** in the toast titled with the page name ("Budgets", "Budget Details", "Checklist", "Contact Directory", "Contact Details", "Live Streaming"); 400 = validation (`errors: [{ field, message }]`), 401 only signs out, 403 no right, 404 "No Record Found.", 500 "An Internal Server Error Occurred.".

- **Rights**: `Budget/*` needs **Budgets** (12), `Checklist/*` **Checklist** (11), `Contact/*` **Contact Directory** (15), `LiveStream/*` **Live Streaming** (39, new). Read Only may call every `GET`; `POST`, `PUT`, `DELETE` answer 403 for it.
- An event of another parish, a deleted event, a row of another event or parish: **404**.
- **Completed event**: every budget, expense, task and live stream write answers **409** "This Event Is Completed And Cannot Be Changed."; the lists return `isCompleted`.
- **Module switch off** (Event Settings): budget and expense writes when Budget is off, task writes when Checklist is off: **409** with the switch message (as phase 3); the lists return `isModuleEnabled`.
- Never send `parishId`, `createdBy`, `updatedBy`, `completedBy`, a balance, a total or a status of a budget: they are not read.
- Money: numbers with two decimals, in the event's `currencyCode` (returned by the list headers). Dates `yyyy-MM-dd`; live stream times are **local to the event** (`yyyy-MM-ddTHH:mm`, the event's `timeZoneId` in the header).
- Paged lists: `pageNumber`, `pageSize` (1 to 100), `search` (prefix, max 100), `sortBy`, `sortDescending`.

## Budgets (`Budget`, feature 12)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Budget/GetBudgets?eventId` (+ paging; `sortBy` `name` (default) / `estimated` / `allotted` / `balance`; search = name prefix) | - | 200 `{ eventName, isCompleted, isModuleEnabled, currencyCode, totalEstimated, totalAllotted, totalExpenses, totalPaid, items: BudgetRow[], totalCount, pageNumber, pageSize, totalPages }` |
| GET | `Budget/GetBudgetById?eventId&id` (`id=0` = blank form) | - | 200 `{ eventName, isCompleted, isModuleEnabled, currencyCode, budget: BudgetRow + notes \| null, categories: [{ id, name }] }` |
| POST | `Budget/SaveBudget?eventId` | `{ name, categoryId, estimatedAmount, fundAllotted, notes }` | 201 new id |
| PUT | `Budget/UpdateBudget?eventId&id` | same | 200 |
| DELETE | `Budget/DeleteBudgets?eventId` | `{ ids: [1, 2] }` (1 to 100, each once) | 200 "Deleted Successfully." (the budgets, their expenses and attachments) |
| GET | `Budget/GetExpenses?eventId&budgetId` (+ paging; `sortBy` `date` (default, newest first) / `name` / `amount`) | - | 200 paged `ExpenseRow[]` (no header; a budget that is not of the event gives an empty page, not 404) |
| GET | `Budget/GetExpenseById?eventId&id` | - | 200 `ExpenseRow` |
| POST | `Budget/SaveExpense?eventId&budgetId` | `{ name, amount, status, paymentDate }` | 201 new id |
| PUT | `Budget/UpdateExpense?eventId&id` | same | 200 |
| DELETE | `Budget/DeleteExpense?eventId&id` | - | 200 (its attachment removed) |
| POST | `Budget/UploadExpenseAttachment?eventId&id` | multipart part `file` | 200 "Saved Successfully." (replaces the previous file) |
| DELETE | `Budget/DeleteExpenseAttachment?eventId&id` | - | 200 |
| GET | `Budget/GetExpenseAttachment?eventId&id` | - | the file (`application/pdf`, `image/png`, `image/jpeg`) with its original name; 404 when none |

`BudgetRow`: `{ id, name, categoryId, categoryName, estimatedAmount, fundAllotted, expenseTotal, paidTotal, balanceAmount, expenseCount, status }` (`status` 1 In Progress, 2 Completed). `ExpenseRow`: `{ id, budgetId, name, amount, status, paymentDate, hasAttachment, attachmentName, createdAt }` (`status` 1 Pending, 2 Paid).

Rules (server): budget name 1 to 100 ("Budget Name Is Required And Must Be At Most 100 Characters."), unique in the event (409 "A Budget With This Name Already Exists For This Event."); category required (400 "Category Is Required."), of the parish (422 "The Selected Category Is Not Valid."); amounts 0 to 99,999,999.99 with at most 2 decimals ("Estimated Cost Must Be Between 0 And 99,999,999.99.", "Fund Allotted Must Be Between 0 And 99,999,999.99."); notes 0 to 500; fund allotted below the expenses: 422 "The Fund Allotted Cannot Be Less Than The Expenses Of This Budget.". Expense: "Payment For Is Required And Must Be At Most 150 Characters."; amount 0.01 to 99,999,999.99 ("Amount Must Be Between 0.01 And 99,999,999.99."); status 1 or 2 ("Payment Status Must Be Pending Or Paid."); Paid needs a payment date, Pending has none (400 "Payment Date Is Required For A Paid Expense And Cannot Be In The Future."); a date after today in the event's time zone: 422 with the same message; over the balance: 422 "This Expense Is More Than The Balance Of The Budget.". Attachment: `.pdf`, `.png`, `.jpg`, `.jpeg` by extension and first bytes, at most 2 MB, name at most 100 ("The Attachment Must Be A PDF, PNG Or JPEG File.", "The Attachment Must Be At Most 2 MB.", "The File Name Must Be At Most 100 Characters.", "An Attachment File Is Required.").

## Checklist (`Checklist`, feature 11)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Checklist/GetTasks?eventId` | - | 200 `{ eventName, isCompleted, isModuleEnabled, eventEndDate, pendingCount, completedCount, items: TaskRow[] }` (all tasks, at most 500: pending by order, then completed newest first) |
| GET | `Checklist/GetTaskById?eventId&id` (`id=0` blank form) | - | 200 `{ eventName, isCompleted, isModuleEnabled, eventEndDate, task: TaskRow \| null, categories: [{ id, name }], users: [{ id, name }] }` |
| POST | `Checklist/SaveTask?eventId` | `{ title, dueDate, categoryId, assignedUserId, isCompleted }` | 201 new id |
| PUT | `Checklist/UpdateTask?eventId&id` | same | 200 |
| DELETE | `Checklist/DeleteTask?eventId&id` | - | 200 |
| PUT | `Checklist/SetTaskCompleted?eventId&id&isCompleted=true` | - | 200 "Updated Successfully." |
| PUT | `Checklist/SetTaskImportant?eventId&id&isImportant=true` | - | 200 |
| PUT | `Checklist/SaveTaskOrder?eventId` | `{ ids: [...] }` (the pending tasks in the new order) | 200 "Saved Successfully." |

`TaskRow`: `{ id, title, dueDate, categoryId, categoryName, assignedUserId, assignedUserName, isCompleted, completedAt, isImportant, sortOrder, createdByName, createdAt }`. Rules: title 1 to 200 ("Task Name Is Required And Must Be At Most 200 Characters."), unique in the event (409 "A Task With This Name Already Exists For This Event."); due date not after the event's last day and, when set or changed, not before today (422 "The Due Date Must Be Between Today And The End Of The Event."); category of node Task Category (422 "The Selected Category Is Not Valid."); assigned user an active user of the parish (422 "The Selected User Is Not An Active User Of The Parish."); 500 tasks (409 "An Event Can Have At Most 500 Tasks."); order: 1 to 500 ids each once (400 "Send Each Pending Task Once."), all pending tasks of the event (422 "The Order Must List The Pending Tasks Of This Event.").

## Contact Directory (`Contact`, feature 15)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `Contact/GetContacts` (+ paging; `sortBy` `name` (default; favourites first) / `company` / `email`; search = prefix of first name, last name, company or e-mail) | - | 200 paged `ContactRow[]` |
| GET | `Contact/GetParishUsers` (+ paging; `sortBy` `name` (default; favourites first) / `email`; search = prefix of first name, last name or e-mail) | - | 200 paged `{ userId, name, email, roleName, isFavourite }[]` (read only; the user record has no phone) |
| GET | `Contact/GetContactById?id` (`id=0` form options) | - | 200 `{ contact: ContactRow + notes \| null, categories: [{ id, name }] }` |
| POST | `Contact/SaveContact` | `{ firstName, lastName, categoryId, company, jobTitle, email, phone, notes }` | 201 new id |
| PUT | `Contact/UpdateContact?id` | same | 200 |
| DELETE | `Contact/DeleteContact?id` | - | 200 |
| PUT | `Contact/SetContactFavourite?id&isFavourite=true` | - | 200 |
| PUT | `Contact/SetUserFavourite?userId&isFavourite=true` | - | 200 |

`ContactRow`: `{ id, firstName, lastName, categoryId, categoryName, company, jobTitle, email, phone, isFavourite }`. Rules: "First Name Is Required And Must Be At Most 50 Characters.", "Last Name Must Be At Most 50 Characters." (letters, spaces, apostrophe, hyphen, dot: "Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only."), category ("Category Is Required.", 422 not of the parish), "Company Is Required And Must Be At Most 50 Characters.", "Job Title Is Required And Must Be At Most 50 Characters.", "Email Must Be A Valid Email Address Of At Most 255 Characters." (409 "A Contact With This Email Already Exists."), "Phone Number Must Have 10 To 15 Digits.", notes 0 to 500; a user that is not an active user of the parish: 404.

## Live Streaming (`LiveStream`, feature 39)

| Verb | Route | Body | Success |
|---|---|---|---|
| GET | `LiveStream/GetLiveStreams?eventId` | - | 200 `{ eventName, isCompleted, isOnline, timeZoneId, eventStart, eventEnd, items: LiveStreamRow[] }` (at most 50, by start) |
| GET | `LiveStream/GetLiveStreamById?eventId&id` | - | 200 `LiveStreamRow` |
| POST | `LiveStream/SaveLiveStream?eventId` | `{ title, description, joinUrl, meetingId, passcode, startDate, startTime, endDate, endTime }` (`yyyy-MM-dd` and `HH:mm`, local to the event, as the event form; corrected 2026-11-14, `LOG.md`) | 201 new id |
| PUT | `LiveStream/UpdateLiveStream?eventId&id` | same | 200 |
| DELETE | `LiveStream/DeleteLiveStream?eventId&id` | - | 200 |
| GET | `ParticipantBooking/GetMyLiveStreams?id` (participant token, the booking id) | - | 200 `{ eventName, timeZoneId, items: LiveStreamRow[] }`; 404 for a booking of another participant or not Confirmed |

`LiveStreamRow`: `{ id, title, description, joinUrl, meetingId, passcode, startsAt, endsAt, createdAt }` (local times). Rules: "Title Is Required And Must Be At Most 100 Characters.", description 0 to 500, "Join Link Must Be An Https Address Of At Most 500 Characters.", meeting id and passcode 0 to 50, "Start And End Are Required And The End Must Be After The Start.", within the event (422 "The Live Stream Must Be Within The Start And End Of The Event."), offline event (409 "Live Streaming Is Only Available For Online Events."), 50 streams (409 "An Event Can Have At Most 50 Live Streams."). Join: open `joinUrl` in a new tab.

## Summary of the 35 endpoints

Budget 13, Checklist 8, Contact 8, LiveStream 5, ParticipantBooking 1.


## Run on the legacy database optionccom_ed (2026-11-16)

Script: `e2e-phase7-ed.ps1` (this folder). Run twice on 2026-11-16, same code, fresh fixtures each time: **direct** `https://localhost:5085` (tag 686214) and **through the gateway** `http://localhost:5080/event` (tag 371603). No scratch `e2e-phase7.ps1` exists; the cases are written from PHASE.md, API-CONTRACT.md, the header and procedures of script 113 and the controllers / services / validators.

**Environment.** Event API (Development) on `optionccom_ed` (192.168.1.7\MSSQL2022), script 113 applied, compatibility level 130, mail off, files under `D:\CatholicConnectData\Event` (`Events/Expenses`). Transport `curl.exe`. Nothing secret printed or written. No DDL; only SELECT / INSERT / DELETE of own fixture rows and the one allowed UPDATE (`dbo.Organizations.DMSEndDate` of the script's own organisation A). The module switches and the Completed status go through the Event API.

**Fixtures** (random tag, all removed by own ids in `finally`): organisations "E2E Org P7 <tag> A/B"; accounts <tag>.*@e2e.catholicconnect.local (organiser, second organiser, organiser of B, EMSRoleId 3, EMSRoleId 1 with IsEMSAccess 0, an account deleted mid-run, an account with IsDeleted 1, a user of B); ten events inserted as script 107 defines `dbo.Event` (A online main, B offline, C online and started - Completed later, D of B, E module switches, F 499 tasks, G 23 sortable budgets and 49 streams, H 100 budgets, T Tokyo time zone, X deleted); two participants and seven bookings (Confirmed, Pending, Cancelled, another participant's, no streams, deleted event); rows by SQL only where the API cannot make the state (499 tasks, 49 streams, 100 + 23 budgets, a past due date). Tiny fictional PNG / JPEG / PDF files up to 12 MB in memory.

**Result (173 cases, one row per id).**

| Run | Cases | Pass | Fail | N/A |
|---|---|---|---|---|
| Direct (5085) | 173 | 163 | 5 | 5 |
| Gateway (5080/event) | 173 | 163 | 5 | 5 |

The same 5 cases fail in both runs (the same three API defects below). All 35 endpoints are called at least once (staff 34 on every controller, plus `ParticipantBooking/GetMyLiveStreams`), every result code of the four procedures is reached (0, -1, -2, -3, -5, -6, -8, -9, -25, -26, -27 and Confirmed-only participant read) and every contract message is compared character for character.

### Defects found (API, not fixed here)

1. **GetExpenseById is a 500** (E7-36, E7-41, E7-145, E7-149; `Budget/GetExpenseById?eventId&id`). Expected 200 with the expense, 404 for an unknown / foreign expense. Actual: 500 "An Internal Server Error Occurred." for every id, own or foreign, found or not. The Event log (`serilogs/Event_20261116.log`, "Error while reading expense {Id} of event {EventId}") says: *SqlException: Procedure or function 'usp_Budget_Manage' expects parameter '@ActionId', which was not supplied* (error 201), thrown from `BudgetService.GetExpenseByIdAsync` / `BudgetRepository.GetExpenseByIdAsync` (ActionId `DefaultNumber.Nine`). The procedure itself works (`EXEC Event.usp_Budget_Manage @ActionId = 9 ...` returns the empty result set). The other 12 Budget actions that call the same procedure work. Possible cause to check: the running binary is not the current source (the lead rebuilt after this run), or `Params.Common.ActionId` / the parameter list of that one method. E7-145 and E7-149 fail only because their `GetExpenseById` leg is 500; every other leg passes.
2. **Validation runs before the right is checked** (E7-158). A Deny account (EMSRoleId 3 or IsEMSAccess 0) that sends an INVALID (empty) body to `Contact/SaveContact` or `Budget/SaveBudget` gets 400 with the validation messages, not 403. With a valid body the same accounts get 403 on all 102 calls (E7-154 to E7-157), and nothing is written either way; the leak is only that a refused account sees the validation rules. Contract: 403 no right. Expected 403/403 for the three accounts, actual 400/400. Same ordering holds for the other FluentValidation-covered actions (UpdateContact with a body that failed the validator also answered 400 in the first run).

No script expectation was wrong in the final version. Earlier script errors, all fixed in the script and not API defects: a padded e-mail expected 409 (the validator matches the untrimmed text, so 400 is right), a query string with a space, the Completed event needing to have started before the Event API accepts the Completed status (422 otherwise), an `Api` helper call with the sign-in split in two (404), a variable named `\` overwritten.

### Notes on behaviour checked against the contract

- Favourite users (`SetUserFavourite`) are per ORGANISATION (key OrgId, UserId; E7-111 "second organiser sees the same flag"), as script 113 and the contract text of the contacts tab ("per parish"); not per signed-in user.
- The expense list of a budget that is not of the event answers an empty 200 (contract), also for an event of another organisation.
- A participant is not blocked by an expired licence (same finding as phase 5, E5-120).
- A 12 MB upload is refused 400 "The Attachment Must Be At Most 2 MB." without a 5xx and without a file left behind.

### N/A rows (5)

| Case | Reason |
|---|---|
| Completed lock on the Contact directory | N/A by design: contacts belong to the organisation, not to an event; the procedures take no event id; nothing to test. |
| Read Only on Budgets, Checklist, Contact Directory, Live Streaming (4 rows) | N/A by design: optionccom_ed has Read/Write or Deny only (no Event.ModuleRight, AccessRight 2 does not exist). The real Deny cases (E7-154 to E7-157, 102 calls) run instead. Covering unit tests: `Controllers/{Budget,Checklist,Contact,LiveStream}/*ControllerTests.cs` (`Class_RequiresATokenAnd...Right`, `Actions_HaveTheExpectedVerbs`) and `Security/SecurityTests.cs` (FeatureAccessFilter generic tests). |

### MISSING unit tests

- No `Security/*AccessTests.cs` names the four phase 7 controllers (compare `ContentAccessTests.cs` for Speaker / Sponsor / PhotoGallery, `TicketingAccessTests.cs`): the Read Only / Deny / no-user tables are not run per action for Budget, Checklist, Contact and LiveStream.
- No unit test for "validation vs right" order (defect 2).
- No Application or API test would have caught defect 1: `BudgetServiceTests` mocks the repository; a repository test against the parameter list of `GetExpenseByIdAsync` is missing.

### Cleanup verification

After both runs, with sqlcmd: organisations "E2E Org P7 %" 0, fixture accounts of both tags 0, events "E2EP7%" 0, support data of both tags 0, participants 0, orphan rows 0, and `Event.Budget / Expense / ChecklistTask / Contact / ContactUserFavourite / LiveStream` row counts 0/0/0/0/0/0 in the whole table. `D:\CatholicConnectData\Event`: 0 files (before and after). The script's own checks E7-170 to E7-173 pass in both runs.

### Case list (direct run; the gateway run has the same ids and results)

| Id | Result | Case |
|---|---|---|
| E7-01 | Pass | Setup: staff sign-ins (organisers of A and B, the account to be deleted later, a second organiser of A), ten events (A online main, B offline, C Completed, D of organisation B, E module switches, F 500 tasks, G sort and 50 stre... |
| E7-02 | Pass | GetBudgetById id=0 is the blank form: 200, no budget, the categories of the organisation (node 2: the fixture category and the four defaults seeded once, script 113), isCompleted false, isModuleEnabled true, a currency code and... |
| E7-03 | Pass | The categories are seeded once: a second blank-form read adds no category row |
| E7-04 | Pass | SaveBudget: 201 Saved Successfully. with the new id; the row holds the name, category, amounts, notes and CreatedBy = the signed-in user (from the token) |
| E7-05 | Pass | GetBudgetById returns the budget row with the computed fields: category name, expenseTotal 0, paidTotal 0, balance = fund allotted, expenseCount 0, status 1 In Progress, notes |
| E7-06 | Pass | GetBudgetById of an unknown budget is 404 No Record Found. |
| E7-07 | Pass | Duplicate budget name in the event (exact, other letter case, padded with spaces) is 409 A Budget With This Name Already Exists For This Event. and writes nothing; the same name in another event is allowed (201) |
| E7-08 | Pass | Budget name boundary: 100 characters is 201 (zero estimate and fund are allowed); 101 characters and a blank name are 400 Budget Name Is Required And Must Be At Most 100 Characters. |
| E7-09 | Pass | Budget category rules: 0 is 400 Category Is Required.; a category of ANOTHER organisation, a task category (node 7) and an unknown id are 422 The Selected Category Is Not Valid. (-2); nothing is written |
| E7-10 | Pass | Money boundaries (the 99,999,999.99 limit of the contract and of CK_Budget_*): 99999999.99 for both is 201 and is stored exactly; 100000000.00, three decimals and a negative estimate are 400 Estimated Cost Must Be Between 0 And... |
| E7-11 | Pass | Budget notes boundary: 500 characters 201, 501 characters 400 Notes Must Be At Most 500 Characters. |
| E7-12 | Pass | The client cannot set the parish, the audit user, the event, a status or a total: a body with parishId, createdBy, status, balanceAmount, expenseTotal and eventId is accepted (201) and the row belongs to the query event with Cr... |
| E7-13 | Pass | An empty JSON body is 400 (name and category required) and writes nothing |
| E7-14 | Pass | SaveExpense: a Paid expense dated today, a Pending expense (no date) and a Paid expense dated yesterday are 201 Saved Successfully.; stored with status, date (NULL for Pending), CreatedBy and EventId |
| E7-15 | Pass | Totals of one budget: expenseTotal 3500.50, paidTotal 1500.00, balance 6000 - 3500.50 = 2499.50, expenseCount 3, status 1 In Progress (paid 1500 is below the estimate 5000) |
| E7-16 | Pass | Spending the whole fund: an expense equal to the balance is 201 (the boundary), then 0.01 more is 422 This Expense Is More Than The Balance Of The Budget. (-26); the budget shows balance 0.00 and status 2 Completed (paid >= est... |
| E7-17 | Pass | Expense payment date rules: Paid dated tomorrow (event time zone UTC) is 422 (-5) with the date message; Paid with no date, Pending with a date and an invalid date are 400 with the same message; nothing is written |
| E7-18 | Pass | Expense status 0 and 3 are 400 Payment Status Must Be Pending Or Paid. |
| E7-19 | Pass | Expense amount boundaries: 0, negative, three decimals and 100000000 are 400 Amount Must Be Between 0.01 And 99,999,999.99. |
| E7-20 | Pass | Expense amount at the limits: 99999999.99 (a budget with that fund) and 0.01 are 201 and stored exactly |
| E7-21 | Pass | Expense name boundary: 150 characters 201, 151 characters and blank 400 Payment For Is Required And Must Be At Most 150 Characters. |
| E7-22 | Pass | An expense on an unknown budget and on a budget of ANOTHER event (budget id of event B with eventId A) is 404 No Record Found. |
| E7-23 | Pass | UpdateExpense: Pending -> Paid with a date (200 Updated Successfully., name and date stored) and Paid -> Pending clears the date (NULL) |
| E7-24 | Pass | UpdateExpense balance rule excludes the expense itself: 6000 - 1000 - 500 = 4500 may be spent by this expense and others, so raising it to 2500.00 (total 4000.00) is 200; the exact remaining 5000.00 is 200 (not tested above the... |
| E7-25 | Pass | UpdateExpense at the fund limit: the expense may take the whole remaining fund (6000 - 1000 - 500 = 4500.00: 200) and 4500.01 is 422 This Expense Is More Than The Balance Of The Budget. (-26); the stored amount stays 4500.00 |
| E7-26 | Pass | UpdateExpense: a future payment date is 422; an unknown expense is 404; an expense of another event (id of event A, eventId of event B) is 404 |
| E7-27 | Pass | UpdateBudget: 200 Updated Successfully.; name, estimate, notes and UpdatedBy (token user) stored |
| E7-28 | Pass | UpdateBudget name rules: the budget keeps its own name (changing only the letter case) 200; the name of ANOTHER budget of the event is 409 A Budget With This Name Already Exists For This Event. |
| E7-29 | Pass | UpdateBudget fund below the expenses: allotted = expenses - 0.01 is 422 The Fund Allotted Cannot Be Less Than The Expenses Of This Budget. (-25); allotted = the expenses ($total) is 200 (boundary) |
| E7-30 | Pass | UpdateBudget: a category of another organisation is 422 The Selected Category Is Not Valid.; an unknown budget and a budget of another event are 404 |
| E7-31 | Pass | GetExpenses default order is payment date newest first, Pending (no date) last: Deposit (today), Insurance (yesterday), Balance Due (Pending); totalCount 3 and every row has id, budgetId, status, hasAttachment, createdAt |
| E7-32 | Pass | GetExpenses sorts: date ascending (oldest first: Insurance, Deposit; Pending is NULL and sorts first ascending), name ascending (Balance Due, Deposit, Insurance), amount descending (2000.50, 1000, 500) |
| E7-33 | Pass | GetExpenses paging: pageSize 2 page 2 holds the third row (totalCount 3, totalPages 2); page 3 is empty (200) |
| E7-34 | Pass | GetExpenses of a budget that is not of the event (budget of event B read with eventId A) and of an unknown budget is an empty page, not 404 (contract); budgetId 0 is 400 Budget Is Required. |
| E7-35 | Pass | Paging limits on the expense list: page 0, size 0, size 101, a 101-character search and a sort name with punctuation are 400; page size 100 and a 100-character search are accepted (200) |
| E7-36 | Pass | GetExpenseById: 200 with name, amount, status, payment date, hasAttachment false; unknown 404; an expense of another event 404 |
| E7-37 | Pass | GetBudgets header: eventName, isCompleted false, isModuleEnabled true, currencyCode and the four totals of the event (estimated, allotted, expenses, paid) equal the SUMs read from the tables; items = all budgets of the event (p... |
| E7-38 | Pass | Concurrency: two expenses of 60 saved at the same moment on a budget of 100 - exactly one is 201 and the other 422; the budget never holds more than 100 (event row and budget row locked, script 113) |
| E7-39 | Pass | Concurrency: two budgets with the same name saved at the same moment - one 201 and one 409, one row |
| E7-40 | Pass | UploadExpenseAttachment (PNG): 200 Saved Successfully.; the row holds a server-chosen name (32 hex digits + .png, no folder, no drive) and the original name receipt.png; exactly one file appears in Events/Expenses; GetExpenseBy... |
| E7-41 | Pass | After the upload GetExpenseById and the expense list show hasAttachment true and attachmentName receipt.png (the server file name is never returned) |
| E7-42 | Pass | GetExpenseAttachment (authenticated): 200, content type image/png, the file name receipt.png in Content-Disposition, the bytes equal the uploaded file |
| E7-43 | Pass | The attachment is reachable only through the authenticated action: no token 401; the organiser of ANOTHER organisation 404 (the file name is not enough); a Deny account 403; and the stored file is NOT served as a static file (G... |
| E7-44 | Pass | Replace by a PDF: 200; the previous file is removed from the folder and the new one exists (still exactly one file for this expense); download returns application/pdf with the name invoice.pdf and the same bytes |
| E7-45 | Pass | Allowed types: a JPEG named .jpg (200, served as image/jpeg), a JPEG named .jpeg (200), a PNG named .PNG in capitals (200; the stored name is lower-case .png and it is served as image/png); each upload by extension AND first bytes |
| E7-46 | Pass | Wrong type or wrong signature is refused 400 The Attachment Must Be A PDF, PNG Or JPEG File.: text named .png, PDF bytes named .png, PNG bytes named .pdf / .exe / .gif, no extension, a double extension a.png.exe, JPEG bytes nam... |
| E7-47 | Pass | An empty file (0 bytes) and a request with no part named file are 400 An Attachment File Is Required. |
| E7-48 | Pass | Size boundary: a file of exactly 2 MB (2,097,152 bytes) is 200 (replacing the previous one); 2 MB + 1 byte is 400 The Attachment Must Be At Most 2 MB. and the stored attachment stays exactamente2mb.png |
| E7-49 | Pass | A 12 MB body (built in memory, sent through a temporary file) is refused without a 5xx and changes nothing: 400 The Attachment Must Be At Most 2 MB. (or 413); the stored attachment stays |
| E7-50 | Pass | File name length boundary: 100 characters (96 + .png) is 200; 101 characters is 400 The File Name Must Be At Most 100 Characters. |
| E7-51 | Pass | A traversal name (../../evil.png) cannot place the file anywhere: 200 with the stored display name evil.png, the file name is a server-chosen 32-hex name inside Events/Expenses, and no evil.png exists outside it |
| E7-52 | Pass | Upload for an unknown expense and for an expense of another event is 404 No Record Found. and leaves no new file behind (the new file is removed when the row is not changed) |
| E7-53 | Pass | DeleteExpenseAttachment: 200 (the contract answer, "Deleted Successfully."), the row loses file and name, the file is removed from the folder, the download is 404 No Record Found.; removing again is 200 (idempotent); an unknown... |
| E7-54 | Pass | DeleteExpense of an expense with an attachment: 200 Deleted Successfully.; the row is gone and its file is removed from the folder; deleting again is 404 |
| E7-55 | Pass | DeleteExpense of an expense of another event (id of A, eventId B) is 404 and the row stays |
| E7-56 | Pass | GetBudgets sorts on 23 budgets (name, estimated, allotted, balance, each ascending and descending, and an unknown sort column falls back to the name): the order of every sort equals the order computed from the data |
| E7-57 | Pass | GetBudgets paging on 23 rows with pageSize 10: page 1 = first 10 by name, totalCount 23, totalPages 3; page 3 = the last 3; page 4 is empty (200); the page rows carry the computed totals (expenseTotal, balance, expenseCount 1) |
| E7-58 | Pass | GetBudgets search is a PREFIX of the name and not case sensitive: "Sort 0" 9 rows, "sort 1" (lower case) 10 rows, "ort" (not a prefix) 0 rows, "Sort 01" 1 row; totalCount follows the search |
| E7-59 | Pass | GetBudgets query validation: page 0, size 0, size 101 and a 101-character search are 400; eventId 0 is 400 (event required); an unknown event is 404 No Record Found. |
| E7-60 | Pass | Bulk delete validation: no ids, 101 ids, the same id twice and an id of 0 are 400 Select Between 1 And 100 Budgets, Each Once.; nothing is deleted |
| E7-61 | Pass | Bulk delete with ids of the event mixed with ids of OTHER events (budget of A and of B): only the two budgets of the event are deleted (200 Deleted Successfully.); the foreign budgets stay |
| E7-62 | Pass | Bulk delete when none of the ids is a budget of the event is 404 No Record Found. and deletes nothing |
| E7-63 | Pass | Bulk delete boundary: the remaining 98 ids in one call (and, with the two above, 100 ids is the maximum) is 200 and removes them all |
| E7-64 | Pass | Bulk delete of exactly 100 ids (the maximum) in one call is 200 and removes all 100 |
| E7-65 | Pass | Deleting a budget that has expenses with attachments (the contract rule: the budget, its expenses and their files are all deleted): 200 Deleted Successfully.; no budget row, no expense row, and BOTH attachment files are removed... |
| E7-66 | Pass | Checklist blank form (id 0): 200, task null, the task categories (node 7: the fixture and the four defaults seeded once), the users of THIS organisation only (non-deleted accounts; not the deleted account, not the accounts of o... |
| E7-67 | Pass | SaveTask: title only, a full task (due on the last day of the event, category, assignee) and a task due today with an assignee whose IsEMSAccess is 0 (script 113 does not test IsEMSAccess) are 201 Saved Successfully.; a new tas... |
| E7-68 | Pass | GetTasks: 200 with eventName, isCompleted false, isModuleEnabled true, eventEndDate, pendingCount 3, completedCount 0 and the rows with category name, assigned user name, created-by name (the organiser) and createdAt |
| E7-69 | Pass | GetTaskById returns the task (title, due date, category, assignee, flags); an unknown task is 404 No Record Found. |
| E7-70 | Pass | Duplicate task title in the event (exact, other letter case, padded) is 409 A Task With This Name Already Exists For This Event. (-1); the same title in another event is allowed |
| E7-71 | Pass | Task title boundary: 200 characters 201; 201 characters and blank 400 Task Name Is Required And Must Be At Most 200 Characters. |
| E7-72 | Pass | Due date rules: today and the event's last local day are 201 (boundaries); yesterday and the day after the end are 422 The Due Date Must Be Between Today And The End Of The Event. (-5); a malformed date is 400 Due Date Must Be ... |
| E7-73 | Pass | Task category rules: a task category of ANOTHER organisation and a category of node 2 are 422 The Selected Category Is Not Valid. (-2); 0 is 400; a valid one is 201; no category (null) is 201 (shown above) |
| E7-74 | Pass | Assignee must be an active user of the SAME organisation: a user of ANOTHER organisation, a deleted account (IsDeleted 1) and an unknown id are 422 The Selected User Is Not An Active User Of The Parish. (-3); id 0 is 400; nothi... |
| E7-75 | Pass | The client cannot set createdBy, completedBy, sortOrder or parishId on a task: the extra fields are ignored (201), CreatedBy is the token user and the sort order is the next free number |
| E7-76 | Pass | A task saved with isCompleted true is stored completed with CompletedBy = the token user and a CompletedAt stamp |
| E7-77 | Pass | UpdateTask: 200 Updated Successfully.; title, due date, category, assignee and UpdatedBy stored |
| E7-78 | Pass | UpdateTask: the title of ANOTHER task is 409; changing only the letter case of its own title is 200; an unknown task and a task of another event are 404 |
| E7-79 | Pass | An unchanged past due date of an existing task stays allowed (200), changing it to another past date is 422 The Due Date Must Be Between Today And The End Of The Event., changing it to a valid date is 200 |
| E7-80 | Pass | SetTaskCompleted true: 200 Updated Successfully.; stored completed with CompletedBy and CompletedAt; the list shows the pending tasks first (by order), then the completed ones; counts update |
| E7-81 | Pass | SetTaskCompleted false (reopen): 200; CompletedAt and CompletedBy are cleared and the reopened task goes LAST in the order (max order + 1) |
| E7-82 | Pass | SetTaskCompleted on an unknown task or a task of another event is 404; SetTaskImportant true / false is 200 and stored (1 then 0); an unknown task is 404 |
| E7-83 | Pass | UpdateTask with isCompleted true completes the task (CompletedBy = the token user) and with false reopens it |
| E7-84 | Pass | SaveTaskOrder with all pending tasks reversed: 200 Saved Successfully.; the stored order and the order of the list are the new order |
| E7-85 | Pass | SaveTaskOrder must list exactly the pending tasks: one missing, a completed task included and a task of another event in place of one are 422 The Order Must List The Pending Tasks Of This Event. (-2); the order is unchanged |
| E7-86 | Pass | SaveTaskOrder validation: a repeated id, no ids, an id of 0 and 501 ids are 400 Send Each Pending Task Once. |
| E7-87 | Pass | DeleteTask: 200 Deleted Successfully. and the row is gone; again 404; a task of another event 404 (row stays) |
| E7-88 | Pass | GetTasks counts equal the tables (pending and completed) and the list holds every task of the event |
| E7-89 | Pass | Task limit: with 499 tasks the 500th is 201; the 501st is 409 An Event Can Have At Most 500 Tasks. (-8) and nothing is written (500 rows) |
| E7-90 | Pass | GetTasks of an event with 500 tasks returns all 500 (the bound of the list) with pendingCount 500 |
| E7-91 | Pass | SaveTaskOrder with 500 ids (the maximum), reversed: 200 and the last task is now first |
| E7-92 | Pass | At the limit an update is 200 (it adds no task); after one delete a new task is 201 again; then the limit applies again (409) |
| E7-93 | Pass | Contact form options (id 0): 200, contact null, the categories of the organisation (node 2) |
| E7-94 | Pass | SaveContact: 201 Saved Successfully. (four contacts, one without a last name); GetContactById returns every field with the category name and notes |
| E7-95 | Pass | The e-mail is unique PER ORGANISATION: the same address (exact and upper case) is 409 A Contact With This Email Already Exists. (-1) in the organisation, a padded address is 400 (the validator matches the untrimmed text); organ... |
| E7-96 | Pass | Contact names: letters, spaces, apostrophe, hyphen and dot are accepted (201); 50 characters for both names is 201; digits in the first name and markup in the last name are 400 Names Can Contain Letters, Spaces, Apostrophes, Hy... |
| E7-97 | Pass | Company and job title: 50 characters each 201; 51 and blank are 400 Company Is Required And Must Be At Most 50 Characters. / Job Title Is Required And Must Be At Most 50 Characters. |
| E7-98 | Pass | E-mail boundaries: 255 characters is 201 (length of the stored value $($long255.Length)); 256 characters, a missing @, no domain dot, a blank and spaces inside are 400 Email Must Be A Valid Email Address Of At Most 255 Characters. |
| E7-99 | Pass | Phone number: 10 digits, 15 digits with a plus and a formatted number are 201; 9 digits, 16 digits, letters, a 21-character value and a blank are 400 Phone Number Must Have 10 To 15 Digits. |
| E7-100 | Pass | Notes 500 characters 201 and 501 characters 400 Notes Must Be At Most 500 Characters.; category 0 is 400 Category Is Required.; a category of ANOTHER organisation and a task category (node 7) are 422 The Selected Category Is No... |
| E7-101 | Pass | UpdateContact: 200 Updated Successfully. with the fields stored; the e-mail of ANOTHER contact is 409; its own e-mail in another letter case is 200; an unknown contact is 404; a category of another organisation is 422 |
| E7-102 | Pass | SetContactFavourite true: 200 (and again: idempotent 200); the favourite contact is listed FIRST in the default list and isFavourite is stored (1) |
| E7-103 | Pass | An update keeps the favourite flag (script 113: the favourite flag is kept) |
| E7-104 | Pass | SetContactFavourite false is 200 and clears the flag (0); an unknown contact is 404 |
| E7-105 | Pass | GetContacts: 200 paged result; every contact of the organisation with the search prefix (e-mail starts with the run tag: all fixture contacts) is listed (count equals the table), the favourite (Dora) first |
| E7-106 | Pass | GetContacts sorts (after the favourites): name, company and e-mail ascending, e-mail descending are in order |
| E7-107 | Pass | GetContacts search is a prefix of the first name (Bert), last name (yank, lower case), company (cedar) or e-mail (tag.emil) and not a substring (ertram: 0) |
| E7-108 | Pass | GetContacts e-mail prefix finds one contact; paging with pageSize 3: page 1 and page 2 hold different rows, totalCount equals the table, totalPages = ceiling, a page beyond the end is an empty 200 |
| E7-109 | Pass | Paging limits on both directory lists (contacts / users tab): page 0, size 0, size 101 and a 101-character search are 400 |
| E7-110 | Pass | GetParishUsers (users tab): the active (non-deleted) accounts of THIS organisation only with name, e-mail and the role NAME of dbo.Roles by EMSRoleId (organiser, the EMSRoleId 3 and EMSRoleId 1 accounts); not the deleted accoun... |
| E7-111 | Pass | SetUserFavourite true: 200 (idempotent); the user is flagged isFavourite and listed first; ONE row (OrgId, UserId) is stored - the flag belongs to the organisation, so a second organiser of the same organisation sees the same flag |
| E7-112 | Pass | Users tab search is a prefix of the first name (E2E: all), e-mail (tag.denyone: 1) or last name (deny: 0, Deny is inside "DenyRoleThree" only as the START of that last name: so the two Deny accounts match = 2); sort by e-mail o... |
| E7-113 | Pass | SetUserFavourite for a user of ANOTHER organisation, a deleted account and an unknown id is 404 No Record Found. (the contract: not an active user of the parish); organiser B cannot favourite organisation A's user; no row is wr... |
| E7-114 | Pass | SetUserFavourite false removes the favourite (200, 0 rows) |
| E7-115 | Pass | DeleteContact: 200 Deleted Successfully. (row gone); again 404; a contact of ANOTHER organisation is 404 and stays |
| E7-116 | Pass | Contacts of another organisation are invisible: GetContactById of an unknown id and of B's contact (read by A) is 404; B's list holds only B's own contact (1), none of A's |
| E7-117 | Pass | GetLiveStreams of the online event: 200 with eventName, isCompleted false, isOnline true, timeZoneId UTC, eventStart / eventEnd local, no items |
| E7-118 | Pass | SaveLiveStream (link only): 201 Saved Successfully.; stored UTC (the event is UTC) and CreatedBy = the token user; GetLiveStreamById returns title, description, join link, meeting id, passcode and the LOCAL start/end |
| E7-119 | Pass | GetLiveStreams lists the streams by start time: Morning prayer (10:00) before Opening Mass (11:00) |
| E7-120 | Pass | Join link must be https: javascript:, http, ftp, data:, a bare "https://", one slash, no scheme, a space inside, blank and a 501-character link are all 400 Join Link Must Be An Https Address Of At Most 500 Characters.; nothing ... |
| E7-121 | Pass | Join link boundaries: exactly 500 characters 201; an upper-case HTTPS scheme 201; a link padded with spaces 201 and stored trimmed |
| E7-122 | Pass | Time rules: end equal to start, end before start, an invalid date, 24:00, a missing end and a wrongly formatted date are 400 Start And End Are Required And The End Must Be After The Start. |
| E7-123 | Pass | Within the event (boundaries of 10:00 on the first day and 18:00 on the last day): a stream starting exactly at the event start and one ending exactly at the event end are 201; one minute before the start, one minute after the ... |
| E7-124 | Pass | Field limits: title 100, description 500, meeting id 50 and passcode 50 characters are 201; title 101 / blank are 400 Title Is Required And Must Be At Most 100 Characters.; description 501 is 400 Description Must Be At Most 500... |
| E7-125 | Pass | UpdateLiveStream: 200 Updated Successfully.; row stored (optional fields cleared to NULL); moving it outside the event is 422; an unknown stream and a stream of another event are 404 |
| E7-126 | Pass | GetLiveStreamById of an unknown stream and of a stream of another event is 404 No Record Found. |
| E7-127 | Pass | DeleteLiveStream: 200 Deleted Successfully. (row gone); again 404; a stream of another event 404 (row stays) |
| E7-128 | Pass | Live streaming is only for ONLINE events (-27): a save and an update on the offline event B are 409 Live Streaming Is Only Available For Online Events.; the list still reads (isOnline false); an old stream can still be deleted ... |
| E7-129 | Pass | Local time of the event's time zone (Tokyo, UTC+9): the header shows the local event start 19:00; a stream starting at local 19:00 is accepted and stored as 10:00 UTC and read back as 19:00; 18:59 local is 422 (before the event... |
| E7-130 | Pass | Stream limit: with 49 streams the 50th is 201; the 51st is 409 An Event Can Have At Most 50 Live Streams. (-8) and nothing is written (50 rows) |
| E7-131 | Pass | GetLiveStreams of an event with 50 streams returns all 50, ordered by start time |
| E7-132 | Pass | At the limit an update is 200; after a delete a new stream is 201 again |
| E7-133 | Pass | GetMyLiveStreams for the participant's CONFIRMED booking: 200 with the event name, the time zone and the streams of the event by start time (local times, join link, meeting id and passcode), equal to the table |
| E7-134 | Pass | Only the participant's own Confirmed booking opens the streams: a PENDING booking, a CANCELLED booking, a booking of ANOTHER participant, an unknown booking, a booking of a DELETED event and id 0 are all 404 No Record Found. (n... |
| E7-135 | Pass | The other participant reads the streams of their own Confirmed booking (200, same event); a Confirmed booking of an event without streams is 200 with an empty list |
| E7-136 | Pass | Authentication of the participant endpoint: no token 401; a STAFF token 401 (participant scheme only); a token signed with another key 401; a token with the staff audience 401; an expired token 401; a correctly forged token of ... |
| E7-137 | Pass | A PARTICIPANT token on the staff endpoints (one read per controller) is refused 401 |
| E7-138 | Pass | Module switch (EventSetting): with Budget OFF every budget and expense write (save / update / bulk delete budget, save / update / delete expense, upload and delete attachment) is 409 The Budget Module Is Switched Off For This E... |
| E7-139 | Pass | With Budget OFF the reads still answer 200 with isModuleEnabled false (list, form, expenses); the Checklist and Live Streaming of the same event are NOT affected (201 / 201) |
| E7-140 | Pass | With Checklist OFF every task write (save, update, delete, complete, important, order) is 409 The Checklist Module Is Switched Off For This Event.; the list reads (200, isModuleEnabled false); the Budget module of the event (sw... |
| E7-141 | Pass | Switching both modules back on makes the writes work again (201) |
| E7-142 | Pass | A DELETED event and an unknown event: every read and write (budgets, checklist, live streams) is 404 No Record Found. (the event is not found: the procedures answer 0 before any other rule) and nothing is written |
| E7-143 | Pass | eventId 0 never reaches the data: reads of the checklist, the live streams and the budget form answer 400 or 404, never 200 and never 5xx |
| E7-144 | Pass | Completed event lock (status Completed through the Event API): all 17 write actions of budgets, expenses, attachments, tasks (including complete, important and order) and live streams are 409 This Event Is Completed And Cannot ... |
| E7-145 | Pass | On the Completed event every READ still works and says so: budget list / form / expenses / expense / attachment download 200 (isCompleted true on the headers), task list and form 200 (isCompleted true), live stream list (isComp... |
| E7-146 | Pass | The Completed lock is per event: the event D of organisation B is unaffected (201); organisation B writing into the Completed event C of organisation A gets 404 (event not found), not 409 (the Completed state of A's event is no... |
| E7-147 | N/A | Completed lock on the Contact directory (contacts are per organisation, not per event) |
| E7-148 | Pass | A reopened event (status Planned again) takes budget and task writes again (201) |
| E7-149 | Pass | Organisation B against A's data: all 30 event-scoped reads and writes of the four controllers on A's event / budget / expense / task / stream / contact / user are 404 No Record Found. (the event is not found for B); the attachm... |
| E7-150 | Pass | The expense list of A's budget read by B is an empty page (200) or 404 and holds none of A's rows (the contract allows an empty page for a budget that is not of the event) |
| E7-151 | Pass | A token of B's account that CLAIMS organisation A in the ParishId slot reads nothing of A (the tenant comes from the account, not from the claim): A's budgets not 200; the contact list shows B's contacts only (no contact of A) |
| E7-152 | Pass | B's users tab holds only B's accounts (the two B accounts; none of A's) |
| E7-153 | Pass | Control: a forged token with the real shape and key of the ACTIVE organiser is accepted on the budget list when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account) |
| E7-154 | Pass | Deny on Budget (real): all 13 actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature Budgets (12) is checked on every verb, reads an... |
| E7-155 | Pass | Deny on Checklist (real): all 8 actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature Checklist (11) is checked on every verb, read... |
| E7-156 | Pass | Deny on Contact (real): all 8 actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature Contact Directory (15) is checked on every verb... |
| E7-157 | Pass | Deny on LiveStream (real): all 5 actions are refused 403 for the three fixture accounts (EMSRoleId 3 with claim 2, EMSRoleId 3 with claim 3, IsEMSAccess 0 with claim 2) - the feature Live Streaming (39) is checked on every verb... |
| E7-158 | Pass | Deny with an INVALID (empty) body: the right is checked before the body is validated, so a Deny account gets 403 and not 400 (contact save / budget save) |
| E7-159 | Pass | The refused (Deny) calls changed nothing: the count and checksum of every row of Event.Budget, Expense, ChecklistTask, LiveStream, Contact and ContactUserFavourite of the run are identical before and after the 102 refused calls |
| E7-160 | N/A | Read Only on Budgets (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original case, controller Budget) |
| E7-161 | N/A | Read Only on Checklist (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original case, controller Checklist) |
| E7-162 | N/A | Read Only on Contact Directory (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original case, controller Contact) |
| E7-163 | N/A | Read Only on Live Streaming (AccessRight 2): every GET answers 200 and POST, PUT, DELETE answer 403 (original case, controller LiveStream) |
| E7-164 | Pass | Tokens on all four controllers (a read and a write each): no token, a token signed with ANOTHER key, an expired token, an unsigned (alg none) token and garbage are all 401 and change nothing |
| E7-165 | Pass | The attachment upload without a token and the download with a token of another key are 401, and no file is written |
| E7-166 | Pass | Expired licence of the organisation (DMSEndDate of organisation A set to yesterday by SQL): the STAFF side is refused 403 on all four controllers (reads and writes, and the attachment download) with a token issued before; a new... |
| E7-167 | Pass | A staff account deleted afterwards (fixture row DELETEd): its still-valid token is refused 403 on all four controllers (reads and writes), nothing is written, no call is a 5xx, and a new sign-in fails; the same token worked bef... |
| E7-168 | Pass | The deleted account (DELETEd) disappears from the users tab and from the assignee list of the checklist form |
| E7-169 | Pass | Files so far: the expense attachments still referenced by rows of this run are the ones of the Completed event C (1) and of the first expense x1 (PDF) / x3-related rows deleted above; the folder holds exactly those files and no... |
| E7-170 | Pass | Cleanup through the API: the budgets of events A, C (reopened) and E are deleted with DeleteBudgets (with their expenses): every call 200 |
| E7-171 | Pass | After the API deletions no attachment file of this run remains in Events/Expenses (0 files of this run; the folder holds as many files as before the run) |
| E7-172 | Pass | Cleanup of files: no attachment file of this run remains under Doc_BasePath (the number of files in the folder is what it was before the run) |
| E7-173 | Pass | Cleanup: the test organisations, accounts, participants, bookings, events (settings, details), budgets, expenses, tasks, live streams, contacts, contact favourites and support data are removed and no row of this run (or orphan ... |
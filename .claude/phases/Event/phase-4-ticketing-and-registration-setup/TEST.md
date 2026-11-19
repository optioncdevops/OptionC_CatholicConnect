# Phase 4 - Event Ticketing and Registration Setup - TEST

## 1. Scope and environment

Scope: the database and backend of the 24 items of `Doc/Migration/Event/MAPPING.md` with phase 4 (tickets with their codes, discounts and the price preview, registration settings, the registration form, share links and invitations with mail off, the Completed lock and the Registration Form / Discounts switches, the rights of the pages). The frontend is not built in this step and is tested by its own `npm run check` and the owner's click-through (section 7).

Environment (2026-11-14): Windows 10, .NET 10, SQL Server 2025 Express LocalDB `(localdb)\MSSQLLocalDB`, scratch database `CcEventScratch` (compatibility level 170; scripts 001 to 091). API run with `dotnet run --no-build --launch-profile http` on 5085 (`ASPNETCORE_ENVIRONMENT=Development`, so `EventPortal:PublicBaseUrl` = `http://localhost:5185/` and `SMTPMailConfig:SendMailFlag` = 0; `ConnectionStrings__ConnString` and `ApplicationFilePath__Doc_BasePath` as process environment variables only, the folder a throw-away one under the session scratchpad, deleted afterwards); gateway on 5080 (`--no-launch-profile`, `ASPNETCORE_ENVIRONMENT=Staging`, `ASPNETCORE_URLS=http://localhost:5080`, base URL `http://localhost:5080/event`). Both stopped afterwards (no listener on 5085 or 5080). The script reaches the database with `E2E_SQL_SERVER` / `E2E_SQL_DATABASE` (Windows authentication).

## 2. Automated tests

`dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors. `dotnet test CatholicConnect.slnx --no-build`: every project passes.

| Project | Before | After |
|---|---|---|
| `CatholicConnect.Event.API.Tests` | 567 | 805 |
| `CatholicConnect.Event.Application.Tests` | 319 | 443 |
| `CatholicConnect.Unified.Tests` | 647 | 651 (`EventPortalSettingTests`) |
| every other project (Core 231, Gateway 85, Diocese 133 + 147, Parish 598 + 327, ParishAcutis 826 + 439, skeletons 1 + 1 + 2 + 2) | unchanged | all pass |

Phase 4 API tests: `Controllers/{Ticket,Discount,Registration,Invitation}/*ControllerTests.cs` (the class attributes `[Authorize]` and the feature, the verb of every action, one service call with the bound arguments, the status mapping, no parish, audit field, event or code in a DTO), `Validators/{Ticket,Discount,Registration,Invitation}/*ValidatorTests.cs` (every rule: a valid value and each failure with its message), `Security/TicketingAccessTests.cs` (the real `FeatureAccessFilter` and `AuthenticationService` against every action of the four controllers: no user 401, no right 403, Deny 403, Read Only reads and cannot write, Read/Write runs; every controller `[Authorize]`, no `[AllowAnonymous]`; the features 6, 7, 5, 3). Application tests: `Services/{Ticket,Discount,Registration,Invitation}/*ServiceTests.cs` with the fakes of `Services/TicketingFakes.cs` (every `TicketingSaveStatus` of every method to its exact status code and message, the header pages and their 404, the preview result and its refusals, the share links built and escaped from the setting, the empty setting, the invitation stored before the mails, all / some / none sent, the HTML-encoded body, no user 401, exception 500). The Swagger-docs test passes with the four new controllers. Greps of backend-api-standards 0.17.5 and `inheritdoc`: nothing found. `dotnet format --verify-no-changes --severity info --include <the changed files except GlobalUsings>`: exit 0 (the IMPORTS finding on every `GlobalUsings.cs` of the repository is reported in `LOG.md`).

## 3. End-to-end cases (`e2e-phase4.ps1`)

Direct (5085): 69 cases, 69 Pass, 0 Fail. Through the gateway (5080 `/event`): 69 cases, 69 Pass, 0 Fail. Regression, direct: `e2e-phase3.ps1` 80 of 80, `e2e-phase2.ps1` 154 of 154, `e2e-phase1.ps1` 86 of 86, `e2e-phase0.ps1` 36 of 36. The test parishes, accounts, events and every phase 4 row are removed by the script (E4-199).

| Id | Case | Expected | Direct | Gateway |
|---|---|---|---|---|
| E4-00 | Setup: three sign-ins and four events through the API | three tokens, four event ids | Pass | Pass |
| E4-01 | All 21 endpoints without a token | all 401 | Pass | Pass |
| E4-10 | Ticket types: the default set seeded on the first call | Early Bird, General Admission, Student, VIP | Pass | Pass |
| E4-11 | Tickets of a new event: empty page with the header | name, not completed, module on, 25 participants, event end and time zone, total 0 | Pass | Pass |
| E4-12 | Add a paid ticket: server code, CreatedBy, sales end stored UTC | 201 Saved Successfully.; 25.00, `TK` + 10, admin, end | Pass | Pass |
| E4-13 | Add a free ticket: a sent price is not stored | 201; 0.00 | Pass | Pass |
| E4-14 | A second ticket of the same type (-1) | 409 This Event Already Has A Ticket Of This Ticket Type. | Pass | Pass |
| E4-15 | Limited quantities above the 25 participants (-10) | 422 The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event. | Pass | Pass |
| E4-16 | An unlimited ticket is not counted | 201 | Pass | Pass |
| E4-17 | A ticket type of another parish (-2) | 422 The Selected Ticket Type Is Not Valid. | Pass | Pass |
| E4-18 | Sales ending after the event or in the past (-5) | 422 and 422 | Pass | Pass |
| E4-19 | Invalid ticket forms (no type, paid without price, quantity 100000, end before start, min above max, max above quantity, bad date, per order 101) | all 400 | Pass | Pass |
| E4-20 | A ticket on an event of another parish | 404 No Record Found. | Pass | Pass |
| E4-21 | View a ticket: the fields the frontend reads; another parish | 200 the listed fields; 404 | Pass | Pass |
| E4-22 | Update a ticket: the code does not change | 200 Updated Successfully.; same code, UpdatedBy | Pass | Pass |
| E4-23 | Update to a used type, an unknown ticket, from another parish | 409 404 404 | Pass | Pass |
| E4-24 | Ticket list: name order, price descending, prefix search, paging | the expected orders, 3 pages | Pass | Pass |
| E4-25 | Invalid list queries; another parish's list | all 400; 404 | Pass | Pass |
| E4-30 | Tickets of the discount form; another parish | 200 four names; 200 empty | Pass | Pass |
| E4-31 | Discounts of the event: empty page with the header | 200 module on, total 0 | Pass | Pass |
| E4-32 | Add a percentage discount for all tickets | 201; range 1-2147483647, CreatedBy | Pass | Pass |
| E4-33 | The same code in another case (-1) | 409 A Discount With This Code Already Exists For This Event. | Pass | Pass |
| E4-34 | Ticket numbers that already have a discount (-11) | 409 Some Of These Tickets Already Have Another Discount. | Pass | Pass |
| E4-35 | A discount on a free ticket; a reduction equal to the price (-12) | 422 and 422 The Discount Must Be Less Than The Ticket Price. | Pass | Pass |
| E4-36 | Ticket numbers above the quantity of 5 (-13) | 422 The Ticket Numbers Cannot Exceed The Ticket Quantity. | Pass | Pass |
| E4-37 | A ticket that is not of the event (-2) | 422 The Selected Ticket Is Not Valid. | Pass | Pass |
| E4-38 | A reduction on numbers 1-2 and a buy 2 get 1 offer (its other fields not stored) | 201 201; null null null | Pass | Pass |
| E4-39 | Invalid discount forms (10 kinds) | all 400 | Pass | Pass |
| E4-40 | View a discount; another parish | 200 the listed fields; 404 | Pass | Pass |
| E4-41 | Update a discount; another parish changes nothing | 200 Updated Successfully.; 404; EARLY 50.00 | Pass | Pass |
| E4-42 | Discount list: code order, descending, prefix search | B2G1,EARLY,STU / STU,EARLY,B2G1 / STU | Pass | Pass |
| E4-43 | Price preview: 50% x3 of 30; buy 2 get 1 x7 of 10; reduction 5 on numbers 1-2 x3 of 20; free x2 | 90.00/45.00/45.00 EARLY; 70.00/20.00/50.00 B2G1; 60.00/10.00/50.00 STU; 0.00 | Pass | Pass |
| E4-44 | Preview above the tickets per order (-14); another parish; quantity 101 | 422; 404; 400 | Pass | Pass |
| E4-45 | A discount whose validity ended yesterday does not apply | total 60, no code | Pass | Pass |
| E4-46 | Delete a discount (soft); again | 200 Deleted Successfully.; IsDeleted 1; 404 | Pass | Pass |
| E4-47 | Delete a ticket: its discounts go with it | 200; 1\|1; the list has EARLY only | Pass | Pass |
| E4-50 | Registration settings of a new event | off, no period, 0, the event dates | Pass | Pass |
| E4-51 | Open registration today to the event day, at most 20 | 200 Saved Successfully.; read back | Pass | Pass |
| E4-52 | A period ending after the event (-5) | 422 The Registration Period Must End No Later Than The End Date Of The Event. | Pass | Pass |
| E4-53 | Closing registration clears the period | 200; 0\|null\|null\|admin | Pass | Pass |
| E4-54 | Invalid settings (open without dates, end before start, max -1, bad date) | all 400 | Pass | Pass |
| E4-55 | Another parish reads or saves the settings | 404 and 404 | Pass | Pass |
| E4-60 | The form of a new event | no title, no question, module on | Pass | Pass |
| E4-61 | Save three questions: title trimmed, order kept, text values dropped | 200 Saved Successfully.; read back | Pass | Pass |
| E4-62 | Save again reordered, renamed, one removed, one added | ids kept, Notes gone | Pass | Pass |
| E4-63 | A question id that is not of the event (-2) | 422 A Question Of The Form Does Not Belong To This Event. | Pass | Pass |
| E4-64 | Invalid forms (same label, 31 questions, one dropdown value, type 5, title 101) | all 400 | Pass | Pass |
| E4-65 | Delete a question: another parish, then the owner, then again | 404; 200 Deleted Successfully.; 404 | Pass | Pass |
| E4-70 | Share links from `EventPortal:PublicBaseUrl` | registration, sharing, Facebook and Twitter links | Pass | Pass |
| E4-71 | Send an invitation with mail off | 201 The Invitation Is Saved But The Mails Were Not Sent.; 2 recipients 0 sent; rows Not Sent | Pass | Pass |
| E4-72 | A recipient already invited, other case (-1) | 409 Some Recipients Have Already Been Invited To This Event.; nothing saved | Pass | Pass |
| E4-73 | Invalid invitations (no subject, no recipient, comma address, duplicate, 51, message 2001) | all 400 | Pass | Pass |
| E4-74 | History: newest first, e-mail order, prefix search | zed first; one,two,zed; one row | Pass | Pass |
| E4-75 | Another parish: share links, send, history | 404 404 404 | Pass | Pass |
| E4-80 | Registration Form and Discounts switched off: their writes (-9) | all 409 with the two module messages | Pass | Pass |
| E4-81 | Switches off: lists read and say so, preview without discount, settings still save | module false x3; total 90; 200 | Pass | Pass |
| E4-82 | Switches on again: writes work | 200 and 200 | Pass | Pass |
| E4-90 | Fixture: event B with a ticket, a discount and a question is Completed | 200 | Pass | Pass |
| E4-91 | Completed: every write of phase 4 (9 kinds) refused (-6) | all 409 This Event Is Completed And Cannot Be Changed. | Pass | Pass |
| E4-92 | Completed: reads work and say Completed | all 200; isCompleted true x5 | Pass | Pass |
| E4-93 | Reopened: writes work again | 200 and 200 | Pass | Pass |
| E4-100 | Read Only on Tickets | reads 200; writes 403 | Pass | Pass |
| E4-101 | Deny on Discounts (list, preview, save) | all 403 | Pass | Pass |
| E4-102 | Read Only on Registration Form | reads 200; writes 403 | Pass | Pass |
| E4-103 | Read Only on Events: share links and history; send | 200 200; 403 | Pass | Pass |
| E4-104 | The refused writes changed nothing | tickets, 3 recipients, 2 questions | Pass | Pass |
| E4-105 | A parish, an event, a creator or a code in the body is ignored | 201; event A, admin, server code | Pass | Pass |
| E4-106 | Delete an event that has a ticket; its list is then not found | 200 and 404 | Pass | Pass |
| E4-199 | Cleanup | 0 rows left | Pass | Pass |

## 4. Database cases

Scripts 088 to 091 applied twice each with `sqlcmd -S "(localdb)\MSSQLLocalDB" -d CcEventScratch -E -C -I -b -i <file>`, exit 0 every time (and twice again after the plan-check fixes and the header updates). Hand tests through sqlcmd without an outer transaction, explicit clean-up (0 rows left, 0 open transactions):

| Procedure | ActionIds run | Results seen |
|---|---|---|
| `Event.usp_Ticket_Manage` | 1 to 6, 99 | 1: new ids, -1, -2 (type of another parish; a location row), -5 (end in the past; after the event), 0 (other parish), -10, the price of a free ticket stored 0, codes `TK` + 10 of the Crockford alphabet; 2: 1, -10, 0 (unknown), -1, 0 (other parish); 3: 1 with the discount flagged deleted, then 0, -9 with the switch off; 4: the row, none for another parish; 5: header + page + count, price descending, search, another parish no header; 6: 4 types seeded, the same on the second call; 99: 50001 |
| `Event.usp_Discount_Manage` | 1 to 7, 99 | 1: new id, -1, -2, -12 (free ticket; reduction = price), -13, -11 (all; range), 0, offer 1 with its other fields NULL, ranges as expected; 2: 1, -1, 0, -11; 3: -9 off, 1, 0; 4: row, none for another parish; 5: header + page + count asc / desc / search, another parish empty; 6: three tickets; 7: 180 / 48 / 132, 70 / 20 / 50, 0, -14, 0, and no discount with the switch off; 99: 50001 |
| `Event.usp_RegistrationSetting_Manage` | 1, 2, 99 | 1: defaults; 2: 1, -5, off clears the dates, 0 other parish, -6 Completed; 99: 50001 |
| `Event.usp_RegistrationForm_Manage` | 1 to 3, 99 | 2: -9 off, 1 (three questions), 1 (reorder / rename / remove / add, ids kept), -2, 0, -6; 1: header + questions in order, none for another parish; 3: -9, 1, 0; 99: 50001 |
| `Event.usp_Invitation_Manage` | 1 to 4, 99 | 1: new id (duplicates collapsed), -1 (known address in another case), 0, -6; 2: 1, 0 other parish; 3: header + page newest first + count, e-mail sort with search, another parish empty; 4: header, none for another parish; 99: 50001 |

Plan check (backend 0.28), `SET STATISTICS IO, PROFILE ON`, inside a transaction that was rolled back (0 rows after): 2,000 events of one parish with 50 tickets each (100,000 tickets, the most an event may hold), 100,000 discounts of one event (2,000 per ticket, one number each), 100,000 recipients of one event in 100 invitations plus 3 of another event. Page size 10; logical reads of the table named (the event header adds 3 to 13 reads of `dbo.Event`, `Event.EventSetting`, `Event.EventDetail`, `Event.SupportData`).

| Call | Page (reads, plan) | Total count |
|---|---|---|
| Tickets, default sort (name) | Ticket 4 (Index Seek `UX_Ticket_EventId_TicketTypeId`, 50 rows), SupportData 3, TopN Sort of 50 rows; first run 54,085 (fixed, `LOG.md`) | Ticket 4, SupportData 3 |
| Tickets, price descending | Ticket 4, SupportData 30 (10 primary-key seeks), TopN Sort | 4 + 3 |
| Tickets, search "Type1" (10 matches) | 4 + 3 | 30 (10 seeks of the ticket index) + 3 |
| Ticket get by id | 3 (PK_Ticket) + 3 SupportData + 3 dbo.Event | |
| Discounts, code ascending / descending | 38 / 38 (Index Seek `UX_Discount_EventId_Code` in order + 10 key lookups), Ticket 30, SupportData 30, no Sort | 401 (narrow unique index); first run 1,225 (PK scan, fixed) |
| Discounts, search "D0001" (10 matches) | 38 | 3 |
| Discounts, last page (10,000) | 1,225 (the index read to the offset) | 401 |
| Discounts, another event | 3 | 4 |
| Ticket options (50 tickets) | Ticket 3, SupportData 150 (50 seeks) | |
| Price preview, 100 tickets of a ticket with 2,000 discounts | Discount 36 (Index Seek `IX_Discount_TicketId`), DiscountRange 4,010 (2,000 seeks), Worktable 4,199; first run read `sys.all_objects` (8,000, fixed). Known limit: bounded by the discounts of one ticket | |
| Invitations, newest first / oldest / e-mail asc / e-mail desc | 3 each (Index Seek `IX_InvitationRecipient_EventId_Id` or `UX_InvitationRecipient_EventId_Email` in order + Top, no Sort), Invitation 20 (10 seeks) | 704 |
| Invitations, search "r00012" (10 matches) | 4 | 4 |
| Invitations, last page (10,000) | 700 | 704 |
| Invitations, another event | 3 | 3 |
| Registration settings and form | bounded: one row by primary key; at most 30 questions by a seek of `IX_RegistrationQuestion_EventId_SortOrder` | |

## 5. Coverage check against the phase 4 items (skill section 11)

| Check | Result |
|---|---|
| 1. Endpoints | `get-ticketing-details` -> `GetTickets` (anonymous part: phase 5), `get-ticketing-by-id` -> `GetTicketById`, `save-ticket` -> `SaveTicket` / `UpdateTicket` (+ `GetTicketTypes`, the legacy `get-tickettype-details` of the dropdown), `delete-ticket` -> `DeleteTicket`, `applyDiscountDetail` -> `GetPricePreview` (anonymous: phase 5), `get-tickets` -> Deferred phase 5, `save-custom-question` -> `SaveRegistrationForm`, `get-custom-question` -> `GetRegistrationForm`, `Delete-custom-question` -> `DeleteRegistrationQuestion`, `get-discounts-details` -> `GetDiscounts` + `GetDiscountTickets`, `get-discounts-details-by-id` -> `GetDiscountById`, `save-discounts` -> `SaveDiscount` / `UpdateDiscount`, `delete-discounts` -> `DeleteDiscount`, `mail-sent-invitations` + `save-send-invitations` -> `SendInvitation`, `get-send-invitations-details` -> `GetInvitations`, `get-registration-settings` / `save-registration-settings` -> `GetRegistrationSettings` / `SaveRegistrationSettings`; the Marketing page had no API -> `GetShareLinks`; unrouted `GetCustomQuestions` / `SaveCustomQuestions` (E-A.68) already Dropped; `Process` / `GenerateBarcode` helper actions dropped |
| 2. Procedures | `SaveTicketing` (1, 2, 3, 5) and `FetchTicketingBarcodeList` -> `Event.usp_Ticket_Manage` (1 to 6); `DiscountCodeDetails` (1, 2, 3, 5) and `ApplyTicketDiscountDetails` -> `Event.usp_Discount_Manage` (1 to 7); `SaveCustomQuestions`, `GetCustomQuestions` (1, 2) -> `Event.usp_RegistrationForm_Manage` (1 to 3); `SaveRegistrationSettings` (1, 2) -> `Event.usp_RegistrationSetting_Manage` (1, 2); `SaveSendInvitation` (1, 2) -> `Event.usp_Invitation_Manage` (1 to 4); `GetTickets` -> phase 5; `SaveRegistration` (dead) not reproduced |
| 3. Pages and routes | `registration-settings`, `create-registration-form`, `view-discounts`, `marketing`, `send-invitation`: to be built from `API-CONTRACT.md` (`MAPPING.md` page rows left Analyzed); `sharing`: phase 5 |
| 4. Fields and validations | Ticket: category required (now the type, P4-1), quantity 5 digits with empty = unlimited (0 to 99,999, 0 unlimited), paid price with a currency pattern (decimal above 0 to 999,999.99), description 500, sales dates and times required and in the future (P4-4, plus end after start and not after the event), tickets per order 5 digits with min <= max (1 to 100, P4-5); discount: code 30 (pattern added), offer 1 / 2 / 3 with buy / get (5 digits -> 1 to 99) or value (max 100 for percent), applies to all / specific / range with the numbers 30 characters (patterns enforced on the server now), validity and usage limit added (P4-11); registration settings: dates required when enabled, max 5 digits (0 to 99,999), end <= event end; questions: title 100, description 150, field name (100), type 1 to 4, values for radio and dropdown (2 to 20, 50 each); invitations: subject required (150), recipients with the legacy pattern and the duplicate check (50 per request, 255 each), message (2000) |
| 5. Grids and filters | Ticket grid (category, quantity, sold, price, sales period): sold comes with phase 5; discount grid (code, offer type, ticket category, value, ticket number): every field is in the list result; invitation history: the "already sent to" box becomes a paged list; paging, sort and prefix search added (the legacy loaded every row, client paging 25) |
| 6. Messages | `ExistsMessage` -> the three "already exists" texts; `SaveSuccessMessage` -> "Saved Successfully." / "Updated Successfully."; "Unable to Save." -> the explicit failure of each code; "You have only N Tickets." / "You already reached Participants limit" -> "The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event."; "-9999" / "@Price" / "@Count" -> -11 / -12 / -13 texts; "Min Quantity should be smaller than Max quantity" -> "Minimum Tickets Per Order Cannot Be More Than The Maximum."; "Sent Successfully." kept when every mail is sent, the two not-sent texts otherwise; "Deleted Successfully." / "Unable to Delete..!" -> "Deleted Successfully." / the explicit failure |
| 7. Permissions | Legacy: JWT only (a participant token passed), no role. New: features 6, 7, 5, 3 on the server; Read Only and Deny tested (E4-100 to E4-104, `TicketingAccessTests`) |
| 8. Side effects | Barcode files: not produced (P4-3). Mail: through the shared mail service, off; recipients stored Not Sent (P4-18). No trigger, no file |
| 9. Quality | Build 0 / 0, every test passes, no private method, XML comments on every member, no `inheritdoc`, Title Case messages, ActionIds 1..n without gap, the Swagger-docs test passes, one result set per write |
| 10. Docs | Notes in both places, `Source/Database/2.Script/README.md`, `MAPPING.md` (API rows), `LOG.md`, this file; `SUMMARY.md` and `PHASES.md` are the lead's |

## 6. Defects found and fixed

1. Plan: the discount count scanned the clustered index (1,225 reads); the unique index is now narrow (401).
2. Plan: the ticket list walked the ticket-type index through the tickets of every event (54,085 reads); now 4 reads.
3. Plan: the preview numbers read `sys.all_objects` (8,000 reads); now constant rows.
4. The preview amounts had 6 decimals; cast to decimal(18,2).
5. A first draft of the ticket delete used dynamic SQL; replaced by a plain statement.
6. Test script only: seven expectation errors of the first end-to-end run (`LOG.md`).

## 7. Open items and cases for the owner (Not Run)

Decisions P4-1 to P4-22 of `PHASE.md` run on their recommended defaults until the owner confirms them. The development database `optionccom_parish` still needs scripts 077 to 091; `e2e-phase4.ps1` is to be run there through the gateway (with `-PortalUrl` set to the `EventPortal:PublicBaseUrl` of that environment).

| Id | UI case for the owner | Status |
|---|---|---|
| UI-1 | Tickets: add a free and a paid ticket, the sales dates in the event's time zone, quantities above the participants refused with the message, edit, delete (its discounts go too), the code shown | Not Run |
| UI-2 | Registration Form: add, reorder, edit and remove questions of the four input types, the values of a radio button and a dropdown, save, delete one | Not Run |
| UI-3 | Discounts: the three offer types and the three "applies to" choices switch their fields; overlap, price and quantity messages; the price preview | Not Run |
| UI-4 | Registration Settings: enable with dates bounded by the event end, disable clears them, max count | Not Run |
| UI-5 | Marketing: copy the registration link, Facebook and Twitter open their share pages | Not Run |
| UI-6 | Send Invitations: the not-sent message while mail is off, the history, an address already invited refused | Not Run |
| UI-7 | Read Only and Deny users; a Completed event and the Registration Form / Discounts switches off make the pages read-only | Not Run |


## Run on the legacy database optionccom_ed (2026-11-16)

The Event service runs on the legacy database optionccom_ed (owner decision 2026-11-16; scripts 104 to 110 applied, 077 to 103 never run there). This section is the end-to-end run of phase 4 against that database, through the Event API that was already running (not built, not restarted) with script `e2e-phase4-ed.ps1` (ported from `e2e-phase4.ps1`, the parish-keyed scratch script, which must not be run on this database).

**Environment.** Database optionccom_ed (connection read from the API's `appsettings.Development.json`, the password only in the `SQLCMDPASSWORD` variable of the script process, nothing printed, no connection string or key written). Event API from Visual Studio at `https://localhost:5085` (direct) and the gateway at `http://localhost:5080/event`. HTTP transport: `curl.exe` (Windows PowerShell 5.1 breaks after the first 403 on the https dev server); large bodies are built in memory and handed to curl through a temporary file deleted at once. Mail is off (`SMTPMailConfig:SendMailFlag` = 0): every invitation returned "The Invitation Is Saved But The Mails Were Not Sent." with sentCount 0 and Status 1 / SentAt NULL in the rows; no mail was sent. Pre-flight (read only): all 17 objects the API needs exist (`Event.Ticket`, `Event.Discount`, `Event.DiscountRange`, `Event.RegistrationSetting`, `Event.RegistrationForm`, `Event.RegistrationQuestion`, `Event.Invitation`, `Event.InvitationRecipient`, the five `usp_*_Manage` procedures, `fn_EventIsCompleted`, `EventSetting`, `SupportData`, `dbo.Event`), `Event.usp_Ticket_Manage` is the optionccom_ed version (`OrgId`) and the compatibility level is 130 or higher. No script was applied and no DDL was run.

**Fixtures (all removed by the script's own finally block).** Two fictional organisations `E2E Org P4 <tag> A / B` (current licence), five accounts in `dbo.UserDetails` (organiser A, organiser B, a deny account with EMSRoleId 3, a deny account with IsEMSAccess 0, an account that is deleted mid-run; e-mail `<tag>.<name>@e2e.catholicconnect.local`, random passwords; only INSERT and DELETE, never UPDATE, so the SSO update triggers never fire), their lookup rows in `Event.SupportData`, five events of organisation A and one of B inserted by SQL as script 107 defines `dbo.Event` (event B is inserted as already started so the status API can complete it; event E has 99999 participants for the boundary cases), 50 extra ticket types (node 8) of organisation A for the 50-ticket limit. Tickets, discounts, forms, settings and invitations were made through the API. The one UPDATE is `dbo.Organizations.DMSEndDate` of the fixture organisation A (licence-expiry cases, put back). No file is uploaded in phase 4: E4-198 found 0 files written under `D:\CatholicConnectData\Event` during the run and after the runs the folder holds 0 files.

**Result (95 cases per run, each run with its own random tag).**

| Run | Cases | Pass | Fail | N/A |
|---|---|---|---|---|
| Direct `https://localhost:5085` | 95 | 92 | 0 | 3 |
| Gateway `http://localhost:5080/event` | 95 | 92 | 0 | 3 |

(Earlier runs of the same script during development: the first stopped at the fixture insert because `Event.EventDetail` allows at most 99999 participants (script error, fixed); the next failed E4-66 because the total length of the dropdown values is limited to 1000 characters by the validator and the column `nvarchar(1000)`, so 20 values of 50 characters (1019 characters) are refused with 400: a wrong expectation of the script, fixed to 20 values of 1000 characters in all, and the 1019-character form added to the refused forms in E4-64. The contract text "2 to 20 values of at most 50 characters" does not mention the 1000-character total: noted, not an API defect.)

| Id | Case | Actual (direct run) | Direct | Gateway |
|---|---|---|---|---|
| E4-00 | Setup: three sign-ins (two organisers, one account to be deleted later), six events (SQL) | admin=True adminB=True gone=True org=1298,1299 events=182,183,184,185,186 | Pass | Pass |
| E4-01 | All 21 endpoints without a token | GetTickets=401 GetTicketById=401 GetTicketTypes=401 SaveTicket=401 UpdateTicket=401 DeleteTicket=401 GetDiscounts=401 GetDiscountById=401 GetDiscountTickets=401 GetPricePreview=401 SaveDiscount=401 UpdateDiscount=401 DeleteDiscoun ... | Pass | Pass |
| E4-01b | A token signed with another key is refused | 401 | Pass | Pass |
| E4-10 | Ticket types: the default set of the organisation is seeded on the first call | 200 Early Bird, General Admission, Student, VIP | Pass | Pass |
| E4-11 | Tickets of a new event: empty page with the event header | 200 E2Ee2e448682 A completed=False module=True participants=25 end=2026-11-19 12:00 UTC total=0 | Pass | Pass |
| E4-12 | Add a paid ticket: a server code TK + 10 characters, CreatedBy the signed-in user (legacy UserId), the sales end stored UTC | 201 Saved Successfully. 25.00/TK7M2XJ3W1Q7/2317/2026-11-18 09:00 | Pass | Pass |
| E4-13 | Add a free ticket: a price sent for it is not stored | 201 0.00/0 | Pass | Pass |
| E4-14 | A second ticket of the same type (-1) | 409 This Event Already Has A Ticket Of This Ticket Type. | Pass | Pass |
| E4-15 | Quantities above the 25 participants: 10 + 10 + 6 (-10) | 422 The Ticket Quantities Cannot Exceed The Number Of Participants Of The Event. | Pass | Pass |
| E4-16 | An unlimited ticket (quantity 0) is not counted in the capacity | 201 | Pass | Pass |
| E4-17 | A ticket type of another organisation (-2) | 422 The Selected Ticket Type Is Not Valid. | Pass | Pass |
| E4-18 | Sales ending after the event, or in the past (-5) | 422 422 The Sales Period Must End In The Future And No Later Than The End Of The Event. | Pass | Pass |
| E4-19 | Invalid ticket forms (no type, paid without price, quantity 100000 and -1, end before start, min above max, max above quantity, bad date, per order 101, price 1000000, description 501) | no type=400 paid without price=400 quantity 100000=400 end before start=400 min above max=400 max above quantity=400 bad date=400 per order 101=400 price 1000000=400 description 501=400 quantity -1=400 | Pass | Pass |
| E4-20 | Add a ticket to an event of another organisation | 404 No Record Found. | Pass | Pass |
| E4-21 | View a ticket: the fields the frontend reads; another organisation 404 | 200 ticketTypeId, description, salesStartDate, salesStartTime, salesEndDate, salesEndTime, minPerOrder, maxPerOrder, barcode, isPaid, price, quantity, id, name 2026-11-18 09:00; 404 | Pass | Pass |
| E4-22 | Update a ticket: the code does not change | 200 Updated Successfully. 30.00/TK7M2XJ3W1Q7/2317 | Pass | Pass |
| E4-23 | Update to a used type (409), an unknown ticket (404), from another organisation (404) | 409 404 404 | Pass | Pass |
| E4-24 | Ticket list: name order, price descending, prefix search, page 2 of size 1 | Early Bird,General Admission,VIP / General Admission,Early Bird,VIP / General Admission / General Admission, 3 pages | Pass | Pass |
| E4-25 | Invalid list queries (400) and the list of another organisation (404) | eventId 0=400 page size 101=400 sort with symbols=400 search 101=400; 404 | Pass | Pass |
| E4-25b | List boundaries: page size 100 and a search of exactly 100 characters are accepted | 200 total=0 pageSize=100 | Pass | Pass |
| E4-26 | Ticket maximums are stored: price 999999.99, quantity 99999, description 500 characters, 100 per order | 201 999999.99/99999/500/100 | Pass | Pass |
| E4-27 | An event holds at most 50 tickets (-8): 50 are saved (the big one, a paid one and 48 free ones), the 51st is refused | fill=201 x48 live=50; 422 An Event Can Have At Most 50 Tickets. live=50 | Pass | Pass |
| E4-28 | A list of 50 tickets: page size 100 returns all 50; page 3 of size 20 returns 10 (server paging) | 200 total=50 rows=50; 200 rows=10 pages=3 | Pass | Pass |
| E4-30 | Tickets of the discount form; another organisation gets an empty list | 200 Early Bird,General Admission,Student,VIP; 200 0 | Pass | Pass |
| E4-31 | Discounts of the event: empty page with the header | 200 E2Ee2e448682 A True 0 | Pass | Pass |
| E4-32 | Add a percentage discount for all the tickets of a ticket | 201 Saved Successfully. EARLY/1-2147483647/2317 | Pass | Pass |
| E4-33 | The same code in another case (-1) | 409 A Discount With This Code Already Exists For This Event. | Pass | Pass |
| E4-34 | Ticket numbers that already have a discount (-11) | 409 Some Of These Tickets Already Have Another Discount. | Pass | Pass |
| E4-35 | A discount on a free ticket, or a reduction not below the price (-12) | 422 422 The Discount Must Be Less Than The Ticket Price. | Pass | Pass |
| E4-36 | Ticket numbers above the ticket quantity of 5 (-13) | 422 The Ticket Numbers Cannot Exceed The Ticket Quantity. | Pass | Pass |
| E4-37 | A ticket that is not of the event (-2) | 422 The Selected Ticket Is Not Valid. | Pass | Pass |
| E4-38 | A reduction on ticket numbers 1-2, and a buy 2 get 1 free offer (its other fields are not stored) | 201 201 null/null/null | Pass | Pass |
| E4-39 | Invalid discount forms (15 kinds, including a code and ticket numbers of 31 characters, usage 100000, buy 100, reduction 1000000) | no code=400 code with space=400 offer 4=400 percent 101=400 no applies to=400 numbers 0,1=400 range 5-1=400 buy 0=400 valid to before from=400 usage 0=400 code 31 characters=400 numbers 31 characters=400 usage 100000=400 buy 100=4 ... | Pass | Pass |
| E4-40 | View a discount: the fields the frontend reads; another organisation 404 | 200 id, code, ticketId, ticketName, offerType, buyQuantity, getQuantity, value, appliesTo, ticketNumbers, validFrom, validTo, usageLimit Student 1-2; 404 | Pass | Pass |
| E4-41 | Update a discount; another organisation 404 and nothing changed | 200 Updated Successfully.; 404; EARLY/50.00/2317 | Pass | Pass |
| E4-42 | Discount list: code order, descending, prefix search | B2G1,EARLY,STU / STU,EARLY,B2G1 / STU | Pass | Pass |
| E4-43 | Price preview: 50% x3 of 30; buy 2 get 1 free x7 of 10; reduction 5 on numbers 1-2 x3 of 20; free x2 | 90.00/45.00/45.00/EARLY 70.00/20.00/50.00/B2G1 60.00/10.00/50.00/STU 0.00 | Pass | Pass |
| E4-44 | Preview above the tickets per order (-14), from another organisation, quantity 101 | 422 The Quantity Must Be Between The Minimum And Maximum Tickets Per Order Of The Ticket.; 404; 400 | Pass | Pass |
| E4-45 | A discount whose validity ended yesterday does not apply | 200; 60.00  | Pass | Pass |
| E4-46 | Delete a discount (soft), a second delete is not found | 200 Deleted Successfully.; 1; 404 | Pass | Pass |
| E4-47 | Delete a ticket: its discounts go with it | 200 Deleted Successfully.; 1/1; EARLY | Pass | Pass |
| E4-48 | Discount maximums are stored: code of 30 characters, usage limit 99999, 100 percent; ticket numbers of 30 characters, a reduction of 999999.98 of a 999999.99 ticket | 201 201; 30/99999/100.00; 30/999999.98 | Pass | Pass |
| E4-49 | Price preview with the largest amounts: 3 x 999999.99 less 3 x 999999.98; 100 percent off 2 x 50; quantity 100 of the big ticket (numbers 1-12 and 100 reduced) | 2999999.97/2999999.94/0.03 100.00/100.00/0.00 99999999.00/86999999.26 | Pass | Pass |
| E4-50 | Registration settings of a new event: off, no period, no limit, the event dates | 200; False   0; 2026-11-19 2026-11-19 | Pass | Pass |
| E4-51 | Open registration from today to the event day, at most 20 | 200 Saved Successfully.; True 2026-11-16 2026-11-19 20 | Pass | Pass |
| E4-52 | A registration period ending after the event (-5) | 422 The Registration Period Must End No Later Than The End Date Of The Event. | Pass | Pass |
| E4-53 | Closing registration clears the period | 200; 0/null/null/2317 | Pass | Pass |
| E4-54 | Invalid registration settings (open without dates, end before start, max -1, bad date, max 100000) | open without dates=400 end before start=400 max -1=400 bad date=400 max 100000=400 | Pass | Pass |
| E4-55 | Another organisation reads or saves the settings | 404 404 | Pass | Pass |
| E4-56 | Boundary: a registration limit of 99999 is stored | 200; 99999 | Pass | Pass |
| E4-60 | The form of a new event: no title, no question, module on | 200; ; 0; True; E2Ee2e448682 A | Pass | Pass |
| E4-61 | Save a form of three questions: title trimmed, order kept, the values of a text field not stored | 200 Saved Successfully.; Sign Up; Shirt Size(3,S,M,L),Notes(1,),Birthday(4,) | Pass | Pass |
| E4-62 | Save again: reordered, renamed, one removed, one added; the kept questions keep their ids | 200; Birth Date(94),Shirt Size(92),Diet(95); notes rows=0 | Pass | Pass |
| E4-63 | A question id that is not of the event (-2) | 422 A Question Of The Form Does Not Belong To This Event. | Pass | Pass |
| E4-64 | Invalid forms (same label, 31 questions, one dropdown value, type 5, title 101, description 151, label 101, 21 values, a value of 51 characters, negative id, 20 values of 50 characters = 1019 characters, over the 1000-character column) | same label twice=400 31 questions=400 dropdown one value=400 input type 5=400 title 101=400 description 151=400 label 101=400 21 values=400 value of 51 characters=400 negative question id=400 values of 1019 characters (20 x 50)=40 ... | Pass | Pass |
| E4-65 | Delete a question: another organisation 404, then 200, then 404 | 404; 200 Deleted Successfully.; 404 | Pass | Pass |
| E4-66 | Boundary: the largest form is stored and read back (30 questions, field name of 100, 20 values and 1000 characters of values, title 100, description 150) | 200 Saved Successfully. ; 30 questions; label=100; values=20 first=50 total=1000; title=100 description=150 | Pass | Pass |
| E4-70 | Share links built from EventPortal:PublicBaseUrl | 200; http://localhost:5187/registration?eventId=182; http://localhost:5187/sharing?eventId=182; https://www.facebook.com/sharer/sharer.php?u=http%3A%2F%2Flocalhost%3A5187%2Fregistration%3FeventId%3D182 | Pass | Pass |
| E4-71 | Send an invitation with mail off: saved, both recipients Not Sent (would send, not sent) | 201 The Invitation Is Saved But The Mails Were Not Sent.; 2 0; 2/2/Parish Feast/2317 | Pass | Pass |
| E4-72 | A recipient already invited, in another case (-1): nothing saved | 409 Some Recipients Have Already Been Invited To This Event.; 2 rows | Pass | Pass |
| E4-73 | Invalid invitations (no subject, no recipient, comma address, duplicate, 51 recipients, message 2001, subject 151, address of 256 characters) | no subject=400 no recipient=400 bad address=400 duplicate=400 51 recipients=400 message 2001=400 subject 151=400 address 256 characters=400 | Pass | Pass |
| E4-74 | Invitation history: newest first with the subject and status, e-mail order, prefix search | 200; zed.e2e448682@example.org Later 1 total=3; one,two,zed; 1 | Pass | Pass |
| E4-75 | Another organisation: share links, send, history | 404 404 404 | Pass | Pass |
| E4-76 | Boundaries: 50 recipients with a subject of 150 and a message of 2000 (201, 50 Not Sent); one address of 255 characters (201) | 201 The Invitation Is Saved But The Mails Were Not Sent. 50/0; 201 The Invitation Is Saved But The Mails Were Not Sent.; 51/51/255 | Pass | Pass |
| E4-77 | A 12 MB request body (message of 12,000,000 characters, built in memory): refused, nothing saved | 400 Invalid Request.; invitations 2 -> 2 | Pass | Pass |
| E4-80 | Registration Form and Discounts switched off: their writes are refused (-9) | settings=200 ticket add=409 ticket update=409 ticket delete=409 form save=409 question delete=409 discount add=409 discount delete=409 / The Registration Form Module Is Switched Off For This Event. / The Discounts Module Is Switch ... | Pass | Pass |
| E4-81 | Modules off: lists still read and say so, the preview applies no discount, the registration settings still save | 200 False 200 False 200 False; 90.00; 200 | Pass | Pass |
| E4-82 | Modules on again: writes work | 200 200 | Pass | Pass |
| E4-90 | Fixture: event B (with a ticket, a discount and a question) is Completed (status API) | 200 ticket=306 discount=38 question=126 | Pass | Pass |
| E4-91 | Completed event: every write of phase 4 is refused (-6) | ticket add=409 ticket update=409 ticket delete=409 discount add=409 discount delete=409 settings save=409 form save=409 question delete=409 invitation send=409 / This Event Is Completed And Cannot Be Changed. | Pass | Pass |
| E4-92 | Completed event: reads still work and say Completed | tickets=200 discounts=200 settings=200 form=200 share=200 / True,True,True,True,True | Pass | Pass |
| E4-93 | Reopened event: writes work again | 200 200 | Pass | Pass |
| E4-99 | Control: a forged token with the real shape and key of the ACTIVE organiser is accepted when it claims role 2 and refused when it claims role 3 (the claim grants nothing; the right is read from the account) | 200 and 403 | Pass | Pass |
| E4-100 | Read Only on Tickets: reads 200, writes 403 (original case) | N/A by design (see the N/A table below) | N/A | N/A |
| E4-100d | Deny on Tickets (real): types, list, view, save, update and delete are all refused with 403 for the three fixture tokens | roleThree-claims-2/types=403 roleThree-claims-2/list=403 roleThree-claims-2/view=403 roleThree-claims-2/save=403 roleThree-claims-2/update=403 roleThree-claims-2/delete=403 roleThree-claims-3/types=403 roleThree-claims-3/list=403  ... | Pass | Pass |
| E4-101 | Deny on Discounts (real): tickets, list, view, preview, save, update and delete are all refused with 403 for the three fixture tokens | roleThree-claims-2/tickets=403 roleThree-claims-2/list=403 roleThree-claims-2/view=403 roleThree-claims-2/preview=403 roleThree-claims-2/save=403 roleThree-claims-2/update=403 roleThree-claims-2/delete=403 roleThree-claims-3/ticke ... | Pass | Pass |
| E4-102 | Read Only on Registration Form: reads 200, writes 403 (original case) | N/A by design (see the N/A table below) | N/A | N/A |
| E4-102d | Deny on Registration (real): settings, form, save settings, save form and delete question are all refused with 403 for the three fixture tokens | roleThree-claims-2/settings=403 roleThree-claims-2/form=403 roleThree-claims-2/saveSettings=403 roleThree-claims-2/saveForm=403 roleThree-claims-2/question=403 roleThree-claims-3/settings=403 roleThree-claims-3/form=403 roleThree- ... | Pass | Pass |
| E4-103 | Read Only on Events: share links and history 200, send 403 (original case) | N/A by design (see the N/A table below) | N/A | N/A |
| E4-103d | Deny on Invitations (real): share links, history and send are all refused with 403 for the three fixture tokens | roleThree-claims-2/links=403 roleThree-claims-2/history=403 roleThree-claims-2/send=403 roleThree-claims-3/links=403 roleThree-claims-3/history=403 roleThree-claims-3/send=403 noAccess-claims-2/links=403 noAccess-claims-2/history= ... | Pass | Pass |
| E4-104 | The refused writes changed nothing: tickets, discounts, questions, settings, form, invitations and recipients of event A unchanged (count and row checksum); the right is read from the database, not trusted from the token | before=4/718269434/3/-589313036/2/-1117507461/1/-1686534472/1/-1948650074/2/1704101183/3/160345167 after=4/718269434/3/-589313036/2/-1117507461/1/-1686534472/1/-1948650074/2/1704101183/3/160345167 | Pass | Pass |
| E4-105 | An organisation, an event, a creator or a code in the body is ignored | 201 182/2317/server | Pass | Pass |
| E4-106 | Delete an event that has a ticket; its ticket list is then not found | 200 404 ticket=308 | Pass | Pass |
| E4-120 | Organisation B sees its own ticket, discount, form question and invitation | tickets=1 discounts=1 questions=1 'Bee Form' invitations=1 | Pass | Pass |
| E4-121 | Organisation A reads organisation B's event: tickets, ticket, discounts, discount, preview, settings, form, share links and history are all 404 (the discount ticket picker is an empty 200) | tickets=404 ticket=404 discount tickets=200 discounts=404 discount=404 preview=404 settings=404 form=404 links=404 history=404 | Pass | Pass |
| E4-122 | Organisation A writes on organisation B's event: add, update, delete of tickets and discounts, save of settings and form, delete of a question and send are all 404 and B's rows are unchanged | ticket add=404 ticket update=404 ticket delete=404 discount add=404 discount update=404 discount delete=404 settings save=404 form save=404 question delete=404 send=404 / 1/1/1/1/7 | Pass | Pass |
| E4-123 | A row id of organisation B used on an event of organisation A (view, delete, preview, a discount on B's ticket) is 404 for the ticket, discount and question rows (the discount on B's ticket is the 422 ticket-not-valid rule) and B's rows are unchanged | ticket of B on event A=404 discount of B on event A=404 delete ticket of B on event A=404 delete discount of B on event A=404 delete question of B on event A=404 preview ticket of B on event A=404 discount on ticket of B=422 / 1/1 ... | Pass | Pass |
| E4-124 | Organisation A's own lists and ticket types hold nothing of organisation B (ticket, discount code, invitation address; the ticket-type id sets do not overlap) | leaked=0 shared types=0 (A 54 types, B 4) | Pass | Pass |
| E4-125 | A token of organiser B that claims organisation A in the ParishId slot cannot reach A's event (the tenant is read from the account, not the claim): nothing of A is returned or written | A tickets=403 A save ticket=403 B tickets=403 / rows=0 | Pass | Pass |
| E4-126 | Expired licence (organisation A, set by SQL): a token issued before is refused on every read and write of the four controllers, and nothing changed | tickets=403 ticket types=403 discounts=403 preview=403 settings=403 form=403 share links=403 history=403 ticket add=403 ticket delete=403 discount add=403 settings save=403 form save=403 send=403 / unchanged | Pass | Pass |
| E4-127 | Expired licence: a new sign-in is refused too | 403 Your Account Is Disabled. Contact Your Administrator. | Pass | Pass |
| E4-128 | Licence of organisation A renewed: the same token works again; organisation B was never affected | A=200 B=200 | Pass | Pass |
| E4-129 | A valid token of an account deleted afterwards (fixture row DELETEd) is refused on reads and writes of the four controllers, and a new sign-in fails | before=200; tickets=403 discounts=403 form=403 history=403 ticket add=403 send=403; signIn=401 | Pass | Pass |
| E4-198 | Phase 4 has no upload: no file under Doc_BasePath was written or changed during this run (folder total now/before is shown for information: other scripts may use the folder at the same time) | new=0; folder files now/before: 0/0 | Pass | Pass |
| E4-199 | Cleanup: the test organisations, accounts, lookup rows, ticket types, events, tickets, discounts, settings, forms, questions and invitations are removed | 0 rows left | Pass | Pass |

**New cases for the ED shape and the boundaries.** E4-01b (a token signed with another key: 401); E4-25b (page size 100 and a 100-character search accepted); E4-26 to E4-28 (maximums stored: price 999999.99, quantity 99999, description 500, 100 per order; an event holds 50 tickets and the 51st gets 422 "An Event Can Have At Most 50 Tickets."; a 50-row list and server paging); E4-48 and E4-49 (code of 30 characters, usage limit 99999, 100 percent, ticket numbers of 30 characters, a reduction of 999999.98, previews of the largest amounts); E4-56 (registration limit 99999); E4-66 (the largest form: 30 questions, a field name of 100, title 100, description 150, 1000 characters of values); E4-76 (50 recipients, subject 150, message 2000, an address of 255 characters, all Not Sent); E4-77 (a 12 MB request body built in memory: 400 direct from the validator, 413 through the gateway, whose limit is 10 MB; nothing saved on both); E4-99 (control token: claims RoleId 2 give 200, RoleId 3 give 403); E4-100d, E4-101, E4-102d, E4-103d (real Deny with three forged tokens on every controller: Ticket 18 calls, Discount 21, Registration 15, Invitation 9, all 403) and E4-104 (the refused calls changed nothing: counts and row checksums of tickets, discounts, questions, settings, form, invitations and recipients unchanged); E4-120 to E4-124 (organisation isolation: B sees its own rows; A gets 404 on every read and write of B's event; B's row ids used on A's event are 404 or the 422 ticket-not-valid rule; A's lists and ticket types hold nothing of B and the ticket-type id sets do not overlap; B's rows unchanged); E4-125 (a token of organiser B that claims organisation A in the ParishId slot gets 403 everywhere, so the tenant is read from the account); E4-126 to E4-128 (licence of organisation A expired by SQL: 14 calls on the four controllers answer 403, nothing changed, a new sign-in answers 403 "Your Account Is Disabled. Contact Your Administrator.", organisation B unaffected, renewed: the same token works again); E4-129 (a valid token of an account deleted afterwards answers 403 on six calls and a new sign-in fails with 401).

**N/A cases (3) and why.** One row per original case id, no condensed row.

| Case | Reason |
|---|---|
| E4-100 Read Only on Tickets (reads 200, writes 403) | N/A by design: the legacy rights model of optionccom_ed has Read/Write or Deny only (no `Event.ModuleRight`, AccessRight 2 does not exist), so a Read Only account cannot be built. Covered by `Source/Backend/tests/Services/Event/CatholicConnect.Event.API.Tests/Security/TicketingAccessTests.cs` and by the scratch script case E4-100 of `e2e-phase4.ps1`. Real Deny counterpart: E4-100d (Pass). |
| E4-102 Read Only on Registration Form (reads 200, writes 403) | N/A by design, same reason and coverage (scratch case E4-102). Real Deny counterpart: E4-102d (Pass). |
| E4-103 Read Only on Events: share links and history 200, send 403 | N/A by design, same reason and coverage (scratch case E4-103). Real Deny counterpart: E4-103d (Pass). |

The scratch cases E4-101 (Deny on Discounts) and E4-104 / E4-105 run for real (E4-101 now with three forged tokens and all seven discount calls).

**Cleanup verification.** The script counts its own leftovers (E4-199: 0 rows left on both runs). After the last run an independent `sqlcmd` check found 0 organisations `E2E Org P4 %`, 0 accounts `e2e<digits>.*@e2e.catholicconnect.local`, 0 events `E2Ee2e<digits> %`, 0 `E2E TT %` ticket types, and 0 orphan tickets, discounts, invitations, recipients, questions, forms, settings, support-data and seed rows; 0 files under `D:\CatholicConnectData\Event`.

**Defects found:** none in the API. Observations: (1) the contract (and `API-CONTRACT.md`) says dropdown and radio values are 2 to 20 of at most 50 characters; the real limit is also 1000 characters in all (`RegistrationLimits.OptionsMaxLength`, column `nvarchar(1000)`), refused with the same 400 message. (2) `dbo.UserDetails` has INSERT triggers (`SSOUserInsert`, `EDV_SSOUserInsert`) besides the UPDATE ones: the fixture INSERTs fire them (disabled at the time of the run, per the owner's note).

## 5. Re-run on optionccom_ed, 2026-11-17

`e2e-phase4-ed.ps1` direct on a fresh build, tag e2e912230: 95 cases, 92 Pass, 0 Fail, 3 N/A (the Read Only cases E4-100, E4-102, E4-103, by design: the rights model of `optionccom_ed` has Read/Write or Deny only; their Deny counterparts pass). Same result as the 2026-11-16 runs (direct and gateway). The gateway run was not repeated.

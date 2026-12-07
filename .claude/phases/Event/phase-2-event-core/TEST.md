# Phase 2 - Event Event Core - TEST

## 1. Scope and environment

Scope: the database and backend of the 22 items of `Doc/Migration/Event/MAPPING.md` with phase 2 (events, tabs, status lifecycle and locks, greetings, cover images, organizer logo, event settings, organization profile). The frontend is tested by its own `npm run check` and the owner's click-through (section 7).

Environment (2026-11-13): Windows 10, .NET 10, SQL Server 2025 Express LocalDB `(localdb)\MSSQLLocalDB`, scratch database `CcEventScratch` (scripts 001 to 084). API run with `dotnet run --no-build --launch-profile http` on 5085 (`ASPNETCORE_ENVIRONMENT=Development`, connection string and `ApplicationFilePath__Doc_BasePath` as process environment variables only, the folder was a throw-away one and is deleted); gateway on 5080 (`--no-launch-profile`, `Staging`, base URL `http://localhost:5080/event`). Both stopped afterwards.

## 2. Automated tests

`dotnet build CatholicConnect.slnx --no-incremental`: 0 warnings, 0 errors. `dotnet test CatholicConnect.slnx --no-build`: every project passes.

| Project | Before | After |
|---|---|---|
| `CatholicConnect.Event.API.Tests` | 119 | 349 |
| `CatholicConnect.Event.Application.Tests` | 60 | 174 |
| `CatholicConnect.Unified.Tests` (new converter `ToTimeOnlyNull`) | 639 | 647 |

Phase 2 API tests: `Controllers/{Event,EventFile,EventSetting,OrganizationProfile}` (verbs, class attributes, one call with the bound argument, status mapping, files served only through `ApiFileResultArgs`, no parish or audit field in any DTO), `Validators/{Event,EventFile,OrganizationProfile}` (every rule: valid value and each failure with its message, including the fake signature, size, count, name length), `Security/EventAccessTests` (the real `FeatureAccessFilter` and `AuthenticationService` against every action of the four controllers: no token 401, role without right 403, Deny 403, Read Only reads and cannot write, Read/Write runs; every controller `[Authorize]`, no `[AllowAnonymous]`). Application tests: every result code of every method to its exact status code and message, not found, no user, repository exception, the file order (row first, file second), the removal of the row when the file save fails, the restore of the previous logo, a failed file delete only logged. The Swagger-docs test passes. Greps of backend-api-standards 0.17.5 and `inheritdoc` print nothing.

## 3. End-to-end cases (`e2e-phase2.ps1`)

Direct (5085): 154 cases, 154 Pass, 0 Fail. Through the gateway (5080 `/event`): 154 cases, 154 Pass, 0 Fail. Regression, direct: `e2e-phase1.ps1` 86 of 86, `e2e-phase0.ps1` 36 of 36 (phase 1 also re-run after script 081). E2-31 posts the exact JSON names the frontend sends; E2-32 and E2-33 prove the zone conversion (09:15 India Standard Time stored as 03:45 UTC and read back as 09:15).

| Id | Case | Expected | Direct | Gateway |
|---|---|---|---|---|| E2-00 | Setup: three sign-ins give tokens | three tokens | Pass | Pass |
| E2-01 | All 19 endpoints without a token | all 401 | Pass | Pass |
| E2-02 | Form options: lists, the Completed status flagged, time zones | 200; 3+ locations, 4 categories, 5 event types, 4 statuses with one Completed, UTC in the zones | Pass | Pass |
| E2-03 | The Completed status row carries SystemKey 1 | 1 | Pass | Pass |
| E2-04 | Another parish gets its own option rows | different ids | Pass | Pass |
| E2-05 | The Completed status cannot be deleted (phase 1 delete, -3) | 409 This Status Is Required By The System And Cannot Be Deleted. | Pass | Pass |
| E2-06 | The Completed status can be renamed and keeps its key | 200 and SystemKey 1 | Pass | Pass |
| E2-07 | Coordinators: active users of the parish only (not the inactive one, not parish 2) | 200; admin and staff, total 2 | Pass | Pass |
| E2-08 | Coordinators: prefix search and paging | one row, E2E Staff | Pass | Pass |
| E2-09 | Coordinators: page size 0 | 400 | Pass | Pass |
| E2-10 | Create an event | 201 Saved Successfully., new id | Pass | Pass |
| E2-11 | CreatedBy and parish are the signed-in user's; currency USD; detail and setting rows created |  | Pass | Pass |
| E2-12 | Duplicate name (-1) | 409 An Event With This Name Already Exists. | Pass | Pass |
| E2-13 | Duplicate name in another case | 409 | Pass | Pass |
| E2-14 | A location of another parish (-2) | 422 The Selected Location, Category, Event Type Or Status Is Not Valid. | Pass | Pass |
| E2-15 | A category row used as the location (wrong node, -2) | 422 | Pass | Pass |
| E2-16 | A status of another parish (-2) | 422 | Pass | Pass |
| E2-17 | A coordinator of another parish (-3) | 422 The Selected Coordinator Is Not Valid. | Pass | Pass |
| E2-18 | An inactive coordinator (-3) | 422 | Pass | Pass |
| E2-19 | A start in the past (-5) | 422 The Start Must Not Be In The Past And The End Must Not Be Before The Start. | Pass | Pass |
| E2-20 | An unknown time zone (-5) | 422 | Pass | Pass |
| E2-21 | Created as Completed before it started (-7) | 422 An Event Cannot Be Completed Before It Has Started. | Pass | Pass |
| E2-22 | End before start on one day (validator) | 400 | Pass | Pass |
| E2-23 | A date that is not yyyy-MM-dd | 400 | Pass | Pass |
| E2-24 | A time that is not HH:mm | 400 | Pass | Pass |
| E2-25 | Fund raising without an amount | 400 | Pass | Pass |
| E2-26 | Fund raising with an amount | 201 | Pass | Pass |
| E2-27 | A name with markup characters | 400 | Pass | Pass |
| E2-28 | A 51 character name | 400 | Pass | Pass |
| E2-29 | More than 99999 participants | 400 | Pass | Pass |
| E2-30 | SQL text in the name does not harm the table | the table still exists | Pass | Pass |
| E2-31 | Create with exactly the JSON names the frontend sends | 201 | Pass | Pass |
| E2-32 | The local date and time of a non-UTC zone come back as they were sent (converted in SQL) |  | Pass | Pass |
| E2-33 | The stored start is UTC (09:15 in India is 03:45 UTC) |  | Pass | Pass |
| E2-34 | The detail has every field the frontend reads | names present | Pass | Pass |
| E2-40 | Tab All: every live event of the parish with the prefix | 200; fixtures 9 + created 4 (A, Fund, Json and the earlier) | Pass | Pass |
| E2-41 | Tab Ongoing: started and not ended, from the dates on the server clock | Ongoing A, Ongoing B (soonest start first) | Pass | Pass |
| E2-42 | Tab Upcoming: not started yet, soonest first | Created A, Fund (days 3), Json (4), Upcoming A to D | Pass | Pass |
| E2-43 | Tab Past: ended, newest start first | Past C, Past B, Past A | Pass | Pass |
| E2-44 | A list row has the fields the grid reads | name, start and end date and time, zone, location, category, status, isCompleted, phase | Pass | Pass |
| E2-45 | Prefix search | Upcoming A to D | Pass | Pass |
| E2-46 | A word inside a name does not match (prefix only) | no row | Pass | Pass |
| E2-47 | Sort by name, both directions | Created A, Fund, Json / Upcoming D, Upcoming C, Upcoming B | Pass | Pass |
| E2-48 | Sort by start, both directions | Past A, Past B / Upcoming D, Upcoming C | Pass | Pass |
| E2-49 | Sort by end, both directions | Past A / Upcoming D | Pass | Pass |
| E2-50 | Sort by location (ascending) and by status (descending) | Church before Parish Hall; Planned before Cancelled | Pass | Pass |
| E2-51 | Paging the Past tab (page size 2) | Past C, Past B / Past A, total 3, 2 pages | Pass | Pass |
| E2-52 | A page past the end | 200, no items, total unchanged | Pass | Pass |
| E2-53 | Invalid list queries | all 400 | Pass | Pass |
| E2-54 | Another parish sees none of these events | total 0 | Pass | Pass |
| E2-60 | Another parish asks for the event by id | 404 No Record Found. | Pass | Pass |
| E2-61 | An event that does not exist | 404 | Pass | Pass |
| E2-62 | Update an event | 200 Updated Successfully. | Pass | Pass |
| E2-63 | The change is stored and UpdatedBy is the user |  | Pass | Pass |
| E2-64 | Update with its own name again | 200 | Pass | Pass |
| E2-65 | Update to the name of another event (-1) | 409 | Pass | Pass |
| E2-66 | Another parish updates the event | 404 and the name is unchanged | Pass | Pass |
| E2-67 | Update moving the start into the past (-5) | 422 | Pass | Pass |
| E2-68 | A running (Ongoing) event cannot be edited (owner decision 2026-11-19, P2-15) | 409 Only An Upcoming Event Can Be Edited Or Deleted. | Not run since the change | |
| E2-69 | Update the greetings (an empty one is stored as none) | 200; Welcome all, no second | Pass | Pass |
| E2-70 | A greeting of 201 characters | 400 | Pass | Pass |
| E2-71 | Another parish updates the greetings | 404 | Pass | Pass |
| E2-80 | Complete an event that has not started (-7) | 422 An Event Cannot Be Completed Before It Has Started. | Pass | Pass |
| E2-81 | A status of another parish (-2) | 422 | Pass | Pass |
| E2-82 | A missing status | 400 | Pass | Pass |
| E2-83 | Any other status change is free | 200 Updated Successfully. | Pass | Pass |
| E2-83a | Fixture: an image and a logo uploaded to a started, not yet Completed event | 201 | Pass | Pass |
| E2-84 | Complete a started event | 200 | Pass | Pass |
| E2-85 | The event reads as Completed | isCompleted true, statusName Completed | Pass | Pass |
| E2-86 | Update of a Completed event (-6) | 409 This Event Is Completed And Cannot Be Changed. | Pass | Pass |
| E2-87 | Greetings of a Completed event (-6) | 409 | Pass | Pass |
| E2-88 | Upload an image to a Completed event (-6) | 409 | Pass | Pass |
| E2-89 | Upload a logo to a Completed event (-6) | 409 | Pass | Pass |
| E2-90 | Delete an image of a Completed event (-6) | 409 | Pass | Pass |
| E2-91 | Delete a Completed event (-6) | 409 | Pass | Pass |
| E2-92 | The settings of a Completed event say isCompleted | true | Pass | Pass |
| E2-93 | Switch Discounts off on a Completed event (-6) | 409 | Pass | Pass |
| E2-94 | Another switch of a Completed event can change | 200 | Pass | Pass |
| E2-95 | Reading the image of a Completed event is still allowed | 200 the bytes | Pass | Pass |
| E2-96 | Reopen: the status change is the one write a Completed event accepts | 200 | Pass | Pass |
| E2-97 | After the reopen the event can be edited again | 200 | Pass | Pass |
| E2-100 | Delete an event | 200 Deleted Successfully. | Pass | Pass |
| E2-101 | The row is kept and flagged (soft delete) | IsDeleted 1 | Pass | Pass |
| E2-102 | The deleted event is gone | 404 | Pass | Pass |
| E2-103 | The deleted event is not listed | total 0 | Pass | Pass |
| E2-104 | Delete again | 404 | Pass | Pass |
| E2-105 | The name of a deleted event can be used again | 201 | Pass | Pass |
| E2-106 | Another parish deletes the event | 404 and the event stays | Pass | Pass |
| E2-110a | Upload response | 201 | Pass | Pass |
| E2-110 | Upload two images (a hostile client name is ignored) | 201 Saved Successfully., two ids | Pass | Pass |
| E2-111 | Files are named by the server: a GUID and the extension, no client name | 32 hex characters + .png / .jpg | Pass | Pass |
| E2-112 | Both files are on disk under Events/Images | 2 files | Pass | Pass |
| E2-113 | The first image is the cover | the first file name | Pass | Pass |
| E2-114 | Serve the image through the authenticated action | 200 image/png, the same bytes | Pass | Pass |
| E2-115 | The JPEG is served as image/jpeg | image/jpeg | Pass | Pass |
| E2-116 | Another parish asks for the image | 404 | Pass | Pass |
| E2-117 | An image id asked through another event of the same parish | 404 | Pass | Pass |
| E2-118 | GetEventById lists the images (id, fileName, sortOrder) | two images in order | Pass | Pass |
| E2-119 | A .gif is refused | 400 Only PNG Or JPEG Images Are Allowed. | Pass | Pass |
| E2-120 | A .png whose content is not a PNG (fake signature) | 400 | Pass | Pass |
| E2-121 | A PNG sent with a .jpg extension | 400 | Pass | Pass |
| E2-122 | An image over 2 MB | 400 Each Image Must Be At Most 2 MB. | Pass | Pass |
| E2-123 | A client file name over 100 characters | 400 | Pass | Pass |
| E2-124 | Eleven files in one request | 400 At Most 10 Images Can Be Uploaded At Once. | Pass | Pass |
| E2-125 | An upload with no file | 400 | Pass | Pass |
| E2-126 | The refused uploads left no row and no file | 2 rows, 2 new files | Pass | Pass |
| E2-127 | Fill the event to 10 images | 201 and 10 rows | Pass | Pass |
| E2-128 | The 11th image (-8) | 422 An Event Can Have At Most 10 Images. and still 10 rows and files | Pass | Pass |
| E2-129 | Another parish uploads to the event | 404 | Pass | Pass |
| E2-130 | Delete the cover image: the row goes, the file goes, the next image is the cover | 200; cover is the jpg | Pass | Pass |
| E2-131 | The deleted image is gone | 404 | Pass | Pass |
| E2-132 | Delete it again | 404 | Pass | Pass |
| E2-133 | Another parish deletes an image | 404 | Pass | Pass |
| E2-134 | After a delete the event has room again | 201 | Pass | Pass |
| E2-140 | An event without a logo | 404 | Pass | Pass |
| E2-141 | Upload the organizer logo | 200 Saved Successfully. | Pass | Pass |
| E2-142 | Serve the logo | 200 image/png, the same bytes | Pass | Pass |
| E2-143 | A new logo replaces the old one and its file is removed | 200; new name, old file gone | Pass | Pass |
| E2-144 | GetEventById names the logo file | organizerLogoFileName set | Pass | Pass |
| E2-145 | A logo over 1 MB | 400 | Pass | Pass |
| E2-146 | A logo with the wrong type | 400 | Pass | Pass |
| E2-147 | A logo upload with no file | 400 | Pass | Pass |
| E2-148 | Another parish reads the logo | 404 | Pass | Pass |
| E2-150 | The settings of a new event: nine switches on | 200; all true, eventName, isCompleted false, isFundRaising false, modeOfEvent 1 | Pass | Pass |
| E2-151 | Update the switches | 200 Updated Successfully. | Pass | Pass |
| E2-152 | The switches are stored | checklist, donation, discounts, speakers off | Pass | Pass |
| E2-153 | Another parish reads the settings | 404 | Pass | Pass |
| E2-154 | Another parish updates the settings | 404 | Pass | Pass |
| E2-155 | The settings of an event that does not exist | 404 | Pass | Pass |
| E2-160 | The first read is pre-filled from the parish |  | Pass | Pass |
| E2-161 | Save the profile | 200 Saved Successfully. | Pass | Pass |
| E2-162 | The saved profile is read back, no longer pre-filled | E2E Organization, Springfield, state, not pre-filled | Pass | Pass |
| E2-163 | Saving again updates the one row of the parish | 200 and one row | Pass | Pass |
| E2-164 | Another parish has its own (pre-filled) profile |  | Pass | Pass |
| E2-165 | A state that is not a state of the country (-2) | 422 The State Does Not Belong To The Selected Country. | Pass | Pass |
| E2-166 | No state for a country that has states (-3) | 422 State Is Required For This Country. | Pass | Pass |
| E2-167 | A country without states needs no state | 200 | Pass | Pass |
| E2-168 | A country that does not exist (-4) | 422 | Pass | Pass |
| E2-169 | Invalid profile forms | all 400 | Pass | Pass |
| E2-170 | Profile options: countries with hasStates, and the states of the country | 200; United States hasStates, 50+ states | Pass | Pass |
| E2-171 | Profile options for a country without states | no states | Pass | Pass |
| E2-172 | Profile options with a negative country | 400 | Pass | Pass |
| E2-173 | A parish id in the body is ignored | saved for parish 1, none for parish 2 | Pass | Pass |
| E2-180 | Read Only on Events: list | 200 | Pass | Pass |
| E2-181 | Read Only on Events: view | 200 | Pass | Pass |
| E2-182 | Read Only on Events: options and coordinators | 200 and 200 | Pass | Pass |
| E2-183 | Read Only on Events: read an image | 200 | Pass | Pass |
| E2-184 | Read Only on Events: every write is refused | all 403 | Pass | Pass |
| E2-185 | The refused writes changed nothing |  | Pass | Pass |
| E2-186 | Deny on Event Settings: get and update | 403 and 403 | Pass | Pass |
| E2-187 | Read Only on Organization Profile: read allowed, save refused | 200 and 403 | Pass | Pass |
| E2-188 | Read Only on Organization Profile: the options are readable | 200 | Pass | Pass |
| E2-199 | Cleanup: the test parishes, accounts, events, images and settings are removed | 0 rows left | Pass | Pass |
| E2-198 | Cleanup: the files this run uploaded are removed |  | Pass | Pass |

## 4. Database cases

Scripts 081 to 084 applied twice each, `sqlcmd -I -b`, exit 0 every time (083 and 084 re-applied after the fixes of the log). Hand tests through sqlcmd without an outer transaction (the procedures roll back themselves), explicit clean-up (0 rows left): `usp_Event_Manage` ActionId 1 to 9 with the results 1 / new id, 0 (other parish), -1 (other case), -2 (other parish, wrong node), -3 (other parish, inactive user), -5 (past, end before start, unknown zone), -6 (update, greetings, delete), -7 (create as Completed, Completed before start), 1 on a reopen, the soft delete and the reuse of the name; `usp_EventImage_Manage` 1 to 5 (10 images, the 11th -8, cover re-pointed after the delete, other parish 0, -6 on add and logo); `usp_EventSetting_Manage` 1 and 2 (-6 only when Discounts changes on a Completed event); `usp_OrganizationProfile_Manage` 1 to 3 (pre-filled then saved, -2, -3, -4); `usp_SupportData_Manage` delete of the keyed status -3; `Event.fn_EventIsCompleted`; unknown ActionId throws 50001.

Plan check (backend 0.28), `SET STATISTICS IO, PROFILE ON`, 100,000 events of one parish (49,998 past, 50,000 upcoming, 2 ongoing) plus 3 of another parish, inside a transaction that was rolled back (0 events after). Page size 10; logical reads of `dbo.Event` (3 primary-key seeks of `Event.SupportData` per page row, 90 for a page, no scan of it except for the location and status sorts).

| Call | Page (reads, plan) | Total count |
|---|---|---|
| All, default sort (start descending) | 3, Index Seek `IX_Event_ParishId_StartsAtUtc`, Top, no Sort, no key lookup | 864, Stream Aggregate over a seek of `UX_Event_ParishId_Name` |
| Upcoming | 3, seek of the start index | 433 |
| Past | 434, start index backward with the end test as a residual (passes the upcoming rows first) | 433, seek of `IX_Event_ParishId_EndsAtUtc` |
| Ongoing | 433, start index forward with the end test as a residual (bounded by the past of the parish) | 433 |
| Search "N0001" (100 matches) | 6, range seek of `UX_Event_ParishId_Name` | 6 |
| Sort name, ascending and descending | 864 for the total; page: seek of `UX_Event_ParishId_Name` and a Sort of the 10 page rows only | 864 |
| Sort start or end, both directions | 3, seek, no Sort | 864 |
| Sort location or status | joins and sorts the 100,000 rows (Sort, Merge Join): the one slow path | 864 |
| Deep page 9999 (default / name) | 862 / 864 | 864 |
| Upcoming page 400 / Past page 400 | 40 / 468 | 433 |
| Another parish (3 events) | 3 | 4 |
| Get by id | Clustered Index Seek `PK_Event` (3 reads) and seeks on the detail, user, lookup and image tables | |

Known limits (recorded in the header of 083 and the notes): the Ongoing and Past tabs read up to the whole past or future of one parish (a few hundred pages at 100,000 events); the location and status sorts sort the whole parish; the sort of the 10 page rows after the lookups is a Sort operator over one page.

## 5. Coverage check against the phase 2 items

| Item | Covered by |
|---|---|
| E-A.2, E-A.50 list, tabs, search, paging | E2-40 to E2-54, controller, validator, service tests, plan check |
| E-A.3, E-A.49 form, save and update | E2-10 to E2-34, E2-60 to E2-68, validator tests |
| E-A.53, E-A.58 view and header | E2-32 to E2-34, E2-60, E2-61 |
| E-A.54 delete | E2-100 to E2-106, E2-91 |
| E-A.51, E-A.52 options and coordinators | E2-02 to E2-09 |
| E-A.56 greetings | E2-69 to E2-71, E2-87 |
| E-A.57, E-A.114 status lifecycle and locks | E2-80 to E2-97 |
| E-A.10, E-A.11 images and logo | E2-110 to E2-148 |
| E-A.4, E-B.142, E-B.147, E-B.148 settings | E2-92 to E2-94, E2-150 to E2-155, E2-186 |
| E-B.78, E-B.81, E-B.82 profile | E2-160 to E2-173, E2-187, E2-188 |
| E-A.55 volunteer list | Dropped in Event (P2-10), nothing built |
| Security: no anonymous endpoint, rights, other parish | E2-01, E2-180 to E2-188, `EventAccessTests`, other-parish cases in every group |

## 6. Defects found and fixed

1. Result-set shape: `usp_EventImage_Manage` ActionId 3 and 5 and `usp_OrganizationProfile_Manage` ActionId 1 sent an empty first result set before the real one, so Dapper answered null (500 and 404). Fixed in scripts 083 and 084; found by the end-to-end run.
2. List plan: joining the lookups before the page scanned `Event.SupportData` (300,006 reads); now page first, lookups by primary key (90 reads for 10 rows). Found by the plan check.
3. Hand-test script error (a variable name differing only by case); end-to-end script error (duplicate `pageSize`, wrong unrolling of the multipart content). Test code only.

## 7. Open items and cases for the owner (Not Run)

Owner questions 1 to 5 of `PHASE.md` stay on their defaults (both Category and Event Type; any active user of the parish is a coordinator; no thumbnails; Industry and Business Type dropped; edit until Completed and Completed needs a started event). The development database `optionccom_parish` still needs scripts 077 to 084 (only the scratch database was reachable).

| Id | UI case for the owner | Status |
|---|---|---|
| UI-1 | Events list: the four tabs, search, sort, paging, Add, View, Edit, Delete for a Read/Write user and no write controls for a Read Only user | Not Run |
| UI-2 | Event form: create, validation messages, coordinator search, fund-raising and volunteer fields, image upload (type, size, 10 limit), logo, greetings, status buttons, reopen | Not Run |
| UI-3 | Event settings: picker, nine switches, Discounts locked for a Completed event | Not Run |
| UI-4 | Organization profile: pre-filled first load, country then state, save | Not Run |
| UI-5 | Time zone: an event created in another zone shows the same local times after a reload | Not Run |

## Re-run on the legacy database optionccom_ed (2026-11-16)

Owner decision: the Event service runs on the legacy database `optionccom_ed` (`192.168.1.7\MSSQL2022`), where the phase 2 objects are script `107_Event_EventCore_LegacyED.sql` (with 104 sign-in, 105 support data, 106 menu). The scratch-schema script `e2e-phase2.ps1` is not run there. `e2e-phase2-ed.ps1` is its port: tenant `dbo.Organizations` (`OrgId`, carried in the `ParishId` slot), users the legacy `dbo.UserDetails` (`UserId`, `OrgId`, `IsEMSAccess`, `EMSRoleId`, `IsDeleted`), coordinators the live users of the organisation, tabs seeded by SQL fixtures on `dbo.Event`, the Completed marker `Event.SupportData.SystemKey = 1`.

**Environment (2026-11-16).** The Event API already running from Visual Studio (https profile, `https://localhost:5085`) and the gateway (`http://localhost:5080/event`), both left untouched (no build, no restart, no `dotnet test`). Database `optionccom_ed`, connection string from `appsettings.Development.json` of the Event API (password only through `SQLCMDPASSWORD`, nothing printed). Objects checked in `sys.objects` before the run: `Event.usp_Event_Manage`, `usp_EventImage_Manage`, `usp_EventSetting_Manage`, `usp_OrganizationProfile_Manage`, `usp_SupportData_Manage`, `usp_ModuleRight_GetAccess`, `fn_EventIsCompleted`, `fn_UserMembership`, `Event.EventDetail`, `EventSetting`, `EventImage`, `OrganizationProfile`, `SupportData`, `SupportDataSeed`, `ModuleFeature`, and `dbo.Event` (2 rows of other data, never touched): nothing missing, no script applied, no DDL. The running API behaves as the current build (every endpoint of the 19 answers, no 404 on an action the code has).
Fixtures (SELECT, INSERT, DELETE only, random tag per run `e2eNNNNNN`): organisation A (organiser, plain staff, deleted account, full address for the pre-fill), B (organiser), D (organiser, licence ended during the run), E (licence already ended). UserDetails rows are only inserted and deleted (no SSO trigger fires); the only UPDATE on a shared table is `dbo.Organizations.DMSEndDate` of this run's own organisation D (case ED-E3; `dbo.Organizations` has no trigger, checked in `sys.triggers`).
Files: the API writes under `ApplicationFilePath:Doc_BasePath` = `D:\CatholicConnectData\Event\` (the Development folder; it did not exist before the first run and the API created `Events\{Images,Logos,Gallery,Speakers,Sponsors}`). Only 64-byte fictional PNG/JPEG headers were uploaded (plus two 1 MB and 2 MB test payloads that the API refused, so no file); images were deleted through `DeleteEventImage`; organiser logos have no delete action, so the script removes the logo files this run created by exact name.

**Results** (`powershell -File e2e-phase2-ed.ps1 -BaseUrl <url>`, 158 cases): direct (`https://localhost:5085`) 149 Pass, 0 Fail, 9 N/A; through the gateway (`http://localhost:5080/event`) 149 Pass, 0 Fail, 9 N/A. A first direct run (output format only differed) gave the same 149 / 0 / 9.

| Ids | What | Direct | Gateway |
|---|---|---|---|
| E2-00 to E2-09 | setup sign-ins, 19 endpoints anonymous 401, form options seeded per organisation, SystemKey 1, Completed row cannot be deleted but renamed, coordinators (live users of the organisation only, prefix search, paging) | Pass | Pass |
| E2-10 to E2-34 | create, duplicate name, lookups of another organisation (-2), coordinator of another organisation or deleted (-3), past start, time zone, Completed at create (-7), validators, JSON names, zone conversion (09:15 India stored 03:45 UTC) | Pass | Pass |
| E2-40 to E2-54 | tabs All / Ongoing / Upcoming / Past, search, sorts, paging, invalid queries, another organisation sees none | Pass | Pass |
| E2-60 to E2-71 | get, update, isolation (404 for another organisation), running event edit, greetings | Pass | Pass |
| E2-80 to E2-97 | status lifecycle, every Completed lock (update, greetings, image, logo, delete, Discounts switch), reopen | Pass | Pass |
| E2-100 to E2-106 | soft delete and re-use of the name | Pass | Pass |
| E2-110 to E2-148 | images (server file names, cover, serving, type, signature, size, count 10, 11th refused with no stray file), logo (replace removes the old file), isolation | Pass | Pass |
| E2-150 to E2-155 | event settings | Pass | Pass |
| E2-160 to E2-173 | organisation profile: first read pre-filled from `dbo.Organizations` (name, address, city, state by code, country by name, phone, e-mail), save, one row per organisation, state/country rules, validators, options, organisation id in the body ignored | Pass | Pass |
| ED-E1 | an event of organisation B is invisible to A (get, list, delete, settings, status all 404 / 0) and readable by B; stays `IsDeleted 0` | Pass | Pass |
| ED-E2 | organiser of an organisation whose EMS licence ended: sign-in 403 `Your Account Is Disabled. Contact Your Administrator.` | Pass | Pass |
| ED-E3 | token issued while the licence was valid: list and options 403 after the licence ends, new sign-in 403 | Pass | Pass |
| ED-E4 | a live legacy account without EMS access is a valid coordinator | Superseded 2026-12-03 (D41, script 675: only staff can be a coordinator) | Pass |
| E2-197 | 11 images deleted through `DeleteEventImage` (all 200), 0 rows, 0 files | Pass | Pass |
| E2-198, E2-199 | cleanup: 0 rows left; no image file left, 2 logo files removed by name, 0 stray files | Pass | Pass |

Cases adapted: E2-30 (injection text) uses the harmless name `x'; SELECT 1; --` and checks it is stored literally and the rows of other organisations are unchanged (the scratch version used a `DROP TABLE` text, not run on a shared legacy database); E2-07/E2-18 use the legacy `IsDeleted` flag (no `IsActive` column); E2-11 reads `OrgId`; E2-160 and E2-164 read the pre-fill from `dbo.Organizations`; E2-173 sends `organizationId` / `parishId` of organisation B.

**N/A (9):** E2-180 to E2-188 (Read Only on Events and Organization Profile, Deny on Event Settings, the refused writes). Reason: on optionccom_ed the only role is 2 (Event Manager) and `Event.usp_ModuleRight_GetAccess` answers Read/Write or Deny by licence; there is no `Event.ModuleRight` table, so no Read Only or Deny right can exist (script 104). The same rules are covered by the unit tests (`Security/EventAccessTests`) and by ED-E3 (Deny after the licence ends).

**Defects found:** none. **Cleanup verified with sqlcmd after both runs:** organisations `E2E Org e2e%` 0, accounts `%@e2e.catholicconnect.local` 0, events `E2Ee2e%` 0, `dbo.Event` back to its 2 original rows, `Event.EventImage` 0 rows; `D:\CatholicConnectData\Event` holds only the empty folders the API created (no file).


## N/A cases corrected (2026-11-16)

Checked after the owner asked why so many cases were N/A. On `optionccom_ed` there is no `Event.ModuleRight` table: the legacy rights model (script 104) gives AccessRight 1 (Read/Write) to an active organiser (EMS role 2, current licence) on an active page, otherwise 0 (Deny); Read Only (2) does not exist. The condensed N/A rows were replaced by one row per original case id.

- Real Deny tests added: fixture accounts with EMSRoleId 3, EMSRoleId 1, and IsEMSAccess 0 (INSERT only, removed by the cleanup) with a validly signed token (same claims, key and issuer as `JwtTokenGenerator`, read from the Development settings, never printed or written). Every read and write answers 403 and nothing is written or changed, which shows the right is re-read from the database and the token claim grants nothing. A token signed with another key answers 401. A token of the active organiser is accepted when it claims the held role 2 and refused (403) when it claims role 3, a role the account does not hold.
- Remaining N/A (Read Only has no equivalent in the legacy rights model), covered by `Event.API.Tests/Security` unit tests and by the scratch-database script of the same case ids: E2-180, E2-181, E2-182, E2-183, E2-187, E2-188 (Read Only list, view, options and coordinators, image read, profile read, profile options).
- No phase 2 expectation needed correcting. No API defect.

Results (run by the session on 2026-11-16 against the running Event API on https://localhost:5085 and the gateway http://localhost:5080/event, database `optionccom_ed`): **163 cases, 157 Pass, 0 Fail, 6 N/A** direct and the same through the gateway (before the correction: 158 rows, 149 Pass, 9 N/A). Cleanup checked with sqlcmd: 0 fictional organisations, 0 accounts, 0 events left; no uploaded file left.
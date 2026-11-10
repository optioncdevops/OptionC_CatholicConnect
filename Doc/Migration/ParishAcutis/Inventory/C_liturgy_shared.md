# C. Old Acutis Portal: liturgy calendar, shared support data and the shared frontend shell

Read-only inventory of the legacy "Acutis" admin portal for the migration to Catholic Connect (service ParishAcutis).

- Frontend: `D:\Project\OptionC_CHMS\Frontend\optionc-acutis\src` (written below as `FE/`; React 18, Redux Toolkit, MUI, Tailwind 3, Vite 4)
- Backend: `D:\Project\OptionC_CHMS\Backend\OptionC_CHMS` (written below as `BE/`)
- Procedure texts: none of the procedures of this scope is in `D:\Project\OptionC_CHMS\Scripts` (that folder only holds `UpdateEdvStatusAndImportUser` and the pilot scripts), so every definition was read with read-only `OBJECT_DEFINITION` / `sys.*` / `COUNT(*)` queries. Saint of the day lives in a second database, `optionccom`, reached through the setting `ConnectionStrings:OPTConnString`; everything else uses `ConnectionStrings:ConnString` (`optionccom_chms`). No credential, key or connection string is copied here; where a secret is relevant only its setting or constant name is given.
- Row counts and column lists below come from queries run on 2026-11-09 against the two databases.

**Headline:** the whole liturgy feature is unfinished and, in places, cannot work. In the legacy database `dbo.LiturgyCalendarDetails` has **0 rows**, the Excel import always answers "Failed", the edit page can never load a record, the grid Edit/Delete buttons are stubs and no code anywhere moves imported data into the calendar. The business behaviour worth keeping is small: add / edit / soft-delete one reading per day, show readings in a month calendar and a grid, an Excel template download, and a "Saint of the day" detail view. See section 9 for the full defect list and section 10 for the decisions.

---

## 1. Page map and routes

Routes are declared in `FE/appRoutes/AppRouting/AppRouting.jsx:87-92` inside the `Layout` route (`path="/*"`). There is **no route guard**: `PrivateRoutes.jsx` is not used (and it references undefined variables `isAuthenticated`/`userinfo`, `PrivateRoutes.jsx:6`), so every route renders without a login. The menu comes from the login response (`objModuleFeature`, `GetMenuList` in `FE/constant/Common.jsx`), not from `FE/constant/menuItems.js`.

| Route | Component (file) | Purpose | State |
|---|---|---|---|
| `/liturgy-calendar` | `ViewLiturgyReading` (`pages/liturgyCalendarDetails/index.jsx`) | Page shell: title, "Add Reading", "Import Reading", Calendar/Grid switch | works (read only) |
| (embedded) | `CalendarView` (`ViewCalendarDetails.jsx`) | FullCalendar month view of readings | works (read only) |
| (embedded) | `EditEventModal.jsx` | Read-only detail popup of the clicked reading | works, but named "Edit" and has no Edit button |
| `/add-liturgy-calendar` | `AddLiturgyCalendarReadingDetails` (`AddLiturgyCalendarReading.jsx`) | Add a reading | saves, but success handling is wired to the wrong Redux slice |
| `/add-liturgy-calendar/:liturgyId` | same component | Edit a reading | **never loads the record** (section 2.4) |
| `/import-reading` | `ImportReadings` (`ImportReading.jsx`) | 4-step Excel import wizard | **broken** (section 2.5) |
| none | `SaintOftheDayView.jsx` | Saint detail (title, image, feast day, text, Q&A) | **no route**; only reachable through the commented-out call in `EditEventModal.jsx:132-139` |

`FE/constant/menuItems.js` (static template menu) lists `liturgy-calender` (typo) and `saint-of-the day` (no route) at lines 204-221; it is only used by the horizontal and mobile menus (`HorizentalMenu.jsx:2`, `MobileMenu.jsx:4`), so the **mobile menu shows the template menu, not the user's rights menu** (defect S-14).

Redux slice name in the store: `LiturgyCalendarState` (`FE/redux/rootReducer.js:30`); common data: `CommonSupportDataSlice` (`rootReducer.js:29`).

---

## 2. Pages

### 2.1 Liturgy calendar page (shell) - `/liturgy-calendar`
File: `FE/pages/liturgyCalendarDetails/index.jsx` (216 lines).

- Title: "Liturgy Calendar" (calendar view) or "Liturgy Reading Details" (grid view) (`:148`). Buttons in the card header: "Add Reading" -> `/add-liturgy-calendar` (`:152-159`), "Import Reading" -> `/import-reading` (`:160-162`).
- "Choose View" radio group: Calendar / Grid (`:167-195`). Default is Calendar; the initial value reads `?view=` from the query string (`:35-39`) but toggling never writes it back, so the query parameter is only a way in.
- Data: `useEffect` dispatches `GetLiturgyCalendarDetails()` (no body) on mount and every time the view toggles (`:43-47`). `CalendarView` dispatches the same call again on its own mount (`ViewCalendarDetails.jsx:83-91`), so the calendar view loads the list twice. The thunk stores the whole API answer in `LiturgyCalendarList`; both views read `LiturgyCalendarList.resultData.litugyCalendarnDetailsCalendarViewDTO` (the property name is the C# typo, `LiturgyCalendarResult.cs:13`).
- Grid view: lazy `CommonDataTable` (MaterialReactTable, client side) with export names "Reading List" (`:202-209`). Columns (`:67-140`): row actions (Edit, Delete), Date (`liturgyDate`, text `MM/dd/yyyy`, width 70), Title (`liturgyTitle`), First Reading (`firstReading`), Gospel (`gospel`). Psalms, Second Reading, Alleluia, Day of Special and Notes are commented out. All rows are loaded and paged/sorted/filtered in the browser (default page size 25, `CommonDataTable.jsx:482-484`).
- Row actions are **stubs**: `NavigateEditActivities` has an empty body (`:59-64`); `DeleteActivities` builds an object from the undefined variables `parishId` and `dioceseId` and never calls the API (`:49-57`, the dispatch is commented out), and the delete thunk `deleteLiturgyCalendarDetails` is never dispatched anywhere. No confirmation dialog exists.
- Leftovers: two `debugger` statements (`:44`), `console.log` of the list (`:142`), unused props `activityType`, `ministryId` (copy of the Activities page), unused imports.
- Permissions: the comment "To Get Access Rights" (`:32`) has no code behind it; the page does not read any right.

### 2.2 Calendar view - embedded
File: `FE/pages/liturgyCalendarDetails/ViewCalendarDetails.jsx` (189 lines).

- Library `@fullcalendar/react` 6 with `dayGrid`, `timeGrid`, `interaction`, `list` plugins (`:6-10`); only the month grid is used (`initialView="dayGridMonth"`, `:164`), `headerToolbar` = title on the left, `today prev,next` on the right (`:152-156`), `dayMaxEvents=2` (`:160`), weekends on, `selectable` and `selectMirror` on but `dateClick`/`select` are not wired (`:162`). The time-grid and list plugins are loaded for nothing (bundle weight).
- Events: each reading becomes `{id, title: liturgyTitle, date: startDate, calendar, category, className}` (`:62-74`); `className` is `primary` for `calendar === "Reading"` else `success`. A category filter (checkbox "All" / "Reading") exists but is commented out (`:113-143`); `filteredData` always keeps everything (`:77-80`).
- Click on an event: opens `EditEventModal` (`:56-59`).
- `useEffect` builds a `data` object `{liturgyId:0, parishId:0, fromDate:"", toDate:""}` and then ignores it (`:83-91`).
- The Redux reducers `dateClick`, `updateEvent`, `removeEvent` operate on `state.calendarEvents`, which does not exist in the slice (`FE/redux/liturgy/reducer/LiturgyCalendarReducer.js:39-84`); they are dead and would throw if called.

### 2.3 Reading detail popup - `EditEventModal`
File: `FE/pages/liturgyCalendarDetails/EditEventModal.jsx` (152 lines).

- Finds the reading in the already loaded list by `id` (`:18-28`), so it makes no API call (the by-id endpoint is unused here).
- Modal (`Modalv2`, `maxWidth=lg`): title = `liturgyTitle` (`:51`; shows the text "undefined" when nothing is found), body shows, only when `calendarCategoryId === 1` (`:58`), the labelled blocks Date, First Reading, Psalms, Second Reading, Alleluia, "Today Gospel", Notes. Day of Special is not shown. Each block is hidden only when the value `!= ""`, so a SQL `NULL` (Dapper gives `null`) still shows an empty block (`:60-129`).
- Saint branch (`calendarCategoryId === 2`) is commented out and renders `null` (`:131-140`).
- Only one button, "Close" (`:145`). `fnLiturgyDetail` (navigate to `/add-liturgy-calendar/{id}`) is defined (`:38-42`, with a `debugger`) but **never attached to a button**, so the user cannot reach the edit page from the UI. `formatDate` is dead code.
- Text is shown without `white-space: pre-line`, so line breaks typed in the add form are lost.

### 2.4 Add / edit reading - `/add-liturgy-calendar[/:liturgyId]`
File: `FE/pages/liturgyCalendarDetails/AddLiturgyCalendarReading.jsx` (266 lines). Formik + Yup.

| UI field (label) | Name | Control | Rules in the page | DB column / API property |
|---|---|---|---|---|
| "Start Date" (mandatory) | `dpLiturgyDate` | DatePicker, `maxDate={new Date()}` (`:154`), default today | required (`:71`) | `LiturgyDate` (sent as `MM-DD-YYYY` text, `:81`) |
| "Title" (mandatory) | `txtTitle` | Textbox, `maxLength 50`, `onKeyPress=LettersOnly` (`:170`) | required | `Title` -> `LiturgyTitle` (varchar 500) |
| "First Reading" (mandatory) | `txtFirstReading` | Textarea, `maxLength 500` | required | `FirstReading` (varchar max) |
| "Psalms" | `txtPsalms` | Textarea, 500 | none | `Psalms` |
| "Second Reading" | `txtSecondReading` | Textarea, 500 | none | `SecondReading` |
| "Alleluia" (mandatory) | `txtAlleluia` | Textarea, 500 | required | `Alleluia` |
| "Gospel" (mandatory) | `txtGospel` | Textarea, 500 | required | `Gospel` |
| "Day Of Special" | `txtDayOfSpecial` | Textarea, 500 | none | `DayOfSpecial` |
| "Notes" | `txtNotes` | Textarea, 500 | none | `Notes` |

Buttons: Save (`useFormRequiredToast`, `:253`) and Cancel (back to `/liturgy-calendar`, `:256-258`). Title: "Add Reading Details" or "Edit Reading Details" (`:138`). The error toast built by `FE/hooks/useFormRequiredToast.jsx` says "<label> is required." for every error and injects HTML through `dangerouslySetInnerHTML`.

Behaviour and defects on this page:

- Edit never works: the route parameter is `:liturgyId` (`AppRouting.jsx:91`) but the page reads `useParams().userId` (`:42`), so `decryptId(undefined)` returns `null` and the page always behaves as "add". Even with a correct parameter, `decryptId` is `atob` (Base64, not encryption, `FE/hooks/useEncryption.js:2-14`) while `EditEventModal` would navigate with the plain id (`:41`).
- The edit pre-fill reads `UserData` from the **`userdetails`** slice (`:46-47, 99-115`), uses user-profile property names (`UserData.userId`, `txtTitle`, ...) and never dispatches `getLiturgyCalendarDetailsById`. The thunk and the reducer exist, but nothing calls them.
- Success handling listens to `Success` of the `userdetails` slice, not the liturgy slice (`:117-130`): after a save the page does not react; on a (foreign) success it toasts "Saved successfully" and navigates to **`/user-details`** (`:119-120`) instead of `/liturgy-calendar`. A duplicate (`203`) is never shown because only `-99` and `500` are handled and the liturgy `success` state is not read.
- The start date cannot be in the future (`maxDate`, `:154`): readings cannot be prepared ahead, which is the main use of the feature.
- Title accepts letters and spaces only while typing (`LettersOnly`, `FE/components/regex/regex.jsx:6-14`): no digits, commas, colons or hyphens ("Sunday 2", "Ordinary Time - Week 3" cannot be typed; paste is not blocked). Title is limited to 50 characters, text areas to 500, while the columns hold 500 and unlimited.
- `CountryAction()` is dispatched on mount (`:95-97`) for nothing (copy of the user form); unused imports `GetStateByCountryIdAction`, `GetUserList`, Grid layout copied from user pages; `debugger` at `:78`.
- Hidden fields: the form values carry `userId`, `LoginUserId` (`:55-58`) but the DTO sent has neither; the server gets no user and stamps no audit columns.

### 2.5 Import readings wizard - `/import-reading`
File: `FE/pages/liturgyCalendarDetails/ImportReading.jsx` (381 lines), thunks in `FE/redux/liturgy/action/LiturgyCalendarAction.js:138-193`.

Intended workflow (copied from the staff import of the Parish app): 1 Download Template, 2 Upload Data, 3 Validate Data, 4 Save Data (`:24-41`). What exists:

| Step | UI | Call | State |
|---|---|---|---|
| 1 | "Download Template" button | `GET /LiturgyCalendar/GetReadingTemplateAsync?UserId=` (blob) | works; browser saves `NewReading.xlsx` (`LiturgyCalendarAction.js:156`) |
| 2 | File input "Upload Reading Excel File" (`accept=.xlsx`, extension check in `:262-298`); the upload starts at once on selection | `POST /LiturgyCalendar/ImportReadingDataAsync?UserId=` (multipart, field `ReadingFile`) | calls the server, **ignores the answer**; no reducer, no toast |
| 3 | grid of validated rows | none (code commented out) | not implemented; renders undefined components (below) |
| 4 | grid of final rows, "Submit" | none (`handleYes` undefined) | not implemented |

Defects of the page (all certain from the source):
- `UserRecord`, `UserColumns`, `UserFinalData`, `BaseTable`, `SkeletionTable`, `CustomToast`, `handleYes` are **not defined or imported** (`:91, 94, 98, 286, 310-336`). Clicking Next on step 2 throws `ReferenceError`; rendering step 3 or 4 would throw; a non-xlsx file throws instead of warning (`CustomToast` at `:286`).
- `handleSubmit` uses `UserRecord?.resultData?.hasErrorFreeData` to decide the next step (`:91-101`), a property that no backend result provides.
- The "Instruction" modal is empty (`:180-189`); the final-step columns are the **staff** import columns (Staff Id, First Name, ..., User Name, Password) not reading columns (`:109-177`); step titles use the staff wording.
- `GetUserImportedData`, `GetUserFinalData`, `UserFinalConfirmation` call `/UserProfile/GetStaffImportedData`, `GetStaffFinalDataAsync`, `StaffFinalConfirmationAsync` (`LiturgyCalendarAction.js:196-257`): copied staff endpoints, not part of the liturgy feature, never dispatched here.
- The user id sent (`LoginUserId`) comes from Redux `login` or the decrypted localStorage user (`:61-64`).

### 2.6 Saint of the day view - no route
File: `FE/pages/liturgyCalendarDetails/SaintOftheDayView.jsx` (123 lines).

- Reads the Base64 route param `saintid` (`:16-20`) or the prop `LiturgySaintId`, dispatches `GetSaintDetails(id)` (`:25-27`) -> `GET /Common/GetSaintOfTheDay?SaintId=` (the thunk returns `response.resultData`, `LiturgyCalendarAction.js:117-134`; result in `LiturgyCalendarState.SaintData`).
- Layout (`:43-117`): card title = saint title; image (`SaintImageURL + imagePath`, `onError` falls back to a bundled picture, `:47-60`; when `imagePath` is empty the bundled image module path is appended to the URL, which only works through the `onError` fallback); "Feast Day:" (`postDate`, or "No Data Avaiable", `:65-68`); `lived`; `details` as **raw HTML** through `dangerouslySetInnerHTML` (`:73-78`, no sanitising); "Questions and Answers" accordion (`objSaintOfTheDayQusList`, `:82-107`); Cancel -> `/dashboard` (a route that does not exist: the dashboard route is `acutis-main-dashboard`, `:112`) shown only when `LiturgySaintId === 0`.
- `SaintImageURL` comes from `FE/public/wwwroot/configs/Config.jsx` (imported by a relative path out of `src`, `:8`).
- The saint links (`objSaintOfTheDayLinks`, with Label/Url/Text) are returned by the API but never displayed.
- Menu entry "Saint of the day" exists in the template menu only; no Acutis page lists or edits saints (the legacy back office for saints is another application writing `optionccom.Content.SaintOfDay`).

---

## 3. API endpoints of this scope

Route template for all of them: `api/[controller]/[action]` (`BE/CHMS.Framework/CHMSController.cs:19`), controller `LiturgyCalendarController` (`BE/CHMS.API/Areas/Parish/WorshipSchedule/LiturgyCalendarController.cs`; the file sits in the *Parish* area although the Acutis app is its only caller) and `CommonController` (`BE/CHMS.API/Common/CommonController.cs`). Action names are constants in `BE/CHMS.Framework/CHMSActionName.cs:552-561` (liturgy) and `:202-208` (common). **No action has `[Authorize]`** (in `LiturgyCalendarController` the attribute is commented out at line 26; `CommonController` has none). `app.UseStaticFiles()` / `app.UseAuthorization()` only (`BE/CHMS.API/Program.cs:137, 159`), no fallback policy. Every response is HTTP 200 with the envelope `ResultArgs { statusCode, statusMessage, resultData, returnValue }` (`BE/CHMS.Models/ResultArgs.cs`).

| # | Verb + route | Controller action (line) | Request | Called by (FE) | Procedure / source |
|---|---|---|---|---|---|
| 1 | `POST /api/LiturgyCalendar/GetLiturgyCalendarDetails` | `GetLiturgyCalendarDetails` (`:52-66`) | no body | `index.jsx:46`, `ViewCalendarDetails.jsx:90` | `[dbo].[ManageLiturgyCalendarDetails]` ActionId 4 |
| 2 | `POST /api/LiturgyCalendar/GetLiturgyCalendarDetailsForCalendarView` | (`:74-88`) | body `LitugyCalendarFilterDTO {parishId, liturgyId, fromDate, toDate}` | thunk defined, **never dispatched** | `[dbo].[ManageLiturgyCalendarDetailsForCalendarView]` |
| 3 | `POST /api/LiturgyCalendar/SaveLiturgyCalendarDetails` | (`:95-109`) | body `LitugyCalendarnDetailsDTO` (frontend sends `LiturgyId, LiturgyDate, Title, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial, Notes`) | add page (`:91`) | `ManageLiturgyCalendarDetails` ActionId 1 |
| 4 | `DELETE /api/LiturgyCalendar/DeleteLiturgyCalendarDetails?id=` | (`:111-125`) | query `id` | thunk defined, **never dispatched** | `ManageLiturgyCalendarDetails` ActionId 3 |
| 5 | `GET /api/LiturgyCalendar/GetLiturgyCalendarDetailsById?id=` | (`:126-140`) | query `id` | thunk defined, **never dispatched** | `ManageLiturgyCalendarDetails` ActionId 2 |
| 6 | `GET /api/LiturgyCalendar/GetReadingTemplateAsync?UserId=` | (`:147-169`) | query `UserId` (long) | import step 1 | file `wwwroot/Attachment/Acutis/Reading.xlsx` (no proc) |
| 7 | `POST /api/LiturgyCalendar/ImportReadingDataAsync?UserId=` | (`:177-297`) | multipart `ReadingFile`, query `UserId` | import step 2 | OLEDB + `SqlBulkCopy` into `dbo.DataImport_Reading` (no proc) |
| 8 | `GET /api/Common/GetSaintOfTheDay?SaintId=` | `GetSaintOfTheDayAsync` (`CommonController.cs:42-47`) | query `SaintId` (int) | `SaintOftheDayView` (no route) | `[Content].[GetCHMSSaintofTheDay]` in `optionccom` |
| 9 | `GET /api/Common/GetCountryDetails` | (`:22-27`) | none | add-liturgy page (useless), `AddUserDetails.jsx:189` | `[dbo].[GetCountryDetails]` |
| 10 | `GET /api/Common/GetStateDetailsById?CountryId=` | (`:35-40`) | query `CountryId` | `AddUserDetails.jsx:195` | `[dbo].[GetStateDetailsById]` |
| 11 | `GET /api/Common/GetMissionParishByparishId?ParishId=` | (`:54-59`) | query | thunk `GetMissionParishByparishId`, **never dispatched** | `[dbo].[GetMissionParishByparishId]` |
| 12 | `GET /api/Common/GetCommunitiesById?ParishId=&DioceseID=` | (`:60-65`) | query | thunk `GetCommunitiesById`, **never dispatched** | `[dbo].[GetCommunitiesById]` |
| 13 | `GET /api/Common/GetStateDetails` | (`:28-33`) | none | not called by the Acutis app | `[dbo].[GetStateDetails]` |
| 14 | `GET /api/Common/GetParishBydioceseId?DioceseID=` | (`:48-53`) | query | not called by the Acutis app | `[dbo].[GetParishByDioceseID]` |

Calls the Acutis frontend defines for this scope but that belong to the staff import of the Parish app: `/UserProfile/GetStaffImportedData`, `/UserProfile/GetStaffFinalDataAsync`, `/UserProfile/StaffFinalConfirmationAsync` (`LiturgyCalendarAction.js:196-257`). Not part of the migration.

Not in the Acutis frontend but served by this backend and related: `DailyReadingController` (`BE/CHMS.API/Areas/Parish/WorshipSchedule/DailyReadingController.cs`, procs `Parish.ManageDailyReadingDetails`, table `Parish.DailyReadingDetails`) is the parish-level reading feature; it does not read the Acutis liturgy table.

### 3.1 Backend chain per endpoint

| # | Controller -> service -> repository | Status codes returned |
|---|---|---|
| 1 | `LiturgyCalendarController.GetLiturgyCalendarDetails` -> `LiturgyCalendarService.GetLiturgyCalendarDetails` (`BE/CHMS.Service/Services/LiturgyCalendarService.cs:26-49`) -> `LitugyCalendarRepository.GetLiturgyCalendarDetails` (`BE/CHMS.Repository/Repository/LitugyCalendarRepository.cs:28-56`, `ActionId=4` hard-coded `:34`) | `200 "Success"` when the list is not null (an empty list is also success), `500 "Failed"` otherwise; exception swallowed, response stays `0` with no message |
| 2 | service `:51-74` -> repository `:57-88`: builds `ActionId=4` and `LiturgyId` parameters (`:63-64`) but calls `QueryMultipleAsync` **without passing them** (`:68`); the target procedure takes no parameters anyway | same as 1 |
| 3 | service `:98-133` -> repository `:89-115`, `ExecuteScalarAsync<int>` reads the first column of the first row (`StatusCode`) | proc `200` -> `200 "Success"`; `203` -> `203 "Asset name already Exist"` (wrong text for a duplicate reading date); anything else (or exception, where the repo returns 0) -> `500 "Failed"` |
| 4 | service `:75-97` -> repository `:116-135` | always `200 "Success"` once the proc ran (even when no row matched); `result != null` test is pointless and the `else` branch dereferences null (`:88-89`) |
| 5 | service `:134-158` -> repository `:161-181`, `QueryFirstOrDefaultAsync` | `200 "Success"` with `resultData=null` when the id does not exist (the `result != null` check is not about the row because the repository returns a new empty DTO on error, but returns null for "no row") |
| 6 | controller only (no service/repository): GemBox `ExcelFile.Load` and `Save` of the template (`:147-169`) | file result, `500` on exception |
| 7 | controller only (`:177-297`), see section 5 | `200` envelope with `500 "Failed"` in every case (section 5) |
| 8 | `CommonService.GetSaintOfTheDayAsync` (`BE/CHMS.Service/Services/CommonService.cs:77-93`) -> `CommonRepository.GetSaintOfTheDayAsync` (`CommonRepository.cs:192-216`, parameter `SaintID` typed Int16, connection `OPTConnection`) | `200 "Success"` whenever the repository returned an object (it always does); `500 "Unable to get the record."` otherwise |
| 9-14 | `CommonService` -> `CommonRepository` (`:137-153`, `:173-190`, `:218-235`, `:257-282`, `:155-171`, `:236-253`) | `200 "Success"` with `resultData` = list of `{id, value}` (communities: `{objCommunities, objCongregation}`) |

JSON property names are camelCase (`resultData`, `litugyCalendarnDetailsCalendarViewDTO`, ...). Messages come from `BE/CHMS.Framework/MessageCatalog.cs:229-248` (codes) and `:264-271` (texts: `Success="Success"`, `Failed="Failed"`, `Exist="Asset name already Exist"`, `ListSuccess="Success"`, `ListFailed="Unable to get the record."`). The standard texts "Saved Successfully." / "Deleted Successfully." exist in another catalog class (`:152-157`) but this feature does not use them.

### 3.2 DTOs (BE/CHMS.Models)
`Input/LiturgyCalendarDTO.cs`:
- `LitugyCalendarnDetailsDTO` (save body and by-id result): `UserId?, LiturgyId?, CalendarId, CalendarDate?, LiturgyDate?(string), ParishId?, Title?, Obligation?, BibleVerses?, FirstReading?, Psalms?, SecondReading?, Alleluia?, Gospel?, Notes?, DayOfSpecial?, Calendar?`. `CalendarId`, `CalendarDate`, `ParishId`, `Obligation`, `BibleVerses`, `Calendar`, `UserId` are left over from the Parish `LiturgyCalendarDetails` table and are never used by the procedures; `UserId` is not passed to the proc.
- `LitugyCalendarnDetailsCalendarViewDTO` (list row): `Id?, CalendarCategoryId?, StartDate?, LiturgyDate?, EndDate?, Title?, Calendar?, FirstReading?, Psalms?, SecondReading?, Alleluia?, Gospel?, Notes?, ImagePath?, Lived?, Summary?, Details?, Caption?, DayOfSpecial?, LiturgyTitle?` (the proc ActionId 4 fills only the liturgy columns).
- `LitugyCalendarFilterDTO`: `ParishId?, LiturgyId?, FromDate, ToDate` (not used by any procedure).
- No validation attributes on any DTO; no server-side validation at all.

`Output/LiturgyCalendarResult.cs`: `litugyCalendarnDetailsList`, `litugyCalendarnDetailsCalendarViewDTO`, `objLitugyCalendarnDetails`.
`Output/CommonResult.cs`: `SaintOfTheDayResult { ObjSaintOfTheDayResult, ObjSaintOfTheDayQusList, ObjSaintOfTheDayLinks }`, `SaintOfTheDayQustions {Question, Answer}`, `SaintOfTheDayLinks {Url, Text, Label}`, `DropdownResult {Id, Value}`, `CommunitiesResult {ObjCommunities, ObjCongregation}`. `SaintOfTheDay` (in `Input/DioceseDashboardDTO.cs:20-38`) has `SaintID, Title, ImagePath, Lived, Summary, Details, MemberSchools, PostDate, RemovalDate` and several unused string columns.

---

## 4. Stored procedures (read from the database)

### 4.1 `[dbo].[ManageLiturgyCalendarDetails]` (`optionccom_chms`) - the only procedure of the liturgy feature
Constant `StroredProc.LiturgyCalendar.ManageLiturgyCalendarDetails` (`BE/CHMS.Framework/StroredProc.cs:493`). Parameters (all defaulted): `@ActionId INT, @LiturgyId BIGINT, @LiturgyDate VARCHAR(MAX), @Title VARCHAR(MAX), @FirstReading, @Psalms, @SecondReading, @Alleluia, @Gospel, @DayOfSpecial, @Notes` (all `VARCHAR(MAX)`). No `@UserId`, no try/catch, no transaction, no `SET NOCOUNT ON`. Parameter names are in `DBVariables.DBParameter.LiturgyCalendar` (`BE/CHMS.Framework/DBVariables.cs:749-762`).

| ActionId | Behaviour | Tables | Result |
|---|---|---|---|
| 1 | If `@LiturgyId > 0`: `UPDATE` all nine content columns (date included) where `LiturgyId=@LiturgyId`, **no `IsDeleted` filter, no duplicate-date check, no audit columns, no row-count check**. Else: `INSERT` when no non-deleted row with the same `LiturgyDate` exists, `IsDeleted=0, IsActive=1`; otherwise return 203 | `dbo.LiturgyCalendarDetails` (write) | `SELECT 200 AS StatusCode` or `203` |
| 2 | by id: `LiturgyId, LiturgyDate, LiturgyTitle AS Title, FirstReading, Psalms, SecondReading, Alleluia, Gospel, DayOfSpecial, Notes` where `IsDeleted=0` | read | one row (or none) |
| 3 | soft delete: `IsDeleted=1` where id and `IsDeleted=0` | write | `200` always |
| 4 | list: `LiturgyId AS Id, 1 AS CalendarCategoryId, FORMAT(LiturgyDate,'yyyy-MM-dd') AS StartDate/EndDate, 'Reading' AS Title/Calendar, LiturgyTitle, FirstReading, Psalms, SecondReading, Alleluia, Gospel, Notes, DayOfSpecial, FORMAT(LiturgyDate,'MM/dd/yyyy') AS LiturgyDate` for `IsDeleted=0`, ordered so that today comes first, then `LiturgyDate DESC`; then a second result set `SELECT 200 AS StatusCode` (the repository reads only the first). The FROM clause hard-codes the database name (`optionccom_chms. dbo.LiturgyCalendarDetails`, three-part name) | read | all rows, **unpaged**, no filter |

Notes: `FORMAT()` is slow (CLR) on large sets; the date argument arrives as a `varchar` (`MM-DD-YYYY` from the page) and is converted to `smalldatetime` implicitly, which depends on the session `DATEFORMAT`/language (works on `us_english`, fails or mis-parses on `dmy` servers); `smalldatetime` holds 1900-01-01 to 2079-06-06 with minute precision.

### 4.2 `[dbo].[ManageLiturgyCalendarDetailsForCalendarView]`
No parameters. First `SELECT` = same columns as ActionId 4 (without `DayOfSpecial`, with empty `ImagePath, Lived, Summary, Details, Caption`), `UNION ALL` a second `SELECT` from **`optionccom.Content.SaintOfDay`** (all rows, no `IsDelete` filter): `SaintID AS Id, 2 AS CalendarCategoryId, CONCAT(FORMAT(GETDATE(),'yyyy'),'-',FORMAT(PostDate,'MM-dd')) AS StartDate/EndDate, 'Saint of the day' AS Title, 'SOD' AS Calendar, ImagePath, Lived, Summary, Details, Caption`. Defects: the saint month-day is projected onto the current year, so a 29 February saint yields `YYYY-02-29`, an invalid date in non-leap years; the union runs across two databases; each call returns every saint `Details` HTML (up to 370 rows of long text). Unused by the Acutis frontend today (thunk never dispatched); it shows what the author intended for the calendar (reading + saint events, category 1 / 2).

### 4.3 `[Content].[GetCHMSSaintofTheDay]` (`optionccom`)
`@SaintID INT = 0`. `READ UNCOMMITTED`, try/catch that re-raises a wrapped XML error.
- `@SaintID = 0` ("today"): one result set `Title, Summary, SaintID, ImagePath, PostedDate (M/D/<current year>)` from `Content.SaintOfDay` where `MONTH(PostDate)=MONTH(GETDATE()) AND DAY(PostDate)=DAY(GETDATE())`, no `ORDER BY` (four month-days have more than one saint, so "the" saint of the day is arbitrary). Used by `DashboardRepositoty.cs:50, 85` via `QueryFirstOrDefaultAsync` for the dashboard card.
- `@SaintID > 0`: three result sets: (1) the saint (`Title, Summary, SaintID, PostedDate, ImagePath, Details, MemberSchools, Lived`), (2) `Content.SaintOfDayQuestions` (`Question, Answer`) ordered by `Sort`, (3) `Content.SaintOfDayLinks` (`URL, Text, Label`) ordered by `Sort`.
- `Content.SaintOfDay.IsDelete` and `RemovalDate` are never honoured.
- The repository (`CommonRepository.cs:192-216`) always reads three grids; with id 0 only one exists, so the second read fails and is swallowed by the repository `catch`, which still returns a partly filled object (works by accident). The parameter is typed `Int16` (`:200`) although the column is `int` (current max id 414).

### 4.4 Support procedures (all `optionccom_chms`)
| Procedure | Parameters | Behaviour | Tables read |
|---|---|---|---|
| `[dbo].[GetCountryDetails]` | none | `ID AS Id, Country AS Value` where `IsEnabled=1`, "United States" first then alphabetical; try/catch re-raise, `READ UNCOMMITTED` | `dbo.Countries` |
| `[dbo].[GetStateDetailsById]` | `@CountryId INT` | `ID, StateName AS Value` where `CountryID=@CountryId AND IsState=1` order by name | `dbo.States_Full` |
| `[dbo].[GetStateDetails]` | none | all states `IsState=1` | `dbo.States_Full` |
| `[dbo].[GetMissionParishByparishId]` | `@ParishId INT` | `ParishId AS Id, Name AS Value` for `IsActive=1 AND Isdeleted=0 AND IsSubstation=1 AND MainParishId=@ParishId` | `dbo.ParishDetails` |
| `[dbo].[GetParishByDioceseID]` | `@DioceseID INT` | active, non-deleted, non-substation parishes of the diocese | `dbo.ParishDetails` |
| `[dbo].[GetCommunitiesById]` | `@DioceseId INT=0, @ParishId INT=0` | two result sets, (1) `Communities` (`CommunityId, CommunityName`, `IsDeleted=0 AND CommunityStatus=1`, by diocese or by parish), (2) `ReligiousCongregation` (`CongregationID, CongregationName`, `IsDeleted=0`; by diocese, or **all** when only a parish id is given); returns nothing when both ids are 0; the first query uses the three-part name `[optionccom_chms].[dbo].[Communities]` | `dbo.Communities`, `dbo.ReligiousCongregation` |

### 4.5 Dead / broken procedures that mention the liturgy table (found by a search of all module texts for `LiturgyCalendarDetails` / `DataImport_Reading`)
- `[dbo].[ManageLiturgyCalendar]` (ActionIds 1 list, 2 get, 3 delete, 4 insert/update with `UpdatedBy`, 5 exists) and `[dbo].[ImportLiturgyCalendar]` (loops over a `^`-delimited string and inserts rows with `CreatedBy`) both address **`[NewViper].LiturgyCalendarDetails`; the schema `NewViper` does not exist** in `optionccom_chms`, so they fail at run time. They are not referenced by any backend constant. `ImportLiturgyCalendar` also contains a `PRINT 1` debug line and a `WHILE` loop. They show the *intended* audit design (`CreatedDate, UpdatedDate, CreatedBy, UpdatedBy` stamped from `@UserId`).
- `[Parish].[ManageLiturgyCalendarDetails]` and `[Parish].[SaveLiturgyCalendarDetails]` work on `Parish.LiturgyCalendarDetails` (older parish-level design: `CalendarId, CalendarDate, ParishId, Title, Obligation, BibleVerses, IsDeleted`); not called by this app.
- No procedure reads `dbo.DataImport_Reading`; nothing moves staged rows into the calendar.

---

## 5. The Excel import and the sample file

### 5.1 `BE/CHMS.API/wwwroot/Attachment/Acutis/Reading.xlsx` (template)
Inspected by unzipping the package (9,087 bytes): **one worksheet named `Reading`, dimension `A1:I1` = a header row only**, no data rows, no data validation, no dropdowns, no instructions, no protection, landscape A4. Header cells (shared strings, bold style 1), in order:

| Col | Header (exact text) | Mandatory by the `*` | Maps to staging column | Final column |
|---|---|---|---|---|
| A | `Date *` | yes | `LiturgyDate` | `LiturgyDate` |
| B | `Title *` | yes | `LiturgyTitle` | `LiturgyTitle` |
| C | `First Reading *` | yes | `FirstReading` | `FirstReading` |
| D | `Psalm` | no | `Psalms` | `Psalms` |
| E | `Second Reading` | no | `SecondReading` | `SecondReading` |
| F | `Alleluia *` | yes | `Alleluia` | `Alleluia` |
| G | `Gospel *` | yes | `Gospel` | `Gospel` |
| H | `Day of Special` | no | `DayOfSpecial` | `DayOfSpecial` |
| I | `Notes` | no | `Notes` | `Notes` |

The mandatory set in the template (Date, Title, First Reading, Alleluia, Gospel) equals the mandatory set of the add form. The workbook metadata contains an author absolute path of a developer machine (`...\CHMS_SRC_New\...`); the file should be regenerated, not copied. Other template files with the same pattern exist in the same tree (`Attachment/Diocese/Vicariate.xlsx` etc.).

### 5.2 Libraries and flow (`LiturgyCalendarController.cs`)
- **Template download** (`:147-169`): GemBox.Spreadsheet loads the file and re-saves it to bytes through `CommonMethods.GetBytes` (a pointless round trip); the download name is `NewReading_{UserId}.xlsx`. The licence key is the constant `CommonVariable.GemBoxSettings.LicenseKey` committed in `BE/CHMS.Framework/CommonVariable.cs:43` (a secret in source; value not copied here).
- **Upload** (`:177-297`): saves the posted file into `wwwroot\Attachment\Acutis\ReadingImportedFiles` (constant `ImportTemplatePath.LiturgyReadingImportFilesPath`, `CommonVariable.cs:248`) as `{UserId}_{Guid}{client extension}` (`:205`); the file is **never deleted**. That folder is under `wwwroot`, which `UseStaticFiles` serves, so uploaded workbooks (and any extension the client chooses) are publicly downloadable by URL.
- **Header validation** (`:216-233`): opens the first worksheet with GemBox and compares the first nine cells of row 1 with the exact strings `Date *, Title *, First Reading *, Psalm, Second Reading, Alleluia *, Gospel *, Day of Special, Notes` (case sensitive, order sensitive). A null cell throws (`.Value.ToString()` on null), caught and answered as "Failed". This is the **only validation** in the whole import: no date parsing, no required-value check despite the `*`, no length check, no duplicate-date check, no row limit, no file size limit, no content-type check (the `.xlsx` check is in the browser only).
- **Bulk load** (`:234-272`): when the header matches, opens the file again through **OLE DB `Microsoft.ACE.OLEDB.12.0`** (`:236`, a Windows-only 32/64-bit driver that must be installed on the server), runs `select {UserId} AS UserId, * from [Reading$]` (`:304`), and streams the reader through `SqlBulkCopy` with column mappings (`:260-268`) into **`[dbo].[DataImport_Reading]`**, using the `ConnString` setting directly. The `UserId` column is selected but its mapping is commented out (`:259`), so the staging rows carry no owner; two users importing at the same time are indistinguishable. The OLE DB connection, reader and `SqlBulkCopy` are never disposed in all paths. Values are copied as the driver types them (`IMEX=1` makes mixed columns text), so a date cell typed as text fails or lands wrongly in the `smalldatetime` column with no per-row error captured (`HasError`, `ErrorDescription`, `ImportCurrentStep` columns exist in staging and are never set).
- **Result** (`:274-277`): the block that sets `StatusCode = Failed ("Failed")` is a **bare block after the `if (columncount == 8) {...}`**, not an `else`, so it executes on every path: the endpoint answers `500 "Failed"` even when the rows were loaded. The success path never returns a code. Because the frontend ignores the answer, the user sees nothing in any case.
- There is **no step 3/4 on the server**: no endpoint reads or validates `DataImport_Reading`, no procedure moves rows into `LiturgyCalendarDetails`, staging is never cleared. `dbo.DataImport_Reading` has **0 rows** and no index or key.

---

## 6. Tables

All counts and column lists were read on 2026-11-09.

### 6.1 `optionccom_chms.dbo.LiturgyCalendarDetails` - the liturgy calendar (0 rows)
Columns (in order): `LiturgyId bigint NOT NULL IDENTITY`, `LiturgyDate smalldatetime NULL`, `LiturgyTitle varchar(500) NULL`, `FirstReading varchar(max) NULL`, `Psalms varchar(max) NULL`, `SecondReading varchar(max) NULL`, `Alleluia varchar(max) NULL`, `Gospel varchar(max) NULL`, `DayOfSpecial varchar(max) NULL`, `Notes varchar(max) NULL`, `IsActive bit NULL`, `IsDeleted bit NULL`, `CreatedDate smalldatetime NULL`, `UpdatedDate smalldatetime NULL`, `CreatedBy bigint NULL`, `UpdatedBy bigint NULL`.
Keys and indexes: **none** (the table is a heap: no primary key, no unique key although `LiturgyId` is an identity, no index on `LiturgyDate`); no foreign keys, no triggers. Rows: 0 (no data to migrate). The audit columns exist but the live procedure fills none of them (inserts leave `CreatedDate/CreatedBy` NULL). Not Unicode (`varchar`): non-ASCII readings (accents, other languages) would be lost on a non-Latin collation.

Two look-alike tables exist and are unused by this app: `acutis.LiturgyCalendarDetails` (16 columns, same shape, `PK` on `LiturgyId`, 0 rows) and `Parish.LiturgyCalendarDetails` (7 columns: `CalendarId` PK, `CalendarDate`, `ParishId`, `Title nvarchar`, `Obligation`, `BibleVerses`, `IsDeleted`; 0 rows). Their stray columns explain the unused DTO members.

### 6.2 `optionccom_chms.dbo.DataImport_Reading` - import staging (0 rows)
Columns: `LiturgyId bigint IDENTITY`, `LiturgyDate smalldatetime`, `LiturgyTitle varchar(500)`, `FirstReading`, `Psalms`, `SecondReading`, `Alleluia`, `Gospel`, `DayOfSpecial`, `Notes` (all `varchar(max)`), `HasError bit`, `ErrorDescription varchar(max)`, `ImportCurrentStep int`, `CreatedDate smalldatetime`, `UpdatedDate smalldatetime`, `CreatedBy bigint`, `UpdatedBy bigint`, `DisplayOrder int`. No key, no index, no trigger. No procedure reads it.

### 6.3 Saints, database `optionccom` (read through `OPTConnString`)
| Table | Columns | Keys / indexes | Rows |
|---|---|---|---|
| `Content.SaintOfDay` | `SaintID int IDENTITY, Title varchar(100) NOT NULL, ImagePath varchar(100), Lived varchar(50), Summary varchar(500) NOT NULL, Details varchar(max) NOT NULL (HTML), MemberSchools varchar(max), PostDate smalldatetime NOT NULL, RemovalDate smalldatetime NOT NULL, Caption varchar(50), IsDelete bit` | `PK_SaintOfDay` clustered on `SaintID`; no index on `PostDate`; no unique month-day | 370 (max id 414; 366 distinct month-days; 4 month-days with more than one saint; `PostDate` ranges 1900-01-01 to 2027-02-18, the year is meaningless, only month and day are used) |
| `Content.SaintOfDayQuestions` | `QuestionID int IDENTITY, SaintID int, Question varchar(250), Answer varchar(1000), Sort tinyint` | `PK_SaintOfDayQuestions` on `QuestionID`; no FK, no index on `SaintID` | 1,785 |
| `Content.SaintOfDayLinks` | `SaintLinkID int IDENTITY, SaintID int, Label varchar(250), URL varchar(250), Text varchar(100), Sort tinyint` | `PK_SaintOfDayLinks` on `SaintLinkID`; no FK, no index on `SaintID` | 372 |

Saint images are files served from a separate document host (setting `SaintImageURL` in the frontend `Config.jsx`, folder `Attachment/Viper/SaintImages`); the database holds only the file name. The three tables are written by another application (the saint back office); the Acutis portal only reads them.

### 6.4 Lookup tables behind the shared support data (`optionccom_chms`)
| Table | Columns used | Keys / indexes | Rows |
|---|---|---|---|
| `dbo.Countries` | `ID int, Country varchar(50), IsEnabled bit` | none (heap) | 233 (233 enabled) |
| `dbo.States_Full` | `ID int, StateName varchar(25) NULL, CountryID int NULL, IsState bit NULL` | none (heap) | 69 (66 with `IsState=1`, only 2 distinct countries: the table is effectively US and Canada) |
| `dbo.ParishDetails` | `ParishId int, Name varchar(500), IsActive, Isdeleted, IsSubstation, MainParishId int NULL, DioceseId int` | `PK` clustered on `ParishId`; no index on `DioceseId` / `MainParishId` | 67 (23 substations) |
| `dbo.Communities` | `CommunityId int, CommunityName varchar(100), CommunityStatus int NULL, DioceseId NULL, IsDeleted bit NULL, ParishId NULL` | `PK` on `CommunityId`; no other index | 29 (28 active) |
| `dbo.ReligiousCongregation` | `CongregationID int, CongregationName nvarchar(400), IsDeleted int NULL, DioceseId int NULL` | none | 0 |

---

## 7. Shared support data on the frontend (`FE/redux/common/supportData`)

`CommonSupportDataAction.jsx` (102 lines) defines five thunks; `CommonSupportDataReducer.jsx` (88 lines) stores them in the slice `CommonSupportDataSlice` (typo `isLoding`, no `clear` reducer, one shared `error`).

| Thunk | Call | State key | Used by |
|---|---|---|---|
| `CountryAction` | `GET /Common/GetCountryDetails` | `CountryList` | `AddUserDetails.jsx:189`; also (uselessly) `AddLiturgyCalendarReading.jsx:95-97` |
| `GetStateByCountryIdAction` | `GET /Common/GetStateDetailsById?CountryId=` | `StateList` | `AddUserDetails.jsx:195` |
| `GetStateByMailingCountryIdAction` | same URL (duplicate of the previous) | `MailingStateList` | nobody |
| `GetMissionParishByparishId` | `GET /Common/GetMissionParishByparishId` | `MissionParishList` | nobody |
| `GetCommunitiesById` | `GET /Common/GetCommunitiesById` with `DioceseID: 0` hard-coded | `CommunitiesList` | nobody |

Pages read `StateList?.resultData` / `CountryList?.resultData` as `{id, value}` arrays (`AddUserDetails.jsx:481, 512`). The data is re-fetched on every page visit with no cache. For the new app only countries and states (user form) are relevant; the rest is dead (section 10).

---

## 8. Shared frontend shell (short form)

Tooling (`FE/package.json`, `vite.config.js`, `tailwind.config.js`, `postcss.config.js`, `index.html`):
- Vite 4 + `@vitejs/plugin-react` and the obsolete `@vitejs/plugin-react-refresh`; **the Vite config forces `process.env.NODE_ENV = "development"` and `__DEV__ = true` through `@rollup/plugin-replace`, so production builds ship the development React build** (`vite.config.js:15-20`). Alias `@` -> `src`. No dev proxy, no env files, no code splitting beyond `React.lazy` on a few routes (several pages are imported eagerly, `AppRouting.jsx:31-37`; mixed `@/pages/Parish` and `@/pages/parish` paths break on a case-sensitive file system).
- Tailwind 3 (`darkMode: "class"`, container 15 px gutter, palettes `primary, secondary, danger, black, warning, success, info` and brand colours `sandybrown*`, `bluewood*`, font Poppins), SCSS theme under `src/assets/scss` (`layout/`, `components/`, `custom/`, `utility/` incl. `_full-calender.scss`), an old compiled `app.min.css` (copied from a Dashcode template), Font Awesome from a CDN, Google font Poppins from a CDN. Page title "Catholic Manager", the header text "Administration System" (`header/index.jsx:84`).
- Scripts: only `dev`, `build`, `lint`, `preview`; **no test runner, no TypeScript, no Prettier**.
- Hosting: `public/web.config` (IIS SPA fallback rewrite, `X-Frame-Options: DENY`, `frame-ancestors 'none'`).
- Configuration: `public/wwwroot/configs/Config.jsx` exports `Config()` (axios `baseURL` of the API, JSON header), `SaintImageURL`, `ParishURL`, `DioceseURL` (auto-login URLs of the parish and diocese apps) and `SSOURL`: all hard-coded, no environment switch; a commented local URL line is the only alternative. `public/wwwroot/{Images,Attchments,Template}` hold the logo/favicon, a PDF "Actions.pdf" and an unrelated "SOP Clause Import.xlsx".

Application shell:
- `App.jsx`: one `ToastContainer` (top-right, 1.5 s auto close, limit 4, light theme); `index.jsx`: `BrowserRouter` + Redux `Provider`; no error boundary, no Suspense around the whole app.
- Routes: login at `/`, everything else under `Layout`. No auth guard (section 1). 404 page exists (`pages/404.jsx`) and `pages/NoAccess.jsx`.
- `layout/Layout.jsx`: header + vertical sidebar (hidden under 1280 px, replaced by `MobileMenu` drawer) + content wrapper + `Settings` drawer + footer (`MobileFooter` under 768 px). Content width `full` or `boxed`, menu type `vertical` or `horizontal`, sidebar collapsed or hover-expanded (72 px / 260 px).
- Header (`layout/partials/header/index.jsx`): collapse arrow, mobile logo and burger, a static `<h5>Administration System</h5>`, dark-mode switch (`SwitchDark`), profile dropdown (image from `{apiBase}/AcutisUsers/Profile/{imagePath}`, name, "Profile" -> `/user-profile`, "Sign out" -> `handleLogout`). Commented out: language, monochrome, messages, notifications, search modal.
- Sidebar (`sidebar/index.jsx`, `Navmenu.jsx`): menu = `GetMenuList` (decrypted localStorage `acutisMenuList`), accordion groups with Font Awesome class icons (`item.icon`), active-item detection by path, sets `document.title = "OptionC_CMS | <path>"`.
- Theme state (`configs/themeConfig.js`, `configs/themeReducer.js`): `isRTL`, `darkMode`, `semiDarkMode`, `skin` (`default` / `bordered`), `contentWidth`, `type` (vertical/horizontal), `navBarType` (sticky/floating/static/hidden), `footerType`, `isMonochrome`, `menu.isCollapsed/isHidden`, `mobileMenu`, `customizer`. Persisted in localStorage keys `darkMode`, `sidebarCollapsed`, `semiDarkMode`, `direction`, `skin`, `type`, `monochrome`. Defaults: LTR, light, vertical, sticky, `default` skin, full width. Visible user controls in the shipped UI: **dark-mode switch, collapse arrow, the theme customizer drawer (its gear button is mounted by `Layout`: skin, theme, semi-dark, RTL, content width, menu layout, menu close)**.
- Hooks (`FE/hooks`, 17 files): `useDarkMode`, `useRtl`, `useSkin`, `useSemiDark`, `useMonoChrome`, `useSidebar`, `useMenulayout`, `useMenuHidden`, `useMobileMenu`, `useNavbarType`, `useFooterType`, `useContentWidth`, `useWidth` (breakpoints), all thin wrappers over `state.layout`; plus `useBaseApi` (API base URL), `useSignInUrl`, `useEncryption` (Base64 id helper, **not** encryption) and `useFormRequiredToast`.
- Auth plumbing (`configs/AxiosInstance.jsx`, `constant/Common.jsx`, `pages/auth/common/login-form.jsx:30-60`): after login the menu, user detail, image and token are each AES-encrypted with CryptoJS using a passphrase **hard-coded in the bundle** (`secretKey`, `Common.jsx:4`) and stored in localStorage keys `acutisMenuList`, `acutisUserDetail`, `acutisUserProfie`, `acutisToken`; the constants in `Common.jsx` read localStorage once at module load. The request interceptor sends **the stored value of `acutisToken`, i.e. the AES ciphertext, as the Bearer token** (`AxiosInstance.jsx:9-11`), so no request carries a valid JWT; the API works only because the controllers of this scope have no `[Authorize]`. The response interceptor unwraps `response.data`; on `403` it calls `localStorage.removeItem()` without an argument (a `TypeError`); on `401` it does nothing (the promise then resolves with `undefined`); a network error toasts "Network Error". Failed calls in the thunks are mostly caught with `console.error` and resolve to `undefined` (`LiturgyCalendarAction.js:19-22, 44-47`), so the page shows an empty list without any message.

Reusable component groups (`FE/components`, all MUI/Tailwind based, to be rebuilt on the shared components of the new app, F-6):

| Group | Contents | Used by the liturgy pages |
|---|---|---|
| `formControls/` | Textbox, Textarea, Dropdown/SelectDropdown/MultiSelectDropdown, CheckBox, Radio, Switch, PwdTextbox, InputMaskTextbox (react-imask), InputLabel, CommonButtons | Textbox, Textarea, InputLabel, Radio, Save/Cancel/Add buttons |
| `picker/` | DatePicker (react-datepicker), DateRangePicker, DatetimePicker, TimePicker, YearPicker (+ Ant Design scss) | DatePicker |
| `dataTable/` | `CommonDataTable` (MaterialReactTable v1, Excel export through exceljs with a title block "Acutis Portal", PDF through jsPDF + autotable, print), `BasicTable`, `DataTablePrintPdf`, `TableSkeleton` | CommonDataTable, TableSkeleton |
| `alert/` | `CustomToastMessage` (react-toastify wrapper), `AlertDialog` (sweetalert confirm), `Alert` | CustomToastMessage |
| `mui/` | `Buttons` (Add, Cancel, Delete, Save, Upload, Download, Import, Next, Pre, View, Filter), `Modalv2` (dialog) | Buttons, Modalv2 |
| `ui/`, `BasicCard`, `common/BasicCard`, `panel/` | cards and panels, `ui/Card` with header slot, Checkbox | Card, BasicCard |
| `uploader/`, `common/uploader/` | FileUpload, ImageUpload, MultipleImageUpload, SignatureUpload | FileUpload (import) |
| `loader/`, `indicator/`, `tab/`, `carousel/`, `textEditor/` (Jodit), `Accordion`, `Icon` (Iconify), `IconButtonWithTooltip`, `regex/` | misc | Loader, MandatoryIndicator, Accordion, IconButtonWithTooltip, regex |
| `layout/partials/{Table,widget}` (about 4,700 of the 6,100 layout lines) | Dashcode template tables, ApexCharts/Chart.js widgets, `CalendarView` widget, sliders | unused template code (several widgets import `@/constant/data` demo data) |

Dependencies that matter (`package.json`): react 18, react-router 6, Redux Toolkit 1.9, axios, MUI 5 + `material-react-table` 1.x, antd 5 (date pickers), formik + yup, FullCalendar 6, exceljs + file-saver + jspdf(+autotable) + `xlsx` (client-side export), crypto-js, react-toastify, dayjs + moment (both), headlessui, simplebar, react-collapse, react-datepicker + react-flatpickr (two date libraries), jodit-react, react-slick + swiper + slick-carousel (three carousels), apexcharts + react-chartjs-2, react-table 7 (old), sweetalert, `uuidv4`, `react-iframe`, `react-calendar`, `numeral`, `react-to-print`. The package metadata contains a production homepage URL and `start_url`.

Dependencies on hosts: login page and profile menu link to the SSO site and to the parish and diocese apps with a transfer id (`ParishURL`, `DioceseURL`, `SSOURL` in `Config.jsx`); not part of this scope (see the auth and the diocese/parish inventories).

---

## 9. Defects

### 9.1 Security
| Id | Where | Defect |
|---|---|---|
| S-1 | `LiturgyCalendarController.cs:26`, `CommonController.cs` | No `[Authorize]` (commented out in the liturgy controller). Anyone on the internet can list, create, edit and delete liturgy readings and call every common endpoint. The Swagger UI is enabled (`Program.cs:141-144`), which documents them. |
| S-2 | `AxiosInstance.jsx:9-11`, `login-form.jsx:55-59` | The frontend sends the AES-encrypted token instead of the JWT, so even endpoints that do require a token reject every call from this app; the working endpoints work only because they are open. |
| S-3 | `ImportReadingDataAsync` (`:185-211`) | Uploaded workbook stored under `wwwroot` (publicly served), file name and **extension from the client** (any extension, any content type), no size limit, never deleted. |
| S-4 | `:177-179, 147-149` | `UserId` taken from the query string (client-chosen) for the file name; no server-side user. Reading rows carry no creator. |
| S-5 | `CommonVariable.cs:43` | GemBox licence key committed as a constant (value not copied). |
| S-6 | `Common.jsx:4`, `login-form.jsx` | Session data "encrypted" with a passphrase that ships in the JavaScript bundle (obfuscation only); token, menu and user in localStorage (readable by any script on the origin). |
| S-7 | `SaintOftheDayView.jsx:73-78` | Saint `Details` HTML rendered unsanitised (`dangerouslySetInnerHTML`); XSS if the content store is edited by an untrusted party. |
| S-8 | `useFormRequiredToast.jsx`, `CustomToastMessage` | Toast bodies built with `dangerouslySetInnerHTML` from DOM label text and form error text. |
| S-9 | `ImportReadingDataAsync` | Import connects with the application's own SQL connection string through a second `SqlBulkCopy` connection and reads the workbook with OLE DB (parses an untrusted file with a native driver, no isolation). |
| S-10 | `useEncryption.js` | Ids "encrypted" with Base64 in URLs give no protection. |
| S-11 | `LitugyCalendarRepository.cs` | Repositories open connections with `using (_SQLServerHandler.Connection)` per call but `Save` (`:89-115`) never disposes the connection it opens. |
| S-12 | `ErrorLog` | Exceptions are written to a log file next to the binaries and then swallowed; the client gets `0`/`500` with no reason (information is lost rather than leaked). |
| S-13 | all pages | No route guard and no rights check on any page (`PrivateRoutes.jsx` is dead); the menu is the only gate and the API does not check rights either. |
| S-14 | `MobileMenu.jsx:4` | Mobile/horizontal menu uses the static template menu (`menuItems.js`), not the user's rights menu. |

### 9.2 Functional
| Id | Where | Defect |
|---|---|---|
| F-1 | `ImportReadingDataAsync:274-277` | The failure block is not an `else`; the endpoint returns "Failed" even after rows were loaded. |
| F-2 | whole import | Staging table is never read; no validation step, no commit step, no endpoint for steps 3 and 4; wizard references undefined variables and components (`ImportReading.jsx:91-336`). The import cannot produce a reading. |
| F-3 | `AddLiturgyCalendarReading.jsx:42, 99-115` | Edit mode: wrong route parameter name, wrong slice, no fetch; edit page never shows the record. |
| F-4 | `AddLiturgyCalendarReading.jsx:117-130` | After save: reacts to the user-details slice; navigates to `/user-details`; duplicate-date message never shown. |
| F-5 | `index.jsx:49-64`, `EditEventModal.jsx:38-42` | Grid Edit/Delete are stubs; the popup has no Edit button; delete is never callable (the API exists). |
| F-6 | `AddLiturgyCalendarReading.jsx:154` | `maxDate = today`: future readings cannot be entered. |
| F-7 | `AddLiturgyCalendarReading.jsx:170` | Title restricted to letters and spaces and 50 characters. |
| F-8 | `ManageLiturgyCalendarDetails` ActionId 1 | Update path has no duplicate-date check (two readings can share a date after an edit), no `IsDeleted` check, no audit columns; delete always answers 200. |
| F-9 | `ManageLiturgyCalendarDetails` ActionId 1 | The insert path stamps no `CreatedBy/CreatedDate`; `IsActive` is set to 1 here but the unused `ManageLiturgyCalendar` sets 0. |
| F-10 | `LiturgyCalendarService.cs:111-115` | A duplicate date returns the text "Asset name already Exist" (message copied from the asset feature; `ReadingTitleExist` "Reading Title already exists" exists in the catalog but is not used and says "title"). |
| F-11 | `LiturgyCalendarService.cs:88-89`, `:81-92` | Delete: null dereference in the `else` branch, success reported regardless of what the proc did. |
| F-12 | `LitugyCalendarRepository.cs:63-68` | Calendar-view repository builds parameters and does not pass them. |
| F-13 | `LitugyCalendarRepository.cs:136-160` | `SaveWorkshipServiceDetailsAsync` (worship service save) lives in the liturgy repository (misplaced code). |
| F-14 | `index.jsx` / `ViewCalendarDetails.jsx` | Whole table loaded every time and twice in the calendar view; grid sorts the `MM/dd/yyyy` text column as text; calendar always starts on the current month with all events, not a date window. |
| F-15 | `EditEventModal.jsx:60-129` | Empty blocks shown for `NULL` values; title "undefined"; line breaks lost; Day of Special not shown. |
| F-16 | `ManageLiturgyCalendarDetailsForCalendarView` | Saints of 29 February produce an invalid event date in non-leap years; `IsDelete`/`RemovalDate` ignored; unused by the UI. |
| F-17 | `GetCHMSSaintofTheDay` @0 | More than one saint on four month-days and no `ORDER BY`: "the" saint is arbitrary. |
| F-18 | `SaintOftheDayView.jsx:112` | Cancel goes to `/dashboard` (route is `acutis-main-dashboard`); no route for the page; empty `imagePath` builds a broken URL. |
| F-19 | `CommonRepository.cs:200` | `SaintID` typed `Int16`. |
| F-20 | `LitugyCalendarRepository.cs:34, 63, 95, 120, 165` | Magic ActionId numbers (1, 2, 3, 4), no enum. |
| F-21 | Save | Dates travel as `MM-DD-YYYY` text and are converted by the server session settings; `smalldatetime` loses seconds and stops at 2079. |
| F-22 | text columns | `varchar` (not Unicode) for liturgical text and no length limits server side (the page limits 500, the column does not). |
| F-23 | `LiturgyCalendarReducer.js:39-84, 35` | Dead reducers on a missing `calendarEvents`; `clearToast` sets the list to `""`. |
| F-24 | `AxiosInstance.jsx:41-49` | 401 and 403 handling is incomplete (see section 8). |
| F-25 | `LiturgyCalendarAction.js` | Thunks swallow errors (`catch(console.error)`), so the store receives `undefined` and the page shows an empty list silently; `GetSaintDetails` does not unwrap errors. |
| F-26 | housekeeping | `debugger` statements (`index.jsx:44`, `ViewCalendarDetails.jsx`, `AddLiturgyCalendarReading.jsx:78`, `EditEventModal.jsx:39`, thunks), `console.log`, copy-paste names ("Activities", "Staff", "Reading" template wording), import names that do not exist (`@/components/ui/Radio`). |
| F-27 | `vite.config.js:15-20` | Production build forced into the development React build. |

---

## 10. Decisions to take

| Id | Question | Recommendation |
|---|---|---|
| D-C1 | Where does the liturgy reading table live? Rule 0.25: shared objects in `dbo`, others in the service schema. Does another service (Parish daily reading, public apps) need to read the readings? | Create `ParishAcutis.LiturgyReading` (the Acutis portal is the only writer); move to `dbo` only if the Parish service later reads it. Start empty (0 legacy rows). |
| D-C2 | One reading per day only (legacy rule: duplicate date refused on insert)? Liturgically one day can have several celebrations (feast + weekday). | Keep the legacy rule (unique `LiturgyDate` among non-deleted rows, filtered unique index) and apply it to update too; ask the owner whether a second row per date (with a `Celebration` column) is wanted. |
| D-C3 | Saint of the day: the data lives in the other database `optionccom` and is edited by another application. | Defer the write side. For the read side choose: (a) a read-only cross-database view, (b) a one-time copy into `ParishAcutis.Saint`, `SaintQuestion`, `SaintLink` (370 / 1,785 / 372 rows) with a seed script, (c) drop. The Acutis portal today has no saint list page, only a detail view with no route: recommend (b) only if the owner wants the page, otherwise Drop. |
| D-C4 | Excel import: finish it or drop it? | Rebuild as a real two-step flow on the shared BSoft.XlsxForge helper: validate (header, required cells, date parsing, lengths, duplicates inside the file and against the table, per-row error list) then commit in one transaction; no staging table, no OLE DB, no GemBox, no files kept. Decide the import rule for an existing date: skip, overwrite or reject. |
| D-C5 | Template workbook: regenerate with data validation and an instructions sheet; ship from the service (generated in memory) rather than a static file in `wwwroot`. | Generate on request. Keep the nine columns and the `*` convention. |
| D-C6 | Future dates in the add form. | Remove the `maxDate`; allow any date (and validate year range server side). |
| D-C7 | Title character restriction and limits. | Drop `LettersOnly`; Title 1-500 characters (column length), readings as `nvarchar(max)` with a sane upper bound (for example 8,000) and multi-line text kept. |
| D-C8 | Mandatory set. | Keep Date, Title, First Reading, Alleluia, Gospel (the page and the template agree); the server validates the same set (rule: server authoritative). Note that Alleluia is empty in some liturgical days (Lent): confirm with the owner whether it may be optional. |
| D-C9 | Calendar vs grid. | Keep both (the legacy has both). Calendar loads by visible date window; grid is server-paged, sorted and searched. |
| D-C10 | Delete semantics and rights. | Soft delete with confirmation dialog; permissions from the rights model decided in the auth inventory (the feature has no rights today). Read Only users see calendar and grid only. |
| D-C11 | Support data: reuse `dbo.Country` / `dbo.State` of the new database (the legacy `States_Full` only covers 2 countries) and drop `GetMissionParishByparishId`, `GetCommunitiesById`, `GetStateDetails`, `GetParishBydioceseId`, the duplicated mailing-state thunk. | Reuse the existing lookups; re-create the others only when a phase page needs them. |
| D-C12 | Shell features: dark mode, RTL, skin, semi-dark, monochrome, footer type, navbar type, content width, horizontal menu. | See the table in section 11.3; recommendation is to keep only what the shared app (`parish-acutis/src/app`) already has (theme store with dark mode and a collapsible side menu) and mark the rest `Dropped`. |
| D-C13 | Saint HTML content. | If the page is kept, sanitise on the server (allow-list) and render the sanitised string only. |

---

## 11. Optimisation notes for the new structure

### 11.1 Database
- One table `ParishAcutis.LiturgyReading` with `LiturgyId int IDENTITY` primary key (`PK_`), `LiturgyDate date NOT NULL` (not `smalldatetime`: no time part, range 0001-9999), a **filtered unique index** `UX_LiturgyReading_LiturgyDate (LiturgyDate) WHERE IsDeleted = 0` (replaces the racy `IF NOT EXISTS` check and doubles as the calendar's range index), `LiturgyTitle nvarchar(500) NOT NULL`, `FirstReading`, `Alleluia`, `Gospel nvarchar(max) NOT NULL`, `Psalms`, `SecondReading`, `DayOfSpecial`, `Notes nvarchar(max) NULL`, `IsDeleted bit NOT NULL DEFAULT 0`, audit `CreatedBy, CreatedAt, UpdatedBy, UpdatedAt` stamped from `UserContextData`. Drop `IsActive` (it was never read), `CalendarId`, `ParishId`, `Obligation`, `BibleVerses`.
- One `ParishAcutis.usp_LiturgyReading_Manage` with ordered ActionIds (1 insert, 2 update, 3 delete, 4 get by id, 5 paged list, 6 calendar window) with `@FromDate/@ToDate` typed `date` (no `varchar` dates, no `FORMAT()`; format in the API), THROW/typed failure for duplicate date, `SET XACT_ABORT ON` and transaction where more than one statement runs; and `usp_LiturgyReading_Import` taking a table-valued parameter (`READONLY` type) for the commit: one set-based `MERGE`/`INSERT ... SELECT` with duplicate and error handling (replaces OLE DB, `SqlBulkCopy`, staging table, the `^`-delimited `WHILE` loop of `ImportLiturgyCalendar`).
- Paged list (page, size, sort whitelist with unique tie-breaker `LiturgyId`, search on title by prefix `LIKE`, total count in the same call, backend 0.28). Calendar window query on the unique index (`WHERE LiturgyDate >= @From AND LiturgyDate < @To AND IsDeleted = 0`), only the columns the calendar needs (id, date, title); the detail popup fetches one reading by id instead of shipping all nine long columns for every event (the legacy list sends all readings with all text, unpaged).
- Realistic volume: one row per day = about 365 rows per liturgical year per cycle (A/B/C readings, Sunday and weekday cycles) so a few thousand rows over several years; the plan check on 100,000 rolled-back rows is still the gate.
- Saints (only if D-C3 = copy): `ParishAcutis.Saint` (`SaintId`, `Title nvarchar(100)`, `ImagePath`, `Lived`, `Summary`, `Details nvarchar(max)`, `MemberSchools`, `FeastMonth tinyint`, `FeastDay tinyint`, `IsDeleted`) with an index on `(FeastMonth, FeastDay)` instead of `MONTH()/DAY()` over `PostDate` (non-SARGable today), questions and links with a foreign key and an index on `SaintId`; resolve the four duplicate month-days with an explicit order column; never project onto a year in SQL (let the client place the feast day in the shown year, handle 29 February).

### 11.2 Backend
- One controller `LiturgyReadingController` in ParishAcutis (not in a "Parish/WorshipSchedule" area), `[Authorize]`, endpoints under `api/v1/LiturgyReading/...`: `List` (paged), `Calendar?from=&to=`, `Get?id=`, `Save`, `Update`, `Delete?id=`, `ImportValidate` (multipart), `ImportCommit`, `Template`. FluentValidation for every body (required Date/Title/First Reading/Alleluia/Gospel, lengths, date range); explicit `StatusCode` + `StatusMessage` from the service catalog ("Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", and a Title Case duplicate message such as "A Reading Already Exists For This Date."). Audit user from `UserContextData`, never from the request (no `UserId` query parameter).
- Excel: shared XlsxForge helper (decision D11): template generated in memory, import read from the request stream (no file written, no `wwwroot`, no OLE DB, no GemBox, no committed licence key); size and row limits; extension and signature check; per-row errors returned in a typed list (row number, column, message) so the validation step 3 can show them.
- Remove the by-hand `ErrorLog` swallowing: a single `try/catch` in the service logs through `AppLogger` and returns the catalog failure message; repositories do not catch. ActionIds from `DefaultNumber`, no literals.
- Common lookups: reuse the existing country/state endpoints; nothing else of section 7 is needed for this phase.
- Saint (if kept): one `GetSaint?id=` and one `GetSaintOfTheDay` (server chooses by date, deterministic), HTML sanitised in the service.

### 11.3 Frontend (`Source/Frontend/parish-acutis`)
- Pages: `LiturgyReadingsPage` (calendar/grid switch kept, default calendar), `LiturgyReadingFormPage` (add and edit by `:id`, loads with a query, saves with a mutation, success toast = API `statusMessage` with page title "Liturgy Reading Details"), `LiturgyReadingImportPage` (stepper: Download Template, Upload, Validate (error grid), Save), optional saint detail page. Routes under the app's route table, protected by `RequireAuth` and the feature-access hook (`useFeatureAccess`) that already exist in `src/app`.
- Grid: shared `DataTable` with the `server` prop (page, sort, debounce search), columns Date, Title, First Reading, Gospel plus Edit and Delete row actions that really work (confirm dialog, then the API message toast); the legacy client-side Excel/PDF/print export is replaced by the shared `exportCsv` (export of the full filtered set goes through a server endpoint if needed).
- Calendar: FullCalendar month grid only, with `dayGridPlugin` and `interactionPlugin` (drop `timegrid` and `list`), events loaded by the visible range (`datesSet` -> `Calendar?from&to`), click opens a read-only popup with an explicit Edit button (legacy bug F-5) fetching the reading by id; keep `dayMaxEvents=2`, weekends on, today/prev/next; Title Case labels (F-12): "Liturgy Calendar", "Liturgy Reading Details", "First Reading", "Second Reading", "Day Of Special".
- Form: react-hook-form + zod mirroring the validator (no `maxDate`, no `LettersOnly`), plain textareas that keep line breaks, date as ISO `yyyy-MM-dd`.
- Do not port: Redux, Formik, Yup, CryptoJS, `useEncryption`, `GetUserList`/localStorage user, `useFormRequiredToast`, `CommonDataTable` (MaterialReactTable, exceljs, jsPDF), sweetalert, antd, moment, react-datepicker + react-flatpickr, slick + swiper + slick-carousel, apexcharts/chart.js widgets, `react-table` v7, `react-iframe`, `numeral`, `uuidv4`, `xlsx`, `jodit-react`, the 4,700 lines of unused template widgets and tables, `public/wwwroot/Template/SOP Clause Import.xlsx`, `Actions.pdf`.
- Shell parity decisions (legacy behaviour -> new app):

| Legacy shell feature | Source | Decision |
|---|---|---|
| Dark mode switch (header) | `SwitchDark`, `themeReducer.darkMode` | Keep (the new `themeStore` already has it) |
| Collapsible sidebar (72/260 px), hover expand, mobile drawer | `Sidebar`, `MobileMenu` | Keep (new `AppLayout`/`nav` has the equivalent) |
| Menu from the signed-in user's rights | `GetMenuList` (login response) | Keep, from the new rights model (`useFeatureAccess`, `navTree`); never from localStorage |
| Profile dropdown with picture, name, "Profile", "Sign out" | `Profile.jsx` | Keep (picture through an authenticated endpoint, not a public folder) |
| RTL | `Rtl`, `useRtl` | Drop (default LTR, no RTL language) |
| Skin default/bordered, semi-dark, monochrome | `useSkin`, `useSemiDark`, `useMonoChrome` | Drop |
| Content width full/boxed, horizontal menu, navbar type (sticky/floating/static/hidden), footer type, menu hidden | settings drawer | Drop (fixed sticky header, vertical menu, static footer) |
| Theme customizer drawer | `layout/partials/settings` | Drop |
| Header search modal, messages, notifications, language switch | commented out in `header/index.jsx` | Drop (were already disabled) |
| Mobile footer | `MobileFooter` | Drop unless the owner wants it |
| Document title `OptionC_CMS | <path>` | Replace with the page title (Title Case) |
| Toast container (top-right, 1.5 s, limit 4) | `App.jsx` | Use the shared `notify` |
| Static template menu for mobile/horizontal | `menuItems.js` | Drop |
| Production build forced to development mode | `vite.config.js` | Do not reproduce |

### 11.4 Cross-cutting
- Legacy data: nothing to migrate for the readings (0 rows in all three look-alike tables and in staging). Saints (370 / 1,785 / 372) only if D-C3 says copy. Countries (233) and states are already in the new database as `dbo.Country` / `dbo.State` (verify before re-seeding; the legacy `States_Full` holds just 69 rows for 2 countries).
- Unit tests to write with the code (mirrored folders): validator (required, lengths, date range), service (duplicate date, not found on update/delete, success texts), controller (anonymous refused, Read Only refused for write endpoints), import service (header mismatch, bad date, missing required cell, duplicate inside file, duplicate against table, 150+ rows), and frontend schema/service tests in mock mode.
- Open questions for the owner are D-C1 to D-C4, D-C8 and D-C3 (they change the design); the rest follow the default rules of the migration skill (copy rule, fix defect, rebuild markup).

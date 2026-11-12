# B. Old Acutis admin portal: dioceses, parishes, data acquisition

Read-only inventory of the legacy "Acutis" admin portal (group B: Diocese, Parish, Data Acquisition) for the migration to Catholic Connect (service ParishAcutis).

- Frontend: `D:\Project\OptionC_CHMS\Frontend\optionc-acutis\src` (written below as `FE/`)
- Backend: `D:\Project\OptionC_CHMS\Backend\OptionC_CHMS` (written below as `BE/`)
- Procedure texts: only `dbo.UpdateEdvStatusAndImportUser` is in `D:\Project\OptionC_CHMS\Scripts\optionccom_chms\new` (`20261105_02_dbo.UpdateEdvStatusAndImportUser.sql`; the deployed definition read from the database is identical in behaviour). Every other procedure, trigger, column list, index list and row count below was read from the legacy database `optionccom_chms` with read-only queries (`OBJECT_DEFINITION`, `sys.columns`, `sys.indexes`, `sys.triggers`, `COUNT`). Setting names only: `ConnectionStrings:ConnString` (legacy), `JWTSetting:SecurityKey`. No secret value is copied here.
- Row counts and sample facts were taken on the day of the analysis (see section 8 for the figures). No personal data was read or recorded.
- Out of scope (other groups): Acutis sign-in, user rights, Acutis user details, liturgy calendar. They are mentioned only where a page of this group calls them.

Conventions used below: **client X** means the browser sends X (read from the decrypted `acutisUserDetail` in localStorage, key held in the bundle as the constant `secretKey`, `FE/constant/Common.jsx:4`). Defects are numbered **S-n** (security), **F-n** (functional) and **P-n** (performance / data); decisions to take are **DEC-n**.

---

## 0. Summary of what the scope contains

| Area | Pages (routes) | API calls | Procedures | Legacy tables written |
|---|---|---|---|---|
| Diocese | View `/diocese-details`, Add/Edit `/add-diocese-details/:dioceseId`, Users `/diocese-users/:id` | 7 | 6 | `dbo.Diocese`, `dbo.UserDetails`, `Diocese.DioceseSetting`, `Diocese.ModuleRights`, `dbo.DioceseClosedHistory`, `acutis.LoginTransfer` |
| Parish | View `/parish-details`, Add `/add-parish-details`, Edit `/edit-parish-details/:parishId`, Users `/parish-users/:id`, EDV Access (modal, no route) | 6 (+ shared sign-in) | 5 | `dbo.ParishDetails`, `dbo.Organizations`, `dbo.UserDetails`, `dbo.UserRoleXref`, `Parish.ModuleRights`, `dbo.ImportSettings`, `acutis.LoginTransfer`, and in other databases (EDV) |
| Data Acquisition | `/data-acquisition` (tree + grid + modal) | 4 | 4 | `dbo.Roles`, `dbo.Countries`, `dbo.States_Full` |

Routes are declared in `FE/appRoutes/AppRouting/AppRouting.jsx:65-84`. The menu entries come from the server (`acutis.ModuleFeatures`: 3 Diocese `diocese-details`, 4 Parish `parish-details`, 6 Data Acquisition `data-acquisition`, rights in `acutis.ModuleRights`); the routes themselves are not guarded (`FE/appRoutes/privateroutes/PrivateRoutes.jsx` refers to the undefined variables `isAuthenticated` / `userinfo` and is not used by the router), so the menu is the only gate in the browser.

**The most important fact: none of the controllers of this scope (`DioceseInfoController`, `ParishInfoController`, `DataAcquisitionController`, `ExternalAPIController`) carries `[Authorize]`, and `Program.cs` has no global authorization filter or fallback policy (`BE/CHMS.API/Program.cs:14-16,159-161`; the only `[Authorize]` attributes in the API are on Diocese/Parish portal controllers, never in `Areas/Acutis`). Every endpoint below is callable anonymously.** See S-1.

---

## 1. API endpoint table (every call of the scope)

Base: `{API}/api/{Controller}/{Action}` (`CHMSController.Property.APIController = "api/[controller]/[action]"`, `BE/CHMS.Framework/CHMSController.cs:19`). All answer `200 OK` with the `ResultArgs { StatusCode, StatusMessage, ResultData, ReturnValue }` envelope (`BE/CHMS.Models/ResultArgs.cs`); the real outcome is in `StatusCode`. Auth column: legacy attribute (all anonymous).

| # | Verb and route | Called by (FE) | Request | Controller (line) -> service (line) -> repository (line) -> procedure | Result |
|---|---|---|---|---|---|
| 1 | GET `DioceseInfo/GetAllDioceseDetailsAsync` | `ViewDiocese` (`redux/diocese/action/dioceseAction.js:3`) | none | `DioceseInfoController.cs:40-54` -> `AcutisService.cs:76-100` -> `AcutisRepository.cs:65-77` -> `[Acutis].[GetAllDiocesesDetails]` (no parameter) | list `DioceseResult[]` |
| 2 | GET `DioceseInfo/GetDioceseDetailsByIdAsync?dioceseId=` | `AddDiocese` | `dioceseId` | `DioceseInfoController.cs:56-70` -> `AcutisService.cs:102-126` -> `AcutisRepository.cs:79-93` -> `[Acutis].[GetAllDiocesesDetails] @DioceseID` | one `DioceseInfo` with the admin user, **plaintext password** |
| 3 | GET `Diocese/GetDioceseDetailPageData?DioceseId=` (Diocese-portal controller, `BE/CHMS.API/Areas/Diocese/DioceseProfile/DioceseController.cs:49-54`) | `AddDiocese` (`dioceseAction.js:44`) | `DioceseId` (0 on add) | `DioceseService` -> `DioceseRepository.cs:50-75` -> `[Diocese].[GetDioceseSupportData]` | five lists, only `objState` and `objCountry` are used |
| 4 | POST `DioceseInfo/SaveAcutisDioceseDetailAsync` (multipart/form-data) | `AddDioceseForm` | `DioceseInfo` form (see 3.2) | `DioceseInfoController.cs:77-115` -> `AcutisService.cs:128-160` -> `AcutisRepository.cs:95-141` -> `[acutis].[SaveDioceseInfo]` | `200` saved, `-99` code exists, `-97` e-mail exists, else `500` |
| 5 | DELETE `DioceseInfo/DeleteDioceseDetailsAsync?dioceseId=&acutisUserId=` | `ViewDiocese` | both from the client | `DioceseInfoController.cs:117-131` -> `AcutisService.cs:267-283` -> `AcutisRepository.cs:252-267` -> `[acutis].[DeleteDioceseDetails]` | `200` / `500` (proc returns 200 or 404) |
| 6 | POST `DioceseInfo/GetDioceseAndParishUsersList` body `{actionid, paramid}` | `DioceseUsers` (1), `ParishUsers` (2) (`ParishAction.js:150`) | `DioceseParishUsersDTO` | `DioceseInfoController.cs:151-165` -> `AcutisService.cs:573-597` -> `AcutisRepository.cs:460-475` -> `[dbo].[GetDioceseAndParishUsersData]` | `{ usersList[] }` with **plaintext passwords** |
| 7 | GET `ParishInfo/GetLoginTransferID?UserId=` | sign-in buttons of `ViewDiocese`, `ViewParishDetails`, `DioceseUsers`, `ParishUsers` | any user id | `ParishInfoController.cs:55-69` -> `AcutisService.cs:164-188` -> `AcutisRepository.cs:149-163` -> `[Acutis].[InsertLoginTransfer]` | a GUID string |
| 8 | GET `ParishInfo/GetAllParishDetails` | `ViewParishDetails` (`ParishAction.js:6`) | none | `ParishInfoController.cs:35-49` -> `AcutisService.cs:42-66` -> `AcutisRepository.cs:32-55` -> `[Acutis].[GetAllParishDetails] @ActionId=1` | `{ objGetAllParishDetailslist[] }` |
| 9 | GET `ParishInfo/GetDropdown` | `AddParishDetails` | none | `ParishInfoController.cs:71-85` -> `AcutisService.cs:190-214` -> `AcutisRepository.cs:165-189` -> `[Acutis].[GetAllParishDetails] @ActionId=2` | `{ objDioceselist, objStatelist, objCountrylist }` |
| 10 | GET `ParishInfo/GetParishDetailsById?parishId=` | `AddParishDetails` (edit) | `parishId` | `ParishInfoController.cs:146-160` -> `AcutisService.cs:529-545` -> `AcutisRepository.cs:418-441` -> `[acutis].[FetchParishDetails]` | `{ getParishdetails[], getUserdetails[] }` (password in clear) |
| 11 | POST `ParishInfo/SaveParishSetup` (multipart/form-data) | `AddParishDetails` | `ParishSetupDTO` form (see 3.5) | `ParishInfoController.cs:88-127` -> `AcutisService.cs:216-247` -> `AcutisRepository.cs:191-232` -> `[acutis].[SaveParishSetupDetails] @ActionId=1`; then, if a logo came: `AcutisService.cs:249-265` -> `AcutisRepository.cs:234-250` -> same proc `@ActionId=2` | parish id (>0) in `ResultData` and `200`; `203` code exists; `-99` parish e-mail exists; `-97` user e-mail exists; `500` |
| 12 | DELETE `Parish/DeleteParishDetailbyId?ParishId=&LoginUserId=` (Diocese-portal `ParishController.cs:224-238`) | `ViewParishDetails` (`ParishAction.js:72`) | both from the client | `ParishService.cs:178-198` -> `ParishRepository.cs:264-287` -> `[Diocese].[GetParishDetails] @ActionId=3` | `200`, `203` referred, `500` |
| 13 | POST `ExternalAPI/UpdateEdvStatusAndImportUser` (Parish-area controller, `BE/CHMS.API/Areas/Parish/ApiProvider/ExternalAPIController.cs:64-69`) | `EdvAccessModal` (`ParishAction.js:127`) | `{OrgId, IsEMSAccess, IsDMSAccess, IsVMSAccess, IsUpdate}` (`EDVStatusDTO`, `BE/CHMS.Models/Output/ExternalAPIResult.cs:24`) | `ExternalAPIService.cs:57-75` -> `ExternalAPIRepository.cs:53-76` -> `[dbo].[UpdateEdvStatusAndImportUser]` | `200` and the proc scalar (200), or `500` "Unable to update the information." |
| 14 | GET `DataAcquisition/GetSupportData?SupportDataId=` | `ViewDataAcquisition` (`DataAcquisitionAction.js:5`) | 1 Diocese Role, 2 Parish Role, 3 Country, 4 State | `DataAcquisitionController.cs:30-35` -> `AcutisService.cs:287-303` -> `AcutisRepository.cs:271-299` -> `[acutis].[GetSupportData]` | `{ dataAcquisitionDTOlist[], countryDTOlist[] (type 4 only) }` |
| 15 | GET `DataAcquisition/GetSupportDataById?SupportDataId=&Id=` | `AddDataAcquisition` | both | `DataAcquisitionController.cs:41-46` -> `AcutisService.cs:305-321` -> `AcutisRepository.cs:301-320` -> `[acutis].[GetSupportDataById]` | one `DataAcquisitionDTO` |
| 16 | POST `DataAcquisition/SaveandUpdateSupportData` JSON | `AddDataAcquisition` | `{supportdataId, id, name, countryID}` | `DataAcquisitionController.cs:53-58` -> `AcutisService.cs:323-342` -> `AcutisRepository.cs:322-343` -> `[acutis].[SaveandUpdateSupportData]` | `200`, `-99` exists, `500` |
| 17 | DELETE `DataAcquisition/DeleteSupportData?SupportDataId=&Id=` | `ViewDataAcquisition` | both | `DataAcquisitionController.cs:65-70` -> `AcutisService.cs:344-363` -> `AcutisRepository.cs:345-361` -> `[acutis].[DeleteSupportData]` | `200`, `500` (the `203` branch is dead, see F-30) |

Endpoints that exist in the scope's controllers but are **not called by any Acutis page** (dead): `GET DioceseInfo/GetDioceseUsersList?dioceseid=` (`DioceseInfoController.cs:135-149`, action method `GetDioceseList`, `AcutisService.cs:547-571`, `AcutisRepository.cs:443-458`, `[dbo].[GetDioceseUsersData]`, which hard-codes the database name `[optionccom_chms]`); the Redux thunks `GetDefaultDetailsById` (`Parish/GetDioceseDetailsbyId`), `GetParisDetailsById` (`Parish/GetParishDetailbyId`) and `GetParishDetails` error handling are declared in `ParishAction.js` but never dispatched by a page. `ParishInfo/...` has no other action. `[acutis].[FetchPastorDropdown]` (`StroredProc.ActuisSP.GetDropdowndetails`) is declared and unused.

A search of the other two legacy frontends (`optionc-diocese`, `optionc-parish`) shows they call their own `DataAcquisition` controllers (Diocese area), not the Acutis ones.

---

## 2. Shared components used by the pages (only what they do)

| Component (`FE/components/...`) | Used by | What it does |
|---|---|---|
| `BasicCard` | all pages | page card with title and a header slot for the Add button |
| `dataTable/CommonDataTable` (material-react-table, 630 lines) | all grids | **client-side** table: whole list loaded, paging 25 (`:483`), global search, column filters, pinning, export to Excel (exceljs) and PDF (jspdf), print. Export of `ViewDataAcquisition` disabled (`disableExport`). `TableSkeleton` is the lazy-load fallback |
| `formControls/Textbox, InputLabel, SelectDropdown, InputMaskTextbox (react-imask), PwdTextbox, Switch, CommonButtons (Save/Cancel/Add), IconButtonWithTooltip` | forms and grids | Formik-bound inputs; `InputLabel isMandatory` draws the red star; masks `(000) 000-0000` and `00000-0000` |
| `picker/DatePicker` | Diocese and Parish forms | antd date picker, `maxDate` today |
| `uploader/ImageUpload` | Diocese logo, Parish image | file picker, PNG/JPEG/JPG only, 1024 KB maximum (`ImageUpload.jsx:44-45`), preview; a URL string in the form value means "existing image" |
| `panel/BasicPanel`, `panel/DataAcquistionPanel`, `indicator/MandatoryIndicator` | forms | panel with title, tree container, "* mandatory" note |
| `alert/AlertDialog`, `alert/CustomToastMessage` (react-toastify) | delete confirmation, messages | confirm "Are you sure to delete this record?" |
| `BasicModal`, `mui/Modalv2` | Data Acquisition modal, EDV modal | dialogs |
| `regex/regex` `LettersOnly` (letters and spaces), `NumbersOnly` | key filters (key press only; paste bypasses) | |
| hooks `useEncryption` (`btoa`/`atob` of the id, **not encryption**), `useBaseApi` (API host minus `/api/`, for image URLs), `useSignInUrl` (`ParishURL`, `DioceseURL`, `SSOURL` from `public/wwwroot/configs/Config.jsx`), `useFormRequiredToast` | forms | the hook runs Formik submit and shows "`<label>` is required." for every error, including errors that are not "required" (pattern, e-mail, match) |

State is Redux Toolkit: slices `diocese` (`redux/diocese/reducer/dioceseReducer.js`), `parish` (`ParishSlice.js`), `DataAcquisition` (`DataAcquisitionReducer.js`). Axios instance `FE/configs/AxiosInstance.js` adds `Authorization: Bearer <acutisToken>` and returns `response.data`; 401 is ignored (commented out), 403 calls `localStorage.removeItem()` with no argument (no effect).

---

## 3. Pages

### 3.1 Diocese list - `/diocese-details` (`FE/pages/diocese/ViewDiocese.jsx`)

- Title "Diocese Details"; header button "Add Diocese" -> `/add-diocese-details/<btoa(0)>`.
- Grid (all columns from `GetAllDioceseDetailsAsync`, `DioceseResult`):

| Column | Field | Notes |
|---|---|---|
| (actions, pinned left, 90 px) | `signIn` | Edit (`/add-diocese-details/<btoa(id)>`), Delete (disabled when `isReferred`), Sign-In |
| Id | `dioCode` | pinned |
| Diocese Name | `dioName` | pinned, link to `/diocese-users/<btoa(id)>` |
| Start Date | `startedDate` | `MM/dd/yyyy` text from SQL |
| Establishment Date | `establishedData` | `MM/dd/yyyy` |
| Mobile | `dioMobile` | |
| Address | `dioAddress1` | `Address1, Address2, City` built in SQL |

- Actions:
  - Edit: navigates. Delete: confirm dialog, then `DELETE DioceseInfo/DeleteDioceseDetailsAsync {dioceseId, acutisUserId: GetUserList.userId}` (client user id).
  - Sign-In: `GetLoginTransfer(row.bishopId)` (the diocese administrator user id, column `Diocese.IsAdmin`) -> receives a GUID -> `window.open("{SSOURL}diocese-auto-login?token=<guid>", "_blank")` (`ViewDiocese.jsx:137-146`); the Diocese portal then exchanges the GUID (see the Diocese Portal inventory D, section 1.3).
- Toasts: "Deleted successfully" (200), "Something went wrong" (500). Nothing for a status 0 (service exception) or 404.
- Defects on the page: `console.log(diocese)` (`:162`) writes the list to the console; the list effect depends on `success` and `deleteSuccess.statusCode`, so the list is requested twice after a delete (once because the delete result changed, once because the pending reducer clears it); `GetAllDioceseDetailsAsnyc` thunk is declared `async (thunkAPI)` so its `rejectWithValue` is called on the argument (undefined) and throws on any error (`dioceseAction.js:3-21`); the same pattern exists in `GetParishDetails`, `GetDropdownAsnyc`, `GetDefaultDetailsById`.

### 3.2 Diocese add / edit - `/add-diocese-details/:dioceseId` (`AddDiocese.jsx`, `AddDioceseForm.jsx`)

Title "Diocese Details". `:dioceseId` is `btoa(id)`; `decryptId` returns `null` for `0` (new). On load: `GET Diocese/GetDioceseDetailPageData` (states, countries) and, when id > 0, `GET DioceseInfo/GetDioceseDetailsByIdAsync`.

Panels and fields (Formik + Yup, `AddDioceseForm.jsx`):

| Panel | Label | Form key -> API key | Validation / mask / length | Notes |
|---|---|---|---|---|
| Basic Information | Upload Diocese Logo | `profileImage` -> `profileImage` | png/jpeg/jpg, 1 MB (client only) | edit shows `{host}/Attachments/DioceseProfile/{uniqueFileName}` |
| | Id * | `code` -> `dioCode` | required, max 50; disabled when the signed-in user has a `dioceseID` | unique check in SQL |
| | Diocese Name * | `name` -> `dioName` | required, max 250 | |
| | Motto | `motto` -> `dioShortName` | max 100 | |
| | Start Date * | `startedtDate` -> `StartedDate` | required, not after today | |
| | Establishment Date * | `establishmentDate` -> `establishedData` | required, not before Start Date ("Establishment Date must be greater than or equal to Started Date"), not after today | |
| Address Details | Address Line 1 * | `address1` -> `dioAddress1` | required, max 255 | |
| | Address Line 2 | `address2` -> `dioAddress2` | max 255 | |
| | City * | `city` -> `dioCity` | required, max 28 | |
| | State * | `stateId` -> `dioState` | required; list = all states of all countries (not filtered by country) | |
| | Zip Code * | `zip` -> `dioZip` | required, `^\d{5}(-\d{4})?$`, mask `00000-0000` | |
| | Country * | `countryId` -> `dioCountry` | required, default 1 | |
| | Mobile Number * | `mobile` -> `dioMobile` | required, at least 10 digits, mask `(000) 000-0000` | stored formatted |
| | Phone (Landline) | `phone` -> `dioPhone` | at least 10 digits if given | |
| | Diocese Email * | `dioEmail` -> `dioceseEmail` | required, e-mail format, max 255 | |
| | Fax | `fax` -> `dioFax` | digits only (key filter), max 15 | |
| | Website | `website` -> `dioURL` | URL format, max 255 | |
| User Account | First Name * / Last Name * | `FirstName`, `LastName` | required, max 50, letters only (key filter) | the diocese administrator account |
| | Gender * | `Gender` -> `gender` (int) | required, radio Male = 0, Female = 1 | |
| | Email * | `email` -> `email` | required, e-mail format, max 255 | **DB limit is 50** (see F-1) |
| | Password * | `Password` -> `Password` | required, min 8, regex `^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$`, max 50, show/hide eye | message lists "! @ # $ % &" but `#` is rejected (F-2) |
| | Confirm Password * | `ConfirmPassword` | required, must equal Password | not sent |
| Access / Security | Temporarily Closed | `isClosed` -> `IsDioceseClosed` | switch | |

Extra posted field: `LoginUserId` = client user id (`objUserDetail.userId`, else `GetUserList.userId`). `bishopId` / `bishopSecretaryId` are read into the form on edit (`:57-61`) but there are no fields for them and they are not sent (dead).

Buttons: Save (`useFormRequiredToast`), Cancel (`navigate(-1)`).

Toasts (`:92-117`): 200 "Saved successfully" then redirect to `/diocese-details` after 1 s; -99 "Diocese Code already exists"; -97 "User email already exists"; 500 "Something went wrong". Status 0 (service exception) shows nothing.

On edit the form is filled from `getDioceseById` including the **decrypted password** in `Password` and `ConfirmPassword` (`:83-84`).

Backend, create/update (`DioceseInfoController.cs:77-115`):
1. If a logo came (any file type): folder `{WebRootPath}//Attachments//DioceseProfile`, file name `{originalNameWithoutExt}_{MM_dd_yyyy_hh_mm_ss}{originalExtension}` (12-hour clock, no AM/PM), copied with `file.CopyTo` **before** the procedure runs; sets `LogoName`, `UniqueFileName`, `LogoPath` (the **full server path**).
2. `AcutisService.SaveAcutisDioceseDetailAsync` -> status mapping 200 / -99 (`MessageCatalog.ErrorMessages.Exist` = "Asset name already Exist") / -97 / 500; an exception returns an empty `ResultArgs` (status 0).
3. `AcutisRepository.SaveAcutisDioceseDetailAsync` passes `DioState` / `DioCountry` as `Int32`, dates as `DbType.DateTime` from **string** DTO properties (`EstablishedData`, `StartedDate`), `Gender` as `Int16`, `IsDioceseClosed` as `Boolean`.

Procedure **`[acutis].[SaveDioceseInfo]`** (`@DioceseId`, `@DioCode varchar(50)`, `@DioName varchar(100)`, `@StartedDate date`, `@DioAddress1/2 varchar(max)`, `@DioCity varchar(100)`, `@DioState varchar(100)`, `@DioZip varchar(20)`, `@DioCountry varchar(100)`, `@DioMobile varchar(20)`, `@DioPhone varchar(20)`, `@DioFax varchar(20)`, `@DioURL varchar(255)`, `@EstablishedData date`, `@DioShortName varchar(max)`, `@FirstName varchar(50)`, `@LastName varchar(50)`, `@Gender bit`, `@Email varchar(50)`, `@Password varchar(50)`, `@IsDioceseClosed bit`, `@dioceseEmail varchar(50)`, `@LoginUserId int`, `@UniqueFileName/@LogoName/@LogoPath varchar(max)`):

- Isolation `READ UNCOMMITTED`; **no transaction** (`@TransactionCount` is read but no `BEGIN TRAN` exists), so every multi-statement write below can stop half-done.
- **Update** (`@DioceseId > 0`):
  - Duplicate code check ignores the deleted flag (`Diocese` rows with `IsDeleted = 1` still block the code) -> `-99`.
  - `@UserId` = `Diocese.IsAdmin` (the diocese administrator account). Duplicate e-mail check on `UserDetails` (not deleted, other user id) -> `-97`.
  - `UPDATE dbo.Diocese` (code, name, dates, address, mobile, phone, city, state, zip, country, fax, URL, short name, closed flag, e-mail, `UpdatedByAcutisUser = @LoginUserId`, `ModifiedDate`; logo columns only when a new file was sent).
  - If `@UserId > 0`: `UPDATE UserDetails` first name, last name, gender, e-mail, **password re-encrypted on every save** (`dbo.EncryptUserPassword(@Password)`), `DioceseId`, `MemberEmail`; otherwise inserts a new user (`CHMSRoleId = 1`, `IsFromDiocese = 1`, `PortalAccess = 1`, `IsAdmin = 1`) and sets `Diocese.IsAdmin`.
  - If `@IsDioceseClosed = 1`: `EXEC acutis.UpdateDioceseClosedHistory` (insert into `dbo.DioceseClosedHistory`) **on every save while closed**, never on re-opening.
  - Result `SELECT 200`.
- **Insert** (`@DioceseId = 0`):
  - Duplicate checks: `UserDetails.Email` (all rows not deleted, any diocese or parish) -> `-97`; `Diocese.DioCode` (deleted rows included) -> `-99`.
  - `INSERT dbo.Diocese` (no `LogoName`, `LogoPath` on insert, only `UniqueFileName`), `INSERT Diocese.DioceseSetting` (`IsManual = 1`, prefixes `{Abbrev}/PAR/`, `/MPAR/`, `/VIC/`, `/STA/` from `dbo.GetAbbreviation(@DioName)`, a scalar function with a `WHILE` loop).
  - Staff code `StaffPrefix + (count of active users of the diocese + 1)` when manual.
  - `INSERT dbo.UserDetails` (administrator: `CHMSRoleId = 1`, `IsFromDiocese = 1`, `PortalAccess = 1`, `IsAdmin = 1`, `ParishId = 0`, password encrypted, `StaffCode`); `UPDATE Diocese SET IsAdmin = @UserId`.
  - **Rights templates copied from the diocese template (`Diocese.ModuleRights` rows with `DioceseId = 0`) into the new diocese for the roles:** 1 Admin (access 1), 4 Bishop (1), 5 Vicar General (1), 7 Staff (1), 8 Religious Men (1), 9 Religious Women (1), 35 Seminarian (1; role 35 is created nowhere in `dbo.Roles`), 35 again with access 11 copied from the role-35 template (probably meant for Associate Pastor), 11 Associate Pastor (access 2 = read only), 12 Assistant Pastor (2), 6 Pastor (copy of each role-1 right). The `NOT EXISTS` sub-queries compare the inner table to itself (tautologies), so they only work because the new diocese has no rows yet.
  - `@IsDioceseClosed = 1` -> closed history row. Result `SELECT 200`.
- Tables written: `dbo.Diocese`, `dbo.UserDetails`, `Diocese.DioceseSetting`, `Diocese.ModuleRights`, `dbo.DioceseClosedHistory`. Tables read: `dbo.Diocese`, `dbo.UserDetails`, `Diocese.ModuleRights`, `Diocese.DioceseSetting`.
- Triggers fired: `dbo.UserDetails` UPDATE triggers `EDVUserUpdate` and `SSOUserInsert` (section 6) when the administrator user is updated.

### 3.3 Diocese users - `/diocese-users/:id` (`FE/pages/diocese/DioceseUsers.jsx`)

Title "Diocese Users", back button to `/diocese-details`. On load `POST DioceseInfo/GetDioceseAndParishUsersList {actionid: 1, paramid: id}`. Grid columns: (Sign-In button), Name (`fullname`), Role (`userRole`), Email, **Password (`passwordDecryp`)**, Active (`Active`/`Inactive`), Locked (`Yes`/`No`), Disabled (`Yes`/`No`); Excel/PDF export of the whole grid including the password column. Sign-In: `GetLoginTransfer(userId)` -> `window.open("{SSOURL}diocese-auto-login?token=<guid>")`.

Procedure **`[dbo].[GetDioceseAndParishUsersData] @ParamId, @ActionId`**, `@ActionId = 1`: `UserDetails` join `Roles` on `CHMSRoleId` where `DioceseId = @ParamId AND ParishId = 0 AND IsFromDiocese = 1 AND PortalAccess = 1 AND IsDeleted = 0`, ordered by full name; columns `UserId, ParishId, OrgId, UserRole, PasswordDecryp = dbo.DecryptUserPassword(Password), IsDisable, IsLocked, IsActive, Fullname ("Last, First"), Email`. Join to `Roles` is an inner join on `CHMSRoleId`, so a user whose role id is null or not in `Roles` disappears from the list.

Defects: the page stores the result in the shared `ParishUsersData` slice key (also used by Parish Users), so stale rows of the other page show until the call returns; `ParishUsersData?.resultData.usersList` throws when the service returned an empty envelope (exception case) - the page crashes (F-13).

### 3.4 Parish list - `/parish-details` (`FE/pages/parish/ViewParishDetails.jsx`)

Title "Parish Details", header button "Add Parish" -> `/add-parish-details`. On every change of `ParishDeleteSucess` (and on first render) the page calls `GET ParishInfo/GetAllParishDetails`.

| Column | Field | Notes |
|---|---|---|
| (actions, pinned, 130 px) | `parishId` | Edit (`/edit-parish-details/<btoa(id)>`), Delete (disabled when `isReferred`), Sign-In (`parishPastorId` = parish administrator user id, column `ParishDetails.IsAdmin`), **EDV Access** (opens the modal with `{parishId, name}`) |
| Id | `parishCode` | pinned |
| Parish | `name` | pinned, link to `/parish-users/<btoa(id)>` |
| Diocese | `dioceseName` | pinned |
| Start Date, Establishment Date | `startedDate`, `establishmentdate` | text `MM/dd/yyyy` |
| Mobile Number | `mobileNumber` | |
| Address | `address` | `Line1, Line2, City` |

Toasts: delete 200 "Deleted successfully"; 203 "Record referred" (warning); 500 "Delete failed". Sign-In opens `{SSOURL}parish-auto-login?token=<guid>`.

Procedure **`[Acutis].[GetAllParishDetails] @ActionId = 1`**: from `dbo.ParishDetails` joined to `UserDetails` (administrator, unused columns) and `Diocese` (inner join) where `Isdeleted = 0 AND IsActive = 1 AND IsSubstation = 0` (mission parishes are not shown). `IsReferred` = 1 when any `MemberSacramentsDetails` row with a baptism date belongs to a user of the parish (correlated count sub-query per row). `ParishPastorId` returned is `ParishDetails.IsAdmin` (the administrator, **not** the pastor column `ParishPastorId`, which is 0 for 29 of the 67 rows). No paging, no sorting in SQL.

Delete (`Parish/DeleteParishDetailbyId`, procedure `[Diocese].[GetParishDetails] @ActionId = 3`, `Diocese.GetParishDetails` lines 61-99 of the definition): if the parish is active, not deleted, not a mission parish: referred (a baptism exists for any user of the parish) -> `203`; else `UPDATE ParishDetails SET Isdeleted = 1, IsActive = 0, Deletedon, DeletedBy = @DeletedBy` and **`UPDATE dbo.UserDetails SET IsDeleted = 1 WHERE ParishId = @ParishId` (every user of the parish: administrator, staff, priests, members)** -> `200`; otherwise `500`. Not touched: the parish's mission parishes, its `dbo.Organizations` row, the EDV organisation, `acutis`/SSO access rows (the SSO trigger only syncs one of the updated rows, S-12), `Parish.ModuleRights`, `dbo.ImportSettings`.

### 3.5 Parish add / edit - `/add-parish-details`, `/edit-parish-details/:parishId` (`FE/pages/parish/AddParishDetails.jsx`)

Title "Add Parish Details" / "Edit Parish Details" (the title test is `parishId > 0` on the **encoded** route string, e.g. `"MQ=="`, which compares as `NaN`, so the title is always "Add Parish Details", also on edit; F-11). On load `GET ParishInfo/GetDropdown` (dioceses, states, countries) and, on edit, `GET ParishInfo/GetParishDetailsById`.

| Panel | Label | Form key -> API key | Validation / mask / length | Notes |
|---|---|---|---|---|
| Basic Information | Upload Image | `profileImage` -> `profileImage` | png/jpeg/jpg, 1 MB | edit shows `{host}/Parish/{id}/Profile/{uniqueFileName}` |
| | Id * | `txtparishcode` -> `parishCode` | required, max 50 | |
| | Parish Name * | `txtparishname` -> `parishName` | required, max 150 (DB 500), **letters and spaces only** (key filter) | blocks "St. Mary's", digits |
| | Patron * | `txtparishPatron` -> `parishpatron` | required, max 75, letters only | |
| | Diocese * | `ddldiocese` -> `dioceseId` | required, select of all dioceses | an edit can move a parish to another diocese |
| | Start Date * | `dpstarteddate` -> `startedDate` (`MM-DD-YYYY`) | required, not after today; **defaults to today** | |
| | Establishment Date * | `dpestablishdate` -> `establisheddate` | required, not before Start Date (control), not after today; **defaults to today** | |
| Contact Details | Address Line 1 * / Address Line 2 | `txtaddress1/2` -> `addressLine1/2` | line 1 required, max 150 | |
| | City * | `txtcity` -> `city` | required, max 25, letters only | |
| | State * | `ddlstate` -> `state` | required | **not saved on edit (F-7)** |
| | Zip Code * | `txtzipcode` -> `zipcode` | required, `^\d{5}(-\d{4})?$`, default mask | |
| | Country * | `ddlcountry` -> `country` | required | |
| | Mobile Number * | `txtmobile` -> `mobile` | required, at least 10 digits, mask `(000) 000-0000` | |
| | Phone (Landline) | `txtphoneLandline` -> `phoneLandline` | the rule is declared under the key `txtphone`, which is not a field, so it **never runs** (F-9) | |
| | Parish Email | `txtparishemail` -> `parishEmail` | optional, **no e-mail format check**, max 50 (DB 255) | the SQL treats a blank as a value (F-5) |
| | Website | `txtwebsite` -> `Website` | URL format, max 150 | |
| User Account | First Name * / Last Name * | `txtFirstName`, `txtLastName` | required, max 50, letters only | the parish administrator |
| | Gender * | `rdGender` -> `gender` | required, Male 0, Female 1 | |
| | Email * | `txtemail` -> `email` | required, e-mail, max 255 (DB 50) | |
| | Password * / Confirm Password * | `txtPassword`, `txtConfirmPassword` | same rule and defect as the diocese form | edit pre-fills the plaintext password |
| Settings | Enable Online Registration Link | `IsRegistrationLink` -> `isRegistrationLink` | switch | **ignored on edit (F-8)** |

Other posted fields: `parishId` (0 on add), `userId` (administrator user id, from the server on edit, **trusted on update**, S-6), `LoginUserId` (client), `isfromparish: false` (no such DTO property).
Buttons: Save, Cancel (link to `/parish-details`).

Toasts (`:128-158`): 200 "Saved successfully" and redirect to `/parish-details`; -99 "Parish email already exists"; 203 "Parish Id already exists"; -97 "User Email already exists"; 500 "Unable to save".

Backend (`ParishInfoController.cs:88-127`): the proc is called first; **only when `ResultData != null`** (success) the image is saved to `{WebRoot}/Parish/{parishId}/Profile/{name}_{MM_dd_yyyy_hh_mm_ss}{ext}` after **deleting every file in that folder** (`DeleteAllFilesInFolder`, `:129-144`), then `UpdateParishImage` sets the file name (`@ActionId = 2`). There is no try/catch around the controller body: a file-system or second-call error returns a 500 page after the parish was already created.

Procedure **`[acutis].[SaveParishSetupDetails]`** (parameters: `@ParishName varchar(500)`, `@ParishPatron varchar(225)`, `@DioceseId int`, `@ActionId int`, `@StartDate varchar(250)`, `@Establishmentdate varchar(250)`, `@Website varchar(max)`, `@ParishCode varchar(50)`, `@RAAddressLine1/2 varchar(225)`, `@RACity varchar(100)`, `@RAState int`, `@RACountry int`, `@RAZipcode varchar(20)`, `@Mobile varchar(200)`, `@PhoneLandline varchar(225)`, `@Email varchar(225)` (the administrator), `@ParishEmail varchar(200)`, `@FirstName/@LastName varchar(50)`, `@Gender bit`, `@Password varchar(50)`, `@UniqueFileName varchar(max)`, `@ParishId int`, `@LoginUserId int`, `@MemberRegistration bit`, `@UserId int`):

- No transaction (`@TransactionCount` unused), `READ UNCOMMITTED`. The final `SELECT @StatusCode` returns **either a status code or the new parish id** (see F-6).
- **Insert** (`@ActionId = 1`, `@ParishId = 0`):
  1. Pre-computation from `Diocese.DioceseSetting`: manual flag, parish count, parish prefix, staff prefix and count. The generated parish code is **commented out** (the typed code is used); the staff code is computed but never stored correctly (F-4).
  2. Checks, each over all dioceses: `ParishCode` among `Isdeleted = 0 AND IsSubstation = 0` -> `203`; `ParishDetails.Email = @ParishEmail` among not deleted -> `-99` (a blank e-mail matches every other parish with a blank e-mail); `UserDetails.Email = @Email AND IsDeleted = 0 AND PortalAccess = 1` -> `-97`.
  3. `INSERT dbo.Organizations` (the CHMS organisation record: name, address, flags `IsDMSAccess/IsVMSAccess/IsEMSAccess = 0`, `ParishId` patched afterwards).
  4. `INSERT dbo.ParishDetails` (`ParishPastorId = 0`, `IsActive = 1`, `Isdeleted = 0`, `InsertByAcutisUser = @LoginUserId`, `MemberRegistration`, `StaffCode = ISNULL(@StaffCount, @StaffCodeGen)` = the number 0..n), then `UPDATE` of 9 code-format columns (`FamilyCardCodeFormat`, `MemberCodeFormat`, `StaffCodeFormat`, `Baptism/Eucharist/Confirmation/Marriage/Anointing/Bereavement CodeFormat`, each `{Abbrev(parishName)}/FC/` ...).
  5. `INSERT dbo.UserDetails` (administrator: `CHMSRoleId = 1`, `IsFromDiocese = 0`, `PortalAccess = 1`, `UserRoles = 1`, `IsAdmin = 1`, `ParishId`, `DioceseId`, password encrypted), `UPDATE ParishDetails SET IsAdmin`, `INSERT dbo.UserRoleXref (UserId, 1)`.
  6. Rights: copies of the `Parish.ModuleRights` templates (`ParishId = 0`) for roles 1, 10, 7, 6, 8, 9, 11, 12 (**18,679 rows exist in the table**, about 280 per parish).
  7. Six rows in `dbo.ImportSettings` (`Staff`, `FamilyAndMember`, `Baptism`, `HolyEucharist`, `Confirmation`, `Matrimony`).
- **Update** (`@ParishId > 0`): checks like insert but excluding the same parish / same user (`UserId <> @UserId`); `UPDATE ParishDetails` of name, code, patron, diocese, dates, address line 1/2, city, **country (state is missing)**, zip, mobile, landline, e-mail, `UpdatedByAcutisUser`; `MemberRegistration` is commented out. If `@UserID > 0` the user row is overwritten (first name, last name, gender, e-mail, password re-encrypted, `DioceseId`) **by `UserId` alone, without checking it belongs to the parish**; if 0 a new administrator is inserted (`IsFromDiocese = 1`, no role xref, no `UserRoles`) and `IsAdmin` set.
- `@ActionId = 2`: `UPDATE ParishDetails SET UniqueFileName` for the saved image.
- Tables written: `dbo.Organizations`, `dbo.ParishDetails`, `dbo.UserDetails`, `dbo.UserRoleXref`, `Parish.ModuleRights`, `dbo.ImportSettings`. Read: `Diocese.DioceseSetting`, `dbo.ParishDetails`, `dbo.UserDetails`.
- Dates: `@StartDate`/`@Establishmentdate` are `varchar` parameters filled from a `MM-DD-YYYY` string that the repository passes as `DbType.DateTime` / `DbType.Date` (`AcutisRepository.cs:205-206`), so the parse uses the culture of the API server (F-10).

Procedure **`[acutis].[FetchParishDetails] @ParishId`** (edit load): result set 1 = parish columns (`ParishId, ParishCode, Name AS ParishName, ParishPatron, DioceseId, StartedDate, Establishmentdate, RA* address, RAState, RACountry, RAZipcode, Mobile, PhoneLandline, Email, Website, MemberRegistration, UniqueFileName`), set 2 = administrator (`UserId, FirstName, LastName, Gender, Email, dbo.DecryptUserPassword(Password) AS Password`) of `ParishDetails.IsAdmin`. No deleted check: an id of a deleted parish loads.

### 3.6 Parish users - `/parish-users/:id` (`FE/pages/parish/ParishUsers.jsx`)

Same page as 3.3 with title "Parish Users", `actionid: 2`, back to `/parish-details`, sign-in via `{SSOURL}parish-auto-login`. Procedure `[dbo].[GetDioceseAndParishUsersData] @ActionId = 2`: every `UserDetails` of the parish with `PortalAccess = 1`, `IsDeleted = 0` joined to `Roles` (`IsDelete = 0`), ordered by name; same columns as 3.3 including the **decrypted password**. For a parish with 600+ members the list holds all of them (no paging, no search in SQL; 697 users belong to parishes in total).

### 3.7 EDV Access modal - parish list action (`FE/pages/parish/EdvAccessModal.jsx`)

Modal "EDV Access", text: "Choose the EcoSystem (EDV) modules to turn on for this parish."
- Fields: switches "Events (EMS)", "Donations (DMS)", "Volunteers (VMS)" (all on by default), checkbox "Send IsUpdate = true (only if this parish already has an EDV setup)" (off by default), buttons Cancel and "Enable EDV" ("Saving..." while waiting). The state is reset every time the modal opens.
- Validation: at least one module (warning "Select at least one EDV module to enable.").
- Call: `POST ExternalAPI/UpdateEdvStatusAndImportUser {OrgId: parishId, IsEMSAccess, IsDMSAccess, IsVMSAccess, IsUpdate}`.
- Result handling: `statusCode 200` -> toast "EDV access submitted for {name} (server result: {resultData})" and close; otherwise toast `statusMessage` or "EDV access update failed". The text of the proc's failure (for example "EDV organization not found ...") never reaches the user because the service replaces it by the generic "Unable to update the information." (`ExternalAPIService.cs:68-73`).
- Backend: no `[Authorize]`; `ExternalAPIRepository.cs:53-76` passes five parameters and rethrows after logging, `ExternalAPIService.cs:57-75` maps success to `StatusCode 200`, exception to `500`.

Procedure **`[dbo].[UpdateEdvStatusAndImportUser] @ParishId, @IsDMSAccess, @IsVMSAccess, @IsEMSAccess, @IsUpdate`** (version of 2026-11-05, `Scripts/optionccom_chms/new/20261105_02_...`; `SET XACT_ABORT ON`, one transaction):
1. Looks up the EDV (EcoSystem) organisation: `[optionccom_catholicsoft].dbo.Organizations WHERE ExternalOrgId = @ParishId AND OrgKey = 2`; `THROW 50001` if it does not exist. **The organisation is created by EDV, not by Acutis**: of 25 active main parishes, 23 have no such row, so the button fails for 23 of 25 parishes.
2. `UPDATE dbo.ParishDetails SET IsDMSAccess, IsVMSAccess, IsEMSAccess` and the same three flags on the EDV organisation (the parameters win over the stored values).
3. A **cursor** over **every** `dbo.UserDetails` row of the parish with a non-blank e-mail (deleted and inactive users included, members included): role is privileged when `CHMSRoleId = 6` (Pastor) or `IsAdmin = 1` (EDV role 2, else 3). For each: find the EDV user by e-mail in `[optionccom_catholicsoft].dbo.UserDetails`, otherwise insert one (name, gender, e-mail, mobile digits, **the legacy password value copied**, birth date, physical and mailing address); update the CHMS user (`DMSRoleId/VMSRoleId/EMSRoleId`, the three access flags, `EcoOrgId`, `EcoUserId`); insert `[optionccom_catholicsoft].Donor.Ref_DonorDetails` (DMS), `[optionccom_catholicsoft].Volunteer.VolunteersDetails` (VMS) and, for privileged users with EMS, `dbo.Ref_EventManagerDetails`, each guarded by `NOT EXISTS`.
4. `SELECT 200`. `@IsUpdate` is declared and never read (the checkbox of the modal has no effect).
- Side effects: every `UPDATE dbo.UserDetails` fires the triggers `EDVUserUpdate` and `SSOUserInsert` (section 6); `Ref_EventManagerDetails` (4 rows) is written; cross-database writes into `optionccom_catholicsoft`.

### 3.8 Data Acquisition - `/data-acquisition` (`FE/pages/DataAcquisition/ViewDataAcquisition.jsx`, `AddDataAcquisition.jsx`)

Title = the selected node name ("Diocese Role" by default). Layout: left tree panel "Data Acquisition" -> four fixed nodes (`FE/constant/data.js:250-273`): 1 Diocese Role, 2 Parish Role, 3 Country, 4 State; right grid. Header button "Add {node name}". Clicking a node loads `GET DataAcquisition/GetSupportData?SupportDataId=`.

Grid: column (actions) with Edit (disabled when `isDefault`) and Delete (disabled when `isReferred === 1`), column `{node name}` (`name`). Export is disabled. Roles come from `dbo.Roles`, countries from `dbo.Countries`, states from `dbo.States_Full`.

Modal "Add {node}" / "Edit {node}": for State a mandatory Country select (list `countryDTOlist`), and a mandatory text field named after the node (max 100). Buttons Save, Cancel. Posted: `{supportdataId, id, name, countryID}`.

Toasts (inside the thunk, `DataAcquisitionAction.js:60-83`): 200 "Saved successfully" (and the modal closes); -99 "{Diocese Role|Parish Role|Country|State} already exists"; 500 branch references `toastname`, a `const` declared in the previous `else if` block, so it throws `ReferenceError` (F-28). Delete: 200 "Deleted successfully", 500 "Unable to delete". There is no toast for 203.

Procedures (all use `READ UNCOMMITTED` and **dynamic SQL built by string concatenation into a `varchar(3000)` variable and `EXEC`**):
- **`[acutis].[GetSupportData] @SupportDataId`**:
  - 1: `dbo.Roles` (`ISNULL(IsDelete,0) = 0`, `TypeId IN (1,0)`, `DioId = 0`, `ParishId = 0`) left-joined to `UserDetails` on `CHMSRoleId` with `DISTINCT`; `IsReferred` 1 for role ids 1,4,5,6,7,8,9 or any user holding the role; `IsDefault` = `TypeId` null/0 **or 1**, so every row returned has `IsDefault = 1` (F-29).
  - 2: same with `TypeId IN (2,0)`, `IsDefault` = `TypeId` null/0 or 2 (same effect).
  - 3: countries (`IsDeleted` null or 0) ordered by name; `IsReferred` from five `TOP 1 COUNT` sub-queries (users, `Parish.Families`, `ParishDetails` RA and MA, `Diocese`).
  - 4: states (`States_Full`, not deleted) with the same referral test, plus a second result set `Id, Value` of countries.
- **`[acutis].[GetSupportDataById] @SupportDataId, @Id`**: same shapes for one id; state adds `CountryID`; roles use `IsDefault = (TypeId null or 0)`; **no deleted filter on countries and states** (a deleted row can be loaded).
- **`[acutis].[SaveandUpdateSupportData] @SupportDataId, @ID, @Name varchar(100), @CountryID`**: insert when `@ID = 0`. Duplicate check on the name (`LTRIM(RTRIM)`, not deleted) over **all roles** for 1 and 2 (diocese and parish types share the namespace, and the check ignores `TypeId`) -> `-99`. Insert: role `TypeId = 1` (diocese) or 2 (parish), `DioId = 0`, `IsDelete = 0`; country `IsEnabled = 1, IsDeleted = 0`; state `IsState = 1, IsDeleted = 0, CountryID`. Update by `ID` only (**no check that the row belongs to the node's type**, any role id can be renamed through node 1 or 2). Single quotes in the name are doubled; there is no length trim before the `varchar(3000)` concatenation.
- **`[acutis].[DeleteSupportData] @SupportDataId, @ID`**: roles `IsDelete = 1`, countries and states `IsDeleted = 1`; always `SELECT 200` (declared `@StatusCodeExists = 203` is never used); **no in-use check** (only the disabled button in the browser). An unknown `@SupportDataId` leaves `@Sql` NULL and returns no row (status 0 -> service answers 500).

Rows: 21 roles (19 not deleted), 233 countries, 69 states.

---

## 4. Legacy tables of the scope: columns, keys, indexes, row counts

Read from `optionccom_chms`. "No key" means **no primary key and no index of any kind** (heap).

| Table | Rows | Keys / indexes | Columns used by this scope (type) |
|---|---|---|---|
| `dbo.Diocese` | 12 (3 deleted) | **none** (heap, no PK, no unique on code) | `DioceseID int identity`, `DioCode varchar(50)`, `DioName varchar(250)`, `DioShortName varchar(100)`, `Email varchar(250)`, `EstablishedData datetime`, `DioAddress1/2 varchar(250)`, `DioMobile varchar(20)`, `DioPhone varchar(20)`, `DioCity varchar(50)`, **`DioState varchar(25)`, `DioCountry varchar(50)` (hold the numeric id as text)**, `DioZip varchar(18)`, `DioFax varchar(20)`, `DioURL varchar(250)`, `Notes`, `History`, `DioceseCategory int`, `IsDioceseClosed bit`, `BishopId bigint`, `BishopSecretaryId`, `VicarGeneralId`, `AdministratorId`, `IsDeleted bit`, `OrgId`, `LogoName/LogoPath/UniqueFileName varchar(max)`, `StartedDate datetime`, `DeleteByAcutisUser/InsertByAcutisUser/UpdatedByAcutisUser int`, `IsAdmin bigint` (diocese administrator user id), `CreatedDate`, `ModifiedDate` |
| `dbo.ParishDetails` | 67 (21 deleted, 23 mission parishes, 2 without e-mail, 29 with `ParishPastorId = 0`, 33 with `IsAdmin = 0`) | PK `ParishId` only; no index on `DioceseId`, `ParishCode`, `Email` | 81 columns; used here: `ParishId, Name varchar(500), ParishPatron varchar(500), ParishCode varchar(50), DioceseId, Establishmentdate date, StartedDate datetime, ParishPastorId, RAAddressLine1/2 varchar(225), RACity varchar(100), RAState int, RACountry int, RAZipcode varchar(20), Mobile varchar(20) NOT NULL, PhoneLandline varchar(255), Email varchar(255), Website varchar(max), MemberRegistration bit, UniqueFileName varchar(500), LogoName, LogoPath, IsActive, Isdeleted, IsSubstation, MainParishId, OrgId, IsAdmin int, StaffCode varchar(50), 9 *CodeFormat columns, IsDMSAccess/IsVMSAccess/IsEMSAccess bit NOT NULL, InsertByAcutisUser/UpdatedByAcutisUser/DeleteByAcutisUser, DeletedBy, Deletedon, CreatedOn, UpdatedOn`; the rest (mailing address, FC* flags, zone, language community, sacrament and registration flags, pastor history, associates, deacons, history, landmark, notes) belongs to the Parish portal |
| `dbo.UserDetails` | 730 (82 deleted, 27 diocese users, 697 parish users, 192 with portal access, 22 linked to EDV, 522 without e-mail) | PK `UserId` only (no index on `DioceseId`, `ParishId`, `Email`) | used here: `UserId, OrgId, DioceseId, ParishId, SubParishId, IsFromDiocese, CHMSRoleId, MasterUserId, FirstName varchar(50), LastName varchar(50), Gender int, Email varchar(50), Password varbinary (reversible), IsActive, IsLockedout, IsDisableAccount int, IsDeleted int, PortalAccess, UserRoles varchar(100), IsAdmin, StaffCode, MemberEmail, DeletedUserId, CreatedBy, CreatedDate, ModifiedDate, DMSRoleId, VMSRoleId, EMSRoleId, IsDMSAccess, IsVMSAccess, IsEMSAccess, EcoOrgId, EcoUserId, Mobile, addresses` |
| `dbo.Roles` | 21 | PK `RoleId` | `RoleId, RoleName varchar(50), TypeId int (0 all, 1 diocese, 2 parish, 3 ministry), DioId, ParishId, IsDelete` |
| `dbo.Countries` | 233 | **none** | `ID identity, Country varchar(50), CountryCode varchar(4), IsEnabled bit, IsDeleted int` |
| `dbo.States_Full` | 69 | **none** | `ID identity, StateAbbr varchar(2), StateName varchar(25), CountryID int, IsState bit, IsDeleted int` |
| `dbo.Organizations` | 26 | PK `OrganizationId` | CHMS organisation record per parish (name, address, flags, `ParishId`); **not** the EDV organisation (that is `[optionccom_catholicsoft].dbo.Organizations`, 47 rows with `OrgKey = 2`) |
| `dbo.UserRoleXref` | 703 | PK `UserRoleID` | `UserID, RoleID` |
| `dbo.DioceseClosedHistory` | 0 | PK `HistoryID` | `DioceseID, ClosedDate, ClosedUserID` |
| `dbo.ImportSettings` | 150 | PK `ImportId` | `ImportName, ImportCurrentStep, ParishId, DioceseId, TypeId` (6 rows per parish) |
| `acutis.LoginTransfer` | 1,372 (all older than one day, never purged) | PK clustered on the GUID `LoginTransferID` | `LoginTransferID uniqueidentifier, UserID int, DestinationUrl varchar(1000) (always ''), InsertedDateTime, ImpersonatingUserID (null), LoginMode (0)` |
| `Diocese.DioceseSetting` | 12 | PK | `IsManual, ParishPrefix, SubParishPrefix, VicariatePrefix, StaffPrefix, Diocese_Logo, Sign* files, GoogleCalendar*` |
| `Diocese.ModuleRights` | 4,424 | PK `RightsID` | `FeatureID, RoleID, UserID, AccessRight, ParentId, DioceseId` (template rows have `DioceseId = 0`) |
| `Parish.ModuleRights` | 18,679 | | parish rights templates |
| `acutis.ModuleFeatures` / `acutis.ModuleRights` | 8 / 13 | | Acutis menu (3 Diocese, 4 Parish, 6 Data Acquisition) and its role rights |
| `dbo.MemberSacramentsDetails` | 617 | | read for the `IsReferred` flag (baptism date) |

There is **no foreign key** on any of these tables.

Data facts used in the findings: `Diocese.DioState` holds ids 1 to 39 as text; no duplicate non-deleted parish code and no duplicate non-deleted parish e-mail exists today; one portal e-mail is held by two undeleted users; the parish identity counter is at 70.

---

## 5. Cross-check against the new database (`optionccom_parish`, scripts 001-018)

Scripts read: `002_dbo_Reference.sql`, `003_dbo_Diocese.sql`, `004_dbo_Role.sql`, `005_dbo_UserDetails.sql`, `006_dbo_Vicariate.sql`, `007_Diocese_Setting.sql`, `008_Diocese_ModuleFeature.sql`, `012_dbo_UserDetails_PortalAccess.sql`, `013_dbo_Parish.sql`, `016_Diocese_Parish.sql`, `018_dbo_Parish_FilteredIndexes.sql`.

### 5.1 `dbo.Diocese` (legacy `dbo.Diocese`)

| Legacy column | New column | Status |
|---|---|---|
| `DioceseID` | `Id int identity` | covered |
| `DioCode varchar(50)` | `Code nvarchar(20)` + unique filtered index (`Code`, not deleted) | **length gap: the legacy form allows 50, 12 existing codes such as `DIO/AOAJ/0001` need 13**; legacy check ignores deleted rows, new one does not (better) |
| `DioName varchar(250)` | `Name nvarchar(250)` | covered (the proc and the form allowed 100 / 250) |
| `DioShortName varchar(100)` (Motto) | `Motto nvarchar(50)` | **length gap** (form allows 100) |
| `Email varchar(250)` | `Email nvarchar(255)` | covered |
| `EstablishedData datetime` / `StartedDate datetime` | `EstablishedOn date` / `StartedOn date` | covered |
| `DioAddress1/2` | `AddressLine1/2 nvarchar(255)` | covered |
| `DioCity varchar(50)` | `City nvarchar(50)` | covered |
| `DioState varchar(25)` (id as text) | `StateId int` FK `dbo.State` | covered (cleaner; seed ids kept) |
| `DioCountry varchar(50)` (id as text) | `CountryId int` FK `dbo.Country` | covered |
| `DioZip varchar(18)` | `ZipCode nvarchar(10)` | covered (zip+4 = 10) |
| `DioMobile`, `DioPhone` | `Mobile`, `Phone nvarchar(20)` | covered |
| `DioFax varchar(20)` | `Fax nvarchar(15)` | covered (form max 15) |
| `DioURL` | `Website nvarchar(255)` | covered |
| `Notes`, `History` | `Notes`, `History nvarchar(max)` | covered |
| `DioceseCategory int` | `Category tinyint` | covered (not edited by Acutis) |
| `IsDioceseClosed` | `IsClosed` | covered |
| `BishopId`, `BishopSecretaryId`, `VicarGeneralId`, `AdministratorId` | same names, FK `dbo.UserDetails` | covered (not edited by Acutis) |
| `IsDeleted` | `IsDeleted` | covered |
| `LogoName`, `LogoPath`, `UniqueFileName` | `LogoFileName nvarchar(255)` only | covered; the stored absolute path is not needed |
| `CreatedDate`, `ModifiedDate` | `CreatedAt`, `UpdatedAt datetime2(3)` UTC | covered |
| `InsertByAcutisUser`, `UpdatedByAcutisUser`, `DeleteByAcutisUser` | `CreatedBy`, `UpdatedBy` (no `DeletedBy`) | **missing: who deleted** (use `UpdatedBy` + `UpdatedAt` at delete) |
| **`IsAdmin bigint`** (the diocese administrator account created with the diocese) | **no column** (`dbo.Parish` has `AdminUserId`, `dbo.Diocese` has none) | **missing**: needed for the Sign-In action and for the Edit form to find the administrator account (see DEC-4) |
| `OrgId` | none | not needed (always 0) |
| `dbo.DioceseClosedHistory` (0 rows) | none | **no table**; decide drop or add (DEC-9) |
| `Diocese.DioceseSetting` (`IsManual`, prefixes) | `Diocese.DioceseSetting` (`IsAutoCode` inverted meaning, `VicariatePrefix`, `ParishPrefix`, `MissionParishPrefix`, `StaffPrefix`, logo, signature, Google) + `Diocese.CodeCounter` | covered (the creation of the row is missing, see below) |
| `Diocese.ModuleRights` template copies | `Diocese.ModuleRight (DioceseId NOT NULL FK, RoleId, FeatureId, AccessRight 0/1/2)` | table covered; **no procedure creates the rows for a new diocese and `DioceseId = 0` cannot hold a template** (FK to `dbo.Diocese`), see DEC-3 |
| Procedure to create / update / delete / list a diocese across all dioceses | **none** (only `Diocese.usp_Diocese_GetProfile/GetOptions/UpdateProfile`, scoped to the signed-in diocese) | **missing**: new `ParishAcutis.usp_Diocese_Manage` |

### 5.2 `dbo.Parish` and `dbo.ParishClergy` (legacy `dbo.ParishDetails`)

| Legacy column | New column | Status |
|---|---|---|
| `ParishId` | `Id` | covered |
| `Name varchar(500)`, `ParishPatron varchar(500)` | `Name nvarchar(250)`, `Patron nvarchar(250) NOT NULL` | covered (forms allow 150 / 75) |
| `ParishCode varchar(50)` | `Code nvarchar(20) NOT NULL`, unique **per diocese** (legacy: unique across all dioceses) | **length gap** (form allows 50); rule change per diocese is looser (DEC-6) |
| `DioceseId`, `VicariateId` | `DioceseId NOT NULL`, `VicariateId` | covered |
| `Establishmentdate date`, `StartedDate datetime` | `EstablishedOn date`, `StartedOn date` (both NOT NULL) | covered |
| `ParishPastorId` | `PastorId` FK `UserDetails` | covered (Acutis never edits it) |
| `RAAddressLine1/2`, `RACity`, `RAState`, `RACountry`, `RAZipcode` | `AddressLine1/2`, `City nvarchar(100)`, `StateId NOT NULL`, `CountryId NOT NULL`, `ZipCode nvarchar(10)` | covered |
| `Mobile varchar(20) NOT NULL`, `PhoneLandline varchar(255)` | `Mobile NOT NULL`, `Landline nvarchar(20)` | covered |
| `Email varchar(255)` (optional in the Acutis form) | `Email nvarchar(255) NOT NULL`, **unique among all non-deleted parishes** | **conflict**: the Acutis form allows a blank parish e-mail (2 legacy parishes have none); decision needed (DEC-7) |
| `Website`, `Landmark`, `History`, `Notes` | same | covered |
| `UniqueFileName`, `LogoName`, `LogoPath` | `LogoFileName` | covered |
| `Isdeleted` | `IsDeleted` | covered |
| `IsActive` (list filters `IsActive = 1`) | none | **missing** (legacy `IsActive = 0` rows are excluded from the list; map to `IsDeleted`) |
| `IsSubstation`, `MainParishId` | `MainParishId` (mission parishes) | covered (Acutis lists main parishes only: `MainParishId IS NULL`) |
| `IsAdmin int` | `AdminUserId` FK `UserDetails` | covered |
| **`MemberRegistration bit`** (switch "Enable Online Registration Link") | **none** | **missing**, the Acutis form edits it (DEC-5) |
| `OrgId` + `dbo.Organizations` row | none | not reproduced (EDV, deferred) |
| `IsDMSAccess`, `IsVMSAccess`, `IsEMSAccess` | none | missing, belongs to the deferred EDV integration (DEC-8) |
| 9 `*CodeFormat` columns, `StaffCode`, `StaffCodeFormat`, `IsManual` | none | Parish portal later; `Diocese.CodeCounter` replaces counters |
| `ImportSettings` (6 rows per parish), `Parish.ModuleRights` templates | none | Parish portal later |
| mailing address `MA*`, `SameasRAAddress`, `AssociatePastors`, `Deacons`, `FC*`, zone, language community, sacrament and registration flags, `PastorHistory`, `AdministrativePastorId` | none; associate and assistant pastors -> `dbo.ParishClergy` (roles 11, 12) | Parish portal later |
| `InsertByAcutisUser`, `UpdatedByAcutisUser`, `DeleteByAcutisUser`, `DeletedBy`, `Deletedon` | `CreatedBy`, `UpdatedBy` | covered; no `DeletedBy` |
| `CreatedOn`, `UpdatedOn` | `CreatedAt`, `UpdatedAt` | covered |
| Procedures | `Diocese.usp_Parish_Manage` (`016`) insert / update / delete / get / list / form lists, **always limited to the signed-in diocese**, creates the administrator account (role 1, hash only) and the clergy rows in one transaction, error codes `-99, -97, -96, -6, -5, -3, -2` | covered for a diocese portal; **ParishAcutis needs the cross-diocese version** (list of all parishes with the diocese name, any `@DioceseId`), see section 9 |

### 5.3 `dbo.UserDetails` and `dbo.UserRole` (legacy `dbo.UserDetails`, `dbo.UserRoleXref`)

| Legacy | New | Status |
|---|---|---|
| `UserId int` | `Id` | covered |
| `FirstName varchar(50)`, `LastName`, `Gender int` | `FirstName nvarchar(100)`, `LastName nvarchar(100)`, `Gender tinyint` (0 male, 1 female, added by `012`) | covered |
| `Email varchar(50)` | `Email nvarchar(255)`, unique among non-deleted | covered (legacy limit 50 vs form 255 is fixed) |
| `Password varbinary` (reversible) | `PasswordHash varchar(200)` (PBKDF2) | covered by decision D7 |
| `DioceseId`, `ParishId` | `DioceseId`, `ParishId` FK | covered |
| `CHMSRoleId` | `PrimaryRoleId` | covered |
| `UserRoleXref` | `dbo.UserRole (UserId, RoleId)` | covered |
| `IsActive`, `IsLockedout`, `IsDeleted` | `IsActive`, `IsLocked`, `IsDeleted` | covered |
| `IsDisableAccount` (grid column "Disabled") | none | **missing** (no equivalent; merge into `IsActive` or drop the column) |
| `PortalAccess` (grid filter) | none (`HasDiocesePortalAccess` = legacy `IsFromDiocese`) | **missing** for the Users grids' filter, see DEC-10 |
| `IsFromDiocese` | `HasDiocesePortalAccess` | covered |
| `IsAdmin` | `Parish.AdminUserId` (parish); none for the diocese | see 5.1 |
| `StaffCode`, `MemberEmail`, `OrgId`, `SubParishId`, `Eco*`, `DMS/VMS/EMS*` | none | Members / EDV phases; not needed by Acutis except `StaffCode` (it was written wrongly anyway) |
| `CreatedBy/CreatedDate/ModifiedDate/DeletedUserId` | `CreatedBy/At`, `UpdatedBy/At` | covered |

### 5.4 `dbo.Role` (legacy `dbo.Roles`)

| Legacy | New | Status |
|---|---|---|
| `RoleId`, `RoleName varchar(50)` | `Id`, `Name nvarchar(50)` | covered (legacy ids kept for seeded rows; 19 active rows seeded plus 35) |
| `TypeId` 0 all, 1 diocese, **2 parish**, 3 ministry | `RoleType` with `CHECK (RoleType IN (0, 1, 3))` | **gap: no parish role type**; the Acutis "Parish Role" node (`TypeId` 2 and 0) has nothing to store (legacy ids 2, 3 deleted, 10 Member is seeded as type 0). Needs a new script altering the check (DEC-8b) |
| `DioId`, `ParishId` | `DioceseId` only | covered (`ParishId` is always 0) |
| `IsDelete` | `IsDeleted` | covered |
| `IsSystem` (new) | `IsSystem` | new column the legacy edit rule lacks: legacy `IsDefault` for roles was wrongly always 1 |
| Acutis role maintenance | none | **missing**: `ParishAcutis` procedures for list / add / rename / delete of roles with a server-side in-use check |

### 5.5 `dbo.Country`, `dbo.State` (legacy `dbo.Countries`, `dbo.States_Full`)

| Legacy | New | Status |
|---|---|---|
| `Countries.ID`, `Country varchar(50)`, `CountryCode varchar(4)` | `Country.Id`, `Name nvarchar(60)`, `Code nvarchar(4)`, unique index on `Name` | covered (ids kept, one deleted duplicate not carried) |
| `Countries.IsEnabled bit`, `IsDeleted int` | `IsActive bit` only | **gap: two flags become one**; "delete" must become `IsActive = 0`, and the unique name index then blocks re-adding the same name (legacy allowed it because the duplicate check ignores deleted rows) |
| `States_Full.ID`, `StateAbbr varchar(2)`, `StateName varchar(25)`, `CountryID`, `IsState` | `State.Id`, `Code nvarchar(4)`, `Name nvarchar(60)`, `CountryId NOT NULL`, `IsState`, no unique name | covered; **legacy state names are unique across all countries (the check ignores the country), the new table does not constrain it**; legacy allowed `CountryID = 0` (new refuses) |
| `IsDeleted int` | `IsActive bit` | as above |
| Maintenance screen (add / rename / soft delete, referral flag from users, parishes, dioceses, families) | none | **missing**: `ParishAcutis` procedures; referral counts can use `dbo.UserDetails`, `dbo.Parish`, `dbo.Diocese` now (families later) |

### 5.6 Tables with no counterpart (decision, not a gap of the shared tables)

`acutis.LoginTransfer` (sign-in as another user, deferred integration D4), `dbo.Organizations` and everything EDV, `dbo.ImportSettings`, `Parish.ModuleRights`, `dbo.DioceseClosedHistory`.

---

## 6. Triggers and side effects of the scope

| Trigger (table `dbo.UserDetails`) | Fires on | Behaviour | Fired by this scope |
|---|---|---|---|
| `EDVUserInsert` (enabled) | INSERT | for the inserted user, if `[optionccom_catholicsoft].dbo.Organizations` has a row with `ExternalOrgId = ParishId AND OrgKey = 2`: creates the EDV user, updates the CHMS user with `EcoOrgId`/`EcoUserId` and roles, inserts donor / volunteer / event manager rows according to the organisation flags. Reads the **first inserted row** into scalar variables (`SELECT @UserName = Email ... FROM INSERTED`) | `SaveParishSetupDetails` insert of the administrator (no-op for a new parish, which has no EDV organisation) |
| `EDVUserUpdate` (enabled) | UPDATE | same synchronisation for an existing user (updates the EDV user's name, gender, birth date, phone, addresses; creates the EDV user if missing) | updates of the administrator (diocese or parish save), `UpdateEdvStatusAndImportUser`, every soft delete |
| `SSOUserInsert` (enabled, despite the name an AFTER UPDATE trigger) | UPDATE of e-mail, parish, names, password, org, role, disable, lock, portal access, deleted | scalar variables from the first row of `INSERTED`; if the e-mail changed, deletes the SSO access rows (`optionccom_sso.dbo.SSOUserAccess` preference 6 parish / 7 diocese) and the `SSOUsersDetails` row when it has no more access; copies the password into `optionccom_sso.dbo.SSOUsersDetails` and `optionccom.dbo.Users_BASE` (`Password`, `Cloginpassword`); updates or inserts `SSOUserAccess` (role, names, `IsLoginDisabled`, `IsLockedOut`, `SignInAccess = PortalAccess`, `IsDeleted`, `OrgName`). The insert of `SSOUsersDetails` is commented out, so it only works for e-mails that already exist in the SSO database | same as above |
| `SSOUserUpdate` | UPDATE | **disabled** | |

Other side effects of the scope: files saved (diocese logo under `wwwroot/Attachments/DioceseProfile`, parish image under `wwwroot/Parish/{id}/Profile`, both served by `UseStaticFiles`, `Program.cs:137`); no mail is sent; `acutis.LoginTransfer` rows; no audit table; the diocese closed history; cross-database writes (`optionccom_catholicsoft`, `optionccom_sso`, `optionccom`).

---

## 7. Defects

### 7.1 Security

| ID | Where | Defect |
|---|---|---|
| S-1 | all 17 endpoints (`DioceseInfoController.cs:17-19`, `ParishInfoController.cs:17-21`, `DataAcquisitionController.cs:9-13`, `ExternalAPIController.cs:19-23`, `Program.cs:159-161`) | No `[Authorize]`, no policy: **anonymous callers can read all dioceses, parishes and users, create, change and delete dioceses, parishes, roles, countries and states, and trigger the EDV import**. The Acutis menu rights (`acutis.ModuleRights`) are never checked by the API; the signed-in Acutis user is never read from the token (no user claim is used anywhere). |
| S-2 | `[dbo].[GetDioceseAndParishUsersData]` (endpoint 6), `[acutis].[GetAllDiocesesDetails]` by id (endpoint 2), `[acutis].[FetchParishDetails]` (endpoint 10) | **Plaintext passwords** of every diocese user, every parish user (members included) and the two administrators are returned (`dbo.DecryptUserPassword`), shown in the grid, exported to Excel/PDF, pre-filled in the edit forms, stored by the browser state. Combined with S-1: anonymous mass password disclosure. |
| S-3 | `[acutis].[InsertLoginTransfer]` (endpoint 7) | The browser passes **any** `UserId`; the server inserts a one-time GUID with no check of caller, user, diocese or parish. The Diocese and Parish portals accept the GUID as a password-less sign-in (D inventory 1.1 and 1.3). Anonymous caller + any user id = **account takeover of every user**. `DestinationUrl`, `ImpersonatingUserID`, `LoginMode` are never filled (no audit of who signed in as whom); GUIDs never expire or get purged (1,372 rows); the GUID travels in a URL query string (`?token=`). |
| S-4 | `SaveDioceseInfo`, `SaveParishSetupDetails`, delete calls | Audit users (`LoginUserId`, `acutisUserId`, `LoginUserId` of the parish delete) come from the client (`DioceseInfoController.cs` DTO, `ViewDiocese.jsx:69`, `ParishAction.js:78`): audit columns can be forged. |
| S-5 | `SaveParishSetupDetails` update, `SaveDioceseInfo` update | Passwords are **re-encrypted and overwritten on every save** (the form sends the decrypted value back), so editing a diocese or parish silently resets the administrator password to whatever is in the form; passwords are stored with a reversible function (`dbo.EncryptUserPassword`), travel in clear as procedure parameters and in multipart bodies. |
| S-6 | `SaveParishSetupDetails` update (`@UserId` from the client) | `UPDATE UserDetails ... WHERE UserId = @UserID` is **not limited to the parish**: an anonymous caller can overwrite name, gender, e-mail, **password** and `DioceseId` of any user by sending `parishId` of any parish with `userId` of the victim. Also `SaveDioceseInfo` trusts `Diocese.IsAdmin` but that comes from the table (not exploitable the same way). |
| S-7 | `SaveAcutisDioceseDetailAsync`, `SaveParishSetup` file saving | **Unrestricted file upload to a public static folder**: no extension, content-type or size check on the server (the 1 MB / image-type check is browser only), original extension kept (`.html`, `.svg`, `.aspx`, `.exe` are written under `wwwroot` and served by `UseStaticFiles`); original file name kept in the stored name; `Path.GetFileNameWithoutExtension` of an attacker name; the diocese file is written **before** the procedure validates the request, so rejected saves leave orphan files; absolute server path stored in `Diocese.LogoPath`. |
| S-8 | `Diocese/GetDioceseDetailPageData`, `ParishInfo/GetParishDetailsById`, `DataAcquisition/*` | Id-only access, no scope: any caller can read any diocese or parish record. |
| S-9 | `[acutis].[GetSupportData]`, `GetSupportDataById`, `SaveandUpdateSupportData`, `DeleteSupportData` | SQL is built by concatenation and run with `EXEC`; names are protected only by doubling single quotes, and ids by `CAST(... AS VARCHAR)` of an int; the string lives in a `varchar(3000)` variable (a long name truncates the statement silently). Not exploitable today but a standing injection risk; a new data layer must use parameters only. |
| S-10 | `ExternalAPI/UpdateEdvStatusAndImportUser` | Anonymous call writes into three other databases and copies **password values** from CHMS users into the EDV user table (`INSERT ... SELECT Password`), for every user of the parish including deleted ones. |
| S-11 | Acutis browser session | The `secretKey` that "encrypts" `acutisUserDetail`, menu and profile in localStorage is a constant in the JS bundle (obfuscation only); ids in the routes are `btoa` (not protected); Swagger is enabled in all environments (`Program.cs:139-147`). (Authentication itself belongs to group A.) |
| S-12 | `Diocese delete`, `Parish delete`, `SSOUserInsert` trigger | The delete procedures mass-update `dbo.UserDetails.IsDeleted` (all users of a diocese or parish); the SSO trigger reads only the first row of `INSERTED`, so the other users' `optionccom_sso.SSOUserAccess` rows stay `IsDeleted = 0` / `SignInAccess = 1` and **deleted users can still be offered as SSO accounts**. |
| S-13 | Mass-assignment of role | `SaveandUpdateSupportData` renames any `dbo.Roles` row by id through node 1 or 2 (including the system roles 1, 4, 5, 6, 7 that the business rules depend on). |

### 7.2 Functional

| ID | Where | Defect |
|---|---|---|
| F-1 | Diocese and Parish forms vs database | Field lengths do not match: administrator e-mail form 255 vs `UserDetails.Email varchar(50)` and procedure `@Email varchar(50)` (a longer address raises "String or binary data would be truncated" -> status 0 / 500 with no message); diocese e-mail form 255 vs procedure `@dioceseEmail varchar(50)` (column 250); parish e-mail form 50 vs column 255; `DioCode` 50 vs new `Code nvarchar(20)`. |
| F-2 | password rule | The regex allows only `[A-Za-z\d@$!%*?&]`; the message promises `# $ % &` and `!` and `@`, but `#` and every other punctuation (`-`, `_`, `.`) is rejected; `useFormRequiredToast` then shows "Password is required." for a pattern error. |
| F-3 | `SaveDioceseInfo` insert | `@LogoName`/`@LogoPath` are not inserted (only `UniqueFileName`); `LogoPath` holds an absolute disk path on update. |
| F-4 | `SaveParishSetupDetails` insert | `StaffCode = ISNULL(@StaffCount, @StaffCodeGen)`: `@StaffCount` is never null, so the staff code is the count itself (`0`, `1`, `4` ... as seen in the rows) instead of the generated code; also `@StaffCount` counts users with `ParishId = 0` (the new parish id is 0 at that moment) of the diocese. The generated parish code is commented out. |
| F-5 | duplicate parish e-mail | `ParishEmail` is optional in the form but the SQL compares `Email = @ParishEmail` for any value: the second parish saved with a blank e-mail returns `-99` "Parish email already exists". The same check also considers parishes of every diocese. |
| F-6 | `SaveParishSetupDetails` result | The procedure returns the **new parish id** in the same column as the status codes `203`, `-99`, `-97`; the service tests `203` first (`AcutisService.cs:220`), so when the parish id counter reaches 203 the creation is reported as "Id already exists" although the parish was inserted. Status 0 / `500` of a failed write is mapped to "Unable to save" with no reason. |
| F-7 | parish update | `RAState` is **not updated** (the UPDATE lists `RACountry` but not `RAState`): a changed State is silently not saved. |
| F-8 | parish update | `MemberRegistration` is commented out of the UPDATE (`--,MemberRegistration=@MemberRegistration`): the "Enable Online Registration Link" switch cannot be changed after the parish exists. |
| F-9 | `AddParishDetails.jsx:223` | Landline validation is declared for `txtphone`; the field is `txtphoneLandline`, so it never validates; the Parish Email has a "mandatory" style but no rule; the Landline input also gets `mandatory={true}`. |
| F-10 | dates | Parish dates are sent as `MM-DD-YYYY` strings and converted by the API server culture (`DbType.DateTime` with a string value); Diocese dates are JavaScript `Date` objects serialised in the multipart body as ISO UTC strings (`2024-05-01T00:00:00.000Z` for local midnight) and parsed to `DateTime`; for users east of UTC the stored date can be the day before. `DioceseInfo.EstablishedData` / `StartedDate` are `string` properties (the name `EstablishedData` is a typo of "Established Date"). |
| F-11 | parish edit | The parish form defaults both dates to today on add; `useFormRequiredToast` reports every error as "X is required."; the title "Edit Parish Details" is never shown because `parishId > 0` is tested on the base64 route value (`NaN`); Parish Name, Patron and City accept letters and spaces only (key filter) so "St. Mary's", "Our Lady of Fatima 2", "O'Connell" cannot be typed. |
| F-12 | `SaveDioceseInfo` closed history | Each save of a closed diocese inserts another `DioceseClosedHistory` row; re-opening is never recorded. |
| F-13 | users grids | `ParishUsersData?.resultData.usersList` throws (white screen) when the service returned an envelope without `ResultData`; both pages share one Redux key so the other page's rows show first; Excel/PDF exports of the grid include the Password column; the grid is not paged on the server (600+ rows for a parish). |
| F-14 | service layer | Every `AcutisService` method that catches an exception returns an **empty `ResultArgs` (status 0)**; the pages have no branch for 0, so the user sees nothing. Several services (`SaveParishSetupDetails`, `UpdateParishImage`, `DeleteDioceseDetailsAsync`, support data) have no try/catch at all and the controllers of Save have none either. |
| F-15 | messages | `MessageCatalog.ErrorMessages.Exist` = "Asset name already Exist" is returned for a duplicate diocese code and a duplicate role / country / state name (the browser ignores it and builds its own text); the browser builds all messages itself (against the new rule that the API writes them). |
| F-16 | `SaveParishSetup` / `SaveAcutisDioceseDetailAsync` order | The parish proc runs first and the image is saved afterwards, so a disk error leaves a created parish with no image and an HTTP 500; the diocese does the opposite (file first). Neither is transactional. The parish image folder is emptied before the new file is written. |
| F-17 | `GetAllDiocesesDetails` | One procedure decides list vs by-id by `EXISTS(... DioceseID = @DioceseID)`; the by-id branch joins the administrator through `TOP 1 ... IsAdmin = 1 AND ParishId = 0` of the diocese (not through `Diocese.IsAdmin`), so a diocese with two admin rows returns an arbitrary one; the list branch returns `Email` twice; `IsReferred` is true when **any** parish row exists, deleted ones included (so a diocese whose parishes were all deleted can never be deleted from the browser). |
| F-18 | `DeleteDioceseDetails` | Soft-deletes the diocese and **every user of the diocese (parish users and members included)** with no check that the diocese has parishes (`IsReferred` is a browser-only guard); parishes of the deleted diocese remain active and still list the diocese name through an inner join, which then drops them from the Parish list; no transaction. |
| F-19 | `GetAllParishDetails` | Parishes of a soft-deleted diocese stay in the list (the inner join to `Diocese` has no delete filter), but the Diocese dropdown of the edit form (`ActionId = 2`) lists only non-deleted dioceses, so the form opens with an empty Diocese select. `ParishPastorId` returned is `IsAdmin`. |
| F-20 | `ViewParishDetails` list refresh | `dispatch(GetParishDetails())` runs on every change of `ParishDeleteSucess` including first render and after `clearParishToast`; `GetParishDetails` swallows errors with `console.error` and then dereferences `undefined`. |
| F-21 | `Parish delete` | Soft-deletes every user of the parish (members included), leaves mission parishes, the EDV organisation, `dbo.Organizations`, SSO access rows and the rights rows untouched; refuses when any baptism exists (a parish with only marriage or member data can be deleted). |
| F-22 | EDV modal | `IsUpdate` is sent and ignored; the failure reason is lost (generic message); for 23 of 25 parishes the call can only fail because the EDV organisation was never created; the modal's own comment about "the API answers 200 even when the procedure returns 0" is outdated (the repository now rethrows). |
| F-23 | `UpdateEdvStatusAndImportUser` | The cursor includes deleted and inactive users and users who are not staff (members); copies the password of each user into the EDV database; fires per-row triggers; when the user has no mobile the `REPLACE` chain returns NULL; privileged = role 6 or `IsAdmin`, with Associate / Assistant pastors treated as ordinary users. |
| F-24 | diocese users | A diocese user whose `CHMSRoleId` is null or points at a role not in `Roles` does not appear (inner join). The "Active" column reads `Active`/`Inactive`, the other two `Yes`/`No`. |
| F-25 | `SaveDioceseInfo` rights seed | The role-35 rights are inserted twice with different access values (1 and 11); Pastor (6) copies the role-1 access exactly while the comment of the block says Associate Pastor; role 35 does not exist in `dbo.Roles`. |
| F-26 | zip | The Diocese form's `maxLength: 9` on a field with mask `00000-0000` conflicts with the mask (10 characters). |
| F-27 | dead code | `bishopId`, `bishopSecretaryId` loaded into the Diocese form with no field; `isfromparish` posted by the Parish form and not bound; `console.log(diocese)`; unused thunks (section 1); `GetDioceseUsersList` endpoint; `FetchPastorDropdown`; `Diocese.DioceseCategory` not editable. |
| F-28 | `DataAcquisitionAction.js:60-83` | In the 500 branch `toastname` is out of scope (a `const` inside the previous `else if`) -> `ReferenceError`, caught by the `catch`, which calls `rejectWithValue(error)`; the user sees no message for a failed save; the 203 case of delete has no toast. |
| F-29 | `GetSupportData` roles | `IsDefault` is 1 for every row of node 1 and 2 (the `WHERE TypeId IN (1,0)` plus `CASE ... OR R.TypeId = 1`), so **Edit is always disabled for roles** in the grid although the modal and the update statement exist; `GetSupportDataById` uses a different rule. The `LEFT JOIN UserDetails` multiplies rows (hidden by `DISTINCT`). |
| F-30 | `DeleteSupportData` | Never returns 203 (declared but unused) and has no in-use check, so a role, country or state referenced by users, parishes or dioceses can be deleted by a direct call; the browser blocks it only when `isReferred === 1`. `IsReferred` for roles is 1 for ids 1, 4 to 9 by constant. |
| F-31 | state / country data | Adding a state without a country is possible through the API (`CountryID` defaults to 0 when the parameter is not sent); the state list on the Diocese and Parish forms shows all 69 states for any country; duplicate state names are blocked across countries. `States_Full.StateName varchar(25)` truncates long names. |
| F-32 | name checks | The duplicate name check for roles ignores the type and the diocese (a diocese-added role with the same name as a global role is refused) and for countries and states ignores case sensitivity depending on the collation. |

### 7.3 Performance and data quality

| ID | Defect |
|---|---|
| P-1 | `dbo.Diocese`, `dbo.Countries`, `dbo.States_Full` have **no primary key, no index, no unique constraint**; `ParishDetails` and `UserDetails` have only the clustered key, so every `DioceseId`, `ParishId`, `Email`, `ParishCode` filter scans. Row counts are small today (12, 233, 69, 67, 730) but `Parish.ModuleRights` (18,679) and `UserDetails` grow with every parish. |
| P-2 | `GetAllParishDetails` computes `IsReferred` with a correlated `COUNT` over `MemberSacramentsDetails` joined through `UserDetails` for every parish row; the same pattern is repeated for the delete. |
| P-3 | Every list (diocese, parish, parish users, roles, countries, states) returns all rows; paging, sorting and search run in the browser (`material-react-table`, 25 rows per page). |
| P-4 | `dbo.GetAbbreviation` is a scalar `WHILE` function called 6 to 9 times per insert; `SaveParishSetupDetails` inserts about 280 rights rows per parish through nine `INSERT ... SELECT` statements without a transaction. |
| P-5 | `SaveParishSetupDetails` and `SaveDioceseInfo` use `READ UNCOMMITTED` for decision reads (duplicate checks) and no unique constraint, so two concurrent saves can both pass the check (duplicate codes and e-mails). One portal e-mail is already used by two undeleted users. |
| P-6 | `Diocese.DioState` and `DioCountry` store ids as `varchar`; comparisons `S.ID = D.DioState` rely on implicit conversion. |
| P-7 | `acutis.LoginTransfer` keeps every GUID forever (clustered on a random GUID, page splits); no purge. |
| P-8 | Connection handling: `using (_SQLServerHandler.Connection)` disposes a **new** connection that is not the one passed to Dapper (the property returns a new `SqlConnection` on every access, `SQLServerHandler.cs:55-59`); the intended `using` is a no-op, connections are closed only by Dapper. |

---

## 8. Facts and figures behind the analysis (all from read-only queries on the day of analysis)

| Fact | Value |
|---|---|
| Procedures in schema `acutis` | 18 (in scope: `GetAllDiocesesDetails`, `SaveDioceseInfo`, `DeleteDioceseDetails`, `InsertLoginTransfer`, `GetAllParishDetails`, `SaveParishSetupDetails`, `FetchParishDetails`, `GetSupportData`, `GetSupportDataById`, `SaveandUpdateSupportData`, `DeleteSupportData`, `UpdateDioceseClosedHistory`, `FetchPastorDropdown` (unused)) |
| Procedures outside `acutis` called by the scope | `[dbo].[GetDioceseAndParishUsersData]`, `[dbo].[GetDioceseUsersData]` (unused), `[dbo].[UpdateEdvStatusAndImportUser]`, `[Diocese].[GetDioceseSupportData]`, `[Diocese].[GetParishDetails]` (delete), functions `dbo.EncryptUserPassword`, `dbo.DecryptUserPassword`, `dbo.GetAbbreviation` |
| Dioceses | 12 rows, 3 deleted (9 visible); 17 active diocese users with portal access |
| Parishes | 67 rows; 21 deleted; 23 mission parishes; 25 active main parishes; 2 EDV organisations match them |
| Users | 730 rows; 27 diocese; 697 parish; 82 deleted; 522 without e-mail |
| Roles / countries / states | 21 / 233 / 69 |
| EDV (EcoSystem) organisations with `OrgKey = 2` | 47 (1 with DMS, 1 with VMS, 1 with EMS enabled) |
| Rights template rows | `Diocese.ModuleRights` 4,424; `Parish.ModuleRights` 18,679 |
| Transfer GUIDs | 1,372 |

---

## 9. Decisions to take (with a recommendation)

| ID | Question | Recommendation |
|---|---|---|
| DEC-1 | Authentication and permission model for ParishAcutis (Acutis super administrators: issuer of the token, role, feature rights from `acutis.ModuleRights`) | Authorise every endpoint; derive the user from `UserContextData`; keep the Acutis feature rights (Diocese, Parish, Data Acquisition) as server-enforced rights (decisions D8 and D9 of the Diocese migration); group A defines the issuer. |
| DEC-2 | Where do the cross-diocese procedures live and which tables do they write? | In schema `ParishAcutis` (`usp_Diocese_Manage`, `usp_Parish_Manage`, `usp_SupportData_*`) writing the shared `dbo` tables; Diocese-owned tables (`Diocese.DioceseSetting`, `Diocese.ModuleRight`, `Diocese.CodeCounter`) are written by a procedure that creates a diocese in one transaction. |
| DEC-3 | Rights for a new diocese (legacy copies template rows with `DioceseId = 0`) | Seed `Diocese.ModuleRight` for the roles 1, 4, 5, 6, 7, 8, 9, 11, 12, 35 from a defined default matrix (a small seed table or a rule in the creation procedure) instead of a `DioceseId = 0` row; confirm the access values (the legacy inserts 1 for 1, 4, 5, 7, 8, 9, 6 as role 1; 2 (read only) for 11 and 12; the role-35 access 11 is an error). |
| DEC-4 | Diocese administrator account link | Add `dbo.Diocese.AdminUserId` (as `dbo.Parish.AdminUserId`) in a new script, or reuse `AdministratorId`; needed for Edit and for the account of the first user. |
| DEC-5 | `MemberRegistration` ("Enable Online Registration Link") | Add `IsMemberRegistrationEnabled` to `dbo.Parish` (Acutis edits it) or defer the switch to the Parish portal migration; legacy never lets Acutis change it after creation (F-8). |
| DEC-6 | Parish code uniqueness | Per diocese (new unique index) instead of global (legacy); confirm. Raise `Code` length or cap the form at 20 (the legacy form allows 50; existing diocese codes need 13). |
| DEC-7 | Parish e-mail required? | `dbo.Parish.Email` is NOT NULL and unique; either make the Acutis form require it (recommended) or relax the column to NULL with a filtered unique index. |
| DEC-8 | EDV access import | Defer (integration, decision D4): record a Blocked item; keep the modal out of phase 1. Parish role type: add `RoleType` 2 (parish) with a new script if the "Parish Role" node is kept; otherwise Drop the node. |
| DEC-9 | Diocese closed history | Drop (0 rows, the history only appends) or add `Diocese.ClosedHistory` with open/close events. |
| DEC-10 | Users grids (Diocese Users, Parish Users) | Keep as read-only lists (name, role, e-mail, active, locked) **without the Password column**, server-paged and searchable; filter on `HasDiocesePortalAccess` / parish; "Disabled" has no column (map to `IsActive` or drop). |
| DEC-11 | Sign-In action (sign in as the diocese or parish administrator) | Defer, or replace by an audited impersonation: only for the Acutis administrator with the right, the target limited to the diocese administrator or parish administrator, a short-lived single-use token, a row in an audit table; no GUID in a URL. |
| DEC-12 | Deleting a diocese or parish | Server-enforced guard (diocese with parishes or users is refused; parish with mission parishes, clergy, members or sacrament data is refused), soft delete of the record and the administrator account only, never of all users (the new `Diocese.usp_Parish_Manage` already does this). |
| DEC-13 | Administrator password on create | Keep the password field on create (hashed, never returned), or send a set-password mail when mail is enabled; no password is shown on edit and an edit changes the password only when a new one is typed. |
| DEC-14 | Support data scope | Keep four nodes (Diocese Role, Parish Role, Country, State) over `dbo.Role`, `dbo.Country`, `dbo.State`; roles that the business rules use (ids 1, 4 to 12, 35) are `IsSystem` and read-only; add `IsDeleted` or `IsActive` semantics for country and state; the in-use check on the server. |
| DEC-15 | Data and files | Start empty (decision D3); logos under the service `Doc_BasePath`, never a public folder (S-7). |

---

## 10. Optimisation notes for the new structure

1. **One procedure per feature, selected by `@ActionId`** (`DefaultNumber`, in order, no gaps): `ParishAcutis.usp_Diocese_Manage` (insert, update, delete, get by id, list, form lists), `ParishAcutis.usp_Parish_Manage` (same, cross-diocese), `ParishAcutis.usp_Role_Manage`, `usp_Country_Manage`, `usp_State_Manage` (or one `usp_SupportData_Manage` with a `@SupportDataId` and a whitelist `CASE`, **never dynamic SQL**). Replace the 13 legacy procedures plus the two user-list procedures.
2. **Real constraints from day one** (already in `003`, `005`, `013`): primary keys, foreign keys, filtered unique indexes on diocese code, parish code per diocese, parish e-mail, account e-mail. Do the duplicate checks inside the transaction and also rely on the unique indexes (map error 2601 / 2627 to the `-99` / `-97` codes) so concurrent saves cannot both succeed (P-5).
3. **Paged, sorted and searched in SQL** (`PagedQueryDTO` in, `PagedResult<T>` out, total count as the second result set): diocese list (12 rows now, but the Acutis portal owns all dioceses), parish list across dioceses (index `IX_Parish_List` is `(DioceseId, Name)`; the cross-diocese list needs a second index on `Name` with the filtered `MainParishId IS NULL AND IsDeleted = 0`, or filter by diocese first), parish users and diocese users (`IX_UserDetails_DioceseId_PrimaryRoleId`, `IX_UserDetails_ParishId` exist), roles, countries (233), states (69). Prefix `LIKE` search on code and name; sort whitelist with a unique tie-breaker (`Id`).
4. **No correlated count per row:** compute the "can delete" / in-use flag with `EXISTS` on indexed foreign keys (`UX_Parish_DioceseId_Code` already covers `Diocese -> Parish`, `IX_UserDetails_ParishId`, `IX_Parish_StateId`, `IX_Parish_CountryId`, `IX_Diocese_StateId`, `IX_Diocese_CountryId` exist) and, for lists, return it from the same set-based query instead of per row sub-queries; enforce it again in the delete action.
5. **Reuse shared master data:** the Diocese and Parish tables, `dbo.UserDetails` / `dbo.UserRole`, `dbo.Role`, `dbo.Country`, `dbo.State` already exist, so ParishAcutis adds only the cross-diocese procedures, the small scripts for the missing columns (admin account link, registration flag, parish role type, active flags) and the creation of `Diocese.DioceseSetting` / `Diocese.ModuleRight` rows for a new diocese; no new copy of the master tables.
6. **One transaction per write** (`SET XACT_ABORT ON`, `BEGIN TRY` / `BEGIN TRAN` / `COMMIT`, `CATCH` / `ROLLBACK` / `THROW`): the parish + administrator + clergy (as `Diocese.usp_Parish_Manage` already does) and the diocese + administrator + setting + rights seed. The rights seed (about 280 rows per parish in the legacy; about 15 rows x 10 roles per diocese) becomes one set-based `INSERT ... SELECT` from a seed matrix, not nine statements.
7. **Statuses and messages:** the procedure raises typed outcomes (output code or `THROW` with a number), the service maps them to catalog messages and explicit HTTP status codes (no id-or-status overloading as in F-6; return the new id in a separate column), the API writes every user-visible text in Title Case, the frontend shows it unchanged.
8. **Security by construction:** `[Authorize]` and the feature right on every action; user for audit columns from `UserContextData`; no `LoginUserId`, `acutisUserId`, `userId` or any user id in a DTO; the administrator account of a parish is addressed **through the parish** (`Parish.AdminUserId`), never by a client user id (S-6); no password column in any list or result; password hash only; no sign-in-by-GUID.
9. **Files:** accept only `image/png`, `image/jpeg` (and `.jpg`) up to 1 MB on the server, by content signature as well as by name; store under the service `ApplicationFilePath:Doc_BasePath` with a generated name (id + GUID + validated extension), save the file **after** the database write succeeds (or inside the same unit of work with clean-up), and delete the previous file only after the new one is stored; serve through an authorised file endpoint, not a static folder.
10. **Frontend:** lists bound on the server (`DataTable` `server` prop, debounced search), forms with react-hook-form + zod mirroring the server rules (lengths from the new columns: `Code` 20, `Motto` 50, `City` 50 for diocese and 100 for parish, e-mail 255, zip 10), required fields reported with the real reason, no "letters only" key filters on names, state list filtered by the selected country (the new `dbo.State.CountryId` supports it), dates sent as `yyyy-MM-dd` strings (no time zone shift, F-10), the shared loaders and toast rule (the API message unchanged).
11. **Data-acquisition screen:** one shared page with the four nodes; the server returns `IsSystem` and `InUse` per row so Edit and Delete states are correct (F-29, F-30); the state modal requires the country and the list of states is filtered by it; names unique per type and diocese scope; no hard delete of a row that is referenced.
12. **Integration points to keep, not build:** EDV access import (`UpdateEdvStatusAndImportUser`, the EDV organisation must exist first, cursor and password copy to be redesigned) and the sign-in-as action are recorded as Blocked / Deferred items with an interface point; the triggers on `dbo.UserDetails` are not reproduced (decision D4). When the EDV sync is built, write it set-based (no cursor), skip deleted and inactive users, never copy a password, and sync every row of a multi-row change (the legacy triggers handle one row, S-12).
13. **Seed and lookups:** keep the legacy ids for countries (233), states (69) and the roles already seeded; add `Parish Role` handling and a `Code` length that covers the existing legacy codes only if data is copied (default is start empty, D3).
14. **Tests to write with the code:** duplicate code / e-mail / parish e-mail (blank and filled) per diocese, state saved on update (F-7), registration switch saved on update (F-8), delete refused when referenced, anonymous and wrong-right calls refused, no password in any response, upload of a non-image refused, list paging and sort whitelist, rights seed for a new diocese.

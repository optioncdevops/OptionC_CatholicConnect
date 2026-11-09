# Inventory A - Diocese Portal: Dashboard and Diocese Profile area (legacy)

Read-only analysis of the old Diocese Portal for migration.
Frontend root: `D:\Project\CHMS_SRC\Frontend\optionc-diocese\src` (paths below are relative to it unless absolute).
Backend root: `D:\Project\CHMS_SRC\Backend\OptionC_CHMS` (`CHMS.API`, `CHMS.Service`, `CHMS.Repository`, `CHMS.Framework\StroredProc.cs`).
Procedure SQL: the legacy procedure definitions (read from `optionccom_chms`).

Scope: `pages/dashboard/**`, `pages/diocese/**`, `pages/administration/setting/**`.

---

## 0. Cross-cutting facts (apply to every page below)

### 0.1 Frontend plumbing
- **HTTP**: `configs/AxiosInstance.jsx`. Base URL is hard-coded in `public/wwwroot/configs/Config.jsx` (`https://chms-api.newoptionc.com/api/`, also `CHMSApiURL`, `SaintImageURL`, `IsProduction=false`). Bearer token = redux `login.userdata.objUserDetail.token` or `AuthToken` (localStorage `dioToken`, AES-decrypted with the hard-coded key `secretKey` (value not reproduced), `constant/Common.jsx:4`). The response interceptor returns `response.data` (the `ResultArgs` envelope `{statusCode, statusMessage, resultData}`); on 403 it calls `localStorage.removeItem()` with no key (no-op/throws).
- **Who am I**: every page takes `DioceseId`, `UserId`, `RoleId` from redux `login` or from `GetUserList` (localStorage `dioUserDetail`, decrypted once at module load, `constant/Common.jsx:29`). These ids are sent by the client in query/body; **the server never reads them from the token** (no endpoint in scope uses claims).
- **Menus**: come from the login response `objModuleFeature` (role based), stored encrypted in localStorage `dioMenuList` (`constant/Common.jsx:105-111`); the sidebar (`layout/partials/sidebar/Navmenu.jsx`) renders them. All list pages in scope are reached only through these API menus (the route paths below are the menu links).
- **Access level**: on every route change `Navmenu.jsx:83-91` dispatches `GET UserRights/GetAccessRights?roleID&featureId&dioceseId` -> `[Diocese].[FetchAccessRights]` (`SELECT AccessRight FROM Diocese.ModuleRights WHERE FeatureID, RoleID, DioceseId`). Pages read it with `hooks/useMenuDetails.js` as `UserAccessRight` (`resultData.accessRight || 0`). Values (from `pages/administration/userRights/UserRights.jsx:320-365`): Read/Write, `2` = Read Only, `0` = (third option, presumably no access). **Pages only test `=== 2`** (disable Add/Edit/Delete/Save). `0` (or a failed lookup, which also yields `0`) gives full UI rights. Several add/edit pages do not check it at all (noted per page).
- **Standard grid** `components/common/dataTable/CommonDataTable.jsx` (material-react-table v1): all data loaded at once, **client-side** global search ("contains"), column filters, sorting, pagination (default 25; options 10/25/50/100); toolbar "Export To": Excel (ExcelJS, filtered rows, adds "printed by"), PDF (jsPDF), Print (opens `/datatable-pdf-print`, data passed via localStorage `printcolumns`/`printdata`). `disableExport` hides exports.
- **Forms**: Formik + Yup; `hooks/useFormRequiredToast` shows a toast when required fields are missing. Mobile/phone use `InputMaskTextbox` mask `(000) 000-0000`; zip mask `00000-0000`. `ImageUpload` (`components/common/ImageUpload.jsx`) accepts png/jpeg/jpg up to 1 MB, client-side only.
- **Id "encryption"** in URLs: `components/common/IdProtectionUtils.jsx` = plain `btoa`/`atob` (base64), no protection.

### 0.2 Backend plumbing
- Routes are `api/[controller]/[action]` (`CHMS.Framework/CHMSController.cs:19`).
- **No controller in scope has `[Authorize]`**; `SettingsController` and `ParishController` are explicitly `[AllowAnonymous]`. JWT bearer is configured in `CHMS.API/Program.cs:49-64` but nothing in scope requires it. **Every endpoint below is anonymous** and trusts client-supplied `DioceseId` / `ParishId` / `UserId` / `LoginUserId` / `Createdby`.
- `app.UseStaticFiles()` (`Program.cs:137`) serves all of `wwwroot` (all uploaded logos, signatures, banners, import workbooks) without auth.
- Repositories catch and log every exception (`ErrorLog().WriteLog`) and return an empty object; services then usually report 200 because the object is not null.
- Procedure CATCH blocks do `RETURN ISNULL(@Status,1)` without re-raising (except a few) -> errors are swallowed; `ExecuteScalar` then returns 0/null and the service reports 500 with no detail.
- **No write procedure in scope uses an explicit transaction** (`BEGIN TRAN` absent in SaveParishDetails, SaveSubStationDetails, SaveVicariateDetails, SaveDioceseSettingDetails); multi-table writes can be partially applied.
- File uploads: no server-side check of extension, MIME type or size anywhere in scope; the client file name is kept in the stored name (`{name}_{MM_dd_yyyy_hh_mm_ss}{ext}`), files go under `wwwroot`. Excel import uses GemBox (license key hard-coded, `CHMS.Framework/CommonVariable.cs:43`) plus `Microsoft.ACE.OLEDB.12.0` + `SqlBulkCopy` (Windows-only driver; OleDb connection never closed).
- **IsManual naming is inverted**: `Diocese.DioceseSetting.IsManual = 1` means **automatic** code generation (comment in `Diocese.SaveVicariateDetails.sql`: "0 Manual prefix --1 Automatic prefix"; UI radio "Automated Format" posts `isManual=true`). Pages read it as redux `settingsData.PrefixSetting` (`redux/diocese/reducer/settingsSlice.js:52`).

---

## 1. Dashboard

### 1.1 Route, title, entry
- Route `/dashboard` (`appRoutes/AppRouting/AppRouting.jsx:181`), page `pages/dashboard/index.jsx`. Landing page after login / sidebar menu "Dashboard". No page title card; browser title is `Catholic Manager | Dashboard` (Navmenu).
- `index.jsx` imports `./partials/widget` while the file is `Widget.jsx` (works only on case-insensitive file systems). Routes also import `@/pages/diocese/Parish/...` while the folder is `parish` (`AppRouting.jsx:25-29`).

### 1.2 UI
Layout (all data from one API call stored in redux `DashboardDetailsReducer.DashboardData`):
1. **Count widgets** (`partials/Widget.jsx`): Vicariates (`vicariatesCount`), Parishes (`parishesCount`), Mission Parishes (`subStationsCount`), Institutes (`religiousCount`), Families (`familiesCount`), Members (`membersCount`). The first four are shown only if `GetMenuList.find(item => item.menuId === "livicariate-details" | "liparish-details" | "lisub-parish-details" | "liInstitutes")` finds a top-level menu item (child menus are not searched). Families/Members always shown. Not clickable.
2. **Saint of the Day** (`partials/SaintofDay.jsx`): image `SaintImageURL + imagePath` (fallback NoImage), today's date (client clock, not the saint's feast date), `title`, `summary` truncated to 330 chars + "...", link **Read More** -> `/saint-of-the-day-View/{btoa(saintID)}`.
3. **Bishop's Message** (`partials/BishopsMessage.jsx`): every `bishopMessageList[].message` rendered as raw HTML (`dangerouslySetInnerHTML`), else "No Bishop Message". No link to `/bishop-message-view`.
4. **Announcements** (`partials/DioceseNews.jsx`, card titled "Announcements"): first 5 of `dioceseNewsList` (`announcementTitle`, `announcementDate`); clicking opens modal `pages/administration/Announcements/AnnouncementDetails.jsx` (title, `dateTo` - not returned by the proc, so empty -, `announcementDate`, `postFor`, HTML body). "View More" -> `/diocese-news-view` when more than 5.
5. **Upcoming Events** (`partials/UpcomingEvents.jsx`): renders `upcomingEventsList` (`eventName`, `eventDate` formatted "June 22, 2023") but the empty-check and "View More" condition test `dioceseNewsList` instead (copy/paste bug). "View More" -> `/upcoming-events-view` (a stub page).
6. **Wishes** (`partials/Wishes.jsx`): `top5WishesList` (photo `{CHMSApiURL}/Attachments/profile/{uniqueFileName}`, `name`, `birthday`, `wishMessage`). "View More" -> `/wishes-view` when >= 4 items.
7. **Today's Gospel** (`partials/TodaysGospel.jsx`): calls a third-party API directly; finds the reading with `type === "gospel"`, shows date, title, text lines (split on `]]`), `reading_code`.
- `partials/charts/BarChart.jsx` ("Diocese Performance") and `CircularChart.jsx` ("Diocese Report") are **not imported anywhere** (dead code) and contain hard-coded sample series (tooltip "$ ... thousands").
- No search/sort/paging; no actions other than the links above.

### 1.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Dashboard/DashboardDetails` (`redux/dashboard/action/DashboardDetailsAction.js:27`) | GET | `roleId`, `dioceseId`, `userId` from `GetUserList` | all panels above |
| `https://publication.evangelizo.ws/AM/days` (`redux/dashboard/action/DailyGospelAction.js`) | GET (plain axios, no token) | none | Today's Gospel |

### 1.4 Backend
- `CHMS.API/Areas/Diocese/DioceseDashboard/DashboardController.cs:36` `GetDashboardDetailsAsync(long DioceseId, long RoleId, long UserId)` -> `DashboardServices.GetDashboardDetailsAsync` -> `DashboardRepositoty.GetDashboardDetailsAsync` (`CHMS.Repository/Repository/DashboardRepositoty.cs:26-60`).
- Repository reads 7 result sets of `[Diocese].[GetDashboardDetails]` (counts, wishes-all, bishop details, bishop messages, announcements, upcoming events, top-5 wishes) and then calls `[Content].[GetCHMSSaintofTheDay]` on a **second connection** (`OPTConnection`, a separate content database) with no parameters. The service always returns 200 (result object is never null). The endpoint index also lists `[Diocese].[GetPriestProfile]` for this endpoint, but that call is only in a commented-out line (`DashboardRepositoty.cs:40`).
- `[Diocese].[GetDashboardDetails]` (read-only):
  - Counts: Families (`Parish.Families` join `dbo.ParishDetails`, active, not deleted), Members (`Parish.FamilyUsers` -> `dbo.UserDetails`), Mission parishes (`ParishDetails.IsSubstation=1`), Institutes (`Diocese.InstituteNames`), Vicariates (`Diocese.Vicariate`), Parishes (`IsSubstation=0`); combined with `SELECT *` over a cross join of CTEs.
  - Wishes: birthdays (`UserDetails.DOB` from today to year end, active, `DioceseId`) UNION jubilees by `DateofJoin` (no `IsActive/IsDeleted` filter). The jubilee CASE checks `>= 25` first (line 88), so "Ruby/Golden/Diamond/Sapphire/Platinum" are unreachable and every priest with >= 25 years gets "Silver Jubilee" every year. `DATEFROMPARTS(YEAR(GETDATE()), MONTH(DOB), DAY(DOB))` raises for 29 Feb in a non-leap year -> CATCH -> the whole dashboard returns empty.
  - Bishop details: `ChmsRoleId=6` (line 115) - but `GetDioceseSupportData` treats role 4 as Bishop and 6 as Pastor; this set is unused by the UI (commented out).
  - Bishop messages: `Diocese.BishopMessages` (not deleted) join `UserDetails`; no date/active filter; column list has an unnamed `''` column.
  - Announcements: `Diocese.Announcements` + `dbo.AnnouncementsXref`, visible if `@RoleId IN (4,1)` or `PostTo IN (-1,-2,@RoleId)`, plus `-6` (parish ministries head) when `dbo.IsUserPresident(...)`; date window applied by casting `FORMAT(...,'MMMM dd, yyyy')` strings back to DATE (locale dependent, non-SARGable). RoleId/UserId come from the client.
  - **Upcoming events are hard-coded**: `SELECT 'Worship Services Bible Study or Small Groups' AS EventName,'2023-06-16' AS EventDate` (line 191).
  - Top-5 wishes: same as wishes, birthday part limited to the current month.

### 1.5 Permissions
UI: none (only the widget menu check). Server: anonymous; any caller can read any diocese's dashboard (names, birthdays, photos) by changing `dioceseId`.

### 1.6 Defects / risks
- Hard-coded upcoming events; jubilee CASE order; 29-Feb crash; announcements filter from client role.
- `TodaysGospel` uses `createAsyncThunk(async (thunkAPI) => ...)` - the first argument is the thunk arg, so `thunkAPI.rejectWithValue` is undefined on error (`DailyGospelAction.js:6`). Third-party dependency called from the browser.
- `UpcomingEvents` uses `dioceseNewsList` for its empty/"View More" checks.
- Stored HTML rendered unsanitised (bishop message, announcement body) -> stored XSS, and these are written through anonymous endpoints elsewhere.
- Dead chart components with fake data.

---

## 2. Dashboard view pages

### 2.1 Saint of the Day view
- Route `/saint-of-the-day-View/:saintid` (`AppRouting.jsx:184`), page `pages/dashboard/partials/views/SaintOftheDayView.jsx`; reached from "Read More" on the dashboard.
- UI: card titled with the saint `title`; image; "Feast Day:" + **today's date** (client clock, not the feast); `summary` as raw HTML; "Questions and Answers" accordion (`question`/`answer`). Read only.
- API: `GET Common/GetSaintOfTheDay?SaintId={atob(saintid)}` (`DashboardDetailsAction.js:46`) -> `CHMS.API/Common/CommonController.cs:44` -> `CommonService.GetSaintOfTheDayAsync` -> `CommonRepository.cs:192-215`: `[Content].[GetCHMSSaintofTheDay]` on `OPTConnection` with `@SaintId`, reading 3 sets (saint, questions, links; links unused by UI).
- Procedure SQL: **not exported** in `old_procs` (lives in the separate content database) - logic unknown.
- Permissions: none. Risks: `atob` of a malformed URL segment throws (no try/catch in this page); summary HTML unsanitised.

### 2.2 Bishop's Message view
- Route `/bishop-message-view` (`AppRouting.jsx:187`), `views/BishopMessageView.jsx`. **No link anywhere** points to it.
- UI: card "Bishop's Message", each `bishopMessageList[].message` as raw HTML. Prop typo `lassName`.
- API: none - reads the redux store filled by the dashboard; a direct visit/refresh shows nothing.

### 2.3 Announcements (Diocese News) view
- Route `/diocese-news-view`, `views/DioceseNewsView.jsx`; from "View More" on the dashboard Announcements card.
- UI: card "Announcements"; one inner card per item: `announcementDate`, `announcementTitle`, `announcement` (raw HTML). No paging (all rows).
- API: re-dispatches `GET Dashboard/DashboardDetails` (same as 1.3) and uses `dioceseNewsList`.

### 2.4 Upcoming Events view
- Route `/upcoming-events-view`, `views/UpcomingEventsView.jsx`: a stub that renders the text `UpcomingEventsView`. No API.

### 2.5 Wishes view
- Route `/wishes-view`, `views/WishesView.jsx`; from "View More" on Wishes.
- UI: card "Wishes", grid of `wishesList` (photo, name, birthday, wishMessage). No `key` on mapped items; image URL concatenates `CHMSApiURL/Attachments/profile/` with the PriestNoImage asset path when no file.
- API: none - depends on the store filled by the dashboard; refresh shows nothing.

---

## 3. Diocese Details (profile)

### 3.1 Route, title, entry
- Route `/diocese-details` (`AppRouting.jsx:210`) -> `pages/diocese/profile/AddDiocese.jsx` wrapping `AddDioceseForm.jsx`. Card title "Diocese Details". Reached from the sidebar menu. This is an **edit-only** form for the signed-in user's diocese (no create).
- `pages/diocese/profile/ViewDiocese.jsx` is **not routed** (dead): a one-row table (Diocese Name, Address, Mobile) with an Edit link to `/add-diocese` (route does not exist) and it calls `getDioceseById()` with no id.

### 3.2 UI (AddDioceseForm.jsx)
Panel "Basic Information":
| Label | Control | Required | Client rules | Source |
|---|---|---|---|---|
| Upload Diocese Logo | ImageUpload | no | png/jpeg/jpg, <= 1 MB | - |
| Id (`code`) | Textbox, maxLength 20 | required unless `PrefixSetting` (IsManual=1/auto) is truthy | shown when `PrefixSetting != 0` or a diocese id exists (always, in practice); disabled expression at lines 254-260 has wrong ternary precedence (evaluates to the diocese id, i.e. disabled whenever a diocese id exists) | - |
| Diocese Name | Textbox, maxLength 250 | yes | | |
| Motto | Textbox, maxLength 50 | no (label not mandatory) | | stored in `DioShortName` |
| Bishop | SelectDropdown | no | | `support.objBishops` (role 4 users) |
| Bishop's Secretary | SelectDropdown | no | | `support.objPastors` (role 6) |
| Vicariate General | SelectDropdown | no | | `support.objPastors` |
| Administrator | SelectDropdown | no | | `support.objBishops` |
| Start Date | DatePicker, max today | yes | | |
| Establishment Date | DatePicker, min Start Date, max today | yes | must be >= Start Date | |

Panel "Address Details": Address Line 1 (req, max 255), Address Line 2 (max 255), City (req, max 28), State (req, dropdown `support.objState`), Zip Code (req, mask, regex `^\d{5}(-\d{4})?$`), Country (req, dropdown `support.objCountry`, default 1), Email (req, email format, max 255), Mobile Number (req, >= 10 digits), Phone (Landline) (>= 10 digits if given), Fax (max 15, digits only on keypress), Website (Yup `.url()`, max 255).

Tabs: "History" and "LandMark" - but the first tab edits `notes` and the second edits `history` (tab labels do not match the bound fields; there is no landmark field for a diocese).

Button: **Save** (disabled when `UserAccessRight === 2`). Toasts (AddDiocese.jsx:55-79): 200 "Saved successfully" then navigate to `/diocese-details`; 203 "Diocese code already exist" (never returned by the server); 500 "Unable to save".

### 3.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Diocese/GetDioceseDetailPageData` | GET | `DioceseId` | dropdowns |
| `Diocese/GetDioceseDetailsById` | GET | `DioceseId` | form values (image from `{CHMSApiURL}/Attachments/DioceseProfile/{uniqueFileName}`) |
| `Settings/GetSettingsbyIdAsync` | GET | `DioceseId` | `PrefixSetting` |
| `Diocese/UpdateDioceseDetailAsync` (`redux/diocese/action/dioceseAction.js:46`) | POST multipart (plain object auto-converted by axios) | `profileImage, dioceseId (from GetUserList), dioName, dioShortName, dioCode, bishopId, bishopSecretaryId, vicarGeneralId, administratorId, establishedData, StartedDate, dioAddress1/2, dioCity, dioState, dioZip, dioCountry, dioMobile, dioPhone, dioFax, email, dioURL, history, notes` | save |

After a successful save that returns image data, the thunk rewrites localStorage `dioUserDetail` with `baseURLParishLogo = resultData` and a **hard-coded `parishPastorName: "Test Pastor Name"`** (`dioceseAction.js:62`).

### 3.4 Backend
- `CHMS.API/Areas/Diocese/DioceseProfile/DioceseController.cs`:
  - `GetDioceseDetailsById` -> `DioceseService` -> `DioceseRepository.cs:34` -> `[Diocese].[GetDiocesesDetailsById]`: single row from `dbo.Diocese` (no IsDeleted filter; returns `LogoPath`, the full server path).
  - `GetDioceseDetailPageData` -> `DioceseRepository.cs:50` -> `[Diocese].[GetDioceseSupportData]`: 5 sets - Bishops (`dbo.UserDetails` join `dbo.Roles`, `chmsRoleId=4`, active, diocese), Pastors (`chmsRoleId=6`), Parishes (`dbo.Diocese` join `ParishDetails` - returns one row per parish, all with the diocese name; unused), Countries, States.
  - `UpdateDioceseDetailAsync([FromForm] DioceseInfo)` (lines 61-116): only if `DioceseID > 0`; if a file is sent it is written to `wwwroot/Attachments/DioceseProfile/{name}_{timestamp}{ext}` (no type/size check); calls `[dbo].[UpdateDiocese]`; on success with an image it returns the image as **Base64** in `ResultData` (`ReportConfig.ConvertFileToBase64`).
- `[dbo].[UpdateDiocese]`: `UPDATE dbo.Diocese SET` all columns incl. `DioCode` (no uniqueness check, so 203 never happens), `DioceseCategory` and `IsDioceseClosed` (not sent by the UI, so **reset to 0/false on every save**), logo columns only when non-empty, `ModifiedDate=GETDATE()` (no ModifiedBy). Side effect: if a `dbo.Organizations` row exists for the diocese, sets `IsDMSAccess=IsVMSAccess=IsEMSAccess=1`. Returns `SELECT 200`.
- DioceseId comes from the client body; any caller can overwrite any diocese.

### 3.5 Permissions
UI: Save disabled for Read Only. Server: anonymous, no ownership check.

### 3.6 Defects / risks
- Tab/field mismatch (History/LandMark vs notes/history); "Motto" stored in `DioShortName`.
- `DioceseCategory`/`IsDioceseClosed` silently reset; Organizations access flags forced to 1.
- 203 duplicate-code branch is dead; DioCode editable server-side even though disabled in the UI.
- Test data written to localStorage; Base64 image returned in the save response.
- `ViewDiocese.jsx` dead, links to a non-existent route.
- Yup `.when("startedtDate", fn)` returns `undefined` when the start date is empty (yup 0.32 tolerates it, but fragile).

---

## 4. General Settings (diocese settings)

### 4.1 Route, title, entry
- Route `/Settings` (`AppRouting.jsx:211`) -> `pages/administration/setting/diocesesetting.jsx`, card title "General Settings". Reached from the sidebar menu (Administration).
- `AddDioceseLogo.jsx` and `AddDigitalSignature.jsx` are **not imported anywhere** (orphaned components); their endpoints are documented in 4.4 because they are part of this area.

### 4.2 UI
Section "Prefix Settings": info alert explaining auto IDs ("Eg: DIOXXXXX"); radio group `rbdprefixsetting`: "Automated Format" (value true) / "Enter Manually" (value false). When "Automated Format" is selected, four fields appear, each required, maxLength 15: Parish Prefix, Mission Parish Prefix, Vicariate Prefix, Staff Prefix.

Section "Google Calendar": Calendar Id (Textbox, optional), Calendar Public URL (Textbox, Yup `.url()`), eye icon -> **Google Calendar Preview** modal (`GoogleCalendarPreview.jsx`, BasicModal "Google Calendar Preview", `react-iframe` of the URL, height 750px, "No data available" when empty).

Section "Banner Images": `components/common/uploader/MultipleImageUpload.jsx` with `MaxWidth=MinWidth=1173`, `MaxHeight=MinHeight=310`, default `ImageValidation="greater"` (so >= 1173x310), max 5 images, 1 MB rule per image, duplicate file names rejected; existing images shown from `Attachments/DioceseBanner/DioId_{id}/{uniqueImageName}`; remove (X) per image. Keeps two formik fields: `BannerImages` (new File objects) and `BannerImagesURL` (kept file names).

Button: **Save** (disabled when `UserAccessRight === 2`). Toasts: 200 "Saved successfully", 500 "Save failed"; settings re-fetched after every save. A `console.log(isManual)` is left in (line 204).

### 4.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Settings/GetSettingsbyIdAsync` (`redux/diocese/action/settingsAction.js:5`) | GET | `DioceseId` | form values + banner list; also used by most profile pages for `PrefixSetting` |
| `Settings/SaveSettingsAsync` (`settingsAction.js:22`) | POST multipart (FormData built by looping keys) | `dioceseSettingId, dioceseId, isManual, parishPrefix, subParishPrefix, vicariatePrefix, staffPrefix, googleCalendarId, googleCalendarURL, Createdby (client user id), bannerImages (files), bannerImagesURL (array appended as one comma-joined string)` | save |
| `Settings/SaveDioceseLogoAsync?DioceseId&isFromDiocese=true` | POST multipart `imageFile` | only from orphaned `AddDioceseLogo.jsx` | logo |
| `Settings/SaveDigitalSignatureAsync?DioceseId&isFromDiocese=true` | POST multipart `imageFile` | only from orphaned `AddDigitalSignature.jsx` | signature |

### 4.4 Backend
- `CHMS.API/Areas/Diocese/DioceseSettings/SettingsController.cs` (`[AllowAnonymous]` on the class) -> `CHMS.Service/Services/SettingsService.cs` -> `CHMS.Repository/Repository/SettingsRepository.cs`.
- **Get** (`SettingsRepository.cs:34`): `[Diocese].[GetDioceseSettingDetails]` `@ActionId=1, @DioceseId` -> set 1 `Diocese.DioceseSetting` (IsManual, prefixes, Google ids, `Diocese_Logo AS DioceseLogoPath`, `SignFileName`, **`SignFilePath` = full server path**, `SignUniqueFileName`), set 2 `Diocese.BannerImages` (`DioBannerId, OriginalImageName, UniqueImageName`).
- **Save** (`SettingsRepository.cs:67-156`), done in the repository (file I/O in the data layer):
  1. Folder `wwwroot/Attachments/DioceseBanner/DioId_{DioceseId}`. If `BannerImagesURL` is null -> delete every file in the folder; else delete each file whose name is not in the comma-split list and add the kept names to `savefilename` (joined with the `⯁` character).
  2. Each new file saved as `{name}_{timestamp}{ext}`; its unique name added to `savefilename`, its original name to `Org_ImageNames`, size formatted (unused).
  3. `[Diocese].[SaveDioceseSettingDetails]` with no `@ActionId` (defaults 0): if a `DioceseSetting` row exists for the diocese -> UPDATE IsManual, prefixes, Google ids, `Createdby=@Createdby` (overwrites the creator), `UpdatedOn`; else INSERT. Then `DELETE Diocese.BannerImages WHERE DioceseId` and re-insert by popping `⯁`-separated lists with `dbo.system_PopString`. Returns 200. `@DioceseSettingId` is ignored.
- **Logo** (`SettingsController.cs:92-126`): file to `wwwroot/Attachments/Logo/{name}_{DioceseId}_{timestamp}{ext}`; `SaveDioceseSettingDetails @ActionId=1` updates/inserts `Diocese_Logo`. If the upload throws, the empty file name is still saved.
- **Signature** (`SettingsController.cs:135-177`): file to `wwwroot/Attachments/DioceseDigitalSignature/...`; `@ActionId=2` updates/inserts `SignFileName, SignUniqueFileName, SignFilePath` (the repository uses the constant named `SaveDioceseLogo`, which is the same procedure).
- No server validation that prefixes are present when IsManual=1, no length limit (procedure params VARCHAR(500)) although downstream procedures truncate the vicariate/parish prefix to 3 characters (see 6.4, 9.4).

### 4.5 Permissions
UI: Save disabled for Read Only. Server: anonymous, DioceseId and Createdby from the client.

### 4.6 Defects / risks
- Original and unique banner name lists get out of step: kept files are added only to the unique list, new files to both, so `system_PopString` pairs the wrong original names; when only kept files remain the trailing `⯁` is not trimmed (trim requires both lists to end with it).
- Files are deleted from disk **before** the DB call; a DB failure leaves banners missing. Banner rows are delete+reinsert without a transaction.
- IsManual name inverted (see 0.2).
- Iframe preview of any URL typed by the user (no allow-list).
- Logo/signature components orphaned (the features are unreachable in this portal), signature path exposes the server folder structure.
- Many pages compute `DioceseId > 0 || GetUserList?.dioceseID > 0 ? GetUserList?.dioceseID : 0 > 0` (precedence bug, e.g. `diocesesetting.jsx:59-63`); it happens to be truthy in practice.

---

## 5. Vicariate list

### 5.1 Route, title, entry
- Route `/vicariate-details` (`AppRouting.jsx:225`) -> `pages/diocese/vicariate/viewvicariate.jsx`; card "Vicariate Details"; from the sidebar menu.

### 5.2 UI
- Header button **Add Vicariate** -> `/add-vicariate-profile` (disabled for Read Only). There is **no Import button** on this page; `/import-vicariate` is reachable only if the menu contains it.
- Grid (CommonDataTable, export file "Vicariate Details"): action column [Edit -> `/add-vicariate-profile/{btoa(id)}`, Delete (disabled when `isReferred === 1`; confirm "Are you sure to delete this record?")]; Id (`code`), Name, Vicar General (`vicar_Forance`), Establishment Date (`establishmentDate`), Email. Read Only -> both icons disabled.
- Toasts on delete: 200 "Deleted successfully", 203 "Record referred", 500 "Delete failed"; list reloaded after every delete.

### 5.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Vicariates/GetvicariateProfiles` (`redux/diocese/action/VicariateDetailsAction.js:5`) | GET | `DioceseId` | grid (`resultData` array) |
| `Vicariates/DeleteVicariateProfile` | DELETE | `VicariateId` | delete; the page reads `resultData` (the procedure's 200) |

### 5.4 Backend
- `CHMS.API/Areas/Diocese/DioceseProfile/VicariatesController.cs` (class named `Vicariates`, derives from `Controller`) -> `CHMS.Service/Services/VicariatesServices.cs` -> `CHMS.Repository/Repository/VicariatesRepository.cs`.
- List: `[Diocese].[GetvicariatesProfile] @DioceseID` (`@VicariateId=0` branch): `Diocese.Vicariate` **inner-joined** to `dbo.diocese`, `dbo.Countries` and `dbo.States_Full` (rows without a valid StateId/CountryId are hidden - and the Add page never shows these fields, see 6), left join `UserDetails` for the vicar name; `StartedDate` comes from **`dbo.Diocese`**, not the vicariate; column `Vicar_Forance` is selected twice (`''` and the name); `AddressLine2` aliased `AddressLine_2`; `IsReferred` = active, not-deleted parishes with that VicariateId.
- Delete: `[Diocese].[DeletevicariatesProfile] @VicariateId` -> `UPDATE Diocese.Vicariate SET IsDeleted=1` (soft delete, no DeletedBy/date, **no reference check, no diocese check**) and `SELECT 200`. The "referred" protection exists only in the UI.

### 5.5 Permissions
UI: Read Only disables Add/Edit/Delete. Server: anonymous; any id can be deleted.

### 5.6 Defects / risks
- Server-side delete has no referential check (parishes keep a deleted VicariateId).
- Inner joins hide vicariates with missing state/country (imported vicariates never get a state/country - see 7).
- Client-side paging of the whole list.

---

## 6. Add / Edit Vicariate

### 6.1 Route, title, entry
- Routes `/add-vicariate-profile` and `/add-vicariate-profile/:VicariateId` (base64 id) (`AppRouting.jsx:228-234`), page `pages/diocese/vicariate/AddvicariateProfile.jsx`. Title "Add Vicariate Details" / "Edit Vicariate Details". From Add/Edit on the list, and back from the parish edit page (`/add-vicariate-profile/{id}`).

### 6.2 UI
Panel "Basic Information":
| Label | Control | Required | Rules / source |
|---|---|---|---|
| Id (`txtVicariateCode`) | Textbox, maxLength 20 | required when `PrefixSetting === false` (manual) | shown when manual or editing; disabled when editing |
| Name | Textbox, maxLength 100 | yes | |
| Vicar General (`ddlVicarHead`) | SelectDropdown | yes | `supportData.objPastorslist` from `Parish/GetParsihSupportData` (roles 6, 11, 12 of the diocese) |
| Start Date | DatePicker, max today | yes | default today |
| Establishment Date | DatePicker, max today | yes | default today; no ordering rule |

Panel "Contact Details": Mobile Number (req, regex `^\(\d{3}\) \d{3}-\d{4}$`, message "Please enter minimum 10 digits"), Phone (Landline) (mask, no validation), Email (req, email, maxLength 50).
Panel "Notes": rich text `cknote`.
Panel "Parish Details" (edit only): grid with export disabled - Parish Name (link -> `/edit-parish-details/{btoa(parishId)}/{VicariateId}/false`), Parish Code, Pastor Name, City.
Buttons: **Save** (no access-right check), **Cancel** -> `/vicariate-details`.
Formik also holds Address 1/2, City, State (default 1), Zip, Country (default 1), Fax, Website, profile image - **none has a control**, but all are posted.
Toasts: 200 "Saved successfully" -> list; -97 "Email already exists"; -99 "Vicariate Id exists already"; 204 "Vicariate name already exists".

### 6.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Parish/GetParsihSupportData` | GET | `DioceseId` | Vicar General list |
| `Vicariates/GetVicariateprofilebyIdAsync` | GET | `VicariateId` | edit values (`listVicariateRecords[0]`) and parish grid (`listVicariateParishDetails`) |
| `Settings/GetSettingsbyIdAsync` | GET | `DioceseId` | `PrefixSetting` |
| `Vicariates/SaveVicariate` (`VicariateDetailsAction.js:169`) | POST multipart | `loginUserId, profileImage(null), VicariateId, code, name, vicarHeadId, establishmentDate, startedDate, addressLine1/2, city, stateId, zipcode, countryId, mobile, landline, fax, email, website, note, dioceseId` | save |

`startedDate` is posted as **`dpEstablishDate`** (`AddvicariateProfile.jsx:270`), so the start date typed by the user is never saved.

### 6.4 Backend
- `VicariatesController.SaveVicariate([FromForm] VicariateRecord)`: optional image to `wwwroot/Attachments/VicariateProfile` (never sent by this UI) -> `VicariatesServices.SaveVicariate` maps 200 / 204 / -97 / -99 (success message is `VicariateImportSuccess`, wrong text but ignored by the UI) -> `VicariatesRepository.cs:240-270` -> `[Diocese].[SaveVicariateDetails]`.
- `[Diocese].[SaveVicariateDetails]`:
  - Insert (`@VicariateId=0`): if `DioceseSetting.IsManual=1` code = `@Prefix + (count of active vicariates + 1)` else `@Code`. **`@Prefix` is `VARCHAR(3)`** (line 42) -> prefixes longer than 3 characters are truncated. Count-based numbering re-issues numbers after deletes (then fails with -99). Checks in order: code exists (-99), name exists (204), email exists (-97), each among active, not-deleted vicariates of the diocese. Insert with `CreatedBy=@LoginUserId`, `IsActive=1`.
  - Update: same duplicate checks excluding itself; updates all columns except Code, **sets `DioceseId=@DioceseId` from the client, `IsActive=1, IsDeleted=0`** (an update un-deletes), `UpdatedBy=@LoginUserId`. In the exported text the logo CASE assignments sit on the same line as a `--` comment, so if that is the real layout the logo columns are never updated (unclear; verify against the live definition).
- Get by id: `[Diocese].[GetvicariatesProfile] @VicariateId` -> set 1 vicariate (same inner joins, `StartedDate` again from `dbo.Diocese`), set 2 parishes of the vicariate from `ParishDetails` **inner join `UserDetails` on the pastor** (parishes without a pastor are hidden) with **no IsDeleted filter** (deleted parishes are listed).

### 6.5 Permissions
UI: none on this page (Save always enabled). Server: anonymous, DioceseId/LoginUserId from the client.

### 6.6 Defects / risks
- Start date bug (posts establishment date); start date shown on edit comes from the diocese.
- Hidden address/state/country fields always posted with defaults (state 1, country 1) - overwrites real data on edit.
- Prefix truncation to 3 characters; count-based code generation; no transaction.
- Deleted parishes shown in the parish grid; parishes without pastor hidden.

---

## 7. Import Vicariate

### 7.1 Route, title, entry
- Route `/import-vicariate` (`AppRouting.jsx:226`), `pages/diocese/vicariate/ImportVicariate.jsx`, card "Import Vicariate". Only via the menu (no button on the list).

### 7.2 UI (4-step wizard)
1. **Download Template** - button "Download Template" -> `DownloadVicariateTemplate()` called **without a diocese id** (line 322), saves `NewVicariate.xlsx`. Next -> fetch imported data.
2. **Upload Data** - "Upload Vicariate Excel File" (`FileUpload`); selecting a file immediately POSTs it. Next goes to step 3 if `isDataExists == 1`, or straight to step 4 if `hasErrorFreeData == 1`.
3. **Validate Data** - `BasicTable` of error rows: Error Description (HTML), [Code when `PrefixSetting != 0`], Name, Establishment Date, Email, Vicar Head, Mobile Number, Note.
4. **Save Data** - table of error-free rows (Name, [Code], Vicar Head, Establishment Date, Mobile Number, Email, Note); submit asks "Are you sure want to import vicariate data?" then final confirmation; 200 -> toast `statusMessage` and navigate to `/vicariate-details`.
Previous button resets the file. No access-right check.

### 7.3 API calls (`VicariateDetailsAction.js:21-133`; `DioceseId` always from `GetUserList`)
| Call | Verb | Payload |
|---|---|---|
| `Vicariates/GetVicariateTemplateAsync` | GET, blob | `DioceseId` = **undefined** (bug) |
| `Vicariates/ImportVicariateDataAsync` | POST multipart `VicariateFile` | `DioceseId` query |
| `Vicariates/GetVicariateImportedDataAsync` | GET | `DioceseId` |
| `Vicariates/GetVicariateFinalDataAsync` | GET | `DioceseId` |
| `Vicariates/VicariateFinalConfirmationAsync` | POST (method string "POsT") | `DioceseId` |

### 7.4 Backend (`VicariatesController.cs`)
- **Template**: loads `wwwroot/Attachment/Diocese/Vicariate.xlsx` with GemBox; fills sheet "Vicar Forane" from `[Diocese].[GetVicarForane]` (as a DataSet) with `Userid: First Last` rows plus a dashed blank row, writes DioceseId in column C; hides column A of sheet "Vicariate" when IsManual is not "True". `[Diocese].[GetVicarForane]` lists users with **`DioceseId=1` hard-coded** (line 20) and roles 4,5,6 - every diocese gets diocese 1's priests - then `TOP 1 IsManual` for the requested diocese.
- **Upload**: saves the file to `wwwroot/Attachment/Diocese/VicariateImportFiles/{DioceseId}_{guid}{ext}` (kept forever, publicly served); requires > 2 worksheets and exact headers `Vicariate Code *, Vicariate Name *, Vicar Head *, Establishment Date, Mobile Number *, Email *, Note`; `[Diocese].[DataImport_VicariateInitializeGenericImport]` (`DELETE Diocese.DataImport_Vicariate WHERE DioceseId`); reads sheet `Vicariate$` through ACE OLEDB (`select {DioceseId} AS DioceseId, * from [Vicariate$]`) and `SqlBulkCopy` into `[Diocese].[DataImport_Vicariate]`; then `[Diocese].[DataImport_VicariateInitialDelete_UnwantedData]`; finally returns `GetVicariateImportedData`. A header/worksheet mismatch sets 500 but is **overwritten** by the later calls, so the user never sees the template error.
- **Validation** `[Diocese].[DataImport_VicariateInitialDelete_UnwantedData]` (staging only): email/username duplication via `[Diocese].[DataImport_Vicariate_ValidateEmailUsernameDuplication]` (not exported); date normalisation; errors appended to `ErrorDescription` with `HasError=1`: "Vicar Forane is required" (vicar text must equal `Userid: First Last` of a user **in the same diocese**, which the diocese-1 template can never satisfy for other dioceses), "Vicariate Name is required", "Vicariate Name already exists" (temp table `Name varchar(20)` truncates names; compares against deleted vicariates too), when `IsManual=1` "Vicariate Code is required"/"already exists" (inverted: code is required when generation is **automatic**), "Email is required", "Mobile Number is required", "Invalid Mobile Number" (not 10 digits).
- **Imported / final data**: `[Diocese].[DataImport_CheckVicariateImportData]` (exists flag) and `[Diocese].[DataImport_Vicariatenew_getGenericImportPage]` / `[Diocese].[DataImport_VicariateFinalData]` return XML (`FOR XML`) of `HasError=1` / `HasError=0` rows, deserialised with `XmlSerializer`; both join **`[Diocese].[Profiles]`** (not `dbo.Diocese`): no Profiles row -> nothing returned. The service sets `HasErrorFreeData=1` when there are no error rows.
- **Confirm**: `[Diocese].[DataImport_VicariateCompleteGenericImport]` builds XML of **all** staging rows (including error rows) and calls `[Diocese].[DataImport_VicariateFinalDataMigrate]` (**not exported** - whether it skips error rows and how it resolves vicar/state/country is unknown), then deletes the staging rows.

### 7.5 Permissions
UI: none. Server: anonymous.

### 7.6 Defects / risks
- Template generated for DioceseId 0 by the client and from diocese 1 by the procedure.
- IsManual inversion between the template (hides code when manual), validation (requires code when automatic) and `SaveVicariateDetails`.
- Template errors swallowed; files never deleted; OLEDB connection never closed; ACE driver dependency; no file type/size check.
- Error descriptions rendered as HTML.

---

## 8. Parish list

### 8.1 Route, title, entry
- Route `/parish-details` (`AppRouting.jsx:195`) -> `pages/diocese/parish/ViewParish.jsx`, card "Parish Details", from the menu.

### 8.2 UI
- Header: **Add Parish** -> `/add-parish-details`; **Import** -> `/import-parish` (both disabled for Read Only).
- Grid "ParishDetailsTable" (pinned left: actions, Id, Name; export "Parish Details"): actions [Edit -> `/edit-parish-details/{btoa}`, Delete (disabled when `isReferred` - never returned, so always enabled), View -> `/parish-profile/{btoa}`]; Id (`parishCode`), Name, Patron, Vicariate Name, Establishment Date, Pastor (`parishPastorName`), City, Mobile Number. Read Only: Edit/Delete disabled, View enabled.
- Toasts: 200 "Deleted successfully", 203 "Record referred", 500 "Delete failed".

### 8.3 API calls
| Call | Verb | Payload |
|---|---|---|
| `Parish/GetParishDetailsbyDioceseId` | GET | `DioceseId` |
| `/Parish/DeleteParishDetailbyId` (`redux/diocese/action/ParishAction.js:153`) | DELETE | `params: data` where `data` is the **number** id (`ViewParish.jsx:55`) |

**The delete never reaches the server**: axios 1.3.6 (`node_modules/axios/lib/helpers/toFormData.js:88`) throws `TypeError('target must be an object')` when `params` is a number; the thunk is rejected and no toast appears. `LoginUserId` is also never sent.

### 8.4 Backend
- `CHMS.API/Areas/Diocese/DioceseProfile/ParishController.cs` (`[AllowAnonymous]`) -> `CHMS.Service/Services/ParishService.cs` -> `CHMS.Repository/Repository/ParishRepository.cs`.
- List: `[Diocese].[GetParishDetails] @ActionId=4, @DioceseId` - active, not-deleted, non-substation parishes of the diocese with correlated sub-queries for vicariate and pastor names; no `IsReferred`.
- Delete (if it were called): `@ActionId=3, @ParishId, @DeletedBy` - "referred" (203) if any `MemberSacramentsDetails` with a baptism date belongs to a user of the parish; otherwise soft-deletes the parish (`Isdeleted=1, IsActive=0, Deletedon, DeletedBy`) **and soft-deletes every `dbo.UserDetails` row of the parish** (`IsDeleted=1`); mission parishes, families, organisations and xref rows are left untouched. 500 if the parish is not active.

### 8.5 Permissions
UI: Read Only disables Add/Import/Edit/Delete. Server: anonymous.

### 8.6 Defects / risks
- Broken delete (number passed as axios params).
- Cascade soft-delete of all parish users on delete; referral test only on baptisms.
- Client-side paging of the full parish list.

---

## 9. Add / Edit Parish

### 9.1 Route, title, entry
- Routes `/add-parish-details`, `/edit-parish-details/:parishId`, `/edit-parish-details/:parishId/:isfrom`, `/edit-parish-details/:parishId/:VicariateId/:isfrom` (`AppRouting.jsx:200-209`) -> `pages/diocese/parish/AddParish.jsx`; title "Add Parish Details" / "Edit Parish Details". From the list (Add/Edit), from the vicariate edit page (with `isfrom=false`, returns to the vicariate), and from mission parish save.

### 9.2 UI
Panel "Basic Information":
| Label | Control | Required | Rules / source |
|---|---|---|---|
| Upload Parish Logo | ImageUpload | no | png/jpeg/jpg, 1 MB |
| Id (`txtparishcode`) | Textbox, maxLength 10 | when `PrefixSetting === false` | disabled on edit |
| Name | Textbox, maxLength 150 | yes | |
| Patron | Textbox, maxLength 150 | yes | |
| Vicariate Name | SelectDropdown | no | `DioceseData.objVicariatelist` |
| Start Date | DatePicker | yes | |
| Establishment Date | DatePicker, min Start Date, max today | yes | |
| Pastor | SelectDropdown | no | `objPastorslist`; disabled on edit |
| Assistant Pastors | MultiSelect | no | `objPastorslist`; bound to `associatePastors`; disabled on edit |
| Associate Pastors | MultiSelect | no | `objPastorslist`; bound to `administrativePastorId`; disabled on edit (labels look swapped vs. field names) |

Panel "Contact Details": Address Line 1 (req, 150), Address Line 2 (150), City (req, 50), State (req, `objStatelist`), Zip Code (req, regex `^\d{5}(-\d{4})?$`), Country (req, `objCountrylist`, default 1), Mobile Number (req, >= 10 digits), Phone (Landline), Email (req, email, 50), Website (150). Validation keys `txtPhone`/`txtWebsite` do not match the field names `txtphone`/`txtwebsite` (lines 319, 325), so phone and URL rules never run.

Panel "User Account" (parish admin login): First Name (req, 50, letters only), Last Name (req, 50), Gender (req, radio), Email (req, email, 255), Password (req, min 8, regex `^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$`), Confirm Password (must match). On edit these fields are **pre-filled with the decrypted password** returned by the API (line 213).

Tabs "History" (`ckparishhistory`) / "LandMark" (`txtlandmark`).
Panel "Mission Parish Details" (edit only): grid (export disabled) - Mission Parish Name (opens `/sub-parish/{btoa}/{parishId}/false` in a new tab), Mission Parish Id, Mission Parish Patron, City.
Buttons: **Save** (no access-right check), **Cancel** (-> vicariate edit when `isfrom === "false"`, else `/parish-details`).
Toasts: 200 "Saved successfully" (-> vicariate or list), -97 "Email already exists", -99 "Id already exists", 500 "Save failed". The success branch tests `statusCode === 200`, which the service sends with `ResultData = ParishId`.

### 9.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Parish/GetParsihSupportData` (`ParishAction.js:94`, `GetDioceseById`) | GET | `dioceseId, parishId, isNewParish` | dropdowns |
| `Parish/GetParishDetailbyId` (`GetParisDetailsById`) | GET | `parishId` | edit values, mission parishes, user account |
| `Settings/GetSettingsbyIdAsync` | GET | `DioceseId` | `PrefixSetting` |
| `Parish/SaveParishDetails` (`PostParishDetails`, `ParishAction.js:73`) | POST multipart | `profileImage, parishId, parishCode, name, parishPatron, dioceseId, vicariateId, establishmentdate, startedDate (MM-DD-YYYY), parishPastorId, associatePastors, administrativePastorId, deacons, raAddressLine1/2, raCity, raState, raZipcode, raCountry, mobile, phoneLandline, email, website, history, landmark, pastorHistory(""), fcLogo..fcuid, sacramentsDetails, memberRegistration, catechismRegistration, registrationHeader, sacramentRegistration, ePassRegistration, notes, enableZone(true), enableLanguageCommunity(true), IsFromDiocese:false, loginUserId, firstName, lastName, Gender, logInEmail, password, userId, isfromparish:false` | save |

The FC*/registration flags come from `familysetting`/`onlineregisteration` state whose setters are **never called** -> always `false`. `chksameasRAAddress` is not posted (DTO default `SameasRAAddress=false`, mailing address fields are null).

### 9.4 Backend
- `ParishController.SaveParishDetailsAsync` (`ParishController.cs`): calls the service **first**; then if an image was sent: folder `wwwroot/Parish/{ParishId}/Profile`, deletes all existing files, saves the new one, casts `(Int16)Response.ResultData` and calls `_Acutis.UpdateParishImage` -> `[acutis].[SaveParishSetupDetails]` ActionId 2 (sets `UniqueFileName`). If no image and `UniqueFileName == null`, clears the image (the DTO default is `""`, so this branch does not run for this UI). If the save failed, `Response.ResultData` is null -> NullReferenceException swallowed.
- `ParishService.SaveParishDetailsAsync` -> `ParishRepository.SaveParishDetailsAsync` (returns **`Int16`**; parish ids above 32767 overflow -> 0 -> "Save failed") -> `[Diocese].[SaveParishDetails]`. The repository copies RA into MA address when `SameasRAAddress` is true.
- `[Diocese].[SaveParishDetails]` (no transaction):
  - Code: insert only; IsManual=1 -> `@Prefix + (active non-substation parishes of diocese + 1)`; **`@Prefix VARCHAR(3)`** (line 46) truncates.
  - Update (`@ParishId>0`): code duplicate (-99) and parish email duplicate (-97) checked **across all dioceses**; with `@IsFromParish=0` (this UI) also checks login email unused (-97); updates every ParishDetails column (incl. `DioceseId` from the client, all FC*/registration flags, MA address, `PastorHistory`, `AdministrativePastorId`), logo only when non-empty, `UpdatedBy`; updates or creates the admin user (`UserDetails` FirstName/LastName/Gender/Email/`Password=dbo.EncryptUserPassword(@Password)`, `DioceseId`), sets `ParishDetails.IsAdmin`, adds `UserRoleXref` role 1; updates `dbo.Organizations`; moves the pastor (`UserDetails.ParishId`); deletes and re-inserts `Parish.AssociatePastorsXrefId`, `Parish.AdministrativePastorsXrefId`, `Parish.DeaconsXrefId` (split on comma). Returns `@ParishId`.
  - Insert: code/email/login-email duplicate checks; inserts `dbo.Organizations` (DMS/VMS/EMS off), `dbo.ParishDetails`, links the org, generates `FamilyCardCodeFormat`/`MemberCodeFormat`/`StaffCodeFormat` (`dbo.GetAbbreviation(@Name)/FC|MC|SC/{ParishId}/`), creates the admin `UserDetails` (role 1, `StaffCode` = staff prefix + count or `DIO/SC/{count}`, encrypted password, **no DioceseId**), `UserRoleXref`, copies **`Parish.ModuleRights` templates** (ParishId 0) for roles 1, 10, 7, 6, 8, 9, 11, 12 - roles 7 (staff) and 6 (pastor) are copied from the **admin (role 1) template**; inserts 6 `dbo.ImportSettings` rows (Staff, FamilyAndMember, Baptism, HolyEucharist, Confirmation, Matrimony); pastor assignment via `[Diocese].[PastorHistoryUpdate]`; associate/administrative pastors into the xref tables and `Diocese.PriestHistoryDetailsXref` (roles 11/12). Returns the new ParishId.
- Support data `[Diocese].[GetParishSupportDetails] @ActionId=1`: dioceses (all when DioceseId=0), vicariates of the diocese, pastors (new parish: role 6 of the diocese not already pastor/associate/administrator anywhere; edit: roles 6/11/12, optionally of the parish), states, enabled countries (US first), parishes `Name(City)`, parish state, parish country.
- Get by id `[Diocese].[GetParishDetails] @ActionId=2`: full parish row (no IsDeleted filter), its mission parishes, and **user accounts with `dbo.DecryptUserPassword(ud.Password) AS password`** (line 67). The user filter `ud.UserId IN (SELECT IsAdmin FROM Parishdetails WHERE ud.ParishId=@ParishId)` is correlated wrongly: it returns users of this parish who are the admin of **any** parish.

### 9.5 Permissions
UI: none on the form. Server: anonymous - **anyone can call `GET api/Parish/GetParishDetailbyId?ParishId=n` and receive plaintext parish-admin passwords**, and anyone can create/overwrite parishes and admin credentials via `SaveParishDetails`.

### 9.6 Defects / risks
- Plaintext password exposure (anonymous) and password echoed into the form; password re-saved on every edit.
- Every save from this portal resets the parish's FC*/registration flags to false, `EnableZone`/`EnableLanguageCommunity` to true, clears `PastorHistory` and the mailing address - overwriting settings maintained in the parish portal.
- Phone/website validation dead; labels Assistant/Associate vs. stored fields; pastor fields disabled on edit but still posted.
- Prefix truncated to 3; count-based codes; Int16 parish id; no transaction across ~15 table writes; staff/pastor roles get admin rights template.

---

## 10. Parish Profile (view)

### 10.1 Route, title, entry
- Route `/parish-profile/:parishId` (`AppRouting.jsx:197`) -> `pages/diocese/parish/ParishProfile.jsx`; from "View" on the parish list. Read only, button **Back** -> `/parish-details`.

### 10.2 UI
- Banner carousel (`parishBannerImages`), name, patron, vicariate, start date, address, mobile, pastor (image, name, email).
- Count tiles: Mission Parishes, Institutes, Institutions, Families, Members, Council, Groups & Association, Communities.
- Sections: "Parish Pastor" (pastor history: image, name, role, from/to), "History" (HTML), "Group and Associations" (accordion: group name, description, members count, member list with role), "Council" (accordion with members), "Institutes" (name, establishment date), "Institutions", "Mission Parish Details" grid (same columns as 9.2).
- The file also contains a full copy of the AddParish Formik form (lines ~105-292) with a `PostParishDetails` submit that has **no form/submit button** - dead code that still triggers the edit-data load.

### 10.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Parish/GetParishProfile` (`ParishAction.js:30`) | GET | `ParishId` only (UserId/RoleId default 0) | all profile sections |
| `Parish/GetParsihSupportData` | GET | dioceseId, parishId, isNewParish | unused form |
| `Parish/GetParishDetailbyId` | GET | parishId | mission parish grid (+ unused form, **incl. decrypted passwords**) |
| `Settings/GetSettingsbyIdAsync` | GET | DioceseId | unused form |

### 10.4 Backend
- `ParishController.GetParishProfileAsync(ParishId, UserId, RoleId)` -> `ParishRepository.cs:86` `FetchDatabyClass<ParishDetailsResults>` (XML deserialisation) on `[dbo].[GetParishProfileById]`.
- `[dbo].[GetParishProfileById]` (read-only, one row with nested `FOR XML` sections): group/associations (`Parish.AssociateGroup`, `Parish.AssociateGroupMember`, `dbo.Roles`, `UserDetails`, `Prefixes`), councils (`Parish.CouncilDetails`, `Parish.CouncilMemberDetails`), institutes/institutions (`parish.InstituteDetails`, `diocese.InstituteNames`, `parish.InstitutionDetails`), banners (`Parish.BannerImages`), activities (`dbo.Activties`), pastor history (`Diocese.PriestHistoryDetailsXref`, `dbo.Assignments`, `Diocese.PriestHistoryAssignmentXrefId`), announcements filtered by `@RoleId`/`@UserId` (`dbo.IsUserPresident`, `Parish.Families.Familyhead`) - with RoleId/UserId = 0 from this page only the generic ones match; counts via `dbo.GetparishCountDirectories`. DioceseId derived from the parish.

### 10.5 Permissions
UI: View is allowed for Read Only. Server: anonymous.

### 10.6 Defects / risks
- Dead form and redundant calls that pull decrypted passwords into the browser just to show the mission parish grid.

---

## 11. Import Parish

### 11.1 Route, title, entry
- Route `/import-parish` (`AppRouting.jsx:194`) -> `pages/diocese/parish/ImportParish.jsx`; from the "Import" button on the parish list (disabled for Read Only).

### 11.2 UI
Same 4-step wizard as 7.2: Download Template (`NewParish.xlsx`), Upload Data (`FileUpload accept=".xlsx"`, posts immediately), Validate Data (error grid: Error Description HTML, [Id when `PrefixSetting != 0`], Name, Patron, Vicariate Name, Establishment Date, Pastor, Address Line 1/2, City, State, Country, Zip Code, Mobile Number, Email), Save Data (same columns without errors; confirm dialog). 200 -> toast `statusMessage`, navigate `/parish-details`; 204 -> toast.

### 11.3 API calls (`ParishAction.js:168-285`; `DioceseId` from redux/`GetUserList`)
| Call | Verb | Payload |
|---|---|---|
| `Parish/GetParishTemplateAsync` | GET, blob | `DioceseId` |
| `Parish/ParishInitialDeleteUnwantedDataAsync` | GET | `DioceseId` (step 0 Next) |
| `Parish/GetParishImportedDataAsync` | GET | `DioceseId` |
| `Parish/ImportParishDataAsync` | POST multipart `ParishFile` | query `files=[object File]` (the File object is also put in `params`) and `DioceseId` |
| `Parish/GetParishFinalDataAsync` | GET | `DioceseId` |
| `Parish/ParishFinalConfirmationAsync` | POST | `DioceseId` |

### 11.4 Backend (`ParishController.cs`, Import region)
- **Template**: `wwwroot/Attachment/Diocese/Parish.xlsx`; sheet "Pastor" from `[Diocese].[GetPastors]` (`Userid: First Last`, role 6, active, diocese); sheet "Vicariate" from `[Diocese].[GetVicariates]` (`VicariateId: Name`) - its second set returns IsManual only when it is 1; hides column A ("Id") of sheet "Parish" when IsManual is not "False" (i.e. when automatic - opposite of the vicariate template).
- **`ParishInitialDeleteUnwantedDataAsync`** actually calls `ParishInitializeGenericImport` -> `[Diocese].[DataImport_ParishInitializeGenericImport]` = `DELETE Diocese.DataImport_Parish WHERE DioceseId` (name says "delete unwanted data", action clears staging).
- **Upload**: saves to `wwwroot/Attachment/Diocese/ParishImportFiles/{DioceseId}_{guid}{ext}`; requires > 2 sheets and 14 exact headers `Id *, Name *, Patron *, Vicariate Name, Establishment Date *, Pastor, Address Line 1 *, Address Line 2, City *, State *, Country *, Zip Code *, Mobile Number *, Email *`; clears staging; reads `Parish$` via ACE OLEDB into a DataTable, trims strings, `SqlBulkCopy` into `[Diocese].[DataImport_Parish]`; runs `[Diocese].[DataImport_ParishInitialDelete_UnwantedData]`; returns imported data (template errors overwritten as in 7.4).
- **Validation** `[Diocese].[DataImport_ParishInitialDelete_UnwantedData]`: date normalisation; if IsManual=0: "Id is required", "Id already exists" (against staging + `ParishDetails` of the diocese); if IsManual=1: resets all errors then flags every row whose `ParishId` is empty (unclear whether the staging `ParishId` column is ever filled - if not, **every row is an error in automatic mode**); "Parish Name already exists" and "Email already exists" (the existence join to `ParishDetails` has **no DioceseId filter**); each of these blocks is followed by an UPDATE that **resets `ErrorDescription=''` and `HasError=0`** for rows not in its own duplicate list, which erases earlier errors (Id/Name); then required checks Name, Patron, Establishment Date, Address Line 1, City, State, Country, Zipcode, Mobile, Email. The procedure also emits result sets (`SELECT ParishName ...`), which `ExecuteScalar` reads as the return value.
- **Imported / final**: `[Diocese].[DataImport_CheckParishImportData]`, `[Diocese].[DataImport_Parishnew_getGenericImportPage]`, `[Diocese].[DataImport_ParishFinalData]` (XML of error / error-free rows).
- **Confirm**: `[Diocese].[DataImport_ParishCompleteGenericImport]` -> XML of all staging rows -> `[Diocese].[DataImport_ParishFinalDataMigrate]` (**not exported**; how parishes, organisations, admin users and module rights are created on import is unknown) -> deletes staging.

### 11.5 Permissions
UI: entry button disabled for Read Only; the page itself has no check. Server: anonymous.

### 11.6 Defects / risks
- Error-reset UPDATEs make duplicate Id/Name detection ineffective; cross-diocese name/email collisions; automatic-mode branch may flag all rows.
- IsManual handling opposite to the vicariate import; misnamed endpoint.
- Same file/driver risks as 7.6.

---

## 12. Mission Parish (Sub Station) list

### 12.1 Route, title, entry
- Route `/sub-parish-details` (`AppRouting.jsx:213`) -> `pages/diocese/subStation/ViewSubStation.jsx`, card "Mission Parish Details", from the menu.

### 12.2 UI
- Header: **Add Mission Parish** -> `/add-sub-parish` (disabled for Read Only; the Link is nested inside the button).
- Filter form: "Parish" single-select (`ViewData.parishDTOs`, "All" = -1) + **Filter** button (server-side filter by main parish).
- Grid (export "Mission Parish Details"): actions [Edit -> `/sub-parish/{btoa}`, Delete (confirm)]; Id, Name, Parish (`mainParishName`), Patron, Establishment Date (dayjs MM/DD/YYYY), Mobile Number. Read Only disables Edit/Delete.
- Toast: 200 "Deleted successfully" (no failure toast).

### 12.3 API calls (`redux/diocese/action/SubStationAction.js`)
| Call | Verb | Payload |
|---|---|---|
| `SubStation/GetSubstationDetailsbyDioceseId` | GET | initial `dioceseId, mainParishId=0`; filter `DioceseId, mainParishId` |
| `SubStation/DeleteSubstationDetails` | DELETE | `ParishId` |
`GetSubStationdetails` (`SubStation/GetSubstationDetails`, hard-coded `MainParishId: 5`, line 11) is defined but not used by any page.

### 12.4 Backend
- `CHMS.API/Areas/Parish/ParishProfileDetails/SubStationController.cs` (no auth attribute) -> `CHMS.Service/Services/SubStationService.cs` -> `CHMS.Repository/Repository/SubStationRepository.cs`.
- List: `[Diocese].[GetSubStationDetailsByDioceseId] @DioceseId, @MainParishId` -> set 1 active, not-deleted `ParishDetails` with `IsSubstation=1` of the diocese, joined to the main parish for its name, filtered by main parish unless 0/-1 (very wide column list, duplicated columns); set 2 parishes of the diocese for the filter.
- Delete: `[Parish].[DeleteSubStationDetails] @ParishId` -> if the row is an active substation: `UPDATE ParishDetails SET Isdeleted=1, IsActive=0, Deletedon` (no DeletedBy, no reference check, no diocese check) -> 200, else 500. The service reads `subStationDetailsDTOs[0].StatusCode` without a null check.

### 12.5 Permissions
UI: Read Only disables Add/Edit/Delete. Server: anonymous.

### 12.6 Defects / risks
- No referential check (families/users attached to a mission parish).
- Shared redux `subStation.ViewData` is overwritten by the edit page's single record; list state can be stale after navigation.

---

## 13. Add / Edit Mission Parish

### 13.1 Route, title, entry
- Routes `/add-sub-parish`, `/sub-parish/:id`, `/sub-parish/:id/:isfromparish`, `/sub-parish/:id/:parishId/:isfromparish` (`AppRouting.jsx:214-223`) -> `pages/diocese/subStation/AddSubStation.jsx`; title "Add Mission Parish" / "Edit Mission Parish". From the list and from the parish edit page grid (new tab, returns to `/edit-parish-details/{parishId}`).

### 13.2 UI
Panel "Basic Information": Upload Image (png/jpeg/jpg, 1 MB); Id (`txtSubStationCode`, maxLength 20, required when manual, shown when manual or editing, disabled on edit); Name (req, 250); Parish (req, single select `supportData.objParishlist` = `Name(City)`); Patron (req, 250); Start Date (req, max today); Establishment Date (req, min Start Date, max today).
Panel "Contact Details": Address Line 1 (req, 225), Address Line 2 (225), City (req, 100), State (req, `objStatelist`), Zip Code (req, mask, regex `^\d{5}(-\d{4})?$`), Country (req, `objCountrylist`), Mobile Number (req, >= 10 digits), Phone (Landline) (>= 10 digits), Email (req, email, 255), Website (Yup url, 255).
Tabs "Notes" / "History" (rich text).
Choosing a Parish loads its state/country and **overwrites** State/Country (also on edit, since the effect runs when `txtParish` is set).
Buttons: **Save** (no access-right check), **Cancel**.
Toasts: 200 "Saved successfully" (-> parish edit or list), -99 "Email already exists", 203 "Id already exists", 500 "Unable to save". `console.log(SubStationform)` left in.

### 13.3 API calls
| Call | Verb | Payload | Use |
|---|---|---|---|
| `Parish/GetParsihSupportData` | GET | `dioceseID, parishId=0` | parishes/states/countries |
| `SubStation/GetSubstationDetailsById` | GET | `ParishId` | edit values (image `{CHMSApiURL}/Attachments/ParishProfile/{uniqueFileName}`) |
| `SubStation/GetParishDetailsbyParishId` | GET | `ParishId` (main parish) | default state/country |
| `Settings/GetSettingsbyIdAsync` | GET | DioceseId | `PrefixSetting` |
| `SubStation/SaveSubstationDetails` | POST multipart | `profileImage, dioceseId, parishId, name, parishPastorId = **txtParish (the main parish id)** (line 161), parishCode, ParishPatron, establishmentdate, StartedDate, rAAddressLine1/2, rACity, mainParishId, rAState, rACountry, rAZipcode, mobile, phoneLandline, email, website, notes, history, loginUserId` | save |

### 13.4 Backend
- `SubStationController.SaveSubstationDetails([FromForm] SubStationDetailsDTO)`: optional image to `wwwroot/Attachments/ParishProfile` -> service maps 200 / -99 (`AlreadyExist`, message EmailExist) / -97 (-> `203`, message SubstationExist) / else 500 -> `[Parish].[SaveSubStationDetails]`.
- `[Parish].[SaveSubStationDetails]` (no transaction): `@DioceseId` is **re-derived from the main parish** (good). Insert: code = IsManual=1 ? `SubParishPrefix + (count of all substations incl. deleted + 1)` : `@ParishCode`; duplicate-code check uses **`Isdeleted=1`** and `@ParishCode` (line 93) - it only rejects codes of *deleted* rows and never checks the generated code -> active duplicates are allowed; email must not exist in any `ParishDetails` row (any diocese, incl. deleted) else -99; inserts `ParishDetails` with `IsSubstation=1, MainParishId, DioceseId, VicariateId (not sent -> null), ParishPastorId (= main parish id from the UI)`, `CreatedBy`. Update: code duplicate among non-deleted substations of the diocese (-97), email (-99), updates all columns (logo only when non-empty), `UpdatedBy`.
- Get by id `[Parish].[GetSubStationDetailsByParishId]`: returns the substation but **`RAState` and `RACountry` of the main parish** (sub-selects on `@MainParishId`); `VicariateName` is looked up in `UserDetails` by `VicariateId` (wrong table, unused).
- `[Parish].[GetParishDetailbyParishId]`: main parish `RAState, RACountry`, `FORMAT(Establishmentdate,'MM/dd/yyy')`.

### 13.5 Permissions
UI: none on the form. Server: anonymous.

### 13.6 Defects / risks
- Main parish id saved as the pastor id; vicariate not saved.
- Edit shows and re-saves the main parish's state/country, losing the substation's own values.
- Duplicate-code check inverted (`Isdeleted=1`); count includes deleted rows; email uniqueness across all dioceses including deleted rows.

---

## 14. Summary table

| Page | Endpoints | Procedures | Tables written | Tables read |
|---|---|---|---|---|
| Dashboard `/dashboard` (+ `/diocese-news-view`) | `Dashboard/DashboardDetails`; external evangelizo gospel API | `[Diocese].[GetDashboardDetails]`, `[Content].[GetCHMSSaintofTheDay]` (other DB, not exported) | - | `Parish.Families`, `Parish.FamilyUsers`, `dbo.ParishDetails`, `dbo.UserDetails`, `Diocese.InstituteNames`, `Diocese.Vicariate`, `dbo.Diocese`, `dbo.Roles`, `Diocese.BishopMessages`, `Diocese.Announcements`, `dbo.AnnouncementsXref` (+ `dbo.IsUserPresident`) |
| Saint of the Day view | `Common/GetSaintOfTheDay` | `[Content].[GetCHMSSaintofTheDay]` | - | content DB (unknown) |
| Bishop's Message / Wishes / Upcoming Events views | none (store only / stub) | - | - | - |
| Diocese Details `/diocese-details` | `Diocese/GetDioceseDetailPageData`, `Diocese/GetDioceseDetailsById`, `Settings/GetSettingsbyIdAsync`, `Diocese/UpdateDioceseDetailAsync` | `[Diocese].[GetDioceseSupportData]`, `[Diocese].[GetDiocesesDetailsById]`, `[Diocese].[GetDioceseSettingDetails]`, `[dbo].[UpdateDiocese]` | `dbo.Diocese`, `dbo.Organizations`; file `wwwroot/Attachments/DioceseProfile` | `dbo.Diocese`, `dbo.UserDetails`, `dbo.Roles`, `dbo.ParishDetails`, `dbo.Countries`, `dbo.States_Full`, `Diocese.DioceseSetting`, `Diocese.BannerImages` |
| General Settings `/Settings` (+ orphaned logo/signature) | `Settings/GetSettingsbyIdAsync`, `Settings/SaveSettingsAsync` (`Settings/SaveDioceseLogoAsync`, `Settings/SaveDigitalSignatureAsync` only from orphaned components) | `[Diocese].[GetDioceseSettingDetails]`, `[Diocese].[SaveDioceseSettingDetails]` (ActionId 0/1/2), `dbo.system_PopString` | `Diocese.DioceseSetting`, `Diocese.BannerImages`; files `Attachments/DioceseBanner/DioId_n`, `Attachments/Logo`, `Attachments/DioceseDigitalSignature` | `Diocese.DioceseSetting`, `Diocese.BannerImages` |
| Vicariate list `/vicariate-details` | `Vicariates/GetvicariateProfiles`, `Vicariates/DeleteVicariateProfile` | `[Diocese].[GetvicariatesProfile]`, `[Diocese].[DeletevicariatesProfile]` | `Diocese.Vicariate` (IsDeleted) | `Diocese.Vicariate`, `dbo.Diocese`, `dbo.Countries`, `dbo.States_Full`, `dbo.UserDetails`, `dbo.ParishDetails` |
| Add/Edit Vicariate | `Parish/GetParsihSupportData`, `Vicariates/GetVicariateprofilebyIdAsync`, `Settings/GetSettingsbyIdAsync`, `Vicariates/SaveVicariate` | `[Diocese].[GetParishSupportDetails]`, `[Diocese].[GetvicariatesProfile]`, `[Diocese].[GetDioceseSettingDetails]`, `[Diocese].[SaveVicariateDetails]` | `Diocese.Vicariate` | `Diocese.Vicariate`, `Diocese.DioceseSetting`, `dbo.Diocese`, `dbo.UserDetails`, `dbo.ParishDetails`, `dbo.Countries`, `dbo.States_Full`, `Parish.*Xref` (pastor exclusion) |
| Import Vicariate `/import-vicariate` | `Vicariates/GetVicariateTemplateAsync`, `.../ImportVicariateDataAsync`, `.../GetVicariateImportedDataAsync`, `.../GetVicariateFinalDataAsync`, `.../VicariateFinalConfirmationAsync`, `Settings/GetSettingsbyIdAsync` | `[Diocese].[GetVicarForane]`, `DataImport_VicariateInitializeGenericImport`, `DataImport_VicariateInitialDelete_UnwantedData` (+ `DataImport_Vicariate_ValidateEmailUsernameDuplication`, not exported), `DataImport_CheckVicariateImportData`, `DataImport_Vicariatenew_getGenericImportPage`, `DataImport_VicariateFinalData`, `DataImport_VicariateCompleteGenericImport` (+ `DataImport_VicariateFinalDataMigrate`, not exported) | `Diocese.DataImport_Vicariate` (bulk copy), `Diocese.Vicariate` (via migrate, assumed); files `Attachment/Diocese/VicariateImportFiles` | `dbo.UserDetails`, `Diocese.DioceseSetting`, `Diocese.Vicariate`, `Diocese.Profiles` |
| Parish list `/parish-details` | `Parish/GetParishDetailsbyDioceseId`, `Parish/DeleteParishDetailbyId` (never sent - client bug) | `[Diocese].[GetParishDetails]` (ActionId 4; 3 for delete) | (delete) `dbo.ParishDetails`, `dbo.UserDetails` | `dbo.ParishDetails`, `Diocese.Vicariate`, `dbo.UserDetails`, `dbo.MemberSacramentsDetails` |
| Add/Edit Parish | `Parish/GetParsihSupportData`, `Parish/GetParishDetailbyId`, `Settings/GetSettingsbyIdAsync`, `Parish/SaveParishDetails` | `[Diocese].[GetParishSupportDetails]`, `[Diocese].[GetParishDetails]` (ActionId 2), `[Diocese].[GetDioceseSettingDetails]`, `[Diocese].[SaveParishDetails]` (+ `Diocese.PastorHistoryUpdate`, `dbo.EncryptUserPassword`, `dbo.SplitString`, `dbo.GetAbbreviation`), `[acutis].[SaveParishSetupDetails]` (image) | `dbo.ParishDetails`, `dbo.Organizations`, `dbo.UserDetails`, `dbo.UserRoleXref`, `Parish.ModuleRights`, `dbo.ImportSettings`, `Parish.AssociatePastorsXrefId`, `Parish.AdministrativePastorsXrefId`, `Parish.DeaconsXrefId`, `Diocese.PriestHistoryDetailsXref`; files `wwwroot/Parish/{id}/Profile` | `dbo.ParishDetails`, `Diocese.DioceseSetting`, `dbo.UserDetails` (decrypted passwords), `dbo.Diocese`, `Diocese.Vicariate`, `dbo.States_Full`, `dbo.Countries` |
| Parish Profile `/parish-profile/:id` | `Parish/GetParishProfile`, `Parish/GetParsihSupportData`, `Parish/GetParishDetailbyId`, `Settings/GetSettingsbyIdAsync` | `[dbo].[GetParishProfileById]`, `[Diocese].[GetParishSupportDetails]`, `[Diocese].[GetParishDetails]`, `[Diocese].[GetDioceseSettingDetails]` | - | `dbo.ParishDetails`, `Parish.AssociateGroup(Member)`, `Parish.CouncilDetails`, `Parish.CouncilMemberDetails`, `parish.InstituteDetails`, `parish.InstitutionDetails`, `diocese.InstituteNames`, `Parish.BannerImages`, `dbo.Activties`, `Diocese.PriestHistoryDetailsXref`, `dbo.Assignments`, `Diocese.Announcements`, `dbo.AnnouncementsXref`, `Parish.Families`, `dbo.UserDetails`, `dbo.Roles`, `dbo.Prefixes` |
| Import Parish `/import-parish` | `Parish/GetParishTemplateAsync`, `Parish/ParishInitialDeleteUnwantedDataAsync`, `Parish/ImportParishDataAsync`, `Parish/GetParishImportedDataAsync`, `Parish/GetParishFinalDataAsync`, `Parish/ParishFinalConfirmationAsync`, `Settings/GetSettingsbyIdAsync` | `[Diocese].[GetPastors]`, `[Diocese].[GetVicariates]`, `DataImport_ParishInitializeGenericImport`, `DataImport_ParishInitialDelete_UnwantedData`, `DataImport_CheckParishImportData`, `DataImport_Parishnew_getGenericImportPage`, `DataImport_ParishFinalData`, `DataImport_ParishCompleteGenericImport` (+ `DataImport_ParishFinalDataMigrate`, not exported) | `Diocese.DataImport_Parish` (bulk copy), parish tables via migrate (unknown); files `Attachment/Diocese/ParishImportFiles` | `dbo.UserDetails`, `Diocese.Vicariate`, `Diocese.DioceseSetting`, `dbo.ParishDetails` |
| Mission Parish list `/sub-parish-details` | `SubStation/GetSubstationDetailsbyDioceseId`, `SubStation/DeleteSubstationDetails` | `[Diocese].[GetSubStationDetailsByDioceseId]`, `[Parish].[DeleteSubStationDetails]` | `dbo.ParishDetails` (IsDeleted) | `dbo.ParishDetails` |
| Add/Edit Mission Parish | `Parish/GetParsihSupportData`, `SubStation/GetSubstationDetailsById`, `SubStation/GetParishDetailsbyParishId`, `Settings/GetSettingsbyIdAsync`, `SubStation/SaveSubstationDetails` | `[Diocese].[GetParishSupportDetails]`, `[Parish].[GetSubStationDetailsByParishId]`, `[Parish].[GetParishDetailbyParishId]`, `[Diocese].[GetDioceseSettingDetails]`, `[Parish].[SaveSubStationDetails]` | `dbo.ParishDetails`; files `Attachments/ParishProfile` | `dbo.ParishDetails`, `Diocese.DioceseSetting`, `dbo.States_Full`, `dbo.Countries`, `dbo.UserDetails` |
| (all list pages) access level | `UserRights/GetAccessRights` | `[Diocese].[FetchAccessRights]` | - | `Diocese.ModuleRights` |

Counts: 18 page components in scope (14 routed screens + 2 orphaned settings components + 2 dead: `ViewDiocese`, charts); 36 distinct backend endpoints (incl. `UserRights/GetAccessRights`; 2 only from orphaned components) + 1 external API; about 40 stored procedures (helpers excluded), of which 6 are not in `old_procs`: `Content.GetCHMSSaintofTheDay`, `Diocese.DataImport_Vicariate_ValidateEmailUsernameDuplication`, `Diocese.DataImport_VicariateFinalDataMigrate`, `Diocese.DataImport_ParishFinalDataMigrate`, `Diocese.PastorHistoryUpdate`, `acutis.SaveParishSetupDetails`.

## 15. Highest-priority risks for the migration
1. **All in-scope endpoints are anonymous** and take DioceseId/ParishId/UserId/LoginUserId from the client; `GET api/Parish/GetParishDetailbyId` returns **decrypted parish-admin passwords** (`dbo.DecryptUserPassword`), and the UI echoes them into the edit form and loads them on the profile page.
2. Parish delete from the list is broken client-side (number passed as axios `params`); server delete cascades `IsDeleted=1` to every user of the parish.
3. Saving a parish from this portal resets parish-portal settings (FC*/registration flags, zone/language community, pastor history, mailing address).
4. Code generation: `IsManual` meaning inverted and handled inconsistently across save, templates and import validations; vicariate/parish prefixes truncated to 3 chars (`VARCHAR(3)`); count-based numbering collides after deletes; mission-parish duplicate check uses `Isdeleted=1`.
5. Imports: vicariate template and vicar validation tied to `DioceseId=1`; parish validation resets earlier errors; template errors swallowed; final migrate procedures not available for review.
6. Data bugs: vicariate start date posts the establishment date; mission parish saves the main parish id as pastor and shows/saves the main parish's state/country; dashboard upcoming events hard-coded, jubilee CASE unreachable, 29-Feb crash; diocese save resets `DioceseCategory`/`IsDioceseClosed`.
7. No transactions in any multi-table write; repositories swallow exceptions; files written under `wwwroot` without type/size validation and served publicly; GemBox key hard-coded; ACE OLEDB dependency.
8. Unsanitised HTML rendering (bishop message, announcements, saint summary, import errors); hard-coded production API URL and AES key in the frontend.

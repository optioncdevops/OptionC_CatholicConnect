# F. Reports, custom reports, print and export (Parish Portal)

Read-only legacy inventory for the migration. Scope: `src/pages/Report/**` (except the five sacramental report pages, area E), `src/pages/customReport/**`, `src/redux/reports/**`, `src/redux/RDLC/**`, the shared table / print / export components, the backend controllers `GeneralReportController`, `GeneralReportsController`, `RDLCReportController`, `CustomReportsController`, the `CHMS.RDLCDesign` project and the `.rdlc` files.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **DB** = the legacy database `optionccom_chms`, read with read-only `OBJECT_DEFINITION` / catalog / `SELECT` queries

Every statement below comes from a file read under `FE` / `BE` or a query run on the DB; `file:line` is given for rules and defects. "Not determined" marks the few points that could not be settled from the sources.

---

## 0. Cross-cutting facts of the area

### 0.1 Two kinds of report output

| Kind | Where the data is turned into a document | Library | Pages |
|---|---|---|---|
| **Grid report** (JSON list -> MaterialReactTable, client-side Excel / PDF / print) | Browser | `exceljs` + `file-saver` (Excel), `jspdf` + `jspdf-autotable` (PDF), `react-to-print` (print) | every report page except Mailing Labels; also every list page of the application that uses `components/mui/Table.jsx` (section 4) |
| **Server-rendered PDF** (RDLC -> PDF file on disk under `wwwroot`, URL returned, shown in an iframe or opened in a new tab) | API | `ReportViewerCore.NETCore` 15.1.17 (`Microsoft.Reporting.NETCore.LocalReport`), plus the unused packages `AspNetCore.Reporting` 2.1.0 and `AspNetCore.ReportViewer` 3.0.0.200103 (`BE\CHMS.API\CHMS.API.csproj:41-46`) | Mailing Labels (this area); the five sacramental certificates and the diocese Directory / Institute reports (`RDLCReportController`, data owned by areas E and the diocese portal) |

`GemBox.Spreadsheet` 39.3.30.1024 is referenced by `CHMS.API` and `CHMS.Framework` (`CHMS.API.csproj:43`, `CHMS.Framework.csproj:10`) and imported in `GeneralReportsController.cs:8` (`using GemBox.Spreadsheet;`), but **no report endpoint in this area calls it** (searched the four controllers, the three services and the repositories). Excel export is entirely client-side. Where GemBox is used elsewhere (imports) is for the area that owns the import pages; the new repo's decision D11 (every Excel file through `BSoft.XlsxForge`) applies to any server-side Excel that replaces the client-side export.

### 0.2 Parish scope and identity

- Every report page computes `parishId` in the browser: `userdata.objUserDetail.parishId` from the `login` slice, else `GetUserList.parishId` (decrypted from localStorage in `FE\constant\Common.jsx`), else `0`, and sends it as a query or body parameter. **No report endpoint derives ParishId from the token.** Any signed-in user (or, for the anonymous controllers, anyone) can read another parish's report by changing the id.
- `GeneralReportController` (`BE\CHMS.API\Areas\Parish\Report\GeneralReportController.cs:18-22`) has **no `[Authorize]` and no `[AllowAnonymous]`**; `Program.cs` sets no fallback policy (grep for `FallbackPolicy` / `RequireAuthorization` / `AddAuthorization` returns nothing), so all 22 actions are **anonymous**.
- `GeneralReportsController` (`BE\CHMS.API\Areas\Report\GeneralReportsController.cs:25`) and `RDLCReportController` (`BE\CHMS.API\Areas\Report\RDLCReportController.cs:20`) are explicitly `[AllowAnonymous]`.
- `CustomReportsController` (`BE\CHMS.API\Areas\CustomReports\CustomReportsController.cs:19`) is `[Authorize(JwtBearer)]`, the only protected controller of the area. Its ParishId / DioceseId still come from the client.
- Audit: no report writes audit columns. `SaveCustomReportDetails` declares `@LoginUserId` and never uses it (`Parish.SaveCustomReportDetails` line 21); `dbo.CustomReportDetails` gets no CreatedBy.

### 0.3 Menu rights

Menu rows in `Parish.ModuleFeatures` (query on the DB):

| FeatureID | Module / SubModule | Parent | RoutingUrl |
|---|---|---|---|
| 68 | Reports | 0 | (none, group) |
| 69 | General Reports | 0 | `#` (group) |
| 70 | Custom Reports | 69 | `custom-report-details` |
| 71 | Mailing Labels | 69 | `mailing-labels` |
| 72 | Birthday Reports | 69 | `birthday-reports` |
| 73 | Family Statistics | 69 | `family-statistics` |
| 74 | Member Statistics | 69 | `member-statistic` |
| 75 | Mass Requests | 69 | `mass-request` |
| 76 | Member Directories | 69 | `member-directories` |
| 77 | Member Notes | 69 | `notes-report` |
| 78 | Sacramental Reports | 0 | `#` (group; children 79-83 are area E) |
| 84 | Custom Report | 0 | `#` (group) |
| 95 | Tags | 69 | `view-tags` |
| 96 | Parish Member | 84 | `parish-member-custom-report` |
| 97 | Parish Ministries | 84 | `parish-ministries-custom-report` |

Routes with **no menu row** (reached only by navigation from another page): `active-members`, `inactive-members`, `religious-brothers-details`, `religious-sisters-details`, `pastor-details`, `family-report` (all opened from Member Directories through `dbo.MemberDirectories.PageURL`), `familymember/:familyId` (from Family Report), `Custom-Report`, `Custom-Report/:ReportId/:TypeId`, `view-Custom-Report-byId/:ReportId/:TypeId` (from Custom Report Details), `table-print` (from every grid's Print button).

None of the report pages checks `UserAccessRight`; there is no edit button to disable, and the custom-report Add / Edit / Delete buttons are rendered regardless of the right (`FE\pages\customReport\ViewCustomReportDetails.jsx:106-128`, no rights check in the file). Rights enforcement for this area is therefore the menu only.

### 0.4 Shared result and error handling

- Every controller action catches, logs through `new ErrorLog().WriteLog(ex)` and returns HTTP 200 with an empty `ResultArgs` (`GeneralReportController.cs:48-66` pattern). The client cannot distinguish a crash from "no data".
- `GeneralReportController` returns the whole `ResultArgs` (`statusCode`, `statusMessage`, `resultData`); the Redux thunks of `redux/RDLC/action/ReportAction.js` keep `response` (whole envelope) for the directory family and `response.resultData` for the birthday report.
- `GetMailingLabel` returns a **bare string** (the PDF URL), not `ResultArgs` (`GeneralReportController.cs:438`).
- All procedures run `SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED` (dirty reads), none is paged, none is searched server-side; the page loads the whole result and MaterialReactTable pages, sorts and filters in the browser.

### 0.5 Tables read by this area that belong to other areas

| Table | Owner area | Used by |
|---|---|---|
| `dbo.UserDetails` (members role 10, staff 1/7, pastors 4/6/11/12, religious 8/9), `dbo.Roles`, `dbo.UserRoleXref`, `dbo.Prefixes`, `dbo.UserPosition`, `dbo.CommunityforPriests`, `dbo.Assignments`, `dbo.Diocese`, `dbo.ParishDetails` | Members / platform | every report |
| `Parish.Families`, `Parish.FamilyUsers`, `Parish.FamilyRelationshipTypes`, `dbo.FamilyHistory` | Families (area B) | birthday, directories, family report, family statistics, mailing labels, custom reports |
| `Parish.MassRequest` | Mass requests | Mass Request report |
| `Parish.AssociateGroup`, `Parish.AssociateGroupMember`, `dbo.Communities`, `dbo.CommunityMembers`, `dbo.Commission`, `dbo.Commissioners`, `Parish.CouncilDetails`, `Parish.CouncilMemberDetails`, `dbo.ManagementRoles` | Ministries | Tags, Parish Ministries report |
| `dbo.BaptismDetails`, `Parish.HolyEucharistDetails`, `Parish.ConfirmationDetails`, `Parish.MatrimonyDetails`, `Parish.AnointingoftheSick`, `Parish.BereavementAndFuneralDetails`, `dbo.MemberSacramentsDetails` | Sacraments (area E) | custom Member report (type 1), custom Pastor / Religious report (types 4, 6, 7) |
| `Parish.InstitutionDetails`, `Parish.BasicEcclesialCommunity` | Institutions / BEC | directories (religious), custom Family report |
| `dbo.Countries`, `dbo.States_Full`, `dbo.Ethnicity`, `dbo.BloodGroups` | Lookups | custom reports |

Build order consequence: this area is **last**; it only reads, and every report depends on the new tables of families, members, ministries, sacraments and mass requests.

---

## 1. Grid reports under General Reports (menu 69)

All pages use `components/mui/Table.jsx` (section 4.1): client-side global search ("contains", shown by default), column sort / filter, 25 rows per page (10 / 25 / 50 / 100), toolbar "Export To:" Excel, PDF, Print. Default sort is the procedure's `ORDER BY`. No page has a server-side search, filter or paging.

### 1.1 Birthday Report (`birthday-reports`, FeatureID 72)

- Component `FE\pages\Report\birthdayReport.jsx`. Title "Birthday Report".
- Filters: "Date Range" (`DateRangePicker`, default last 6 months to today), "Filter" button. A commented-out Parish and User Role filter (lines 90-111) is dead.
- Columns: Family Name, Member Name, Date of Birth (`dob`, formatted `MM/dd` by the procedure).
- API: `POST GeneralReport/GetBirthdayReport` body `{ParishId, FromDate, ToDate}` on load (`:27-41`) but `{ParishId, StartDate, EndDate}` on Filter (`:46-60`). The DTO `GeneralReportFilter` has `StartDate`, `EndDate`, `ParishId` (`BE\CHMS.Models\Input\GeneralReportDTO.cs:16-20`), so **the initial load sends unknown fields, the procedure receives NULL dates and the "last 6 months" default is ignored**: the page shows all birthdays until Filter is pressed. Defect.
- Chain: `GeneralReportController.GetBirthdayReport` (anonymous) -> `GeneralReportService.GetBirthdayReport` -> `GeneralReportRepository.GetBirthdayReport` (`:28-50`, dates passed as `DbType.String`) -> `Parish.GetBirthdayReportDetails(@StartDate DATETIME, @EndDate DATETIME, @ParishId)`.
- Procedure: when both dates are 0 (never true for a date parameter unless `'1900-01-01'`), it returns all active members (`UD.Isactive=1 AND IsDeleted=0 AND ParishId=@ParishId`) with a CASE that ignores the dates; otherwise it compares `MONTH(Dob)*100+DAY(Dob)` between the same expression of the two dates (birthday within the day-of-year window, year ignored; a range that crosses New Year returns nothing). Sort `MONTH*100+DAY DESC`. Non-SARGable (function on the column), no index possible. Joins `parish.FamilyUsers` / `parish.Families` for the family name. Reads only members of the parish, no role filter (`CHMSRoleId` not tested: staff and pastors are included).
- Output: Excel / PDF / print "Birthday  Report" (two spaces in the name, `:144-146`).

### 1.2 Family Statistics (`family-statistics`, FeatureID 73)

- Component `FE\pages\Report\FamilyStatistics.jsx`. Title "Family Statistics Report".
- Filters: Year (select from support data), "Parish/Mission Parish" (select, "All" = -1), Filter.
- Defaults: `yearId: 2023` hard-coded (`:48,58`), not the current year. Defect.
- Columns: Month, New Families, Active Families, Inactive Families, Transferred Families. The procedure also returns `DeletedFamiliesCount`, not shown.
- API: `GET GeneralReport/GetFamilyStatisticsSupportData?YearId=0&ParishId` (DTO expects `Year`, so the year is always 0 -> current year), `GET GeneralReport/GetFamilyStatisticsReportData?yearId&parishId&selectedValue` (same DTO `FamilyStatisticsSupportDataFilter {Year, ParishId, SelectedValue}`: **`yearId` does not bind to `Year`, so the year filter never reaches the procedure and the report is always for the current year**. Defect, `FE\redux\reports\generalReports\action\FamilyStatisticsAction.js:30-40`, `GeneralReportRepository.cs:276`).
- Procedures:
  - `Parish.GetFamilyStatisticsSupportData(@Year, @ParishId)`: result set 1 = years from `ParishDetails.Establishmentdate` to today (recursive CTE, **fails with "maximum recursion 100" for a parish established more than 100 years ago** and returns nothing when `Establishmentdate` is NULL); result set 2 = the parish itself plus its substations (`IsSubstation`, `MainParishId`).
  - `Parish.GetFamilyStatistics(@Year, @ParishId, @SelectedValue)`: builds `#TempMonths` by `EXEC GetTwelveMonths` (a helper procedure), limits months to those completed in the year, then per month counts from `Parish.Families`: Active = registered before the month start and `IsActive=1`; New = registered in the month; Inactive = `IsActive=0` and `InactiveDate` in the month; Deleted = `IsDeleted=1` and `Deleted_Date` in the month; Transferred = `dbo.FamilyHistory` rows with `IsTransfer=1` grouped by `FORMAT(DateTo,'MMMM')` **ignoring the year** (all years are summed into each month) and joined by month name. Filters: `@SelectedValue=-1` -> parish and its substations; `=@ParishId` -> families with `SubParishId=0`; else `F.SubParishId=@SelectedValue`. `CONVERT(DATE, F.RegistrationDate)` in every predicate (non-SARGable), `GROUP BY ... Tras`, temp table and nested procedure call.

### 1.3 Member Statistics (`member-statistic`, FeatureID 74)

- Component `FE\pages\Report\MemberStatistics.jsx`. Title "Member Statistics Report". Filter: Date Range (default last 6 months), Filter.
- Columns: Family Name, Member Name, Email, Mobile Number, Date Of Birth, Registered Date, Address (= `PhysicalCity` only).
- API `POST GeneralReport/MemberStatisticsReport` body `{ParishId, FromDate, ToDate}` (initial load sends JS Date objects, Filter sends `MM/DD/YYYY` strings; DTO `MemberStatisticsReportFilterDTO` dates are DateTime). Thunk in `redux/reports/generalReports/action/ConfirmationReportAction.js:53`; state slice `ConfirmationReport` (shared with the sacramental reports of area E).
- Chain: `GeneralReportController.MemberStatisticsReport` -> `IReportServices.MemberStatisticsReport` (`BE\CHMS.Service\Services\ReportServices.cs`) -> `ReportRepository` (`:195-215`) -> `Parish.GetMemberStatisticsReport(@ParishId, @FromDate, @ToDate)`.
- Procedure: members of the parish (`@ParishId=-1` = all parishes) with `CAST(CreatedDate AS DATE) BETWEEN` the dates, **no role filter** (staff, pastors, religious are counted as "members"), `ORDER BY FORMAT(CreatedDate,'MM/dd/yyyy') DESC` (a string sort: 12/31/2020 sorts after 01/01/2024). It is not a statistic: it is the list of users created in the window ("Registered Date" = `UserDetails.CreatedDate`).

### 1.4 Mass Request report (`mass-request`, FeatureID 75)

- Component `FE\pages\Report\MassRequest.jsx`. Title "Mass Request Report". Filter: Date Range (last 6 months), Filter.
- Columns: Family Name, Member Name, Dedicated To (`name` = `MassDedicatedTo`), Email, Mobile Number, Mass Intention, First Choice Date, Second Choice Date.
- API `GET GeneralReports/GetMassCardRequestReport?ParishId&FromDate&ToDate` (`FE\redux\reports\generalReports\action\MassRequestReportAction.js:10`). Note the **plural controller** `GeneralReportsController` (`Areas/Report`, `[AllowAnonymous]`); the singular controller has the same action name `GetMassCardRequestReport` (`GeneralReportController.cs:96-118`) that the parish app never calls.
- Chain: `GeneralReportsController.GetMassRequestDetailsAsync` -> `IReportServices.GetMassRequestDetailsAsync` -> `ReportRepository` (`:355-375`) -> `Parish.GetMassRequestDetailsReport(@ParishId, @FromDate varchar(50), @ToDate varchar(50))`.
- Procedure: `Parish.MassRequest` left-joined to `Parish.Families` and `dbo.UserDetails`, `IsDeleted=0`, `CAST(CreatedDate AS DATE) BETWEEN` the dates. **`@ParishId` is declared and never used in the WHERE: the report returns the mass requests of every parish.** Security hole / defect (`Parish.GetMassRequestDetailsReport` lines 55-59). Returns `AdditionalInformation`, `UserId`, `ParishId` that the grid does not show. No sort.

### 1.5 Member Notes report (`notes-report`, FeatureID 77)

- Component `FE\pages\Report\NotesReport.jsx`. Title "Member Notes Report". Filter: Date Range, Filter.
- Columns: Member Name, Email, Mobile Number, Notes (cell shows the first 25 words + "..."; the export gets the full plain text because the page strips the HTML with `DOMParser` before binding, `:31-41`).
- API `POST GeneralReport/MemberNotesReport` `{ParishId, FromDate, ToDate}` -> `ReportRepository` (`:221-240`) -> `Parish.GetMemberNotesReport`: members (`CHMSRoleId=10`) of the parish with non-empty `UserDetails.Notes`, created in the window, `REPLACE` of `<p>` tags only (other HTML remains, hence the client-side strip), sorted by the formatted created date string DESC. Email = `MemberEmail`.

### 1.6 Member Directories (`member-directories`, FeatureID 76) and the six directory pages

- Component `FE\pages\Report\MemberDirectories.jsx`: a grid of links (Report Name -> `window.open(pageURL, "_blank")`, Description) loaded by `GET GeneralReport/GetMemberDirectories` (no parameter) -> `GeneralReportRepository.GetMemberDirectories` (`:55-74`, `ActionId=5`) -> `Parish.GetMemberDirectories` ActionId 5 -> `SELECT ... FROM dbo.MemberDirectories` (a seed table of report name, description and relative page URL; rows: see section 3). The grid itself has Excel / PDF / print buttons (exporting the list of links).
- The six target pages share one procedure, `Parish.GetMemberDirectories(@ActionId, @ParishId, @FamilyID)`, and one repository that passes the ActionId as a literal (`GeneralReportRepository.cs:83,107,130,153,176,352`):

| Route | Component | API (`GET GeneralReport/...?ParishId`) | ActionId | Title / export name | Columns shown | Procedure filter |
|---|---|---|---|---|---|---|
| `active-members` | `ActiveMemberReport.jsx` | `GetActiveMemberReport` | 1 | "Member Details" | Family Name, Member Name ("Last, First Middle"), Gender, Mobile Number, Email, Date of Birth, Marital Status | `IsActive=1 AND IsDeleted=0 AND ParishId AND CHMSRoleId=10`, `ORDER BY FirstName` |
| `inactive-members` | `InActiveMemberReport.jsx` | `GetInActiveMemberReport` | 2 | "InActive Member Details" / export "Member Directories" | same | `IsActive=0 AND IsDeleted=0 AND ParishId AND CHMSRoleId=10`, Member Name "First Middle Last" (different format from the active list) |
| `religious-brothers-details` | `ReligiousBrothers.jsx` | `GetReligiousBrothersReport` | 3 | "Religious Men" / "Religious Men Details" | First Name, Last Name, Mobile Number, Email, Date of Birth, Community Name, Parish Name, Position Name, Responsibility, Institution Representing | `CHMSRoleId=8`, active, parish; joins `UserPosition`, `Diocese`, `Parish.InstitutionDetails`, `CommunityforPriests`, `Assignments` (`ISNULL(A.IsDelete,0)=0` in the WHERE turns the LEFT JOIN into an inner join only when the assignment is deleted) |
| `religious-sisters-details` | `ReligiousSisters.jsx` | `GetReligiousSistersReport` | 4 | "Religious Women" | same | `CHMSRoleId=9` |
| `pastor-details` | `PastorDetails.jsx` | `GetPastorDetailsReport` | 6 | "Pastor Details" | same | `CHMSRoleId=6` only (associate 11 / assistant 12 / bishop 4 excluded) |
| `family-report` | `customReports/FamilyReport.jsx` | `GeFamilyDetailsReport` (sic) | 7 | title **"Pastor Details"** (copy-paste defect, `FamilyReport.jsx:89`), export "Family Details" | Family Name (link -> `/familymember/{familyID}` in a new tab), Head of Family, Family Card Number, Total Members, Telephone Number, Registered Date, Status | `Parish.Families` of the parish, not deleted, with a correlated count of non-deleted members; `SELECT DISTINCT`, no sort |
| `familymember/:familyId` | `FamilyMemberReport.jsx` | `GetFamilyMemberDetailsReport?ParishId&FamilyId` | none (else-branch `@ParishId>0 AND @FamilyID>0`) | title **"Pastor Details"** (defect, `FamilyMemberReport.jsx:63`), export "Member Details" | Member Name, Date Of Birth, Relationship, Mobile Number, Member Code, Email | builds a CSV of the family's user ids with `STUFF ... FOR XML`, then `UserId IN (SELECT item FROM dbo.SplitString(@UserId,','))` instead of a join; left-joins `Parish.AssociateGroupMember` / `AssociateGroup` for a `GroupName` not shown (and duplicates a member in several groups, hidden by `DISTINCT`); **does not check `ParishId`** on the members, so any family of any parish can be listed by id |

- Active / Inactive definitions used by this area: **member = `UserDetails.CHMSRoleId = 10`; active = `UserDetails.IsActive = 1`; inactive = `IsActive = 0`; deleted rows (`IsDeleted = 1`) never appear.** Family status = `Parish.Families.IsActive` ("Active" / "Inactive").
- The Religious Brothers / Sisters / Pastor pages hold dead imports (`DateRangePicker`, `FilterButton`, `useFormik`, `moment`) and render no filter.
- `ReligiousBrothers.jsx:34-44` copies the list into local state in an effect that depends on its own state (re-runs on every change; harmless but wasteful).

### 1.7 View Tags (`view-tags`, FeatureID 95)

- Component `FE\pages\Report\Tags.jsx`. Title "View Tags". The "tags" are not a tags table: the page is a membership viewer over the ministries.
- Field "Ministries" (select, `:30-37`): 1 Association, 3 Birthday, 4 Communities, 5 Commission, 6 Family (option 2 "Age Group" exists only in the title switch, `:175`, not in the options: dead). Second field depends on the choice: for 3 a Date Range, otherwise a mandatory select "Association" / "Community" / "Commission" / "Family" loaded by `GET GeneralReport/GetTagReportSupportData?TagId&ParishId`. Filter button.
- Columns by tag: 3 -> Family Name, Member Name, Date of Birth (it dispatches the **Birthday report** thunk `getBirthdayReportDetails`, `:200-208`, and reads `state.Report.BirthdayList`); 6 -> Member Code, Member Name, Email, Mobile Number, Registered Date; 1 / 4 / 5 -> Member Name, Role, Status, Date of Joining.
- Data: `GET GeneralReport/GetTagReportData?TagId&FilterId&ParishId` -> `GeneralReportRepository.GetTagReportData` (`:219-243`, also passes `FilterValue`) -> `Parish.GetTagReportData(@ParishId, @TagId, @FilterId, @FilterValue)`.
- Procedure facts: for tag 1 with `@FilterId=0` it returns **every association member of every parish** (the `UD.ParishId=@ParishId` predicate is commented out in all branches, lines 32, 62, 79, 89); `@ParishId` is never applied; `@FilterValue` is unused. Status text: 1 Active, 2 Inactive, 3 Exit, else Active. Role name from `dbo.ManagementRoles`. Tag 6 (family): members of the family with non-empty names, `RegisteredDate = UserDetails.CreatedDate` (raw datetime, shown unformatted). Tags 2 and 3 have no branch (3 is served by the birthday procedure in the page).
- Support procedure `Parish.GetTagReportSupportData(@ParishId, @TagId)`: tag 1 -> `Parish.AssociateGroup` of the parish; 4 -> `dbo.Communities` of the parish, with a pointless derived table joined on `AG.ParishId = T.DioceseId`; 5 -> `dbo.Commission`, column aliased `ValueName` instead of `Value` (so the **Commission dropdown shows empty labels**; `TagSupportData` has `Id, Value` only, `GeneralReportDTO.cs:62-66`); 6 -> `Parish.Families`.
- Page load fires `GetTagDetailsAsync` with `FilterId: 0` for tag 1 (`:70-81`): the unfiltered cross-parish list above is the default content of the page.

### 1.8 Mailing Labels (`mailing-labels`, FeatureID 71)

- Component `FE\pages\Report\MailingLabels.jsx`. Title "Mailing Labels". Fields: "Target Users" (select from `GET GeneralReport/GetMailingLabelDropDownData?parishId&Id&Filter&CHMSRoleId` -> `Parish.FetchRolesForReport(@ParishId)` = `dbo.Roles WHERE ParishId=@ParishId AND IsDelete=0`; the hard-coded `options` list (-1 All Family, 10 All Members, 7 All Staff, 4 All Active Users, 6 All Pastor, 8 All Brothers, 9 All Sisters, `:35-43`) is dead), "Label Format" (mandatory flag on the control but `validationSchema: Yup.object({})` so nothing is validated): 1 "To the [Family Name] family", 2 "[User First Name] [User Last Name]", 3 "[User First Name] [User Last Name] Only (With no address information)", 4 "To the [Family Name] family (With no address information)", 5 "[Family Name] (With no address information)". Button "Generate Labels".
- Submit: `GET GeneralReport/GetMailingLabel?targetUsers&labelFormet&cHMSRoleId&parishId` (`targetUsers` = 1 when -1 else the role id; `cHMSRoleId` = 0 when -1 else the role id). The response is the relative URL of the generated PDF; the page prefixes it with the API origin (`Config().baseURL.split("/api")[0]`) and shows it in a 500 px `react-iframe` (`:132-139`).
- Backend `GeneralReportController.GetMailingLabel` (`:415-439`, anonymous): calls `Parish.ParishMailingLabel(@CHMSRoleId, @LabelFormet, @ParishId, @TargetUsers)` through `GeneralReportRepository.GetMailingLabel` (`:296-320`), then binds the list to `wwwroot\RDLCReports\MailingLabels.rdlc` (data set `dslablebinding`), renders PDF with `LocalReport.Render("PDF")` and writes `wwwroot\RDLCReportExportPDF\MailingLabels\MailingLabels_yyyyMMddHHmmss.pdf` (`BE\CHMS.API\Data\ReportConfig.cs:7-48`). The file is served as static content from `wwwroot`: **anyone with the URL (guessable: name + timestamp) can download any parish's address list; files are never deleted.**
- Procedure `Parish.ParishMailingLabel`: `@TargetUsers` is documented in the header but **never used** (the role filter is `@CHMSRoleId`, 0 = all roles). Format 1: family labels built from `dbo.UserDetails` joined to `FamilyUsers` / `Families`, **one label per member** (not per family), `AddressTo = 'To the ' + FamilyName + 'Family'` (missing space before "Family"), address from the member's `PhysicalAddress1`/`2` but city / state / zip from the **family** (`F.PhysicalCity`, `F.PhysicalState` (an id, not a name), `F.Zip`); does not require `IsActive`. Formats 4 / 5: one row per member with only `AddressTo` (again per member, so a family of five prints five labels). Format 2: active users of the parish, name + member address (state = `ud.PhysicalState` id). Format 3: name only. No sort. No `IsActive` filter on 1, 4, 5. Returns `FamilyName` extra on format 1.
- Label layout (`MailingLabels.rdlc`, read as XML): the body is one `Tablix1` whose single column is 2.74167 in wide and whose detail row is 1 in high; each cell holds `Rectangle1` with one text box (2.45333 x 0.9075 in) whose value is `AddressTo <br/> Address <br/> City <br/> State <br/> Zip` (HTML line breaks), plus a 0.12 in spacer `Rectangle2`. Report `Width` 2.74167 in, page margins left 0.19 in, top / bottom 0.5 in, `ColumnSpacing` 0.12 in, **no `PageWidth` / `PageHeight` / `RightMargin` and no `<Columns>` element** (so one column). The cell size matches an **Avery 5160 / 8160 label (2.625 x 1 in, 3 x 10 per Letter sheet)**, but with a single column the renderer prints one label per row down the left edge of a default Letter page: the sheet layout is not reproduced. One fixed layout; no label-size choice in the UI; the five text formats are the only options. Formats 3, 4, 5 return only `AddressTo`, so the other four fields render as empty lines.

---

## 2. Custom reports

### 2.1 Pre-built "custom" reports under menu 84

These are fixed grid reports, not the builder.

**Parish Member Report** (`parish-member-custom-report`, FeatureID 96, `FE\pages\Report\customReports\ParishMemberDetails.jsx`). Filters: Registered Date Range (default last 6 months), Date of Birth Range, Gender (Male 0 / Female 1), Marital Status (Single 1 / Married 2), Filter. Columns: Family Name, Member Name, Role, Email, Mobile Number, Date Of Birth, Registered Date, Address (city), Status. API `POST GeneralReport/CustomReportParishMember` `{ParishId, FromDate, ToDate, DOBFromDate, DOBToDate, Gender, MaritalStatus}` -> `ReportRepository` (`:385-408`; empty DOB dates are replaced by today-120 years / today, `Gender`/`MaritalStatus` default `-1` in the form but `parseInt(...) || 0` sends **0** when "all", and 0 = Male, so "all genders" filters to **Male**; `MaritalStatus 0` matches nobody unless the procedure's `-1` test is met: it is not, so the unfiltered call returns only rows with `MaritalStatus=0`, which the display maps nowhere. Defect, `ParishMemberDetails.jsx:147-148`) -> `Parish.GetCustomReportParishMember(@ParishId, @FromDate, @ToDate, @DOBFromDate, @DOBToDate, @Gender, @MaritalStatus)`: `UserDetails` of the parish (any role; role name shown), `IF @FromDate=NULL` (always false, NULL comparison) dead code, CASE-wrapped non-SARGable predicates, sort `FamilyName, FORMAT(CreatedDate) DESC`.

**Parish Ministries Report** (`parish-ministries-custom-report`, FeatureID 97, `ParishMinistriesDetails.jsx`). Filter: Ministry (1 Associations, 2 Commissions, 3 Communities, 4 Councils; default -1 = all; the page sends `parseInt(value) || 0`, which keeps -1 and sends 0 only for an empty value; 0 and -1 both fall into the procedure's "all" branch). Columns: Ministry, Ministry Name, Ministry Head, Ministry Status, Date Established. API `POST GeneralReport/GetCustomReportParishMinistries` `{ParishId, Ministry}` -> `ReportRepository` (`:410-432`) -> `Parish.GetCustomReportParishMinistries(@ParishId, @Ministry)`: four branches (1 `Parish.AssociateGroup`, 2 `dbo.Commission`, 3 `dbo.Communities`, 4 `Parish.CouncilDetails`) and a `UNION ALL` of all four otherwise; head = members with `RoleId=1` concatenated with `STUFF ... FOR XML PATH`; status 1 Active, 2 Inactive, else "COMPLETED" (councils: ''); dates as `CONVERT(varchar, ..., 101)`. The council branch of the union aliases the head column `AdminName` in the community part (line 134) so **column names differ between union parts**; SQL Server takes the first part's names, so the output is fine, but it shows the copy-paste.

### 2.2 Custom report builder (`Custom-Report-Details`, FeatureID 70, and the `Custom-Report*` routes)

**List page** `FE\pages\customReport\ViewCustomReportDetails.jsx` ("Custom Report Details"):
- `GET CustomReports/GetCustomReportsDetailsById?ReportId=0&ParishId` (TypeId / DioceseId omitted -> 0). Grid (shared `Table`, with Excel / PDF / print): actions Edit, Delete, View; Code, Report Name (link = Edit), Report Type, Report Description.
- Header button "Create Report" opens a menu: Create Family Report (type 3), Create Member Report (1), Create Staff Report (2), Create Religious Men (6), Create Religious Women (7). The links are `/custom-report/ ${encryptId(0)}/${encryptId(TypeId)}` with a **space after the slash** (`:222-242`); the route is declared as `Custom-Report/:ReportId/:TypeId` (React Router matches case-insensitively, and the leading space becomes part of `:ReportId`, which decrypts to NaN -> 0, so it works by accident).
- Delete: `AlertDialog("Are you sure to delete this record?")` then `POST CustomReports/DeleteCustomReportDetails {reportId, parishId}`; toasts "Deleted successfully" (200) / "Unable to Delete" (500) written in the UI (`:44-52`).
- Ids in the URL are encrypted with `useEncryption` (AES in the browser, `FE\hooks\useEncryption`; key in the bundle, same pattern as the Diocese inventory).

**Builder page** `FE\pages\customReport\index.jsx` (routes `Custom-Report`, `Custom-Report/:ReportId/:TypeId`; title "Create Member / Staff / Family / Religious Men / Religious Women Report"):
- Three accordions: "Report Columns" (a `TransferList` "Available Columns" -> "Columns in Report", grouped by category, order kept; options from `GetCustomReportsDetailsById` result `customColumns`, selected ids from `customColumnOption[0].columnData`), "Report Data" (Export to Excel icon + "Refresh Data" button + a plain MUI table `CustomReportDataTable.jsx` with client paging 10 / 25 / 100 / 150 and the columns returned by the server), "Save Report" (Report Name, required, maxLength 50; Report Description, maxLength 500; Save; Cancel -> list).
- Validation (Yup): `target` (columns) required, `txtReportName` required, message "This field is required". Refresh clears the name error so a report can be previewed before it is named.
- "Refresh Data": `GET CustomReports/GetCustomReportsRefreshData?typeId&columnData&parishId` (`columnData` is the comma-separated list of `CustomReportColumnsId`).
- Save: `POST CustomReports/SaveCustomReportDetails {reportId, reportName, reportDescription, columnData, parishId, typeId}`. Toasts in the UI: 200 "Saved successfully" -> navigate to the list; -99 "Report Name already exist"; 500 "Unable to save" (`index.jsx:89-101`).
- Excel export of the preview: `useExcelExport` hook (`FE\hooks\useExcelExport.jsx`, a copy of the ExcelJS layout of the shared table, section 4.3); columns = `customeReportColumnResults` (`columnName` -> header, `databaseName` -> key), rows = `familyandMemberCustomeDetailsResults`; workbook name by type ("Member Report", "Staff Report", "Family Report", "Religious Men Report", "Religious Women Report"). No PDF, no print for the builder preview.
- The export button is disabled when `familyandMemberCustomeDetailsResults === 0` (an array is never `=== 0`), so it is always enabled.

**View page** `partials/ViewCustomReportById.jsx` (`view-Custom-Report-byId/:ReportId/:TypeId`): loads the definition, calls Refresh with the stored `columnData`, shows the same table and Excel button, "View Member / Staff / Family Report" (types 6 / 7 fall to "View Report"), Cancel.

**Backend** (`CustomReportsController`, `[Authorize]`, `BE\CHMS.API\Areas\CustomReports\CustomReportsController.cs`) -> `CustomReportsServices` -> `CustomReportsRepository`:

| Action | Verb | Repository | Procedure |
|---|---|---|---|
| `GetCustomReportsDetailsById(ReportId, parishId, TypeId, DioceseId)` | GET | `FetchDatabyClass<CustomeRepoertColumns>` (XML result deserialised, `CustomReportsRepository.cs:21-42`) | `Parish.CustomReportDetailsById` |
| `GetCustomReportsRefreshData(CustomReportFilterData)` | GET | `QueryMultipleAsync`, two result sets (columns, rows as `object`) (`:44-75`) | by `TypeId`: 1 `Parish.GetFamilyandMemberCustomDetails`; 2 or 5 `Parish.GetStaffCustomDetails`; 3 `Parish.GetFamilyCustomDetails`; else (4, 6, 7) `Parish.GetPastorCustomDetails` |
| `SaveCustomReportDetails(CustomeDetails)` | POST | `ExecuteScalarAsync<long>` ActionId 1 (`:77-103`) | `Parish.SaveCustomReportDetails` |
| `DeleteCustomReportDetails(CustomeDetails)` | POST | ActionId 2 (`:104-123`) | `Parish.SaveCustomReportDetails` |

Service status mapping: save `>0` -> Success, `-99` -> AlreadyExist ("Exist" message), else SaveFailed; delete `200` -> Success (`CustomReportsServices.cs:72-110`). `ParishId` and `DioceseId` are passed as `DbType.String` to an `INT` parameter (`CustomReportsRepository.cs:52-53`, implicit conversion).

**Definition storage** (`dbo`, shared with the diocese portal, which uses `ParishId = 0` and `DioceseId`):
- `dbo.CustomReportColumns` (`CustomReportColumnsId bigint`, `TypeId int`, `ColumnCategories nvarchar`, `CategoriesOrderBy int`, `ColumnName nvarchar` (label), `DatabaseName nvarchar` (**the SQL column alias that is concatenated into dynamic SQL**), `OrderBy int`): the catalogue of selectable fields per report type, 183 rows: type 1 Member 50 columns in 5 groups (Family Details 5, Member Details 10, Physical Address 5, Mailing Address 5, Sacraments 25); type 2 Staff 23 (Staff Details 11, Contact Information 2, two address groups); type 3 Family 20 (Family Details 10 + addresses); type 4 Pastor 23 (Pastor Details 13 + addresses); type 5 diocese Staff 21; type 6 Religious Men 23 (ids 142-187, interleaved with type 7); type 7 Religious Women 23 (ids 155-182). Columns 149 "Name of Parish", 150 "Name of Mission Parish" and 152 "Designation" (type 6) are hidden for a parish user (`CustomReportDetailsById` line 57). `DatabaseName` values are the aliases of the fixed sub-selects, e.g. `ParishName`, `MissionParishName`, `PositionName`.
- `dbo.CustomReportDetails` columns: `ReportId int`, `ReportCode nvarchar(200)`, `ReportName nvarchar(500)`, `ReportDescription nvarchar(max)`, `CustomColumn nvarchar(max)`, `IsActive int`, `IsDeleted int`, `ParishId int`, `TypeId int`, `DioceseId int`. 9 rows in the legacy DB (types 1, 3, 4, 6, 7), 132 ref rows; the UI limits the name to 50 and the description to 500 characters, the table allows 500 / unlimited.
- `dbo.CustomReportDetails` (`ReportId`, `ReportCode`, `ReportName`, `ReportDescription`, `CustomColumn` (CSV of column ids, the authoritative copy), `ParishId`, `DioceseId`, `TypeId`, `IsActive`, `IsDeleted`): one row per saved report.
- `dbo.CustomReportDetailsRef` (`ReportId`, `OrderBy`, `CustomColumn`): the same CSV normalised with `dbo.SplitString`, rewritten on every save, read only by the `IsSelected` subquery of `CustomReportDetailsById` (and that subquery uses `c2.CustomReportColumnsId in (crr.CustomColumn)`, a single-value `IN`, fine).
- `Parish.CustomReportDetailsById`: returns one XML document (`FOR XML PATH('CustomReport')`) with the report header(s) and the column groups with `IsSelected` flags. With `@ReportId=0` it lists the reports of the parish (`ParishId=@ParishId`) or, when `@ParishId=0`, the diocese's. Report type names: 1 Member, 2 Staff, 3 Family, 4 Pastor, 5 Staff (diocese), 6 Religious Men, 7 Religious Women.
- `Parish.SaveCustomReportDetails`: generates `ReportCode` = prefix by type (`CR/MR/PAR`, `CR/SR/PAR`, `CR/FR/PAR`, `CR/PR/DIO`, `CR/SR/DIO`, `CR/RMR/DIO`, `CR/RWR/DIO`) + `-{ParishId or DioceseId}/{running number padded}` where the running number is `COUNT(active reports of the scope)+1` (**reuses a number after a delete**, since deleted rows keep `IsActive=1` and the count uses `IsActive` while the dup check uses `IsDeleted`); unique name per scope (`-99`); insert / update of header and ref rows **without a transaction**; delete = `IsDeleted=1`. Returns 200 / -99 as a single-column result set.

**How the SQL is built (dynamic SQL)**: each `Get*CustomDetails` procedure (1) splits `@ColumnData` with `dbo.StringSplit`, (2) returns result set 1 = `ColumnName, DatabaseName` of the chosen columns, (3) builds `@SelectedColumns` as the comma-joined `DatabaseName` values, (4) executes `sp_executesql` of `'SELECT ' + @SelectedColumns + ' FROM (<fixed sub-select of all possible columns> WHERE ... ParishId = ' + CAST(@ParishId AS NVARCHAR) + ') AS Subquery'`. Injection analysis:
- `@ColumnData` itself is **not** concatenated; it only selects rows of `dbo.CustomReportColumns`, so the projected names come from the catalogue table, not from the request. An attacker cannot inject through the column list unless they can write `DatabaseName` (no UI does).
- `@ParishId` / `@DioceseId` / `@TypeId` are `INT` parameters cast to text: not injectable, but the parish id is the client's.
- Result: **no SQL injection through this API**, but the design is dynamic SQL, `sp_executesql` without parameters, no plan reuse, and the fixed sub-select joins every sacrament table for every member whatever columns are chosen (type 1: 24 LEFT JOINs, including four to `ParishDetails` and two to `FamilyUsers`; sacrament tables are LEFT JOINed on `UserId` so a member with two baptism rows is duplicated). `GetFamilyandMemberCustomDetails` restricts to `CHMSRoleId = 10`; `GetStaffCustomDetails` to roles 1 / 7 with `R.TypeId IN (2,0)` and `IsAdmin = 0`; `GetFamilyCustomDetails` to `Parish.Families` (the "Mailing" address columns are the **head's physical address**, lines 63-67, a defect); `GetPastorCustomDetails` to roles 8 (type 6), 9 (type 7), else 6 / 4 / 11 / 12, in the diocese when `@ParishId=0` else in the parish.
- Age = `DATEDIFF(YEAR, DOB, GETDATE())` (year difference, not completed years: a person born on 31 December is "1" on 1 January). Dates are formatted as `MM/dd/yyyy` strings in SQL.

**`DynamicForm` schema** (17 tables: `CategoryDetails`, `Controls`, `FieldMapping`, `FormCategory`, `Forms`, `FormsAccess`, `InputDefaultValues`, `InputType`, `OnlineForm_Diocese_8`, `OnlineForm_Diocese_121`, `Ref_FormFrequencyType`, `Ref_FormGroupMembers`, `Ref_StaffRecordsCount`, `Sections`, `SMS_SPHistory`, `TemplateAccess`, `UserTypes`; 61 procedures): it is **not** part of the custom report builder. `sys.sql_expression_dependencies` shows **0** objects outside the schema that reference a `DynamicForm` object; in `BE` the only code that names it is the separate **`CHMS.eForms`** project (`Areas/OnlineForms/Controllers/{DynamicForm,OnlineForms,StaffOnlineForms,NewOnlineForm,ParentOnlineForms,StudentOnlineForms}Controller.cs`, `Data/DynamicFormRenderRepository.cs`, `FieldMappingRepository.cs`, `NewOnlineFormRepository.cs`) and `CHMS.DBEngine/DBServerHandler.cs`; `CHMS.Framework/StroredProc.cs` holds no `DynamicForm` constant. It is the e-forms / online form builder (menu 99 "E-Forms", route `formcard`), owned by whichever area covers e-forms, and the per-diocese generated tables `OnlineForm_Diocese_{id}` show it creates tables at run time. The five `Get*CustomDetails` procedures and the two definition procedures reference only `dbo.CustomReport*`, `dbo.StringSplit`, `dbo.SplitString` and the data tables listed above.

---

## 3. Database object index

Row counts from `sys.partitions`; "keys" = primary key present / number of indexes / foreign keys (`sys.indexes`, `sys.foreign_keys`). The new database `optionccom_parish` (listed with the catalog query of the brief) holds no report, custom-report, family, ministry, sacrament or mass-request object yet: `dbo.{Country, Diocese, Parish, ParishClergy, Role, State, UserDetails, UserRole, Vicariate}`, `Parish.{ModuleFeature, ModuleRight}`, the `Diocese.*` and `ParishAcutis.*` objects and the password functions. So nothing of this area is "Reuse" except `dbo.UserDetails` / `dbo.Parish` / `dbo.Role` as the data sources that replace `dbo.UserDetails` / `dbo.ParishDetails` / `dbo.Roles`.

| Object | Type | Used for | Rows | Keys / indexes / FKs | Classification |
|---|---|---|---|---|---|
| `Parish.GetBirthdayReportDetails` | P | birthday list | - | - | **Replace**: `Parish.usp_Report_Birthday` with a SARGable day-of-year predicate (persisted computed column `BirthDayOfYear` or `DATEFROMPARTS` comparison), year-crossing ranges, paged |
| `Parish.GetMemberDirectories` | P | 7 directory lists + family members (ActionIds 1-7, else-branch) | - | - | **Replace**: `Parish.usp_Report_Directory` (one list per type, one name format, parish-checked family drill-down), paged |
| `Parish.GetTagReportSupportData`, `Parish.GetTagReportData` | P | tag viewer lookups and membership lists | - | - | **Merge** into the Ministries feature's member-list procedures with a ParishId filter (`Parish.usp_Report_MinistryMember`); the "tags" page becomes a ministry membership report |
| `Parish.GetFamilyStatisticsSupportData`, `Parish.GetFamilyStatistics`, `dbo.GetTwelveMonths` (recursive-CTE month list) | P | family statistics | - | - | **Replace**: one `Parish.usp_Report_FamilyStatistics` with an inline month tally, year-aware transfer count, establishment-year list without recursion, no temp table |
| `Parish.GetMemberStatisticsReport` | P | registered members list | - | - | **Merge** with the member list (`Parish.usp_Report_Member` with a created-date filter) |
| `Parish.GetMemberNotesReport` | P | notes list (22 users have notes) | - | - | **Migrate** (`Parish.usp_Report_MemberNotes`), strip HTML on the server, paged |
| `Parish.GetMassRequestDetailsReport` | P | mass requests by date | - | - | **Replace**: list action of `Parish.usp_MassRequest_Manage` with the ParishId filter the legacy omits |
| `Parish.ParishMailingLabel`, `Parish.FetchRolesForReport` | P | labels, role list | - | - | **Replace**: `Parish.usp_Report_MailingLabel` (one row per family for family formats, state name instead of id, active filter, sorted); roles from `dbo.Role` |
| `Parish.GetCustomReportParishMember`, `Parish.GetCustomReportParishMinistries` | P | the two fixed reports | - | - | **Migrate** as `Parish.usp_Report_Member` / `Parish.usp_Report_Ministry` with `-1 = all` handled in the API, paged |
| `Parish.CustomReportDetailsById`, `Parish.SaveCustomReportDetails` | P | definition CRUD (XML out, CSV in) | - | - | **Replace**: `Parish.usp_CustomReport_Manage` (ActionIds 1 insert, 2 update, 3 delete, 4 get, 5 list, 6 column catalogue), table-valued column list, transaction, audit columns, code from a counter table |
| `Parish.GetFamilyandMemberCustomDetails`, `Parish.GetStaffCustomDetails`, `Parish.GetFamilyCustomDetails`, `Parish.GetPastorCustomDetails` | P | dynamic SQL executors | - | - | **Replace**: see risk R1 (static procedure per type returning every catalogue column, projection in the API) |
| `dbo.CustomReportColumns` | U | field catalogue | 183 | PK, 1 index, 0 FK | **Migrate** as `Parish.CustomReportColumn` seed script (ids kept, add `IsParishVisible` instead of the hard-coded 149/150/152) |
| `dbo.CustomReportDetails` | U | saved reports | 9 | PK, 1 index, 0 FK | **Migrate** as `Parish.CustomReport` with FK to `dbo.Parish`, audit columns, `UX_CustomReport_Parish_Name` |
| `dbo.CustomReportDetailsRef` | U | normalised column list | 132 | PK, 1 index, 0 FK | **Migrate** as `Parish.CustomReportColumnRef` (FKs to report and column; drop the CSV copy) |
| `dbo.MemberDirectories` | U | 6 link rows (`/active-members`, `/inactive-members`, `/religious-sisters-details`, `/religious-brothers-details`, `/pastor-details`, `/family-report`) | 6 | PK | **Not Required** (a fixed type list in the page) |
| `dbo.StringSplit`, `dbo.SplitString` | TF | CSV splitting | - | - | **Not Required** (`STRING_SPLIT` or table-valued parameters) |
| `dbo.GetReportCommonDetails`, `Parish.Get{Baptism,Matrimony,Confirmation,Communion,BereavementAndFuneral}Certificate`, `Diocese.GetDirectoryReportDetails`, `Diocese.GetInstituteReportDetails` | P | RDLC data (area E / diocese portal) | - | - | listed for the endpoint index only; owned by area E and the diocese migration (the hard-coded "Boscosoft" disclaimer and the empty `DigitalSign` go to a `Parish.ReportSetting` table if certificates are kept) |
| `dbo.UserDetails` | U | people (713 rows: 522 members, 448 active members) | 713 | PK, 1 index | **Reuse** `dbo.UserDetails` of the new DB (owner: members) |
| `Parish.Families` / `Parish.FamilyUsers` | U | families (196) / membership (522, **no PK, no index**) | 196 / 522 | PK / none | owner area B (Reuse of its new tables) |
| `dbo.FamilyHistory` | U | transfers (199) | 199 | PK | owner area B |
| `Parish.MassRequest` | U | mass requests (23, **no PK, no index**) | 23 | none | owner: mass requests |
| `Parish.AssociateGroup` / `AssociateGroupMember`, `dbo.Communities` / `CommunityMembers`, `dbo.Commission` / `Commissioners`, `Parish.CouncilDetails` / `CouncilMemberDetails`, `dbo.ManagementRoles` | U | ministries | 36 / 81, 29 / 38, 24 / 30, 36 / 65, 9 | PK, 1 index each, 0 FK | owner: ministries |
| `dbo.ParishDetails`, `dbo.Roles` | U | parish header, roles | 67, 21 | PK | **Reuse** `dbo.Parish`, `dbo.Role` |
| sacrament and lookup tables of section 0.5 | U | custom report sources | - | - | owned by their areas |

No table of the area has a foreign key; no trigger touches a report table (the `dbo.UserDetails` triggers documented in the Diocese inventory B 0.2 fire only on writes, which this area never does).

---

## 4. Print and export infrastructure (used by every area)

### 4.1 `components/mui/Table.jsx` (the shared grid)

- MaterialReactTable wrapper (`FE\components\mui\Table.jsx`). Props: `columns`, `data`, `excelname`, `pdfname`, `pdftitle`, `disableExport`, `disablePDFExport`, `disablePrintExport`, rest.
- Toolbar "Export To:" with three icon buttons (disabled when the current page has no rows): **Excel** (`:616-669`), **PDF** (`:670-683`), **Print** (`:684-700`). Each exports the **filtered rows** (`table.getFilteredRowModel()` for Excel, `getPrePaginationRowModel()` for PDF and print: both = all rows after global / column filters, **not only the visible page**) and the **visible columns** (`getVisibleFlatColumns`), skipping columns with an empty header (the action column).
- Excel: `exceljs` workbook, one sheet; row 1 parish name (merged, bold 16), row 2 parish address (grey fill), row 3 the title (`pdftitle`), row 4 headers (fill `D2D2AE`), data rows, last row "Date: ... - Time: ..." and "Printed By: {name}"; borders on every non-empty cell, column width 20-150 by content; saved with `file-saver` as `{excelname}.xlsx`. Values are written raw (no number / date typing: dates are the preformatted strings the API returns). Parish name / address / printed-by come from `GetUserList` (localStorage).
- PDF: `jspdf` A4 portrait, logo (`GetUserList.baseURLParishLogo` base64 or a default image) 25 x 25 at (15, 10), parish name (16 bold), address (12 grey), title (11 bold), `autoTable` grid theme, head fill `[210,210,174]`, alternate rows `[246,246,239]`, `fontFamily: "poppins"` (not embedded: jsPDF falls back to Helvetica), cells formatted by column flags `isTime` (`hh:mm a`) and `isMoney` (`$0,0.00` via `numeral`), footer per page "Date - Time", "Page n / N", "Printed by". Saved with `doc.save(pdfname)` where `pdfname` has no `.pdf` extension (see the note below; not determined at run time).
- PDF file name: `doc.save(pdfname)` with names such as "Birthday  Report" (no extension, `Table.jsx:514`). Whether the browser adds `.pdf` is not determined (not run); the code passes the name verbatim.
- Print: writes `printcolumns`, `printdata` (the row models, including `original`) and `pdftitle` to **localStorage** and opens `/table-print` in a new tab.
- Export buttons exist on **every** page that uses the component unless `disableExport` is passed (section 4.5 lists them).

### 4.2 `components/mui/TablePrint.jsx` (route `table-print`)

- Reads the three localStorage keys, builds a plain HTML table (header: logo from `{baseUrl}/Parish/{parishId}/Profile/{parishLogoPath}` via `useBaseApi`, parish name, address, title; footer date-time and "Printed By"), and calls `react-to-print` `handlePrint()` 300 ms after mount (`:21-29`), which opens the browser print dialog. Same `isTime` / `isMoney` formatting as the PDF. The data stays in localStorage after printing (the last printed report of any page is readable by any later user of the browser).
- The route `table-print` is declared at `AppRouting.jsx:280`, **outside** the `PrivateRoutes` / `Layout` wrapper that starts at `:289-294` (next to `auto-login`, `chms`, `registeration-form`): it is a public route that renders whatever is in localStorage, without sign-in.

### 4.3 Other export helpers

- `FE\hooks\useExcelExport.jsx` (used by the custom report builder and view pages only): a copy of the Excel part of `Table.jsx` (`exceljs` + `file-saver`, same parish name / address / title / "Printed By" layout, `saveAs` as `{workBookName}.xlsx`, `:250-251`); signature `handleExportExcel(columns, data, workSheetName, workBookName, pdftitle)`. Duplicate code to drop.
- `components/common/dataTable/CommonDataTable.jsx` exists in the **diocese** app, not in this app (`components/common` here holds `Alert`, `BasicCard`, `Tabs`, `carousel`, `css`, `picker`, `transferList`, `uploader`): the parish app has one grid component only.
- `FE\hooks\useBaseApi.js`: returns `Config().baseURL` with `/api/` removed, i.e. the API origin used to build static-file URLs (logo for print, PDFs).
- `components/mui/IFrameModal.jsx`: a modal (`Modalv2`) with `react-iframe` 700 px high showing `{API origin}{url}` (optionally `#toolbar=0`); it is the only "viewer": the certificates (area E list pages and the dashboard request views), newsletters (`/Attachments/Newsletter/{file}`) and the Transaction Summary report (accounting) open server files through it. There is no RDLC viewer control in the frontend.
- `redux/RDLC/action/ReportAction.js:4-24` `getReportUrl` calls `GET RDLCReport/RDLCReport`, an action that **does not exist** in `RDLCReportController` (dead thunk). `ReportAction.js:25-61` `getBaptismReportDetails` (`POST Report/GetBaptismReport`) and `GetSupportDatabyDioceseId` (`GET Report/GetSupportData`, uses `GetUserList` without importing it) target the **diocese** `ReportController` (`BE\CHMS.API\Areas\Diocese\DioceseReports\ReportController.cs:28,91`); no parish page dispatches them. The rest of the file holds the directory-family thunks (the folder name is misleading).
- Import templates (`link.setAttribute("download", "*.xlsx")` in `redux/member`, `redux/parishioners`, `redux/sacraments/*`, `redux/userManagement/staffProfile`) are **server-generated Excel templates** (GemBox in the import controllers of the families, members, staff and sacrament areas); they are downloads, not exports, and belong to those areas (D11 applies to them).

### 4.4 Server-side PDF: RDLC definitions

| File (`BE\CHMS.API\wwwroot\RDLCReports\`) | Data set(s) | Parameters | Data procedure | Opened by |
|---|---|---|---|---|
| `MailingLabels.rdlc` | `dslablebinding` (AddressTo, Address, City, State, Zip) | none | `Parish.ParishMailingLabel` | `GeneralReport/GetMailingLabel` (Mailing Labels page) |
| `BaptismCertificate.rdlc` | `BaptismCertificate`, `ReportHeaderSetting` | `Show` (signature 1/0) | `Parish.GetBaptismCertificate` + `dbo.GetReportCommonDetails` | `RDLCReport/GetBaptismCertificate?BaptismId&ParishId&ShowSignature` (area E, baptism pages) |
| `CommunionCertificate.rdlc` | `CommunionCertificate`, `ReportHeaderSetting` | `Show` | `Parish.GetCommunionCertificate` | `RDLCReport/GetCommunionCertificate?EucharistId&ParishId&ShowSignature` |
| `ConfirmationCertificate.rdlc` | `ConfirmationCertificate`, `ReportHeaderSetting` | `Show` | `Parish.GetConfirmationCertificate` | `RDLCReport/GetConfirmationCertificate?confirmationId&ParishId&ShowSignature` |
| `MatrimonyCertificate.rdlc` | `MatrimonyCertificate`, `ReportHeaderSetting` | `Show` | `Parish.GetMatrimonyCertificate` | `RDLCReport/GetMatrimonyCertificate?MatrimonyId&ParishId&ShowSignature` |
| `BereavementAndFuneralCertificate.rdlc` | `ReportHeaderSetting`, `BereavementAndFuneralCertificate` | `Show` | `Parish.GetBereavementAndFuneralCertificate` | `RDLCReport/GetBereavementAndFuneralCertificate?BereavementAndFuneralId&ParishId&ShowSignature` |
| `Directory.rdlc` + subreports `ChruchMembers.rdlc`, `BCCDetails.rdlc`, `GroupsAssociations.rdlc`, `MissionParish.rdlc` | `Directories`; subreports `dsChruchMembers`, `dsCommunity`, `dsAssociation`, `dsMissionParish` (param `Id`) | - | `Diocese.GetDirectoryReportDetails` (5 result sets) | `RDLCReport/GetDirectoryReport?DioceseId` (diocese portal; not called by the parish app) |
| `Institute.rdlc` + `InstituteMember.rdlc`, `InstitutionDetails.rdlc`, `InstitutionMember.rdlc` | `InstituteDetails`, `ReportHeaderSetting`; subreport sets | `Id`, `InstitutionId` | `Diocese.GetInstituteReportDetails` | `RDLCReport/GetInstituteReport?DioceseId` (diocese portal) |
| `MinutesOfMeeting.rdlc` | `Dt_ActionItems` (ActionItem, ResponsiblePerson, Deadline) | MeetingName, Venue, Attendees, Date, Agenda, Proceedings, ActionItems, SpecialNotes, ReferenceDoc (HTML strings) | `MinutesOfMeetingRepository.GetMinutesOfMeetingById` | `MinutesOfMeeting/PrintReport?MeetingId&IsFromDiocese` (`BE\CHMS.API\Areas\Parish\Ministries\MinutesOfMeetingController.cs:64-130`, ministries area): the **only RDLC that is streamed** (`File(result.MainStream, "application/pdf")`) and the only one using the `AspNetCore.Reporting` `LocalReport.Execute(RenderType.Pdf, ...)` API; called from `FE\redux\ministries\minutesOfMeeting\action\MinutesOfMeetingAction.js:111` (page `ministries/minutesOfMeeting/ViewMeeting.jsx`, PDF icon `createPDF()`) |
| `UserDetails.rdlc` | `UserDetails` | same nine parameters (copied from MinutesOfMeeting) | none | **dead** (no controller references it) |
| `CHMS.RDLCDesign\RDLCReports\Report1.rdlc`, `UserProfile.rdlc` | -, `UserDetails` | - | - | design-time only; `CHMS.RDLCDesign` is a WinForms designer host project (`Form1.cs`, `Program.cs`) that references the same reporting packages and is not deployed |

All certificates are A4 (8.27 x 11.69 in) with 0.25 in margins. `ReportHeaderSetting` (procedure `dbo.GetReportCommonDetails(@DioceseId, @ParishId)`) supplies `ReportLogo` (= `ParishDetails.UniqueFileName`), `DigitalSign` (always `''`), `ParishPastorName`, and a hard-coded `Disclaimer` "A solution to power your chms system (c) Boscosoft, India"; the controller then loads the logo bytes from `wwwroot/Attachment/ReportSettingsLogo/...` or `wwwroot/Parish/{id}/profile/...` with a default `ChurchLogo.png` / `DigitalSign.png` (`RDLCReportController.cs:567-610`). Every rendered PDF is written to `wwwroot/RDLCReportExportPDF/{ReportName}/{ReportName}_{timestamp}.pdf` and its URL returned as JSON; same public-folder exposure as the mailing labels.

The `RDLCReportController` also holds ~110 lines of **sample DataTables with fake church data** (`:460-560`, `GetDirectory()`, `GetChurchMembers()`, ...) that nothing calls: dead code.

### 4.5 Cross-application print / export matrix

Method: search of the whole `FE` for imports of `components/mui/Table` (109 files), `useExcelExport`, `IFrameModal`, `RDLCReport/`, `jspdf`, `react-to-print`, `window.print`, `exceljs`, `file-saver`, `react-iframe`, `setAttribute("download"`. Mechanism codes: **G** = shared grid toolbar (`Table.jsx`: Excel = exceljs client-side, PDF = jsPDF client-side, Print = `/table-print` + browser print; all filtered rows, visible columns); **G-X** = grid with Excel only (`disablePDFExport`, `disablePrintExport`); **H** = `useExcelExport` hook (Excel only); **R** = server RDLC PDF written under `wwwroot` and shown in `IFrameModal` / iframe; **R-S** = server RDLC PDF streamed; **T** = server-generated Excel template download (GemBox); **P** = `react-to-print`. Pages with `disableExport` are listed as "none" only when the whole page has no other button.

| Area | Page (file under `FE\pages\`) | Button(s) | Format | Mechanism |
|---|---|---|---|---|
| Reports (F) | `Report/birthdayReport.jsx`, `FamilyStatistics.jsx`, `MemberStatistics.jsx`, `MassRequest.jsx`, `NotesReport.jsx`, `Tags.jsx`, `ActiveMemberReport.jsx`, `InActiveMemberReport.jsx`, `ReligiousBrothers.jsx`, `ReligiousSisters.jsx`, `PastorDetails.jsx`, `FamilyMemberReport.jsx`, `customReports/FamilyReport.jsx`, `customReports/ParishMemberDetails.jsx`, `customReports/ParishMinistriesDetails.jsx` | Export to Excel, Export to Pdf, Print | xlsx, pdf, print | G |
| Reports (F) | `Report/MemberDirectories.jsx` | none (`disableExport`) | - | - |
| Reports (F) | `Report/MailingLabels.jsx` | Generate Labels | pdf (iframe, browser save / print) | R (`GeneralReport/GetMailingLabel`, `MailingLabels.rdlc`) |
| Custom reports (F) | `customReport/ViewCustomReportDetails.jsx` | Excel, Pdf, Print (list of definitions) | xlsx, pdf, print | G |
| Custom reports (F) | `customReport/index.jsx`, `customReport/partials/ViewCustomReportById.jsx` | Export to Excel (preview rows) | xlsx | H |
| Sacramental reports (E) | `Report/Baptism.jsx`, `Eucharist.jsx`, `Confirmation.jsx`, `Marriage.jsx`, `Burial.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Sacraments (E) | `Sacraments/baptism/ViewBaptism.jsx`, `eucharist/ViewEucharist.jsx`, `Confirmation/ViewConfirmationDetails.jsx`, `Matrimony/ViewMatrimonyDetails.jsx`, `funerals/Funerals.jsx` | grid Excel / Pdf / Print; row action **View Certificate** (with / without signature) | xlsx, pdf, print; certificate pdf | G; R (`RDLCReport/Get{Baptism,Communion,Confirmation,Matrimony,BereavementAndFuneral}Certificate?{Id}&ParishId&ShowSignature`, shown in `IFrameModal` title "... Certificate") |
| Sacraments (E) | `Sacraments/anointingSick/AnnointingSick.jsx` | grid Excel / Pdf / Print (no certificate) | xlsx, pdf, print | G |
| Sacraments (E) | `Sacraments/{baptism,eucharist,Confirmation,Matrimony}/Import*.jsx` | Download Template | xlsx | T |
| Dashboard | `dashboard/partials/views/{Baptism,Eucharist,Confirmation,Matrimony,Funerals}RequestView.jsx` | grid Excel / Pdf / Print; **Certificate** | as above | G; R (same certificate endpoints) |
| Dashboard | `dashboard/notifications/ViewNotifications.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Parishioners | `parishioners/members/views/ViewMemberDetails.jsx` ("Members"), `ViewArchiveUsers.jsx`, `families/views/ViewFamilies.jsx`, `families/partials/ViewFamilyHistory.jsx`, `StaffProfile/ViewStaffProfile.jsx`, `StaffProfile/AddStaffProfile.jsx` (staff notes grid) | Excel, Pdf, Print | xlsx, pdf, print | G |
| Parishioners | `families/views/ViewFamilyMembers.jsx`, `ViewReduxFamilyMembers.jsx` (member grid inside the family page), `members/views/AddMemberDetails.jsx` (notes grid) | none (`disableExport`) | - | - |
| Parishioners | `families/views/FamilyMembersImport.jsx`, `StaffProfile/ImportStaff.jsx`, `redux/member` "NewMembers.xlsx" | Download Template | xlsx | T |
| Administration | `Administration/DataAcquisition/ViewDataAcquisition.jsx`, `UserRole/ViewUserRole.jsx`, `newRegisteration/partials/{FacilityRequestDetails,FamilyModalPreview,FamilyNewlyRegistered,MassRequestDetails,MemberNewlyRegistered,SacramentRequest,registration}.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Institutes | `Institutes/instituteDetails/{Add,View}InstituteDetails.jsx`, `institutionDetails/{Add,View}InstitutionDetails.jsx`, `religiousBrothers/ViewBrothers.jsx`, `religiousSisters/ViewSisters.jsx`, `semenarians/ViewSemenarians.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Ministries | `ministries/basicEcclesialCommunity/{Add,}BasicEcclesialCommunity.jsx`, `commissions/{AddCommisions,ViewCommission}.jsx`, `communities/{Add,View}Communities.jsx`, `councilDetails/{Add,View}councilDetails.jsx`, `groupandassociation/{Add,View}GroupandAssociation.jsx`, `programDetails/ViewProgramDetails.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Ministries | `ministries/groups/ViewMinistriesGroupDetails.jsx` (members, activities, minutes grids), `minutesOfMeeting/index.jsx` | none (`disableExport`) | - | - |
| Ministries | `ministries/minutesOfMeeting/ViewMeeting.jsx` | PDF icon (`createPDF`) | pdf (streamed) | R-S (`MinutesOfMeeting/PrintReport`, `MinutesOfMeeting.rdlc`); the file also imports `useReactToPrint` (P) |
| Church profile | `churchProfile/substationDetails/views/ViewSubStationProfile.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Church profile | `churchProfile/parishDetails/views/{EditParishProfile,ParishProfile}.jsx` | none (`disableExport`) | - | - |
| Church health | `chruchHealth/ManageSurvey/views/ViewSurvey{Categories,Question}Details.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Communication | `communication/NewsLetter/index.jsx` | grid Excel / Pdf / Print; row **View** opens the uploaded newsletter file | xlsx, pdf, print; uploaded file | G; `IFrameModal` on `/Attachments/Newsletter/{file}` (static file, not a report) |
| Communication | `communication/alert/{AlertList,AlertStatus}.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Communication | `communication/Announcements/index.jsx` | none (`disableExport`) | - | - |
| Facility management | `facilityManagement/assetDetails/{Add,View}AssetDetails.jsx`, `maintainance/ViewMaintainance.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Facility management | `facilityManagement/buildingsAndRooms/ViewBuildingsAndRoom.jsx` (rooms grid), `requestForm/ViewFormDetails.jsx` | Excel only | xlsx | G-X |
| Accounts | `accountAndPayroll/Accounts/{Accounts,AccountDetails}.jsx`, `Budget/ViewBudget.jsx`, `Categories/Categories.jsx`, `SavedPayees/ViewSavedPayees.jsx`, `SubCategories/ViewandAddSubCategoris.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Accounts | `accountAndPayroll/Register/TransactionSummary.jsx` | grid Excel / Pdf / Print; a lazily imported `IFrameModal` (no `<IFrameModal` element rendered in the file: the server PDF of the summary is not wired) | xlsx, pdf, print | G |
| Activities | `activities/index.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Worship schedule | `worshipSchedule/Elements/ViewElement.jsx`, `Location/viewLocationDetails.jsx`, `Rehersal/ViewRehersal.jsx`, `Service/ViewService.jsx`, `SongLibrary/ViewSongLibrary.jsx`, `Templates/templateDetails.jsx`, `daily_reading/ViewDailyReadingDetails.jsx`, `massRequest/{UserViewRequest,ViewMassRequest}.jsx`, `massSchedule/views/{Add,View}MassScheduleDetails.jsx`, `teamandroles/ViewTeamandRoles.jsx`, `teamandroles/views/ViewRoles.jsx` | Excel, Pdf, Print | xlsx, pdf, print | G |
| Worship schedule | `worshipSchedule/teamandroles/views/ViewTeams.jsx`, `ministries/programDetails/AddProgramDetails.jsx` | grid without an `excelname` (exports named "Default") | xlsx, pdf, print | G |

Totals: 109 files import the shared grid; 98 of them expose the three toolbar buttons (two of these Excel only), 11 disable the export; 7 pages open a server RDLC PDF (mailing labels, five certificate lists plus their five dashboard twins, minutes of meeting); 1 page uses `useExcelExport`; 10 download server Excel templates. No page uses `window.print` directly; `react-to-print` is used by `TablePrint.jsx` and imported by `ViewMeeting.jsx`.

**PDF outputs that exist and how each is produced** (for the pending PDF decision):
1. Grid PDF on ~98 pages: client-side jsPDF + autotable, A4 portrait, logo and parish header, footer with page numbers (section 4.1).
2. Browser print on the same pages: HTML table + `react-to-print` (section 4.2).
3. Mailing labels: server RDLC -> file in `wwwroot` -> iframe (section 1.8).
4. Five sacrament certificates: server RDLC with `Show` signature parameter, logo / signature bytes from `wwwroot/Attachment/ReportSettingsLogo` -> file in `wwwroot` -> `IFrameModal` (area E).
5. Minutes of meeting: server RDLC streamed as `application/pdf` (ministries area).
6. Diocese directory and institute books: server RDLC with subreports -> file in `wwwroot` (diocese portal only).

---

## 5. Endpoint index

Literals extracted by search of `FE\redux\reports\**`, `FE\redux\RDLC\**` and the pages (`grep "axiosInstance\|\"/\|\`/"`). Auth: "anon" = no attribute and no fallback policy, or `[AllowAnonymous]`.

| Controller/Action | Verb | Auth | Called from | Procedure(s) |
|---|---|---|---|---|
| `GeneralReport/GetBirthdayReport` | POST | anon | `redux/RDLC/action/ReportAction.js:63` (birthday page, Tags page tag 3) | `Parish.GetBirthdayReportDetails` |
| `GeneralReport/ConfirmationReport` | POST | anon | `redux/reports/generalReports/action/ConfirmationReportAction.js:6` (area E Confirmation report) | `Parish.GetConfirmationDetailsReport` (via `ReportServices.GetConfirmationReportAsync`) |
| `GeneralReport/EucharistReport` | POST | anon | `ConfirmationReportAction.js:31` (area E Eucharist report) | `Parish.GetEucharistDetailsReport` |
| `GeneralReport/GetMassCardRequestReport` | GET | anon | **not called by the parish app** (the plural controller is used) | `Parish.GetMassRequestDetailsReport` |
| `GeneralReport/MemberStatisticsReport` | POST | anon | `ConfirmationReportAction.js:53` | `Parish.GetMemberStatisticsReport` |
| `GeneralReport/MemberNotesReport` | POST | anon | `ConfirmationReportAction.js:77` | `Parish.GetMemberNotesReport` |
| `GeneralReport/GetMemberDirectories` | GET | anon | `ReportAction.js:214` | `Parish.GetMemberDirectories` (5) |
| `GeneralReport/GetActiveMemberReport` | GET | anon | `ReportAction.js:84` | `Parish.GetMemberDirectories` (1) |
| `GeneralReport/GetInActiveMemberReport` | GET | anon | `ReportAction.js:110` | `Parish.GetMemberDirectories` (2) |
| `GeneralReport/GetReligiousBrothersReport` | GET | anon | `ReportAction.js:136` | `Parish.GetMemberDirectories` (3) |
| `GeneralReport/GetReligiousSistersReport` | GET | anon | `ReportAction.js:162` | `Parish.GetMemberDirectories` (4) |
| `GeneralReport/GetPastorDetailsReport` | GET | anon | `ReportAction.js:188` | `Parish.GetMemberDirectories` (6) |
| `GeneralReport/GeFamilyDetailsReport` | GET | anon | `ReportAction.js:239` | `Parish.GetMemberDirectories` (7) |
| `GeneralReport/GetFamilyMemberDetailsReport` | GET | anon | `ReportAction.js:264` | `Parish.GetMemberDirectories` (family branch) |
| `GeneralReport/GetTagReportSupportData` | GET | anon | `TagAction.js:4` | `Parish.GetTagReportSupportData` |
| `GeneralReport/GetTagReportData` | GET | anon | `TagAction.js:30` | `Parish.GetTagReportData` |
| `GeneralReport/GetFamilyStatisticsSupportData` | GET | anon | `FamilyStatisticsAction.js:4` | `Parish.GetFamilyStatisticsSupportData` |
| `GeneralReport/GetFamilyStatisticsReportData` | GET | anon | `FamilyStatisticsAction.js:30` | `Parish.GetFamilyStatistics` |
| `GeneralReport/GetMailingLabel` | GET | anon | `MailingLabels.js:25` | `Parish.ParishMailingLabel` + RDLC render |
| `GeneralReport/GetMailingLabelDropDownData` | GET | anon | `MailingLabels.js:5` | `Parish.FetchRolesForReport` |
| `GeneralReport/CustomReportParishMember` | POST | anon | `customReports/action/parishMemberDetailsAction.js:4` | `Parish.GetCustomReportParishMember` |
| `GeneralReport/GetCustomReportParishMinistries` | POST | anon | `parishMemberDetailsAction.js:28` | `Parish.GetCustomReportParishMinistries` |
| `GeneralReports/GetConfirmationDetailsAsync` | POST | anon | **not called by the parish app** (the app calls `Confirmation/GetConfirmationDetailsAsync`, `redux/sacraments/action/ConfirmationAction.js:9`; `GeneralReports/` appears only in `MassRequestReportAction.js:10`) | `Parish.GetConfirmationDetails` (via `ConfirmationService`) |
| `GeneralReports/GetMassCardRequestReport` | GET | anon | `MassRequestReportAction.js:10` | `Parish.GetMassRequestDetailsReport` |
| `CustomReports/GetCustomReportsDetailsById` | GET | JWT | `CustomReportAction.js:79` (list, builder, view) | `Parish.CustomReportDetailsById` |
| `CustomReports/GetCustomReportsRefreshData` | GET | JWT | `CustomReportAction.js:4` | `Parish.GetFamilyandMemberCustomDetails` / `GetStaffCustomDetails` / `GetFamilyCustomDetails` / `GetPastorCustomDetails` |
| `CustomReports/SaveCustomReportDetails` | POST | JWT | `CustomReportAction.js:29` | `Parish.SaveCustomReportDetails` (1) |
| `CustomReports/DeleteCustomReportDetails` | POST | JWT | `CustomReportAction.js:54` | `Parish.SaveCustomReportDetails` (2) |
| `RDLCReport/GetDirectoryReport` | GET | anon | not called by the parish app | `Diocese.GetDirectoryReportDetails` |
| `RDLCReport/GetInstituteReport` | GET | anon | not called by the parish app | `Diocese.GetInstituteReportDetails` |
| `RDLCReport/GetBaptismCertificate` | GET | anon | `redux/sacraments/action/BaptismAction.js:186` (`ViewBaptism.jsx`, dashboard `BaptismRequestView.jsx`; `showSignature` = `UserAccessRight == 1`, `ViewBaptism.jsx:149`) | `Parish.GetBaptismCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetMatrimonyCertificate` | GET | anon | `redux/sacraments/action/MatrimonyAction.js:264` | `Parish.GetMatrimonyCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetConfirmationCertificate` | GET | anon | `redux/sacraments/action/ConfirmationAction.js:288` | `Parish.GetConfirmationCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetCommunionCertificate` | GET | anon | `redux/sacraments/action/EucharistAction.js:115` | `Parish.GetCommunionCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetBereavementAndFuneralCertificate` | GET | anon | `redux/sacraments/action/FuneralAction.js:142` | `Parish.GetBereavementAndFuneralCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetReportCommonDetails` | GET | anon | not called by any page (public helper action, returns logo / signature bytes) | `dbo.GetReportCommonDetails` |
| `RDLCReport/RDLCReport` | GET | - | `ReportAction.js:10` (dead thunk `getReportUrl`) | **does not exist** (404) |
| `Report/GetBaptismReport`, `Report/GetSupportData` | POST / GET | anon | `ReportAction.js:30, 48` (thunks `getBaptismReportDetails`, `GetSupportDatabyDioceseId`, **dispatched by no parish page**; `GetUserList` is not imported in that file, so the second would throw) | diocese `ReportController` (`BE\CHMS.API\Areas\Diocese\DioceseReports\ReportController.cs:28, 91`): `Diocese.FetchBaptismDetails`; dead for the parish app |

Counts: 36 controller actions in the four controllers (22 `GeneralReport`, 2 `GeneralReports`, 4 `CustomReports`, 8 `RDLCReport` including the public helper `GetReportCommonDetails`); 31 are called by the parish app (21 `GeneralReport` + 1 `GeneralReports` + 4 `CustomReports` by this area's pages, 5 certificates by area E); not called: `GeneralReport/GetMassCardRequestReport`, `GeneralReports/GetConfirmationDetailsAsync`, `RDLCReport/GetDirectoryReport`, `RDLCReport/GetInstituteReport`, `RDLCReport/GetReportCommonDetails` (5). Two FE literals point to non-existent or foreign actions (`RDLCReport/RDLCReport`, `Report/*`).

---

## 6. Shared dependencies

- Authentication / user context: none used server-side; the new design takes ParishId and UserId from the token (D7-D9).
- Members (`UserDetails`, roles, positions), Families, Ministries (associations, communities, commissions, councils), Sacraments (five tables + `MemberSacramentsDetails`), Mass Requests, Institutions, BEC, lookups (countries, states, ethnicity, blood groups, prefixes): all read, see 0.5.
- Parish profile: name, address, logo (`ParishDetails`, `UniqueFileName`), pastor (`ParishPastorId`) for report headers; `Establishmentdate` for the year list.
- Files: `wwwroot` static folder for generated PDFs and logos (to be replaced by the service's `ApplicationFilePath:Doc_BasePath` and a streamed download).
- Browser storage: `GetUserList` (parish name / address / logo / printed-by) and the print hand-off through localStorage.
- Licensed / third-party: `ReportViewerCore.NETCore` (RDLC, MIT-licensed port of the Microsoft viewer; the `.rdlc` files themselves depend on it), `GemBox.Spreadsheet` (commercial; unused by this area), client `exceljs`, `jspdf`, `jspdf-autotable`, `react-to-print`, `react-iframe`, `numeral`, `dayjs`.

---

## 7. Proposed mapping rows

Conventions as in the Diocese `MAPPING.md`: new names in italics, `{Controller}/{Action}`, `Parish.usp_{Feature}_Manage` or `usp_{Feature}_{Purpose}`; this area adds a `Report` controller for read-only reports and a `CustomReport` controller for the builder. Permission = legacy FeatureID (the new `Parish.ModuleFeature` rows will be re-seeded with these ids).

| # | Old page (route) | Old API | Old DB | New page (route) | New API | New DB | Permission | Functional | Build | Test | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| x.1 | Birthday Report `birthday-reports` | `GeneralReport/GetBirthdayReport` | `Parish.GetBirthdayReportDetails` | *Reports / Birthdays `/reports/birthdays`* | *`Report/GetBirthdays`* | *`Parish.usp_Report_Birthday`* | 72 | Analyzed | - | - | fix: initial-load field names, year-crossing range, exclude non-members; paged |
| x.2 | Family Statistics `family-statistics` | `GeneralReport/GetFamilyStatisticsSupportData`, `GetFamilyStatisticsReportData` | `Parish.GetFamilyStatisticsSupportData`, `Parish.GetFamilyStatistics`, `dbo.GetTwelveMonths` | *`/reports/family-statistics`* | *`Report/GetFamilyStatistics`, `Report/GetFamilyStatisticsLookups`* | *`Parish.usp_Report_FamilyStatistics`* | 73 | Analyzed | - | - | fix: year never bound, hard-coded 2023, transfers summed across years, recursion limit |
| x.3 | Member Statistics `member-statistic` | `GeneralReport/MemberStatisticsReport` | `Parish.GetMemberStatisticsReport` | *`/reports/registered-members`* | *`Report/GetRegisteredMembers`* | *`Parish.usp_Report_RegisteredMember`* | 74 | Analyzed | - | - | rename: it is a registration list, not statistics; role filter |
| x.4 | Mass Request report `mass-request` | `GeneralReports/GetMassCardRequestReport` | `Parish.GetMassRequestDetailsReport` | *`/reports/mass-requests`* | *`MassRequest/GetReport`* | *`Parish.usp_MassRequest_Manage` (list by date)* | 75 | Analyzed | - | - | security: parish filter missing in the legacy procedure |
| x.5 | Member Notes `notes-report` | `GeneralReport/MemberNotesReport` | `Parish.GetMemberNotesReport` | *`/reports/member-notes`* | *`Report/GetMemberNotes`* | *`Parish.usp_Report_MemberNotes`* | 77 | Analyzed | - | - | strip HTML server-side |
| x.6 | Member Directories `member-directories` + `active-members`, `inactive-members`, `religious-brothers-details`, `religious-sisters-details`, `pastor-details`, `family-report`, `familymember/:familyId` | `GeneralReport/GetMemberDirectories`, `GetActiveMemberReport`, `GetInActiveMemberReport`, `GetReligiousBrothersReport`, `GetReligiousSistersReport`, `GetPastorDetailsReport`, `GeFamilyDetailsReport`, `GetFamilyMemberDetailsReport` | `Parish.GetMemberDirectories` (ActionIds 1-7 + family branch), `dbo.MemberDirectories` | *`/reports/directories` with a Type filter (Active Members, Inactive Members, Religious Men, Religious Women, Pastors, Families) and a family drill-down* | *`Report/GetDirectory`, `Report/GetFamilyMembers`* | *`Parish.usp_Report_Directory`* | 76 | Analyzed | - | - | fix: titles "Pastor Details" on family pages, name-format differences, IDOR on family id; drop the link table |
| x.7 | View Tags `view-tags` | `GeneralReport/GetTagReportSupportData`, `GetTagReportData` (+ `GetBirthdayReport` for tag 3) | `Parish.GetTagReportSupportData`, `Parish.GetTagReportData` | *`/reports/ministry-members`* | *`Report/GetMinistryMembers`, `Report/GetMinistryLookup`* | *`Parish.usp_Report_MinistryMember`* | 95 | Analyzed | - | - | fix: cross-parish leak, commission labels empty, birthday tag duplicates x.1 (drop tag 3, keep 1 / 4 / 5 / 6) |
| x.8 | Mailing Labels `mailing-labels` | `GeneralReport/GetMailingLabelDropDownData`, `GetMailingLabel` | `Parish.FetchRolesForReport`, `Parish.ParishMailingLabel`, `MailingLabels.rdlc` | *`/reports/mailing-labels`* | *`Report/GetMailingLabels` (JSON) + `Report/DownloadMailingLabels` (PDF stream)* | *`Parish.usp_Report_MailingLabel`* | 71 | Analyzed | - | - | PDF generation library: owner decision (risk R2); one label per family; Avery 5160 layout kept as default |
| x.9 | Parish Member Report `parish-member-custom-report` | `GeneralReport/CustomReportParishMember` | `Parish.GetCustomReportParishMember` | *`/reports/members`* | *`Report/GetMembers`* | *`Parish.usp_Report_Member`* | 96 | Analyzed | - | - | fix gender / marital "all" handling |
| x.10 | Parish Ministries Report `parish-ministries-custom-report` | `GeneralReport/GetCustomReportParishMinistries` | `Parish.GetCustomReportParishMinistries` | *`/reports/ministries`* | *`Report/GetMinistries`* | *`Parish.usp_Report_Ministry`* | 97 | Analyzed | - | - | - |
| x.11 | Custom Report Details `Custom-Report-Details` (list, delete) | `CustomReports/GetCustomReportsDetailsById` (ReportId 0), `DeleteCustomReportDetails` | `Parish.CustomReportDetailsById`, `Parish.SaveCustomReportDetails` (2) | *`/custom-reports`* | *`CustomReport/GetList`, `CustomReport/Delete`* | *`Parish.usp_CustomReport_Manage` (5, 3)* | 70 | Analyzed | - | - | paged, searched; audit columns |
| x.12 | Custom Report builder `Custom-Report/:ReportId/:TypeId` (create / edit, preview, Excel) | `CustomReports/GetCustomReportsDetailsById`, `GetCustomReportsRefreshData`, `SaveCustomReportDetails` | `Parish.CustomReportDetailsById`, `Get*CustomDetails` (dynamic SQL), `Parish.SaveCustomReportDetails` (1) | *`/custom-reports/new?type=`, `/custom-reports/edit`* | *`CustomReport/GetColumns`, `CustomReport/Preview`, `CustomReport/Save`, `CustomReport/ExportExcel`* | *`Parish.usp_CustomReport_Manage` (1, 2, 4, 6), `Parish.usp_CustomReport_Run{Type}` or views* | 70 | Analyzed | - | - | risk R1 (no dynamic SQL); Excel through BSoft.XlsxForge (D11) |
| x.13 | View custom report `view-Custom-Report-byId/:ReportId/:TypeId` | same as x.12 minus save | same | *`/custom-reports/view`* | *`CustomReport/Run`, `CustomReport/ExportExcel`* | same | 70 | Analyzed | - | - | - |
| x.14 | Shared grid export (Excel / PDF / Print) and `table-print` | none (client-side) | none | *shared `DataTable` export actions* | *per-feature `Export` actions when server-bound* | - | signed in | Analyzed | - | - | risk R3: server-bound lists cannot export "all rows" from the browser any more |
| x.15 | RDLC certificates (area E routes) | `RDLCReport/Get*Certificate` | `Parish.Get*Certificate`, `dbo.GetReportCommonDetails`, five `.rdlc` | area E | area E | area E | 79-83 | Analyzed (infrastructure only) | - | - | PDF decision R2 covers them |

---

## 8. Risks and questions for the owner

- **R1 Custom report engine.** The legacy builds `SELECT <columns> FROM (<fixed query>)` with `sp_executesql`. Options: (a) keep one static procedure per report type that returns **all** catalogue columns and let the API / Excel writer project the chosen ones (simple, no dynamic SQL, but wide result sets); (b) one view per type and a procedure that whitelists column names from the catalogue table (still dynamic SQL, parameterised scope). Recommendation: (a), with paging on the preview and a streamed Excel (BSoft.XlsxForge) for the full export. Needs a decision because it fixes the shape of `Parish.CustomReport*`.
- **R2 PDF generation.** Legacy PDFs are (1) client-side jsPDF for every grid and (2) server-side RDLC (`ReportViewerCore.NETCore`) for mailing labels and the five certificates, written to a public folder. There is no PDF decision in the new repo. Question: keep the `.rdlc` files with `ReportViewerCore.NETCore` (fastest port, keeps the certificate layouts) or move to an HTML-to-PDF / code-first library for labels and certificates? Either way the output must be streamed (`FileStreamResult`) from `Doc_BasePath`, never a `wwwroot` URL.
- **R3 Client-side export of server-bound lists.** F-14 binds lists on the server; the legacy exports all filtered rows from the browser. Decision needed: export = current page (cheap), or a dedicated server export endpoint per report (recommended for reports; current page for ordinary lists).
- **R4 Scope of "tags".** The Tags page is a ministry membership viewer plus a duplicate birthday list. Recommend dropping tag 3 (birthday) and tag 2 (age group, never implemented) and presenting the rest as "Ministry Members" under Reports.
- **R5 Mailing label formats.** Keep the five text formats and the single Avery 5160 layout, or add label-size selection (5160 / 5161 / 5163)? Legacy has one layout only; recommend keeping one and documenting it.
- **R6 Member Directories.** The legacy page is a list of links to six grids. Recommend one directory page with a type filter (x.6) instead of seven routes.

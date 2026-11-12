# C. Sacramental registers (Parish Portal): Baptism, Holy Eucharist, Confirmation, Matrimony, Anointing of the Sick, Bereavement and Funerals, register requests, certificates, sacramental reports

Read-only legacy inventory for the migration. Every section of the brief is covered; items that could not be settled are marked "not determined" with the reason.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **DB** = legacy database `optionccom_chms` (read with read-only `SELECT` / `OBJECT_DEFINITION` queries)

Folder spelling: the disk has ONE folder, `FE\pages\Sacraments` (capital S). `AppRouting.jsx` imports it under both spellings (`@/pages/Sacraments/...` lines 27-29, 136-138, 143-144, 164-166, 254 and `@/pages/sacraments/...` lines 125-129); both resolve to the same files only because the disk is case-insensitive (the build would break on Linux).

---

## 0. Cross-cutting facts

### 0.1 Files in scope and what is dead

| File | Route(s) | State |
|---|---|---|
| `pages/Sacraments/baptism/ViewBaptism.jsx` | `baptism` | live |
| `pages/Sacraments/baptism/AddBaptism.jsx` | `add-baptism`, `add-baptism/:baptismId` | live |
| `pages/Sacraments/baptism/ImportBaptism.jsx` | `import-baptism` | live |
| `pages/Sacraments/eucharist/ViewEucharist.jsx` | `eucharist` | live |
| `pages/Sacraments/eucharist/AddEucharist.jsx` | `add-eucharist`, `edit-eucharist/:eucharistId` | live |
| `pages/Sacraments/eucharist/ImportEucharist.jsx` | `import-eucharist` | live |
| `pages/Sacraments/Confirmation/ViewConfirmationDetails.jsx` | `confirmation` | live |
| `pages/Sacraments/Confirmation/AddConfirmationDetails.jsx` | `add-confirmation-details`, `edit-confirmation-details/:confirmationId` (declared twice, AppRouting.jsx:595 and :612) | live |
| `pages/Sacraments/Confirmation/ImportConfirmation.jsx` | `import-confirmation` | live |
| `pages/Sacraments/Matrimony/ViewMatrimonyDetails.jsx` | `matrimony` | live |
| `pages/Sacraments/Matrimony/AddMatrimonyDetails.jsx` | `add-matrimony`, `add-matrimony/:matrimonyid` | live |
| `pages/Sacraments/Matrimony/ImportMatrimonyDetails.jsx` | `import-matrimony` | live |
| `pages/Sacraments/anointingSick/AnnointingSick.jsx` | `anointing-sick` | live |
| `pages/Sacraments/anointingSick/AddAnnointingSick.jsx` | `add-anointing-sick`, `edit-anointing-sick/:AnnointingSickId` | live (no import page, no certificate, no request) |
| `pages/Sacraments/funerals/Funerals.jsx` | `bereavement-funerals` | live |
| `pages/Sacraments/funerals/AddFunerals.jsx` | `add-bereavement-funerals`, `edit-bereavement-funerals/:funeralId` | live (no import page) |
| `pages/Sacraments/RequestForm.jsx` | modal used by the five list pages (not anointing) | live |
| `pages/Administration/newRegisteration/partials/SacramentRequest.jsx` | tab "Sacramental Register Request" of route `registers` (`newRegisteration/index.jsx:72-77`, tab shown when the menu id `lisacraments` is granted) | **live: this is the real approve / reject screen** (outside the folders named in the scope) |
| `pages/dashboard/partials/views/{Baptism,Confirmation,Eucharist,Funerals,Matrimony}RequestView.jsx` | `baptism-request-view`, `confirmation-request-view`, `eucharist-request-view`, `funerals-request-view`, `matrimony-request-view` (AppRouting.jsx:306-322) | routes exist, but the only links to them are in `pages/dashboard/partials/Request.jsx`, which **no file imports** (search of `src` for `partials/Request` found no import). Reachable only by typing the URL: **dead / legacy workflow** (see section 8.3) |
| `pages/dashboard/partials/Request.jsx` | - | dead (not imported) |
| `pages/Report/{Baptism,Eucharist,Confirmation,Marriage,Burial}.jsx` | `baptism-report` (declared twice, :504 and :627), `eucharist-report`, `confirmation-report`, `marriage-report`, `burial-report` | live |
| `redux/sacraments/action/*.js`, `reducer/*.js` | - | live |
| `redux/RDLC/action/ReportAction.js` | - | `getBaptismReportDetails`, `GetSupportDatabyDioceseId` used by `Report/Baptism.jsx`; `getReportUrl` calls `GET /RDLCReport/RDLCReport`, an action that does not exist in `RDLCReportController` |

### 0.2 The register tables (structure read from DB; no keys except the identity PK, no foreign keys, no triggers)

| Table | Rows | Key / index | Columns |
|---|---|---|---|
| `dbo.BaptismDetails` | 48 | PK `BaptismId` (identity) only | `UserId int, Role int, Dateofbirth datetime, Placeofbirth varchar(max), Countryofbirth int, NameofFather varchar(150), NameofMother varchar(150), BaptismName varchar(max), DateofBaptism datetime, PlaceofBaptism varchar(255), Surname varchar(150), GodFatherName varchar(max), GodMotherName varchar(max), PastorId int, ParishId int, City varchar(max), State int, CountryofBaptism int, DioceseId int, IsReceivedCertificate bit, Domicile varchar(max), InsertedDate, UpdatedDate, Isdeleted bit, Deletedby int, FamilyId int, GiveAccess int, BaptismCode varchar(50), RequestedUserId int, PastorName varchar(250), PastorRole varchar(250), ParishName varchar(max), FamilyName varchar(250), RequestedOn datetime, RequestFor tinyint, RequestReson varchar(255)` |
| `Parish.HolyEucharistDetails` | 28 | PK `EucharistId` only | `UserId int, ParishId int, DioceseId int, FamilyId int, MemberId int, DateofHE varchar(max), PastorId int, Reconciliationdate varchar(max), Remarks varchar(max), InsertedDate, UpdatedDate, Isdeleted bit, Deletedby int, EucharistCode varchar(max), FamilyName varchar(250), ParishName varchar(500), PastorName varchar(500), PlaceofEucharist varchar(500), GiveAccess int, RequestedUserId int, RequestedOn datetime, RequestFor tinyint, RequestReason varchar(255)` (**dates stored as varchar(max)**) |
| `Parish.ConfirmationDetails` | 9 | **HEAP, no primary key, no index** (identity `ConfirmationId`) | `UserId int, ConfirmationName varchar(100), NameofFather varchar(150), NameofMother varchar(150), DateofConfirmation datetime, PlaceofConfirmation varchar(255), PastorId int, ParishId int, City varchar(100), State int, CountryofConfirmation int, DioceseId int, IsReceivedCertificate bit, CreateDate, UpdatedDate, Isdeleted bit, Deletedby int, FamilyId bigint, Remarks varchar(max), GiveAccess int, ConfirmationCode varchar(50), RequestedUserId bigint, SponsorName varchar(100), ParishName varchar(500), PastorName varchar(500), FamilyName varchar(250), RequestedOn datetime` |
| `Parish.MatrimonyDetails` | 11 | **HEAP, no primary key, no index** (identity `MatrimonyId`) | `ParishId int NN, DioceseId int NN, UserId int, FamilyId int, PastorId int, RegisterNumber nvarchar(100), DateofMarriage datetime, BridegroomsFirstName nvarchar(100), BridegroomsMiddleName nvarchar(50), BridegroomsLastname nvarchar(100), BridegroomsDOB datetime, BridegroomsFatherName nvarchar(100), BridegroomsMotherName nvarchar(100), BridesFirstName nvarchar(100), BridesMiddleName nvarchar(50), BridesLastName nvarchar(50), BridesFatherName nvarchar(100), BridesMotherName nvarchar(100), BridesDOB datetime, Witness1 nvarchar(200), Witness2 nvarchar(200), Remarks nvarchar(1000), IsDeleted bit, DeletedDate, CreatedDate, UpdateDate, ParishName varchar(500), PastorName varchar(500), GiveAccess int, RequestedUserId int, BridegroomsFamilyName varchar(200), BridesFamilyName varchar(200), ParishAddress varchar(500), MarriageCity varchar(200), RequestedOn datetime` |
| `Parish.AnointingoftheSick` | 9 | PK `AnointingoftheSickId` only | `UserId int, BaptismalName varchar(500), DioceseID int, City varchar(500), ParishId int, PastorId int, PlaceofAnointingoftheSick varchar(500), DateofAnointingoftheSick date, CreatedOn, UpdatedOn, Isdeleted bit, MassConductedOn date, Remark varchar(250), AnointingoftheSickCodeGen varchar(max), PastorName varchar(400)` |
| `Parish.BereavementAndFuneralDetails` | 5 | PK `BereavementAndFuneralId` only | `UserId int, BaptismalName varchar(500), DioceseID int, PlaceofFuneral varchar(500), ParishId int, PastorId int, PlaceofDeath varchar(500), Buriedwiththeritesof varchar(500), DateofDeath date, CreatedOn, UpdatedOn, Isdeleted bit, GiveAccess int, RequestedUserId int, SpouseName varchar(100), CauseofDeath varchar(100), Remark varchar(250), DateofBurial date, BereavementAndFuneralCode varchar(max), RequestedOn datetime, PastorName varchar(400)` |
| `Parish.SacramentRequestHistory` | 6 | PK `RequestID` only | `ParishID bigint NN, SacramentType smallint NN, SacramentTitle varchar(50) NN, SacramentID bigint NN, RequestedBy bigint NN, RequestFor tinyint NN, RequestTitle varchar(20) NN, RequestReason varchar(255) NN, RequestedDateTime datetime NN, RequestStatus smallint, CompletedDateTime datetime, BaptismID bigint, EucharistID bigint, ConfirmationID bigint, MatrimonyID bigint, FuneralID bigint` |
| `dbo.MemberSacramentsDetails` | 603 | PK `MemberSacramentId` only | one wide row per member holding the sacrament summary shown on the member profile: `UserId, DateofBaptism, NameofGodFather, NameofGodMother, BaptisedPastor, BaptisedParishName, BaptisedPlacename, DateofEucharist, EucharistedPastor, EucharistedParishName, EucharistedPlacename, DateofReconciliation, Completedworkshops, DateofConfirmation, ConfirmationedPastor, ConfirmationedParishName, ConfirmationedPlacename, ConfirmationSponsorname, DateofDemise, DemiseedPastor, DemiseedParishName, DemiseedPlacename, PlaceofDeath, PlaceofBurial, CauseofDeath, DateofOrdination, Ordinated{Pastor,Parish,Place,Witness1,Witness2}, DateofMarriage, HusbandName, WifeName, Marriage{Parish,Pastor,Place,Witness1,Witness2}, CreatedOn, UpdatedOn, IsActive, Isdeleted, DeletedBy, Deletedon` (owned by the parishioner area; **every register save except anointing writes its part of this row**, and the cross-sacrament rules read it, see 1.4, 2.4, 3.4, 5.4, 7.4 and section 4) |
| `Parish.DataImport_Baptism` / `_Eucharist` / `_Confirmation` / `_Matrimony` | 3 / 1 / 0 / 0 | PK identity only | staging tables of the Excel import (section 9); every value column is varchar, plus `HasError bit`, `ErrorDescription varchar(max)` |
| `dbo.AnointingoftheSickORLastRitesDetails` | 0 | PK only | not referenced by any procedure of this area (an older last-rites table; `Parish.AnointingoftheSick` replaced it) |

Design facts that matter to both portals:
- **A register entry always belongs to a member.** Every form requires a member chosen from the parish members (`memberId` / `MemberId` / `ddlMember` / `UserId` is required in each Yup schema); `UserId` on the register row is that `dbo.UserDetails.UserID`. **There is no way to record a non-member** (a visitor baptised in the parish, a spouse from another parish): matrimony stores the other spouse as free text only.
- **No register book, page or entry number, no notation (marginal note) field, no minister id, no certificate number** exists in any table. The only identifier is the "Id" code (`BaptismCode`, `EucharistCode`, `ConfirmationCode`, `RegisterNumber`, `AnointingoftheSickCodeGen`, `BereavementAndFuneralCode`), typed by the user or generated from the parish prefix setting (0.4). The minister is a free-text `PastorName` (the `PastorId` column and the pastor dropdowns are commented out in the pages).
- Names are denormalised into the row (`ParishName`, `PastorName`, `FamilyName`, `PastorRole`), and the request state is stored on the register row itself (`GiveAccess`, `RequestedUserId`, `RequestedOn`, `RequestFor`, `RequestReson` / `RequestReason`) as well as in `Parish.SacramentRequestHistory`.
- Soft delete: `Isdeleted` / `IsDeleted` (+ `Deletedby` on some tables).

### 0.3 Permissions

- **Rights in the pages.** Each list page reads `UserAccessRight` from `useMenuDetails()` (`FE\hooks\useMenuDetails.js:18`, the `Parish.ModuleRights.AccessRight` of the current route for the signed-in role; default 0) and the role id (`SwitchUserRoles.objUserDetail.primaryRoleID`, else `userdata.objUserDetail.primaryRoleID`, else `GetUserList.primaryRoleID`). The same block is copied into all six list pages (for example `ViewBaptism.jsx:88-98, 168-207, 264-322`):
  - `UserAccessRight == 1` (read / write): Add and Import buttons, date-range filter, row actions Edit, Delete, View Certificate; the list is the whole parish (`UserId: 0`).
  - `UserAccessRight == 2` and role in **1 Admin, 7 Staff, 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor**: whole parish list, Add / Import / Edit / Delete rendered disabled, certificate allowed.
  - `UserAccessRight == 2` and any other role (in practice **10 Parishioner**): the list is filtered to the signed-in user (`UserId: User_Id`), no Add / Import / filter, row actions are **Request** (opens `RequestForm`) and **View Certificate**; the certificate viewer hides its toolbar (`hideToolbar={UserAccessRight == 2}`) and the certificate is rendered without the signature (`showSignature: UserAccessRight == 1`).
  - Any other value (0 = no rights row): falls into the `else` branch of the row actions, so **Edit, Delete and View are shown** while the header buttons are hidden (`ViewBaptism.jsx:192-206`). Defect.
- **Add / Edit / Import pages check nothing**: a read-only user can open `/add-baptism` or `/import-baptism` directly and save.
- **Ids in URLs** are only Base64 (`useEncryption.encryptId` = `btoa`, `FE\hooks\useEncryption.js:20-31`), not encryption.
- **Server.**

  | Controller | Class attribute | Effect |
  |---|---|---|
  | `BaptismController` (`BE\CHMS.API\Areas\Parish\Sacraments\BaptismController.cs:22-26`) | none | **anonymous** (no fallback policy found in `Program.cs` / `ServiceExtension.cs`) |
  | `ConfirmationController` (`:25`) | `[AllowAnonymous]` | **anonymous** |
  | `AnointingoftheSickController` (also serves funerals) | none | **anonymous** |
  | `RDLCReportController` (`BE\CHMS.API\Areas\Report\RDLCReportController.cs:20`) | `[AllowAnonymous]` | **anonymous: any certificate PDF can be generated by id without a token** |
  | `EucharistController` (`:25`), `MatrimonyController` (`:25`) | `[Authorize(JwtBearer)]` | token required |
  | `SacramentRequestController` (`:17`) | `[Authorize]` | token required |

- **Scope.** No action takes the parish, the user or the role from the token. `ParishId`, `UserId` (list restriction for parishioners), `RequestedUserId`, `showSignature` all come from the browser. Single-record reads, deletes and certificates work by id alone (only `GetEditConfirmationData` and the anointing / funeral by-id reads also test the parish), so any entry of any parish can be read, changed or deleted by id (IDOR), without a token on the three anonymous controllers.
- Controllers `catch` every exception, log it and still return HTTP 200 with an empty `ResultArgs`.

### 0.4 Register code ("Id") and the parish prefix setting

Every add page loads `GetParishSettingsbyIdAsync({ParishId, UserId})` and reads `settingData.parishSettingsDetails.isManual` into `PrefixSetting` (`AddBaptism.jsx:60-61`). When `PrefixSetting === false` the "Id" field is shown and required; otherwise it is hidden and the server generates the code. On edit the field is shown disabled. Server side `[Parish].[GetParishPrefixSetting]` is used by the template downloads to hide the Id column (`BaptismController.cs:240-251`). Generation rule in every save procedure: `ParishDetails.{Baptism|Eucharist|Confirmation|Anointing|Bereavement}CodeFormat` (matrimony form: `MemberCodeFormat`, defect) + (number of non-deleted entries of the parish + 1). The column is misnamed: **`ParishDetails.IsManual = 1` means automatic**. Counting rows gives duplicates after a delete or under concurrent saves; uniqueness is then checked only for typed codes, with a different scope in each procedure (parish for baptism and eucharist, all parishes for confirmation, matrimony and funerals, other members only for anointing). Per-register defects: 2.4 (flag read from parish 7), 5.4, 7.4.

### 0.5 Member picker shared by all add pages

All six add pages use the same block: "Filter By" (1 Family, 2 Member Name, "3" Member Id), then either a "Family Name" select (`confirmationSupportData.objConfirmationFamilyDetailslist`, or `eucharistSupportData.objEucharistFamilyDetailslist` on the eucharist page) or a "Search by ..." textbox (max 75), a **Filter** button, and the required **Member** select filled from `POST Confirmation/FilterMemberDetailsAsync {filterValue, searchValue, familyId, sacramentType, ParishId}`. `sacramentType` sent: baptism **0**, eucharist **2**, matrimony **3**, confirmation **4**, anointing **5**, funerals **6** (`AddBaptism.jsx:269`, `AddEucharist.jsx` handleFilter, `AddMatrimonyDetails.jsx:448`, `AddConfirmationDetails.jsx:249`, `AddAnnointingSick.jsx:235`, `AddFunerals.jsx:302`). These numbers differ from the request `SacramentType` (1 Baptism, 2 Eucharist, 3 Confirmation, 4 Matrimony, 5 Funerals). The procedure uses them as cross-sacrament pre-conditions (section 4).

So the anonymous `ConfirmationController` is a dependency of every register (support data + member filter).

### 0.6 Shared UI behaviour

- Lists use `components/mui/Table` (MaterialReactTable): the whole result is fetched in one call; search, sort, paging, Excel / PDF export and print are client-side (`excelname`, `pdfname`, `pdftitle` props).
- Every list defaults to the **last 6 months** (`previousDate.setMonth(getMonth() - 6)` to today). The Filter button sends the chosen range, or `1900-01-01` for both ends when the range is cleared.
- Delete confirmation text on every list: "Are you sure to delete this record?"; success toast "Deleted successfully".
- Save success toast "Saved successfully" then navigation back to the list. Required message "This field is required".
- No e-mail, SMS or notification is sent by any service of this area (no mail code in the six services).

---

## 1. Baptism register

### 1.1 List `baptism` (`ViewBaptism.jsx`)

- Menu: FeatureID **9** "Baptism" under parent **8** "Sacramental Register". (All menu ids of the area: 8 Sacramental Register (parent, `#`); 9 Baptism `baptism`; 10 Holy Eucharist `eucharist`; 11 Confirmation `confirmation`; 12 Matrimony `matrimony`; 14 Anointing of the Sick `anointing-sick`; 15 Bereavement and Funerals `bereavement-funerals`; 78 Sacramental Reports (parent); 79 Baptism `baptism-report`; 80 Holy Eucharist `eucharist-report`; 81 Confirmation `confirmation-report`; 82 Matrimony `marriage-report`; 83 Bereavement and Funeral `burial-report`; 3 New Registrations `registers` holds the request tab. The add, edit and import routes and the five `*-request-view` routes have no feature row, so `useMenuDetails` finds no right for them. `Parish.ModuleRights` for features 9-15: 195 rows with right 1 over 8 roles, 5 rows with right 2 over 2 roles, 1 row with right 0; for 79-83: 199 / 1 / 1.)
- Title "Baptism Details". Header buttons (right 1): "Add Baptism" -> `/add-baptism`, "Import" -> `/import-baptism`.
- Filter: "Date Range" + Filter.
- Grid columns: actions, Baptism Id (`baptismCode`), Family Name, Member (`memberName`), Date of Baptism, Baptism Name, God Father Name, God Mother Name, Pastor Name. Export names "Baptism Details".
- Row actions per 0.3. Request button disabled when `giveAccess !== 0` (`:183`).
- "View Certificate": `GET RDLCReport/GetBaptismCertificate {BaptismId, ParishId, showSignature}`; the returned relative URL is shown in `IFrameModal` titled "Baptism Certificate".
- Calls: `POST Baptism/GetBaptismDetails {ParishId, RoleId:-1, FromDate, ToDate, BaptismId:0, UserId}`; `DELETE Baptism/DeleteBaptismDetails?BaptismId=`.

### 1.2 Add / Edit `add-baptism[/:baptismId]` (`AddBaptism.jsx`)

| Field | Control | Required | Max | Notes |
|---|---|---|---|---|
| Filter By / Family Name / Search by / Filter | 0.5 | - | 75 | add mode only |
| Member (`memberId`) | select (add) / disabled textbox `memberName` (edit) | yes | - | on change in add mode: `GET Baptism/CheckBaptismMemberExist {UserId, BaptismId}`; `-99` -> warning "Member name already exists" |
| Baptism Id (`baptismCode`) | text | yes when prefix is manual-off (0.4) | 50 | disabled on edit |
| Date of Baptism | date | yes | - | max today |
| Baptism Name | text | yes | 100 | |
| God Father Name | text | yes | 50 | |
| God Mother Name | text | yes | 50 | |
| Pastor Name (`baptismPaster`) | text | yes | none | default = `GetUserList.parishPastorName` (`:207`) |
| Father Name | text | yes | 50 | |
| Mother Name | text | yes | 50 | |

- Save: `POST Baptism/SaveBaptismDetails {BaptismId, baptismCode, FamilyId, UserId, DateofBaptism, GodFatherName, GodMotherName, PastorName, baptismName, ParishId, NameofFather, NameofMother}`.
- Results (`:113-131`): 200 "Saved successfully" -> `/baptism`; -99 "Member name already exists"; -203 "Baptism id already exists". Service mapping `BaptismService.cs:170-185`.
- Load: `GET Baptism/GetBaptismDetailsByID {BaptismId}` (edit) or `GET Baptism/GetBaptismSupportData {ParishId}` (add); `GET Confirmation/GetConfirmationSupportdataAsync`.
- Not on the form although columns exist: date / place / country of birth, place of baptism, city, state, country, domicile, surname, "certificate received".
- Defects: `React.useEffect` called inside an `if/else` (`:241-253`, hook rule broken); `GetMemberSupportData` (`Baptism/GetMemberByFamilyId`) is driven by `dpdFamilyName`, a field no control sets (dead); the Pastor Name box has no max length while the column is varchar(250).

### 1.3 Backend chain

All in `BaptismController` (anonymous) -> `BaptismService` -> `BaptismRepository`.

| Action | Procedure | Notes |
|---|---|---|
| `GetBaptismDetails` POST | `[Parish].[FetchBaptismDetails]` | 2 result sets: parish pastor row, list |
| `GetBaptismDetailsByID` GET | `[Parish].[FetchBaptismDetails]` | list (1 row) + member dropdown |
| `GetBaptismSupportData` GET | `[Parish].[SaveBaptismDetails]` (action switch) | families, pastors |
| `GetMemberByFamilyId` GET | `[Parish].[SaveBaptismDetails]` | members of the family, family heads |
| `SaveBaptismDetails` POST | `[Parish].[SaveBaptismDetails]` | scalar status |
| `CheckBaptismMemberExist` GET | `[Parish].[SaveBaptismDetails]` | scalar |
| `SaveRequestDetails` POST | `[Parish].[SaveBaptismDetails]` | old request flow (8.3) |
| `DeleteBaptismDetails` DELETE | `[Parish].[SaveBaptismDetails]` | scalar |

ActionIds of `[Parish].[SaveBaptismDetails]` as sent by `BaptismRepository.cs` (:89, :117, :144, :175, :194, :218): 1 save, 2 delete, 3 request, 4 members of a family, 5 support data, 6 member-exists.

### 1.4 `[Parish].[SaveBaptismDetails]` (DB)

Parameters: `@ActionId, @UserId, @FamilyId, @BaptismId, @PastorId, @ParishId, @IsDeleted, @BaptismName varchar(50), @DateofBaptism varchar(250), @GodFatherName varchar(100), @GodMotherName varchar(100), @NameofFather varchar(100), @NameofMother varchar(100), @GiveAccess, @RequestedUserId, @PastorName varchar(max), @RequestFor tinyint, @RequestReason varchar(255), @BaptismCode varchar(50)`. `READ UNCOMMITTED`; no transaction although it writes two tables.

- **Code generation** (runs before any action when `@BaptismId = 0` and `dbo.ParishDetails.IsManual = 1`): `@BaptismCode = ParishDetails.BaptismCodeFormat + (COUNT of non-deleted baptisms of the parish + 1)`, or just the number when the prefix is empty. The flag is misnamed: **`IsManual = 1` means the code is generated** (the page hides the box when `isManual` is true). Counting rows makes a duplicate code after a delete (count drops) and under concurrency.
- **Action 1, insert** (`@BaptismId = 0`):
  - rule 1: the member must have no other non-deleted baptism row **in any parish** (`UserId = @UserId`, no parish filter) -> else `-99`;
  - rule 2: `BaptismCode` unique among non-deleted rows of the parish -> else `-203`;
  - inserts `UserId, FamilyId, BaptismName, DateofBaptism, GodFatherName, GodMotherName, ParishId, InsertedDate, NameofFather, NameofMother, BaptismCode, PastorName, PastorRole, ParishName, PlaceofBaptism, Role`. `PastorRole` = role name of `@PastorId` (the page never sends a pastor id, so NULL); it is also written into the **int** column `Role`. `ParishName` = `ParishDetails.Name`. `PlaceofBaptism` = the parish address composed from `ParishDetails.RAAddressLine1/2, RACity, States_Full.StateName, Countries.Country, RAZipcode` (the place is always the parish itself; it cannot be typed).
  - then upserts **`dbo.MemberSacramentsDetails`** for the member (`DateofBaptism, NameofGodFather, NameofGodMother, BaptisedPastor, BaptisedParishName, BaptisedPlacename`). So the register save overwrites the sacrament summary of the member profile.
- **Action 1, update**: same duplicate-member rule (excluding itself); the code-uniqueness rule is **not** applied and the code is not updated; resets `GiveAccess = 0, RequestedUserId = 0` (an edit closes an open correction request); same `MemberSacramentsDetails` upsert. No parish check on the row being updated.
- **Action 2, delete**: `UPDATE Baptismdetails SET Isdeleted = 1 WHERE BaptismId = @BaptismId`. No parish check, no `Deletedby`, **no rule** (a baptism with a eucharist / confirmation entry can be deleted) and `MemberSacramentsDetails` is not cleared.
- **Action 3, old request flow**: `GiveAccess = 1` stores `RequestedUserId, RequestedOn, RequestFor, RequestReson` on the row and inserts a `Parish.Notifications` row to the parish pastor (`ParishDetails.ParishPastorId`) titled "Request to Certificate|Correction Baptism Register"; any other value only sets `GiveAccess`.
- **Action 4**: members of a family (`Parish.Families` -> `Parish.FamilyUsers` -> `dbo.UserDetails`) and the names of the family members with `FamilyRelationshipTypeID` 1 (returned as mother) and 2 (returned as father). Not used by the page (1.2).
- **Action 5**: active families of the parish; users with `CHMSRoleId = 6` of the parish. The page does not use the result.
- **Action 6**: member-exists check (200 / -99).

### 1.5 `[Parish].[FetchBaptismDetails]` (DB)

Parameters `@ParishId, @FromDate, @ToDate, @RoleId, @BaptismId, @UserId`.
- List (`@BaptismId = 0`): set 1 = parish pastor id and name; set 2 = `BaptismId, BaptismName, Role (dbo.Roles name), DateofBaptism 'MM/dd/yyyy', PlaceofBaptism, Dateofbirth (the unused column of the baptism row), NameofFather, NameofMother, ParishName (ParishDetails.Name), PastorName, GodFatherName, GodMotherName, GiveAccess, BaptismCode, RequestedUserId, MemberName (UserDetails first + last), RequestFor, RequestReason, FamilyName`. Filter: `@UserId > 0` -> the rows of that member (date range ignored), else the date range (skipped when either end is 1900-01-01); non-deleted row and member; `ParishId = @ParishId`. Sort `FORMAT(U.CreatedDate,'MM/dd/yyyy') DESC` (a **string** sort on the member's creation date). `@RoleId` unused. No paging.
- By id: the row (**no parish filter: any id can be read anonymously**) + a one-row member dropdown.
- The `baptismApprovelist` read by `BaptismRequestView.jsx` is not returned by this procedure (the repository reads only two sets): the old request view can only show an empty grid.

---

## 2. Holy Eucharist register

### 2.1 List `eucharist` (`ViewEucharist.jsx`)

- Title "Holy Eucharist Details"; buttons "Add ..." and "Import" (right 1). Date-range filter.
- Grid: actions, Eucharist Id (`eucharistCode`), Family Name, Member (`eucharistName`), Date of Holy Eucharist (`dateofHE`), Pastor Name.
- Row actions per 0.3; "View" = certificate `GET RDLCReport/GetCommunionCertificate {EucharistId, ParishId}` in a modal "Holy Eucharist Certificate" (the thunk drops `showSignature`, `EucharistAction.js:118`, so the signature is never shown).
- **Defect:** the Request button is disabled when `giveAccess == 0` (`ViewEucharist.jsx:193`), the opposite of baptism / confirmation / funerals (`!== 0`); same inversion in `ViewMatrimonyDetails.jsx:164`.
- Calls: `POST Eucharist/GetEucharistDetailsAsync {ParishId, FromDate, ToDate, UserId}`; `DELETE Eucharist/DeleteEucharistDetailsAsync {EucharistId, UserId}`.

### 2.2 Add / Edit `add-eucharist`, `edit-eucharist/:eucharistId` (`AddEucharist.jsx`)

| Field | Control | Required | Max | Notes |
|---|---|---|---|---|
| member picker | 0.5 | Member yes | 75 | `GET Eucharist/CheckEucharistMemberExist {UserId, EucharistId}` on change; -99 "Member name already exists" |
| Eucharist Id (`EucharistCode`) | text | yes when prefix manual-off | 75 | disabled on edit |
| Date of Holy Eucharist | date | yes | - | max today |
| Date of Reconciliation | date | no | - | max = date of eucharist |
| Pastor Name | text | yes | 75 | default parish pastor name |
| Remarks | textarea | no | 500 | |

- Save: `POST Eucharist/SaveEucharistDetailsAsync {eucharistId, parishId, eucharistCode, familyId, userId, dateofHE, reconciliationdate, remarks, pastorId, pastorName}`.
- Results: 200 saved; **-92 / -93 "Baptism is required"**; -98 "Eucharist Id already exists"; -99 "Member name already exists". Service mapping `EucharistService.cs:224-252` (procedure -91 exists, -99 baptism not found, -98 code exists, -92 baptism not found).
- Cross-sacrament rule: **a eucharist entry needs a baptism date on the member's sacrament summary** (2.4).
- Load: `GET Eucharist/GetEucharistSupportdataAsync {ParishId}`, `POST Eucharist/GetEucharistDetailsAsync {eucharistId}`.

### 2.3 Backend chain

`EucharistController` (`[Authorize]`) -> `EucharistService` -> `EucharistRepository`: list / by id (`@ActionId = 1`) and support data (2) = `[Parish].[GetEucharistDetails]`; save (1), old request (2), delete (3), member-exists (4) = `[Parish].[SaveEucharistDetails]`.

### 2.4 `[Parish].[SaveEucharistDetails]` (DB)

Parameters `@ActionId, @EucharistId, @UserId, @MemberId, @DateofHE varchar(max), @FamilyId, @ParishId, @PastorId, @PastorName varchar(500), @Remarks varchar(max), @Reconciliationdate varchar(max), @GiveAccess, @RequestedUserId, @EucharistCode varchar(50)`.

- Insert rules, in this order:
  1. the member has no other non-deleted eucharist row (any parish) -> else `-91` (service -> -99, page "Member name already exists");
  2. the code is not used by a non-deleted row of the parish -> else `-98` ("Eucharist Id already exists");
  3. **the member must be baptised**: `EXISTS (dbo.MemberSacramentsDetails WHERE UserId = @UserId AND DateofBaptism <> '')` -> else `-99` (service -> -93 "Baptism not found", page "Baptism is required"). The check reads the **member profile summary, not `dbo.BaptismDetails`**: a baptism date typed on the member profile (baptised elsewhere) satisfies it, and a deleted baptism entry still satisfies it (1.4).
- Insert writes `UserId, MemberId (= UserId), EucharistCode, DateofHE, FamilyId, ParishId, PastorId, Remarks, Reconciliationdate, ParishName, PastorName, InsertedDate, PlaceofEucharist (parish address, as baptism), FamilyName (copied from Parish.Families)`.
- On success updates `MemberSacramentsDetails` (`DateofEucharist, EucharistedPastor, EucharistedParishName, DateofReconciliation, EucharistedPlacename`) only if a row exists.
- Update (`@EucharistId > 0`): no duplicate rule, no baptism rule, code unchanged; `GiveAccess` is not reset (unlike baptism and confirmation).
- Delete (action 3): `Isdeleted = 1, Deletedby = @UserId` by id; no parish check, no rule, summary not cleared.
- Old request (action 2): `GiveAccess = 1` + notification "Request to Edit Holy Eucharist Register" to the parish pastor (content is HTML with the names).
- Defects:
  - **the automatic-code flag is read from parish 7**: `SELECT TOP 1 ISNULL(ISMANUAL,0) FROM dbo.ParishDetails WHERE ParishId = 7` (hard-coded id), so every parish follows parish 7's setting;
  - `@ParishName` is declared and never assigned: `HolyEucharistDetails.ParishName` and `MemberSacramentsDetails.EucharistedParishName` are always NULL;
  - the insert stores `ISNULL(@EucharistCode, generated)` (an empty string is not NULL) and then runs `UPDATE HolyEucharistDetails SET EucharistCode = @generated WHERE UserId = @UserId AND ParishId = @ParishId`, which also rewrites the code of the member's deleted rows;
  - dates are stored as text (`DateofHE`, `Reconciliationdate` are varchar(max)) and cast on every read;
  - two-table write without a transaction.

### 2.5 `[Parish].[GetEucharistDetails]` (DB)

- Action 1, by id: row (`EucharistName` = member first + last, `DateofHE` cast to date, parish name from `ParishDetails`) + member dropdown. The parish filter is applied only to the dropdown lookup, not to the row.
- Action 1, list: `EucharistId, UserId, EucharistName, DateofHE 'MM/dd/yyyy', ParishName, PastorName, Remarks, EucharistCode, FamilyName, GiveAccess, RequestedUserId, ParishPastorId (always 0)` + a second set with the parish pastor. **Defect (operator precedence):** the filter is `(@userid > 0 AND HE.UserId = @userid) OR (@userid = 0 AND dateRange) AND notDeleted AND UD.ParishId = @ParishId`, so for a parishioner (`@userid > 0`) deleted rows are returned and the parish is not checked; and the parish test uses the **member's** parish (`UD.ParishId`), not the entry's. Sort is on a formatted string ('MM/dd/yyyy'), not chronological.
- Action 2: families of the parish with a family card number; pastors (`CHMSRoleId = 6`); the parish itself (id, name). With `@FamilyID > 0`: members of the family.
- Action 3 (member filter with a 4th option "family card number"): not called by the application (the pages use the confirmation one).

---

## 3. Confirmation register

### 3.1 List `confirmation` (`ViewConfirmationDetails.jsx`)

- Title "Confirmation Details"; Add / Import; date-range filter.
- Grid: actions, Confirmation Id, Family Name, Member (`confirmationName`), Date of Confirmation, Pastor Name, Parish Name.
- "View" = `GET RDLCReport/GetConfirmationCertificate {confirmationId, ParishId, showSignature}`, modal "Confirmation Certificate".
- Calls: `POST Confirmation/GetConfirmationDetailsAsync {ParishId, FromDate, ToDate, UserId}`; `DELETE Confirmation/DeleteConfirmationDetailsAsync {confirmationId, UserId}`.

### 3.2 Add / Edit (`AddConfirmationDetails.jsx`)

| Field | Control | Required | Max | Notes |
|---|---|---|---|---|
| member picker | 0.5 | Member yes | 75 | `GET Confirmation/CheckConfirmationMemberExist {UserId}` |
| Confirmation Id | text | yes when prefix manual-off | 15 | |
| Date of Confirmation | date | yes | - | max today |
| Pastor Name | text | yes | 150 | |
| Sponsor Name | text | no | 50 | |
| Remarks | textarea | no | 1500 | |

- Save: `POST Confirmation/SaveConfirmationDetailsAsync {confirmationId, FamilyId, userId, DateofConfirmation, parishid, remarks, pastorName, sponsorName, ParamConfirmCode}`.
- Results: 200 saved; **-93 "Baptism is required"**; -144 "Confirmation Id Already Exists"; -99 "Member name already exists" (`:120-138`; service `ConfirmationService.cs:65-88`).
- Edit load: `POST Confirmation/GetConfirmationDataByID {ParishId, confirmationId, RequestType: 5}` -> `[Parish].[GetEditConfirmationData]`.

### 3.3 Backend chain

`ConfirmationController` (`[AllowAnonymous]`) -> `ConfirmationService` -> `ConfirmationRepository`: list (action 1), support data (2) and member filter (3) = `[Parish].[GetConfirmationDetails]`; save (1), old request (2), delete (3), member-exists (4) = `[Parish].[SaveConfirmationDetails]`; edit load = `[Parish].[GetEditConfirmationData]` (the procedure text is `CREATE PROCEDURE GetEditConfirmationData` without a schema; it filters by id **and** parish, the only single-record read of the area that does).

### 3.4 `[Parish].[SaveConfirmationDetails]` (DB)

Parameters `@ActionId, @ConfirmationId, @UserId, @DateOfConfirmation date, @FamilyId, @ParishId, @PastorId, @Remarks varchar(max), @GiveAccess, @RequestedUserId, @SponsorName varchar(50), @PastorName varchar(200), @ParamConfirmCode varchar(max)`.

- Code: generated `ParishDetails.ConfirmationCodeFormat + (count of non-deleted rows of the parish + 1)`; when `ParishDetails.IsManual = 0` the typed code is used instead.
- Insert rules, in order:
  1. no other non-deleted confirmation of the member (any parish) -> `-91` (service -> -99 "Member name already exists");
  2. **the member must be baptised** (`MemberSacramentsDetails.DateofBaptism <> ''`, same summary-table check as 2.4) -> `-99` (service -> -93, page "Baptism is required");
  3. code not used by **any** row (`ConfirmationCode = @code`, no parish filter and deleted rows included) -> `-144` "Confirmation Id Already Exists".
- Insert writes `UserId, DateofConfirmation, FamilyId, PastorName, FamilyName, ParishName, ParishId, Remarks, ConfirmationCode, CreateDate, PlaceofConfirmation (parish address), SponsorName, DioceseId`. `ConfirmationName`, `NameofFather`, `NameofMother`, `City`, `State`, `CountryofConfirmation`, `IsReceivedCertificate`, `PastorId` are never written.
- Update: no rules, code unchanged, resets `GiveAccess = 0, RequestedUserId = 0`.
- On success updates `MemberSacramentsDetails` (`DateofConfirmation, ConfirmationedPastor, ConfirmationedParishName, ConfirmationedPlacename, ConfirmationSponsorname`) if the row exists.
- Delete (3): `Isdeleted = 1, Deletedby = @UserId` by id, no parish check, no rule.
- Member-exists (4): 201 free, -99 taken.
- **No eucharist rule in the save** (the member picker applies one, section 4) and no age rule.

### 3.5 `[Parish].[GetConfirmationDetails]` action 1 (DB)

List columns: `ConfirmationId, UserId, ConfirmationCode, confirmationName ("Last, First"), RequestedUserId, GiveAccess, DateofConfirmation 'MM/dd/yyyy', ParishName, PastorName, Remarks, FamilyName`. Same precedence defect as 2.5 (`A OR B AND notDeleted AND CD.ParishId = @ParishId`): a call with `@userid > 0` returns that member's rows of any parish, deleted included. The `LEFT JOIN dbo.BaptismDetails ON BD.UserId = CD.UserId` multiplies rows when the member has more than one baptism row (deleted ones count). Sort on a formatted string. By id (`@ConfirmationId <> 0`): no parish filter. The `objRequestConfirmationlist` read by `ConfirmationRequestView.jsx` is not returned.

---

## 4. Shared member filter and support data (`[Parish].[GetConfirmationDetails]` actions 2 and 3)

- **Support data** (`GET Confirmation/GetConfirmationSupportdataAsync {ParishId}`, action 2): (a) active families of the parish that have a `FamilyCardNumber`; (b) pastors = `UserDetails` of the parish with `CHMSRoleId = 6` (unused by the pages); (c) the parish itself as an `(Id, Value)` list of one row: this is the "Buried with the rites of" select of the funeral form, so it can only ever be the own parish; (d) `ParishDetails.IsManual`. With `@FamilyID > 0`: members of that family.
- **Member filter** (`POST Confirmation/FilterMemberDetailsAsync`, action 3): returns `(UserID, "Last, First")` of active, non-deleted `UserDetails` of the parish where
  - filter 1: `F.FamilyID = @FamilyID`; filter 2: `"Last, First" LIKE '%search%'`; filter 3: `UD.MemberCardNumber LIKE '%search%'` ("Member Id" = the member card number);
  - and the **cross-sacrament pre-condition** by `@SacramentType`, read from `dbo.MemberSacramentsDetails`:

    | `sacramentType` sent | Page | Members offered |
    |---|---|---|
    | 0 | Baptism | all |
    | 2 | Holy Eucharist | only members with a baptism date |
    | 3 | Matrimony | only members with a baptism date |
    | 4 | Confirmation | only members with a **eucharist** date |
    | 5 | Anointing | all |
    | 6 | Funerals | all |

  - a second result set (parish pastor) that the repository ignores.
- **Defects:** the query joins `UserDetails` to `Parish.Families` on the parish only (`F.ParishId = UD.ParishId`) and `FamilyUsers` to the family, never `FamilyUsers.UserId = UD.UserId`. So "Filter by Family" returns **every active member of the parish** when the chosen family has at least one member, not the members of the family; the other filters build a parish-members x families x family-users product hidden by `DISTINCT`. Leading-wildcard `LIKE` on a computed name. Members who are not in any family row are still returned (as long as the parish has one family with users); a parish without families gets nobody.
- The rules are therefore: eucharist needs baptism (picker + save), confirmation needs baptism (save) and eucharist (picker only), matrimony needs baptism (picker only). There is **no age rule anywhere**.

---

## 5. Matrimony register

### 5.1 List `matrimony` (`ViewMatrimonyDetails.jsx`)

- Title "Matrimony Details"; Add / Import; date-range filter.
- Grid: actions, Matrimony Id (`registerNumber`), Bridegroom, Bride, Date of Marriage, Pastor Name, Witness1, Witness2.
- "View" = `GET RDLCReport/GetMatrimonyCertificate {MatrimonyId, ParishId, showSignature}`, modal "Matrimony Certificate".
- Calls: `POST Matrimony/GetMatrimonyDetailsAsync {MatrimonyId:0, ParishId, FromDate, ToDate, UserId}`; `DELETE Matrimony/DeleteMatrimonyDetailAsync?MatrimonyId=` (toast built in the thunk, `MatrimonyAction.js:37-41`).

### 5.2 Add / Edit `add-matrimony[/:matrimonyid]` (`AddMatrimonyDetails.jsx`)

Panel "Church Details": member picker (0.5; Member required), Date of Marriage (required, max today), Pastor Name (required text, default parish pastor), Matrimony Id (`MarriageId`, required when prefix manual-off).

Panel "Groom's Details" / "Bride's Details" (all required except middle names): First Name (50), Middle Name (50), Last Name (50), Date of Birth (max today), Father Name (50), Mother Name (50), Family Name (groom 50, bride 75).

Panel "Witness": Witness 1 (75, required), Witness 2 (75, required), Remarks (100).

- When the member is chosen (add mode): `GET Matrimony/CheckMatrimonyMemberExist {UserId, MatrimonyId}`; if 200, `GET Matrimony/GetMemberDetailsByMemberId {MemberId}` and the form is prefilled by gender: **gender 0 fills the groom fields and clears the bride, gender 1 fills the bride fields and clears the groom** (`:284-360`). The other spouse is typed as free text: **only one spouse is linked to a member**.
- Save: `POST Matrimony/SaveMatrimonyDetailAsync {MatrimonyId, Bridegrooms*, Brides*, Witness1, Witness2, Remarks, FamilyId, PastorName, MemberId, DateofMarriage, BridegroomsFamilyName, BridesFamilyName, MarriageId}`.
- Results: 200 saved; -99 "Record already exists" (the member-exists check gives "Member name already exists"); -94 "Marriage Id already exists"; 500 "Unable to save".
- **No age check and no baptism / confirmation check in the page**; the procedure has none either (5.4); only the member picker requires a baptism date (section 4).
- The page loads the whole 6-month list on open (`:172-181`) for no visible purpose.

### 5.3 Backend chain

`MatrimonyController` (`[Authorize]`) -> `MatrimonyService` -> `MatrimonyRepository`: `[Parish].[GetMatrimonyDetails]`, `[Parish].[DeleteMatrimonyDetails]`, `[Parish].[SaveMatrimonyDetails]`, `[Parish].[GetMatrimonySupportData]` (also `GetMemberByFamilyId`), `[Parish].[GetMatrimonyMemberDetailsById]`, `[Parish].[GetMatrimonyMemberExist]`, `[Parish].[SaveMatrimonyRequest]`.

### 5.4 Matrimony procedures (DB)

**`[Parish].[SaveMatrimonyDetails]`** (27 parameters: ids, the groom / bride fields, `@Witness1/2`, `@Remarks`, `@PastorName`, `@FamilyId`, `@MemberId`, `@DateofMarriage`, `@BridegroomsFamilyName`, `@BridesFamilyName`, `@MarriageId` (the typed code), `@RegisterId`; `@DioceseId` comes from the browser, `AddMatrimonyDetails.jsx:139`).
- Code: generated when `ParishDetails.IsManual = 1` as **`MemberCodeFormat`** + (count + 1): it uses the **member** code prefix although `ParishDetails.MarriageCodeFormat` exists (defect). The insert stores `ISNULL(@MarriageId, generated)`.
- Insert rules: (1) no other non-deleted row with the same `FamilyId` **and** `UserId` -> `-99` (the pre-check `GetMatrimonyMemberExist` is stricter: any non-deleted matrimony of the member; a member can therefore get a second marriage entry by choosing another family or by calling the API); (2) when the code is manual, `RegisterNumber = @MarriageId` not used by a non-deleted row of **any** parish -> `-94`.
- **No age rule, no baptism / confirmation rule, no check of an existing marriage of the other spouse, no check that the member's gender matches the side filled.**
- Writes the row with `ParishName`, `ParishAddress` (parish address) and `MarriageCity` (`ParishDetails.RACity`) copied in; then upserts `MemberSacramentsDetails` (`DateofMarriage, HusbandName "Last, First", WifeName, MarriageParish, MarriagePastor, MarriagePlace, MarriageWitness1/2`) **for the linked member only**.
- Update: same family + member rule, all fields, code unchanged; `GiveAccess` not reset.
- Service mapping defect: code-exists (-94) returns the message "Email already exists" (`MatrimonyService.cs:82-90`); the page shows its own text.

**`[Parish].[GetMatrimonyDetails]`** (`@MatrimonyId, @ParishId, @FromDate, @ToDate, @UserId`):
- by id: the row (no parish filter) + member dropdown. **The middle names are not selected**, so an edit loads them empty and the save blanks `BridegroomsMiddleName` / `BridesMiddleName` (defect).
- list: three sets: rows (`Bridegroomsname` / `BridesName` as "Last, First", dates `MM/dd/yyyy`, parents, witnesses, `ParishName`, `MarriageCity`, `GiveAccess`; `PastorName` is selected twice, once as a sub-query on the never-filled `PastorId`), the old "requested" list (`GiveAccess = 1`, with requester and date), the parish pastor. Same precedence defect as 2.5 for `@userid > 0`. Sort on a formatted string.

**`[Parish].[DeleteMatrimonyDetails]`**: `IsDeleted = 1, DeletedDate = GETDATE()` by id; no parish check, no user, no rule, summary not cleared.

**`[Parish].[GetMatrimonyMemberDetailsById]`**: `UserDetails` + `Parish.FamilyUsers` + `Parish.Families`: first / middle / last name, `Gender`, `DOB`, father and mother names through the scalar function `dbo.GetFamilyRelationByID(FamilyID, 1 | 2)`, family name. Returns one row per family of the member (the repository takes the first).

**`[Parish].[GetMatrimonySupportData]`**: action 1 families + pastors; action 2 members of a family **older than 18** (`DATEDIFF(YEAR, DOB, GETDATE()) > 18`): this is the only age rule of the area and it is **dead** (`Matrimony/GetMemberByFamilyId` is exported by the redux file but the page uses the shared member filter, section 4).

**`[Parish].[SaveMatrimonyRequest]`** (old flow): 1 = request + notification "Request to Edit Matrimony Register"; 2 = approve; a missing `ELSE` makes the last block run for every value (a second result set `0`).

---

## 6. Anointing of the Sick

### 6.1 List `anointing-sick` (`AnnointingSick.jsx`)

- Title "Anointing of the Sick Details"; button "Add Anointing of the Sick"; date-range filter. No import, no certificate, no request button (parishioners see their rows with no action).
- Grid: actions (Edit, Delete), Anointing Sick Id (`anointingoftheSickCodeGen`), Member (`baptismalName`), Family Name, Date of Anointing Sick, Name of the Place (`city`), Pastor Name, Mass Conducted on.
- Calls: `POST AnointingoftheSick/GetAnointingoftheSickAsync {RoleId, ParishId, FromDate, ToDate, UserId}`; `DELETE AnointingoftheSick/DeleteAnointingoftheSickAsync {ParishId, AnointingoftheSickId}`.

### 6.2 Add / Edit (`AddAnnointingSick.jsx`)

| Field | Required | Max | Notes |
|---|---|---|---|
| member picker (0.5), Member | yes | | no member-exists call is made (the thunk for `AnointingoftheSick/CheckAnointingoftheSickMemberExist` is imported but never dispatched) |
| Anointing Sick Id (`AnointingCode`) | when prefix manual-off | 15 | |
| Date of Anointing Sick | yes | | max today |
| Parish/Hospital (`Location`) | no (rule commented out) | 100 | **never saved**: the payload sends `PlaceofAnointingoftheSick: ""` (`:201`) |
| Name of the Place (`Place` -> `City`) | yes | 100 | |
| Pastor Name | yes | | text |
| Mass Conducted On | no | | max today |
| Remarks | no | 500 | column is varchar(250) |

- Save: `POST AnointingoftheSick/SaveAnointingoftheSickAsync {AnointingoftheSickId, familyId, userId, BaptismalName (member display name), PlaceofAnointingoftheSick, City, parishid, MassConductedOn 'MM/DD/YYYY', PastorName, DateofAnointingoftheSick 'MM/DD/YYYY', Remark, AnointingSickId}`.
- Results: 200 saved; -99 "Date of Anointing Sick already exists" (same member and date); -94 "Annointing Sick Id already exists".
- A member may have several anointing entries (unlike the other registers).

### 6.3 Backend chain

`AnointingoftheSickController` (anonymous): `[Parish].[GetAnointingoftheSickDetails]` (list, by id, **delete**), `[Parish].[SaveAnointingoftheSickDetails]` (action 1 save, 2 member-exists).

### 6.4 Anointing procedures (DB)

- **Save**: `@DioceseID` is read from the parish. Code = `AnointingCodeFormat + (count + 1)` when `IsManual = 1`, else the typed one. Insert rules: (1) no non-deleted row of the same member with the **same date** -> `-99`; (2) in manual mode the code must not be used by a non-deleted row of **another member** (any parish) -> `-94` (the same member may reuse a code). Insert writes `UserId, BaptismalName (display name sent by the browser), DateofAnointingoftheSick, ParishId, PlaceofAnointingoftheSick, PastorId, CreatedOn, DioceseID, City, MassConductedOn, Remark, AnointingoftheSickCodeGen, PastorName`; returns the new id. Update: same-date rule; code unchanged. **`MemberSacramentsDetails` is not touched** (anointing is not on the member summary). Dates arrive as `MM/DD/YYYY` strings and are converted implicitly (server-language dependent).
- Member-exists (action 2) returns -99 when the member has any anointing row, but the page never calls it (`ExistCode` is read at `AddAnnointingSick.jsx:43` and never used): several entries per member are allowed.
- **List** (action 1): `AnointingoftheSickId, UserId, BaptismalName (member first + last), DateofAnointingoftheSick, ParishId, PastorId, PastorName, PlaceofAnointingoftheSick, City, ParishName, MassConductedOn, FamilyID, FamilyName, AnointingoftheSickCodeGen`. Family comes from `Parish.FamilyUsers`, so a member in two families is listed twice. Same precedence defect for `@userid > 0`. By id (action 3): filtered by id and parish.
- **Delete** (action 2 of the *Get* procedure): `Isdeleted = 1` by id only (the `ParishId` parameter is not used), anonymous endpoint. The service maps a returned status -99 to "Record referred" (`AnointingoftheSickService.cs:80-93`) but the procedure never returns it.

---

## 7. Bereavement and Funerals (served by `AnointingoftheSickController`)

### 7.1 List `bereavement-funerals` (`Funerals.jsx`)

- Title "Bereavement and Funerals Details"; button "Add Funeral Detail"; date-range filter; no import.
- Grid: actions, Funeral Id, Member (`baptismalName`), Family Name, Date of Death, Pastor Name, Parish Name.
- "View" = `GET RDLCReport/GetBereavementAndFuneralCertificate {BereavementAndFuneralId, ParishId, showSignature}`, modal "Death and Burial Certificate". Request button (sacramentType 5).
- Calls: `POST AnointingoftheSick/GetBereavementAndFuneralAsync`; `DELETE AnointingoftheSick/DeleteBereavementAndFuneralAsync {ParishId, BereavementAndFuneralId}`.

### 7.2 Add / Edit (`AddFunerals.jsx`)

| Field | Required | Max | Notes |
|---|---|---|---|
| member picker, Member (`UserId`) | yes | | `POST AnointingoftheSick/CheckBereavementAndFuneralMemberExist {UserId}`; -99 "Member name already exists" |
| Funeral Id | when prefix manual-off | 10 | |
| Date of Death | yes | | max today |
| Place of Death | yes | 200 | |
| Buried with the rites of (`ParishId`) | yes | | select of parishes (`objConfirmatiomParishDetailslist`): **the value is sent as the row's `ParishId`**, so a funeral "with the rites of" another parish is saved under that parish |
| Pastor Name | yes | | text |
| Place of Funeral | yes | 200 | |
| Date of Burial | yes | | max today, min date of death; "Date of Burial should be greater than Date of Death" (the test allows equal) |
| Spouse Name | no | 200 | column varchar(100) |
| Cause of Death | no | 200 | column varchar(100) |
| Remark | no | 250 | |

- Save: `POST AnointingoftheSick/SaveBereavementAndFuneralAsync {BereavementAndFuneralId, BereavementAndFuneralCode, UserId, ParishId, PastorName, DioceseID, BaptismalName, DateofDeath, PlaceofFuneral, PlaceofDeath, DateofBurial, SpouseName, CauseofDeath, Remark}`.
- Results: 200 saved; -99 "Record already exists"; -98 "Funeral Id already exists".

### 7.3 Backend chain

`[Parish].[GetBereavementAndFuneralDetails]` (action 1 list, 2 delete, 3 by id), `[Parish].[SaveBereavementAndFuneralDetails]` (action 1 save, 2 old request, 3 member-exists).

### 7.4 Funeral procedures (DB)

- **Save, insert**: rules (1) the member has no other non-deleted funeral row -> `-99`; (2) the **typed** code is not used by a non-deleted row (any parish) -> `-98`. Writes `UserId, BaptismalName, DateofDeath, ParishId, PlaceofDeath, PastorId, CreatedOn, DioceseID (from the browser), PlaceofFuneral, DateofBurial, CauseofDeath, Remark, SpouseName, BereavementAndFuneralCode, PastorName`. `Buriedwiththeritesof` is never written.
- **Hidden side effect: `UPDATE dbo.UserDetails SET IsActive = 0 WHERE UserId = @UserId`**: recording a funeral deactivates the member (on insert and again on every update). This fires the `dbo.UserDetails` triggers (SSO / EDV synchronisation, see the Diocese inventory B, 0.2). **Deleting the funeral entry does not reactivate the member.**
- Then upserts `MemberSacramentsDetails` (`DateofDemise, CauseofDeath, PlaceofBurial = place of funeral, PlaceofDeath, DemiseedPastor, DemiseedParishName`). Defects: **`DemiseedPlacename` receives `@DateofBurial`** (a date in a place column); `DemiseedPastor` is the name of `@PastorId`, which the page never sends, so it is empty while the typed `PastorName` is ignored.
- Update: no rules at all (member can be changed to one who already has a funeral row); code unchanged.
- Code generation defect: the prefix variable already contains `prefix + (count + 1)` and the generated code is `CONCAT(thatValue, count + 1)`: the number is appended twice (prefix "BF", 5 rows -> "BF66").
- Old request (action 2): notification "Request to Edit Bereavement Funeral Register".
- **List** (action 1): one result set (`BereavementAndFuneralId, ParishPastorId, UserId, BaptismalName, DateofDeath 'MM/dd/yyyy', ParishId, PastorId, PastorName, PlaceofFuneral, PlaceofDeath, ParishName, RequestedUserId, GiveAccess, Remark, DateofBurial, SpouseName, Nationality (of the never-set pastor id), CauseofDeath, FamilyID, FamilyName, BereavementAndFuneralCode`). The repository then reads a second set (`bereavementAndFuneralApprovelist`) that does not exist; the exception is swallowed (`AnointingoftheSickRepository.cs:162-171`) and the list still returns: the list works by accident and writes an error-log entry on every call. Same precedence defect; `ORDER BY` uses the creation date of the (NULL) pastor join, so the order is undefined.
- **By id** (action 3): the member for the dropdown is read with `SELECT @newUserId = UserId FROM BereavementAndFuneralDetails WHERE Isdeleted = 0` **without the id filter**, i.e. from an arbitrary row. The edit page uses that dropdown value as `BaptismalName` on save (`AddFunerals.jsx:164-168`), so **editing a funeral can overwrite the stored name with another person's name**.
- **Delete** (action 2): `Isdeleted = 1` by id when not already deleted; parish not checked; anonymous.

---

## 8. Sacramental register requests

### 8.1 Who requests (`RequestForm.jsx`, modal on the baptism, eucharist, confirmation, matrimony and funerals lists)

A parishioner (right 2, role not in 1/6/7/11/12) clicks **Request** on one of his own register rows. Modal "{Sacrament} Register Request Form": "Request For" radio **1 Certificate / 2 Correction** (default 1), "Request Reason" (required, max 500 in the box, column varchar(255)). Save -> `POST SacramentRequest/SaveSacrementRequestAsync {SacramentRequestId:0, SacramentType (1 Baptism, 2 Eucharist, 3 Confirmation, 4 Matrimony, 5 Funerals), SacramentID, GiveAccess:1, RequestedUserId, ParishId, RequestFor, RequestReason}`. Toast "Request sent successfully" when the returned status is 1. The request state lives in the `Baptism` redux slice for all five sacraments.

### 8.2 Who approves (`Administration/newRegisteration/partials/SacramentRequest.jsx`, tab of route `registers`)

- Filters: Sacrament Type (All -1, 1..5), Status (**1 Requested, 2 Approved, 3 Rejected**; default 1), Filter button. `GET SacramentRequest/GetSacramentalRequestsAsync {parishId, SacramentType, RequestStatus}` -> `[Parish].[GetSacramentRequests]`.
- Grid: actions (Approve, Reject; only while the Requested filter is active), register code as a link opened in a new tab (certificate request -> the register list; correction request -> the edit page), Sacrament, Request For (badge), Request Reason, Request Date. Export "Sacramental Register Request".
- Approve / Reject: `POST SacramentRequest/SaveSacrementRequestAsync {SacramentRequestId, GiveAccess: 2 | 3, parishId, SacramentType, SacramentID}` -> `[Parish].[UpdateSacramentRequestStatus]`; toasts "Request approved successfully" / "Request rejected successfully" (the service returns `GiveAccess` as the status code, `SacramentService.cs:60-62`).
- **Defects:** the edit links pass `row.original.requestID` (the request id, not the register id) and mix encrypted and plain ids (`:176-198`): baptism, confirmation and funerals links send a plain request id to pages that Base64-decode the parameter, eucharist and matrimony send the encrypted request id. The correction link therefore opens the wrong record or none. The column header is "Baptism Id" for every sacrament.
- `[Parish].[UpdateSacramentRequestStatus]` (parameters `@SacramentType, @RequestedBy, @RequestFor, @RequestReason, @RequestStatus, @SacramentID, @ParishId, @SacramentRequestId`; the repository sends the DTO's `GiveAccess` as `@RequestStatus`, `SacramentRepository.cs:47-62`):
  - `@SacramentRequestId = 0` (new request): `EXEC Parish.SaveSacramentHistory`, which inserts the `Parish.SacramentRequestHistory` row (status 1, title "Baptism" / "Eucharist" / "Confirmation" / "Matrimony" / "Bereavement and Funerals", request title "Certificate" / "Correction", the sacrament id also copied into the matching `BaptismID / EucharistID / ConfirmationID / MatrimonyID / FuneralID` column) and a **`Parish.Notifications`** row for the parish pastor (`ParishDetails.ParishPastorId`) titled "Request to {Certificate|Correction} {Sacrament} Register" with the reason as content;
  - `@SacramentRequestId > 0`: sets `RequestStatus` (2 approved, 3 rejected) and `CompletedDateTime`;
  - then sets `GiveAccess` on the register row: **1 while a request is open, 0 once approved or rejected**. That is the only effect: `GiveAccess` only disables the Request button (one open request per entry). **Approval does nothing else**: no certificate is issued or unlocked (the parishioner can view the certificate at any time, 0.3), a correction does not give the parishioner an edit right, the requester is not notified, and who approved is not stored. The parish user is expected to act by hand (open the certificate, or edit the entry through the link) and then press Approve.
  - No check that the request or the register row belongs to `@ParishId`; no check of the current status (an approved request can be approved again by calling the API). Multi-table write without a transaction.
- `[Parish].[GetSacramentRequests]` (`@ParishId, @SacramentType = -1, @RequestStatus`): `UNION ALL` of the history joined to each of the five register tables by its own id column; returns `RequestID, SacramentId, code, SacramentTitle, SacramentType, RequestFor, RequestTitle, RequestReason, RequestStatus, RequestedDate 'MM/dd/yyyy', RequestStage`. The requester's name is not returned. No sort, no paging.
- Dashboard: the request reaches the pastor as a `Parish.Notifications` row (the notification list belongs to the dashboard / communication area). The "Sacramental Requests" dashboard card (`dashboard/partials/Request.jsx`) is dead code.

### 8.3 Old per-sacrament request flow (dead UI, live endpoints)

The five `*RequestView.jsx` pages list `baptismApprovelist` / `objRequestConfirmationlist` / `bereavementAndFuneralApprovelist` / `matrimonyRequestedList` returned as an extra result set by the list procedures and call `Baptism/SaveRequestDetails`, `Confirmation/SaveConfirmationRequestDetailsAsync`, `Eucharist/SaveEucharistRequestDetailsAsync`, `AnointingoftheSick/SaveBereavementRequestDetails`, `Matrimony/SaveMatrimonyRequest` with `GiveAccess` 1 (request), 2 or 0 (approve / reject; baptism sends 0 for both, `BaptismRequestView.jsx:134-147`). They are reachable only by URL (0.1). The procedures behind them (action 3 of `SaveBaptismDetails`, action 2 of `SaveEucharistDetails`, `SaveConfirmationDetails` and `SaveBereavementAndFuneralDetails`, and `SaveMatrimonyRequest`) set `GiveAccess` on the register row and, for a request, insert a `Parish.Notifications` row for the parish pastor ("Request to Edit ... Register"). Only the matrimony and funeral list procedures still return a "requested" list; baptism, eucharist and confirmation views get nothing. The whole flow is superseded by 8.1 / 8.2: **Drop**.

---

## 9. Excel import (baptism, eucharist, confirmation, matrimony)

Same four-step wizard in the four import pages (steps "Download Template", "Upload Data", "Validate Data", "Save Data"); the step is resumed from `GET UserProfile/GetImportStepAsync {ParishId, typeId}` with **typeId 3 baptism, 4 eucharist, 5 confirmation, 6 matrimony**.

| Step | Call | Server |
|---|---|---|
| 1 template | `GET {C}/Get{X}TemplateAsync {ParishId}` (blob, saved as "Import Baptism Details.xlsx" etc.) | loads `wwwroot\Attachment\Parish\{Baptism,HolyEucharist,Confirmation,Matrimony}.xlsx` with GemBox; hides column 0 (the Id) when the parish prefix is automatic; eucharist and confirmation also fill member / family sheets from `GetFamilyTemplateAsync` |
| 2 upload | `POST {C}/Import{X}DataAsync?ParishId=` multipart (`BaptismFile`, `EucharistFile`, `ConfirmationFile`, `MatrimonyFile`; `.xlsx` only, checked in the page) | saves the file under `wwwroot\Attachment\Parish\{X}ImportFiles\{ParishId}_{guid}.xlsx`; checks the header row text; `{X}InitializeGenericImport`; reads the sheet with **OLE DB (Microsoft.ACE.OLEDB.12.0)** and `SqlBulkCopy` into `[Parish].[DataImport_{X}]`; `{X}InitialDelete_UnwantedData`; returns `Get{X}ImportedData(ParishId, 1)` |
| 3 validate | `GET {C}/Get{X}ImportedDataAsync {ParishId}` | `[Parish].[DataImport_{X}new_getGenericImportPage]` returns XML: rows with `errorDescription` (HTML, rendered with `dangerouslySetInnerHTML`), `isDataExists`, `hasErrorFreeData` |
| 4 final | `GET {C}/Get{X}FinalDataAsync`, then confirm "Are you sure want to import Baptism data?" -> `POST {C}/{X}FinalConfirmationAsync?ParishId=` | `[Parish].[DataImport_{X}FinalData]`, `[Parish].[DataImport_{X}CompleteGenericImport]` (-> `..FinalDataMigrate`) |

Template columns (header texts checked by the controller, `*` = required):
- Baptism: Baptism Id *, Member Id *, Date of  Baptism *, Baptism Name *, God Father Name *, God Mother Name *, Pastor Name *, Father Name *, Mother Name * (`BaptismController.cs:313-345`; needs more than 2 sheets).
- Eucharist: Eucharist Id *, Member Id *, Date of Eucharist *, Date of Reconciliation, Pastor Name *, Remark.
- Confirmation: Confirmation Id *, Member Id *, Date of Confirmation *, Pastor Name *, Remark (exactly 1 sheet).
- Matrimony: Matrimony Id *, Member Id *, Date of Marriage *, Pastor Name *, Groom Family Name *, Groom First Name *, Groom Middle Name, Groom Last Name *, Groom Date of Birth *, Groom Father Name *, Groom Mother Name *, Bride (same seven), Witness 1 *, Witness 2 *, Remark (exactly 1 sheet).

The member is matched by **Member Id** = `dbo.UserDetails.MemberCardNumber`.

### 9.1 Import procedures (DB), baptism read in full, the other three by their rules

| Procedure (`[Parish].[DataImport_{X}...]`) | What it does |
|---|---|
| `...InitializeGenericImport (@ParishId)` | `DELETE` the parish rows of the staging table |
| `...InitialDelete_UnwantedData (@ParishId)` | despite its name, the **validation**: a chain of `UPDATE` statements that set `HasError = 1` and append HTML text to `ErrorDescription`; also resolves `MemberId`, `MemberName`, `FamilyName` |
| `DataImport_Check{X}ImportData` | 1 when staging rows exist (`isDataExists`) |
| `...new_getGenericImportPage (@ParishId, @Fileupload, @ImportId)` | returns the **error** rows (`HasError = 1`) as XML (`FOR XML PATH`), which the repository deserialises; also moves `dbo.ImportSettings.ImportCurrentStep` for the parish (TypeId 3 / 4 / 5 / 6): 2 when errors exist, 3 when none |
| `...FinalData (@ParishId)` | the error-free rows (`HasError = 0`) as XML |
| `...CompleteGenericImport (@ParishId)` | builds XML from the staging rows, `EXEC ...FinalDataMigrate`, deletes the staging rows, resets the import step to 0 |
| `...FinalDataMigrate (@ParishId, @Xml)` | shreds the XML into `#UserInput` (joined to `UserDetails` on `MemberId`, to the parish, `States_Full`, `Countries`), inserts into the register table in one transaction, then **updates** (never inserts) `MemberSacramentsDetails` |

Validation messages (texts as stored, each followed by `</br>`):
- Baptism: "Date of Baptism is invalid. Please use the format MM/DD/YYYY", "Member Id is Duplicated", "Member Id is Invalid", "Baptism Name is required", "Date of Baptism is required", "Pastor Name is required", "God Father Name is required", "God Mother Name is required", "Father Name is required", "Mother Name is required", "Baptism already exist" (member has a baptism row in the parish), "Baptism Id is Duplicated" (code used by any baptism row).
- Eucharist: "Member Code is Duplicated", "Date of Eucharist is invalid. Please use the format MM/DD/YYYY", "Eucharist Code is required", "Eucharist Code already exists", "Duplicate Eucharist Code found", "Member Code is required", "Member Id is Invalid", "Pastor Name is required", "Eucharist already exist" (the member's `MemberSacramentsDetails.DateofEucharist` is filled). **No "Baptism is required" rule in the eucharist import**, unlike the form.
- Confirmation: "Member Id is Duplicated", "Date of Confirmation is required" (also used for an invalid date), "Family Id is Invalid", "Member Id is Invalid", "Pastor Name is required", "Confirmation Id is required", "Confirmation Id already exist", "Duplicate Confirmation Code found", "Member Id already exist", **"Baptism is required"** (`MemberSacramentsDetails.DateofBaptism`).
- Matrimony: "Matrimony Id is required", "Matrimony Id already exist", "Duplicate Eucharist Code found" (wrong text), "Member Id is Duplicated", "Date of Marriage is Invalid", "Groom / Bride Date of Birth is Invalid", "Member Id is required", "Family Code is Invalid", "Member Id is Invalid", one "... is required" per mandatory column (date of marriage, groom and bride family / first / last name, date of birth, father, mother, witness 1, witness 2, pastor name), "Member Id already exist".

Final insert:
- Baptism: `UserId, FamilyId, FamilyName, BaptismName, DateofBaptism, DateofBirth (= member DOB), GodFatherName, GodMotherName, PastorId, NameofFather, NameofMother, ParishId, InsertedDate, BaptismCode (prefix + count + row number when automatic), ParishName, Placeofbaptism (parish address), PastorName`.
- Eucharist: `UserId, FamilyName, FamilyId, DateofHE, Reconciliationdate, PastorId, ParishId, InsertedDate, EucharistCode, ParishName, PlaceofEucharist, PastorName, Remarks` (`MemberId` and `DioceseId` not set).
- Confirmation: `UserId, FamilyName, ConfirmationName (= baptism name), DateofConfirmation, PastorId, ParishId, CreateDate, ConfirmationCode, ParishName, PlaceofConfirmation, PastorName, Remarks` (**`DioceseId`, `FamilyId`, `SponsorName` not set**).
- Matrimony: all groom / bride / witness columns, `PastorId, ParishId, CreatedDate, RegisterNumber (here the correct MarriageCodeFormat prefix), ParishName, PastorName, DioceseId, Remarks, family names` (`FamilyId`, `ParishAddress`, `MarriageCity` not set).

Defects of the import:
- **The four `CompleteGenericImport` procedures do not filter `HasError`** (checked: none of the four texts contains the word): the final step migrates every staging row of the parish whose member id resolved, **including the rows shown as errors** ("Baptism already exist", duplicate codes, missing fields). The only guard is the page disabling Next when no error-free row exists.
- Member lookup has no parish filter (`UserDetails.MemberCardNumber = MemberCode` across all parishes; baptism), and the "Member Id is Invalid" check compares against `UserDetails.MemberCode`, a different column from the one used to resolve the member; the baptism version has no `WHERE ParishId` on that update, so it rewrites the staging rows of every parish. One hard-coded id: the confirmation "Member Id already exist" check runs `WHERE s.ParishId = 3`.
- "Member Id is Duplicated" marks **all** rows of the parish when any member code repeats; "Baptism already exist" and "Baptism Id is Duplicated" overwrite the earlier messages and count deleted entries.
- Imported rows skip the save rules (one entry per member across parishes, cross-sacrament rules except confirmation) and write `MemberSacramentsDetails` only when the member already has a row there; god-parent names are not copied to it.
- Generated codes use count + row number (same duplicate risk as 1.4).

Defects already seen: the uploaded file extension is taken from the client name and the file stays in `wwwroot` (public folder) and is never deleted; the import needs the ACE OLE DB provider on the server; one staging table per parish with no user or batch id (two users importing for the same parish overwrite each other); `ConfirmationController` and `BaptismController` imports are anonymous.

---

## 10. Certificates (RDLC)

`RDLCReportController` (`[AllowAnonymous]`), five actions with the same body (`RDLCReportController.cs:291-460`):

| Action (GET) | Parameters | Data procedure | RDLC file (`wwwroot\RDLCReports`) |
|---|---|---|---|
| `GetBaptismCertificate` | `BaptismId, ParishId, ShowSignature=false` | `[Parish].[GetBaptismCertificate]` | `BaptismCertificate.rdlc` |
| `GetCommunionCertificate` | `EucharistId, ParishId, ShowSignature` | `[Parish].[GetCommunionCertificate]` | `CommunionCertificate.rdlc` |
| `GetConfirmationCertificate` | `confirmationId, ParishId, ShowSignature` | `[Parish].[GetConfirmationCertificate]` | `ConfirmationCertificate.rdlc` |
| `GetMatrimonyCertificate` | `MatrimonyId, ParishId, ShowSignature` | `[Parish].[GetMatrimonyCertificate]` | `MatrimonyCertificate.rdlc` |
| `GetBereavementAndFuneralCertificate` | `BereavementAndFuneralId, ParishId, ShowSignature` | `[Parish].[GetBereavementAndFuneralCertificate]` | `BereavementAndFuneralCertificate.rdlc` |

- Flow: data table by id (no parish filter in the C#) + header settings from `[dbo].[GetReportCommonDetails]` (`ReportLogo`, `DigitalSign`, `ParishPastorName`, `Disclaimer`); logo bytes from `wwwroot\Attachment\ReportSettingsLogo\{file}` or `wwwroot\Parish\{ParishId}\profile\{file}`, default `Attachment\ReportSettingsLogo\Default\ChurchLogo.png`; **"digital signature" = an image** `Attachment\ReportSettingsLogo\{DigitalSign}` or `Default\DigitalSign.png`, shown when the report parameter `Show` = 1 (`ShowSignature`, sent by the browser). It is a picture of a signature, not a cryptographic signature.
- Rendering: `Microsoft.Reporting.NETCore.LocalReport` -> PDF written to `wwwroot\RDLCReportExportPDF\{ReportName}\{ReportName}_{yyyyMMddHHmmss}.pdf` (`ReportConfig.cs:7-39`); the action returns the relative URL as a JSON string and the page shows it in an iframe.
- **No certificate number, no issue log**: nothing is written to the database when a certificate is produced. `IsReceivedCertificate` exists on baptism and confirmation but no procedure of this area writes or reads it.
- Defects: anonymous; PDFs with personal data accumulate in a public folder under a guessable name (second resolution: two requests in the same second overwrite each other); no check that the record belongs to `ParishId`.
- `[dbo].[GetReportCommonDetails] (@DioceseId, @ParishId)`: `ReportLogo = ParishDetails.UniqueFileName`, **`DigitalSign = ''` always**, `ParishPastorName` = "Last, First" of `ParishDetails.ParishPastorId`, `Disclaimer` = a hard-coded vendor line. Because `DigitalSign` is always empty, the controller always falls back to the one shared file `Attachment\ReportSettingsLogo\Default\DigitalSign.png`: **every parish signs with the same default image**; there is no per-parish or per-pastor signature and no screen to upload one in this area.
- Certificate data procedures (each by id only, non-deleted row, **no parish filter**):

  | Procedure | Columns given to the RDLC | Notes |
  |---|---|---|
  | `[Parish].[GetBaptismCertificate]` | `BaptismId, RegisterNumber (BaptismCode), BaptismName, Name (member first + last), DateofBaptism, Gender (UserDetails.Gender 0 Male / 1 Female / other), Dateofbirth (UserDetails.DOB), PlaceofBaptism, PastorName, ParishName, PastorRole ('Pastor' constant), FatherName, MotherName, GodFatherName, GodMotherName` | date and place of birth come from the member, not from the register row |
  | `[Parish].[GetCommunionCertificate]` | `EucharistId, RegisterNumber, FamilyName, ParishName, PastorName, PastorRole, PlaceofEucharist, DateReceived, Remarks, Date (today), FatherName / MotherName (from the member's `dbo.BaptismDetails` row), Name ("Last, First"), Age (today), ParishAddress` | joins `BaptismDetails` on `UserId` without `Isdeleted`: a member with a deleted and a live baptism row yields 2 rows (2 pages); father and mother are blank when the member has no baptism entry (baptised elsewhere) |
  | `[Parish].[GetConfirmationCertificate]` | `ConfirmationId, RegisterNumber, Name (= baptism name), DateofConfirmation, Gender, Dateofbirth, PlaceofConfirmation, PastorName, ParishName, ChurchofConfirmation, MinsterofConfirmation, PastorRole, FatherName, MotherName (from baptism), SponsorName, Remarks, BaptismName, DateofBaptism, PlaceofBaptism, ChurchOfBaptism, FamilyName, ParishAddress` | **the confirmation certificate prints the baptism data** of the member's `dbo.BaptismDetails` row: this is the real cross-register dependency (a member confirmed on the strength of a profile baptism date has an empty name on the certificate) |
  | `[Parish].[GetMatrimonyCertificate]` | all row columns, `Bridegroomsname`, `Bridesname`, `ParishName`, `PastorRole`, `PastorName`, family names, `ParishAddress` | |
  | `[Parish].[GetBereavementAndFuneralCertificate]` | `BaptismalName, PlaceofBurial (= PlaceofFuneral), PlaceofDeath, DateofDeath, DateofBirth, Gender, Nationality, age at death, Date (today), SpouseName, CauseofDeath, Remarks, DateofBurial, ParishName, RegisterNumber, NameasperPassport '', FatherName '', MotherName '', ParishAddress` | the age expression has no `END` / alias in the text read (the stripped listing shows `CASE ... ELSE DATEDIFF(...)` followed directly by the next column; the alias line may have been a comment-prefixed line removed by the read helper: exact alias not determined) |

  Soft-delete flags: `Isdeleted` has a default of 0 on the eucharist, confirmation, matrimony, anointing and funeral tables (0 NULL values found); `dbo.BaptismDetails.Isdeleted` has **no default and is NULL in all 48 rows**, which is why every baptism query needs `ISNULL(Isdeleted, 0)`.

---

## 11. Sacramental reports

| Route | Page | Call | Procedure |
|---|---|---|---|
| `baptism-report` | `Report/Baptism.jsx` | `POST /Report/GetBaptismReport {ParishId (-1 default, select of parishes), FromDate, ToDate}`; `GET /Report/GetSupportData {DioceseId}` | `[Diocese].[FetchBaptismDetails]` (**the Diocese report controller and procedure**) |
| `eucharist-report` | `Report/Eucharist.jsx` | `/GeneralReport/EucharistReport` | `[Parish].[GetEucharistDetailsReport]` |
| `confirmation-report` | `Report/Confirmation.jsx` | `/GeneralReport/ConfirmationReport` | `[Parish].[GetConfirmationDetailsReport]` |
| `marriage-report` | `Report/Marriage.jsx` | `POST Matrimony/GetMatrimonyDetailsAsync` (the register list call) | `[Parish].[GetMatrimonyDetails]` |
| `burial-report` | `Report/Burial.jsx` | `POST AnointingoftheSick/GetBereavementAndFuneralAsync` (the register list call) | `[Parish].[GetBereavementAndFuneralDetails]` |

All five: date range (default last 6 months) + Filter, client-side grid with Excel / PDF / print export; no RDLC.

Columns: Baptism Report (Family Name, Member, Baptism Name, Father Name, Mother Name, God Father Name, God Mother Name, Date of Birth, Baptism Date, Place of Baptism, Pastor Name); Holy Eucharist Report (Eucharist Id, Family, Member Name, Date Of Holy Eucharist, Parish Name, Pastor Name, Place Of Holy Eucharist); Confirmation Report (Confirmation Id, Member, Sponsor Name, Date of Confirmation, Place of Confirmation, Parish Name, Pastor Name); Matrimony Report (Matrimony Id, Bridegroom, Bride, Date of Marriage, Parish Name, Pastor, Groom Father / Mother Name, Bride Father / Mother Name, Witness1, Witness2, City); Bereavement and Funerals Report (Family Name, Member, Date of Death, Parish Name, Pastor Name, Spouse Name, Place of Funeral, Cause of Death).

Diocese-portal procedures that read the same tables (named in `StroredProc.cs:176-196, 338-340`): `[Diocese].[FetchBaptismDetails]`, `[Diocese].[FetchHolyCommunionDetails]`, `[Diocese].[GetConfirmationReportDetails]`, `[Diocese].[GetMarriageReportDetails]`, `[Diocese].[Report_GetAnointingoftheSickDetails]`, `[Diocese].[Report_GetBereavementAndFuneralDetails]`.

Parish report procedures:
- `[Parish].[GetEucharistDetailsReport] (@ParishId, @FromDate, @ToDate)`: as the register list, plus `PlaceofEucharist = ParishDetails.RACity`; filters on the **member's** parish (`UD.ParishId`).
- `[Parish].[GetConfirmationDetailsReport] (@DioceseId, @ParishId, @FromDate, @ToDate, @RoleId)`: `ConfirmationCode, confirmationName, DateofConfirmation, ParishName, PastorName, Remarks, SponsorName, PlaceofConfirmation = RACity`; filters on the member's parish; `LEFT JOIN BaptismDetails` can duplicate rows; `@DioceseId` and `@RoleId` unused.
- The Baptism report page shows every parish of the diocese to a parish user (parish select, default -1 = all): it is the diocese report reused, with `DioceseId` from the browser.

### 11.1 What the Diocese-portal reports read from these tables (the design contract for the new tables)

| Diocese procedure | Register table and columns read | Joined | Filters |
|---|---|---|---|
| `[Diocese].[FetchBaptismDetails] (@DioceseId, @ParishId, @FromDate, @ToDate, @RoleId)` | `dbo.BaptismDetails`: `BaptismId, BaptismName, Role, DateofBaptism, NameofFather, NameofMother, PastorName, GodFatherName, GodMotherName, UserId, ParishId, Isdeleted` | `ParishDetails` (Name, RACity as place, DioceseId), `UserDetails` (name, DOB, CHMSRoleID, CreatedDate), `Parish.FamilyUsers` + `Parish.Families` (inner joins: **a member without a family is dropped; a member in two families is doubled**), `dbo.Roles` | diocese through the parish, parish (-1 all), member role (-1 all), baptism date range; + 2 lookup sets (parishes, roles of the diocese) |
| `[Diocese].[FetchHolyCommunionDetails]` (same parameters) | `Parish.HolyEucharistDetails`: `EucharistId, DateofHE, Reconciliationdate, ParishName, PastorName, UserId, ParishId` | `ParishDetails` (RACity, DioceseId), `UserDetails` (name shown as "BaptismName", DOB) | as above; **no `Isdeleted` filter: deleted entries are reported** |
| `[Diocese].[GetConfirmationReportDetails]` | `Parish.ConfirmationDetails`: `ConfirmationId, DateofConfirmation, PlaceofConfirmation, ParishName, PastorName, UserId, ParishId, DioceseId, Isdeleted, CreateDate` + `dbo.BaptismDetails` (`NameofFather`, `NameofMother`) | `UserDetails`, `ParishDetails` | **`CD.DioceseId = @DioceseId`**: entries created by the Excel import have no `DioceseId` (9.1) and never appear |
| `[Diocese].[GetMarriageReportDetails]` | `Parish.MatrimonyDetails`: `MatrimonyId`, groom / bride first and last names, `DateofMarriage`, the four parent names, `Witness1`, `Witness2`, `ParishName` (as place), `MarriageCity`, `DioceseId`, `ParishId`, `UserId`, `IsDeleted`, `CreatedDate` | `UserDetails` (inner join: the linked member must exist and not be deleted) | `MD.DioceseId` (set from the browser on the form, from the parish on import) |
| `[Diocese].[Report_GetAnointingoftheSickDetails] (@DioceseId, @RoleId, @ParishId, @DateFrom, @DateTo)` | `Parish.AnointingoftheSick`: `AnointingoftheSickId, UserId, DateofAnointingoftheSick, ParishId, PastorId, PlaceofAnointingoftheSick, City, PastorName, DioceseID, Isdeleted` | `ParishDetails`, `UserDetails` on **`PastorId`** (role filter is on the pastor, who is never set: any role other than -1 returns nothing), `Roles`, `FamilyUsers`, `Families` | diocese column of the row |
| `[Diocese].[Report_GetBereavementAndFuneralDetails]` (same) | `Parish.BereavementAndFuneralDetails`: `BereavementAndFuneralId, UserId, DateofDeath, ParishId, PastorId, PlaceofFuneral, PlaceofDeath, SpouseName, CauseofDeath, DioceseID, Isdeleted` | `ParishDetails`, `UserDetails` on `PastorId` (pastor name always blank), `Roles` | diocese column of the row |

Other readers of the register tables outside this area (from `sys.sql_expression_dependencies`): `Parish.GetDashboardDetails`, `Parish.GetParishDashboardDetails` (counts), `Parish.GetParishAuditRepotYearly`, `dbo.GetparishCountDirectories`, `Parish.GetMemberDetails`, `Parish.GetUserProfileDetails`, `Parish.GetParishFamilyDetailsbyId`, `Parish.GetMemberSacramentsDetails`, `Parish.SaveParishMemberDetails` (eucharist). `dbo.MemberSacramentsDetails` is also read or written by `Parish.SaveParishMemberDetails`, `Parish.SaveFamilyandMemberDetails`, `Parish.SaveFamilyDetails`, `Parish.GetMemberDetailsbyId`, `Parish.DeleteParishDetails`, `Diocese.GetPriestProfile`, `Diocese.SavePriestDetails`, `Diocese.GetParishDetails`, `dbo.GetAuditReportDetails`, `acutis.GetAllParishDetails`.

So the new design must give the diocese reports, per entry: the parish (and through it the diocese: do not store a `DioceseId` copy), the member (name, date of birth, role), the family, the sacrament date, the place, the minister name, parents, god-parents / sponsor / witnesses, and a soft-delete flag.

---

## 12. Endpoint index

Every action of the six sacrament controllers and the five certificate actions (68), then the API literals of other controllers used by the pages of this area. "Auth": A = anonymous, T = token. Literals were extracted from `redux/sacraments/action/*.js`, `redux/RDLC/action/ReportAction.js` and `redux/reports/generalReports/action/ConfirmationReportAction.js` by search.

| Controller/Action | Verb | Auth | Called from (FE) | Procedure(s) |
|---|---|---|---|---|
| `Baptism/GetBaptismDetails` | POST | A | `ViewBaptism`, `BaptismRequestView` | `Parish.FetchBaptismDetails` |
| `Baptism/GetBaptismDetailsByID` | GET | A | `AddBaptism` | `Parish.FetchBaptismDetails` |
| `Baptism/GetBaptismSupportData` | GET | A | `AddBaptism` (result unused) | `Parish.SaveBaptismDetails` (5) |
| `Baptism/GetMemberByFamilyId` | GET | A | thunk `GetMemberSupportData`, effect that can never fire (1.2): **not called** | `Parish.SaveBaptismDetails` (4) |
| `Baptism/SaveBaptismDetails` | POST | A | `AddBaptism` | `Parish.SaveBaptismDetails` (1) |
| `Baptism/CheckBaptismMemberExist` | GET | A | `AddBaptism` | `Parish.SaveBaptismDetails` (6) |
| `Baptism/SaveRequestDetails` | POST | A | `BaptismRequestView` only (dead route) | `Parish.SaveBaptismDetails` (3) |
| `Baptism/DeleteBaptismDetails` | DELETE | A | `ViewBaptism` | `Parish.SaveBaptismDetails` (2) |
| `Baptism/GetBaptismTemplateAsync` | GET | A | `ImportBaptism` | `Parish.GetParishPrefixSetting` |
| `Baptism/ImportBaptismDataAsync` | POST multipart | A | `ImportBaptism` | `DataImport_BaptismInitializeGenericImport`, bulk copy, `..InitialDelete_UnwantedData`, `..new_getGenericImportPage`, `DataImport_CheckBaptismImportData` |
| `Baptism/GetBaptismImportedDataAsync` | GET | A | `ImportBaptism` | `DataImport_Baptismnew_getGenericImportPage`, `DataImport_CheckBaptismImportData` |
| `Baptism/GetBaptismFinalDataAsync` | GET | A | `ImportBaptism` | `DataImport_BaptismFinalData` |
| `Baptism/BaptismFinalConfirmationAsync` | POST | A | `ImportBaptism` | `DataImport_BaptismCompleteGenericImport` -> `..FinalDataMigrate` |
| `Eucharist/GetEucharistDetailsAsync` | POST | T | `ViewEucharist`, `AddEucharist`, `EucharistRequestView` | `Parish.GetEucharistDetails` (1) |
| `Eucharist/GetEucharistSupportdataAsync` | GET | T | `AddEucharist` | `Parish.GetEucharistDetails` (2) |
| `Eucharist/SaveEucharistDetailsAsync` | POST | T | `AddEucharist` | `Parish.SaveEucharistDetails` (1) |
| `Eucharist/DeleteEucharistDetailsAsync` | DELETE | T | `ViewEucharist` | `Parish.SaveEucharistDetails` (3) |
| `Eucharist/SaveEucharistRequestDetailsAsync` | POST | T | `EucharistRequestView` only (dead route) | `Parish.SaveEucharistDetails` (2) |
| `Eucharist/CheckEucharistMemberExist` | GET | T | `AddEucharist` | `Parish.SaveEucharistDetails` (4) |
| `Eucharist/GetEucharistTemplateAsync`, `ImportEucharistDataAsync`, `GetEucharistImportedDataAsync`, `GetEucharistFinalDataAsync`, `EucharistFinalConfirmationAsync` | GET, POST, GET, GET, POST | T | `ImportEucharist` | `Parish.DataImport_Eucharist*` (7 procedures), `GetParishPrefixSetting`, family template procedure of the parishioner area |
| `Confirmation/GetConfirmationDetailsAsync` | POST | A | `ViewConfirmationDetails`, `ConfirmationRequestView` | `Parish.GetConfirmationDetails` (1) |
| `Confirmation/GetConfirmationDataByID` | POST | A | `AddConfirmationDetails` | `Parish.GetEditConfirmationData` |
| `Confirmation/GetConfirmationSupportdataAsync` | GET | A | all six add pages | `Parish.GetConfirmationDetails` (2) |
| `Confirmation/FilterMemberDetailsAsync` | POST | A | all six add pages | `Parish.GetConfirmationDetails` (3) |
| `Confirmation/SaveConfirmationDetailsAsync` | POST | A | `AddConfirmationDetails` | `Parish.SaveConfirmationDetails` (1) |
| `Confirmation/CheckConfirmationMemberExist` | GET | A | `AddConfirmationDetails` | `Parish.SaveConfirmationDetails` (4) |
| `Confirmation/DeleteConfirmationDetailsAsync` | DELETE | A | `ViewConfirmationDetails` | `Parish.SaveConfirmationDetails` (3) |
| `Confirmation/SaveConfirmationRequestDetailsAsync` | POST | A | `ConfirmationRequestView` only (dead route) | `Parish.SaveConfirmationDetails` (2) |
| `Confirmation/GetConfirmationTemplateAsync`, `ImportConfirmationDataAsync`, `GetConfirmationImportedDataAsync`, `GetConfirmationFinalDataAsync`, `ConfirmationFinalConfirmationAsync` | GET, POST, GET, GET, POST | A | `ImportConfirmation` | `Parish.DataImport_Confirmation*` (7) |
| `Matrimony/GetMatrimonyDetailsAsync` | POST | T | `ViewMatrimonyDetails`, `AddMatrimonyDetails`, `Report/Marriage`, `MatrimonyRequestView` | `Parish.GetMatrimonyDetails` |
| `Matrimony/DeleteMatrimonyDetailAsync` | DELETE | T | `ViewMatrimonyDetails` | `Parish.DeleteMatrimonyDetails` |
| `Matrimony/SaveMatrimonyDetailAsync` | POST | T | `AddMatrimonyDetails` | `Parish.SaveMatrimonyDetails` |
| `Matrimony/GetMatrimonySupportData` | GET | T | `AddMatrimonyDetails` | `Parish.GetMatrimonySupportData` (1) |
| `Matrimony/GetMemberByFamilyId` | GET | T | **not called** (thunk exported, no page dispatches it) | `Parish.GetMatrimonySupportData` (2) |
| `Matrimony/GetMemberDetailsByMemberId` | GET | T | `AddMatrimonyDetails` | `Parish.GetMatrimonyMemberDetailsById` |
| `Matrimony/SaveMatrimonyRequest` | POST | T | `MatrimonyRequestView` only (dead route) | `Parish.SaveMatrimonyRequest` |
| `Matrimony/CheckMatrimonyMemberExist` | GET | T | `AddMatrimonyDetails` | `Parish.GetMatrimonyMemberExist` |
| `Matrimony/GetMatrimonyTemplateAsync`, `ImportMatrimonyDataAsync`, `GetMatrimonyImportedDataAsync`, `GetMatrimonyFinalDataAsync`, `MatrimonyFinalConfirmationAsync` | GET, POST, GET, GET, POST | T | `ImportMatrimonyDetails` | `Parish.DataImport_Matrimony*` (7), `GetParishPrefixSetting` |
| `AnointingoftheSick/GetAnointingoftheSickAsync` | POST | A | `AnnointingSick` | `Parish.GetAnointingoftheSickDetails` (1) |
| `AnointingoftheSick/GetAnointingoftheSickByIdAsync` | GET | A | `AddAnnointingSick` | `Parish.GetAnointingoftheSickDetails` (3) |
| `AnointingoftheSick/DeleteAnointingoftheSickAsync` | DELETE | A | `AnnointingSick` | `Parish.GetAnointingoftheSickDetails` (2) |
| `AnointingoftheSick/SaveAnointingoftheSickAsync` | POST | A | `AddAnnointingSick` | `Parish.SaveAnointingoftheSickDetails` (1) |
| `AnointingoftheSick/CheckAnointingoftheSickMemberExist` | POST | A | **not called**: the thunk is imported by `AddAnnointingSick.jsx:29` but never dispatched | `Parish.SaveAnointingoftheSickDetails` (2) |
| `AnointingoftheSick/GetBereavementAndFuneralAsync` | POST | A | `Funerals`, `Report/Burial`, `FuneralsRequestView` | `Parish.GetBereavementAndFuneralDetails` (1) |
| `AnointingoftheSick/GetBereavementAndFuneralByIdAsync` | GET | A | `AddFunerals` | `Parish.GetBereavementAndFuneralDetails` (3) |
| `AnointingoftheSick/DeleteBereavementAndFuneralAsync` | DELETE | A | `Funerals` | `Parish.GetBereavementAndFuneralDetails` (2) |
| `AnointingoftheSick/SaveBereavementAndFuneralAsync` | POST | A | `AddFunerals` | `Parish.SaveBereavementAndFuneralDetails` (1) |
| `AnointingoftheSick/CheckBereavementAndFuneralMemberExist` | POST | A | `AddFunerals` | `Parish.SaveBereavementAndFuneralDetails` (3) |
| `AnointingoftheSick/SaveBereavementRequestDetails` | POST | A | `FuneralsRequestView` only (dead route) | `Parish.SaveBereavementAndFuneralDetails` (2) |
| `SacramentRequest/GetSacramentalRequestsAsync` | GET | T | `newRegisteration/partials/SacramentRequest` | `Parish.GetSacramentRequests` |
| `SacramentRequest/SaveSacrementRequestAsync` | POST | T | `RequestForm`, `SacramentRequest` | `Parish.UpdateSacramentRequestStatus` -> `Parish.SaveSacramentHistory` |
| `RDLCReport/GetBaptismCertificate` | GET | A | `ViewBaptism`, `BaptismRequestView` | `Parish.GetBaptismCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetCommunionCertificate` | GET | A | `ViewEucharist`, `EucharistRequestView` | `Parish.GetCommunionCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetConfirmationCertificate` | GET | A | `ViewConfirmationDetails`, `ConfirmationRequestView` | `Parish.GetConfirmationCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetMatrimonyCertificate` | GET | A | `ViewMatrimonyDetails`, `MatrimonyRequestView` | `Parish.GetMatrimonyCertificate`, `dbo.GetReportCommonDetails` |
| `RDLCReport/GetBereavementAndFuneralCertificate` | GET | A | `Funerals`, `FuneralsRequestView` | `Parish.GetBereavementAndFuneralCertificate`, `dbo.GetReportCommonDetails` |
| *Other controllers used by this area* | | | | |
| `Report/GetBaptismReport` | POST | not read (general reports agent) | `Report/Baptism` | `Diocese.FetchBaptismDetails` |
| `Report/GetSupportData` | GET | not read | `Report/Baptism` | not read |
| `GeneralReport/EucharistReport` | verb not read | not read | `Report/Eucharist` | `Parish.GetEucharistDetailsReport` |
| `GeneralReport/ConfirmationReport` | verb not read | not read | `Report/Confirmation` | `Parish.GetConfirmationDetailsReport` |
| `UserProfile/GetImportStepAsync` | GET | not read | the four import pages | `dbo.ImportSettings` (procedure not read) |
| parish settings (`GetParishSettingsbyIdAsync` thunk, URL not read) | - | - | the six add pages | not read (administration area) |
| `RDLCReport/RDLCReport` | GET | - | thunk `getReportUrl`; **no such action exists** in `RDLCReportController` | - |

Actions that no reachable page calls (8): `Baptism/GetMemberByFamilyId`, `Matrimony/GetMemberByFamilyId`, `AnointingoftheSick/CheckAnointingoftheSickMemberExist`, and the five old request actions `Baptism/SaveRequestDetails`, `Eucharist/SaveEucharistRequestDetailsAsync`, `Confirmation/SaveConfirmationRequestDetailsAsync`, `Matrimony/SaveMatrimonyRequest`, `AnointingoftheSick/SaveBereavementRequestDetails` (called only from the unlinked `*-request-view` routes). `RDLCReportController` also has `GetDirectoryReport`, `GetInstituteReport` and `GetReportCommonDetails` (other areas).

---

## 13. Database object index

Nothing of this area exists in the new database `optionccom_parish` (it holds only `dbo.Country, Diocese, Parish, ParishClergy, Role, State, UserDetails, UserRole, Vicariate`, the password objects and the `Diocese.*` / `ParishAcutis.*` objects): no object is "Reuse" except the shared `dbo` master tables named below.

| Object | Type | Used for | Rows | Keys / indexes / FKs | Classification |
|---|---|---|---|---|---|
| `dbo.BaptismDetails` | table | baptism register | 48 | identity PK only; no FK, no index on UserId / ParishId; `Isdeleted` NULL in all rows | **Replace**: *`Parish.Baptism`* with real keys, FK to parish and member, unused columns dropped, request columns removed |
| `Parish.HolyEucharistDetails` | table | eucharist register | 28 | PK only; dates as varchar(max) | **Replace**: *`Parish.Eucharist`* with typed dates |
| `Parish.ConfirmationDetails` | table | confirmation register | 9 | heap, no PK | **Replace**: *`Parish.Confirmation`* |
| `Parish.MatrimonyDetails` | table | matrimony register | 11 | heap, no PK | **Replace**: *`Parish.Matrimony`* |
| `Parish.AnointingoftheSick` | table | anointing register | 9 | PK only | **Replace**: *`Parish.AnointingOfTheSick`* |
| `Parish.BereavementAndFuneralDetails` | table | funeral register | 5 | PK only | **Replace**: *`Parish.Funeral`* |
| `Parish.SacramentRequestHistory` | table | certificate / correction requests | 6 | PK only; five nullable id columns instead of one typed reference | **Optimize**: *`Parish.SacramentRequest`* (type + entry id, status, requested by, decided by, decided at) |
| `dbo.MemberSacramentsDetails` | table | member sacrament summary, also the source of the cross-sacrament rules | 603 | PK only, no unique key on UserId | **Merge** decision with the parishioner area (risk Q2): owned there |
| `Parish.DataImport_Baptism`, `_Eucharist`, `_Confirmation`, `_Matrimony` | tables | Excel staging | 3 / 1 / 0 / 0 | PK only | **Replace**: validate in the service or with a table-valued parameter; no permanent staging table per parish |
| `dbo.AnointingoftheSickORLastRitesDetails` | table | unused | 0 | PK | **Not Required** |
| `dbo.ImportSettings` | table | import wizard step per parish and type (3-6 here) | not counted | not read | **Not Required** for this area if the wizard is stateless (owned by the import settings area) |
| `Parish.Notifications` | table | notification to the parish pastor on a request | not counted | not read | other area (dashboard / communication): keep an interface point |
| `Parish.SaveBaptismDetails`, `Parish.FetchBaptismDetails` | procedures | baptism CRUD, support, old request | - | - | **Merge** into *`Parish.usp_Baptism_Manage`* |
| `Parish.SaveEucharistDetails`, `Parish.GetEucharistDetails` | procedures | eucharist | - | - | **Merge** into *`Parish.usp_Eucharist_Manage`* |
| `Parish.SaveConfirmationDetails`, `Parish.GetConfirmationDetails` (1), `Parish.GetEditConfirmationData` | procedures | confirmation | - | - | **Merge** into *`Parish.usp_Confirmation_Manage`* |
| `Parish.GetConfirmationDetails` (2, 3) | procedure actions | support data, member picker | - | - | **Replace**: *`Parish.usp_Sacrament_MemberLookup`* (paged, correct family join) |
| `Parish.SaveMatrimonyDetails`, `GetMatrimonyDetails`, `DeleteMatrimonyDetails`, `GetMatrimonyMemberExist`, `GetMatrimonyMemberDetailsById` | procedures | matrimony | - | - | **Merge** into *`Parish.usp_Matrimony_Manage`* |
| `Parish.GetMatrimonySupportData` | procedure | families, pastors, adult members | - | - | **Remove** (unused results; the age rule moves to the save if the owner wants it, Q4) |
| `Parish.SaveAnointingoftheSickDetails`, `Parish.GetAnointingoftheSickDetails` | procedures | anointing | - | - | **Merge** into *`Parish.usp_AnointingOfTheSick_Manage`* |
| `Parish.SaveBereavementAndFuneralDetails`, `Parish.GetBereavementAndFuneralDetails` | procedures | funerals | - | - | **Merge** into *`Parish.usp_Funeral_Manage`* |
| `Parish.GetSacramentRequests`, `Parish.UpdateSacramentRequestStatus`, `Parish.SaveSacramentHistory` | procedures | request workflow | - | - | **Merge** into *`Parish.usp_SacramentRequest_Manage`* |
| `Parish.SaveMatrimonyRequest` and the request actions of the four save procedures | procedure / actions | old request flow | - | - | **Remove** (dead) |
| `Parish.GetBaptismCertificate`, `GetCommunionCertificate`, `GetConfirmationCertificate`, `GetMatrimonyCertificate`, `GetBereavementAndFuneralCertificate` | procedures | certificate data | - | - | **Migrate** as a "certificate" ActionId of each `_Manage` procedure, with the parish filter |
| `dbo.GetReportCommonDetails` | procedure | logo, pastor name, disclaimer | - | - | **Replace** (shared report header; signature source to be decided, Q5) |
| `Parish.GetParishPrefixSetting` | procedure | automatic-code flag | - | - | **Replace** by the parish setting read of the administration area and a code counter (the new database already has `Diocese.CodeCounter` as a pattern) |
| `Parish.GetEucharistDetailsReport`, `Parish.GetConfirmationDetailsReport` | procedures | parish sacramental reports | - | - | **Merge** into the list ActionId of the register procedures (the report is the list with more columns) |
| `Diocese.FetchBaptismDetails`, `FetchHolyCommunionDetails`, `GetConfirmationReportDetails`, `GetMarriageReportDetails`, `Report_GetAnointingoftheSickDetails`, `Report_GetBereavementAndFuneralDetails` | procedures | Diocese-portal sacramental reports (blocked there) | - | - | **Replace** in the Diocese service on top of the new `Parish.*` register tables (11.1) |
| `Parish.DataImport_{Baptism,Eucharist,Confirmation,Matrimony}*` (28) and `Parish.GetBaptismSupportData` (constant exists, not executed by a reachable path) | procedures | Excel import | - | - | **Replace**: one *`Parish.usp_{Register}_Import`* per register taking a table-valued parameter, validation set-based, only error-free rows inserted |
| `dbo.GetFamilyRelationByID` | scalar function | father / mother name for the matrimony prefill | - | - | **Replace** by a join in the member lookup |
| `dbo.UserDetails` (member, `MemberCardNumber`, `Gender`, `DOB`, `IsActive`), `Parish.Families`, `Parish.FamilyUsers`, `dbo.ParishDetails` (name, address, pastor, code formats, `IsManual`, logo), `dbo.Roles`, `dbo.States_Full`, `dbo.Countries` | tables of other areas | read (and `UserDetails.IsActive` written by the funeral save) | - | - | `dbo.UserDetails`, `dbo.Parish`, `dbo.Role`, `dbo.State`, `dbo.Country` exist in the new database: **Reuse**; families: parishioner area |

No view, trigger or function belongs to this area. Every procedure uses `READ UNCOMMITTED`; none pages, all sort on formatted strings; multi-table writes have no transaction except the import migrate procedures.

---

## 14. Shared dependencies

- **Members and families** (parishioner area): `dbo.UserDetails`, `Parish.Families`, `Parish.FamilyUsers`, `dbo.MemberSacramentsDetails`. The registers both read and write the member sacrament summary, and the funeral save deactivates the member (which fires the `dbo.UserDetails` SSO / EDV triggers documented in the Diocese inventory B, 0.2).
- **Parish profile and settings** (church profile / administration area): `dbo.ParishDetails` (name, address used as the place of every sacrament, `ParishPastorId`, `UniqueFileName` logo, the six `*CodeFormat` prefixes, `IsManual`), parish settings endpoint, `dbo.ImportSettings` and `UserProfile/GetImportStepAsync`.
- **Rights**: `Parish.ModuleFeatures` / `Parish.ModuleRights` through `useMenuDetails`; roles `dbo.Roles` (1, 6, 7, 10, 11, 12 are hard-coded in the pages).
- **Notifications** (`Parish.Notifications`) for requests; the "New Registrations" page (`registers`) hosts the request tab next to the mass-request and facility-request tabs.
- **Reports**: `Report/GetBaptismReport`, `Report/GetSupportData` (Diocese report controller), `GeneralReport/*` (general reports agent).
- **Files**: Excel templates in `wwwroot\Attachment\Parish\`, uploads in `wwwroot\Attachment\Parish\*ImportFiles`, RDLC files in `wwwroot\RDLCReports`, generated PDFs in `wwwroot\RDLCReportExportPDF`, logos and the signature image in `wwwroot\Attachment\ReportSettingsLogo` and `wwwroot\Parish\{id}\profile`.
- **Libraries**: GemBox.Spreadsheet (licence key in `GemBoxSettings`, value not reproduced), Microsoft ACE OLE DB provider, `Microsoft.Reporting.NETCore` (RDLC). The new stack uses BSoft.XlsxForge for Excel (project decision); a PDF / certificate engine is not yet chosen (Q5).
- **Diocese portal**: its six sacramental reports read these tables (11.1).
- No mail, no SMS, no external HTTP call, no EDV / SSO call made directly by this area.

---

## 15. Proposed mapping rows

| # | Old page (route) | Old API | Old DB | New page (route) | New API | New DB | Permission | Functional | Build | Test | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| x.n | Baptism list `baptism` | `Baptism/GetBaptismDetails`, `DeleteBaptismDetails` | `Parish.FetchBaptismDetails`, `SaveBaptismDetails` (2) | *Baptism `/sacraments/baptism`* | *`Baptism/GetList`*, *`Baptism/Delete`* | *`Parish.usp_Baptism_Manage`*, *`Parish.Baptism`* | 9 Baptism | Analyzed | - | - | Server paging; parishioner sees own rows from the token; delete blocked when later sacraments exist (Q3) |
| x.n | Add / edit baptism `add-baptism[/:baptismId]` | `Baptism/SaveBaptismDetails`, `GetBaptismDetailsByID`, `CheckBaptismMemberExist`, `GetBaptismSupportData`, `GetMemberByFamilyId` | `Parish.SaveBaptismDetails` (1, 4, 5, 6) | *`/sacraments/baptism/add`, `/edit`* | *`Baptism/Save`*, *`Baptism/GetById`* | *`Parish.usp_Baptism_Manage`* | 9 | Analyzed | - | - | One baptism per member; code unique per parish; summary update; unused support calls dropped |
| x.n | Import baptism `import-baptism` | `Baptism/GetBaptismTemplateAsync`, `ImportBaptismDataAsync`, `GetBaptismImportedDataAsync`, `GetBaptismFinalDataAsync`, `BaptismFinalConfirmationAsync` | `Parish.DataImport_Baptism*`, `Parish.DataImport_Baptism` | *`/sacraments/baptism/import`* | *`Baptism/GetTemplate`*, *`Baptism/Import`* | *`Parish.usp_Baptism_Import`* | 9 | Analyzed | - | - | XlsxForge; only valid rows saved (legacy imports error rows) |
| x.n | Eucharist list `eucharist` | `Eucharist/GetEucharistDetailsAsync`, `DeleteEucharistDetailsAsync` | `Parish.GetEucharistDetails`, `SaveEucharistDetails` (3) | *Holy Eucharist `/sacraments/eucharist`* | *`Eucharist/GetList`*, *`Eucharist/Delete`* | *`Parish.usp_Eucharist_Manage`*, *`Parish.Eucharist`* | 10 Holy Eucharist | Analyzed | - | - | Fix the deleted / other-parish leak of the parishioner filter |
| x.n | Add / edit eucharist `add-eucharist`, `edit-eucharist/:eucharistId` | `Eucharist/SaveEucharistDetailsAsync`, `GetEucharistSupportdataAsync`, `CheckEucharistMemberExist` | `Parish.SaveEucharistDetails` (1, 4), `GetEucharistDetails` (2) | *`/sacraments/eucharist/add`, `/edit`* | *`Eucharist/Save`*, *`Eucharist/GetById`* | *`Parish.usp_Eucharist_Manage`* | 10 | Analyzed | - | - | Rule: baptism required (source of truth Q2); parish-7 flag and NULL parish name fixed |
| x.n | Import eucharist `import-eucharist` | `Eucharist/*Template*`, `*Import*`, `*FinalConfirmation*` | `Parish.DataImport_Eucharist*` | *`/sacraments/eucharist/import`* | *`Eucharist/GetTemplate`*, *`Eucharist/Import`* | *`Parish.usp_Eucharist_Import`* | 10 | Analyzed | - | - | Add the baptism rule the legacy import lacks |
| x.n | Confirmation list `confirmation` | `Confirmation/GetConfirmationDetailsAsync`, `DeleteConfirmationDetailsAsync` | `Parish.GetConfirmationDetails` (1), `SaveConfirmationDetails` (3) | *Confirmation `/sacraments/confirmation`* | *`Confirmation/GetList`*, *`Confirmation/Delete`* | *`Parish.usp_Confirmation_Manage`*, *`Parish.Confirmation`* | 11 Confirmation | Analyzed | - | - | Legacy controller anonymous: authorize |
| x.n | Add / edit confirmation `add-confirmation-details`, `edit-confirmation-details/:confirmationId` | `Confirmation/SaveConfirmationDetailsAsync`, `GetConfirmationDataByID`, `CheckConfirmationMemberExist` | `Parish.SaveConfirmationDetails` (1, 4), `GetEditConfirmationData` | *`/sacraments/confirmation/add`, `/edit`* | *`Confirmation/Save`*, *`Confirmation/GetById`* | *`Parish.usp_Confirmation_Manage`* | 11 | Analyzed | - | - | Rules: baptism (save) and eucharist (picker only in legacy): decide where they live (Q4) |
| x.n | Import confirmation `import-confirmation` | `Confirmation/*Template*`, `*Import*`, `*FinalConfirmation*` | `Parish.DataImport_Confirmation*` | *`/sacraments/confirmation/import`* | *`Confirmation/GetTemplate`*, *`Confirmation/Import`* | *`Parish.usp_Confirmation_Import`* | 11 | Analyzed | - | - | Hard-coded parish 3 check removed |
| x.n | Member picker of the register forms | `Confirmation/GetConfirmationSupportdataAsync`, `FilterMemberDetailsAsync` | `Parish.GetConfirmationDetails` (2, 3) | *shared member lookup control* | *`Sacrament/GetMemberLookup`* | *`Parish.usp_Sacrament_MemberLookup`* | 9-15 | Analyzed | - | - | Family filter fixed; server search, paged |
| x.n | Matrimony list `matrimony` | `Matrimony/GetMatrimonyDetailsAsync`, `DeleteMatrimonyDetailAsync` | `Parish.GetMatrimonyDetails`, `DeleteMatrimonyDetails` | *Matrimony `/sacraments/matrimony`* | *`Matrimony/GetList`*, *`Matrimony/Delete`* | *`Parish.usp_Matrimony_Manage`*, *`Parish.Matrimony`* | 12 Matrimony | Analyzed | - | - | |
| x.n | Add / edit matrimony `add-matrimony[/:matrimonyid]` | `Matrimony/SaveMatrimonyDetailAsync`, `GetMatrimonySupportData`, `GetMemberDetailsByMemberId`, `CheckMatrimonyMemberExist`, `GetMemberByFamilyId` | `Parish.SaveMatrimonyDetails`, `GetMatrimonyMemberDetailsById`, `GetMatrimonyMemberExist`, `GetMatrimonySupportData` | *`/sacraments/matrimony/add`, `/edit`* | *`Matrimony/Save`*, *`Matrimony/GetById`* | *`Parish.usp_Matrimony_Manage`* | 12 | Analyzed | - | - | Middle names lost on edit and wrong code prefix fixed; second spouse as member or free text (Q1) |
| x.n | Import matrimony `import-matrimony` | `Matrimony/*Template*`, `*Import*`, `*FinalConfirmation*` | `Parish.DataImport_Matrimony*` | *`/sacraments/matrimony/import`* | *`Matrimony/GetTemplate`*, *`Matrimony/Import`* | *`Parish.usp_Matrimony_Import`* | 12 | Analyzed | - | - | |
| x.n | Anointing list and form `anointing-sick`, `add-anointing-sick`, `edit-anointing-sick/:AnnointingSickId` | `AnointingoftheSick/GetAnointingoftheSickAsync`, `GetAnointingoftheSickByIdAsync`, `SaveAnointingoftheSickAsync`, `DeleteAnointingoftheSickAsync`, `CheckAnointingoftheSickMemberExist` | `Parish.GetAnointingoftheSickDetails`, `SaveAnointingoftheSickDetails` | *Anointing of the Sick `/sacraments/anointing`, `/add`, `/edit`* | *`AnointingOfTheSick/GetList`*, *`GetById`*, *`Save`*, *`Delete`* | *`Parish.usp_AnointingOfTheSick_Manage`*, *`Parish.AnointingOfTheSick`* | 14 Anointing of the Sick | Analyzed | - | - | Several entries per member (unique member + date); "Parish/Hospital" field saved (legacy drops it) |
| x.n | Funeral list and form `bereavement-funerals`, `add-bereavement-funerals`, `edit-bereavement-funerals/:funeralId` | `AnointingoftheSick/GetBereavementAndFuneralAsync`, `GetBereavementAndFuneralByIdAsync`, `SaveBereavementAndFuneralAsync`, `DeleteBereavementAndFuneralAsync`, `CheckBereavementAndFuneralMemberExist` | `Parish.GetBereavementAndFuneralDetails`, `SaveBereavementAndFuneralDetails` | *Bereavement and Funerals `/sacraments/funeral`, `/add`, `/edit`* | *`Funeral/GetList`*, *`GetById`*, *`Save`*, *`Delete`* | *`Parish.usp_Funeral_Manage`*, *`Parish.Funeral`* | 15 Bereavement and Funerals | Analyzed | - | - | Own controller; member deactivation on save and its reversal on delete (Q3); wrong-name-on-edit and doubled code fixed |
| x.n | Register request (modal on five lists) | `SacramentRequest/SaveSacrementRequestAsync` | `Parish.UpdateSacramentRequestStatus`, `SaveSacramentHistory`, `SacramentRequestHistory`, `Notifications` | *Request dialog on the register lists* | *`SacramentRequest/Save`* | *`Parish.usp_SacramentRequest_Manage`*, *`Parish.SacramentRequest`* | 9-12, 15 (parishioner) | Analyzed | - | - | Requester from the token; one open request per entry |
| x.n | Request approval (tab "Sacramental Register Request" of `registers`) | `SacramentRequest/GetSacramentalRequestsAsync`, `SaveSacrementRequestAsync` | `Parish.GetSacramentRequests`, `UpdateSacramentRequestStatus` | *Sacramental Requests `/sacraments/requests`* | *`SacramentRequest/GetList`*, *`Approve`*, *`Reject`* | *`Parish.usp_SacramentRequest_Manage`* | 3 New Registrations | Analyzed | - | - | Links carry the register id (legacy passes the request id); store who decided; what approval does (Q6) |
| x.n | Old request views `baptism-request-view`, `confirmation-request-view`, `eucharist-request-view`, `funerals-request-view`, `matrimony-request-view`; dashboard card `Request.jsx` | `Baptism/SaveRequestDetails`, `Confirmation/SaveConfirmationRequestDetailsAsync`, `Eucharist/SaveEucharistRequestDetailsAsync`, `AnointingoftheSick/SaveBereavementRequestDetails`, `Matrimony/SaveMatrimonyRequest` | request actions of the save procedures, `Parish.SaveMatrimonyRequest` | - | - | - | - | Analyzed | - | - | Drop: unlinked routes, superseded flow |
| x.n | Certificates (View Certificate on five lists) | `RDLCReport/GetBaptismCertificate`, `GetCommunionCertificate`, `GetConfirmationCertificate`, `GetMatrimonyCertificate`, `GetBereavementAndFuneralCertificate` | `Parish.Get*Certificate` (5), `dbo.GetReportCommonDetails`; RDLC files | *Certificate preview on the register lists* | *`{Register}/GetCertificate`* | *certificate ActionId of each `_Manage`* | 9-12, 15 | Analyzed | - | - | Authorize + parish check; file streamed, not stored in a public folder; engine and signature (Q5) |
| x.n | Baptism report `baptism-report` | `Report/GetBaptismReport`, `Report/GetSupportData` | `Diocese.FetchBaptismDetails` | *`/reports/baptism`* | *`SacramentReport/GetBaptism`* | *list ActionId of `Parish.usp_Baptism_Manage`* | 79 | Analyzed | - | - | Own parish only (legacy shows the whole diocese) |
| x.n | Eucharist report `eucharist-report` | `GeneralReport/EucharistReport` | `Parish.GetEucharistDetailsReport` | *`/reports/eucharist`* | *`SacramentReport/GetEucharist`* | *`Parish.usp_Eucharist_Manage`* | 80 | Analyzed | - | - | |
| x.n | Confirmation report `confirmation-report` | `GeneralReport/ConfirmationReport` | `Parish.GetConfirmationDetailsReport` | *`/reports/confirmation`* | *`SacramentReport/GetConfirmation`* | *`Parish.usp_Confirmation_Manage`* | 81 | Analyzed | - | - | |
| x.n | Matrimony report `marriage-report` | `Matrimony/GetMatrimonyDetailsAsync` | `Parish.GetMatrimonyDetails` | *`/reports/matrimony`* | *`SacramentReport/GetMatrimony`* | *`Parish.usp_Matrimony_Manage`* | 82 | Analyzed | - | - | |
| x.n | Funeral report `burial-report` | `AnointingoftheSick/GetBereavementAndFuneralAsync` | `Parish.GetBereavementAndFuneralDetails` | *`/reports/funeral`* | *`SacramentReport/GetFuneral`* | *`Parish.usp_Funeral_Manage`* | 83 | Analyzed | - | - | |
| x.n | Diocese sacramental reports (Diocese portal, blocked there) | Diocese report controller | `Diocese.FetchBaptismDetails`, `FetchHolyCommunionDetails`, `GetConfirmationReportDetails`, `GetMarriageReportDetails`, `Report_GetAnointingoftheSickDetails`, `Report_GetBereavementAndFuneralDetails` | Diocese app | Diocese service | *reads `Parish.Baptism`, `Eucharist`, `Confirmation`, `Matrimony`, `AnointingOfTheSick`, `Funeral`* | Diocese rights | Analyzed | - | - | Unblocked once the register tables exist; column contract in 11.1 |

---

## 16. Risks and questions for the owner

1. **Q1. Non-members and the second spouse.** The legacy registers can only record a parish member, and a marriage links one spouse. A real register holds people who are not members (a child of visitors, a spouse from another parish, a deceased non-parishioner). Should the new register tables allow an entry without a member (person fields typed on the entry), and should matrimony link both spouses when both are members? Recommendation: nullable member reference plus person fields on every register; two optional member references on matrimony.
2. **Q2. Source of truth for "is baptised".** The rules read the member profile summary (`MemberSacramentsDetails`), which the profile screen can also edit, not the baptism register; the register saves overwrite the summary. Keep a separate editable summary (sacraments received elsewhere), or derive the summary from the registers and keep a separate "received elsewhere" record? This decides the table design of both this area and the parishioner area.
3. **Q3. Delete rules.** Legacy deletes any entry with no check; a deleted baptism leaves the summary and later sacraments in place, and deleting a funeral leaves the member inactive. Recommendation: block the delete of a baptism that later entries depend on, clear the summary part on delete, and reactivate the member when a funeral entry is deleted. Confirm.
4. **Q4. Cross-sacrament and age rules.** Legacy: eucharist needs baptism (form only, not the import); confirmation needs baptism (save) and eucharist (picker only); matrimony needs baptism (picker only); the 18-year rule exists only in dead code. Which rules must the server enforce, and are they hard blocks or warnings (people baptised elsewhere, see Q2)?
5. **Q5. Certificates.** Legacy uses RDLC files, one shared default signature image for every parish, no certificate number and no issue log, and any parishioner can view his certificate without approval. Decide: the rendering engine for the new stack, a per-parish signature upload, whether certificates get a number and an issue record, and whether a parishioner needs an approved request to see or download one.
6. **Q6. Meaning of approval.** Approving a request changes only its status. Should approval of a certificate request release the certificate to the parishioner (and notify him), and should a correction request carry the proposed values instead of free text?
7. **Q7. Register identifiers.** There is no register book, page or entry number, no notation field and no minister reference; only one code with a parish prefix generated by counting rows. Should the new tables add book / page / entry number and notations (needed for a canonical register), and should the code come from a per-parish counter (the `Diocese.CodeCounter` pattern) with a unique key per parish?
8. **Q8. Place and parish of the sacrament.** Every entry is stamped with the own parish and its address as the place; "Buried with the rites of" offers only the own parish. Should an entry be able to record a sacrament celebrated in another church (place typed, parish optional)?
9. **Risk: data.** The legacy data is small (48 / 28 / 9 / 11 / 9 / 5 rows) and inconsistent (NULL delete flags, text dates, missing diocese ids, doubled codes); the module rule is to start empty. Confirm that no register data is migrated.
10. **Risk: security to fix, not reproduce.** Three anonymous controllers (baptism, confirmation, anointing / funerals) and the anonymous certificate controller; every id, parish and the signature switch come from the browser; uploads and generated PDFs sit in the public web root.


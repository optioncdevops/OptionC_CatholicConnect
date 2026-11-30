# Report Service - Database

> **Scope:** The SQL Server side of the Report microservice - the database it reads, the existing procedures of other services it calls (it has no SQL objects of its own), the QueryText.cs / StoredProcedure.cs / Params.cs files and audit-log tables. Read it before adding a report; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service reads data

| Item | Value |
|---|---|
| Database | `CatholicConnect` (committed Development value: `localhost`, Windows authentication) through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework). **One database only today**; the Event / Donor database `optionccom_ed` is not wired (section 5) |
| Schema | `Report` is the schema rule 0.25 would give it, but it is **not created** (`001_dbo_Schemas.sql` knows only the six API services) and no script of this service exists. **Owner decision: the Report service does not create its own stored procedures; it reuses the existing procedures of the service that owns the data** (section 2) |
| Common objects | an object shared by all services is created in `dbo`, never in `Report` |
| Script names | none (owner decision above). If the owner ever reverses it: `{NNN}_Report_{Topic}.sql` in `Source/Database/2.Script/` |

## 2. Objects of this service, and the procedures it calls

**Own objects: none** (no table, procedure, function, view or seed row; the schema `Report` is not created). Owner decision: a report reuses the existing procedures of the service that owns the data.

**Procedures of other services it calls** (database `CatholicConnect` / `optionccom_parish`, through `ConnString`):

| Procedure (owner, script) | Called by | Parameters sent | What it returns | Used for |
|---|---|---|---|---|
| `ParishAcutis.usp_ModuleRight_GetAccess` (ParishAcutis, current text in `051_ParishAcutis_UserDetails_Role.sql`) | `ReportRepository.GetAcutisAccessRightAsync(featureId)` (`ExecuteScalar`) | `@UserId`, `@RoleId` (from `UserContextData`, never from the request), `@FeatureId` = `AcutisFeature.Diocese` (3) | the role's right on the Acutis feature: 0 none, 1 Read/Write, 2 Read Only | the access check of the Diocese List (and the Users report), made **before** any row is read (`backend.md` section 3) |
| `ParishAcutis.usp_Diocese_Manage` ActionId 5 = `(int)DefaultNumber.Five`, get list (ParishAcutis, current text in `047_ParishAcutis_Diocese_PasswordEncrypted.sql`) | `ReportRepository.GetDioceseListReportAsync(query)` (`QueryMultiple`) | `@ActionId` 5, `@PageNumber` 1 (`Paging.DefaultPageNumber`), `@PageSize` = `ReportLimits.MaxRows` (5000), `@Search` (prefix of code or name), `@SortBy` (`code`, `startedOn`, `establishedOn`, otherwise name), `@SortDescending`, `@IsClosed` | the first page of `dbo.Diocese` rows (read as `DioceseListReportResult`: `Code`, `Name`, `StartedOn`, `EstablishedOn`, `Mobile`, `Email`, `City`, `IsClosed`), then `TotalCount` | the rows of the Diocese List and of the Users report (the same rows, `backend.md` section 3); `TotalCount` > 5000 makes the API refuse the report (422) rather than print a cut list |
| `ParishAcutis.usp_Authentication_GetUser` (ParishAcutis, the Acutis sign-in lookup, current text in `051_ParishAcutis_UserDetails_Role.sql`) | `ReportRepository.GetPortalAccountAsync(input)` (`QueryMultiple`, reads only the first result set) | `@Email` (`DbType.String`, size `ReportLimits.PortalEmailMaxLength` 255), `@Password` (size `ReportLimits.PortalPasswordMaxLength` 40); trimmed and length-checked by the service first, never logged | result set 1: the account (read as `ReportPortalCredentialResult`: `UserId`, `Email`, `FirstName`, `LastName`, `RoleId`, `PasswordMatches`, `IsActive`, `IsLocked`; the password is compared in SQL Server, rule 9 of `Source/Database/README.md`, and never returned); result set 2, the menu, is left unread | the Report Portal sign-in (`backend.md` section 3, "Report Portal") |
| `Parish.usp_ModuleRight_GetAccess` (Parish, `055_Parish_Authentication.sql`) | `ReportRepository.GetParishAccessRightAsync(featureId)` (`ExecuteScalar`) | `@ParishId`, `@UserId`, `@RoleId` (from `UserContextData`), `@FeatureId` = `ParishFeature.BaptismReport` (79), `EucharistReport` (80), `ConfirmationReport` (81) or `MatrimonyReport` (82) | the role's right on the Parish feature (0 none) | the access check of the Baptism, First Holy Communion, Confirmation and Holy Matrimony Certificates, made **before** the entry is read |
| `Parish.usp_Baptism_Manage` ActionId 7 = `(int)DefaultNumber.Seven`, certificate (Parish, current text in `510_Parish_Sacrament_SearchAllColumns.sql`) | `ReportRepository.GetBaptismCertificateAsync(id)` (`QueryMultiple`) | `@ActionId` 7, `@ParishId`, `@UserId`, `@RoleId` (from `UserContextData`), `@Id` | result set 1 the entry (read as `BaptismCertificateReportResult`), set 2 the parish header (read as `CertificateBaseResult`; `ParishName`, `AddressLine1`, `AddressLine2`, `City`, `ZipCode`, `DioceseName`, `PastorName` copied onto the entry); no row when the entry is not in the token's parish (or a parishioner's own family) | the one row of the Baptism Certificate (`backend.md` section 3) |
| `Parish.usp_Confirmation_Manage`, `Parish.usp_Eucharist_Manage`, `Parish.usp_Matrimony_Manage` ActionId 7, certificate (Parish, current text in `510_Parish_Sacrament_SearchAllColumns.sql`) | `ReportRepository.GetConfirmationCertificateAsync(id)`, `GetEucharistCertificateAsync(id)`, `GetMatrimonyCertificateAsync(id)` (`QueryMultiple`) | the same as `usp_Baptism_Manage` ActionId 7 | result set 1 the entry (read as `ConfirmationCertificateReportResult`, `EucharistCertificateReportResult`, `MatrimonyCertificateReportResult`), set 2 the parish header (read as `CertificateBaseResult` and copied onto the entry, as above); no row when the entry is not in the token's parish (or, for a parishioner, not of the own family; for a marriage, neither the groom nor the bride) | the one row of the Confirmation, First Holy Communion and Holy Matrimony Certificates (`backend.md` section 3) |

**Coupling (recorded on purpose):** the first three procedures belong to ParishAcutis (`ParishAcutis` schema, `../ParishAcutis/objects.md`), the others to Parish (`../Parish/objects.md`). A change to the result columns or parameters of `usp_Diocese_Manage` ActionId 5, to either `usp_ModuleRight_GetAccess`, to the first result set or parameters of `usp_Authentication_GetUser`, or to the two result sets or parameters of ActionId 7 of `Parish.usp_Baptism_Manage`, `usp_Confirmation_Manage`, `usp_Eucharist_Manage` or `usp_Matrimony_Manage`, changes a report or the Report Portal sign-in too, so such a change checks `ReportRepository` and the Report tests in the same change. The page size of 5000 works because the procedure itself has no page-size cap (it pages with `OFFSET` / `FETCH`; the limit of 100, `Paging.MaxPageSize`, is a rule of the ParishAcutis API validator, which the report does not pass through). Adding a cap in SQL would cut the report. The plan of ActionId 5 at a page size of 5000 has not been checked (section 5).

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.Report.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | `DioceseManage` = `ParishAcutis.usp_Diocese_Manage`, `ModuleRightGetAccess` = `ParishAcutis.usp_ModuleRight_GetAccess`, `AuthenticationGetUser` = `ParishAcutis.usp_Authentication_GetUser`, `ParishModuleRightGetAccess` = `Parish.usp_ModuleRight_GetAccess`, `BaptismManage` = `Parish.usp_Baptism_Manage`, `EucharistManage` = `Parish.usp_Eucharist_Manage`, `ConfirmationManage` = `Parish.usp_Confirmation_Manage`, `MatrimonyManage` = `Parish.usp_Matrimony_Manage` (schema-qualified names of the procedures it reuses) |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`), `Params.Report` (`UserId`, `RoleId`, `FeatureId`, `IsClosed`, `ParishId`, `Id`) and `Params.ReportPortal` (`Email`, `Password`) |
| `Constants/ReportLimits.cs` | `ReportLimits.MaxRows` (5000, the page size sent and the refusal limit), `PortalEmailMaxLength` (255) and `PortalPasswordMaxLength` (40) (the sizes of `@Email` and `@Password` of `usp_Authentication_GetUser`), `AcutisFeature.Diocese` (3, the Acutis feature id of the Diocese List check) and `ParishFeature.BaptismReport` (79), `EucharistReport` (80), `ConfirmationReport` (81), `MatrimonyReport` (82) (the Parish feature ids of the certificate checks) |

A repository never writes SQL text, a procedure name or a parameter name inline.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Report_audit_log`, `Report_error_logs`, `Report_warning_logs`, `Report_debug_logs`. They are never read by the application.

## 5. Open items

- **After the merge with `origin/dev`:** `origin/dev` has `575_ParishAcutis_Diocese_Manage_CongregationInUse.sql`, which re-creates `ParishAcutis.usp_Diocese_Manage`. Check that ActionId 5 still takes the same parameters and still returns `Code`, `Name`, `StartedOn`, `EstablishedOn`, `Mobile`, `Email`, `City`, `IsClosed` and then `TotalCount`.
- **Not run against a database:** no report (the four sacrament certificates included) has been run end to end (no CatholicConnect database on the machine that built it), and the plan of `usp_Diocese_Manage` ActionId 5 with a page size of 5000 is not checked (rule 0.28).
- **Second database not wired.** Reports on Event or Donor data need `optionccom_ed` (a second connection string and handler in the service); where the script of a procedure on `optionccom_ed` goes (`Source/Database/Optionccom_ed/`, own numbering, is the likely place) is to be settled with the first such report.
- **Reuse of other services' data** (shared-database coupling, `../Platform/database.md` section 5 item 5): settled for the way reports read data (the owner decided reports reuse the owning service's existing procedures and add no SQL of their own). What remains is the coupling recorded in section 2, and how to serve a future report that no existing procedure covers, which is for the owner to decide.

## 6. Keep this note current

Update it in the same change as the code: a procedure of another service that a report starts or stops calling, a change of the parameters sent, or a settled or new open item. **Also update** the owner service's objects note (today `../ParishAcutis/objects.md` and `../Parish/objects.md`, which name Report as a caller), `../Platform/schema-index.md` (the `Report` row) and, for a new rule, `../Platform/database.md` sections 3 and 5.

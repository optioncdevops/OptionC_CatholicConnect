# Report Service - Database

> **Scope:** The SQL Server side of the Report microservice - the database it reads, the existing procedures of other services it calls (it has no SQL objects of its own), the QueryText.cs / StoredProcedure.cs / Params.cs files and audit-log tables. Read it before adding a report; update it in the same change.

The notes of **this one service**. The databases, the script folders and the rules for every object are `.claude/architecture/Platform/database.md` and `Source/Database/README.md`; the service code is `backend.md` next to this file.

## 1. Where the service reads data

| Item | Value |
|---|---|
| Database | the Parish database `optionccom_parish` (committed Development value: the same `ConnString` as the Parish API, on the shared development server) through `ConnectionStrings:ConnString` (`IDapperHandler`, stored procedures only, no Entity Framework). **One database only today**; the Event / Donor database `optionccom_ed` is not wired (section 5) |
| Schema | `Report` is the schema rule 0.25 would give it, but it is **not created** (`001_dbo_Schemas.sql` knows only the six API services) and no script of this service exists. **Owner decision: the Report service does not create its own stored procedures; it reuses the existing procedures of the service that owns the data** (section 2) |
| Common objects | an object shared by all services is created in `dbo`, never in `Report` |
| Script names | none (owner decision above). If the owner ever reverses it: `{NNN}_Report_{Topic}.sql` in `Source/Database/2.Script/` |

## 2. Objects of this service, and the procedures it calls

**Own objects: none** (no table, procedure, function, view or seed row; the schema `Report` is not created). Owner decision: a report reuses the existing procedures of the service that owns the data.

**Procedures of other services it calls** (database `optionccom_parish`, through `ConnString`; only Parish procedures since 2026-11-30, when the Diocese List, Users and Report Portal went and with them the calls of `ParishAcutis.usp_ModuleRight_GetAccess`, `ParishAcutis.usp_Diocese_Manage` ActionId 5 and `ParishAcutis.usp_Authentication_GetUser`):

| Procedure (owner, script) | Called by | Parameters sent | What it returns | Used for |
|---|---|---|---|---|
| `Parish.usp_ModuleRight_GetAccess` (Parish, `055_Parish_Authentication.sql`) | `ReportRepository.GetParishAccessRightAsync(featureId)` (`ExecuteScalar`) | `@ParishId`, `@UserId`, `@RoleId` (from `UserContextData`), `@FeatureId` = `ParishFeature.BaptismReport` (79), `EucharistReport` (80), `ConfirmationReport` (81) or `MatrimonyReport` (82); since 2026-12-01 also `ReportSettings` (127) | the role's right on the Parish feature (0 none, 1 Read/Write, 2 Read Only: `ParishAccessRight`) | the access check of the Baptism, First Holy Communion, Confirmation and Holy Matrimony Certificates, made **before** the entry is read; the certificate designer and the layout save (Read/Write on 127 required) |
| `Parish.usp_Baptism_Manage` ActionId 7 = `(int)DefaultNumber.Seven`, certificate (Parish, current text in `510_Parish_Sacrament_SearchAllColumns.sql`) | `ReportRepository.GetBaptismCertificateAsync(id)` (`QueryMultiple`) | `@ActionId` 7, `@ParishId`, `@UserId`, `@RoleId` (from `UserContextData`), `@Id` | result set 1 the entry (read as `BaptismCertificateReportResult`), set 2 the parish header (read as `CertificateBaseResult`; `ParishName`, `AddressLine1`, `AddressLine2`, `City`, `ZipCode`, `DioceseName`, `PastorName` copied onto the entry); no row when the entry is not in the token's parish (or a parishioner's own family) | the one row of the Baptism Certificate (`backend.md` section 3) |
| `Parish.usp_Confirmation_Manage`, `Parish.usp_Eucharist_Manage`, `Parish.usp_Matrimony_Manage` ActionId 7, certificate (Parish, current text in `510_Parish_Sacrament_SearchAllColumns.sql`) | `ReportRepository.GetConfirmationCertificateAsync(id)`, `GetHolyCommunionCertificateAsync(id)`, `GetMatrimonyCertificateAsync(id)` (`QueryMultiple`) | the same as `usp_Baptism_Manage` ActionId 7 | result set 1 the entry (read as `ConfirmationCertificateReportResult`, `HolyCommunionCertificateReportResult`, `MatrimonyCertificateReportResult`), set 2 the parish header (read as `CertificateBaseResult` and copied onto the entry, as above); no row when the entry is not in the token's parish (or, for a parishioner, not of the own family; for a marriage, neither the groom nor the bride) | the one row of the Confirmation, First Holy Communion and Holy Matrimony Certificates (`backend.md` section 3) |
| `Parish.usp_CertificateTemplate_Manage` ActionId 5 = `(int)DefaultNumber.Five`, layout (Parish, `642_Parish_CertificateTemplate_Designer.sql`, 2026-12-01, applied to Development 2026-12-02; re-created by Parish `673_Parish_CertificateTemplate_Banner.sql`, 2026-12-03, written, not applied, with ActionIds 5 and 6 unchanged: it adds the banner ActionIds 9 to 11 and the optional `@BannerFileName`, which the Report API does not send) | `ReportRepository.GetCertificateTemplateLayoutAsync(query)` (`QueryFirstOrDefault`) | `@ActionId` 5, `@ParishId` (from `UserContextData`), `@SacramentType`, `@Code` (varchar(30), `CertificateLayoutLimits.CodeMaxLength`) | Id, Code, BaseCode, Layout of the active parish template of the token's parish (read as `CertificateTemplateLayoutResult`); no row: none (404) | the layout of a parish template: the designer, its Preview and printing (`backend.md` section 3, "Certificate designer") |
| `Parish.usp_CertificateTemplate_Manage` ActionId 6 = `(int)DefaultNumber.Six`, save layout (same script) | `ReportRepository.SaveCertificateTemplateLayoutAsync(input)` (`QuerySingle<int>`) | `@ActionId` 6, `@ParishId`, `@SacramentType`, `@Code`, `@Layout` (varbinary(max)), `@UpdatedBy` (from `UserContextData`) | Result 1 saved, 0 no such active parish template (404) | the designer Save, after `CertificateLayoutDraftValidator` |

**Coupling (recorded on purpose):** every procedure above belongs to Parish (`../Parish/objects.md`). A change to the parameters or result of `Parish.usp_ModuleRight_GetAccess`, to the two result sets or parameters of ActionId 7 of `Parish.usp_Baptism_Manage`, `usp_Confirmation_Manage`, `usp_Eucharist_Manage` or `usp_Matrimony_Manage`, or (new coupling since 2026-12-01, the certificate designer) to ActionIds 5 and 6 of `Parish.usp_CertificateTemplate_Manage` or the `Parish.CertificateTemplate` columns they read and write, changes a certificate too, so such a change checks `ReportRepository` and the Report tests in the same change.

**Certificate layouts (2026-11-30):** the Classic and Modern layouts of each certificate (`backend.md` section 3, "Certificate templates") read the same procedures with the same parameters as the Standard one; the layout comes from the report URL, not from SQL. The template codes they answer to are the `Code` column of the Parish catalogue `Parish.CertificateTemplate` (Parish scripts 612 and 627, `../Parish/objects.md`), which the Parish API reads, not this service; a built-in catalogue code with no Report layout prints the Standard layout (`LayoutFactory`). Since 2026-12-01 a parish template (code `Custom{Id}`) is the exception: this service reads and saves its row through ActionIds 5 and 6 above, and a `Custom` code with no active row of the token's parish is refused, not printed in the Standard layout.

## 3. Data-layer files (Infrastructure project)

| File | State |
|---|---|
| `QueryText.cs` (`CatholicConnect.Report.Infrastructure.QueryText`) | empty; T-SQL text only for statements that are not procedures |
| `StoredProcedure.cs` | `ParishModuleRightGetAccess` = `Parish.usp_ModuleRight_GetAccess`, `BaptismManage` = `Parish.usp_Baptism_Manage`, `EucharistManage` = `Parish.usp_Eucharist_Manage`, `ConfirmationManage` = `Parish.usp_Confirmation_Manage`, `MatrimonyManage` = `Parish.usp_Matrimony_Manage`, since 2026-12-01 `CertificateTemplateManage` = `Parish.usp_CertificateTemplate_Manage` (schema-qualified names of the procedures it reuses) |
| `Params.cs` | `Params.Common` (`ActionId`, `PageNumber`, `PageSize`, `Search`, `SortBy`, `SortDescending`), `Params.Report` (`UserId`, `RoleId`, `FeatureId`, `ParishId`, `Id`; since 2026-12-01 `SacramentType`, `Code`, `Layout`, `UpdatedBy`); `Params.Common` keeps the paging names, which no certificate sends since the Diocese List was removed (2026-11-30) |
| `Constants/ParishFeature.cs` (was `ReportLimits.cs` until 2026-11-30, when `ReportLimits` and `AcutisFeature` were removed) | `ParishFeature.BaptismReport` (79), `EucharistReport` (80), `ConfirmationReport` (81), `MatrimonyReport` (82) and, since 2026-12-01, `ReportSettings` (127) (the Parish feature ids of the certificate and designer checks) |
| `Constants/ParishAccessRight.cs`, `Constants/CertificateLayoutLimits.cs` (2026-12-01) | the values of `Parish.usp_ModuleRight_GetAccess` (0 None, 1 Read/Write, 2 Read Only); `CodeMaxLength` 30 (the `@Code` size) and `LayoutMaxBytes` 5 MB (the largest design the validator accepts) |

A repository never writes SQL text, a procedure name or a parameter name inline.

## 4. Audit and log tables

Created by the logger at startup when `AuditLogDB` is reachable (not yet verified against a real SQL Server): `Report_audit_log`, `Report_error_logs`, `Report_warning_logs`, `Report_debug_logs`. They are never read by the application.

## 5. Open items

- **After the merge with `origin/dev` (no longer applies, 2026-11-30):** the check of `ParishAcutis.usp_Diocese_Manage` ActionId 5 after script 575 and its plan at a page size of 5000 lapsed with the Diocese List, the only caller.
- **Run against a database: partly.** The Baptism certificate was printed end to end by the Report API on the development database through the gateway on 2026-12-02 (with a parish template, `BaptismCertificate?id=1&template=Custom100007`, in the browser test of the certificate designer); the Confirmation, First Holy Communion and Holy Matrimony certificates have not been run against a database yet.
- **Certificate designer (2026-12-01):** ActionIds 5 and 6 of `Parish.usp_CertificateTemplate_Manage` exist since Parish script `642_Parish_CertificateTemplate_Designer.sql` was applied to the development database on 2026-12-02 (its check script 31 of 31 Pass; on no other environment, `../Parish/database.md`); the designer and the parish templates were exercised end to end through the Report API in the browser test on Development of 2026-12-02 (layout read and save, Preview, printing with `template=Custom{Id}`; item above, `backend.md` section 8).
- **Second database not wired.** Reports on Event or Donor data need `optionccom_ed` (a second connection string and handler in the service); where the script of a procedure on `optionccom_ed` goes (`Source/Database/Optionccom_ed/`, own numbering, is the likely place) is to be settled with the first such report.
- **Reuse of other services' data** (shared-database coupling, `../Platform/database.md` section 5 item 5): settled for the way reports read data (the owner decided reports reuse the owning service's existing procedures and add no SQL of their own). What remains is the coupling recorded in section 2, and how to serve a future report that no existing procedure covers, which is for the owner to decide.

## 6. Keep this note current

Update it in the same change as the code: a procedure of another service that a report starts or stops calling, a change of the parameters sent, or a settled or new open item. **Also update** the owner service's objects note (today `../Parish/objects.md`, which names Report as a caller), `../Platform/schema-index.md` (the `Report` row) and, for a new rule, `../Platform/database.md` sections 3 and 5.

# Baptism Certificate (DevExpress) - design and backend

The Baptism Certificate is a DevExpress designer report of the **Report** service (`Source/Backend/src/Report`). The Parish app opens it from the **Baptism Report** page: each row has a certificate icon (Generate Certificate) that opens `/baptism-report-certificate`, which shows the report in the DevExpress viewer (preview, print, export to PDF).

## 1. What is done

| Part | Files | State |
|---|---|---|
| Database | none | **No script needed.** `Parish.usp_Baptism_Manage` ActionId 7 (current text in `Source/Database/2.Script/510_Parish_Sacrament_SearchAllColumns.sql`) already returns the entry (result set 1) and the parish header (result set 2). `Parish.usp_ModuleRight_GetAccess` (`055_Parish_Authentication.sql`) gives the role's right. The Report service reuses existing procedures of the owning service (owner decision) |
| Report design | `Reports/BaptismCertificate/BaptismCertificateReport.cs`, `.Designer.cs`, `.resx` (the artwork), `Reports/Functions/ArcTextFunction.cs` (the seal's curved name) | Done: A4 landscape over the user's own artwork, every field bound, verified by rendering a sample row |
| Data source type | `CatholicConnect.Report.Infrastructure/Models/Output/Report/BaptismCertificateReportResult.cs` (`BaptismCertificateParishResult` base + `BaptismCertificateReportResult`) | Done |
| Data source registration | `PrintCatalog.BaptismCertificate` / `IdParameter`, `LayoutFactory`, `DesignerDataTypeProvider`, `TrustedDataTypeRegistry`, `GlobalUsings.cs`, test in `DesignerDataTypeProviderTests` | Done |
| Frontend (`parish` app) | Baptism Report row icon, `BaptismCertificateReportPage`, `partials/ReportViewer.tsx`, `report` prefix, DevExpress packages 26.1.6 | Done, `npm run check` passes |
| Data flow (repository, service, validator, viewer store, tests) | section 4 | Done: 110 Report tests pass, the Report projects are in `CatholicConnect.slnx` |

## 2. Data source mapping

The report's `ObjectDataSource` (`objectDataSource1`) is of type `BaptismCertificateReportResult`: this is the field list the Visual Studio designer shows. At run time `ViewerLayoutStore` replaces it with a `List<BaptismCertificateReportResult>` of one row.

| Property | Comes from (ActionId 7) |
|---|---|
| `Id`, `Code`, `FirstName`, `MiddleName`, `LastName`, `BaptismName`, `DateOfBirth`, `PlaceOfBirth`, `FatherName`, `MotherName`, `BaptismDate`, `Place`, `MinisterName`, `GodfatherName`, `GodmotherName` | result set 1, `Parish.Baptism` |
| `ParishName`, `City`, `DioceseName`, `PastorName` (base class `BaptismCertificateParishResult`) | result set 2, `dbo.Parish` + `dbo.Diocese` + pastor's `dbo.UserDetails` |

## 3. Field mapping (designer controls)

The 14 controls sit on the artwork (below); all bindings are `BeforePrint` expressions.

| Control | Certificate text | Binding | Font |
|---|---|---|---|
| `lblFullName` | Nelson A | `Text` = `Trim(Concat([FirstName], Iif(IsNullOrEmpty([MiddleName]), '', Concat(' ', [MiddleName])), Iif(IsNullOrEmpty([LastName]), '', Concat(' ', [LastName]))))` | Georgia Bold 36, centred |
| `lblBaptismDate` | 18th September 2003 | `Text` = day + ordinal suffix (st, nd, rd, th; 11-13 th) + `FormatString('{0:MMMM yyyy}', [BaptismDate])` | Georgia Bold Italic 17.5, centred |
| `lblChurch` | St. John the Baptist Church | `Text` = `Iif(IsNullOrEmpty([Place]), [ParishName], [Place])` | Georgia Bold Italic 17.5, centred |
| `lblOfficiant` | Rev. Fr. Michael D'Souza | `Text` = `[MinisterName]` | Georgia Bold Italic 17.5, centred |
| `lblDateOfBirth` | 10 March 2003 | `Text` = `[DateOfBirth]`, `TextFormatString` `{0:d MMMM yyyy}` (empty when null) | Georgia Bold Italic 15.5, left |
| `lblPlaceOfBirth` | Dindugal | `Text` = `[PlaceOfBirth]` | Georgia Bold Italic 15.5, left |
| `lblFather` / `lblMother` | Arulappan / Soosaiammal | `Text` = `[FatherName]` / `[MotherName]` | Georgia Bold Italic 15.5, left |
| `lblGodfather` / `lblGodmother` | Asirvatham / Teresa | `Text` = `[GodfatherName]` / `[GodmotherName]` | Georgia Bold Italic 15.5, left |
| `lblOfficiantSignature` | officiant's signature | `Text` = `[MinisterName]` | Segoe Script 15 |
| `lblRepresentativeSignature` | church representative's signature | `Text` = `[PastorName]` (the parish priest) | Segoe Script 15 |
| `picSealParish` (`XRPictureBox`) | the parish name round the top of the seal | `ImageSource` = `ArcText(Upper([ParishName]), 254, 90, 480)` | Georgia Bold, navy (drawn by `ArcText`) |
| `lblSealCity` | the city in the seal | `Text` = `Upper([City])` | Georgia Bold 10, centred |

**Artwork template.** The certificate is the user's own artwork: the sample certificate with the parish-specific text erased (name, the nine values, both signatures, the seal's curved parish name and city), keeping the frame, cross, laurels, dove, lily, baptismal font, the seal's church drawing, title, captions, underlines and "Matthew 28:19". It is the report **watermark** (`Watermark.ImageSource`, a 1536 × 1024 px JPEG stored as base64 in the `.resx` string `$this.Watermark.ImageSource`; `ImageViewMode.Zoom`, `ImageAlign.TopCenter`, `ShowBehind`). The page is A4 landscape with margins 0; the 3:2 artwork is not stretched (so the round seal stays round), and the cream `PageColor` (253,241,213) fills the 0.48 in strip under it. **Position rule:** a control's report units = its artwork pixels × 0.761.

**`ArcText(Text, Radius, FontSize, Height)`** (`Reports/Functions/ArcTextFunction.cs`) is a DevExpress custom expression function (`ICustomFunctionOperatorBrowsable`): it draws the text along the top of a circle with DXGraphics (Georgia Bold, navy 14,26,72), shrinks it to fit 200 degrees and returns a transparent PNG (`byte[]`). It is registered once in `ServiceExtension.AddReportingSetup` (`CriteriaOperator.RegisterCustomFunction`, guarded by `GetCustomFunction`); tests in `API.Tests/Reports/Functions/ArcTextFunctionTests.cs`. It is not registered in the Visual Studio designer process, so the seal's parish name shows only in preview and the viewer, not on the design surface; the artwork does show in the designer.

**Fonts** are drawn on the server: Georgia and Segoe Script must be installed on the server that runs the Report API (both ship with Windows). On a server without them DevExpress substitutes a default font.

**Changing the artwork.** In the Visual Studio designer, replace the watermark image (report Watermark > Image) with a new blank template of the same 1536 × 1024 px size, so the labels still line up; for a different layout, move the labels (position = artwork pixels × 0.761).

## 4. How the backend works

The certificate is served by the DevExpress viewer endpoint `DXXRDV` with the report URL `BaptismCertificate?id={entry id}`; there is no controller action. Code under `Source/Backend/src/Report`:

1. **Viewer store** (`API/Services/ViewerLayoutStore.cs`, `case PrintCatalog.BaptismCertificate`): reads `id` (`PrintCatalog.IdParameter`) with `ConversionHelper.ToInt32` (missing or not a number gives 0) into `BaptismCertificateReportQueryDTO`, runs `BaptismCertificateReportQueryDTOValidator` (`Id` > 0, else "The Baptism Entry Is Not Valid."), calls the service, throws `FaultException` with the API message on any non-200 outcome and binds the one-row list as `DataSource`.
2. **Service** (`ReportService.GetBaptismCertificateReportAsync`; the user always from `UserContextData`): 401 when there is no user; **403 when the token has no `ParishId`** (a Parish token is required; the Diocese List does the opposite) or when the role's right on Parish feature 79 is 0, checked before the entry is read and logged as a warning (`BaptismCertificateReportDenied`); 404 "No Record Found." when the entry is not found; 200 with a list of one `BaptismCertificateReportResult` and "Data Retrieved Successfully."; 500 on an exception, logged (`GetBaptismCertificateReportFailed`).
3. **Repository** (`ReportRepository`):
   - `GetParishAccessRightAsync(featureId)`: `Parish.usp_ModuleRight_GetAccess` with `@ParishId`, `@UserId`, `@RoleId` from the token and `@FeatureId` = `ParishFeature.BaptismReport` (79); `ExecuteScalar`.
   - `GetBaptismCertificateAsync(id)`: `Parish.usp_Baptism_Manage` with `@ActionId` `(int)DefaultNumber.Seven`, `@ParishId`, `@UserId`, `@RoleId` (the procedure limits the entry to the token's parish, and a role-10 parishioner to the own family) and `@Id`; result set 1 is the entry, result set 2 the parish header, whose `ParishName`, `City`, `DioceseName`, `PastorName` are copied onto the entry; null when there is no entry.
4. **Data-layer names:** `StoredProcedure.ParishModuleRightGetAccess`, `StoredProcedure.BaptismManage`, `Params.Report.ParishId` and `Params.Report.Id`, `ParishFeature.BaptismReport` in `Constants/ReportLimits.cs`.
5. **Tests:** `ReportServiceTests` (the outcomes above), `ViewerLayoutStoreTests` (the report found, the id parsed and refused, the row bound, a service refusal shown), `BaptismCertificateReportQueryDTOValidatorTests`, `DesignerDataTypeProviderTests`.

**Open, for the owner:** the right is checked on feature 79, Baptism Report (the page the certificate is opened from); feature 9, Baptism (the register's right), is the alternative if the owner prefers it. A Report Portal item (`PrintMenu`, Parish module, `id` filter) is optional; the portal signs in Acutis accounts only, which have no `ParishId`, so the service would refuse them. The certificate has not yet been run against a database.

## 5. Run it

```powershell
# Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile https
dotnet run --project src/Services/Parish/CatholicConnect.Parish.API --launch-profile https
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile https
# Source/Frontend/parish
npm run dev     # sign in to a parish, Reports > Baptism, click the certificate icon of a row
```

The committed Development `ConnString` of the Report API does not point at the Parish database (`optionccom_parish`), so set the user secret `ConnectionStrings:ConnString` on the Report API project to the Parish Development value first (open item for the owner, `.claude/architecture/Report/backend.md` section 8).

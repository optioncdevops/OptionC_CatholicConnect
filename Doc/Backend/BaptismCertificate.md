# Baptism Certificate (DevExpress) - design and backend

The Baptism Certificate is a DevExpress designer report of the **Report** service (`Source/Backend/src/Report`). The Parish app opens it from the **Baptism Report** page: each row has a certificate icon (Generate Certificate) that opens `/baptism-report-certificate`, which shows the report in the DevExpress viewer (preview, print, export to PDF).

The Confirmation, First Holy Communion and Holy Matrimony Certificates are built the same way and share its data classes, validator base and page partial: `Doc/Backend/SacramentCertificates.md`.

This page describes the **Standard** layout (A4 landscape). Since 2026-11-30 the Baptism Certificate also has a **Classic** layout (`BaptismClassicCertificateReport`, "Baptism Certificate - Classic": black-and-white engraved frame and shell, an italic fill-in sentence, no parish name, date of issue or signature) and a **Modern** one (`BaptismModernCertificateReport`, "Baptism Certificate - Modern": red frame, dove and flame, captioned lines, Sponsor(s) = godfather and godmother joined with " and ", an empty red seal circle), both A4 portrait over the same `BaptismCertificateReportResult`; the parish chooses one on Report Settings. Their design and how the layout is chosen: `Doc/Backend/SacramentCertificates.md` sections 4 and 5.

## 1. What is done

| Part | Files | State |
|---|---|---|
| Database | none | **No script needed.** `Parish.usp_Baptism_Manage` ActionId 7 (current text in `Source/Database/2.Script/510_Parish_Sacrament_SearchAllColumns.sql`) already returns the entry (result set 1) and the parish header (result set 2). `Parish.usp_ModuleRight_GetAccess` (`055_Parish_Authentication.sql`) gives the role's right. The Report service reuses existing procedures of the owning service (owner decision) |
| Report design | `Reports/SacramentCertificates/Baptism/BaptismCertificateReport.cs` (namespace `CatholicConnect.Report.API.Reports.SacramentCertificates.Baptism`), `.Designer.cs`, `.resx` (the artwork), `Reports/Functions/ArcTextFunction.cs` (the seal's curved name) | Done: A4 landscape; only the artwork that cannot be drawn is an image (the frame as the watermark; the title, the scrolls of the name line and the ornament above the signatures as pictures), every caption, sentence, rule and divider is a report control, every field bound; rendered by DevExpress with a sample row (2026-11-28) |
| Data source type | `CatholicConnect.Report.Infrastructure/Models/Output/Report/BaptismCertificateReportResult.cs` (`BaptismCertificateReportResult: CertificatePersonResult`), over the shared bases in `CertificateBaseResult.cs` (`CertificateBaseResult`, `CertificatePersonResult`, section 2) | Done |
| Data source registration | `PrintCatalog.BaptismCertificate` / `IdParameter` / `TemplateParameter`, `LayoutFactory` (the layout by `template`), `DesignerDataTypeProvider`, `TrustedDataTypeRegistry`, `GlobalUsings.cs`, test in `DesignerDataTypeProviderTests` | Done |
| Frontend (`parish` app) | Baptism Report row icon, `BaptismCertificateReportPage` (it renders the shared certificate page `partials/CertificateView.tsx`, which loads `partials/ReportViewer.tsx`; report URL from `toCertificateReportUrl(REPORT_VIEWER.baptismCertificate, id, template)`; the `template` code starts on the parish's choice on Report Settings and, since 2026-12-01, can be changed in the page's Template select (built-in and parish templates), and the Report API prints the layout of that code, `Doc/Backend/SacramentCertificates.md` section 4), `report` prefix, DevExpress packages 26.1.6 | Done, `npm run check` passes |
| Data flow (repository, service, validator, viewer store, tests) | section 4 | Done: the Report tests pass (2026-12-02, after the designer Preview fix: API tests 185, Application tests 42; 179 and 42 on 2026-12-01, with the certificate designer; 90 and 24 on 2026-11-30, with the certificate templates; on the trial licence with `-p:WarningsNotAsErrors=DX1000` on the command line). The Report projects are in their own solution `CatholicConnect_Report.slnx`, not in `CatholicConnect.slnx` (`.claude/architecture/Report/backend.md` section 6); the strict build on a licensed machine is open (`Doc/Backend/SacramentCertificates.md` section 6) |

## 2. Data source mapping

The report's `ObjectDataSource` (`objectDataSource1`) is of type `BaptismCertificateReportResult`: this is the field list the Visual Studio designer shows. At run time `ViewerLayoutStore` replaces it with a `List<BaptismCertificateReportResult>` of one row.

| Property | Comes from (ActionId 7) |
|---|---|
| `Id`, `Code`, `Place`, `MinisterName`, `BookNumber`, `BookPage`, `EntryNumber`, `Notations` (base class `CertificateBaseResult`); `FirstName`, `MiddleName`, `LastName`, `FatherName`, `MotherName` (base class `CertificatePersonResult`); `BaptismName`, `DateOfBirth`, `PlaceOfBirth`, `BaptismDate`, `GodfatherName`, `GodmotherName` (`BaptismCertificateReportResult`) | result set 1, `Parish.Baptism` (the book reference and the notations are not printed on this certificate) |
| `ParishName`, `AddressLine1`, `AddressLine2`, `City`, `ZipCode`, `DioceseName`, `PastorName` (base class `CertificateBaseResult`; this certificate prints `ParishName`, `City` and `PastorName`) | result set 2, `dbo.Parish` + `dbo.Diocese` + pastor's `dbo.UserDetails`, read as a `CertificateBaseResult` and copied onto the entry |
| `LogoFileName`, `PastorSignatureFileName` (base class `CertificateBaseResult`, hidden from the designer's field list) | result set 2 (the signature since Parish script 695, 2026-12-02), copied onto the entry |
| `ParishLogo`, `PastorSignature` (base class `CertificateBaseResult`, `byte[]`) | read by the service from the Diocese/Parish portal folder (`{ApplicationFilePath:Doc_BasePath}\DPCommon`, `Parishes/Logos` and `Users/Signatures`); null when there is none or its file is missing (logged): `Doc/Backend/SacramentCertificates.md` section 2 |

The property names did not change when the bases were introduced, so the designer layout is unchanged.

## 3. Field mapping (designer controls)

The 14 bound controls sit on the rules (below); all bindings are `BeforePrint` expressions. Every bound label has `CanGrow` false and `TextFitMode.ShrinkOnly`, so a long value shrinks to its line instead of being cut (2026-11-28; before, a long name or father's name was cut off).

| Control | Certificate text | Binding | Font |
|---|---|---|---|
| `lblFullName` | Nelson A | `Text` = `Trim(Concat([FirstName], Iif(IsNullOrEmpty([MiddleName]), '', Concat(' ', [MiddleName])), Iif(IsNullOrEmpty([LastName]), '', Concat(' ', [LastName]))))` | Georgia Bold 30.5, centred |
| `lblBaptismDate` | 18th September 2003 | `Text` = day + ordinal suffix (st, nd, rd, th; 11-13 th) + `FormatString('{0:MMMM yyyy}', [BaptismDate])` | Georgia Bold Italic 15, centred |
| `lblChurch` | St. John the Baptist Church | `Text` = `Iif(IsNullOrEmpty([Place]), [ParishName], [Place])` | Georgia Bold Italic 15, centred |
| `lblOfficiant` | Rev. Fr. Michael D'Souza | `Text` = `[MinisterName]` | Georgia Bold Italic 15, centred |
| `lblDateOfBirth` | 10 March 2003 | `Text` = `[DateOfBirth]`, `TextFormatString` `{0:d MMMM yyyy}` (empty when null) | Georgia Bold Italic 13, left |
| `lblPlaceOfBirth` | Dindugal | `Text` = `[PlaceOfBirth]` | Georgia Bold Italic 13, left |
| `lblFather` / `lblMother` | Arulappan / Soosaiammal | `Text` = `[FatherName]` / `[MotherName]` | Georgia Bold Italic 13, left |
| `lblGodfather` / `lblGodmother` | Asirvatham / Teresa | `Text` = `[GodfatherName]` / `[GodmotherName]` | Georgia Bold Italic 13, left |
| `lblOfficiantSignature` | officiant's signature | `Text` = `[MinisterName]` | Segoe Script 13 |
| `lblRepresentativeSignature` | church representative's signature | `Text` = `[PastorName]` (the parish priest) | Segoe Script 13 |
| `picPastorSignature` (`XRPictureBox`, since 2026-12-02) | the parish priest's uploaded signature, above his name on the Church Representative's Signature line | `ImageSource` = `[PastorSignature]`, `ZoomImage`, `BottomCenter`; nothing drawn without one | - |
| `picParishLogo` (`XRPictureBox`, since 2026-12-02) | the parish logo, top left between the corner ornament and the olive branches | `ImageSource` = `[ParishLogo]`, `ZoomImage`; nothing drawn without one | - |

**Artwork: only what cannot be drawn is an image (2026-11-28, owner request, as for the other certificates in `Doc/Backend/SacramentCertificates.md` section 3).** The user's artwork (1536 × 1024 px) was split. Images:

- the **watermark** (`Watermark.ImageSource`, a 1536 × 1024 px JPEG in the `.resx` string `$this.Watermark.ImageSource`; `ImageViewMode.Stretch` since 2026-11-30 (was `Zoom` with `ImageAlign.TopCenter`), `ShowBehind`): the parchment, the blue and gold frame, the cross with laurels, the dove, the lily, the baptismal font, with every caption, sentence, rule and divider removed (and the light patches the earlier erasing had left smoothed out). **The seal was removed on 2026-11-30 (owner request):** its circle and church were painted out of the picture (parchment and border copied from the strip 270 px to the left, 24 px soft edges, saved as JPEG quality 90), and the controls `picSealParish` (the parish name round the seal, `ArcText`) and `lblSealCity` were deleted, so the place at the foot is blank for the parish stamp;
- `XRPictureBox` controls (transparent PNGs, `Sizing` `StretchImage`, base64 in the `.resx` as `pic{Name}.ImageSource`): `picTitleArt` (the script title with its ornament), `picNameScrollLeft` / `picNameScrollRight` (the scrolls at the ends of the name line) and `picSignatureOrnament` (the gold rule with its centre ornament above the signatures).

Report controls: the sentences `lblTextCertifiesThat`, `lblTextBaptizedIn`, `lblTextMatthew`, `lblTextOfficiantSignature`, `lblTextRepresentativeSignature`; the captions `lblCaptionDateOfBaptism`, `lblCaptionChurch`, `lblCaptionOfficiant`, `lblCaptionDateOfBirth`, `lblCaptionFatherName`, `lblCaptionGodfather`, `lblCaptionPlaceOfBirth`, `lblCaptionMotherName`, `lblCaptionGodmother` (`XRLabel`, fixed text, no wrap, `CanGrow` false); the rules `lin{Name}` (`XRLine`: the gold name line, the two gold rules beside Matthew 28:19, the navy Date of Baptism, Church and Officiant rules, the six gold rules of the two columns, the two signature rules) and the gold column divider `linColumnDivider` (vertical). The seal stays in the watermark, with `picSealParish` (`ArcText`) and `lblSealCity` on it. The first control of the band is drawn on top: the bound values first, the pictures last. The page is A4 landscape with margins 0; the 3:2 artwork is not stretched (so the round seal stays round), and the cream `PageColor` (253,241,213) fills the 0.48 in strip under it. **Position rule:** a control's x = its artwork pixels × 0.761 and its y = its artwork pixels × 0.8076 (the watermark is stretched over the whole page since 2026-11-30; zoomed to the width, the 3:2 picture left a 48-unit blank strip at the foot of the A4 landscape page, and every control was moved down by the same factor 1.0612). Every control was checked in a DevExpress render against the artwork (within 0.5 artwork px).

**`ArcText(Text, Radius, FontSize, Height)`** (no layout uses it since the seal was removed on 2026-11-30; it stays registered for a later layout) (`Reports/Functions/ArcTextFunction.cs`) is a DevExpress custom expression function (`ICustomFunctionOperatorBrowsable`): it draws the text along the top of a circle with DXGraphics (Georgia Bold, navy 14,26,72), shrinks it to fit 200 degrees and returns a transparent PNG (`byte[]`). It is registered once in `ServiceExtension.AddReportingSetup` (`CriteriaOperator.RegisterCustomFunction`, guarded by `GetCustomFunction`); tests in `API.Tests/Reports/Functions/ArcTextFunctionTests.cs`. It is not registered in the Visual Studio designer process, so the seal's parish name shows only in preview and the viewer, not on the design surface; the artwork does show in the designer.

**Fonts** are drawn on the server and all ship with Windows: Georgia (the values) and Segoe Script (the signatures), Constantia for the captions (Bold, 15 % larger than the artwork's lettering; each group starts on one line, moved left so the larger text still ends before its rule) and the sentences (navy 27,32,99; sized between the artwork's letter height and width, because the artwork's face is narrower); the bound values are 85 % of their first size (2026-11-28, owner request), and the navy rules are drawn 50 % lighter and 20 % thinner, Palatino Linotype for "Matthew 28:19" (lining figures). On a server without them DevExpress substitutes a default font. A DevExpress label has no letter spacing.

**Changing the design.** Move, restyle or retype the captions, sentences and rules in the Visual Studio designer. To change a picture, replace its `ImageSource` (a transparent PNG); to change the frame, replace the watermark image (report Watermark > Image) with another 1536 × 1024 px picture without captions or rules.

## 4. How the backend works

The certificate is served by the DevExpress viewer endpoint `DXXRDV` with the report URL `BaptismCertificate?id={entry id}&template={code}` (`template` picks the Standard, Classic or Modern layout, a missing or unknown code the Standard one: `Doc/Backend/SacramentCertificates.md` section 4); there is no controller action. Code under `Source/Backend/src/Report`:

1. **Viewer store** (`API/Services/ViewerLayoutStore.cs`, `case PrintCatalog.BaptismCertificate`): reads `id` (`PrintCatalog.IdParameter`) with `ConversionHelper.ToInt32` (missing or not a number gives 0) into `BaptismCertificateReportQueryDTO` (it inherits `Id` from `CertificateReportQueryDTO` and adds nothing; a type of its own so this certificate keeps its own validator and message), runs `BaptismCertificateReportQueryDTOValidator` (`Id` > 0, else "The Baptism Entry Is Not Valid."), calls the service, throws `FaultException` with the API message on any non-200 outcome and binds the one-row list as `DataSource`.
2. **Service** (`ReportService.GetBaptismCertificateReportAsync`; the user always from `UserContextData`): 401 when there is no user; **403 when the token has no `ParishId`** (a Parish token is required) or when the role's right on Parish feature 79 is 0, checked before the entry is read and logged as a warning (`BaptismCertificateReportDenied`); 404 "No Record Found." when the entry is not found; 200 with a list of one `BaptismCertificateReportResult` and "Data Retrieved Successfully.", after `CertificateImageService.AttachImagesAsync` read the parish logo and the parish priest's signature (a named file that is missing or unreadable is logged and left out, never an error); 500 on an exception, logged (`GetBaptismCertificateReportFailed`).
3. **Repository** (`ReportRepository`):
   - `GetParishAccessRightAsync(featureId)`: `Parish.usp_ModuleRight_GetAccess` with `@ParishId`, `@UserId`, `@RoleId` from the token and `@FeatureId` = `ParishFeature.BaptismReport` (79); `ExecuteScalar`.
   - `GetBaptismCertificateAsync(id)`: `Parish.usp_Baptism_Manage` with `@ActionId` `(int)DefaultNumber.Seven`, `@ParishId`, `@UserId`, `@RoleId` (the procedure limits the entry to the token's parish, and a role-10 parishioner to the own family; since script 849 to the own entries unless the parishioner is the head of the family) and `@Id`; result set 1 is the entry, result set 2 the parish header (read as a `CertificateBaseResult`), whose `ParishName`, `AddressLine1`, `AddressLine2`, `City`, `ZipCode`, `DioceseName`, `PastorName`, `LogoFileName` and `PastorSignatureFileName` are copied onto the entry; null when there is no entry.
4. **Data-layer names:** `StoredProcedure.ParishModuleRightGetAccess`, `StoredProcedure.BaptismManage`, `Params.Report.ParishId` and `Params.Report.Id`, `ParishFeature.BaptismReport` in `Constants/ParishFeature.cs` (was `ReportLimits.cs` until 2026-11-30).
5. **Tests:** `ReportServiceTests` (the outcomes above, the pictures attached), `CertificateImageServiceTests` and `SharedFileReaderTests` (the pictures and the read-only DPCommon portal folder), `ViewerLayoutStoreTests` (the report found, the id parsed and refused, the row bound, a service refusal shown), `LayoutFactoryTests` (the three layouts by `template`), `BaptismCertificateReportQueryDTOValidatorTests`, `DesignerDataTypeProviderTests`.

**Open, for the owner:** the right is checked on feature 79, Baptism Report (the page the certificate is opened from); feature 9, Baptism (the register's right), is the alternative if the owner prefers it. (The Report Portal item question lapsed: the portal was removed on 2026-11-30.) The certificate has not yet been run against a database.

## 5. Run it

```powershell
# Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile https
dotnet run --project src/Services/Parish/CatholicConnect.Parish.API --launch-profile https
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile https
# Source/Frontend/parish
npm run dev     # sign in to a parish, Reports > Baptism, click the certificate icon of a row
```

The committed Development `ConnString` of the Report API is the Parish API's value (database `optionccom_parish`), so no user secret is needed in Development (`.claude/architecture/Report/backend.md` section 5).

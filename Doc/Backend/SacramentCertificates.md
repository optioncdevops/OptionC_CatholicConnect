# Confirmation, First Holy Communion and Holy Matrimony Certificates (DevExpress) - design and backend

Three DevExpress designer reports of the **Report** service (`Source/Backend/src/Report`), built the same way as the Baptism Certificate (`Doc/Backend/BaptismCertificate.md`, which this page does not repeat). The Parish app opens each from its sacramental report page: each row has a certificate icon (Generate Certificate) that opens the certificate page, which shows the report in the DevExpress viewer (preview, print, export to PDF).

| Report (`PrintCatalog`) | Title | Opened from (Parish app) | Certificate page | Right checked | Data (ActionId 7) |
|---|---|---|---|---|---|
| `ConfirmationCertificate` | Confirmation Certificate | Confirmation Report `/confirmation-report` (feature 81), icon `ibtnConfirmationCertificate` | `/confirmation-report-certificate` | `ParishFeature.ConfirmationReport` (81) | `Parish.usp_Confirmation_Manage` |
| `HolyCommunionCertificate` (was `EucharistCertificate` until 2026-11-30) | First Holy Communion Certificate | Holy Eucharist Report `/eucharist-report` (80), icon `ibtnHolyCommunionCertificate` | `/holy-communion-report-certificate` | `ParishFeature.EucharistReport` (80) | `Parish.usp_Eucharist_Manage` |
| `MatrimonyCertificate` | Holy Matrimony Certificate | Matrimony Report `/matrimony-report` (82), icon `ibtnMatrimonyCertificate` | `/matrimony-report-certificate` | `ParishFeature.MatrimonyReport` (82) | `Parish.usp_Matrimony_Manage` |

## 1. What is done

| Part | Files | State |
|---|---|---|
| Database | none | **No script needed.** ActionId 7 of `Parish.usp_Confirmation_Manage`, `usp_Eucharist_Manage` and `usp_Matrimony_Manage` (current text in `Source/Database/2.Script/510_Parish_Sacrament_SearchAllColumns.sql`) already returns the entry (result set 1) and the parish header (result set 2); `Parish.usp_ModuleRight_GetAccess` (`055_Parish_Authentication.sql`) gives the role's right. The Report service reuses existing procedures of the owning service (owner decision) |
| Report design | `Reports/SacramentCertificates/{Confirmation,HolyCommunion,Matrimony}/{X}CertificateReport.cs`, `.Designer.cs`, `.resx` (the artwork; namespaces `CatholicConnect.Report.API.Reports.SacramentCertificates.{X}`) | Built: A4 portrait; only the artwork that cannot be drawn is an image (the frame as the watermark, the title, the Notations frame and the ribbons as pictures), every caption, sentence, rule, divider and the seal is a report control, every field bound (section 3). Rendered by DevExpress on the trial licence; the strict build on a licensed machine is open (section 5) |
| Data source types | `CatholicConnect.Report.Infrastructure/Models/Output/Report/CertificateBaseResult.cs` (`CertificateBaseResult`, `CertificatePersonResult`, shared with the Baptism Certificate), `ConfirmationCertificateReportResult.cs`, `HolyCommunionCertificateReportResult.cs`, `MatrimonyCertificateReportResult.cs` | Done |
| Input and validator | `Models/Input/Report/CertificateReportQueryDTO.cs` (`Id`; `BaptismCertificateReportQueryDTO` inherits it), `API/Validators/Report/CertificateReportQueryDTOValidator.cs` | Done |
| Data source registration | `PrintCatalog` (three names, `IdParameter`), `LayoutFactory`, `DesignerDataTypeProvider` (the three types), `TrustedDataTypeRegistry` (the three types and the two bases), `GlobalUsings.cs` | Done |
| Frontend (`parish` app) | the row icon on the three report pages, `ConfirmationCertificateReportPage`, `HolyCommunionCertificateReportPage`, `MatrimonyCertificateReportPage` (each renders the shared certificate page `partials/CertificateView.tsx`, which the Baptism Certificate uses too), `REPORT_PATHS` and `REPORT_VIEWER` entries, `toCertificateReportUrl(reportName, id, template)` (the parish's layout code, since 2026-11-30, section 4) | Done, `npm run check` passes |
| Data flow (repository, service, viewer store, tests) | section 4 | Code done; the Report API tests (57) and Application tests (24) pass on the trial licence (2026-11-30, after the Diocese List and Report Portal were removed; section 5) |

## 2. Data source mapping

Each report's `ObjectDataSource` (`objectDataSource1`) is of its own type (the field list the Visual Studio designer shows); at run time `ViewerLayoutStore` replaces it with a one-row list of that type.

| Property | Class | Comes from (ActionId 7) |
|---|---|---|
| `Id`, `Code`, `Place`, `MinisterName`, `BookNumber`, `BookPage`, `EntryNumber`, `Notations` | `CertificateBaseResult` (all three) | result set 1, the register entry |
| `ParishName`, `AddressLine1`, `AddressLine2`, `City`, `ZipCode`, `DioceseName`, `PastorName` | `CertificateBaseResult` (all three) | result set 2, `dbo.Parish` + `dbo.Diocese` + pastor's `dbo.UserDetails`, read as a `CertificateBaseResult` and copied onto the entry by the repository |
| `FirstName`, `MiddleName`, `LastName`, `FatherName`, `MotherName` | `CertificatePersonResult` (Confirmation, First Holy Communion) | result set 1 |
| `ConfirmationName`, `ConfirmationDate`, `SponsorName` | `ConfirmationCertificateReportResult` | result set 1, `Parish.Confirmation` |
| `EucharistDate`, `ReconciliationDate` (nullable) | `HolyCommunionCertificateReportResult` | result set 1, `Parish.Eucharist` |
| `GroomFirstName`, `GroomMiddleName`, `GroomLastName`, `GroomDateOfBirth`, `GroomFatherName`, `GroomMotherName`, the same six for the bride, `MarriageDate`, `FirstWitnessName`, `SecondWitnessName` | `MatrimonyCertificateReportResult` (derives from `CertificateBaseResult` only) | result set 1, `Parish.Matrimony` |

The other columns of result set 1 (member code, family, remarks; for the Confirmation the member's baptism) are not read.

## 3. Field mapping (designer controls)

**Common to the three** (all bindings are `BeforePrint` expressions; every control is an `XRLabel`, Georgia, navy (14,26,72), `TextFitMode.ShrinkOnly` with `CanGrow = false` (DevExpress ignores `TextFitMode` while `CanGrow` is on, and a long value is then cut instead of shrunk), no word wrap, aligned `BottomCenter` unless noted, placed so the baseline sits on the printed line):

| Field | Binding |
|---|---|
| Parish Name | `[ParishName]` (Bold) |
| Parish Address | `AddressLine1, AddressLine2, City - ZipCode` (each part left out when empty) |
| Diocese | `[DioceseName]` |
| a sacrament date | ordinal day + `FormatString('{0:MMMM yyyy}', ...)`, for example "12th May 2019" (st, nd, rd, th; 11-13 th) |
| Place | `Iif(IsNullOrEmpty([Place]), [ParishName], [Place])` |
| Minister | `[MinisterName]` |
| Notations | two labels, `lblNotations` and `lblNotationsContinued` (`BottomLeft`, Italic): when the text is longer than 86 characters (82 on the First Holy Communion) it is split at the first space from character 72 (68), the rest on the second line |
| Book No., Page No., Entry No. | `[BookNumber]`, `[BookPage]`, `[EntryNumber]` |
| Certificate No. | `[Code]` (the register code) |
| Date Of Issue | `FormatString('{0:dd MMM yyyy}', Today())` |
| Pastor's Name | `[PastorName]` |
| Signature Of Pastor, Parish Seal | not bound: left for the pastor's own signature and the parish stamp |

The font size of each field follows the space the artwork leaves between the printed caption and its line (8 to 17 pt).

**Sizes (2026-11-28, owner request: captions a little bold and larger, values smaller, rules lighter).** The bound values above 11.5 pt are 85 % of their first size; the smaller ones (the tight lines) kept theirs. Values (pt; Bold Italic unless noted):

- **Confirmation:** `lblParishName` 20 Bold (14.5 until 2026-11-30), `lblParishAddress` and `lblDioceseName` 10, `lblFullName` 12 Bold, `lblFatherName` / `lblMotherName` 10.5, `lblConfirmationDate`, `lblMinisterName`, `lblConfirmationName`, `lblSponsorName` 11, `lblPlace` 10.5, notations 11 Italic, book reference, certificate number and date of issue 11, `lblPastorName` 11.
- **First Holy Communion:** `lblParishName` 18 Bold (11 until 2026-11-30), `lblParishAddress` and `lblDioceseName` 11, `lblFullName` 10.5 Bold, `lblFatherName` / `lblMotherName` 10.5, `lblReconciliationDate` 11 (empty when none was entered), `lblHolyCommunionDate` 10 (bound to `EucharistDate`), `lblPlace` and `lblMinisterName` 11, notations 11 Italic, book reference, certificate number and date of issue 11, `lblPastorName` 11 (`BottomLeft`).
- **Holy Matrimony:** `lblParishName` 18 Bold (12.5 until 2026-11-30), `lblParishAddress` and `lblDioceseName` 10, `lblGroomName` / `lblBrideName` 12 Bold, the dates of birth (`TextFormatString` `{0:d MMMM yyyy}`, empty when null) and parents 10.5, `lblMarriageDate` and `lblPlace` 9, `lblMinisterName` 8 (the artwork leaves only 15-17 px there), `lblFirstWitnessName` / `lblSecondWitnessName` 11, notations 11 Italic, book reference, certificate number and date of issue 11, `lblPastorName` 11 (`BottomLeft`).

The captions (`lblCaption*`) are Bold and 15 % larger than the artwork's lettering (about 9 to 11.5 pt); the banner words (NOTATIONS, GROOM, BRIDE) keep their artwork size.

**Captions only where needed (2026-11-30, owner request, after the owner's sample Confirmation certificate).** A value that the sentence or its place already explains carries no caption: the parish header (name, address, diocese), and the values inside "This is to certify that … child of … and … on … at …". Removed from Confirmation: PARISH NAME, PARISH ADDRESS, DIOCESE, FULL NAME, FATHER'S NAME, MOTHER'S NAME, DATE OF CONFIRMATION, PLACE OF CONFIRMATION. From First Holy Communion: the same parish and name captions, DATE OF FIRST RECONCILIATION, DATE OF FIRST HOLY COMMUNION, PLACE OF FIRST HOLY COMMUNION. From Holy Matrimony: the parish captions, GROOM'S FULL NAME and BRIDE'S FULL NAME (the GROOM / BRIDE banners name the columns), DATE OF MARRIAGE, PLACE OF MARRIAGE. Kept, because the value means nothing without them: MINISTER, CONFIRMATION NAME, SPONSOR, WITNESS 1 / 2, the Matrimony column captions (DATE OF BIRTH, FATHER'S NAME, MOTHER'S NAME), NOTATIONS, BOOK / PAGE / ENTRY / CERTIFICATE NO., DATE OF ISSUE, the seal words, SIGNATURE OF PASTOR and PASTOR'S NAME. The Baptism Certificate is a label-and-value grid ("Date of Baptism:", "Godfather:"), so its captions all stay. The dark rules are drawn 50 % lighter (mixed with the parchment) and 20 % thinner than the artwork's; the gold rules and dividers keep their colour.

**Seal and header (2026-11-30, owner request).** The parish seal is removed from every certificate and its place left blank for the parish stamp: on Confirmation, First Holy Communion and Holy Matrimony the circle `shpParishSeal` and its captions `lblCaptionSealParish` / `lblCaptionSealSeal` were deleted; on Baptism the seal was painted out of the watermark and `picSealParish` and `lblSealCity` deleted (`BaptismCertificate.md`). Header of Confirmation, First Holy Communion and Holy Matrimony: the parish name `lblParishName` is larger (Confirmation Georgia 20 pt Bold, was 14.5; First Holy Communion 18, was 11; Holy Matrimony 18, was 12.5), 600 wide, centred at the same place with the same bottom edge (it grows upward into the empty parchment below the top artwork), and the rules under the parish name, address and diocese (`linParishName`, `linParishAddress`, `linDiocese`) were deleted; the gold divider between address and diocese stays.

**Artwork: only what cannot be drawn is an image (2026-11-28, owner request).** The user's artwork (1055 × 1491 px) was split. Images:

- the **watermark** (`Watermark.ImageSource`, a 1055 × 1491 px JPEG, quality 90, base64 in the `.resx` string `$this.Watermark.ImageSource`; `ImageViewMode.Zoom`, `ImageAlign.TopCenter`, `ShowBehind`): the parchment, the frame with its corner ornaments and the top emblem (dove and flames; chalice, host, wheat and grapes; cross over the rings), with every caption, sentence, rule, divider and the seal removed;
- `XRPictureBox` controls (transparent PNGs, `Sizing` `StretchImage`, base64 in the `.resx` as `pic{Name}.ImageSource`): `picTitleArt` (the script title with its ornament: no Windows font draws it), `picNotationsFrame` (the gold Notations frame with its banner), and on the Matrimony `picGroomRibbon`, `picBrideRibbon` and `picCentreCross`. Each picture lies exactly over the parchment it was cut from.

Everything else is a **report control**, so it can be moved or edited in the designer: the captions `lblCaption{Name}` and sentences `lblText{Name}` (`XRLabel`, fixed text, `TextAlignment` `TopCenter`, `TopLeft` for the left-aligned signature captions, no wrap, `CanGrow` false), the rules and dividers `lin{Name}` (`XRLine`, horizontal or `LineDirection.Vertical`, the artwork's colour and thickness), and the seal `shpParishSeal` (`XRShape`, `ShapeEllipse`, gold line, its cream `FillColor` the inside of the original circle) with the words PARISH and SEAL as two labels. The words on the banners (NOTATIONS, GROOM, BRIDE) are labels over their pictures. The bound value labels are unchanged.

**Order of the controls** (`detailBand1.Controls`): the first is drawn on top, so the bound values come first, then the captions and sentences, the lines, the seal, and the pictures last (at the back).

**Fonts** (all ship with Windows, so the Report API server has them): Sitka Text Bold for the captions (Segoe UI Bold for the small captions of the Matrimony, whose artwork uses a sans; its PARISH NAME and the banner words are Sitka Text Bold), Constantia Italic for the sentences, Georgia for the bound values. A DevExpress label has no letter spacing, so the captions are a little narrower than the spaced capitals of the artwork. The page is A4 portrait (827 × 1169 report units) with margins 0. **Position rule:** a control's report units = its artwork pixels × 0.7839 (827 / 1055). Every control was placed from the artwork and checked in a DevExpress render: each lies within 0.5 artwork px of the artwork's own caption, rule or circle.

**Changing the design.** Move, restyle or retype the captions, sentences and rules in the Visual Studio designer. To change a picture, replace its `ImageSource` (a transparent PNG); to change the frame, replace the watermark image with another 1055 × 1491 px picture that has no captions or rules on it.

## 4. How the backend works

The certificates are served by the DevExpress viewer endpoint `DXXRDV` with the report URL `{Report}?id={entry id}` (for example `MatrimonyCertificate?id=7`); there is no controller action. The flow is the Baptism Certificate's (`Doc/Backend/BaptismCertificate.md` section 4), with these names:

1. **Viewer store** (`ViewerLayoutStore`, one `case` per report; its 3rd constructor parameter is `IValidator<CertificateReportQueryDTO>`): reads `id` into a `CertificateReportQueryDTO` (missing or not a number gives 0), runs `CertificateReportQueryDTOValidator` (`Id` > 0, else "The Certificate Entry Is Not Valid.", `ReportMessages.CertificateEntryInvalid`), calls the service, throws `FaultException` with the API message on any non-200 outcome and binds the one-row list.
2. **Service** (`ReportService.GetConfirmationCertificateReportAsync`, `GetHolyCommunionCertificateReportAsync`, `GetMatrimonyCertificateReportAsync`): 401 without a user; 403 when the token has no `ParishId` or the role's right on the feature of the table above is 0, checked before the entry is read and logged (`ConfirmationCertificateReportDenied`, `HolyCommunionCertificateReportDenied`, `MatrimonyCertificateReportDenied`; the failures `Get{X}CertificateReportFailed`); 404 "No Record Found."; 200 with one row; 500 on an exception, logged (`Get{X}CertificateReportFailed`).
3. **Repository** (`ReportRepository.GetConfirmationCertificateAsync`, `GetHolyCommunionCertificateAsync`, `GetMatrimonyCertificateAsync(id)`): the procedure with `@ActionId` `(int)DefaultNumber.Seven`, `@ParishId`, `@UserId`, `@RoleId` from the token and `@Id`. The procedure limits the entry to the token's parish and a role-10 parishioner to the own family (for a marriage: the groom or the bride of the own family). Result set 2 is read as a `CertificateBaseResult` and its header copied onto the entry; null when there is no entry.
4. **Data-layer names:** `StoredProcedure.ConfirmationManage`, `EucharistManage` (the Parish procedure keeps its name), `MatrimonyManage`; `ParishFeature.EucharistReport`, `ConfirmationReport`, `MatrimonyReport` in `Constants/ParishFeature.cs` (was `ReportLimits.cs` until 2026-11-30); `Params.Report.ParishId` and `Params.Report.Id`.
5. **Tests:** `ReportServiceTests` (the outcomes above for the three), `ViewerLayoutStoreTests` (the report found, the id parsed and refused, a service refusal shown), `CertificateReportQueryDTOValidatorTests`, `DesignerDataTypeProviderTests`.

**How a parish picks the layout (2026-11-30; the Parish side is built, the Report side is pending).** This covers all four certificates, the Baptism Certificate included.

- **Choice:** Administration > Report Settings (`/report-settings`, Parish menu feature 127; Admin and Pastor Read/Write, Staff Read Only by default) shows one tab per sacrament with the templates of that sacrament as image tiles; "Use" on a tile saves the choice at once. The catalogue is `Parish.CertificateTemplate` (Code = the Report API template code; one default per sacrament) and the parish's choice `Parish.ParishCertificateTemplate` (no row = the default), both in Parish script `612_Parish_CertificateTemplate.sql` (not applied yet). Only the four "Standard" layouts exist in the catalogue today, one per sacrament.
- **Custom templates (Parish script `613_Parish_CertificateTemplate_Custom.sql`, not applied yet):** "Add Template" (`/add-certificate-template`) adds a template of the parish for one sacrament: a name (unique per parish and sacrament, at most 100 characters), a description (at most 300) and a required preview image (PNG or JPEG, at most 2 MB, stored in the Parish file folder `Parishes/CertificateTemplates`). It is a row of `Parish.CertificateTemplate` with the parish's `ParishId`, an id above 1000 and the code `Custom{Id}`; only that parish sees it. A custom template can be deleted (after a confirmation); a parish that printed with it falls back to the default. A custom template is a name and a picture only: the Report API has no layout for it (below).
- **Parish API:** `CertificateTemplate/GetCertificateTemplates` and `SaveCertificateTemplate` (feature 127; a template of another sacrament, an inactive one or another parish's custom one is refused with 422 "This Template Is Not Available For The Sacrament."), `GetCertificateTemplateImage`, `SaveCustomCertificateTemplate` (multipart; 409 "A Template With This Name Already Exists For The Sacrament.") and `DeleteCustomCertificateTemplate` (feature 127), and `GetSelectedCertificateTemplates` (any signed-in user, the template codes only), all over `Parish.usp_CertificateTemplate_Manage`. Contract: `.claude/architecture/Parish/endpoints.md`, "Report Settings".
- **Certificate page:** `CertificateView` reads the selected codes each time it opens and adds `&template={Code}` to the report URL (`toCertificateReportUrl(reportName, id, template)`, for example `ConfirmationCertificate?id=7&template=Standard`); when the read fails the URL has no `template` and the standard layout is meant.
- **Report API (pending):** it does not read `template` yet. `LayoutFactory` picks the layout by the name before `?`, so every parish gets the one layout of each certificate whatever it chose, a custom template (`Custom{Id}`) included. Choosing the layout by `template`, a second, "Classic", Baptism layout and a way to print a custom template are open work (section 5).

## 5. Open items

- **Strict build on a licensed machine (open):** on the trial licence (2026-11-28) the Report API builds with `DX1000` as its only warning (kept a warning with `-p:WarningsNotAsErrors=DX1000` on the command line only, never committed), the Report API tests pass (110) and the Report Application tests pass (41); the three certificates were rendered by DevExpress with sample data (one page each, every value on its line, long values shrunk) and the label positions corrected from that render. Left for a machine with the Reporting licence: the strict zero-warning build.
- **Access right (open, owner):** as for the Baptism Certificate, the right is checked on the report feature the certificate is opened from (81 Confirmation Report, 80 Holy Eucharist Report, 82 Matrimony Report); the register features (11 Confirmation, 10 Eucharist, 12 Matrimony) are the alternative if the owner prefers them.
- **Not run against a database:** none of the certificates has been run end to end yet.
- The Report Portal item question no longer applies: the portal was removed on 2026-11-30 (owner request).
- **Layout per parish (open, owner work, 2026-11-30):** the Report API ignores the `template` parameter the certificate pages send (section 4, "How a parish picks the layout"). To do in the Report service: pick the layout by `template` (a missing or unknown code giving the standard layout), add the template codes to `PrintCatalog` and design the "Classic" Baptism layout with its catalogue row in a new Parish script. Custom templates now exist on the Parish side (script 613): their code `Custom{Id}` prints the standard layout until the Report API has a layout for it; how a custom template becomes printable is for the owner. Scripts 612 and 613 are not applied to any database. Tracked in `.claude/architecture/Report/backend.md` section 8.

## 6. Run it

```powershell
# Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile https
dotnet run --project src/Services/Parish/CatholicConnect.Parish.API --launch-profile https
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile https
# Source/Frontend/parish
npm run dev     # sign in to a parish, Reports > Confirmation, Holy Eucharist or Matrimony, click the certificate icon of a row
```

The committed Development `ConnString` of the Report API does not point at the Parish database (`optionccom_parish`), so set the user secret `ConnectionStrings:ConnString` on the Report API project to the Parish Development value first (open item for the owner, `.claude/architecture/Report/backend.md` section 8).

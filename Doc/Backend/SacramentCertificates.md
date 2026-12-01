# Confirmation, First Holy Communion and Holy Matrimony Certificates (DevExpress) - design and backend

Three DevExpress designer reports of the **Report** service (`Source/Backend/src/Report`), built the same way as the Baptism Certificate (`Doc/Backend/BaptismCertificate.md`, which this page does not repeat). Since 2026-11-30 each of the four certificates, Baptism included, also has a Classic and a Modern layout, chosen per parish (sections 4 and 5). The Parish app opens each from its sacramental report page: each row has a certificate icon (Generate Certificate) that opens the certificate page, which shows the report in the DevExpress viewer (preview, print, export to PDF).

| Report (`PrintCatalog`) | Title | Opened from (Parish app) | Certificate page | Right checked | Data (ActionId 7) |
|---|---|---|---|---|---|
| `ConfirmationCertificate` | Confirmation Certificate | Confirmation Report `/confirmation-report` (feature 81), icon `ibtnConfirmationCertificate` | `/confirmation-report-certificate` | `ParishFeature.ConfirmationReport` (81) | `Parish.usp_Confirmation_Manage` |
| `HolyCommunionCertificate` (was `EucharistCertificate` until 2026-11-30) | First Holy Communion Certificate | Holy Eucharist Report `/eucharist-report` (80), icon `ibtnHolyCommunionCertificate` | `/holy-communion-report-certificate` | `ParishFeature.EucharistReport` (80) | `Parish.usp_Eucharist_Manage` |
| `MatrimonyCertificate` | Holy Matrimony Certificate | Matrimony Report `/matrimony-report` (82), icon `ibtnMatrimonyCertificate` | `/matrimony-report-certificate` | `ParishFeature.MatrimonyReport` (82) | `Parish.usp_Matrimony_Manage` |

## 1. What is done

| Part | Files | State |
|---|---|---|
| Database | none | **No script needed.** ActionId 7 of `Parish.usp_Confirmation_Manage`, `usp_Eucharist_Manage` and `usp_Matrimony_Manage` (current text in `Source/Database/2.Script/510_Parish_Sacrament_SearchAllColumns.sql`) already returns the entry (result set 1) and the parish header (result set 2); `Parish.usp_ModuleRight_GetAccess` (`055_Parish_Authentication.sql`) gives the role's right. The Report service reuses existing procedures of the owning service (owner decision) |
| Report design | `Reports/SacramentCertificates/{Confirmation,HolyCommunion,Matrimony}/{X}CertificateReport.cs`, `.Designer.cs`, `.resx` (the artwork; namespaces `CatholicConnect.Report.API.Reports.SacramentCertificates.{X}`) | Built: A4 portrait; only the artwork that cannot be drawn is an image (the frame as the watermark, the title, the Notations frame and the ribbons as pictures), every caption, sentence, rule, divider and the seal is a report control, every field bound (section 3). Rendered by DevExpress on the trial licence; the strict build on a licensed machine is open (section 6) |
| Classic and Modern layouts (all four certificates, Baptism included) | `Reports/SacramentCertificates/{Baptism,HolyCommunion,Confirmation,Matrimony}/{X}{Classic,Modern}CertificateReport.cs`, `.Designer.cs`, `.resx` | Built 2026-11-30, chosen per parish on Report Settings (section 5); rendered on the trial licence |
| Data source types | `CatholicConnect.Report.Infrastructure/Models/Output/Report/CertificateBaseResult.cs` (`CertificateBaseResult`, `CertificatePersonResult`, shared with the Baptism Certificate), `ConfirmationCertificateReportResult.cs`, `HolyCommunionCertificateReportResult.cs`, `MatrimonyCertificateReportResult.cs` | Done |
| Input and validator | `Models/Input/Report/CertificateReportQueryDTO.cs` (`Id`; `BaptismCertificateReportQueryDTO` inherits it), `API/Validators/Report/CertificateReportQueryDTOValidator.cs` | Done |
| Data source registration | `PrintCatalog` (three names, `IdParameter`; since 2026-11-30 `TemplateParameter` and the template codes `StandardTemplate`, `ClassicTemplate`, `ModernTemplate`), `LayoutFactory` (the report name and the `template` parameter, section 4), `DesignerDataTypeProvider` (the three types), `TrustedDataTypeRegistry` (the three types and the two bases), `GlobalUsings.cs` | Done |
| Frontend (`parish` app) | the row icon on the three report pages, `ConfirmationCertificateReportPage`, `HolyCommunionCertificateReportPage`, `MatrimonyCertificateReportPage` (each renders the shared certificate page `partials/CertificateView.tsx`, which the Baptism Certificate uses too), `REPORT_PATHS` and `REPORT_VIEWER` entries, `toCertificateReportUrl(reportName, id, template)` (the parish's layout code, since 2026-11-30, section 4) | Done, `npm run check` passes |
| Data flow (repository, service, viewer store, tests) | section 4 | Code done; the Report API tests (90) and Application tests (24) pass on the trial licence (2026-11-30, with the certificate templates; 57 API tests before them; section 6) |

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

The certificates are served by the DevExpress viewer endpoint `DXXRDV` with the report URL `{Report}?id={entry id}&template={code}` (for example `MatrimonyCertificate?id=7&template=Modern`; `template` chooses the layout, below); there is no controller action. The flow is the Baptism Certificate's (`Doc/Backend/BaptismCertificate.md` section 4), with these names:

1. **Viewer store** (`ViewerLayoutStore`, one `case` per report; its 3rd constructor parameter is `IValidator<CertificateReportQueryDTO>`): reads `id` into a `CertificateReportQueryDTO` (missing or not a number gives 0), runs `CertificateReportQueryDTOValidator` (`Id` > 0, else "The Certificate Entry Is Not Valid.", `ReportMessages.CertificateEntryInvalid`), calls the service, throws `FaultException` with the API message on any non-200 outcome and binds the one-row list.
2. **Service** (`ReportService.GetConfirmationCertificateReportAsync`, `GetHolyCommunionCertificateReportAsync`, `GetMatrimonyCertificateReportAsync`): 401 without a user; 403 when the token has no `ParishId` or the role's right on the feature of the table above is 0, checked before the entry is read and logged (`ConfirmationCertificateReportDenied`, `HolyCommunionCertificateReportDenied`, `MatrimonyCertificateReportDenied`; the failures `Get{X}CertificateReportFailed`); 404 "No Record Found."; 200 with one row; 500 on an exception, logged (`Get{X}CertificateReportFailed`).
3. **Repository** (`ReportRepository.GetConfirmationCertificateAsync`, `GetHolyCommunionCertificateAsync`, `GetMatrimonyCertificateAsync(id)`): the procedure with `@ActionId` `(int)DefaultNumber.Seven`, `@ParishId`, `@UserId`, `@RoleId` from the token and `@Id`. The procedure limits the entry to the token's parish and a role-10 parishioner to the own family (for a marriage: the groom or the bride of the own family). Result set 2 is read as a `CertificateBaseResult` and its header copied onto the entry; null when there is no entry.
4. **Data-layer names:** `StoredProcedure.ConfirmationManage`, `EucharistManage` (the Parish procedure keeps its name), `MatrimonyManage`; `ParishFeature.EucharistReport`, `ConfirmationReport`, `MatrimonyReport` in `Constants/ParishFeature.cs` (was `ReportLimits.cs` until 2026-11-30); `Params.Report.ParishId` and `Params.Report.Id`.
5. **Tests:** `ReportServiceTests` (the outcomes above for the three), `ViewerLayoutStoreTests` (the report found, with and without `template`, the layout of the template, the id parsed and refused, a service refusal shown), `LayoutFactoryTests` (each certificate in each template, an unknown code, an unknown name), `CertificateReportQueryDTOValidatorTests`, `DesignerDataTypeProviderTests`.

**How a parish picks the layout (2026-11-30; built, the Parish side and the Report side).** This covers all four certificates, the Baptism Certificate included.

- **Choice:** Administration > Report Settings (`/report-settings`, Parish menu feature 127; Admin and Pastor Read/Write, Staff Read Only by default) shows one card per sacrament with the layouts of that sacrament as picture cards: the preview picture of each layout with its name and description, chosen by a click on the card (since 2026-12-01, no radio buttons; shared `FormImageChoiceGroup`, `.claude/architecture/Parish/pages.md`). The catalogue is `Parish.CertificateTemplate` (Code = the Report API template code; one default per sacrament) and the parish's choice `Parish.ParishCertificateTemplate` (no row = the default), from Parish script `612_Parish_CertificateTemplate.sql` (the tables, the procedure and the four "Standard" rows) and `617_Parish_CertificateTemplate_ClassicModern.sql` (the "Classic" and "Modern" rows, Id 5 to 12), both applied to the development database `optionccom_parish` on 2026-11-30. Each sacrament has three layouts: Standard (the default), Classic and Modern (section 5).
- **Parish API:** `CertificateTemplate/GetCertificateTemplates` and `SaveCertificateTemplate` (feature 127; a template of another sacrament or an inactive one is refused with 422 "This Template Is Not Available For The Sacrament.") and `GetSelectedCertificateTemplates` (any signed-in user, the template codes only), all over `Parish.usp_CertificateTemplate_Manage`. Contract: `.claude/architecture/Parish/endpoints.md`, "Report Settings".
- **Certificate page:** `CertificateView` reads the selected codes each time it opens and adds `&template={Code}` to the report URL (`toCertificateReportUrl(reportName, id, template)`, for example `ConfirmationCertificate?id=7&template=Standard`); when the read fails the URL has no `template` and the standard layout is meant.
- **Report API:** `ViewerLayoutStore.IsValidUrl` and `GetData` pass the whole report URL to `LayoutFactory.GetReport(url)`: the name before `?` picks the certificate and the `template` parameter (`PrintCatalog.TemplateParameter`) its layout, `Standard`, `Classic` or `Modern` (`PrintCatalog.StandardTemplate`, `ClassicTemplate`, `ModernTemplate`). A missing or unknown code (the match is exact and case-sensitive, so `classic` is unknown) gives the Standard layout, so a parish without a choice, or with a code the Report API does not know, still prints; an unknown report name gives null ("The Report Was Not Found."). `AfterGetDataAsync` is unchanged: every layout of a certificate gets the same data, validator and access check.

## 5. Classic and Modern layouts (2026-11-30, owner request)

Beside the Standard layout (sections 1 to 3; the Baptism one in `BaptismCertificate.md`), each of the four certificates has a **Classic** and a **Modern** layout, designed from the owner's pictures. Each is a designer report with `.cs`, `.Designer.cs` and `.resx` in `Reports/SacramentCertificates/{Baptism,HolyCommunion,Confirmation,Matrimony}/`, over the same data source type as the Standard layout of its certificate (section 2), A4 portrait, margins 0. A parish chooses one on Report Settings (section 4); the code is the template code of `Parish.CertificateTemplate` (Parish script `617_Parish_CertificateTemplate_ClassicModern.sql`).

| Report class | `DisplayName` | Template | Artwork in the watermark | `XRPictureBox` pictures |
|---|---|---|---|---|
| `BaptismClassicCertificateReport` | Baptism Certificate - Classic | Classic | black-and-white ornate frame, shell emblem, font with candles and lilies | `picTitleArt`, `picNotationsFrame` |
| `BaptismModernCertificateReport` | Baptism Certificate - Modern | Modern | red frame, dove and flame | `picTitleArt` |
| `HolyCommunionClassicCertificateReport` | First Holy Communion Certificate - Classic | Classic | black-and-white ornate frame, chalice with host, wheat and grapes, cross at the foot, round cross-and-laurel seal ornament | `picTopFleuron`, `picTitleArt`, `picTitleFleuron`, `picOfficiatedFleuron`, `picNotationsFrame` |
| `HolyCommunionModernCertificateReport` | First Holy Communion Certificate - Modern | Modern | red frame, golden chalice with host, wheat and grapes | `picTitleArt` |
| `ConfirmationClassicCertificateReport` | Confirmation Certificate - Classic | Classic | the Matrimony Classic frame, the dove with the flame redrawn in black ink | `picTitleArt` (CERTIFICATE OF), `picTitleOrnament`, `picSealOrnament` (cross in laurel), `picNotationsFrame` |
| `ConfirmationModernCertificateReport` | Confirmation Certificate - Modern | Modern | red frame, dove with the flame | `picTitleArt` |
| `MatrimonyClassicCertificateReport` | Holy Matrimony Certificate - Classic | Classic | black ornate frame, cross with rings and lilies, round seal ornament | `picTitleArt`, `picNotationsFrame` |
| `MatrimonyModernCertificateReport` | Holy Matrimony Certificate - Modern | Modern | red frame, golden rings and cross with rays and red waves | `picTitleArt` |

**Pictures and controls.** The owner's rule holds (section 3, "Artwork"): only artwork that cannot be drawn is an image. The watermark JPEG is the frame and the emblem; the `XRPictureBox` PNGs are the spaced title lettering (a label has no letter spacing), the engraved ornaments of the Classic family (fleurons, title flourish, the Confirmation seal ornament) and the ornate Classic Notations frames. Every caption, sentence, rule, divider, banner pill (`XRShape` rounded rectangle: the Modern NOTATIONS banner `shpNotationsBanner`, the Matrimony GROOM / BRIDE banners `shpGroomBanner`, `shpBrideBanner`; the word on each is a label) and seal circle is a report control. The order of the controls, the shrink-to-fit labels and the position rule are those of section 3.

**The two families.**

- **Classic:** black-and-white engraved frame and emblem, an italic fill-in sentence ("This is to certify that ..."). Baptism (shell), First Holy Communion (chalice), Matrimony (cross and rings) follow the owner's pictures. **Confirmation Classic had no picture:** it was designed in the Classic family, with the Matrimony Classic frame, the dove redrawn in black ink, "CONFIRMATION" as a Palatino Linotype Bold label, and the cross-in-laurel seal ornament.
- **Modern:** red frame and coloured emblem, every value on its own captioned line. Baptism (dove and flame), First Holy Communion (golden chalice), Matrimony (rings, with GROOM and BRIDE columns), and Confirmation, from the owner's filled St. Patrick sample with its sample values, seal and signature removed.

**Fonts** (all ship with Windows): Classic sentences Constantia Italic (Sitka Text Italic on the Matrimony), captions Sitka Text Bold or Constantia Bold, values Georgia in navy (14,26,72); Modern captions Segoe UI, values Georgia, or Sitka Text where Georgia's descending (old-style) digits looked wrong.

**Bindings** (the expressions of section 3 unless noted):

- **Parish header:** only Confirmation Modern prints it, `Upper([ParishName])`, the address and the diocese; no other Classic or Modern layout prints the parish name (the place still falls back to it, `Iif(IsNullOrEmpty([Place]), [ParishName], [Place])`).
- **Confirmation Modern notations:** when Notations is empty the two lines print "Confirmed and sealed with the Gift of the Holy Spirit" / "according to the Rite of the Roman Catholic Church."
- **Modern Baptism sponsors:** Sponsor(s) is the godfather and the godmother joined with " and " (either alone when the other is empty).
- **Classic Baptism:** no parish name, date of issue or signature, as in the owner's picture.
- **Seal:** Modern Baptism and Modern Confirmation have an empty red circle (`shpParishSeal`, `XRShape`) for the parish stamp; Classic First Holy Communion, Matrimony and Confirmation keep the decorative round seal ornament (in the watermark, a picture on Confirmation). The other layouts have no seal.
- **Signature lines** are blank, for the pastor's own signature.

**Rendering.** The eight were rendered with sample data by DevExpress on the trial licence of the build machine (a red evaluation banner at the foot); the same renders, 480 px wide, are the preview pictures of Report Settings (`.claude/architecture/Parish/pages.md`). The strict build and the renders without the banner need a licensed machine (section 6).

## 6. Open items

- **Strict build on a licensed machine (open):** on the trial licence (2026-11-28) the Report API builds with `DX1000` as its only warning (kept a warning with `-p:WarningsNotAsErrors=DX1000` on the command line only, never committed), the Report API tests pass (110) and the Report Application tests pass (41); the three certificates were rendered by DevExpress with sample data (one page each, every value on its line, long values shrunk) and the label positions corrected from that render. Left for a machine with the Reporting licence: the strict zero-warning build.
- **Access right (open, owner):** as for the Baptism Certificate, the right is checked on the report feature the certificate is opened from (81 Confirmation Report, 80 Holy Eucharist Report, 82 Matrimony Report); the register features (11 Confirmation, 10 Eucharist, 12 Matrimony) are the alternative if the owner prefers them.
- **Not run against a database:** none of the certificates has been run end to end yet.
- The Report Portal item question no longer applies: the portal was removed on 2026-11-30 (owner request).
- **Layout per parish: settled (built 2026-11-30).** The Report API picks the layout by the `template` parameter the certificate pages send, a missing or unknown code giving the Standard layout (section 4, "How a parish picks the layout"); `PrintCatalog` holds the template codes; the Classic and Modern layouts of all four certificates are built (section 5) with their catalogue rows in Parish script 617. Scripts 612 and 617 are applied to the development database `optionccom_parish`, not to Pilot, Staging or Live. Tracked in `.claude/architecture/Report/backend.md` section 8.
- **Classic and Modern on a licensed machine (open):** the eight layouts were rendered on the trial licence only (2026-11-30, Report API tests 90, Application tests 24, run with `-p:WarningsNotAsErrors=DX1000` on the command line); the strict build, as in the first item, and new preview pictures for Report Settings without the evaluation banner (`Source/Frontend/parish/src/modules/administration/report-settings/assets/`) are left for a machine with the Reporting licence.

## 7. Run it

```powershell
# Source/Backend
dotnet run --project src/Report/CatholicConnect.Report.API --launch-profile https
dotnet run --project src/Services/Parish/CatholicConnect.Parish.API --launch-profile https
dotnet run --project src/Gateway/CatholicConnect.Gateway --launch-profile https
# Source/Frontend/parish
npm run dev     # sign in to a parish, Reports > Confirmation, Holy Eucharist or Matrimony, click the certificate icon of a row
```

The committed Development `ConnString` of the Report API is the Parish API's value (database `optionccom_parish`), so no user secret is needed in Development (`.claude/architecture/Report/backend.md` section 5). To see a layout other than Standard, choose it on Administration > Report Settings first.

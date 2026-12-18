# Report - Data flow

> **Scope:** the Report service (API 5088, gateway `/report`, code `Source/Backend/src/Report`, own solution `CatholicConnect_Report.slnx`, self-contained `Common/` copies): which reports exist, who calls them, what data each one reads, and which files they need. Companion notes: `backend.md`, `database.md`, `frontend.md` in this folder. Where notes and code disagree the code wins. The service has no tables of its own and writes nothing except one-time-ticket claims in the Parish procedure (chain R4).

## 1. How to read this file

- **Chain** = `Page (route, button) -> endpoint -> procedure -> data -> rendered where`.
- Legend: `usp_X n` = the procedure with `@ActionId = n`; "feature N" = a `ModuleRight` feature id checked through `*.usp_ModuleRight_GetAccess`.
- The service is a DevExpress document host: the viewer endpoint is `DXXRDV`, the designer endpoint `DXXRD` (`CertificateDesignerController`); constants in `Source/Backend/src/Report/CatholicConnect.Report.API/Reports/PrintCatalog.cs` (report names, query parameters `id`, `template`, `ticket`, template names Standard / Classic / Modern, prefix `Custom{Id}`).
- It calls ONLY existing Parish and Diocese stored procedures; there is no Report schema.
- Token: JWT audiences Acutis and `CatholicConnect.Clients` (AdditionalAudiences); the Acutis audience is still accepted (open item).

## 2. Core entities and owners

| Report / entity | Printed from | Callers (page) | Procedure / ActionId (feature) | Data it reads | Notes |
|---|---|---|---|---|---|
| **Baptism Certificate** (`BaptismCertificate`) | Parish `Baptism` record | Parish `/baptism-report-certificate`, opened from the Baptism Report page | `Parish.usp_Baptism_Manage` 7; access `Parish.usp_ModuleRight_GetAccess` feature 79 | baptism fields, parish name and logo, pastor name and signature (`dbo.UserDetails.SignatureFileName`; Parish script 695 adds `PastorSignatureFileName` to result set 2 of ActionId 7) | the only certificate run end to end against a database |
| **Holy Communion Certificate** | Parish `Eucharist` record | Parish `/holy-communion-report-certificate` | `usp_Eucharist_Manage` 7; feature 80 | same pattern | unverified against a database |
| **Confirmation Certificate** | Parish `Confirmation` record | Parish `/confirmation-report-certificate` | `usp_Confirmation_Manage` 7; feature 81 | same pattern | unverified against a database |
| **Matrimony Certificate** | Parish `Matrimony` record | Parish `/matrimony-report-certificate` | `usp_Matrimony_Manage` 7; feature 82 | both spouses, witnesses, parish, pastor | unverified against a database |
| **Template (Standard, Classic, Modern, `Custom{Id}`)** | 12 built-in layouts under `Reports/SacramentCertificates/{Baptism,Confirmation,HolyCommunion,Matrimony}`; custom layouts per parish in `Parish.CertificateTemplate` (Parish scripts 612, 627, 642, 673, 925) | template select on the certificate pages (`CertificateTemplate/GetCertificateTemplateOptions`, Parish API) | `Parish.usp_CertificateTemplate_Manage` 5 / 6 (get / save layout); Diocese `Diocese.usp_CertificateTemplate_Manage` 3 / 4 (script 925) | layout XML | `LayoutFactory` picks built-in or custom |
| **Designer** (`DXXRD`) | one layout per certificate type | Parish `/report-settings-designer` (feature 127); Diocese `report-settings` page (Diocese feature 76, `Diocese.usp_ModuleRight_GetAccess`, script 925 applied to dev 2026-12-15 only) | the two `CertificateTemplate_Manage` procedures above | layout XML | `DesignerDataTypeProvider` and `TrustedDataTypeRegistry` limit the types a layout may use |
| **One-time ticket view** | a certificate shown to a member who was issued a ticket | Parish `/certificate-view` (`CertificateTicketViewPage`, `CertificateView.tsx`) | `Parish.usp_CertificateRequest_Manage` 11 claim / 12 release (script 853; the claim can be refilled within 10 minutes) | ticket, then the same data as the certificate | `ticket` query parameter instead of `id` |
| **Logos** (file) | `{Doc_BasePath}\DPCommon\Parishes\Logos` | read-only here | written by Parish `ParishProfile/UpdateParishProfile` (`ParishFilePaths.LogoFolder`) and Diocese `ParishService` | image | a missing picture never stops a certificate (warning logged) |
| **Signatures** (file) | `{Doc_BasePath}\DPCommon\Users\Signatures` | read-only here | written by Parish `Profile/UploadMySignature` (and Get / Remove), `Staff/SaveStaffSignature`, Diocese `DioceseSettingService` and `PriestService`; name in `dbo.UserDetails.SignatureFileName` (script 691) | image | an empty `Doc_BasePath` logs an error but the certificate still prints |

Not served by this service (do not look here): Parish birthday, directory and other listing reports, custom reports and institution reports (Parish API, browser print); JobPortal `/reports` (JobPortal API, `usp_Report_Manage`); Congregation `Report/*` and `InstitutionReport/*` (Congregation API); Seminary transcript and evaluation prints (browser print); Diocese and Acutis dashboards.

## 3. Flow chains

**R1. Print a certificate.** Parish > Baptism Report > row > Certificate -> `/baptism-report-certificate?id=..&template=..` (`reportService.ts`, `ReportViewer.tsx` in `Source/Frontend/parish`) -> gateway `/report` -> viewer `DXXRDV` -> `ViewerLayoutStore` resolves the layout (`LayoutFactory`: built-in `Standard|Classic|Modern` or `Custom{Id}` from `Parish.CertificateTemplate`) -> `usp_ModuleRight_GetAccess` (feature 79: Read right required) -> `Parish.usp_Baptism_Manage` 7 -> the report binds the data, adds logo and signature files from `DPCommon` -> HTML/PDF in the viewer. The same chain with Eucharist (80), Confirmation (81), Matrimony (82).

**R2. Pick or change the template.** The template select on a certificate page reads `CertificateTemplate/GetCertificateTemplateOptions` (Parish API). Choosing a different one only changes the `template` parameter of R1; it is not saved. The parish default is saved on the Parish settings page (Parish API, not this service).

**R3. Design a custom layout.** Parish `/report-settings-designer` (feature 127) or Diocese `report-settings` (feature 76) -> `DXXRD` designer (`CertificateDesignerController`) -> load: `usp_CertificateTemplate_Manage` 5 (Parish) or 3 (Diocese) -> Save: 6 (Parish) or 4 (Diocese) -> `Parish.CertificateTemplate` / Diocese equivalent -> appears as `Custom{Id}` in the template select (R2) and in R1. The Diocese designer feeds the diocese-level template (script 925, applied to dev only: unverified elsewhere).

**R4. One-time certificate for a member.** Parish staff issues a request ticket (Parish API, `usp_CertificateRequest_Manage`) -> the member opens `/certificate-view?ticket=..` -> viewer endpoint -> `usp_CertificateRequest_Manage` 11 claims the ticket (refill within 10 minutes if the page was lost: script 853) -> certificate data -> render -> 12 releases. A claimed ticket cannot be opened again after the window.

**R5. Logo and signature appear on a certificate.** Parish > Parish Profile > upload logo -> `ParishProfile/UpdateParishProfile` -> file under `{Doc_BasePath}\DPCommon\Parishes\Logos`; pastor > Profile > upload signature -> `Profile/UploadMySignature` -> `DPCommon\Users\Signatures` + `dbo.UserDetails.SignatureFileName`. The next R1 print reads both files (no cache to clear). After the one-time move of old files (`scripts/migrate-logo-signature-files.ps1 -CommonRoot <common Doc_BasePath>`, database scripts 691-695) old environments keep working.

## 4. Dependencies, prerequisites and setup order

1. Databases: `optionccom_parish` only (no second database is wired; `optionccom_ed` is not used). Parish scripts 612, 627, 642, 673, 695, 853, 925 and Diocese 925 applied.
2. Settings (Report API `appsettings*.json`): connection string by environment variable or secrets, JWT audiences (Acutis plus `CatholicConnect.Clients`), `ApplicationFilePath:Doc_BasePath` = the SAME common folder as every other service (files are read under `\DPCommon`).
3. Gateway route `/report` -> `https://localhost:5088` in Development.
4. Licence: DevExpress reporting packages (build warning DX1000 on an unlicensed machine; build and test through `CatholicConnect_Report.slnx` with `-p:WarningsNotAsErrors=DX1000` on the command line only, never in a project file).
5. Business order: parish profile (logo) -> staff signature upload -> sacrament record -> certificate print -> optional custom design.

## 5. Where do I add X

| I want to add or change ... | Do this |
|---|---|
| A new certificate type (for example a Funeral certificate) | Constant in `PrintCatalog`; `ParishFeature` id; built-in layouts in `Reports/SacramentCertificates/{Type}`; registration in `LayoutFactory` and `ViewerLayoutStore`; allow its data types in `DesignerDataTypeProvider` and `TrustedDataTypeRegistry`; service + repository calling the Parish procedure ActionId 7 (add the procedure result set in Parish by a numbered script); tests in `Source/Backend/tests`; a parish page that opens it (`reports/reports`); notes in Report and Platform |
| A new built-in template name | Layout files for all four types, `LayoutFactory`, the options list the Parish API returns (`CertificateTemplate/GetCertificateTemplateOptions`) |
| A new field on a certificate | Result set of the Parish procedure (numbered script), the report data class, the layouts; custom layouts of parishes pick it up only if their designer data schema (`DesignerDataTypeProvider`) is updated |
| A new caller portal | Frontend `report` route (as `parish` / `diocese`), gateway, `AdditionalAudiences`, and the feature check procedure of that portal |
| A logo or signature source | The upload lives in the owning portal's API; this service only reads `DPCommon` (`SharedFilePaths`) |
| A report that is not a certificate | Put it in the owning API (Parish and Congregation do this today) unless it needs DevExpress; then follow the certificate pattern above |

## 6. Cross-service links

- **Callers:** only the `parish` app (viewer and designer) and the `diocese` app (designer only); `Source/Frontend/*/apiRoutes.ts` of the other apps carry no `report` route; no service calls 5088.
- **Parish:** procedures `Parish.usp_ModuleRight_GetAccess`, `usp_Baptism|Eucharist|Confirmation|Matrimony_Manage` 7, `usp_CertificateTemplate_Manage` 5/6, `usp_CertificateRequest_Manage` 11/12.
- **Diocese:** `Diocese.usp_ModuleRight_GetAccess` feature 76, `Diocese.usp_CertificateTemplate_Manage` 3/4.
- **Files:** read-only `{Doc_BasePath}\DPCommon\Parishes\Logos` and `\Users\Signatures`.
- **Sign-in:** tokens issued by the Parish and Diocese sign-in are accepted; Congregation, Seminary and JobPortal tokens are not meant for this service.

## 7. Gotchas (proving file)

1. **Not every "report" is this service:** Parish, Congregation, JobPortal and Seminary have their own report pages (see section 2); `Source/Frontend/parish/src/modules/**/reports` pages other than the four certificates call the Parish API.
2. **Access is checked per certificate feature** (79, 80, 81, 82, 127; Diocese 76): granting a role Read on the Baptism Report page is not enough if feature 79 is missing.
3. **Missing pictures do not stop printing:** the layout prints with a gap; check the warning in the Report log (`serilogs/`).
4. **Custom layouts are per parish and per type;** a layout saved for Baptism does not apply to Matrimony.
5. **DX1000** breaks a strict build on an unlicensed machine; never suppress it in a project file (CLAUDE.md zero-warning rule: pass it on the command line only and report it).
6. **Acutis audience is still accepted** (JWT `AdditionalAudiences`): remove it only after the Acutis portal no longer uses the service (unverified whether it does).
7. **Pending verification:** only Baptism ran end to end; browser tests of the Diocese designer and the ticket view are open; script 925 applied to dev only (`backend.md`, `database.md` open items).

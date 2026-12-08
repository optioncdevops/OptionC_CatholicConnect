# Phase IN3 - Institution portal screens

State: **Built** (2026-12-07; started 2026-12-02; two helpers: A = profile, job roles, documents; B = staff, import staff, access tab, dashboard) | Depends on: IN2 (service, sign-in, `FeatureAccess`, menu features 1 to 8, the `institution` app), IN0 (`dbo.Institution`, `InstitutionStaff`, `InstitutionDocument`, `Institution.JobRole`) | Design: `Doc/Migration/Institution/README.md` decisions IN8, IN9, IN10, IN14, IN15, IN21, IN22, IN25, IN28, IN30, IN32, sections 5.2, 5.3, 7, 9 | Script numbers: helper A 727 to 733, helper B 730 to 739 (gaps closed by the lead)

The pages behind the menu entries that IN2 left as placeholders: the institution's own profile (IN22), its job roles (IN32), its documents, its staff with Can Sign In (IN10, IN25), Import Staff (IN28), the Access tab of a staff member (IN9) and the dashboard. Every procedure takes `@InstitutionId` and `@UserId` from the token (`UserContextData`); a row of another institution answers "not found". Reads need the feature (`[FeatureAccess(InstitutionFeature.X)]`), writes need Manage.

## 1. Scope (items)

| Id | Item | Page (app `institution`) | API (Institution service) | DB | Helper | State |
|---|---|---|---|---|---|---|
| IN3-1 | Institution Profile (feature 2): the institution's fields (IN22: address, phone, e-mail, website, motto, vision, mission, logo) editable with Manage; the owner fields read only; logo upload (PNG, JPEG, 1 MB) served through an authorized endpoint | `/institution-profile` | `Institution/GetInstitutionProfile`, `GetInstitutionOptions`, `GetInstitutionLogo`, `UpdateInstitutionProfile` | `Institution.usp_InstitutionProfile_Manage` (727) | A | Built |
| IN3-2 | Job Roles (feature 5, IN32): list, add / edit (unique live name, category, active, display order), delete refused while a current staff row holds the role; `GetJobRoleOptions` for the staff form | `/job-roles` | `JobRole/GetJobRoles`, `GetJobRoleById`, `GetJobRoleOptions` (Staff right), `GetJobRoleCategories`, `SaveJobRole`, `UpdateJobRole`, `DeleteJobRole` | `Institution.usp_JobRole_Manage` (728) | A | Built |
| IN3-3 | Documents (feature 4): list, upload (PDF, JPEG, PNG up to 5 MB), download through an authorized endpoint, edit details, delete | `/documents`, `/add-document`, `/edit-document` | `InstitutionDocument/GetDocuments`, `GetDocumentById`, `GetDocumentTypes`, `GetDocumentFile`, `SaveDocument`, `UpdateDocument`, `DeleteDocument` | `Institution.usp_InstitutionDocument_Manage` (729; no column added) | A | Built |
| IN3-4 | Staff (feature 3, IN10, IN25): list, add / edit, end, Can Sign In (account and invitation), assigned religious read only except Can Sign In | `/staff`, `/add-staff`, `/edit-staff`, `/staff-details` | `Staff/*` (9) | `Institution.usp_Staff_Manage` (730) | B | Built (not applied) |
| IN3-5 | Import Staff (IN28): button on the Staff list, template, upload, staged rows, confirm / discard | `/import-staff` (button on `/staff`) | `StaffImport/*` (3) | `Institution.usp_StaffImport_Manage` (732) | B | Built (not applied) |
| IN3-6 | Access tab (IN9): View / Manage per grantable feature for one staff member (Admin only) | `/staff-details`, Access tab | `StaffAccess/*` (2) | `Institution.usp_StaffAccess_Manage` (731) | B | Built (not applied) |
| IN3-7 | Dashboard (feature 1): content of README section 9 | `/` | `Dashboard/GetDashboard` | `Institution.usp_Dashboard_Get` (733) | B | Built (not applied) |

IN21 (closing switches the logins off) was built in IN2 (script 726).

## 2. Design

### 2.1 Decisions taken in this phase

| # | Decision | Why |
|---|---|---|
| A1 | **Institution Profile fills the IN2 skeleton feature `Institution`** (`InstitutionController`, `IInstitutionService`, `InstitutionDTO` / `InstitutionResult`), procedure `Institution.usp_InstitutionProfile_Manage` (not `usp_Institution_Manage`, so it is never confused with `dbo.usp_Institution_Manage`). | The IN2 skeleton was reserved for it; one name per procedure across schemas. |
| A2 | **IN22 enforced by shape**: the update action (2) has no parameter for any owner field, so the portal cannot change them whatever the body holds. Every institution field is optional (the owner's create form does not ask for them); the state must belong to the country (-5) and is required when the country has states (-6); an unknown country -4. | IN22; the owner never filled these fields. |
| A3 | **Logo**: multipart PUT with an optional `Logo` file and `RemoveLogo` (the Parish profile pattern); PNG or JPEG by extension AND first bytes, at most 1 MB (`InstitutionProfileLimits.LogoMaxBytes`, validator and service); stored as `{GUID}{ext}` in `Logos/` under `ApplicationFilePath:Doc_BasePath`; the replaced or removed file is deleted after the save (the procedure answers it through `OUTPUT deleted.LogoFileName`, atomic), the new file is deleted after a refusal or failure; served only by `GetInstitutionLogo` (authorized, `nosniff`). | Rule 0.18; no public folder. |
| A4 | **Countries / states** from the shared `dbo.Country` / `dbo.State` (active rows) through action 3 of the profile procedure, the Parish profile pattern (no shared lookup endpoint exists in this service). | Same lists as every other profile form. |
| A5 | **Job roles (IN32)**: name unique among the institution's live roles (active or not), checked under `UPDLOCK, HOLDLOCK` in the transaction (-2); category an active `dbo.InstitutionRoleCategory` row (-3); display order 0 to 9999; no `SystemCode` parameter (a rename keeps it, a new role has none); delete is soft and refused (-7) while a current staff row (`DateTo` NULL) **or an open congregation assignment** (`EndDate` NULL, `InstitutionJobRoleId`) holds the role; deactivating a held role is allowed. | IN32 and IN25 (an assignment points at the role too). |
| A6 | **`GetJobRoleOptions` needs the Staff right** (action-level `[FeatureAccess(InstitutionFeature.Staff)]`, which wins over the controller's Job Roles attribute); active roles only, display order. An account with Job Roles but not Staff cannot call it (the Job Roles page does not need it). | Helper B's request: the staff form of a person given only Staff must load it. The filter takes one feature per action, unchanged. |
| A7 | **Documents**: `dbo.InstitutionDocument` (622) already has every column the page needs (`DocumentDate` = Issued On, `ValidTo` = Expires On, `Notes`, `CreatedBy` / `CreatedAt` = uploaded by / at): no table script. Upload PDF, JPEG or PNG by extension AND first bytes, at most 5 MB, stored as `{GUID}{ext}` in `Documents/`; the client name is shown and used as the download name only. The type check reuses `CongregationLimits.DocumentContentType` of DPCommon.Infrastructure (already referenced by the Institution Application project) instead of a copy. | README 5.2; no duplicate signature code. |
| A8 | **Document delete is soft and removes the file** (the procedure answers the stored name, the service deletes it after the row; a cleanup failure is logged and never changes the answer). The edit changes the described fields only; a wrong file is deleted and uploaded again. | Rule 0.18 point 5: the service that owns the folder removes the file in the same operation. |
| A9 | **Pages** under `src/modules/institution/{institution-profile, job-roles, documents}` (F-30 group Institution). Job Roles uses a dialog (four short fields); Documents uses form pages `/add-document` and `/edit-document` (a file upload, F-21 / F-22). | F-21, F-22, F-30. |

## 3. Work breakdown

- [x] Phase files, `PHASES.md` IN3 row In Progress (helper A)
- [x] IN3-1 Institution Profile: script, backend + tests, page (helper A)
- [x] IN3-2 Job Roles: script, backend + tests, page, `GetJobRoleOptions` contract in `LOG.md` (helper A)
- [x] IN3-3 Documents: script, backend + tests, pages (helper A)
- [x] IN3-4 Staff (helper B): 730, backend + tests, pages
- [x] IN3-5 Import Staff (helper B): 732, backend + tests, page
- [x] IN3-6 Access tab (helper B): 731, backend + tests, tab
- [x] IN3-7 Dashboard (helper B): 733, backend + tests, page
- [ ] Build 0 / 0, tests, `npm run check` in `Source/Frontend/institution`
- [ ] Apply the scripts on a development database (twice), check script, plan check
- [ ] Architecture notes, `Doc/` (lead)
- [ ] `TEST.md`, review, close

## 4. Definition of done

Scripts applied twice; build 0 warnings 0 errors; tests of every new controller, validator and service, access tests (Staff without access refused, View cannot write, another institution's id not found); `npm run check` in the app; notes updated in both places; owner review.

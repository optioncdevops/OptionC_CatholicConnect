# Donor phase 1 "Directory" - legacy analysis (facts only)

Date 2026-11-16. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.* only).
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. `MVC` = `LEG\ECOSystem`, `AREA` = `MVC\Areas\DonorManagement`, `SA` = `MVC\Areas\SuperAdmin`, `API` = `LEG\ECOSystem.API`, `JS` = `MVC\wwwroot\assets\js\scripts`.
- `DB` = `optionccom_ed` on the dev server, procedure bodies read with OBJECT_DEFINITION (all 203 Donor/dbo/Access modules were dumped and grepped).
- Every API route below is `GET {DonorAPIurl}<route>` with query-string parameters unless marked POST (route constants: `API\Models\DMS_CommonVariables.cs` class `DMS_Routings`).
- Note: the legacy path in `PHASES.md` (`D:\Catholic soft\...`) is stale; the source is at `LEG`.

---

## 0. What phase 0 already built (reuse, do not rebuild)

Scripts `Source/Database/Optionccom_ed/001..006` (all present in DB, created 2026-11-14):

| Object | Script | What it does |
|---|---|---|
| DB master key, `PasswordCertificate`, AES-256 `PasswordKey` | 001 | Encryption material for passwords |
| `dbo.UserDetails.PasswordEncrypted varbinary(512) NULL` | 001/002 | New password column, filled for every row; legacy `Password varbinary(128)` left in place |
| `dbo.usp_Password_Encrypt(@Password nvarchar(50), @PasswordEncrypted OUTPUT)` | 001 | Encrypts a typed password (max 50 chars) |
| `dbo.fn_PasswordMatches(@PasswordEncrypted, @Password)` | 001 | 1 when the typed password matches |
| `dbo.fn_PasswordDecrypt(@PasswordEncrypted)` | 001 | Reads a password back (admins may read; owner decision) |
| `IX_UserDetails_Email` (Email) INCLUDE (OrgId, FirstName, LastName, IsDeleted, PasswordEncrypted) | 002 | Sign-in lookup; non-unique (one duplicate e-mail) |
| `Donor.Menu_List` seed, `UX_Menu_List_RoleId_Menu_Id` | 003 | 45 rows (8 SuperAdmin, 22 Admin, 15 Donor). Phase-1 routes already seeded: SuperAdmin `/add-organization`, `/organization-access-rights`, `/general-settings`; Admin `/donors`; Donor `/profile`, `/groups`, `/organization`, `/subscription`. Not seeded: donor-access (Donor Rights), import, add donor (buttons on the list in the legacy) |
| `Access.PasswordResetRequests` + `TokenHash`, `ExpiresAt`, `UsedAt`; `Donor.usp_PasswordReset_Manage` (ActionId 1 create, 2 read, 3 reset) | 004 | Reset tokens (mail off) |
| `IX_Ref_DonorDetails_DonorId` (DonorId, OrgId) INCLUDE (DMSRoleId, IsDMSAccess, IsDeleted) | 004 | Membership lookup |
| `Donor.fn_UserMembership(@UserId, @Today)` | 005 | Inline TVF: home org (UserDetails) + every non-deleted `Ref_DonorDetails` row; `RoleId` (NULL -> 0), `IsDMSAccess`, `IsActive` = flag on AND org licence active (`Organizations.IsDMSAccess = 1`, start <= today or NULL, end >= today). Ignores `Isaccepted` |
| `Donor.usp_Authentication_GetUser` | 005/006 | Sign-in / session (4 result sets incl. menu); writes LastLoginDate, first JoinedDate |
| `Donor.usp_Authentication_GetAccess(@UserId, @OrgId, @RoleId)` | 005 | `HasAccess` per call (role 1 anywhere; role 2 active in org; role 3 active in org); used by `DonorRoleAccessFilter` |
| `Donor.usp_Authentication_ChangePassword` | 005 | Checks current password, stores new |
| `Donor.usp_Registration_Manage` (1 orgs open for sign-up, 2 check e-mail, 3 sign up) | 005 | New user: `UserDetails` with `PasswordEncrypted` only (legacy `Password` NULL), `DMSRoleId 3`, `IsPublicUserSignUp 1`; existing user: `Ref_DonorDetails` row with `Isaccepted 1`, role 3. Does NOT handle group-invite link (`SharedGIdOrBId`) - see D-B.29 |

Token claims available: UserId, Email, names, RoleId, OrganizationId (`UserContextData.OrganizationId`).

**DB state changed today (2026-11-16) by work outside Donor phase 0** (sys.objects modify/create dates): `Event.*` objects (ModuleFeature, fn_UserMembership, usp_Authentication_*, SupportData, EventDetail, EventSetting, EventImage, OrganizationProfile, usp_*_Manage), new tables `dbo.Country` (232 rows, PK_Country, UX_Country_Name), `dbo.State` (69 rows, PK_State, IX_State_CountryId), `dbo.Event`; index `IX_UserDetails_OrgId_LastName` (OrgId, LastName, FirstName, UserId) INCLUDE (Email, IsDeleted) on dbo.UserDetails (these names appear in `Source/Database/2.Script/002, 010, 024, 026, 027, 072`, i.e. parish-database scripts applied to `optionccom_ed`); `dbo.Organizations`: all 100 organisations with an end date now have `DMSEndDate = 2027-11-16` and `LastUpdatedDate = 2026-11-16` (phase 0 recorded "every DMSEndDate on or before 2025-04-30"); new org 1175 "Development Test Organisation" (OrgKey NULL) and user 2078 (`@dev.catholicconnect.local`). UserDetails now 572 rows (phase 0 note: 571).

---

## 1. Items

### 1.1 D-A.17 Organisation management (SuperAdmin)

**Screens**
- Menu (static, `MVC\Views\Shared\_LayoutMenu.cshtml` lines 70-79, role 1): Administration > Add Organization (`~/add-organization`), Organization Access Rights (`~/ecosystem-accessrights`), General Settings (`~/general-setting`), Default Survey; Reports > Survey Report.
- Super Admin Dashboard `MVC\Views\Login\SuperAdminDashboard.cshtml` (inline script): Organization Type radio (OptionC 1 / Non-OptionC 0) -> `superadmin-dashboard-details?IsOptionCOrganization`; grid Org ID, Organization Name (link `/add-organization?OrgId=&OrgName=&IsOptionCOrganization=` = the **edit** entry), EMS Access?, VMS Access?, DMS Access?, MM setup added?, EDV Access Days, Active Events, Active Donors, By Cash Raised, By Gift Estimated Raised Amount; buttons Organization Add, Organization Access Rights, Default Survey, General Settings, Survey Report.
- Add / Edit Organization: `SA\Controllers\Organization.cs` route `add-organization(OrgId, OrgName, IsOptionCOrganization)` -> `SA\Views\Organization\AddOrganization.cshtml` (1,209 lines, inline script) + `JS\validation\add-organization.js`. Success page `non-org-success` (`Non_Organization_Created_Success.cshtml`, shows OrganizationName).
- Access rights: route `ecosystem-accessrights` -> `SA\Views\Organization\EcoSystemAccessRights.cshtml` (inline script).
- Logo upload: `POST /SuperAdmin/Organization/UploadFiles` (MVC, form fields `UpcomingNonOrg`, `OldOrgLogo`).

**API literals called (grep of the views)**: `get-organizationSetup` (ActionId 1 add, 4 edit), `save-organization` (IsUpdate 0/1), `superadmin-dashboard-details`, `get-ecosystem-accessrights` (ActionId 1 list, 2 save), `save-chat-delete-time` (General Settings), MVC `Login/SentPasswordToAdmin` (mail), external `{OptionCapi}V1/EVD/OrganizationInfo?orgId=` (called from the browser for OptionC orgs).

**Controller -> procedure** (`API\Controllers\DMS_SuperAdminController.cs`, repo `API\Data\DMS_ISuperAdminRepository.cs`; no role check, `[Authorize]` only):
- `GetOrganizationList(ActionId, OrganizationId)` -> `dbo.GetOrganizations`; when ActionId = 1 also calls external OptionC `V1/CLogin/SchoolSearh` (`GetListOfOptionCOrganitions`). Returns `{getbasicOrgdetails, getOptionCOrgdetails}` as JSON strings.
- `SaveOrganization(OrgSetupDetails JSON, OrgBaiscInfo JSON, IsUpdate)` -> `dbo.SaveOrganizations`; then for OptionC orgs `UpdateEVDOnOptionCSchool` (PUT `OptionCAuthapi V1/EVD/update-evd-access`); on create POST `{MMAPIurl}api/MMUpdateOrgDetails` and `dbo.UpdateMMSettings` (MattMoney). Returns the DataSet JSON (create) or "200"/failed (update). Does not pass `OrgKey` or `ExternalOrganizationId` -> new rows get OrgKey 0, ExternalOrgId 0.
- `GetSuperAdminDashboardDetails(IsOptionCOrganization)` -> `dbo.GetSuperAdminDashboardDetails`. Mismatch: the API adds parameter `IsOptionCOrganization`, the procedure only has `@OrgKey int = 1`.
- `GetEcoSystemAccessRights(ActionId, Orglist, Vmsaccessrights, Emsaccessrights, Dmsaccessrights)` -> `dbo.GetEcoSystemAccessRights`; ActionId 2 also PUTs `OptionCAuthapi V1/EVD/update-multiple-org-evd-access`.
- `SaveChatDetleteTime(Deletehours, ActionId)` -> `dbo.GetGroupChatDeleteTime` (writes `dbo.ChatbotSettings.ExpiredHours`).

**Procedure behaviour**
- `dbo.GetOrganizations(@ActionId, @OrganizationId)`: 1 -> ExternalOrgId of OrgKey 1 orgs (to remove already-used OptionC orgs from the dropdown); 4 -> one org: OrganizationId, DMSStartDate/DMSEndDate as `MM/dd/yyyy` (NULL -> today / tomorrow), IsDMSAccess, MattMoney ids, IsEMSAccess, IsVMSAccess, name, OrgType, address, city, state, postal code, country, phone, fax, SchoolEMail, ReferredBy, Principal*, Logo, ExternalOrgId; always also: `dbo.States_Full WHERE IsState=1` (option value `StateAbbr`), `dbo.Countries WHERE IsEnabled=1` (option value = country **name**), and `UpcomingNonOrg` = max non-OptionC OrganizationID + 1 (default 20000) used to name the logo before the row exists.
- `dbo.SaveOrganizations` (no transaction; READ UNCOMMITTED; CATCH re-raises XML text):
  - Create path = `IF NOT EXISTS (Organizations WHERE SchoolEMail = @SchoolEMail)`: INSERT org (start default today, end default today + 1 year, `IsOptionCSchool = @IsOptionCOrganization`, logo only for non-OptionC), `Dms_OrgId = OrganizationId`. Then (OrgKey 0/1/2) `dbo.GENERATEPWD`; if no `UserDetails` with that e-mail: INSERT first Admin `FirstName 'Admin', LastName 'Admin'`, `Email = SchoolEMail`, `Password = EncryptUserPassword(generated)`, `CreatedBy -1`, `SharedBy -1`, `DMSRoleId 2` if DMS on else 0 (same for EMS/VMS roles), `JoinedDate = now`, `OrgId = new org`; if VMS on also `Volunteer.VolunteersDetails`. Returns `StatusCode 200, Password (plain), NonOptionCOrgId, OrganizationEmail, OrganizationName`.
  - If the e-mail already exists as a user: adds `Donor.Ref_DonorDetails` (InvitedBy -1, Createdby -1, Isaccepted 1, Issubscribed 1, JoinedOn now, DMSRoleId 2, IsDMSAccess) when DMS on, `Volunteer.VolunteersDetails` when VMS on, `dbo.Ref_EventManagerDetails` when EMS on; returns the **decrypted existing password** (`dbo.DecryptUserPassword`).
  - Event Access follow-up (2026-11-18, optionccom_ed script 033; written as 023 on the Event team's branch and renumbered at the 2026-11-19 merge): the legacy `@IsEMSAccess = 1` (organisation `IsEMSAccess`, first Admin `IsEMSAccess = 1` and `EMSRoleId = 2`, `dbo.Ref_EventManagerDetails` row for an existing account) is now the Donor Organization form's Event Access switch, so the Admin can sign in to the Event app.
  - Update path (`SchoolEMail` exists): `-99` when the e-mail belongs to another org, else UPDATE all columns incl. dates and flags; on IsUpdate = 1 grants DMS (role 2) / VMS to the admin found by SchoolEMail (home row or new Ref row). Branch `@OrgKey = 1` (OptionC cascade over all users with a WHILE loop) is unreachable from the API (OrgKey never passed).
- `dbo.GetEcoSystemAccessRights`: 1 -> orgs with `DMSEndDate >= today` only (OrganizationId, name, IsDMSAccess, start, end, IsOptionCSchool, IsVMSAccess, IsEMSAccess); 2 -> WHILE loop over CSV lists, `UPDATE Organizations SET IsDMSAccess, IsVMSAccess, IsEMSAccess` per org.
- `dbo.GetSuperAdminDashboardDetails(@OrgKey = 1)`: counts (overall / current year orgs), per org active events (`Event.Events Status = 5`), active donors (`UserDetails` + `Ref_DonorDetails`, DMS on, role <> 1, OptionC users only when they donated), total donations (`Donor.EventFundedDonations` + `Donor.OrganizationFundedDonations`), gift estimate (`Donor.InKindDonations`), MM setup flag, `DMSAccessDateExpired`, `RemainingEVDAccessDays = DATEDIFF(day, today, DMSEndDate)`, filtered `ISNULL(OrgKey,0) = @OrgKey`.

**Fields (Non-OptionC organisation form `frm-add-non-optionc-orgsetup`, rules in `add-organization.js`)**

| Field | Control | Max | Required | Mask / rule | Column |
|---|---|---|---|---|---|
| Organization Type | radio OptionC 1 / Non-OptionC 0 (OptionC default on add) | | | locked on edit | IsOptionCSchool |
| OptionC Organizations | select2 `ddlorganization` (OptionC only) | | yes | | ExternalOrgId |
| Enable EMS / DMS / VMS Access | switches | | EMS **must** be on and DMS or VMS on (JS) | EMS defaults on | IsEMSAccess / IsDMSAccess / IsVMSAccess |
| EDV Start Date | `txtstartdate` pickadate `mm/dd/yyyy`, default today, min today | | yes | | DMSStartDate date |
| EDV End Date | `txtenddate` default today + 1 year, min today | | yes | end >= start ("EDV End Date can not be less than EDV Start Date.") | DMSEndDate date |
| Organization Name | `txtnonOrganizationName` | 250 | yes | | OrganizationName varchar(250) NN (proc param varchar(100)) |
| Address | `txtnonOrganizationAddress` | 300 | yes | | OrgAddress varchar(300) |
| City | `txtnonOrganizationCity` `.txtOnly` (digits blocked) | 100 | yes | | OrgCity varchar(100) |
| State | select `StateAbbr` | | yes | | OrgState varchar(50) (stores abbreviation) |
| Zip Code | `txtnonOrganizationZipcode` | 10 | yes | `^\d{5}(-\d{4})?$`, auto-dash after 9 digits ("Zip code must be 5 digits. Please enter 5 digits or in the format of zip+4.") | OrgPostalCode varchar(20) |
| Country | select (value = name) | | yes | | OrgCountry varchar(50) (stores name) |
| Phone Number | `.Phonenumber` mask `(###) ###-####` | 20 | yes, min 14 chars ("Please enter minimum 10 digits.") | stripped to digits before save | OrgMainPhone varchar(20) |
| Fax | `txtnonOrganizationFax` digits only | 10 | **yes** | | OrgFax varchar(20) (proc param 30) |
| Email | `txtnonOrganizationEmail` type email; tooltip "We will create an Admin account the below Email address to SignIn into EcoSystem." | 50 | yes, `customemail` | disabled on edit | SchoolEMail varchar(50); also the first Admin's login |
| Organization Logo | file png/jpg/jpeg (JS accepts jpg/jpeg/gif/png), name <= 100 chars ("Image Name should be within 100 characters.", "Please upload only image file.") | | no | saved `{name}_{UpcomingNonOrg}.{ext}` under `StaticFilePath\Attachment\EcoSystem\NonOptionCOrganizationLogo` | Logo varchar(100) |
| Matt Money OrganizationID / Fuze ID / Merchant ID | disabled inputs (10 / 100 / 100) | | | MattMoney tab, read-only | dbo.MattMoneyDetails |

No principal or admin-name fields on the form; admin is created as "Admin Admin".

**Messages** (toast title "Organization Add" / "Edit Organization"): "Organization added Successfully.", "Added Failed.", "Updated Successfully.", "Updated Failed.", "Please enable either VMS or DMS Access any one is mandatory.", "Please enable EMS Access ... And choose either VMS or DMS Access.", "EDV End Date can not be less than EDV Start Date." (create) / "EVD End Date can not be less than EVD Start Date." (edit), "This OptionC Organization (...) does not have School Email. For Matt Money Setup School Email is mandatory.", "Email sent failed.". Access rights (title "Organization  Access Rights"): "Updated Successfully.", "Updated Failed.". Chat setting: "Saved Successfully.", "Updated Successfully.", "Update Falied.", "please enter minimum 1 hour.".

**Access rights screen**: columns Org ID (`*` marks non-OptionC), Organization Name, Start Date, End Date, EMS Access Rights? (disabled), DMS Access Rights?, VMS Access Rights?; "Toggle all" row per column; Save sends CSV lists of all rows.

**Data facts**: 104 organisations (ids 1005-1175); OrgKey 0: 44, 1: 13, 2: 46, NULL: 1; IsOptionCSchool 0: 89, 1: 14, NULL: 1; IsDMSAccess 1: 99; EMS/VMS 1/1: 97; DMSStartDate NULL: 4; DMSEndDate 2027-11-16: 100, NULL: 4 (changed today, see section 0); SchoolEMail empty: 4; duplicate SchoolEMail: 4 e-mails on 2-3 orgs each; Logo filled: 7 (pattern `{name}_{OrgId}.{ext}`); Principal names filled: 14; `Dms_OrgId <> OrganizationId`: 1; 66 users named "Admin Admin"; 74 users whose e-mail equals their home org's SchoolEMail; 85 orgs have a home-row Admin; `dbo.MattMoneyDetails` 86 rows (IsAchEnable 1: 36).

### 1.2 D-A.18 Donor list (Admin)

**Screen** `AREA\Views\DonorDetails\DonorList.cshtml` (route `donor-list`, action `DonorDetailsController.DonorList(issuccess, Startdate, Endddate)`), JS `JS\pages\donor-list.js` (931 lines). Title "Donor Details". Buttons Add Donor (`donor-add`), Import Donors (`import-donors`), Revert (hidden until the revert list has rows).
- Filters: Donor Type radio Individual (`ExistingDonor`, default) / Group Donors (`NewDonor`) / OptionC Group; Date From / Date To (pickadate; "End date cannot be less than start date." title "Donor Details"); Group select `ddlGroupdetails` (from result 2); Organization select (static, not bound); Filter, Cancel.
- Individual grid: Action, Donor Name ("Last, First"), Gender (StrGender), Email, Phone Number (formatted `(###) ###-####`). Row actions: View (modal via `individual-donor-details`), Promote (only when `Login_IsOptionCOrg == 0` and row role 3; confirm "Are you sure to promote as admin?"), Demote (row role 2, not self, and `isDMSRoleChanged == true`; "Are you sure to promote as donor?"), Edit (`/profile?isAdmin=true&UserId={id}`), Delete (hidden for role 2 rows; "Are you sure to delete the Donor?").
- Group grid (sections "Family Groups" / "Friends Groups"): Action (view members), Group Name, Start Date, Group Purpose, Active Member Count. Group delete on this screen is commented out.
- Modals: Group Members (Donor Name, Role, Joined On, Invited Status) via `GetGroupMembersList`; Donor Details (sections Home/Street Address, Mailing Address, Educational Details, Occupation Details, Interests); Revert (Donor Name, Email; button "Revert" with confirm "Do you want to delete last imported members?").
- All paging/sorting/search is client-side DataTables (D-A.44).

**API literals in donor-list.js**: `donor-details`, `individual-donor-details` (x2), `delete-donor`, `delete-group`, `GetGroupMembersList`, `update-donor-permission`, `fetch-revert-donor-details`, `revert-donor-details`, `get-SMS-groups-details`, `get-groups-members` (last two are VMS routes, OptionC group tab).

**Controller -> procedure**
- `donor-details` -> `DMS_LogInController.GetDonorDetails(DonorId, GroupId, OrgId, Startdate, Enddate)` -> `Donor.GetDonorDetails`; adds `StrGender` (3 -> Others, 2 -> Female, else Male); returns DonorDetails (T0), GroupDetails (T1), GroupDonorDetails (T2), IsHaveRevert (T3).
- `individual-donor-details` -> `GetIndividualDonorDetails(DonorId)` -> `Donor.GetIndividualDonorDetails`.
- `delete-donor` -> `DMS_MyProfileController.DeleteDonor(OrgId, UserId)` -> `Donor.DeleteDonorDetails`.
- `update-donor-permission` -> `UpdateDonorPermission(DonorId, OrgId, DMSRoleId)` -> `Donor.UpdateDMSPermission`.
- `fetch-revert-donor-details` -> `DMS_LogInController.FetchRevertDonorDetails(OrgId)` -> `Donor.GetDonorDetailstorevert` ActionId 1; `revert-donor-details` -> ActionId 2.
- `GetGroupMembersList` -> `GetGroupMembersList(GroupId, DonorId)` -> `Donor.GetGroupViewList` ActionId 2.
- `delete-group` -> `DeleteGroup(ActionId 3, GroupId, DonorId)` -> `Donor.GroupOperations` ActionId 3.

**Procedure behaviour**
- `Donor.GetDonorDetails`: T0 = view `Donor.DonorDetails` (UNION ALL of `dbo.UserDetails` home rows and `Donor.Ref_DonorDetails` rows joined to UserDetails; both filtered `IsDMSAccess = 1 AND DMSRoleId NOT IN (1)`, OptionC users only if they have a donation in `Donor.OverAllDonations`) LEFT JOIN `Ref_DonorDetails`, WHERE `(IsOptionCUser=0 OR rdd.IsOptionCUser=0) AND (IsDMSAccess=1 OR rdd...) AND (OrganizationId=@OrgId OR rdd.OrgId=@OrgId) AND (IsDeleted=0 OR rdd.IsDeleted=0)` plus CreatedDate between the dates, GROUP BY all columns, UNION OptionC donors with donations. **Returns `Password` (encrypted legacy column) and every profile column to the browser.** Includes Admins (role 2). The OR logic lists a donor deleted in this org if they are not deleted elsewhere. T1 = `Donor.GroupsDetails` of the org (GroupId, GroupName). T2 = groups having at least one member who is a donor of the org (`Donor.GetDonorsByOrganization`), with member count (StatusId 2, not exited/deleted), IsFamilyGroup. T3 = `COUNT(*) FROM Ref_DonorDetails WHERE Createdby = 1 AND IsLastInsertedRow = 1` (**not filtered by org; hard-coded user 1**; the JS ignores it).
- `Donor.GetIndividualDonorDetails(@DonorId)`: UserDetails by id with state/country **names** (`States_Full`, `Countries`), DOB `MM/dd/yyyy`, CreatedDate = JoinedDate. No org check.
- `Donor.DeleteDonorDetails(@OrgId, @UserId)`: `UPDATE UserDetails SET IsDeleted = 1 WHERE OrgId=@OrgId AND UserId=@UserId` (home org = the whole account; fires trigger `dbo.EDV_SSOUserInsert`) and `UPDATE Ref_DonorDetails SET IsDeleted = 1` for that org. No check that the target is a donor (UI hides it for admins only).
- `Donor.UpdateDMSPermission(@DonorId, @OrgId, @DMSRoleId)`: home row in that org -> `UserDetails.DMSRoleId, IsDMSRoleChanged = 1`; else Ref row -> same on `Ref_DonorDetails`. No value check (any role id).
- `Donor.GetDonorDetailstorevert`: 1 -> cursor removes from `Donor.LastImporteddonors` every user who has a donation (`Donor.OverAllDonations`), then lists `UserId, Email, "Last, First"` of the org; 2 -> cursor: `DELETE dbo.UserDetails WHERE UserId AND OrgId` (hard delete of accounts whose home is this org) and `DELETE Donor.Ref_DonorDetails` for the org, then clears `LastImporteddonors` of the org. No transaction. Group members, reset requests etc. of deleted users are left orphaned.
- `Donor.RevertImportData(@OrgId, @CreatedBy)` (deletes Ref rows with IsLastInsertedRow = 1): **no caller** in the legacy source.

**Messages** (title "Donor" / "Group" / "Donor Details"): "Deleted Successfully.", "Deleted Falied.", "Permission Updated Successfully.", "Permission Updated Failed.", "Revert Successfully.", "Revert Failed.", "End date cannot be less than start date.". `DonorList` action toasts from `issuccess`: 1 save success, 2 "already exists" (MessageCatalog).

### 1.3 D-A.19 Add donor and profile (Admin edit, Donor "My Profile")

**Screens**
- Add Donor: `AREA\Views\DonorDetails\DonorAdd.cshtml` (route `donor-add`, title "Add Donor"), JS `JS\pages\donor-add.js` + `JS\validation\my-profile.js` + inline script. Buttons Save (`Savedonorimage(1)` -> back to donor-list), Save & New (`Savedonorimage(2)` -> reload after 3 s), Cancel.
- Profile: `AREA\Views\EndUser\EndUserProfile.cshtml` (route `profile`, action `EndUserController.EndUserProfile(UserId, IsAdmin="false")` stores `DonorId`, `IsAdmin` in MVC session). Title "Edit Donor" (IsAdmin = true, from donor list) or "Edit My Profile". Section "My History" (read-only: Referred By, Referred On, Referred Through, Joined On). Buttons Save (`DonorInfoUpdate()`), Cancel (to donor list or donor home). For an OptionC user (`Login_IsOptionCUser == 1`) every `.disablectrl` control is disabled.

**API literals**: `get-donor-add-details` (anonymous), `save-donor-info`, `updatedonorprofile`, `getdonor-profile` (inline in EndUserProfile). MVC: `POST /DonorManagement/DonorDetails/DonorImageUpload` (add), `POST /DonorManagement/EndUser/UploadFiles` (profile).

**Controller -> procedure** (`DMS_MyProfileController`)
- `GetDonorAddDetails()` [AllowAnonymous] -> `Donor.GetDonorAddDetails`: all `States_Full` (ID, StateAbbr, StateName, CountryID) and `Countries` (ID, Country, CountryCode). **The JS loops start at index 1, so the first state (Alabama) and the first country are never offered.**
- `SaveDonorInfo(DonorInfo JSON, DMSURL, Orgname)` -> `Donor.SaveDonorDetails`; phone/home/work stripped to `[0-9a-zA-Z]`; DOB `Convert.ToDateTime` (server culture); `OrgId` and `CreatedBy` come from the JSON (`Login_OrgId`, `Login_UserId`); when result T0 has a password it mails "Invitation from EcoSystem" with username and **plain password** and link `DMSURL`.
- `UpdateDonorProfile(DonorInfo JSON)` -> `Donor.UpdateDonorProfile`; `DonorID`, `IsAdmin`, `OrgId`, `RoleId` all from the JSON.
- `GetDonorProfile(DonorId)` -> `Donor.GetDonorProfile`.

**Procedure behaviour**
- `Donor.SaveDonorDetails` (no transaction): e-mail already a user -> (a) active home member of this org or active Ref member -> returned in T1 "exists"; (b) deleted home row in this org -> `UPDATE UserDetails SET IsDeleted = 0` (reactivates, fires trigger); (c) deleted Ref row -> `IsDeleted = 0`; (d) otherwise INSERT `Ref_DonorDetails` (InvitedBy/Createdby = admin, IsLastInsertedRow 1, DMSRoleId 3, IsDMSAccess 1, Isaccepted default 0) and **`DELETE Donor.LastImporteddonors WHERE OrgId`** (adding one donor wipes the revert list). New e-mail -> `dbo.GENERATEPWD` (6 chars: 3 symbol/letters + 3 digits interleaved), INSERT `UserDetails` (MasterUserId 1, DMSRoleId 3, IsDMSAccess 1, `PhysicalCountry = 1` and `MailingCountry = 1` **hard-coded, the posted countries are ignored**, IsCreated 2, SharedOn now, Sharedthrough 5, SharedBy 0, CreatedBy = admin), clears `LastImporteddonors`, returns T0 = (Email, decrypted Password, First, Last). Profile fields `JoinedDate`, `PasswordEncrypted` not set (new system must set PasswordEncrypted).
- `Donor.UpdateDonorProfile`: `@IsAdmin = 0` -> UPDATE every profile column of `UserDetails WHERE UserId = @DonorId` (org filter commented out), `ModifiedDate`; when SameasPhysical = 1 copies physical into mailing (WHERE also OrgId). `@IsAdmin = 1` -> only `UPDATE UserDetails SET DMSRoleId = @RoleId` (`@RoleId varchar` = varchar(1)). The JS sends IsAdmin = 1 only when the signed-in role is 1 (SuperAdmin), so Admin and Donor always do the full update; an Admin edits any donor by id. Parameter lengths: First/Last 50, Email 50, **PhoneNumber varchar(10)**, addresses 100, cities 50, zips 10, Image 100, others max. Email is updated (form field disabled, still posted). Fires `dbo.EDV_SSOUserInsert` (FirstName/LastName/Email updated).
- `Donor.GetDonorProfile(@DonorId)`: T0 profile (Home/Work formatted `(###) ###-####` via `CAST AS bigint`, DOB `MM/dd/yyyy`, Image, state/country ids); T1 "My History": SharedBy = "EVD Super Admin" when CreatedBy = -1, "-" when both -1, else name of SharedBy or CreatedBy; SharedOn; Sharedthrough 1 Facebook, 2 Twitter, 3 "Email ", 4 "Group -{GroupName}", else "Organization - {name} ({id})"; JoinedDate; T2 physical address; T3 mailing; T4 states (IsState = 1); T5 countries (IsEnabled = 1, US first). No ownership check.

**Field list (Add Donor `DonorAdd.cshtml` / Profile `EndUserProfile.cshtml`; required = `*` in view + `my-profile.js` rules)**

| # | Field | Add id / max | Profile max | Required | Mask / rule | Column (type) |
|---|---|---|---|---|---|---|
| 1 | First Name | txtfirstname 50 | 50 (`.txtOnly`) | yes | | FirstName varchar(50) NN |
| 2 | Last Name | txtlastname 50 | 50 | yes | | LastName varchar(50) |
| 3 | Email | txtemail 60 | 50, disabled | yes | email regex, trimmed | Email varchar(50) NN |
| 4 | Gender | radio Male 1 / Female 2 / Others 3, none preselected | Male/Female only (Others commented out; a 3 loads unchecked) | no | | Gender int |
| 5 | Home Number | txthomenumber 14 | 14 | no, min 14 if given | `(###) ###-####` (`Phone_Mask`), digits saved | HomeNumber varchar(150) |
| 6 | Work Number | txtworknumber 14 | 14 | no, min 14 | same | WorkNumber varchar(150) |
| 7 | Phone Number | txtmobilenumber 14 | txtphonenumber 14 | yes, min 14 ("Please enter minimum 10 digits.") | same | PhoneNumber varchar(128) (proc param 15 / 10) |
| 8 | Date of Birth | dpDateofBirth pickadate past dates | dateofbirth | no | `mm/dd/yyyy` | DOB datetime |
| 9 | Photo | imageUpload | imageUpload | no | jpg/jpeg/gif/png, name <= 100 | Image varchar(250) |
| 10-11 | Physical Address 1 / 2 | 200 / 200 | 100 / 100 | no | | PhysicalAddress1/2 varchar(100) |
| 12 | Physical City | 100 | 50 | no | | PhysicalCity varchar(50) |
| 13 | Physical State | select (ID) | select, `required` attr | no rule in JS | | PhysicalState int (States_Full.ID) |
| 14 | Physical Zip Code | 10, `.zipcode` | 10 | no | `^\d{5}(?:-\d{4})?$` ("Zip code must be 5 digits. Please enter 5 digits or in the format of zip+4") | PhysicalZipCode varchar(10) |
| 15 | Physical Country | select (ID) | select | no | | PhysicalCountry int |
| 16 | Same as physical | checkbox `chkphysical` | checkbox | | hides mailing block | SameasPhysicalAddress bit |
| 17-22 | Mailing Address 1/2, City, State, Zip, Country | 200/200/100/select/10/select | 100/100/50/select/10/select | no | | Mailing* (100/100/50/int/10/int) |
| 23 | Education Level | 200 | 200 | no | | EducationLevel varchar(250) |
| 24 | College Attended | 200 | 200 | no | | CollegeAttended varchar(250) |
| 25 | High School Attended | 100 | 100 | no | | HighSchoolAttended varchar(250) |
| 26 | Occupation | 200 | 200 | no | | Occupation varchar(250) |
| 27 | Interests | 200 | 200 | no | | Interests varchar(250) |
| ro | Referred By / Referred On / Referred Through / Joined On | - | read only | | | SharedBy/SharedOn/Sharedthrough/JoinedDate |

Add-form maxlengths exceed the columns for addresses (200 > 100) and city (100 > 50): SQL truncation error or silent truncation risk (the proc params are 200/50).

**Photo**: Add Donor posts to `DonorImageUpload` -> `SaveDonorImageFile` saves `StaticFilePath\Attachment\EcoSystem\DonorProfile\{client file name}` (overwrites, no type check on server) and the client name is stored. Profile posts to `EndUser/UploadFiles` with form fields `UserId` (= the **signed-in** user, also when an admin edits another donor) and `OldDonorProfileName` (client-supplied, deleted from disk); stored name `{name}_{UserId}.{ext}`. Displayed from `{DocBasePath}/Attachment/EcoSystem/DonorProfile/{Image}`. Data: 9 users have an Image; only 1 follows `_{UserId}.`; others e.g. `{name}_{M_d_yyyy hmmss AM}.jpg`.

**Messages** (title "Donor"): "Saved Successfully.", "Already Exist.", "Updated Successfully.", "Updated Falied."; image toasts (title "Image") as above; field messages "Please enter a valid email address.", "Please enter minimum 10 digits.", zip message.

### 1.4 D-A.20 Import wizard

**Screen** `AREA\Views\DonorDetails\ImportDonors.cshtml` (route `import-donors`; smart wizard "Donor Details Upload Wizard": Step 1 "Download Spreadsheet" link `~/export-donors`, Step 2 "Upload Completed Spreadsheet" `.xlsx`), JS `JS\pages\UserDetailsImport.js` (995 lines). Template file `MVC\wwwroot\ImportTemplete\DonorListImport.xlsx` (served by `ExportDonors` as `DonorList_{OrgId}.xlsx`, setting `FamilyModuleUpload:DonorImportTemplate`).

**Calls**: MVC `POST /DonorManagement/DonorDetails/UploadDonorFiles/` (returns `[{IsValidFile, IsDataUpload}]`); API `get-imported-user-details?OrgId` (preview), `donor-import-email-existscheck?Email` (per e-mail on blur), `POST user-details-import` (save; and again with `UserId` list for the edit-and-update path). Other MVC upload actions (`UploadFiles`, `ImportUserdetails`, `Testfordata`) are not called by this page.

**Flow and behaviour**
1. `UploadDonorFiles` (MVC, OrgId from MVC session): accepts only `.xlsx`; copies to `wwwroot\Donor_Import\{client name}` and `StaticFilePath\...\Userupload`; GemBox reads sheet; header row must equal `"First Name *","Last Name *","Gender * (M/F)","Email *","Date of Birth * (mm/dd/yyyy)","Phone Number * (numbers only) ","Join Date","Address 1","Address 2","City","State",...` (19 cells, `colcount == 18`); clears staging (`dbo.GetImportedUserDetails` ActionId 1 = `DELETE ImportedUserDetails WHERE OrgId`); DOB / Join Date converted with server culture to `MM/dd/yyyy`; writes rows via `Donor.SaveUploadDonorDetails` (300-row chunks, `$`-joined strings, first row removed) into `dbo.ImportedUserDetails` (blank phones -> NULL).
2. Preview: `get-imported-user-details` -> `dbo.GetImportedUserDetails` (ActionId 0): deletes fully empty rows, returns all staging rows of the org with Gender normalised (M/1/Male -> Male, F/2/Female -> Female, anything else -> ''), DOB/JoinedDate `MM/dd/yyyy`, phones formatted, `UserId` (staging id), `IsEmailExists`. Grid is editable (19 columns: First Name, Last Name, Gender, Email, Date of Birth, Phone Number, Join Date, Address 1, Address 2, City, State, Zip Code, Home Phone Number, Work Phone Number, Education Level, College Attended, Highschool Attended, Occupation, Interests). Rows with `IsEmailExists` highlighted.
3. Client validation before save (`SaveValidation`): First Name, **Last Name**, Email (`^\b[A-Z0-9._%-]+@[A-Z0-9.-]+\.[A-Z]{2,4}\b$`i), Gender (valid gender), Phone (min 10 digits), DOB required; zip, home and work checks commented out. Messages "This field is required.", "Please enter a valid email address.", "Please enter minimum 10 digits.", "Please enter a valid gender.", "Zip code must be 5 digits. Please enter 5 digits or in the format of zip+4.", "Email username is already used for another user." (on blur), toast "Please fill the mandatory fields." (title "Donor Import"). Gender sent as 3 Others / 2 Female / 1 otherwise; empty Join Date -> today; **WorkNumber is built from the `.homeNumber` inputs** (work number = home number).
4. `UserDetailsImport` (POST, `DMS_MyProfileController`, all columns `$`-joined; OrgId and CreatedBy from the form): per 300 rows -> `Donor.ImportDonorDetails` (`IsTruncate` = chunk offset); then per 50 returned e-mails POST to external OptionC `{OptionCapi}/V1/CLogin/ImportUserDetails`; `Donor.UploadDonors` for OptionC-known users (ActionId 0: overwrite name, gender, DOB, phone, `Password = NULL`, `DMSRoleId 9 -> 2 else 3`, IsOptionCUser 1) and for new users (ActionId 1: returns e-mail + decrypted password); background thread mails "Invitation from EcoSystem" with plain password (new) or invitation (OptionC). Returns `true` -> toast "Imported Successfully." -> `/donor-list`.
5. Edit-and-update path (`UserId` supplied): `Donor.UpdateImportDonordetails` per 300 rows (updates staging rows by staging `UserId`, `IsDMSUser 1`, `IsEmailExists 0`), then `dbo.RemoveDuplicateEmail(@OrgId)` (flags `IsEmailExists = 1` for e-mails duplicated inside the staging set or already a user whose home org is this org). Toast "Updated Successfully." and reload preview. (`dtDonors` is null on this path; mailing block dereferences it.)

**`Donor.ImportDonorDetails`** (WHILE + `dbo.system_PopString`, `@input_string varchar(8000)` = silent truncation of each column list beyond 8,000 chars; no transaction): first `UPDATE Ref_DonorDetails SET IsLastInsertedRow = 0 WHERE Createdby = @CreatedBy AND OrgId = @OrgId` (on every chunk). Per row: existing e-mail -> active member of org: listed as existing, `ImportedUserDetails.IsEmailExists = 1`; deleted home row in org: `IsDeleted = 0` (reactivates; trigger); deleted Ref row: `IsDeleted = 0`; else INSERT `Ref_DonorDetails` (InvitedBy/Createdby = admin, IsLastInsertedRow 1, **DMSRoleId and IsDMSAccess not set -> NULL / 0**) and add to `LastImporteddonors` (cleared first when `IsTruncate = 0`). New e-mail -> `GENERATEPWD`, state id looked up by `StateAbbr`, **default 33 (New York) when not found**, INSERT `UserDetails` (MasterUserId 1, DMSRoleId 3, IsDMSAccess 1, Gender = the number sent, DOB and JoinedDate from the strings, SameasPhysical 1, IsCreated 2, SharedBy 0, SharedOn now; PhysicalCountry / mailing not set), add to `LastImporteddonors`, and INSERT `Ref_DonorDetails` for the **same home org** (IsLastInsertedRow 1) - so every imported user has a duplicate membership row. Returns T0 new e-mails, T1 existing.
**Template header vs validation**: template marks Last Name optional in some variants ("Last Name" vs "Last Name *"); JS requires it.
**Data**: `dbo.ImportedUserDetails` 0 rows; `Donor.LastImporteddonors` 1 row (org 1104); 74 users have PhysicalState 33.

### 1.5 D-A.34 Subscription (Donor)

**Screen** `AREA\Views\EndUser\Subscription.cshtml` (route `subscription`, menu "Subscribe" for role 3), JS `JS\pages\Subscription.js` + inline `GetOrganizationHistory`. Cards per organisation (name "(id)", logo or no-image, Paid amount, Subscribe/Unsubscribe button, history eye, "Donate" link to `/donation?...` when org DMS on and MM id present = phase 3) and per group (Family Groups / Friends Groups sections; name, purpose, history, Subscribe/Unsubscribe).
**API literals**: `GetDMSSubscriptionDetails` (ActionId 1 list with OrgId; ActionId 2 group history with GroupId), `GetOrganizationHistory` (ActionId 3, OrgId), `UpdateOrgSubscription` (ActionId 1, OrganizationId, IsSubscribed), `UpdateGroupSubscription` (ActionId 2, GroupId, GMemberId, IsSubscribed).
**Controller -> procedure** (`DMS_MyActivitiesController`): `GetDMSSubscriptionDetails` and `GetOrganizationHistory` -> `Donor.GetDonorOrganizationDetails`; `UpdateOrgSubscription` / `UpdateGroupSubscription` -> `Donor.UpdateSubscription` with `IsSubscribed` **negated by the API** (`IsSubscribed == true ? false : true`), so the client sends the current state. DonorId from the query.
**Procedure behaviour**
- `Donor.GetDonorOrganizationDetails` builds #TempOrgId = Ref rows (`Isaccepted = 1`, not deleted) + home row (not deleted). ActionId 1: T0 organisations (IsSubscribed, id, "name (id)", Logo, address, phone, IsDMSAccess, PaidAmount = paid online org donations (`Donor.Donations EventId = 0 AND PaymentStatusId = 3`) + in-hand cash + accepted cheques + gift estimates for @OrgId only, MMOrganizationId, principal, IsOptionCSchool, ReferredOn, ReferredBy ("EDV Super Admin" when -1)); T1 invited organisations (Ref rows `Isaccepted = 0`: Ref_DonorId, org, principal, InvitedOn, InvitedBy) - used by Org View; T2 joined groups (StatusId 2, not exited/deleted: GroupId, name, IsFamilyGroup, Purpose, IsSuperAdmin, GMemberId, IsSubscribed). ActionId 2: group history (AcceptedOn; plus ReferredBy/ReferredOn when not the creator). ActionId 3: org history (Referred By "EDV Super Admin " / inviter / creator / "-", Referred Date, Joined Date). Other ActionId (4 from Org View): `UPDATE Ref_DonorDetails SET Isaccepted = @Status, JoinedOn = now WHERE Ref_DonorId AND DonorId`.
- `Donor.UpdateSubscription`: 1 -> `UserDetails.Issubscribed` when (DonorId, OrgId) is the home org, else `Ref_DonorDetails.Issubscribed`; 2 -> `DonorGroupMembers.Issubscribed WHERE GroupId AND GMemberId` (no DonorId check).
**Messages**: confirm "Do you want to Subscribe/Unsubscribe this organization?" / "... this group?"; toasts "Subscribed Successfully." / "Unsubscribed Successfully." / "... Failed." (titles "Group subscribe", org equivalent).
**Data**: UserDetails.Issubscribed 1: 505 / 0: 67; DonorGroupMembers.Issubscribed 1: 52 / 0: 1. Nothing else reads Issubscribed in the in-scope procedures (dashboard reads it; mail is off).

### 1.6 D-A.35 Donor rights (Admin) and promote / demote

**Screen** `AREA\Views\EndUser\DonorAccess.cshtml` (route `donor-access`, `EndUserController.DonorAccess`), title "Donor Rights Settings", inline script (also loads unrelated `report-individual-donor-list.js`). Grid Donor Name, Email, DMS Access Rights? (switch Deny/Access); Save sends CSV `Userlist`, `Dmsaccessrights`. **Not linked from any menu or page** (grep of `MVC` for `donor-access`/`DonorAccess` finds only the controller, view and route constant); reachable by URL only.
**API**: `GetDonorAccess?OrgId` -> `FetchDonorAccess` -> `Donor.GetDonorsListforRights`; `SaveDonorAccess?OrgId&ActionId=2&Userlist&Dmsaccessrights` -> `Donor.DonorAccessRights`.
**Procedures**: `GetDonorsListforRights(@OrgId)`: home rows (org, not deleted, `JoinedDate <> ''` i.e. has signed in at least once, DMSRoleId 3) + Ref rows (org, not deleted, `JoinedOn <> ''`, role 3): UserId, "Last,First", Email, IsDmsAccess. `DonorAccessRights` ActionId 2: WHILE over CSV; `UPDATE UserDetails SET IsDMSAccess` (home, role 3) else `Ref_DonorDetails.IsDMSAccess` (role 3). Effect: IsDMSAccess = 0 removes the membership from sign-in ("Your Account Has Been Deactivated..." when none left).
**Messages** (title "DMS Access Rights"): "Updated Successfully.", "Updated Failed.".
**Promote / demote**: see 1.2 (`update-donor-permission`, `Donor.UpdateDMSPermission`, `IsDMSRoleChanged`). Data: UserDetails.IsDMSRoleChanged 1: 14; JoinedDate NULL: 69 (excluded from the rights list); Ref JoinedOn NULL: 501 of 562 (excluded).

### 1.7 D-B.29 Groups (Donor) and organisation view

**Screens** (`AREA\Controllers\GroupInfoController.cs`)
- `group-add` `AddGroups(GroupId, Grouptype=1)` -> `AddGroups.cshtml` + `JS\pages\group-add.js` (1,892 lines) + `JS\validation\my-group.js`. Builds TempData `GroupLink` = `{DMSURL}Login/index?Sharedthrough=E("3")&SharedOn=E(today)&SharedBy=E(userId)&SharedGIdOrBId=E(groupId)&SharedEventId=E("0")&SharedOrgId=E(orgId)&IsDMSAccess=E("1")` (`EncryptionHelper.EDV_EncryptValue`, AES fixed salt, no expiry).
- `group-list` `GroupList(GroupId, GMemberId, GotoInvitation, Grouptype)` -> `GroupList.cshtml` + `group-add.js`; tabs Created Groups (ActionId 1), Invited (commented-out tab, `GetInvitedGroups('5')`), Referred Groups (ActionId 5), OptionC Groups (VMS route), Shared Events; group chat panel.
- `org-view` `OrganizationView(activeTab=1)` -> `OrganizationView.cshtml` + `JS\pages\organization-add.js` (171 lines).
- `organization-add` `OrganizationAdd(BusinessId)` -> `OrganizationAdd.cshtml`: broken (see section 4).
- `MailSentForNewMembers(groupDetails, SharedBy)` (MVC JSON, called by `group-add.js` line 1518): mails "Invited for Group" with the encrypted link to each selected e-mail.

**Add/Edit Group fields** (`AddGroups.cshtml`, `my-group.js`): Group Type radio Family 1 (default) / Friends 0 (type stored only on create); Group Name `txtgroupname` max 100, required; "Purpose of" `txtpurpose` textarea, required, no maxlength (column varchar(1000)); Email `txtemail` textarea, required, comma-separated, live check "Enter a valid email address." (`validateMultipleMailId`). Buttons Add Member (`CheckGroupMember` -> `CheckEmail`), "(View New Members)" (`new-groupmembers`), "(Invite Group link)" (copy, "Link Copied."), Save, Cancel. Members table: Action, Name, Email, Phone Number, Is Admin? (checkbox; creator checked and disabled), Relative Type (family groups only; options = `dbo.RelationTypes` ids 101,102,121,122,123,124 -> only 101 Mother and 102 Father exist), Invited Status. Info text: "When you click the button 'Add Member', please click on the save button to successfully add members to the group." New-member modal: Email, Invited By, Invited On, Select Member, Send Mail ("Select atleast one email address.", "Mail Sent Successfully.", "Mail sent Falied.").

**API literals in group-add.js**: `save-group` (POST), `save-groupmember` (POST), `CheckEmail`, `GetGroupDetails`, `GetCreatedGroupList` (ActionId 1 / 5), `GetGroupMembersList`, `update-group-operations` (ActionId 1 join/reject with Confirmation 2/other), `delete-group` (ActionId 3), `delete-group-member` (ActionId 4), `exit-group-member` (ActionId 2), `delete-newgroupmember`, `new-groupmembers`, `update-group-mailsent` (ActionId 1), `get-group-donations`, `GetSharedEventsByGroup` (ActionId 1 list, 2 history), `UpdateReadInvitation` (POST), `GetGroupMessages`, `SaveGroupChat`, `Deletechat`, `get-chatbot-notification`, `get-SMS-groups-details`. MVC `DonorManagement/GroupInfo/MailSentForNewMembers`. organization-add.js: `GetDonorOrganizationsDetails` (ActionId 1 list; ActionId 4 with Ref_DonorId, Status 1 join / 2 reject).

**Controller -> procedure** (`DMS_MyProfileController`; DonorId, InvitedBy, CreatedBy, OrgId all from the client)
- `save-group` -> `Donor.SaveGroupDetails` (returns `[code, new GroupId]`); `save-groupmember` -> calls `SaveGroup` (update) then `Donor.SaveGroupMemberDetails` ActionId 2; `CheckEmail` -> `SaveGroupMemberDetails` ActionId 1; `delete-newgroupmember` -> ActionId 3 (else branch).
- `GetCreatedGroupList` / `GetGroupMembersList` (ActionId 2) / `GetGroupDetails` (ActionId 3) -> `Donor.GetGroupViewList`.
- `update-group-operations`, `delete-group-member`, `delete-group`, `exit-group-member` -> `Donor.GroupOperations` (**`ExitGroupMember` adds `GMemberId` typed `bit`**, so any id becomes 1).
- `new-groupmembers` -> `Donor.GetNewGroupMembers`; `update-group-mailsent` -> `Donor.MailSentUpdateNewMembers`; `get-group-donations` -> `Donor.GetGroupDonationByGroupAdmin`; `GetSharedEventsByGroup` -> `Donor.GetSharedEventsByGroup`; `UpdateReadInvitation` (`DMS_LogInController`) -> inline `UPDATE [Donor].[DonorGroupMembers] SET IsReaded=1 WHERE GroupId={int} AND GMemberId={int}`.
- `GetDonorOrganizationsDetails` -> `Donor.GetDonorOrganizationDetails` (1.5).

**Procedure behaviour**
- `Donor.SaveGroupDetails`: GroupId 0 and name/purpose not empty -> INSERT `GroupsDetails` (CreatedBy, OrgId, IsFamilyGroup = type) and creator member row (IsGroupAdmin 1, StatusId 2, IsSuperAdmin 1, accepted now, Email from UserDetails); else UPDATE name, purpose, image **without any owner check** (IsFamilyGroup not updated).
- `Donor.SaveGroupMemberDetails`: ActionId 1 (CSV e-mails, `system_PopString` on ','): e-mail of an existing user -> returned with `IsExistGroupMember` (1 when already invited/joined or pending new-member mail); unknown e-mail -> INSERT `Donor.Ref_NewGroupMemberDetails` (GroupId, Email, InvitedBy = @DonorId) and a `DonorGroupMembers` placeholder (DonorId 0, StatusId 1, IsNewToSystem 1, Email) **immediately (before Save)**; T1 pending new members (IsEmailSent 0). ActionId 2 (CSV ids / admin flags / e-mails / relation types): new DonorId -> INSERT member StatusId 1 (Invited), InvitedBy; existing with StatusId 3 or 4 -> re-invite (StatusId 1, clears exit/reject); deleted (StatusId 5) -> re-invite; else update IsGroupAdmin, RelationType. ActionId other -> `DELETE Ref_NewGroupMemberDetails WHERE Id AND GroupId AND IsEmailSent = 0` (placeholder member row is not removed).
- `Donor.GetGroupViewList`: 1 created groups (creator = @DonorId, joined) with active member count and unread chat count; 2 members of a group (any status, not deleted): name (always FirstName only: `LastName <> null` bug), StatusName (1 Invited, 2 Joined, 3 Rejected, else Exited), cash given and gift estimate from `Donor.OverAllDonations`, ExitDate, SpentDays; 3 group header + members (StatusId 1 or 2, not new-to-system, not deleted) with RelationType + relation list; 5 referred groups = invitations (StatusId 1) UNION joined groups not created by @DonorId.
- `Donor.GroupOperations`: 1 -> Confirmation 2: StatusId 2 + AcceptedDate, else StatusId 3 + RejectedDate (by GroupId + GMemberId; no check it is the caller's row); 2 (exit/remove) -> if caller is group admin and the row is the caller: StatusId 4, IsGroupMemberExit 1, then the earliest-invited joined non-admin becomes admin; if caller is admin and the row is another member: StatusId 4, RemovedBy; if caller is not admin: StatusId 4 for the row; 3 -> `GroupsDetails.IsDeleted = 1, DeletedBy` (no owner check); 4 -> member `IsDeleted 1, StatusId 5, DeletedBy`.
- `Donor.GetNewGroupMembers`: pending `Ref_NewGroupMemberDetails` (IsEmailSent 0) with inviter name. `Donor.MailSentUpdateNewMembers` ActionId 1: CSV -> `IsEmailSent`, `EmailSentOn`.
- Joining by link: `Login/index` decrypts the query; registration `Donor.DonorRegister` with `@SharedGIdOrBId` sets `DonorGroupMembers.IsNewToSystem = 0, DonorId = new user` for the matching pending e-mail (member stays StatusId 1 and must Join in Referred Groups). Phase 0 `usp_Registration_Manage` does not do this.
- `Donor.GetGroupDonationByGroupAdmin(@GroupId)`: donations made as group (DonorTypeId 2) from `Donor.EventFundedDonations` (+ `Event.Events` names), `Donor.OrganizationFundedDonations` (+ `OrgDonationPurposeCategory`), `Donor.InKindDonations` (+ `Event.InKindRequests`); no caller check. Depends on phase 2 donation tables.
- Organisation view: Referred grid = T0 (Org ID, Organization Name, Principal Name, Address, City, Country, Zip Code, Phone Number, Referred On, Referred By); Invited grid = T1 (Org ID, Organization Name, Principal Name, Invited Date, Invited by, Status Join/Reject; confirm "Are your sure want to join this organization ?" / "Are your sure Reject this organization?"); ActionId 4 updates `Isaccepted` (1 joined, 2 rejected); toast "{Joined |Rejected } Successfully." title "Organization Details", reload `/org-view?activeTab=` after 3 s.

**Group messages** (titles "Group", "Group Details", "Group Member", "New Group Member"): "Saved Successfully.", "Saved Falied.", "Deleted Successfully.", "Deleted Falied.", "Exited Successfully.", "Exit Falied.", "Joined Successfully.", "Rejected Successfully.", "Rejected Falied.", "Group Member Exists Already" (title, list of e-mails), "Link Copied.", confirms "Are you sure to delete the group?", "Are you sure to exit?", "Are you sure want to join this group ? ", "Are you sure Reject this group?".

**Data**: `Donor.GroupsDetails` 21 (Family 17 incl. 1 deleted, Friends 4; 9 orgs; no image; no OptionC groups; creator always a member; max purpose 35 chars, max name 20); `Donor.DonorGroupMembers` 53 (StatusId 1: 23, 2: 28, 3: 1, 5: 1; StatusId 4 none; placeholders IsNewToSystem 1 / DonorId 0: 14; IsGroupAdmin 1: 21; IsSuperAdmin NULL 15 / 0 17 / 1 21; RelationType NULL 38 / 0 15; no duplicate (GroupId, DonorId>0); 1 member whose org differs from the group's org); `Donor.Ref_NewGroupMemberDetails` 15 (IsEmailSent 1: 14, 0: 1); `Donor.ChatGroup` 0, `Donor.ChatReadStatus` 0, `Donor.BusinessDetails` 0, `Donor.DonorBusinessMembers` 0; `Donor.EventsSharedViaGroup` 14.

---

## 2. Tables

Column notation: type(length), NN = NOT NULL, DF = default. Row counts from `sys.partitions` on 2026-11-16.

| Table (rows) | Columns | Keys / indexes | Triggers |
|---|---|---|---|
| `dbo.UserDetails` (572) | UserId int IDENTITY NN; OrgId int NN; MasterUserId int NN; FirstName varchar(50) NN; MiddleName varchar(50); LastName varchar(50); Gender int; Image varchar(250); Email varchar(50) NN; Password varbinary(128); PhoneNumber varchar(128); DOB datetime; DMSRoleId int; EMSRoleId int; VMSRoleId int; IsDMSAccess bit DF 0; IsEMSAccess bit DF 0; IsVMSAccess bit DF 0; CreatedDate datetime NN; ModifiedDate datetime; LastLoginDate datetime; CreatedBy int NN; SharedBy int; SharedOn datetime; Sharedthrough int; SharedGIdOrBId int; PhysicalAddress1/2 varchar(100); PhysicalCity varchar(50); PhysicalZipCode varchar(10); PhysicalState int; PhysicalCountry int; SameasPhysicalAddress bit; MailingAddress1/2 varchar(100); MailingCity varchar(50); MailingZipCode varchar(10); MailingState int; MailingCountry int; IsCreated int; IsDeleted bit DF 0; JoinedDate datetime; Issubscribed bit DF 1; MM_UserId int; IsLastInsertedRow bit NN DF 0; SharedEventId int; IsOptionCUser bit DF 0; OptionCUserId int; IsPublicUserSignUp bit DF 0; IsDMSRoleChanged bit DF 0; Priority bit DF 0; HomeNumber, WorkNumber varchar(150); EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests varchar(250); IsVMSRoleChanged int DF 0; PasswordEncrypted varbinary(512) (phase 0) | PK clustered UserId; IX_UserDetails_Email (phase 0); IX_UserDetails_OrgId_LastName (OrgId, LastName, FirstName, UserId) INCLUDE (Email, IsDeleted) (created today, parish script); no FK, no unique e-mail | `dbo.EDV_SSOUserInsert` AFTER UPDATE, **enabled**: when Email, FirstName, LastName, Password, OrgId or IsDeleted is updated, reads one row from INSERTED (single-row assumption), runs `Donor.GetUserRoleAndAccess`, and for users in view `dbo.UserAccessforSSO` (164 users: OrgKey 0 orgs) inserts/updates/deletes `optionccom_sso.dbo.SSOUsersDetails/SSOUserAccess`; on Password update also writes the password into `optionccom.dbo.Users_BASE`, `optionccom_ffis.dbo.Users_BASE`, `OPTIONCMM.dbo.Users_BASE`, `optionccom_chms.dbo.UserDetails` and **`optionccom_catholicsoft.dbo.UserDetails`**. All these databases exist on the dev server. `dbo.SSOUserInsert` AFTER UPDATE: same purpose, **disabled** |
| `dbo.Organizations` (104) | Dms_OrgId int; OrganizationId int IDENTITY NN; ExternalOrgId int; OrgKey int; DMSStartDate date; DMSEndDate date; IsDMSAccess bit; CreatedDate date; LastUpdatedDate date; OrganizationName varchar(250) NN; OrgType int; OrgAddress varchar(300); OrgCity varchar(100); OrgState varchar(50); OrgPostalCode varchar(20); OrgCountry varchar(50); OrgMainPhone varchar(20); OrgFax varchar(20); SchoolEMail varchar(50); ReferredBy int; PrincipalTitle varchar(25); PrincipalFirst varchar(20); PrincipalLast varchar(30); IsVMSAccess bit; IsEMSAccess bit; IsOptionCSchool bit; Logo varchar(100) | PK clustered OrganizationId only; no unique SchoolEMail | none |
| `Donor.Ref_DonorDetails` (562) | Ref_DonorId int IDENTITY NN; DonorId int NN; OrgId int NN; InvitedBy int NN; InvitedOn datetime NN; IsDeleted bit DF 0; Createdby int; IsLastInsertedRow int DF 0; Isaccepted int DF 0; Issubscribed bit DF 1; JoinedOn datetime; DMSRoleId int; IsDMSAccess bit DF 0; IsOptionCUser bit DF 0; OptionCUserId int; IsDMSRoleChanged bit DF 0 | PK clustered Ref_DonorId; IX_Ref_DonorDetails_DonorId (phase 0); no FK, no unique (DonorId, OrgId) | none |
| `Donor.GroupsDetails` (21) | GroupId int IDENTITY NN; GroupName varchar(100) NN; GroupImage varchar(100); CreatedBy int NN; CreatedDate datetime NN; DeletedBy int; IsDeleted bit DF 0; OrgId int NN; Purpose varchar(1000); IsFamilyGroup bit DF 0; IsOptionCGroup bit DF 0; OptionCGroupId int; IsOptionCSystemGroup bit; IsOptionCSchoolGroup bit | PK clustered GroupId only | none |
| `Donor.DonorGroupMembers` (53) | GMemberId int IDENTITY NN; GroupId int NN; DonorId int NN; IsGroupAdmin bit DF 0; InvitedAlready bit DF 0; StatusId int NN (1 Invited, 2 Joined, 3 Rejected, 4 Exited/Removed, 5 Deleted); InvitedDate, AcceptedDate, RejectedDate datetime; IsGroupMemberExit bit DF 0; ExitDate datetime; Reason varchar(200); Deletedby int; IsDeleted bit DF 0; IsNewToSystem bit DF 0; IsMailSent bit DF 0; Email varchar(50); InvitedBy int; RemovedBy int; IsSuperAdmin int; IsReaded bit DF 0; Issubscribed bit DF 1; RelationType int | PK clustered GMemberId only | none |
| `Donor.Ref_NewGroupMemberDetails` (15) | Id int IDENTITY NN; GroupId int NN; Email varchar(50) NN; InvitedBy int NN; InvitedOn datetime; IsEmailSent bit DF 0; EmailSentOn datetime | PK clustered Id | none |
| `dbo.ImportedUserDetails` (0) - import staging | UserId int IDENTITY NN (staging row id); OrgId int NN; FirstName, LastName varchar(50); Gender varchar(50); Email varchar(150); PhoneNumber varchar(128); DOB varchar(50); PhysicalAddress1/2 varchar(100); PhysicalCity varchar(50); PhysicalZipCode varchar(20); PhysicalState varchar(10); JoinedDate varchar(150); HomeNumber, WorkNumber varchar(150); EducationLevel..Interests varchar(250); OptionCUserId int; OptionCRoleId int; IsDMSUser bit; IsVMSUser bit; HasError bit DF 0; IsEmailExists bit | PK clustered UserId | none |
| `Donor.LastImporteddonors` (1) - revert list | UserId int; Email varchar(max); Firstname, Lastname varchar(250); OrgId int (all nullable) | heap, no key | none |
| `dbo.States_Full` (69) | ID int IDENTITY NN; StateAbbr varchar(2); StateName varchar(25); CountryID int; IsState bit (1: 66, 0: 3) | none (heap) | none |
| `dbo.Countries` (233) | ID int IDENTITY NN (max 432); Country varchar(50) NN; CountryCode varchar(4); IsEnabled bit NN (all 233 enabled) | none (heap) | none |
| `dbo.Country` (232) / `dbo.State` (69) | created today by parish scripts: Id int NN, Name nvarchar(60) NN, Code nvarchar(4), IsActive bit DF 1 / Id, CountryId, Code, Name, IsState, IsActive | PK_Country, UX_Country_Name / PK_State, IX_State_CountryId | none; not used by any legacy Donor procedure |
| `dbo.RelationTypes` (20) | RelationId int IDENTITY NN (101-120); RelationType varchar(50) NN (Mother, Father, Paternal Grandmother, "dmother", "dfather", Aunt, Uncle, Step Parent, Sister, Brother, Stepsister, Stepbrother, Tuition Sponsor, Maternal Grandmother, Maternal Grandfather, Father/Mother, Neighbor, GrandParents, Friend, Cousin) | PK RelationId | none |
| `dbo.MattMoneyDetails` (86) | OrganizationId int NN; MMOrganizationId int NN; FuzeId varchar(100) NN; MerchantId varchar(100) NN; LastUpdatedDate date; IsAchEnable bit DF 0 | PK OrganizationId | none (read by org edit, subscription) |
| `dbo.ChatbotSettings` (1) | ExpiredHours (group chat retention) | | none |
| Views read | `Donor.DonorDetails` (donor list), `dbo.UserOrganizationsAndAccess` (UNION of UserDetails, Ref_DonorDetails, Volunteer, Ref_EventManagerDetails), `dbo.UserAccessforSSO` (trigger), `Donor.OverAllDonations`, `Donor.EventFundedDonations`, `Donor.OrganizationFundedDonations`, `Donor.InKindDonations` | | |

**Data facts**
- Users: 572; DMSRoleId NULL 103, 0 1, 1 1, 2 118, 3 349; IsDeleted 1: 8; IsDMSAccess 0: 102; IsOptionCUser 1: 13; IsPublicUserSignUp 1: 18; CreatedBy -1 (made by org create): 82; duplicate e-mail: 1 (two rows); max e-mail length 39; legacy Password NULL: 2.
- Gender values in use: NULL 168, **0 248**, 1 143, 2 13; value 3 (Others) never stored.
- PhoneNumber: NULL 171, all others exactly 10 digits (no formatting stored). Home/Work numbers stored on 6 rows each.
- DOB NULL 184; JoinedDate NULL 69; LastName empty 0.
- PhysicalCountry: NULL 292, 0 19, 1 (US) 253, ids 233/234/235/238/246 on 1 row each (most are not valid `Countries.ID` values in use by the add form, which sends Countries.ID); PhysicalState NULL 227, 33 (NY, the import default) 74; SameasPhysicalAddress NULL 191 / 0 65 / 1 316.
- Sharedthrough: NULL 484, 0 12, 3 (e-mail link) 59, 5 (admin add) 17. IsCreated: NULL 469, 2 93, other ids 10.
- Home org not in `dbo.Organizations`: 88 users over 9 OrgIds (e.g. 1030: 37, 1020: 32, 1: 10); 1 matches an ExternalOrgId.
- Memberships (`Donor.Ref_DonorDetails`): 562 rows, 458 donors, 92 orgs; Isaccepted 0: 501, 1: 61; DMSRoleId NULL 25 (import of existing users), 2 117, 3 420; IsDMSAccess 0: 27; IsDeleted 1: 5; IsLastInsertedRow 1: 10; duplicate (DonorId, OrgId) groups: 44; **384 rows repeat the user's home org** (import and org create add a Ref row for the home org); orphan DonorId (no user): 103; orphan OrgId (no organisation): 147; InvitedBy -1: 56, 0: 470, >0: 36; JoinedOn NULL 501.
- How a donor's organisations are recorded: home org = `UserDetails.OrgId` (+ `DMSRoleId`, `IsDMSAccess`, `IsDeleted`, `Issubscribed`); every other org = a `Ref_DonorDetails` row (role, flag, accepted, subscribed, deleted per org). The donor list, delete, promote, rights and subscription procedures all branch "home row first, else Ref row".
- Profile photo: `UserDetails.Image` holds only the file name (9 rows); files live under `StaticFilePath\Attachment\EcoSystem\DonorProfile`. Org logo: `Organizations.Logo` file name (7 rows) under `...\NonOptionCOrganizationLogo`.

---

## 3. Defects and security holes (decision per skill section 5)

| # | Finding (evidence) | Decision |
|---|---|---|
| 1 | No role or ownership check on any in-scope API; DonorId, OrgId, UserId, CreatedBy, InvitedBy, IsAdmin, RoleId come from the browser (`DMS_MyProfileController`, `DMS_SuperAdminController`, `DMS_LogInController`, `DMS_MyActivitiesController`). Any signed-in user can edit any profile, delete donors, promote to admin, change org licences, delete any group | Fix: scope from token; SuperAdmin-only org endpoints; Admin endpoints check the org of the token and the target's membership; donor endpoints use the token UserId |
| 2 | `Donor.GetDonorDetails` returns the encrypted `Password` and full profile of every donor to the browser | Fix (never return passwords; list returns list columns only) |
| 3 | `dbo.SaveOrganizations` returns the plain generated password, and for an existing user the **decrypted existing password**; the page mails it via anonymous `Login/SentPasswordToAdmin` | Fix: no password in any result; mail off |
| 4 | `SaveDonorDetails` / import mail the plain generated 6-char password ("Invitation from EcoSystem"); `GENERATEPWD` passwords are weak (3 letters/symbols + 3 digits) and checked for uniqueness by decrypting every password | Fix: no generated password mailed; first password per owner answer (Q2) |
| 5 | State-changing GETs: `save-organization`, `get-ecosystem-accessrights` ActionId 2, `delete-donor`, `update-donor-permission`, `revert-donor-details`, `updatedonorprofile`, `save-donor-info`, `SaveDonorAccess`, `UpdateOrgSubscription`, `UpdateGroupSubscription`, `update-group-operations`, `delete-group`, `delete-group-member`, `delete-newgroupmember`, `update-group-mailsent`, `GetDonorOrganizationsDetails` ActionId 4 | Fix (POST/PUT/DELETE) |
| 6 | Photo upload: client file name used as the stored name (`SaveDonorImageFile` overwrites another donor's photo); profile upload deletes a client-supplied `OldDonorProfileName` (path traversal / arbitrary delete) and names the file with the editor's UserId; logo upload deletes a wrong path (`GetFileNameWithoutExtension`) and names by a guessed next org id; type check only in JS; no size limit | Fix (D-A.39): server-generated names under `ApplicationFilePath:Doc_BasePath`, content and size check, delete only the owned old file |
| 7 | Import file copied to public `wwwroot\Donor_Import\{client name}` and `Userupload`, never cleaned | Fix (D-A.39): no public copy; parse in memory or private folder |
| 8 | Import contract (D-A.40): three upload actions with different header sets; `$`-joined columns (a `$` in a cell shifts all columns); `system_PopString` `varchar(8000)` truncates long chunks silently; first row removed unconditionally; dates parsed with server culture; `IsTruncate` = chunk offset; `IsLastInsertedRow` reset on every chunk; `dtDonors` null on edit path; staging per org shared by concurrent admins | Fix: one header set, typed table-valued parameter, explicit date format `MM/dd/yyyy`, validation server side, batch id per upload |
| 9 | Import sends WorkNumber built from the Home Number inputs (`UserDetailsImport.js` lines 711-715) | Fix |
| 10 | Import of an existing user adds a `Ref_DonorDetails` row with `DMSRoleId NULL`, `IsDMSAccess 0` (25 NULL-role rows exist); new users get a second Ref row for their own home org (384 such rows) | Fix: role 3, access 1, no duplicate home membership; existing rows left as they are |
| 11 | Import state lookup defaults to 33 (New York) when the abbreviation is unknown (74 users have 33) | Fix: unknown state = NULL with a validation message (owner may prefer copy; follow legacy otherwise) |
| 12 | `SaveDonorDetails` stores `PhysicalCountry = 1` and `MailingCountry = 1` regardless of the posted values | Fix (store the posted country) |
| 13 | Add-donor form maxlengths exceed columns (addresses 200 vs 100, city 100 vs 50); `UpdateDonorProfile @PhoneNumber varchar(10)`, `@RoleId varchar` (1 char) | Fix: limits = column sizes (100 / 50) |
| 14 | State and country dropdowns skip the first entry (`for (var i = 1; ...)` in donor-add.js and EndUserProfile): Alabama and the first country cannot be chosen | Fix |
| 15 | Profile cannot show or keep Gender "Others" (radio commented out in EndUserProfile), so saving a profile with gender 3 posts no gender | Fix (offer Male / Female / Others as Add Donor does) |
| 16 | Adding one donor (`SaveDonorDetails`) clears `Donor.LastImporteddonors` for the org, silently removing the revert list | Fix: the revert list belongs to the last import only (a manual add does not change it) |
| 17 | Revert (`GetDonorDetailstorevert` ActionId 2) hard-deletes `dbo.UserDetails` rows (cursor, no transaction), leaving group members, reset requests, Ref rows in other orgs orphaned; `IsHaveRevert` counts globally for user 1 | Fix: set-based, one transaction, soft delete (`IsDeleted = 1`) of the imported accounts and their memberships in that org; donors with a donation excluded (as legacy) |
| 18 | `DeleteDonorDetails` on a home-org donor sets `UserDetails.IsDeleted = 1` (deletes the whole account, all orgs) and fires the SSO trigger; no check the target is a donor | Copy the rule (home = account delete) but check role 3 on the server and handle the trigger per Q1 |
| 19 | `UpdateDonorProfile` admin branch only changes `DMSRoleId` when the editor is SuperAdmin; email is updated although the field is disabled; no org filter (`--and OrgId`) | Fix: donor edits own profile (token); Admin edits donors of the token org; e-mail not editable (as the UI) |
| 20 | Donor list OR-logic (`IsDeleted = 0 OR rdd.IsDeleted = 0`, `OrganizationId = @OrgId OR rdd.OrgId = @OrgId`) lists donors deleted in this org; GROUP BY over all columns; whole set returned (D-A.44) | Fix: membership of the token org only, paged/sorted/searched in SQL |
| 21 | `ExitGroupMember` passes `GMemberId` as `bit`: a non-admin exit updates member id 1 (wrong row) | Fix |
| 22 | Group operations without ownership: anyone can update/delete any group, accept/reject any invitation, change any member's subscription (`UpdateSubscription` ActionId 2 by GMemberId only), mark any invitation read (inline SQL) | Fix: group admin / own member row from token |
| 23 | `SaveGroupMemberDetails` ActionId 1 creates invitation rows on "Add Member" before Save; delete of a pending new member leaves the placeholder `DonorGroupMembers` row (DonorId 0) | Fix: invitations created on Save; delete removes both |
| 24 | Names in group lists always show FirstName only (`U.LastName <> null` is never true) | Fix ("Last, First") |
| 25 | Relation type list asks for ids 101,102,121-124; only 101 Mother and 102 Father exist | Question Q6 |
| 26 | Group invite link: AES with fixed salt, no expiry or integrity (`EDV_EncryptValue`), SharedBy from the client in `MailSentForNewMembers`; mail HTML unescaped | Fix: signed, expiring token (phase 0 link-share protocol); mail off |
| 27 | Org create/update: no transaction; e-mail uniqueness by `SchoolEMail` decides insert vs update (creating an org with an existing org's e-mail returns -99 and the page still says "Organization added Successfully." because it only checks `result != ""`); 4 duplicate SchoolEMail values exist | Fix: explicit create vs update, typed failure, one transaction |
| 28 | Org create requires EMS on and DMS or VMS (JS only); EMS/VMS flags irrelevant to a standalone Donor | Drop the EMS/VMS rule and flags from the UI (leave columns); DMS flag and dates kept |
| 29 | `GetSuperAdminDashboardDetails` receives `IsOptionCOrganization` but declares `@OrgKey` (default 1, 13 orgs); non-OptionC orgs created by the screen have OrgKey 0 | Fix: org list not split by OptionC (all orgs) |
| 30 | `GetEcoSystemAccessRights` ActionId 1 lists only orgs whose end date is today or later, so an expired org cannot be re-enabled from that screen (only from Edit) | Copy (follow legacy) unless owner says otherwise |
| 31 | `GetDonorAddDetails` is anonymous | Fix: lookups behind `[Authorize]` except where sign-up needs them |
| 32 | `GetDonorsListforRights` excludes donors who never signed in (`JoinedDate <> ''`); JS ignores failures | Copy the rule (follow legacy) |
| 33 | `SaveOrganizations` / `SaveDonorDetails` / `ImportDonorDetails` / `DonorRegister` reactivate deleted accounts (`IsDeleted = 0`) | Copy for admin add/import within the same org (legacy rule); phase 0 already forbids it for public sign-up |
| 34 | Cursors, WHILE loops, `system_PopString` CSV parsing, `READ UNCOMMITTED`, `SELECT *` in all in-scope procedures | Fix (set-based, TVP, rule 0.28) |
| 35 | `dbo.EDV_SSOUserInsert` writes to six other databases (incl. the read-only legacy `optionccom_catholicsoft`) when profile name/e-mail/IsDeleted change | Defer the integration (skill 5); how to stop it is Q1 |
| 36 | Message typos: "Falied", "Are your sure", "Select atleast", "Reffered" | Fix (Title Case catalog texts) |

---

## 4. Out of scope or dead (with evidence)

| Item | Evidence | Decision |
|---|---|---|
| Group chat (`GetGroupMessages`, `SaveGroupChat`, `Deletechat`, `get-chatbot-notification`, `Donor.GetGroupMessage`, `Donor.GetGroupNotificationCount`, unread counts in `GetGroupViewList`) and General Settings chat hours (`save-chat-delete-time`, `dbo.GetGroupChatDeleteTime`, `dbo.ChatbotSettings`) | Live code in `group-add.js` and `GeneralSetting.cshtml`, but `Donor.ChatGroup` 0 rows and `Donor.ChatReadStatus` 0 rows (never used) | Drop per brief (phase 0 already dropped the chat purge); the SuperAdmin menu row `/general-settings` (003) then has nothing to show - Q5 |
| Business groups (`save-business`, `GetCreatedBusinessList`, `GetBusinessDetails`, `save-businessmember`, `Donor.SaveBusinessDetails`, `Donor.GetBusinessViewList`) | Only caller is the broken `OrganizationAdd.cshtml`; `Donor.BusinessDetails` 0, `Donor.DonorBusinessMembers` 0 | Drop |
| `organization-add` screen (`OrganizationAdd.cshtml`) | Calls `SaveBusiness`, `SaveBusinessMembers`, `UpdateBusiness`, `AddMember`, `btnsentMailToGMembers` that exist in no script under `wwwroot\assets` (grep), no route in `DMS_Routings` for it; `organization-add.js` only holds the org-view functions | Drop |
| OptionC groups (`get-SMS-groups-details`, `get-groups-members`, tab "OptionC Groups" on donor list and group list; `GetOptioncgroups` in group-add.js is hard-coded to a test user/org) | Routes in `API\Models\VMS_CommonVariables.cs` (Volunteer); no `IsOptionCGroup` group exists (21 groups, all 0) | Drop (Volunteer ignored, no OptionC link) |
| OptionC organisations and external calls on org save (`V1/CLogin/SchoolSearh`, `V1/EVD/OrganizationInfo`, `V1/EVD/update-evd-access`, `V1/EVD/update-multiple-org-evd-access`), OptionC branch of `SaveOrganizations` (`@OrgKey = 1` cascade) | Donor is standalone (owner 2026-11-14); OrgKey never passed by the API | Drop (create non-OptionC organisations only; existing OptionC rows stay) |
| MattMoney registration on org create (`{MMAPIurl}api/MMUpdateOrgDetails`, `dbo.UpdateMMSettings`) and the MattMoney tab | Payment provider deferred (D-A.29, D-B.34) | Defer (phase 3); show stored MM ids read-only or not at all |
| OptionC user lookup in import (`{OptionCapi}/V1/CLogin/ImportUserDetails`, `Donor.UploadDonors` ActionId 0 incl. `Password = NULL`, role 9 -> 2) | External OptionC system | Drop; `UploadDonors` ActionId 1 (return passwords for mail) dropped with mail |
| Welcome / invite mails (import, add donor, org admin, group invitation `MailSentForNewMembers`, `update-group-mailsent`) | Mail off (PHASES open item 4) | Defer; keep `IsEmailSent` bookkeeping only if Q3 says so |
| `Donor.RevertImportData` | No caller in `LEG` (grep) | Drop |
| MVC `UploadFiles`, `ImportUserdetails`, `Testfordata` import actions, `SaveDonorInfo` (MVC, mis-mapped to `FetchDonorInfo`), `GetDonorDetails` demo action | Not called by `UserDetailsImport.js` / donor-add.js | Drop |
| Org stat cards / `OrganizationInfo`, `OrganizationDetails`, `Mattmoney` views (`MVC\Views\Organization`) | Static mock-ups, no data binding | Drop |
| Shared events by group (`GetSharedEventsByGroup`, `Donor.GetSharedEventsByGroup`, `Donor.EventsSharedViaGroup` 14 rows, Shared Events tab) | Event sharing (D-B.6/D-B.7 family, phase 4) | Move to phase 4 |
| Group donations modal (`get-group-donations`, `Donor.GetGroupDonationByGroupAdmin`) | Reads donation tables and `Event.Events` / `Event.InKindRequests` (phase 2 data) | Build in phase 1 only if phase 2 tables are reused as-is, else phase 2 - Q7 |
| Super admin dashboard counters, Default Survey, Survey Report | D-A.15/16 (phase 7), surveys (phase 5) | Out of phase 1 (only the org list with the Edit link belongs to D-A.17) |
| Donor Rights screen (`donor-access`) | Not linked from any menu or page (grep) | Build per MAPPING D-A.35, but it needs a menu entry (not in 003) - Q4 |

---

## 5. Questions the legacy cannot answer

1. **SSO trigger.** `dbo.EDV_SSOUserInsert` (enabled) fires on profile edits (FirstName, LastName, Email), account delete and revert-by-update (IsDeleted), and writes into `optionccom_sso` and, on password updates, into `optionccom_catholicsoft`, `optionccom_chms`, `optionccom`, `optionccom_ffis`, `OPTIONCMM` (all exist on the dev server; 164 users are in its scope). The rules say never write to `optionccom_catholicsoft` and SSO is a deferred integration. Disable the trigger in `optionccom_ed` by script (recommended), or keep it and accept the cross-database writes?
2. **First password of a donor added by an Admin or imported** (legacy mailed a generated password; mail is off). Recommended: the account is created without a usable password and the donor uses Forgot Password (when mail is on) or the Admin sets an initial password shown once; or generate one and show it to the Admin once.
3. **Group invitation by e-mail with mail off**: keep the pending-invite records (`Ref_NewGroupMemberDetails`) and the copyable invite link only (recommended), or block "invite new e-mail" until SMTP is supplied?
4. **Donor Rights screen** is not reachable in the legacy menu. Add it to the Admin menu (new `Donor.Menu_List` row), or drop D-A.35's rights screen and keep only promote/demote?
5. **General Settings** (SuperAdmin) only holds the group-chat retention hours; with chat dropped, remove the seeded menu row `/general-settings` (recommended) or keep an empty page?
6. **Relation types for family groups**: the legacy offers ids 101, 102, 121-124, of which only Mother and Father exist. Offer all 20 `dbo.RelationTypes` rows, or only Mother / Father as the legacy actually shows?
7. **Group donations modal** depends on donation tables built in phase 2: build it in phase 1 on the existing legacy tables, or move it to phase 2?
8. **New organisation's first Admin name**: the legacy creates "Admin Admin" (66 such rows). Keep (follow legacy) or add First/Last Name fields to the form?
9. **Existing-user org create**: when the org e-mail already belongs to a user, the legacy makes that user Admin of the new org (Ref row). Keep this (follow legacy) - confirm only because it grants admin rights to an existing account by e-mail match.

---

## 6. Coverage list

### 6.1 API routes in scope (legacy -> phase-1 decision)
```
get-organizationSetup            DMS_SuperAdmin.GetOrganizationList        dbo.GetOrganizations                     build (no OptionC)
save-organization                DMS_SuperAdmin.SaveOrganization           dbo.SaveOrganizations (+UpdateMMSettings) build (no MM, no OptionC)
superadmin-dashboard-details     DMS_SuperAdmin.GetSuperAdminDashboardDetails dbo.GetSuperAdminDashboardDetails     org list build; counters phase 7
get-ecosystem-accessrights       DMS_SuperAdmin.GetEcoSystemAccessRights   dbo.GetEcoSystemAccessRights             build (DMS flag)
save-chat-delete-time            DMS_SuperAdmin.SaveChatDetleteTime        dbo.GetGroupChatDeleteTime               drop (chat)
/SuperAdmin/Organization/UploadFiles  MVC (logo)                           -                                        build (fixed upload)
Login/SentPasswordToAdmin        MVC mail                                  -                                        drop (mail off)
donor-details                    DMS_LogIn.GetDonorDetails                 Donor.GetDonorDetails (+view Donor.DonorDetails, Donor.GetDonorsByOrganization) build
individual-donor-details         DMS_LogIn.GetIndividualDonorDetails       Donor.GetIndividualDonorDetails          build
delete-donor                     DMS_MyProfile.DeleteDonor                 Donor.DeleteDonorDetails                 build
update-donor-permission          DMS_MyProfile.UpdateDonorPermission       Donor.UpdateDMSPermission                build
fetch-revert-donor-details       DMS_LogIn.FetchRevertDonorDetails         Donor.GetDonorDetailstorevert (1)        build
revert-donor-details             DMS_LogIn.RevertDonorDetails              Donor.GetDonorDetailstorevert (2)        build
GetGroupMembersList              DMS_MyProfile.GetGroupMembersList         Donor.GetGroupViewList (2)               build
delete-group                     DMS_MyProfile.DeleteGroup                 Donor.GroupOperations (3)                build
get-SMS-groups-details           VMS                                        -                                        drop
get-groups-members               VMS                                        -                                        drop
get-donor-add-details            DMS_MyProfile.GetDonorAddDetails          Donor.GetDonorAddDetails                 build (lookups)
save-donor-info                  DMS_MyProfile.SaveDonorInfo               Donor.SaveDonorDetails                   build (no mail)
updatedonorprofile               DMS_MyProfile.UpdateDonorProfile          Donor.UpdateDonorProfile                 build
getdonor-profile                 DMS_MyProfile.GetDonorProfile             Donor.GetDonorProfile                    build
/DonorManagement/DonorDetails/DonorImageUpload  MVC                        -                                        build (fixed upload)
/DonorManagement/EndUser/UploadFiles            MVC                        -                                        build (fixed upload)
export-donors                    MVC DonorDetails.ExportDonors (template)  -                                        build
/DonorManagement/DonorDetails/UploadDonorFiles  MVC                        dbo.GetImportedUserDetails (1), Donor.SaveUploadDonorDetails build
get-imported-user-details        DMS_Donations.GetImportedUserDetails      dbo.GetImportedUserDetails (0)           build
donor-import-email-existscheck   DMS_Donations.DonorImportEmailExistsCheck dbo.GetImportedUserDetails (2)           build
user-details-import (POST)       DMS_MyProfile.UserDetailsImport           Donor.ImportDonorDetails, Donor.UploadDonors, Donor.UpdateImportDonordetails, dbo.RemoveDuplicateEmail build (no OptionC, no mail)
GetDMSSubscriptionDetails        DMS_MyActivities.GetDMSSubscriptionDetails Donor.GetDonorOrganizationDetails (1, 2) build
GetOrganizationHistory           DMS_MyActivities.GetOrganizationHistory   Donor.GetDonorOrganizationDetails (3)    build
UpdateOrgSubscription            DMS_MyActivities.UpdateOrgSubscription    Donor.UpdateSubscription (1)             build
UpdateGroupSubscription          DMS_MyActivities.UpdateGroupSubscription  Donor.UpdateSubscription (2)             build
GetDonorAccess                   DMS_MyProfile.FetchDonorAccess            Donor.GetDonorsListforRights             build (Q4)
SaveDonorAccess                  DMS_MyProfile.SaveDonorAccess             Donor.DonorAccessRights                  build (Q4)
save-group (POST)                DMS_MyProfile.SaveGroup                   Donor.SaveGroupDetails                   build
save-groupmember (POST)          DMS_MyProfile.SaveandUpdateGroupMembers   Donor.SaveGroupDetails + Donor.SaveGroupMemberDetails (2) build
CheckEmail                       DMS_MyProfile.CheckEmailIsExist           Donor.SaveGroupMemberDetails (1)         build
delete-newgroupmember            DMS_MyProfile.DeleteNewGroupMember        Donor.SaveGroupMemberDetails (3)         build
GetCreatedGroupList              DMS_MyProfile.GetCreatedGroupList         Donor.GetGroupViewList (1, 5)            build
GetGroupDetails                  DMS_MyProfile.GetGroupDetailsById         Donor.GetGroupViewList (3)               build
update-group-operations          DMS_MyProfile.UpdateGroupOperations       Donor.GroupOperations (1)                build
delete-group-member              DMS_MyProfile.DeleteGroupMember           Donor.GroupOperations (4)                build
exit-group-member                DMS_MyProfile.ExitGroupMember             Donor.GroupOperations (2)                build
new-groupmembers                 DMS_MyProfile.GetNewGroupMembers          Donor.GetNewGroupMembers                 build
update-group-mailsent            DMS_MyProfile.MailSentUpdateNewMembers    Donor.MailSentUpdateNewMembers           defer (mail, Q3)
DonorManagement/GroupInfo/MailSentForNewMembers  MVC mail                  -                                        defer (mail)
UpdateReadInvitation (POST)      DMS_LogIn.UpdateReadInvitation            inline UPDATE Donor.DonorGroupMembers    build
get-group-donations              DMS_MyProfile.GetGroupDonations           Donor.GetGroupDonationByGroupAdmin       Q7
GetSharedEventsByGroup           DMS_MyProfile.GetSharedEventsByGroup      Donor.GetSharedEventsByGroup             phase 4
GetGroupMessages / SaveGroupChat / Deletechat  DMS_MyProfile               Donor.GetGroupMessage                    drop (chat)
get-chatbot-notification         DMS_MyProfile.GetGroupChatNotifications   Donor.GetGroupNotificationCount          drop (chat)
fetchgroupmembers                DMS_MyProfile.FetchGroupMembers           Donor.FetchGroupMembersDetails           no caller in phase-1 pages (check phase 4 event share)
GetDonorOrganizationsDetails     DMS_MyProfile.GetDonorOrganizationsDetails Donor.GetDonorOrganizationDetails (1, 4) build (org view)
save-business, GetCreatedBusinessList, GetBusinessDetails, save-businessmember  DMS_MyProfile  Donor.SaveBusinessDetails, Donor.GetBusinessViewList, Donor.SaveGroupMemberDetails  drop
```

### 6.2 MVC page routes in scope
```
add-organization, ecosystem-accessrights, non-org-success, general-setting (drop), super-admin-dashboard (org list only)
donor-list, donor-add, import-donors, export-donors, profile (admin edit and My Profile), donor-access
subscription, group-add, group-list, org-view, organization-add (drop), group-list-view (view not found, drop)
```

### 6.3 Legacy procedures in scope
```
dbo.GetOrganizations
dbo.SaveOrganizations
dbo.GENERATEPWD                      (called by SaveOrganizations, SaveDonorDetails, ImportDonorDetails; not reproduced)
dbo.GetEcoSystemAccessRights
dbo.GetSuperAdminDashboardDetails    (org list part)
dbo.UpdateMMSettings                 (deferred)
dbo.GetGroupChatDeleteTime           (dropped)
dbo.GetImportedUserDetails
dbo.RemoveDuplicateEmail
dbo.system_PopString                 (helper; not reproduced)
dbo.EncryptUserPassword / dbo.DecryptUserPassword (legacy; replaced by phase 0 dbo.usp_Password_Encrypt)
Donor.GetDonorDetails
Donor.GetDonorsByOrganization
Donor.GetIndividualDonorDetails
Donor.DeleteDonorDetails
Donor.UpdateDMSPermission
Donor.GetDonorDetailstorevert
Donor.RevertImportData               (no caller, dropped)
Donor.GetDonorAddDetails
Donor.SaveDonorDetails
Donor.GetDonorProfile
Donor.UpdateDonorProfile
Donor.SaveUploadDonorDetails
Donor.ImportDonorDetails
Donor.UploadDonors                   (OptionC/mail parts dropped)
Donor.UpdateImportDonordetails
Donor.GetDonorOrganizationDetails
Donor.UpdateSubscription
Donor.GetDonorsListforRights
Donor.DonorAccessRights
Donor.SaveGroupDetails
Donor.SaveGroupMemberDetails
Donor.GetGroupViewList
Donor.GroupOperations
Donor.GetNewGroupMembers
Donor.MailSentUpdateNewMembers       (deferred with mail)
Donor.GetGroupDonationByGroupAdmin   (Q7)
Donor.GetSharedEventsByGroup         (phase 4)
Donor.FetchGroupMembersDetails       (no phase-1 caller)
Donor.GetGroupMessage, Donor.GetGroupNotificationCount (dropped, chat)
Donor.SaveBusinessDetails, Donor.GetBusinessViewList (dropped)
Donor.DonorRegister                  (group-invite link part: SharedGIdOrBId -> DonorGroupMembers.IsNewToSystem = 0; not in phase 0 usp_Registration_Manage)
Views: Donor.DonorDetails, dbo.UserOrganizationsAndAccess, dbo.UserAccessforSSO, Donor.OverAllDonations
Trigger: dbo.EDV_SSOUserInsert (enabled), dbo.SSOUserInsert (disabled)
Inline SQL: UPDATE [Donor].[DonorGroupMembers] SET IsReaded=1 ... (UpdateReadInvitation)
```

### 6.4 Tables touched
```
dbo.UserDetails, dbo.Organizations, dbo.MattMoneyDetails, dbo.States_Full, dbo.Countries, dbo.RelationTypes, dbo.ImportedUserDetails, dbo.ChatbotSettings (drop)
Donor.Ref_DonorDetails, Donor.LastImporteddonors, Donor.GroupsDetails, Donor.DonorGroupMembers, Donor.Ref_NewGroupMemberDetails
Donor.ChatGroup, Donor.ChatReadStatus, Donor.BusinessDetails, Donor.DonorBusinessMembers (drop)
Volunteer.VolunteersDetails, dbo.Ref_EventManagerDetails (written by SaveOrganizations for VMS/EMS; not reproduced)
Read only for figures: Donor.Donations, Donor.InKindOrCashInHand, Donor.Ref_InHandCashDetails, Donor.Ref_InHandChequeDetails, Donor.Ref_InKindOrGiftDetails, Event.Events, Event.InKindRequests, Donor.OrgDonationPurposeCategory
```

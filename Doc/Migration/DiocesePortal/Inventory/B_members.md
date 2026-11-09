# B. Members (Diocese Portal): Priests, Non-ordained Members, Pastor Transfer, Staff

Read-only legacy inventory for the migration. Scope: `src/pages/members/**` of the old diocese app.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-diocese\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **PROCS** = the legacy procedure definitions (read from `optionccom_chms`)

Helper objects that are not in PROCS were read from the old database with a read-only query tool, using read-only `OBJECT_DEFINITION` and `SELECT` queries. Those objects are `dbo.EncryptUserPassword`, `dbo.DecryptUserPassword`, `Diocese.PastorTransfer`, `Diocese.PastorHistoryUpdate`, `Parish.CheckPreviousParish`, `dbo.UpdateUserEmail`, `dbo.UpdateUserPhones`, `dbo.GetUserPrefix`, `Diocese.DataImport_UserFinalDataMigrate`, `Diocese.DataImport_User_ValidateEmailDuplication`, `dbo.system_PopString`, `dbo.GetExperience`, the `dbo.UserDetails` triggers and the `dbo.Roles` rows.

> **Correction to `endpoint_index.md`:** `Priest/TransferPriestAsync` does **not** call `[Diocese].[TransferPriest]`. `BE\CHMS.Framework\StroredProc.cs:605-606` comments that name out, and the constant points to **`[Diocese].[PastorTransfer]`**. The exported `Diocese.TransferPriest.sql` has a different signature (`@TransferUserIds`, `@TargetParish`, ...) and is dead for this flow.

---

## 0. Cross-cutting facts (apply to every page below)

### 0.1 One table for all people: `dbo.UserDetails`

Priests, religious men, religious women, seminarians and staff are all rows in **`dbo.UserDetails`**. That table is shared with the parish portal: parishioners are role 10, and there are 531 role-10 rows out of 729 users in the old DB. What distinguishes the groups:

| Group (UI name) | `UserDetails.CHMSRoleId` (= "UserType" / "Usertype" in API) | `dbo.Roles` row | Other flags |
|---|---|---|---|
| Pastors / priests ("Pastors Details") | **4** Bishop, **6** Pastor, **11** Associate Pastor, **12** Assistant Pastor. The list endpoint is called with `userType: 6` and the proc expands it to `IN (4,6,11,12)`. | 4 Bishop (TypeId 1), 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor | `CHMSPosition` -> `dbo.UserPosition` (designation); `ParishId`/`SubParishId`; `IsFromDiocese` = 1 when created from this portal |
| Religious brothers ("Religious Men") | **8** | 8 Religious Men | `DioInstituteId` (institute) |
| Religious sisters ("Religious Women") | **9** | 9 Religious Women | `DioInstituteId` |
| Seminarians ("Semenarian") | **35** | **No row 35 exists in `dbo.Roles`** (query returned nothing for 30-40; 0 users have role 35) | see defect S-1 |
| Staff | **7**. The staff list also shows **1** Admin, via `RoleId IN (1,7)`. | 7 Staff, 1 Admin | `IsFromDiocese = 1`, `IsAdmin = 0`, `StaffCode`, `UserRoles` (CSV of role ids), `Gender` |

- **Role cross-reference.** `dbo.UserRoleXref(UserID, RoleID)` is rewritten on every save:
  - Priest family: one row = `@Usertype`.
  - Staff: one row per id in `@UserRoles` CSV.
- **Two e-mail columns:**
  - **`Email`**: the login user name (also the SSO/EDV matching key).
  - **`MemberEmail`**: the contact e-mail.
- **Password:**
  - Stored in `UserDetails.Password` (varbinary) as `dbo.EncryptUserPassword(@Password)` = `EncryptByPassPhrase('cHUhaD4uT4ucUyuRApha', @Password)`. **Reversible encryption with a pass-phrase hard-coded in the function body.**
  - `dbo.DecryptUserPassword` reverses it, and `Diocese.GetPriestProfile` returns the **clear-text password** to the client.
- **Account flags:**

  | Column | Set by |
  |---|---|
  | `PortalAccess` | "Allow Sign In Access" checkbox; staff is always 1 |
  | `IsDisableAccount` | priest family |
  | `IsActive` | staff "Disable Account" radio (inverted, see Staff) |
  | `IsLockedout` | "Locked Out of Account" radio |
  | `IsDeleted` / `IsActive` | soft delete |

- **Mail.** No e-mail is sent by any of these flows; no mail code exists in the services, controllers or repositories involved.
  - `Diocese.SaveStaffDetails` calls `dbo.UpdateUserEmail` and `dbo.UpdateUserPhones`. These upsert `dbo.UserEmails` (EmailType 1, `ReceiveEMailAlerts` 1) and `dbo.UserPhones` (text and voice alerts on) for the *alert system*.
  - `Diocese.SavePriestDetails` calls `dbo.UpdateUserPhones` on update only.
  - No default or generated passwords: the admin types the password, or the Excel import supplies it.

### 0.2 SSO / EDV side effects: triggers on `dbo.UserDetails` (cross-database)

The DB has four triggers on `dbo.UserDetails`. All assume a single row (`SELECT @x = ... FROM INSERTED`).

**`EDVUserInsert` (AFTER INSERT).**
- It acts only if `Email <> ''` and `[optionccom_catholicsoft].dbo.Organizations` has `ExternalOrgId = UserDetails.ParishId AND OrgKey = 2`, i.e. the user has a parish that is enabled in the EDV / "EcoSystem" DB. If so:
  - It inserts a user into `optionccom_catholicsoft.dbo.UserDetails`, **copying the encrypted password**.
  - It adds `Donor.Ref_DonorDetails` (DMS), `Volunteer.VolunteersDetails` (VMS) and `dbo.Ref_EventManagerDetails` (EMS) rows according to the org's access flags. Role 6 gets role 2; everyone else gets role 3.
  - It writes back `DMSRoleId/VMSRoleId/EMSRoleId/IsDMSAccess/IsVMSAccess/IsEMSAccess/EcoOrgId/EcoUserId` into `optionccom_chms.dbo.UserDetails`. That UPDATE fires the update triggers below.
- Users without a parish (most diocese staff, and pastors created without a parish) are never provisioned.
- **Bulk import** (`INSERT ... SELECT` in `DataImport_UserFinalDataMigrate`) provisions only one arbitrary row.

**`EDVUserUpdate` (AFTER UPDATE).** Same logic for updates: it syncs name, DOB, phone and addresses to the EDV user, or creates the EDV user.

**`SSOUserInsert` (AFTER UPDATE, despite its name).**
- It runs when `Email/ParishId/FirstName/LastName/Password/OrgId/IsFromDiocese/CHMSRoleId/IsDisableAccount/IsLockedOut/PortalAccess/IsDeleted` change.
- If the login e-mail changed, it deletes the `optionccom_sso.dbo.SSOUserAccess` rows for this user (PreferenceId 6 = parish, 7 = diocese) and possibly the `SSOUsersDetails` row.
- If an `optionccom_sso.dbo.SSOUsersDetails` row with `EmailId = Email` exists:
  - It updates or inserts `SSOUserAccess`. The rule is PreferenceId 6 with OrgId = ParishId when `ParishId > 0`, else 7 with OrgId = DioceseId. The copied fields are RoleId = CHMSRoleId, IsLoginDisabled, IsLockedOut, SignInAccess = PortalAccess and IsDeleted.
  - On a password change it **propagates the varbinary password** to `optionccom.dbo.Users_BASE`, `optionccom_ffis.dbo.Users_BASE`, `OPTIONCMM.dbo.Users_BASE` and back to `optionccom_chms.dbo.UserDetails`.
- CHMS never creates the `SSOUsersDetails` row itself. That code is commented out in `SSOUserUpdate`.

**`SSOUserUpdate` (AFTER UPDATE).** Mostly commented out, but one live branch executes **`Select * from [dbo].[UserDetails]`**, which returns the whole user table as an extra result set from the trigger.

Consequence for migration: creating, editing, deleting, transferring or promoting a priest, member or staff user has **side effects in 5 other databases**. The new design must decide whether to keep them.

### 0.3 Permissions

- **Menu and rights.** `Navmenu.jsx:76-91` dispatches `GetUserAccessRightsByFeatureId({roleID: primaryRoleID, featureId: <feature of current route>, dioceseId})`, which calls `GET /UserRights/GetAccessRights` (proc `Diocese.FetchAccessRights` -> `Diocese.ModuleRights.AccessRight` for FeatureID + RoleID + DioceseId). `useMenuDetails()` (`FE\hooks\useMenuDetails.js`) reads `UserRights.UserRightsAccessData.resultData.accessRight`, defaulting to 0.
- **How pages use it.** List pages only check `UserAccessRight === 2` (read-only):
  - Add/Edit/Delete/Promote/Transfer/Import buttons are rendered disabled.
  - Any other value (0 = no row, 1) gives full access.
  - Add/Edit pages (`AddPriest`, `AddBrothers`, `AddSisters`, `AddSeminarian`, `AddStaff`, `ImportUsers`) do **not** check rights at all, so a read-only user can open the URL directly and save.
- **Server.**

  | Controller | Attribute | Effect |
  |---|---|---|
  | `PriestController` (`BE\CHMS.API\Areas\Diocese\DioceseMember\PriestController.cs:17`) | **`[AllowAnonymous]`** on the whole class | Every priest, member and transfer endpoint is callable without a token, including the ones that return clear-text passwords, create bishop/pastor logins, delete users, promote and transfer |
  | `StaffDetailsController` (`:28`) and `UserProfileController` | `[Authorize(JwtBearer)]` | Token required |
  | `Parish/GetParsihSupportData`, `Settings/GetSettingsbyIdAsync` | `[AllowAnonymous]` | Anonymous |
  | `Common/*` | no attribute, and `Program.cs` has no fallback policy | Anonymous |

- **Scope.** No endpoint derives DioceseId, ParishId or the acting user from the token. **Every scope id and audit id comes from the client** (`GetUserList` decrypted from `localStorage.dioUserDetail` with the hard-coded AES key (value not reproduced), `FE\constant\Common.jsx:4`, or from the `login` redux slice). Single-record reads (`GetPriestProfile` with UserId > 0, `GetStaffDetailsById`) do not filter by diocese, so any id can be read (IDOR).

### 0.4 Shared UI behaviour

- **`CommonDataTable`** (`FE\components\common\dataTable\CommonDataTable.jsx`) is MaterialReactTable with **client-side** everything:
  - global search (`contains`, shown by default), column sort and filter;
  - pagination (25 rows by default; 10/25/... options);
  - pinning;
  - toolbar **Export to Excel** (ExcelJS, with "Printed By" footer), **Export to Pdf** (jsPDF) and **Print** (writes columns and data to localStorage, opens `/datatable-pdf-print`).
  - The whole list is fetched in one call (no server paging).
- **`BasicTable`** is used inside forms and has no pagination or toolbar.
- **Error handling:** controllers `catch` and still return **HTTP 200** with an empty or partial `ResultArgs`. The client cannot tell a crash from "no data".

---

## 1. Priest API family (shared by Priest, Religious Men, Religious Women, Seminarians, Pastor Transfer)

Controller `PriestController` (anonymous) -> `BE\CHMS.Service\Services\PriestService.cs` -> `BE\CHMS.Repository\Repository\PriestRepository.cs`. All are Dapper stored-procedure calls with typed parameters; the C# builds no dynamic SQL.

| Endpoint | Verb | Args | Repository / proc | Notes |
|---|---|---|---|---|
| `Priest/GetPriestDetailsAsync` | GET | `DioceseId, UserId, UserType, ParishId=0` | `Diocese.GetPriestProfile` (QueryMultiple) | UserId = 0: list (1 set). UserId > 0: 5 sets (profile, education, formation, holy orders, history). |
| `Priest/GetPriestSupportDataAsync` | GET | `DioceseId, UserType, ParishId=0` | `Diocese.GetPriestSupportData` | 17 result sets read **by position** (PriestRepository.cs:77-93) |
| `Priest/GetProgramDataAsync` | GET | `StudyLevelId` | `Diocese.GetProgram` | `dbo.Program WHERE StudyLevelId=@ AND IsDelete=0` |
| `Priest/GetSubParishDataAsync` | GET | `ParishId` | `Diocese.GetSubParish` | Substations: `ParishDetails WHERE IsSubstation=1 AND MainParishId=@ParishId AND IsActive=1 AND IsDeleted=0` |
| `Priest/SavePriestAsync` | POST multipart `[FromForm] PriestDTO` | about 120 fields | file save in controller, then `Diocese.SavePriestDetails` (output `@StatusCode`) | See 1.2 |
| `Priest/DeletePriestProfile` | DELETE | `UserId, LoginUserId` | `Diocese.DeletePriestProfile` | Soft delete |
| `Priest/PromoteReligiousbrotherASpastorbyId` | **GET** (state-changing) | `UserId, LoginUserId` | `Diocese.PromoteReligiousMenAsPastor` | |
| `Priest/GetPriestListAsync` | GET | `DioceseId, ParishId` | `Diocese.GetPastorList` | Pastor Transfer grid |
| `Priest/TransferPriestAsync` | POST JSON `TransferPriestDTO` | `parishIds, pastorIds, assistantPastorsId, associatePastorsId, transferBy, dioceseId` | **`Diocese.PastorTransfer`** | See 2.6 |

### 1.1 `Diocese.GetPriestProfile` (PROCS)

**List mode** (`@UserID = 0`, `@ParishId = 0`):
- Columns: `UserID, firstname, lastname, Email, DioName, Mobile (PhoneNumber), DOB 'MM/dd/yyyy', PositionName (UserPosition), Responsibility (Assignments.Name), ParishId, RoleName, ParishName = "Name, RACity", CommunityName, MemberEmail` and **`IsReferred`**.
- `IsReferred` = 1 if the user appears in any of:
  - Parish.CouncilMemberDetails, CommunityMembers, Commissioners, Parish.AssociateGroupMember (each with IsDeleted = 0);
  - `ParishDetails.ParishPastorId`, `Parish.AssociatePastorsXrefId`, `Parish.AdministrativePastorsXrefId`;
  - `Parish.InstituteMemberDetails`, `Parish.InstitutionMemberDetails`.
  - All are correlated sub-queries per row.
- Filter: `IsActive=1 AND IsDeleted=0` plus:
  - `@UserType = 6`: `CHMSRoleId IN (4,6,11,12) AND u.DioceseId = @DioceseID`.
  - `@UserType <> 6`: `CHMSRoleId = @UserType AND pd.DioceseId = @DioceseID`. Scope comes from the **parish's** diocese, so a member with no parish never appears.
- Joins: `JOIN dbo.Roles r ON r.RoleID = u.CHMSRoleId` (inner join, see S-1).

**Parish mode** (`@ParishId > 0`): not used by this portal.

**Detail mode** (`@UserID > 0`):
- **No diocese filter** (the condition is commented out).
- Returns all profile, address and sacrament columns (`MemberSacramentsDetails`), the account flags, the file names and **`dbo.DecryptUserPassword(U.Password) AS Password`**.
- Then:
  - `Diocese.EducationDetails` + StudyLevel + Program;
  - `Diocese.PriestFormationDetailsXrefId` + FormationStage;
  - `Diocese.PriestHolyOrderDetailsXrefId` + Ministers;
  - `Diocese.PriestHistoryDetailsXref` + ParishDetails + Roles: CurrentOrgName, ActiveParish (DateTo null), `dbo.GetExperience(DateFrom, DateTo|now)` as "x years y months z days", AssignmentName = RoleName, DateFrom, DateTo.

### 1.2 `Diocese.SavePriestDetails` (PROCS, 570 lines)

**Insert** (`@UserId = 0`), in this order:
1. **Duplicate checks:**
   - `Email` (login) exists with `IsDeleted=0 AND IsActive=1 AND Email<>''`: **-99**.
   - Any row with the same `MemberEmail` (**no IsDeleted and no blank filter**; 7 rows have `MemberEmail=''` today): **-97**.
   - `CHMSRoleId = CASE WHEN @Usertype=4 THEN 4 ELSE 0 END AND DioceseId=@DioceseId AND IsDeleted=0`: **-95**. This means "only one Bishop per diocese", but for non-bishops it checks role 0. Latent bug: 0 such rows today.
2. `@OrgId`: `IsFromDiocese = 0` takes `Diocese.OrgId`, otherwise `ParishDetails.OrgId` of `@ParishId`. The diocese portal always sends `IsFromDiocese = 1`, so `OrgId` comes from the selected parish (0 if none).
3. `INSERT dbo.UserDetails` with all basic, contact and mailing fields:
   - `Password = EncryptUserPassword(@Password)`, `CHMSRoleId = @Usertype`, `IsDisableAccount`, `PortalAccess`, `IsLockedout`;
   - logo and sign file names and paths, `MemberEmail`, `BloodGroupId`, `DioInstituteId/ParishInstituteId/ParishInstitutionId`;
   - `MasterUserId = 0`, `CreatedBy = @CreatedBy`.
4. Institute link: only if `@DioceseId > 0 AND @ParishId = 0` and `@DioInstituteId > 0`, insert `Parish.InstituteMemberDetails (InstituteID, RoleId 8, MemberId, DateFrom now, StatusId 1, ChmsRoleId = @Usertype)`. Brothers and sisters require a parish, so this branch never runs from the diocese pages (D-9).
5. Delete and insert `dbo.UserRoleXref (UserId, @Usertype)`.
6. Insert `dbo.MemberSacramentsDetails`: baptism, eucharist, reconciliation, confirmation, demise, ordination.
7. Delete and re-insert child lists from **comma-separated strings** popped with `dbo.system_PopString`:
   - `Diocese.EducationDetails` (StudyLevelId, Institution, ProgramId, Year, Notes);
   - `Diocese.PriestFormationDetailsXrefId` (StageId, FInstitutions, FYearFrom, FYearTo, FPlace, Dateofjoin, FHead, FCommunity);
   - `Diocese.PriestHolyOrderDetailsXrefId` (the UI always sends these empty).
8. **Assignment and history** (insert only, `@Usertype IN (6,11,12)` and `@ParishId > 0`):
   - **6 Pastor:** if the parish already has `ParishPastorId`, the previous pastor's last `PriestHistoryDetailsXref` row is closed (`DateTo = now`, `IsActiveParish = 0`) and `UserDetails SET ParishId = NULL, CHMSRoleId = 6` for him. Then `ParishDetails.ParishPastorId = @UserId` and `EXEC Diocese.PastorHistoryUpdate`, which closes the previous history row and inserts a new one (CurrentOrgId = parish, RoleId = Usertype, DateFrom = now).
   - **11 Associate:** appends to the CSV column `ParishDetails.AssociatePastors`, rebuilds `Parish.AssociatePastorsXrefId`, runs history.
   - **12 Assistant:** appends to the CSV column `ParishDetails.AdministrativePastorId`, rebuilds `Parish.AdministrativePastorsXrefId`, runs history.
9. `@StatusCode = 200`.

**Update** (`@UserId > 0`):
- **Duplicate checks:**
  - Email: `-99` (excluding self, IsDeleted=0, IsActive=1, not blank).
  - MemberEmail: `-97` (excluding self, IsDeleted=0).
  - Bishop: `-95` (same role-0 bug).
- `UPDATE UserDetails` sets every column and **always** `Password = EncryptUserPassword(@Password)`. The client re-sends the clear-text password it received, or `''` when sign-in access is off, which stores the encryption of an empty string.
- It also forces `IsActive=1, IsDeleted=0`, `CHMSRoleId=@Usertype`, `ParishId=@ParishId`.
- Files: `COALESCE(NULLIF(new,''), old)`, so they are kept when no new file is sent.
- Then `UpdateUserPhones`; institute re-link (same `ParishId=0` condition; one branch deletes from the wrong table: `InstituteMemberDetails` instead of `InstitutionMemberDetails`, lines 403-407); UserRoleXref; sacraments upsert; children re-insert.
- **The update never touches ParishDetails pastor columns or history.** In the UI, Parish and Role are disabled on edit.

**Transactions and errors:**
- There is **no `BEGIN TRAN`**. The many statements across about 12 tables are not atomic.
- The CATCH block compares against an unset `@TransactionCount` and RAISERRORs.
- The C# repository catches the error and returns 0, and the service returns `StatusCode 500` with **no `ResultData`**. The pages key their toasts off `resultData`, so failures show **no message**.
- The `@HistoryId/@PreviousOrgId/@CurrentOrgId/@AssignmentId/@DateFrom/@DateTo` parameters sent by the client are declared but **never used** (the History tab is effectively read-only).

**Controller file handling** (`PriestController.cs:129-192`):
- Saves the photo to `wwwroot//Attachments//Profile` and the signature to `wwwroot//Attachments//PriestSignFiles` as `{originalName}_{MM_dd_yyyy_hh_mm_ss}{originalExt}`.
- **No server-side type, extension or size validation.** Files are served by `app.UseStaticFiles()` (`Program.cs:137`), so an `.html`/`.svg` upload is stored XSS on the API origin.
- 12-hour `hh` without AM/PM plus the user's own name means names can collide.
- The full disk path (`LogoPath`) is stored in the DB.

### 1.3 Delete and promote procs

- **`Diocese.DeletePriestProfile`:**
  - `UPDATE UserDetails SET IsDeleted=1, IsActive=0, DeletedUserId=@DeletedUserId WHERE UserId=@UserId`, then `SELECT 200`.
  - No reference check on the server (only the client disables the button when `isReferred = 1`).
  - It does not clear `ParishDetails.ParishPastorId` or the CSV pastor columns, `UserRoleXref` or history.
  - `@DeletedUserId` comes from the client (`GetUserList.userId`).
- **`Diocese.PromoteReligiousMenAsPastor`:**
  - `UPDATE UserDetails SET CHMSRoleId=6, Promotedby=@LoginUserId, PromotedOn=GETDATE()`, then `SELECT 200`.
  - Not updated: `UserRoleXref` (still 8 or 35), ParishDetails, history, `CHMSPosition` (which may be a position excluded for pastors).
  - The `@DioceseID` parameter is ignored.
  - It fires the SSO trigger, which changes the SSO RoleId.

### 1.4 `Diocese.GetPriestSupportData`: result-set order (must match `PriestRepository.cs:77-93`)

| # | Proc output | DTO property | Content |
|---|---|---|---|
| 1 | `BloodGroups` (IsDeleted=0, IsActive=1) | objBloodGroupList | Blood Group dropdown |
| 2 | `dbo.UserPosition WHERE DioceseId IN (0,@DioceseId)`, excluding PositionId 13 for type 6 and 1, 2, 13 for types 8 and 9 | priestPositionlist | Designation |
| 3 | `dbo.StudyLevel` | studyLevellist | Education Level |
| 4 | `dbo.Program` (all) | programlist | (used only for label lookup) |
| 5 | `dbo.FormationStage IsNun=0` | objPriestFormationStageList | Formation Stage (priest, men, seminarian) |
| 6 | `dbo.Ministers IsNun=0` | objPriestMinistersList | Holy Order (unused) |
| 7 | Parishes (`IsSubstation=0`, active, diocese) | objParishList | Name of Parish |
| 8 | `FormationStage IsNun=1` | objSisterFormationStageList | Formation Stage (sisters) |
| 9 | `Ministers IsNun=1` | objSisterMinistersList | unused |
| 10 | **Conditional:** `@DioceseId>0 AND @ParishId=0`: "-1 Diocesan" plus `Diocese.InstituteNames`; `@ParishId>0 AND @DioceseId=0`: parish institutes; **otherwise no result set**, which shifts every later list by one | objInstituteList | Institute |
| 11 | `dbo.Assignments` (IsNonOrdainedMember=0) | objPriestAssignmentList | History "Assignments" |
| 12 | `dbo.Communities` with **`c.IsActive = 0`** (only *inactive* communities, probable bug) | objCommunityforPriestsList | Community |
| 13 | `dbo.ManagementRoles` | objNonOrdainedAssignmentList | (commented-out "Responsibility") |
| 14 | `EXEC dbo.GetUserPrefix @UserType`: `Prefixes` IN (4,7,18,19,20,21) for 6; (7,8) for 8; (5,19,22,23) for 9; else (1,2,3,7) | objPrefixList | Prefix |
| 15 | `Diocese` (all dioceses) | objDioceseList | unused (all dioceses exposed anonymously) |
| 16 | Substations of the diocese | objMissionParishList | Mission Parish (initial; replaced by GetSubParish) |
| 17 | `Parish.InstitutionDetails WHERE ParishId=@ParishId` | objInstitutionList | unused |

---

## 2. Pages

### 2.1 ViewPriest: "Pastors Details"

1. **Route:** `/priests` (`AppRouting.jsx:286`), reached from the role-based menu (Members > Pastors). File `FE\pages\members\Priest\ViewPriest.jsx`. Card title **"Pastors Details"**.
2. **UI:**
   - Grid (`CommonDataTable`, client-side search, sort, filter, page, Excel, PDF, Print; file name and title "Pastors Details"; pinned columns action / First Name / Last Name). Columns:
     - action (**Edit**, **Delete**; Delete disabled when `isReferred === 1`)
     - **First Name**
     - **Last Name**
     - **Current Parish** (`parishName` = "Name, City")
     - **Role** (`roleName`)
     - **Email** (`memberEmail`)
     - **Mobile Number**
   - Header button **Add Pastor**: clears the education, formation and history slices, then navigates to `/add-priests`.
   - Edit navigates to `/add-priests/{encryptId(userId)}`.
   - Delete asks "Are you sure to delete this record?", then dispatches delete.
   - Toasts on `resultData`: 200 "Deleted successfully", 203 "Record referred" (unreachable, the server never returns 203), 500 "Delete failed" (unreachable: on failure `ResultData` is null).
3. **API:**
   - `GET /Priest/GetPriestDetailsAsync?userType=6&userId=0&DioceseId=<login.DioceseId | GetUserList.dioceseID>` -> `resultData.priestlist`. Re-fetched after delete.
   - `DELETE /Priest/DeletePriestProfile?UserId&LoginUserId=<GetUserList.userId>`.
4. **Backend:** 1.1 list mode (roles 4, 6, 11, 12; scope `u.DioceseId`); 1.3 delete.
5. **Permissions:** `UserAccessRight === 2` disables Add, Edit and Delete. The server is anonymous.
6. **Defects:**
   - The whole list is loaded client-side, with per-row correlated `IsReferred` sub-queries (9 EXISTS per row).
   - The delete endpoint is anonymous and has no server-side reference check.
   - The failure toasts are dead code.

### 2.2 AddPriest: "Add Pastor Details" / "Edit Pastor Details"

1. **Route and file:**
   - Routes `/add-priests` and `/add-priests/:UserId` (encrypted id, `decryptId`).
   - File `FE\pages\members\Priest\AddPriest.jsx`.
   - Reached from the ViewPriest Add and Edit buttons.
2. **UI** (Formik + Yup; on submit `useFormRequiredToast` shows a toast if errors exist):

**Basic Information panel**

| Label | Control | Required | Client validation | Source |
|---|---|---|---|---|
| Upload Image | ImageUpload | no | png / jpeg / jpg only (client) | multipart `profileImage`; edit shows `{CHMSApiURL}/Attachments/profile/{uniqueFileName}` |
| Prefix | Select | no | none | `objPrefixList` |
| First Name | Text | yes | max 50 | |
| Middle Name | Text | no | max 50 | |
| Last Name | Text | yes | max 50 | |
| DOB | DatePicker | yes | max today | sent `MM-DD-YYYY` |
| Blood Group | Select | yes | none | `objBloodGroupList` |
| Community | Select | no | none | `objCommunityforPriestsList` (inactive communities only, see 1.4 #12) |
| Name of Parish | Select | no | **disabled on edit** | `objParishList`; change triggers `GET /Priest/GetSubParishDataAsync?parishId` |
| Name of Mission Parish | Select | no | none | `objMissionParishList` |
| Role | Select | yes | **disabled on edit** | hard-coded list (`AddPriest.jsx:950`): 4 Bishop, 6 Pastor, 12 Assistant Pastor, 11 Associate Pastor |
| Designation | Select | yes | none | `priestPositionlist` |
| Consecrators | Text | no | max 50 | |
| Mobile Number | Mask `(000) 000-0000` | yes | at least 10 digits | |
| Email | Text | yes | `email()`, max 50 | -> `MemberEmail` |
| Signature | SignatureUpload | no | png / jpeg / jpg | multipart `signFile`; edit shows `/Attachments/PriestSignFiles/...` |

**Contact Details panel**

| Label | Control | Required | Client validation | Source |
|---|---|---|---|---|
| Address Line 1 | Text | yes | max 150 | |
| Address Line 2 | Text | no | max 150 | |
| City | Text | yes | max 50 | |
| State | Select | yes | none | `supportData.objStatelist` from `GET /Parish/GetParsihSupportData?DioceseId` (`Diocese.GetParishSupportDetails`, sets 4 and 5) |
| Zip Code | Mask `00000-0000` | yes | regex `^\d{5}(-\d{4})?$` | |
| Country | Select | yes | none | `objCountrylist`; `onChange={handleCountryChange}` (`:1275`) is **undefined**, see D-1 |
| Same as Physical Address | Checkbox | n/a | default checked | copies the physical values at click time; the server also substitutes physical when true (`PriestRepository.cs:194-202`) |
| Mailing Address 1 / 2, City, State, Zip, Country | as above | yes when not "same" (Address 2 optional) | same | |

**Access/Security panel**

| Label | Control | Required | Client validation | Notes |
|---|---|---|---|---|
| Allow Sign In Access | Checkbox | n/a | default **true** | -> `PortalAccess` |
| User Name | Text | yes when access | `email()`, max 50 | -> `Email` (login); sent `""` when access is off |
| Password | PwdTextbox (show/hide) | yes when access | at least 8 chars, regex `^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$`, max 40 | **edit pre-fills the decrypted password** (`:587`) |
| Confirm Password | Text password | yes when access | must equal Password | the *confirm* value is what is sent as `Password` |
| Locked Out of Account | Radio Yes 1 / No 0 | n/a | none | `LockedOutofAccount` |
| Disable Account | Radio Yes 1 / No 0 | n/a | none | `DisableAccount` |

**Tabs** (`BasicTab`):
- **Sacraments** (`forms\Sacraments.jsx`, no validation; all date pickers max today and chained min dates):
  - **Baptism:** Date of Baptism; Name of God Father (50); Name of God Mother (50); Name of the Parish (150); Name of the Pastor (50); Name of the Place (150).
  - **Eucharist:** Date (min = baptism date); Parish (150); Pastor (50); Place (150).
  - **Confirmation:** Date (min = eucharist date); Parish; Pastor; Place.
  - **Holy Orders:** Date of Ordination (min = confirmation date); Parish; **Name of the Bishop** (field `holyOrderPastor`, 50); Place.
  - **Anointing of the Sick/Last Rites:** Date (min = ordination date, sent as `DateofDemise`); Place (100); Parish; Pastor; Place of Burial; **Buried with the Rites of** (sent as `CauseofDeath`).
- **Education:** grid with columns action (Edit, Delete; local only), Education Level, Institution, Program, Year of Passing.
  - **Add Education** opens a modal (`forms\AddEducation.jsx`):
    - Education Level (required, `studyLevellist`);
    - **Program** (shown and required only when `studyLevelId > 3`; options from `GET /Priest/GetProgramDataAsync?StudyLevelId`, which runs on every form change);
    - Institution (required, max 200);
    - Year of Passing (YearPicker, required, max this year);
    - Other Notes (rich text).
  - The list is kept in the redux `education` slice and sent only on Save.
- **Formation:** grid with columns action, Institution, Stage, Date From, Date To, Place.
  - Modal (`forms\Formation.jsx`): Institution (required, 200); Stage (required; `objPriestFormationStageList`, or the sister list when `UserType==9`); Head of Institution (required, 50); Date From (required, max today); Date To (required, at or after From, max today); Name of the Place (150).
  - "Date of join" has no field and is always empty.
- **Tags:** a single rich-text editor bound to `notes`, which goes to `UserDetails.Notes` (HTML).
- **History:** read-only grid with columns #, Parish (`currentOrgName`), Date From, Date To, Assignments (`assignmentName` = role name), from detail set 5.
  - The "Add History" button and the edit and delete actions are commented out.
  - `forms\History.jsx` (Date From required, Date To at or after From, Organization required from `objParishList`, Assignments multi-select from `objPriestAssignmentList`) is mounted but cannot be opened.
- **`forms\HolyOrder.jsx`** (Ministers, Date, Name of the Pastor, Name of the Parish all required; Name of the Place) is **not mounted by any page**. It is dead code: only `clearCurrentHoly` is imported.

**Buttons:** **Save** (submit) and **Cancel** (Link to `/priests`). After a 200 the page shows "Saved successfully" and navigates to `/priests` after 1 s. Other toasts: -99 / -97 "Email already exists", -95 "Bishop Role already exists", 500 "Save Failed" (unreachable).

3. **API:**
   - On load:
     - `GET /Parish/GetParsihSupportData?DioceseId` (states, countries);
     - `GET /Priest/GetPriestSupportDataAsync?DioceseId&userType=6`;
     - edit: `GET /Priest/GetPriestDetailsAsync?DioceseId&UserId`, whose result fills the form and the education, formation, holy-order and history slices.
   - On parish change: `GET /Priest/GetSubParishDataAsync?parishId`.
   - Save: `POST /Priest/SavePriestAsync`, multipart, payload built at `AddPriest.jsx:293-449`:
     - basic, contact and mailing fields as above;
     - `Usertype = roleId`, `DioceseId = GetUserList.dioceseID`, `IsFromDiocese = 1`, `createdBy` / `loginUserId = GetUserList.userId`;
     - the education and formation lists as comma-joined parallel strings (`StudyLevelIds`, `ProgramIds`, `Institutions`, `EducationYears`, `EducationNotes`, `EducationIds`, `StageId`, `StageName`, `FormationInstitutions`, `FormationyearFrom/To`, `Formationstageplace`, `FormationDateofjoin`, `FormationHead`);
     - the holy-order fields are empty;
     - the history lists (unused by the proc).
4. **Backend:** 1.2. A new Pastor with a parish takes over `ParishDetails.ParishPastorId`, detaches the previous pastor (ParishId = NULL) and writes history. A new associate or assistant is appended to the CSV columns plus the xref tables. EDV and SSO triggers fire (0.2).
5. **Permissions:** no access-right check on this page; server anonymous.
6. **Defects:**
   - **D-1:** the Country `onChange` calls the undefined `handleCountryChange` (same in Brothers, Sisters and Seminarian), so changing Country throws a ReferenceError. In practice country stays at the default 1.
   - **D-2:** clear-text password is returned by an anonymous GET and shown in the edit form.
   - **D-3:** CSV packing breaks on commas inside Institution, Notes (HTML) or Head values (the proc splits on `,`). `system_PopString` truncates each item to 1000 characters and the input to 8000.
   - **D-4:** edit with sign-in access off overwrites the password with the encryption of `''`.
   - **D-5:** no transaction in a multi-table save; errors are silent.
   - **D-6:** files are not validated on the server and are written to the static `wwwroot` (stored XSS).
   - **D-7:** the bishop-uniqueness check is wrong for non-bishops (checks role 0).
   - The `MemberEmail` uniqueness check ignores deleted users and blanks.
   - The diocese id comes from localStorage.
   - Notes HTML is stored raw.

### 2.3 ViewBrothers: "Religious Men Details"

1. **Route:** `/religious-brothers-details` (`AppRouting.jsx:290`). File `nonOrdainedMember\religiousbrothers\ViewBrothers.jsx`. Card title **"Religious Men Details"**.
2. **UI:**
   - Grid (`CommonDataTable`, export name "Religious Men Details"). Columns:
     - action: **Edit**; **Delete** (disabled if `isReferred`); **"Approve to be certified as an ordained priest"** (promote)
     - First Name
     - Last Name
     - **Designation** (`positionName`)
     - Email (`memberEmail`)
     - Mobile Number
   - Header **Add Religious Man** navigates to `/add-religious-brothers-details`.
   - Edit navigates to `/edit-religious-brothers-details/{enc}`.
   - Promote asks "Are you sure you want to certify as an ordained priest?". Toast on `statusCode` 200 "Approved as an ordained priest successfully", 500 "... failed".
3. **API:**
   - `GET /Priest/GetPriestDetailsAsync?userType=8&userId=0&DioceseId`;
   - `DELETE /Priest/DeletePriestProfile`;
   - `GET /Priest/PromoteReligiousbrotherASpastorbyId?UserId&LoginUserId`.
4. **Backend:**
   - List: 1.1 with `CHMSRoleId=8 AND pd.DioceseId=@DioceseID` (parish's diocese).
   - Delete and promote: 1.3. Promote sets `CHMSRoleId=6` only, so the brother then appears in the Pastors list with his old parish and no history or ParishDetails link.
5. **Permissions:** `=== 2` disables Edit, Delete and Promote. The server is anonymous; promote is a GET.
6. **Defects:**
   - Promote via GET with no server check of the current role (any user id, including staff, can become role 6).
   - `UserRoleXref` is not updated.

### 2.4 AddBrothers: "Add/Edit Religious Man Details"

1. **Route and file:**
   - Routes `/add-religious-brothers-details` and `/edit-religious-brothers-details/:UserId`.
   - File `religiousbrothers\AddBrothers.jsx`.
2. **UI:** same layout as AddPriest, with these differences:
   - **No Role field.** `Usertype = 8` is fixed.
   - **Name of Parish is required** (Yup) and stays editable on edit.
   - **Institute** select (`objInstituteList`, optional) is sent as `DioInstituteId`.
   - The Responsibility select is commented out.
   - Consecrators max 150.
   - Address Line 1 / 2 max 200; mailing lines max 255.
   - **No Signature upload.**
   - "Allow Sign In Access" defaults to **false**.
   - Tabs: Sacraments (shared component), Education, Formation (`UserType={8}`, priest stage list), Tags. **No History tab.**
   - Toasts: -99 "Email already exists", -97 "Religious Men Email already exists".
   - Save navigates to `/religious-brothers-details`.
   - Prefix list from `GetUserPrefix 8` = PrefixID 7 and 8.
   - Designation excludes PositionId 1, 2 and 13.
3. **API:** as AddPriest, with `GetPriestSupportDataAsync?userType=8` and save `Usertype: 8`. `Email` = userName and `Password` = confirm are sent even when access is off (empty values). DOB is sent as `MM/DD/YYYY` (Priest uses `MM-DD-YYYY`).
4. **Backend:**
   - 1.2 with `Usertype` 8: no pastor or history branch.
   - Because `ParishId > 0` and `DioceseId > 0`, the `InstituteMemberDetails` link is **never written** (D-9). Only `UserDetails.DioInstituteId` is stored.
5. **Permissions:** none on the page; server anonymous.
6. **Defects:**
   - D-1, D-2, D-3, D-5, D-6.
   - A stray `debugger;` statement remains in the code.
   - D-9: institute membership is lost.

### 2.5 ViewSisters / AddSisters: "Religious Women Details" / "Add/Edit Religious Woman Details"

1. **Routes:** `/religious-sisters-details`, `/add-religious-sister`, `/edit-religious-sister/:UserId` (`AppRouting.jsx:300-305`). Files in `nonOrdainedMember\religiousSisters\`.
2. **UI:**
   - **List:** same as Brothers, with columns First Name, Last Name, Designation, Email, Mobile Number. **No promote button.** Button **Add Religious Woman**. The 500 toast is a "warning".
   - **Add:** same as AddBrothers, with these differences:
     - `Usertype 9`;
     - Prefix from `GetUserPrefix 9` (5, 19, 22, 23);
     - Formation uses `objSisterFormationStageList` (`UserType={9}`);
     - the sacrament panels are **inline copies** (the "Holy Eucharist" title differs from the shared component);
     - initial `GetPriestSupportData` uses `GetUserList.dioceseID` while the others use the slice id;
     - the save-failed toast typo reads "Save Faileds".
   - The initial values contain `Usertype: 6` (`AddSisters.jsx:330`), but the payload sends `9`.
3. **API:** `GetPriestDetailsAsync?userType=9`, `GetPriestSupportDataAsync?userType=9`, `SavePriestAsync` (`Usertype: 9`, `dioInstituteId` = raw select value), `DeletePriestProfile`.
4. **Backend:** as Brothers (role 9).
5. **Permissions:** `=== 2` disables Add, Edit and Delete on the list.
6. **Defects:** same as Brothers. `dioInstituteId` is sent unparsed: empty string to a nullable int, so binding is lenient.

### 2.6 ViewSeminarian / AddSeminarian: "Semenarian Details" (sic)

1. **Routes:** `/view-semenarian-details`, `/add-semenarian-details`, `/edit-semenarian-details/:UserId` (`AppRouting.jsx:306-311`). The files have a **trailing space in their names**: `ViewSeminarian .jsx`, `AddSeminarian .jsx`.
2. **UI:**
   - **List** (title "Semenarian Details"). Columns: action (Edit, Delete, **Approve to be certified as an ordained priest**), First Name, Last Name, **Community**, **Parish Name**, Designation, **Email** (`email` = login user name, not memberEmail). Button **Add Semenarian**.
   - **Add** page:
     - The card title reads **"Add Religious Men" / "Edit Religious Men"** (`AddSeminarian .jsx:799`, a copy-paste error).
     - Fields as Brothers, but **no Blood Group** and no Institute.
     - "Name of Parish" carries a mandatory asterisk but is **not** validated.
     - Formation uses `UserType={8}`.
     - Save navigates to `/view-semenarian-details`; toasts -99 and 500.
3. **API:**
   - `GetPriestDetailsAsync?userType=35`;
   - `GetPriestSupportDataAsync?DioceseId` **without `userType`**, which binds to 0: Designation is unfiltered and the Prefix list is the default (1, 2, 3, 7);
   - `SavePriestAsync` (`Usertype: 35`);
   - `DeletePriestProfile`;
   - `PromoteReligiousbrotherASpastorbyId`.
4. **Backend:**
   - Save inserts `CHMSRoleId = 35` and `UserRoleXref(…, 35)`.
   - **Defect S-1:** `dbo.Roles` has **no RoleID 35**. `GetPriestProfile` uses `JOIN dbo.Roles r ON r.RoleID = u.CHMSRoleId` in both the list and the detail query, so **saved seminarians never appear in the list and cannot be loaded for edit**. The old DB has 0 seminarians.
   - A seminarian saved without a parish would also be excluded by the `pd.DioceseId` filter.
5. **Permissions:** `=== 2` on the list.
6. **Defects:**
   - S-1: the feature is non-functional end to end.
   - Wrong page title.
   - Missing userType on the support-data call.
   - D-1 / D-2 / D-3.

### 2.7 PastorTransfer: "Pastor Transfer"

1. **Route:** `/pastor-transfer` (`AppRouting.jsx:295`). File `pastorTranfer\index.jsx`.
   - `partials\ParishListTransfer.jsx` and `partials\PastorsList.jsx` are **unused prototypes** with hard-coded sample data (parish names, a stepper "Parishes / Pastors / Assign Pastors") and no API calls. Nothing routes to them.
2. **UI:**
   - Filter: **Parish** select (placeholder and first option "All" = "0"; options from `objParishList` of the list response) plus a **Filter** button.
   - Plain MUI table (scrollable, max 600 px, no paging, sorting, search or export). Columns:
     - **Pastor Name** (first + last)
     - **Current Parish**
     - **Current Role**
     - **No of Years** (`GetExperience` text)
     - **Transfer To** (select of parishes, first option "Same as current Parish" = 0)
     - **Role** (select of local list 1 Pastor / 2 Assistant Pastor / 3 Associate Pastors; disabled while Transfer To = "0")
   - Client rules: a toast "Only one pastor can be assigned to a parish" blocks a second role-1 row for the same target. Yup: `targetRole` is required when `targetParish` is not "0". As written the `when` references a sibling field and is ineffective.
   - Button **Transfer** (disabled when access right is 2). With nothing selected it warns "Please select atleast one pastor to transfer". Success toast "Pastor transfered successfully" when `transferStatus.resultData === 200`; the list is then re-fetched without the filter.
3. **API:**
   - Load: `GET /Priest/GetPriestListAsync?DioceseId=<GetUserList.dioceseID>`. Filter adds `ParishId`.
   - Response: `objPastorList` (UserId, FirstName, LastName, currentParish, CurrentParishName, DateFrom, DateTo, RoleId, CurrentOrgId, NoOfYears, CurrentRole) and `objParishList`.
   - Transfer: `POST /Priest/TransferPriestAsync` JSON (`index.jsx:121-146`). Rows are grouped by target parish:
     - `parishIds` = "p1,p2";
     - `pastorIds` = "u|0 $ u|0";
     - `assistantPastorsId` = "u1,u2 $ 0" (role 2);
     - `associatePastorsId` = (role 3) "...";
     - `transferBy` = GetUserList.userId;
     - `dioceseId` = GetUserList.dioceseID.
4. **Backend:**
   - **`Diocese.GetPastorList`:** UserDetails with `CHMSRoleId IN (6,11,12)`, diocese, not deleted, active. LEFT JOIN ParishDetails on `ud.ParishId` and `Diocese.PriestHistoryDetailsXref` on (parish, user) with `ISNULL(ph.IsActiveParish,1)=1`; optional parish filter. Second set: parishes `"Name(City)"`, `IsSubstation=0`, active. Bishops (role 4) are excluded.
   - **`Diocese.PastorTransfer`** (from DB): loops over `parishId` CSV, popping `$`-separated groups. For each target parish ≠ 0:
     - **Pastor:**
       - `EXEC Parish.CheckPreviousParish(@pastor, @DioceseId, @TransferBy, @target, 6)`. This finds where the priest currently serves, as `ParishPastorId`, `AssociatePastorsXrefId` or `AdministrativePastorsXrefId`. It removes him there: `ParishPastorId = NULL`, or `dbo.DeleteValueFromString` on the CSV column plus a delete of the xref row. Then `Diocese.PastorHistoryUpdate` closes the last history row (`DateTo = now`, `IsActiveParish = 0`) and inserts a new one (Previous/CurrentOrgId, RoleId, DioceseId, TransferedBy, DateFrom now). Finally it sets `UserDetails SET ParishId = target, CHMSRoleId = role`.
       - If the target already had a pastor, that pastor's last history row is closed and his `ParishId` set NULL. His role is unchanged.
       - `ParishDetails.ParishPastorId = @pastor`.
     - **"Assistant" list (UI role 2):** CheckPreviousParish with role **12**, then appended to **`AssociatePastors`**; `Parish.AssociatePastorsXrefId` is rebuilt.
     - **"Associate" list (UI role 3):** CheckPreviousParish with role **11**, then appended to **`AdministrativePastorId`**; `Parish.AdministrativePastorsXrefId` is rebuilt.
     - Then `SELECT 200`.
     - No transaction. If `parishIds` is empty (only untouched rows), no `SELECT 200` runs, so the result is 0 and "Failed" with no toast.
   - **Tables written:** ParishDetails, Parish.AssociatePastorsXrefId, Parish.AdministrativePastorsXrefId, Diocese.PriestHistoryDetailsXref, dbo.UserDetails (fires SSO and EDV triggers).
5. **Permissions:** UI `=== 2` disables Transfer. **The server is anonymous; `transferBy` and `dioceseId` come from the client, and target parishes and pastors are not checked to belong to that diocese.**
6. **Defects:**
   - **T-1:** role-to-column mapping is swapped against `SavePriestDetails`. Save puts role 11 (Associate) in `AssociatePastors` and 12 (Assistant) in `AdministrativePastorId`; Transfer does the opposite.
   - **T-2:** `endpoint_index.md` names the wrong proc (see top note).
   - **T-3:** the CSV / `$` string protocol; `system_PopString` fails silently on malformed input.
   - **T-4:** no transaction.
   - The detached previous pastor keeps role 6 with no parish.
   - The Yup rule is ineffective.
   - The parish filter is lost after a transfer.

### 2.8 ViewStaff: "Staff Details"

1. **Route:** `/staff` (`AppRouting.jsx:313`). File `staff\ViewStaff.jsx`. Card title **"Staff Details"**.
2. **UI:**
   - Grid (`CommonDataTable`, export "Staff Details"). Columns:
     - action: Edit, Delete. Both are meant to be disabled when `row.original.IsReferred === 1`, but the property is never returned and uses the wrong case, so **they are never disabled**.
     - **Id** (`staffCode`)
     - First Name
     - Last Name
     - **Mobile Number** (`phoneNumber`, formatted in SQL by `dbo.fnFormatPhoneNumber`)
     - **Email** (`email` = login user name)
     - **Status** (`isActive` = "Active" / "Inactive")
   - Header buttons:
     - **Add Staff**: Link to `/add-staff`, resets the slice.
     - **Import**: Link to `/import-user`.
   - Edit navigates to `/add-staff/{enc}`.
   - Delete asks for confirmation; toast "Deleted successfully" / "Delete failed" on `statusCode`.
3. **API:**
   - `POST /StaffDetails/GetStaffDetailsAsync` body `{UserTypeId: 7, DioceseID}`. `DioceseID` comes from `login.userdata.objUserDetail.dioceseID` or `GetUserList`. The response is `GridResultArgs.resultData` (list).
   - `DELETE /UserProfile/DeleteUserProfileAsync?UserId`.
4. **Backend:**
   - **`Diocese.GetStaffDetails`** (UserTypeId 7): `UserDetails JOIN Roles WHERE R.TypeId IN (1,0) AND IsDeleted=0 AND RoleId IN (1,7) AND DioceseId=@ AND IsFromDiocese=1 AND IsAdmin=0`, ordered by created date desc. Admins (role 1) are listed as staff. **Staff whose primary role is a diocese custom role are not listed.**
   - **Delete:** `UserProfileController` (`[Authorize]`) -> `UserProfileService` -> `Parish.DeleteUserProfileDetails`: `UPDATE UserDetails SET IsDeleted=1` only (`IsActive` and `UserRoleXref` are untouched, no audit user), then `SELECT 200`. The SSO trigger propagates IsDeleted.
5. **Permissions:** UI `=== 2` disables Add, Import, Edit and Delete. Server: JWT required, but the diocese comes from the body and the delete accepts any userId (IDOR).
6. **Defects:**
   - The IsReferred column is dead.
   - Admin and staff are mixed.
   - Custom-role staff are invisible.
   - The delete has no ownership check and no audit.

### 2.9 AddStaff: "Add Staff Details" / "Edit Staff Details"

1. **Route and file:**
   - Routes `/add-staff` and `/add-staff/:userid` (`AppRouting.jsx:314-315`).
   - File `staff\AddStaff.jsx`.
2. **UI:**

**Basic Information panel**

| Label | Control | Required | Client validation | Source / notes |
|---|---|---|---|---|
| Upload Image | ImageUpload | no | client type check | multipart `profileImage` |
| **Id** | Text | yes, when the diocese setting is manual | max 15; **disabled on edit** | shown when `PrefixSetting === false` (`Settings/GetSettingsbyIdAsync` -> `settingsDetails.isManual`; despite its name `isManual=1` means *automatic* codes) or on edit |
| Prefix | Select | no | none | `prefixSupportDataList` (`GetUserPrefix` default: 1, 2, 3, 7) |
| First Name | Text | yes | max 50 | |
| Middle Name | Text | no | max 50 | |
| Last Name | Text | yes | max 50 | |
| Gender | Radio Male 0 / Female 1 | yes | none | |
| Date of Birth | DatePicker | no | none | sent as ISO; empty sends `1900-01-01` |
| Blood Group | Select | yes | none | `objBloodGroupList` |
| Parish | Select | no | none | `GET /Common/GetParishBydioceseId?DioceseID` (`dbo.GetParishByDioceseID`) |
| Mission Parish | Select | no | none | `GET /Common/GetMissionParishByparishId?ParishId` on Parish change |
| Roles | MultiSelect | yes | none | `userRoleSupportDataList` = Roles `IN (1,7) OR R.ParishId = @DioceseId` (custom diocese roles stored with ParishId = DioceseId); value is a comma string |
| Primary Role | Select | yes | none | filtered to the selected Roles -> `roleId` -> `CHMSRoleId` |
| Mobile Number | Mask | yes | at least 10 digits | |
| Email | Text | no | `email()` | -> `MemberEmail` |

**Contact Details panel:**
- Address Line 1 (required, 100), Address Line 2 (100), City (required, 50).
- State (required, `GET /Common/GetStateDetailsById?CountryId`).
- Zip (required, regex as Priest).
- Country (required, `GET /Common/GetCountryDetails`). Country change reloads the states.
- "Same as Physical Address" (checkbox, default checked; mailing fields are shown and required when unchecked). Mailing State uses a separate state list per mailing country.

**Access / Security panel**

| Label | Control | Required | Client validation | Notes |
|---|---|---|---|---|
| User Name | Text | yes | `email()`, max 100 | -> `Email` (login) |
| Password | PwdTextbox | required on add; optional on edit (blank keeps old) | same regex as Priest, max 50 | |
| Confirm Password | Text | on add | must equal Password | |
| Locked Out of Account | Radio Yes 1 / No 0 | n/a | none | |
| Disable Account | Radio **Yes 0 / No 1**, default 1 | n/a | none | inverted on purpose: the value is stored in `IsActive` |

- There is no "Allow Sign In Access" control. The server always sets `PortalAccess=1`.
- **Buttons:**
  - **Save** first copies physical to mailing when "same" is checked, then submits.
  - **Cancel** (Link to `/staff`).
  - Toasts in the thunk: 200 "Saved successfully" (then navigate to `/staff`), -99 "Email already exists", -98 "Id already exists", else "Unable to save".
3. **API:**
   - Load:
     - `GET /Common/GetCountryDetails`;
     - `GET /Common/GetParishBydioceseId`;
     - `GET /StaffDetails/GetStaffDetailByIdAsync?UserId=<id|0>&DioceseID`, which **is also called in add mode** to obtain the dropdowns;
     - `GET /Settings/GetSettingsbyIdAsync?DioceseId`.
   - Save: `POST /StaffDetails/SaveStaffDetailsAsync` multipart:
     - `DioceseID` and **`OrgId = dioceseID`**, `StaffCode`, `userId`, names, `DOB`, `bloodGroup`, `gender`;
     - `Email`, `Password`, `phoneNumber`, `roleId`, `userRoles`;
     - physical and mailing fields;
     - **`sameasPhysicalAddress: isChecked ? false : true`** (`AddStaff.jsx:248`, inverted; edit reverses it, so the column means the opposite for other readers);
     - `IsLockedout`, `IsDisabled`, `Prefix`, `ParishId`, `MissionParishId`, `profileImage`, `MemberEmail`.
4. **Backend:**
   - **Controller** (`StaffDetailsController.cs:78-127`): photo saved as in Priest (no validation, static `wwwroot`). Without a photo it sets "Failed", which is then overwritten by the service result.
   - **Repository:** `ParishId` and `MissionParishId` are passed as **`DbType.Int16`** (`DioceseStaffDetailsRepository`, SaveStaffDetailsAsync). Ids above 32767 overflow, which throws and returns status 0 -> "Unable to save".
   - **`Diocese.SaveStaffDetails`:**
     - **Insert:**
       - Login `Email` duplicate among all non-deleted users, all dioceses and all portals: **-99**.
       - `StaffCode = @StaffCode AND DioceseId = @DioceseId` (no IsDeleted filter): **-98**.
       - Auto code when `DioceseSetting.ISMANUAL = 1`: `StaffPrefix + (count of all active users in the diocese + 1)`. The count is not staff-only, so the code is not unique or sequential and has no -98 check.
       - `INSERT UserDetails` with `IsActive = @IsDisabled`, `OrgId 0`, `MasterUserId 0`, `CreatedBy 0`, `JoinedDate now`, `Password = EncryptUserPassword`, `IsFromDiocese = 1`, `PortalAccess = 1`, `IsAdmin = 0`, `UserRoles` CSV.
       - **Bug: the column list `PhysicalState, PhysicalCountry` is matched with the values `@PhysicalCountry, @PhysicalState`, so state and country are swapped on insert.**
       - Then `UserRoleXref` gets one row per role in the CSV, and `StaffCode = @StaffCodeGen`.
     - **Update:**
       - Email duplicate check (excluding self): -99.
       - `UPDATE` sets everything, including `IsActive=@IsDisabled`, `OrgId=0`, `MasterUserId=0`, `PortalAccess=1`, `StaffCode=@StaffCode`.
       - **`LogoName/LogoPath/UniqueFileName` are overwritten with `''` when no new photo is uploaded, so the photo is lost on edit.**
       - The password changes only when non-empty.
       - `UserRoleXref` is rebuilt.
     - Then, **always** (also after a -99), `EXEC dbo.UpdateUserEmail(@UserId, @MemberEmail)` and `EXEC dbo.UpdateUserPhones(@UserId, @PhoneNumber)`. For a failed insert they run with UserId 0.
     - **The procedure body ends with `select * from [optionccom_chms].[dbo].UserDetails`** (after the final `END`, inside the same batch). Every staff save returns the **entire user table** as an extra result set, with a hard-coded database name.
     - No transaction.
   - **`Diocese.GetStaffDetailsById`:** profile with **no diocese filter**, `IsActive AS IsDisabled`, `SubParishId AS MissionParishId`, `UserRoles`, `StaffCode`; then blood groups, `GetUserPrefix` and the role list.
5. **Permissions:** no page check; JWT required on the server, all ids from the client.
6. **Defects:**
   - State and country swapped on insert.
   - Photo lost on edit.
   - The `SELECT *` tail.
   - Int16 parish ids.
   - Inverted "same as physical" flag.
   - Global login-e-mail uniqueness with no IsActive filter; `MemberEmail` not checked.
   - Non-unique auto codes.
   - The add page makes a by-id call with `UserId=0`.

### 2.10 ImportUsers: "Import Staff"

1. **Route:** `/import-user` (`AppRouting.jsx:316`), via the ViewStaff "Import" button. File `staff\ImportUsers.jsx`.
2. **UI:**
   - 4-step stepper: **Download Template**, **Upload Data**, **Validate Data**, **Save Data**, with **Prev** / **Next** / **Submit** buttons.
   - **Step 0:** **Download Template** button. Next calls GetUserImportedData and moves to step 1.
   - **Step 1:** "Upload Staff Excel File" (`FileUpload accept=".xlsx"`; the client checks the extension and warns "Please select a valid excel(.xlsx) file."). The upload happens immediately on file select.
     - Next is enabled only when `isDataExists == 1`.
     - If `hasErrorFreeData == 1`, it jumps to step 3 (final data), else to step 2.
   - **Step 2:** error grid (`BasicTable`). Columns:
     - **Error Description** (rendered with **`dangerouslySetInnerHTML`**, `:222`)
     - Id, First Name, Last Name, Gender, Mobile Number
     - Address Line 1, Address Line 2, City, State, Zip Code, Country
     - User Name
     - **Password** (clear text)
     - Next is disabled while errors exist; the user must fix the file and re-upload.
   - **Step 3:** final grid with the same columns minus Error Description (**passwords in clear text** again).
   - **Submit** asks "Are you sure want to import staff data?", then runs the final confirmation.
     - On `statusCode 200`: toast with the server message, then navigate to `/staff`.
     - On 204: error toast (unreachable).
3. **API** (`DioceseId` from `state.login.DioceseId`; the thunk falls back to GetUserList only when the value is exactly 0, so `undefined` sends no id):
   - `GET /StaffDetails/GetUserTemplateAsync?DioceseId` (blob, saved as "Import Staff.xlsx");
   - `POST /StaffDetails/ImportUserDataAsync?DioceseId` multipart `UserFile`;
   - `GET /StaffDetails/GetUserImportedData?DioceseId&DioceseId=…`. The URL literally contains `?DioceseId` plus the param (`StaffAction.js`), so the first value is empty; the model binder will likely reject it (unverified);
   - `GET /StaffDetails/GetUserFinalDataAsync?DioceseId`;
   - `POST /StaffDetails/UserFinalConfirmationAsync?DioceseId`.
   - Settings: `GET /Settings/GetSettingsbyIdAsync` (PrefixSetting is fetched but no longer used; the column logic is commented out).
4. **Backend** (`StaffDetailsController.cs:147-387`, GemBox.Spreadsheet plus ACE OLEDB):
   - **Template:** loads `wwwroot\Attachment\Diocese\Staff.xlsx` (GemBox), calls `Diocese.GetVicariates` only to read set 2 (`DioceseSetting.ISMANUAL=1`), and if automatic **hides column A (Id)**. Returned as `NewStaff_{DioceseId}.xlsx`.
   - **Upload:**
     - Requires `DioceseId > 0`.
     - Saves the file to **`wwwroot\Attachment\Diocese\UserImportFiles\{DioceseId}_{guid}{ext}`**. It is never deleted, sits under static files and contains clear-text passwords.
     - Loads it with GemBox. It requires **more than one worksheet** and the 13 header cells, in order, `Id *`, `First Name *`, `Last Name *`, `Gender *`, `Mobile Number *`, `Address Line 1 *`, `Address Line 2`, `City *`, `State *`, `Zip Code *`, `Country *`, `User Name *`, `Password *` (a null cell throws).
     - It then runs `Diocese.DataImport_UserInitializeGenericImport` (`DELETE DataImport_User WHERE DioceseId`).
     - It reads sheet `[Staff$]` through **`Microsoft.ACE.OLEDB.12.0`** (Windows plus the ACE driver; `select {DioceseId} AS DioceseId, * from [Staff$]`, where the id is a long, so there is no injection) and **`SqlBulkCopy` into `[Diocese].[DataImport_User]`** (column mapping to StaffCode, FirstName, LastName, Gender, PhoneNumber, PhysicalAddress1/2, PhysicalCity, PhysicalState, PhysicalZipCode, PhysicalCountry, Email, Password).
     - The OLEDB connection and reader are never disposed.
     - Then `Diocese.DataImport_UserInitialDelete_UnwantedData`, then returns `GetUserImportedData`.
   - **Validation** (`DataImport_UserInitialDelete_UnwantedData` + `DataImport_User_ValidateEmailDuplication`):
     - Duplicate User Name, within the file or against active non-deleted `UserDetails.Email` (all dioceses): "User Name already exists".
     - Manual mode: Id required, and "Id already exists" against the file plus `UserDetails` of the diocese.
     - **Automatic mode resets `HasError = 0` for every row, wiping the e-mail-duplicate errors.** The description text stays, but the row passes as valid.
     - Required checks: First, Last, Gender, User Name, Password, Address 1, City, Zip.
     - State must match `States_Full.StateName`; Country must match `Countries.Country`.
     - Zip must be 5 or 9 digits.
     - Mobile is required and must have 10 digits (`dbo.RemoveNonNumericCharacters`).
     - The errors are HTML strings (`...</br>`), rendered raw by the client.
     - Unused code: `@StaffPrefix` is read from `DioceseSetting` **without a WHERE**, and `@ParishId` is never set.
   - **Error and final grids:** `DataImport_Usernew_getGenericImportPage` (HasError=1 rows) and `DataImport_UserFinalData` (HasError=0 rows) return XML (`FOR XML PATH`), deserialised with `XmlSerializer`. Both **include `Password`**. `GetUserImportedData` adds `IsDataExists` (`DataImport_CheckUserImportData`) and `HasErrorFreeData` (1 when the error list is empty).
   - **Confirm** (`DataImport_UserCompleteGenericImport`):
     - Builds XML of **all** staging rows of the diocese. **There is no HasError filter; error rows are imported if the client skips the step.**
     - Calls `DataImport_UserFinalDataMigrate`, which runs in a transaction:
       - inner-joins state and country by name (rows that do not match are silently dropped);
       - Gender Male gives 0, Female gives 1, anything else NULL;
       - `RoleId 7`;
       - inserts `UserDetails` with `MemberEmail = Email = user name`, `Password = EncryptUserPassword`, `IsFromDiocese 1`, `PortalAccess 1`, `IsActive 1`, `OrgId 0`, `UserRoles '7'`;
       - `StaffCode` is the file value, or `StaffPrefix + count + ROW_NUMBER` in automatic mode.
     - **No `UserRoleXref` rows**, no `UserEmails` / `UserPhones`.
     - The staging rows are then deleted, and the proc returns `SELECT 200`.
     - The service always reports success (`result != null` on a long), so failures show "imported".
   - The single-row EDV insert trigger processes one row of the batch at most, and only if a parish is set (never, for imported staff).
5. **Permissions:** JWT on the server; the page performs no check (the Import button is disabled for access right 2, but the URL is open).
6. **Defects:**
   - Clear-text passwords: shown in two grids, kept in a staging table, and kept in a public-folder upload.
   - XSS through `dangerouslySetInnerHTML` of Excel-derived text.
   - Automatic mode wipes the duplicate-e-mail errors.
   - The server imports error rows.
   - No `UserRoleXref`.
   - The final status is always success.
   - Windows-only ACE OLEDB dependency; resource leaks.
   - The malformed `GetUserImportedData?DioceseId` URL.

---

## 3. Consolidated defects and risks (priority order)

| # | Severity | Item | Where |
|---|---|---|---|
| R-1 | Critical | `PriestController` is `[AllowAnonymous]`: anonymous list, read (with password), create (incl. bishop and pastor logins), delete, promote and transfer of clergy and members | `PriestController.cs:17` |
| R-2 | Critical | Reversible password storage with a hard-coded pass-phrase in `dbo.EncryptUserPassword`/`DecryptUserPassword`; `GetPriestProfile` returns the decrypted password and the edit forms display it; the import grids and staging table hold clear-text passwords; uploaded import files stay in `wwwroot` | procs, `AddPriest.jsx:587`, `ImportUsers.jsx:189,284` |
| R-3 | High | All scope and audit ids (DioceseId, LoginUserId, TransferBy, CreatedBy) come from the client (localStorage decrypted with the constant key (the hard-coded constant, value not reproduced)); by-id reads have no diocese filter (IDOR) | all |
| R-4 | High | Unvalidated file uploads (any extension) saved under the static `wwwroot` (stored XSS / malware hosting) | Priest and Staff controllers |
| R-5 | High | Cross-database triggers (SSO, EDV, Donor, Volunteer, Event) fire on every user insert or update; single-row logic; one trigger runs `SELECT * FROM UserDetails`; `SaveStaffDetails` also ends with `SELECT *` of the whole table | 0.2, 2.9 |
| R-6 | High | Seminarian role 35 is missing from `dbo.Roles`, so seminarians are invisible after save | S-1 |
| R-7 | High | No transactions in `SavePriestDetails`, `SaveStaffDetails` or `PastorTransfer` (multi-table writes) | procs |
| R-8 | Medium | Staff insert swaps PhysicalState and PhysicalCountry; staff edit wipes the photo; Int16 parish ids | 2.9 |
| R-9 | Medium | Pastor Transfer stores Associate and Assistant in the opposite CSV columns from Save | T-1 |
| R-10 | Medium | CSV and `$`-delimited list protocols (education, formation, transfer) break on commas and HTML; `ParishDetails.AssociatePastors` and `AdministrativePastorId` are themselves CSV columns | 1.2, 2.7 |
| R-11 | Medium | Bishop-uniqueness check is wrong for other roles; MemberEmail uniqueness includes deleted and blank rows; staff login-e-mail uniqueness is global with no IsActive filter; auto staff codes are not unique | procs |
| R-12 | Medium | Failures are invisible: HTTP 200 always, `ResultData` empty on 500, import "success" even on failure; several toast branches are dead code | services and pages |
| R-13 | Medium | Import: automatic mode clears the duplicate-e-mail errors; the server imports rows with errors; no UserRoleXref; ACE OLEDB (Windows-only) | 2.10 |
| R-14 | Low | `handleCountryChange` is undefined (Country cannot change on four forms); seminarian page title says "Religious Men"; leftover `debugger`; community list shows only inactive communities; institute membership never stored for brothers and sisters; state-changing GET for promote | pages |
| R-15 | Low | All lists are loaded whole and paged on the client; `GetPriestProfile` list runs 9 correlated EXISTS per row; `GetPriestSupportData` returns 17 sets read by position (a conditional set shifts them) | 1.1, 1.4 |
| R-16 | Low | Dead code: `HolyOrder.jsx`, the History modal, the `pastorTranfer/partials/*`, the exported `Diocese.TransferPriest` | |

---

## 4. Summary table

| Page | Endpoints | Procedures | Tables written | Tables read |
|---|---|---|---|---|
| ViewPriest | Priest/GetPriestDetailsAsync (userType 6), Priest/DeletePriestProfile, UserRights/GetAccessRights | Diocese.GetPriestProfile, Diocese.DeletePriestProfile, Diocese.FetchAccessRights | dbo.UserDetails (soft delete; fires SSO/EDV triggers) | UserDetails, Roles, UserPosition, Diocese, ParishDetails, Communities, Assignments, Parish.CouncilDetails/CouncilMemberDetails, CommunityMembers, Commission/Commissioners, Parish.AssociateGroup/Member, Parish.AssociatePastorsXrefId, Parish.AdministrativePastorsXrefId, Parish.InstituteMemberDetails, Parish.InstitutionMemberDetails, Diocese.ModuleRights |
| AddPriest (+ AddEducation, Formation, History, Sacraments; HolyOrder unused) | Parish/GetParsihSupportData, Priest/GetPriestSupportDataAsync, Priest/GetPriestDetailsAsync, Priest/GetSubParishDataAsync, Priest/GetProgramDataAsync, Priest/SavePriestAsync | Diocese.GetParishSupportDetails, Diocese.GetPriestSupportData (+ dbo.GetUserPrefix), Diocese.GetPriestProfile (+ dbo.DecryptUserPassword, dbo.GetExperience), Diocese.GetSubParish, Diocese.GetProgram, Diocese.SavePriestDetails (+ dbo.EncryptUserPassword, Diocese.PastorHistoryUpdate, dbo.UpdateUserPhones, dbo.SplitString, dbo.system_PopString) | dbo.UserDetails, dbo.UserRoleXref, dbo.MemberSacramentsDetails, Diocese.EducationDetails, Diocese.PriestFormationDetailsXrefId, Diocese.PriestHolyOrderDetailsXrefId, Diocese.PriestHistoryDetailsXref, dbo.ParishDetails (ParishPastorId / AssociatePastors / AdministrativePastorId), Parish.AssociatePastorsXrefId, Parish.AdministrativePastorsXrefId, Parish.InstituteMemberDetails, Parish.InstitutionMemberDetails, dbo.UserPhones; files wwwroot/Attachments/Profile and PriestSignFiles; triggers to optionccom_sso / optionccom_catholicsoft / optionccom / optionccom_ffis / OPTIONCMM | BloodGroups, UserPosition, StudyLevel, Program, FormationStage, Ministers, ParishDetails, Diocese.InstituteNames, Parish.InstituteDetails, Assignments, Communities, ManagementRoles, Prefixes, Diocese, Parish.InstitutionDetails, UserDetails, Roles, Countries, States_Full, MemberSacramentsDetails, (support: states, countries, vicariates via GetParishSupportDetails) |
| ViewBrothers | Priest/GetPriestDetailsAsync (8), Priest/DeletePriestProfile, Priest/PromoteReligiousbrotherASpastorbyId | Diocese.GetPriestProfile, Diocese.DeletePriestProfile, Diocese.PromoteReligiousMenAsPastor | dbo.UserDetails (IsDeleted / IsActive, or CHMSRoleId=6, Promotedby, PromotedOn) | as ViewPriest |
| AddBrothers | as AddPriest (userType 8; no GetProgram difference) | as AddPriest | as AddPriest minus the ParishDetails / history / pastor xref branch | as AddPriest |
| ViewSisters | Priest/GetPriestDetailsAsync (9), Priest/DeletePriestProfile | Diocese.GetPriestProfile, Diocese.DeletePriestProfile | dbo.UserDetails | as ViewPriest |
| AddSisters | as AddBrothers (userType 9) | as AddPriest | as AddBrothers | as AddPriest |
| ViewSeminarian | Priest/GetPriestDetailsAsync (35), Priest/DeletePriestProfile, Priest/PromoteReligiousbrotherASpastorbyId | Diocese.GetPriestProfile, Diocese.DeletePriestProfile, Diocese.PromoteReligiousMenAsPastor | dbo.UserDetails | as ViewPriest (returns nothing: no Roles row 35) |
| AddSeminarian | as AddBrothers (support call without userType; save Usertype 35) | as AddPriest | as AddBrothers (UserRoleXref RoleID 35) | as AddPriest |
| PastorTransfer | Priest/GetPriestListAsync, Priest/TransferPriestAsync | Diocese.GetPastorList (+ dbo.GetExperience), **Diocese.PastorTransfer** (+ Parish.CheckPreviousParish, Diocese.PastorHistoryUpdate, dbo.DeleteValueFromString, dbo.SplitString, dbo.system_PopString) | dbo.ParishDetails, Parish.AssociatePastorsXrefId, Parish.AdministrativePastorsXrefId, Diocese.PriestHistoryDetailsXref, dbo.UserDetails (ParishId, CHMSRoleId; triggers) | UserDetails, ParishDetails, Diocese.PriestHistoryDetailsXref, Roles |
| ViewStaff | StaffDetails/GetStaffDetailsAsync, UserProfile/DeleteUserProfileAsync | Diocese.GetStaffDetails (+ dbo.fnFormatPhoneNumber), Parish.DeleteUserProfileDetails | dbo.UserDetails (IsDeleted) | UserDetails, Roles |
| AddStaff | Common/GetCountryDetails, Common/GetStateDetailsById, Common/GetParishBydioceseId, Common/GetMissionParishByparishId, StaffDetails/GetStaffDetailByIdAsync, Settings/GetSettingsbyIdAsync, StaffDetails/SaveStaffDetailsAsync | dbo.GetCountryDetails, dbo.GetStateDetailsById, dbo.GetParishByDioceseID, dbo.GetMissionParishByparishId, Diocese.GetStaffDetailsById (+ dbo.GetUserPrefix), Diocese.GetDioceseSettingDetails, Diocese.SaveStaffDetails (+ dbo.EncryptUserPassword, dbo.UpdateUserEmail, dbo.UpdateUserPhones, dbo.SplitString) | dbo.UserDetails, dbo.UserRoleXref, dbo.UserEmails, dbo.UserPhones; file wwwroot/Attachments/Profile; triggers (0.2) | UserDetails, Diocese.DioceseSetting, BloodGroups, Prefixes, Roles, Countries, States_Full, ParishDetails, Diocese.BannerImages |
| ImportUsers | StaffDetails/GetUserTemplateAsync, StaffDetails/ImportUserDataAsync, StaffDetails/GetUserImportedData, StaffDetails/GetUserFinalDataAsync, StaffDetails/UserFinalConfirmationAsync, Settings/GetSettingsbyIdAsync | Diocese.GetVicariates, Diocese.DataImport_UserInitializeGenericImport, Diocese.DataImport_UserInitialDelete_UnwantedData (+ DataImport_User_ValidateEmailDuplication, dbo.RemoveNonNumericCharacters), Diocese.DataImport_CheckUserImportData, Diocese.DataImport_Usernew_getGenericImportPage, Diocese.DataImport_UserFinalData, Diocese.DataImport_UserCompleteGenericImport (+ DataImport_UserFinalDataMigrate, dbo.EncryptUserPassword), Diocese.GetDioceseSettingDetails | Diocese.DataImport_User (SqlBulkCopy staging; delete, update, delete), dbo.UserDetails (bulk insert; EDV insert trigger); file wwwroot/Attachment/Diocese/UserImportFiles | Diocese.Vicariate, Diocese.DioceseSetting, Diocese.DataImport_User, UserDetails, States_Full, Countries, dbo.Diocese; template wwwroot/Attachment/Diocese/Staff.xlsx |

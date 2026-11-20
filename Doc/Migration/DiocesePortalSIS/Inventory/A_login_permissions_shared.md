# A - Login, permissions and shared parts (OptionCSIS Diocese Portal)

Read-only discovery of the legacy ASP.NET Core 2.2 MVC app `OptionC.DiocesePortal` (OptionCSIS solution) and the `optionccom` database, for the migration to the Catholic Connect Diocese service.
Scope: the cross-cutting parts (login, session, permissions, school grants, access checks in every controller, dashboard, Supports area, settings, side effects, DB change scripts).

Conventions used below:

- `P:` = `D:\Devops_Projects\OptionC_SRC_PATH\Source\OptionCSIS\OptionC.DiocesePortal\` (the legacy portal). Other projects are named from `...\Source\OptionCSIS\`.
- `file:line` refers to the source file as it is on disk (2025-01-30 build).
- Row counts come from `optionccom` on 2026-11-18 (counts only, no row values).
- "Other refs" = number of distinct SQL objects outside the `DioceseNew` schema that reference a table in `sys.sql_expression_dependencies` (a proxy for "the school system also reads or changes this data").
- No connection string, password, key, token or personal data is written here. Where a secret exists in the code or the database it is described, not copied.

---

## 1 Login

### 1.1 Login page and form

| Item | Detail |
|---|---|
| Route | `/` (default route `{controller=DioceseLogin}/{action=Index}`, `P:Startup.cs:199`), also `/DioceseLogin/Index` |
| Action | `DioceseLoginController.Index` (`P:Controllers/DioceseLoginController.cs:42-46`) loads the diocese drop-down with `Diocese.general_getLogonPage` (`P:Data/UserBaseDataRepository.cs:109-113`) |
| Diocese list | `dbo.Diocese` rows with `(IsDeleted != 1 AND DioceseCategory IN (1,2)) OR IsDeleted IS NULL`, as XML `LogonPage/DioceseList/SelectOption` (Display = DioName, Value = DioceseID). 189 rows in `dbo.Diocese`. Note the `OR` precedence: a diocese with `IsDeleted IS NULL` is listed whatever its category |
| Inputs | `diocese-select` (DioceseId), `username`, `password` (`P:Views/DioceseLogin/Index.cshtml:109-134`) |
| Submit | jQuery AJAX `POST /DioceseLogin/LoginAuthentication` with `{ username, password, DioceseId }` (`Index.cshtml:247-250`); JSON `{ Success }`; on success `window.location.replace('/dashboard')`, on failure a fixed toastr text |
| Server | `LoginAuthentication(string username, string password, string DioceseId)` `[HttpPost]` (`DioceseLoginController.cs:216-236`) -> private `UserAuthentication` (`:237-314`) -> `[DioceseNew].[DioceseLogin]` via `objHandler.FetchData(..., DataSet)` (`UserBaseDataRepository.cs:45-49`) |
| Validation | None on the server. The "empty user name" guard is always true (`username != null \|\| username != string.Empty \|\| ...`, `:220`). No lockout, no rate limit, no CAPTCHA, no anti-forgery token (0 uses of `ValidateAntiForgeryToken` in the project) |
| Parameters sent | `Username`, `Password` (plain text), `SiteID = 1`, `AffiliationID = DioceseId`, `IPAddress = "0.0.0.0"` (hard-coded, `:245`), `LoginTransferID = token or ""` |

### 1.2 Procedure `DioceseNew.DioceseLogin`

Parameters: `@Username VARCHAR(100), @Password VARCHAR(100), @SiteID INT, @AffiliationID INT, @LoginTransferID VARCHAR(100) = '', @IPAddress VARCHAR(100) = ''`.

Steps:

1. **Token branch.** If `@LoginTransferID != ''`: `DELETE Access.LoginTransfer OUTPUT DELETED.UserID WHERE LoginTransferID = @LoginTransferID` (single use), then reads `Diocese.Users` by that id and sets `@UserName = UserName`, `@Password = dbo.DecryptUserPassword(Password)` and `@AffiliationID = DioID`. The token is then checked like a normal password login. There is **no expiry check** although `Access.LoginTransfer.InsertedDateTime` exists (83 rows in the table, all older than one day).
2. **OptionC staff flag.** `@OptionCLogin = 1` when `dbo.I_Logins` (OptionC internal staff, 80 rows) has a row with `IPAddress = @IPAddress`. The portal always sends `0.0.0.0` and no `I_Logins` row has that value, so the flag is always 0.
3. **Key.** `EXEC Diocese.System_getLoginKey @Passphrase OUTPUT` returns a passphrase hard-coded in the procedure (the same literal as the one hard-coded in `dbo.EncryptUserPassword` / `dbo.DecryptUserPassword`; verified by comparing the definitions, not copied here).
4. **Credential check.**
   ```
   FROM Access.Logins l JOIN Access.SiteLogins sl ON l.LoginID = sl.LoginID
   JOIN Diocese.Users u ON u.ID = sl.UserID
   WHERE u.UserName = @Username
     AND (DecryptByPassPhrase(@Passphrase, u.Password) = @Password
          OR DecryptByPassPhrase(@Passphrase, u.Password) = <fixed literal>)
     AND sl.SiteID = 1 AND u.IsLoginDisabled = 0 AND u.IsDeleted = 0 AND u.DioID = @AffiliationID
   ```
   The second `OR` branch is a **backdoor**: any user whose stored password equals a fixed default word logs in with **any** password. Today 0 site logins have that stored value (count only), but the rule is live.
5. On success: `UPDATE Diocese.Users SET LastLogin = GETDATE()` (only when `@OptionCLogin = 0`) and `INSERT INTO audits.Diocese.UserLogins (UserID, IPAddress, OptionCLogin)` (cross-database `audits`; 2 rows there today, so it is purged or barely used).
6. Builds `@Permissions` = group permissions (`Access.GroupMembers.SiteLoginID` -> `Access.GroupPermissions`) UNION direct permissions (`Access.SiteLoginPermissions` joined to `Access.Permissions`) UNION the constant `5000` when `@SiteID = 1`.
7. Returns three result sets (read in `DioceseLoginController.cs:252-285`):

| Table | Columns | Used for |
|---|---|---|
| 0 user | `FirstName, LastName, SiteLoginID, DioceseID (u.DioID), UserName, UserId (Diocese.Users.ID), DioName` (`Access.SiteLogins` + `Diocese.Users` + `dbo.Diocese`) | Empty when the credentials are wrong; the C# treats "0 rows" as failure (`:253`) |
| 1 permissions | `ID` (permission ids, always contains 5000) | Each id becomes a session key with value `"1"` (`:275-279`) |
| 2 module rights | `ModuleName` (= `DioceseNew.ModuleFeatures.MenuCode`), `UserRight` (`1` when there is no `DioceseNew.ModuleRights` row for `UserID = @UserID` or `AccessRight` is null/1, else `0`) | Each `ModuleName` becomes a session key with `"1"`/`"0"` (`:281-285`). Defaults to "allowed". Returned even for a failed login (no `@UserID` filter matches, so every feature is `1`) |

Errors: the CATCH block re-raises an XML error text with `RAISERROR`.

Functions and procedures it calls: `Diocese.System_getLoginKey` (returns the key), `dbo.DecryptUserPassword` (token branch; `CONVERT(VARCHAR(50), DecryptByPassPhrase(<hard-coded key>, @EncryptedPassword))`).

### 1.3 Where users live and how passwords are stored

| Table | Rows | Role |
|---|---|---|
| `Diocese.Users` | 6,926 (2,180 active: not deleted, login enabled) | The diocese person record **and** the credential: `UserName varchar`, `Password varbinary` (encrypted), `DioID` (the diocese), `IsLoginDisabled`, `IsDeleted`, `LastLogin`, profile and address columns, `SSN varbinary` (2 rows filled), `Permission int` (not used by the portal login). Also holds directory staff without a login (rows without a `SiteLogins` row) |
| `Access.Logins` | 632 | One row per login identity (`LoginID`, `UserName`, `Password varbinary` - all `Password` values are NULL; only the id is used) |
| `Access.SiteLogins` | 625 (all `SiteID = 1`) | `SiteLoginID, LoginID, SiteID, UserID` - links a login to `Diocese.Users.ID` for site 1 (= the Diocese site; `Access.Sites` has 3 rows) |

Password storage: **reversible encryption, not a hash**. `EncryptByPassPhrase` / `DecryptByPassPhrase` with one passphrase hard-coded in three SQL objects (`dbo.EncryptUserPassword`, `dbo.DecryptUserPassword`, `Diocese.System_getLoginKey`). Anyone with read access to the procedure text can decrypt every password. 200 `Diocese.Users` rows have a NULL password; 29 rows have a non-null value that does not decrypt with the current key (count only).

AffiliationID / DioceseId meaning: `dbo.Diocese.DioceseID` = `Diocese.Users.DioID`. The user picks the diocese on the login page; the same user name can exist in several dioceses, so the pair (diocese, user name) identifies the account. Diocese 177 is the demo diocese (used by demo-login, the "demo-" Azure container prefix and `Diocese.getSchools`), 176 and 177 see "PD Certification Periods", 119 and 24 have diocese-specific reports.

### 1.4 Session (server memory)

`AddDistributedMemoryCache` + `AddSession` (`P:Startup.cs:137-147`): cookie `OptionC.DiocesePortal`, `HttpOnly`, `IsEssential`, **`IdleTimeout = 30 days`** (the 180-minute line is commented out), no `SecurePolicy`, cookie policy `MinimumSameSitePolicy = None` (`:123-128`). In-memory: sessions are lost on restart and do not work behind more than one server. `UseAuthentication()` is called but no authentication scheme is registered.

Session keys written by `UserAuthentication` (`DioceseLoginController.cs:258-307`):

| Key | Value |
|---|---|
| `FirstName`, `LastName`, `FullName` ("Last, First") | table 0 |
| `RoleId` | the DioceseId argument (not a role) |
| `UserName` | the typed user name (empty for auto-login) |
| `UserId` | `Diocese.Users.ID` |
| `DioceseID` and `DioceseId` | the **DioceseId argument** (not table 0's `DioceseID`; for `/auto-login` the argument is `""`, so the session diocese is empty - verify) |
| `HeaderName` | fixed text "Diocese Management System" |
| `DioceseName` | table 0 `DioName` (the layout uses it as the "logged in" flag) |
| `SiteLoginID` | table 0 |
| `EnableRight` | always `"1"`; never read anywhere |
| `"5000"`, `"5001"`, ... | `"1"` for each permission id in table 1 |
| `<MenuCode>` | `"1"`/`"0"` per module feature in table 2 |
| `Count`, `NotificationList` | unread notification count and a pre-built **HTML string** of notifications (`DioceseNew.General_getUserNotificationsAjaxPage`), rendered with `Html.Raw` in the menu (`P:Views/Shared/_LayoutMenu.cshtml:147`); the subject is concatenated without encoding (`:295-303`) |

There is no `ClaimsPrincipal`, no auth cookie, no token. "Logged in" means "the session has keys".

### 1.5 Logout and timeout

- `Logout` (`/DioceseLogin/Logout`, `:203-207`) and `AutoLogout` (`/auto-logout`, `:208-213`): `HttpContext.Session.Clear()` and redirect to `/DioceseLogin/Index`. GET, no anti-forgery.
- The client idle timer `wwwroot/js/site_sessionTimeout.js` is fully commented out and its `startChecking` calls in `_Layout.cshtml:173-177` are commented out. Only the 30-day server idle timeout applies.

### 1.6 Auto-login and "login to school" token flows

There are two different token tables and two directions.

**A. Into the Diocese Portal (`GET /auto-login?token=...`, `:60-74`).** Calls `UserAuthentication("", "", "", token)`. The procedure consumes `Access.LoginTransfer` (by `LoginTransferID uniqueidentifier`), maps `UserID` to `Diocese.Users.ID`, decrypts the stored password and logs in. No caller that creates such a token for a `Diocese.Users` id was found in the OptionCSIS sources (open question 9.3). The session diocese is set from the empty argument (see 1.4).

**B. Out of the portal into the school system, "Login as Administrator" (Login To School).**

1. `CatholicSchoolDetails.cshtml:39-42` shows the link "Login as Administrator" only when the session has permission `5012` (CatholicSchool_LoginToSchool) **and** the school's `AllowDioceseLogin` is true. Link: `/Organization/CatholicSchool/GetSchool?OrgID=<school id>`.
2. `CatholicSchoolController.GetSchool(int ActionType, int OrgID, int OptionCCustomer)` (`P:Areas/Organization/Controllers/CatholicSchoolController.cs:73-90`) calls `NewViper.FindSchool` with `ActionType` (not sent, so 0) and `OrgID`; for `ActionType <> 1` the procedure returns the school's principal (`dbo.Users_BASE.IsPrincipal = 1`) or the first `Permission = 9` (school administrator) user. **No session check, no permission check, no `AllowDioceseLogin` check, no check that the school belongs to the user's diocese.** `OrgID` is bound as `EnumCommand.DataType.bit` (`:81`), which probably makes the call fail for any real id (ADO.NET cannot convert "1234" to a bit) and then line 89 throws a null reference outside the `try` - the feature may be broken in this build (verify).
3. It redirects to `DioceseLoginController.AdminPortalLogin(string UserId)` (`/adminportallogin`, `:47-58`), which inserts `Access.LoginTransfer (NEWID(), @UserID, 'dashboard', 0)` through `Access.InsertLoginTransfer` (`ExecuteScalar`, returns the GUID) and redirects to `<AppSettings.OptionCBaseURL>/auto-login?token=<guid>` - the **school system's** auto-login, which signs in as that school user.
4. **`/adminportallogin?UserId=N` is public**: anyone, even without a session, can request a sign-in token for any school-system user id N (school users: `dbo.Users_BASE`, 1,287,924 rows). This is the most severe finding of this scope (see 8).

`SIS.AutoLoginTransfer` / `SIS.AutoLoginDetailByLoginTransferID` are wired in `UserBaseDataRepository.cs:50-61` but never called by the portal. Note: `SIS.AutoLoginTransfer` stores the **decrypted password** of the school user in `SIS.LoginTransfer.Password varchar` (4 rows today, 0 with a password).

### 1.7 Demo login (`GET /demo-login`, `:76-90`)

Calls `UserAuthentication` with a **hard-coded administrator user name and password and DioceseId 177** (the demo diocese), then redirects to the dashboard. Public, no feature flag, active in every environment. The same credentials also appear in the procedure's comment block. (Values intentionally not copied.)

### 1.8 Profile and change password

| Feature | Route | Action | Procedure | Notes |
|---|---|---|---|---|
| View profile | `/profile` | `Profile(Student student)` `:93-110` | `Diocese.general_getUserProfilePage @SiteLoginID` | Reads `Diocese.Users` (+ `Access.SiteLogins`, `Access.Logins`) for the session `SiteLoginID`; XML `UserProfilePage/User` |
| Save profile | `/save-profile` | `SaveProfile(User user, int Id)` `:111-152` | `Diocese.general_updateUser` | Updates 18 profile columns of `Diocese.Users` + `LastUserUpdate` for the session `SiteLoginID`. Any verb (GET works), no anti-forgery, no server validation, `user.ID` passed but unused. Toastr "update success/fail" |
| Change password page | `/change-password` | `ChangePassword(Login login)` `:154-173` | `Access.updateUser` (!) | Opening the page **calls the update procedure** with the posted/empty `Password`; with no value the parameter is omitted and the call fails (logged); with an empty string it would set the password to NULL |
| Update password | `/update-password` | `UpdatePassword(Login login)` `:175-196` | `Access.updateUser @SiteLoginID, @Password` | Sets `Diocese.Users.Password = dbo.EncryptUserPassword(@Password)` when the site login is site 1. **No current-password check, no confirmation check on the server, no strength rule, no anti-forgery.** The failure toast uses the *success* message (`:189`) |

---

## 2 Permissions and school grants

### 2.1 The two permission mechanisms

**(a) Permission ids 5000-5038 (`DiocesePermissions`)** - `P:Models/UserServices.cs:36-94` (enum) and `P:Models/CommonConstants.cs:11-67` (`UserRightConstants`, the string copies used in code).

| Id | Enum name | Meaning (code comment) |
|---|---|---|
| 5000 | General | basic logon, added to every user by the login procedure |
| 5001 | Admin_ManagePermissions | manage user privileges |
| 5002 | Admin_UpdateDioceseProfile | update diocese info |
| 5003 | Parish_AddUpdateDelete | update parish info |
| 5004 | Notifications | create/update notifications |
| 5005 | Notifications_SendToDioceseUsers | send to diocese users |
| 5006 | Admin_ManageSchoolGroups | school groups |
| 5007 | Admin_AddUpdateDeleteUsers | manage users (**`UserRightConstants` says "5003"**, `CommonConstants.cs:17`) |
| 5008-5011 | CatholicSchool_DirectoryStaff/Students/Parents/Alumni | catholic school directories |
| 5012 | CatholicSchool_LoginToSchool | log in to a school as administrator |
| 5013 | Admin_ManageTrainingEvents | training events |
| 5014 | CatholicSchool_General | see the catholic school list |
| 5015 | CatholicSchool_Reports | catholic school reports |
| 5016 | ReligiousEd_Schools | see religious ed schools |
| 5017-5020 | ReligiousEd_DirectoryStaff/Students/Parents/Alumni | religious ed directories |
| 5021 | ReligiousEd_LoginToSchool | log in to a religious ed school |
| 5022 | ReligiousEd_Reports | religious ed reports |
| 5023 | Admin_ManageClergy | clergy |
| 5024 | Admin_ManageFiles | file library |
| 5025 | Admin_AddDataRequest | create data requests |
| 5026 | Admin_ApproveDataRequest | approve data requests |
| 5030 | Scholarship_General | scholarships (donors etc.) |
| 5035 | Admin_CreateAdHocReport | create ad hoc reports |
| 5036 | Admin_ViewAdHocReport | view ad hoc reports |
| 5037 | Admin_UpdateDioceseUserID | update diocese user id (student search) |
| 5038 | Admin_StudentSearch | student search |

Tables:

| Table | Rows | Columns | Meaning |
|---|---|---|---|
| `Access.Permissions` | 47 (32 with `SiteID = 1`, 32 in 5000-5038) | `PermissionID, Name, InsertedDateTime, SiteID` | Catalogue |
| `Access.Groups` | 16 (12 for site 1) | `GroupID, Name, IsEnabled, SiteID, Description` | Permission groups (roles) |
| `Access.GroupPermissions` | 54 (40 in 5000-5038) | `GroupID, PermissionID` | Group -> permissions |
| `Access.GroupMembers` | 1,980 (1,774 by `SiteLoginID`, 202 by `UserID` = school-system Viper usage) | `GroupMemberID, GroupID, UserID, UserPermission, OrganizationID, SiteLoginID` | User (site login) -> groups. Shared with the school/Viper side (`UserID`) |
| `Access.SiteLoginPermissions` | 9,392 (318 site logins) | `SiteLoginID, PermissionID` | Direct grants |

Effective permissions at login = groups UNION direct UNION 5000 (1.2 step 6).

**(b) Module rights (`ModuleName` / `UserRight`)**

| Table | Rows | Columns |
|---|---|---|
| `DioceseNew.ModuleFeatures` | 28 (all `MenuCode` values start with `li`, i.e. menu item ids) | `FeatureID, Module, ParentId, SubModule, Activity, MenuCode, RoutingUrl, DisplayOrder` |
| `DioceseNew.ModuleRights` | 252 (9 users, 116 rows denied) | `RightsID, DioceseID, UserID (Diocese.Users.ID), FeatureID, AccessRight bit, ParentId` |

Module rights are loaded into the session but **nothing in the active code reads them**: the only consumer is the alternative menu at `_LayoutMenu.cshtml:307-473`, which is entirely inside a Razor comment `@* ... *@` (and refers to `UserRightConstants.li*` constants that no longer exist). The "User Rights" screen (`/diocese-user-right`, `UserRightController.SaveUserRights` -> `DioceseNew.SaveUserRights`) therefore writes data with no effect. Both tables are referenced only by `DioceseNew` objects (0 other refs).

### 2.2 Who writes the permissions (it is not the school)

Search: procedures that reference the tables (`sys.sql_expression_dependencies`) and contain a write, then grep for the procedure names in all OptionCSIS projects.

| Procedure | Writes | Caller in code |
|---|---|---|
| `Diocese.administration_updateUserPermissions @SiteLoginID, @DioceseID, @Enabled, @GroupList, @PermissionList` | `Diocese.Users.IsLoginDisabled`; deletes and re-inserts `Access.GroupMembers` and `Access.SiteLoginPermissions` for the site login (lists split with `dbo.StringSplit`). Checks that the site login belongs to `@DioceseID` | Portal: `UserRightController.UpdateUserPermission` (`P:Areas/Administration/Controllers/UserRightController.cs:91`, `Data/UserRightRepository.cs:45`). `SiteLoginID`, `GroupList`, `PermissionList` come from the form; `DioceseID` from the session. **No server check of 5001** |
| `DioceseNew.SaveUserRights @UserId, @ParentId, @FeatureId, @AccessRights, @DioceseID` | Inserts missing `DioceseNew.ModuleRights` rows and sets `AccessRight`; with `@UserId = 0` changes the feature for the whole diocese. When `@UserId > 0` the update is **not limited to `@DioceseID`** | Portal: `UserRightController.SaveUserRights` (`:124-140`), `UserId` from the browser; Viper has its own copy on `NewViper.SaveUserRights` |
| `Diocese.administration_insertUser` / `administration_updateUser` | `Diocese.Users`, `Access.Logins`, `Access.SiteLogins` | Portal: `PersonnelListController` (`Data/IPersonnelListRepository.cs:112-114`) |
| `Diocese.administration_insertSchoolGroup` / `updateSchoolGroup` / `deleteSchoolGroup` | `Diocese.SchoolGroupMembers`, `Diocese.SchoolGroupSchools` | Portal: `SchoolGroupController` (`Data/ISchoolGroupRepository.cs:41-83`) |
| `Diocese.CreateDioceseadministration @DioceseID, ...` | Creates a `Diocese.Users` row (encrypted password, default values in the parameter list), `Access.Logins`, `Access.SiteLogins (SiteID 1)`, `Access.GroupMembers (GroupID 6, SiteLoginID = @LoginID - uses the LoginID as SiteLoginID)` and grants **every** row of `Access.Permissions` | **No caller in any project**: an OptionC bootstrap script run by hand to create a diocese's first administrator |
| `NewViper.diocese_insertStaff` / `diocese_updateStaff` (and `Viper.*` copies) | `Diocese.Users` (directory staff, random user name, empty encrypted password, no site login) - refused when `dbo.Diocese.IsCustomer = 1` | OptionC internal admin site: `OptionCSIS.Viper/Areas/Dioceses/Data/DioceseRepository.cs:247,315` |
| `Viper.addRemoveUserFromAccessGroup` | `Access.GroupMembers` by `UserID` (school users) | `OptionCMM/OptionCMM/Areas/Viper/Data/OrganizationViewRepository.cs:401` |
| `Access.updateUser` | `Diocese.Users.Password` | Portal change password (1.8) |

Conclusion: diocese user permissions are created by OptionC (bootstrap) and then managed **by the diocese's own administrators inside the portal**. No school-system screen writes `Access.SiteLoginPermissions`, `Access.GroupMembers` by `SiteLoginID`, or `DioceseNew.ModuleRights`.

### 2.3 How a school grants or revokes the diocese's access to its data

The school controls two flags on its organisation row (`dbo.Organization` is a view over `dbo.Organization_BASE`, 19,626 rows, 209 other refs; the view itself 1,090 refs):

| Flag | Default (EF model in the school app) | Meaning | Diocese schools with flag = 1 |
|---|---|---|---|
| `ShareDataWithDiocese` | 1 | "Share information (including NCEA Data) from <school> with the diocesan office?" | 8,424 of 19,424 rows with `IsDioceseSchool = 1` |
| `AllowDioceseLogin` | 0 | "Allow Diocese administrators to Sign In to the School's OptionC portal?" (shown only when the school has `EnableRemoteSchoolLogin`) | 201 |

Writer: the school's **SMS Options** page, `OptionCSIS/Areas/SchoolProfile` - route `~/SMS-options` (`Models/SchoolProfileVariable.cs:70`), view `Views/SMSOptions/Index.cshtml:310-345` (Yes/No radios), `SMSOptionsController.SaveSMSOptions` (`Controllers/SMSOptionsController.cs:86-109`) -> `SIS.SP_Organization_UpdateOptions @OrgID, ..., @ShareDataWithDiocese, @AllowDioceseLogin` (`Data/SMSOptionsRepository.cs:132`), which runs `UPDATE dbo.Organization SET ShareDataWithDiocese = ..., AllowDioceseLogin = ... WHERE OrganizationID = @OrgID`. The same screen exists in `OptionCMM/OptionCMM/Areas/SchoolProfile/Controllers/SMSOptionsController.cs:107`. Older copies of the procedure: `dbo.Organization_UpdateOptions`, `dbo.SP_Organization_UpdateOptions`.

Which schools a diocese user sees at all - `Diocese.getSchools(@DioceseID, @SiteLoginID, @OnlyOptionCSMS, @OrganizationTypeID)` (table function, referenced by 61 procedures, 57 in `Diocese`):

- If the site login is a member of any school group (`Diocese.SchoolGroupMembers`, 51 rows): only the schools of those groups (`Diocese.SchoolGroupSchools`, 770 rows). This is the **diocese administrator's** restriction ("You are restricted to viewing only certain schools", FAQ).
- Otherwise: every organisation with `DioID = @DioceseID AND IsDioceseSchool = 1` (optionally `OptionCSMS = 1` and a type), excluding demo schools (`IsDemoSchool = 0`); only in the OptionC demo diocese 177 are demo schools shown and "Available School" placeholders hidden (corrected 2026-11-18 after reading the function again; the first version of this line had it the other way round).
- It returns `SharesDataWithDiocese` per school. **The share flag does not remove the school from the list**; each consumer must test it. The dashboard counts students only for sharing schools; 51 SQL modules reference `ShareDataWithDiocese`, so enforcement is per procedure and must be checked report by report (other inventories).

`DioID`, `IsDioceseSchool`, `OptionCSMS`, `OrganizationTypeID`, `IsDemoSchool` are school-system / OptionC data (who maintains them is open question 9.4).

Portal enforcement of the school grant:

| Grant | Where enforced | Gap |
|---|---|---|
| `ShareDataWithDiocese` | Inside individual procedures (`CASE WHEN ShareData = 1`), e.g. `Diocese.general_getDashboardData` | Not central; listing pages still show non-sharing schools |
| `AllowDioceseLogin` | Only the Razor view (`CatholicSchoolDetails.cshtml:39`; religious ed view `ReligiousEdSchoolDetails.cshtml:24` checks **5003 Parish_AddUpdateDelete** instead of 5021) | `GetSchool` and `/adminportallogin` check nothing (1.6 B) |
| School groups | `Diocese.getSchools` (session `SiteLoginID`) | Holds only when the procedure is called with the session value |

---

## 3 Access-check matrix (every controller of every area)

Global facts that apply to every row:

- **No server-side authentication anywhere.** No `[Authorize]`, no action filter, no base controller, no middleware check. `UserServices.CheckUserAccess` (`UserServices.cs:11-32`) is an empty stub returning `null` and is never called; `LoginUser.HasAccess/CheckAccess` (`Models/LoginUser.cs:37-109`) is never used.
- The only "logged in" check is client-side JavaScript in the layout: `if (Context.Session.GetString("DioceseName") == null) window.location.href = '/'` (`P:Views/Shared/_Layout.cshtml:63-68`). The server has already run the action and rendered the data; JSON, file, export and redirect actions do not use the layout at all.
- Without a session, `HttpContext.Session.GetString(...)` returns null, the parameter is omitted or NULL, and most procedures then return nothing or fail; actions that take ids from the query string work for anonymous callers.
- Menu gating (`_LayoutMenu.cshtml`) only hides links: Catholic Schools 5014 (`:205`), Religious Ed Schools 5016 (`:209`), Student Search 5038 (`:227`), Personnel and User Permissions 5001 (`:253`), School Groups 5006 (`:257`), Training 5013 (`:261`) and PD Certification Periods (5013 + diocese 176/177, `:264`), Notifications 5004 (`:280`). Always shown: Dashboard, Parishes, U.S. Diocese Directory, Staff/Catholic School/Religious Ed/Parish Clergy directories, All Reports, Diocese Profile (5002 check commented out, `:249-252`), File Library, Scholarships (5030 check commented out, `:271-274`), Data Requests, all Support items, Logout. The whole menu is inside `if (Context.Session != null || ...)` (`:193`), which is always true.
- No anti-forgery token on any action; almost no `[HttpPost]` (3 in the whole portal), so state-changing actions accept GET.

| Area / controller | Actions | Server login check | Server permission check | UI-only gating | Notes on ids / scope |
|---|---|---|---|---|---|
| (root) `DioceseLoginController` | 11 | n/a (public by design) | none | - | `/demo-login` hard-coded credentials; `/adminportallogin?UserId=` public token for any school user; profile/password use session `SiteLoginID` |
| (root) `DashboardController` | 7 | none | none | - | Uses session `DioceseId`/`SiteLoginID`; `SaintOfDay?ID=` public content; `saintofday-size-check` is a test page |
| (root) `ErrorLogController` | 2 | **none** | none | not in menu | `/ErrorLog/{*path}` lists and downloads any file under `<bin>\ErrorLog\` + path (path traversal possible); `/ErrorLog/Delete?path=` deletes files. Anonymous |
| Administration `CertificationPeriodsController` | 2 | none | none | menu: 5013 + diocese 176/177 | session DioceseId |
| Administration `DioceseProfileController` | 2 | none | none | view hides edit unless 5002 (`DioceseProfile.cshtml:21,157`) | update action open to any caller |
| Administration `FileLibraryController` | 6 | none | `FileLibraryList` only: requires **5030 Scholarship_General** (wrong id; should be 5024) else `NoAccess` (`FileLibraryController.cs:39-56`) | menu always shown | upload/delete/viewer actions unchecked |
| Administration `PersonnelListController` | 4 | none | none | menu: 5001 | user create/update/delete open to any caller |
| Administration `SchoolGroupController` | 3 | none | none | menu: 5006 | insert/update/delete unchecked |
| Administration `StaffDirectoryController` | 4 | none | none | not in active menu | no diocese scoping in the controller (0 session reads) |
| Administration `TrainingController` | 14 | none | none | menu: 5013 | many write actions unchecked |
| Administration `UserRightController` | 4 | none | none | menu: 5001 | `UpdateUserPermission` takes `SiteLoginID` + permission list from the form (self-elevation possible); `SaveUserRights` takes `UserId` from the browser and the procedure does not scope by diocese |
| Communication `DataRequestController` | 3 | none | none | - | legacy duplicate of DataRequest area |
| Communication `NotificationsController` | 5 | none | 5004 only widens the data (`IncludeCatholicSchools/ReligiousEd = true`), never denies (`NotificationsController.cs:60,300`) | menu: 5004; views: 5005 | `GetNotification` builds SQL by concatenation (`Data/NotificationsRepository.cs:104,108`) |
| DataRequest `CategoryController` | 6 | none | none | views: 5025 | - |
| DataRequest `DataRequestsController` | 15 | none | none | views: 5025 | file download from Azure blob unchecked |
| Organization `CatholicSchoolController` | 4 | none | none | menu: 5014; view: 5012 + `AllowDioceseLogin` | `GetSchool?OrgID=` leads to school-admin token (1.6 B) |
| Organization `ParishController` | 4 | none | none | views: 5003 | delete/save unchecked |
| Organization `ReligiousEdSchoolController` | 3 | none | none | menu: 5016; view uses 5003 for login link | - |
| People `DirectoryController` | 13 | none | `StudentSearch`: tests session key `"Admin_UpdateDioceseUserID"` (enum name, never set) and sets `canUpdate = true` anyway (`DirectoryController.cs:129-132`) | menu: 5038 (student search); views: 5023 | clergy save/delete unchecked |
| ReportManager `AdHocReportsController` | 4 | none | `AdHocReportsAdd` requires 5035 else `access-denied` (`AdHocReportsController.cs:46-54`); save/delete/refresh unchecked | views: 5035/5036 | diocese 119 special case (`:99`) |
| ReportManager `EducationStandardsController` | 16 | none | none | reports list only | exports open |
| ReportManager `FinancialInfoController` | 2 | none | none | - | diocese 24 reports, no diocese check |
| ReportManager `ReportDetailsController` | 1 | none | none | views: 5035/5036 for ad hoc part | - |
| ReportManager `SchoolInfoController` | 28 | none | none | - | exports open |
| ReportManager `StaffInfoController` | 9 | none | none | - | - |
| ReportManager `StudentStatisticsController` | 13 | none | none | - | student contact/profile exports open |
| ReportManager `UserDemographicsController` | 5 | none | none | - | - |
| Scholarship `ScholarshipController` | 24 | none | `StudentList` only: tests 5024 for null but 5023 for value (`ScholarshipController.cs:49`) - throws when 5024 is set and 5023 is not | menu always shown (5030 check commented out) | blob upload/download/remove unchecked; container chosen from session DioceseId ("demo-" for 177 or when the session is empty) |
| Supports `ContactSupportController` | 1 | none | none | not linked | no `[Area]` attribute and no matching view: dead |
| Supports `FAQController` | 1 | none | none | menu always | static page |
| Supports `SecureMessageController` | 3 | none | none | menu always | `SendMessage` sends mail to any address from the browser (7.1) |

Totals: 31 controllers (3 root, 28 in areas), about 220 actions; 0 with a server login check; 6 actions read a permission in the controller - 2 notification actions only widen the data, and 3 of the other 4 test the wrong key or id (only `AdHocReportsAdd` is correct).

---

## 4 Dashboard and Supports features (plus login/profile)

| Name | Route | Controller/action | Verb | What it does | Permission | Tables R | Tables W | Procedures | Rules / validations | Side effects |
|---|---|---|---|---|---|---|---|---|---|---|
| Login page | `/` | DioceseLogin/Index | GET | Diocese drop-down + form | public | dbo.Diocese | - | Diocese.general_getLogonPage | lists dioceses not deleted and category 1/2 (or IsDeleted null) | - |
| Sign in | `/DioceseLogin/LoginAuthentication` | DioceseLogin/LoginAuthentication | POST (AJAX) | Checks credentials, fills session | public | Diocese.Users, Access.Logins, Access.SiteLogins, Access.GroupMembers, Access.GroupPermissions, Access.SiteLoginPermissions, Access.Permissions, DioceseNew.ModuleFeatures, DioceseNew.ModuleRights, dbo.Diocese, dbo.I_Logins, dbo.Notifications, dbo.NotificationTargets, dbo.NotificationReceipts | Diocese.Users (LastLogin), audits.Diocese.UserLogins | DioceseNew.DioceseLogin, Diocese.System_getLoginKey, DioceseNew.General_getUserNotificationsAjaxPage | user enabled, not deleted, same diocese, site 1; backdoor literal | session filled |
| Auto-login | `/auto-login?token=` | DioceseLogin/AutoLogin | GET | Single-use token login | public | as sign in + Access.LoginTransfer | Access.LoginTransfer (delete) | DioceseNew.DioceseLogin, dbo.DecryptUserPassword | no token expiry | session (diocese empty) |
| Demo login | `/demo-login` | DioceseLogin/DemoLogin | GET | Signs in the demo administrator of diocese 177 | public | as sign in | as sign in | DioceseNew.DioceseLogin | hard-coded credentials | session |
| Login to school | `/adminportallogin?UserId=` | DioceseLogin/AdminPortalLogin | GET | Creates a school-system sign-in token, redirects to the school app | **none** | - | Access.LoginTransfer | Access.InsertLoginTransfer | none | redirect to `OptionCBaseURL/auto-login` |
| Profile | `/profile` | DioceseLogin/Profile | GET | Shows own profile | session | Diocese.Users, Access.SiteLogins, Access.Logins | - | Diocese.general_getUserProfilePage | - | - |
| Save profile | `/save-profile` | DioceseLogin/SaveProfile | any | Updates own profile | session | - | Diocese.Users | Diocese.general_updateUser | none on server | toastr |
| Change password | `/change-password`, `/update-password` | DioceseLogin/ChangePassword, UpdatePassword | any | Sets a new password | session | Access.SiteLogins | Diocese.Users.Password | Access.updateUser, dbo.EncryptUserPassword | client-side only (new + confirm); no current password | toastr (wrong text on failure) |
| Logout | `/DioceseLogin/Logout`, `/auto-logout` | DioceseLogin/Logout, AutoLogout | GET | Clears session | - | - | - | - | - | - |
| Dashboard | `/dashboard` | Dashboard/Index | GET | Diocese name; counts of catholic and religious ed schools, schools using OptionC (`OptionCSMS`), schools sharing data, catholic and religious ed enrolment (students `Permission = 3`, login enabled, sharing schools only), active priests and deacons, parishes and parishes without a pastor; active notifications for the diocese; saint of the day; 3 charts (schools using OptionC, sharing, parishes without pastor). Tiles link to the lists | none (session diocese) | dbo.Organization(_BASE), dbo.UsersSimple, dbo.Diocese, Diocese.Clergy, Diocese.ParishList, dbo.Notifications, dbo.NotificationTargets, Content.SaintOfDay, Diocese.SchoolGroupMembers, Diocese.SchoolGroupSchools (via getSchools) | #SchoolList temp | Diocese.general_getDashboardData, Diocese.getSchools | principal name computed (`IsPrincipal = 1 AND Permission = 9`) but not displayed | image URL from `AppSettings.DocBaseURL` + `/Attachment/Viper/SaintImages/` |
| Saint of day (test) | `/saintofday-size-check` | Dashboard/Index1 | GET | Same as dashboard but every saint (no date filter) | none | as dashboard | - | SIS.general_getDashboardData2 | - | - |
| Saint of the day | `/Dashboard/SaintOfDay?ID=` | Dashboard/SaintOfDay | GET | Saint page with Q&A and links | none | Content.SaintOfDay, Content.SaintOfDayQuestions, Content.SaintOfDayLinks | - | Diocese.general_getSaintOfTheDayPage | - | `Html.Raw(Content)` (`Views/Dashboard/SaintOfDay.cshtml:91`) |
| Error / not found / no access | `/Dashboard/Error`, `/Dashboard/FileNotFound`, `/access-denied`, `/Dashboard/NoAccess` | Dashboard/* | GET | Static pages (exception handler, status-code re-execute) | none | - | - | - | - | - |
| Notification modal | `/Communication/Notifications/GetNotification` | Notifications/GetNotification | any (AJAX from menu) | Shows one notification, marks it read, rebuilds the session HTML list | none | dbo.Notifications, dbo.NotificationReceipts | dbo.NotificationReceipts (concatenated SQL) | Diocese/DioceseNew notification procs | - | session updated |
| FAQ | `/faq-details` | Supports/FAQ/FAQDetails | GET | Static FAQ: what the site is, who has access, why schools are missing (school does not share, not an OptionC customer, restricted by school groups) | none | - | - | - | - | - |
| Contact information | `/contact-information` | Supports/SecureMessage/ContactInformation | GET | Static OptionC addresses and phone table | none | - | - | - | - | - |
| Send secure message (page) | `/send-secure-message` | Supports/SecureMessage/SendSecureMessage | GET | Form prefilled with the user's name and work e-mail; contact mode (telephone/e-mail, not sent), subject (50), message (500) | none | Access.SiteLogins, Diocese.Users, dbo.Diocese | - | Diocese.general_getContactPage | client-side jQuery validation only | - |
| Send secure message | `/Supports/SecureMessage/SendMessage` | Supports/SecureMessage/SendMessage | any (AJAX POST) | Sends `subject` + `messageContent` **to the e-mail address typed in the form** (the user's own address by default), not to OptionC support; returns "99" / "-99" | none | - | - | - | none; `ContactUsMailId` is not used as recipient | SMTP mail (7.1) |
| Contact support | `/ContactSupport/Index` | ContactSupport/Index | GET | Dead (no view, no area) | none | - | - | - | - | - |

---

## 5 Tables and procedures of this scope

### 5.1 Tables

| Table | Rows | R/W in this scope | Other refs (outside DioceseNew) |
|---|---|---|---|
| Diocese.Users | 6,926 | R (login, profile, contact), W (LastLogin, profile, password) | 78 (Diocese 45, Viper 10, NewViper 9, tools 7, SharePoint 3, Access 2, School 1, ...) |
| Access.Logins | 632 | R | 22 |
| Access.SiteLogins | 625 | R | 35 |
| Access.Permissions | 47 | R | 6 |
| Access.Groups | 16 | (R by writers) | 8 |
| Access.GroupPermissions | 54 | R | 8 |
| Access.GroupMembers | 1,980 | R | 14 |
| Access.SiteLoginPermissions | 9,392 | R | 5 |
| Access.LoginTransfer | 83 | W (insert in AdminPortalLogin), R+delete (auto-login) | 17 |
| Access.Sites | 3 | - | 0 |
| SIS.LoginTransfer | 4 | wired, not used | 2 |
| DioceseNew.ModuleFeatures | 28 | R | 0 |
| DioceseNew.ModuleRights | 252 | R | 0 |
| dbo.Diocese | 189 | R | 215 |
| dbo.I_Logins | 80 | R | 91 |
| audits.Diocese.UserLogins (other DB) | 2 | W | 2 |
| dbo.Notifications | 472 | R | 18 |
| dbo.NotificationTargets | 1,035 | R | 17 |
| dbo.NotificationReceipts | 38,914 | R, W (mark read) | 8 |
| dbo.Organization (view) / dbo.Organization_BASE | 19,626 | R | 1,090 / 209 |
| dbo.UsersSimple (view) / dbo.Users_BASE | 1,287,924 | R (enrolment counts, principal) | 1,275 / 412 |
| Diocese.Clergy | 13,762 | R | 13 |
| Diocese.ParishList | 18,535 | R | 22 |
| Diocese.SchoolGroupMembers | 51 | R (getSchools) | 8 |
| Diocese.SchoolGroupSchools | 770 | R (getSchools) | 19 |
| Content.SaintOfDay | 370 | R | 25 |
| Content.SaintOfDayQuestions | 1,785 | R | 13 |
| Content.SaintOfDayLinks | 372 | R | 13 |
| DioceseNew.Reports | 41 | (DB change script) | 0 |

Reading: the authentication tables (`Diocese.Users`, `Access.*`) and all school data (`Organization`, `Users`) are shared with the school system, Viper and other apps; only the `DioceseNew` module-right tables are private to the portal.

### 5.2 Procedures and functions called by this scope

| Object | Called from | R/W |
|---|---|---|
| DioceseNew.DioceseLogin | UserBaseDataRepository.cs:47 | R + W (LastLogin, audit, token delete) |
| Diocese.System_getLoginKey | DioceseLogin | returns the hard-coded key |
| dbo.DecryptUserPassword / dbo.EncryptUserPassword | DioceseLogin / Access.updateUser | crypto with hard-coded key |
| Access.InsertLoginTransfer | UserBaseDataRepository.cs:64 | W |
| SIS.AutoLoginTransfer, SIS.AutoLoginDetailByLoginTransferID | UserBaseDataRepository.cs:52,59 | wired, unused |
| Diocese.general_getLogonPage | UserBaseDataRepository.cs:111 | R |
| Access.updateUser | UserBaseDataRepository.cs:117,123 | W |
| Diocese.general_getUserProfilePage | UserBaseDataRepository.cs:130 | R |
| Diocese.general_updateUser | UserBaseDataRepository.cs:136 | W |
| DioceseNew.General_getUserNotificationsAjaxPage | UserBaseDataRepository.cs:177 | R |
| Diocese.general_getDashboardData (+ Diocese.getSchools) | DashboardRepository.cs:146 | R |
| SIS.general_getDashboardData2 | DashboardRepository.cs:151 | R |
| Diocese.general_getSaintOfTheDayPage | DashboardRepository.cs:156 | R |
| SIS.Staff_GetDashboard | DashboardRepository.cs:141, HomeRepository.cs:29 | wired, unused (HomeRepository is not even registered) |
| Diocese.general_getContactPage | Areas/Supports/Data/SecureMessageRepository.cs:31 | R |
| School.df_GetSchoolInform, School.df_GetFamilyRoles, DynamicForm.df_GetSupportData | Data/SMSSupportRepository.cs | registered but never injected; the two School procedures do not exist in the database |
| NewViper.FindSchool | Areas/Organization/Data/CatholicSchoolRepository.cs:69 | R (login to school) |

### 5.3 DBChanges folder (`P:DBChanges`)

| Script | What it does |
|---|---|
| `Table_Create_Alter_Scripts.sql` (2020-04-22) | Drops the two FKs and **drops and recreates `DioceseNew.Reports`** (ReportID identity, ReportCategoryID, Name, Description, DioceseID, StateFilter, URL, CreatedDate, IsEnabled; FKs to `dbo.Diocese` and `dbo.ReportCategory`), then seeds 38 report rows with `IDENTITY_INSERT`. Destructive and not re-runnable; the live table has 41 rows (drift) |
| `SP_Drop_Alter_Scripts.sql` (2020-05-29) | Drops/creates `Diocese.SIS_organizations_updateParishData`, `Diocese.SIS_organizations_insertNewParish`, alters `Diocese.SIS_report_getMissingAttendanceData`, creates `DioceseNew.communication_insertDataRequestDisposition` and `DioceseNew.report_getReportListPage`. The three `SIS_*` procedures do not exist in the database today (renamed or never applied); the two `DioceseNew` ones exist |

---

## 6 Settings (names only)

| Source | Names |
|---|---|
| `appsettings*.json` (not in the project folder; `Appsettings.zip` / `Appsettings_Config.zip` in the parent folder were not opened) | `ConnectionStrings:OptionCConnString` (portal EF context `Startup.cs:150` and `OptionCSIS.DBEngine/SQLServerHandler.cs:57`), `ConnectionStrings:OheavenlyConnString` (DBEngine `:58`) |
| `wwwroot/AppData/ConfigurationSettings.json` (read by `SISSessionRepository`, `P:Data/SISSessionRepository.cs:14-50`; file not present in source control; class `P:Data/SettingConfiguration.cs`) | `SMTPMailConfig`: `ContactUsMailId`, `CCMailId`, `SMTPServer`, `SMTPPort`, `DisplayName`, `MUserName`, `MPassword`, `SendMailFlag`, `IsSSLEnabled`, `LoginURL`; `SMTPConfig`: `ContactUsMailId`; `AppSettings`: `OptionCBaseURL`, `CommunitySupportBaseURL`, `FamilyBaseURL`, `ReportBaseURL`, `StorageConnectionString`, `DocBaseURL`; `ApplicationFilePath`: `Doc_BasePath` |
| `AppData/WebSiteTheme.xml` (`P:Data/XMLDataBaseRepository.cs:14-15`) | `WebSiteTheme` rows `KeyName`/`KeyValue`; class not used by any controller |
| `Properties/launchSettings.json` | IIS Express http 62621 / https 44307; Kestrel 5000/5001; `ASPNETCORE_ENVIRONMENT=Development` |
| Hard-coded in code | session idle 30 days, cookie name `OptionC.DiocesePortal`, response `Cache-Control: public, max-age=5` on every response (`Startup.cs:178-189`), demo diocese 177, special dioceses 176/177/119/24 |

`SISSessionRepository.Configuration` caches the file statically on first read; the path is built from `AppDomain.BaseDirectory` with `\bin\Debug\netcoreapp2.2` stripped (Windows only).

---

## 7 Side effects

### 7.1 Mail (`P:Data/Mailservices.cs`)

- Provider: `System.Net.Mail.SmtpClient` with `NetworkCredential(MUserName, MPassword)`, `DeliveryMethod = Network`, `EnableSsl` from `IsSSLEnabled`; sends only when `SendMailFlag == "1"` (`:62-198`). From = `MUserName` with `DisplayName`.
- `SendMail(subject, content, to, cc, attachments)`: body wrapped by `FormatMailContent` (logo `LoginURL/Images/optioclogo_email.jpg`, replaces the word `URL` in the body with a "Login Now" button, disclaimer with `ContactUsMailId`). CC list split by `;`, attachments by `,` (local file paths).
- `SendParishMail` + `ParishMailFormatting`: a mass-card request mail (11 fields); no caller in the portal (copied from the parish code).
- `FormatMailNotification` uses `ReadConfiguration()` (re-reads the file each time).
- Only caller: `SecureMessageController.SendMessage` (`Areas/Supports/Controllers/SecureMessageController.cs:49-63`) - recipient, subject and body all from the browser, no session check: an **open mail relay** using the company account. Exceptions are re-thrown after setting `-99`.

### 7.2 Azure Blob storage (`P:Models/CloudFileStorage.cs`)

- `Microsoft.WindowsAzure.Storage` (legacy SDK), account from `AppSettings.StorageConnectionString` (`:18`), container per call, `CreateIfNotExistsAsync()` not awaited (`:30`); `AddFile` (create or overwrite), `DeleteFile` (not awaited, `:43`), `GetFileAsync` (download to `MemoryStream`).
- Callers: `DataRequestsController.cs:324` (data request files) and `ScholarshipController.cs:313,411,440,487,573,727,932` (container `[demo-]angel-program-<SchoolYear>`).

### 7.3 Error log

- `OptionCSIS.Framework/Helper/ErrorLogHelper.cs`: `new ErrorLog().WriteLog(ex)` appends to text files under `<BaseDirectory>\ErrorLog\<year>\<month>\`. Used in every catch block; exceptions are swallowed and the user gets an empty model.
- `ErrorLogController` (`P:Controllers/ErrorLogController.cs:28-84`) + `OptionC.Common/ErrorLogConstants.cs:85-97`: anonymous browse/download/delete of that folder, path concatenated without normalisation.

### 7.4 SMS

None. `SMSSupportRepository` (`P:Data/SMSSupportRepository.cs`) is a "School Management System" support data stub (school info, family roles, `DynamicForm.df_GetSupportData`); registered in DI (`Startup.cs:68`), never injected, two of its procedures do not exist.

### 7.5 Other

- `AppDbContext` (`P:Models/AppDbContext.cs`): empty EF Core context registered with the connection string; no `DbSet`, unused.
- Rotativa (wkhtmltopdf) configured in `Startup.cs:204` for PDF reports (other areas).
- Notifications are rendered from a session HTML string built at login (1.4).

---

## 8 Defects and security

Severity: H = exploitable without credentials or full data exposure, M = needs a session or is a data integrity issue, L = quality.

| # | Sev | Defect | Where |
|---|---|---|---|
| 1 | H | `/adminportallogin?UserId=N` issues a school-system sign-in token for any school user id, without a session or permission check | `DioceseLoginController.cs:47-58` |
| 2 | H | No server-side authentication or authorisation on any controller; only a client-side redirect in the layout; permission ids gate menu links only | 3 |
| 3 | H | `/ErrorLog/{*path}` and `/ErrorLog/Delete` anonymous, path traversal on read and delete | `ErrorLogController.cs:28-84`, `ErrorLogConstants.cs:85-97` |
| 4 | H | `/demo-login` signs in a hard-coded administrator in every environment; credentials also in the procedure comment | `DioceseLoginController.cs:76-90`, `DioceseNew.DioceseLogin` header |
| 5 | H | Login backdoor: stored password equal to a fixed default word accepts any typed password | `DioceseNew.DioceseLogin` WHERE clause |
| 6 | H | Passwords reversibly encrypted with one passphrase hard-coded in three SQL objects; `SIS.AutoLoginTransfer` copies decrypted passwords into a table | `dbo.EncryptUserPassword`, `dbo.DecryptUserPassword`, `Diocese.System_getLoginKey`, `SIS.AutoLoginTransfer` |
| 7 | H | `SendMessage` is an open mail relay (any recipient, subject, body; no session) | `SecureMessageController.cs:49-63` |
| 8 | H | Self-elevation: `UpdateUserPermission` and `SaveUserRights` accept target user and permission lists from the browser with no 5001 check; `SaveUserRights` is not scoped to the diocese | `UserRightController.cs:91-140`, `DioceseNew.SaveUserRights` |
| 9 | H | Login-to-school checks `AllowDioceseLogin` and 5012 only in the view; `GetSchool?OrgID=` is open and not limited to the user's diocese | `CatholicSchoolController.cs:73-90`, `CatholicSchoolDetails.cshtml:39` |
| 10 | M | Change password: no current-password check, no server confirmation; opening `/change-password` calls the update procedure; GET-able; no anti-forgery anywhere | `DioceseLoginController.cs:154-196` |
| 11 | M | Stored XSS: notification subjects concatenated into HTML and rendered with `Html.Raw`; saint content rendered raw | `DioceseLoginController.cs:295-303`, `NotificationsController.cs`, `_LayoutMenu.cshtml:147`, `SaintOfDay.cshtml:91` |
| 12 | M | SQL built by string concatenation (`NotificationIsread`, `NotificationCountGet`) | `Areas/Communication/Data/NotificationsRepository.cs:104,108` |
| 13 | M | Session: 30-day idle timeout, in-memory store, no Secure flag, SameSite None, no session id regeneration at login; `Cache-Control: public` on authenticated pages | `Startup.cs:123-147,178-189` |
| 14 | M | Login tokens never expire (83 stale rows); token login sets an empty session diocese | `DioceseNew.DioceseLogin`, `DioceseLoginController.cs:262-266` |
| 15 | M | No brute-force protection; client IP hard-coded `0.0.0.0` so the audit and the OptionC-staff flag are meaningless | `DioceseLoginController.cs:245` |
| 16 | M | Wrong permission ids: `UserRightConstants.Admin_AddUpdateDeleteUsers = "5003"` (enum 5007); File Library page checks 5030; Scholarship checks 5024/5023 mixed (null reference); religious ed login link checks 5003; student search checks the enum name | `CommonConstants.cs:17`, `FileLibraryController.cs:39`, `ScholarshipController.cs:49`, `ReligiousEdSchoolDetails.cshtml:24`, `DirectoryController.cs:131` |
| 17 | M | Module rights are stored and edited but have no effect (consumer commented out); default "allowed" when a row is missing | `_LayoutMenu.cshtml:307-473`, `DioceseNew.DioceseLogin` table 2 |
| 18 | L | `CreateDioceseadministration` inserts `GroupMembers.SiteLoginID = @LoginID` (wrong id when the identities diverge) and grants every permission | `Diocese.CreateDioceseadministration` |
| 19 | L | `GetSchool` binds `OrgID` as bit and dereferences a possibly null result outside the try | `CatholicSchoolController.cs:81,89` |
| 20 | L | Dead or unused code: `ContactSupportController`, `HomeRepository`, `SMSSupportRepository`, `XMLDataBaseRepository`, `AppDbContext`, `SIS.*LoginTransfer` wiring, `EnableRight`, `LoginUser`, `CheckUserAccess` | various |
| 21 | L | DB change script drops and recreates `DioceseNew.Reports` (not re-runnable, data drift 38 vs 41 rows) | `DBChanges/Table_Create_Alter_Scripts.sql` |
| 22 | L | Failure messages: password update failure shows the success text; errors swallowed into empty pages | `DioceseLoginController.cs:189` |

---

## 9 Open questions

1. **Password migration.** The new platform keeps AES-encrypted passwords in SQL (owner decision, `fn_PasswordEncrypt`/`fn_PasswordDecrypt`). Do we decrypt the legacy `Diocese.Users.Password` (EncryptByPassPhrase) and re-encrypt into the new scheme during import, or force a reset? 200 users have no password and 29 do not decrypt with the current key.
2. **Which users move.** 6,926 `Diocese.Users` rows but only 625 site logins (2,180 active rows include directory staff without a login). Migrate only rows with an `Access.SiteLogins` row for site 1, and the rest as staff directory entries?
3. **Who creates `/auto-login` tokens for the Diocese Portal?** No caller found in OptionCSIS (Viper's own `AdminPortalLogin` targets schools). Is there an external tool (Viper classic, OptionC staff) that impersonates diocese users? Is impersonation needed in the new system?
4. **Who maintains `dbo.Organization.DioID`, `IsDioceseSchool`, `OptionCSMS`, `OrganizationTypeID`, `IsDemoSchool`?** They decide which schools a diocese sees (school system or OptionC Viper). The new Diocese service will read them from the school database - through which contract?
5. **Login to school.** Keep the feature? If yes, the new flow must check permission 5012/5021, `AllowDioceseLogin`, the diocese of the school, and use a short-lived signed token instead of `Access.LoginTransfer`. Which user does it impersonate (principal or first administrator, as today)?
6. **Module rights vs permission ids.** Drop `DioceseNew.ModuleFeatures/ModuleRights` (no effect today) and keep only the 32 permission ids and groups, or merge them into the new role/permission model?
7. **Permission groups.** 12 site-1 groups (group 6 = the default administrator group used by the bootstrap). Map them to roles in the new service?
8. **Demo diocese 177** and the hard-coded diocese ids (176, 177, 119, 24): keep as data-driven feature flags?
9. **Secure message.** Intended recipient: OptionC support (`ContactUsMailId`)? Today it mails the user's own address.
10. **Session length.** Legacy keeps sessions 30 days; confirm the new JWT/refresh lifetime with the owner.
11. **Diocese list on the login page.** Keep the diocese picker (user name unique per diocese) or move to a unique login name?
12. **`ShareDataWithDiocese` enforcement.** Make it a central filter in the new service (exclude or mask non-sharing schools everywhere) instead of per report?

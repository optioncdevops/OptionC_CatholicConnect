# D. Old Diocese Portal: authentication, menus and permissions, administration, reports

Read-only inventory of the legacy "Diocese Portal" for the migration to Catholic Connect (Diocese service).

- Frontend: `D:\Project\CHMS_SRC\Frontend\optionc-diocese\src` (written below as `FE/`)
- Backend: `D:\Project\CHMS_SRC\Backend\OptionC_CHMS` (written below as `BE/`)
- Procedure texts: the legacy procedure definitions (read from `optionccom_chms`). These procedures were not in that folder, so their definitions were read directly from the old database (read-only `OBJECT_DEFINITION`): `[Diocese].[UserAuthentication]`, `[Diocese].[FetchRoleBaseMenus]`, `[Parish].[CheckValidUserEmail]` and `[Diocese].[ManageUserRights]`. The menu catalogue (`Diocese.ModuleFeatures`) and row counts also come from read-only queries.
- No secret values appear in this document. Where one is relevant, only the setting or constant is named.

Conventions: "client DioceseId" means the browser sends the diocese id, usually read from the decrypted `dioUserDetail` in localStorage or from the Redux `login` slice. **The server never reads a diocese, user or role from the JWT anywhere in the API** (no `User.Claims` / `FindFirst` usage outside token creation).

---

## 1. Authentication and session

### 1.1 Login page — route `/` (when `IsProduction` is false), title "Catholic Manager - Login"
Files: `FE/pages/auth/login.jsx`, `FE/pages/auth/common/login-form.jsx`, `FE/redux/auth/action/AuthAction.js`, `FE/redux/auth/reducer/AuthReducer.js`, `FE/constant/Common.jsx`.

- Routing: `AppRouting.jsx:149-156` shows `<SSOLoginAuth/>` when `IsProduction` (public `Config.jsx`) is true, otherwise `<Login/>`. In the checked-in config, `IsProduction = false`.
- UI: Email (`txtUserName`, required, must be an e-mail, max 100), Password (`txtPassword`, required, max 40), "Sign in" button, "Forgot Password" link. If the URL has `?UserID=&Time=`, the page calls `CheckMailLink` and switches to the Reset Password form (see 1.6).
- API: `POST /UserAuthentication/DioceseAuthenticateAsync`, body `{ userName, password }` (`UserCredentialDTO`: `UserName, Password, LoginTransferID, TransferSSOToken, OrgId, Role`, `BE/CHMS.Models/Input/UserCredentialDTO.cs:10-17`).
- On `statusCode 200`, `SetUserDetails(data)` (`Common.jsx:104-155`) writes these localStorage keys, each AES-encrypted with CryptoJS using a passphrase hard-coded in the bundle (constant `secretKey`, `Common.jsx:4`):
  - `dioMenuList` (`objModuleFeature` = the sidebar menu)
  - `userMenudata` (ecosystem apps menu)
  - `dioUserDetail` (`objUserDetail`)
  - `dioUserProfie` (image path)
  - `dioUserRoles` (`objuserRoles`)
  - `dioToken` (JWT)

  It then calls `window.open("/dashboard","_self")`, a full reload, because the constants in `Common.jsx` read localStorage only once, when the module loads. The encryption is only obfuscation: the key ships in the JS bundle.
- Error toast: the server returns `statusMessage` ("Username is invalid", "Password is invalid", "Account is locked", Access denied) via `MessageCatalog` (`BE/CHMS.Framework/MessageCatalog.cs:242-281`). Different messages for a bad user and a bad password allow **user enumeration**.

Backend: `BE/CHMS.API/Authentication/UserAuthenticationController.cs:118-158`, the whole controller is `[AllowAnonymous]` (line 31). It calls `UserService.AuthenticateDioceseUserAsync` (`BE/CHMS.Service/Services/UserService.cs:123-180`), then `UserRepository.AuthenticateDioceseUserAsync` (`BE/CHMS.Repository/Repository/UserRepository.cs`), then **`[Diocese].[UserAuthentication]`** (`@Email, @Password, @LoginTransferID, @TransferSSOToken, @Role`). The repository reads: StatusCode, `objuserRoles` (SwitchRoles), `objUserDetail` and the menu XML, which is deserialised to `objModuleFeature`. The service adds `BaseURLParishLogo` (the diocese logo from `wwwroot/Attachments/DioceseProfile`, as base64).

`[Diocese].[UserAuthentication]` behaviour (read from DB):
- **Passwords are stored reversibly encrypted, not hashed.** The procedure compares `dbo.DecryptUserPassword(password) = @Password COLLATE Latin1_General_CS_AS`. `dbo.EncryptUserPassword` / `dbo.DecryptUserPassword` are SQL scalar functions. The plaintext password travels to SQL as a parameter.
- **`@TransferSSOToken` path:** when it is non-empty, the procedure does `SELECT @Email=email, @Password=dbo.DecryptUserPassword(Password) FROM dbo.Userdetails WHERE UserId=@TransferSSOToken`, so it logs in as that UserId **without any password**. `DioceseAuthenticateAsync` passes the client body straight through, so an anonymous `POST {"transferSSOToken":"<any userId>"}` to `DioceseAuthenticateAsync` returns a valid JWT and the full profile of any diocese user. **Critical authentication bypass.**
- **`@LoginTransferID` path (Acutis auto-login):** `DELETE acutis.LoginTransfer OUTPUT DELETED.UserID WHERE LoginTransferID=@LoginTransferID`, then the same password decrypt. This is a one-time GUID with no expiry check: `InsertedDateTime` exists but is ignored. The DB holds 1,372 unused transfer rows.
- **`@Role`:** if it is greater than 0, `PrimaryRoleID` and the menu are taken from `@Role` with **no check that the user holds that role** (no `UserRoleXref` check). A client can send `role: 1` (Admin) and get the Admin menu and a JWT whose role claim is `1`.
- Status codes:
  - `-91`: e-mail not found. The check uses a case-sensitive e-mail match, `IsActive`, `PortalAccess`, `IsDisableAccount=0`, not deleted, `IsFromDiocese=1`, `DioceseId NOT NULL`.
  - `-94`: locked (`IsLockedout`).
  - `-93`: access denied.
  - `-92`: wrong password.
  - `200`: success.

  No failed-attempt counter is kept and nothing sets `IsLockedout`.
- Result sets on success:
  1. `200`
  2. roles from `dbo.UserRoleXref` join `dbo.Roles` (`id, value`)
  3. user: `UserID, Name, Email, PrimaryRoleID, DioceseID, DioName, PrintedByName, ParishAddress` (actually the diocese address), `ImagePath, ParishLogoPath, IsAllowPrefix` (from `Diocese.DioceseSetting.Ismanual`)
  4. menu XML from `Diocese.ModuleFeatures` join `Diocese.ModuleRights` where `RoleId = role`, `AccessRight IN (1,2)`, `DioceseId = user diocese`, `isDelete=0`. Children are `HasSubModule=2` under `ParentId`.
- Tables read: `dbo.UserDetails, dbo.UserRoleXref, dbo.Roles, dbo.Diocese, Diocese.DioceseSetting, dbo.States_Full, dbo.Countries, Diocese.ModuleFeatures, Diocese.ModuleRights`. Tables written: `acutis.LoginTransfer` (delete).

JWT issued (`UserAuthenticationController.cs:129-150`):
- HS256 with a symmetric key from setting `JWTSetting:SecurityKey`, which is committed in plain text in `BE/CHMS.API/appsettings.json`.
- Claims are only `ClaimTypes.Name`, `ClaimTypes.Role` (= PrimaryRoleID, possibly client-chosen) and `ClaimTypes.Email`. **No UserId and no DioceseId claim.**
- `Expires = DateTime.Now.AddDays(1)`. No refresh token, no revocation.

Validation (`BE/CHMS.API/Program.cs:49-65`):
- `ValidateIssuerSigningKey=true`, `ValidateIssuer=false`, `ValidateAudience=false`, `ClockSkew=0`, `RequireHttpsMetadata=false`.
- `app.UseAuthentication()` is never called explicitly. It relies on the .NET 7+ WebApplication auto-registration; the target framework is net10.0.
- Swagger UI is enabled in Production too (`Program.cs:139`).
- CORS origins come from `JWTSetting:AllowOrigin`.

### 1.2 SSO login and SSO auto-login — `/` (production) and `/diochms`
Files: `FE/pages/auth/SSOLoginAuth.jsx`, `FE/pages/auth/SSOAutoLogin.jsx`.

- `/` in production: `window.location.href = SSOURL` (the OptionC sign-in site, `Config.jsx`).
- `/diochms?OrgId=&Role=` reads the cookie `OPTIONC_SECURE` (set by the SSO domain) and sends `POST /UserAuthentication/CHMSDIOAutoLogin {OrgId, TransferSSOToken: <cookie>, Role}`. On 200 it calls `GET {SSOURL}api/ExternalAPI/GetDomainByAccessToken?token=<cookie>`, which returns the list of ecosystem apps (`userMenudata`). Then it calls `SetUserDetails`. **The SSO token travels in a query string** and can leak to logs and history.
- Backend `CHMSDIOAutoLogin` (`UserAuthenticationController.cs:355-453`):
  1. Looks up `TransferSSOToken` in `IDistributedCache`. This is registered as `AddDistributedMemoryCache()` (`Program.cs:77`), and **no code in the API writes to it**, so in this codebase the call always returns `400 "Invalid or expired SSO token."`. Unclear whether a deployment differs.
  2. If found, posts to `{AppSettings:SSOOptionCBaseURL}api/ExternalAPI/UserAuthenticationV1` with a client id and client key **hard-coded in the controller** (lines 386-393; values not copied here).
  3. Takes `userId` and `role` from the SSO response, sets `user.TransferSSOToken = userId` and reuses `AuthenticateDioceseUserAsync`, the password-less path above.
- Ecosystem menu in the header profile dropdown (`FE/layout/partials/header/Tools/Profile.jsx:431-446, 513-537`): entries whose `preferenceId === 7 && orgId === dioceseID` are hidden (the current app). Clicking an entry goes to `{SSOURL}Navigate?paramaters=<domainURL>`.

### 1.3 Auto-login from the Acutis app — `/auto-login?TransferId=<guid>`
`FE/pages/auth/AutoLogin.jsx` sends `DioceseAuthenticateAsync {loginTransferID}` (see the `@LoginTransferID` path above). On 200 it calls `SetUserDetails`. Errors show a toast typed "success" (line 31, a defect).

### 1.4 Token and user object in the client; axios interceptor
- `FE/configs/AxiosInstance.jsx`:
  - The request interceptor takes the token from Redux `login.userdata.objUserDetail.token`, otherwise from `AuthToken` (decrypted `dioToken`, read once at module load), and sets `Authorization: Bearer`. It is sent to every API, including anonymous ones.
  - The response interceptor returns `response.data`. On a network error or 401 it shows a toast and rejects. **There is no redirect to login and no logout on 401.**
  - The 403 branch calls `localStorage.removeItem()` with no key, which throws a `TypeError`.
- User object (`objUserDetail`) fields used across pages: `userId, name, email, primaryRoleID, dioceseID, dioName, printedByName, parishAddress, imagePath, parishLogoPath, baseURLParishLogo, isAllowPrefix, token`.

  Pages read `dioceseID`, `userId` and `primaryRoleID` either from Redux (`state.login.userdata.objUserDetail` / `state.login.DioceseId`) or from `GetUserList` (decrypted `dioUserDetail`), and send them in every request body or query.
- No client route guard:
  - `Layout.jsx:44-47` has the `!isLogged` redirect commented out.
  - `appRoutes/privateroutes/PrivateRoutes.jsx` is unused and broken (it references undefined `isAuthenticated` / `userinfo`).
  - Every route under `/*` renders without login.
- `FE/hooks/useEncryption.js` `encryptId`/`decryptId` are plain `btoa`/`atob` and are used for ids in URLs (`edit-announcement/:id`, custom reports). They are not a security control.

### 1.5 Session timeout — `FE/pages/auth/SessionTimeout .jsx` (file name contains a space), mounted only when `IsProduction` (`FE/App.jsx:10`)
Every 1 s it checks whether `document.cookie` contains `OPTIONC_SECURE`. If not (and the path is not `/`, `/chms` or `/registeration-form`), it opens the modal "Your Session Expired!", and "Sign In Again" goes to `{SSOURL}ssologout` after `handleLogout`. There is no check of the JWT `exp`. Outside production nothing ends the session client-side; the token simply starts failing with 401 after 24 h.

### 1.6 Forgot password and reset password (inside the login page)
Files: `FE/pages/auth/common/ForgotPassword.jsx`, `ResetPassword.jsx`, `FE/redux/auth/action/ForgetPasswordAction.js`, `ChangePasswordAction.js`.

- Forgot: Email (required, e-mail, max 100) sends `POST /UserAuthentication/SendResetEmail {Email, IsFromDiocese:1}`. Responses: 200 "email sent" alert; 204 "Email does not exist" (**enumeration**); 500 "Try Again".
  - Backend `UserService.SendResetEmailAsync` (`UserService.cs:241-300`) calls `[Parish].[CheckValidUserEmail]` (for `IsFromDiocese=1`: active, non-deleted user with `IsFromDiocese=1`; reads `dbo.UserDetails`, `dbo.ParishDetails`). It then gets the mail template via `CommonRepository.GetMailContentAsync(email, MailId=1)` and sends with `SMPTService.SendMail`.
  - Reset link (`UserService.cs:306-322`): `{AppSettings:DiomsBaseURL}?UserID=<AES(userId)>&Time=<AES(now+1h)>`. `CommonMethods.EncryptValue` uses AES with a static key, salt and IV (`BE/CHMS.Framework/Helper/CommonMethods.cs:107-131`; values not copied), so the output is deterministic. The token is not stored server-side and **not single-use**: the link works any number of times for 1 h.
- Reset: page load with `?UserID&Time` sends `POST /UserAuthentication/CheckMailLink {UserId, DateTime}`. The server decrypts and, if the time is in the future, returns **the plain numeric UserId** (`UserService.cs:331-364`).
  - New Password (required, 8+ characters with lower, upper, digit and special, max 40) and Confirm (must match) send `POST /Profile/ChangeUserPasswordById {UserId, Password, CurentPassword:"", ActionId:1}`.
- `Profile/ChangeUserPasswordById` is `[AllowAnonymous]` (`BE/CHMS.API/Areas/Profile/ProfileController.cs:43-48`). Its procedure **`[Parish].[UpdatePassword]` with `@ActionId=1` sets `password = dbo.EncryptUserPassword(@Password)` for any active `@UserId` without checking anything else.** Anyone can reset any user's password: **critical account takeover**. With `ActionId=0` it requires the current password (decrypted compare) and returns `-99` on mismatch, which the service maps to `-92`.

### 1.7 Role switch (header) — `FE/layout/partials/header/Tools/SwitchUserLogin.jsx`
- Shown only when the user has more than one role (`header/index.jsx:136`). A dropdown of `objuserRoles` sends `POST /UserAuthentication/FetchDioceseRoleBaseMenus {userId, userRole}` and then `navigate("/dashboard")`. This also runs on mount.
- Backend: anonymous, calls **`[Diocese].[FetchRoleBaseMenus]`** (`@UserRoleID, @UserId`), which returns the menu XML for any role, the parish-style user row and the diocese user row, for **any UserId and role with no check** (information disclosure).
- Repository bug: the `UserId` parameter is typed `DbType.Int16` (`UserRepository.cs`, FetchDioceseRoleBaseMenus). The current max UserId is 791, so it works today, but it overflows above 32767.
- Client bug: the switched user detail is saved under localStorage key `UserDetail`, which nobody reads (everyone reads `dioUserDetail`). After a reload the role silently reverts to the primary role. No new JWT is issued for the switched role.

### 1.8 Logout — header Profile dropdown "Sign out"
`dispatch(handleLogout())` runs `localStorage.clear()` (`AuthReducer.js:20-23`). In production it goes to `{SSOURL}ssologout`; otherwise `navigate("/")`. There is no server call, and the JWT stays valid until it expires.

### 1.9 Dead or unused auth UI
`FE/pages/auth/common/change-password.jsx`, `FE/pages/auth/common/Profile.jsx`, `FE/pages/auth/common/store.js` (a template slice with a hard-coded demo user) and `FE/pages/userProfile/change-password.jsx` are not imported by any route.

---

## 2. Menus and permissions

### 2.1 How the sidebar is built
- Desktop `FE/layout/partials/sidebar/index.jsx:161-169`: `Navmenu menus = SwitchUserRoles.objModuleFeature ?? login.userdata.objModuleFeature ?? GetMenuList` (localStorage `dioMenuList`). **The menu comes from the API** (login or role switch), in other words from the database.
- `FE/constant/menuItems.js` is the static menu of the purchased "dashcode" template (parish-style entries: Families, Sacraments, Accounts, ...). It is imported by `MobileMenu.jsx` and `HorizentalMenu.jsx` (`topMenu`), but `MobileMenu` actually renders the API menu (`MobileMenu.jsx:81-87`). The static menu is effectively dead.
- Item shape: `{title, isOpen, menuId, featureID, link, isHeadr, icon, child:[{menuId, featureID, childTitle, childLink}]}`. `isHeadr=1` renders a section label.
- Document title: `Navmenu.jsx:236-240` sets "Catholic Manager | <Route Words>" from the path.

### 2.2 Menu catalogue as stored in `Diocese.ModuleFeatures` (read-only query; all `isDelete=0`)
`HasSubModule` values: 0 = section header, 1 = top item, 2 = child.

| FeatureId | Parent | Title | Kind | Link (RoutingUrl) | Order |
|---|---|---|---|---|---|
| 1 | 0 | Dashboard | item | dashboard | 1 |
| 2 | 0 | Administration | header | - | 2 |
| 3 | 0 | User Rights | item | user-rights | 3 |
| 40 | 0 | Diocese Calendar | item | diocese-google-calendar | 4 |
| 4 | 0 | Communication | parent | # | 5 |
| 5 | 4 | Announcements | child | announcement | 6 |
| 6 | 4 | Bishop's Message | child | bishop-message | 7 |
| 7 | 0 | Parish Profile | header | - | 8 |
| 8 | 0 | Diocese | item | diocese-details | 9 |
| 9 | 0 | Vicariate | item | vicariate-details | 10 |
| 10 | 0 | Parish | item | parish-details | 11 |
| 11 | 0 | Mission Parish | item | sub-parish-details | 12 |
| 12 | 0 | Institutes | item | institute | 13 |
| 13 | 0 | Members | parent | # | 14 |
| 14 | 13 | Pastors Details | child | priests | 15 |
| 15 | 13 | Religious Men | child | religious-brothers-details | 16 |
| 16 | 13 | Religious Women | child | religious-sisters-details | 17 |
| 17 | 13 | Staff Details | child | staff | 19 |
| 33 | 13 | Transfer | child | pastor-transfer | 20 |
| 18 | 0 | Ministries | header | - | 21 |
| 19 | 0 | Council | item | council | 22 |
| 20 | 0 | Commissions | item | commissions | 23 |
| 21 | 0 | Associations | item | groups-association | 24 |
| 22 | 0 | Communities | item | communities | 25 (MenuCode duplicates 21) |
| 39 | 0 | Groups | item | minitries-groups | 26 |
| 41 | 0 | Programs | item | view-program-details | 27 |
| 23 | 0 | Reports | header | - | 28 |
| 24 | 0 | Sacramental Reports | parent | # | 29 |
| 25 | 24 | Baptism | child | baptism | 30 |
| 26 | 24 | Holy Eucharist | child | eucharist | 31 |
| 27 | 24 | Confirmation | child | confirmation | 32 |
| 28 | 24 | Matrimony | child | marriage | 33 |
| 29 | 24 | Anointing of the Sick | child | anointingofthe-sick | 34 |
| 30 | 24 | Bereavement and Funeral | child | bereavement-funerals | 35 |
| 31 | 0 | General Reports | parent | # | 36 |
| 42 | 31 | Custom Report | child | Custom-Report-Details | 37 |
| 32 | 31 | Parish Details | child | directory | 38 |
| 37 | 31 | Institute Report | child | institute-report | 40 |
| 34 | 0 | Settings | header | - | 41 |
| 35 | 0 | General Settings | item | Settings | 42 |
| 36 | 0 | Data Acquisition | item | data-acquisition | 43 |

Routes that exist in `AppRouting.jsx` but have **no menu entry**, so they are reachable only by URL and have no access-right row: `support-data`, `user-role`, `priesttransfer` (Pastor Transfer report), `user-profile` (header), `view-semenarian-details`, `mom-details`, `institute`-related edit routes and all add/edit sub-routes.

Rights data today (`Diocese.ModuleRights`): AccessRight 1 has 3,547 rows across 12 dioceses and 8 roles; AccessRight 2 has 876 rows; AccessRight 0 has 1 row. Rows are per (FeatureID, RoleID, DioceseId). `UserID` is never used (always null/0). The "template" rows are `DioceseId=0, RoleID=1`.

### 2.3 Access levels (`accessRight`)
From `UserRights.jsx:231-379` and `useMenuDetails.js`:
- `1` = **Read/Write** (shown as "Access" for top items without sub-menu)
- `2` = **Read Only**
- `0` = **Deny** (shown as "Denied"/"Deny")

The menu procedures include only `AccessRight IN (1,2)`, so Deny means "not in the menu". That is the only effect of Deny: **the route still renders if typed in the address bar**.

Per-page lookup (`FE/layout/partials/sidebar/Navmenu.jsx:250-267`):
- On every location change: `GET /UserRights/GetAccessRights {roleID, featureId, dioceseId}`, which calls `[Diocese].[FetchAccessRights]` (`SELECT AccessRight FROM Diocese.ModuleRights WHERE FeatureID, RoleID, DioceseId`).
- `featureId` is found by matching the **whole path** to a menu `link`/`childLink`. For `add-*`, `edit-*/:id` or any URL not in the menu, `featureId` is undefined and the result is null.
- `useMenuDetails().UserAccessRight` = `resultData.accessRight || 0`.

Pages only check `UserAccessRight === 2` to disable Add/Edit/Delete/Save buttons; Announcements also uses `== 1` to show the "Previous Announcements" filter. Consequences:
- Read Only users can still add or edit by opening the `add-*`/`edit-*` route directly (access resolves to 0, so the buttons are enabled).
- Deny (0) and "no row" behave like full access.
- Pages outside the menu are fully editable for everyone.

### 2.4 User Rights — route `user-rights`, title "User Rights"
`FE/pages/administration/userRights/UserRights.jsx`, `FE/redux/administration/userRights/*`.

- UI:
  - Role dropdown: `roleDTOlist`.
  - Main Menu dropdown: `moduleDTOlist`, optional, "Select".
  - Table: S.No, Category, Main Menu, Sub-Menu, Accessibility radios. Top items without sub-menu offer Access(1)/Denied(0); others offer Read/Write(1)/Read Only(2)/Deny(0). Changing a main-menu row cascades to its children.
  - Save is disabled when `UserAccessRight===2`.
  - Toasts: "Saved successfully" / "Unable to save".
  - The import paths use `@/redux/Administration/UserRights/Action/...` (wrong case vs folder `administration/userRights/action`), which breaks on case-sensitive file systems.
- API:
  - `GET /UserRights/GetRoleAndModuleAsync?Id=<DioceseId>&IsDiocese=1`
  - `POST /UserRights/GetUserRightsAsync {RoleID, ModuleNo?, IsDiocese:1, dioceseId}`
  - `POST /UserRights/SaveUserRightsAsync {UserRoleID, ModuleNo, FetureIds:"1, 2, ...", Rights:"1, 0, ...", IsDiocese:1, dioceseId}`

  After save it navigates to `/user-rights`.
- Backend: `BE/CHMS.API/Areas/Parish/Administration/UserRightsController.cs`, **no `[Authorize]`**. `UserRightsRepository` picks `[Diocese].[ManageUserRights]` when `IsDiocese=1`. (`endpoint_index.md` lists only `[Parish].[ManageUserRights]`; that is the `IsDiocese=0` path and is wrong for the diocese app.)
  - ActionId 2: roles from `dbo.Roles` where not deleted and (global TypeId 0/1 with DioId 0, or DioId=@Id), excluding RoleId 6 (Pastor) and 10 (Member). Modules: `Diocese.ModuleFeatures WHERE ParentId=0 AND HasSubModule=1`.
  - ActionId 1: rows of `Diocese.ModuleFeatures` joined to `Diocese.ModuleRights` for RoleID+DioceseId. All features when ModuleNo=0, otherwise the module and its children; null rights default to 1.
  - ActionId 3: loops the CSV lists with `dbo.System_PopString`. It updates `Diocese.ModuleRights.AccessRight` when the (FeatureID, RoleID, DioceseId) row exists. Otherwise it **inserts with AccessRight 1 regardless of the chosen value, copying one row per existing role row of that feature** (duplicates possible).
- Server permission: none. Anonymous callers can rewrite any diocese's rights, because DioceseId comes from the client.

### 2.5 User Role — route `user-role` (not in menu), title "User Role"
`FE/pages/administration/userRole/ViewUserRole.jsx`, `FE/redux/administration/userRole/action/UseRoleAction.jsx`.

- UI: grid with Edit, Delete and "User Role" columns; Excel/PDF/Print export. The modal has "Role Name" (required, letters only, max 25). Toasts: "Already Exists" (-99) and success.
- API:
  - `GET /UserRole/GetUserRoleDetailsAsync?ActionId=2&Roleid=0&IsFromdiocese=true&Id=<DioceseId>` (list; the client `JSON.parse`s the response)
  - `GET ...?ActionId=1&RoleId=` (edit)
  - `POST /UserRole/SaveUserRole {RoleId, RoleName, DioceseId}`
  - **`GET /UserRole/DeleteUserRole?RoleId=`** (a delete over GET)
- Backend: `BE/CHMS.API/Areas/Administration/UserRoleController.cs`, **no `[Authorize]`**.
  - `[dbo].[FetchUserRoles]`: roles TypeId 0/1 for the diocese plus fixed ids 1,4,5,6,7,8,9; `IsReferred` = fixed id or used by a user.
  - `[dbo].[SaveUserRole]`: update **renames any RoleId with no ownership check**. Insert adds `dbo.Roles (TypeId 1, DioId)` and copies **all** `Diocese.ModuleRights` rows of RoleID 1 (every diocese) into the new role **without DioceseId (NULL)**. The menu procedures filter `mr.DioceseId=@DioceseId`, so those rights are never used.
  - `[dbo].[DeleteUserRole]`: soft-deletes **any** RoleId (Admin included) and deletes `parish.ModuleRights`, not `Diocese.ModuleRights`.
- Overlaps "Data Acquisition > User Role" (2.x / 3.3), which writes the same table differently.

### 2.6 Does the server enforce any of it?
**No.**
- No controller checks role, feature or `ModuleRights`, and no code reads claims.
- `[Authorize]` exists only on some controllers (`ProfileController` with an `[AllowAnonymous]` hole, `CustomReportsController`, `DioceseDataAcquisitionController`, and others outside this scope).
- In this scope the following are fully anonymous: `UserAuthentication`, `UserRights`, `UserRole`, `Announcement`, `SupportData`, `Report`, `RDLCReport` (explicit `[AllowAnonymous]`).
- Even where `[Authorize]` is present, any valid token from any diocese works for any DioceseId sent by the client (cross-tenant IDOR).

---

## 3. Administration

### 3.1 Announcements — routes `announcement` (list), `add-announcement`, `edit-announcement/:announcementId` (base64 id); details is a modal
Files: `FE/pages/administration/Announcements/{index,AddAnnouncement,AnnouncementDetails}.jsx`, `FE/redux/administration/announcement/action/announcemntAction.js`.

List, title "Announcements":
- Columns: actions (Edit/Delete enabled only when `isAuthor==1` and access is not 2; View), Post To, Announcement Title, Date From, Date To.
- Export through `CommonDataTable` (Excel, PDF, Print); paging is client-side.
- "Previous Announcements" checkbox (only when `UserAccessRight==1`) reveals a Date Range (required) and a Filter button.
- Default load: `POST /Announcement/GetAnnouncementDetailsAsync {DioceseId, parishId:0, FromDate:null, ToDate:null, roleId: primaryRoleID, userId}`.
- Filter: the same request with dates, but it sends `createdBy` instead of `userId` (`index.jsx:76-77`). `@UserId` is then 0, so `isAuthor` is always 0 and Edit/Delete are disabled in filtered results (defect).
- Delete: `DELETE /Announcement/DeleteAnnouncementAsync?AnnouncementId&DioceseId`, with toast "Deleted successfully".

Add/Edit, title "Add/Edit Announcement":
- Fields:
  - Post To: multi-select, required, options from `GET /Announcement/GetAnnouncementSupportDataAsync?DioceseId`
  - Announcement Title: required, max 200
  - Date From: required
  - Date To: optional, must be ≥ Date From
  - Announcement: rich-text `TextEditor`, required
- Save: `POST /Announcement/SaveAnnouncementDetailsAsync {AnnouncementId, AnnouncementTitle, Announcement(HTML), DateFrom MM/DD/YYYY, DateTo, CreatedBy:userId, DioceseId, ParishId:0, PostTo:"csv"}`. Toasts: 200 "Saved successfully", then navigate to the list; -99 "Title already exists".
- Edit load: `GET /Announcement/GetAnnouncementDetailsByIdAsync?AnnouncementId&DioceseId`.

Details modal (`AnnouncementDetails.jsx:41`) renders `announcement` with **`dangerouslySetInnerHTML`, unsanitised: stored XSS**. The dashboard views do the same (outside this scope but sharing the data).

Backend: `BE/CHMS.API/Areas/Administration/AnnouncementController.cs`, **no `[Authorize]`**.
- `[Parish].[GetAnnouncementSupportData]` (DioceseId>0, ParishId=0) offers:
  - roles from `dbo.roles` with TypeId 0/1, DioId in (0, diocese), excluding 1, 4, 11, 12
  - special targets -3 Parish, -1 ALL, -5 Diocese Ministries Head, -6 Parish Ministries Head (-4 Family Head is filtered out for the diocese)
- `[Diocese].[GetAnnouncementDetails]` with ParishId=0:
  - Visibility: Bishop (4) and Admin (1) see all diocese announcements. Others see their own (`CreatedBy=@UserId`) or those targeted to -1/-2/their role. Ministries heads see -5 announcements via `dbo.IsUserPresident`.
  - **Role and UserId come from the client**, so the visibility rule is bypassable.
  - Date rule: without dates, those whose DateTo is ≥ today or null. With dates, DateFrom and DateTo (or today) both inside the range.
  - Output: `PostFor` (role names joined), `isAuthor`, `postFrom`.
  - With AnnouncementId>0 it returns one row scoped by DioceseId.
  - Reads `Diocese.Announcements, dbo.AnnouncementsXref, dbo.Roles, dbo.parishdetails, Parish.Families, dbo.IsUserPresident`.
- `[Diocese].[SaveAnnouncementDetails]`:
  - Insert, or update by AnnouncementId **without checking the row belongs to @DioceseId**. It overwrites `DioceseId` and `CreatedBy` with client values, deletes and re-inserts `dbo.AnnouncementsXref` from the PostTo CSV (`dbo.SplitString`).
  - The title must be unique per diocese.
  - The update branch emits `200` and then also `-99` (two result sets; the repository reads the first).
  - Writes `Diocese.Announcements, dbo.AnnouncementsXref`.
- `[Diocese].[DeleteAnnouncementDetails]`: soft delete (`IsDelete=1`) scoped by the client's DioceseId. It does not check the author, although the UI does.

### 3.2 Bishop's Message — route `bishop-message`, title "Message from the Bishop"
`FE/pages/administration/BishopMessages/index.jsx`, `FE/redux/administration/bishopMessage/action/bishopMessageAction.js`.
- UI: a single rich-text editor "message" (required) and Save (disabled when access is 2). Toasts: "Saved successfully"; -99 "Record exists".
- API:
  - `GET /Announcement/GetBishopMessageDetailsAsync?dioceseId` calls `[Diocese].[GetBishopMessageDetails]` (`SELECT MessageId, Message, DioceseId, CreatedBy FROM Diocese.BishopMessages WHERE DioceseId=@DioceseId`; the reader takes one row).
  - `POST /Announcement/SaveBishopMessageDetailsAsync {messageId, message(HTML), createdBy:userId, dioceseId}` calls `[Diocese].[SaveBishopMessageDetails]`: update when the MessageId exists for the diocese, otherwise insert unless an identical message exists (-99). `@MessageId SMALLINT`.
  - Writes and reads `Diocese.BishopMessages`.
- Server: no `[Authorize]`. Diocese and author come from the client. The message is rendered as raw HTML on the dashboard (XSS).

### 3.3 Data Acquisition — route `data-acquisition` (menu 36); "Add" is a modal (`AddDataAcquisition.jsx`)
`FE/pages/administration/DataAcquisition/*`, `FE/redux/administration/dataacquisition/action/DataAcquisitionAction.js`.

- UI:
  - Left tree from the **static** `mockData.treeView` (`FE/constant/data.js:240-275`): 1 User Role, 2 Designation, 6 Program, 7 Ministries Role. Items 3 Religious Congregation, 4 Responsibility and 5 Education Level are commented out.
  - Right grid: Edit (disabled when `isDefault`), Delete (disabled when `isReferred===1`) and the Name column. Export Excel/PDF/Print; client paging.
  - Modal: Name (required, max 100). For Program there is also "Education Level" (required, options = StudyLevel list).
  - Toasts: "Saved successfully"; "<type> already exists" (-99); "Deleted successfully"; "Unable to delete".
  - On 500 the code references an undefined `toastname` (`DataAcquisitionAction.js`, else-if 500 branch), so it throws a `ReferenceError`.
- API (controller `BE/CHMS.API/Areas/Diocese/DioceseAdministration/DioceseDataAcquisitionController.cs`, **`[Authorize]`**):
  - `GET /DioceseDataAcquisition/GetSupportData {SupportDataId, DioceseId}`
  - `GET .../GetSupportDataById {SupportDataId, Id, DioceseID}`
  - `POST .../SaveandUpdateSupportData {supportdataId, id, name, DioceseID, StudylevelID}`
  - `DELETE .../DeleteSupportData {Id, SupportdataId, DioceseID}`

  The repository uses the `[Diocese].*` procedures when ParishId is 0, otherwise `[Parish].*`.
- `[Diocese].[GetSupportData]` and `GetSupportDataById`: dynamic `EXEC(@Sql)`, but only INT parameters are concatenated, so there is no injection.
  - 1 = `dbo.Roles` (global TypeId 0/1 plus the diocese's own; `isReferred`, `isDefault`)
  - 2 = `dbo.UserPosition`
  - 6 = `dbo.Program` plus `dbo.StudyLevel`
  - 7 = `dbo.Roles` TypeId 3
- `[Diocese].[SaveandUpdateSupportData]`: dynamic `EXEC(@sql)`. `@Name` is concatenated with `REPLACE(@Name,'''','''''')` quote-doubling, so injection is mitigated but this is still string-built SQL (VARCHAR, so non-Latin names are lost).
  - Insert role (1) adds `dbo.Roles (TypeId 1, DioId)` and copies the `Diocese.ModuleRights` template (`DioceseId=0, RoleID=1`) with AccessRight 0, so a new role has no menu until User Rights is saved.
  - Update (1/7) does `UPDATE dbo.Roles SET RoleName, DioId=@DioceseId WHERE RoleId=@ID` **without checking ownership**. Renaming a global role (for example Admin, DioId 0) **re-assigns it to the caller's diocese**. Only the UI's `isDefault` flag prevents this.
  - Writes `dbo.Roles, Diocese.ModuleRights, dbo.UserPosition, dbo.Program`.
- `[Diocese].[DeleteSupportData]`:
  - 1: hard `DELETE dbo.Roles` plus `Diocese.ModuleRights` (scoped by DioId)
  - 2, 6, 7: soft delete

  The server does not check whether the row is referenced (the UI does).
- Server permission: `[Authorize]` only. DioceseId comes from the client (cross-tenant).

### 3.4 Support Data — route `support-data` (not in diocese menu), title = selected node name
`FE/pages/administration/supportData/{SupportData,AddSupportData}.jsx`, `FE/redux/administration/supportData/action/SupportDataAction.js`.
- UI:
  - Tree built from the API (`GET /SupportData/GetTreeSupportDataAsync?SupportdataId=-1&filterId=-1`).
  - Grid: Edit/Delete and Name.
  - Modal: optional parent dropdown (`supportDatafilterList`) and Name (required).
- API:
  - `GET /SupportData/GetSupportDataAsync?SupportdataId&filterId` calls `[dbo].[GetSupportData]`
  - `GET /SupportData/AddOrEditSupportDataAsync?ParentId&Id` (a GET) calls `[dbo].[AddOrEditSupportData]`
  - `POST /SupportData/InsertOrUpdateSupportDataAsync {id, parentId, name, ...}` calls `[dbo].[SaveSupportData]`
  - `DELETE /SupportData/DeleteSupportDataAsync?id` calls `[dbo].[DeleteSupportData]` (`UPDATE dbo.SupportDataValues SET Isdeleted=1`)
  - Tables: `dbo.SupportData`, `dbo.SupportDataValues`. These are **global lookups (not diocese-scoped)**.
- Server: `BE/CHMS.API/Areas/Parish/Administration/SupportDataController.cs`, **no `[Authorize]`**: anyone can edit or delete platform-wide lookup values.

### 3.5 User Profile — route `user-profile` (header "Profile")
`FE/pages/userProfile/{Profile,ContactDetailsForm}.jsx`, `FE/redux/auth/action/UserProfileAction.js`.

- Basic Information (read-only): name, role, e-mail, DOB, and so on, from `GET /Profile/GetUserProfile?UserId=<client userId>`, which calls `[dbo].[GetUserProfile]` (reads `dbo.UserDetails, dbo.Roles, dbo.States_Full, dbo.Countries`). The procedure returns **hard-coded** `Donation 100, Event 10, Award 2`.
- Photo upload:
  - Client check: jpeg/png/jpg only, at most 1 MB. A wrong type is silently ignored; the "only .jpg..." toast is wrongly attached to the "no file" branch.
  - Then `POST /Profile/UpdateUserImage?UserId&isFromDiocese=true` (multipart `imageFile`).
  - Server (`ProfileController.cs:61-89`) saves to `wwwroot/Attachments/profile/{name}_{UserId}_{timestamp}{ext}` with **no server-side type, extension or size check**. Static files are served from the API origin, so an `.html`/`.svg` upload means stored XSS or malware hosting.
  - It then calls `[dbo].[UpdateUserProfile]` (ActionId 1, Image), which writes `dbo.UserDetails`.
- Contact Details (modal):
  - Mailing Address 1, City, State, Country and Zip are required (Zip has a pattern).
  - "Same as physical" checkbox. When unchecked, the Physical Address 1, City, State, Country and Zip fields are required.
  - Mobile is required, minimum 10 digits.
  - Save: `POST /Profile/UpdateUserProfile {userId, physical*, mailing*, phoneNumber, isPhysicalAddress}` calls `[dbo].[UpdateUserProfile]`, which writes `dbo.UserDetails`.
- Change Password (card):
  - Current (required), New (8–40 with complexity), Confirm (match), and new ≠ current.
  - `POST /Profile/ChangeUserPasswordById {UserId, Password, CurentPassword}` (ActionId 0) calls `[Parish].[UpdatePassword]`.
  - Toasts: 200 "Password changed successfully"; -92 "Incorrect Current password".
- Server: the controller is `[Authorize]`, except ChangeUserPasswordById, which is `[AllowAnonymous]` (see 1.6). **UserId comes from the client on every call**, so any authenticated user can read or update any profile or photo (IDOR).

---

## 4. Reports

### 4.0 Common pattern (sacramental and transfer reports)
- Page = `Card` with filters (Parish, User Role, Date Range defaulting to the last 6 months, Filter button) and a `CommonDataTable` (MaterialReactTable). There is **client-side paging (pageSize 25), sorting and search over the full result set**.
- Exports (`FE/components/common/dataTable/CommonDataTable.jsx`):
  - "Export to Excel": exceljs, with a title row and a "printed date / printed by" row
  - "Export to Pdf": jsPDF + autotable, with the diocese logo, title, and a footer with date and "Printed by" (`printedByName`)
  - "Print": writes `printcolumns`, `printdata` and `pdftitle` to **localStorage** and opens `/datatable-pdf-print` (`DataTablePrintPdf.jsx`), which reads them and prints. Report PII stays in localStorage until logout.
- Filter lists: `GET /Report/GetSupportData?DioceseId` calls `[Diocese].[Report_GetSupportData]`:
  - parishes: active, not deleted, in the diocese, as "Name, City"
  - roles: `dbo.Roles WHERE DioId=@DioceseId` only, so **global roles (Pastor, Staff, Religious, Member) are never offered** and the "User Role" filter lists only custom diocese roles.
- Backend `BE/CHMS.API/Areas/Diocese/DioceseReports/ReportController.cs`: **no `[Authorize]`**. Every report trusts the client DioceseId: an anonymous caller can pull sacramental PII for any diocese.
- `-1` means "All" for ParishId and RoleId. `'1900-01-01'` means "no date filter" in the Baptism and Eucharist procedures.
- All result sets sort by `FORMAT(CreatedDate,'MM/dd/yyyy') DESC`, which is a **string sort** (wrong across years).

| Page (route, title) | Filters / payload | Columns | API to procedure | Procedure logic (tables) |
|---|---|---|---|---|
| Baptism (`baptism`, "Baptism Report") | Parish, User Role, Date Range; `{DioceseId, ParishId, RoleId, FromDate, ToDate}` (empty date sends '1900-01-01') | Baptism Name, Date of Birth, Member, Family Name, Baptism Date, Place of Baptism, Parish Name, Pastor Name | `POST /Report/GetBaptismReport` to `[Diocese].[FetchBaptismDetails]` | Scope `ParishDetails.DioceseId`; role filter on the member's `CHMSRoleID`; date on DateofBaptism; excludes deleted users and records; inner joins FamilyUsers/Families (members without a family are dropped); `PastorName` null shows "0". Also returns parish and role lists. Reads `dbo.Baptismdetails, dbo.Roles, dbo.ParishDetails, dbo.UserDetails, Parish.FamilyUsers, Parish.Families` |
| Holy Eucharist (`eucharist`, "Holy Eucharist Report") | same; payload uses `DateFrom/DateTo` | Member, Date of Birth, Date of Holy Eucharist, Place of Holy Eucharist, Parish Name, Pastor Name (Reconciliation Date commented out) | `POST /Report/GetHolyCommunionReport` to `[Diocese].[FetchHolyCommunionDetails]` | Like Baptism, but **no IsDeleted filter** on Eucharist or user rows; place = parish city. Reads `Parish.HolyEucharistDetails, dbo.ParishDetails, dbo.UserDetails, dbo.Roles` |
| Confirmation (`confirmation`, "Confirmation Report") | Parish, User Role, Date Range; `{DioceseId, ParishId, RoleId, FromDate, ToDate}` | Member, Date of Confirmation, Parish Name, Pastor Name, Father Name, Mother Name | `POST /Report/GetConfirmationReport` to `[Diocese].[GetConfirmationReportDetails]` (flag 0; `[Parish].[GetConfirmationDetailsReport]` is the parish variant, flag 1) | Scope `ConfirmationDetails.DioceseId`; dates are mandatory (BETWEEN); parents taken from BaptismDetails (duplicate rows if there are several baptism rows). Reads `Parish.ConfirmationDetails, dbo.UserDetails, dbo.ParishDetails, dbo.BaptismDetails` |
| Matrimony (`marriage`, "Matrimony Report") | same as Confirmation | Bridegroom Name, Bride Name, Marriage Date, Bridegroom Father/Mother, Bride Father/Mother, Witness, Parish Name, City | `POST /Report/GetMarriageReport` to `[Diocese].[GetMarriageReportDetails]` | Scope `MatrimonyDetails.DioceseId`; role filter on the linked `UserId`. Reads `Parish.MatrimonyDetails, dbo.UserDetails` |
| Anointing of the Sick (`anointingofthe-sick`, "Anointing of the Sick Report") | Parish, User Role, Date Range; `{ParishId, RoleId, DateFrom, DateTo, DioceseId}` (DioceseId only from localStorage) | Family Name, Member, Role, Date of Anointing Sick, Parish Name, Pastor Name, Place(city) | `POST /Report/GetAnointingoftheSickDetails` to `[Diocese].[Report_GetAnointingoftheSickDetails]` | Scope `ASL.DioceseId`; **the role filter and the "Role" column use the PASTOR's role (UD joined on PastorId), not the member's** (defect). Reads `Parish.AnointingoftheSick, dbo.ParishDetails, dbo.UserDetails, dbo.Roles, Parish.FamilyUsers, Parish.Families` |
| Bereavement and Funeral (`bereavement-funerals`, "Bereavement and Funerals Report") | same as Anointing (an older Role/Date From/Date To filter block is commented out) | Member, Role, Date of Death, Parish Name, Pastor Name, Place of Death, Place of Funeral | `POST /Report/GetBereavementAndFuneralDetails` to `[Diocese].[Report_GetBereavementAndFuneralDetails]` | Scope `BFD.DioceseId`; again **role = pastor's role**; dates required. Reads `Parish.BereavementAndFuneralDetails, dbo.ParishDetails, dbo.UserDetails, dbo.Roles` |
| Pastor Transfer (`priesttransfer`, "Pastor Transfer", no menu entry) | Parish, Date Range; `{DioceseId, ParishId, FromDate, ToDate}` | Pastor Name (link to `/add-priests/<base64 id>`), Assignment Name, Date From, Date To, Organization | `POST /Report/GetPriestTransferReport` to `[Diocese].[GetPriestTransferReportDetails]` | Rows of `Diocese.PriestHistoryDetailsXref` for the diocese where DateFrom ≥ From and **DateTo ≤ To; open-ended (current) assignments with null DateTo are never listed**; parish filter on `CurrentOrgId`; assignments aggregated from `dbo.Assignments` via `Diocese.PriestHistoryAssignmentXrefId`. Reads those plus `dbo.UserDetails, dbo.ParishDetails` |

### 4.1 Directory — route `directory`, menu "Parish Details", card title "Parish Details"
`FE/pages/reports/directories/index.jsx`, `FE/redux/reports/action/DirectoryAction.js`.
- `GET /RDLCReport/GetDirectoryReport?DioceseId` (`BE/CHMS.API/Areas/Report/RDLCReportController.cs:46-104`, controller `[AllowAnonymous]`) calls `[Diocese].[GetDirectoryReportDetails]`.
- The procedure returns five sets: parishes (non-substation, with logo), clergy per parish (roles 6, 11, 12), active associations with office-bearers (association roles 16/17/19/21), BCC communities with president and member count, and mission parishes.
- It renders `wwwroot/RDLCReports/Directory.rdlc` to PDF, **saved under `wwwroot/RDLCReportExportPDF/Directory/Directory_yyyyMMddHHmmss.pdf`** (`BE/CHMS.API/Data/ReportConfig.cs:7-20`). The relative URL is returned and the frontend shows it in an `<Iframe>` at `apiBase + url`.
- Risks:
  - Files are public, have predictable names and are never cleaned up; two requests in the same second overwrite each other.
  - Anonymous access for any DioceseId.
  - The Redux `url` is cached, so the report is not regenerated during the session.
  - The only format is PDF.
- Reads `dbo.ParishDetails, dbo.UserDetails, dbo.Roles, Parish.AssociateGroup(+Member), Parish.BasicEcclesialCommunity, Diocese.PriestHistoryDetailsXref, dbo.Countries, dbo.States_Full, dbo.GetparishCountDirectories`.

### 4.2 Institute Report — route `institute-report`, card title "Institute Details"
`FE/pages/reports/GeneralReports/InstituteReport .jsx` (file name has a trailing space; `AppRouting.jsx:107` imports `instituteReport ` in lower case, which works only on case-insensitive file systems).
- `GET /RDLCReport/GetInstituteReport?DioceseId` calls `[Diocese].[GetInstituteReportDetails]`, which returns four sets: institutes, institute members, institutions, institution members (scoped through `Diocese.InstituteNames.DioceseId`).
- Join inconsistencies in the procedure:
  - Institutes join `InStuD.InstituteId = Ins.InstituteId`, while the other sets use `DioceseInstituteId`.
  - Institution members join `InStionD.InstituteId = IM.InstitutionID`.

  Both look wrong and need verification on data.
- Output is a PDF saved to `wwwroot/RDLCReportExportPDF/Institute/...` (same risks as 4.1).
- Reads `Diocese.InstituteNames, Parish.InstituteDetails, Parish.InstituteMemberDetails, Parish.InstitutionDetails, Parish.InstitutionMemberDetails, dbo.Diocese, dbo.ManagementRoles, dbo.UserDetails`.

### 4.3 Custom Reports
Routes:
- `Custom-Report-Details` (list, menu 42, title "Custom Report Details")
- `Custom-Report/:ReportId/:TypeId` (builder; titles "Create Pastor/Staff/Religious Men/Religious Women Report")
- `view-Custom-Report-byId/:ReportId/:TypeId` (viewer)

Files: `FE/pages/reports/customReport/{index,ViewCustomReportDetails}.jsx`, `partials/{ViewCustomReportById,CustomReportDataTable}.jsx`, `FE/redux/customReports/action/CustomReportAction.js`. Backend `BE/CHMS.API/Areas/CustomReports/CustomReportsController.cs` (`[Authorize]`).

- **List:**
  - Columns: Edit/Delete/View, Code, Report Name (link to edit), Report Type, Report Description. Excel/PDF/Print export.
  - An "Add" menu offers Pastor (Type 4), Religious Men (6), Religious Women (7) and Staff (5). The links are built as `/custom-report/ <id>/<type>`, with a stray space and lower case, and only work because routes are case-insensitive and `atob` ignores whitespace.
  - Load: `GET /CustomReports/GetCustomReportsDetailsById {ReportId:0, DioceseId, ParishId:0}`.
  - Delete: `POST /CustomReports/DeleteCustomReportDetails {ReportId, DioceseId}` calls `[Parish].[SaveCustomReportDetails] @ActionId=2`. This soft-deletes **by ReportId only (no tenant check, IDOR)**.
- **Builder:**
  - Column picker: a `TransferList` grouped by category (`CustomReportColumns.ColumnCategories`) loaded from `GetCustomReportsDetailsById {ReportId, TypeId, DioceseId}`.
  - "Refresh/Preview" (value 1): `GET /CustomReports/GetCustomReportsRefreshData {typeId, columnData:[ids], parishId:0, DioceseId}`.
  - Report Name: required, max 50 on the client (NVARCHAR 200 in the database). Description: max 500.
  - Save (value 2): `POST /CustomReports/SaveCustomReportDetails {reportId, reportName, reportDescription, columnData, parishId:0, DioceseId, typeId}`.
  - Export to Excel via `useExcelExport` (sheet and workbook named after the type). Toasts for saved and already exists (-99), then navigate to the list.
- **Viewer:** loads the definition by id, then RefreshData with the stored `ColumnData`, and renders `CustomReportDataTable` with Excel export.
- `[Parish].[CustomReportDetailsById]`:
  - ReportId>0: returns the report **without any diocese/parish check (IDOR)** plus the column catalogue for `TypeId`, with `IsSelected` from `dbo.CustomReportDetailsRef`.
  - ReportId=0: lists the diocese's reports (ParishId=0 and DioceseId) as XML.
  - Reads `dbo.CustomReportDetails, dbo.CustomReportDetailsRef, dbo.CustomReportColumns` (183 rows).
- `[Parish].[SaveCustomReportDetails]` ActionId 1:
  - Generates `ReportCode = CR/{MR|SR|FR|PR|RMR|RWR}/{PAR|DIO}-{DioceseId}/{seq}` from a count (race-prone).
  - Name unique per diocese.
  - Inserts or updates `dbo.CustomReportDetails`. The update works on **any ReportId and overwrites DioceseId/ParishId** from the client.
  - Rebuilds `dbo.CustomReportDetailsRef` from the CSV.
- RefreshData procedure selection (`BE/CHMS.Repository/Repository/CustomReportsRepository.cs:55-57`):
  - TypeId 1: `[Parish].[GetFamilyandMemberCustomDetails]`
  - 2 or 5: `[Parish].[GetStaffCustomDetails]`
  - 3: `[Parish].[GetFamilyCustomDetails]`
  - otherwise (4/6/7): `[Parish].[GetPastorCustomDetails]`
- **Dynamic SQL (as expected):** each procedure splits `@ColumnData`, joins `dbo.CustomReportColumns` to fetch `DatabaseName` values, concatenates them into `SELECT <cols> FROM (big sub-query) AS Subquery` and runs `sp_executesql`.
  - Client text never reaches the SQL directly: only column **ids** are accepted and the names come from the catalogue table. Ids/TypeId/DioceseId/ParishId are INT, cast into the string. So **this is not directly injectable**, but it is second-order injectable if `CustomReportColumns` is ever writable.
  - The catalogue join is **not filtered by TypeId**, so a foreign id produces "invalid column" errors (swallowed, empty result).
  - `GetStaffCustomDetails` falls back to `1 AS DummyColumn`.
- Scope:
  - Pastor procedure, Types 4/6/7 with DioceseId>0 and ParishId=0: `ud.DioceseId = @DioceseId` with role sets (6: RoleId 8 Religious Men; 7: RoleId 9 Religious Women; else roles 6, 4, 11, 12 = Pastor/Bishop/Assoc/Asst Pastor).
  - Staff procedure, diocese branch: `ud.DioceseId`.
  - DioceseId comes from the client: **cross-tenant PII export** (blood group, addresses, DOB, sacrament data) for any authenticated user.
- No paging: whole result sets go to the browser.

### 4.4 Shared export pieces
- `FE/hooks/useExcelExport.jsx` (exceljs + file-saver): title row, header styling, "printed" row. The workbook is held in `useState` and the worksheet is removed after each export.
- `CommonDataTable.jsx`: Excel (line 327), PDF (jsPDF autotable, from line 348; reads `dioUserDetail` for the logo and printed-by), Print (lines 545-549, through localStorage).
- RDLC: `BE/CHMS.API/Areas/Report/RDLCReportController.cs` (Microsoft.Reporting.NETCore `LocalReport` to a PDF file in wwwroot). The same controller also exposes sacrament certificates, which are not used by the diocese app.

---

## 5. Page / endpoint / procedure / table matrix

| Page | Endpoints | Procedures | Tables written | Tables read |
|---|---|---|---|---|
| Login (`/`) | POST UserAuthentication/DioceseAuthenticateAsync | [Diocese].[UserAuthentication] | acutis.LoginTransfer (delete, transfer path only) | dbo.UserDetails, dbo.UserRoleXref, dbo.Roles, dbo.Diocese, Diocese.DioceseSetting, dbo.States_Full, dbo.Countries, Diocese.ModuleFeatures, Diocese.ModuleRights |
| SSO auto-login (`/diochms`) | POST UserAuthentication/CHMSDIOAutoLogin; external GET {SSO}api/ExternalAPI/GetDomainByAccessToken; server POST {SSO}api/ExternalAPI/UserAuthenticationV1 | [Diocese].[UserAuthentication] | - | as Login |
| Auto-login from Acutis (`/auto-login`) | POST UserAuthentication/DioceseAuthenticateAsync {loginTransferID} | [Diocese].[UserAuthentication] | acutis.LoginTransfer (delete) | as Login |
| Forgot password (login page) | POST UserAuthentication/SendResetEmail | [Parish].[CheckValidUserEmail], mail-content lookup (CommonRepository.GetMailContentAsync, MailId 1) | - | dbo.UserDetails, dbo.ParishDetails, mail template table |
| Reset password (login page) | POST UserAuthentication/CheckMailLink; POST Profile/ChangeUserPasswordById (ActionId 1) | [Parish].[UpdatePassword] | dbo.UserDetails (password) | dbo.UserDetails |
| Role switch (header) | POST UserAuthentication/FetchDioceseRoleBaseMenus | [Diocese].[FetchRoleBaseMenus] | - | dbo.UserDetails, dbo.Roles, dbo.ParishDetails, dbo.Diocese, Diocese.DioceseSetting, Diocese.ModuleFeatures, Diocese.ModuleRights |
| Sidebar access lookup (every page) | GET UserRights/GetAccessRights | [Diocese].[FetchAccessRights] | - | Diocese.ModuleRights |
| User Rights (`user-rights`) | GET UserRights/GetRoleAndModuleAsync; POST UserRights/GetUserRightsAsync; POST UserRights/SaveUserRightsAsync | [Diocese].[ManageUserRights] (ActionId 1/2/3), dbo.System_PopString | Diocese.ModuleRights | dbo.Roles, Diocese.ModuleFeatures, Diocese.ModuleRights |
| User Role (`user-role`) | GET UserRole/GetUserRoleDetailsAsync; POST UserRole/SaveUserRole; GET UserRole/DeleteUserRole | [dbo].[FetchUserRoles], [dbo].[SaveUserRole], [dbo].[DeleteUserRole] | dbo.Roles, Diocese.ModuleRights (insert, DioceseId NULL), Parish.ModuleRights (delete) | dbo.Roles, dbo.UserDetails, Diocese.ModuleRights |
| Announcements list (`announcement`) | POST Announcement/GetAnnouncementDetailsAsync; DELETE Announcement/DeleteAnnouncementAsync | [Diocese].[GetAnnouncementDetails], [Diocese].[DeleteAnnouncementDetails] | Diocese.Announcements (IsDelete) | Diocese.Announcements, dbo.AnnouncementsXref, dbo.Roles, dbo.ParishDetails, Parish.Families, dbo.IsUserPresident |
| Add/Edit Announcement | GET Announcement/GetAnnouncementSupportDataAsync; GET Announcement/GetAnnouncementDetailsByIdAsync; POST Announcement/SaveAnnouncementDetailsAsync | [Parish].[GetAnnouncementSupportData], [Diocese].[GetAnnouncementDetails], [Diocese].[SaveAnnouncementDetails], dbo.SplitString | Diocese.Announcements, dbo.AnnouncementsXref | dbo.Roles, Diocese.Announcements |
| Announcement details (modal) | - (uses list row) | - | - | - |
| Bishop's Message (`bishop-message`) | GET Announcement/GetBishopMessageDetailsAsync; POST Announcement/SaveBishopMessageDetailsAsync | [Diocese].[GetBishopMessageDetails], [Diocese].[SaveBishopMessageDetails] | Diocese.BishopMessages | Diocese.BishopMessages |
| Data Acquisition (`data-acquisition`) + Add modal | GET DioceseDataAcquisition/GetSupportData; GET .../GetSupportDataById; POST .../SaveandUpdateSupportData; DELETE .../DeleteSupportData | [Diocese].[GetSupportData], [Diocese].[GetSupportDataById], [Diocese].[SaveandUpdateSupportData], [Diocese].[DeleteSupportData] | dbo.Roles, Diocese.ModuleRights, dbo.UserPosition, dbo.Program | dbo.Roles, dbo.UserDetails, dbo.UserPosition, dbo.Program, dbo.StudyLevel |
| Support Data (`support-data`) | GET SupportData/GetTreeSupportDataAsync; GET SupportData/GetSupportDataAsync; GET SupportData/AddOrEditSupportDataAsync; POST SupportData/InsertOrUpdateSupportDataAsync; DELETE SupportData/DeleteSupportDataAsync | [dbo].[GetSupportData], [dbo].[AddOrEditSupportData], [dbo].[SaveSupportData], [dbo].[DeleteSupportData] | dbo.SupportData, dbo.SupportDataValues | dbo.SupportData, dbo.SupportDataValues |
| User Profile (`user-profile`) | GET Profile/GetUserProfile; POST Profile/UpdateUserProfile; POST Profile/UpdateUserImage; POST Profile/ChangeUserPasswordById; (country/state lists via Common/*) | [dbo].[GetUserProfile], [dbo].[UpdateUserProfile], [Parish].[UpdatePassword] | dbo.UserDetails (+ file wwwroot/Attachments/profile) | dbo.UserDetails, dbo.Roles, dbo.States_Full, dbo.Countries |
| Report filters (all sacramental reports) | GET Report/GetSupportData | [Diocese].[Report_GetSupportData] | - | dbo.ParishDetails, dbo.Roles |
| Baptism (`baptism`) | POST Report/GetBaptismReport | [Diocese].[FetchBaptismDetails] | - | dbo.BaptismDetails, dbo.Roles, dbo.ParishDetails, dbo.UserDetails, Parish.FamilyUsers, Parish.Families |
| Holy Eucharist (`eucharist`) | POST Report/GetHolyCommunionReport | [Diocese].[FetchHolyCommunionDetails] | - | Parish.HolyEucharistDetails, dbo.ParishDetails, dbo.UserDetails, dbo.Roles |
| Confirmation (`confirmation`) | POST Report/GetConfirmationReport | [Diocese].[GetConfirmationReportDetails] | - | Parish.ConfirmationDetails, dbo.UserDetails, dbo.ParishDetails, dbo.BaptismDetails |
| Matrimony (`marriage`) | POST Report/GetMarriageReport | [Diocese].[GetMarriageReportDetails] | - | Parish.MatrimonyDetails, dbo.UserDetails |
| Anointing of the Sick (`anointingofthe-sick`) | POST Report/GetAnointingoftheSickDetails | [Diocese].[Report_GetAnointingoftheSickDetails] | - | Parish.AnointingoftheSick, dbo.ParishDetails, dbo.UserDetails, dbo.Roles, Parish.FamilyUsers, Parish.Families |
| Bereavement and Funeral (`bereavement-funerals`) | POST Report/GetBereavementAndFuneralDetails | [Diocese].[Report_GetBereavementAndFuneralDetails] | - | Parish.BereavementAndFuneralDetails, dbo.ParishDetails, dbo.UserDetails, dbo.Roles |
| Pastor Transfer (`priesttransfer`) | POST Report/GetPriestTransferReport | [Diocese].[GetPriestTransferReportDetails] | - | Diocese.PriestHistoryDetailsXref, Diocese.PriestHistoryAssignmentXrefId, dbo.Assignments, dbo.ParishDetails, dbo.UserDetails |
| Directory / Parish Details (`directory`) | GET RDLCReport/GetDirectoryReport | [Diocese].[GetDirectoryReportDetails] | file wwwroot/RDLCReportExportPDF/Directory/*.pdf | dbo.ParishDetails, dbo.UserDetails, dbo.Roles, Parish.AssociateGroup, Parish.AssociateGroupMember, Parish.BasicEcclesialCommunity, Diocese.PriestHistoryDetailsXref, dbo.Countries, dbo.States_Full |
| Institute Report (`institute-report`) | GET RDLCReport/GetInstituteReport | [Diocese].[GetInstituteReportDetails] | file wwwroot/RDLCReportExportPDF/Institute/*.pdf | Diocese.InstituteNames, Parish.InstituteDetails, Parish.InstituteMemberDetails, Parish.InstitutionDetails, Parish.InstitutionMemberDetails, dbo.Diocese, dbo.ManagementRoles, dbo.UserDetails |
| Custom Report list (`Custom-Report-Details`) | GET CustomReports/GetCustomReportsDetailsById (ReportId 0); POST CustomReports/DeleteCustomReportDetails | [Parish].[CustomReportDetailsById], [Parish].[SaveCustomReportDetails] (ActionId 2) | dbo.CustomReportDetails (IsDeleted) | dbo.CustomReportDetails, dbo.CustomReportDetailsRef, dbo.CustomReportColumns |
| Custom Report builder (`Custom-Report/:id/:type`) | GET CustomReports/GetCustomReportsDetailsById; GET CustomReports/GetCustomReportsRefreshData; POST CustomReports/SaveCustomReportDetails | [Parish].[CustomReportDetailsById], [Parish].[GetPastorCustomDetails] / [Parish].[GetStaffCustomDetails] (/ Family*, Parish only), [Parish].[SaveCustomReportDetails] (ActionId 1), dbo.SplitString, dbo.StringSplit | dbo.CustomReportDetails, dbo.CustomReportDetailsRef | dbo.CustomReportColumns, dbo.CustomReportDetails(Ref), dbo.UserDetails, dbo.Roles, dbo.Communities, dbo.UserPosition, dbo.Prefixes, dbo.MemberSacramentsDetails, dbo.Countries, dbo.States_Full, dbo.BloodGroups, dbo.BaptismDetails, Parish.HolyEucharistDetails, Parish.ConfirmationDetails, dbo.ParishDetails |
| Custom Report viewer (`view-Custom-Report-byId/:id/:type`) | GET CustomReports/GetCustomReportsDetailsById; GET CustomReports/GetCustomReportsRefreshData | as builder (read side) | - | as builder |
| Print page (`datatable-pdf-print`) | - (localStorage `printcolumns/printdata/pdftitle`) | - | - | - |

---

## 6. Auth and permission model (summary)

**Login flow:**
- Non-production: e-mail and password go to `DioceseAuthenticateAsync`, then to `[Diocese].[UserAuthentication]`, which decrypts the stored password and compares it, case-sensitive.
- Production: redirect to the OptionC SSO site, which returns to `/diochms?OrgId&Role` with the `OPTIONC_SECURE` cookie. `CHMSDIOAutoLogin` then needs a server cache entry that nothing in this API creates, so it is non-functional as written. It calls SSO `UserAuthenticationV1` with hard-coded client credentials and the same procedure through its password-less `TransferSSOToken=userId` path.
- From Acutis: `/auto-login?TransferId=<guid>` uses a one-time `acutis.LoginTransfer` row with no expiry.
- All three end in `SetUserDetails`, which stores the JWT, user, roles and menu AES-obfuscated (with a key in the bundle) in localStorage, and then does a full reload to `/dashboard`.

**Token contents:**
- HS256 JWT, 24 h, signed with `JWTSetting:SecurityKey` (committed in appsettings.json).
- Claims: Name, Role (= PrimaryRoleID, which **the client can choose via `@Role`**), Email.
- No UserId, DioceseId, issuer or audience. No refresh and no revocation; logout only clears localStorage.

**User object** (`objUserDetail`): `userId, name, email, primaryRoleID, dioceseID, dioName, printedByName, parishAddress, imagePath, parishLogoPath, baseURLParishLogo, isAllowPrefix, token`, plus `objuserRoles` (from `dbo.UserRoleXref`) and `objModuleFeature` (menu). Every page sends `dioceseID`, `userId` and `primaryRoleID` from this client copy.

**Roles:**
- Global `dbo.Roles`:
  - TypeId 0 (diocese and parish clergy and staff): 1 Admin, 6 Pastor, 7 Staff, 8 Religious Men, 9 Religious Women, 11 Associate Pastor, 12 Assistant Pastor
  - TypeId 1 (diocese): 4 Bishop, 5 Vicar General
  - TypeId 2 (parish): 2 Volunteer, 3 Event Manager, 10 Member
  - TypeId 3: ministries roles
- Each diocese adds its own roles (`DioId`). There are two separate role editors (User Role page and Data Acquisition > User Role) that write rights rows differently. The primary role is `UserDetails.CHMSRoleId`; extra roles come from `UserRoleXref`.

**Access levels** (`Diocese.ModuleRights.AccessRight` per Feature × Role × Diocese): 1 = Read/Write, 2 = Read Only, 0 = Deny. The menu shows 1 and 2.
- The frontend fetches the level for the current menu path and only disables buttons when the level is 2.
- Deny and "unknown page" behave as full access.
- add/edit routes are never matched, so Read Only users can still write.
- There is no route guard.

**Server enforcement and gaps:**
1. **No authorisation at all on the server.** No role, feature, or tenant check exists anywhere, and claims are never read. Many controllers in scope lack `[Authorize]` entirely: UserAuthentication, UserRights, UserRole, Announcement, SupportData, Report, RDLCReport.
2. **Critical: password-less login.** `DioceseAuthenticateAsync` with `transferSSOToken=<userId>` logs in as any user.
3. **Critical: anonymous password reset of any user.** `Profile/ChangeUserPasswordById` with `ActionId=1` and any `UserId`.
4. **Role escalation at login** via `@Role`. Anonymous `FetchDioceseRoleBaseMenus` discloses user data for any UserId and role.
5. **Passwords are reversibly encrypted** (`dbo.EncryptUserPassword` / `DecryptUserPassword`), not hashed.
6. **Reset links** are deterministic AES of `userId` with a static key and IV, valid 1 h and reusable. `CheckMailLink` returns the raw UserId. Login and forgot-password messages allow user enumeration. There is no lockout counter.
7. **Tenant isolation is client-trusted everywhere.** DioceseId and UserId come from the request, giving cross-diocese read and write: announcements update, rights, roles (including renaming or "stealing" global roles), custom reports (by-id read, update, delete with no tenant check), all reports, and profiles (photo, address).
8. **XSS.** Announcement and Bishop message HTML is rendered with `dangerouslySetInnerHTML`. Profile image upload has no server-side type check and files are served from wwwroot. Because the token lives in localStorage, XSS means token theft.
9. **Generated PDFs** (directory, institute) are written to public wwwroot with timestamp names, anonymous and never cleaned up.
10. **Secrets in source:**
    - `JWTSetting:SecurityKey` and the connection strings in `appsettings.json`
    - SSO client id and key in `UserAuthenticationController.cs`
    - the AES passphrase for reset links in `CommonMethods.cs`
    - the CryptoJS passphrase in `FE/constant/Common.jsx`

    Swagger is exposed in Production.
11. **Dynamic SQL:**
    - Custom report procedures (`[Parish].[Get*CustomDetails]`) build SELECT lists from `dbo.CustomReportColumns.DatabaseName` and run `sp_executesql`. They are not directly injectable (ids only), but second-order if the catalogue is writable.
    - `[Diocese].[SaveandUpdateSupportData]` concatenates `@Name` with quote doubling.
    - `[Diocese].[GetSupportData]`, `GetSupportDataById` and `DeleteSupportData` concatenate INTs only.

    The new design should replace all of these with static, parameterised procedures and a whitelist of columns.
12. **Every list loads all rows** (client-side paging, sorting and search), and print copies report PII into localStorage.

**Migration note:** the Catholic Connect target already requires `UserContextData` from the token, server-side paging, `@ActionId` procedures and no client-supplied audit or tenant values. Every gap above is covered by those rules, provided DioceseId, UserId and Role are taken from the token, and the access level (Read/Write, Read Only, Deny) per feature is enforced in the API, not only in the menu.

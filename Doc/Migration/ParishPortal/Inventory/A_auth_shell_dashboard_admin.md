# A. Authentication, shell, dashboard and administration (Parish Portal)

Read-only legacy inventory for the migration. Scope: sign-in and session, the application shell (sidebar, header), the dashboard and the administration pages of the old parish app.

> Every statement comes from a file that was read or a read-only query that was run. What could not be established is listed in section 10.

Abbreviations:
- **FE** = `D:\Project\CHMS_SRC\Frontend\optionc-parish\src`
- **BE** = `D:\Project\CHMS_SRC\Backend\OptionC_CHMS`
- **DB** = legacy database `optionccom_chms`, read with read-only `OBJECT_DEFINITION` and `SELECT` queries

No secret value is reproduced in this file. Where the legacy code hard-codes one, only its location is given.

---

## 0. Cross-cutting facts

### 0.1 Users, roles and the parish of a user

- **One user table:** `dbo.UserDetails`. The parish of a user is the single column **`UserDetails.ParishId`**. There is no user-to-parish cross table in the sign-in path, so **a user belongs to exactly one parish**; the login answer carries one `parishId` and no parish list. No parish switch exists in the header (`FE\layout\partials\header\index.jsx:146-168` renders only role switch, dark mode, notifications, profile).
- **Primary role:** `UserDetails.CHMSRoleId`. **Additional roles:** `dbo.UserRoleXref(UserRoleID identity, UserID, RoleID)`; the login answer lists them as `objuserRoles` (`id`, `value`) and the header shows the role switch only when there is more than one (`header\index.jsx:147`).
- **`dbo.Roles`** (columns `RoleId int`, `RoleName varchar(50)`, `TypeId int`, `DioId int`, `ParishId int`, `IsDelete bit`). Rows in the legacy DB:

  | RoleId | RoleName | TypeId | IsDelete |
  |---|---|---|---|
  | 1 | Admin | 0 | 0 |
  | 2 | Volunteer | 2 | 1 |
  | 3 | Event Manager | 2 | 1 |
  | 4 | Bishop | 1 | 0 |
  | 5 | Vicar General | 1 | 0 |
  | 6 | Pastor | 0 | 0 |
  | 7 | Staff | 0 | 0 |
  | 8 | Religious Men | 0 | 0 |
  | 9 | Religious Women | 0 | 0 |
  | 10 | Member | 2 | 0 |
  | 11 | Associate Pastor | 0 | 0 |
  | 12 | Assistant Pastor | 0 | 0 |
  | 15-22 | Director, President, Vice President, Coordinator, Secretary, Asst.Secretary, Tresurer, Member | 3 | 0 |
  | 23 | Diocese Admin | 1 | 1 |

  `TypeId`: 0 = built-in parish/diocese staff roles, 1 = diocese roles, 2 = parish roles (custom parish roles are inserted with `TypeId = 2` and the parish id, see User Role), 3 = ministry positions. All `DioId` and `ParishId` values of the seeded rows are 0.
- **Which roles may sign in to the parish portal: there is no role filter.** `Parish.UserAuthentication` accepts any user whose row passes the flag test below, whatever `CHMSRoleId` is. In practice the menu decides: a role with no `Parish.ModuleRights` rows for the user's parish gets a login answer with status 200 but **no menu result set** (the last `SELECT` sits inside `IF EXISTS(... ModuleRights WHERE RoleId = primary role)`), and the repository then throws on `ReadSingleAsync<string>()` (`BE\CHMS.Repository\Repository\UserRepository.cs:63`), which is swallowed and returns an object with `StatusCode 200` and no menu. The roles that own rights rows are **1, 6, 7, 8, 9, 10, 11, 12** (counts in 3.2).
- **Account flags tested at sign-in** (all on `dbo.UserDetails`): `IsActive = 1`, `PortalAccess = 1`, `IsDisableAccount = 0`, `IsDeleted = 0`, `ParishId IS NOT NULL`, and the parish row (`dbo.ParishDetails`) not deleted. `IsLockedout = 1` gives the "locked" answer.

### 0.2 Passwords

- Stored in `UserDetails.Password` with `dbo.EncryptUserPassword` and compared with `dbo.DecryptUserPassword(Password) = @Password` (case-sensitive collation). **Reversible encryption**, pass-phrase inside the function body (not reproduced).
- Change: `Parish.UpdatePassword` (see 1.6). Reset by mail: see 1.5.
- Client rule for a new password (reset and change): at least 8 characters, one digit, one lower-case, one upper-case, one special character, no white space (`FE\pages\auth\ResetPassword.jsx:21-28`); the hint text on the page does not mention the upper-case letter (`:47-51`). The server has **no** password rule.

### 0.3 Token and browser storage

- **JWT** issued by `UserAuthenticationController` (HS256, key from `JWTSetting:SecurityKey`): claims `Name`, `Role` (= primary role id), `Email`; **lifetime 1 day**; no issuer, no audience, no user id, no parish id (`BE\CHMS.API\Authentication\UserAuthenticationController.cs:79-92`). `Program.cs:57-64` validates signing key only (`ValidateIssuer = false`, `ValidateAudience = false`). No refresh token.
- `Program.cs` calls `app.UseAuthorization()` (`:159`) and never `app.UseAuthentication()` (search count 0). The project targets `net10.0`, where the authentication middleware is added automatically when authentication services are registered; whether `[Authorize]` really rejects a request without a token was **not determined** (not run).
- There is **no fallback authorization policy**: a controller without `[Authorize]` is anonymous. See 0.5.
- **localStorage keys** (all values AES-encrypted with CryptoJS and a key hard-coded in the bundle, `FE\constant\Common.jsx:4` and again `FE\configs\AxiosInstance.jsx:17`; the encryption is therefore decorative):

  | Key | Content | Written | Read |
  |---|---|---|---|
  | `parishUserDetail` | `objUserDetail` (userId, name, email, primaryRoleID, parishId, parishName, parishAddress, imagePath, parishLogoPath, baseURLParishLogo, vicariateID, dioceseID, parishPastorId, parishPastorName, printedByName, notificationCount, token) | `SetUserDetails` (`Common.jsx:105-110`) | `GetUserList` (`Common.jsx:19-27`), header, profile menu, almost every page |
  | `userMenudata` | SSO "domain" list returned by the SSO site (other products the user may open); empty on a password sign-in | `Common.jsx:112-117` | `GetUserMenu`, profile menu |
  | `parishUserRoles` | `objuserRoles` (id, value) | `Common.jsx:120-125` | `GetUserRoles`, header role switch |
  | `parishToken` | the JWT | `Common.jsx:128-135` | `AuthToken`, `AxiosInstance.jsx:14`, `PrivateRoutes.jsx:10`, `Layout.jsx:23`, `login.jsx:25` |
  | `parishMenuList` | `objModuleFeature` (sidebar tree) | `Common.jsx:138-143` | `GetMenuList`, sidebar |
  | `parishUserProfie` | `imagePath` | `Common.jsx:146-151` | `UserProfie`, header avatar |
  | `parishUserMenuRights` | `objUserRight` (moduleName, routingUrl of every feature with AccessRight 1) | `Common.jsx:154-159` | `GetUserMenuRights`, `PrivateRoutes.jsx:12-19` |
  | `parishisAuth` | `true` | `Common.jsx:162-167` | `IsAuth` |
  | `UserDetail` | `objUserDetail` of the switched role | `SwitchUserLogin.jsx:59-67` | **never read** by the parish app (dead write; the key name is the diocese-style name) |
  | `Token` | - | - | removed on HTTP 403 (`AxiosInstance.jsx:70`); the real key is `parishToken`, so a 403 clears nothing |

  All `Get*` constants are evaluated **once at module load**, which is why `SetUserDetails` ends with a full page load to `/dashboard` (`Common.jsx:169-172`).
- **Cookies:** `CHMS_SECURE = CHMS` on the configured domain after a password sign-in (`login-form.jsx:34`); `OPTIONC_SECURE` is the SSO session cookie read by `SSOAutoLogin` and `SessionTimeout`.
- **Sign-out** = `localStorage.clear()` (`AuthReducer.js:28-32`), then `/` or, when `IsProduction`, the SSO site's `ssologout`. No server call; the JWT stays valid until it expires.
- **Axios** (`AxiosInstance.jsx`): `Authorization: Bearer` on every request, including the absolute EDV URL; the response interceptor unwraps `response.data`; no response -> toast "Network Error"; 401 -> toast with the status text, no redirect to sign-in; 403 -> removes the wrong key and **resolves with `undefined`**; base URL in `public/wwwroot/configs/Config.jsx`.

### 0.4 Menu and rights data

- **`Parish.ModuleFeatures`** (`FeatureID identity`, `Module varchar(50)`, `ParentId`, `SubModule varchar(50)`, `Activity`, `MenuCode`, `RoutingUrl varchar(50)`, `DisplayOrder`, `HasSubModule`, `ShowinUserRight`, `ItemDescription`, `Icon`, `isDelete`). `HasSubModule`: 0 = section label (header row), 1 = top-level entry (a link, or a parent when `RoutingUrl = '#'`), 2 = child entry (its `ParentId` is the parent feature).
- **`Parish.ModuleRights`** (`RightsID identity`, `FeatureID`, `RoleID`, `UserID`, `AccessRight`, `ParentId`, `ParishId` nullable): one row per feature x role x parish. `AccessRight` 1 = Read/Write, 2 = Read Only, 0 = Deny.
- Objects that touch `Parish.ModuleRights`: `Parish.UserAuthentication`, `dbo.FetchRoleBaseMenus`, `Parish.FetchAccessRights`, `Parish.ManageUserRights`, `dbo.SaveUserRole`, `dbo.DeleteUserRole`, `Parish.DeleteSupportData`, `Diocese.SaveParishDetails`, `acutis.SaveParishSetupDetails`, `acutis.ManageUserRights` (from `sys.sql_expression_dependencies`). The defaults of a new parish are written by the diocese / Acutis parish-creation procedures from template rows with `ParishId = 0` (rule in 3.2).
- Features of this area (FeatureID, name, route): 1 Dashboard `dashboard`; 2 Administration (label); 3 New Registrations `registers`; 16 User Rights `user-rights`; 64 General (label); 65 General Settings `general-settings`; 66 Data Acquisition `data-acquisition`; 22 Community Impact (Giving) `donation`; 23 Event `event`; 24 Volunteer `volunteer`; 99 E-Forms `formcard` (child of 17 Communication). **No feature row exists for** `user-role`, `user-profile`, `change-password`, `notifications`, `admin-landing-page` and the dashboard view routes.
- Features hidden from every menu by a hard-coded list in both menu procedures: `45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 85` (Accounting block, "not yet developed").
- The whole table has 106 rows; the complete list (FeatureID, Module, SubModule, ParentId, HasSubModule, RoutingUrl, MenuCode, DisplayOrder) is in section 6.1.

### 0.5 Server-side protection of the controllers of this area

| Controller | Attribute | Effect |
|---|---|---|
| `UserAuthenticationController` (`BE\CHMS.API\Authentication\UserAuthenticationController.cs:31`) | `[AllowAnonymous]` | expected for sign-in, but it also covers `GetRoleBaseMenu` (role switch) |
| `ProfileController` (`Areas\Profile\ProfileController.cs:18`) | `[Authorize]`; `ChangeUserPasswordById` is `[AllowAnonymous]` (`:43`) | anyone can set the password of any user id (see 1.5) |
| `UserProfileController` (`Areas\UserManagement\UserProfileController.cs:29`) | `[Authorize]` | token required |
| `DioceseDataAcquisitionController` (`:16`) | `[Authorize]` | token required |
| `ParishSettingController` (`Areas\Parish\Settings\ParishSettingController.cs:21`) | `[AllowAnonymous]` | settings of any parish readable and writable without a token |
| `CommonController`, `UserRightsController`, `UserRoleController`, `ParishDashboardController`, `UserManagementController`, `SupportDataController`, `BulkUpdateController`, `RegistrationController`, `ExternalAPIController` | none | anonymous (no fallback policy) |
| `ErrorLogController` (MVC, route `ErrorLog/{*path}`, `Program.cs:154-156`) | none | anonymous browsing and deleting of the server error-log folder; `path` is concatenated to the folder without normalisation (`Controllers\ErrorLogController.cs:18-19`), so `..` segments reach other files |

No endpoint of this area derives the user, the role or the parish from the token: **every `UserId`, `RoleId` and `ParishId` comes from the request.**

---

## 1. Sign-in and session

### 1.1 Sign-in page

- **Route** `/` (`FE\appRoutes\AppRouting\AppRouting.jsx:266-273`): `Login` when `IsProduction` is false, else `SSOLoginAuth` (which only sets `window.location.href = SSOURL`, `FE\pages\auth\SSOLoginAuth.jsx:8`). `IsProduction` is a constant of `public/wwwroot/configs/Config.jsx:23`. No FeatureID. Public.
- **Component** `FE\pages\auth\login.jsx` + `FE\pages\auth\common\login-form.jsx`. Title "Catholic Manager"; document title "Catholic Manager - Login".
- **Fields**

  | Field | Control | Required | Limit | Messages |
  |---|---|---|---|---|
  | Email (`txtUserName`) | text, autocomplete username | yes | 100 | "This field is required", "Please enter a valid email address." |
  | Password (`txtPassword`) | password with show/hide | yes | 40 | "This field is required" |

- **Buttons / links:** "Sign in" (disabled while loading); "Register" -> `/registeration-form`; "Forgot Password" toggles the forgot-password form; "Return to Sign in".
- **API:** `POST UserAuthentication/AuthenticateAsync` body `{ userName, password }` (`FE\redux\auth\action\AuthAction.js:8-23`).
- **On success** (`statusCode 200` and a token): sets cookie `CHMS_SECURE`, calls `SetUserDetails` (0.3), full reload to `/dashboard`. Otherwise an error toast with the API `statusMessage`.
- A signed-in user who opens `/` still sees the sign-in form (the redirect is commented out, `login.jsx:58-60`).

**Backend chain.** `UserAuthenticationController.AuthenticateAsync` (anonymous, `:62-106`) -> `UserService.AuthenticateUserAsync` (`BE\CHMS.Service\Services\UserService.cs:41-94`) -> `UserRepository.AuthenticateUserAsync` (`UserRepository.cs:40-77`) -> **`[Parish].[UserAuthentication]`** (`QueryMultiple`).

`UserCredentialDTO` (`BE\CHMS.Models\Input\UserCredentialDTO.cs:10-18`): `UserName`, `Password`, `LoginTransferID`, `TransferSSOToken`, `OrgId`, `Role`. **All six are bound from the request body of the public endpoint** and five are passed to the procedure (`@Email`, `@Password`, `@LoginTransferID`, `@TransferSSOToken`, `@Role`).

**Procedure `Parish.UserAuthentication`** (`READ UNCOMMITTED`):
1. `@TransferSSOToken <> ''`: loads `@Email` and the **decrypted password** of `UserDetails WHERE UserId = @TransferSSOToken`. The parameter is a plain user id.
2. `@LoginTransferID <> ''`: deletes the `acutis.LoginTransfer` row with that id (one-time ticket, `OUTPUT DELETED.UserID`) and loads e-mail and decrypted password of that user.
3. E-mail check (case-sensitive collation, joined to a non-deleted parish, flags of 0.1) else **-91**.
4. Lock check (`IsLockedout = 0`) else **-94**.
5. Password check (`DecryptUserPassword(Password) = @Password`, case-sensitive) else **-92**.
6. Success, result sets in this order:
   1. `200`
   2. roles of the user: `dbo.Roles` joined to `dbo.UserRoleXref` -> `id`, `value`
   3. user row: `UserID`, `Name` = "LastName FirstName", `Email`, `PrimaryRoleID` = `@Role` when `@Role > 0` else `CHMSRoleId`, `ParishId`, `ParishName`, `PrintedByName`, `ParishAddress` (built from `RAAddressLine1/2`, `RACity`, state, country), `ImagePath` (default `defaultUserprofile.png`), `ParishLogoPath` (`ParishDetails.UniqueFileName`), `VicariateId`, `ParishPastorName`, `DioceseId`, `ParishPastorId`, `NotificationCount` (unread, not deleted rows of `Parish.Notifications` for the user)
   4. `objUserRight`: `ModuleName`, `RoutingUrl` of every feature with `AccessRight = 1` for the role, `RoutingUrl <> '#'`. **Not filtered by parish** and Read Only (2) is excluded.
   5. menu XML (`FOR XML PATH('ModuleFeature'), ROOT('ModuleFeatures')`): top rows `HasSubModule IN (0,1)` with `AccessRight IN (1,2)` for the role **and the user's parish**, each with its children (`HasSubModule = 2`, same filter), ordered by `DisplayOrder`, minus the hidden list of 0.4. Element names: `Title`, `IsOpen`, `MenuId`, `FeatureID`, `link`, `IsHeadr`, `Icon`, `child/ModuleFeatureChild(MenuId, FeatureID, ChildTitle, ChildLink)`. Returned only when the **primary** role has at least one rights row.

**Service mapping** (`UserService.cs:54-87`): 200 with an e-mail -> `Success`; -92 -> `PasswordIncorrect`; -94 -> `AccountLocked`; -91 and everything else -> `UserNameNotExists`. Texts (`BE\CHMS.Framework\MessageCatalog.cs:266-281`): "Success", "Username is invalid", "Password is invalid", "Account is locked". The status code returned to the client is 204 (`NoRecordFound`) for a wrong user name **and** a wrong password, and -94 for a locked account. The service also reads the parish logo file `wwwroot/Parish/{ParishId}/Profile/{file}` and returns it as base64 in `baseURLParishLogo` (`:49-53`).

**Answer** (`resultData`): `objUserDetail`, `objuserRoles`, `objUserRight`, `objModuleFeature`, plus the token in `objUserDetail.token`. The `UserDetail` model has a `Password` property (`UserCredentialResult.cs:32`); the procedure does not select it, so it is returned as null.

**Defects and security holes**
- **S-1 Password-less sign-in as any user.** `POST UserAuthentication/AuthenticateAsync` with `{ "transferSSOToken": "<any user id>" }` makes the procedure load that user's own e-mail and decrypted password and then "verify" them against themselves; a full session and token are returned. `UserRepository.cs:52`, procedure step 1. The value was meant to be set only by `CHMSAutoLogin` after the SSO call (`UserAuthenticationController.cs:306`).
- **S-2 Role chosen by the client.** `Role` in the same body becomes `PrimaryRoleID`, the `Role` claim of the token, and the role of the menu and rights result sets; the procedure never checks that the user holds it (`UserRepository.cs:53`; procedure `CASE WHEN @Role > 0 THEN @Role`).
- **S-3** `objUserRight` ignores the parish and Read Only rows, while the menu uses the parish: the two can disagree (a Read Only page is in the menu but `PrivateRoutes` would refuse it if it were wrapped).
- **D-1** A user whose primary role has no rights rows gets status 200, a token, and an exception while reading the menu (swallowed): signed in with an empty sidebar.
- **D-2** `IF EXISTS(... ModuleRights WHERE RoleId = primary role)` ignores `@Role` and the parish.
- **D-3** E-mail is compared case-sensitively in step 3 and case-insensitively afterwards; `@UserId` is `TOP 1` by e-mail: duplicate e-mails in different parishes resolve to an arbitrary row, and `SET @ParishID = (SELECT ParishId ... WHERE Email = @Email)` raises "subquery returned more than 1 value" in that case.
- **D-4** User enumeration: different answers for unknown e-mail, wrong password and locked account. No failed-attempt counter exists; `IsLockedout` is only set by an administrator.
- **D-5** `catch` in the controller returns **401** for any exception (`:100-104`), the client then shows the HTTP status text.
- **D-6** Name order differs: "LastName FirstName" at sign-in, "FirstName LastName" after a role switch (`dbo.FetchRoleBaseMenus`).

### 1.2 Route guard (`PrivateRoutes`), No Access and 404

- `FE\appRoutes\privateroutes\PrivateRoutes.jsx`: signed in = `parishToken` exists in localStorage (no expiry check). With `menu="layout"` everything passes; otherwise the route must be in `parishUserMenuRights` (`routingUrl == menu`), else redirect to `/noaccess`; not signed in -> `/`.
- **Only two routes are wrapped:** the layout (`menu="layout"`) and `dashboard` (`AppRouting.jsx:289-304`). **Every other page is reachable by URL by any signed-in user**, whatever the rights.
- `/noaccess` has no route of its own; it falls into `path="*"` -> `FE\pages\NoAccess.jsx`, which shows "Page not found" and a "Go to homepage" link to `/dashboard` (`NoAccess.jsx:9-22`). A user without the Dashboard right is therefore sent in a loop between the message and `/dashboard`.
- `/404` -> `FE\pages\404.jsx` (public route, `AppRouting.jsx:814-821`); nothing navigates to it (search: only the route and the registration landing page import the component).
- **Page-level rights:** `Navmenu.jsx:83-99` (and `MobileMenu.jsx:74-90`) call `GET UserRights/GetAccessRights` (`roleID`, `featureId`, `ParishId`) on every navigation for the feature whose link equals the current path; pages read the result through `useMenuDetails` and disable buttons when the value is 2. See 2.3.

### 1.3 Role switch (header)

- `FE\layout\partials\header\Tools\SwitchUserLogin.jsx`: a select filled with `objuserRoles`, shown when the user has more than one role and the width is at least `md`. Initial value = `primaryRoleID`.
- On mount and on every change: `POST UserAuthentication/GetRoleBaseMenu` body `{ userId, userRole }`, then `navigate("/dashboard")` (`:38-55`). The answer goes to `login.SwitchUserRoles` (redux only) and its `objUserDetail` is written to the unused localStorage key `UserDetail` (`:59-67`).
- Sidebar and rights lookups prefer `SwitchUserRoles` (`sidebar\index.jsx:67-73`, `Navmenu.jsx:76-81`).
- **Backend:** `UserAuthenticationController.FetchRoleBaseMenus` (anonymous, `:240-245`) -> `UserService.FetchRoleBaseMenus` -> `UserRepository.FetchRoleBaseMenus` (`:210-238`) -> **`[dbo].[FetchRoleBaseMenus]`** (`@UserRoleID`, `@UserId`): the same menu XML for that role and the user's parish, then one user row with `PrimaryRoleID = @UserRoleID`.
- **Defects:** (a) **no new token**: the JWT keeps the first role; (b) the procedure does not check that the user holds the role, and the endpoint is anonymous: any caller reads the menu of any role of any user's parish, plus the user's name, e-mail and parish; (c) `@UserId` is sent as `DbType.Int16` (`UserRepository.cs:220`): user ids above 32767 overflow; (d) the switch is lost on a page reload (redux only; `parishMenuList`, `parishUserDetail` and `parishUserMenuRights` keep the first role), so after F5 the sidebar returns to the sign-in role while the select... also returns to `primaryRoleID`; (e) the effect runs on first render too, so every page load calls the endpoint and navigates to `/dashboard` for a multi-role user - a deep link or reload always lands on the dashboard.

### 1.4 Hand-over flows (to be deferred)

| Flow | Route / trigger | What happens |
|---|---|---|
| **SSO entry** | `/` in production -> `SSOLoginAuth` | browser goes to the SSO site (`SSOURL`) |
| **SSO return** | `/chms?OrgId=&Role=` -> `FE\pages\auth\SSOAutoLogin.jsx` | removes then re-reads cookie `OPTIONC_SECURE` (`:37-39`, the remove runs first, so the value sent depends on the cookie being non-removable from script), `POST UserAuthentication/CHMSAutoLogin` `{ OrgId, TransferSSOToken, Role }`; on 200 calls the SSO site `GET api/ExternalAPI/GetDomainByAccessToken?token=` (list of the user's other products -> `userMenudata`), then `SetUserDetails` |
| `CHMSAutoLogin` (server) | `UserAuthenticationController.cs:255-353`, anonymous | reads the session from the distributed SQL cache (`SSOConnString`, table `dbo.session`) by the cookie value, posts `Token`, client id and a **client key hard-coded in the source** (`:289-290`), `EOrgId`, `RoleId` to `{SSOOptionCBaseURL}api/ExternalAPI/UserAuthenticationV1`, takes `userId` and `role` from the answer, puts the user id in `TransferSSOToken` and calls the same `AuthenticateUserAsync` (procedure step 1), then issues the JWT |
| **Acutis hand-over** | `/auto-login?TransferId=` -> `FE\pages\auth\AutoLogin.jsx` | `POST UserAuthentication/AuthenticateAsync` `{ loginTransferID }`; procedure step 2 consumes the one-time row of `acutis.LoginTransfer` (`LoginTransferID uniqueidentifier`, `UserID`, `DestinationUrl`, `InsertedDateTime`, `ImpersonatingUserID`, `LoginMode`). No age check on `InsertedDateTime`. The row is inserted by `acutis.InsertLoginTransfer` / `dbo.InsertLoginTransfer` (Acutis portal "sign in as"); 1,370 rows are still in the table (tickets never used are never purged) |
| **EDV / EcoSystem** | menu entries `donation` (22), `event` (23), `volunteer` (24) and route `eforms` -> `FE\pages\auth\EcoSystemAutoLogin.jsx` | `GET {EDVURLAPI}chms-get-access-token?UserName=&OrgId=&UserId=&Type=&IsSSOEnabled=` with the CHMS bearer token (Type 1 donation, 2 volunteer, 3 event, 0 e-forms); on 200 opens `{EDVURL}edv-autoauth?LoginTranferId=` in a new tab and goes back; else shows the returned message with "Please contact the administration for assistance." |
| **eForms** | route `eforms` | same call, then `{eFormURL}eForm-Login?LoginTransferID=${EdvAuthData}`: the **whole object** is interpolated (`EcoSystemAutoLogin.jsx:38`), giving `[object Object]`: broken. The menu row 99 E-Forms points to `formcard`, which has no route (falls to No Access) |
| **EDV sign-out** | `/signout` -> `FE\pages\auth\EDVSignOut.jsx` | clears localStorage, goes to `/` or the SSO `ssologout` |
| **Other products** | profile menu | each `userMenudata` item (except the current parish/role, PreferenceId 6) -> `{SSOURL}Navigate?paramaters={domainURL}` (`Profile.jsx:91-101,141`) |
| **Session timeout** | `FE\pages\auth\SessionTimeout .jsx` (file name has a space) | every second: if cookie `OPTIONC_SECURE` is missing on a private page, modal "Your Session Expired!" / "Sign In Again" -> SSO logout. Mounted in `FE\App.jsx:9` only when `IsProduction` |
| **External API** | `ExternalAPIController` (anonymous), not called by the parish app | `GET ExternalAPI/GetParishList` (`dbo.GetParishList` ActionId 1: active main parishes), `GET ExternalAPI/GetParishDetailsByid` (ActionId 2: address, mobile, e-mail of one parish), `POST ExternalAPI/UpdateEdvStatusAndImportUser` `{ OrgId, IsDMSAccess, IsVMSAccess, IsEMSAccess, IsUpdate }` -> `dbo.UpdateEdvStatusAndImportUser`: updates the parish flags and, with a **cursor** over the parish's users, inserts / updates users, donors, volunteers and event managers in the **EDV database** (`optionccom_catholicsoft`). An anonymous caller can therefore push every user of a parish into the EDV system |

Database side effects of user changes (triggers on `dbo.UserDetails` that copy users to the EDV, SSO and other databases) are documented in `Doc\Migration\DiocesePortal\Inventory\B_members.md` section 0.2 and apply to every user this portal creates or edits.

### 1.5 Forgot password and reset

- **Forgot password** (`FE\pages\auth\ForgotPassword.jsx`, inside the sign-in page): field Email (required, e-mail format, max 100), button "Send Mail". `POST UserAuthentication/SendResetEmail` `{ Email }`.
  - 200 -> dialog "An email has been sent from CHMS Catholic Manager. Please check your spam/junk folder if it does not appear in your inbox." / OK; 204 -> toast "Email does not exist"; 500 -> "Try Again".
  - **Backend** `UserService.SendResetEmailAsync` (`UserService.cs:241-299`): `Parish.CheckValidUserEmail` (`@Email`, `@IsFromDiocese`; active, not deleted, parish not deleted; **does not test `PortalAccess`, `IsDisableAccount` or `IsLockedout`**) -> link `{CHMSBaseURL}?UserID={encrypted id}&Time={encrypted now + 1 hour}` (`CommonMethods.EncryptValue`) -> mail template id 1 from `Parish.GetUserMailContent` (`{0}` name, `{1}` link; subject formatted with the date) -> `SMPTService.SendMail`. `ResetEmailDTO.Email` is limited to 50 on the server (`UserCredentialDTO.cs:23`) but 100 in the form.
- **Reset** (`login.jsx:48-56`, `ResetPassword.jsx`): the page reads `?UserID=&Time=`, `POST UserAuthentication/CheckMailLink` `{ UserId, DateTime }` -> `UserService.SendMailLinkAsync` decrypts both, compares the time with now and returns the **clear user id** as `resultData`. Status 500 -> toast "Mail Link expired".
  - Form: New Password, Confirm Password (rule of 0.2, max 40; "Password does not meet requirements.", "Passwords must match"), button "Update Password".
  - `POST Profile/ChangeUserPasswordById` `{ UserId, Password, CurentPassword: "", ActionId: 1 }` -> `Parish.UpdatePassword` with `@ActionId = 1`: sets the password of the active user **without any proof** (no token, no current password). Success toast "Password Changed Successfully".
- **Security holes:** **S-4** `Profile/ChangeUserPasswordById` is `[AllowAnonymous]` and `ActionId = 1` needs only a user id: anyone can set anyone's password. **S-5** the reset link is not stored, not single-use, and its only protection is the reversible `EncryptValue`; the reset itself does not even need the link (S-4). **S-6** user enumeration through "Email does not exist".
- `FE\pages\auth\common\forgot-pass.jsx`, `lock.jsx`, `social.jsx`: template leftovers, never imported. `common\store.js` is imported by `redux\rootReducer.js:2` as the `auth` slice (template slice; no page of this area reads it).

### 1.6 My profile and change password

**Profile** (route `user-profile`, no FeatureID, profile menu "Profile") -> `FE\pages\auth\userProfile\Profile.jsx`. Any signed-in user.
- **Left card:** photo with an upload button (accepts `.jpg`, `.jpeg`, `.png`, at most 1024 KB: "Image size is too large(select image less than or equal to 1024 KB)", "Please choose only .jpg, .jpeg, .png file formats"), and three figures **Donation, Event, Award that are constants of the procedure** (`100`, `10`, `2` in `dbo.GetUserProfile`).
- **Basic Information** (read only): name, role, date of birth, e-mail.
- **Contact Details** (read only, with an edit dialog "Contact Details"):

  | Field | Rule |
  |---|---|
  | Mailing: Address Line 1 | required, max 100 |
  | Address Line 2 | max 100 |
  | City | required, max 50 |
  | State (by country), Country | required, selects from `Common/GetStateDetailsById`, `Common/GetCountryDetails` |
  | Zip Code | required, pattern, max 9 |
  | Mobile | required, mask `(999) 999-9999`, "Please enter minimum 10 digits" |
  | Same as Mailing Address | checkbox; when off the same five physical address fields are required |

  Save -> `POST Profile/UpdateUserProfile` -> `dbo.UpdateUserProfile` `@ActionId = 0` (when "same" is ticked the mailing values are copied to the physical columns). Toasts "Updated Successfully" / "Update Failed".
- **Change Password** card: Current Password, New Password, Confirm Password (max 40; rule of 0.2; "Passwords do not match."; client check "Current password and new password cannot be same"); button "Change Password" -> `POST Profile/ChangeUserPasswordById` `{ UserId, Password, CurentPassword, ActionId: 0 }`. Toasts "Password Changed Successfully" / "Incorrect Current password".
- **APIs:** `GET Profile/GetUserProfile?UserId=` -> `dbo.GetUserProfile` (one row, no parish filter: any user id can be read with a token); `POST Profile/UpdateUserImage?UserId=` (multipart `imageFile`) -> file written to `wwwroot/Attachments/profile/{clientName}_{UserId}_{timestamp}{ext}` then `dbo.UpdateUserProfile` `@ActionId = 1` (`UniqueFileName`). The server checks neither type nor size, keeps the client file name in the path, and saves to the public static folder (`ProfileController.cs:77-111`); the header avatar and every "pastor / member image" of the dashboard read that folder.
- **Procedure `Parish.UpdatePassword`:** `@ActionId = 1` -> set without check (reset flow, S-4); otherwise the decrypted current password must match -> 200, mismatch -> -99 (the service turns it into `PasswordIncorrect`), else 500.

**Change password page** (route `change-password`) -> `FE\pages\auth\userProfile\change-password.jsx`: the same form as a page ("Curent Password", max 50; messages "Current password is required", "Password is Required", "Please confirm new password", "Passwords must match"; button "Update"; toasts "Password changed successfully" / "Current password not exist"). **No link leads to it** (search of the source finds only the route). Duplicate of the profile card: drop.

### 1.7 Online registration (public, anonymous)

- **Route** `registeration-form` -> `FE\pages\auth\register.jsx`. Without `?parish=`: header, card "Registration" with `regform\Reg-form.jsx` (choose **Diocese** then **Parish**, then the parish details and the two registration types), link "Already registered? Sign In". With `?parish={encrypted id}` (the link shown in General Settings): `registerlanding\RegistrationLandingPage.jsx` (parish landing page: banner, pastor, address, registration type choice; falls back to the 404 page when the parish is not found).
- **Family registration** (`regform\partials\RegisterFamilyandMember.jsx`, stepper): Family Name (required, max 100), Home Phone (Family) (max 10), E-Mail (Family) (required, max 100), Base Community (select), Head of Family (required, chosen among the members added), mailing address (Address 1 required max 100, Address 2, City required max 50, State, Zip Code required max 9, Country), "Same as Mailing Address", physical address; members are added in the dialog `AddMember.jsx` ("Add Member" / "Edit Member") with the member fields below; final "Are you sure to submit this record?".
  Messages: "Saved successfully", "Email already exist" (-99), "Family Name already exist" (-97), "Please fill in the required fields".
- **Member registration** (`regform\partials\RegisterMember.jsx`): Prefix*, First Name* (100), Middle Name (100), Last Name* (100), Date of Birth*, Gender* (Male 0 / Female 1), Hispanic (Yes / No), Ethnicity*, Relationship*, Mobile Number* (10), Blood Group*, Marital Status, Email* (100), Study Level, Program (by study level), Occupation, Annual Income (7), physical address, "Same as Physical Address", mailing address. Messages: "Member registered successfully", "Email already exist" (-99).
- **API** (`RegistrationController`, no attribute = anonymous, which is required here):

  | Endpoint | Verb | Procedure | Use |
  |---|---|---|---|
  | `Registration/GetRegistrationData?ParishId=&StudyLevel=` | GET | `Parish.GetRegistrationData` ActionId 1 | lookups: blood groups, ethnicity, relationship types, prefixes, dioceses, study levels, programs, occupations (parish rows + rows with `ParishId = 0`) |
  | `Registration/GetParishListByDiocese?DioceseId=` | GET | `Parish.GetRegistrationData` (parish list branch) | parishes of a diocese |
  | `Registration/GetParishDetails?ParishId=&IsfromLink=` | GET | `Parish.GetRegisterParishDetails` | parish card incl. pastor name, **pastor e-mail and mobile**; `IsfromLink` = the id is decrypted with `CommonMethods.DecryptValue` |
  | `Registration/RegisterFamily` | POST | `Parish.FamilyRegistration` | insert / update `Parish.TempFamiliesRegistration`; duplicate family name -> -97, duplicate e-mail -> -99 (checked against approved / rejected registrations and `Parish.Families`) |
  | `Registration/RegisterMember` | POST | `Parish.ManageRegistration` ActionId 1 | insert / update `Parish.TempMemberRegistration`; e-mail must be unused in pending registrations and in `dbo.UserDetails` else -99 |
  | `Registration/GetRegisteredMember?FamilyId=` | GET | `Parish.ManageRegistration` ActionId 2 | members of the draft family |
  | `Registration/GetRegisteredMemberById?UserId=` | GET | `Parish.ManageRegistration` ActionId 3 | one draft member |
  | `Registration/SubmitRegistration` | POST | `Parish.ManageRegistration` ActionId 4 | `Status = 1` (submitted) on the family and its members |

- **Status of a registration** (`TempFamiliesRegistration.Status` / `TempMemberRegistration.Status`): 0 draft, 1 submitted (waiting), 2 approved, 3 rejected. Rows: 12 families, 46 members in the legacy DB.
- **Defects / holes:** the read endpoints take sequential ids without any ownership check, so the personal data of every pending registration (`GetRegisteredMember`, `GetRegisteredMemberById`, and the staff endpoints of 3.5) is readable anonymously; no captcha or rate limit on a public write; `GetRegistrationData` uses `SELECT ..., *` on `Program`; the public page honours no "registration link enabled" flag on the server (`ParishDetails.MemberRegistration` is only read by the settings page) **(server check not found in `Parish.GetRegisterParishDetails`; whether the landing page hides the form was not determined)**.

---

## 2. Shell

### 2.1 Layout, sidebar, header

- `FE\layout\Layout.jsx`: header, sidebar (vertical menu, width above `xl`), mobile menu, theme settings panel, footer ("Copyright (c) {year} OptionC Church Management System, All rights Reserved"), mobile footer. The "not signed in" redirect inside the layout is commented out (`:42-45`); `PrivateRoutes` does it.
- **Sidebar** (`sidebar\index.jsx`, `Navmenu.jsx`): menu = `SwitchUserRoles.objModuleFeature`, else `userdata.objModuleFeature`, else `parishMenuList`. An item with `isHeadr = 1` and no child is a section label; an item without children is a link (`link`); an item with children is a collapsible parent (`childlink`, `childtitle`). Icons are CSS class names from `ModuleFeatures.Icon`. Logo text "Catholic Manager", link to `/dashboard`. Document title = "Catholic Manager | {Route Words}".
- **Header** (`header\index.jsx`): parish name (from `parishUserDetail.parishName`, "No parish name" when empty), role switch (1.3), dark-mode switch, notifications bell, profile menu. `Message` and `SearchModal` are **not rendered** (commented out, `:121,157`): dead, with hard-coded demo data (`constant/data.js`).
- **Notifications bell** (`Tools\Notification.jsx`): `GET ParishDashboard/GetParishNotification?UserId=`; badge = `objNotificationCount.notificationCount`; list = `top5NotificationsList` (title, content rendered as HTML, requestedUserName, notificationDate); "View all" -> `/notifications`; clicking an item opens `ShowNotification`. Loaded once per page load (no polling).
- **Profile menu** (`Tools\Profile.jsx`): avatar from `GET Profile/GetUserProfile` (`{api}/Attachments/profile/{image}`), user name; entries: the SSO products, "Profile" -> `/user-profile`, **"Lock Screen" -> `/admin-landing-page`** (label and target do not match), "Sign out".
- Theme tools under `layout\partials\settings` (skin, menu layout, RTL, footer type, content width, semi-dark): the template's settings panel, rendered by `Layout.jsx:67`; presentation only, no server data.
- `layout\partials\Table\*`, `layout\partials\widget\*`, `layout\partials\SelectMonth.jsx` (charts, tables, lists with demo data from `constant/data.js`): no file outside those folders imports them. Dead.
- `constant/menuItems.js` (664 lines) and `constant/data.js` (919 lines) are the template's static menu and demo data. Importers: `components/ui/Breadcrumbs.jsx`, the two `HorizentalMenu.jsx`, the two `Message.jsx` and the dead widgets; the live menu never uses them (it comes from the login answer). The breadcrumb is commented out in the layout (`Layout.jsx:81`) and the horizontal menu shows only when the theme's menu layout is set to horizontal - it would then show the **static template menu, not the user's rights**. The only live part is `mockData.treeView` of `data.js` (Data Acquisition tree, 3.4).

### 2.2 Landing page

- Route `admin-landing-page` -> `FE\pages\landing\index.jsx` (outside the layout, **not wrapped by `PrivateRoutes`**; reached from the profile menu entry "Lock Screen").
- Own header (a copy of the layout header tools under `pages\landing\partials\header`), a background image and `views\ModuleFeatures.jsx`: a **hard-coded** list of 16 tiles (Family, Members, Sacraments, Certificates, Groups & Association, Liturgy, Giving, Institute, Institution, Activities, Annual Report, Chruch Health, Events & Check-In, Accounts & Payroll, Facility Management, Blogs & Forums); **every tile links to `/dashboard`** (`ModuleFeatures.jsx:108-109`). No API call, no rights. Classification: drop (decorative, misleading label).

### 2.3 Page rights lookup

- `GET UserRights/GetAccessRights?roleID=&featureId=&ParishId=` -> `UserRightsController.GetAccessRightsById` (anonymous) -> `Parish.FetchAccessRights`.
  - Any feature: `AccessRight` of the row FeatureID + RoleID + ParishId (no row -> empty -> the hook defaults to 0).
  - `@FeatureId = 1` (Dashboard): also returns `MissionParishesAccessRight` (34), `FamiliesAccessRight` (5), `MembersAccessRight` (6), `CouncilsAccessRight` (40), `GroupsandAssociationsAccessRight` (42), `CommunitiesAccessRight` (43), `InstitutesAccessRight` (38), `InstitutionsAccessRight` (100), used by the dashboard tiles.

---

## 3. Administration pages

### 3.1 User Rights (route `user-rights`, FeatureID 16): API and procedure (the page itself is described in 3.2, after the old User Role page)

- APIs: `GET UserRights/GetRoleAndModuleAsync?Id=`, `POST UserRights/GetUserRightsAsync`, `POST UserRights/SaveUserRightsAsync`. All -> **`Parish.ManageUserRights`** by `@ActionId`:
  - **2 roles and modules:** roles = `dbo.Roles` not deleted, `(TypeId IN (0,2) AND ParishId = 0) OR ParishId = @Id`, **excluding 6 (Pastor) and 35**; modules = features with `ParentId = 0 AND HasSubModule = 1`.
  - **1 list:** every feature (or one parent and its children when `@ParentID > 0`) `LEFT JOIN` rights of `@RoleID` and `@ParishID`; **a missing row is shown as 1 (Read/Write)** (`ISNULL(MR.AccessRight, 1)`), while the menu treats a missing row as no access.
  - **3 save:** loops over the CSV lists `@FetureIds` / `@Rights` (`dbo.System_PopString`, `WHILE`) and **only updates existing rows** of FeatureID + `@UserRoleID` + `@ParishID`; the insert branch is commented out, so a right that has no row can never be granted from this page. No transaction. Returns 200.
- The Pastor role (6) cannot be edited here; its rights are whatever parish creation wrote.

### 3.2 User Role (route `user-role`, no FeatureID), the User Rights page, and the default rights

- APIs: `GET UserRole/GetUserRoleDetailsAsync?Id=&ActionId=&RoleId=&IsFromdiocese=` (returns a **JSON string** of a DataTable), `POST UserRole/SaveUserRole`, `GET UserRole/DeleteUserRole?RoleId=` (state-changing GET).
- `dbo.FetchUserRoles`: ActionId 1 = one role; ActionId 2 (parish) = roles with `TypeId = 2`, not deleted, `ParishId = @Id OR RoleId IN (2,3,10)`, with `IsReferred` = 1 for 2, 3, 10 or when a user has it as primary role (`LEFT JOIN UserDetails` + `DISTINCT`).
- `dbo.SaveUserRole` (parish branch): name unique among **all** non-deleted roles (not per parish) else -99; insert `TypeId = 2`, `ParishId`; then copies the rights rows of **role 1** into `Parish.ModuleRights` with `AccessRight = 1` for features 1 to 7 and 0 for the rest. **The copy does not set `ParishId`** (NULL) and copies role 1's rows of **every** parish, so the new role gets many NULL-parish rows that neither the menu nor the User Rights save (both filter `ParishId = @ParishID`) can ever match: **a custom parish role can never be given a menu.**
- `dbo.DeleteUserRole`: `IsDelete = 1` and deletes the role's rows of `Parish.ModuleRights`; no check that the role belongs to the caller's parish or is in use.

**Page `FE\pages\Administration\UserRole\ViewUserRole.jsx`.** Reached only by typing the URL: no `Parish.ModuleFeatures` row and no link in the live menu (`constant/menuItems.js:23` and `constant/data.js:24` mention it, both are template data, see 2.1). No rights check.
- Grid (`components/mui/Table`, client-side, export names "User Role"): Action (Edit, Delete; both disabled when `IsReferred = 1`), User Role.
- "Add User Role" opens a dialog: Role Name (required, letters only, max 25; "This field is required"); Save, Cancel. Titles "Add User Role" / " Edit User Role".
- Messages: "Saved successfully", "User Already Exists" (status -99; the wording is wrong, it is the role name), "Deleted successfully"; confirmation "Are you sure to delete this record?".
- Calls: list `ActionId 2, RoleId 0, ParishId` (the thunk maps `ParishId` to the `Id` query value); edit `ActionId 1, RoleId`; save `{ RoleId, RoleName, ParishId }`; delete `RoleId`.
- **Superseded by Data Acquisition > User Role (3.4)**, which does the same job correctly (sets the parish on the rights rows). Classification: drop.

**Page `FE\pages\Administration\UserRights\UserRights.jsx`** (route `user-rights`, FeatureID 16, menu "User Rights"). The page does not read `UserAccessRight`: a Read Only role can still save.
- Filters: **Role** (select, first role preselected; list from ActionId 2) and **Main Menu** (select, placeholder "Select All"; value 0 = all features, else the parent FeatureID).
- Table (no paging, no search, sticky header): S.No, Category (`mainModule`, filled for section labels), Main Menu (`module`), Sub-Module (`subModule`), Accessibility.
  - Section label rows (`hasSubModule = 0`): radios **Access** (1) / **Denied** (0).
  - Other rows: radios **Read/Write** (1) / **Read Only** (2) / **Denied** (0).
  - Changing a main-menu row (`isMainMenu = 1`) copies the value to every row whose `parentId` is that feature (`UserRights.jsx:82-98`).
- Button **Save** (shown when rows exist) -> `POST UserRights/SaveUserRightsAsync` `{ UserRoleID, ModuleNo, FetureIds: "1, 2, ...", Rights: "1, 0, ...", ParishId }` (two position-matched comma lists). Toasts "Saved successfully" / "Unable to save". "No data available" when empty.
- Repository (`BE\CHMS.Repository\Repository\UserRightsRepository.cs:25-125`): `IsDiocese = 0` selects `Parish.ManageUserRights`, else `Diocese.ManageUserRights`; `ModuleNo` is passed as `@ParentID`; `GetAccessRightsById` picks `Parish.FetchAccessRights` when `DioceseId = 0`.

**Defaults of a new parish.** `Diocese.SaveParishDetails` and `acutis.SaveParishSetupDetails` copy **template rows stored with `ParishId = 0`**:

| Role | Source template | AccessRight written |
|---|---|---|
| 1 Admin, 7 Staff, 6 Pastor | role 1, `ParishId = 0` | 1 for every feature |
| 10 Member, 8 Religious Men, 9 Religious Women | role 10, `ParishId = 0` | 1 for every feature of the template |
| 11 Associate Pastor, 12 Assistant Pastor | role 10, `ParishId = 0` | the template's own value |
| custom parish role (Data Acquisition) | role 1, `ParishId = 0` | 1 for features 1 to 7, else 0 |

Rows in the legacy DB (`Parish.ModuleRights`, 18,664 rows, 106 features): role 1 = 2,822 rows over 30 parish ids; 6 = 2,347 (27); 7 = 2,257 (27); 8 = 2,191 (27); 9 = 2,191 (27); 10 = 2,474 (28); 11 = 2,191 (27); 12 = 2,191 (27). **Only these eight roles have rights rows, so only they get a menu: 1, 6, 7, 8, 9, 10, 11, 12.** Roles 4 (Bishop) and 5 (Vicar General) pass the password check but get no menu. Users able to pass the flag test today, by primary role: 1 = 46, 4 = 2, 6 = 15, 7 = 28, 8 = 11, 9 = 12, 10 = 34, 11 = 3, 12 = 2. Seven users hold more than one role in `dbo.UserRoleXref` (685 rows). One e-mail address is used by more than one non-deleted user (defect D-3 is real).

### 3.3 General Settings (route `general-settings`, FeatureID 65, menu "General Settings")

- Component `FE\pages\Administration\GeneralSettings\ParishSetting.jsx` (lazy). Rights: Save is disabled when `UserAccessRight === 2` (`:531-537`).
- **Load:** `GET ParishSetting/GetParishSettingsbyIdAsync?ParishId=&UserId=` -> `Parish.GetParishSettingDetails`: (1) code formats and flags from `dbo.ParishDetails`, (2) `Parish.DashboardSettings` row of the **user**, (3) `Parish.BannerImages` of the parish. The service adds `RegisterPath` = `{CHMSBaseURL}/registeration-form?parish={EncryptValue(ParishId)}`.
- **Sections and fields**

  | Section | Field | Control | Rule |
  |---|---|---|---|
  | Prefix Settings | Automated Format / Enter Manually (`IsManual`) | radio | info text explains the format "PARXXXXX" |
  | Family, Member and Staff (only when Automated) | Family Id Prefix, Member Id Prefix, Staff Id Prefix | text | required, max 15 |
  | Sacramental Register (only when Automated) | Baptism, Eucharist, Confirmation, Matrimony, Anointing of the Sick, Bereavement Prefix | text | required, max 5 |
  | Registration Link | Enable Registration Link (`IsRegistrationLink` -> `ParishDetails.MemberRegistration`) | switch | when on, a read-only box shows the public registration URL with a Copy button |
  | Banner Images | multiple image upload | files | minimum 100 x 50 pixels ("greater"); stored under `Attachments/ParishBanner/ParishId_{id}` |

  The radio value sent as `IsManual` is **true for "Automated Format"** (`:163`, `:272-281`): the column name means the opposite of what is stored.
- **Hidden values:** `IsPastorMessage`, `IsAnnouncements`, `IsLiturgyCalendar`, `IsConnectCard`, `IsNewRegistration` (dashboard widget switches) have **no control on this page**; the form re-sends what was loaded, or `false` for a user without a `Parish.DashboardSettings` row, which then creates a row with every widget switched off.
- **Save:** `POST ParishSetting/SaveParishSettingsAsync` (multipart) -> `Parish.SaveParishSettingDetails` `@ActionId = 0`: updates the nine formats and `IsManual` on `dbo.ParishDetails`, **deletes and re-inserts** `Parish.BannerImages` (three lists split with `dbo.system_PopString` in a `WHILE`), upserts `Parish.DashboardSettings` by `UserId`, sets `MemberRegistration`. No transaction. Toasts "Saved successfully" / "Save failed". `@ActionId = 1` (`ParishSetting/SaveParishLogoAsync`) sets `ParishDetails.UniqueFileName`; not called from this page (called from the parish profile, another area).
- **Defects:** controller is `[AllowAnonymous]` (0.5): any parish's settings and banners can be overwritten without a token; `@ParishId` is `VARCHAR(max)` compared with an int column; the code formats are `VARCHAR(max)` parameters; files go to the public `wwwroot`.

### 3.4 Data Acquisition (route `data-acquisition`, FeatureID 66, menu "Data Acquisition")

- Components `FE\pages\Administration\DataAcquisition\ViewDataAcquisition.jsx` (imported through the path `@/pages/administration/...` with a lower-case folder, `AppRouting.jsx:56`: works only on a case-insensitive file system) and `AddDataAcquisition.jsx`. No rights check in the page.
- **Left panel:** tree "Data Acquisition" from `constant/data.js:870-915` (`mockData.treeView`, the only live part of that file), filtered by the user's menu (`GetMenuList` `menuId`):

  | Id | Node | Table | Shown when |
  |---|---|---|---|
  | 1 | Song Category | `Parish.SongCategory` | menu contains `lisonglibrary` |
  | 2 | User Role | `dbo.Roles` (+ `Parish.ModuleRights`) | always |
  | 3 | Study Level | `dbo.StudyLevel` | always |
  | 4 | Program | `dbo.Program` (with Education Level = study level) | always |
  | 5 | Occupation | `dbo.Occupation` | always |
  | 6 | Blogs & Forums Category | `dbo.BlogsAndForumsCategoryDetails` | menu contains the blog or forum entry |
  | 7 | Blogs & Forums Tag | `dbo.BlogsAndForumsTagDetails` | same |

  The filter compares with top-level menu items only (`GetMenuList.some(item => item.menuId === ...)`), and Song Library, Blogs and Forums are top-level or child entries depending on the row **(not verified per node)**.
- **Right panel:** grid (client-side table, export named after the node) with Edit (disabled when `isDefault`), Delete (disabled when `isReferred = 1`) and the name column; button "Add {node}".
- **Dialog** "Add {node}" / "Edit {node}": Education Level (select, required, only for Program), name (required, max 100). Save, Cancel.
- **Messages:** "Saved successfully", "{node} already exists" (-99), "Unable to save", "Deleted successfully", "Unable to delete"; confirmation "Are you sure to delete this record?".
- **API** (controller of the diocese area, `[Authorize]`; the parish variant is chosen when `ParishId > 0`, `BE\CHMS.Repository\Repository\DioceseDataAcquisitionRepository.cs:43,88,114,142`):

  | Endpoint | Verb | Procedure |
  |---|---|---|
  | `DioceseDataAcquisition/GetSupportData` (`SupportDataId, ParishId`) | GET | `Parish.GetSupportData` |
  | `DioceseDataAcquisition/GetSupportDataById` (`SupportDataId, Id, ParishId`) | GET | `Parish.GetSupportDataById` |
  | `DioceseDataAcquisition/SaveandUpdateSupportData` (`supportdataId, id, name, ParishId, StudylevelID`) | POST | `Parish.SaveandUpdateSupportData` |
  | `DioceseDataAcquisition/DeleteSupportData` (`Id, SupportdataId, ParishId`) | DELETE | `Parish.DeleteSupportData` |

- **Procedures.** All three read/save procedures build **dynamic SQL by string concatenation** and `EXEC(@Sql)` (`VARCHAR(3000)`); the name is escaped by doubling quotes, the ids are cast. Rules:
  - duplicate name per parish -> -99; the comparison trims the name, the insert stores it untrimmed;
  - **User Role list:** roles with `(TypeId IN (0,2) AND ParishId = 0) OR ParishId = @ParishId`, excluding 8, 9, 35; built-in roles are `IsDefault = 1` and `IsReferred = 1` (cannot be edited or deleted); a custom role is always `IsReferred = 0`, **even when users hold it**;
  - **User Role insert:** `dbo.Roles (RoleName, ParishId, IsDelete = 0, TypeId = 2)` then rights rows copied from role 1 / `ParishId = 0` with 1 for features 1 to 7 and 0 otherwise (the working version of `dbo.SaveUserRole`);
  - **Program list** returns a second result set (study levels of **all** parishes, `IsDelete = 0`) for the Education Level select, although Study Level itself is per parish;
  - **Delete** is a soft delete by id **without the parish filter** (the filtered version is commented out); deleting a role also hard-deletes its `Parish.ModuleRights` rows and does not look at `dbo.UserDetails` or `dbo.UserRoleXref`.
- `SupportDataController` (`SupportData/*`, generic `dbo.GetSupportData` family) and `redux/Administration/supportData` are a different, older mechanism with no caller (3.6).

### 3.5 New Registrations (route `registers`, FeatureID 3, menu "New Registrations")

- Component `FE\pages\Administration\newRegisteration\index.jsx`: card "New Registration" with up to five tabs. A tab is shown when the user's menu (`GetMenuList`, searched recursively) contains the given `menuId` (`index.jsx:31-85`):

  | Tab | Shown when the menu has | Component | Owner area |
  |---|---|---|---|
  | Family Request | `lifamilies` | `partials\FamilyNewlyRegistered.jsx` | this area |
  | Member Request | `limembers` | `partials\MemberNewlyRegistered.jsx` | this area |
  | Mass Request | `limasscardrequests` | `partials\MassRequestDetails.jsx` (+ `MassRequestPaymentDialog`, `MassRequestPreview`) | worship (thunks `GetMassRequestDetailsAsync`, `GetMassRequestDetailByIdAsync`, `SaveMassRequestApprovalStatusAsync`, `GetMassRequestSupportDataAsync`) |
  | Sacramental Register Request | `lisacraments` | `partials\SacramentRequest.jsx` | sacraments (thunks `GetSacramentRequests`, `SaveSacrementRequestAsync`) |
  | Facility Request | `liBuildingsAndRooms` | `partials\FacilityRequestDetails.jsx` (+ `FacilityRequestPaymentDialog`, `FacilityRequestPreview`) | facility (thunks `getRequestFormDetails`, `getRequestFormDetailsById`, `saveFormDetails`) |

  The three last tabs are only hosted here; their endpoints and procedures belong to the inventories of those areas. What this page adds for them: filter Parish/Mission Parish + Status + Request Date range; row actions **Pay and Approve** (dialog "Mass Request Approval" with Amount ($), or "Facility Request Approval" with Amount Payable and Amount), **Reject** (dialog "Reason for Rejection", required, max 500), **Done** (facility, "Are you sure to make this done?"), **View**; toasts "Approved Successfully", "Rejected Successfully", "Checked Out Successfully", "Failed Processing".
- No rights check in the page (a Read Only role can approve).

**Family Request tab**
- Filter: Status (required; default 0) and Request Date range (required) -> `GET Registration/GetFamilyAndMemberAllStatus` (`approvalStatusId`, dates, parish, type) -> `Parish.GetFamilyAndMemberRegistrationDetails` ActionId 1 (families) / 2 (members).
- Grid (client-side, export "Family Request"): actions Approve, Reject, View (Approve / Reject only while waiting); Family Name, Head of Family, Email, Phone, Registration Date, Members.
- View -> `GET Registration/GetFamilyMemberDetailsbyFamilyId?FamilyId=` -> `Parish.ManageOnlineRegistered` ActionId 2: dialog "View Family Details" with the family data and a member grid (First Name, Last Name, Email, Date of Birth, Relationship); Approve / Reject buttons inside when waiting.
- Approve ("Are you sure to approve?") / Reject ("Are you sure to reject?" then the reason dialog) -> `POST Registration/AprroveFamilyRegistered` `{ FamilyId, IsApprove, Reason, ApprovedUserId, ... }`.

**Member Request tab:** same pattern; grid Member Name, Email, Mobile Number, Gender, Registration Date, Ethnicity (export "Member Request"); View -> `GET Registration/GetRegisterMemberDetails?MemberId=` -> `Parish.GetRegMemberDetails` (dialog "View Member Details").

**Approval workflow (server)** - `RegistrationService.AprroveFamilyRegistered` (`BE\CHMS.Service\Services\RegistrationService.cs:164-231`) -> `Parish.AprroveorRejectFamilyRegistration`:
- **ActionId 1, family approve:** copies the draft family into `Parish.Families`, sets `FamilyCardNumber = {FamilyCardCodeFormat}{new id}`; then a **cursor** over the draft members inserts each into `dbo.UserDetails` (`CHMSRoleId = 10`, `PortalAccess = 1`, `UserRoles = '10'`), computes the member code (`{MemberCodeFormat}{count + 1}` when `IsManual = 1`, else `MEM/PAR/{count + 1}`; a count, not a sequence: codes repeat after a delete and under concurrency), links `Parish.FamilyUsers`, sets the family head; marks the drafts `Status = 2`; returns the new users for the mail. **No `dbo.UserRoleXref` row is written**, so the new member's role list at sign-in is empty.
- **Family reject:** `Status = 3` and `Reason` on family and members; returns the addresses for the mail.
- **ActionId 3, single member approve / reject:** same for one draft member (`IsFromMember = 1`), `FamilyID = 0` in `Parish.FamilyUsers`, plus `dbo.UpdateUserEmail` / `dbo.UpdateUserPhones` (alert contact rows).
- **ActionId 2:** `ApproveandUpdatePassword` - for every approved user the service generates a **random password** (`GeneratePassword`: mixed upper, lower, digits, specials), stores it with `dbo.EncryptUserPassword` and **sends it in clear text by e-mail** (mail template 2 family approved, 3 family rejected, 6 member approved, 7 member rejected, from `Parish.MailSetting` through `Parish.GetUserMailContent`; placeholders parish, user name, e-mail, password, product, reason).
- No transaction around the family copy, the cursor and the status update; a failure half-way leaves a family without members. The inserts into `dbo.UserDetails` fire the EDV / SSO triggers once per member.
- Status answer: 200 approved, 410 rejected (`MessageCatalog.ErrorCodes.Rejected`), 500 failed -> the three toasts above.
- **Holes:** all five staff endpoints are anonymous; `AprroveFamilyRegistered` therefore lets anyone turn a public draft into real portal accounts, and `ApprovedUserId` comes from the request.
- `Registration/GetFamilyRegistered` (`Parish.ManageOnlineRegistered` ActionId 1) is dispatched only by `partials\registration.jsx` (473 lines, an older single-grid version that no file imports) and by the dead dashboard widget `NewRegFamilyandMember.jsx`. Dead.

### 3.6 Leftovers under Administration

- `redux/Administration/supportData` + `SupportDataController` (`SupportData/GetSupportDataAsync`, `GetTreeSupportDataAsync`, `AddOrEditSupportDataAsync`, `InsertOrUpdateSupportDataAsync`, `DeleteSupportDataAsync` -> `dbo.GetSupportData`, `dbo.AddOrEditSupportData`, `dbo.SaveSupportData`, `dbo.DeleteSupportData`): **no page dispatches any of the five thunks**. Dead in the parish app.
- `redux/Administration/bulkUpdate` + `BulkUpdateController` (`Parish.BulkUpdateSupportData`, `Parish.BulkUpdate`): used by `pages\parishioners\families\views\BulkEdit\BulkEditor.jsx` (route `families-bulk-edit`), which belongs to the families area.
- `redux/importsettings` (`Settings/GetSettingsbyIdAsync`, `Settings/SaveSettingsAsync`, `UserProfile/GetImportStepAsync` -> `dbo.FetchImportStep`): used by the import pages of other areas (families, staff, baptism, confirmation). `PostSettingDetails` is not part of this area's pages.
- `redux/userManagement/staffProfile` + `UserProfileController`: the Staff pages (`staff`, `add-staff`, `import-staff`) of the people area.
- `UserManagementController` (`GetMembersDetails`, `GetUserDetails`, `GetUserById`, `UpsertUserDetails`; anonymous): referenced only by `redux/member` and `redux/sample`, whose thunks no page dispatches. Dead; `dbo.GetUserDetails` / `dbo.UpsertUserDetails` should be read before they are dropped **(definitions dumped, not analysed)**.

---

## 4. Dashboard

### 4.1 Dashboard page (route `dashboard`, FeatureID 1, menu "Dashboard")

- Component `FE\pages\dashboard\ParishDashboard.jsx`. The only page wrapped in `PrivateRoutes menu="dashboard"`.
- **Two calls on load**, both with ids from localStorage (`GetUserList`), not from the switched role:
  - `GET Parish/GetParishProfile?parishId=&roleId=&userId=` (`FE\redux\chruchProfile\parishDetails\action\ParishAction.jsx:29-34`; controller of the church-profile area) -> `ParishProfile.parishDetailsResult`. **Most widgets use this answer.**
  - `GET ParishDashboard/ParishDashboardDetails?parishId=&roleId=&userId=` -> `DashboardData`.
- **Widget visibility:** `checkAccess(key)` = the matching value of `UserRights/GetAccessRights` for FeatureID 1 is not 0 (2.3). An undefined key also passes, so `connectCardAccessRight`, which the procedure never returns, is always "allowed" (`ParishDashboard.jsx:74-76,463`).

| # | Widget | Content | Data source | Visible when |
|---|---|---|---|---|
| 1 | Parish banner header | parish image (`{api}/Parish/{parishId}/Profile/{file}`), name, address, Patron, Vicariate, Start Date, Establishment Date ("No data available" when empty) | `Parish/GetParishProfile` | always |
| 2 | Statistic tiles | Mission Parishes, Families, Members, Council, Groups and Associations, Communities, Institutes, Institutions (count each; the `link` values in the code are not rendered as links) | `Parish/GetParishProfile` counts | per tile: rights of features 34, 5, 6, 40, 42, 43, 38, 100 |
| 3 | Banner carousel | parish banner images (`Attachments/ParishBanner/ParishId_{id}/{file}`), auto-play 5 s | `Parish/GetParishProfile` `parishBannerImages` | always |
| 4 | Saint of the Day | title, image, summary cut at 330 characters, link to `/saint-of-the-day-View/{base64 id}` | `ParishDashboardDetails.saintOfTheDay` | always |
| 5 | Today's Gospel | gospel reading of the day | **browser call to an external feed** `https://publication.evangelizo.ws/AM/days` (`FE\redux\dashboard\action\DailyGospelAction.js:8-13`), no server involved | always |
| 6 | Parish Pastor | photo (`Attachments/profile/{file}`), name, Email, Phone | `Parish/GetParishProfile` | always |
| 7 | Connect Card | current connect cards (name, image, date range); click opens the link ("Link Card") or `/view-connect-card/{id}`; "View all" -> `/connect-cards` | `ParishDashboardDetails.parishConnectCardList` | always (see above) |
| 8 | Announcements (`ParishNews`) | announcement titles; "View all" -> `/news-view` | `Parish/GetParishProfile` | always |
| 9 | Groups and Associations | accordion per group: member count badge, Description, members (image, name, role) | `Parish/GetParishProfile` `groupAndAssociationResults` | feature 42 |
| 10 | Council | accordion per council: member count, Description, members | `councilResults` | feature 40 |
| 11 | Institutes | Institute Name, Established On (MM/DD/YYYY) | `parishInstituteResults` | feature 38 |
| 12 | Institutions | Institute Name, Institution Name, Established On | `parishInstitutionResult` | feature 100 |

**Backend of `ParishDashboard/ParishDashboardDetails`** (anonymous): `ParishDashboardController.GetParishDashboardDetailsAsync` -> `DashboardServices` -> `DashboardRepositoty.GetParishDashboardDetailsAsync` (`BE\CHMS.Repository\Repository\DashboardRepositoty.cs:62-95`) -> **`Parish.GetParishDashboardDetails`** (`@ParishId, @UserId, @Roleid`), six result sets read by position:
1. **Sacrament requests** (`BaptismRequestList`): `UNION ALL` of Baptism, Confirmation, Eucharist, Matrimony, Bereavement Funerals rows with `GiveAccess = 1` (MemberName, RequestedOn, RequestedUser, RequestFrom). **Not shown by the live dashboard.**
2. **Counts**: families, members (role 10), communities, mission parishes, institutes, institutions, baptisms, matrimonies (eight CTEs, cross joined). **Not shown** (the tiles use the other endpoint).
3. **Pastor and pastor message** (`Parish.PastorMessages`). **Not shown** on the dashboard; used by `/pastor-message-view`.
4. **Announcements**: three `UNION ALL` blocks over `Diocese.Announcements` + `AnnouncementsXref` with `SELECT ... , *`. **Not shown** (the widget uses the other endpoint). Defects: `DateTo <= GETDATE()` in two blocks (shows only **expired** announcements), `DIOCESEID = 1` hard-coded in the third, the variable `@CheckUserId` is computed from four sub-queries and never used.
5. **Connect cards** valid today for the parish; roles **6, 1, 11, 12 see all**, other roles see cards shared with their role (`Parish.ConnectCardShowXREF`) or created by them. **Shown.**
6. **Activities** from today on (`dbo.Activties`; the date column is compared with a formatted string). Used by `/parish-activities-view` only.
7. Then, on a **second connection** (`OPTConnection`, another database), `[Content].[GetCHMSSaintofTheDay]` -> `SaintOfTheDay`. The procedure does not exist in `optionccom_chms` (`OBJECT_DEFINITION` returns NULL).

So one call runs about twenty queries of which the live page uses two result sets. No transaction, `READ UNCOMMITTED`, parish and user ids from the query string, no token.

### 4.2 View pages reached from the dashboard

| Route | Component | Reached from | Data | Notes |
|---|---|---|---|---|
| `news-view` | `dashViews\ParishNewsView.jsx` | "View all" of Announcements | `Parish/GetParishProfile` | card "Announcements": title, date, HTML body (`dangerouslySetInnerHTML`) |
| `saint-of-the-day-View/:saintid` | `dashViews\SaintOftheDayView.jsx` | Saint of the Day widget; also embedded by the liturgy calendar (`worshipSchedule\liturgy_calender\calender\EditEventModal.jsx`) | `GET Common/GetSaintOfTheDay?SaintId=` -> `[Content].[GetCHMSSaintofTheDay]` (other database) | id is base64 of the number; image from `SaintImageURL` (another host); HTML body; Cancel -> `/dashboard` |
| `pastor-message-view` | `dashViews\PastorMessageView.jsx` | **no live link** (only the dead `ParishPastorMessage.jsx`) | `ParishDashboardDetails` set 3 | card "Pastor Message", HTML body |
| `parish-activities-view` | `dashViews\ParishActivitiesView.jsx` | **no live link** (only the dead `ParishActivities.jsx`) | `ParishDashboardDetails` set 6 | card " View Activities": title, date, start time, sponsored by, expenses, results (HTML); "No data to display" |
| `baptism-request-view`, `confirmation-request-view`, `eucharist-request-view`, `funerals-request-view`, `matrimony-request-view` | `partials\views\*RequestView.jsx` | **no live link** (only the dead `partials\Request.jsx`) | sacrament thunks of another area (`redux/sacraments/action/*`: `GetBaptismDetails`, `SaveRequestDetails`, `GetConfirmationDetails`, `SaveConfirmationRequestDetails`, `GetEucharistDetails`, `SaveEucharistRequestDetailsAsync`, `GetFuneralDetails`, `SaveBereavementRequestDetails`, `GetMatrimonyDetails`, `SaveMatrimonyRequest`, and the `Export*Certificate` thunks) | grids of certificate requests with **Approve** / **Reject** and a certificate preview dialog; toasts "Request sent successfully", "Approved Successfully", "Rejected Successfully", "Deleted successfully". The request workflow itself belongs to the sacraments area (New Registrations > Sacrament Request, 3.5, is the live entry). `FuneralsRequestView` reuses the confirmation slice and the PDF title "Confirmation Request Details" (copy-paste) |

### 4.3 Notifications

- **Table `Parish.Notifications`** (`NotificationId identity`, `ParishId`, `ToUserId`, `Title varchar(max)`, `Content varchar(max)` HTML, `NotificationDate`, `FromUserId`, `InsertedDate`, `UpdatedDate`, `IsRead int`, `IsDelete int`); 6 rows in the legacy DB. Rows are written by the sacraments area: `Parish.SaveBaptismDetails`, `SaveConfirmationDetails`, `SaveEucharistDetails`, `SaveMatrimonyRequest`, `SaveBereavementAndFuneralDetails`, `SaveSacramentHistory` (certificate requests and their answers).
- **Bell** (2.1) and **page** `notifications` -> `FE\pages\dashboard\notifications\ViewNotifications.jsx` (no FeatureID; linked from the bell and the mobile footer): card "View Notifications", client-side grid: View (icon), Title, Details (HTML), Requested By; export title "Notifications".
- **Dialog** `ShowNotification.jsx`: title, HTML content, Cancel; opening it calls `POST ParishDashboard/UpdateParishNotification?NotificationId=` (marks read) and reloads the list.
- **Procedure `Parish.GetNofificationDetails`**: ActionId 1 = (a) all non-deleted notifications of the user, newest first, (b) top 5 unread, (c) unread count; ActionId 2 = `IsRead = 1` for one id, **without checking the owner**. The inner join on `FromUserId` hides a notification whose sender row is missing.
- Both endpoints are anonymous and take the user id / notification id from the query string: anyone can read any user's notifications and mark any notification read.
- `ParishDashboard/GetParishDashboardSettings?UserId=` (`[Parish].[GetDashboardSettingsbyId]`): **not called by the parish app** (the thunk exists in `DashboardAction.js:27-45`; no file under `pages`, `layout`, `components` or `hooks` dispatches it).

### 4.4 Dead dashboard files

`pages\dashboard\index.jsx` (older dashboard, not routed) and what only it uses: `partials\Widgets.jsx`, `ParishActivities.jsx`, `ParishPastorMessage.jsx`; never imported: `partials\LiturgyCalendar.jsx` (+ `dashViews\LiturgyCalenderView.jsx`), `NewRegFamilyandMember.jsx`, `Request.jsx`, `TodaysVideo.jsx`; `settings\DashboardSettings.jsx` (its import in `ParishSetting.jsx:20` is commented out). The per-user dashboard switches of `Parish.DashboardSettings` therefore control nothing in the live dashboard.

---

## 5. Endpoint index

Auth: **anon** = no `[Authorize]` and no fallback policy; **token** = `[Authorize(JwtBearer)]`. "Called from" was established by searching every `Controller/Action` literal in `FE` and then the dispatch of each thunk.

| Controller/Action | Verb | Auth | Called from (FE) | Procedure(s) |
|---|---|---|---|---|
| `UserAuthentication/AuthenticateAsync` | POST | anon | `redux/auth/action/AuthAction.js` (sign-in form, `AutoLogin`) | `Parish.UserAuthentication` |
| `UserAuthentication/CHMSAutoLogin` | POST | anon | `AuthAction.js` (`SSOAutoLogin`) | SSO HTTP call, `dbo.session` cache, `Parish.UserAuthentication` |
| `UserAuthentication/GetRoleBaseMenu` | POST | anon | `AuthAction.js` (`SwitchUserLogin`) | `dbo.FetchRoleBaseMenus` |
| `UserAuthentication/SendResetEmail` | POST | anon | `ForgetPasswordAction.js` | `Parish.CheckValidUserEmail`, `Parish.GetUserMailContent`; SMTP |
| `UserAuthentication/CheckMailLink` | POST | anon | `ForgetPasswordAction.js` | none (decrypts the link) |
| `UserAuthentication/DioceseAuthenticateAsync`, `FetchDioceseRoleBaseMenus`, `CHMSDIOAutoLogin` | POST | anon | not called by the parish app (diocese portal) | `Diocese.UserAuthentication`, `Diocese.FetchRoleBaseMenus` |
| `UserAuthentication/AcutisAuthenticateAsync` | POST | anon | not called by the parish app (Acutis portal) | `acutis.UserAuthentication` |
| `Profile/ChangeUserPasswordById` | POST | **anon** (`[AllowAnonymous]` inside an authorized controller) | `ChangePasswordAction.jsx` (reset, profile, change-password) | `Parish.UpdatePassword` |
| `Profile/GetUserProfile` | GET | token | `UserProfileAction.jsx` (profile, header avatar), `StaffProfileAction.jsx` | `dbo.GetUserProfile` |
| `Profile/UpdateUserProfile` | POST | token | `UserProfileAction.jsx` | `dbo.UpdateUserProfile` (0) |
| `Profile/UpdateUserImage` | POST multipart | token | `UserProfileAction.jsx` | file write, `dbo.UpdateUserProfile` (1) |
| `UserRights/GetRoleAndModuleAsync` | GET | anon | `UserRightsAction.js` (User Rights) | `Parish.ManageUserRights` (2) |
| `UserRights/GetUserRightsAsync` | POST | anon | `UserRightsAction.js` | `Parish.ManageUserRights` (1) |
| `UserRights/SaveUserRightsAsync` | POST | anon | `UserRightsAction.js` | `Parish.ManageUserRights` (3) |
| `UserRights/GetAccessRights` | GET | anon | `UserRightsAction.js` (sidebar, every navigation) | `Parish.FetchAccessRights` |
| `UserRole/GetUserRoleDetailsAsync` | GET | anon | `UseRoleAction.jsx` (User Role; `EditUserRoleDetails` also imported by `accountAndPayroll/SubCategories/ViewandAddSubCategoris.jsx`) | `dbo.FetchUserRoles` |
| `UserRole/SaveUserRole` | POST | anon | `UseRoleAction.jsx` | `dbo.SaveUserRole` |
| `UserRole/DeleteUserRole` | GET | anon | `UseRoleAction.jsx` | `dbo.DeleteUserRole` |
| `ParishSetting/GetParishSettingsbyIdAsync` | GET | anon (`[AllowAnonymous]`) | `settingsAction.js` (General Settings) | `Parish.GetParishSettingDetails` |
| `ParishSetting/SaveParishSettingsAsync` | POST multipart | anon | `settingsAction.js` | file writes, `Parish.SaveParishSettingDetails` (0) |
| `ParishSetting/SaveParishLogoAsync` | POST multipart | anon | no literal in `FE` (not called by the parish app) | `Parish.SaveParishSettingDetails` (1) |
| `DioceseDataAcquisition/GetSupportData` | GET | token | `DataAcquisitionAction.js` | `Parish.GetSupportData` |
| `DioceseDataAcquisition/GetSupportDataById` | GET | token | `DataAcquisitionAction.js` | `Parish.GetSupportDataById` |
| `DioceseDataAcquisition/SaveandUpdateSupportData` | POST | token | `DataAcquisitionAction.js` | `Parish.SaveandUpdateSupportData` |
| `DioceseDataAcquisition/DeleteSupportData` | DELETE | token | `DataAcquisitionAction.js` | `Parish.DeleteSupportData` |
| `ParishDashboard/ParishDashboardDetails` | GET | anon | `DashboardAction.js` (dashboard, pastor message view, activities view) | `Parish.GetParishDashboardDetails`, `Content.GetCHMSSaintofTheDay` (other DB) |
| `ParishDashboard/GetParishDashboardSettings` | GET | anon | thunk exists, never dispatched | `Parish.GetDashboardSettingsbyId` |
| `ParishDashboard/GetParishNotification` | GET | anon | `NotificationAction.js` (bell, notifications page) | `Parish.GetNofificationDetails` (1) |
| `ParishDashboard/UpdateParishNotification` | POST | anon | `NotificationAction.js` | `Parish.GetNofificationDetails` (2) |
| `Common/GetSaintOfTheDay` | GET | anon | `DashboardAction.js` (saint view, liturgy calendar) | `Content.GetCHMSSaintofTheDay` (other DB) |
| `Common/GetCountryDetails` | GET | anon | `redux/common/supportData/action/CommonSupportDataAction.jsx` (profile, registration, many areas) | `dbo.GetCountryDetails` |
| `Common/GetStateDetailsById` | GET | anon | same | `dbo.GetStateDetailsById` |
| `Common/GetMissionParishByparishId` | GET | anon | same (other areas' filters) | `dbo.GetMissionParishByparishId` |
| `Common/GetCommunitiesById` | GET | anon | same (other areas) | `dbo.GetCommunitiesById` |
| `Common/GetStateDetails` | GET | anon | not called by the parish app | `dbo.GetStateDetails` |
| `Common/GetParishBydioceseId` | GET | anon | not called by the parish app | `dbo.GetParishByDioceseID` |
| `Registration/GetRegistrationData` | GET | anon | `OnlineRegistrationAction.js` | `Parish.GetRegistrationData` |
| `Registration/GetParishListByDiocese` | GET | anon | `OnlineRegistrationAction.js` | `Parish.GetRegistrationData` |
| `Registration/GetParishDetails` | GET | anon | `OnlineRegistrationAction.js` | `Parish.GetRegisterParishDetails` |
| `Registration/RegisterFamily` | POST | anon | `OnlineRegistrationAction.js` | `Parish.FamilyRegistration` |
| `Registration/RegisterMember` | POST | anon | `OnlineRegistrationAction.js` | `Parish.ManageRegistration` (1) |
| `Registration/GetRegisteredMember` | GET | anon | `OnlineRegistrationAction.js` | `Parish.ManageRegistration` (2) |
| `Registration/GetRegisteredMemberById` | GET | anon | `OnlineRegistrationAction.js` | `Parish.ManageRegistration` (3) |
| `Registration/SubmitRegistration` | POST | anon | `OnlineRegistrationAction.js` | `Parish.ManageRegistration` (4) |
| `Registration/GetFamilyAndMemberAllStatus` | GET | anon | `redux/registration/action/RegistrationAction.jsx` (New Registrations) | `Parish.GetFamilyAndMemberRegistrationDetails` |
| `Registration/GetFamilyMemberDetailsbyFamilyId` | GET | anon | `RegistrationAction.jsx` | `Parish.ManageOnlineRegistered` (2) |
| `Registration/GetRegisterMemberDetails` | GET | anon | `RegistrationAction.jsx` | `Parish.GetRegMemberDetails` |
| `Registration/AprroveFamilyRegistered` | POST | anon | `RegistrationAction.jsx` | `Parish.AprroveorRejectFamilyRegistration` (1, 2, 3), `Parish.GetUserMailContent`; SMTP |
| `Registration/GetFamilyRegistered` | GET | anon | `RegistrationAction.jsx`, dispatched only by dead files | `Parish.ManageOnlineRegistered` (1) |
| `SupportData/GetSupportDataAsync`, `GetTreeSupportDataAsync`, `AddOrEditSupportDataAsync`, `InsertOrUpdateSupportDataAsync`, `DeleteSupportDataAsync` | GET/GET/GET/POST/DELETE | anon | thunks exist, never dispatched | `dbo.GetSupportData`, `dbo.AddOrEditSupportData`, `dbo.SaveSupportData`, `dbo.DeleteSupportData` |
| `BulkUpdate/BulkUpdateSupportDataAsync`, `BulkUpdate/BulkUpdateAsync` | GET / POST | anon | `BulkUpdateAction.js` -> families `BulkEditor.jsx` (other area) | `Parish.BulkUpdateSupportData`, `Parish.BulkUpdate` |
| `UserManagement/GetMembersDetails`, `GetUserDetails`, `GetUserById`, `UpsertUserDetails` | GET/GET/GET/POST | anon | `redux/member`, `redux/sample` thunks, never dispatched | `parish.GetMemberDetails`, `dbo.GetUserDetails`, `dbo.GetUserDetailsById`, `dbo.UpsertUserDetails` |
| `UserProfile/GetUserProfileAsync`, `DeleteUserProfileAsync`, `SaveUserProfileAsync`, `GetUserProfileByIdAsync`, `GetStaffTemplateAsync`, `ImportStaffDataAsync`, `GetStaffImportedData`, `GetStaffFinalDataAsync`, `StaffFinalConfirmationAsync` | mixed | token | `StaffProfileAction.jsx` -> Staff pages (people area) | `UserProfile.*` and `DataImport_User*` procedures (people area) |
| `UserProfile/GetImportStepAsync` | GET | token | `ImportSettingsAction.js` -> import pages (other areas) | `dbo.FetchImportStep` |
| `UserProfile/SaveReligiousPeopleAsync` | POST | token | not called by the parish app | `UserProfile.SaveReligiousPeople` |
| `ExternalAPI/GetParishList`, `GetParishDetailsByid`, `UpdateEdvStatusAndImportUser` | GET/GET/POST | anon | not called by the parish app (EDV system) | `dbo.GetParishList`, `dbo.UpdateEdvStatusAndImportUser` |
| `ErrorLog/{*path}` (Index), `ErrorLog/Delete` | GET | anon | not called by the parish app | file system |
| `Parish/GetParishProfile` | GET | (other area) | dashboard, announcements view | church-profile inventory |
| `Settings/GetSettingsbyIdAsync`, `Settings/SaveSettingsAsync` | GET / POST | (other area) | `ImportSettingsAction.js` -> import pages | diocese settings |
| external: `{EDVURLAPI}chms-get-access-token`, `{SSOURL}api/ExternalAPI/GetDomainByAccessToken`, `https://publication.evangelizo.ws/AM/days` | GET | - | `AuthAction.js`, `DailyGospelAction.js` | other systems |

Counts: the 15 controllers of this area expose 78 actions (UserAuthentication 9, Profile 4, UserRights 4, UserRole 3, ParishSetting 3, DioceseDataAcquisition 4, ParishDashboard 4, Common 7, Registration 13, SupportData 5, BulkUpdate 2, UserManagement 4, UserProfile 11, ExternalAPI 3, ErrorLog 2). A live page of the parish app reaches 54 of them (40 from pages of this area; 14 only from pages of other areas: UserProfile 10, BulkUpdate 2, Common 2). 24 are not called by any live page: 4 diocese / Acutis sign-in actions, `ParishSetting/SaveParishLogoAsync`, `ParishDashboard/GetParishDashboardSettings`, `Common/GetStateDetails`, `Common/GetParishBydioceseId`, `Registration/GetFamilyRegistered` (dispatched only by the dead files `newRegisteration\partials\registration.jsx` and `dashboard\partials\NewRegFamilyandMember.jsx`), SupportData 5, UserManagement 4, `UserProfile/SaveReligiousPeopleAsync`, ExternalAPI 3, ErrorLog 2.

## 6. Database object index

Tables: rows from `sys.partitions`; "keys" = primary key / other indexes / foreign keys found in the catalog. **No table of this area has a foreign key or a secondary index.** New database (`optionccom_parish`) objects available for reuse today: `dbo.UserDetails`, `dbo.Role`, `dbo.UserRole`, `dbo.Parish`, `dbo.Diocese`, `dbo.Vicariate`, `dbo.Country`, `dbo.State`, `dbo.ParishClergy`, `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt`, and the per-service pattern `{S}.ModuleFeature`, `{S}.ModuleRight`, `{S}.usp_Authentication_GetUser`, `{S}.usp_Authentication_ChangePassword`, `{S}.usp_ModuleRight_GetAccess` (present for `Diocese` and `ParishAcutis`; nothing exists yet in a `Parish` schema).

| Object | Type | Used for | Rows | Keys | Classification |
|---|---|---|---|---|---|
| `dbo.UserDetails` | table | users, sign-in, profile | 713 | PK / 0 / 0, 4 triggers | **Reuse** `dbo.UserDetails` (new DB) |
| `dbo.Roles` | table | roles, built-in and per parish | 21 | PK / 0 / 0 | **Reuse** `dbo.Role` (check it can carry a parish-owned custom role) |
| `dbo.UserRoleXref` | table | additional roles of a user | 685 | PK / 0 / 0 | **Reuse** `dbo.UserRole` |
| `dbo.ParishDetails` | table | parish of the user, code formats, `IsManual`, `MemberRegistration`, logo | 67 | PK / 0 / 0 | **Reuse** `dbo.Parish` for identity; **Migrate** the settings columns to a `Parish` settings table |
| `Parish.ModuleFeatures` | table | menu tree | 106 | PK / 0 / 0 | **Migrate** as `Parish.ModuleFeature` (same shape as `Diocese.ModuleFeature`), re-seeded with legacy ids |
| `Parish.ModuleRights` | table | rights per feature x role x parish | 18,664 | PK / 0 / 0 | **Migrate / Optimize** as `Parish.ModuleRight` with a unique key (ParishId, RoleId, FeatureId); defaults kept as a template instead of `ParishId = 0` rows (compare `ParishAcutis.DioceseDefaultRight`) |
| `Parish.Notifications` | table | bell and notifications page | 6 | PK / 0 / 0 | **Migrate** (index on ToUserId, IsRead) |
| `Parish.DashboardSettings` | table | per-user widget switches | 17 | PK / 0 / 0 | **Not Required** (nothing reads them in the live dashboard) unless the owner wants the switches |
| `Parish.BannerImages` | table | parish banner carousel | 35 | PK / 0 / 0 | **Migrate** (files under the service's `Doc_BasePath`) |
| `Parish.PastorMessages` | table | pastor message view | 1 | PK / 0 / 0 | other area (communication) |
| `Parish.TempFamiliesRegistration`, `Parish.TempMemberRegistration` | tables | online registration drafts and decisions | 12 / 46 | PK / 0 / 0 | **Migrate / Optimize** (one registration table pair with a status column and FK) |
| `Parish.Families`, `Parish.FamilyUsers` | tables | target of an approved registration | 196 / 522 | PK / - ; `FamilyUsers` has no key | families area |
| `Parish.MailSetting` | table | mail templates (ids 1, 2, 3, 6, 7 used here) | 11 | not read | **Replace** by the new mail template mechanism |
| `Parish.SongCategory`, `dbo.StudyLevel`, `dbo.Program`, `dbo.Occupation`, `dbo.BlogsAndForumsCategoryDetails`, `dbo.BlogsAndForumsTagDetails` | tables | Data Acquisition lists | 11 / 15 / 28 / 62 / 9 / 5 | PK on 3, none on `SongCategory` and the two blog tables | **Merge** candidates: one per-parish lookup table with a type, or one table each; decided with the owning areas |
| `dbo.Countries`, `dbo.States_Full` | tables | address selects | 233 / 69 | no key | **Reuse** `dbo.Country`, `dbo.State` |
| `dbo.Prefixes`, `dbo.Ethnicity`, `dbo.BloodGroups`, `Parish.FamilyRelationshipTypes` | tables | registration lookups | 23 / 27 / 8 / 10 | PK | **Migrate** as shared `dbo` lookups (people area decides) |
| `acutis.LoginTransfer` | table | one-time hand-over ticket | 1,370 | PK / 0 / 0 | **Not Required** now (deferred integration) |
| `dbo.session` (SSO database) | table | SSO session cache | not read | - | **Not Required** (deferred) |
| `Parish.UserAuthentication` | proc | sign-in, menu, rights | | | **Replace** by `Parish.usp_Authentication_GetUser` (pattern exists for Diocese) |
| `dbo.FetchRoleBaseMenus` | proc | role switch | | | **Merge** into the authentication procedure (menu by role) |
| `Parish.FetchAccessRights` | proc | page rights | | | **Replace** by `Parish.usp_ModuleRight_GetAccess` (pattern exists) |
| `Parish.ManageUserRights` | proc | User Rights page | | | **Optimize** -> `Parish.usp_UserRight_Manage` (set-based upsert, TVP; pattern `ParishAcutis.usp_UserRight_Manage`) |
| `dbo.FetchUserRoles`, `dbo.SaveUserRole`, `dbo.DeleteUserRole` | procs | old User Role page | | | **Remove** (superseded; `SaveUserRole` is defective) |
| `Parish.GetSupportData`, `Parish.GetSupportDataById`, `Parish.SaveandUpdateSupportData`, `Parish.DeleteSupportData` | procs | Data Acquisition | | | **Replace** by `Parish.usp_SupportData_Manage` (no dynamic SQL; pattern `ParishAcutis.usp_SupportData_Manage`) |
| `Parish.GetParishSettingDetails`, `Parish.SaveParishSettingDetails` | procs | General Settings | | | **Optimize** -> `Parish.usp_ParishSetting_Manage` |
| `Parish.UpdatePassword` | proc | change / reset password | | | **Replace** by `Parish.usp_Authentication_ChangePassword` + `dbo.usp_Password_Encrypt` / `dbo.fn_PasswordMatches` |
| `Parish.CheckValidUserEmail`, `Parish.GetUserMailContent` | procs | forgot password, mails | | | **Replace** (reset token table + template) |
| `dbo.EncryptUserPassword`, `dbo.DecryptUserPassword` | functions | password storage | | | **Reuse** the new `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt` |
| `dbo.GetUserProfile`, `dbo.UpdateUserProfile` | procs | my profile | | | **Optimize** -> `Parish.usp_Profile_Manage` |
| `Parish.GetParishDashboardDetails` | proc | dashboard | | | **Replace** by `Parish.usp_Dashboard_Get` returning only what is shown |
| `Parish.GetNofificationDetails` | proc | notifications | | | **Optimize** -> `Parish.usp_Notification_Manage` |
| `Parish.GetDashboardSettingsbyId` | proc | unused endpoint | | | **Remove** |
| `Content.GetCHMSSaintofTheDay` | proc (other DB) | saint of the day | | absent from `optionccom_chms` | **Not Required** now (deferred external content, as Diocese decision D4) |
| `Parish.FamilyRegistration`, `Parish.ManageRegistration`, `Parish.GetRegistrationData`, `Parish.GetRegisterParishDetails` | procs | public registration | | | **Migrate / Optimize** -> `Parish.usp_Registration_Manage`, `Parish.usp_Registration_GetOptions` |
| `Parish.ManageOnlineRegistered`, `Parish.GetFamilyAndMemberRegistrationDetails`, `Parish.GetRegMemberDetails`, `Parish.AprroveorRejectFamilyRegistration` | procs | New Registrations | | | **Optimize** (no cursor, one transaction, code from a counter such as `Diocese.CodeCounter`) -> `Parish.usp_RegistrationRequest_Manage` |
| `dbo.GetCountryDetails`, `dbo.GetStateDetails`, `dbo.GetStateDetailsById`, `dbo.GetParishByDioceseID`, `dbo.GetMissionParishByparishId`, `dbo.GetCommunitiesById` | procs | shared lookups | | | **Reuse** the lookup procedures of the new shared layer where they exist; else **Migrate** |
| `dbo.GetSupportData`, `dbo.AddOrEditSupportData`, `dbo.SaveSupportData`, `dbo.DeleteSupportData` | procs | dead `SupportData/*` | | | **Remove** |
| `parish.GetMemberDetails`, `dbo.GetUserDetails`, `dbo.GetUserDetailsById`, `dbo.UpsertUserDetails` | procs | dead `UserManagement/*` | | | **Remove** |
| `Parish.BulkUpdateSupportData`, `Parish.BulkUpdate` | procs | families bulk edit | | | families area |
| `dbo.FetchImportStep` | proc | import wizards | | | import areas |
| `dbo.GetParishList`, `dbo.UpdateEdvStatusAndImportUser` | procs | external API (EDV) | | | **Not Required** (deferred integration) |
| `acutis.InsertLoginTransfer`, `dbo.InsertLoginTransfer`, `dbo.GetUserDetailsbyTransferId` | procs | hand-over tickets | | | **Not Required** (deferred) |
| `dbo.System_PopString` | proc | CSV splitting in loops | | | **Remove** (table-valued parameters) |
| `EDVUserInsert`, `EDVUserUpdate`, `SSOUserInsert` (enabled), `SSOUserUpdate` (**disabled**) on `dbo.UserDetails` | triggers | copy users to EDV / SSO / other databases | | | **Not Required** (deferred; not reproduced) |

### 6.1 `Parish.ModuleFeatures` (106 rows, in display order)

`FeatureID | Module | SubModule | ParentId | HasSubModule | RoutingUrl | MenuCode`

```
1|Dashboard||0|1|dashboard|lidashboard
2|Administration||0|0||liadminstration
3|New Registrations||0|1|registers|liregisters
4|People||0|1|#|
5||Families|4|2|families|lifamilies
6||Members|4|2|members|limembers
36|Religious Men|Religious Men|4|2|religious-brothers|lireligiousbrothers
37|Religious Women|Religious Women|4|2|religious-sisters|lireligioussisters
7||Staff|4|2|staff|listaff
8|Sacramental Register||0|1|#|lisacraments
9||Baptism|8|2|baptism|libaptism
86||Archive Users|4|2|archive-users|liarchiveusers
10||Holy Eucharist|8|2|eucharist|lieucharist
11||Confirmation|8|2|confirmation|liconfirmation
12||Matrimony|8|2|matrimony|limatrimony
14||Anointing of the Sick|8|2|anointing-sick|lianointingsick
15||Bereavement and Funerals|8|2|bereavement-funerals|libereavementfunerals
16|User Rights||0|1|user-rights|liuserrights
17|Communication||0|1|#|licommunication
18||Connect Cards|17|2|connect-cards|liconnectcards
19||Alerts|17|2|alerts|lialerts
20||Newsletters|17|2|newsletter|linewsletter
21||Announcements|17|2|announcement|liannouncement
91||Pastor Message|17|2|pastor-message|liPastorMessage
109||Blogs|17|2|view-blog-details|liBlogs
110||Forums|17|2|view-forum-details|liForums
99||E-Forms|17|2|formcard|liEforms
22|Community Impact (Giving)||0|1|donation|lidonation
23|Event||0|1|event|lievent
24|Volunteer||0|1|volunteer|livolunteer
107|Accounts & Payroll||0|1|#|liAccounts&Payroll
108||Budget|107|2|view-budget-details|liBudget
25|Facility Management||0|1|#|
26||Buildings and Rooms|25|2|buildings-and-rooms|liBuildingsAndRooms
27||Assets|25|2|view-asset-details|liAssets
28||Request Form|25|2|view-request-form|liRequestForm
29||Maintenance|25|2|view-maintainance|liMaintainance
30|Parish Profile||0|0||
31|Diocese||0|1|diocese-details|lidiocesedetails
32|Vicariate||0|1|vicariate-details|livicariatedetails
33|Parish||0|1|parish-details|liparishdetails
34|Mission Parishes||0|1|sub-parish-details|lisubparishdetails
101|Our Pastors||0|1|view-our-pastors|liOurPastors
35|Ordained Priests||0|1|priests|lipriests
105|Seminarian||0|1|view-semenarian-details|
38|Institute||0|1|institute|liinstitutes
100|Institutions||0|1|institutions|liinstitutes
39|Ministries||0|0||
40|Council||0|1|council|licouncil
41|Commissions||0|1|commissions|licommissions
42|Associations||0|1|groups-association|ligroupsassociation
43|Communities||0|1|communities|liCommunities
102|Groups||0|1|minitries-groups|liGroups
44|Base Community||0|1|basic-ecclesial-community|libasic-ecclesial-community
106|Programs||0|1|view-program-details|liPrograms
98|Activities||0|1|parish-activities|liactivities
45|Accounting||0|0|#|liaccountpayroll        (hidden)
46|Accounts||0|1|accounts|liaccounts           (hidden)
47|Categories||0|1|categories|licategories     (hidden)
48|Funds||0|1|funds|lifunds                    (hidden)
49|Register Transaction||0|1|trans-register|liregistertranscation   (hidden)
85|Transaction Summary||0|1|transaction-summary|litransactionsummary (hidden)
50|Revenue||0|1|revenue|lirevenue              (hidden, no route)
51|Expenses||0|1|expenses|liexpenses           (hidden, no route)
52|Budget||0|1|budgets|libudgets               (hidden, no route)
53|Transferring Money||0|1|transferring-money|litransferringmoney   (hidden, no route)
54|Saved Payees||0|1|saved-payees|lisavedpayees (hidden)
55|Accounting Reports||0|1|accounting-report|liaccountingreport     (hidden, no route)
56|Worship & Scheduling||0|0|#|liliturgy
57|Mass  Schedule||0|1|mass-schedule|limass schedule
58|Liturgy Calendar||0|1|liturgy-calender|liliturgycalender
59|Planning and Setup||0|1|planning-setup|liplanningsetup
89||Settings/Preferences|59|2|worship-settings|liWorshipSettings
92|Worship Services||0|1|planning-setup|liWorshipServices
93||Templates|59|2|worship-templates|liWorshipTemplates
60|Teams and Roles||0|1|team-and-roles/MA==|liteamandRoles
61|Song Library||0|1|song-library|lisonglibrary
62|Mass Requests||0|1|mass-requests|limasscardrequests
63|Daily Reading||0|1|daily-reading|
64|General||0|0||
65|General Settings||0|1|general-settings|liGeneralSettings
66|Data Acquisition||0|1|data-acquisition|lidataacquisition
67|Church Health||0|1|#|lichurchhealth
87||Survey|67|2|view-survey-details|liSurvey
88||Audit Report|67|2|audit-report|liauditreport
90||Survey Form|67|2|survey-questions|lisurveyform
68|Reports||0|0||lireports
69|General Reports||0|1|#|ligeneralreports
70||Custom Reports|69|2|custom-report-details|licustomreports
71||Mailing Labels|69|2|mailing-labels|limailinglabels
72||Birthday Reports|69|2|birthday-reports|libirthdayreports
73||Family Statistics|69|2|family-statistics|lifamilystatistics
74||Member Statistics|69|2|member-statistic|limemberstatistic
75||Mass Requests|69|2|mass-request|limassrequest
76||Member Directories|69|2|member-directories|limemberdirectories
77||Member Notes|69|2|notes-report|liMemberNotesReport
95||Tags|69|2|view-tags|liTags
78|Sacramental Reports||0|1|#|lisacramentsreports
79||Baptism|78|2|baptism-report|libaptism
80||Holy Eucharist|78|2|eucharist-report|lieucharist
81||Confirmation|78|2|confirmation-report|liconfirmation
82||Matrimony|78|2|marriage-report|limarriage
83||Bereavement and Funeral|78|2|burial-report|liburial
84|Custom Report||0|1|#|licustomreport
96||Parish Member|84|2|parish-member-custom-report|liParishMemberDetailsCustomReport
97||Parish Ministries|84|2|parish-ministries-custom-report|liParishMinistriesDetailsCustomReport
```

Menu rows whose route does not exist in `AppRouting.jsx` (they open the No Access page): 99 `formcard`, 35 `priests`, 41 `commissions` (route commented out), 70 `custom-report-details` (the route is `Custom-Report-Details`, case differs), and the hidden 50, 51, 52, 53, 55. Duplicate `MenuCode` values exist (`liinstitutes` for 38 and 100; `libaptism`, `lieucharist`, `liconfirmation` reused by the report rows), and four rows have no `MenuCode`; the tab filters of New Registrations and Data Acquisition depend on these codes.

## 7. Shared dependencies

- **Users and roles:** `dbo.UserDetails`, `dbo.Roles`, `dbo.UserRoleXref` (shared with every portal and written by the people, staff and diocese areas); the EDV / SSO triggers on `dbo.UserDetails`.
- **Parish master:** `dbo.ParishDetails` (identity, address, logo, pastor, code formats, `IsManual`, `MemberRegistration`), `dbo.Diocese`; created with its default rights by the diocese / Acutis portals.
- **Other areas' endpoints used by this area's pages:** `Parish/GetParishProfile` (dashboard: tiles, pastor, banners, announcements, groups, councils, institutes, institutions); sacrament request thunks (five request views, Sacramental Register Request tab); mass request and facility request thunks (New Registrations tabs); connect cards (dashboard widget link targets); `Common/*` lookups.
- **Other areas' tables read by this area's procedures:** `Baptismdetails`, `Parish.ConfirmationDetails`, `Parish.HolyEucharistDetails`, `Parish.MatrimonyDetails`, `Parish.BereavementAndFuneralDetails`, `Parish.Families`, `dbo.Communities`, `Parish.InstituteDetails`, `Parish.InstitutionDetails`, `Parish.PastorMessages`, `Diocese.Announcements`, `AnnouncementsXref`, `Parish.ConnectCardDetails` / `ConnectCardType` / `ConnectCardShowXREF`, `dbo.Activties`, `Parish.CouncilDetails` / `CouncilMemberDetails`, `Commission` / `Commissioners`, `CommunityMembers`, `Parish.AssociateGroup` / `AssociateGroupMember` (all inside `Parish.GetParishDashboardDetails`); `Parish.SongLibrary` (reference check of a song category).
- **Files:** `wwwroot/Attachments/profile` (user photos), `wwwroot/Parish/{id}/Profile` (parish logo, read as base64 at sign-in), `wwwroot/Attachments/ParishBanner/ParishId_{id}` (banners); all public static folders.
- **Mail:** `SMPTService.SendMail` with templates of `Parish.MailSetting` (1 reset, 2 / 3 family approved / rejected, 6 / 7 member approved / rejected).
- **Encryption helpers:** `CommonMethods.EncryptValue` / `DecryptValue` (reset link, public registration link).
- **External systems (to be deferred):** SSO site (`SSOURL`, `SSOOptionCBaseURL`, `SSOConnString` session cache, cookie `OPTIONC_SECURE`), EDV / EcoSystem (`EDVURLAPI`, `EDVURL`, database `optionccom_catholicsoft`), eForms site (`eFormURL`), Acutis hand-over (`acutis.LoginTransfer`), content database for the saint of the day (`OPTConnection`, `SaintImageURL`), the Evangelizo gospel feed.

## 8. Proposed mapping rows

Format of `MAPPING.md`. New names in *italics* are proposals.

| # | Old page (route) | Old API | Old DB | New page (route) | New API | New DB | Permission | Functional | Build | Test | Notes |
|---|---|---|---|---|---|---|---|---|---|---|---|
| x.n | Sign-in `/` | `UserAuthentication/AuthenticateAsync` | `[Parish].[UserAuthentication]` | *Sign In `/sign-in`* | *`Authentication/SignIn`* | *`Parish.usp_Authentication_GetUser`* | public | Analyzed | - | - | One procedure returns user, roles, parish, menu, rights. Fix S-1, S-2 (no `TransferSSOToken`, `Role`, `LoginTransferID` in the request), parish and user id in the token, lock and enumeration rules |
| x.n | Role switch (header) | `UserAuthentication/GetRoleBaseMenu` | `[dbo].[FetchRoleBaseMenus]` | *header role menu* | *`Authentication/SwitchRole`* | *same procedure (menu by role)* | signed in | Analyzed | - | - | Only a role the user holds; a new token is issued; survives reload |
| x.n | Sidebar and page rights (every page) | `UserRights/GetAccessRights` | `[Parish].[FetchAccessRights]` | *sidebar + route guard* | *menu in `SignIn` / `SwitchRole`; `Authentication/GetMenu`* | *`Parish.usp_ModuleRight_GetAccess`* | signed in | Analyzed | - | - | Server checks the right on every Parish action; Read Only blocks writes; Deny blocks the route; every route guarded (legacy guards only `dashboard`) |
| x.n | Forgot / reset password | `UserAuthentication/SendResetEmail`, `CheckMailLink`, `Profile/ChangeUserPasswordById` (ActionId 1) | `[Parish].[CheckValidUserEmail]`, `[Parish].[GetUserMailContent]`, `[Parish].[UpdatePassword]` | *Forgot Password, Reset Password* | *`Authentication/ForgotPassword`, `Authentication/ResetPassword`* | *`Parish.usp_PasswordReset_Manage`* | public | Analyzed | - | - | Stored single-use token; fix S-4, S-5, S-6; mail provider may be Blocked |
| x.n | My profile `user-profile` | `Profile/GetUserProfile`, `UpdateUserProfile`, `UpdateUserImage` | `[dbo].[GetUserProfile]`, `[dbo].[UpdateUserProfile]` | *My Profile `/profile`* | *`Profile/Get`, `Profile/Update`, `Profile/UploadPhoto`* | *`Parish.usp_Profile_Manage`* | signed in (own record only) | Analyzed | - | - | User id from the token; file under `Doc_BasePath`; drop the constant Donation / Event / Award figures |
| x.n | Change password (profile card, `change-password`) | `Profile/ChangeUserPasswordById` (ActionId 0) | `[Parish].[UpdatePassword]` | *Change Password (in My Profile)* | *`Authentication/ChangePassword`* | *`Parish.usp_Authentication_ChangePassword`* | signed in | Analyzed | - | - | One place only; the route `change-password` is dropped |
| x.n | Sign-out | none (clears storage) | - | *header menu* | *`Authentication/SignOut`* | - | signed in | Analyzed | - | - | |
| x.n | No Access `*`, 404 `/404` | - | - | *Not Found / No Access pages* | - | - | - | Analyzed | - | - | Separate messages for "no right" and "not found" |
| x.n | Landing `admin-landing-page` ("Lock Screen") | - | - | - | - | - | - | Analyzed | - | - | Proposed Dropped: static tiles that all link to the dashboard |
| x.n | SSO entry / return (`/` in production, `/chms`), session timeout | `UserAuthentication/CHMSAutoLogin`; SSO `GetDomainByAccessToken` | SSO session cache, `[Parish].[UserAuthentication]` | - | - | - | - | Analyzed | - | - | Proposed Blocked / Deferred (integration) |
| x.n | Acutis hand-over `/auto-login` | `UserAuthentication/AuthenticateAsync` (`loginTransferID`) | `acutis.LoginTransfer` | - | - | - | - | Analyzed | - | - | Proposed Deferred |
| x.n | EDV hand-over `donation`, `event`, `volunteer`, `eforms`; `/signout`; product list in the profile menu | EDV `chms-get-access-token`; `ExternalAPI/*` | `[dbo].[GetParishList]`, `[dbo].[UpdateEdvStatusAndImportUser]`, triggers on `dbo.UserDetails` | - | - | - | 22, 23, 24, 99 | Analyzed | - | - | Proposed Deferred; menu rows kept hidden |
| x.n | Dashboard `dashboard` | `ParishDashboard/ParishDashboardDetails`, `Parish/GetParishProfile` | `[Parish].[GetParishDashboardDetails]` (+ church-profile procedure) | *Dashboard `/`* | *`Dashboard/GetDashboard`* | *`Parish.usp_Dashboard_Get`* | 1 Dashboard; tiles by 34, 5, 6, 40, 42, 43, 38, 100 | Analyzed | - | - | One call with only the shown data; widgets depend on later phases (families, ministries, institutes, connect cards, announcements) |
| x.n | Today's Gospel widget | external Evangelizo feed | - | - | - | - | 1 | Analyzed | - | - | Proposed Deferred (as Diocese 1.2) |
| x.n | Saint of the Day + `saint-of-the-day-View/:id` | `Common/GetSaintOfTheDay` | `[Content].[GetCHMSSaintofTheDay]` (other database) | - | - | - | 1 | Analyzed | - | - | Proposed Deferred (as Diocese 1.3) |
| x.n | Announcements view `news-view` | `Parish/GetParishProfile` | church-profile procedure | *Announcements (dashboard link)* | *`Announcement/GetCurrent`* | *with the communication area* | 1 | Analyzed | - | - | Built with the announcements module |
| x.n | `pastor-message-view`, `parish-activities-view` | `ParishDashboard/ParishDashboardDetails` | `[Parish].[GetParishDashboardDetails]` | - | - | - | - | Analyzed | - | - | No live link; proposed Dropped (the modules have their own pages) |
| x.n | `baptism-`, `confirmation-`, `eucharist-`, `funerals-`, `matrimony-request-view` | sacrament request APIs | sacrament procedures | - | - | - | - | Analyzed | - | - | No live link; proposed Dropped here, the workflow is covered by New Registrations > Sacramental Register Request |
| x.n | Notifications (bell, `notifications`) | `ParishDashboard/GetParishNotification`, `UpdateParishNotification` | `[Parish].[GetNofificationDetails]` | *Notifications `/notifications` + header bell* | *`Notification/GetPaged`, `Notification/GetUnread`, `Notification/MarkRead`* | *`Parish.usp_Notification_Manage`* | signed in (own rows) | Analyzed | - | - | Paged on the server; user from the token; HTML content sanitised |
| x.n | User Rights `user-rights` | `UserRights/GetRoleAndModuleAsync`, `GetUserRightsAsync`, `SaveUserRightsAsync` | `[Parish].[ManageUserRights]` | *User Rights `/administration/user-rights`* | *`UserRight/GetOptions`, `UserRight/GetByRole`, `UserRight/Save`* | *`Parish.usp_UserRight_Manage`* | 16 | Analyzed | - | - | Upsert (legacy only updates existing rows); parish from the token; decide whether Pastor (6) stays non-editable |
| x.n | User Role `user-role` | `UserRole/*` | `[dbo].[FetchUserRoles]`, `[dbo].[SaveUserRole]`, `[dbo].[DeleteUserRole]` | - | - | - | - | Analyzed | - | - | Proposed Dropped: URL-only duplicate of Data Acquisition > User Role, defective |
| x.n | General Settings `general-settings` | `ParishSetting/GetParishSettingsbyIdAsync`, `SaveParishSettingsAsync` | `[Parish].[GetParishSettingDetails]`, `[Parish].[SaveParishSettingDetails]` | *General Settings `/administration/general-settings`* | *`ParishSetting/Get`, `ParishSetting/Save`* | *`Parish.usp_ParishSetting_Manage`* | 65 | Analyzed | - | - | Prefix formats, registration link, banners; rename `IsManual`; dashboard switches dropped unless wanted |
| x.n | Data Acquisition `data-acquisition` (7 lists) | `DioceseDataAcquisition/GetSupportData`, `GetSupportDataById`, `SaveandUpdateSupportData`, `DeleteSupportData` | `[Parish].[GetSupportData]`, `[GetSupportDataById]`, `[SaveandUpdateSupportData]`, `[DeleteSupportData]` | *Data Acquisition `/administration/data-acquisition`* | *`SupportData/GetPaged`, `GetById`, `Save`, `Delete`* | *`Parish.usp_SupportData_Manage`* | 66 | Analyzed | - | - | No dynamic SQL; delete checks parish and references; User Role list creates the default rights |
| x.n | New Registrations `registers` - Family Request, Member Request | `Registration/GetFamilyAndMemberAllStatus`, `GetFamilyMemberDetailsbyFamilyId`, `GetRegisterMemberDetails`, `AprroveFamilyRegistered` | `[Parish].[GetFamilyAndMemberRegistrationDetails]`, `[ManageOnlineRegistered]`, `[GetRegMemberDetails]`, `[AprroveorRejectFamilyRegistration]` | *New Registrations `/administration/registrations`* | *`RegistrationRequest/GetPaged`, `GetById`, `Approve`, `Reject`* | *`Parish.usp_RegistrationRequest_Manage`* | 3 (+ 5, 6 for the tabs) | Analyzed | - | - | One transaction, no cursor, code from a counter; no clear-text password by mail (set-password link); depends on families / members |
| x.n | New Registrations - Mass, Sacramental Register, Facility tabs | APIs of the worship, sacrament and facility areas | their procedures | *tabs added by those modules* | - | - | 62, 8, 26 | Analyzed | - | - | Hosted here, owned by other inventories |
| x.n | Online registration `registeration-form` (+ `?parish=` landing) | `Registration/GetRegistrationData`, `GetParishListByDiocese`, `GetParishDetails`, `RegisterFamily`, `RegisterMember`, `GetRegisteredMember`, `GetRegisteredMemberById`, `SubmitRegistration` | `[Parish].[GetRegistrationData]`, `[GetRegisterParishDetails]`, `[FamilyRegistration]`, `[ManageRegistration]` | *Public Registration `/register`* | *`PublicRegistration/GetOptions`, `GetParish`, `SaveFamily`, `SaveMember`, `Submit`* | *`Parish.usp_Registration_Manage`* | public | Analyzed | - | - | Draft protected by an opaque draft key; honours the "registration link enabled" flag; abuse protection |
| x.n | Dead endpoints: `SupportData/*`, `UserManagement/*`, `ParishDashboard/GetParishDashboardSettings`, `ParishSetting/SaveParishLogoAsync` (here), `Common/GetStateDetails`, `Common/GetParishBydioceseId`, `ErrorLog/*` | - | `dbo.GetSupportData` family, `dbo.GetUserDetails` family, `[Parish].[GetDashboardSettingsbyId]` | - | - | - | - | Analyzed | - | - | Proposed Dropped; `ErrorLog` replaced by the platform logging |

## 9. Risks and questions for the owner

1. **Roles of the Parish portal.** Legacy lets any role sign in and gives a menu to 1, 6, 7, 8, 9, 10, 11, 12 (Member 10, Religious Men 8 and Religious Women 9 included, with the member template). Should the new Parish staff portal accept only the staff roles (1 Admin, 6 Pastor, 7 Staff, 11, 12 and custom parish roles) and leave members to a later member portal? This fixes the seed of `Parish.ModuleRight` and the sign-in rule.
2. **One parish per user.** Legacy has exactly one `ParishId` per user and no parish switch. Keep it (recommended), or must a staff user serve several parishes (then the token and every table need a parish selection step)?
3. **Custom roles are per parish** (`dbo.Roles.ParishId`, `TypeId = 2`). The new `dbo.Role` is shared: confirm that a parish-owned role is allowed there, or that custom roles live in a `Parish` schema table.
4. **Default rights of a new parish** are copied from template rows (`ParishId = 0`, roles 1 and 10) by the diocese / Acutis procedures. In the new system the Diocese service creates parishes: who seeds the Parish service rights (a shared procedure called at parish creation, or lazily at first sign-in)?
5. **Pastor rights.** The User Rights page hides role 6 (and 35), so a pastor's rights can never be changed. Keep that rule?
6. **Passwords for approved registrations.** Legacy generates a password and mails it in clear text. With the owner decision of 2026-11-10 (passwords stay AES-encrypted in SQL), is a clear-text mail still wanted, or a "set your password" link?
7. **Sign-in order.** Production legacy signs in only through the SSO site; the password form is the development path. The new portal will ship with its own password sign-in while SSO, EDV, eForms and the Acutis hand-over are deferred: confirm.
8. **Dashboard scope.** Only two of the six result sets of the dashboard procedure are shown, the rest comes from the church-profile endpoint, and three view pages have no link. Rebuild the dashboard as it is shown today (recommended), in step with the modules it summarises?
9. **Online registration** is a public write path that ends in portal accounts. It needs families and members first; confirm it is a late phase and not part of the foundation.
10. **`user-role`, `change-password`, `admin-landing-page`, the five request views, `pastor-message-view`, `parish-activities-view`**: proposed to drop (unreachable or duplicate). Confirm.

## 10. Not determined

- Whether `[Authorize]` really rejects a request without a token in the deployed API (`UseAuthentication` is not called explicitly; the automatic middleware of the framework version is assumed, not tested).
- The definitions of `Parish.GetDashboardSettingsbyId`, `dbo.GetUserDetails`, `dbo.UpsertUserDetails`, `Parish.BulkUpdate*`, `dbo.FetchImportStep` and the `UserProfile.*` procedures were not analysed (dead here or owned by other areas).
- `Content.GetCHMSSaintofTheDay` and the SSO / EDV services live outside `optionccom_chms` and were not read.
- The exact request body of `Registration/AprroveFamilyRegistered` and the filter fields of `GetFamilyAndMemberAllStatus` were taken from the page code, not from the DTO definitions.
- Whether the public landing page hides the registration when `MemberRegistration` is off.
- Field-level detail of the three hosted tabs of New Registrations (mass, sacrament, facility) and of the five request views: left to the inventories of the owning areas.

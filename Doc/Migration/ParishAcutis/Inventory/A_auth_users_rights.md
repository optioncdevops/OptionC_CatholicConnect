# A. Old Acutis Portal: authentication, users, user rights, profile, shell

Read-only inventory of the legacy "Acutis" admin portal for the migration to Catholic Connect (service `ParishAcutis`). Group A: sign-in, forgot / reset / change password, Acutis user administration, user rights, profile, dashboard, error pages, menu and shell.

- Frontend: `D:\Project\OptionC_CHMS\Frontend\optionc-acutis\src` (written below as `FE/`)
- Backend: `D:\Project\OptionC_CHMS\Backend\OptionC_CHMS` (written below as `BE/`)
- Procedure texts: none of the `acutis.*` procedures is in `Scripts\optionccom_chms` (that folder holds only two unrelated 2026-11-05 EDV scripts), so every definition was read with read-only `OBJECT_DEFINITION` from the legacy database `optionccom_chms` (setting `ConnectionStrings:ConnString` of `BE/CHMS.API/appsettings.json`). Columns, keys, indexes, row counts and data checks are `SELECT`s on `sys.*` and the tables named below. Nothing was written to the database.
- No secret value appears here. Where one is relevant only the setting or constant is named (`JWTSetting:SecurityKey`, `FE/constant/Common.jsx` constant `secretKey`, the passphrase inside `dbo.EncryptUserPassword`, the AES key and IV in `BE/CHMS.Framework/Helper/CommonMethods.cs`).
- Counts were taken on 2026-11-09 from the legacy database. They describe volume, not data: no name, e-mail or password of a real person is recorded.

Conventions: "client id" = the browser sends the value (from a form, the URL, or `localStorage`). **No Acutis endpoint carries `[Authorize]`**; the server never reads a user, role or scope from the Acutis JWT (section 8).

---

## 0. Scope at a glance

### 0.1 Pages and routes

| Route (`FE/appRoutes/AppRouting/AppRouting.jsx`) | Page file | Section |
|---|---|---|
| `/` (line 47-54) | `pages/auth/login.jsx` + `common/login-form.jsx`; the same file switches to Forgot Password and Reset Password forms | 1.1, 1.2, 1.3 |
| `/user-profile` (64) | `pages/auth/common/UserProfileInfo.jsx` | 1.4 |
| `/acutis-main-dashboard` (61) | `pages/dashboard/index.jsx` | 4.1 |
| `/user-details` (80) | `pages/userDetails/ViewUserDetails.jsx` | 2.1 |
| `/add-user-details` (81), `/add-user-details/:userId` (82) | `pages/userDetails/AddUserDetails.jsx` | 2.2 |
| `/user-rights` (59) | `pages/administration/user_rights/UserRights.jsx` | 3 |
| `*` (86) | `pages/NoAccess.jsx` | 4.2 |
| (not routed) | `pages/404.jsx` | 4.2 |
| shell | `layout/Layout.jsx`, `layout/partials/sidebar/*`, `layout/partials/header/*` | 5 |

Not part of group A but they reuse its session objects: `/parish-details`, `/diocese-details`, `/data-acquisition`, `/liturgy-calendar`, `/diocese-users/:id`, `/parish-users/:id`.

### 0.2 API endpoints of the scope (every call the group A pages make, plus the one that feeds the sign-in transfer)

Route pattern `api/[controller]/[action]` (`BE/CHMS.Framework/CHMSController.cs:19`). "Auth" = `[Authorize]` on the action or controller.

| # | Verb + route | Called from | Controller (file:line) | Service | Repository | Procedure | Auth |
|---|---|---|---|---|---|---|---|
| E1 | POST `/UserAuthentication/AcutisAuthenticateAsync` | `FE/redux/auth/action/AuthAction.js:7` | `BE/CHMS.API/Authentication/UserAuthenticationController.cs:167-214` (class `[AllowAnonymous]`, line 31) | `UserService.AuthenticateAcutisUserAsync` (`BE/CHMS.Service/Services/UserService.cs:187-234`) | `UserRepository.AuthenticateAcutisUserAsync` (`BE/CHMS.Repository/Repository/UserRepository.cs:128-160`) | `[Acutis].[UserAuthentication]` | none |
| E2 | POST `/AcutisAuthentication/SendResetEmail` | `ForgetPasswordAction.js:7` | `BE/CHMS.API/Areas/Acutis/AcutisAuthenticationController.cs:35-40` (class `[AllowAnonymous]`, line 14) | `AcutisService.SendResetEmailAsync` (`BE/CHMS.Service/Services/AcutisService.cs:374-432`) | `AcutisRepository.CheckValidAcutisUserAsync` (`AcutisRepository.cs:372-390`), `CommonRepository.GetAcutisMailContentAsync` (`CommonRepository.cs:78-96`) | `[acutis].[CheckValidUserEmail]`, `[acutis].[GetAcutisUserMailContent]` | none |
| E3 | POST `/AcutisAuthentication/CheckMailLink` | `ForgetPasswordAction.js:24` | `AcutisAuthenticationController.cs:47-52` | `AcutisService.SendMailLinkAsync` (`AcutisService.cs:460-493`) | none (decrypts in the service) | none | none |
| E4 | POST `/AcutisAuthentication/ChangeUserPasswordById` | `ChangePasswordAction.js:9` | `AcutisAuthenticationController.cs:58-63` | `AcutisService.ChangeAcutisUserPasswordById` (`AcutisService.cs:495-525`) | `AcutisRepository.ChangeAcutisUserPasswordById` (`AcutisRepository.cs:392-414`) | `[acutis].[UpdatePassword]` | none |
| E5 | GET `/UserDetails/GetUserDetails` | `userDetailsAction.js:9` | `BE/CHMS.API/Areas/Acutis/UserDetailsController.cs:37-49` | `AcutisUserDetailsServie.GetUserDetailsAsync` (`AcutisUserDetailsServie.cs:20-43`) | `AcutisUserDetailsRepository.GetUserDetailsAsync` (`AcutisUserDetailsRepository.cs:23-45`, ActionId 4) | `[dbo].[ManageAcutisUserDetails]` | none |
| E6 | POST `/UserDetails/SaveUserDetails` (multipart/form-data) | `userDetailsAction.js:30` | `UserDetailsController.cs:60-108` | `AcutisUserDetailsServie.SaveUserDetails` (`:68-91`) | `AcutisUserDetailsRepository.SaveUserDetails` (`:65-100`, ActionId 1) | `[dbo].[ManageAcutisUserDetails]` | none |
| E7 | GET `/UserDetails/GetUserDetailsById?id=` | `userDetailsAction.js:56` | `UserDetailsController.cs:110-124` | `AcutisUserDetailsServie.GetUserDetailsById` (`:93-117`) | `AcutisUserDetailsRepository.GetUserDetailsById` (`:102-121`) | `[dbo].[GetAcutisUserDetails]` | none |
| E8 | DELETE `/UserDetails/DeleteUserDetails?id=` | `userDetailsAction.js:73` | `UserDetailsController.cs:125-139` | `AcutisUserDetailsServie.DeleteUserDetails` (`:118-140`) | `AcutisUserDetailsRepository.DeleteUserDetails` (`:123-142`, ActionId 3) | `[dbo].[ManageAcutisUserDetails]` | none |
| E9 | GET `/AcutisUserRights/GetUserRightsSupportDataAsync?isFrom&dioceseId&parishId&roleId` | `UserRightsAction.js:9` | `BE/CHMS.API/Areas/Acutis/Administration/AcutisUserRightsController.cs:32-36` | `AcutisUserRightsService.GetUserRightsSupportDataAsync` (`AcutisUserRightsService.cs:28-45`) | `AcutisUserRightsRepository.GetUserRightsSupportDataAsync` (`:31-69`, ActionId 2) | `[Acutis].[ManageUserRights ]` (note the trailing space in the constant, `StroredProc.cs:264`) | none |
| E10 | POST `/AcutisUserRights/GetUserRightsAsync` | `UserRightsAction.js:32` | `AcutisUserRightsController.cs:43-47` | `AcutisUserRightsService.GetUserRightsAsync` (`:48-65`) | `AcutisUserRightsRepository.GetUserRightsAsync` (`:73-103`, ActionId 1) | same | none |
| E11 | POST `/AcutisUserRights/SaveUserRightsAsync` | `UserRightsAction.js:55` | `AcutisUserRightsController.cs:55-59` | `AcutisUserRightsService.SaveUserRightsAsync` (`:67-83`) | `AcutisUserRightsRepository.SaveUserRightsAsync` (`:105-124`, ActionId 3) | same | none |
| E12 | GET `/Common/GetCountryDetails` | `CommonSupportDataAction.jsx:48` | `BE/CHMS.API/Common/CommonController.cs:22-27` | `CommonService` | `CommonRepository.GetCountryDetails` (`:137-153`) | `[dbo].[GetCountryDetails]` | none |
| E13 | GET `/Common/GetStateDetailsById?CountryId=` | `CommonSupportDataAction.jsx:9` | `CommonController.cs:35-40` | `CommonService` | `CommonRepository.GetStateDetailsById` (`:173-190`) | `[dbo].[GetStateDetailsById]` | none |
| E14 | GET `/ParishInfo/GetLoginTransferID?UserId=` (sign-in-as handoff used by `/diocese-users/:id` and `/parish-users/:id`; owned by group B but it writes `acutis.LoginTransfer`) | `FE/redux/parish/action/ParishAction.js:35` | `BE/CHMS.API/Areas/Acutis/ParishInfoController.cs:55-69` | `AcutisService.GetLoginTransferIDAsync` (`AcutisService.cs:164-188`) | `AcutisRepository.GetLoginTransferIDAsync` (`AcutisRepository.cs:149-163`) | `[Acutis].[InsertLoginTransfer]` | none |

Dead calls in the Acutis app: `FE/redux/auth/action/UserProfileAction.js` defines `GET /Profile/GetUserProfile` (line 9), `POST /Profile/UpdateUserProfile` (29) and `POST /Profile/UpdateUserImage` (51, sends `isFromDiocese: true`). The slice is registered (`FE/redux/rootReducer.js:25`) but no page dispatches any of them; `Updateprofile` (AuthReducer.js:26) is unused too. The Acutis profile page uses E7 instead. Decision: drop.

Backend actions that exist in the three controllers but no Acutis page calls: none (each controller has exactly the actions in the table). The constant `CHMSActionName.AcutisAction.UserRights.GetRoleAndModuleAsync` / `GetAccessRights` (`BE/CHMS.Framework/CHMSActionName.cs:239,243`) and `ForgotPassword.CheckValidUser` / `GetUserEmail` have no action.

### 0.3 Procedures of the scope

| Proc | Used by | Result sets | Tables read | Tables written |
|---|---|---|---|---|
| `[Acutis].[UserAuthentication](@Email, @Password)` | E1 | (1) StatusCode, (2) user row (only on 200), (3) menu XML | `dbo.AcutisUserDetails`, `Acutis.ModuleFeatures`, `Acutis.ModuleRights`, functions `dbo.DecryptUserPassword` | none (no last-login update) |
| `[acutis].[CheckValidUserEmail](@Email)` | E2 | 0 or 1 row `UserId, Email` | `dbo.AcutisUserDetails` | none |
| `[acutis].[GetAcutisUserMailContent](@Email, @MailId)` | E2 | 1 row `Name, EmailID, MailSubject, MailContent` | `dbo.AcutisUserDetails`, **`Parish.MailSetting`** | none |
| `[acutis].[UpdatePassword](@Password, @CurentPassword, @UserId, @ActionId)` | E4 | 1 row `StatusCode` | `dbo.AcutisUserDetails`, `dbo.DecryptUserPassword` | `dbo.AcutisUserDetails.Password` via `dbo.EncryptUserPassword` |
| `[dbo].[ManageAcutisUserDetails](@ActionId, 28 columns)` | E5, E6, E8 | ActionId 1: one row (new id / user id / -99); 3: one row 200; 4: list then 200; 2: select by id (unused) | `dbo.AcutisUserDetails`, `dbo.Countries`, `dbo.States_Full` (action 2) | `dbo.AcutisUserDetails` |
| `[dbo].[GetAcutisUserDetails](@UserId)` | E7 | 1 row | `dbo.AcutisUserDetails`, `dbo.Countries`, `dbo.States_Full` | none |
| `[Acutis].[ManageUserRights ](@ActionId, ...)` | E9, E10, E11 | ActionId 1: grid; 2: dropdowns (3 or 4 sets); 3: `200` | `Diocese.ModuleFeatures`, `Diocese.ModuleRights`, `Parish.ModuleFeatures`, `Parish.ModuleRights`, `dbo.Diocese`, `dbo.ParishDetails`, `dbo.Roles` | `Diocese.ModuleRights`, `Parish.ModuleRights` (not `Acutis.*`) |
| `[acutis].[InsertLoginTransfer](@UserID, @DestinationUrl)` | E14 | 1 row `logId` | none | `acutis.LoginTransfer` (insert) |
| `[dbo].[GetCountryDetails]`, `[dbo].[GetStateDetailsById](@CountryId)` | E12, E13 | list `Id, Value` | `dbo.Countries` (233 rows, `IsEnabled=1`), `dbo.States_Full` (69 rows, `IsState=1`) | none |

The service layer for the three controllers is `AcutisService` (forgot password, plus Diocese and Parish methods that belong to group B), `AcutisUserDetailsServie` and `AcutisUserRightsService`. All are registered `AddTransient` (`BE/CHMS.API/ServiceExtension.cs:207-211, 276-277`). `AcutisUserDetailsServie` also carries two dead methods copied from another module (`DeleteActivitiesDetailsAsync`, `GetActivitiesSupportDataAsync`, `AcutisUserDetailsServie.cs:44-67, 141-164`) with matching dead repository methods (`AcutisUserDetailsRepository.cs:46-64, 143-168`).

### 0.4 Tables of the scope (read from `optionccom_chms`, 2026-11-09)

None has a foreign key, a trigger, a unique constraint or any index other than its clustered primary key.

| Table | Rows | PK | Columns used by group A |
|---|---|---|---|
| `dbo.AcutisUserDetails` | 5 | `PK_AcutisUserDetails` (`UserId int identity`) | `UserId`, `FirstName varchar(50)`, `MiddleName varchar(50) null`, `LastName varchar(50)`, `EMail varchar(50)`, `Password varchar(max)` (52 characters in every row: reversible encryption), `HomePhone/CellPhone/OfficePhone/Fax varchar(15)`, `Address1/Address2/City varchar(50)`, `State varchar(2)`, `Zip varchar(15)`, `Country varchar(25)`, `Disabled bit` (never used), `LastPasswordChange smalldatetime`, `CreatedByID int`, `LastLoginDate datetime` (never written), `RoleID int`, `RoleName varchar(20)`, `IsEnforcePassword int`, `IsSystemUser int`, `IsDeleted bit`, `IsActive bit` (default 0), `UpdatedBy int` (default 0, never written), `UniqueFileName varchar(max)` (photo), `Gender int` (0 male, 1 female). Column 7 was dropped at some point. |
| `acutis.LoginTransfer` | 1,372 | `PK_LoginTransfer` clustered on `LoginTransferID uniqueidentifier` (random `NEWID()`) | `LoginTransferID`, `UserID int` (the **target** Diocese or Parish user), `DestinationUrl varchar(1000)`, `InsertedDateTime datetime` (default `getdate()`), `ImpersonatingUserID int null`, `LoginMode int null` (default 0). Data: 2024-04-25 to 2026-11-04, 74 distinct target users, `DestinationUrl` empty in all rows, `ImpersonatingUserID` null in all rows, `LoginMode` 0 in all rows, rows are only removed when the portal consumes the id (1,372 unused rows remain). |
| `acutis.ModuleFeatures` | 8 | `PK_ModuleFeatures` (`FeatureID`) | `Module`, `ParentId`, `SubModule`, `MenuCode`, `RoutingUrl varchar(50)`, `DisplayOrder`, `HasSubModule` (0 header, 1 item, 2 child), `ShowinUserRight`, `Icon`, `isDelete` |
| `acutis.ModuleRights` | 13 | `PK_ModuleRights` (`RightsID`) | `FeatureID`, `RoleID`, `UserID`, **`AccessRight bit`**, `ParentId`. All 13 rows are role 1 (Admin). `FeatureID` 8, 10, 11, 12, 13 do not exist in `ModuleFeatures` (orphans). |
| `Diocese.ModuleFeatures` / `Parish.ModuleFeatures` | 41 / 106 | `FeatureID` | same shape as the Acutis one |
| `Diocese.ModuleRights` | 4,424 | `RightsID` | `FeatureID`, `RoleID`, `UserID`, `AccessRight int` (0 deny, 1 read-write, 2 read-only), `ParentId`, `DioceseId int null` (12 dioceses, 10 roles, no duplicates) |
| `Parish.ModuleRights` | 18,679 | `RightsID` | same plus `ParishId int` default 0 (30 parishes, 8 roles, **302 rows with `ParishId = 0`, 17 duplicated (FeatureID, RoleID, ParishId) groups**) |
| `dbo.Roles` | 21 | `RoleId` | `RoleId`, `RoleName`, `TypeId` (0 both, 1 diocese, 2 parish, 3 other), `DioId`, `ParishId`, `IsDelete` |
| `dbo.Diocese` / `dbo.ParishDetails` | 12 / 67 | (none on `dbo.Diocese`) | dropdown sources |
| `dbo.Countries` / `dbo.States_Full` | 233 / 69 | `ID` | `Country varchar(50)`, `IsEnabled`; `StateName varchar(25)`, `CountryID`, `IsState` (max `ID` 72) |
| `Parish.MailSetting` | 11 | `MailSettingId` | row 1 = the "CHMS Password Reset - {0}" template (294 characters), shared with the Parish portal |

Acutis data shape: 5 users (2 role 1, 2 role 2, 1 role 4; all active, none deleted, no duplicated e-mail). Roles 2 and 4 have **no** `acutis.ModuleRights` rows, so they sign in successfully and get an empty menu (F-3.2 below).

Acutis menu (the only menu data, `acutis.ModuleFeatures`, in display order): Dashboard `acutis-main-dashboard`, Administration (header), Diocese `diocese-details`, Parish `parish-details`, User Details `user-details`, Settings (header), User Rights `user-rights`, Data Acquisition `data-acquisition`. No child rows exist, so the sidebar is a flat list with two headers.

Functions: `dbo.EncryptUserPassword` / `dbo.DecryptUserPassword` (SQL scalar functions; both use a pass-phrase style reversible encryption; definitions not reproduced here because they contain the key).

---

## 1. Authentication, session, password, profile

### 1.1 Login page - route `/`, title "Catholic Manager - Login"
Files: `FE/pages/auth/login.jsx`, `common/login-form.jsx`, `FE/redux/auth/action/AuthAction.js`, `reducer/AuthReducer.js`, `FE/constant/Common.jsx`, `FE/configs/AxiosInstance.jsx`.

- UI (login-form.jsx:93-135): Email (`txtUserName`, Yup `.email("Please enter valid email address.")` + required "This field is required", `maxLength` 100, line 78-82 and 104), Password (`txtPassword`, required, `maxLength` 40, line 115), "Sign in" submit (disabled while submitting; a full-screen shared loader portal covers the page), link "Forgot Password" (login.jsx:113-119).
- API: E1 `POST /UserAuthentication/AcutisAuthenticateAsync`, body `{ userName, password }` (`UserCredentialDTO`, `BE/CHMS.Models/Input/UserCredentialDTO.cs:10-18`; the other four properties `LoginTransferID`, `TransferSSOToken`, `OrgId`, `Role` are ignored for Acutis).
- On `statusCode 200` (login-form.jsx:27-63) the page writes four localStorage keys, each AES-encrypted with CryptoJS using the passphrase constant `secretKey` (`Common.jsx:4`, hard-coded in the bundle, so this is obfuscation only): `acutisMenuList` (menu), `acutisUserDetail` (user object incl. token), `acutisUserProfie` (photo file name), `acutisToken` (JWT). It then calls `navigate("/acutis-main-dashboard")` (no reload).
- Error: any non-200 numeric status shows an error toast with `statusMessage` (lines 65-68). A rejected thunk stores the payload as `loginerror` (AuthReducer.js:47-50).
- `Common.jsx` reads the same keys once, at import (`GetMenuList`, `GetUserList`, `UserProfie`, lines 7-49), so they are frozen at the value present when the bundle loaded.

Backend chain E1: controller (`UserAuthenticationController.cs:167-214`) -> `UserService.AuthenticateAcutisUserAsync` -> `UserRepository.AuthenticateAcutisUserAsync` -> `[Acutis].[UserAuthentication]`. The repository reads StatusCode, then (only when 200) the user row into `AcutisUsers` and the menu XML, which is deserialised with `XmlSerializer` into `ModuleFeature` / `ModuleFeatureChild` (`BE/CHMS.Models/Output/UserCredentialResult.cs:60-100`); a leaf item gets `child = []` (checked by deserialising the proc's XML shape).

Status mapping in the service (UserService.cs:194-227): `200` ok; `-91` and anything unknown -> status 204 + "Username is invalid"; `-92` -> 204 + "Password is invalid"; `-93` -> status -93 + "Access Denied". The procedure itself returns only `200`, `-92` and `-99`; `-99` falls into the "unknown" branch (message "Username is invalid").

`[Acutis].[UserAuthentication]` behaviour:
- Looks up `Email = @Email AND IsDeleted = 0` (collation default, case-insensitive on this database); if no row -> `-99`.
- Password check: `dbo.DecryptUserPassword(Password) = @Password AND IsActive = 1`; **a wrong password and an inactive account both return `-92`**.
- On success: result set 1 `200`; set 2 `UserId, Name (= "LastName, FirstName"), FirstName, LastName, EMail, CellPhone, OfficePhone, Fax, Address1, Address2, City, State, Zip, Country, RoleID, RoleName, IsEnforcePassword, IsSystemUser, ImagePath (= UniqueFileName)`; set 3 the menu XML.
- The menu query (lines 68-109) runs **for every outcome** (even `-92`), joins `Acutis.ModuleFeatures` x `Acutis.ModuleRights` on the user's `RoleID` with `AccessRight IN (1,2)`; items are `HasSubModule IN (0,1)`, children `HasSubModule = 2` under `ParentId`. The role is re-read with `SELECT TOP 1 RoleID ... WHERE Email = @Email` (no `IsDeleted` filter, no `ORDER BY`).
- Nothing is updated: no `LastLoginDate`, no failed-attempt counter, no lockout. `READ UNCOMMITTED`.
- The `@Email` parameter is `nvarchar(100)` against a `varchar(50)` column (implicit conversion on every lookup; no index on `EMail` anyway).

JWT (UserAuthenticationController.cs:178-206):
- HS256. The key is `SHA256(UTF8(JWTSetting:SecurityKey))` truncated to 16 bytes (lines 180-186, 201) - **different from the key the API validates with** (`BE/CHMS.API/Program.cs:44, 60`: ASCII bytes of the full setting). A token issued here would fail validation on any `[Authorize]` endpoint. Nothing in the Acutis API validates it, so the defect is hidden.
- Claims: `Name` ("Last, First"), `Role` = `PrimaryRoleID` (lines 194-197). The procedure returns `RoleID`, not `PrimaryRoleID`, so `AcutisUsers.PrimaryRoleID` (`BE/CHMS.Models/Input/AcutisUsers.cs:31`, `Int16`) is always 0: the role claim is always `"0"`. `Email` claim added. **No UserId claim.** `Expires = DateTime.Now.AddDays(1)`, no refresh, no revocation.
- Any exception in the block returns `401 Unauthorized` with an empty body (lines 208-212). The frontend interceptor swallows 401 (see 5.4), so the login page then crashes in the reducer.
- The response `resultData` is `{ objUserDetail { ..., token }, objModuleFeature[], statusCode }`; JSON names are camelCase.

Validation, as in Program.cs:49-65: signing key checked, issuer and audience not, `ClockSkew = 0`, `RequireHttpsMetadata = false`. Swagger UI is on in Production (Program.cs:139). CORS origins from `JWTSetting:AllowOrigin`.

### 1.2 Forgot password - form inside `/` (state `showForgetPassword`)
Files: `pages/auth/common/ForgotPassword.jsx`, `ForgetPasswordAction.js`, `ForgetPasswordReducer.js`.

- UI: Email (`txtEmail`, `.email`, required "This field is requireds." (typo, line 58), `maxLength` 100), button "Send Mail", link "Return to Sign in" (login.jsx:124-134).
- API: E2 `POST /AcutisAuthentication/SendResetEmail`, body `{ Email }` (`ResetEmailDTO`: `Email` `[Required, MaxLength(50), EmailAddress]`, `IsFromDiocese` short, `UserCredentialDTO.cs:21-28`). The `[ApiController]` attributes return a 400 for a bad e-mail; the rejected thunk shows nothing (`ForgetPasswordReducer.js:35-37`).
- Result handling (ForgotPassword.jsx:33-49): 200 -> sweetalert "An email has been sent from CHMS Catholic Manager. Please check your spam/junk folder ..." then back to the login form; 204 -> toast "Email does not exist" (user enumeration); 500 -> "Try Again".
- Chain: `AcutisService.SendResetEmailAsync` -> `CheckValidAcutisUserAsync` (`[acutis].[CheckValidUserEmail]`: `SELECT UserId, Email ... WHERE Email = @Email`, no `IsDeleted` / `IsActive` filter, returns more than one row if the e-mail repeats) -> builds the link -> `GetAcutisMailContentAsync` (`[acutis].[GetAcutisUserMailContent]`, template id `MailId = 1` hard-coded in the service, line 386; read from `Parish.MailSetting`, the Parish portal's own table) -> `string.Format(content, name, link)` and subject `string.Format(subject, DateTime.Now)` -> `SMPTService.SendMail` (sends only when `SMTPMailConfig:SendMailFlag = "1"`; otherwise returns false and the user sees status 500).
- **The response `resultData` is the full `UserMailContent` including `MailContent` with the reset link** (AcutisService.cs:401). Anyone calling E2 receives the link in the HTTP response.
- Link (`GeneratePasswordResetLink`, `AcutisService.cs:439-453`): `{AppSettings:AcutisBaseURL}?UserID=<AES(userId)>&Time=<AES(now+1h)>`. `CommonMethods.EncryptValue` is AES with a key and IV hard-coded in source (`CommonMethods.cs:107-143`), deterministic, no MAC, `/` replaced by a heart character. `IsFromDiocese` is accepted and ignored.

### 1.3 Reset password form - same route, `/?UserID=&Time=`
- login.jsx:51-59: when both query values exist the page dispatches E3 `POST /AcutisAuthentication/CheckMailLink` `{ UserId, DateTime }` (`CheckmailDTO`, both `required`). Service (`AcutisService.cs:460-493`): decrypts both, `DateTime.Parse`, and returns `statusCode 200` with `resultData = <decrypted userId>` when the expiry is in the future; expired -> 500 (page toasts "Mail Link expired", login.jsx:45-49); empty values -> status 203; any decrypt or parse exception is caught and logged and the response keeps its default `statusCode 0` (the page shows nothing and falls back to the login form).
- The form (`ResetPassword.jsx`, shown when `ForgetPassword.UserId > 0`, login.jsx:93): "Minimum requirements" text, New Password (`PwdTextbox`, `maxLength` 40; Yup `.min(2,"Too Short!")`, `.max(50)`, regex `^(?=.*\d)(?=.*[a-z])(?=.*[A-Z])(?=.*[!@#$%^&*()_+}{"':;?/>.<,])(?!.*\s).{8,}$` "Password does not meet requirements.", required), Confirm Password (`oneOf` new password, "Passwords must match", required), button "Update Password".
- Submit: E4 `POST /AcutisAuthentication/ChangeUserPasswordById` `{ UserId: <from CheckMailLink>, Password, CurentPassword: "", ActionId: 1 }` (ResetPassword.jsx:33-40). On 200 login.jsx:32-43 toasts "Password Changed Successfully", clears state and goes to `/`.
- `[acutis].[UpdatePassword]` with `@ActionId = 1` (lines 15-28): if the user exists `UPDATE dbo.AcutisUserDetails SET Password = dbo.EncryptUserPassword(@Password) WHERE UserID = @UserId` and returns 200, otherwise 500. **No current password, no link token, no expiry is checked.** The server never receives the link; it receives only a user id and the client-chosen `ActionId`.
- Status mapping in the service (AcutisService.cs:499-522): 200 success; `-92` "Password is invalid"; `-99` password exists; anything else 500. The repository swallows exceptions and returns 0 (-> 500 "Failed").

### 1.4 User profile - route `/user-profile` (header menu "Profile")
File: `pages/auth/common/UserProfileInfo.jsx`.

- Loads `GET /UserDetails/GetUserDetailsById?id=<userId>` (E7) with the id taken from the Redux login object or, after a reload, from the frozen `GetUserList` (lines 29-32, 106-108). The response includes the decrypted password and is kept in the Redux store (`userdetails.UserData`).
- Left card: photo `{apiBase}/AcutisUsers/Profile/{uniqueFileName}` (fallback `NoProfileImage.png` on error), full name, role name (line 118, 127-133).
- Panel "Account Information": User Name (read-only e-mail), Current Password (`type=password`, required "This field is required", `maxLength` 40), New Password (`PwdTextbox`, `.min(8,"Please enter at least 8 characters.")`, `.max(40,"Too Long!")`, same strong-password regex as above, required), Confirm Password (`oneOf`, "Passwords do not match.", required). Extra client rule: new password equal to current -> warning "New password is the same as the current password" (lines 55-64). Button "Change Password".
- Action: E4 with `{ UserId, CurentPassword, Password }` (`ActionId` omitted -> 0 -> the "change" branch). `[acutis].[UpdatePassword]` else-branch (lines 29-53): checks `DecryptUserPassword(Password) = @CurentPassword` for that `UserId` (else `-92`), then rejects the same password (`-99`), else updates and returns 200. The result toast (lines 75-104): 200 "Password changed successfully" (form reset), -99 and -92 warnings, 500 "Password change failed".
- Panel "Contact Information" (read-only text from E7): First Name, Middle Name, Last Name, Gender (`genderName`), Contact No. (`cellPhone`), Office Contact No., Address 1, Address 2, City, State (`stateName`), Country (`countryName`), Email (mailto). Missing values show "No Data".
- There is no profile edit and no photo change; the dead `/Profile/*` actions (0.2) were never wired in.

---

## 2. Acutis user administration

### 2.1 User list - route `/user-details`, title "User Details"
File: `pages/userDetails/ViewUserDetails.jsx`, redux `userDetailsAction.js`, `userDetailsReducer.js`.

- Button "Add User" -> `/add-user-details`.
- Grid (`CommonDataTable`, columns lines 39-86): action column (Edit pencil, Delete), Name (`fullName` = "Last, First"), Email (`eMail`), Phone (`officePhone`), Role (`roleName`), Status (`statusName` "Active" / "Inactive"). Excel / PDF names `User_Details`; `enableTableHeader=false`. All rows are fetched at once and handled in the browser (5 rows today).
- Edit -> `/add-user-details/<base64(id)>` (`useEncryption.js`: `btoa`, not a security measure). Delete -> `AlertDialog("Are you sure to delete this record?", "warning")` -> E8; 200 -> toast "Deleted successfully" and refetch.
- The Edit and Delete buttons are `disabled={row.original.IsReferred === 1}` (lines 54, 59): the result has no `IsReferred` column and the property would be camel-cased anyway, so they are never disabled.
- Data: E5 -> `ManageAcutisUserDetails @ActionId = 4`: `SELECT ... FROM dbo.AcutisUserDetails WHERE IsDeleted = 0` with **`dbo.DecryptUserPassword(Password) AS Password` for every row**, `FullName = CONCAT(LastName, ', ', FirstName)`, `RoleName` from a `CASE` on `RoleID` (1 Admin, 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical, else ''), `StatusName` from `IsActive`; then a second result set `200`. The repository reads only the first set into `StaffDirectoryModel` (`AcutisUserDetailsRepository.cs:36`); the service tests `staffDirectoryModelsList != null || staffDirectoryModelsList != null` (the same operand twice, `AcutisUserDetailsServie.cs:26`).
- Redux: `UserData` holds the list (reducer line 37) **and** the single user fetched by E7 (line 59); the list effect refetches on mount and on every `Success` change.

### 2.2 Add / Edit user - routes `/add-user-details`, `/add-user-details/:userId`, title "Add User Details" / "Edit User Details"
File: `pages/userDetails/AddUserDetails.jsx` (677 lines).

Edit mode: the route id is `atob`-decoded (`useEncryption.js:2-14`); `getUserDetailsById` (E7) is dispatched and the values copied into the form (lines 202-235); the photo preview is `{apiBase}/AcutisUsers/Profile/{uniqueFileName}` (line 231).

Fields (Yup schema, lines 93-154) - panels Basic Information, Address Details, User Account:

| Field (name) | Label | Rule | Input limits |
|---|---|---|---|
| `profileImage` | Upload Image | optional; PNG / JPEG / JPG only (`ImageUpload.jsx:39`), <= 1,024 KB (line 40) else warning toast; a delete icon clears it | client only |
| `txtFirstName` | First Name | required | `maxLength` 50, letters and spaces only (`LettersOnly` key filter) |
| `txtMiddleName` | Middle Name | optional (the control is flagged `mandatory` but the schema has no rule) | 50, letters only |
| `txtLastName` | Last Name | required | 50, letters only |
| `rdGender` | Gender | required; radio Male = 0, Female = 1 | |
| `txthomephone` | Home Phone | optional, mask `(000) 000-0000` | |
| `txtcellphone` | Mobile Number | required, >= 10 digits ("Please enter minimum  10 digits") | mask |
| `txtofficephone` | Work Phone | required, >= 10 digits | mask |
| `txtaddress1` | Address Line 1 | required | `maxLength` 150 |
| `txtaddress2` | Address Line 2 | optional | 150 |
| `txtcity` | City | required, letters only on key press | 25 |
| `ddlstate` | State | required; list from E13 for the chosen country | |
| `txtzipcode` | Zip Code | required, `^\d{5}(-\d{4})?$` ("Zip code must be 5 digits. Please enter 5 digits or in the format of zip+4."), US format for every country | |
| `ddlcountry` | Country | required, default `1` (line 84), list from E12 | |
| `txtemail` | Email | required, `.email` | `maxLength` 255 |
| `txtPassword` | Password | **create only**: required, min 8, regex `^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$` (lines 134-144); on edit `Yup.mixed().notRequired()` | `maxLength` 50 |
| `txtConfirmPassword` | Confirm Password | create only: required, equals password; none on edit | 50 |
| `ddlUserRole` | User Role | required number; **hard-coded list** (lines 253-259): 1 Admin, 2 Member Service, 3 Developer PM, 4 Developer, 5 Clerical | |
| `rdStatus` | Status | radio Active = 1 (default), Inactive = 0 | |

- Buttons: "Save" (`useFormRequiredToast`: runs Formik submit, then shows a toast "Please fix the following errors:" with one line "{label} is required." per invalid field, built with `dangerouslySetInnerHTML` from label text), "Cancel" -> `/user-details`.
- Submit (lines 155-182) builds `{ userId, createdBy: <login user id from client>, firstName, middleName, lastName, gender, homePhone, cellPhone, officePhone, address1, address2, city, state, zip, country, email, password, roleId, activeStatus, profileImage }` and posts it as `multipart/form-data` (E6). `password` is `null` on edit (axios turns it into an empty string, which MVC binds back to null).
- Result (lines 237-250): 200 -> toast "Saved successfully" and `/user-details`; -99 -> warning with `statusMessage` ("Email already exists"); 500 -> "Unable to save".

Backend E6 (`UserDetailsController.cs:60-108`):
1. `SaveUserDetails(userInfo)` -> `ManageAcutisUserDetails @ActionId = 1` (repository passes 20 parameters; `@UserId` from the client).
2. If `StatusCode > 0` and a photo was posted: creates `wwwroot/AcutisUsers/Profile` if missing, builds the name `{original file name}_{userId}_{MM_dd_yyyy_hh_mm_ss}{original extension}` (line 87, 12-hour clock, no AM/PM), writes the stream, sets `userInfo.UniqueFileName` and `userInfo.UserId`, and **calls `SaveUserDetails` a second time** with the same object (including the plaintext password) so the file name is stored. A failure of the second call is not reported.
3. Any exception is logged and `Ok(result)` is returned (an empty `ResultArgs`, status 0, on a failed first call).
- Service mapping (`AcutisUserDetailsServie.cs:68-91`, no try/catch): result > 0 -> 200 "Saved Successfully."; -99 -> `AlreadyExist` (-99) + "Email already exists"; else 500 "Unable to save the information.".

`[dbo].[ManageAcutisUserDetails]` ActionId 1 (the single procedure serves list, save, delete; its parameter list copies the table, 28 parameters):
- **Insert** (`@UserId = 0`): duplicate test `EMail = @EMail AND IsDeleted = 0` (the test ignores `IsActive`) -> `-99`; else insert with `Password = dbo.EncryptUserPassword(@Password)`, `CreatedByID = @CreatedByID`, `IsEnforcePassword = 0`, `IsSystemUser = 0`, `IsDeleted = 0`, **`IsActive = 1` as a literal** (the Status radio is ignored), `RoleName = @RoleName` (never sent, so NULL), `Gender`, `UniqueFileName`; returns `SCOPE_IDENTITY()` as `StatusCode`.
- **Update** (`@UserId > 0`): rewrites **every** column from the parameters, so values the form does not send are overwritten: `Fax = NULL`, `RoleName = NULL`, `LastLoginDate = NULL`, `LastPasswordChange = NULL`, `Disabled = 0`, `IsEnforcePassword = 0`, `IsSystemUser = 0`, `CreatedByID = @CreatedByID` (the editor replaces the creator); `Password` re-encrypted only when the parameter is not NULL; `UniqueFileName` kept when NULL; `IsActive = @ActiveStatus`. **No duplicate-e-mail check on update.** Returns `@UserId` even when no row matched. `UpdatedBy` is never set.
- Parameter widths are narrower than the form: `@Address1/@Address2/@City varchar(50)` (form allows 150 for the two address lines), `@EMail varchar(50)` (form 255), `@State varchar(2)` (receives a state id; the highest id is 72 so it fits today), `@Country varchar(25)`, `@Password varchar(50)` (the login input stops at 40). An over-length value raises a truncation error, caught in the repository and returned as "Unable to save".
- ActionId 2 (select by id) is unused (E7 uses `GetAcutisUserDetails`); both return the decrypted password.

Delete E8: `ManageAcutisUserDetails @ActionId = 3` runs `UPDATE ... SET IsDeleted = 1 WHERE UserId = @UserId AND IsDeleted = 0` and always selects 200. The service sets 200 "Success" whenever the repository returned an object (`AcutisUserDetailsServie.cs:123-133`, always true), so a failed delete is reported as success. No guard against deleting the signed-in user or the last Admin.

`GetAcutisUserDetails` (E7): same columns as the list plus `GenderName` (`CASE Gender WHEN 0 THEN 'Male' ELSE 'Female'`), `CountryName` and `StateName` by `LEFT JOIN` on `dbo.Countries.ID = u.Country` and `dbo.States_Full.ID = u.State` (varchar vs int, implicit conversion).

---

## 3. User rights - route `/user-rights`, title "User Rights"
Files: `pages/administration/user_rights/UserRights.jsx`, `redux/administration/userRights/{action,reducer}`.

**What the page really manages:** the menu rights of the **Diocese** and **Parish** portals (`Diocese.ModuleRights`, `Parish.ModuleRights`) per role and diocese / parish. It does not touch `acutis.ModuleRights`, so nothing in the Acutis UI can change the Acutis menu or give a new Acutis role any menu (F-3.2).

Filter bar (lines 221-276): Portal (`IsFrom`, mandatory, options Diocese = 1, Parish = 2, constant `PortalData` lines 37-40), Diocese (mandatory, from the support data), Parish (mandatory, shown only when Portal = Parish), Role (mandatory), Main Menu (optional, "Select"), button "Filter" (`handleSubmit(e, 1)`).
Grid (lines 278-477, plain MUI table, no paging): S.No, Category (`mainModule`), Main Menu (`module`), Sub-Menu (`subModule`), Access Rights. Rows with `hasSubModule = 0` get two radios (Access = 1, Denied = 0); other rows three: Read/Write = 1, Read Only = 2, Deny = 0. Picking a value for a main-menu row (`isMainMenu = 1`) copies it to its children (handleChange, lines 80-96). "Save" appears when the grid has rows (`handleSubmit(e, 2)`); empty grid text "No data available".
Validation (lines 109-118): `IsFrom`, `DioceseId`, `ddlRole` required (message "This field is required."), `ParishId` required when `IsFrom = 2`. Invalid submit -> toast "Please fill the required fields" (lines 209-217).

Calls:
1. E9 on mount and on every change of Portal, Diocese, Parish or Role (effect lines 140-161) with `{ isFrom, dioceseId (0 when empty), parishId (0 when empty), roleId }`.
   `[Acutis].[ManageUserRights ] @ActionId = 2`: for Portal 1 returns (a) `SELECT DioceseID AS Id, DioName AS Value, * FROM dbo.Diocese WHERE ISNULL(Isdeleted,0) = 0`, (b) `dbo.Roles` (`TypeId IN (0,1)`, `DioId IN (0,@DioceseId)`, `ParishId = 0`, also `SELECT *`), (c) main menus `Diocese.ModuleFeatures` (`ParentId = 0 AND HasSubModule = 1`) **that already have a rights row for that role and diocese** (`LEFT JOIN ... WHERE mr.RoleID = @RoleID AND mr.DioceseId = @DioceseId`, i.e. an inner join); for Portal 2 returns dioceses, parishes of the diocese (`dbo.ParishDetails`, not deleted, active), roles (`TypeId IN (0,2)`, `DioId = 0`, `ParishId IN (0,@ParishId)`) and the main menus with an existing rights row. The repository reads the sets in order (`AcutisUserRightsRepository.cs:48-59`).
2. "Filter" -> E10 body `{ RoleID, ModuleNo, DioceseId, ParishId, IsFrom }` (`UserRightslistDTO`). `@ActionId = 1`: Portal 1 / `@ParentID = 0` joins `Diocese.ModuleFeatures` to `Diocese.ModuleRights` with an **inner join** on role and diocese (a role with no rows for this diocese returns nothing); with a main menu selected it returns that menu and its children with a left join. Portal 2 uses left joins and `ISNULL(AccessRight, 1)` (missing rows show as Read/Write). Columns: `SNo` (`ROW_NUMBER() OVER (ORDER BY (SELECT 1))`, not the display order), `FeatureID`, `IsMainMenu`, `ParentId`, `MainModule`, `Module`, `HasSubModule`, `SubModule`, `Accessibility`. The page keeps `FeatureID` list and rights in two parallel state objects (tempRoles, selectedValues).
3. "Save" -> E11 body `{ UserRoleID, ModuleNo, FetureIds: "id, id, ...", Rights: "0, 1, 2, ...", IsFrom, DioceseId, ParishId }` (typo `Feture` is part of the contract; the lists are joined with ", "). `@ActionId = 3`: `WHILE @FetureIds <> ''` pops id and right pairs with `dbo.System_PopString`; for each pair `UPDATE ... SET AccessRight = @Access WHERE FeatureID, RoleID, DioceseId|ParishId`, else `INSERT` a row copying `ParentId` from the feature with `UserID = 0`. The insert **omits `DioceseId` / `ParishId`**, so new rows get `NULL` / `0` and never match the filters again (302 such rows exist in `Parish.ModuleRights`). Portal 2 has `SELECT 200` inside the loop (one result set per pair; `ExecuteScalar` reads the first). Portal 1 selects 200 after the loop. No transaction, no check that the role, diocese and parish belong together. The service answers success when the scalar is > 0 (`AcutisUserRightsService.cs:72`), so an empty id list is "Unable to save".
Result: `result === 200` -> toast "Saved successfully"; `500` -> "Unable to save" (the 500 is never cleared, so the toast re-fires on the next store change, lines 164-177). The grid is not refetched after save.

Other page defects: the initial Role is read from `state.UserRights.Module`, a slice field that is never filled (reducer initialState, `Module: []`), so it is always empty (line 103); `Yup ... when` and the form `enableReinitialize` are fine for Yup 0.32 (checked the installed version). The imports use a different case from the folders (`@/redux/Administration/UserRights/Action/...` vs `redux/administration/userRights/action`, lines 25-26), which only builds on a case-insensitive file system.

---

## 4. Dashboard and error pages

### 4.1 Dashboard - route `/acutis-main-dashboard`
`pages/dashboard/index.jsx` renders only `<h3>Dashboard</h3>`. No API call. It is the post-login landing page and the menu item "Dashboard" (`acutis.ModuleFeatures` FeatureID 1). Placeholder: nothing to migrate beyond an empty home page (decision D-A8).

### 4.2 No-access / not-found pages
- `pages/NoAccess.jsx` is the catch-all route (`AppRouting.jsx:86`, inside the layout). Text "Page not found - The page you are looking for might have been removed had its name changed or is temporarily unavailable." (typo kept from the template) and a "Go to homepage" link to `/dashboard`; **`/dashboard` is not a route**, so the link lands on the same page again. The `ErrorImage` import is unused.
- `pages/404.jsx` (full-screen version, link to `/`) is not imported by any route.
- Neither page tells the user that access is denied: routes are not permission-checked (section 6).

---

## 5. Shell: session, menu, sidebar, header, routing

### 5.1 Session objects (`FE/constant/Common.jsx`, 49 lines)
Three module-level constants evaluated once when the bundle loads: `GetMenuList` (`acutisMenuList`), `GetUserList` (`acutisUserDetail`), `UserProfie` (`acutisUserProfie`), each decrypted with the constant `secretKey`; `UserProfie` has a try/catch, the first two do not (a corrupted value throws at import and blanks the app). The token key `acutisToken` is read in the Axios interceptor. Who uses what: `GetUserList.userId` feeds audit ids in other pages (`FE/pages/diocese/ViewDiocese.jsx:69` `acutisUserId`, `AddDioceseForm.jsx:242`, `AddParishDetails.jsx:61`, `AddLiturgyCalendarReading.jsx:51`, `ImportReading.jsx:64`, this group's `AddUserDetails.jsx:58-61`, `UserProfileInfo.jsx:29-32`), `GetUserList.dioceseID` / `.name` / `.imagePath` header and data-table exports (`CommonDataTable.jsx:36, 316`, `ParishAction.js:56, 94`).

### 5.2 Menu building
- Source of truth: the `objModuleFeature` array returned by E1 (XML of the proc). `sidebar/index.jsx:65-71` and `sidebar/MobileMenu.jsx:80-86` pass `data.userdata.objModuleFeature` (Redux, current session) or `GetMenuList` (after a reload) to `Navmenu.jsx`.
- `Navmenu.jsx:53-137`: item without children and not a header -> `NavLink` with icon class (`fa-solid ...` from `Icon`) and title; `isHeadr = 1` -> a label; items with children -> collapsible group, children rendered from `childtitle` / `childlink`; the active group follows the URL. The sidebar title is "Administration System" (header/index.jsx:94).
- `FE/constant/menuItems.js` (635 lines: `menuItems` and `topMenu`) is a static **Diocese portal** template (headers "Diocese", "Module", "Church Profile" ...). The Acutis build imports it in `sidebar/MobileMenu.jsx:4` (unused) and `header/Tools/HorizentalMenu.jsx:2` (`topMenu`, used only when the horizontal layout is switched on in the theme settings). Dead for Acutis.
- The menu does not restrict the routes: all routes exist for every signed-in or anonymous visitor (5.4).

### 5.3 Header / profile / logout
- `header/index.jsx` renders logo (mobile), the title, dark-mode switch, `Profile` (width >= md) or the mobile menu button. Language, messages, notifications, search are commented out.
- `header/Tools/Profile.jsx`: avatar from `{apiBase}/AcutisUsers/Profile/{imagePath}` with `NoProfileImage` fallback, name from the Redux user or frozen `GetUserList.name` (line 39-42), dropdown with **Profile** (`/user-profile`) and **Sign out** (lines 58-96). Sign out dispatches `handleLogout` and `navigate("/")`.
- `handleLogout` (`AuthReducer.js:18-25`) removes `isAuth`, `MenuList`, `UserProfie`, `UserDetail`, `Token` - **none of the keys the app writes** (`acutisMenuList`, `acutisUserDetail`, `acutisUserProfie`, `acutisToken`). After sign out the user data and token stay in localStorage; the page is not reloaded, so the frozen constants of 5.1 still hold the previous user for the whole tab session.
- The Acutis app has no link to the Parish / Diocese portals in the header (the legacy Diocese portal has an ecosystem menu; this one does not). The hand-off to those portals is the "Sign-In" icon of `/diocese-users/:id` and `/parish-users/:id` (E14 then `window.open("{SSOURL}diocese-auto-login?token=<LoginTransferID>")` or `parish-auto-login`, `FE/pages/diocese/DioceseUsers.jsx:31-37`, `ParishUsers.jsx:31-37`). `Config.jsx` still defines the older `ParishURL` / `DioceseURL` auto-login URLs (only `SSOURL` is used). Config hard-codes the API base `baseURL` (an https host name; a localhost line is commented out).

`[acutis].[InsertLoginTransfer]`: `INSERT INTO acutis.LoginTransfer (LoginTransferID, UserID, DestinationUrl) VALUES (NEWID(), @UserID, @DestinationUrl)` then `SELECT cast(@LoginTransferID as varchar(100)) AS logId`. The target `@UserID` is whatever the client sent; `DestinationUrl` is never supplied; `ImpersonatingUserID` is never filled, so there is no record of which Acutis user performed the hand-off. The consumer (Parish / Diocese `AuthenticateAsync` with `loginTransferID`) deletes the row and signs in without a password (see the Diocese inventory, 1.1).

### 5.4 Routing, guards, HTTP client
- `AppRouting.jsx`: `/` is Login; everything else is under `<Route path="/*" element={<Layout />}>` with no guard. `PrivateRoutes.jsx` (13 lines) refers to undefined variables `isAuthenticated` and `userinfo` and is not used. There is no redirect to login when the token is missing, no redirect to the dashboard when already signed in, and no per-route permission check. Typing `/user-rights` in the address bar opens the page for anyone.
- `Layout.jsx` always shows Header, Sidebar, Settings (theme customiser), Footer; the sidebar menu is empty without session data.
- `AxiosInstance.jsx`: base URL and `content-type` from `Config()`; request interceptor sets `Authorization: Bearer <value of acutisToken>` (lines 9-11) - the stored value is the **AES-encrypted** token, never decrypted, so even a valid token would be sent in unusable form; response interceptor returns `response.data`; on no response -> toast "Network Error"; on 403 -> `localStorage.removeItem()` with no key (line 32, a no-op) and the promise resolves with `undefined`; on 401 nothing is returned (also `undefined`; lines 34-54 are commented-out code); every other error is rejected. Callers then read `.resultData` of `undefined` (for example `AuthReducer.js:38`), which throws inside the reducer.
- Imports with wrong case also exist in `AppRouting.jsx` (`@/pages/Parish/ViewParishDetails` vs folder `parish`, `@/pages/dataAcquisition/...` vs `DataAcquisition`); Windows only.

---

## 6. Permissions

| Item | Legacy behaviour |
|---|---|
| Roles | `dbo.AcutisUserDetails.RoleID` 1 to 5 (Admin, Member Service, Developer PM, Developer, Clerical) hard-coded in the form and in two procedures; the ids overlap with `dbo.Roles` (4 = Bishop there) but are unrelated. Only role 1 has menu rights. |
| Menu | per role from `acutis.ModuleRights` (`AccessRight` is a `bit`, 1 = shown), maintained by hand in the database; no screen edits it. |
| Page / route | none. The menu hides items; the router and the API allow everything. |
| Read only | none for Acutis (`AccessRight = 2` is possible only in the Diocese / Parish rights, where the page offers it; the Acutis `bit` cannot store it). |
| Who may manage users or rights | everyone who can reach the URL (no authentication on the API). |
| Ownership checks | none: the user id of profile, edit, delete and password change is client-supplied. |

---

## 7. Messages and status codes in use

- UI messages (hard-coded in the pages): "Saved successfully", "Deleted successfully", "Unable to save", "Password Changed Successfully", "Password changed successfully", "Incorrect current password", "Password change failed", "Email does not exist", "Try Again", "Mail Link expired", "Network Error", "Please fix the following errors:", "Please fill the required fields", "Are you sure to delete this record?", image warnings ("Please choose only .png, .jpeg,.jpg file formats", "Image size is too large (select an image less than or equal to 1024 KB)"). Casing and wording are inconsistent ("Password Changed Successfully" at login, "Password changed successfully" in the profile).
- API texts (`BE/CHMS.Framework/MessageCatalog.cs`): `Success`, `Failed`, `ListSuccess`, "Unable to get the record.", `SaveSuccess` "Saved Successfully.", `SaveFailed` "Unable to save the information.", `EmailExist` "Email already exists", `UserNameNotExists` "Username is invalid", `PasswordIncorrect` "Password is invalid", `AccessDenied` "Access Denied".
- Codes used in this scope: 200 ok, 500 failed, 204 not found / login failure, 203 exist, -99 e-mail exists / password same, -92 wrong password, -93 access denied. Several different meanings share one number (`-99` is "e-mail exists" for users and "same password" for passwords and "unknown user" in the login procedure; `204` is "login failed" and "list empty"). The frontend branches on the numbers, not on the message.

---

## 8. Security defects (S)

| # | Defect | Where |
|---|---|---|
| S-1 | **No authentication anywhere in the Acutis API.** None of the 14 actions has `[Authorize]`; `AcutisAuthenticationController` is explicitly `[AllowAnonymous]`. Anyone on the network can list all Acutis users, create an Admin, edit or delete users, change role rights of any diocese or parish, and read every list. The JWT is issued but no Acutis action requires it. | `AcutisAuthenticationController.cs:14`, `UserDetailsController.cs`, `AcutisUserRightsController.cs`, `ParishInfoController.cs`, `CommonController.cs` (grep: no `[Authorize]` in `Areas/Acutis`) |
| S-2 | **Anyone can reset any Acutis user's password.** E4 with `ActionId = 1` updates the password of the given `UserId` with no current password, no link token and no check that a reset was requested; the client chooses `ActionId` (`ProfileDTO.cs:10`). User ids are small integers. | `[acutis].[UpdatePassword]` lines 15-28; `AcutisAuthenticationController.cs:58-63` |
| S-3 | **The reset link is returned in the HTTP response** of E2 (`ResultData = Response`, the mail content). Combined with S-2 it is moot, on its own it defeats the e-mail proof. | `AcutisService.cs:401` |
| S-4 | The reset link is reversible AES with a key and IV hard-coded in source, deterministic, no authentication code, valid for 1 hour and reusable; the server does not use it when the password is changed. | `CommonMethods.cs:107-175`, `AcutisService.cs:439-453, 460-493` |
| S-5 | **Plaintext passwords are returned** by the list (E5) and by get-by-id (E7) for every user (`dbo.DecryptUserPassword(Password) AS Password`) and kept in the Redux store; the form discards the value. Passwords are stored with reversible encryption (pass-phrase functions) and travel to SQL in clear text as parameters. | `ManageAcutisUserDetails` ActionIds 2 and 4, `GetAcutisUserDetails`; `dbo.EncryptUserPassword` / `DecryptUserPassword` |
| S-6 | **Impersonation of any Diocese / Parish user.** E14 is anonymous and takes the target `UserId` from the query; the transfer GUID signs into the portal without a password, has no expiry, records no actor, and 1,372 unused ids stay in the table. | `ParishInfoController.cs:55-69`, `[acutis].[InsertLoginTransfer]`, `acutis.LoginTransfer` |
| S-7 | JWT defects: signed with a derived 128-bit key that the API's own validator does not use (never validates); role claim always `"0"`; no user id claim; 1-day lifetime without refresh; signing secret committed in `appsettings.json` (setting `JWTSetting:SecurityKey`). | `UserAuthenticationController.cs:180-206`, `Program.cs:44-60`, `AcutisUsers.cs:31` |
| S-8 | Client storage: token, user object and menu in localStorage "encrypted" with the passphrase constant `secretKey` shipped in the bundle (obfuscation only); the **encrypted** token is what is sent as Bearer; sign out deletes the wrong keys; no route guard; `PrivateRoutes.jsx` is broken and unused. | `Common.jsx:4`, `login-form.jsx:34-59`, `AxiosInstance.jsx:9-11`, `AuthReducer.js:18-25` |
| S-9 | User enumeration: login says "Username is invalid" vs "Password is invalid"; forgot password says "Email does not exist"; a deactivated user is told "Password is invalid". | `UserService.cs:207-216`, `ForgotPassword.jsx:37-41` |
| S-10 | No lockout, rate limit or failed-attempt counter on sign-in; E4's change branch lets an anonymous caller brute-force any user's current password by id. | `[Acutis].[UserAuthentication]`, `[acutis].[UpdatePassword]` |
| S-11 | Ids and audit values from the browser: `createdBy`, profile `UserId`, edit/delete `id`, rights `DioceseId` / `ParishId` / `UserRoleID`; the rights insert writes `UserID = 0`; `CreatedByID` is overwritten on every edit; `UpdatedBy` is never written. Mass assignment: the posted model also carries `RoleId`, `ActiveStatus`, `UserId`, `UniqueFileName`. | `AddUserDetails.jsx:158-179`, `StaffDirectoryModel` (`AcutisUserDetails.cs:20-52`), `ManageUserRights` lines 119, 148 |
| S-12 | Photo upload: no server-side type, extension or size check (the 1 MB / PNG-JPEG limits exist only in the browser); the client file name is reused inside the stored name; stored under the public `wwwroot/AcutisUsers/Profile` and served anonymously (SVG or HTML would be stored XSS); the previous photo is never deleted. | `UserDetailsController.cs:70-99` |
| S-13 | Reset and profile requests accept the user from the request; deleted and inactive users still receive reset mails and can have their password reset (`CheckValidUserEmail`, `GetAcutisUserMailContent` ignore `IsDeleted` and `IsActive`). | procedures above |
| S-14 | Hard-coded host names in `Config.jsx` and the `AcutisBaseURL` / SMTP settings in checked-in config; Swagger exposed in Production; errors written to a file log with no correlation. (Values not copied here.) | `Config.jsx`, `ConfigurationSettings.json`, `Program.cs:139` |
| S-15 | Rights can be changed for any role of any diocese or parish by an anonymous caller (E11), including giving every role full access. | E11 |

## 9. Functional defects (F)

### 9.1 Authentication, password
- F-1.1 Login procedure returns `-99` (no user) which the service does not name; the controller and service handle `-91` that the proc never returns. Inactive accounts get the wrong message (`-92`).
- F-1.2 `PrimaryRoleID` is never populated, so the JWT role claim is `"0"` (S-7); `Name` is "Last, First".
- F-1.3 A thrown exception during sign-in returns 401 with no body; the interceptor swallows it and the reducer crashes on `undefined.resultData` (`AuthReducer.js:38`). Login has no "network/server error" message path for a 4xx/5xx.
- F-1.4 `LoginAction.rejected` stores a raw payload that may be an object; the toast would show `[object Object]`.
- F-1.5 Password rules disagree: create form regex accepts only `@$!%*?&` yet its message says "! @ # $ % &" (`AddUserDetails.jsx:140-141`); profile and reset forms accept a wider set; reset form has a dead `.min(2)`; edit form has no rule and no confirm field check; the server has none. Maximum 40 at sign-in and change forms, 50 at create: a 41-50 character password can be created but never typed at sign-in.
- F-1.6 Reset flow reports `CheckMailLink` exceptions as nothing (`statusCode 0`); the link goes to `AcutisBaseURL` (a localhost value in the checked-in config); `IsFromDiocese` unused; the reset mail template is the Parish portal's row 1 of `Parish.MailSetting`, so a Parish template edit changes the Acutis mail.
- F-1.7 After a successful reset the page navigates to `/` but the old `?UserID=&Time=` query is dropped only by `navigate("/")`; if a user opens the link twice it works twice.
- F-1.8 Session constants in `Common.jsx` are frozen at load: after sign-in without reload `GetUserList` is empty, after sign out and a second sign-in as another user it is the first user's. Pages that use `GetUserList.userId` stamp the wrong or an undefined user (ViewDiocese etc.); a corrupt stored value blanks the whole app at import.
- F-1.9 Dashboard is an empty placeholder; the "Go to homepage" link of the no-access page points to a non-existent `/dashboard` (loops); `404.jsx` is dead.
- F-1.10 The Profile page has no edit and no photo change; its header text mixes "Contact No." and "Office Contact No."; "Email." has a stray dot.

### 9.2 User administration
- F-2.1 Create ignores the Status radio (`IsActive = 1` literal) - the value is applied only when a photo is uploaded (the second save call is an update).
- F-2.2 Update overwrites unrelated columns with NULL / 0 (Fax, RoleName, LastLoginDate, LastPasswordChange, IsEnforcePassword, IsSystemUser, Disabled) and replaces `CreatedByID` with the editor; `UpdatedBy` unused; `RoleName` becomes NULL (it is recomputed in the list but returned NULL by the sign-in proc after an edit).
- F-2.3 No e-mail uniqueness on update and no unique index; a duplicate on create ignores deleted-but-inactive nuances.
- F-2.4 Length and type mismatches between form and table: Address Line 1 and 2 (150 vs 50), Email (255 vs 50), `State varchar(2)` for a state id, `Country varchar(25)`, `Zip` any country; truncation errors are shown as "Unable to save".
- F-2.5 Delete reports success on failure (service overwrites the code); no self-delete or last-admin guard; deleted users keep working reset links (S-13).
- F-2.6 Roles hard-coded in three places (form, `ManageAcutisUserDetails`, `GetAcutisUserDetails`), plus a duplicate `RoleName` column; `dbo.Roles` ids 1-5 mean something else.
- F-2.7 `IsReferred` never exists, so Edit and Delete are never disabled (ViewUserDetails.jsx:54, 59).
- F-2.8 `UserData` is one Redux field for the list (array) and the single record (object); after opening Edit or Profile the list briefly receives an object before its refetch.
- F-2.9 State list is required but countries without states (`IsState = 1` rows) cannot be saved; the zip pattern is US only; default country id `1` is hard-coded.
- F-2.10 The Middle Name control is flagged mandatory (red mark) though optional; Home Phone has no digit check; the "mobile" Yup test accepts an empty-looking mask.
- F-2.11 Photo: second save call can fail silently; the stored name uses a 12-hour clock without AM/PM; clearing the photo in the form does not remove it on the server; an edit with no photo shows `.../null` until the fallback image replaces it.
- F-2.12 `AcutisUserDetailsServie.GetUserDetailsAsync` tests the same operand twice; the service and repository carry two dead "activities" methods; the controller's XML summary of GetUserDetails says "Get All the Parish Details".
- F-2.13 Edit and the grid use the e-mail as the user name but there is no uniqueness across deleted rows (re-creating a deleted e-mail is allowed, so sign-in finds the live row only).

### 9.3 User rights
- F-3.1 The page edits Diocese / Parish rights but is titled generically "User Rights"; **Acutis roles' own rights (`acutis.ModuleRights`) have no screen**.
- F-3.2 Roles 2 and 4 (3 of the 5 users) have no `acutis.ModuleRights` rows, so they sign in and see an empty sidebar; rights rows reference five features (8, 10-13) that do not exist; `AccessRight` is a `bit` so Read Only cannot be stored.
- F-3.3 Diocese grid uses an inner join: a role with no rows for that diocese shows an empty grid and cannot be configured; Parish uses a left join and shows missing rights as Read/Write (`ISNULL(..., 1)`), so what the page shows is not what is stored.
- F-3.4 Save inserts rights without `DioceseId` / `ParishId` (302 Parish rows with `ParishId = 0`; 17 duplicate groups), cannot create the first rights of a diocese, has no transaction, loops row by row, and answers per pair for Portal 2.
- F-3.5 The Main Menu dropdown only lists menus that already have a rights row; the initial Role is always empty (`Module` slice never filled); E9 fires on every dropdown change and re-reads `SELECT *` from `dbo.Diocese` and `dbo.Roles`.
- F-3.6 `SNo` uses `ROW_NUMBER() OVER (ORDER BY (SELECT 1))` while the result is ordered by `DisplayOrder` (numbering follows the display only by luck); the parent/child cascade exists only in the browser.
- F-3.7 Save does not refresh the grid, does not clear the 500 state, and never tells which role/diocese was saved. A saved change reaches signed-in portal users only at their next sign-in.
- F-3.8 Import case mismatch (`Administration/UserRights/Action`) breaks a Linux build.

---

## 10. Decisions to take for the migration

| # | Decision needed | Recommendation |
|---|---|---|
| D-A1 | Identity store: reuse `dbo.UserAccount` / `dbo.Role` (script 004, 005) for Acutis users, or a separate `ParishAcutis.User` table | Reuse `dbo.UserAccount` with an Acutis portal flag (script 012 pattern) so one sign-in table, hashed password (D7), real FKs; only 5 users exist and the default is to start empty (D3). Seed the first admin with the go-live script |
| D-A2 | Acutis roles | Move the five roles to a table (`dbo.Role` with a portal type, or `ParishAcutis.Role`); stop hard-coding names in SQL and UI; confirm the five names and whether Developer PM / Developer / Clerical / Member Service are still needed |
| D-A3 | Menu rights for Acutis roles | Re-seed `ParishAcutis.ModuleFeature` / `ModuleRight` (8 menu rows, no children) and give the User Rights page an "Acutis" portal so Acutis roles get a screen; keep 0 / 1 / 2 as in Diocese D9 |
| D-A4 | Scope of the User Rights page | The page manages Diocese and Parish portal rights. Keep it in ParishAcutis as an admin tool writing the Diocese / Parish rights tables (cross-service ownership: the rights tables belong to the Diocese and Parish services) or move Diocese rights to the Diocese service (phase 5 of the Diocese migration, "User Rights") and keep only Parish and Acutis here. Decide the owner of `Parish.ModuleRights` |
| D-A5 | Token issuer for Acutis users | ParishAcutis issues its own users' JWT with the shared `JWTSetting` and `JwtTokenGenerator` approach (as Diocese D1); claims `UserId`, `Role`, name, e-mail; no id from the request |
| D-A6 | Forgot / reset password | Send a one-time, hashed, expiring reset token stored server-side (`ParishAcutis.PasswordReset`), consumed once; never return the link; one neutral message for unknown e-mails; mail stays off (`SendMailFlag = 0`) until the owner provides SMTP; own template instead of `Parish.MailSetting` id 1 |
| D-A7 | Sign-in-as handoff to Diocese / Parish portals (E14, `acutis.LoginTransfer`) | Defer per D4 ("Acutis auto-login"); when built: authenticated, role-checked, short-lived single-use token with actor id and destination, expired rows purged |
| D-A8 | Dashboard | Keep an empty landing page, or ask the owner for real content (counts of dioceses, parishes, users). Default: simple landing page |
| D-A9 | Profile page | Keep read-only profile plus change password (own account only); drop the unused `/Profile/*` calls; decide whether photo and contact edit are wanted |
| D-A10 | Photo upload | Keep the user photo; store under the service `Doc_BasePath` with a server-chosen name, type and size validation, served through an authenticated endpoint; start empty (no copy of legacy files) |
| D-A11 | Required fields | Confirm the "required" set of the user form (Mobile and Work Phone required, Middle Name and Home Phone optional) and the country/state rules (US zip only, state required only when the country has states) |
| D-A12 | Delete | Soft delete (`IsDeleted`) with guards: not self, not the last active Admin |

---

## 11. Optimisation notes for the new structure

**Simplify / merge**
1. One feature per concern: `Auth` (sign-in, change password, reset), `User` (list, save, delete, get), `UserRight` (read/write rights). Replace the 28-parameter `ManageAcutisUserDetails` (list + save + delete + unused get) and the separate `GetAcutisUserDetails` with `ParishAcutis.usp_User_Manage` (1 insert, 2 update, 3 delete, 4 get by id, 5 paged list) with only the columns the form edits (about 15), explicit typed parameters and typed failures instead of codes 200 / -99 / 500.
2. Drop dead columns and code: `Fax`, `Disabled`, `IsEnforcePassword`, `IsSystemUser`, `LastPasswordChange` (replace by a real value written at change), `LastLoginDate` (write it at sign-in or drop), `RoleName` (join the role), the two dead activities methods, the unused `/Profile/*` actions, `menuItems.js`, `PrivateRoutes.jsx`, `404.jsx` or merge it with NoAccess, `ParishURL` / `DioceseURL` constants, `ManageAcutisUserDetails @ActionId = 2`.
3. Merge the three password operations into two: `ChangePassword` (authenticated, own account, current password required) and `ResetPassword` (token required). Remove the client-chosen `ActionId`.
4. One menu mechanism for all portals: `ModuleFeature` + `ModuleRight` per portal with the same shape (Diocese D9), `AccessRight tinyint` 0/1/2 for Acutis as well, loaded as JSON (`FOR JSON`) or rows in C#; do not return XML and do not run the menu query on a failed sign-in.
5. Rights page: one screen with Portal / Diocese / Parish / Role, server returns the full feature tree with the effective access (missing = Deny, not Read/Write); one `usp_UserRight_Save` taking a table-valued parameter (`FeatureId`, `AccessRight`) and a `MERGE`/`UPDATE+INSERT` in one transaction that always writes the scope columns; no `System_PopString` loop; no `SELECT *` on `dbo.Diocese` or `dbo.Roles`.
6. Reference lists: reuse the shared country and state lookups (`dbo.Country`, `dbo.State` from script 002) and cache them in the frontend query layer; the support-data call of the rights page returns only what changed (dioceses once, parishes by diocese, roles by portal).
7. Frontend: no Redux and no `localStorage` copy of the user. Session in the app auth store (token in memory or the shared auth store of the new apps), menu delivered with the token response or by `GET /Auth/Me`, route guard and per-route permission check in one place; read-only mode disables buttons and the server refuses writes (D9). Photo and image preview through the shared uploader.

**Index / schema**
8. `ParishAcutis.User` (or `dbo.UserAccount`): `int IDENTITY` PK, **unique filtered index on `Email WHERE IsDeleted = 0`** (login, forgot password and duplicate check all search by e-mail and currently scan), column types that match the form (`nvarchar(256)` e-mail, `nvarchar(150)` address lines, `int` state and country ids with foreign keys to the shared lookups, `nvarchar(20)` zip), `PasswordHash` (PBKDF2, D7), `CreatedBy/At`, `UpdatedBy/At` stamped by the server, `IsDeleted`, `IsActive`.
9. Rights tables: unique key `(PortalId, FeatureId, RoleId, DioceseId, ParishId)` plus a covering index for the read `(RoleId, DioceseId, ParishId) INCLUDE (FeatureId, AccessRight)`; today `Parish.ModuleRights` (18,679 rows) and `Diocese.ModuleRights` (4,424 rows) are clustered on `RightsID` only and every look-up scans; clean the 302 `ParishId = 0` rows and 17 duplicate groups only if data is migrated (default D3: start empty). Real foreign keys from rights to feature and role; remove the five orphan Acutis rights.
10. `acutis.LoginTransfer` equivalent (if D-A7 is built): clustered key on an ever-increasing id, nonclustered unique on the token hash, `ExpiresAt`, `ActorUserId`, `TargetUserId`, `ConsumedAt`; a scheduled purge (today 1,372 rows, none ever expire).
11. Password reset table: `TokenHash`, `UserId`, `ExpiresAt`, `UsedAt`; index on `TokenHash`.

**Page on the server**
12. The user list must follow F-14: `PagedQueryDTO` in, `PagedResult<T>` out, search on name and e-mail (prefix `LIKE`), sort whitelist (name, e-mail, role, status) with a unique tie-breaker, total count in the same call. Today it is 5 rows, but the structure must not return every user with passwords.
13. The rights grid is a bounded tree (41 Diocese and 106 Parish features): return it whole for one role and scope, no paging needed; the diocese list (12) and parish list (67 and rising) need a searchable, paged select when the number of parishes grows (parish dropdown by diocese, typed search).

**Drop**
14. Drop the Excel / PDF export of a 5-row grid unless the owner asks (the shared table already offers export in the new apps); the "S.No" column built with `ROW_NUMBER() OVER (ORDER BY (SELECT 1))`; every `READ UNCOMMITTED` hint; the second image-save round trip (store the photo and the user in one call: write the file first, then one update with the stored name, or return the user id and upload separately); `DestinationUrl` unless used.

**Security by construction (carry into the design, from decisions D7 to D9)**
15. Every action `[Authorize]` except sign-in, forgot and reset; the user, role and scope from `UserContextData`; audit columns stamped on the server; no password, hash or reset link in any response; uniform sign-in error text; lockout after repeated failures; validators for every DTO (lengths equal to the columns, the password policy once, in the validator, mirrored by the schema).
16. Respect the standards while migrating: Title Case labels and messages from the API ("Saved Successfully.", "Deleted Successfully."), the five Acutis roles seeded with their legacy ids in a script, the 8 menu rows seeded with their legacy ids and routes (`acutis-main-dashboard`, `diocese-details`, `parish-details`, `user-details`, `user-rights`, `data-acquisition`) so the existing route names carry over.

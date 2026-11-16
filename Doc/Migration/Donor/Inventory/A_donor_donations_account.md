# Donor (DMS) legacy inventory - Part A: donations, donor accounts, sign-in, payment gateway

Scope: read-only analysis of `D:\Catholic soft\Backend\EcoSystem`. Nothing under that folder was modified. Volunteer (VMS) is out of scope. No password, connection string, key or licence value is copied here; settings are named only.

Method note: controllers, repositories, models and routing constants were read in full. The page scripts (`ECOSystem\wwwroot\assets\js\scripts\pages\*.js` and `...\validation\*.js`) and the views were analysed by structured extraction (labels, inputs, columns, buttons, function names, API calls, message strings) plus targeted reads of the key flows (login, in-hand donation, make donation, import). Where a detail was not read line by line it is marked "not read in detail". There is NO `.sql` file anywhere in the legacy tree, so stored-procedure bodies are "not found" everywhere (section 3).

Path shorthand used below:
- `MVC` = `D:\Catholic soft\Backend\EcoSystem\ECOSystem`
- `AREA` = `MVC\Areas\DonorManagement`
- `API` = `D:\Catholic soft\Backend\EcoSystem\ECOSystem.API`
- `JS` = `MVC\wwwroot\assets\js`
- `FW` = `D:\Catholic soft\Backend\EcoSystem\ECOSystem.Framework`

---

## 1. Overview and file list

### 1.1 Architecture as found

- Two web apps. `ECOSystem` (ASP.NET Core MVC, Razor views, jQuery/DataTables/pickadate/select2/Bootstrap theme) is the browser UI. `ECOSystem.API` (ASP.NET Core Web API, JWT bearer) is the data API (`DonorAPIurl` setting). The MVC app holds almost no donor logic: pages are thin shells and the page JS calls the API directly from the browser with `Authorization: Bearer <token>` read from a hidden field `#Login_token`.
- Data access: `ECOSystem.DBEngine` `ISqlServerHanlder` (ADO.NET, `DataValue` parameter bag, `ResultArgs`), stored procedures only, plus four inline SQL strings (section 3.3). Schemas seen: `Donor`, `dbo`, `ACH`.
- Roles (session `SwitchRoleId` / `DMSRoleId`): 1 = Super Admin, 2 = Admin (organisation admin), 3 = Donor. Layout menu is chosen by `SwitchRoleId` in `_LayoutDMSMenu.cshtml`; an additional DB-driven menu is built by `LoginController.GetMenu` into session key `Menus` from API `get-user-menu-list`.
- Dual login population: "OptionC" users (authenticated against the external OptionC school system through setting `OptionCAuthapi`) and "non-OptionC" users (local `dbo` tables). Organisations have flags `IsDMSAccess`, `IsEMSAccess`, `IsVMSAccess` (EVD = EMS+VMS+DMS "ecosystem" access).
- Payment gateway = "MattMoney" (MM), an external service (setting `MMAPIurl`, ids `MMOgdId`, `MMFuzeId`, `MMMerchantId`). The browser is redirected to MM (`api/MMPayment/MMAccessToken`, `profile?...`), MM redirects back to MVC `/donation?...` with `RefId/FuzeId/ResultCode/...` in the query string, and MM can call back MVC `api/UpdatePaymentStatus` / `api/MattMoneySettings`. Card/eCheck data is entered at MM only (the in-app Account Settings pages are static mock-ups).

### 1.2 Domain vocabulary and enums found in code

| Concept | Values found | Source |
|---|---|---|
| Donor type (`DonorTypeId`, `PaymentType`) | 1 = Individual, 2 = Group (donating as a group the donor belongs to). "Organization" appears as a third selector on Make Donation (`ddlOrganizationLevel`) and as grid "Organization Donor" on Donation List; numeric value not found | `inhand-gifts.js`, `event-donation.js`, `Make_Donation.cshtml`, `DonationLIst.cshtml` |
| Donation type (in-hand) | 1 = Cash, 2 = Gift (in-kind), 3 = Cheque | `inhand-gifts.js` line 401 |
| Donation target (`DonationTo`) | 1 = Charitable organisation (needs `CategoryId`), 0 = an Event | `inhand-gifts.js`, `DMS_DonationsController.SaveInHandsByAdmin` |
| Donor registration mode (in-hand) | 1 = Existing donor, 2 = New donor (registered on the fly via `DonorRegister`) | `SaveInHandsByAdmin` |
| Donation frequency (`DonationFequency` [sic]) | 1 One Time (Immediate), 2 One Time (Schedule), 3 Weekly (EffectiveFrom + days of week), 4 Monthly (day of month `RecurringDate`), 5 Annually | `Make_Donation.cshtml` select options + `event-donation.js` |
| Online donation filter | Is Online Donation: All / Yes / No; Donation Type filter: By Cash, By Gift, By Check, By CC, By eCheck; Payment Status: Processing, Funded, Cancelled | `MyGiving.cshtml` |
| Transaction types (`GetMyGiving.TransactionType`) | 1 = individual/group donations, 2 = recurring (active + inactive), 3 = in-hand | `DMS_MyActivitiesController.GetMyGiving` |
| Gender | 1 Male, 2 Female, 3 Others (API converts to `StrGender`); import template uses M/F/O strings, normalised to Male/Female/Others | `DMS_LogInController`, `DonorDetailsController.UploadFiles` |
| Account types at MM | eCheck, Credit Card (card types Amex, Discover, MasterCard, Visa) | `AddAccountSettings.cshtml` (mock) |
| Pledge / commitment | In-kind commitments (gift, quantity, date) and money commitments (`DonationId` of a not-yet-paid scheduled donation) | `event-donation.js`, `my-commitments.js` |

Receipts and tax statements: not found. No receipt, tax statement, PDF or server-side export exists in this slice. Export is client-side only (`JS\Exports.js`: Print, Excel via data URI, Word via HTML, used by Failed Donation and the report pages). Server-side Excel only exists for the donor import template download (`ExportDonors`, GemBox).

### 1.3 Files examined (slice A)

MVC controllers (Areas/DonorManagement): `AccountSettingsController`, `DonationDetailsController`, `DonorDetailsController`, `EndUserController`, `SampleController`.
MVC repositories/models: `Data\AccountSettingsRepository`, `Data\DonationDetailsRepository`, `Data\DonorDetailsRepository`, `Data\ILoginRepository`, `Data\IDonorTempTableRepository` (demo data), `Models\DonationDetails`, `DonorDetails`, `DashboardDetails`, `DonorCatalog`.
MVC shared controllers: `Controllers\LoginController`, `OrganizationController`, `HomeController` (only Index/Privacy/Error are non-VMS), `MattMoneySettings`, `UpdatePaymentStatus`.
MVC shared infrastructure: `Views\Shared\_Layout`, `_LayoutDMSMenu`, `_LayoutEnduser`, `_LayoutSuperAdmin`, `_LoginLayout`, `Startup.cs`, `FW\CommonURLRouting.cs` (class `DonorDetails` = all friendly routes).
API controllers: `DMS_DonationsController`, `DMS_LogInController`, `DMS_MyProfileController`, `DMS_MyActivitiesController`, `DMS_SuperAdminController`, `AuthenticationController` (donor-relevant actions; EMS/VMS auth not read). Repositories: `DMS_IDonationsRepository`, `IDMS_LogInRepository`, `DMS_IMyProfile`, `DMS_IMyActivitiesRepository`, `DMS_ISuperAdminRepository`, `Service\AuthenticateService`. Models: `DMS_CommonVariables` (parameter names + `DMS_Routings`), `DMS_Donor`, `DMS_InHand`.
Views (see section 2): 30 views under `AREA\Views\{AccountSettings,DonationDetails,DonorDetails,EndUser,Sample}`, 9 under `MVC\Views\Login`, 3 under `MVC\Views\Organization`.

### 1.4 Counts

- Screens (views): 30 area views + 9 Login views + 3 Organization views = 42.
- MVC actions in scope: 85 (53 in the five area controllers incl. 3 public helper methods that MVC exposes as actions, 18 Login, 3 Organization, 3 Home, 2 MattMoneySettings, 6 UpdatePaymentStatus).
- API actions in scope: 98 (DMS_Donations 14, DMS_LogIn 12, DMS_MyProfile 36, DMS_MyActivities 16, DMS_SuperAdmin 5 plus 2 public helpers, Authentication 13 plus 3 public helpers).
- Distinct stored procedures called in scope: see section 3 (count stated there). Inline SQL statements: 4.
- Not found: any `.sql`, any receipt/tax-statement/PDF code, any server-side money validation in the controllers of this slice.

### 1.5 URL conventions

- Friendly MVC routes are constants in `FW\CommonURLRouting.cs` class `DonorDetails` (listed per screen below). Actions with no `[Route]` fall under conventional routing `{controller=Login}/{action=index}/{id?}` and `{area:exists}/{controller}/{action}` (Startup lines 205-208), reached e.g. as `/DonorManagement/DonorDetails/UploadDonorFiles`.
- API routes are constants in `API\Models\DMS_CommonVariables.cs` class `DMS_Routings`, all prefixed `~/` (site root, e.g. `GET {DonorAPIurl}get-online-donation-history`). Almost every API action is HTTP GET with query-string parameters, even for saves and deletes; verbs are given per action.
- All API controllers in scope except `AuthenticationController` carry `[Authorize(JwtBearer)]` and `[EnableCors("AllowOrigin")]` (any origin). `AuthenticationController` is anonymous (no `[Authorize]`), except route `~/get-donor-add-details` which has an explicit `[AllowAnonymous]`.

---

## 2. Features

Conventions in this section: "Fields" are `label (control id / type / maxlength / pattern / required)`. "Required" is reported only where a rule was seen (HTML attribute, jQuery validate rule, or JS check); most validation lives in `JS\scripts\validation\*.js` with jquery.validate, which was extracted for messages but not rule-by-rule, marked "rules not read in detail". Verbs: MVC page actions are GET unless stated.

### 2.1 Sign-in, registration, password, role selection

#### 2.1.1 Login page - `LoginController.Index` (also the app start page)
- Route: default conventional route `/Login/Index` (start page), view `MVC\Views\Login\Index.cshtml` (Layout = none, 96 KB, single page with several modal "views").
- Query parameters (all optional): `IsaDonorRegistration, Sharedthrough, SharedOn, SharedBy, SharedGIdOrBId, SharedEventId, SharedOrgId, IsDMSAccess, IsVMSAccess` (these are encrypted with `EncryptionHelper.EDV_EncryptValue` by the sharer and decrypted here with `EDV_DecryptValue`), `IsExistDonor, SurveyId, IsDirectlanding, Isresetpassword, UserId (encrypted with EncryptValue), Token`.
- Server side: clears session if no `UserId`; decodes the shared-link values into a `Login` model; writes session keys `DonorAPIurl, EndUserModal=1, MMAPIurl, DMSURL, DMSBASEURL, OptionCapi, UserSwitchRoleId=0`; puts `MMOgdId, MMFuzeId, MMMerchantId, DonorAPIurl, DMSURL, MMAPIurl, PasswordResetToken` in TempData.
- Panels and fields: Sign In (Username `username/text/ml50`, Password `password/password/ml50`; buttons Login, Forgot Password?, New User Sign Up?); New User Sign Up wizard: "Wish To Join" DMS / VMS (radio `DMS`,`VMS`), "Preferred Organization Type" OptionC Organization / Non-OptionC Organization (radio), organisation dropdowns `ddlOptionCOrganization`, `ddlNonOptionCOrganization`, User Basic Information (First Name `txtfirstname` ml50, Last Name `txtlastname` ml50, Email `txtemail` email ml50, Phone Number `txtphonenumber` ml14 with `Phone_Mask` "(###) ###-####"), Validate User (Enter your Email `publicuserEmail` ml50), OptionC user details (`OptionCUserFirstName/LastName/Email`, `txtphonenumber1` ml16), referral email `refemail` ml50, Forgot Password (`userEmail` ml50), reset (New Password `userPassword`, Confirm Password `confirmPassword`, ml50). Hidden fields carry the share context (`Sharedthrough, SharedBy, SharedOn, SharedEventId, SharedGIdOrBId, SharedOrgId, IsaDonorRegistration, DMSAccess, VMSAccess, SurveyId, IsExistsDonor, IsDirectlanding, UserId, OptionCUserRole, IsOptionCUser, OptionCUserId`).
- JS (inline): `LogIn, ValidatePublicUser, ShowOrganizationType, PublicUserSignUp, UserRegistration, ValidateUserEmail, BackToLogIn, SaveEventShareTreeView, forgotPassword, Resetpasswordlinkvalidation, UpdateUserPassword, SentPassword, SetSessionValues, Phone_Mask, allowAlphaNumericSpaceDot, Lastnamevalidation, OnlyAllowCharecters, NumbersOnly`.
- Sign-in flow (`LogIn()`): clears sessionStorage/localStorage; POST `{DonorAPIurl}ecosystem-auth` with `{UserName, Password}`; response is a JSON string of a one-row table. If `ErrorMessageCode == '0'` and `IsOptionCOrgEVDEnable == 1`: proceeds only if `IsOptionCUser == 1` OR (response `Password` equals the typed password OR typed password equals a hard-coded universal value, and response `Email` equals the typed username) - the credential comparison is done in the browser (defect D-A.1/D-A.2). It then calls MVC `LoginController.SetSessionStorage` (GET with a JSON of the user) to build the server session, then: `DMSRoleId == 1` -> `/auto-login?SRoleId=1&AutoRirectTo=1`; else if any of `IsDMSAccess/IsEMSAccess/IsVMSAccess` = 1 -> `/landing?IsDMSRoleChanged=..&UserId=..` (after a 4 s "Sign Up Successfully." toast when `IsNewUserSignUp == 1`); else toast "Your account has been deactivated, Please contact administrator."
- Messages: "Username and Password is incorrect.", "Your signed in organization does not enable EDV.", "Your account has been deactivated, Please contact administrator.", "Sign Up Successfully.", "Registered Successfully. The password has been sent to this email.", "Mail sent failed.", "Password reset Successfully.", "Password reset Failed.", "Reset password link has expired.", "This event already you have it." Server errors are written by `ErrorLog` only.
- API calls made by this page: `ecosystem-auth` (POST), `validate-publicuser-email`, `donor-registration` (POST, twice: direct and after validation), `validate-user-email` (POST), `save-eventshare-treeview` (POST), `checkexists-donor`, `Reset-passwordlink-authentication`, `Update-password`, plus MVC `Login/SentPasswordToNewUser`.
- Business rules: new-user registration of a donor can come from (a) public sign-up, (b) an invitation link carrying event/group/business share context, (c) an admin-created donor (in-hand or import). `RoleId` posted by the sign-up page: value 9 maps to DMS role 2, every other value to role 3 (`AuthenticationController.DonorRegistration`). A share-link visit records the referral tree (`SaveEventShareTreeView`) used later by the Giving Tree reports.

#### 2.1.2 Landing / organisation chooser - `LoginController.Landing`
- Route `landing`, view `Login\Landing.cshtml` (Layout none). Session: `IsDMSRoleChanged`, `SignInUserId`, `SwitchRoleId=1`.
- Behaviour: calls API `Check-Admin-Access?UserId&IsDMSAccess&IsVMSAccess&IsEMSAccess&IsCommunicationAccess` (SP `dbo.SelectAdminRoleInMultipleOrganization`) and shows tiles Event / Donor / Volunteer / Communication and a "Choose Organization" radio list built from `result.Table`. Each choice redirects to `/auto-login?...` with querystring role/org values (SRoleId 2 admin / 3 donor, `AutoRirectTo` 1 DMS, 2 VMS, 3 EMS, 4 Communication/eForms). Same logic is duplicated in `AutoLoginRedirect.cshtml` (used by `CHMSAutoLogin`).

#### 2.1.3 `LoginController.AutoLogin` (route `auto-login`)
- Params: `UserId, AdminOrgName, AdminOrgId, SRoleId, RoleId, IsOptionCOrgActive, IsOptionCOrganization, HaveDMSOrgAccess, MMOrganizationId, EventId, EventImages, AutoRirectTo, Name, IsfromVMSorEMS`.
- Sets session role from the query (`SwitchRoleId = SRoleId`, `DMSRoleId = SRoleId`, `UserType`, `OrganizationName = "Donor Management System"`, `AdminOrgName`, `OrgId = AdminOrgId`, `IsOptionCOrganization`, `HaveDMSOrgAccess`). `AutoRirectTo == 1` (DMS): SRoleId 1 -> `SignInRole=SuperAdmin`, action `SuperAdminDashboard`; 2 -> `Admin`, `AdminDashboard`; else `NonAdmin`, `EndUserDashboard`. 2 -> `Home/Dashboard` (VMS); 3 -> EMS `Event/Index`; 4 -> eForms `DynamicForm/eFormsAboutUs`. Calls `GetMenu()` (see 2.1.8). Special redirects: if `EventId, MMOrganizationId, UserId` > 0 and `IsfromVMSorEMS > 0` -> `EndUser/Make_Donation`; if session `IsDirectlanding != "0"` -> Event_Details (if `LandingEventId`), or `FeedbackDetails/DonorSurvey` (if `SurveyId`), or `GroupInfo/GroupList?GotoInvitation=1&Grouptype=2`.
- Security: anonymous, trusts the query string for the role (defect D-A.5).

#### 2.1.4 `LoginController.SwitchRole` (route `switch-role`), `ChangePassword` (route `change-password`), `SignOut`
- `SwitchRole?type=Sadmin|admin|donor|other`: sets `SwitchRoleId` 1/2/3 and `UserSwitchRoleId`; returns view `SuperAdminDashboard`, `AdminDashboard`, `EndUserDashboard` (shows `_ShowModal()` once per session for donor) or `Event_Details`; calls `GetMenu()`.
- `ChangePassword` view `Login\ChangePassword.cshtml` (layout `_LayoutSuperAdmin` when `SignInRole == SuperAdmin`, else `_Layout`). Fields: User Name (`txtusername`), Email Username, Current Password (`currentPassword` ml50), New Password (`userPassword` ml50), Confirm Password (`confirmPassword` ml50), show/hide toggles, Cancel. Client rules (`change-password.js`): length >= 8 and must contain number, alphabet and special character; match check; password strength indicator. API: `Update-password?Username&Password&Currentpassword&UserId` (GET). Link only shown to non-OptionC users (`IsOptionCUser == "0"`) in `_Layout` line 258.
- `SignOut` (GET): `Session.Clear()`, redirect to Login Index.

#### 2.1.5 Remaining Login controller actions
| Action | Route/verb | Behaviour | Notes |
|---|---|---|---|
| `SentPasswordToNewUser(Password, ToAddress, FirstName, LastName, Sendmailtype, UserId, Token)` | `/Login/SentPasswordToNewUser` any verb | Sendmailtype 1 = "Invitation from EcoSystem" mail containing username and plain password plus sign-in link (session `DMSURL`); 2 = "EcoSystem Password Reset Request" with link `Login/Index?Isresetpassword=1&Token=..&UserId=<encrypted>`, text says it expires in 24 h. Uses `MailService.SendMail`. | Anonymous mail relay (D-A.6) |
| `SentPasswordToNewVolunteer`, `SentPasswordToAdmin` | any verb | Welcome mails (password constant for volunteers; admin mail lists EMS/DMS/VMS access) | VMS mail is out of scope, listed for completeness |
| `CHMSAutoLogin` | route `chmsedv-auth` | Single-sign-on from the CHMS app: POST to `{DonorAPIurl}ecosystem-auth` with `LoginTranferId`; stores about 30 session values incl. the user's password, Zoom API key/secret, MM ref ids; view `AutoLoginRedirect`. Disables TLS certificate validation globally. | D-A.7 |
| `MobileAppUser` | route `mobileapp-user` | Mobile token SSO to `ecosystem-auth`, builds session JSON by string concatenation, calls `SetSessionStorage`, redirects to `EndUser/Event`. | |
| `SetSessionStorage(SetSessionValues)` | GET | Deserialises a JSON `ExistsingUser` and copies each field into session (UserId, DMSRoleId, OrgId, token, Zoom keys, ...). Anonymous. | Session forgery (D-A.5) |
| `CheckUserIDSession` | POST | Returns `{Success}` if session has `UserId`; used by `CommonFunction.js CheckUserIDSession()`. | |
| `GetMenu` | internal (public) | GET `{DonorAPIurl}get-user-menu-list?RoleId&OrgId`; builds `<ul>` menu HTML with `Menu_List` (M_ID, M_P_ID, M_NAME, ROUTING, Icons) into session `Menus`. | HTML built unescaped |
| `DonorRegsiter`, `Landing`, `AdminDashboard`, `SuperAdminDashboard`, `EndUserDashboard` | routes `register`, `landing`, `admin-dashboard`, `super-admin-dashboard`, `user-dashboard` | see 2.2 | |

#### 2.1.6 API: authentication and registration (`AuthenticationController`, anonymous)
| Action | Route/verb | Parameters | SP / calls | Result | Notes |
|---|---|---|---|---|---|
| `Post` (login) | `POST /ecosystem-auth` | body `EcoSystemUser {UserName, Password, Token, IsMobileAppUser, LoginTranferId}` | `dbo.GetUserDetailsbyTransferId` (if `LoginTranferId`), `dbo.IsNonOptionCUser(Email, Password)`, else external OptionC `V1/auth` and `V1/accounts/my` (RestSharp), then `dbo.UserAuthentication` (UserName, Password, FirstName, LastName, Gender, OptionCUserId, Email, OptionCOrgId, OptionCRole, IsOptionCUser, IsMobileAppUser) | JSON string of one row (EcoSystemUserId, UserName, Email, DMSRoleId, VMSRoleId, MasterUserId, MM_RefId, OrgId, IsDMSAccess/IsEMSAccess/IsVMSAccess, IsOptionCOrgEVDEnable, IsOptionCUser, IsNewUserSignUp, IsDMSRoleChanged, Password, ApiKey, ApiSecret, SharedEventId, SharedGroupId, AdminOrgName, MMOrganizationId, ErrorMessage/Code, token) | Issues a 1 h JWT (HS256, claim Name only). Static-token bypass (D-A.2) |
| `DonorRegistration` | `POST ~/donor-registration` (FromBody `Login`) | FirstName, LastName, Email, PhoneNumber, OrgId (= SharedOrgId), IsaDonorRegistration, SharedBy, SharedEventId, Sharedthrough, SharedOn, SharedGIdOrBId, DMSAccess, IsVMSAccess, IsFromInHand=0, IsPublicUserSignUp, RoleId (9 -> 2 else 3), IsOptionCUser, OptionCUserId | `[Donor].[DonorRegister]` (DataSet) | table(s) incl. DonorId and a generated password (when new) | password is mailed by caller |
| `SaveEventShareTreeView` | `POST ~/save-eventshare-treeview` | Email, EventId, SharedBy, Sharedthrough, SharedOn | `[Donor].[SaveEventShareTreeView]` | one table | referral tree |
| `CheckDonorExistWithEmails` | `GET ~/checkexists-donor` | ActionId, Email | `[dbo].[UserPasswordUpdation]` (suspicious name, D-A.42) | DataSet | used by Event share |
| `UpdatePassword` | `GET ~/Update-password` | Username, Password, Currentpassword, UserId (UserId>0 => ActionId 3 reset-by-id) | `[dbo].[UserPasswordUpdation]` | Success/Failed | passwords in query string |
| `ResetPassword` | `GET ~/Reset-passwordlink-authentication` | UserId, Token (ActionId 1) | `[dbo].[UserPasswordUpdation]` | table (valid/expired) | |
| `CheckAdminAccess` | `GET ~/Check-Admin-Access` | UserId, IsDMSAccess, IsVMSAccess, IsEMSAccess, IsCommunicationAccess | `[dbo].[SelectAdminRoleInMultipleOrganization]` | DataSet (org list with role) | landing |
| `ValidatePublicUser` | `GET ~/validate-publicuser-email` | PublicUserEmail | `[dbo].[IsNonOptionCUser]`; if unknown, external OptionC `V1/EVD/UserDetail?EmailId=`; then `[dbo].[GetEVDAccessOrganizationList]` (OrganizationIDs, IsDMS=1) | `{organizationList, optionCUserInfo, IsOptionCUser, IsNewUser}` | email concatenated into the URL unescaped |
| `GetVMSOrVMSOrganizations` | `GET ~/GetVMSOrVMSOrganizations` | Isdms | `[dbo].[GetEVDAccessOrganizationList]` | serialised `result` | |
| `GetMenuList` | `GET ~/get-menu-list` | none | calls `DMSDonorRegistration` with no parameters (copy/paste defect, D-A.42) | | |
| `ValidateUserViaEmail` | `POST ~/validate-user-email` | Email, DMSAccess, VMSAccess, OrgId, SharedBy (InvitedBy) | `[dbo].[ValidateUserViaEmail]` | DataSet | adds an existing user to an org |
| `AuthorizeEVUser` | `POST ~/authorize-evuser` | UserType, UserId (typed `bit`, defect), OrgId | `[Donor].[EVuserDMSauthorization]` | redirects to Login/AdminDashboard or EndUserDashboard | API action returning an MVC redirect (D-A.42) |
| `GetUserMenuList` | `GET ~/get-user-menu-list` | RoleId, OrgId (OrgId unused) | `[Donor].[GetMenuList]` (RoleId) | list `UserMenuList` (M_ID, M_P_ID, M_NAME, RoleId, AREA_NAME, CONTROLLER_NAME, ACTION_NAME, ROUTING, Icons) | menu is data-driven; icon map `GetMenuIcons` ids 1-30 |

#### 2.1.7 API: `DMS_LogInController` (JWT)
| Action | Route/verb | Params | SP | Notes |
|---|---|---|---|---|
| `DonorAuthentication` | `GET ~/donor-auth` | UserName, Password | `[Donor].[DonorAuthentication]` (DataTable) | adds AES-style encrypted copies `EncryptIsDMSAccess, EncryptIsEMSAccess, EncryptIsVMSAccess, EncryptDMSRoleId, EncryptVMSRoleId` via `EncryptionHelper.EncryptValue`. Password in query string. Not referenced by the sign-in page (login uses `ecosystem-auth`); legacy |
| `GetDonorDashboardDetails` | `GET ~/donor-dashboard-details` | DonorId | `[Donor].[FetchDonorDashboardDetails]` | Tables: 0 FundsGiven, 1 {CommitmentCount, ActiveEventCount}, 2 DonorCommitmentDetails, 3 RecentDonations, 4 GroupInvitation, 5 EventInvitation. Unguarded table indexes |
| `GetDonorDetails` | `GET ~/donor-details` | DonorId, GroupId, OrgId, Startdate, Enddate (Date) | `[Donor].[GetDonorDetails]` | Tables: 0 donors (+StrGender), 1 GroupDetails, 2 GroupDonorDetails, 3 {IsHaveRavert}. `Tables[3].Rows[0]` unguarded |
| `GetIndividualDonorDetails` | `GET ~/individual-donor-details` | DonorId, OrgId (OrgId not passed to SP) | `[Donor].[GetIndividualDonorDetails]` | gender default "Male" for any non-3 value |
| `GetLoginOrgAccessDetails` | `GET ~/GetLogin-OrgAccess-Details` | OrgId | `[Donor].[FetchLoginOrganizationPermissionDetails]` | |
| `RevertDonorDetails` | `GET ~/revert-donor-details` | OrgId (ActionId 2) | `[Donor].[GetDonorDetailstorevert]` | "Success"/"Failed"; undoes an import |
| `FetchRevertDonorDetails` | `GET ~/fetch-revert-donor-details` | OrgId (ActionId 1) | same SP | list of donors that can be reverted |
| `UpdateReadInvitation` | `POST ~/UpdateReadInvitation` | GroupId, GMemberId | inline SQL `UPDATE [Donor].[DonorGroupMembers] SET IsReaded=1 WHERE GroupId=.. AND GMemberId=..` | string concatenation of ints |
| `GetAdminDashboardDetails` | `GET ~/admin-dashboard-details` | UserId, OrgId | `[Donor].[GetAdminDashboardDetails]` | 10 tables: 0 UpcomingEvents, 1 TopDonorDetails, 2 DonorCounts, 3 EventCounts, 4 ImmediateEvent, 5 ExceedDonations, 6 DonorRetention, 7 ChartValue, 8 FundsGiven, 9 DonorEDVAccess (guarded by a check on table 8, defect) |
| `GetTopDonorDetails` | `GET ~/get-top-donor-details` | OrgId | `[Donor].[GetTopDonorDetails]` | feeds Top Donor List |
| `ExceptionHandle` | `GET ~/exceptionhandle` | `Exception ex` (model-binding an Exception) | none | logs; unusable (D-A.48) |
| `UserAccessInfo` | `GET ~/get-user-accessinfo` | UserId | `[Donor].[GetUserRoleAndAccess]` | DataSet: Table[0] {IsDMSAccess,...}; used by `_Layout` to show Event / Volunteer links |

#### 2.1.8 Organisation (shared MVC) - `OrganizationController`
Routes `organization-info`, `organization-details`, `mattmoney`; each returns its view with no model. Views: `OrganizationInfo` (organisation list grid: Organization ID, Name, Active Events, Donors Count, Fund-raised; stat cards with static sample figures "$ 45,000.00"), `OrganizationDetails` (read-only fields: Organization ID, School Type, Organization Name, Address, City, State, Zip Code, Country, Phone, Fax, Diocese; labels Admin Username, Admin Password, Status, Students/Staff/Alumni counts; buttons Save, Cancel), `Mattmoney` (same static form as MattMoneySetUp, see 2.6). All three are static mock-ups with no data binding found.

### 2.2 Dashboards

| View | Controller action / route | Layout | Content | API |
|---|---|---|---|---|
| Donor Dashboard `Login\EndUserDashboard.cshtml` | `LoginController.EndUserDashboard`, route `user-dashboard` (shows `_ShowModal()` once) | `_Layout` | "Year to Date" and "Overall" funds, Gifts Count, Estimated Amount, Donations; "Invitation for events" grid (Event Name, Invited By, Group Name, Action); "Recent 10 Commitments" (Event Name, Group Name, Item Name, Committed Date, Committed Quantity, Committed Amount, delete action); "Recent 10 Donations" (Event Name, Group Name, Donation Type, Donation Date, Amount); Failed donation grids (Event Name, Donation Category, Reference Id, Failed Reason, Failed Date, Amount; and failed cheques: Check Date, Check Number, Reason, Check Amount); "Save Life" panel with description textarea; "View More" links | `donor-dashboard-details`, `Delete-commitment-details`, `FetchAllFailedDonations` (via layout/JS) |
| Admin Dashboard `Login\AdminDashboard.cshtml` | `AdminDashboard`, route `admin-dashboard` | `_Layout` | "Donor Admin Dashboard": Year to Date / Overall, Gifts Count, Estimated Amount, goal vs raised progress, Statistics chart, grids: upcoming events (Event Name, Goal, Funds Raised, Amount, Event Date), top donors (Donor Name, Phone Number, Email, Estimated Gifts Value, Funds Raised), "View More" | `admin-dashboard-details` (JS file `scripts\pages\dashboard-admin.js`, not read in detail) |
| Super Admin Dashboard `Login\SuperAdminDashboard.cshtml` | `SuperAdminDashboard(IsOptionCOrgActive)`, route `super-admin-dashboard` | `_LayoutSuperAdmin` | Over All / Year to Date counters, Organization Type radio (OptionC / Non-OptionC), grid "Organization List": Org ID, Organization Name, EMS Access?, VMS Access?, DMS Access?, MM setup added?, EDV Access Days, Active Events, Active Donors, By Cash Raised, By Gift Estimated Raised Amount; buttons Add, Organization Add, Organization Access Rights, Default Survey, General Settings, Survey Report | `get-organizationSetup`, `superadmin-dashboard-details`, `get-ecosystem-accessrights`, `save-chat-delete-time` |
| Organization List `Login\OrganizationList.cshtml` | no action found in LoginController (view not routed) | | static | not reachable from the actions read |
| Home | `HomeController.Index/Privacy/Error` | | trivial | none. `Home\Dashboard` (route `vmsadmin-dashboard`), `authenticate-users`, `AutoLogin`, `vmsnotification-dashboard`, `join-event-confirm`, `vmschange-password` are VMS and not inventoried |
| Donor Register `Login\DonorRegsiter.cshtml` | `DonorRegsiter`, route `register`; sets `SwitchRoleId=""` | | First Name `txtfirstname` ml50, Last Name `txtlastname` ml50, Email `txtemail` email ml60, Gender radio male/female, Phone Number `txtphonenumber` ml14; buttons Register, Save and Continue, Cancel | JS from `scripts\validation\donor-register.js` (messages: "Please enter a valid email address.", "Please enter minimum 10 digits.") | legacy page; the live sign-up is in Login Index |

### 2.3 Donor administration (admin side) - `DonorDetailsController`

#### 2.3.1 Donor List - action `DonorList(int issuccess, string Startdate, string Endddate)`, route `donor-list`
- View `DonorDetails\DonorList.cshtml`, layout `_Layout`, model `DataTable` (always empty). TempData `Startdate/Endddate`; toasts from `issuccess` (1 = save success, 2 = "already exists"; text from `MessageCatalog`).
- Filters: Donor Type radio (`ExistingDonor` = Individual, `NewDonor` = "Group Donors", `Optioncgroup` = "OptionC Group"), Date From / Date To (pickadate `dpstartdate`, `dpenddate`; rule "End date cannot be less than start date."), Group select `ddlGroupdetails`, Organization select; buttons Add Donor, Import Donors, Revert, Filter, Cancel.
- Grids: Individual donors (Action, Donor Name, Gender, Email, Phone Number); Group donors (Action, Group Name, Start Date, Group Purpose, Active Member Count); OptionC group (Group Name, Active Member Count); Group members (Donor Name, Role, Joined On, Invited Status); OptionC group members (Member Name, Email); Revert grid (Donor Name, Email); donor detail modal with sections Group Members, Home/Street Address, Mailing Address, Educational Details, Occupation Details, Interests. Paging/sorting/search: client-side DataTables over the full result set (no server paging).
- Row actions: view donor (`individual-donor-details`), delete donor (confirm "Are you sure to delete the Donor?", API `delete-donor`), delete group ("Are you sure to delete the group?", `delete-group`), view group members (`GetGroupMembersList`), promote to admin / demote ("Are you sure to promote as admin?" / "...as donor?", `update-donor-permission` with `DMSRoleId`), edit group, Revert (`fetch-revert-donor-details`, `revert-donor-details`, text "Revert Failed.").
- API used: `donor-details`, `individual-donor-details`, `delete-donor`, `delete-group`, `GetGroupMembersList`, `update-donor-permission`, `fetch-revert-donor-details`, `revert-donor-details`; OptionC groups use `get-SMS-groups-details` and `get-groups-members` which are VMS routes (`VMS_CommonVariables`), outside this slice.
- Messages: "Deleted Successfully.", "Deleted Falied.", "Updated Successfully.", "Permission Updated Successfully.", "Permission Updated Failed.".

#### 2.3.2 Add Donor - action `DonorAdd(donorInfo)`, route `donor-add`
- View `DonorDetails\DonorAdd.cshtml` (layout `_Layout`, model `donorInfo`). The action body is empty (state/country loading is commented out); the page loads states/countries via API `get-donor-add-details` (anonymous).
- Fields: First Name (`txtfirstname`, text, ml50), Last Name (`txtlastname`, ml50), Email (`txtemail`, ml60), Gender radios (Male `MGender`, Female `FGender`, Others `OGender`), Home Number (`txthomenumber`, ml14), Work Number (`txtworknumber`, ml14), Phone Number (`txtmobilenumber`, ml14), Date of Birth (`dpDateofBirth` pickadate), photo (`imageUpload` file, "Please upload only image file.", "Image Name should be within 100 characters."), Physical Address 1/2 (`txtphysicalstreet1/2`, ml200), City (`txtphysicalcity`, ml100), State (`ddlphysicalstate`), Zip Code (`txtphysicalzipcode`, ml10, `Zip_Mask`), Country (`ddlPhysicalCountry`), checkbox "same as physical" (`chkphysical`), Mailing Address 1/2/City/State/Zip/Country (`txtmailing*`, `ddlmailing*`), Education Level (ml200), College Attended (ml200), High School Attended (ml100), Occupation (ml200), Interests (textarea ml200). Phone mask "(###) ###-####". Required rules from `my-profile.js` (messages "Please enter a valid email address.", "Please enter minimum 10 digits."); individual required flags not read in detail.
- Buttons: Save, Save & New, Cancel. JS `donor-add.js`: `DonorInfoSave`, `ProfileUpdate`, `GetDonorAddData`, `IsPhysicalSame`, `UploadProfile`, `Uploadfile`.
- Server calls: image POST to `/DonorManagement/DonorDetails/DonorImageUpload` (MVC); save via API `save-donor-info` (`DMS_MyProfileController.SaveDonorInfo`, GET) and edit via API `updatedonorprofile`; success -> `donor-list`. Messages "Saved Successfully.", "Already Exist.", "Updated Successfully.", "Updated Falied.".
- Business rules: phone, home, work numbers are stripped to alphanumerics server side (`Regex [^0-9a-zA-Z]+`); DOB parsed with `Convert.ToDateTime` (server culture dependent); new donors get a generated password mailed by the API ("Invitation from EcoSystem", containing username and password); duplicate email within the org returns the existing record.
- MVC `SaveDonorInfo(jsonInput)` ([HttpPost]) is dead code: deserialises into `donorInfo` but calls `SaveDonor` which maps to `[Donor].FetchDonorInfo` and returns an empty `View()`.

#### 2.3.3 Import Donors - actions `ImportDonors`, `Testfordata`, `UploadDonorFiles`, `UploadFiles`, `ImportUserdetails`, `ExportDonors`; routes `import-donors`, `export-donors`, `import-userdetails`
- View `DonorDetails\ImportDonors.cshtml` (smart-wizard "Donor Details Upload Wizard", Step 1 "Download Spreadsheet" (link to `ExportDonors` = the .xlsx template at setting `FamilyModuleUpload:DonorImportTemplate` under web root, downloaded as `DonorList_<OrgId>.xlsx`), Step 2 "Upload Completed Spreadsheet" (`customFile` file input, .xlsx only), preview grid with 19 columns (First Name, Last Name, Gender, Email, Date of Birth, Phone Number, Join Date, Address 1, Address 2, City, State, Zip Code, Home Phone Number, Work Phone Number, Education Level, College Attended, Highschool Attended, Occupation, Interests), buttons Back, Next, Save, "Add to Database", Cancel; spinner "Loading").
- Template columns (sheet `DonorList`): "First Name *", "Last Name", "Gender * (M/F)", "Email *", "Date of Birth * (mm/dd/yyyy)", "Phone Number * (numbers only)", "Join Date", "Physical Address 1", "Physical Address 2", "Physical City", "Physical State", "Physical Zip Code", "Home Number", "Work Number", "Education Level", "College Attended", "High School Attended", "Occupation", "Interests". The three upload methods validate different header strings (see defects D-A.40): `Testfordata`/`ImportUserdetails` accept the list above; `UploadDonorFiles` expects "Last Name *", "Address 1".."Zip Code", "Home Phone Number", "Work Phone Number"; `UploadFiles` expects headers with line breaks ("Gender *\n (M/F)", "Physical State\n(e.g. NY)", " Physical Zip Code\n(Please enter 5 digits numbers or in the format of zip+4.)", ...). A file is accepted only if the first 19 header cells match exactly (`colcount == 18`).
- Flow actually used by the wizard (page JS `UserDetailsImport.js`): (1) POST file to MVC `UploadDonorFiles` or `UploadFiles` (returns a DataTable as JSON); for `UploadFiles` the server normalises: phone/home/work numbers to "(###) ###-####", DOB and Join Date to `MM/dd/yyyy`, gender M/F/O/Male/Female/Other(s) to Male/Female/Others (blank -> Male), nulls to "". (2) The preview is validated client side (functions `EmailValidation, PhoneValidation, HomeNumberValidation, WorkNumberValidation, GenderValidation, DOBValidation, ImportZipCodeValidation, FirstNameValidation, LastNameValidation, SaveValidation`; messages "Please fill the mandatory fields.", "Please Upload Valid File.", "Upload Valid File."). (3) API `user-details-import` (POST) in batches of 300 rows with `$`-joined columns, then `get-imported-user-details` and `donor-import-email-existscheck` (ActionId 2) to flag emails that already exist ("Already Exist."), allow editing (`UpdateUserdata`) and re-submit with `UserId` list. "Imported Successfully." -> `/donor-list`.
- `UploadDonorFiles` (async) also writes the parsed rows into the staging table via `SaveImportedUserdetails` (`[Donor].[SaveUploadDonorDetails]`, 300-row chunks of `$`-joined strings, first row removed) after calling `DeleteImportedUserdetails` (`[dbo].[GetImportedUserDetails]` with OrgId, ActionId 1 = clear staging for the org).
- `ImportUserdetails` / `Testfordata` use the OLE DB ACE 12.0 provider on a saved copy of the file and `SqlBulkCopy` into `[dbo].[ImportedUserDetails]` using the connection-string setting `OptionCConnString`; in `Testfordata` the bulk-copy block is commented out. Saved copies go to `StaticFilePath\Attachment\EcoSystem\Userupload` (name `<OrgId>_<guid>.xlsx`); first copies of every upload also go to `wwwroot\Donor_Import\<client filename>` (`SaveUniqueFile`).
- Spreadsheet engine: GemBox.Spreadsheet (licence set in code; value not recorded here).
- Server-side import in the API: `DMS_MyProfileController.UserDetailsImport` (POST, many string params, `$`-delimited): when `UserId` is empty -> new users: per 300-row chunk calls `[Donor].[ImportDonorDetails]` (params OrgId, CreatedBy, IsTruncate(=chunk offset), FirstName ... Interests, all `$`-joined); gets back rows; per 50 emails POSTs the email list to the external OptionC API `{OptionCapi}/V1/CLogin/ImportUserDetails` which returns `existUserDetails` and `newUserDetails`; calls `[Donor].[UploadDonors]` twice (existing OptionC users: UserId, FirstName, LastName, Gender, Email, DMSRoleId, DateOfBirth, PhoneNumber; new users: Email list, ActionId 1, OrgId); merges rows into `UserEmails`; then a background thread mails every new user ("Invitation from EcoSystem" with Username and plain Password, Org name, link `DMSURL`) and every existing OptionC user an invitation without password. When `UserId` is supplied (edit-and-resubmit of conflicted rows) it calls `[Donor].[UpdateImportDonordetails]` per chunk.
- Export: only the template download (`ExportDonors`); there is no donor-list export.

#### 2.3.4 Top Donor List - `TopDonorList`, route `top-donor-list`
View `DonorDetails\TopDonorList.cshtml` (no layout assignment found in the view; uses default). Grid: Action, Donor Name, Phone Number, Email, Estimated Gifts Value, Funds Raised. Data: API `get-top-donor-details?OrgId` (`[Donor].[GetTopDonorDetails]`). Client DataTables, no filters. Row action opens donor (single donor donations).

#### 2.3.5 Other `DonorDetailsController` actions
| Action | Route | Behaviour |
|---|---|---|
| `GetDonorDetails(EventId)` [HttpGet] | none (`/DonorManagement/DonorDetails/GetDonorDetails`) | returns the demo DataTable from `DonorTempTableRepository.CreateTemptable` (hard-coded sample donors); not used by pages read |
| `DonorImageUpload(FileName)` | none | saves each posted file to `StaticFilePath\Attachment\EcoSystem\DonorProfile\<client file name>` and returns the file name; used by Add Donor |
| `SaveDonorImageFile`, `SaveUniqueFile` | none | public helper methods that MVC exposes as actions (D-A.48) |

### 2.4 Donor self-service - `EndUserController` (donor role 3)

#### 2.4.1 My Profile - `EndUserProfile(UserId, IsAdmin="false")`, route `profile`
- View `EndUser\EndUserProfile.cshtml` (titles "Donor Profile", "Edit Donor", "Edit My Profile", "My History"). Sets session `DonorId` and `IsAdmin` from the query.
- Fields: First Name (`txtfirstname` ml50), Last Name (ml50), Email (`txtemail` email ml50), Gender (Male/Female/Others), donation-type radios Cash/Gift/Cheque (profile "My History" preference), Home/Work/Phone Number (ml14), Date of Birth, photo upload, read-only Referred By / Referred On / Referred Through / Joined On, Physical Address 1/2 (ml100), City (ml50), State, Zip Code (ml10), Country, "same as physical" checkbox, Mailing Address 1/2 (ml100), City (ml50), State, Zip, Country, Education Level (ml200), College Attended (ml200), High School Attended (ml100), Occupation (ml200), Interests (ml200). Buttons Save, Save and Continue, Cancel.
- API: `getdonor-profile` (GET, `[Donor].[GetDonorProfile]`; tables: profile, states Table4, countries Table5 as seen in the dropdown binder), `updatedonorprofile` (GET; the whole profile JSON in a query string), image POST to MVC `EndUser/UploadFiles` (client-supplied `UserId` and `OldDonorProfileName`; file stored as `<name>_<UserId><ext>`; old file deleted).
- Messages: "Updated Successfully.", "Updated Falied.".
- Duplicated MVC actions (unused by the page): `GetDonorProfile` (POST-less, JSON of `ResultArgs`, uses session `UserId`) and `UpdateDonorProfile(DonorInfo)` (same parameters as the API but takes RoleId/OrgId/MasterUserId from session and `IsAdmin = RoleId == 1`).

#### 2.4.2 Events list and share - `Event(Name)`, route `event`; `Event_Details(...)`, route `event-info`; `RecentCommitments`, route `recent-commitments`
- `Event.cshtml`: event cards (data from API `GetEventInformation?DonorId&ActionId` in `events.js`; MVC `GetEventdetails` returns hard-coded demo events and is unused), Event Share modal: Share via Email (`txtemails` ml100, `txtemailcontent` ml100, validation `share-email.js`), Share via Group (`grouplist`, `orglist`, `share-group.js`), buttons Facebook, Email, Twitter, Group; actions Add to wishlist (`AddWishList`), Donate. API: `GetEventInformation`, `AddWishList`, `GetGroupsByEvent`, `SaveSharedEventsViaGroup`, `checkexists-donor`; MVC `EndUser/GetEncryptedLink`, `EndUser/ShareEventsToEmail`.
- `ShareEventsToEmail(sharetoemail)` / `GetEncryptedLink`: build `{DMSURL}Login/index?Sharedthrough=<enc>&SharedOn=<enc today>&SharedBy=<enc>&SharedEventId=<enc>&SharedOrgId=<enc>&IsDMSAccess=<enc 1>`; mail subject "Invitation From Donor Management System", body with unescaped Event Name, Event Description, "Referred By" (session UserName), free text, link; one mail per comma-separated address; returns bool of the last send only.
- `Event_Details(IsShared, EventId, Isfromadmin, MMOrgId, IsfromDashboard, SharedEvent_GroupId, Wishlist)`: copies the parameters into TempData; view `Event_Details.cshtml` with buttons Share, Donate, Add to Wishlist, Cancel; API `get-explore-event-details`, `AddWishList`. `RecentCommitments`: static shell (columns Action, Event, Committed Date, Committed Amount, button Add; no data script).

#### 2.4.3 Make Donation (online money donation and in-kind commitment) - `Make_Donation`, route `donation`
- Action (GET): `Make_Donation(IsInkind=0, IsShowEvent=1, eventid=0, RefId=0, TotalAmount=0, FuzeId=0, ResultCode=0, ResultDetails="", PaymentStatus=0, AccountType="", ID=0, UserID=0, TransactionId=0, IsBacktoOrg=2, Orgpay=0, OrgId=0, MMOrganizationId=0, MMOrgId=0, EventImage="", CategoryOrgId=0, UserId=0, SharedEvent_GroupId=0, IsfromVMSorEMS=0, RoleId=0)`.
  - Stores `EventId` in session when `eventid > 0`; TempData: UserId, DMSRedirectUrl (setting `DMSRedirectUrl`), IsInkind, IsShowEvent, TransactionId, eventid, result="-99", IsBacktoOrg, Orgpay, OrgId, MMOrganizationId, MattMoneyOrgId, CategoryOrgId, SharedEventGroupId.
  - If `IsfromVMSorEMS == 1`: calls `[Donor].[AuthorizeVMSUserInDMS]` (OrgId from session, UserId, DMSRoleId from the query) - grants a VMS/EMS user donor access.
  - If `ResultDetails` is not empty (this is the MattMoney return): calls `[Donor].[UpdatePaymentInfo]` with RefId, TotalAmount, FuzeId, ResultCode, ResultDetails, PaymentStatus, AccountType, ID, MMUserID and, on success, sets TempData `result=99, TransactionAmount, RefId, ResultCode`; the page then shows the Payment Details panel. All values come from the query string (D-A.3).
- View `EndUser\Make_Donation.cshtml` (about 64 KB; headings Make Donation, Matt Money, Payment Details, Survey). Fields: Donation Method radios `online` ("Online Donation") / `inkind` ("In Kind"); Pay As (`PaymentType` Individual/Group, `GroupLevel` select, `ddlOrganizationLevel` organisation); Category (`ddlCategory`, charitable-organisation donation purpose); Amount (`txtAmount`, text, ml15; quick buttons $100, $200, $500, Others); Donation Frequency (`ddlDonationFrequency`: 1 One Time(Immediate), 2 One Time(Schedule), 3 Weekly, 4 Monthly, 5 Anually); Choose Date / Effective From (`txteffectivefrom`, `txteffectivefrommonth`, `txteffectivefromyear`), Authorized Until Date (`txtauthorized`, `txtauthorizedmonth`, `txtauthorizedyear`), monthly day (`ddlMonthdate`), "Post Payment on these days:" weekday checkboxes, Upcoming date (`txtUpcomming`); Prayer Intentions (`intention` checkbox + `txtIntention` textarea ml200, "Say your Intentions / Add your Intentions"); "Change Account in Matt Money" (`checksetting`); terms checkbox "I Agree to the" (`customCheck1`); Year Picker (`yearpicker`). In-kind panel table: No, Gift Type, Required Quantity, Raised Quantity, Donated Quantity, Committed As Individual, Committed As Group, Committed Quantity (`committedQuantity_n`, ml4, numeric only), Committed Date (`committedDate_n`, enabled only when quantity > 0). Buttons Pay, Update, Cancel, Save Commitment, Submit (survey), Skip.
- JS `event-donation.js` (47 KB): functions `SaveDonation`, `UpdateDonation`, `SaveCommittment`, `GetDonationInfo`, `ValidateRecurringdates`, `InkindCommittmentFrom`, `showSlides` (event image carousel from `/Attachment/EcoSystem/EMSCoverImage/`), `Clearfieldvalues`. API calls: `GetDetailsforDonation` (event, groups, org categories), `get-event-info` (`[Donor].[GetEventInfo]`, includes MM_UserId, FuzeId, MMOrganizationId), `save-donation-details` (GET, `DonationInfo` JSON; part B controller `DMS_EventDonationController`, SP `[Donor].[SaveDonationDetails]`), `Update-donation-details` (edit a recurring/scheduled donation, SP `[Donor].[EditRecurringTransaction]`), `get-donation-info`, `save-committment` (POST, in-kind pledges), `fetch-admin-survey`, `save-donor-survey`.
- Online donation flow: validate (minimum donation of $1.00, toast "Please enter a minimum of $1.00 for your donations."; "Please select valid date range."; "You do not have any groups."); `SaveDonation` posts `{OrgId, EventId, DonorTypeId (PaymentType), DonatedBy (user id for individual, `GroupLevel` for group), DonationFequency, Amount, EffectiveFrom, Authorizeduntil, RecurringDate, RecurringDays (CSV weekdays), PrayerIntention/PrayerIntentionId, IsChangeAccount, IsRecurring (frequency != 1), RedirectUrl, MM ids}`. The API creates the donation row(s) with processing status and calls MM `api/MMPayment/MMAccessToken?OrgId&Amount&Id&IsChangeAccount&IsRecurring&RedirectUrl&MMUserId`; the browser is redirected to MM to authorise the account; MM returns to `/donation?...` (`UpdatePaymentInfo`), after which the donor may answer the event survey (optional Skip). One-time-immediate: payment is posted immediately; weekly/monthly/yearly create a recurring transaction with start (`EffectiveFrom`) and end (`Authorizeduntil`); edit supported through `Update-donation-details` with `TransactionId`; MM account change through `AddMMAccount`.
- In-kind flow: donor commits gift quantities with a committed date per gift, individually or as a group; after "Committed Falied." / "Committed quantity can not be empty or 0." checks it posts `save-committment` with CSV lists (`DonorTypeId`, `DonatedByGroup`, `CommittedQuantitys`, `CommittedDates`, event id) and goes to `/my-committments`.
- Messages: "Saved Successfully.", "Unable to save.", "Updated Successfully.", "Committed Falied.", "Please answer any one question." (survey).
- `EditRecurringCharges` (action, no route): returns the `Make_Donation` view (edit mode driven by JS using `TransactionId`).

#### 2.4.4 Wishlist / Add to Cart - `AddtoWishlist(IsBacktoOrg, MMUserId, Id)`, route `addtowishlist`; `AddtoCart`, route `addtocart`
- `AddtoWishlist`: when `MMUserId > 0` stores it in session `MM_RefId`; with `Id > 0` calls `[dbo].[UpdateMMUserId]` (MMUserID, ID) = link the donor to MM account after MM sign-up; TempData `RediretAccountSetupUrl` (setting `RediretAccountSetupUrl`), `IsBacktoOrg`.
- View `AddtoWishlist.cshtml`: grid My Wishlist (Action (remove), Organization Name, Event Name, Image, Description, Amount (editable, numeric), "Donate As Individual", "Donate As Group" (group select; "You do not have any groups."; "This field is required.")); total amount hidden `htotalamount`; "Matt Money" account-setup prompt (button "Please click here."); on Pay: posts the selected events to MVC `api/UpdatePaymentStatus/update-wishlist` and shows a "Payment Statement Summary" grid (Organization, Event, Amount, Payment Status, Payment Details). Amount minimum $1.00; remove confirm "Are you sure to remove the event?", "Removed Successfully.".
- API: `donor-wishlist` (`[Donor].[GetDonorWishList]`, 3 tables: wishlist, groups, organisation), `remove-donor-wishlist` (inline `UPDATE [Donor].[MyWishlist] SET IsDeleted=1 WHERE WishlistId=`), `check-wishlist-exists` (inline `select count(WishlistId) ... where DonorId= and IsDeleted=0`), `AddWishList` (part B).
- `update-wishlist` (`UpdatePaymentStatus.UpdateWishlist`, GET, `DonationInfo` = `$`-separated records of comma-separated values: EventId, DonorTypeId, DonorId, DonatedBy, Amount, OrgId(MM), OrgName, EventName): for each record with amount > 0 calls `[Donor].[SaveDonationDetails]` (frequency 1, one-time), then POSTs to MM `api/MMAutoPayment {OrgId, MMUserId (session MM_RefId), PaymentAmount, PaymentId}`; on result code 0 calls `[Donor].[UpdatePaymentInfo]` with the MM response, else `[ACH].[UpdateFailedTransactionInfo]`; returns a DataTable (Orgname, Eventname, Amount, Paymentstatus, Paymentdetails).
- `AddtoCart`: static mock (hard-coded names and amounts, inputs `txt1..3`), no data source.

#### 2.4.5 My Giving - `MyGiving`, route `my-giving`
- View `EndUser\MyGiving.cshtml`, JS `my-giving.js`. Tabs: Individual / Group Donors (radio), Active Recurring Transactions, Inactive Recurring Transactions, In-hand. Filters: "Is Online Donation?" (All/Yes/No), Donation Type (By Cash/Gift/Check/CC/eCheck), Payment Status (Processing/Funded/Cancelled). Grids: donations (Event Name, Organization Name, Group Name, Donation Type, Donation Date, Donation Category, In Kind, Gift Type, Check Number, No Of Gifts, Status, Amount, Action), active recurring (Event Name, Group Name, Donation Frequency, Start Date, End Date, Amount, Action), inactive recurring (+ Effective Date), transaction history (Donated Date, Transaction Status, Amount).
- Row action "Stop Recurring": modal with Stop On (`dpRecurringstop`, ml50, must be selected: "Please Select Date.") and Comments (`txtComments`, ml200); API `stop-recurring?TransactionId&StopOn&Comments` -> "Recurring Stoped Successfully.". API `get-my-giving?DonorId&DonorTypeId&TransactionType&IsonlineDonation&DonationType&PaymentStatus` (`[Donor].[GetDonorDonationDetails]`; returns table 0 only for type 1, tables 0+1 for type 2, table 0 for type 3).

#### 2.4.6 My Commitments (pledges) - `MyCommittments`, route `my-committments`
View `EndUser\MyCommittments.cshtml`; grid Action (delete), Event Name, Group Name, Gift Name, Committed Date, Committed Quantity, Committed Amount; API `get-commitment-details?DonorId&ActionId&CommitmentId` (`[Donor].[GetPledges]`), delete via `Delete-commitment-details?DonorId&CommitmentId|DonationId&ActionId` (same SP with a different ActionId; `DonationId` > 0 deletes a scheduled money pledge, else an in-kind commitment). Confirm "Do you want to delete this commitment?", "Deleted Successfully.", "Deleted Falied.". `FetchCommitmentAmountDetails` (`fetch-commitmentamount-details?DonationId`, `[Donor].[GetEventInfo]`) loads a pledge for editing.

#### 2.4.7 Other donor pages
| Page / action | Route | What it shows | API |
|---|---|---|---|
| Subscription `Subscription` (`Subscription.cshtml`) | `subscription` | tabs Subscribe / View History; organisation and group lists with subscribe/unsubscribe confirm; OptionC org logos | `GetDMSSubscriptionDetails` and `GetOrganizationHistory` (`[Donor].[GetDonorOrganizationDetails]`), `UpdateGroupSubscription`, `UpdateOrgSubscription` (`[Donor].[UpdateSubscription]`; server inverts `IsSubscribed`) |
| Failed Donations `Faileddonation` | `donor-failed-donation` | failed online (Event Name, Donation Category, Reference Id, Failed Reason, Failed Date, Amount) and failed cheques (Check Date, Check Number, Reason, Check Amount); Print/Excel/Word via `Exports.js` | `FetchAllFailedDonations` (`[Donor].[FetchAllFailedTransactions]`) |
| Invited Tree `InvitedTree` | `invited-tree` | event select `ddleventid`, donor select `ddldonorlist`, org-chart tree (`newtreeview.js`) with donated amounts | `get-invited-event-donors` (`[Donor].[GetInvitedTreeEvents]`), `get-invited-tree` (`[Donor].[GetInvitedTreeView]`) |
| Donor Access `DonorAccess` | `donor-access` | "Donor Rights Settings" grid Donor Name, Email, "DMS Access Rights?" checkbox; script `report-individual-donor-list.js` | `GetDonorAccess` (`[Donor].[GetDonorsListforRights]`), `SaveDonorAccess` (`[Donor].[DonorAccessRights]`) |
| My History `MyHistory` | `my-history` | action returns its view (view not found under EndUser/; not read) | |
| Donor Donations `DonorDonations` | `donor-donations` | grid Event Name, Is a Gift, Gift Type, Quantity, Funds Raised, "My Wishlist" | static shell, no data script |
| `UpdatePaymentStatus(APIParameters)` | route `paymentstatusupdate` | MVC JSON endpoint to set a donation payment status: params ACHTransactionRefId, FuzeId, PaymentStatus -> `[dbo].[UpdatePaymentStatus]`; returns `{ResultCode 0/1, ResultDetails}` | duplicates `api/UpdatePaymentStatus` POST |

### 2.5 Donations and pledges - admin side (`DonationDetailsController`, `DMS_DonationsController`)

#### 2.5.1 Donation List - `DonationList`, route `donation-list`
- View `DonationDetails\DonationLIst.cshtml` (layout `_Layout`, model `DataTable`), scripts `donation-details.js` (52 KB), `ChequeRejectStatus.js`.
- Filters: "Choose Filters" (`DynamicFilters` select: which of the filters below to show), Event Status, Donor Type (`ddlDonorType`: Individual Donor / Organization Donor / Group), Group Name, Events/Organization, Start Date (`startdate`), End Date (`enddate`) with rule "End Date can not be less than Start Date.", button Filter and Add (goes to in-hands).
- Grids (client DataTables): Funds-given summary (Event Name, Group Name, Donor Name, Email, Funds Given); in-kind/gift (Donor Name, Email, Phone number, Is Inkind, Category Name, Gift Type, Description, Donation On, Gift Quantity, Amount, Action); cheque (Event Name, Group Name, Donor Name, Email, Check Number, Check Submitted Date, Check Date, Description, Amount, Status, Reason for Check Rejected, Donated On); online history/transaction drill-down (Donor Name, Transaction type, Donated Amount, ...).
- Row actions: cheque approve/reject - `AlertUpdateChequePayment` confirm then modal with Reason (`txtreason`, ml500) -> API `update-check-payment?ChequeId&Status&Reason` (`[Donor].[UpdateChequePayment]`); success toast "Updated Successfully."; reason shown via `GetChequeRejectedReason`. Transaction history (`GetTransactionHistory`, API `get-online-donation-history?DonatedGroup&EventId&DonorTypeId&StartDate&EndDate&DonorId`).
- API: `get-donationcommon-values?OrganizationId` (`[Donor].[GetDonationCommonFields]`: lists of events, donor types, groups, donors used to fill the filters), `GetDonationDetails?OrganizationId&FilterId&EventStatuId&EventId&DonorTypeId&DonatedBy&StartDate&EndDate` (`[Donor].[GetDonationDetails]`; params `OrganizationId, FilterId, EventStatus, EventId, DonorType, DonatedBy, StartDate, EndDate`), `update-check-payment`, `get-online-donation-history`.
- MVC `GetDonationDetails` (route `GetDonationDetails`) returns the hard-coded demo DataSet from `DonationTemptable` (not used by the live page).
- Cheque status values: not found as constants; the integer `Status` is passed through (JS `ApplyChequeDonation`, assumed approve/reject).

#### 2.5.2 Gift / Cash In Hand - `Inhands(ActiveDonationType=1)`, route `in-hands`
- View `DonationDetails\Inhands.cshtml` (layout `_Layout`), scripts `inhand-gifts.js`, `validation/inhand-gifts.js`. TempData `ActiveDonationType`. Admin records a donation received offline.
- Fields: Donation From (`ExistingDonor` / `NewDonor` radio); Donation For (`ddlDonationTo`: 0 Event / 1 Charitable Organization); Donor Type (`ddlDonorType` 1 Individual / 2 Group); New donor: First Name (`txtfirstname` ml50), Last Name (`txtlastname` ml50), Email (`txtemail` email ml60), Phone Number (`txtphonenumber` ml14, "Please enter minimum 10 digits."); Existing: Donor Name (`ddlDonorList`), Group Donors (`ddlGrouplist` grouped Family Groups / Friends Groups), Group Member (`ddlmemberlist`); Events (`ddlEventList`; in-kind events switch `IsInkindEvent=1` and show a table In Kind Gifts: Item Name, Required Quantity, Total Item Quantity, Contribution Quantity, Overall Estimate Amount); Category (`ddlOrgDonationCategory`); Donation Type radios Cash / Gift / Check; Check Number (`txtchequenumber` ml20), Account Number (`txtaccountnumber` ml17), Check Date (`chequedate`); Gift Type (`txtgifttype` ml100), Gift Quantity (`txtgiftquantity` ml10, numbers only); Amount (`txtamount`, pattern `^\$\d{1,3}(,\d{3})*(\.\d+)?$`); Description (`txtdescription` ml500). Buttons Save, Cancel.
- Rules: amount must be at least $1 ("Please enter minimum amount of $1."), amount integer part at most 8 digits ("In amount field length should be with in 8."); in-kind event with no contribution quantity -> "You have selected inkind gift, Please put entry on inkind contribution quantity field."; email already registered -> "Email is exists already."; "Registered Successfully." / "Registered failed.". After save for a new donor a password mail is triggered (`SentPassword` -> MVC `Login/SentPasswordToNewUser`).
- API `GetInhandDetails?OrganizationId[&EventId]` (`[Donor].[GetInhandDetails]`; tables: 0 donors (DonorId, DonorName), 1 groups (GroupId, GroupName, IsFamilyGroup), 2 events (EventId, EventName), 3 categories), `fetchgroupmembers`, `SaveInHandsByAdmin` (GET): when `DonorType == 2` registers the donor first with `[Donor].[DonorRegister]` (FirstName, LastName, Email, CreatedBy, PhoneNumber, OrgId, IsaDonorRegistration, SharedBy, SharedOn, SharedGIdOrBId, SharedEventId, Sharedthrough=0, DMSAccess, IsFromInHand=1, IsPublicUserSignUp=0, RoleId=3, IsOptionCUser=0, OptionCUserId=0), takes DonorId and generated password from table 0; then `[Donor].[SaveInHandsDetails]` (EventId, IsInkindEvent, IsFromInHand=1, OrgId, DonorTypeId, DonationType, DonatedByGroup, DonatedDonorId, GiftType, GiftQuantity, InkindItemId (CSV), InkindQuantity (CSV), ReceivedBy, Amount, AccountNumber, ChequeNumber, ChequeDate ("now" -> empty), Description, DonationTo, CategoryId (only when DonationTo true), EstimateAmount (CSV)). Response: JSON list `[Success|Failed, email, "1" when the email already existed else "0", generated password]`.
- Business rule: an existing donor is required for donor type 1; for a new donor the email must not already exist.

#### 2.5.3 Pledges (donor commitments) - `DonorCommitments(EventId=-1, DonorType=2)`, route `donorcommitment-list`
- View `DonationDetails\DonorCommitments.cshtml`, JS `committments-admin.js`. TempData `EventId`, `DonorType`. Filters: Events (`ddlevents`), Donor Type (`donortype`: Group / Individual), button Filter.
- Grids: commitments list (Event Name, Donor Name, Group Name, In Kind, One-Time, Gift Type, Committed Quantity, Committed Date, Committed Amount; row action opens confirmation); pledge status summary per gift (Event Name, Gift Type, Required Quantity, Total Committed Quantity, Total Received Quantity, Quantity yet to receive, Committed Amount).
- API `get-committment?DonorType&EventId&OrgId` (`[Donor].[GetCommittments]`), `get-committment-status?EventId&OrgId` (`[Donor].[GetPledgesStatus]`).

#### 2.5.4 Commitment confirmation (receive pledged gifts) - `CommitmentConfirmation(DonorType, DonorId, EventId)`, route `commitment-confirm`
- View `DonationDetails\CommitmentConfirmation.cshtml` (sections Confirm Donation, Donor Profile, Event Info with image carousel). Grid: No, Gift Name, Required Quantity, Committed Quantity, Committed Date, Received Quantity (numeric, mandatory: "Received quantity can not be empty."), Estimate Amount, Received By, Received On; buttons Confirm, Cancel. TempData `Committemnt_*` (typo in key).
- API `get-inkind-committment?DonorType&DonorId&EventId&ActionId` (`[Donor].[GetCommittmentsForConfirmation]`) and POST `confirm-Inkindcommittment-admin` (body `InkindCommittment {ActionId, OrgId, ItemIds, CommittmentIds, ReceivedQuantitys, ReceivedBy, EstimateAmount}` as CSV strings, same SP with a different ActionId); success -> "Saved Successfully.".

#### 2.5.5 Other donation pages
| View/action | Route | Notes |
|---|---|---|
| Single Donor Donations `SingleDonorDonations(DonorId)` (`SingleDonorDonations.cshtml`) | `single-donations` | TempData `DonorId`; sections Donor Info, Profile, Address, Donation Details grid (Event Name, Organization Name, Group Name, Donation Date, Donation Type, Donation Category, In Kind, Gift Name, Donated Qty, Check Number, Amount); Back. API `get-individual-donor-donation-details?DonorId&OrgId` (`[Donor].[GetIndividualDonorDonationDetails]`) |
| Org Donation Purpose `OrgDonationPurposeView` (`OrgDonationPurposeView.cshtml`) | `GetOrgdonationpurpose` | "Charitable Organization Donation" categories: "Include Deleted Category" radios (`CatYes`/`CatNo`), grid Action (edit/delete), Category Name; Add Category modal: Category Name (`txtcategoryname`, ml100). Messages "Saved Successfully.", "Updated Successfully.", "Deleted Successfully.", "Could not save, Category Already Exists.", "Could not update, Category Already Exists.", "Are you sure to delete this category?". API `getorgdonation-category?ActionId&OrgId&CategotyId&CategoryName&IsDeleted&IncludeDeletedCategory` (`[Donor].[GetOrganizationDonationCategory]`: one SP for list/add/update/delete via ActionId) and `GetOrganizationCategory?categoryId` (`[Donor].[GetOrganizationCategory]`) |
| `AddToCartDonation`, `MakeDonation` (routes `add-to-cart`, `make-donation`) | | empty actions returning views that do not exist in the folder; unused |
| `GetOrgdonationpurpose` route name is a lower-case-g variant of `getorgdonation-category` (API) | | naming only |

### 2.6 Account settings and MattMoney set-up (`AccountSettingsController`, `MattMoneySettings`, `UpdatePaymentStatus`)

- `AccountSettingsController`: `AddAccountSettings` (route `account-add`), `ViewAccountSettings` (route `account-view`), `MattMoneySetUp` (route `matt-money`). Each returns its static view; the repository class `AccountSettingsRepository` is an empty shell. The menu entry for account settings is commented out in `_LayoutDMSMenu`.
- `AddAccountSettings.cshtml` (mock): Account Holder's First/Last Name, Transaction Type (select eCheck / Credit Card), Account Type (Checking), Account Holder Type (Personal / Business radios), Enter and Re-enter Routing Number (type password), Account Number / Re-enter Account Number, Card Type radios (Amex, Discover, MasterCard, Visa), Card Number / Re-enter Card Number, Expiration Date, CVV, terms checkbox, Save, Cancel. No submit handler and no server action exist: this is not a live card/ACH capture form.
- `ViewAccountSettings.cshtml` (mock): grid Action, Account/Card Holder Name, Account No, Account Type, Status, Primary (radio). Static.
- `MattMoneySetUp.cshtml` and `Organization\Mattmoney.cshtml` (mock): Enable Matt Money (Yes/No), Date Matt Money Is Enabled, Fuze ID, Merchant ID, Service Fee Paid By (Payor/Payee), Service Fee Plan (One-time/Annual or Per Transaction), Enable Automatic Withdrawal? and "Automatic Withdrawal Used For" (Tuition Only / All Transactions), Annual Service Fee, Maximum Number of eCheck Transactions Allowed Per Year, Processing Fee Per eCheck Transaction, Enable eCheck Set-up Fee + Refundable?, Enable Credit Card Set-up Fee + Refundable?; Save, Cancel. Static; no save handler.
- Real MM linkage (no UI): `MattMoneySettings` API controller (MVC project, route `api/MattMoneySettings`, `[ApiController]`, anonymous):
  - `POST api/MattMoneySettings?OrganizationId&MMOrganizationId&FuzeId&MerchantId&AchEnable` -> `[dbo].[UpdateMMSettings]` (OrganizationId, MMOrganizationId, FuzeId, MerchantId, IsAchEnable); returns `{ResultCode 0/1, ResultDetails}` ("Mattmoney settings updated." / "Unable to update mattmoney settings.").
  - `POST api/MattMoneySettings/update-Mattmoney-userid?IsBacktoOrg&MMUserId&Id` -> sets session `MM_RefId`, `[dbo].[UpdateMMUserId]`.
  - `UpdatePaymentStatus` controller (`api/UpdatePaymentStatus`, MVC project, anonymous): `POST api/UpdatePaymentStatus?ACHTransactionRefId&FuzeId&PaymentStatus` -> `[dbo].[UpdatePaymentStatus]` (ACH settlement callback from MM); `GET api/UpdatePaymentStatus/update-wishlist?DonationInfo` (see 2.4.4); scaffold stubs `GET`, `GET {id}`, `PUT {id}`, `DELETE {id}` returning dummy values.
- Organisation to MM registration happens at organisation creation: `DMS_SuperAdminController.SaveOrganization` (IsUpdate == 0) POSTs the organisation to MM `api/MMUpdateOrgDetails` and stores the returned `OrgId`/`MMOrgId` through `UpdateMMSettings`.

### 2.7 Super admin API (`DMS_SuperAdminController`)

| Action | Route / verb | Params | SP / calls | Notes |
|---|---|---|---|---|
| `GetOrganizationList` | `GET ~/get-organizationSetup` | ActionId, OrganizationId | when ActionId == 1 external OptionC `V1/CLogin/SchoolSearh`; `[dbo].[GetOrganizations]` | returns `{getbasicOrgdetails, getOptionCOrgdetails}` JSON strings |
| `SaveOrganization` | `GET ~/save-organization` | OrgSetupDetails (JSON: OrganizationId, IsOptionCOrganization, EVDStartDate, EVDEndDate, IsEMSAccess, IsVMSAccess, IsDMSAccess), OrgBaiscInfo (JSON: organizationName, orgCity, principalTitle/First/Last, orgPostalCode, orgCountry, orgMainPhone, orgAddress, orgState, orgFax, schoolEMail, logo), IsUpdate | `[dbo].[SaveOrganizations]`; for OptionC orgs PUT `OptionCAuthapi V1/EVD/update-evd-access`; on create POST to MM `api/MMUpdateOrgDetails` then `[dbo].[UpdateMMSettings]` | non-OptionC org id returned as `NonOptionCOrgId` |
| `GetSuperAdminDashboardDetails` | `GET ~/superadmin-dashboard-details` | IsOptionCOrganization | `[dbo].[GetSuperAdminDashboardDetails]` | |
| `GetEcoSystemAccessRights` | `GET ~/get-ecosystem-accessrights` | ActionId (1 list, 2 save), Orglist, Dmsaccessrights, Vmsaccessrights, Emsaccessrights (CSV) | `[dbo].[GetEcoSystemAccessRights]`; ActionId 2 also PUTs `V1/EVD/update-multiple-org-evd-access` to OptionC | bulk access change via GET |
| `SaveChatDetleteTime` | `GET ~/save-chat-delete-time` | Deletehours, ActionId | `[dbo].[GetGroupChatDeleteTime]` | group-chat retention hours (ActionId 1 save, else read) |

### 2.8 Donor/profile/group API (`DMS_MyProfileController`, JWT) - donor-side actions only; group/business chat actions are listed for completeness because they share the controller

| Action | Route / verb | Params | SP | Notes |
|---|---|---|---|---|
| `GetDonorProfile` | `GET ~/getdonor-profile` | DonorId | `[Donor].[GetDonorProfile]` | DataSet (profile, ..., Table4 states, Table5 countries) |
| `UpdateDonorProfile` | `GET ~/updatedonorprofile` | DonorInfo (JSON `DonorInformation`) | `[Donor].[UpdateDonorProfile]` | params DonorId, IsAdmin, OrgId, RoleId, FirstName, LastName, Email, PhoneNumber, Gender, DonorImage, DOB, PhysicalAddress1/2/City/ZipCode/State/Country, SameasPhysicalAddress, MailingAddress1/2/City/ZipCode/State/Country, HomeNumber, WorkNumber, EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests; IsAdmin/OrgId/RoleId taken from the client JSON |
| `SaveDonorInfo` | `GET ~/save-donor-info` | DonorInfo, DMSURL, Orgname | `[Donor].[SaveDonorDetails]` | new donor + welcome mail with username/password when a password comes back; returns the DataSet |
| `GetDonorAddDetails` | `GET ~/get-donor-add-details` (AllowAnonymous) | none | `[Donor].[GetDonorAddDetails]` | states and countries |
| `DeleteDonor` | `GET ~/delete-donor` | OrgId, UserId | `[Donor].[DeleteDonorDetails]` | |
| `UpdateDonorPermission` | `GET ~/update-donor-permission` | DonorId, OrgId, DMSRoleId | `[Donor].[UpdateDMSPermission]` | promote/demote admin |
| `FetchDonorAccess` | `GET ~/GetDonorAccess` | OrgId | `[Donor].[GetDonorsListforRights]` | |
| `SaveDonorAccess` | `GET ~/SaveDonorAccess` | OrgId, ActionId, Userlist CSV, Dmsaccessrights CSV | `[Donor].[DonorAccessRights]` | |
| `UserDetailsImport` | `POST ~/user-details-import` | see 2.3.3 | `[Donor].[ImportDonorDetails]`, `[Donor].[UploadDonors]` (x2), `[Donor].[UpdateImportDonordetails]` | external OptionC `V1/CLogin/ImportUserDetails`; background mail thread |
| `GetDonorOrganizationsDetails` | `GET ~/GetDonorOrganizationsDetails` | DonorId, Ref_DonorId, ActionId, status | `[Donor].[GetDonorOrganizationDetails]` | |
| `GetSharedEventsByGroup` | `GET ~/GetSharedEventsByGroup` | DonorId, ActionId, EventId, GroupId | `[Donor].[GetSharedEventsByGroup]` | |
| `GetIDDonatioDetails` | `GET ~/get-individual-donor-donation-details` | DonorId, OrgId | `[Donor].[GetIndividualDonorDonationDetails]` | single-donor donation grid |
| `GetOrganizationCategory` | `GET ~/GetOrganizationCategory` | categoryId | `[Donor].[GetOrganizationCategory]` | |
| `GetGroupDonations` | `GET ~/get-group-donations` | GroupId | `[Donor].[GetGroupDonationByGroupAdmin]` | group admin's view of group giving |
| Group and business (shared controller) | `~/save-group`, `~/save-business`, `~/GetCreatedGroupList`, `~/GetCreatedBusinessList`, `~/GetGroupMembersList`, `~/GetGroupDetails`, `~/GetBusinessDetails`, `~/CheckEmail`, `~/save-groupmember`, `~/save-businessmember`, `~/delete-newgroupmember`, `~/update-group-operations`, `~/delete-group-member`, `~/delete-group`, `~/exit-group-member`, `~/new-groupmembers`, `~/update-group-mailsent`, `~/fetchgroupmembers`, `~/GetGroupMessages`, `~/SaveGroupChat`, `~/Deletechat`, `~/get-chatbot-notification` | | `[Donor].[SaveGroupDetails]`, `SaveBusinessDetails`, `GetGroupViewList`, `GetBusinessViewList`, `SaveGroupMemberDetails`, `GroupOperations`, `GetNewGroupMembers`, `MailSentUpdateNewMembers`, `FetchGroupMembersDetails`, `GetGroupMessage`, `GetGroupNotificationCount` | belong to the group/business slice (part B); only their API shape is recorded. `ExitGroupMember` passes `GMemberId` typed as bit (id collapses to 0/1) |

### 2.9 Donor activities API (`DMS_MyActivitiesController`, JWT)

| Action | Route / verb | Params | SP | Result |
|---|---|---|---|---|
| `GetOrganizationHistory` | `GET ~/GetOrganizationHistory` | ActionId, DonorId, OrgId | `[Donor].[GetDonorOrganizationDetails]` | DataSet |
| `GetDMSSubscriptionDetails` | `GET ~/GetDMSSubscriptionDetails` | DonorId, ActionId, GroupId, OrgId | same SP | DataSet |
| `UpdateGroupSubscription` | `GET ~/UpdateGroupSubscription` | ActionId, DonorId, GroupId, GMemberId, IsSubscribed (server stores the negation) | `[Donor].[UpdateSubscription]` | bool |
| `UpdateOrgSubscription` | `GET ~/UpdateOrgSubscription` | ActionId, DonorId, OrganizationId, IsSubscribed (negated) | same | bool |
| `DeleteCommitments` | `GET ~/Delete-commitment-details` | DonorId, CommitmentId or DonationId, ActionId | `[Donor].[GetPledges]` (executed as command) | "Success"/"Failed" |
| `GetWishlist` | `GET ~/donor-wishlist` | DonorId | `[Donor].[GetDonorWishList]` | `{DonorWishlist, GroupList, OrganizationDetails}` |
| `RemoveWishlist` | `GET ~/remove-donor-wishlist` | WishlistId | inline `Update[Donor].[MyWishlist] Set IsDeleted = 1 Where [WishlistId] =` | returns an empty model regardless of outcome |
| `GetCommitmentDetails` | `GET ~/get-commitment-details` | DonorId, ActionId, CommitmentId | `[Donor].[GetPledges]` | `Pledges.DonorCommitmentDetails` |
| `GetMyGiving` | route `~/get-my-giving` (no verb attribute) | DonorId, DonorTypeId, TransactionType, IsonlineDonation (sent as `IsInkind`), DonationType, PaymentStatus (-1 = all) | `[Donor].[GetDonorDonationDetails]` | `MyGiving {IndividualDonors | ActiveTransactions + InActiveTransactions | InHandDetails}` by TransactionType 1/2/3 |
| `StopRecurring` | route `~/stop-recurring` (no verb attribute) | TransactionId, StopOn (DateTime), Comments | `[Donor].[StopRecurringTransaction]` | returns an empty `MyGiving` always |
| `Checwishlistexists` | `GET ~/check-wishlist-exists` | DonorId | inline `select count(WishlistId) as count from donor.MyWishlist where DonorId=.. and IsDeleted=0` | JSON table |
| `FetchCommitmentAmountDetails` | `GET ~/fetch-commitmentamount-details` | DonationId (ActionId 1) | `[Donor].[GetEventInfo]` | JSON table |
| `FetchAllFailedDonations` | `GET ~/FetchAllFailedDonations` | DonorId (ActionId 1) | `[Donor].[FetchAllFailedTransactions]` | DataSet (failed online, failed cheques) |
| `GetInvitedEventDonors` | `GET ~/get-invited-event-donors` | DonorId | `[Donor].[GetInvitedTreeEvents]` | table |
| `GetInvitedTree` | `GET ~/get-invited-tree` | EventId, DonorId | `[Donor].[GetInvitedTreeView]` | builds `{name,title,className,children}` tree from tables 0 (SharedBy, SharedTo, UserName, Amount) and 1 (EventID, EventName, RaisedAmount) by string concatenation, up to 5 levels, returns `{data, TotalAmount}` |

### 2.10 Donations admin API (`DMS_DonationsController`, JWT) - summary

`GetDonationDetails`, `GetDonationCommonValues`, `UpdateChequePayment` (XML comment is a copy of a subscription comment), `GetOnlineDonationHistory`, `GetImportedUserDetails` (`~/get-imported-user-details`, OrgId), `DonorImportEmailExistsCheck` (`~/donor-import-email-existscheck`, Email, ActionId hard-coded 2), `GetInhandDetails`, `SaveInHandsByAdmin`, `GetCommittments`, `GetCommittmentsStatus`, `GetInkindCommittmentDetails`, `ConfirmInkindDonations` (POST), `GetOrgDonationPurposeView`, plus `Index` returning a view (no view found, unreachable). Full parameter lists are in 2.5. All return JSON strings produced by `JsonConvert.SerializeObject(DataSet)` wrapped again by `Json(...)` (double-encoded string; every caller does `jQuery.parseJSON`).

### 2.11 Layouts, menus, session (donor-facing shell)

- `_Layout.cshtml` (donor/admin shell): top bar with organisation name (`AdminOrgName`), role switch dropdown (Super Admin / Admin / Donor visible when `hasMulitiRole == 1`), "Change Password" (only when `IsOptionCUser == "0"`), Sign Out; hidden inputs that expose session data to JS: `Login_UserName, Login_UserId, Login_Email, Login_DMSRoleId, Login_VMSRoleId, Login_MasterUserId, Login_MM_RefId, Login_OrgId, Login_token, Login_DonorAPIurl, Login_IsDMSAccess, Login_IsEMSAccess, Login_IsVMSAccess, Login_LandingEventId, Login_MMRefId, MMAPIurl, MMOgdId, SwitchRoleId, UserSwitchRoleId, MattmoneyOrgId, IsMobileAppUser, OptionCapi, DMSURL, Login_IsOptionCUser, Login_DMSFilepath, Login_IsOptionCOrg, Login_Orgname`. Redirects to `/Login/Index` when session has no `UserId` (client-side script). Calls `donor-dashboard-details` (role 3) and `get-user-accessinfo`.
- `_LayoutDMSMenu.cshtml` menu by `SwitchRoleId`: Admin (2): Home `/admin-dashboard?Name=Admin`; Administration (Donor Details `/donor-list`, Event Details `/Event-list`, Donation Details `/donation-list`, Gift/Cash In Hand `/in-hands`); Pledges `donorcommitment-list`; Feedback `feedback-reply`; Reports (Donor List, Donation Summary `donation-summary`, Donor List `donor-report`, The Giving Tree, New Giving Tree, Group Details, Organization Details); Survey `/survey`. Donor (3): Home `/user-dashboard`; My Information (My Profile `/profile`, Group Details `/group-list`, Organization Details `/org-view`); Events `/event`; Feedback `/feedback-add`; Survey; Subscribe `/subscription`; My Activities (My Wishlist `/addtowishlist`, My Pledges `/my-committments`, My Giving `/my-giving`). Super admin menu in `_LayoutSuperAdmin`.
- Session store: ASP.NET session, idle timeout 30 minutes (Startup). No antiforgery tokens, no `[Authorize]` on any MVC controller in scope.

---

## 3. Database objects

### 3.1 Stored procedures (no source found; no `.sql` exists in the legacy tree)

Columns: object; called from; params (names as in the C# `DataValue` constants); result shape; tables (not found: bodies unavailable, tables named only where inline SQL or a name makes it certain).

| # | Procedure | Called from | Params | Result | Tables |
|---|---|---|---|---|---|
| 1 | `[Donor].[DonorAuthentication]` | `DMS_LogIn.DonorAuthentication`; MVC `DonorDetailsRepository.DonorAuthentication` | UserName, Password | DataTable incl. DMSRoleId, IsDMSAccess, IsEMSAccess, IsVMSAccess, VMSRoleId | not found |
| 2 | `[Donor].[DonorRegister]` | `AuthenticationController.DonorRegistration`, `DMS_Donations.SaveInHandsByAdmin`, MVC `DonorRegistration` | see 2.1.6 / 2.5.2 | DataSet, Table0 DonorId, UserNewGeneratedPassword | not found |
| 3 | `dbo.Donorinfo` | MVC `FetchDonor` (unused) | none | DataTable | not found |
| 4 | `[Donor].[FetchDonorInfo]` | MVC `FetchState`, `SaveDonor` (mis-mapped) | none | DataSet | not found |
| 5 | `[Donor].[GetDonorProfile]` | `DMS_MyProfile.GetDonorProfile`, MVC, `DMS_IEventDonation` | DonorId | DataSet | not found |
| 6 | `[Donor].[UpdateDonorProfile]` | API + MVC | see 2.8 | success flag | not found |
| 7 | `[Donor].[SaveDonorDetails]` | `DMS_MyProfile.SaveDonorInfo` | OrgId, CreatedBy, FirstName, LastName, Email, PhoneNumber, Gender, Image, DOB, Physical*/Mailing*, SameasPhysicalAddress, HomeNumber, WorkNumber, EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests | DataSet (Table0: Password, Lastname, Firstname, Email) | not found |
| 8 | `[Donor].[UpdatePaymentInfo]` | MVC `Make_Donation` return, `update-wishlist`; `DMS_IEventDonation` | RefId, TotalAmount, FuzeId, ResultCode, ResultDetails, PaymentStatus, AccountType, ID, MMUserID (or Autowithdrawal.* names) | success flag | not found (donation/payment tables) |
| 9 | `[dbo].[UpdatePaymentStatus]` | MVC `paymentstatusupdate`, `api/UpdatePaymentStatus` | ACHTransactionRefId, FuzeId, PaymentStatus | success flag | not found |
| 10 | `[dbo].[UpdateMMSettings]` | `api/MattMoneySettings`, `SaveOrganization` | OrganizationId, MMOrganizationId, FuzeId, MerchantId, IsAchEnable | success flag | not found |
| 11 | `[Donor].[SaveDonationDetails]` | MVC `update-wishlist`; `DMS_EventDonation` (part B) | EventId, DonorTypeId, DonorId, DonatedBy, Amount, OrgId, DonationFequency (+ recurring params in part B) | scalar = new payment id | not found |
| 12 | `[ACH].[UpdateFailedTransactionInfo]` | `update-wishlist` | RefId, FuzeId, DonationId, TotalAmount, ResultCode, ResultDetails, AccountType, MMUserID, PaymentStatus | success flag | not found |
| 13 | `[dbo].[UpdateMMUserId]` | `AddtoWishlist`, `update-Mattmoney-userid` | MMUserID, ID | success flag | not found |
| 14 | `[dbo].[GetImportedUserDetails]` | `DeleteImportedUserdetails` (ActionId 1, OrgId), `DMS_Donations.GetImportedUserDetails` (OrgId), `DonorImportEmailExistsCheck` (Email, ActionId 2) | OrgId, Email, ActionId | DataTable | staging table `[dbo].[ImportedUserDetails]` (named in bulk-copy code) |
| 15 | `[Donor].[SaveUploadDonorDetails]` | MVC `UploadDonorFiles` | OrgId and `$`-joined columns | success flag | staging |
| 16 | `[Donor].[AuthorizeVMSUserInDMS]` | MVC `Make_Donation` (IsfromVMSorEMS) | OrgId, UserId, DMSRoleId | success flag | not found |
| 17 | `[Donor].[FetchDonorDashboardDetails]` | `DMS_LogIn`, MVC `ILoginRepository` (unused) | DonorId | 6 tables (2.1.7) | not found |
| 18 | `[Donor].[GetAdminDashboardDetails]` | `DMS_LogIn` | UserId, OrgId | 10 tables | not found |
| 19 | `[Donor].[GetTopDonorDetails]` | `DMS_LogIn` | OrgId | DataTable | not found |
| 20 | `[Donor].[GetDonorDetails]` | `DMS_LogIn` | Startdate, Enddate, DonorId, GroupId, OrgId | 4 tables | not found |
| 21 | `[Donor].[GetIndividualDonorDetails]` | `DMS_LogIn` | DonorId | DataSet | not found |
| 22 | `[Donor].[FetchLoginOrganizationPermissionDetails]` | `DMS_LogIn` | OrgId | DataSet | not found |
| 23 | `[Donor].[GetDonorDetailstorevert]` | `DMS_LogIn` | ActionId (1 list, 2 revert), OrgId | DataSet | not found |
| 24 | `[Donor].[SaveEventShareTreeView]` | `AuthenticationController` | Email, EventId, SharedBy, Sharedthrough, SharedOn | DataTable | not found |
| 25 | `[Donor].[GetMenuList]` | `AuthenticationController.GetUserMenuList` | RoleId | DataTable (Menu_Id, M_P_Id, Menu_Name, RoleId, Area_Name, Controller_Name, Action_Name, Routing, Icons) | not found |
| 26 | `[dbo].[UserPasswordUpdation]` | `UpdatePassword`, `ResetPassword`, `CheckDonorExistWithEmails` | ActionId (1 validate token, 3 reset by id), Token, UserId, CurrentPassword, UserName, NewPassword, Email | DataTable/DataSet | not found |
| 27 | `[Donor].[GetUserRoleAndAccess]` | `DMS_LogIn.UserAccessInfo` | UserId | DataSet | not found |
| 28 | `[dbo].[ValidateUserViaEmail]` | `AuthenticationController` | Email, IsDMSAccess, IsVMSAccess, OrgId, InvitedBy | DataSet | not found |
| 29 | `[Donor].[EVuserDMSauthorization]` | `AuthorizeEVUser` | UserId, OrgId | DataSet (ValidUser) | not found |
| 30 | `[dbo].[SelectAdminRoleInMultipleOrganization]` | `Check-Admin-Access` | UserId, IsDMSAccess, IsVMSAccess, IsEMSAccess, IsCommunicationAccess | DataSet | not found |
| 31 | `[dbo].[IsNonOptionCUser]` | `Post` auth, `ValidatePublicUser` | Email, Password | DataTable | not found |
| 32 | `[dbo].[GetUserDetailsbyTransferId]` | `Post` auth | LoginTranferId | DataTable (UserName, password) | not found |
| 33 | `[dbo].[GetEVDAccessOrganizationList]` | `ValidatePublicUser`, `GetVMSOrVMSOrganizations` | OrganizationIDs, IsDMS | DataSet | not found |
| 34 | `[dbo].[UserAuthentication]` | `Post` auth | UserName, Password, FirstName, LastName, Gender, OptionCUserId, Email, OptionCOrgId, OptionCRole, IsOptionCUser, IsMobileAppUser | DataTable (login row) | not found |
| 35 | `[Donor].[GetDonationDetails]` | `DMS_Donations` | OrganizationId, FilterId, EventStatus, EventId, DonorType, DonatedBy, StartDate, EndDate | DataSet | not found |
| 36 | `[Donor].[UpdateChequePayment]` | `DMS_Donations` | ChequeId, Status, Reason | success flag | not found |
| 37 | `[Donor].[GetOnlineDonationHistory]` | `DMS_Donations` | DonorId, DonatedGroup, EventId, DonorTypeId, StartDate, EndDate | DataSet | not found |
| 38 | `[Donor].[GetInhandDetails]` | `DMS_Donations` | OrganizationId, EventId | 4 tables | not found |
| 39 | `[Donor].[SaveInHandsDetails]` | `DMS_Donations` | see 2.5.2 | success flag | not found |
| 40 | `[Donor].[GetCommittments]` | `DMS_Donations` | EventId, OrganizationId, DonorType | DataSet | not found |
| 41 | `[Donor].[GetCommittmentsForConfirmation]` | `DMS_Donations.GetInkindCommittmentDetails` (fetch) and `ConfirmInkindDonations` (execute) | ActionId, DonorType, DonorId, EventId; or ActionId, OrgId, ItemIds, CommittmentIds, ReceivedQuantitys, ReceivedBy, EstimateAmount | DataSet / success flag | not found |
| 42 | `[Donor].[GetPledgesStatus]` | `DMS_Donations` | EventId, OrgId | DataSet | not found |
| 43 | `[Donor].[GetOrganizationDonationCategory]` | `DMS_Donations` | ActionId, CategotyId, OrgId, CategoryName, IsDeleted, IncludeDeletedCategory | DataSet | not found |
| 44 | `[Donor].[GetDonationCommonFields]` | `DMS_Donations` | OrganizationId | DataSet | not found |
| 45 | `[Donor].[GetOrganizationCategory]` | `DMS_MyProfile` | CategoryId | DataSet | not found |
| 46 | `[Donor].[ImportDonorDetails]` | `DMS_MyProfile.UserDetailsImport` | OrgId, CreatedBy, IsTruncate, `$`-joined import columns | DataSet (Table0 emails) | not found |
| 47 | `[Donor].[UploadDonors]` | same | UserId, FirstName, LastName, Gender, Email, DMSRoleId, DateOfBirth, PhoneNumber; or Email, ActionId, OrgId | DataSet (Table0 Email, Password, Firstname, Lastname) | not found |
| 48 | `[Donor].[UpdateImportDonordetails]` | same | import columns + UserId | success flag | not found |
| 49 | `[Donor].[DeleteDonorDetails]` | `DMS_MyProfile` | OrgId, UserId | success flag | not found |
| 50 | `[Donor].[GetDonorsListforRights]` | `DMS_MyProfile` | OrgId | DataSet | not found |
| 51 | `[Donor].[DonorAccessRights]` | `DMS_MyProfile` | OrgId, ActionId, Userlist, Dmsaccessrights | DataSet | not found |
| 52 | `[Donor].[UpdateDMSPermission]` | `DMS_MyProfile` | DonorId, OrgId, DMSRoleId | DataSet | not found |
| 53 | `[Donor].[GetDonorOrganizationDetails]` | `DMS_MyProfile`, `DMS_MyActivities` (x3 methods) | DonorId, Ref_DonorId, Status, ActionId, GroupId, OrgId | DataSet | not found |
| 54 | `[Donor].[GetSharedEventsByGroup]` | `DMS_MyProfile` | DonorId, ActionId, EventId, GroupId | DataSet | not found |
| 55 | `[Donor].[GetIndividualDonorDonationDetails]` | `DMS_MyProfile` | DonorId, OrgId | DataSet | not found |
| 56 | `[Donor].[GetDonorAddDetails]` | `DMS_MyProfile` | none | DataSet (states, countries) | not found |
| 57 | `[Donor].[GetGroupDonationByGroupAdmin]` | `DMS_MyProfile` | GroupId | DataSet | not found |
| 58 | `[Donor].[GetDonorDonationDetails]` | `DMS_MyActivities.GetMyGiving` | DonorId, DonorTypeId, TransactionType, IsInkind, DonationType, PaymentStatus | DataSet 1-2 tables | not found |
| 59 | `[Donor].[GetPledges]` | `DMS_MyActivities.GetCommitmentDetails` and `DeleteCommitments` | DonorId, ActionId, CommitmentId, DonationId | DataSet / success flag | not found |
| 60 | `[Donor].[StopRecurringTransaction]` | `DMS_MyActivities` | TransactionId, StopOn, Comments | success flag | not found |
| 61 | `[Donor].[FetchAllFailedTransactions]` | `DMS_MyActivities` | DonorId, ActionId | DataSet | not found |
| 62 | `[Donor].[UpdateSubscription]` | `DMS_MyActivities` | ActionId, DonorId, GroupId, GMemberId or OrganizationId, IsSubscribed | success flag | not found |
| 63 | `[Donor].[GetDonorWishList]` | `DMS_MyActivities.GetWishlist` | DonorId | 3 tables | not found |
| 64 | `[Donor].[GetEventInfo]` | `FetchCommitmentAmountDetails` (also part B) | DonationId, ActionId | DataTable | not found |
| 65 | `[Donor].[GetInvitedTreeEvents]` | `DMS_MyActivities` | DonorId | DataTable | not found |
| 66 | `[Donor].[GetInvitedTreeView]` | `DMS_MyActivities` | EventId, DonorId | 2 tables | not found |
| 67 | `[dbo].[GetEcoSystemAccessRights]` | `DMS_SuperAdmin` | ActionId, Orglist, Dmsaccessrights, Vmsaccessrights, Emsaccessrights | DataSet | not found |
| 68 | `[dbo].[GetOrganizations]` | `DMS_SuperAdmin` | ActionId, OrganizationId | DataSet | not found |
| 69 | `[dbo].[GetSuperAdminDashboardDetails]` | `DMS_SuperAdmin` | IsOptionCOrganization | DataSet | not found |
| 70 | `[dbo].[SaveOrganizations]` | `DMS_SuperAdmin` | see 2.7 | DataSet (NonOptionCOrgId) | not found |
| 71 | `[dbo].[GetGroupChatDeleteTime]` | `DMS_SuperAdmin.SaveChatDeleteHours` | Deletehours, ActionId | DataSet | not found |

Distinct stored procedures in scope: 71 (including the group/business procedures only through section 2.8's list, which are counted in part B and are not in this table). Procedures referenced only from commented-out code: `Donor.GetEventDetails` (`DonationDetailsRepository.GetEventList`).

Cross-slice but used by the donation flow (part B, not inventoried here): `[Donor].[SaveDonationDetails]` with recurring parameters, `[Donor].[EditRecurringTransaction]`, `[Donor].[GetEventInformation]`, `[Donor].[GetDetailsforDonation]`, MM calls in `DMS_EventDonationController`.

### 3.2 Tables named in code

`[dbo].[ImportedUserDetails]` (columns FirstName, LastName, Gender, Email, PhoneNumber, DOB, PhysicalAddress1/2, PhysicalCity, PhysicalZipCode, PhysicalState, JoinedDate, HomeNumber, WorkNumber, EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests, OrgId); `[Donor].[DonorGroupMembers]` (GroupId, GMemberId, IsReaded); `[Donor].[MyWishlist]` (WishlistId, DonorId, IsDeleted); `Donor.Donations` (event-donation delete statement, part B); `dbo.Users_Base` (commented). The legacy models name donation columns: DonationID, DonorId, DonorOrgID, EventId, Event_Created_OrgID, DonationFequency, TransactionDate, Status, ACHTransactionRefID, PaymentMethod, Processor, ProcessorFee, Amount, IsDeleted, RecurringTransactioID, IsGiftorCash, GiftDescription, GiftQuantity, ISRecurringstopped, RecurringstopedPurpose, RecurringstoppedDate; recurring transaction: RecurringTransactionId, StartDate, EndDate, EventID, InsertedDate, UpdatedDate, UpdatedById, IsDeleted (models are not reliable evidence of the physical table).

### 3.3 Inline SQL (4)

1. `UPDATE [Donor].[DonorGroupMembers] SET IsReaded=1 WHERE GroupId=<int> AND GMemberId=<int>` (`UpdateReadInvitation`).
2. `Update[Donor].[MyWishlist] Set IsDeleted = 1 Where [WishlistId] =<int>` (`RemoveWishlist`).
3. `select count(WishlistId) as count from donor.MyWishlist where DonorId =<int> and IsDeleted =0` (`Checwishlistexists`).
4. (part B) `DELETE FROM Donor.Donations WHERE CONVERT(VARCHAR,TransactionOn,101) >= CONVERT(VARCHAR,GETDATE(),101) and FuzeId is null and ACHTransactionRefId is null and RecurringTransactionId = <TransactionId>` in `DMS_IEventDonationRepository` - removes upcoming unpaid instalments of a recurring donation (noted because it defines the edit-recurring rule).

### 3.4 External services

- MattMoney (`MMAPIurl`): `api/MMPayment/MMAccessToken`, `api/MMAutoPayment`, `api/MMUpdateOrgDetails`, browser redirect `profile?...`; callbacks to MVC `api/UpdatePaymentStatus`, `api/MattMoneySettings`, return to `/donation?...`.
- OptionC school platform: `OptionCAuthapi` (`V1/auth`, `V1/accounts/my`, `V1/CLogin/SchoolSearh`, `V1/EVD/UserDetail`, `V1/EVD/update-evd-access`, `V1/EVD/update-multiple-org-evd-access`), `OptionCapi` (`V1/CLogin/ImportUserDetails`).
- Mail: `MailService.SendMail` (SMTP configuration not read).
- Settings named: `DonorAPIurl, MMAPIurl, OptionCapi, OptionCAuthapi, DMSURL, DMSRedirectUrl, RediretAccountSetupUrl, DocBaseURL, MMOgdId, MMFuzeId, MMMerchantId, ApplicationFilePath:StaticFilePath, FamilyModuleUpload:DonorImportTemplate`, connection string name `OptionCConnString`, JWT `EcoSystemapi_AppSettings` Key and Token, GemBox licence.

---

## 4. Defects and security issues

Severity: H high, M medium, L low.

1. H - Browser-side password check: the login API returns the stored `Password` in the response and the page compares it with what the user typed (`Index.cshtml` line 1480); the page also accepts a hard-coded universal password in client script. Credentials returned to the browser, placed into hidden fields/session (`LoginUserPassword`) and reused by VMS (`SessionField.Password`).
2. H - API auth backdoor/hard-coding: `AuthenticationController.Post` issues a JWT when the posted `Token` equals the configured static `Token` setting (no user needed; `users.Token.ToString()` also throws when Token is null); the OptionC call sends a hard-coded `licenseKey` header literal in source; GemBox licence key is hard-coded in `DonorDetailsController` (three places) - none of these values is reproduced here.
3. H - Payment confirmation is forgeable: `Make_Donation` GET updates payment info (`UpdatePaymentInfo`) purely from query-string values (`RefId, TotalAmount, FuzeId, ResultCode, PaymentStatus, ...`), `api/UpdatePaymentStatus` POST and `api/MattMoneySettings` POST are anonymous, unsigned, parameters in the query string; MVC `paymentstatusupdate` also unauthenticated. Anyone can mark a donation Funded/Failed or change an organisation's MM/Fuze/Merchant ids.
4. H - No server-side authorisation model: every `DMS_*` API takes `DonorId`, `OrgId`, `UserId`, `IsAdmin`, `RoleId`, `OrgId` from the query/JSON; the JWT carries only `Name`, `ValidateIssuer/ValidateAudience` are false, `RequireHttpsMetadata` false, CORS allows any origin. Any logged-in donor can read or change any donor's data (IDOR), delete donors, change DMS roles (`update-donor-permission`), approve/reject cheques, save in-hand donations, call the super-admin actions (`get-ecosystem-accessrights`, `save-organization`). No role check exists on `DMS_SuperAdminController`.
5. H - Session forgery on MVC: `LoginController.SetSessionStorage` (anonymous GET) and `AutoLogin` (anonymous, role from the query) let a visitor build any session (UserId, DMSRoleId/SwitchRoleId, OrgId, token). No MVC controller has `[Authorize]`; page access relies on a client-side redirect in `_Layout` and on the role-specific menus. No `[ValidateAntiForgeryToken]` anywhere.
6. H - Anonymous mail relay and credential mail: `SentPasswordToNewUser/Volunteer/Admin` accept any recipient, subject type and password text; `ShareEventsToEmail` mails arbitrary addresses with unescaped HTML from the request. Credentials are emailed in clear text (import, in-hand, add donor, admin creation).
7. M - TLS validation disabled globally (`ServicePointManager.ServerCertificateValidationCallback ... => true`) in `CHMSAutoLogin`; session stores Zoom API key/secret, the MM reference id and the user's password; all of it also rendered in hidden inputs of `_Layout`.
8. H - State changes through HTTP GET with sensitive values in URLs: login (`donor-auth`), `Update-password` (new and current password), `updatedonorprofile`, `save-donor-info`, `SaveInHandsByAdmin`, `update-check-payment`, `delete-donor`, `delete-group`, `SaveDonorAccess`, `UpdateGroupSubscription`, `save-organization`, `get-ecosystem-accessrights` (ActionId 2), `AddWishList`, `save-donation-details`. Logged by servers/proxies, replayable, CSRF-able, length-limited (large JSON profile in query string).
9. M - SQL built by concatenation (`UpdateReadInvitation`, `RemoveWishlist`, `FetchWishlistCount`; also the part B DELETE). Values are `int` typed, so not injectable today, but there is no ownership check (anyone can remove another donor's wishlist row or mark an invitation read) and the pattern must not be migrated.
10. H - File handling: donor import saves the upload under `wwwroot\Donor_Import\<client file name>` (publicly servable web root, name from the client, duplicate-name logic computes a new name but then uses the old one so it overwrites); extension is the only check; no size limit; `OleDb ACE 12.0` and temp copies under `Userupload` are never cleaned up; `EndUser/UploadFiles` builds the profile file name from the client `UserId` form field and deletes a client-supplied `OldDonorProfileName` (path traversal / arbitrary delete); `DonorImageUpload` uses the client file name directly; image-type check only in JS.
11. H - Import data integrity: three upload methods (`UploadDonorFiles`, `UploadFiles`, `ImportUserdetails/Testfordata`) validate different header text so a template accepted by one is rejected by another; data is joined with `$` and split again (a `$` in any cell shifts every column; arrays of unequal length throw `IndexOutOfRange`); `Gender` joined with `$` but trimmed with `,`; `IsTruncate` parameter is fed the chunk offset; first parsed row removed unconditionally (`RemoveAt(0)`); date fields converted with server culture (`ConversionHelper.ToDateTime`); after `DeleteImportedUserdetails` fails nothing is reported to the user.
12. M - Import mailing: `UserDetailsImport` leaves `dtDonors` null on the edit-resubmit branch (UserId supplied) and then dereferences it; check `OptionCUsersEmail != null || != ""` is always true so `.Split` can throw; mail sent from a background thread with `Thread.Sleep(1000)` on request thread; results of mailing are discarded; welcome mail contains the plain password.
13. M - Money handling: client enforces minimum $1.00 and 8-digit amount; controllers in this slice do no server validation of amount, frequency, dates or ownership of `DonatedBy`; `update-wishlist` parses comma/dollar-delimited strings from the query (descriptions containing `,` or `$` break parsing; fewer than 8 fields throws), uses `float` for money (`ConversionHelper.ToFloat`), uses different parameter names in failure vs success path (`Autowithdrawal.DonationId` vs `.ID`), makes synchronous MM calls in a loop, and ignores per-item failures other than the summary table. `DonationDetails.ProcessorFee` is `Int32`.
14. M - Wrong or misleading mapping: `ConfirmInkindDonations` and `GetInkindCommittmentDetails` share `GetCommittmentsForConfirmation`; `DeleteCommitments` executes `[Donor].[GetPledges]` (a getter name) to delete; `CheckDonorExistWithEmails` calls `[dbo].[UserPasswordUpdation]` (a password SP) as an email-exists check; MVC `SaveDonor` calls `[Donor].FetchDonorInfo`; `DMS_IEventDonationRepository` calls `GetDonorProfile` for something else. The real behaviour is `ActionId`-dependent and undocumented.
15. M - API response shape: most actions return a string produced by `JsonConvert.SerializeObject` and wrapped again by `Json(...)`, so clients must double-parse; `StopRecurring` and `RemoveWishlist` always return an empty model even on failure; `GetTopDonorDetails` dereferences `resultArgs.DataSource.Table` outside the try; unguarded `Tables[n].Rows[0]` in dashboards and `GetDonorDetails`; errors are swallowed to the file log and the caller sees an empty/default result as if successful.
16. L - Public helper methods exposed as actions by conventional routing (`SaveUniqueFile`, `SaveDonorImageFile`, `Sendemail`, `EmailsendMain`, `GetListOfOptionCOrganitions`, `UpdateEVDOnOptionCSchool`, `OptionCUserAuthenticationBy*`, `GetMenuIcons`), `Testfordata` (diagnostic action), scaffold stubs in `UpdatePaymentStatus` (GET/PUT/DELETE returning dummy values), `Index` actions in API controllers with no views.
17. L - `CheckDonorExistWithEmails`/`ExceptionHandle(Exception ex)` cannot work as written (model binding an `Exception`); `ExitGroupMember` and `AuthorizeEVUser` pass an id as `bit`; `GetMenuList` calls the registration SP with no parameters; `DMS_LogIn.GetDonorDashboardDetails` index map has a commented-out table 2/3 shift.
18. M - Invited Tree builder (`GetInvitedTree`): JSON assembled by string concatenation from donor names (an apostrophe in a name corrupts or injects the JSON), loop resets `TreeValue` per event so only the last event survives, the fifth level filters on the wrong parent (`lsitem.RefDonorId` instead of `lastsub`), `TotalAmount` is accumulated across levels with overwrites.
19. M - XSS and HTML injection: the menu HTML is built from DB values and stored unescaped in session (`Menus`) and rendered with `Html.Raw`; grids in page JS concatenate API strings into HTML (`'<td>' + data...`); email bodies concatenate user text into HTML.
20. L - Inconsistent subscriptions API: `IsSubscribed` is inverted on the server (`IsSubscribed ? false : true`), so callers must send the *current* state; undocumented.
21. M - Share/invite links: `Login/Index` decrypts query parameters with a symmetric helper (`EDV_DecryptValue`), no integrity/expiry check beyond `SharedOn`; invalid ciphertext is silently swallowed (page loads with zeros); password-reset link uses `Token` + encrypted `UserId` with a stated 24 h expiry that the web layer does not enforce itself (SP behaviour not found).
22. L - Placeholder/dead screens shipped in the area: `AddtoCart`, `AddAccountSettings`, `ViewAccountSettings`, `MattMoneySetUp`, `Organization\*`, `Sample\*` (Index/Add/Tree: theme samples), `RecentCommitments`, `DonorDonations`, `OrganizationList`, demo repositories (`DonorTempTableRepository`, `GetEventdetails`), hard-coded sample data in views (organisation names, donor names); the Add Account form collects routing/account/card/CVV fields with no handler (never wire this up in the new system; use the gateway's hosted fields).
23. M - Template/header mismatch and typo-ridden contract between pages (see defect 11): "Last Name" required vs optional, "Physical City" vs "City"; plus message typos used as contract text ("Falied", "Stoped", "Email is exists already.", "Anually", "Committed Falied.").
24. L - CORS configuration in MVC `Startup` registers policy "AllowAll" three times (only the last, AllowAnyMethod, survives) and a separate `WithOrigins("https://google.com")`; effectively unused/incorrect.
25. M - No server paging: every donor/donation/commitment grid loads the full result set and relies on client DataTables; `GetDonationDetails`, `donor-details`, `get-committment` return unbounded tables.
26. L - Money/dates formatting in the client: amount mask `^\$\d{1,3}(,\d{3})*(\.\d+)?$` on in-hand accepts any number of decimals; `Make Donation` day-of-month 1-31 with no handling of short months (rule in SP not found); `chequedate` "now" sentinel string sent as the empty date.
27. M - Role model is mixed: DMS role id doubles as the UI switch (`SwitchRoleId` 1/2/3), `RoleId == 9` is remapped to 2 at registration, `HaveDMSOrgAccess` and `IsOptionCOrgEVDEnable` are separate gates; a user can have several organisations and roles; the menu is both hard-coded (layout) and data-driven (`GetMenuList`).
28. L - Not found: any audit trail for donation edits, any receipt/tax statement generation, any server validation messages catalogue for API (messages are hard-coded in JS).

---

## 5. Open questions

1. Stored procedure bodies for all 71 procedures (no `.sql` exists): need the database scripts or a restore to learn tables, ActionId values, status code meanings (donation status, cheque `Status`, `PaymentStatus` 0/1/2 beyond Processing/Funded/Cancelled), recurring-instalment generation, and how "Estimated Gifts Value" is computed.
2. What are the numeric values for "Organization Donor" (`DonorTypeId`)? Make Donation shows Individual / Group / Organization, other screens only 1 and 2.
3. Is `[Donor].[GetPledges]` (used for get and delete) one SP with ActionId 1 = list, 2/3 = delete, and what does `DonationId` (money pledge) delete (a scheduled-not-yet-paid donation row)?
4. Receipts and tax statements: is there any generator elsewhere (EMS, reports in part B, MM side, mail templates)? Not found in this slice.
5. Recurring gifts: where are instalments generated and posted (scheduled job on the MM side, a Windows service, or an SP)? Only the edit-recurring DELETE (part B) and `StopRecurringTransaction` are visible.
6. Does MattMoney post settlement results to `api/UpdatePaymentStatus` (ACH settle) and what is the contract of `PaymentStatus` values? Is a shared secret/signature used anywhere? None found.
7. Which authentication model must be kept: OptionC users via external `V1/auth` plus local non-OptionC users, or one new identity store? Who owns the OptionC integration after migration (Diocese/Parish)?
8. Is "Group donors" (family/friends groups) and "business" (organisation donor) in scope for Donor service v1? They live in `DMS_MyProfileController` (group/business actions listed in 2.8) and are shared with the donation screens (Donate as Group).
9. Is the OptionC group list on Donor List (`get-SMS-groups-details`, `get-groups-members`) a VMS API that must be replicated, or can it be dropped?
10. Which of the dormant screens must be rebuilt (Account Settings, MattMoney set-up, Add to Cart, Organization details, Recent Commitments, Donor Donations, Sample pages)? They have no data backing.
11. Is the "Revert" feature (undo the last import for an organisation, `GetDonorDetailstorevert`) required, and what is its exact scope (donors created in the last import only)?
12. `Make Donation` "Prayer Intentions" and survey-after-donation (`fetch-admin-survey`, `save-donor-survey`): confirm they belong to Donor or to the Event/Survey service.
13. Real server-side rules for minimum amount, maximum amount, date windows, weekday/monthly recurrence and "Authorized Until" (client rules: min $1.00, `ValidateRecurringdates`) are not visible and must be re-specified.
14. Cheque workflow states (submitted, accepted, rejected, "Reason for Check Rejected") and who may reject: only the `Status` integer and reason text are visible.
15. Data retention for group chat (`SaveChatDetleteTime` hours) and for imported staging rows.

---

## ITEM LIST (D-A)

D-A.1 Sign-in page validates the password in the browser against a password returned by the API; universal fallback password in script. Replace with server-side authentication only.
D-A.2 `ecosystem-auth` token bypass via static configured token; hard-coded header literals and GemBox licence in source. Remove; use secrets store.
D-A.3 Payment return handled by `Make_Donation` GET query string; `UpdatePaymentInfo` trusted. Need signed gateway callback and server-side verification.
D-A.4 `api/UpdatePaymentStatus` and `api/MattMoneySettings` anonymous POST endpoints (ACH settlement and MM org settings). Need signed webhook and admin-only settings.
D-A.5 MVC session forgery: anonymous `SetSessionStorage` and `AutoLogin`; no `[Authorize]`, no antiforgery.
D-A.6 Anonymous mail relay (`SentPasswordTo*`, `ShareEventsToEmail`) and plain-password emails.
D-A.7 `CHMSAutoLogin` SSO: TLS validation disabled, ~30 session values including password and Zoom key/secret.
D-A.8 State-changing GET endpoints with secrets in URLs (list in section 4 item 8).
D-A.9 No authorisation/ownership checks on any `DMS_*` API (IDOR); JWT only carries Name; no role guard on super-admin actions.
D-A.10 Role model: 1 SuperAdmin / 2 Admin / 3 Donor, `RoleId 9 -> 2` remap, `HaveDMSOrgAccess`, `IsOptionCOrgEVDEnable`, per-org EMS/VMS/DMS access flags.
D-A.11 Dual identity: OptionC external auth plus local non-OptionC users; `UserAuthentication`, `IsNonOptionCUser`, `ValidatePublicUser`, `ValidateUserViaEmail`.
D-A.12 Share/invite link protocol (encrypted Sharedthrough/SharedBy/SharedOn/SharedEventId/SharedOrgId/IsDMSAccess) and referral tree (`SaveEventShareTreeView`, Invited Tree, Giving Tree).
D-A.13 Forgot/reset/change password flow (`UserPasswordUpdation` ActionIds 1/3, 24 h token, strength rule: min 8 chars with number, letter, special).
D-A.14 Organisation chooser/landing (`Check-Admin-Access`, `auto-login` redirects, SuperAdmin/Admin/Donor/VMS/EMS/eForms targets).
D-A.15 Donor dashboard: funds given YTD/overall, commitment count, active event count, recent commitments, recent donations, group and event invitations (6 result tables).
D-A.16 Admin dashboard: upcoming events, top donors, donor counts, event counts, immediate event, exceed donations, donor retention, chart, funds given, EDV access (10 tables).
D-A.17 Super admin dashboard and organisation management (OptionC vs non-OptionC, EVD access dates and flags, MM registration at create, chat-delete hours).
D-A.18 Donor List (individual / group / OptionC group), filters, detail modal, delete, promote/demote admin, revert last import.
D-A.19 Add Donor and donor profile (39 fields, physical/mailing address, photo, phone masks) incl. new-donor password mail.
D-A.20 Import Donors wizard: 19-column .xlsx template, header validation, preview/edit/validate, 300-row batches, duplicate-email check, OptionC user lookup, welcome/invite mails, staging table, Revert.
D-A.21 Top Donor List.
D-A.22 Donation List (online, gift, cheque, history), filters by event status/donor type/group/event/date, cheque approve/reject with reason.
D-A.23 In-hand donation entry (cash, gift, cheque; existing or new donor; event or charitable-organisation category; in-kind items with estimates; individual or group).
D-A.24 Pledges admin: commitments list, pledge status per gift, confirmation of received quantity and estimate (`GetCommittmentsForConfirmation` dual use).
D-A.25 Charitable organisation donation categories (list incl. deleted, add, edit, delete, duplicate-name rule).
D-A.26 Single donor donations view.
D-A.27 Make Donation: online money donation with 5 frequencies (immediate, scheduled, weekly with days, monthly with day, annual), authorised-until, prayer intention, MM account change, individual/group/organisation pay-as, category, terms checkbox; $1.00 minimum client-side.
D-A.28 In-kind commitment (pledge) by donor: per-gift quantity and date, individual or group.
D-A.29 MattMoney integration: access-token redirect, return handler, auto-payment per wishlist item, failed-transaction recording, ACH status callback, MM org registration and MM settings.
D-A.30 Wishlist (add, remove, edit amount, pay selected, payment summary) and Add-to-Cart mock.
D-A.31 My Giving: donations, active/inactive recurring, in-hand, filters (online yes/no, type cash/gift/check/CC/eCheck, status processing/funded/cancelled), stop recurring with date and comments.
D-A.32 My Commitments: list, delete in-kind or money pledge, edit amount detail load.
D-A.33 Failed donations (online and cheque) with print/Excel/Word client export.
D-A.34 Subscription (organisation and group subscribe/unsubscribe, history, inverted flag semantics).
D-A.35 Donor Rights (DMS access rights list and save) and donor permission promote/demote.
D-A.36 Event list/share/explore (share via email, group, social; encrypted link; add to wishlist; donate).
D-A.37 Invited Tree (event and donor selectors, 5-level tree builder with defects).
D-A.38 Account Settings, MattMoney set-up, Organization details and Sample screens are static mock-ups; decide to drop or rebuild.
D-A.39 File uploads (donor photo, import workbook) defects: public web-root staging, client file names, delete of client-supplied names, no size/content checks.
D-A.40 Import contract defects: three different header sets, `$`-joined columns, culture dates, `IsTruncate` misuse, first-row removal, null `dtDonors`.
D-A.41 Wishlist payment parsing defects (comma/dollar delimited query, float money, mismatched param names, synchronous MM loop).
D-A.42 Mis-named or multi-purpose stored procedures (`GetPledges` delete, `UserPasswordUpdation` email check, `GetCommittmentsForConfirmation` dual use, `FetchDonorInfo` save) - need ActionId catalogue from DB.
D-A.43 All 71 stored procedure bodies and the tables behind them not found (no `.sql`); required before data model design.
D-A.44 No server-side paging/sorting/search anywhere; all grids client-side over full result sets.
D-A.45 Receipts, tax statements, PDF output: not found in this slice; need requirements from other sources.
D-A.46 Exports are client-side only (print, Excel, Word via HTML); only server export is the donor import template download.
D-A.47 Message catalogue: all user messages are hard-coded in page JS with typos ("Falied", "Stoped", "Anually"); the API returns only Success/Failed strings.
D-A.48 Sample, scaffold and diagnostic actions to drop: `Testfordata`, `UpdatePaymentStatus` GET/PUT/DELETE stubs, demo repositories, `ExceptionHandle`, `AddToCartDonation`, `MakeDonation`.

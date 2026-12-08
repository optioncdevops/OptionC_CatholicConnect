# Donor phase 8 "Parity Review and Close-out" - coverage sweep (facts only)

Date 2026-11-19. Read only: nothing in the legacy source or in any database was changed. Every API route constant of `DMS_CommonVariables.cs` (`DMS_Routings`), every public action of the `DMS_*` API controllers, every Donor-area MVC route of `CommonURLRouting.cs` and every Donor / Admin / SuperAdmin entry of `_LayoutMenu.cshtml` was matched to the new Donor API or app, or to a recorded `Dropped` / `Deferred` / out-of-scope reason, citing the per-phase rechecks C to I. No personal data: names of routes, files and counts only.

**Decision (phase 8, 2026-11-19):** the 8 gaps below are all dead, broken or static legacy pieces, or a success page replaced by the API toast; each is **Dropped** (1 to 7) or **Merged into D-A.17** (8) with the reason given in its row. Nothing is built for them. The security results of D-B.38 are in `.claude/phases/Donor/phase-8-parity-review-and-close-out/SUMMARY.md`.

---

## The sweep

Date 2026-11-19. Read only: no repository or legacy file was changed; no secret value was read into this file (settings were checked by key name and "placeholder or not" only).
LEG = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. Inventory letters A..I = `Doc/Migration/Donor/Inventory/{A..I}_*.md`; `C 6.1` = coverage list 6.1 of inventory C (likewise D..H 6.1 / 6.2; I = sections 1.2 and 2.2; `C 4` = "Out of scope or dead" table of C). New endpoints are `Controller/Action` of `Source/Backend/src/Services/Donor/CatholicConnect.Donor.API/Controllers` (all names exist in `ApiActionName.Donor`; checked by grep of the 34 controllers); pages are the paths of `Source/Frontend/donor/src/modules/*/routes*`; menu ids are `Donor.Menu_List` rows of seeds `003`, `008`, `029`.

Method: every constant of `DMS_Routings` was extracted (143) and each `[Route]` of the 10 `DMS_*` API controllers was matched to one of them; every route constant of `CommonURLRouting.cs` class `DonorDetails` (lines 72-177) plus the literal `[Route]`s of `LoginController` (dashboards, sign-in helpers), `Areas/SuperAdmin/Controllers/Organization.cs`, `Controllers/OrganizationController.cs` and `DonationDetailsController` (95 MVC routes); every `href` of `_LayoutMenu.cshtml` (39). Each literal was searched (whole-word, case-insensitive) in inventories A..I and in `.claude/phases/Donor/**`, then its new counterpart was located in the controllers / routes / menu seeds.

### Summary counts

| Source | Literals checked | Covered | Dropped / Deferred (recorded) | Out of scope | GAPS |
|---|---|---|---|---|---|
| API `DMS_Routings` (DMS_CommonVariables.cs:242-409) | 143 | 117 | 21 | 2 | 3 |
| MVC routes (CommonURLRouting.cs `DonorDetails` 72-177 + Login / SuperAdmin / Organization / DonationDetails literal routes) | 95 | 58 | 32 | 0 | 5 |
| `_LayoutMenu.cshtml` entries (roles 1, 2, 3) | 39 | 38 | 1 | 0 | 0 |
| **Total** | **277** | **213** | **54** | **2** | **8** |

Also checked:
- Every public action of the 10 `DMS_*` API controllers is routed by one of the `DMS_Routings` constants above (no literal route of its own; `DMS_SurveyController` has only a commented `send-survey`). 7 constants are used by `AuthenticationController` instead of a `DMS_*` controller (get-user-menu-list, donor-registration, get-menu-list, validate-user-email, authorize-evuser, save-eventshare-treeview, checkexists-donor) and 2 by nothing (delete-imported-user-details, update-user-imported-data).
- Out of scope by rule and not listed row by row: VMS routes (`VMS_CommonVariables.cs`, e.g. `get-SMS-groups-details`, `get-groups-members`: C 4), the EMS area (Event service), eForms, ParentAlerts. The extra MVC API controllers `api/UpdatePaymentStatus` (+ `update-wishlist`, scaffold GET/PUT/DELETE) and `api/MattMoneySettings` (+ `update-Mattmoney-userid`) are dispositioned in E 6.1: verified callback built as `Payment/Callback`, wishlist charge as `Wishlist/Pay`, scaffolds dropped (D-A.48), MattMoney settings Deferred (D-A.29, D-B.34).
- Menu seeds: every routing seeded by 003/008/029 has a frontend route, except `/general-settings` (SuperAdmin row 105), which 008 sets `IsDeleted = 1` (correct: General Settings dropped with the chat).

### Gaps (no new counterpart and no recorded reason)

| # | Legacy literal | file:line | What it does | Suggested disposition |
|---|---|---|---|---|
| 1 | `delete-imported-user-details` | `ECOSystem.API\Models\DMS_CommonVariables.cs:280` | Route constant only: no controller action uses it, no JS / cshtml caller (grep of LEG). | Drop (dead constant). Record in MAPPING D-A.48 reason or C section 4. |
| 2 | `update-user-imported-data` | `ECOSystem.API\Models\DMS_CommonVariables.cs:309` | Route constant only: no action, no caller. | Drop (dead constant), as 1. |
| 3 | `get-menu-list` | `DMS_CommonVariables.cs:331`; `ECOSystem.API\Controllers\AuthenticationController` `GetMenuList` | Copy-paste defect: calls the registration procedure `DMSDonorRegistration` with no parameters; no caller (A 2.1.6 row, A section 4 item 17). The real menu came from `get-user-menu-list`. | Drop (broken, no caller; D-A.42 / D-A.48). The menu is served by `Authentication/SignIn` from `Donor.Menu_List` (003). |
| 4 | `donation-add` | `ECOSystem.Framework\CommonURLRouting.cs:80` | MVC route constant `DonationAdd`; no controller action references it (grep of all `URLRouting.DonorDetails.*` uses). | Drop (dead constant). |
| 5 | `donor-donations` | `CommonURLRouting.cs:77`; `EndUserController.DonorDonations`; view `Areas\DonorManagement\Views\EndUser\DonorDonations.cshtml` | Static shell grid (Event Name, Is a Gift, Gift Type, Quantity, Funds Raised, "My Wishlist"), no data script (A 2.4.7); the only link, `donor-dashboard.js:83`, is commented out (I 1.2). | Drop (static mock-up, same class as D-A.38 / D-B.12); the data is on `/my-giving`. |
| 6 | `my-history` | `CommonURLRouting.cs:134`; `Areas\DonorManagement\Controllers\EndUserController.cs:317-318` | `MyHistory()` returns a view that does not exist under `Views\EndUser`; every layout link is commented out (`_Layout.cshtml:256`, `_LayoutSuperAdmin.cshtml:201`, `LayoutSuperAdmin.cshtml:198`). | Drop (missing view, D-B.39 class). |
| 7 | `recent-commitments` | `CommonURLRouting.cs:137`; `EndUserController.cs:452-453`; view `EndUser\RecentCommitments.cshtml` | Static shell (columns Action, Event, Committed Date, Committed Amount, button Add), no data script, no link (A 2.4.2). | Drop (static shell); the function exists as "Recent 10 Commitments" on `/dashboard` (D-A.15) and in `/my-commitments` (D-A.32). |
| 8 | `non-org-success` | `ECOSystem\Areas\SuperAdmin\Controllers\Organization.cs:30-34` | Success page after Add Organization saves a non-OptionC organisation (`AddOrganization.cshtml:948` redirects with `OrganizationName`). C 6.2 lists it in scope without a decision. | Record as merged into D-A.17: the new form returns to `/organizations` (`OrganizationFormPage.tsx:91`) with the API toast (F-11). No build. |

All 8 gaps are dead, broken or static legacy pieces (or a success page replaced by the toast); none needs a build. The fix is documentary: record them (MAPPING D-A.48 / D-B.39 reason text, or C section 4) so no legacy literal stays without a recorded reason.

Watch item (not a coverage gap): the picker lists `InHand/GetFormData.donors` and `Feedback/GetDonors` return the organisation's whole donor list unpaged (pickers "returned whole", phase-6 PHASE `037` row). Under D-A.44 / F-14 they are the only growing lists not bound on the server; acceptable as recorded, but worth an owner note if organisations grow large.

### Cross-cutting rows still at Merged / Analyzed

| Row | Evidence in the new code / notes | Proposed final state |
|---|---|---|
| D-A.42 Mis-named / multi-purpose procedures | All 36 procedures created by `Source/Database/Optionccom_ed/*.sql` are `{Schema}.usp_{Feature}_Manage` / `usp_{Feature}_{Purpose}` (grep: 0 names without `.usp_`), one ActionId per purpose (catalogue in `.claude/architecture/Donor/endpoints.md`). Legacy multi-use procs are split: `GetPledges` delete -> `usp_Commitment_Manage` 3 (`Commitment/DeleteMine`); `UserPasswordUpdation` -> `usp_Registration_Manage` 2 / `usp_PasswordReset_Manage`; `GetCommittmentsForConfirmation` -> `Pledge/GetConfirmation` + `Pledge/Confirm`; `FetchDonorInfo` save not reproduced (C 4). Every procedure is exercised by the phase e2e scripts 0..7. | **Tested** |
| D-A.43 Procedure bodies / DDL not available | Resolved: every recheck C..I read the bodies with `OBJECT_DEFINITION` / `sys.*` from `optionccom_ed` (header of each inventory, e.g. I lines 3-6); PHASES open item 3 is answered by those reads; the rules were re-specified per phase and covered by unit and e2e tests. | **Tested** (design input resolved; nothing left to build) |
| D-A.44 No server paging | 38 `*QueryDTO` classes of the Donor service inherit `PagedQueryDTO` (directly or through `ReportQueryDTO`, `GivingQueryDTO`, `DonationReportQueryDTO`, `DonorQueryDTO`); every grid action takes one and returns `PagedResult<T>` / `DonationPagedResult<T>`; 24 of 39 scripts page with `OFFSET ... FETCH`; the GET actions without a paged query are single records, images, dashboards and bounded pickers. `pageSize` is sent by the e2e scripts of phases 1 to 6; 13 test files of `Source/Backend/tests/Services/Donor` use `PageSize`. Watch item above (two donor pickers). | **Tested** |
| D-A.47 Message catalogue | `CatholicConnect.Donor.Application/Constants/DonorMessageCatalog.cs` holds 423 constants; grep finds no inline `StatusMessage = "..."` in the Donor API / Application projects; Title Case texts ("Saved Successfully.", "Recurring Stopped Successfully."); legacy typos not carried. e2e scripts of all 8 phases read `statusMessage`; 6 assert the standard texts. | **Tested** |
| D-B.30 Shared infrastructure | Donor projects reference only `CatholicConnect.Core`, `CatholicConnect.Persistence`, `CatholicConnect.Unified` and `CatholicConnect.EDCommon.Application` (csproj `ProjectReference`); `ResultArgs`, `PagedQueryDTO`, `IDapperHandler`, `ConversionHelper`, `ApiActionName` come from them; no copy of `ECOSystem.Framework`. Build and `dotnet test` green at phase 7 close. | **Tested** |
| D-B.32 Mail | `SMTPMailConfig:SendMailFlag = 0` in the 4 environment settings files (the base `appsettings.json` has no mail section); share endpoints answer "Share Saved. Mail Is Off, So No Email Was Sent." (`DonorMessageCatalog.cs:790`) and "Survey Shared. Mail Is Off, So No Email Was Sent." (`:970`), asserted by e2e phases 4 and 5; password reset goes through the shared `mailService.SendMailAsync` (`PasswordResetService.cs:54`). SMTP values stay PHASES open item 4. | **Tested** (mail itself off until SMTP is supplied) |
| D-B.33 File folders | `ApplicationFilePath:Doc_BasePath` (since 2026-12-02 the common document folder of every app, Development `D:\CatholicConnectData\`, with Donor's files in the portal folder `Donor` set in code, the same Development path as before; empty in Live / Pilot / Staging = no default, must be supplied per environment); paths in `DonorFilePaths.cs`, wiring in `ServiceExtension.cs`; covered by `DonorServiceTests`, `EventServiceTests`, `EventDonorServiceTests`, `OrganizationServiceTests`, `ProfileServiceTests` and the upload e2e cases. Legacy files are not copied (phase 2 decision; phase-5 PHASE line 63). | **Tested** (release note: set `Doc_BasePath` for Live / Pilot / Staging) |
| D-B.35 Configuration keys / secrets | Scan of the 5 `appsettings*.json` (values not printed): every connection-string password, `SMTPMailConfig:MPassword` and the Live / Pilot / Staging `JWTSetting:SecurityKey` are placeholders; the Development JWT key is the committed development default allowed by CLAUDE.md; `PaymentGateway:CallbackSecret` empty; `Source/Frontend/donor/.env*` hold only `VITE_API_BASE_URL`. Legacy key names and static-served secrets not copied. | **Tested** once security track B (D-B.38) confirms; the scan finds nothing |
| D-B.36 Shared database objects | `.claude/architecture/Donor/database.md` 1.1 "Legacy objects already in the database (owner decision 2026-11-14)": `dbo.UserDetails`, `dbo.Organizations`, `Donor.Donations`, `Donor.MyWishlist`, `Donor.Ref_DonorDetails`, `Survey.*` etc. reused in `optionccom_ed` (PHASES open item 6); the new objects are listed in `objects.md`; all exercised by e2e 0..7. | **Tested** |
| D-B.37 Area verdicts | VMS ignored and Donor standalone (PHASES "Owner decision 2026-11-14"); EMS belongs to the Event service; SuperAdmin pages built in Donor (D-A.17 Tested, D-A.16 counters); eForms / ParentAlerts out of scope (`Doc/Migration/Event/README.md:12`, which still says "to be confirmed by the owner" - align its wording with the scope rule of this phase). | **Dropped** (the out-of-scope areas; the only in-scope area, SuperAdmin, is carried by D-A.17) |
| D-B.40 Open questions (B section 6, 15) | Q1 bodies: read from `optionccom_ed` (C..I). Q2 survey tables and Q12 answer encoding: re-modelled by option id, 12 legacy answers converted (phase-5 PHASE line 37). Q3 table names: C..I table sections. Q4 event editor: Donor owns its events (owner 2026-11-14, D-B.5). Q5 status ids 1 Planning, 2 Active, 3 Completed, 4 Suspended (phase-2 PHASE line 34). Q6 frequencies / donor types / payment status: phase 3 (`020`, D-B.8). Q7 MM callbacks: signed `Payment/Callback` built, MattMoney Deferred (open item 1). Q8 passwords: open item 8(d), EV10. Q9 static token: removed (D-A.2). Q10 exports: server XLSX + Print (D-B.28, D-A.46). Q11 unused routes: dropped (G, H, E 6.1). Q13 SuperAdmin ownership: Donor (open item 8b, D-A.17). Q14 eForms / ParentAlerts: out (D-B.37). Q15 files: `Doc_BasePath` per service, legacy files not copied. | **Tested** (every question answered by an owner decision or a phase design; no question open) |

### Full matching table A - API `DMS_Routings` constants

| Line | Constant | Literal | Inventories mentioning | Disposition | New counterpart / reason | Citation |
|---|---|---|---|---|---|---|
| 244 | GetDonorProfile | `getdonor-profile` | AC | Covered | Profile/Get (Donor), Donor/GetById (Admin) - /profile, /donors/edit | C 6.1; D-A.19 |
| 245 | UpdateDonorProfile | `updatedonorprofile` | AC | Covered | Profile/Update, Donor/Update | C 6.1; D-A.19 |
| 246 | SaveGroup | `save-group` | ABC | Covered | Group/Create | C 6.1; D-B.29 |
| 247 | SaveBusiness | `save-business` | AC | Dropped/Deferred | Dropped: business groups (0 rows, only caller broken) | C 4; D-B.29 |
| 248 | GetCreatedGroupList | `GetCreatedGroupList` | ABC | Covered | Group/GetCreated, Group/GetReferred | C 6.1 |
| 249 | GetCreatedBusinessList | `GetCreatedBusinessList` | AC | Dropped/Deferred | Dropped: business groups | C 4 |
| 250 | GetGroupMembersList | `GetGroupMembersList` | ACH | Covered | Group/GetById (members), Donor/GetGroupMembers | C 6.1 |
| 251 | GetGroupDetails | `GetGroupDetails` | AC | Covered | Group/GetById | C 6.1 |
| 252 | GetBusinessDetails | `GetBusinessDetails` | AC | Dropped/Deferred | Dropped: business groups | C 4 |
| 253 | CheckEmail | `CheckEmail` | ABC | Covered | Group/Invite (invited / pending / alreadyMembers) | C 6.1 |
| 254 | SaveGroupMembers | `save-groupmember` | ABC | Covered | Group/Invite, Group/UpdateMembers | C 6.1 |
| 255 | SaveBusinessMember | `save-businessmember` | AC | Dropped/Deferred | Dropped: business groups | C 4 |
| 256 | UpdateGroupOperations | `update-group-operations` | ABC | Covered | Group/Respond, Membership/Respond | C 6.1 |
| 257 | DeleteGroupMember | `delete-group-member` | ABC | Covered | Group/RemoveMember | C 6.1 |
| 258 | DeleteGroup | `delete-group` | ABC | Covered | Group/Delete | C 6.1 |
| 259 | ExitGroupMember | `exit-group-member` | ABC | Covered | Group/Exit | C 6.1 |
| 260 | GetNewGroupMembers | `new-groupmembers` | ABC | Covered | Group/GetPendingInvitations | C 6.1 |
| 261 | GetFeedbackByDonor | `getfeedback-donor` | BG | Covered | Feedback/GetMyOrganizations, GetMine, GetEvents | G 6.1; D-B.10 |
| 262 | GetFeedbackByDonorAdmin | `getfeedback-donoradmin` | BG | Covered | Feedback/GetDonorSummary, GetList, GetDonors | G 6.1; D-B.11 |
| 263 | SaveFeedbackByAdmin | `savefeedback-donoradmin` | BG | Covered | Feedback/Reply | G 6.1; D-B.11 |
| 264 | SaveCommittment | `save-committment` | ABDE | Covered | Commitment/SavePledges | D 6.1; D-B.9 |
| 265 | SaveCustomSurvey | `save-custom-survey` | BG | Dropped/Deferred | Dropped: broken, no caller | G 6.1; D-B.20 |
| 266 | GetCommittments | `get-committment` | AD | Covered | Pledge/GetList | D 6.1; D-A.24 |
| 267 | GetCommittmentsStatus | `get-committment-status` | AD | Covered | Pledge/GetStatus | D 6.1 |
| 268 | GetInkindCommittmentDetails | `get-inkind-committment` | AD | Covered | Pledge/GetConfirmation | D 6.1 |
| 269 | ReportGetIDonorList | `report-individual-donor-list` | ABCH | Dropped/Deferred | Dropped: no caller | H 6.1; D-B.21 |
| 270 | SaveDonorInfo | `save-donor-info` | AC | Covered | Donor/Create (no mail) | C 6.1; D-A.19 |
| 271 | GetDonaionTreeView | `get-donation-treeview` | BFH | Dropped/Deferred | Dropped with the-giving-tree | F 6.1; D-B.26 |
| 272 | GetEventDonors | `get-event-donors` | BFH | Covered | EventTree/GetGivingTreeEvents | F 6.1 |
| 273 | GetInvitedEventDonors | `get-invited-event-donors` | AF | Covered | EventTree/GetInvitedEvents | F 6.1; D-A.37 |
| 274 | GetGroupReport | `getgroupreport-details` | BH | Covered | GroupReport/GetGroups, GetList, Export | H 6.1; D-B.27 |
| 275 | GetDonorReport | `getdonor-report` | BH | Covered | DonorReport/GetFilters, GetList, Export | H 6.1; D-B.21 |
| 276 | GetDonorAddDetails | `get-donor-add-details` | AC | Covered | Lookup/GetStates, GetCountries, GetRelationTypes | C 6.1 |
| 277 | GetOnlineDonationHistory | `get-online-donation-history` | AD | Covered | Donation/GetOnlineHistory | D 6.1; D-A.22 |
| 278 | GetImportedUserDetails | `get-imported-user-details` | AC | Covered | DonorImport/Validate | C 6.1; D-A.20 |
| 279 | DonorImportEmailExistsCheck | `donor-import-email-existscheck` | AC | Covered | DonorImport/Validate (emailStatus) | C 6.1 |
| 280 | DeleteImportedUserDetails | `delete-imported-user-details` | - | GAP | none: constant only, no action in any controller, no caller | - |
| 281 | GetEventDonationSummary | `getdonation-summary-report` | BH | Covered | DonationReport/GetEventBased, ExportEventBased | H 6.1; D-B.22 |
| 282 | GetOrgDonationSummary | `get-orgdonation-summary-report` | BH | Covered | DonationReport/GetOrganizationBased, ExportOrganizationBased | H 6.1; D-B.23 |
| 283 | GetFamilyDonation | `get-familydonation-report` | BH | Covered | DonationReport/GetFamily, ExportFamily | H 6.1; D-B.24 |
| 284 | GetIndividualDonation | `get-individualdonation-report` | BH | Covered | DonationReport/GetIndividual, ExportIndividual (FilterId 3 dropped) | H 6.1; D-B.24 |
| 285 | GetFailedDonation | `get-faileddonation-report` | BEH | Covered | FailedDonationReport/GetList listKind 1, Export | H 6.1; D-B.25 |
| 286 | GetFailedCheque | `get-failed-cheque` | BEH | Covered | FailedDonationReport/GetList listKind 2, Export | H 6.1; D-B.25 |
| 287 | GetGroupMessages | `GetGroupMessages` | ABC | Dropped/Deferred | Dropped: group chat (0 rows) | C 4 |
| 288 | SaveGroupChat | `SaveGroupChat` | AC | Dropped/Deferred | Dropped: group chat | C 4 |
| 289 | GetOrganizationCategory | `GetOrganizationCategory` | AD | Covered | Category/GetById | D 6.1; D-A.25 |
| 290 | Deletechat | `Deletechat` | AC | Dropped/Deferred | Dropped: group chat | C 4 |
| 291 | GetDonorAccess | `GetDonorAccess` | AC | Covered | Donor/GetRights (/donor-rights, menu 223) | C 6.1; D-A.35 |
| 292 | GetAllevents | `GetAllevents` | BDF | Covered | EventSetting/GetSettings | F 6.1; D-B.3 |
| 293 | SaveDonorAccess | `SaveDonorAccess` | AC | Covered | Donor/SaveRights | C 6.1; D-A.35 |
| 294 | SaveEventFundstatus | `SaveEventFundstatus` | BDF | Covered | EventSetting/SaveSettings | F 6.1; D-B.3 |
| 295 | GetUserMenuList | `get-user-menu-list` | AB | Covered | menu returned by Authentication/SignIn, SelectOrganization, SwitchRole from Donor.Menu_List (003, 008, 029) | A 2.1.7; phase-0 PHASE 2.1; D-B.31 |
| 296 | FetchGroupMembers | `fetchgroupmembers` | ACD | Covered | InHand/GetGroupMembers | D 6.1 |
| 297 | GetGroupDonations | `get-group-donations` | ABCD | Covered | Donation/GetGroupDonations | D 6.1 (C Q7) |
| 298 | GetGroupChatNotifications | `get-chatbot-notification` | ABC | Dropped/Deferred | Dropped: group chat | C 4 |
| 299 | UpdateDonorPermission | `update-donor-permission` | AC | Covered | Donor/ChangeRole | C 6.1; D-A.35 |
| 301 | ConfirmInkindDonations | `confirm-Inkindcommittment-admin` | AD | Covered | Pledge/Confirm | D 6.1 |
| 302 | SaveFeedbackByDonor | `savefeedback-donor` | BG | Covered | Feedback/Save | G 6.1; D-B.10 |
| 303 | MailSentUpdateNewMembers | `update-group-mailsent` | ABC | Dropped/Deferred | Deferred: mail off (PHASES open item 4) | C 6.1 |
| 304 | UserDetailsImport | `user-details-import` | AC | Covered | DonorImport/Commit (no OptionC, no mail) | C 6.1 |
| 305 | GetDonorOrganizationsDetails | `GetDonorOrganizationsDetails` | ABC | Covered | Membership/GetList, Respond (/organization) | C 6.1; phase-1 PHASE pages |
| 306 | GetEventInformation | `GetEventInformation` | ABDF | Covered | EventDonor/GetEvents | F 6.1; D-B.6 |
| 307 | AddWishList | `AddWishList` | ABDEF | Covered | Wishlist/Add | E/F 6.1; D-A.30 |
| 308 | GetOrgDonationPurposeView | `getorgdonation-category` | AD | Covered | Category/GetList, Create, Update, Delete | D 6.1; D-A.25 |
| 309 | UpdateUserImporteddata | `update-user-imported-data` | - | GAP | none: constant only, no action in any controller, no caller | - |
| 313 | GetDMSSubscriptionDetails | `GetDMSSubscriptionDetails` | ACE | Covered | Subscription/GetList | C/E 6.1; D-A.34 |
| 314 | GetSharedEventsByGroup | `GetSharedEventsByGroup` | ABCF | Covered | EventShare/GetGroupSharedEvents | F 6.1; D-B.7 |
| 315 | GetGroupsByEvent | `GetGroupsByEvent` | ABF | Covered | EventShare/GetGroups | F 6.1 |
| 316 | GetDetailsforDonation | `GetDetailsforDonation` | ABDEF | Covered | Commitment/GetPledgeForm, Giving/GetDonationForm | D/E 6.1 |
| 317 | GetUpcomingEventDetails | `get-upcoming-event-details` | BDF | Covered | EventSetting/GetUpcoming | F 6.1; D-B.2 |
| 318 | GetExploreEventDetails | `get-explore-event-details` | ABDF | Covered | EventDonor/GetEventDetails | F 6.1; D-B.6 |
| 319 | SaveSharedEventsViaGroup | `SaveSharedEventsViaGroup` | ABF | Covered | EventShare/ShareToGroups | F 6.1; D-B.7 |
| 320 | UpdateOrgSubscription | `UpdateOrgSubscription` | ACE | Covered | Subscription/SetOrganization | C 6.1 |
| 321 | UpdateGroupSubscription | `UpdateGroupSubscription` | ACE | Covered | Subscription/SetGroup | C 6.1 |
| 322 | GetOrganizationHistory | `GetOrganizationHistory` | ACE | Covered | Subscription/GetOrganizationHistory, GetGroupHistory | C 6.1 |
| 323 | FetchAllFailedDonations | `FetchAllFailedDonations` | AEHI | Covered | Giving/GetFailedDonations | E 6.1; D-A.33 |
| 324 | GetEventListByAdmin | `GetEventListByAdmin` | BDF | Covered | Event/GetList (phase-4 extras, 025) | F 6.1; D-B.1 |
| 325 | GetInhandDetails | `GetInhandDetails` | AD | Covered | Donation/GetInHand | D 6.1; D-A.22 |
| 326 | GetDonationDetails | `GetDonationDetails` | AD | Covered | Donation/GetOnline, GetCheques | D 6.1; D-A.22 |
| 327 | GetDonationCommonValues | `get-donationcommon-values` | AD | Covered | InHand/GetFormData | D 6.1 |
| 328 | GetIDDonatioDetails | `get-individual-donor-donation-details` | AD | Covered | Donation/GetDonorDonations | D 6.1; D-A.26 |
| 329 | SaveInHandsByAdmin | `SaveInHandsByAdmin` | AD | Covered | InHand/Create | D 6.1; D-A.23 |
| 330 | DonorRegistration | `donor-registration` | AF | Covered | Registration/SignUp; referral via EventShare/Accept | F 6.1; phase 0 |
| 331 | GetMenuList | `get-menu-list` | A | GAP | none: broken action (calls the registration procedure with no parameters), no caller; only listed as a defect | A 2.1.6; A sec.4 item 17 |
| 332 | ValidateUserViaEmail | `validate-user-email` | AF | Covered | Registration/CheckEmail | F 6.1; phase 0 |
| 333 | AuthorizeEVUser | `authorize-evuser` | A | Out of scope | Dropped phase 0 (EV/VMS user authorisation) | phase-0 PHASE l.58, TEST l.57 |
| 335 | SaveEventShareTreeView | `save-eventshare-treeview` | AF | Covered | EventShare/Accept | F 6.1; D-A.12 |
| 336 | CheckDonorExistWithEmails | `checkexists-donor` | ABF | Dropped/Deferred | Dropped: caller commented out | F 6.1 |
| 338 | DeleteDonor | `delete-donor` | AC | Covered | Donor/Delete | C 6.1 |
| 339 | UpdateChequePayment | `update-check-payment` | AD | Covered | Donation/SetChequeStatus | D 6.1 |
| 340 | GetGivingTree | `get-giving-tree` | BFH | Covered | EventTree/GetGivingTree | F 6.1; D-B.26 |
| 341 | GetInvitedTree | `get-invited-tree` | AF | Covered | EventTree/GetInvitedTree | F 6.1; D-A.37 |
| 343 | GetOrganizationList | `get-organizationSetup` | ABC | Covered | Organization/GetList, GetById | C 6.1; D-A.17 |
| 344 | GetSuperAdminDashboardDetails | `superadmin-dashboard-details` | ACI | Covered | Organization/GetList (grid) + Dashboard/GetSuperAdminDashboard (counters) | C 6.1; I part 2; D-A.16 |
| 345 | GetEcoSystemAccessRights | `get-ecosystem-accessrights` | ABC | Covered | Organization/GetAccessRights, SaveAccessRights | C 6.1 |
| 346 | SaveOrganization | `save-organization` | ABC | Covered | Organization/Create, Update, UploadLogo | C 6.1 |
| 347 | SaveChatDetleteTime | `save-chat-delete-time` | ABC | Dropped/Deferred | Dropped: chat (General Settings menu 105 IsDeleted by 008) | C 4; phase-1 PHASE l.42 |
| 352 | DeleteCommitments | `Delete-commitment-details` | ADI | Covered | Commitment/DeleteMine | D 6.1; D-A.32 |
| 353 | GetWishlist | `donor-wishlist` | AE | Covered | Wishlist/GetList | E 6.1 |
| 354 | RemoveWishlist | `remove-donor-wishlist` | AE | Covered | Wishlist/Remove | E 6.1 |
| 355 | GetCommitmentDetails | `get-commitment-details` | AD | Covered | Commitment/GetMine | D 6.1 |
| 356 | GetMyGiving | `get-my-giving` | AE | Covered | Giving/GetSingleGiving, GetRecurringGiving | E 6.1; D-A.31 |
| 357 | StopRecurring | `stop-recurring` | AE | Covered | Giving/StopSchedule | E 6.1 |
| 358 | Checwishlistexists | `check-wishlist-exists` | AEI | Covered | Wishlist/GetCount | E 6.1; I 1.2 |
| 359 | FetchCommitmentAmountDetails | `fetch-commitmentamount-details` | ADE | Covered | Giving/GetSchedule (donationId) | E 6.1 |
| 362 | DeleteNewGroupMember | `delete-newgroupmember` | AC | Covered | Group/DeletePendingInvitation | C 6.1 |
| 365 | SaveAdminSurvey | `save-admin-survey` | BG | Covered | Survey/Create, Update, UploadImage | G 6.1; D-B.14 |
| 366 | FetchAdminSurvey | `fetch-admin-survey` | ABEFG | Covered | Survey/GetById, SurveyAnswer/GetForEvent | G 6.1 |
| 367 | FetchDonorViewSurvey | `fetch-donor-view-survey` | BG | Covered | SurveyAnswer/GetMyAnswers | G 6.1; D-B.16 |
| 368 | SaveSurveyResult | `save-donor-survey` | ABEG | Covered | SurveyAnswer/Save | G 6.1; D-B.16 |
| 369 | FetchSurveyDetails | `fetch-survey-details` | BG | Covered | Survey/GetList, GetDefaultSurveyEvents | G 6.1; D-B.13 |
| 370 | DeleteSurveyDetails | `delete-survey-details` | BG | Covered | Survey/Delete (question delete merged into Update) | G 6.1 |
| 371 | FetchSurveyShareDetails | `fetch-survey-sharedetails` | BG | Covered | SurveyShare/GetDonors, GetGroups | G 6.1; D-B.19 |
| 372 | FetchDonorSurvey | `fetch-donor-survey` | BG | Covered | SurveyAnswer/GetMine | G 6.1 |
| 373 | ShareSurvey | `share-survey` | BG | Covered | SurveyShare/Share (mail off) | G 6.1; D-B.19 |
| 374 | CheckExistSurveyName | `check-exist-survey` | BG | Covered | merged into Survey/Create, Update (409) | G 6.1 |
| 375 | GetSurveyQuestions | `get-survey-questions` | BG | Covered | SurveyReport/GetSummary, GetRespondents | G 6.1; D-B.17 |
| 376 | GetSurveyAnsweredDonors | `get-surveyanswered-donors` | BG | Dropped/Deferred | Dropped: no caller | G 6.1; D-B.20 |
| 377 | GetSurveySharedDonors | `get-surveyshared-donors` | BG | Dropped/Deferred | Dropped: no caller | G 6.1; D-B.20 |
| 378 | FetchSurveyReport | `fetch-survey-report` | BGH | Covered | SurveyReport/GetSurveys, GetSummary, Export | G 6.1; D-B.17 |
| 379 | FetchDefaultSurveyReport | `fetch-default-survey-report` | BGH | Covered | SurveyReport (SuperAdmin) on /default-survey-report | G 6.1; D-B.15 |
| 380 | SaveSurveySetting | `save-survey-setting` | BG | Covered | SurveySetting/Save | G 6.1; D-B.18 |
| 381 | FetchSurveySetting | `fetch-survey-setting` | BG | Covered | SurveySetting/Get | G 6.1; D-B.18 |
| 382 | FetchDefaultSurvey | `fetch-default-survey` | BG | Dropped/Deferred | Dropped: no caller | G 6.1; D-B.20 |
| 383 | FetchOptionsValues | `fetch-options-values` | BGH | Covered | SurveyReport/GetRespondents (optionId) | G 6.1 |
| 387 | GetEventInfo | `get-event-info` | ABDEFG | Covered | Giving/GetDonationForm | E 6.1; D-B.8 |
| 388 | GetDonationInfo | `get-donation-info` | ABDE | Covered | Giving/GetSchedule | E 6.1; D-B.8 |
| 389 | SaveDonationDetails | `save-donation-details` | ABDEF | Covered | Giving/SaveDonation (+IPaymentGateway stub) | E 6.1; D-A.27 |
| 390 | UpdateEcheckPaymentDetails | `update-echeck-payment` | BDE | Dropped/Deferred | Dropped: no caller | E 6.1 |
| 391 | UpdateDonationDetails | `Update-donation-details` | ABDE | Covered | Giving/UpdateSchedule | E 6.1; D-B.8 |
| 392 | AddMMAccount | `add-mmaccount-info` | BDE | Dropped/Deferred | Deferred: MattMoney (IPaymentGateway interface only) | E 6.1; D-A.29, D-B.34 |
| 396 | DonorAuthentication | `donor-auth` | A | Dropped/Deferred | Dropped phase 0 (not used by sign-in; replaced by Authentication/SignIn) | phase-0 PHASE l.58, TEST l.57 |
| 397 | GetDonorDashboardDetails | `donor-dashboard-details` | AFI | Covered | Dashboard/GetDonorDashboard | I part 1; D-A.15 |
| 398 | GetLoginOrgAccessDetails | `GetLogin-OrgAccess-Details` | AI | Covered | Dashboard/GetAdminDashboard counts.licenceDaysLeft (licence alert) | I 2.2; MAPPING D-A.16 note |
| 399 | GetDonorDetails | `donor-details` | ABC | Covered | Donor/GetList | C 6.1; D-A.18 |
| 400 | GetIndividualDonorDetails | `individual-donor-details` | AC | Covered | Donor/GetById | C 6.1 |
| 401 | RevertDonorDetails | `revert-donor-details` | AC | Covered | DonorImport/Revert | C 6.1 |
| 402 | FetchRevertDonorDetails | `fetch-revert-donor-details` | AC | Covered | DonorImport/GetRevertList | C 6.1 |
| 403 | UpdateReadInvitation | `UpdateReadInvitation` | ABC | Covered | Group/MarkRead | C 6.1 |
| 404 | GetAdminDashboardDetails | `admin-dashboard-details` | AFI | Covered | Dashboard/GetAdminDashboard | I part 2; D-A.16 |
| 405 | GetTopDonorDetails | `get-top-donor-details` | AH | Covered | DonorReport/GetTopDonors, ExportTopDonors | H 6.1; D-A.21 |
| 406 | ExceptionHandle | `exceptionhandle` | ABFI | Dropped/Deferred | Dropped: diagnostic | F 6.1; D-A.48 |
| 407 | UserAccessInfo | `get-user-accessinfo` | AI | Out of scope | Dropped phase 0 + P7-27 (Volunteer / Event app switcher) | phase-0 PHASE l.58; MAPPING D-A.16 |

### Full matching table B - MVC routes

| Location | Constant | Route | Inventories | Phase files | Disposition | New page / reason | Citation |
|---|---|---|---|---|---|---|---|
| CommonURLRouting.cs:75 | AddAccountSettings | `account-add` | AE | - | Dropped/Deferred | Dropped: static mock-up | D-A.38; E 6.2 |
| CommonURLRouting.cs:76 | ViewAccountSettings | `account-view` | ABE | - | Dropped/Deferred | Dropped: static mock-up | D-A.38; E 6.2 |
| CommonURLRouting.cs:77 | DonorDonations | `donor-donations` | AI | - | GAP | none: static shell (no data script); only link commented out (donor-dashboard.js:83) | A 2.4.7 (listed, no decision) |
| CommonURLRouting.cs:79 | AddToCartDonation | `add-to-cart` | AD | yes | Dropped/Deferred | Dropped | D-A.48; D 6.2 |
| CommonURLRouting.cs:80 | DonationAdd | `donation-add` | - | - | GAP | none: route constant with no action and no caller | - |
| CommonURLRouting.cs:81 | DonationList | `donation-list` | ABD | yes | Covered | /donations (menu 206) | D 6.2; D-A.22 |
| CommonURLRouting.cs:82 | Inhands | `in-hands` | ABD | - | Covered | /in-hand (menu 207) | D 6.2; D-A.23 |
| CommonURLRouting.cs:83 | MakeDonation | `make-donation` | ADE | - | Dropped/Deferred | Dropped (no view) | D-A.48; D 6.2 |
| CommonURLRouting.cs:85 | DonorAdd | `donor-add` | AC | - | Covered | /donors/add | C 6.2 |
| CommonURLRouting.cs:86 | DonorList | `donor-list` | ABCI | - | Covered | /donors (menu 203) | C 6.2 |
| CommonURLRouting.cs:87 | ImportDonors | `import-donors` | AC | - | Covered | /donors/import | C 6.2 |
| CommonURLRouting.cs:88 | TopDonorList | `top-donor-list` | AHI | yes | Covered | /top-donor-list | H 6.2; D-A.21 |
| CommonURLRouting.cs:89 | ExportDonors | `export-donors` | AC | - | Covered | DonorImport/GetTemplate | C 6.1 |
| CommonURLRouting.cs:92 | EventAdd | `event-add` | BD | yes | Covered | /events/add, /events/edit | D 6.2; D-B.5 |
| CommonURLRouting.cs:93 | EventList | `event-list` | ABDFI | yes | Covered | /events (Admin, menu 205) | F 6.2; D-B.1 |
| CommonURLRouting.cs:94 | Events | `events` | ABCDEFGHI | yes | Dropped/Deferred | Dropped: view missing | D-B.39 |
| CommonURLRouting.cs:95 | UpcomingEvents | `upcoming-events` | BDFI | yes | Covered | /upcoming-events | F 6.2; D-B.2 |
| CommonURLRouting.cs:98 | EventSetting | `eventsetting` | BCDFG | yes | Covered | /event-settings (menu 209) | F 6.2; D-B.3 |
| CommonURLRouting.cs:99 | EventShare | `event-share` | BDF | yes | Covered | Invite Donors on /events (EventShare/ShareByEmail) | F 6.2; D-B.4 |
| CommonURLRouting.cs:100 | EventDetails | `event-details` | BDF | yes | Dropped/Deferred | Dropped: dead | D 6.2; D-B.39 |
| CommonURLRouting.cs:102 | FeedbackAdd | `feedback-add` | ABG | yes | Covered | /feedback (Donor, menu 307) | G 6.2; D-B.10 |
| CommonURLRouting.cs:103 | ViewFeedback | `feedback-list` | BG | - | Dropped/Deferred | Dropped: static prototype | D-B.12 |
| CommonURLRouting.cs:104 | Survey | `survey` | ABCDEFGH | yes | Covered | /surveys (Admin, menu 212) | G 6.2; D-B.13 |
| CommonURLRouting.cs:105 | AdminSurvey | `admin-survey` | BG | yes | Covered | /survey-editor | G 6.2; D-B.14 |
| CommonURLRouting.cs:106 | DonorSurvey | `donor-survey` | BG | yes | Covered | /survey-response | G 6.2; D-B.16 |
| CommonURLRouting.cs:107 | SurveySetting | `survey-setting` | BG | yes | Covered | /survey-settings (menu 224) | G 6.2; D-B.18 |
| CommonURLRouting.cs:108 | DefaultSurvey | `default-survey` | BG | yes | Covered | /default-survey (menu 106) | G 6.2; D-B.15 |
| CommonURLRouting.cs:109 | ShareSurveyDetails | `ShareSurvey-Details` | BG | - | Dropped/Deferred | Dropped: static prototype | D-B.12 |
| CommonURLRouting.cs:110 | DonorSurveyDetails | `donor-survey-details` | BG | yes | Covered | /surveys (Donor, menu 308) | G 6.2; D-B.16 |
| CommonURLRouting.cs:111 | SurveyQuestionDetails | `survey-question-details` | BG | yes | Covered | /survey-answers | G 6.2; D-B.17 |
| CommonURLRouting.cs:112 | EndUserSurveyDetails | `end-user-survey-details` | BG | - | Dropped/Deferred | Dropped: static prototype | D-B.12 |
| CommonURLRouting.cs:113 | EndUserSurveyQuestionDetails | `end-user-survey-question-details` | BG | - | Dropped/Deferred | Dropped: static prototype | D-B.12 |
| CommonURLRouting.cs:115 | DonationListReport | `donation-list-report` | BH | - | Dropped/Deferred | Dropped: view missing | D-B.39 |
| CommonURLRouting.cs:116 | DonationSummary | `event-donation-summary` | BH | yes | Covered | /event-donation-summary (218) | H 6.2 |
| CommonURLRouting.cs:117 | OrganizationDonationSummary | `org-donation-summary` | BH | yes | Covered | /organization-donation-summary (220) | H 6.2 |
| CommonURLRouting.cs:118 | FamilyDonation | `family-donation-report` | BH | yes | Covered | /family-donation-report (216) | H 6.2 |
| CommonURLRouting.cs:119 | IndividualDonation | `individual-donation-report` | BH | yes | Covered | /individual-donation-report (215) | H 6.2 |
| CommonURLRouting.cs:122 | AddtoCart | `addtocart` | ABEF | - | Dropped/Deferred | Dropped: Add-to-Cart mock | D-A.30; E 6.2 |
| CommonURLRouting.cs:123 | AddtoWishlist | `addtowishlist` | ABEFI | - | Covered | /wishlist (menu 311) | E 6.2; D-A.30 |
| CommonURLRouting.cs:124 | MyCommittments | `my-committments` | ABDI | yes | Covered | /my-commitments, /my-commitments/pledge | D 6.2; D-A.32 |
| CommonURLRouting.cs:125 | MyGiving | `my-giving` | ABEI | yes | Covered | /my-giving | E 6.2; D-A.31 |
| CommonURLRouting.cs:126 | ImportUserdetails | `import-userdetails` | A | - | Dropped/Deferred | Dropped: MVC import action not called | C 4 |
| CommonURLRouting.cs:127 | Event | `event` | ABCDEFGHI | yes | Covered | /events (Donor, menu 306) | F 6.2; D-A.36 |
| CommonURLRouting.cs:128 | Event_Details | `event-info` | ABEFI | yes | Covered | /event-details | F 6.2; D-B.6 |
| CommonURLRouting.cs:129 | Make_Donation | `donation` | ABCDEFGHI | yes | Covered | /donation | E 6.2; D-A.27 |
| CommonURLRouting.cs:130 | Updat_Payment_Status | `paymentstatusupdate` | AE | - | Dropped/Deferred | Dropped: duplicate of the callback | E 6.1/6.2 |
| CommonURLRouting.cs:131 | MattMoneySetUp | `matt-money` | ABE | - | Dropped/Deferred | Dropped: mock (MattMoney deferred) | D-A.38; E 6.2 |
| CommonURLRouting.cs:132 | EndUserProfile | `profile` | ABCDEI | yes | Covered | /profile, /donors/edit | C 6.2; D-A.19 |
| CommonURLRouting.cs:133 | Subscription | `subscription` | ABCDEF | yes | Covered | /subscription | C 6.2; D-A.34 |
| CommonURLRouting.cs:134 | MyHistory | `my-history` | A | - | GAP | none: EndUserController.MyHistory returns a view that does not exist; layout links commented out | A 2.4.7 (listed, no decision) |
| CommonURLRouting.cs:135 | DonorRegsiter | `register` | ABEF | - | Dropped/Deferred | Dropped phase 0 (static form); /sign-up instead | phase-0 PHASE l.58 |
| CommonURLRouting.cs:136 | Landing | `landing` | ABFGI | yes | Covered | organisation chooser of /login (Authentication/SelectOrganization) | D-A.14 |
| CommonURLRouting.cs:137 | RecentCommitments | `recent-commitments` | A | - | GAP | none: static shell (columns only, no data script, no link) | A 2.4.2 (listed, no decision) |
| CommonURLRouting.cs:138 | SendSurvey | `send-survey` | BG | - | Dropped/Deferred | Dropped: no such action | G 6.1; D-B.12 |
| CommonURLRouting.cs:139 | DonorAccess | `donor-access` | AC | - | Covered | /donor-rights (menu 223) | C 6.2; D-A.35 |
| CommonURLRouting.cs:140 | InvitedTree | `invited-tree` | AF | yes | Covered | /invited-tree (314) | F 6.2; D-A.37 |
| CommonURLRouting.cs:141 | DonorFailedDonation | `donor-failed-donation` | AEH | - | Covered | /failed-donation (Donor, 315) | E 6.2; H 6.2 |
| CommonURLRouting.cs:144 | EndUserDashboard | `user-dashboard` | ABGI | yes | Covered | /dashboard (Donor) | I part 1; D-A.15 |
| CommonURLRouting.cs:145 | ViewFAQ | `faq` | BG | yes | Dropped/Deferred | Dropped: static prototype | D-B.12 |
| CommonURLRouting.cs:146 | SingleDonorDonations | `single-donations` | ADHI | yes | Covered | /donations/donor | D 6.2; D-A.26 |
| CommonURLRouting.cs:147 | DonorCommitments | `donorcommitment-list` | ABD | - | Covered | /pledges (210) | D 6.2; D-A.24 |
| CommonURLRouting.cs:148 | CommitmentConfirmation | `commitment-confirm` | AD | - | Covered | /pledges/confirm | D 6.2 |
| CommonURLRouting.cs:149 | RepliedFeedbackbyAdmin | `feedback-reply` | ABG | yes | Covered | /feedback (Admin, 211) | G 6.2; D-B.11 |
| CommonURLRouting.cs:150 | DonorReport | `donor-report` | ABH | yes | Covered | /donor-report (214) | H 6.2 |
| CommonURLRouting.cs:151 | FailedDonation | `failed-donation` | BEHI | yes | Covered | /failed-donation (Admin, 219) | H 6.2 |
| CommonURLRouting.cs:152 | GivingTree | `the-giving-tree` | BFH | yes | Dropped/Deferred | Dropped | D-B.26 |
| CommonURLRouting.cs:153 | NewTreeView | `new-tree-view` | BFH | yes | Covered | /giving-tree (221) | D-B.26 |
| CommonURLRouting.cs:154 | SurveyReportDetails | `survey-report` | BGH | yes | Covered | /survey-report (222) | D-B.17 |
| CommonURLRouting.cs:155 | DefaultSurveyReport | `default-survey-report` | BGH | yes | Covered | /default-survey-report (108) | D-B.15 |
| CommonURLRouting.cs:160 | GroupDetailsReport | `group-details-report` | BH | yes | Covered | /group-details-report (217) | H 6.2 |
| CommonURLRouting.cs:161 | OrganizationDetailsReport | `organization-details-report` | BH | - | Dropped/Deferred | Dropped: view missing | D-B.39 |
| CommonURLRouting.cs:162 | OrganizationView | `org-view` | ABC | yes | Covered | /organization (305) | C 6.2; D-B.29 |
| CommonURLRouting.cs:163 | OrganizationAdd | `organization-add` | BC | yes | Dropped/Deferred | Dropped: broken screen | C 4; D-B.39 |
| CommonURLRouting.cs:167 | SampleView | `sample-view` | B | - | Dropped/Deferred | Dropped: sample | D-A.38 |
| CommonURLRouting.cs:168 | SampleAdd | `sample-add` | B | - | Dropped/Deferred | Dropped: sample | D-A.38 |
| CommonURLRouting.cs:169 | SampleTree | `sample-tree` | B | - | Dropped/Deferred | Dropped: sample | D-A.38 |
| CommonURLRouting.cs:172 | AddGroups | `group-add` | BCF | yes | Covered | /groups/add, /groups/edit | C 6.2; D-B.29 |
| CommonURLRouting.cs:173 | GroupList | `group-list` | ABCFI | yes | Covered | /groups (304) | C 6.2 |
| CommonURLRouting.cs:174 | GroupListView | `group-list-view` | BC | - | Dropped/Deferred | Dropped: view not found | C 6.2; D-B.39 |
| LoginController.cs:270 | - | `chmsedv-auth` | AB | yes | Dropped/Deferred | Dropped: CHMS SSO | D-A.7 |
| LoginController.cs:330 | - | `auto-login` | ABI | yes | Covered | /login, /dashboard (role landing) | D-A.14; D-A.5 |
| LoginController.cs:476 | - | `switch-role` | ABI | yes | Covered | Authentication/SwitchRole | phase 0 |
| LoginController.cs:524 | - | `change-password` | AB | yes | Covered | /change-password (Authentication/ChangePassword) | D-A.13 |
| LoginController.cs:530 | - | `admin-dashboard` | ABDFGI | yes | Covered | /dashboard (Admin) | D-A.16 |
| LoginController.cs:537 | - | `super-admin-dashboard` | ABCI | yes | Covered | /dashboard (SuperAdmin) + /organizations | D-A.16, D-A.17 |
| LoginController.cs:568 | - | `mobileapp-user` | ABF | yes | Dropped/Deferred | Dropped phase 0 | phase-0 PHASE l.58 |
| SuperAdmin/Organization.cs:17 | - | `add-organization` | BC | yes | Covered | /add-organization, /edit-organization, /organizations (103, 109) | C 6.2; D-A.17 |
| SuperAdmin/Organization.cs:25 | - | `ecosystem-accessrights` | BC | - | Covered | /organization-access-rights (104) | C 6.2 |
| SuperAdmin/Organization.cs:30 | - | `non-org-success` | C | - | GAP | none recorded: success page after creating an organisation; new form returns to /organizations with the API toast | C 6.2 lists it in scope, no decision |
| SuperAdmin/Organization.cs:37 | - | `general-setting` | BC | - | Dropped/Deferred | Dropped: chat retention only; menu 105 IsDeleted (008) | C 4; phase-1 PHASE l.42 |
| OrganizationController.cs:24 | - | `organization-info` | AB | - | Dropped/Deferred | Dropped: static mock-up | D-A.38 |
| OrganizationController.cs:29 | - | `organization-details` | AB | - | Dropped/Deferred | Dropped: static mock-up | D-A.38 |
| OrganizationController.cs:34 | - | `mattmoney` | ABCDEI | yes | Dropped/Deferred | Dropped: mock-up | D-A.38 |
| DonationDetailsController.cs:76 | - | `GetDonationDetails (MVC)` | AD | - | Dropped/Deferred | Dropped: demo repository JSON (DonationTemptable) | D-A.48 "demo repositories" |
| DonationDetailsController.cs:91 | - | `GetOrgdonationpurpose` | AD | - | Covered | /charitable-organization-donation (204) | D 6.2; D-A.25 |

### Full matching table C - `_LayoutMenu.cshtml` entries

| Line | Role | Legacy href | Label | New route (menu id) |
|---|---|---|---|---|
| 65 | 1 | `auto-login?SRoleId=1` | Home | /dashboard (101) |
| 70 | 1 | `add-organization` | Add Organization | /add-organization (103) |
| 73 | 1 | `ecosystem-accessrights` | Organization Access | /organization-access-rights (104) |
| 76 | 1 | `general-setting` | General Settings | Dropped: 105 IsDeleted (008) |
| 79 | 1 | `default-survey` | Default Survey | /default-survey (106) |
| 87 | 1 | `default-survey-report` | Survey Report | /default-survey-report (108) |
| 96 | 2 | `admin-dashboard` | Home | /dashboard (201) |
| 103 | 2 | `donor-list` | Donor Details | /donors (203) |
| 107 | 2 | `eventsetting` | Event Settings (Administration) | /event-settings (209, under Settings) |
| 110 | 2 | `GetOrgdonationpurpose` | Charitable Organization | /charitable-organization-donation (204) |
| 113 | 2 | `Event-list` | Event Details | /events (205) |
| 116 | 2 | `donation-list` | Donation Details | /donations (206) |
| 121 | 2 | `in-hands` | In Hand | /in-hand (207) |
| 130 | 2 | `eventsetting` | Event Settings (Settings) | /event-settings (209) |
| 134 | 2 | `donorcommitment-list` | Pledges | /pledges (210) |
| 135 | 2 | `feedback-reply` | Feedback | /feedback (211) |
| 136 | 2 | `survey` | Survey Details | /surveys (212) |
| 141 | 2 | `donor-report` | Donor List | /donor-report (214) |
| 144 | 2 | `individual-donation-report` | Donation by Individual | /individual-donation-report (215) |
| 147 | 2 | `family-donation-report` | Donation by Family | /family-donation-report (216) |
| 150 | 2 | `group-details-report` | Donor Groups | /group-details-report (217) |
| 153 | 2 | `event-donation-summary` | Event Based Donation | /event-donation-summary (218) |
| 156 | 2 | `failed-donation` | Failed Donation | /failed-donation (219) |
| 159 | 2 | `org-donation-summary` | Organization Based | /organization-donation-summary (220) |
| 163 | 2 | `new-tree-view` | Giving Tree | /giving-tree (221) |
| 166 | 2 | `survey-report` | Survey Report | /survey-report (222) |
| 180 | 3 | `user-dashboard` | Home | /dashboard (301) |
| 186 | 3 | `profile` | My Profile | /profile (303) |
| 189 | 3 | `group-list` | Group Details | /groups (304) |
| 192 | 3 | `org-view` | Organization Details | /organization (305) |
| 198 | 3 | `event` | Events | /events (306) |
| 199 | 3 | `feedback-add` | Feedback | /feedback (307) |
| 200 | 3 | `donor-survey-details` | Survey | /surveys (308) |
| 201 | 3 | `subscription` | Subscribe | /subscription (309) |
| 208 | 3 | `addtowishlist` | My Wishlist | /wishlist (311) |
| 211 | 3 | `my-committments` | My Commitments | /my-commitments (312) |
| 214 | 3 | `my-giving` | My Giving | /my-giving (313) |
| 217 | 3 | `invited-tree` | Invited Tree View | /invited-tree (314) |
| 220 | 3 | `donor-failed-donation` | Failed Donation | /failed-donation (315) |

New menu rows with no legacy menu entry (legacy page existed without a menu link): 109 `/organizations` (SuperAdmin, 008), 223 `/donor-rights` (008, C Q4), 224 `/survey-settings` (029). `/top-donor-list` and `/upcoming-events` have no menu row, as in the legacy.
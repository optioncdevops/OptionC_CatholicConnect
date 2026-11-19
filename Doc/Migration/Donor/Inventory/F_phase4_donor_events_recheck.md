# Donor phase 4 "Donor Events" - legacy analysis (facts only)

Date 2026-11-17. Read only: nothing in the legacy source or in any database was changed (SELECT, OBJECT_DEFINITION, sys.* and INFORMATION_SCHEMA only).
Sources:
- `LEG` = `D:\GitSource\OptionCEco\OptionC_CHMS\Backend\EcoSystem`. `MVC` = `LEG\ECOSystem`, `AREA` = `MVC\Areas\DonorManagement`, `API` = `LEG\ECOSystem.API`, `JS` = `MVC\wwwroot\assets\js\scripts`, `FW` = `LEG\ECOSystem.Framework`.
- `DB` = `optionccom_ed` on the dev server. The definitions of the 19 procedures, 2 helper procedures and 3 functions listed in 6.3 were dumped with OBJECT_DEFINITION and read; every module of the database was searched (`sys.sql_modules`) for the tables of 6.4 and for the columns `SharedEventId`, `Sharedthrough`, `SharedGroupId`.
- API routes are constants in `API\Models\DMS_CommonVariables.cs` class `DMS_Routings` (the phase-4 ones at lines 271-273, 292, 294, 306-307, 314-319, 324, 330-336, 340-341), called as `{DonorAPIurl}<route>`. The `DMS_*` controllers carry `[Authorize]` (JWT, name claim only) and `[EnableCors("AllowOrigin")]` (for example `DMS_MyActivitiesController.cs` 22-23, `DMS_ReportController.cs` 21-22). **`AuthenticationController` carries no `[Authorize]`** (`AuthenticationController.cs` 26-30), so `save-eventshare-treeview`, `donor-registration`, `validate-user-email` and `checkexists-donor` are anonymous. The MVC controllers `EndUserController`, `EventDetailsController`, `ReportsController` carry no `[Authorize]` either (`EndUserController.cs` 19-21, `EventDetailsController.cs` 17-19, `ReportsController.cs` 13-15); the pages check the session only in the browser (`CheckUserIDSession()`).
- Every route literal of the phase-4 pages was extracted with a search of the page scripts and views (`events.js`, `explore-event.js`, `admin-events.js`, `event-share-donors.js`, `group-add.js` (Shared Events tab), `validation\share-email.js`, `validation\share-group.js`, `EndUser\Event.cshtml`, `EndUser\Event_Details.cshtml`, `EndUser\InvitedTree.cshtml`, `EventDetails\*.cshtml`, `Reports\GivingTree.cshtml`, `Reports\NewTreeView.cshtml`, `MVC\Views\Login\Index.cshtml` (share-link landing)); the result is 6.1.
- Secret values (the encryption passphrase of `FW\Helper\EncryptionHelper.cs`, setting values) are named, never copied into this file.

---

## 0. What earlier phases already built (reuse, do not rebuild)

Scripts `Source/Database/Optionccom_ed/001..023` (all applied). Detail: `D_phase2_donations_recheck.md`, `E_phase3_online_giving_recheck.md`, `.claude/phases/Donor/phase-2-donations-core/PHASE.md`, `phase-3-online-giving-and-payments/PHASE.md`, `SUMMARY.md`, `API-CONTRACT.md`.

| Object | Script / place | Use in phase 4 |
|---|---|---|
| `Donor.Menu_List` | 003 | Paths already seeded: Admin 205 `/events` (Event Details), 209 `/event-settings`, 221 `/giving-tree`; Donor 306 `/events`, 314 `/invited-tree`. **Admin 205 and Donor 306 share the path `/events`**; today `/events` is the Admin page of phase 2 (`modules/events/routes/index.tsx`, `EventListPage`, Admin only), so a Donor opening menu 306 reaches an Admin page whose API answers 403. No menu row for Upcoming Events (legacy: Admin dashboard "View More", `AdminDashboard.cshtml` 411), Event Share (legacy: no link at all) or the event details page |
| `Donor.fn_UserMembership`, `Donor.usp_Authentication_GetAccess`, `Donor.usp_Registration_Manage` 1 to 3 | 005 | Token organisation and role; public sign-up (ActionId 3 creates an account in `@OrgId` with role 3, or joins an existing account to `@OrgId` after a password check; Outcome 1 to 7). Phase 0 PHASE.md 1.1: "D-A.12 is phase 4. Phase 0 supplies only the return-URL after sign-in". The app keeps the requested path in `RequireAuth` (`state.from`, `src/app/components/layout/RequireAuth.tsx` 8) |
| `Donor.fn_OrganizationMember(@OrgId)` | 009 | Members of an organisation |
| `Donor.fn_UserOrganization(@UserId)`, `Donor.usp_Membership_Manage` 1, 2, `Donor.usp_Subscription_Manage` | 012, 022 | "The caller's organisations" (accepted, not deleted). **Invitation to an organisation already exists**: a `Donor.Ref_DonorDetails` row not accepted is an invitation listed on Organization Details (ActionId 1 `@Status 2` Invited) and answered by ActionId 2 (accept -> `Isaccepted 1`, `JoinedOn`; reject -> `Isaccepted 2`). Subscription (`Issubscribed`) per organisation |
| `Donor.usp_Group_Manage` 1 to 14 | 012 | Groups, joined members (`StatusId 2`). Not carried over in phase 1 and moved here: "shared events" (012 header line 9) and the Group Details "Shared Events" tab (phase-1 PHASE.md line 44). `GroupService.InviteAsync` sends no mail: "the invitation link is phase 4" (`GroupService.cs` 204) |
| `Donor.Event`, `Donor.EventItem`, `Donor.EventImage`, `Donor.usp_Event_Manage` 1 to 9 | 013 | Donor's own events with the legacy ids (copied once from `Event.Events`); `IsGlobalShare` kept; shown status (Active past its end date = Completed, no write). ActionId 5 = Admin list (status, start-date range, name prefix, sort, page; columns EventId, EventName, StartDate, EndDate, Location, IsFundRaising, TargetAmount, StatusId, ItemCount, ImageCount: **no raised amount, no donor count, no Posted On**). ActionId 8 = image file name, Admin only. Legacy images not copied (013 header, owner decision 4): `Donor.EventImage` has 0 rows |
| `Donor.fn_OrganizationDonation(@OrgId)` | 016 | The one counting rule (paid online status 3, cash, gift estimates, approved cheques), used for Raised by Wishlist (023) and Subscription Paid (022) |
| `Donor.usp_Giving_Manage` 1, 4 (+ 2, 3, 5 to 8) | 020, 021 | Make Donation. ActionId 4 = the form for `@EventId` (event header, provider set-up of the organisation given to, groups); 1 = create. Checks: the event is one of the caller's organisations (2). Phase 3 Q15: **donating never creates a membership** (the legacy `SharedEvent_GroupId` join is dropped) |
| `Donor.usp_Wishlist_Manage` 1 to 4, `WishlistController` (`Wishlist/Add` POST `{ eventId }`: 201 "Added To Wishlist Successfully.", 200 "Already Added To Wishlist.") | 023, phase 3 | The event-card "Interested" and the event-details "Add to Wishlist" call `Wishlist/Add`. The My Wishlist page has **no View link** to the event (legacy `event-info?EventId&Wishlist=1`, inventory E 1.4) |
| `EventController` (`[DonorRoleAccess(DonorRole.Admin)]` on the class, `EventController.cs` 12; `GetImage` 90-96) | phase 2 | **Event images are Admin only**: a donor cannot load them (phase-3 SUMMARY "Open items": Make Donation shows no event images) |
| Frontend `donor`: `modules/events` (Admin list and form), `modules/giving` (`/donation`, `location.state { eventId }`, `MakeDonationPage.tsx` 29-30), `modules/wishlist`, `modules/groups` | phases 1 to 3 | The event-card Donate goes to `/donation` with `{ eventId }`; Interested calls `Wishlist/Add` |
| Mail | phase 0 | Mail is off; a flow logs that it would send (`DonorMessageCatalog.PasswordResetMailNotSent`, `PasswordResetService.cs` 7, 21) |

**Not built anywhere yet**: any read or write of `Donor.EventShareTreeView`, `Donor.EventsSharedViaGroup`, `Donor.EventFundRaisingStatus`; a donor-side event list, event details or image read; any share link; the Admin raised amount and donor count per event.

---

## 1. Items

### 1.1 D-A.12 Share / invite link protocol and the referral record

**Link format** (built by the MVC actions `GetEncryptedLink` and `ShareEventsToEmail`, `EndUserController.cs` 478-479 and 515-516; the group invitation mail builds the same link, `GroupInfoController.cs` 23-29 and 73-74):
`{DMSURL}Login/index?Sharedthrough=<e>&SharedOn=<e>&SharedBy=<e>&SharedEventId=<e>&SharedOrgId=<e>&IsDMSAccess=<e>` (group invitations add `SharedGIdOrBId=<e>` and send `SharedEventId = <e "0">`), where every value is `EncryptionHelper.EDV_EncryptValue(value)`.

**What the "encryption" is** (`FW\Helper\EncryptionHelper.cs`):
- `EDV_EncryptValue` (170-202): UTF-16 bytes of the value; `Aes.Create()` (defaults: CBC, PKCS7); **key and IV both derived with `Rfc2898DeriveBytes` from the hard-coded passphrase constant `EncryptionHelper.EncryptionKey` (line 17) and a fixed 13-byte salt (line 180)**; Base64 with `/` replaced by `!` (193). The same key and IV for every value, so the same plaintext always gives the same text (every link carries the same `IsDMSAccess` text).
- `EDV_DecryptValue` (209-245): reverses it (`!` -> `/`, space -> `+`); any error is swallowed (catch 240) and answers `""`, which `ConversionHelper.ToInt32` turns into 0.
- No signature, no MAC, no expiry, no link id; each field is encrypted on its own, so fields of different links can be mixed. The passphrase is in the source tree, so anyone with the source can build a link for any sharer, event or organisation. `GetEncryptedLink` itself is an anonymous encryption service: it encrypts whatever `sharedby`, `EventId` and `organizationid` the browser posts (JSON `sharetoemail`, 504-523).
- `SharedOn` = `ConversionHelper.ToDate(DateTime.Now.ToShortDateString())` (culture-dependent text, 478, 515).

**Landing** (`MVC\Controllers\LoginController.cs` `Index`, 65-130; view `MVC\Views\Login\Index.cshtml`):
1. `Index(..., Sharedthrough, SharedOn, SharedBy, SharedGIdOrBId, SharedEventId, SharedOrgId, IsDMSAccess, IsVMSAccess, IsExistDonor, SurveyId, IsDirectlanding, ...)` decrypts every value into the `Login` model (86-97) and puts `Sharedthrough` in TempData (101); the values go to hidden inputs (`Index.cshtml` 711-722).
2. `Sharedthrough != 0` opens the modal "Validate User" (`#Register`, 397-435; opened at 763-768): field "Enter your Email" (`publicuserEmail`, maxlength 50), button Validate -> `validate-publicuser-email` (`ValidatePublicUser`, 861-...). An e-mail that already has an account -> toast "This Email User Exists with EcoSystem" (title "Validate User") and back to `/Login/Index` after 4 s: **the share context is dropped for every existing user** (no referral row, no membership).
3. A new e-mail -> the sign-up form (DMS / VMS radio locked to DMS, organisation selector disabled and preselected with `SharedOrgId`, 1044-1058) -> `PublicUserSignUp` (1105-1160) POSTs `donor-registration` with `Sharedthrough`, `SharedBy`, `SharedOn`, `SharedOrgId`, `SharedGIdOrBId`, `SharedEventId`, `IsPublicUserSignUp = (SharedBy > 0 ? 0 : 1)`, `RoleId` from the page.
4. `Donor.DonorRegister` (new e-mail): inserts `dbo.UserDetails` with `SharedBy`, `SharedOn`, `Sharedthrough`, `SharedEventId`, `SharedGIdOrBId` and a generated password; links a pending group placeholder when `SharedGIdOrBId` matches; **when `@SharedBy > 0` inserts `Donor.EventShareTreeView(EventId = @SharedEventId, SharedBy, SharedThrough, SharedTo = the new user, SharedOn, HitOn = today, Level)`** with `Level = (SELECT level FROM EventShareTreeView WHERE SharedTo = @SharedBy) + 1`, else 2. For an e-mail that exists the procedure only adds or restores a `Donor.Ref_DonorDetails` row and writes no referral row. On the VMS branch `@DonorId` stays 0, so the referral row gets `SharedTo = 0`.
5. After sign-up the generated password is mailed (`SentPassword`); the user signs in later. The landing on the event after sign-in (`LoginController.cs` 424-428: `IsDirectlanding != 0` and `LandingEventId` -> `Event_Details`) depends on `result[0].SharedEventId` of the sign-in reply (`Index.cshtml` 1497-1501), but **the sign-in reply of `dbo.UserAuthentication` has no `SharedEventId` / `SharedGroupId` column** (its final SELECT; no module of the database returns a column of that name), so the value is undefined and only a `SurveyId` sets `IsDirectlanding`.
6. A second path exists in the view and is unreachable: the modal `#donorRegister` (`ValidateUserEmail` -> `validate-user-email` -> `dbo.ValidateUserViaEmail` status 4 -> `SaveEventShareTreeView` -> `save-eventshare-treeview`, 1201-1300) is never opened (its `.modal('show')` is commented out at 765). `Donor.SaveEventShareTreeView` (Email, EventId, SharedBy, Sharedthrough, SharedOn): resolves the user by e-mail, inserts the referral row when the (event, sharer, receiver) triple is new (same level rule), and **inserts `Donor.Ref_DonorDetails(DonorId, OrgId = the event's organisation, InvitedBy = SharedBy, InvitedOn, IsLastInsertedRow 0, Createdby)` when the user has no row there** (defaults: `Isaccepted 0`, `IsDMSAccess 0`, `DMSRoleId` NULL). It returns no result set; the page then always shows "This event already you have it." (1290-1298).

**Channel codes** (`Sharedthrough`, comment in `Donor.DonorRegister`): 1 Facebook, 2 Twitter, 3 Email, 4 Group, 5 Business. Data: `dbo.UserDetails.Sharedthrough` 3: 59 rows, 5: 17; `EventShareTreeView.SharedThrough` is 3 on all 69 rows. No row has 1 or 2.

**Business rules (legacy)**: anyone holding a link can sign up into the link's organisation; the sharer becomes the new user's referrer (`UserDetails.SharedBy`) and, for an event link, the parent in the referral record; the referral record exists only for users created through a link; an existing user cannot use a link.

### 1.2 D-A.36 / D-B.6 Donor events page (cards)

**Screen** `AREA\Views\EndUser\Event.cshtml` (472 lines; route `event`, `EndUserController.Event` 61-73; heading "Events", 203), JS `JS\pages\events.js` (495 lines). Menu: Donor "Events" (`MVC\Views\Shared\_LayoutMenu.cshtml` 198). The markup has one hard-coded demo card commented out (210-262).

**Load**: `EventListBinding()` (51-187) -> `GetEventInformation?DonorId={Login_UserId}&ActionId=1` (`DMS_EventsController.GetEventInformation` 99-121) -> `Donor.GetEventInformation` ActionId 1:
- First `EXEC EMS.AutoEventCompleted` (UPDATE `Event.Events SET Status = 3 WHERE Status = 2 AND EndDate < today`: a write inside a read).
- Organisations of the donor: every `Donor.Ref_DonorDetails` row not deleted (**the `Isaccepted = 1` test is commented out**) plus the home `dbo.UserDetails` row, with their `IsSubscribed`.
- T0 events: `Event.Events` of those organisations with `IsSubscribed = 1`, organisation `IsDMSAccess = 1`, `IsFundRaisingEvent = 1`, not deleted, **any status** (the status test is commented out): IsShowVolunteer, OrganizationId, status, EventId, EventName, EventDescription, Goal (`FundRaisingAmount`), Raised (`Donor.EventDonationAmount(EventId,0,0)` = sum of view `Donor.EventFundedDonations`), EventImage (comma list `Attachment`), MMOrgId (`dbo.MattMoneyDetails.MMOrganizationId` of the event's organisation), IsDMSAccess, IsShow (`ISNULL(EventFundRaisingStatus.IsShow, 1)`), NoofVolunteersRequired, IsGlobalShareEvent, OrganizationName, IsEventSurvey, MMUserId.
- T1 organisations (OrgID, OrganizationName, OrgName "Name (id)") limited to organisations having an event with `Status IN (2, 1)`; T2 `EMS.Status`.

**Cards** (events.js 66-178): one heading per T1 organisation, then its T0 events (an organisation with only Completed or Suspended events has no heading, so its events are not shown). Per card:
- Image carousel from `{DMSFilepath}/Attachment/EcoSystem/EMSCoverImage/{name}`, else `/images/no-image-available.jpg`; each image links to `/event-info?EventId&MMOrgId`.
- "Goal: $x"; when `IsShow == 1`: "Raised: $y", percentage (Raised / Goal, capped at 100, 0 when both are 0) and a progress bar.
- Name and description (also in `title` attributes).
- Actions: View (`/event-info?EventId&MMOrgId`); Donate (`/donation?eventid&MMOrgId&EventImage`) when `IsDMSAccess == 1` and `MMOrgId` is set, else a disabled icon; for `IsMobileAppUser == 0`: Interested (`AddtoCart(EventId)` -> `AddWishList`) and Share (`OpenSharePanel(EventId, 'name', 'description', OrganizationId, IsGlobalShareEvent)`); Volunteer (`/vmsadmin-dashboard?Name=Volunteer`) when `IsShowVolunteer == 1` and `status == 1`.
- No event: "No Organization is subscribed or Subscribed organization has no Event to display" (180).

**Interested** (`AddtoCart`, 15-39): `AddWishList?DonorId&EventId` (GET, `DMS_EventsController` 35-58) -> `Donor.SaveWishList`; a non-empty answer -> "Already Added to Wishlist." (warning), else "Added to Wishlist." (title "Events"). Built in phase 3 (023 ActionId 1).

**Donate**: built in phase 3 (`/donation`); phase 4 only links to it.

Data (2026-11-17): `Donor.Event` 72 rows, 63 not deleted, 53 fund-raising and not deleted, in 16 organisations (at most 11 fund-raising events in one organisation, 1030); stored status of the not-deleted rows: 1 Planning 10, 2 Active 6, 3 Completed 45, 4 Suspended 2; `IsGlobalShare = 1` on 46; latest start date 2024-05-06, latest end date 2024-12-31. 19 legacy `Event.Events` rows have an `Attachment` list (files not copied, 013).

### 1.3 Donor event details (`event-info`, Event_Details) with Donate and Add to Wishlist

**Screen** `AREA\Views\EndUser\Event_Details.cshtml` (268 lines; route `event-info`, `EndUserController.Event_Details(IsShared, EventId, Isfromadmin, MMOrgId, IsfromDashboard, SharedEvent_GroupId, Wishlist)` 74-93, all copied to TempData; heading "Event Details", 107), JS `JS\pages\explore-event.js` (177 lines). Entry points: event cards (events.js 93, 100, 109, 146), Admin event list (`admin-events.js` 85, `Isfromadmin=1`), Upcoming Events (`UpcomingEvents.cshtml` 87), Group Details "Shared Events" (`group-add.js` 783-785, `SharedEvent_GroupId`), donor dashboard invitations (`donor-dashboard.js` 106, phase 7), My Wishlist View (`Wishlist=1`), the post-sign-in landing (1.1 step 5).

**Load**: `GetExpoloreData()` (1-150) -> `get-explore-event-details?EventId` (`DMS_EventsController.GetExploreEventDetails` 186-219, synchronous; `DonorId` accepted and unused) -> `Donor.GetExploreEventDetails`:
- T0: CreateBy (creator "First Last"), EventID, EventName, OrganizationName (**from `optionccom.dbo.Organization_BASE`, another database**), FundRaisingAmount, Location, Attachment, EventDescription, OrganizationID, StartDate / EndDate `MM/dd/yyyy hh:mm tt`, NoofVolunteersRequired, DonorCount (distinct paid online donors + distinct in-hand donors with cash, gift or approved cheque, added together), Amount (`EventDonationAmount`), EventStatus (**`Event.EventStatus` joined on `Events.Status`**), IsShow (**`EF.IsShow` without `ISNULL`**), MMOrganizationId, SponcersName.
- T1 sponsor logos (`Event.Sponsors`), T2 gallery (`EMS.PhotoGallery`).
- No check that the event is fund-raising, not deleted, or of one of the caller's organisations.

**Fields shown** (view 121-187; script 84-129): title; Posted By "Organization (id)"; Start Date; End Date; Location; Current Status; Keynote Speaker (label never filled); No of Donors Donated; No of Volunteers Required; Goal, and when `isShow == 1` Raised + percentage + bar; sponsor-logo carousel (12 per slide, `\Attachment\EcoSystem\EMSSponsors\`); Description; image slideshow (2 s per image) from `EMSCoverImage`. The gallery is read but not rendered (78-79 commented out). When `IsShared == 1` a block "Invited By: clement / Invited Group Name: Helpers / Invited Date: 03/25/2020" is printed with **hard-coded values** (154-163); no caller passes `IsShared`.

**Buttons** (193-219): the Share button is commented out (194-195). For a non-mobile user: from the donor side (`Isfromadmin == 0`): Donate (`/donation?eventid&SharedEvent_GroupId`, 201), Add to Wishlist unless `Wishlist == 1` (`AddtoWishlist` -> `AddWishList`, same toasts as 1.2), Cancel (`/event`, or `addtowishlist` when `Wishlist == 1`, 243-246); from the Admin side: Cancel only (`/admin-dashboard` when `IsfromDashboard == 1`, else `/Event-list`). explore-event.js 122-128 then **replaces the Donate link with `/donation?eventid&MMOrgId` when the organisation has `MMOrganizationId`** (dropping `SharedEvent_GroupId`), or disables it.

### 1.4 D-A.36 / D-B.7 Sharing an event: social, e-mail, group

**Share panel** (`Event.cshtml` modal "Event Share" `#small`, 272-325; `OpenSharePanel`, events.js 188-196): Facebook, Email, Twitter rows shown only when `IsGlobalShareEvent == 1`; Group always.

**Facebook / Twitter** (`GoToSocialMedia('1' | '2')`, events.js 197-250): GET MVC `DonorManagement/EndUser/GetEncryptedLink?sharetoemail=<JSON {organizationid, EventId, emails, content, description, Sharedthrough, sharedby = Login_UserId, subject}>` -> the link of 1.1 -> `window.open('https://www.facebook.com/sharer/sharer.php?u=' + encodeURIComponent(link))` or `'https://twitter.com/intent/tweet?url=' + ...`; 8 s later toast "In facebook Shared Successfully." / "In twitter Shared Successfully." (title "Event Share") whatever happened. Nothing is recorded when the link is shared (`Donor.SharedEventsDetails` with `SocialMediaType` has 0 rows and no writer); only a later sign-up through the link stores the channel (1.1).

**E-mail** (modal "Share via Email" `#ShareEmail`, 327-372; `ShareEventsToEmail('3')`, events.js 251-294; rules `validation\share-email.js` 29-35):

| Field | Control | Rule |
|---|---|---|
| Email | textarea `txtemails`, maxlength 100, placeholder "Enter emails with comma separate(ex: xx@gmail.com,yy@gmail.com)" | required; client regex per comma-separated address (`validateMultipleMailId`, 462-487) |
| Content | textarea `txtemailcontent`, maxlength 100 | required |
| Buttons | Send, Close | |

GET MVC `DonorManagement/EndUser/ShareEventsToEmail?sharetoemail=<JSON>` (`EndUserController.cs` 465-503): builds the link; body "<b>Event Name: </b>{subject}<br/><b>Event Decription: </b>{description}<br/><b>Referred By: </b>{session UserName}<br/>-----<br/>{content}<br/><a href='{link}'>click here</a> to access the event." (values inserted without encoding); subject "Invitation From Donor Management System"; one `MailService.SendMail` per address; answers the result of the **last** send. `true` -> "Mail sent successfully." (title "Event Share"); an HTTP error -> "Mail sent Falied."; `false` -> no message. The call to `checkexists-donor` (`GetDonorExistWithEmails`, 296-319) is commented out at 257.

**Group** (modal "Share via Group" `#Sharegroup`, 374-421; `validation\share-group.js` 27-29):
- Open: `GetGroupDetailsForEventShare()` (320-389) -> `GetGroupsByEvent?DonorId&ActionId=1&EventId` (`DMS_EventsController` 123-146) -> **`Donor.SaveSharedEventsViaGroup` ActionId 1** (the save procedure doubles as the read): T0 the caller's joined groups (group not deleted, member not deleted, `StatusId 2`) **minus the groups where this caller already shared this event**: GroupId, GroupName, IsFamilyGroup -> multi-select `grouplist` with optgroups "Family Groups" / "Friends Groups"; T1 raised in-kind quantities (unused by the page). The Organization multi-select (`orglist`, 398-406) is hidden and never filled.
- Fields: Group (multi-select, required); `txtdescription` is read and required by the script (395-402) but the field is not in the modal markup, so the request is never sent unless that element exists.
- Save: `SaveSharedEventsViaGroup?GroupInfo=<JSON {DonorId, ActionId 2, GroupIds[], Description, EventId}>` (GET, 148-184; `GroupIds` joined with commas **before** the `try`, so a missing list raises outside it) -> ActionId 2: per group id (`dbo.System_PopString` loop), when **no row exists for (EventId, GroupId) from anyone** INSERT `Donor.EventsSharedViaGroup(EventId, GroupId, SharedBy, Description, SharedOn)` and report `EventSharedSuccess 1`, else 0. No check of membership, event organisation or status. Toasts: list of shared groups "This event shared successfully in below groups" (success), list of the others "This event already shared in below groups" (warning).

**Receiving side, Group Details "Shared Events" tab** (`AREA\Views\GroupInfo\GroupList.cshtml` 165-169, grid 268-274; `group-add.js` 656-724): `GetSharedEventsByGroup?ActionId=1&DonorId` (`DMS_MyProfileController` 1184-...) -> `Donor.GetSharedEventsByGroup` ActionId 1: the shares in groups where the caller is a joined, subscribed member (`StatusId 2`, not exited, not deleted, `Issubscribed 1`, group not deleted); one row per (event, group) with Sharebyname ("Last, First" list of sharers); events read from `Event.Events` without a deleted or fund-raising test. Grid: Group Name, Event Name (link `GoToEvent` -> `/event-info?EventId&SharedEvent_GroupId`), Event Description, Shared by; family and friends sub-headers. ActionId 2 (history: DonorName, SharedOn) is behind a commented-out link (680, 725-...). The donor dashboard "Invitation for events" (top 5, `Donor.FetchDonorDashboardDetails`) reads the same table (phase 7).

Data: `Donor.EventsSharedViaGroup` 14 rows (10 events, 7 groups, 3 sharers, 2023-12-22..2024-02-24); every event and group resolves; no (event, group) pair twice; the event's organisation equals the group's organisation on all 14; 12 rows were shared by a donor who is not a joined, not-deleted member of the group today.

### 1.5 D-B.1 Admin event list (`event-list`)

**Screen** `AREA\Views\EventDetails\EventList.cshtml` (259 lines; route `event-list`, `EventDetailsController.EventList(StartDate, EndDate, ddlstatus)` 30-45; heading "Event Details", 125), JS `JS\pages\admin-events.js` (170 lines). Menu: Admin "Event Details" (`_LayoutMenu.cshtml` 113).

| Filter | Control (line) | Values |
|---|---|---|
| Event Status | `ddlstatusid` (136-142) | All (-1), Active (2), Completed (3), Planning (1), Suspended (4); static (the API status list T1 is read and not used, 105-118) |
| Start Date / End Date | `startdate`, `enddate` pickadate `mm/dd/yyyy` | filled with the API defaults on the first load; client check "End Date can not be less than Start Date." (title "Event Details", 66-68) |
| Button | Filter (172) | `BindEventList()` |

`GetEventListByAdmin?OrganizationId={Login_OrgId}&StatusId&StartDate&EndDate` (`DMS_EventsController` 67-97) -> `Donor.GetEventDetailsByDonorAdmin`:
- `EXEC EMS.AutoEventCompleted` first.
- FundsRaisd per event = paid online donations (status 3) + in-hand cash + approved cheques (gifts not counted); DonorCount = count of a list holding each online donor and each in-hand donor once per source (a donor who gave both ways counts twice); IsKind = the event has any `Event.InKindRequests` row (active or not).
- Status All (-1): DefaultStartDate = earliest start, DefaultEndDate = latest end of all the organisation's events (deleted included); rows with `StartDate >= from` **and** `EndDate <= to` (the event lies inside the range), fund-raising, not deleted. Another status: the same with `Status = @StatusId` (stored status), but `@DefaultStartDate` / `@DefaultEndDate` are set only in the All branch, so an empty date gives no rows.
- T1 `EMS.Status` (1 Planning, 2 Active, 3 Completed, 4 Suspended).

Grid `#tblEventList` (180-192; client DataTable, paging off, scrollY 350px, first column fixed): Event Name (link `/event-info?EventId&Isfromadmin=1`), In Kind Gifts ("Yes" / "-"), Target Amount, Overall Funds Raised (class `Exceed` when target <= raised and target != 0), Posted On (`CreatedOn` `MM/dd/yyyy`), Donor Count, Start Date, End Date (date + time text), Venue. No row action, no export.

Phase 2 built the Admin Event Details list on `Donor.Event` (`/events`, 013 ActionId 5) with add, edit, delete; the legacy extras of this grid (raised amount, donor count, in-kind flag, posted on, the "inside the range" date filter) are not in it (phase-2 PHASE.md line 77: "Phase 4: admin event list extras (raised amount, donor count)").

### 1.6 D-B.2 Upcoming events (`upcoming-events`)

**Screen** `AREA\Views\EventDetails\UpcomingEvents.cshtml` (129 lines; route `upcoming-events`, `EventDetailsController.UpcomingEvents` 84-...; heading "Upcoming Events", 24). Reached only from the Admin dashboard "View More" (`MVC\Views\Login\AdminDashboard.cshtml` 411); no menu entry.
- Load: `GetUpcomingEventList()()` (60: the returned `undefined` is called, a TypeError after the request is sent) -> `get-upcoming-event-details?OrgId={Login_OrgId}` (`DMS_EventsController.GetUpcomingEventDetails` 221-250; returns `resultArgs.DataSource.Table`, not null-safe) -> `Donor.GetUpComingEventDetails`: `Event.Events` of the organisation with `StartDate > GETDATE()`, `Status NOT IN (3, 4, 6, 7)`, fund-raising, **no deleted test**; EventID, EventName, StartDate `MM/dd/yyyy`, FundRaisingAmount, Amount (`EventDonationAmount`); by start date. On an exception in the success handler the page calls `exceptionhandle` (113).
- Grid (31-37): Action (View `/event-info?EventId&Isfromadmin=1 &IsfromDashboard=1`, with a stray space, 87), Event Name, Goal, Raised, Event Date. No paging rule beyond the client grid; no empty-state text.
- The Admin dashboard's own upcoming list (`Donor.GetAdminDashboardDetails` T0) uses `Status = 1 OR Status = 2` instead (phase 7).
- Data: no `Donor.Event` row starts after today (latest start 2024-05-06).

### 1.7 D-B.3 Event settings (`eventsetting`)

**Screen** `AREA\Views\EventDetails\EventSetting.cshtml` (266 lines; route `eventsetting`, `EventDetailsController.EventSetting` 244-248; heading "Event Settings", 101). Menu: Admin "Settings > Event Settings" (`_LayoutMenu.cshtml` 107, 130).
- Load: `GetAllevents?OrgId={Login_OrgId}` (`DMS_EventsController` 318-339, ActionId 2 fixed) -> `Donor.GetEventInfo` ActionId 2: `Event.Events` of the organisation, fund-raising, not deleted, any status, LEFT JOIN `Donor.EventFundRaisingStatus`: Id, EventID, EventName, `ISNULL(IsShow, 1)`, `ISNULL(IsEventSurvey, '')` (0 when no row). (The same procedure first runs `UPDATE dbo.UserDetails SET IsDMSAccess = 1` for the caller's e-mail when `@UserId` is given; this page passes none.)
- Grid (119-123): Event Name; Show Raised Amount (switch, checked when `IsShow == 0`; labels "Show" / "Hide"); Event Survey / Default Survey (switch, checked when `IsEventSurvey == 0`; labels "Event" / "Default") (186-212). Empty: "No data available in table" and the buttons hidden. Buttons Update, Cancel (`/admin-dashboard?Name=Admin`, 262-264).
- **Meaning of the switches (CSS of the page, 35-76)**: a checked switch hides its left label and shows the right one (`.checkbox:checked ~ .switch .switch__left { visibility: hidden }`, 51-53). So checked = "Hide" / "Default", unchecked = "Show" / "Event". The page sends checked -> `0`, unchecked -> `1` (234, 237). **Stored meaning: `IsShow` 1 = show the raised amount, 0 = hide; `IsEventSurvey` 1 = the event's own survey, 0 = the default survey.** This agrees with the donor cards (`events.js` 114, `IsShow == 1` shows Raised) and with the survey readers (`Donor.FetchDonorSurveyQuestions`: `@IsEventSurvey = 0` -> the default survey, else the event's survey; `Donor.GetSurveyQuestionDetails`: `@Isevent = 1` -> the event's survey). *Correction:* `D_phase2_donations_recheck.md` line 171 and defect 23 (first half) say the settings page stores 0 for "Show"; the page CSS shows that checked means "Hide", so both pages read the flag the same way.
- Update: `SaveEventFundstatus?OrgId&ActionId=3&Eventlist=id,id,&Eventstatus=0,1,&Surveystatus=0,1,` (GET, 341-370; the lists positional, the survey list matched to the events by position only) -> `Donor.UpdateEventFundStatus` ActionId 3: per event (`dbo.System_PopString` loop) UPDATE `IsShow`, `IsEventSurvey` of the (OrgId, EventId) row, or **INSERT (OrgId, EventId, IsShow) only, so a new row takes the column default `IsEventSurvey = 0` (Default survey) whatever was chosen**. No check that the event belongs to `@OrgId`; no transaction. "200" -> "Updated Successfully." (title "Event Settings"), else "Updated Failed.".
- Who reads the switches: Show Raised Amount -> donor cards (`Donor.GetEventInformation`), event details (`Donor.GetExploreEventDetails`, without `ISNULL`), Make Donation header (`Donor.GetEventInfo` 0, phase 3). Event / Default survey -> `Donor.FetchDonorSurveyQuestions`, `Donor.GetSurveyQuestionDetails` and the Make Donation post-donation survey (`GetEventInfo` 0 returns `SurveySetting.Isdefault`, `Isevent`, `IsEventSurvey`): **all phase 5**. `Survey.SurveySetting` (organisation level, 1 row, org 8931, `Isdefault 0`, `Isevent 0`) is the phase-5 Survey Settings page (D-B.18).
- Data: `Donor.EventFundRaisingStatus` 8 rows (organisations 1039, 1040, 1087, 1104; events 23, 24, 26, 27, 45, 46, 50, 63): `IsShow` 1 on all; `IsEventSurvey` 1 on events 26 and 27, 0 on the others; `Isdeleted` NULL on all; every event resolves in `Donor.Event` and its organisation equals the row's `OrgId`.

### 1.8 D-B.4 Event share / invite page (`event-share`)

**Screen** `AREA\Views\EventDetails\EventShare.cshtml` (106 lines; route `event-share`, `EventDetailsController.EventShare` 239-243; heading "Invite Donors", 32), JS `JS\pages\event-share-donors.js` (52 lines). No menu entry and no link anywhere in `MVC` (search). Field Email (`txtemail`, type email, star-marked); button Add Member (`AddMember()`, 42-...: regex test, appends a row; an invalid address is ignored silently; duplicates allowed); grid Action, Email (the delete icon only shows the confirmation "Are you sure to delete?" and does not remove the row, 49); buttons Invite (submit of a form whose `action="javascript:void(0)"`, 36, 76) and Cancel (empty `href`, 77). **Invite does nothing**: an unfinished prototype.

### 1.9 D-A.37 Invited Tree (`invited-tree`, Donor)

**Screen** `AREA\Views\EndUser\InvitedTree.cshtml` (257 lines; route `invited-tree`, `EndUserController.InvitedTree` 583-587; heading "Invited Tree View"). Menu: Donor "My Activities > Invited Tree View" (`_LayoutMenu.cshtml` 217). Org-chart plug-in `assets\plugins\jsGrid\js\newtreeview.js` (`$.fn.orgchart`).
- Field Events (`ddleventid`, "(Select)" = -1, change -> `InvitedTreeViewBinding()`). The Donor List selector is commented out (132-142).
- Events: `get-invited-event-donors?DonorId={Login_UserId}` (`DMS_MyActivitiesController.GetInvitedEventDonors` 445-470) -> `Donor.GetInvitedTreeEvents`: fund-raising `Event.Events` (deleted included) of every organisation where the view `dbo.UserOrganizationsAndAccess` gives the user `IsDMSAccess = 1`; by name.
- Tree: `get-invited-tree?EventId&DonorId` (`GetInvitedTree` 472-606) -> `Donor.GetInvitedTreeView`:
  - Only when some referral row of the caller as sharer joins a `Donor.Donations` row of its receiver for `@EventId`: a root row (SharedBy 0, SharedTo = the caller, the caller's name, the caller's funded amount for the event), then every referral row (**of any event**) whose receiver has a `Donor.Donations` row for the event (**any payment status; one row per donation, no DISTINCT**), with the receiver's funded amount (`EventDonationAmount(@EventId, 0, SharedTo)`).
  - T1 the event (EventID, EventName, RaisedAmount).
  - The API builds `{name, title, className, children}` as a string: event node ("<b>Raised Amount:</b>$x", class `eventtotalamount`) -> roots (`SharedBy == 0`) -> children where `SharedBy == parent.SharedTo`, five nested loops; the innermost (sixth) loop filters on `lsitem.RefDonorId` (the fifth level's parent, 565) and repeats nodes; names and amounts concatenated into single-quoted JSON (an apostrophe breaks it) and parsed by `JObject.Parse` (596); `TotalAmount` restarts for each root (523). Answer `{ data, TotalAmount }` (604).
- Render: org chart with `nodeContent: 'title'`; empty -> "No data available".

### 1.10 D-B.26 Giving Tree (`new-tree-view`) and The Giving Tree (`the-giving-tree`), Admin

**New tree view** (`AREA\Views\Reports\NewTreeView.cshtml`, 323 lines; route `new-tree-view`, `ReportsController.NewTreeView` 52-56; heading "Giving Tree", 115). Menu: Admin "Reports > Giving Tree" (`_LayoutMenu.cshtml` 163).
- Field Events (`ddleventid`): `get-event-donors?OrganizationId={Login_OrgId}&EventId` (`DMS_ReportController.GetEventDonors` 115-148) -> `Donor.GetEventDOnors`: T0 `SELECT *` of the organisation's fund-raising `Event.Events` (deleted included) by name; T1 the sharers of the event (unused). The Donor List selector is commented out (132-142) while `DonorId` is still sent.
- Tree: `get-giving-tree?OrganizationId&EventId&DonorId` (`GetGivingTree` 150-268; **only `EventId` is passed to the procedure**, 160-161) -> `Donor.GetGivingTree(@EventId)`:
  - Roots: sharers of the event that are not receivers in it, whose own or descendants' funded amount is above 0 (`Donor.IsthisDonorDonatedOrNot`: five rounds of comma-list building over `EventShareTreeView` and `dbo.Splitstring`, then the sum of `Donor.EventFundedDonations`); their children; the rows whose sharer is not yet listed; and donors of the event who are in no referral row, as roots.
  - Each inserting query joins `Donor.Donations` on the receiver without a status filter (and two of them without GROUP BY), then keeps rows whose subtree donated.
  - Same string-built JSON and five loops as 1.9 (sixth loop on the wrong parent, `DMS_ReportController.cs` 232; parse 261); event node "Raised Amount".
- Render: org chart; empty -> "No data available".

**The Giving Tree** (`AREA\Views\Reports\GivingTree.cshtml`, 376 lines; route `the-giving-tree`, `ReportsController.GivingTree` 37-41; heading "The Giving Tree", 27). Linked only from the dead `_LayoutDMSMenu.cshtml` (95; "New Giving Tree" 98). Filters Events, Donor Type (1 Individual, 2 Group); `get-donation-treeview?OrganizationId&EventId&DonorType` (`GetDonaionTreeView` 80-113, `async: false`):
- Individual -> `Donor.GetTreeDonation(@EventId, @OrganizationId)`: default event = lowest EventId of the organisation; donors from `Donor.GetDonorsByOrganization(@Org, 1)` (the branch **without** the deleted filter); online amounts filtered `d.EventId = @DefalutEventId AND d.EventId = 0` (never true, so online donations are never counted); in-hand cash (types 1, 3) and approved cheques; "OverallSharedAmt" = funded online + cash of the donor's receivers; five result sets by `Level` (NULL -> 1) and the total. Rendered as nested text "Name (Amount: x + y = total)"; the third-level test reads `data.Table3[j]` (wrong index, 234).
- Group -> `Donor.TreeDonationOnGroup`: totals per group; the cheque condition in WHERE drops cash-only rows. Rendered as a flat list "Group (Amount: x+$0.00=x)".
- A dead `BindTreeView1` (281-375) builds bootstrap-treeview JSON.

**Referral record facts** (`Donor.EventShareTreeView`, 69 rows): SharedThrough 3 on all; Level NULL 2, 2: 56, 3: 10, 4: 1 (no stored level 1: the root sharer is implicit); 23 distinct EventIds, 13 rows with EventId 0 (group-invite sign-ups pass `SharedEventId 0`), 7 rows whose event is not in `Donor.Event`; 19 rows with `SharedTo = 0` (0 NULL), 5 rows whose receiver is not in `dbo.UserDetails`; 18 sharers, 50 receivers; one (event, sharer, receiver) triple twice; 1 sharer appears as receiver in more than one row (the level subquery of `DonorRegister` / `SaveEventShareTreeView` raises error 512 for that sharer); 1 row whose level is not its parent's + 1; deepest chain in one event = 3 rows (recursive walk of the data); SharedOn 2024-01-03..2024-10-01, HitOn 2024-01-02..2024-03-28: 22 rows have SharedOn later than HitOn, all with a day of month <= 12 (consistent with a day / month swap), 25 SharedOn NULL; only 3 receivers made a paid online donation to the event they were referred to. `dbo.UserDetails`: SharedBy > 0 on 50 rows (< 0, the "EVD Super Admin" -1, on 82), SharedEventId > 0 on 51 (36 of them have the matching referral row), SharedGIdOrBId > 0 on 11, `IsPublicUserSignUp` 18, of 575.

### 1.11 Event images for donors

- Legacy: every page reads the comma list `Event.Events.Attachment` and loads `{DMSFilepath}/Attachment/EcoSystem/EMSCoverImage/{name}` directly from the web root (events.js 93, 100; explore-event.js 72; Make Donation, inventory E 1.1). 19 legacy events have a list; the files were not copied (013, owner decision 4).
- New: `Donor.EventImage` (013, at most 5 per event, server-generated names) has 0 rows; the only read is `Event/GetImage?eventId&imageId` (`EventController.cs` 90-96, Admin only, the organisation of the token). A donor event page needs an image read bounded by the events the caller may see.

### 1.12 Cross-phase links found

- Make Donation (`/donation`, `location.state { eventId }`) and `Wishlist/Add`: built in phase 3; phase 4 links to them (cards, details).
- My Wishlist "View" (legacy `event-info?EventId&Wishlist=1`, Cancel back to `addtowishlist`): to add when the details page exists.
- Group Details "Shared Events" tab: moved from phase 1 (phase-1 PHASE.md line 44).
- Group invitation link (`MailSentForNewMembers`, `GroupInfoController.cs` 58-...): same link protocol with `SharedGIdOrBId`; phase 1 stores the invitation and sends nothing (`GroupService.cs` 204).
- Donor dashboard "Invitation for events" and Admin dashboard upcoming / immediate events: phase 7 (`Donor.FetchDonorDashboardDetails`, `Donor.GetAdminDashboardDetails`).
- Event / Default survey switch: stored here, read by phase 5.

---

## 2. Tables

Notation: type(length), NN = NOT NULL, DF = default. Rows from `sys.partitions` on 2026-11-17. No table below has a foreign key, a trigger or a check constraint; indexes are the clustered primary keys unless listed.

| Table (rows) | Columns | Keys | Phase-4 role |
|---|---|---|---|
| `Donor.EventShareTreeView` (69) | SharedId int IDENTITY NN; EventId int; SharedBy int; SharedThrough int (1 Facebook, 2 Twitter, 3 Email, 4 Group, 5 Business); SharedTo int; SharedOn date; HitOn date; Level int | PK | referral record (Invited Tree, Giving Tree) |
| `Donor.EventsSharedViaGroup` (14) | SharedId int IDENTITY NN; EventId int NN; GroupId int NN; SharedBy int; Description varchar(500); SharedOn datetime | PK | event shared to a group |
| `Donor.EventFundRaisingStatus` (8) | Id int IDENTITY NN; OrgId int NN; EventId int NN; IsShow int (1 show raised); Isdeleted int (unused); IsEventSurvey int DF 0 (1 event survey, 0 default) | PK (no unique (OrgId, EventId)) | Event Settings |
| `Donor.Ref_DonorDetails` (566) | Ref_DonorId int IDENTITY NN; DonorId int NN; OrgId int NN; InvitedBy int NN; InvitedOn datetime NN; IsDeleted bit DF 0; Createdby int; IsLastInsertedRow int DF 0; Isaccepted int DF 0 (0 501 rows, 1 64, 2 1); Issubscribed bit DF 1; JoinedOn datetime; DMSRoleId int; IsDMSAccess bit DF 0; IsOptionCUser bit DF 0; OptionCUserId int; IsDMSRoleChanged bit DF 0 | PK; indexes of 004 / 008 | membership written by the share flows (1.1); 15 rows have `InvitedBy` equal to the receiver's referral sharer |
| `dbo.UserDetails` share columns (575 rows) | CreatedBy int NN; SharedBy int; SharedOn datetime; Sharedthrough int; SharedGIdOrBId int; SharedEventId int; IsPublicUserSignUp bit DF 0 | | referrer of a sign-up (1.1) |
| `Donor.MyWishlist` (43) | as inventory E 2 | PK; 023 indexes | Interested (phase 3 procedure) |
| `Survey.SurveySetting` (1) | Id int IDENTITY NN; OrgId int; Isdefault int; Isevent int; Isdeleted int | PK | organisation survey switches (phase 5), read by `GetEventInfo` 0 |
| Read, built earlier | `Donor.Event` (72), `Donor.EventItem` (43), `Donor.EventImage` (0) (013); `Donor.Donations` (664); `Donor.InKindOrCashInHand` (81), `Donor.Ref_InHandCashDetails` (46), `Donor.Ref_InHandChequeDetails` (15), `Donor.Ref_InKindOrGiftDetails` (27); `Donor.GroupsDetails` (24), `Donor.DonorGroupMembers` (59); `dbo.Organizations` (105); `dbo.MattMoneyDetails` (86) | | raised amounts, donor counts, groups, provider set-up |
| Legacy event tables read by the legacy procedures | `Event.Events` (72; written by `EMS.AutoEventCompleted`), `Event.InKindRequests` (43), `Event.EventStatus` (7: 1 Planning, 2 Published, 3 Suspended, 4 Closed, 5 Active, 6 InActive, 7 Completed), `EMS.Status` (4: 1 Planning, 2 Active, 3 Completed, 4 Suspended), `Event.Sponsors` (25), `Event.EventSponsors` (0), `EMS.PhotoGallery` (78; 74 not-deleted rows of Donor events) | | replaced by `Donor.Event` (013); the stored status codes are the `EMS.Status` ones |
| Dead (0 rows, no writer in `LEG` or the database) | `Donor.SharedEventsDetails` (SharedId IDENTITY NN, SharedBy NN, SocialMediaType NN, EventId NN, SharedOn datetime NN, Message varchar(250); PK), `Donor.Ref_SharedEvents` (SharedId, GroupId, BusinessId, Email varchar(50); heap), `Donor.ShareShareTreeView` (as EventShareTreeView without Level; heap) | | leave |
| Not Donor | `dbo.EventSharedDetails` (12; EventSharedId IDENTITY NN, EventID NN, SharedBy NN, SharedType, SharedTo varchar(max), ContentMessage varchar(max), IsSentMail bit NN, SentDateTime; PK; written by `Volunteer.MailSendUpdate`, 2024-01-19..2024-03-23), `Volunteer.VolunteersDetails_Ref` (127, read for IsShowVolunteer) | | Volunteer: ignored |
| Other database | `optionccom.dbo.Organization_BASE` (read by `Donor.GetExploreEventDetails`) | | not to be used |

**Data facts** (2026-11-17): see 1.2 (events), 1.4 (group shares), 1.7 (settings), 1.10 (referral record).

---

## 3. Defects and security holes

| # | Finding (evidence) |
|---|---|
| 1 | Share-link "encryption" is not protection: AES with key and IV derived from a passphrase constant in the source (`EncryptionHelper.cs` 17) and a fixed salt (180), so the output is deterministic; no MAC, no expiry, no link id; fields encrypted one by one can be mixed between links; decryption errors become 0 silently (240). Anyone with the source can forge a link for any sharer, event or organisation (D-A.12) |
| 2 | Anonymous encryption service and mail relay: `GetEncryptedLink` and `ShareEventsToEmail` (`EndUserController.cs` 465-523, no `[Authorize]`, any verb) encrypt any posted `sharedby`, `EventId`, `organizationid` and mail any list of addresses with unencoded HTML from the request; only the last send's result is returned (D-A.6 removed the relay in phase 0) |
| 3 | Anonymous `save-eventshare-treeview` (`AuthenticationController.cs` 92-125, controller without `[Authorize]`): any caller writes a referral row and a `Donor.Ref_DonorDetails` membership row in the event's organisation for any e-mail, with any sharer |
| 4 | The referral and the sign-up trust the browser: `SharedBy`, `SharedOrgId`, `SharedEventId`, `Sharedthrough`, `RoleId` are posted by the page to `donor-registration` (`Index.cshtml` 1114-1131); the sharer of a link is whatever the link (or the page) says |
| 5 | Existing users cannot use a share link: "This Email User Exists with EcoSystem" and back to the sign-in (`Index.cshtml` 878-884); no referral row and no membership for them. The only path that handled them (`#donorRegister` -> `validate-user-email` -> `save-eventshare-treeview`) is never opened (765) |
| 6 | Landing on the shared event after sign-in never happens: the sign-in reply has no `SharedEventId` / `SharedGroupId` column (`dbo.UserAuthentication` final SELECT), so `IsDirectlanding` is set only by `SurveyId` (`Index.cshtml` 1497-1501, `LoginController.cs` 424-428) |
| 7 | Referral level: `SELECT level FROM EventShareTreeView WHERE SharedTo = @SharedBy` is not limited to the event and raises error 512 when the sharer has several rows (1 such sharer in the data) (`DonorRegister`, `SaveEventShareTreeView`); group-invite sign-ups write rows with EventId 0 (13), VMS sign-ups `SharedTo = 0` (19); no unique key (one duplicate triple); 7 rows for events not in `Donor.Event`, 5 for unknown users |
| 8 | `SharedOn` is a culture-formatted date text (`EndUserController.cs` 478, 515): 22 rows have SharedOn after HitOn, all with day <= 12; 25 rows NULL |
| 9 | Every id comes from the browser on the JWT routes: `DonorId` (`GetEventInformation`, `GetGroupsByEvent`, `SaveSharedEventsViaGroup`, `GetSharedEventsByGroup`, `get-invited-event-donors`, `get-invited-tree`, `AddWishList`), `OrganizationId` / `OrgId` (`GetEventListByAdmin`, `get-upcoming-event-details`, `GetAllevents`, `SaveEventFundstatus`, `get-event-donors`, `get-donation-treeview`), `EventId` (`get-explore-event-details`, `get-giving-tree`, which ignores `OrganizationId`, `DMS_ReportController.cs` 160-161): any signed-in user reads any organisation's events, settings and trees and writes another organisation's settings and group shares |
| 10 | State changes through GET: `SaveSharedEventsViaGroup`, `SaveEventFundstatus`, `AddWishList`, `GetEncryptedLink` / `ShareEventsToEmail`; `GetGroupsByEvent` reads through the save procedure (`SaveSharedEventsViaGroup` ActionId 1) |
| 11 | Writes inside reads: `EMS.AutoEventCompleted` runs in `GetEventInformation` and `GetEventDetailsByDonorAdmin`; `GetEventInfo` sets `IsDMSAccess = 1` when a user id is given (phase-2 defect 14) |
| 12 | Group share: the picker hides only the caller's own earlier shares, the save refuses a group already shared by anyone (`SaveSharedEventsViaGroup` 1 vs 2); no membership, event-organisation or status check on save (12 of 14 rows are by sharers not joined today); `GroupIds` null -> NullReference outside the try (`DMS_EventsController.cs` 160-166); the description is required by the script but has no field in the modal |
| 13 | Shared Events tab and event details ignore deleted and non-fund-raising events (`GetSharedEventsByGroup`, `GetExploreEventDetails`); `SharedEvent_GroupId` on the details Donate link is replaced by explore-event.js 123 whenever the organisation can take payments, so the shared-group join of `SaveDonationDetails` is not reached from this page (phase 3 dropped the join, Q15) |
| 14 | Donor events list: organisations taken from Ref rows not accepted (the `Isaccepted` test is commented out, `GetEventInformation`); events of an organisation whose events are all Completed or Suspended are hidden because its heading needs a status 1 or 2 event (T1) while T0 has every status |
| 15 | Event details: organisation name read from another database (`optionccom.dbo.Organization_BASE`); status label from `Event.EventStatus` while the stored codes are `EMS.Status` (3 Completed shows "Suspended", 2 Active shows "Published", 4 Suspended shows "Closed"); `IsShow` returned without `ISNULL`, so Raised is hidden on the details of the 64 events without a settings row while the cards show it; hard-coded "Invited By: clement / Helpers / 03/25/2020" block (`Event_Details.cshtml` 154-163); Keynote Speaker never filled; DonorCount counts a donor twice when he gave online and in hand |
| 16 | Admin event list: with a status other than All and an empty date no row is returned (`@DefaultStartDate` / `@DefaultEndDate` set only in the All branch); default range over deleted events too; the date filter keeps only events lying inside the range; Raised leaves out gifts (one more "raised" formula, phase-2 defect 18); DonorCount double counts; IsKind counts deactivated items; date-time text formatted twice differently (with and without the AM / PM space fix) |
| 17 | Upcoming events: deleted events listed (no `IsDeleted` test); a different status rule from the Admin dashboard's list (`NOT IN (3,4,6,7)` vs `IN (1,2)`); `GetUpcomingEventList()()` TypeError; not null-safe API; stray space in the View link |
| 18 | Event Settings: the insert path stores `IsShow` only, so a new row gets `IsEventSurvey 0` (Default) whatever was chosen; lists positional (an event and its switches matched by position only); no check that the event is of the organisation; no transaction; `Isdeleted` never used; no unique (OrgId, EventId) |
| 19 | Invited Tree: referral rows not limited to the event (`GetInvitedTreeView`); joined to `Donor.Donations` without status filter and without DISTINCT (one node per donation row); the tree appears only when an invitee has a donation row; event list includes deleted events (`GetInvitedTreeEvents`) |
| 20 | Both tree builders: JSON assembled by string concatenation with names and HTML (`'<b>Raised Amount:</b>$'`) unescaped, so an apostrophe gives an empty chart; the sixth loop filters on the fifth level's parent and repeats nodes (`DMS_MyActivitiesController.cs` 565, `DMS_ReportController.cs` 232); `TotalAmount` restarts per root (523); `IsthisDonorDonatedOrNot` builds and splits comma lists five times per row |
| 21 | The Giving Tree (`the-giving-tree`): online donations never counted (`d.EventId = @DefalutEventId AND d.EventId = 0`, `GetTreeDonation`); `GetDonorsByOrganization` flag 1 takes the branch without the deleted filter; `TreeDonationOnGroup` drops cash-only rows (cheque test in WHERE); JS reads `Table3[j]` (234); default event = lowest EventId (deleted included); linked only from the dead menu |
| 22 | `event-share` page: Invite does nothing, delete does not delete, no link to the page (1.8) |
| 23 | HTML built by string concatenation with unescaped names, descriptions and group names (events.js 68-172, including names inside `onclick` quotes, 161; group-add.js 676-681; UpcomingEvents 87-93; EventSetting 186-212; GivingTree 168-249): stored script and broken buttons for a name with a quote |
| 24 | `Donor.CheckDonorExistWithEmails` (repository `DMS_IEventRepository.cs` 179-...): any ActionId other than 1 sets the password of the given e-mail to a fixed literal; no caller (the route `checkexists-donor` maps to `dbo.UserPasswordUpdation`, `IDMS_LogInRepository.cs` 323-328; the events.js call is commented out, 257) |
| 25 | Social share reports success 8 s after opening the window, whatever happened; nothing records a share; message texts with typos and mixed case: "Mail sent Falied.", "Updated Failed.", "This event already you have it.", "Sucessfully added you", "In facebook Shared Successfully.", "Event Decription"; titles vary ("Events", "Event Share", "Event Settings", "Validate User") |
| 26 | No server paging anywhere (client DataTables or full card lists); synchronous `async: false` calls (events.js, InvitedTree, NewTreeView, GivingTree) |

---

## 4. Out of scope or dead (with evidence)

| Item | Evidence | Disposition |
|---|---|---|
| Volunteer link on cards, "No of Volunteers Required", `IsShowVolunteer` (`Volunteer.VolunteersDetails_Ref`) | events.js 163-166, explore-event.js 93 | Drop (Volunteer ignored) |
| `IsMobileAppUser` gate of Interested / Share | events.js 159; `mobileapp-user` dropped in phase 0 | Drop the gate |
| Sponsor logos, photo gallery, Keynote Speaker | `Event.EventSponsors` 0 rows for any event; gallery read but not rendered (explore-event.js 78-79); speaker never filled | Drop (EMS-only fields, as phase 2) |
| `GetEventdetails` demo data | `EndUserController.cs` 333-365 (hard-coded rows, no caller) | Drop |
| Share button on event details | commented out (`Event_Details.cshtml` 194-195) | Share lives on the card, as legacy (Q7) |
| Organization multi-select in Share via Group | hidden, never filled (`Event.cshtml` 398-406) | Drop |
| `GetSharedEventsByGroup` ActionId 2 (share history) | link commented out (group-add.js 680) | Drop |
| `save-eventshare-treeview`, `#donorRegister` modal, `validate-user-email` path | modal never opened (`Index.cshtml` 765) | Source of the referral rule only |
| `checkexists-donor` from events.js, `Donor.CheckDonorExistWithEmails` | call commented out (257); no caller | Drop |
| `the-giving-tree` and its procedures `Donor.GetTreeDonation`, `Donor.TreeDonationOnGroup`, `Donor.GetDonorsByOrganization` | linked only from the dead `_LayoutDMSMenu.cshtml` (95); live menu links `new-tree-view` (`_LayoutMenu.cshtml` 163) | Drop (Q10) |
| `BindTreeView1` (bootstrap-treeview) | `GivingTree.cshtml` 281-375, not called | Drop |
| `Donor.SharedEventsDetails`, `Donor.Ref_SharedEvents`, `Donor.ShareShareTreeView` | 0 rows, no writer | Leave |
| `dbo.EventSharedDetails`, `Volunteer.MailSendUpdate` | Volunteer | Not Donor |
| `exceptionhandle` | diagnostic call of UpcomingEvents (113) | Drop |
| Survey use of the per-event switch, `Survey.SurveySetting` | `FetchDonorSurveyQuestions`, `GetSurveyQuestionDetails`, `GetEventInfo` 0 | Phase 5 (Q6) |
| Donor dashboard "Invitation for events", Admin dashboard upcoming / immediate / exceed lists | `FetchDonorDashboardDetails`, `GetAdminDashboardDetails` | Phase 7 |
| `IsShared` details block | no caller passes `IsShared`; values hard-coded | Rebuild with real values or drop (Q12) |

---

## 5. Questions the legacy cannot answer

Each question has a recommended answer. Mail is off: an e-mail share builds the message and logs that it would send (phase 0 pattern).

1. **What is the share link?** The legacy "encryption" is a deterministic AES of each id with a passphrase kept in the source, without integrity or expiry, and an anonymous service encrypts any ids (defects 1 to 3). *Recommended:* an opaque random token (at least 32 bytes from a cryptographic generator, Base64Url), created only by an authenticated API call, stored as its SHA-256 hash in a Donor table with the sharer (the token's user), the event, the event's organisation, the channel (1 Facebook, 2 Twitter, 3 Email, 4 Group, legacy codes), the recipient e-mail for an e-mail share, and the creation time. The link is `{DonorAppUrl}/share/{token}`: no id is readable or changeable by the client; the server resolves everything. No fixed expiry (the legacy had none), but the token stops working when the event is deleted or no longer fund-raising, or the sharer's membership in the organisation is removed. A signed self-contained token (HMAC) is not recommended because it cannot be revoked or counted.
2. **What happens when the link is opened?** *Recommended:* the anonymous `/share/{token}` page shows only the event name and the organisation name, with Sign In and Sign Up (the requested path is kept, `RequireAuth` `state.from`). After sign-in or sign-up the app calls one authenticated "accept" endpoint: the referral row is written (1.1 rule, now also for existing users: fixes defects 5 and 6), and when the caller is not a member of the event's organisation a pending invitation is created (`Donor.Ref_DonorDetails` `Isaccepted 0`, `InvitedBy` = the sharer, role 3), which the donor accepts on Organization Details (phase 1 `usp_Membership_Manage` 2): joining goes through the invitation flow, never through a donation (owner, phase 3). A sign-up started from the link is preselected with the event's organisation and joins it, as the legacy sign-up with `SharedOrgId` and phase 0 sign-up do. The event details page opens next; Donate and Interested appear once the organisation is joined.
3. **How is the referral tree stored and how deep does it go?** The legacy stores one row per referral in `Donor.EventShareTreeView` with a `Level` taken from any row of the sharer (error 512 when there are several), 2 for the first receivers (the root sharer has no row), written only for new users; the screens draw at most five donor levels; the data reaches 3. *Recommended:* keep the legacy table and its 69 rows; one row per (event, receiver) (the first referral wins; a unique filtered index on EventId > 0), written by the accept endpoint of Q2 with the token's channel; `Level` computed from the sharer's row **in the same event** (none -> 2, as legacy); trees read in SQL with a recursive query capped at 5 levels below the root (the legacy display depth), the JSON made by the serializer; legacy rows with EventId 0, SharedTo 0 or unknown users are ignored by the reads.
4. **What does social sharing do?** The legacy opens the Facebook sharer or Twitter intent page with the link; nothing is recorded and a success toast appears after 8 s. *Recommended:* the same: the API creates a token for channel 1 or 2 and answers the link; the browser opens `https://www.facebook.com/sharer/sharer.php?u=` or `https://twitter.com/intent/tweet?url=` with it (no provider API, no secret); the toast shows the API's message for the link creation, not a guessed share result. Social and e-mail sharing are offered only when the event has `IsGlobalShare = 1`, group sharing always (legacy `IsGlobalShareEvent`).
5. **E-mail sharing limits and text while mail is off.** The legacy takes up to 100 characters of comma-separated addresses and 100 characters of content, both required. *Recommended:* 1 to 10 distinct valid addresses and content of 1 to 100 characters (legacy length), checked on the server; one token per address (channel 3); the message (event name, description, "Referred By" = the caller's name, content, link) is built with encoded text; while mail is off the service logs that it would send (count and user id, no addresses in the log) and answers a catalogue message that says the mail was not sent.
6. **Which Event Settings switches depend on phase 5?** "Show Raised Amount" (`IsShow`) is used by phase 4 (cards, details) and the Make Donation header. "Event Survey / Default Survey" (`IsEventSurvey`) is read only by the survey procedures and the post-donation survey: phase 5; the organisation-level `Survey.SurveySetting` is the phase-5 Survey Settings page. *Recommended:* build both switches in phase 4 on the legacy table `Donor.EventFundRaisingStatus` (one row per event of the token's organisation, insert and update both columns, one statement per save from a typed list; missing row = Show and Default, as the legacy reads it), and let phase 5 read `IsEventSurvey`; the switch has no visible effect until phase 5.
7. **Which events does a donor see, and with which actions?** The legacy takes every non-deleted Ref row (accepted or not) and shows every status, but hides organisations without a Planning or Active event (defect 14). *Recommended:* the fund-raising, not-deleted events of the caller's accepted, not-deleted, subscribed memberships whose licence is active, grouped by organisation, paged and searched on the server, default filter shown status Planning + Active with Completed available by filter (Suspended never shown); card actions View, Donate (when phase 3's `CanPay` allows), Interested (`Wishlist/Add`), Share. Raised and the percentage only when `IsShow` = 1 (missing row = show).
8. **Upcoming events: which rule?** Two legacy rules exist (defect 17). *Recommended:* fund-raising, not-deleted events of the token's organisation with start date after today and shown status Planning or Active (the Admin dashboard rule), by start date, paged; Goal and Raised with the one counting rule (`Donor.fn_OrganizationDonation`).
9. **Admin event list: extend the phase-2 list or a second page?** *Recommended:* extend the phase-2 Event Details list (`/events`, Admin) with Raised (the one counting rule, gifts at their estimate, instead of the legacy formula without gifts), Donor Count (distinct donors), In Kind Gifts (active items) and Posted On; keep its start-date filter (the legacy "inside the range" filter is a defect of the empty-date branch, defect 16); the event name opens the event details in read-only Admin mode (no Donate, no wishlist), as legacy `Isfromadmin`. Serve the Donor menu path `/events` (306) with the donor page by role, since both menus use `/events`.
10. **Which Admin tree is built?** The live menu links only `new-tree-view` ("Giving Tree"); `the-giving-tree` is linked from the dead menu and never counts online donations (defect 21). *Recommended:* build only the Giving Tree (`/giving-tree`, menu 221): event picker (the organisation's fund-raising events, not deleted), the event's referral forest with each donor's counted amount and the event total, branches kept when the node or a descendant gave (legacy `IsthisDonorDonatedOrNot`), donors without a referral as roots, 5 levels; drop `the-giving-tree` and its group text view (group totals belong to the phase-6 event-donation report). Invited Tree (Donor, `/invited-tree`): the caller as root and his referrals of the chosen event down to 5 levels, every invitee shown with his counted amount (0 when none), events = fund-raising, not-deleted events of the caller's organisations.
11. **Group sharing rules.** *Recommended:* follow the legacy one share per (event, group) with the answer listing shared and already-shared groups; the caller must be a joined member of every chosen group and the event must be fund-raising, not deleted, of the caller's organisation and of the group's organisation (all 14 legacy rows satisfy this); description optional, at most 500 characters (the column; the legacy modal has no field for it); the picker lists the caller's joined groups that do not have the event yet. Members see it on Group Details "Shared Events" (joined, subscribed members, legacy) with Group Name, Event Name, Event Description, Shared By; opening it by a member who is not in the event's organisation follows Q2 (invitation), not a donation.
12. **Event details page content.** *Recommended:* event name, Posted By (organisation name from `dbo.Organizations`), dates and times, location, shown status (the `EMS.Status` labels, defect 15), description, images, Goal and (when shown) Raised and percentage, No of Donors Donated (distinct donors, counted rule); the "Invited By / Invited Group Name / Invited Date" block shown with the real values (the caller's referral row of the event and the group share) when they exist, else hidden; buttons Donate (`/donation`, `{ eventId }`), Add to Wishlist (hidden when opened from My Wishlist), Share, Cancel back to the caller page. My Wishlist gets its View link.
13. **Event images for donors.** *Recommended:* a donor-side image read that serves an image only for an event the caller may see (the Q7 rule), with the same file rules as phase 2; the share landing page of Q2 shows no image (no event data before sign-in beyond the two names).
14. **`event-share` Admin "Invite Donors" page (prototype).** *Recommended:* build it as an Admin action of an event row (no menu): a list of e-mail addresses (Add Member, remove, no duplicates) -> the e-mail share of Q5 with the Admin as sharer (channel 3), mail off as above. Drop it only if the owner prefers (the legacy page never worked and had no link).

---

## 6. Coverage list

### 6.1 API routes in scope (legacy -> phase-4 disposition)
```
GetEventInformation               DMS_Events.GetEventInformation (GET)            Donor.GetEventInformation (1) + EMS.AutoEventCompleted       build (donor events list, Q7)
get-explore-event-details         DMS_Events.GetExploreEventDetails (GET)         Donor.GetExploreEventDetails                                   build (event details, Q12)
AddWishList                       DMS_Events.AddWishList (GET)                    Donor.SaveWishList                                             built in phase 3 (Wishlist/Add); link only
GetGroupsByEvent                  DMS_Events.GetGroupsByEvent (GET)               Donor.SaveSharedEventsViaGroup (1)                             build (group picker, Q11)
SaveSharedEventsViaGroup          DMS_Events.SaveSharedEventsViaGroup (GET)       Donor.SaveSharedEventsViaGroup (2)                             build (POST, Q11)
GetSharedEventsByGroup            DMS_MyProfile.GetSharedEventsByGroup            Donor.GetSharedEventsByGroup (1; 2 history dropped)           build (Group Details tab)
GetEventListByAdmin               DMS_Events.GetEventListByAdmin (GET)            Donor.GetEventDetailsByDonorAdmin + EMS.AutoEventCompleted     extend phase-2 list (Q9)
get-upcoming-event-details        DMS_Events.GetUpcomingEventDetails (GET)        Donor.GetUpComingEventDetails                                  build (Q8)
GetAllevents                      DMS_Events.GetAllevents (GET)                   Donor.GetEventInfo (2)                                         build (Event Settings)
SaveEventFundstatus               DMS_Events.SaveEventFundstatus (GET)            Donor.UpdateEventFundStatus (3)                                build (PUT, Q6)
get-invited-event-donors          DMS_MyActivities.GetInvitedEventDonors (GET)    Donor.GetInvitedTreeEvents                                     build (Invited Tree events)
get-invited-tree                  DMS_MyActivities.GetInvitedTree (GET)           Donor.GetInvitedTreeView + string JSON                         build (Q3, Q10)
get-event-donors                  DMS_Report.GetEventDonors (GET)                 Donor.GetEventDOnors                                           build (Giving Tree event picker)
get-giving-tree                   DMS_Report.GetGivingTree (GET)                  Donor.GetGivingTree (+ IsthisDonorDonatedOrNot) + string JSON  build (Q10)
get-donation-treeview             DMS_Report.GetDonaionTreeView (GET)             Donor.GetTreeDonation / Donor.TreeDonationOnGroup              drop (the-giving-tree, Q10)
save-eventshare-treeview          Authentication.SaveEventShareTreeView (POST, anonymous)   Donor.SaveEventShareTreeView                         replace by the token accept endpoint (Q2, Q3)
donor-registration                Authentication.DonorRegistration (POST, anonymous)        Donor.DonorRegister (referral part)                  built in phase 0 (sign-up); referral part via Q2
validate-user-email               Authentication.ValidateUserViaEmail (POST, anonymous)     dbo.ValidateUserViaEmail                             phase 0 (join by e-mail); dead modal here
checkexists-donor                 Authentication.CheckDonorExistWithEmails (GET, anonymous) dbo.UserPasswordUpdation                             phase 0; events.js call commented out: drop
DonorManagement/EndUser/GetEncryptedLink     MVC (any verb, anonymous)            EncryptionHelper.EDV_EncryptValue                              replace by token create (Q1, Q4)
DonorManagement/EndUser/ShareEventsToEmail   MVC (any verb, anonymous)            MailService.SendMail per address                               replace by e-mail share, mail off (Q5)
exceptionhandle                   DMS_LogIn (diagnostic, from UpcomingEvents)     -                                                              drop
External: https://www.facebook.com/sharer/sharer.php?u=, https://twitter.com/intent/tweet?url=                                                   browser only (Q4)
Phase 3 (built): get-event-info, GetDetailsforDonation, save-donation-details (Donate target); Phase 5: fetch-admin-survey (post-donation survey)
Phase 7: donor-dashboard-details (event invitations), admin-dashboard-details (upcoming events)
```
Count: 22 legacy routes (15 JWT API, 4 anonymous API, 2 anonymous MVC actions, 1 diagnostic), 2 external share pages.

### 6.2 MVC page routes in scope
```
event (Event: donor event cards, share panel)                         (Donor)  build
event-info (Event_Details: details, Donate, Add to Wishlist)          (Donor, Admin read-only)  build
Login/Index?Sharedthrough&SharedOn&SharedBy&SharedEventId&SharedOrgId&IsDMSAccess (share-link landing)   (anonymous)  replace by /share/{token} (Q1, Q2)
event-list (EventList)                                                (Admin)  extend phase-2 /events (Q9)
upcoming-events (UpcomingEvents)                                      (Admin)  build (Q8)
eventsetting (EventSetting)                                           (Admin)  build
event-share (EventShare, prototype)                                   (Admin)  build as event action (Q14)
invited-tree (InvitedTree)                                            (Donor)  build
new-tree-view (NewTreeView, "Giving Tree")                            (Admin)  build at /giving-tree
the-giving-tree (GivingTree)                                          (Admin)  drop (Q10)
group-list "Shared Events" tab (GroupList)                            (Donor)  extend phase-1 Group Details
addtowishlist "View" link (AddtoWishlist)                             (Donor)  extend phase-3 My Wishlist
```

### 6.3 Legacy procedures, views and functions in scope
```
Donor.GetEventInformation                (ActionId 1)
Donor.GetExploreEventDetails
Donor.SaveWishList                       (built in phase 3)
Donor.SaveSharedEventsViaGroup           (ActionId 1 picker, 2 save)
Donor.GetSharedEventsByGroup             (ActionId 1; 2 dropped)
Donor.GetEventDetailsByDonorAdmin
Donor.GetUpComingEventDetails
Donor.GetEventInfo                       (ActionId 2 here; 0, 1 phase 3)
Donor.UpdateEventFundStatus              (ActionId 3)
Donor.SaveEventShareTreeView             (no reachable caller)
Donor.DonorRegister                      (referral part; built as sign-up in phase 0)
dbo.ValidateUserViaEmail                 (phase 0)
Donor.GetInvitedTreeEvents
Donor.GetInvitedTreeView
Donor.GetEventDOnors
Donor.GetGivingTree
Donor.GetTreeDonation, Donor.TreeDonationOnGroup, Donor.GetDonorsByOrganization   (the-giving-tree: dropped)
Helper procedures: EMS.AutoEventCompleted (write inside reads), dbo.System_PopString (CSV pop)
Functions: Donor.EventDonationAmount, Donor.IsthisDonorDonatedOrNot, dbo.Splitstring
Views: Donor.EventFundedDonations (read in phase 2), dbo.UserOrganizationsAndAccess
Other readers of the phase-4 tables: Donor.FetchDonorSurveyQuestions, Donor.GetSurveyQuestionDetails (phase 5); Donor.FetchDonorDashboardDetails,
                                     Donor.GetAdminDashboardDetails (phase 7); Donor.SaveDonationDetails (phase 3, EventsSharedViaGroup join dropped)
No caller: Donor.CheckDonorExistWithEmails
Not Donor: Volunteer.MailSendUpdate (dbo.EventSharedDetails)
```
Count: 19 procedures read for phase 4 (1 built in phase 3, 2 in phase 0, 3 dropped), 2 helper procedures, 3 functions, 2 views; 5 other readers in phases 3, 5, 7; 1 procedure without a caller.

### 6.4 Tables touched
```
Write:      Donor.EventShareTreeView (69), Donor.EventsSharedViaGroup (14), Donor.EventFundRaisingStatus (8),
            Donor.Ref_DonorDetails (566; SaveEventShareTreeView, DonorRegister, ValidateUserViaEmail),
            dbo.UserDetails share columns (575 rows; DonorRegister), Donor.MyWishlist (43; phase 3),
            Event.Events.Status (72; EMS.AutoEventCompleted)
Read:       Donor.Event (72) / EventItem (43) / EventImage (0) (013), Donor.Donations (664), Donor.InKindOrCashInHand (81) + Ref_InHandCashDetails (46),
            Ref_InHandChequeDetails (15), Ref_InKindOrGiftDetails (27), Donor.GroupsDetails (24), Donor.DonorGroupMembers (59), dbo.Organizations (105),
            dbo.MattMoneyDetails (86), Survey.SurveySetting (1), Event.Events / Event.InKindRequests (43) / Event.EventStatus (7) / EMS.Status (4) /
            Event.Sponsors (25) / Event.EventSponsors (0) / EMS.PhotoGallery (78) (legacy readers; replaced by 013)
Not Donor:  dbo.EventSharedDetails (12), Volunteer.VolunteersDetails_Ref (127)
Dead:       Donor.SharedEventsDetails, Donor.Ref_SharedEvents, Donor.ShareShareTreeView (0 rows each)
Other DB:   optionccom.dbo.Organization_BASE (read by Donor.GetExploreEventDetails; not to be used)
```

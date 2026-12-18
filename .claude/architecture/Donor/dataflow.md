# Donor Service - Data flow

> **Scope:** the data flow of the Donor service (API port 5086, gateway prefix `/donor`; frontend `Source/Frontend/donor`, dev port 5186): which page writes which data, through which endpoint, procedure and table, and which dashboards, reports, payments or other services reflect it. Written 2026-12-17 from the code (frontend `Source/Frontend/donor/src/modules/*`, backend `Source/Backend/src/Services/Donor/*` and `Source/Backend/src/Shared/Common/EDCommon`, scripts `Source/Database/Optionccom_ed/*`) and the service notes `objects.md` / `endpoints.md`; the source is the truth, anything not proven in a file is marked **unverified**. Companion notes: `backend.md`, `database.md`, `frontend.md`, `pages.md`, `endpoints.md`, `objects.md`, `features.md`, `tests.md`. Read it to answer "if I add or change X, which page do I use and who shows it".

## 1. How to read this note

### 1.1 Legend

| Mark | Meaning |
|---|---|
| `route` | frontend route of `Source/Frontend/donor` (menu rows from `Donor.Menu_List` per role) |
| `Ctl/Action` | API route `api/v1/{Controller}/{Action}` of the Donor API |
| `SP#n` | stored procedure and `@ActionId` (a `DefaultNumber` member, 1, 2, 3 ... no gap) |
| `T:` | table. Every Donor table is in the database **`optionccom_ed`** (the legacy Donor + Event database; scripts in `Source/Database/Optionccom_ed`, own numbering `001` to `081`, README there). Legacy table names are kept (plural, `Ref_` prefix) |
| tenant | the organisation (`dbo.Organizations.OrganizationId`) of the token; every Donor procedure takes `@OrgId` / `@UserId` from the token, never from the request |
| **reflects** | a page, report or service that READS the data (nothing is copied) |
| **unverified** | not proven in a file during this pass |

The write path of every page: page -> `services/*Service.ts` -> `hooks/use*.ts` (TanStack mutation) -> `httpClient` -> controller (one return line) -> service (the only try/catch, `ResultArgs`) -> repository (Dapper through `IEdDapperHandler`) -> procedure. The shared `queryClient` caches 30 s without refetch on focus (`app/config/queryClient.ts`); each module invalidates its own keys (giving invalidates `['commitments']` and `['payment-methods']`, wishlist invalidates `['giving']`). A report opened before a write shows the change after 30 s on the next mount or after a reload.

### 1.2 Roles and menu (`Donor.Menu_List`, scripts `003`, `008`, `045`, `046`, `066`, `073`, `077`, `078`)

| Role | Id | Pages |
|---|---|---|
| Admin | 2 | Dashboard, Donor Details `/donors` (`donors/add`, `donors/edit`, `donors/import`), Charitable Donation `/charitable-organization-donation`, Event Details `/event-details` and `/events` (`events/edit`), Donation Details `/donations` (`donations/donor`), In Hand `/in-hand`, Event Settings `/event-settings`, Pledges `/pledges` (`pledges/confirm`), Feedback `/feedback`, Survey Details `/surveys` (`survey-editor`, `default-survey`, `survey-settings`), Reports: `/donor-report`, `/top-donor-list`, `/individual-donation-report`, `/family-donation-report`, `/group-details-report`, `/event-donation-summary`, `/organization-donation-summary`, `/failed-donation`, `/survey-report`, `/giving-tree` |
| Donor | 3 | Dashboard, `/profile`, `/groups` (`groups/add`, `groups/edit`), `/organization`, `/subscription`, `/events` and `/upcoming-events`, `/donation` (Make Donation), `/my-giving`, `/my-commitments` (`my-commitments/pledge`), `/wishlist`, `/payment-methods`, `/invited-tree`, `/feedback`, `/surveys` (`survey-answers`, `survey-response`), `/failed-donation` |
| public | - | `/login`, `/sign-up`, `/forgot-password`, `/reset-password`, `/sso/authorization`, `/share/:token` (event share landing), `/survey/:token` (survey link) |

SuperAdmin (role 1) was retired on 2026-11-30 (`070_Donor_RetireSuperAdmin.sql`): platform administration of organisations is the Acutis portal. One person can be Admin in one organisation and Donor in another (`Donor.fn_UserMembership`, `005_Donor_Authentication.sql`).

## 2. Core entities, owners and who reflects them

| Entity | Tables | The ONE write page | Endpoint -> procedure | Reflected by (read only) |
|---|---|---|---|---|
| Organisation, licence, Donor access | `dbo.Organizations` (`IsDMSAccess`, `DMSStartDate`, `DMSEndDate`), `dbo.OrganizationCfr` (`IsDonorEnabled`) | NOT in Donor: Acutis Organizations (`../ParishAcutis/dataflow.md` PA-7, PA-8) | - | sign-in and menu (`Donor.fn_UserMembership`); the licence days left on the Admin dashboard |
| Organisation payment keys | `dbo.OrganizationPayment` (OrgKey, AppKey encrypted, `IsCardEnabled`, `IsAchEnabled`), mirrored to `dbo.MattMoneyDetails` | NOT in Donor: Acutis Organizations > Payment (PA-10; `071_dbo_OrganizationPayment.sql`; `Donor.PaymentOrganization` was dropped) | `dbo.usp_OrganizationPayment_Manage` 1 is the only action Donor runs | whether a donor "can pay" (Make Donation, wishlist Pay, subscription); every charge |
| Person (donor / Admin user) | `dbo.UserDetails`, `Donor.Ref_DonorDetails` (membership of an organisation), `dbo.Ref_RelationType` look-ups | Donor Details `/donors` (Admin) | `Donor/Create|Update|Delete|ChangeRole|ChangeStatus|SetPassword|UploadPhoto` -> `Donor.usp_Donor_Manage` (1 create, 2 update, 3 delete, 6 change role, 11 photo, 12 set password, 14 change status) | donor lists, group members, In Hand donor picker, every donor report, sign-in |
| Bulk donor import | the same two tables, `Donor.DonorImportRow` type | Donor Import `/donors/import` | `DonorImport/GetTemplate|Validate|Commit|GetRevertList|Revert` -> `Donor.usp_DonorImport_Manage` (1 validate, 2 commit, 3 revert list, 4 revert) | the Admin donor list; Revert removes only what the import created |
| Public sign-up | the same two tables | `/sign-up` | `Registration/GetOrganizations|CheckEmail|SignUp` -> `Donor.usp_Registration_Manage` (1, 2, 3; role always Donor) | the Admin donor list; the sign-in of that person |
| My profile | `dbo.UserDetails` (+ family / contact fields), `Donor.Ref_*` relations | `/profile` | `Profile/Get|Update|UploadPhoto` -> `Donor.usp_Profile_Manage` (4, 2, 6) | Donor details (Admin), Family Donation report |
| Groups and invitations | `Donor.GroupsDetails`, `Donor.DonorGroupMembers`, `Donor.Ref_NewGroupMemberDetails`, types `GroupMemberList` / `GroupMemberUpdateList` | `/groups` (Donor) | `Group/*` -> `Donor.usp_Group_Manage` (1 create, 2 update, 3 delete, 7 invite, 8 update members, 9 respond, 10 exit, 11 remove member, 13 delete pending, 14 mark read) | Make Donation "Pay As" group, My Giving (group donations), Group Details report, the dashboard notifications |
| Membership / subscription to an organisation | `Donor.Ref_DonorDetails` (accepted, subscribed, referrer) | `/organization`, `/subscription` | `Membership/Respond` -> `Donor.usp_Membership_Manage` 2; `Subscription/SetOrganization|SetGroup` -> `Donor.usp_Subscription_Manage` (4, 5) | the Admin donor list, which organisations a donor can give to, `PaidAmount` per organisation |
| Donation purpose (category) | `Donor.OrgDonationPurposeCategory` (`IsActive`, legacy `IsDeleted` = Status; a global row) | Charitable Donation `/charitable-organization-donation` (Admin) | `Category/Create|Update|ChangeStatus|Delete` -> `Donor.usp_Category_Manage` (1 to 7; 072, 076) | Make Donation purpose list, In Hand, Organization Donation Summary |
| Fund-raising event | `Donor.Event`, `Donor.EventItem` (in-kind needs), `Donor.EventImage` (max 5) | Event Details `/events` (Admin) | `Event/Create|Update|Delete|UploadImage|DeleteImage` -> `Donor.usp_Event_Manage` (1, 2, 3, 6, 7; list 5) | donor `/events`, wishlist, Make Donation target, pledges, surveys, share, feedback event picker, Event Donation Summary |
| Event display setting | `Donor.EventFundRaisingStatus` (`IsShow` raised amount, `IsEventSurvey`) | Event Settings `/event-settings` | `EventSetting/SaveSettings` -> `Donor.usp_EventDonor_Manage` 6 (4, 5 read) | whether the donor event page shows the raised amount and the event survey |
| Online donation | `Donor.Donations` (`PaymentStatusId`, `ProviderReference`, `PaymentMethodId`, `FailedReason`, recurring columns), `dbo.RecurringTransactions`, `Donor.Prayers`, `Donor.PaymentStatus`, `Donor.PaymentCallback` | Make Donation `/donation` (Donor), wishlist Pay | `Giving/SaveDonation|UpdateSchedule|StopSchedule` -> `Donor.usp_Giving_Manage` (1 create, 2 update schedule, 3 stop, 4 form, 5 schedule for edit, 6 single list, 7 recurring list, 8 failed list); result applied by `Donor.usp_Payment_Manage` (1 apply, 2 webhook, 3 claim due, 4 find by reference) | My Giving, Admin Donation Details, dashboards, all reports, event raised amount, Failed Donation |
| In-hand donation | `Donor.InKindOrCashInHand` (header), `Donor.Ref_InHandCashDetails`, `Donor.Ref_InHandChequeDetails` (`IsChequeStatus` 0 Submitted, 1 Approved, 2 Rejected), `Donor.Ref_InKindOrGiftDetails` | In Hand `/in-hand` (Admin) | `InHand/Create` -> `Donor.usp_InHand_Manage` (1 form data, 2 group members / event items, 3 create); `Donation/SetChequeStatus` -> `Donor.usp_Donation_Manage` 1 | same reports through `Donor.fn_OrganizationDonation` |
| Pledge (item) | `Donor.Commitments` (item pledges, partial receipt leaves the rest open) | donor `/my-commitments/pledge` (`Commitment/SavePledges`) | `Donor.usp_Commitment_Manage` (1 save, 2 event picker, 3 delete own, 4 form, 5 my list; Admin 6 list, 7 status, 8 confirmation load, 9 confirm) | My Commitments, Admin Pledges, dashboard commitments; a confirmed receipt becomes an in-hand gift row |
| Pledge (money) | `Donor.Donations` row (status 7 Pending, not paid) + the recurring row | Make Donation with a money pledge | `usp_Giving_Manage` 1 / 2 | My Commitments (unpaid money pledges), Giving schedule |
| Saved payment method | `Donor.PaymentMethod` (token, last 4, `IsPrimary`) | `/payment-methods` | `PaymentMethod/*` -> `Donor.usp_PaymentMethod_Manage` (1 add, 2 set Primary, 3 delete, 4 one for a charge, 5 list, 6 Primary) | every charge, recurring instalments, wishlist Pay (needs a Primary method) |
| Void / refund | `Donor.PaymentRefund` (`IsPending` claim) | Donation Details (Admin) row action | `Payment/Void|Refund` -> `Donor.usp_PaymentRefund_Manage` (1 load, 2 complete, 3 claim) | donation status Cancelled (4) / Reversal (5), reports |
| Wishlist | `Donor.MyWishlist` | `/wishlist` | `Wishlist/Add|Remove|Pay` -> `Donor.usp_Wishlist_Manage` (1 add, 2 remove, 3 list, 4 count) | the wishlist page, event page "in wishlist", header count; Goal / Raised read the event and `fn_OrganizationDonation` |
| Event share | `Donor.EventShareLink` (SHA-256 token hash), `Donor.EventShareTreeView`, `Donor.EventsSharedViaGroup` | event page "Share", Invite Donors | `EventShare/*` -> `Donor.usp_EventShare_Manage` (1 to 6); `Donor.usp_EventTree_Manage` (1 to 4) | `/invited-tree`, `/giving-tree`, the dashboard shared events, `/share/:token` |
| Surveys | `Survey.SurveyDetails`, `Survey.QuestionDetails`, `Survey.DonorAnsweredDetails`, `Survey.SurveySetting`, `Donor.SurveyOption`, `Donor.SurveyAnswerOption`, `Donor.SurveyShareLink` | Survey Details `/surveys` (Admin) | `Survey/*` -> `Donor.usp_Survey_Manage` (1 to 10); `Donor.usp_SurveySetting_Manage` (1, 2); answers `Donor.usp_SurveyAnswer_Manage` (1 to 4); report `Donor.usp_SurveyReport_Manage` (1 to 4) | donor `/surveys`, Survey Report, `/survey/:token` |
| Feedback | `Donor.Feedback` (type 1 Appreciation, 2 Improvement, 3 Positive Notes; one reply) | donor `/feedback`; Admin reply | `Feedback/*` -> `Donor.usp_Feedback_Manage` (1 save ... 8 reply) | Admin Feedback page, donor "my feedback" |
| Dashboards | none (read) | - | `Dashboard/*` -> `Donor.usp_Dashboard_Manage` (1 Donor, 2 Admin, 4 notifications; 3 was Super Admin) | `/dashboard` |
| Reports | none (read) | - | `Donor.usp_DonorReport_Manage`, `usp_DonationReport_Manage`, `usp_FailedDonationReport_Manage`, `usp_GroupReport_Manage`, `usp_SurveyReport_Manage` | the Reports menu |

## 3. Flow chains

### DN-1 Sign-in, role and licence
1. `/login` -> `Authentication/SignIn` -> `Donor.usp_Authentication_GetUser` (four result sets: account, roles held, organisations to choose, menu). Active membership = `Donor.fn_UserMembership(@UserId, @Today)`: role 2 or 3, Donor access flag on (`dbo.Organizations.IsDMSAccess`, membership row) and `DMSStartDate <= today <= DMSEndDate` (`005_Donor_Authentication.sql`).
2. Several organisations or roles: the page asks `SelectOrganization` / `SwitchRole` (role 1 is refused since `070`); a successful sign-in writes `LastLoginDate` and the first `JoinedDate`.
3. The token carries `OrgId`; every later call filters on it. `SessionResult` (`GetSession`) restores the page state after a reload.
4. CFR launch (hub): `/sso/authorization` -> `Authentication/AuthenticateLaunch` -> `CfrLaunchClient` (EDCommon). `CfrLaunchRouter.RecordSignInAsync` writes `dbo.UserDetails.LastAppId` (Donor 2) so the hub sends the person to the app they used last (`CfrLaunch:RedirectToLastApp`; Event 5185, Donor 5186; `dbo.usp_CfrLaunchTransfer_Manage`).
5. Forgot password -> `Authentication/ForgotPassword` -> `Donor.usp_PasswordReset_Manage` 1 -> `PasswordResetService` sends the mail (the ONLY mail of this service, `PasswordReset:ResetUrl`) -> `/reset-password` -> `ResetPassword` -> `usp_PasswordReset_Manage` 3.
6. Logo: the header reads the organisation logo over HTTP from the ParishAcutis anonymous `OrganizationLogo/GetOrganizationLogoImage` (`AcutisLogo:BaseUrl`); Acutis down means no logo, nothing else.

### DN-2 Admin creates a donor
1. `/donors/add` Save -> `Donor/Create` -> `Donor.usp_Donor_Manage` 1: inserts `dbo.UserDetails` (or finds the person by e-mail: "200 joined or restored") and the `Donor.Ref_DonorDetails` membership of the organisation; role 2 (Admin) or 3 (Donor) is required since 2026-12-01 (`074_Donor_DonorDetailsReview.sql`). No mail is sent.
2. `CfrSyncService.SyncSavedUserAsync` is called on `ChangeRole` (`DonorService.cs` line 554); **unverified** whether Create also syncs (grep `SyncSavedUserAsync` shows the role change only).
3. Appears: Admin donor list (date range filter `GetDateRange`), group member pickers, In Hand donor picker, Donor Report, dashboards counts, and the person can sign in (password set by the Admin or by Forgot Password).
4. Bulk: `/donors/import` template (20 headers, Countries sheet) -> Validate -> Commit; `Revert` undoes only that import's new users.
5. Change status (Admin, 2026-12-01) deactivates a donor (an Admin account cannot be deactivated here); delete is refused for a non-donor.

### DN-3 Public sign-up and joining an organisation
1. `/sign-up`: pick the organisation (`Registration/GetOrganizations`), `CheckEmail` (New / Existing / AlreadyMember), then `SignUp` -> `usp_Registration_Manage` 3. Phone number is required (10 digits, `050`). 201 new account, 200 joined.
2. A known person joins another organisation with the same call; Subscription `/subscription` and `/organization` list the memberships; `SetOrganization` turns subscription on or off; `Membership/Respond` accepts or declines an invitation (`usp_Membership_Manage` 2).
3. Appears: the Admin donor list of that organisation (role Donor), the donor's dashboard.

### DN-4 Admin sets up what can be given to
1. Charitable Donation page: Create / Update / ChangeStatus (Active or Inactive) / Delete a purpose (`usp_Category_Manage`); a global row (all organisations) is read-only for an Admin (**unverified** exact rule, see `072`, `076`).
2. Event Details `/events/edit`: event form + items + up to 5 images -> `Event/Create` -> `Donor.usp_Event_Manage` 1 (status 1 Planning, 2 Active, 3 Completed, 4 Suspended; fund-raising flag and target amount; `IsGlobalShare` lets a donor share it). **`Donor.Event` is NOT `dbo.Event` of the Event service**; neither service reads the other (`013_Donor_Event.sql`, `objects.md`).
3. Event Settings `/event-settings`: choose per event whether the raised amount and the event survey are shown (`EventFundRaisingStatus`).
4. Appears: donor `/events` and `/upcoming-events` (Goal, Raised, donor count, `canPay`), Make Donation target list, In Hand event list, wishlist, Admin dashboard (next event, upcoming events, target exceeded, chart).

### DN-5 A donor gives online (the central chain)
1. Page: Make Donation `/donation` (organisation or event), or event page "Donate", or wishlist Pay. `Giving/GetDonationForm` -> `usp_Giving_Manage` 4 gives header, `canPay` (needs `IsDMSAccess` + licence + an `OrganizationPayment` key), groups and purposes.
2. `Giving/SaveDonation` -> `GivingService.SaveDonationAsync`: refuses with 422 "payment not available" when the organisation cannot take payments; resolves the payment method first (`PaymentMethodService.ResolveAsync`: a saved `Donor.PaymentMethod`, or a new card / eCheck tokenised through MattMoney and saved, never a card number stored).
3. `usp_Giving_Manage` 1 (one transaction): validates event / category of the caller's organisations, "Pay As" individual or an own joined group, writes `Donor.Donations` with `PaymentStatusId` 7 (Pending). One time = one row; frequency 2 to 5 = one `dbo.RecurringTransactions` row plus one `Donor.Donations` row per instalment (`Donor.fn_InstalmentDates`, `IsAutoPayment` 1); the prayer intention goes to `Donor.Prayers`.
4. One-time only: `IPaymentGateway.ChargeAsync` (MattMoney with the organisation key, or `StubPaymentGateway` when `PaymentGateway:Provider` is `Stub`, the Development default: nothing is charged). A recurring schedule is saved and answers 201 without charging now.
5. `usp_Payment_Manage` 1 applies the result (forward transitions only: 7 -> 0/1/2/3, 0 -> 1/2/3, 1 -> 2/3, 3 -> 5/6): status 3 Funded is the only PAID status; a rejection writes `FailedReason`, `FailedOn`. A paid method also writes the legacy text `Donor.Donations.PaymentMethod` ('Credit Card' / 'eCheck', script `069`).
6. Late result: `Payment/Webhook` (anonymous; the path secret `WebhookPathKey`; the body `Custom1` must equal the organisation `OrgKey`) -> `usp_Payment_Manage` 4 find then 2 apply (idempotent per reference + status in `Donor.PaymentCallback`).
7. Appears: My Giving (`/my-giving`, `Giving/GetSingleGiving|GetRecurringGiving|GetFailedDonations`), Admin Donation Details (`Donation/GetOnline`), dashboards, every report, the event Raised bar, subscription `PaidAmount`, and `/failed-donation` for a status that is neither Funded nor Pending. No receipt mail exists (only `PasswordResetService` references a mailer).

### DN-6 Recurring gifts
1. Saved by DN-5 step 3: instalment rows (Pending, `AutoChargeOn` set; filtered index `IX_Donations_AutoCharge`).
2. `RecurringChargeJob` (hosted) -> `RecurringChargeService` -> `usp_Payment_Manage` 3 claims the due instalments of donors that have a Primary `Donor.PaymentMethod` of the organisation, charges each, applies the result (DN-5 step 5). Disabled while `RecurringCharge:Enabled` is false (Development default).
3. `Giving/UpdateSchedule` (replaces open future instalments, keeps paid / charged / past ones) and `Giving/StopSchedule` (open instalments on or after Stop On -> Cancelled 4, schedule `IsRecurringstopped`) change the schedule; My Giving > Recurring shows it.
4. A declined instalment shows in Failed Donation and in the donor's failed list.

### DN-7 Pledges
1. Item pledge: donor `/my-commitments/pledge` -> `Commitment/SavePledges` (insert / update in place / remove at quantity 0) -> `usp_Commitment_Manage` 1 -> `Donor.Commitments`. Appears in `/my-commitments`, the Admin Pledges list and the donor dashboard.
2. Admin Pledges `/pledges` -> `Pledge/GetList|GetStatus|GetConfirmation` read; Confirm (`pledges/confirm`) -> `usp_Commitment_Manage` 9: one transaction, one in-hand header per line (`MERGE ... OUTPUT`), partial receipt leaves the rest open. The received gift becomes an in-hand gift row, so it joins `Donor.fn_OrganizationDonation`.
3. Money pledge: a `Donor.Donations` row with status 7 (not paid); the donor pays it later through Make Donation or `UpdateSchedule` ("pledge paid now"); `Commitment/DeleteMine` removes an open one (a paid money pledge answers 422).
4. A pledge is not counted in any report until it is received or paid.

### DN-8 In-hand donations and cheques
1. In Hand `/in-hand`: pick an existing donor, a new donor (created with a membership, no password mail) or a group; pick an event (or none = organisation donation with a purpose); choose cash, gift (item lines or free text) or cheque -> `InHand/Create` -> `usp_InHand_Manage` 3 -> `Donor.InKindOrCashInHand` + `Ref_InHandCashDetails` / `Ref_InKindOrGiftDetails` / `Ref_InHandChequeDetails`.
2. A cheque starts Submitted (0). Donation Details > Cheques: Approve / Reject (a reason is required) -> `Donation/SetChequeStatus` -> `usp_Donation_Manage` 1; only a Submitted cheque can change (422 otherwise).
3. `Donor.fn_OrganizationDonation` counts: one row per Funded online donation, cash header, gift line and APPROVED cheque. A Submitted or Rejected cheque is not counted; a Rejected one appears in Failed Donation (Check Donations).

### DN-9 Void and refund
1. Admin Donation Details row action Void or Refund -> `Payment/Void|Refund` -> `usp_PaymentRefund_Manage` 3 claims one reversal per donation (an expired claim after `ReversalClaimExpiryMinutes` = 10 is closed first), the gateway is called, then 2 completes the claimed row.
2. Success: the donation becomes Cancelled (4) for a void or Reversal (5) for a refund and drops out of every counted total; the refund webhook can arrive later (`usp_Payment_Manage` 2 matches by refund reference).
3. Stub gateway: nothing is sent to a provider in Development.

### DN-10 Sharing, invited tree, giving tree
1. Donor: event page Share -> `EventShare/CreateLink` (channel 1 Facebook, 2 Twitter; only the SHA-256 hash is stored, `Donor.EventShareLink`), `ShareByEmail` (one link per address; the answer says mail is off, so no e-mail is sent), `ShareToGroups` (`Donor.EventsSharedViaGroup`).
2. Recipient opens `/share/:token` -> `EventShare/Resolve` (anonymous, rate limited) -> signs in -> `Accept` -> becomes a member and referred donor (`Donor.EventShareTreeView`).
3. Appears: `/invited-tree` (who invited whom, `EventTree/GetInvitedTree`), Admin and Donor `/giving-tree` (donations through the tree, `GetGivingTree`), the donor dashboard "events shared with groups".

### DN-11 Surveys and feedback
1. Admin builds a survey `/survey-editor` (title, up to 4 options per choice question) -> `Survey/Create` -> `usp_Survey_Manage` 1; an organisation has one default survey (`/default-survey`); `Survey Settings` `/survey-settings` toggles default / event survey (`Survey.SurveySetting`). An answered question that changes is soft-deleted and saved as a new one.
2. Event survey is offered on the donor event page only when `EventFundRaisingStatus.IsEventSurvey = 1` (DN-4 step 3).
3. Donor answers `/survey-response` -> `SurveyAnswer/Save` (one response per donor, survey and event) -> `Survey.DonorAnsweredDetails`, `Donor.SurveyAnswerOption`; Survey Report `/survey-report` summary, respondents, export.
4. Share link `/survey/:token` (`Donor.SurveyShareLink`, script `032`).
5. Feedback: donor `/feedback` -> `Feedback/Save` -> `Donor.Feedback`; Admin `/feedback` reads the donor summary and list and Replies once (409 when already replied).

### DN-12 Reports and dashboards (read-only)
| Page | Procedure | Reads |
|---|---|---|
| Donor Report `/donor-report` | `usp_DonorReport_Manage` 1, 2 | members (`fn_OrganizationMember`) + donations; filters state, status, events, funds, years |
| Top Donor List `/top-donor-list` | `usp_DonorReport_Manage` 3 | donors with a counted donation and an e-mail |
| Individual / Family Donation, Event Donation Summary, Organization Donation Summary | `usp_DonationReport_Manage` 4, 3, 1, 2 | `fn_OrganizationDonation`; `@Kind` 1 cash / online, 2 gifts |
| Group Details `/group-details-report` | `usp_GroupReport_Manage` 1, 2 | `Donor.GroupsDetails`, `DonorGroupMembers` |
| Failed Donation `/failed-donation` | `usp_FailedDonationReport_Manage` 1, 2; donor list `usp_Giving_Manage` 8 | online completed donations neither Funded nor Pending (legacy rule), rejected cheques |
| Survey Report | `usp_SurveyReport_Manage` 1 to 4 | `Survey.*` |
| Dashboard `/dashboard` | `usp_Dashboard_Manage` 1, 2, 4 | totals, recent donations, commitments, upcoming events, top donors, retention, licence days left (075 makes the Donor dashboard organisation-aware) |
Every amount comes from `Donor.fn_OrganizationDonation`, so an online donation, a cash / gift / approved cheque, and a confirmed pledge receipt all show in the same reports. Exports use the all-pages export helper.

### DN-13 CFR
The organisation switch (IsDonorEnabled) is in Acutis (`../ParishAcutis/dataflow.md` PA-9). Donor contributes the user push on role change (DN-1 / DN-2) and the launch sign-in (DN-1 step 4). Code: `Shared/Common/EDCommon`.

## 4. Dependencies, prerequisites and setup order

| To use | You need |
|---|---|
| any page | database `optionccom_ed` with `Optionccom_ed/001` to `081` (README there), `ConnectionStrings:ConnString`; scripts `Donor` and shared `dbo` ones |
| sign-in | an organisation with Donor access and a licence window covering today (Acutis), a `Donor.Ref_DonorDetails` row, role 2 or 3 |
| online payment | `dbo.OrganizationPayment` key (Acutis Payment tab), `PaymentGateway:Provider` MattMoney (Stub in Development), `MattMoney` base URL and `OrgKeyEncryptionKey` for the passphrase |
| recurring | `RecurringCharge:Enabled` true and a Primary payment method |
| webhook | a public route to `Payment/Webhook` and `WebhookPathKey` |
| reset mail | `SMTPMailConfig` and `PasswordReset:ResetUrl` |
| logo | `AcutisLogo:BaseUrl` reachable |
| CFR | `CfrSync`, `CfrLaunch` settings |
| files | `ApplicationFilePath:Doc_BasePath`, portal folder `Donor` (event images, photos, survey images) |

Setup order for a new customer: (1) Acutis creates the organisation with Donor access, licence window and payment key; (2) first Admin signs in; (3) Charitable Donation purposes; (4) Donors (add, import or public sign-up); (5) Event Details + Event Settings; (6) Survey Details / Default Survey; (7) donors add a payment method and give; (8) Admin records in-hand gifts, confirms pledges, approves cheques; (9) reports.

## 5. Where do I add X

| I want to ... | Use |
|---|---|
| a new donor | Donor Details `/donors/add` (DN-2) or Import |
| a donation received by hand | In Hand `/in-hand` (DN-8) |
| a cheque approved or rejected | Donation Details > Cheques (DN-8) |
| a fund-raising event | Event Details `/events/edit` (DN-4), NOT the Event service |
| show or hide the raised amount | Event Settings |
| a donation purpose | Charitable Donation |
| a refund or void | Donation Details row action (DN-9) |
| confirm a received pledge | Pledges > Confirm (DN-7) |
| a survey | Survey Details (DN-11) |
| a new organisation, licence, payment key, Donor access | NOT here: Acutis Organizations |
| a new report | a procedure over `Donor.fn_OrganizationDonation` in a numbered `Optionccom_ed` script, an endpoint with tests, a page in `src/modules/reports`, a `Donor.Menu_List` row (script), then the notes in both places (the AI-catalog rule applies only to the Diocese and Parish portals) |
| a donation receipt e-mail | does not exist: it would be a mail call in `GivingService` / `PaymentService` after DN-5 step 5 |
| a change that every app shares (`src/app`) | the same edit in every F-15 app, byte-identical (frontend rule F-15) |

## 6. Cross-service links

| With | Link | File |
|---|---|---|
| ParishAcutis | creates the organisation, Donor access, licence window, payment key and CFR switch | `Optionccom_ed/064`, `071`, `080`, `081` |
| Event | same database and same `dbo.Organizations` / `dbo.UserDetails` rows, same EDCommon; NO shared event or donation data (`Donor.Event` vs `dbo.Event`; Event public Donate pledges are `Event.DonationPledge`, never counted by Donor) | `013_Donor_Event.sql`, `../Event/dataflow.md` G-3 |
| EDCommon | CFR sync, launch, last app | `Shared/Common/EDCommon` |
| MattMoney | charge, void, refund, tokenised methods, webhook | `GivingService.cs`, `PaymentService.cs` |
| Logo | HTTP read from Acutis | `Donor.API/appsettings.Development.json` |
| Mail | password reset only | `PasswordResetService.cs` |
| Tokens | Donor audience `CatholicConnect.Donor` in Development, same signing key as all services | `Platform/backend.md` |
| AI assistant | none for Donor (the catalog covers Diocese and Parish only) | CLAUDE.md |

## 7. Gotchas

- **G-1 No receipt mail.** Donations never e-mail; share by e-mail says "mail is off".
- **G-2 Stub gateway in Development.** A donation can be "Funded" without money moving.
- **G-3 Recurring is off by default.** `RecurringCharge:Enabled` false in Development; instalments stay Pending.
- **G-4 Two events.** `Donor.Event` and `dbo.Event` are unrelated tables of different services.
- **G-5 Counted = Funded (3) or approved in-hand.** A Pending (7) or Submitted cheque does not appear in any report (`016_Donor_Donation.sql`).
- **G-6 Webhook checks.** A wrong `WebhookPathKey`, or `Custom1` not equal to the organisation `OrgKey`, is rejected.
- **G-7 Payment settings live in Acutis.** Donor reads `dbo.OrganizationPayment`; there is no Payment Settings page (Admin menu row 225 is hidden, `071`).
- **G-8 SuperAdmin retired.** Role 1 is refused at SwitchRole; Admin menu rows moved in `073`, `077`, `078`.
- **G-9 Country lists.** Donor lookups read the `optionccom_ed` copies, not the Acutis Data Acquisition tables (**unverified** that anything syncs them).
- **G-10 Licence expiry blocks sign-in** (`fn_UserMembership`); existing data stays.
- **G-11 Dashboard script order.** `039_Donor_Dashboard.sql` re-run after `075_Donor_DashboardOrganization.sql` undoes the organisation filter (`objects.md`).
- **G-12 Duplicate script numbers.** `Optionccom_ed` has two `039`, `040`, `041`, `042` files (Donor and dbo CFR); they are different objects, apply both.

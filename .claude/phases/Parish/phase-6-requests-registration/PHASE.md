# Phase 6 - Requests, new registrations, public registration, notifications

State: Testing (started 2026-11-13; built and tested 2026-11-13, the owner's click-through open) | Depends on: phase 0 (sign-in, rights, `FeatureAccess`), phase 3 (`Parish.Family`, `Parish.Member`, `Parish.CodeCounter`), phase 5 (the registers the requests point to) | Legacy pages: `registers` (New Registrations, feature 3: Family Request, Member Request, Sacramental Register Request tabs; the Mass Request and Facility Request tabs are hosted there), `registeration-form` (public), `notifications` and the header bell, the Request modal of five register lists (`Doc/Migration/ParishPortal/Inventory/A_auth_shell_dashboard_admin.md` sections 1.7, 3.5, 4.3; `Inventory/C_sacraments.md` section 8) | Decisions: README section 2 (P34 to P38 below are defaults, not confirmed by the owner; their questions are README section 6 items 14 to 18)

The phase is built in two steps: **A** notifications and register requests, **B** the public registration and the approval of family and member registrations.

## 1. Scope (items)

| Item | Old page / API | Old DB | New | Step | State |
|---|---|---|---|---|---|
| 6.1 | Sacramental register requests: the Request modal of five lists -> `SacramentRequest/SaveSacrementRequestAsync`; the tab of `registers` -> `GetSacramentalRequestsAsync`, `SaveSacrementRequestAsync` | `[Parish].[UpdateSacramentRequestStatus]`, `[GetSacramentRequests]`, `Parish.SacramentRequestHistory` | `/sacrament-request` (the request form) and the Sacramental Requests tab of `/registrations` -> `SacramentRequest/*` | A | Tested |
| 6.2 | New Registrations: Family Request and Member Request tabs -> `Registration/GetFamilyAndMemberAllStatus`, `GetFamilyMemberDetailsbyFamilyId`, `GetRegisterMemberDetails`, `AprroveFamilyRegistered` (anonymous) | `[Parish].[GetFamilyAndMemberRegistrationDetails]`, `[ManageOnlineRegistered]`, `[AprroveorRejectFamilyRegistration]` (cursor, no transaction, password mailed) | the Families and Members tabs of `/registrations` -> `Registration/*` | B | Tested |
| 6.3 | New Registrations: Mass Request and Facility Request tabs | phases 8 and 10 | the tabs join `/registrations` with their phases | - | Deferred |
| 6.4 | Public online registration `registeration-form` (+ `?parish=`) -> `Registration/GetRegistrationData`, `GetParishListByDiocese`, `GetParishDetails`, `RegisterFamily`, `RegisterMember`, `GetRegisteredMember`, `GetRegisteredMemberById`, `SubmitRegistration` (anonymous, drafts readable by sequential ids) | `[Parish].[GetRegistrationData]`, `[GetRegisterParishDetails]`, `[FamilyRegistration]`, `[ManageRegistration]`, `Parish.TempFamiliesRegistration`, `Parish.TempMemberRegistration` | `/register?key=` outside the sign-in -> `PublicRegistration/*` (anonymous, rate limited) | B | Tested |
| 6.5 | Notifications: the header bell and `notifications` -> `ParishDashboard/GetParishNotification`, `UpdateParishNotification` (anonymous, any user's rows) | `[Parish].[GetNofificationDetails]`, `Parish.Notifications` | the bell in the header of the `parish` app and `/notifications` -> `Notification/*` (the signed-in user's own rows) | A | Tested |

## 2. Design

### Step A - Notifications and register requests (script 081)
- **`Parish.Notification`**: `Id`, `ParishId`, `ToUserId`, `FromUserId` NULL, `Title` nvarchar(200), `Content` nvarchar(2000) NULL (plain text: the legacy stored HTML and rendered it, an injection risk), `LinkPath` nvarchar(200) NULL (a route of the app), `CreatedAt`, `ReadAt` NULL, `IsDeleted`; `IX_Notification_ToUserId (ToUserId, ParishId, CreatedAt DESC, Id DESC)` live rows.
- **`Parish.usp_Notification_Manage`**: 1 mark read (one row of the caller, or every unread row of the caller when no id), 2 delete (one row of the caller), 3 summary (the unread count and the five newest unread rows), 4 list (one page of the caller's rows, unread only on request, then the count). The user is always the token's. (Built without the planned insert action: the notifying procedures insert in their own transaction, a nested INSERT ... EXEC is not allowed; LOG 2026-11-13.)
- **`Parish.SacramentRequest`**: `Id`, `ParishId`, `Kind` (1 baptism, 2 eucharist, 3 confirmation, 4 matrimony, 5 funeral: the legacy SacramentType), `EntryId`, `RequestFor` (1 certificate, 2 correction), `Reason` nvarchar(500), `Status` (1 requested, 2 approved, 3 rejected), `RequestedBy`, `RequestedAt`, `DecidedBy`, `DecidedAt`, `DecisionNote` nvarchar(500); one open request per entry (`UX_SacramentRequest_Open`), `IX_SacramentRequest_List (ParishId, Status, RequestedAt DESC, Id DESC)`.
- **`Parish.usp_SacramentRequest_Manage`**: 1 insert (the entry must be a live entry of the parish and, for a parishioner (role 10), of the own family; -97 an open request exists; a notification to the parish pastor), 2 decide (approve or reject an open request of the parish; -98 already decided; a notification to the requester, which the legacy never sent; the decider and the time stored), 3 list (one page with the register code and the person of the entry, filters kind and status, then the count).
- **API**: `NotificationController` (`[Authorize]`, no feature: own rows; 5 actions `GetNotifications`, `GetNotificationSummary`, `MarkNotificationRead`, `MarkAllNotificationsRead`, `DeleteNotification`); `SacramentRequestController` (`GetSacramentRequests`, `ApproveSacramentRequest`, `RejectSacramentRequest` under feature 3 New Registrations; `RequestBaptismEntry`, `RequestEucharistEntry`, `RequestConfirmationEntry`, `RequestMatrimonyEntry`, `RequestFuneralEntry` under the register's feature with `ReadIsEnough`, a new switch of `FeatureAccessAttribute`: a parishioner with Read Only may send a request about an entry of the own family).
- **Frontend**: `modules/notifications` (`/notifications`, the bell `NotificationBell` passed by the router to the shared `AppLayout` through a new `headerActions` prop, the shared change made in the six apps), `modules/registrations` (`/registrations` with the Sacramental Requests tab; `/sacrament-request` the request form opened from the register lists by a user without the write right).

### Step B - Public registration and its approval (script 082)
- **`Parish.Registration`** (one submitted request: kind 1 family, 2 member; the family data for kind 1; status 1 submitted, 2 approved, 3 rejected; reason; built without drafts and without the planned `AccessKey`: the form is sent once and nothing is readable back, LOG 2026-11-13) and **`Parish.RegistrationMember`** (the people of a registration with the member fields of phase 3).
- **Public link**: `Parish.ParishSetting.RegistrationKey` uniqueidentifier (a random key per parish shown in General Settings) instead of the legacy encrypted parish id; the API refuses a registration when `dbo.Parish.IsMemberRegistrationEnabled` is off (the legacy never checked it on the server). The landing shows the parish name, address and pastor name only (the legacy also exposed the pastor's e-mail and mobile).
- **`Parish.usp_Registration_Manage`** (public draft, members, submit; staff list, get, approve, reject). Approval creates the family (or adds the member to a family the approver chooses) with codes from `Parish.CodeCounter`, in one transaction; **no sign-in account is created and no password mailed** (P35): the staff gives portal access from the member page (phase 3).
- **API**: `PublicRegistrationController` (`[AllowAnonymous]`, rate limited) and `RegistrationController` (feature 3).
- **Frontend**: `/register` (public, outside the signed-in layout) and the Families and Members tabs of `/registrations`.

## 3. Optimisations (legacy -> new)

| Legacy | New |
|---|---|
| Anonymous staff endpoints: anyone could approve a draft into portal accounts; `ApprovedUserId` from the request | `[Authorize]` and feature 3 on every staff action; the approver is the token's user |
| Drafts readable and writable by sequential ids | a random access key per draft; no read by id on the public side |
| Approval with a cursor and no transaction; a random password mailed in clear text; no role row written | set-based inserts in one transaction; no account, no password, no mail (P35) |
| Notifications of any user readable and markable by id; HTML content rendered | the token's user only; plain text |
| A register request approval did nothing and nobody was told; who approved not stored | the requester is notified; the decider and the time are stored |

## 4. Work breakdown

### Step A
- [x] Script 081 (tables, procedures; applied twice, row checks, plan check)
- [x] Backend (`FeatureAccessAttribute.ReadIsEnough`, constants, DTOs, results, repositories, services, validators, two controllers, DI, Swagger)
- [x] Tests; e2e `e2e-phase6-requests.ps1` direct and through the gateway (9 / 9 both ways)
- [x] Frontend (`AppLayout` `headerActions` and `IconButton` `badge` in the six apps, `modules/notifications`, `modules/registrations` Sacramental Requests, `/sacrament-request` (a page, not a dialog: F-1), the Request item of the five register lists)
- [x] Notes and phase files

### Step B
- [x] Script 082, backend, tests, e2e (10 / 10 direct and through the gateway), frontend, notes

### Close
- [x] `TEST.md`, `SUMMARY.md`

## 5. Definition of done
The gates of the legacy-migration skill (section 6): MAPPING rows final (6.3 Deferred to phases 8 and 10); scripts applied twice, plans checked; build 0 / 0 and every test passing; `npm run check` in every app touched (the six apps for the shared `AppLayout` change) with the shared files byte-identical; the e2e scripts passing direct and through the gateway; the coverage check; notes in both places; no secret in any file.

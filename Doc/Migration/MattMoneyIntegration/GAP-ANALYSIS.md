# Donor -> MattMoney: gap analysis (2026-12-15)

Owner goal: bring **all** Donor features into MattMoney (MM, `D:\GitSource\OpionCMattMoney`), reusing what MM already has. Read-only analysis of both code bases; MM stored procedures that exist only in the live database were judged by their names and callers. Nothing has been changed.

Status: **Exists** = MM has it, reuse; **Partial** = MM has a base to extend; **Missing** = build new in MM.

## 1. Feature table

| Area | Donor feature | MM status | MM base (reuse / extend) | Gap |
|---|---|---|---|---|
| Identity | Sign-in (email + password) | Exists (different model) | Acutis `AuthController.LoginAsync`, `[SIS].[Login_UserAuthenticate_Test]` | MM user = one row per org, signs in by UserName; refuses role 3 |
| Identity | CFR launch sign-in | Exists | `AuthController.AuthenticateCfrLaunch`, `[cfr].[CFRLaunchAuthenticateUser]` | close match |
| Identity | Change password | Exists | `ChangePasswordAsync` | same rules |
| Identity | Forgot / reset password (token, 24 h) | Partial, **broken in MM** | `ForgotPasswordAsync` e-mails a new plain password; frontend `ResetPassword.tsx` calls `Auth/resetPasswordAsync`, which does not exist | build token reset in MM (fixes MM too) |
| Identity | Public donor sign-up (pick org, join, 7 outcomes) | Partial | `PublicRegistrationController` (encrypted link, OTP), `SaveEventGuestUser`, `RegistrationSetting` | no open person sign-up; MM "SignUp" registers an organization |
| Identity | Select organization / switch role | Missing | — | MM login takes the first matching row |
| Identity | My profile | Partial | `StudentRegister` `GetUserProfile`/`SaveUserProfile` with `IsMyProfile`; MM `profile/UserProfile.tsx` is a placeholder | self-service page |
| Directory | Donor list (paged, search, individual / group tabs) | Partial | `UserInfoController` (User Details, Families tab for parish) | no donor list, no joined-date filter, paging in browser |
| Directory | Add / edit donor profile, photo | Exists | `StudentRegister` profile (~120 fields), `UploadUserImage` | missing fields: EducationLevel, CollegeAttended, HighSchoolAttended, Interests, ReferredBy/On/Through, JoinedOn |
| Directory | Activate / deactivate, delete | Exists | `ProfileDisableUser`, `DeleteProfileUser` | — |
| Directory | Promote / demote Admin, donor rights | Partial | `Permission` field, `UserRightsController` (staff module rights) | no simple Donor<->Admin switch |
| Directory | Membership (referred / invited orgs, accept / decline) | Missing | — | MM ties a user to one org |
| Groups | Donor-run groups (family, friends), invite, exit, group admins | Missing | MM families (`FamilyRegisterController`) and billing groups are admin-made, different concept | build |
| Import | Template, upload, validate, commit | Exists | `DonorUploadUtilityController` (church only, staged rows, row fixes, mail) | different columns |
| Import | Duplicates (5 e-mail statuses), batch list, revert | Partial / Missing | `ValidateSingleUsername` | no batch history, no revert; known bug: donors not moved into Family Group |
| Org | Subscription = donor follows an organization / group | Missing | — | **name clash**: MM "Subscription" = recurring payment schedule |
| Lookup | States, countries, relation types | Partial | lists inside page-bootstrap results | no lookup endpoint |
| Events | Admin event create / edit / delete, image | Partial | `EventListController`, `[Billing].[SaveOrUpdateEventDetails]`, `EventEditorPage.tsx` (goal, raised, show-amount switches, one image) | missing: location, times, status 1-4, fund-raising target flag, global share, **in-kind item lines**, several images, server paging |
| Events | Donor event list, details, upcoming | Partial | `EventsAccordion.tsx` in Billing Summary, `[Event].[GetBillingFundraisers]` | own page, search, filters |
| Events | Event settings (show raised, survey switch) | Exists / Missing | show-amount switches exist | survey switch missing |
| Events | Share link with tracked sharer, accept | Partial | `GetEventShareLink` (encrypted org/event, guest sign-up), public `/fundraiser/{code}` with link views | no sharer, accept, expiry |
| Events | Share by e-mail | Partial | `EventReferMail` (1 address, no record) | many addresses, stored |
| Events | Share to groups | Missing | — | needs donor groups |
| Events | Invitation tree, giving tree | Missing | only counts (`LinkDonorCount`, `LinkViewCount`) | needs share records |
| Giving | Categories | Partial | Billing Categories (fee buckets, events hang off them) | meaning differs |
| Giving | In-hand cash / cheque | Partial | `PaymentController.SavePayment` (offline payment to an existing member's ledger) | no inline donor, no cheque fields |
| Giving | Cheque approve / reject | Missing | — | no pending-cheque state |
| Giving | Gifts in kind, pledges, commitments | Missing | — | build |
| Giving | One-time online donation | Partial | `DonatePaymentModal` -> `SaveACHPayment` with `EventId` | no prayer intention, no pay-as |
| Giving | Public / anonymous donation by link | MM only | `FundraiserController.ProcessPayment` (idempotency, anonymous) | Donor has nothing like it: keep |
| Giving | Recurring giving (weekly, monthly, annual, scheduled, authorised-until) | Partial (different model) | Member subscription schedules (monthly, weekly, bi-monthly; post ledger charges, collected by auto-withdrawal) | no annual, no scheduled one-time; charges the ledger, not the card |
| Giving | Daily instalment charging, stop recurring | Partial | `MattMoneyEXE` auto-withdrawal (2 of 4 legacy jobs ported), `DeleteSubscriptionSchedule` | donation instalments unknown to the EXE; stop date + comment |
| Giving | Prayer intention, pay as individual / group / organization | Missing | — | build |
| Giving | Wishlist | Missing | — | build |
| Giving | My giving, donation history | Partial | transaction list (`[ACH].[getTransactionList]`) | split by event / org / in-hand, per-schedule instalments |
| Giving | Failed donations | Partial | `[ACH].[FailedTransactionReport]` | no member view, no rejected cheques |
| Payments | Saved card / eCheck, primary, delete | Exists | `FeeController` account actions, `[ACH]` account tables | **already in MM** |
| Payments | Void / refund | Exists | admin `SaveVoidRefundPayment`, gateway void/refund | add the concurrent-reversal guard |
| Payments | Webhooks | Exists | Payroc inbound, outbound outbox | inside MM the status goes straight to the ledger |
| Payments | Receipts, tax statements | Partial | printable fundraiser receipt; billing statements | no mailed / stored receipt, no year-end tax statement |
| Engage | Feedback with admin replies | Missing | (`SecureMessage` = support ticket to MM, different) | build |
| Engage | Surveys (builder, event / default, answers, settings, share, report) | Missing | only unused leftovers (`[survey].[GetSurveyReport_DynamicPivot]` constant) | build; check whether a legacy `[survey]` schema exists in the MM DB |
| Reports | Donor list, top donors | Missing | — | build |
| Reports | Event-based, organization-based, family / individual, failed, group | Partial | `FeeReportsController` (event fundraiser payments, family transactions, failed transactions, group users) | per-transaction and school-family based; no server paging |
| Reports | Server XLSX export (title, filters, totals) | Missing on server | browser export (`tableExportUtils.ts`) | server export service |
| Dashboard | Donor dashboard | Missing | member lands on Billing Summary | build |
| Dashboard | Admin dashboard (funds, donors, retention, events, top donors) | Partial | `MattMoneyDashboardController` (payment volume, fee wizard) | fundraising KPIs |
| Dashboard | Notifications (group invitations) | Missing | `modules/notifications` is placeholder data | build |

Count (about 45 features): Exists 9, Partial 21, Missing 15 (plus 1 MM-only to keep).

## 2. Name clashes (rename on the Donor side when ported)

| Word | In MattMoney | In Donor |
|---|---|---|
| Subscription | recurring payment schedule | donor follows an organization / group |
| Group | admin billing group; "Family Group" in imports | donor-run family / friends group |
| Event | fundraiser tied to a billing category | standalone event with status, location, items, shares |
| Fundraiser | public link payment | a flag on an event with a target |
| Category | fee bucket | charitable label |
| Role 2 / 3 | 2 Relative/parent, 3 Student (login refused) | 2 Admin, 3 Donor |
| SignUp | registers an organization | a person joins an organization |
| Donor | a count in fundraiser SQL; "Donor Upload" creates guest users | the person |

## 3. Decisions

**Owner, 2026-12-15:** 1 = Option A (donors are MM users of the church org), 2 = Option A (extend MM subscription schedules + MattMoneyEXE), 3 = Option A (extend MM's event). 4 = **migrate the existing Donor data from `optionccom_ed` into the MattMoney database**. 5, 6, 7 open.

1. **Where donors live in MM.** Option A (recommended): as MM users of the church org (role 5 guest / non-school user), in families, using MM's profile, directory and CFR sign-in; extra Donor fields added. Option B: a separate Donor people store inside MM. Donor's "one account, many organizations" rule does not exist in MM (one user row per org).
2. **Recurring giving.** Option A (recommended): extend MM subscription schedules (add annual and scheduled one-time, authorised-until, prayer intention, charge the saved account) and add a donation step to the MattMoneyEXE. Option B: port Donor's own schedule tables and charging job.
3. **Events.** Option A (recommended): extend MM's event (location, times, status, items, several images). Option B: a separate Donor event entity.
4. **Payment methods:** use MM's own `[ACH]` accounts (Donor's token copies are not needed inside MM). Recommended, no real alternative.
5. **Existing Donor data** in `optionccom_ed` (donors, donations, schedules, surveys): migrate into the MM database, or start empty?
6. **The Donor app afterwards:** retired once MM has the features, or kept as a front end calling MM (MM as a Service)?
7. **Report pattern:** server paging + server XLSX export for donor reports (Donor's pattern; MM pages in the browser).

## 4. Suggested order

1. Foundations: donor = MM church user (role mapping, extra profile fields, token password reset, CFR sign-in), lookups.
2. Events extended + giving (one-time, in-hand, cheques, categories, prayer intention, pay-as).
3. Recurring giving + EXE charging + failed donations + my giving.
4. Groups, membership, subscription-to-org (renamed), sharing with tracked links, invitation / giving trees.
5. Pledges / gifts in kind / wishlist.
6. Feedback, surveys.
7. Reports (server paging / export), dashboards, notifications.
8. Data migration from `optionccom_ed` (if decided), receipts / tax statements.

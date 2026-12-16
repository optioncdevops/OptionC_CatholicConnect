# Donor -> MattMoney: database script run order

The scripts are in the MattMoney repo, `database/` (git-ignored: commit them with `git add -f`). **Run them in this order, not in file-name order.** In file-name order `Donor_Circles` would run before `Donor_Giving`, and a script re-created later (for example `usp_Donation_BeginOnline` with `@CircleID`, `usp_RecurringGift_ChangeStatus` with `@AccountID`) would be overwritten by an older version. Each script is re-runnable; re-running the whole list in this order gives the same result.

**Separation rule (2026-12-16, owner):** the Donor scripts never create, alter or drop an existing MattMoney object and never write a MattMoney table directly. MattMoney data is written only through MattMoney's own procedures, called unchanged: users through `SIS.SaveandupdateGuestUserDetails`, events through `Billing.SaveOrUpdateEventDetails` / `Billing.DeleteEventDetail`, ledger rows through `Billing.payment_insertPayment` / `dbo.billing_deleteTransaction`, passwords through `dbo.ChangePassword_MM`. Billing categories have no MattMoney procedure, so the Donor scripts never create them.

| # | Script | Phase |
|---|---|---|
| 0 | `2026-12-16_Donor_Restore_MattMoney.sql` | separation: puts back what an earlier Donor script version changed in MattMoney (the seven subscription procedures without the `Donor.RecurringGift` guards; drops `dbo.PasswordResetToken`, its procedures, the SIS organization-chooser procedures and `IX_Users_BASE_Org_Permission`; removes the ModuleFeatures "Donors" row; deletes leftover Donor subscription headers). Every step is guarded: on an environment where no earlier version ran it does nothing. Run it first. |
| 1 | `2026-12-15_Donor_Foundations.sql` | 1 |
| 2 | `2026-12-15_Donor_Foundations_Auth.sql` | 1 |
| 3 | `2026-12-15_Login_RemoveMasterPassword.sql` | security fix of a MattMoney procedure (`SIS.Login_UserAuthenticate_Test`), kept on purpose; see its header |
| 4 | `2026-12-15_Donor_Events.sql` | 2 |
| 5 | `2026-12-15_Donor_Giving.sql` | 2 |
| 6 | `2026-12-15_Donor_Recurring.sql` | 3 (`Donor.RecurringGift` has its own identity key; refuses to re-key a table that has rows) |
| 7 | `2026-12-15_Donor_Recurring_Fixes.sql` | 3 fixes |
| 8 | `2026-12-15_Donor_Circles.sql` | 4 |
| 9 | `2026-12-15_Donor_Memberships.sql` | 4 |
| 10 | `2026-12-15_Donor_Sharing.sql` | 4 |
| 11 | `2026-12-16_Donor_Pledges_InKind.sql` | 5 |
| 12 | `2026-12-16_Donor_Feedback_Surveys.sql` | 6 |
| 13 | `2026-12-16_Donor_Receipts.sql` | 8 (receipts) |
| 14 | `2026-12-16_Donor_Reports.sql` | 7 |
| 15 | `2026-12-16_Donor_Migration.sql` | 8 (migration objects only; the migration itself is run by hand, see its header) |
| 16 | `2026-12-16_Donor_Recurring_Resume.sql` | 3 fix |
| 17 | `2026-12-16_Donor_Reconcile_Exact.sql` | 2 / 3 payment-safety fix: a stale Processing donation is settled only when its own TransRefID matches MattMoney's record exactly, otherwise status 10 Needs Review (never charged again); adds the Donor payment status sync used by MattMoneyEXE. Re-creates `usp_Donation_ReconcileProcessing`, `usp_Donation_GetFailedList`, `usp_Report_FailedDonations`: run it again after re-running scripts 5, 6 or 14. |
| 18 | `2026-12-16_Donor_SignUp_Verify.sql` | 1 security fix: sign-up with e-mail verification (`Donor.SignUpRequest`, `usp_SignUpRequest_Create` / `_Confirm` / `_Join`) and drops the password-comparing `Donor.usp_SignUp`. Deploy with the API and frontend build that has `DonorSignUp/ConfirmSignUp` and `DonorSignUpJoin/JoinChurch`. |
| 19 | `2026-12-16_Donor_Separation.sql` | separation: Donor-owned staff access (`Donor.StaffAccess`), request throttle (`Donor.RequestThrottle`) and donor password reset (`Donor.PasswordResetToken`). Deploy with the API, MattMoneyEXE and frontend build of the same day. |
| 20 | `2026-12-16_Donor_Limits_Fixes.sql` | 3 / 2 fixes: Needs Review settlement (`Donor.DonationReview`, `usp_NeedsReview_GetList`, `usp_NeedsReview_Settle`, which issues the receipt of a donation marked Completed through the unchanged `usp_Receipt_Issue`) and void recording (`Donor.Donation.VoidedBy` / `VoidedOn`, `usp_Donation_VoidInHandRecord` around the unchanged `usp_Donation_VoidInHand` -> `dbo.billing_deleteTransaction`; re-creates `usp_Donation_GetList` with the voided-by columns). Run it again after re-running scripts 5 or 6. Deploy with the API and frontend build that has `DonorNeedsReview/*`. |

Checked on dev `optioncmm` on 2026-12-16: script 0 applied twice (run 1 restored the seven procedures, dropped the Donor-made dbo/SIS objects and the index, removed the "Donors" row; run 2 changed nothing). Scripts 1-2 and 4-19 then re-applied twice in this order, all clean. Afterwards the seven MattMoney procedures matched their pre-Donor definitions and contained no "Donor"; outside the `Donor` schema only `SIS.Login_UserAuthenticate_Test` (script 3), the seven restored procedures and `dbo.Users_BASE` (index dropped) were modified since 2026-12-15. A rolled-back verification of the separation (recurring create with its own key and no MattMoney header, one church per donor, staff access, throttle, donor reset, image sync, in-hand void, reconcile and status sync) passed and left no data. Script 3 was applied on dev earlier with the owner's approval and was not re-run.

Also on 2026-12-16: script 20 applied twice on dev (both clean) and checked with a rolled-back verification (Needs Review list, Mark Completed with receipt, second decision 409, Mark Failed, refusals, void recorded and shown on the admin list only) that left no data. Script 15 was edited before any deployment and re-applied twice: its dry run now returns result set 6, the billing categories to create on the Billing Categories page before the real run, and `usp_Migration_Users` keeps its action code in `VARCHAR(30)` (the code `SkipOtherOrganization` did not fit in 20 and stopped every dry run).

Switches that stay off until enabled per environment (MattMoneyEXE appsettings): `DonorRecurring:Enabled`, `DonorReceipts:Enabled` (also needs an `SMTPMailConfig` section).

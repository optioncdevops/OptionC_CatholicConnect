# Phase 8: Data migration from optionccom_ed, receipts and tax statements

Branch: MattMoney `feature/donor-to-mattmoney`. Decision 4 of `GAP-ANALYSIS.md`: the existing Donor data in `optionccom_ed` moves into the MattMoney database. Both dev databases are on the same dev server.

## Scope

| # | Item | What |
|---|---|---|
| M1 | Mapping | Donor organization -> MM church Platform org (matched by the org link created in ParishAcutis or by name; unmatched orgs reported, not created blindly); donor -> MM role 5 user + `Donor.UserProfile`; admins -> MM org admins; events, items, categories, donations, recurring schedules, circles, follows, pledges, in-kind, wishlist, feedback, surveys -> the phase 1-7 tables. |
| M2 | Migration script | Re-runnable, keyed by a `Donor.MigrationMap` table (legacy id -> MM id per entity), so a second run inserts nothing new. Dry-run mode that reports counts and conflicts without writing. Passwords are never copied in clear: migrated users get a password reset link (phase 1). Saved card tokens are not copied (decision 4): donors add an MM account again; recurring schedules without a usable MM account are migrated paused. |
| M3 | Receipts | A receipt per completed donation (stored, re-printable, e-mailed on completion). |
| M4 | Tax statements | A year-end statement per donor per org (calendar year, or the org's fiscal year when Parish fiscal year sync exists), PDF, from the completed, not voided donations. |

## Safety rules

- The migration runs in batches inside transactions; any error rolls back the batch and is logged.
- On dev it is tested in dry-run, plus a real run on a small sample inside a transaction that is rolled back: no Donor personal data is left in `optioncmm`.
- No payment is created or charged by the migration.

## Status

**Separation (2026-12-16), supersedes parts of M1 / M2 below.**
- The migration never writes a MattMoney table directly.
- Users are created through `SIS.SaveandupdateGuestUserDetails`. An e-mail with a user in another organization is skipped (`OtherOrganization`).
- Deleted legacy events go through `Billing.DeleteEventDetail`.
- Recurring gifts go into `Donor.RecurringGift` only.
- Billing categories are never created, because MattMoney has no procedure for them. A missing category is reported as `CategoryNotInMm`; create it on MattMoney's Billing Categories page and run the migration again.
- Category report (2026-12-16, limits fix 2): MattMoney creates categories only with SQL text in its C# `BillingCategoriesRepository` (no procedure; `Billing.SaveOrUpdateEventDetails` creates event categories only), so the step stays manual. The dry run now returns result set 6, the categories to create per org (MmOrganizationID, OrgStatus, CategoryName, LegacyCategories), and stays write-free (checked: every write delta 0). Also fixed: `usp_Migration_Users` kept its action code in `VARCHAR(20)`, too short for `SkipOtherOrganization`, so every dry run failed (160/160); now `VARCHAR(30)`. Script 15 re-applied twice on dev, clean.

- M1 / M2 (data migration): built 2026-12-16, uncommitted in the MattMoney working tree.
  - Script `database/2026-12-16_Donor_Migration.sql`: tables `Donor.MigrationMap` (unique Entity, LegacyOrgId, LegacyId), `MigrationLog`, `MigrationOrgLink` (explicit legacy -> MM org links), `MigrationPasswordReset`; 32 synonyms `Donor.MigSrc_*` to the source database (one config point, `@SourceDb`); entry point `Donor.usp_Migration_Run` (@LegacyOrgId, @DryRun default 1, @BatchSize, @ActionBy, @AllowNameMatch) and 15 step procedures. How to run is in the script header. Applied to dev twice, both runs clean.
  - Rules: an org is matched by an explicit link, else the ParishAcutis payment config, else `MattMoneyDetails`, and must be an MM Platform church; MM orgs are never created. Users are linked by e-mail in that org, or created as role 5 users through MM's own sign-up path with a random password (Donor passwords are never copied) and flagged for a reset link; no mail is sent. Admins are only linked to existing MM users. Recurring schedules are migrated Paused with no account. Donations keep their status; New / Processing / Pending become Failed ("outcome unknown"), never Processing. Uncharged instalments are not migrated, and money pledges become `Donor.Pledge`. No ledger row, payment or charge is created. Receipts of migrated donations are issued as Not sent.
  - Dry run on dev, all 160 legacy orgs: 0 orgs match a dev MM church (53 link to an MM org that is not in the dev database, 1 links to a non-church org, 106 have no link). As if matched, it would move 369 users (+1 linked, 158 skipped), 73 events, 524 donations, 74 paused recurring gifts and 20 pledges, plus categories, circles, in-hand gifts, surveys and feedback.
  - Real run on a sample (legacy org 1040, linked to the dev church 10282 inside the transaction) was rolled back. Run 1 added 18 users, 11 events, 147 donations, 25 paused gifts and 286 map rows. Run 2 added nothing. Ledger, ACH and Dates rows did not change, no receipt could be mailed, nothing was left in optioncmm, and the source database was unchanged.
  - Open: link the orgs per environment; decide on admins without an MM account (153 reported) and on the 418 legacy Pending donations (now Failed). Migrated gifts cannot be edited, so donors must create new ones. Image files are copied by hand.
- M3 / M4 (receipts and tax statements): built 2026-12-16, uncommitted in the MattMoney working tree.
  - Script `database/2026-12-16_Donor_Receipts.sql` (table `Donor.Receipt`, one additive index on `Donor.Donation`, 8 procedures). Applied to dev twice, both runs clean; a rolled-back check passed and left no data.
  - Receipts: one per completed donation, numbered per org (`DR-000001`), issued when the list is read and by the EXE step. Voided, returned and refunded donations show their status on the receipt. The receipt is re-printable as a PDF drawn in the browser (`@react-pdf/renderer`).
  - Mail: sent once, by the EXE step `DonorReceipts`, which is off by default (`DonorReceipts:Enabled` = false). The row is claimed before it is sent, so a receipt is never mailed twice. Only donations from the last 7 days are mailed. The EXE also needs an `SMTPMailConfig` section before it can send.
  - Statements: calendar year, from completed donations that were not voided or refunded. Gifts in kind are listed apart from the money total. A donor gets their own statement (My Giving tabs); an admin gets any donor of their own org (Administration > Receipts & Statements, server-paged).
  - Gates: backend build 0 errors and 746 warnings (baseline), none in the receipt files. Tests: 31 AdminService receipt tests, 6 menu tests and 76 EXE tests pass; only the 6 known failures remain. Frontend lint 0 errors and 3469 warnings (no more than the 3471 limit, none in the receipt files); the build passes.
  - Still open: the fiscal year (needs Parish fiscal year sync), the donor's address on the PDF, and turning the mail step on per environment.

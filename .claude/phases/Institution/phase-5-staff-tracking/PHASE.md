# Phase IN5 - Staff tracking

State: **In Progress** (2026-12-02; one helper; the Staff Details tabs wait for "IN3 fixes done", the owner report waits for "IN4 done") | Depends on: IN3 (`dbo.InstitutionStaff` rows with `PersonKey`, `Institution.usp_Staff_Manage` 727 end rule, `FeatureAccessFilter`, the Access tab of 728, the staff module of the `institution` app), IN4 (the owner report procedure and pages) | Design: `Doc/Migration/Institution/README.md` decisions IN9, IN11, IN14, IN25, IN29, IN30, IN31, section 5.5, section 9 item 3 | Script numbers: **737 to 695**

The six staff tracking records of IN29 (Safe Environment, Licences And Certifications, Catechist Certification, Role History, Years Of Service And Recognition, Exit), kept by the Admin or a person the Admin gave access (IN30: no self-service, no verify step), the Compliance Renewals page and dashboard card, the reminder e-mails, and the owner's safe-environment compliance report. No leave, no attendance (IN31); record keeping only (IN14).

## 1. Scope (items)

| Id | Item | Page (app `institution`) | API (Institution service) | DB | State |
|---|---|---|---|---|---|
| IN5-1 | Tables and lookups of section 5.5 | | | 737 lookups, 738 `dbo.InstitutionSafeEnvironment` + `dbo.fn_InstitutionSafeEnvironmentStatus`, 739 `Institution.StaffCredential` / `StaffRecognition` / `StaffExit` / `ComplianceReminderLog`, 740 menu features 11 and 12 | Built (not applied) |
| IN5-2 | Safe Environment (status Compliant / Due Soon / Expired / Not Cleared, copy) | Staff Details tab | `SafeEnvironment/*` (feature 11) | `Institution.usp_SafeEnvironment_Manage` (741) | Built (tab in Staff Details) |
| IN5-3 | Licences And Certifications (kinds 1 Licence, 2 Certification; copy) | Staff Details tab | `StaffCredential/*` (feature 12) | `Institution.usp_StaffCredential_Manage` (742) | Built (tab in Staff Details) |
| IN5-4 | Catechist Certification (kind 3: level, hours) | Staff Details tab | `StaffCredential/*` (feature 12) | 742 | Built (tab in Staff Details) |
| IN5-5 | Role History (read only, from the staff rows) and Years Of Service (gaps excluded) | Staff Details tab | `StaffRecognition/GetServiceRecord` (feature 3) | `Institution.usp_StaffRecognition_Manage` (743) action 6 | Built (tab in Staff Details) |
| IN5-6 | Recognition (awards; milestones 5 / 10 / 25 years suggested, the Admin confirms) | Staff Details tab | `StaffRecognition/*` (feature 3) | 743 | Built (tab in Staff Details) |
| IN5-7 | Exit (leaving date, reason, eligible to rehire; ends the current rows, login off) | Staff Details tab | `StaffExit/*` (feature 3) | `Institution.usp_StaffExit_Manage` (744) | Built (727 end rule reused; tab in Staff Details) |
| IN5-8 | Compliance Renewals page + dashboard card | `/compliance-renewals`, dashboard | `ComplianceRenewal/*` (feature 6) | `Institution.usp_ComplianceRenewal_Manage` (745) | Built |
| IN5-9 | Reminder e-mails (90 / 60 / 30 days and on the day) | | daily job `ComplianceReminderJob` | `Institution.usp_ComplianceReminder_Manage` (746) | Built |
| IN5-10 | Owner safe-environment compliance report (Diocese, Parish, Congregation) | owner apps | owner APIs / DPCommon `InstitutionCompliance` | `dbo.usp_InstitutionCompliance_Get` (747) | Built (page opened from each Institution Report) |
| IN5-11 | Tests and notes | | | `Source/Tests/Database/Institution/phase-5-staff-tracking/db-test-737-747-tracking.sql` | Built (db test written, not run) |

## 2. Design

### 2.1 Decisions taken in this phase

| # | Decision | Why |
|---|---|---|
| T1 | **Schema per IN11:** the safe-environment record is `dbo.InstitutionSafeEnvironment` (the owner portals read its status for their compliance report, IN5-10), with its status logic in one inline function `dbo.fn_InstitutionSafeEnvironmentStatus(@Today)` that the portal, the Compliance Renewals list and the owner report share. Everything only the portal reads is in schema `Institution`: `StaffCredential`, `StaffRecognition`, `StaffExit`, `ComplianceReminderLog`, the lookups `CredentialType` and `ExitReason`. README 5.5 wrote `Institution.SafeEnvironmentRecord`; IN11 wins because the owner reads it. | IN11, section 9 item 3 (the owner sees the status only). |
| T2 | **The tracking follows the person, not the staff row.** Each record keeps the `StaffId` it was entered on and `InstitutionId`; every read gathers the records of every live staff row of the same person in the institution (`dbo.InstitutionStaff.PersonKey`, kept joined by 727 when names / e-mail change). A role change (727 ends the row and adds a new one) therefore keeps the records. New index `IX_InstitutionStaff_PersonKey (InstitutionId, PersonKey) WHERE IsDeleted = 0` (738). | 5.5 "the tracking follows the person in that institution"; IN29 role history. |
| T3 | **One safe-environment record per person** (the last check and training; renewed by editing it, the copy replaced); history of earlier checks is not kept (section 9 item 2: last change only). Status: 4 Not Cleared (no record, check not Cleared, or no training date), 3 Expired (renewal due before today), 2 Due Soon (renewal due within 90 days, today included), 1 Compliant. Today is the UTC date (as 730). | IN29 statuses; one place of truth. |
| T4 | **Credentials** in one table with `CredentialKind` 1 Licence, 2 Certification, 3 Catechist / Religion Teacher Certification; `Institution.CredentialType` carries the kind of each type (`CredentialKind` NULL = Other, any kind). Seeded per 5.5. No lookup for training programmes or recognition titles (5.5 has free text there): the task's "training types / recognition kinds" are not tables. | 5.5. |
| T5 | **Module grants (IN9 asks for them: "the school secretary keeps Safe Environment and Licences").** Two grantable features without a sidebar entry: **11 Safe Environment** and **12 Licences And Certifications** (catechist certification included), Kind 2 under Staff (3) with no route, so `buildNav` never draws them and the Access tab (728 reads every grantable, active feature) offers them. Institution Admin Read/Write by default (740). Role History, Recognition and Exit stay on **Staff** (3). Compliance Renewals is feature **6** (already in 717, route `/compliance-renewals`). | IN9; the Access tab and the menu need no code change. |
| T6 | **Copies** follow the `InstitutionDocument` pattern: PDF, JPEG or PNG by extension AND first bytes, at most 5 MB, stored as `{GUID}{ext}` under `Doc_BasePath/StaffTracking/`, served only by an authorized download of the record's own feature, replaced file and deleted record's file removed by the service after the row. | Rule 0.18, A7 / A8 of IN3. |
| T7 | **Dashboard counts in a new procedure** (`Institution.usp_ComplianceRenewal_Manage` action 2, endpoint `ComplianceRenewal/GetComplianceSummary`, feature 6), not a new version of 730: the card is shown to those with Compliance Renewals, the rest of the dashboard to those with Dashboard. | Separate rights; 730 stays IN3's. |
| T8 | **Compliance Renewals list**: every safe-environment record and credential **of a current staff person** with a renewal date (renewal due on / expires on), kinds 1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist; window filter: 1 Overdue, 30 / 60 / 90 = due from today to today + N days, NULL = overdue and the next 90 days; paged, sorted, searched (name prefix) in SQL. | IN29, rule 0.28. |
| T9 | **Reminders**: one daily job (`ComplianceReminder:Enabled` false by default, `RunAt` 06:00, `RunOnStart`), the Donor `RecurringChargeJob` pattern. An item gets one reminder per threshold (90, 60, 30, 0 days left; the smallest threshold reached, so a missed day never sends two); the institution's Admins and the persons with View on feature 6 or the item's module (11 / 12) get one digest mail per institution; a threshold is recorded in `Institution.ComplianceReminderLog` (unique per item, due date, threshold) only after at least one mail of the institution was sent, so with `SendMailFlag` 0 nothing is recorded and nothing is lost. Overdue items are not reminded again (the list and the card show them). | Section 9 item 3; no duplicates. |
| T10 | **Recognition milestones**: `MilestoneYears` (5, 10, 25 or NULL) on the award; the service record answers the milestones reached by Years Of Service and not yet awarded; the Admin confirms by saving the award (one live award per person and milestone). | Section 9 item 3. |

## 3. Work breakdown

- [x] Phase files, `PHASES.md` IN5 row In Progress
- [x] Scripts 737 to 743, 745, 746 and their db test
- [x] Backend: SafeEnvironment, StaffCredential, StaffRecognition, ComplianceRenewal features, the reminder job, tests
- [x] Frontend: Compliance Renewals page, dashboard card
- [x] After "IN3 fixes done": 744 Exit (727 end rule), StaffExit feature, the Staff Details tabs
- [x] After "IN4 done": 747 owner report, DPCommon / owner pages
- [x] Build 0 / 0, tests, `npm run check`
- [ ] Apply the scripts (twice), db test, plan check (no database in the session)
- [ ] Architecture notes, `Doc/` (lead)

## 4. Definition of done

Scripts applied twice; build 0 warnings 0 errors; tests of every new controller, validator and service, access tests (no right refused, View cannot write, another institution's id not found); `npm run check` in every touched app; notes updated in both places; owner review.

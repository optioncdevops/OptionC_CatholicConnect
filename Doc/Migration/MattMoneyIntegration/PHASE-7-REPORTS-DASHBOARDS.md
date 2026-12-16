# Phase 7: Reports, export, dashboards

Branch: MattMoney `feature/donor-to-mattmoney`. Decision 7 of `GAP-ANALYSIS.md` (report pattern) had no owner answer; following the Donor legacy by default: **server paging, sorting and search, and a server XLSX export** (title, filters, totals) for the donor reports. MM's existing reports keep browser paging.

## Scope

| # | Item | What |
|---|---|---|
| D1 | Report base | One server XLSX export service in MM (reuse an existing library already referenced by MM if any), used by every donor report. |
| D2 | Donor reports | Donor list (joined-date filter), top donors, event-based, organization-based, family / individual, circle (phase 4), failed (phase 3), pledges (phase 5); each paged in SQL with the total in the same call. |
| D3 | Donor dashboard | Donor landing page: my giving this year, recurring gifts, pledges, upcoming events, circle invitations. |
| D4 | Admin fundraising dashboard | Funds raised, donors, retention, events, top donors; added beside MM's `MattMoneyDashboardController` KPIs for church Platform orgs. |

## Safety rules

- Every report is limited to the caller's org and rights; exports carry the same filters and limits as the screen.
- Export size capped; long exports refused with a clear message rather than timing out.

## Status

**Separation (2026-12-16), supersedes D3 and the index note below.**
- `IX_Users_BASE_Org_Permission` is no longer created and was dropped on dev.
- The role 5 landing change was reverted: donors keep `/Event-BillingSummary`, and Dashboard is a menu item after it.

Built 2026-12-16 in the MattMoney working tree (not committed). Dev only: the script is applied to dev and not to staging, pilot or production.

- **Database**: `database/2026-12-16_Donor_Reports.sql` (guarded, re-runnable, compatibility level 120). It holds nine `Donor.usp_Report_*` / `usp_Dashboard_*` procedures and four indexes (`IX_Donor_Donation_Report`, `IX_Donor_Donation_Failed`, `IX_Donor_Pledge_OrgCreated`, and a guarded `IX_Users_BASE_Org_Permission` on the legacy `dbo.Users_BASE`, created only when no index leads with OrganizationID). It was applied to dev twice; both runs were clean (15 batches). A rolled-back verification matched every expected figure and left no rows. The execution plans seek on the new indexes, but dev data is very thin (2 donors, 0 donations), so the plans still need a check on real volume.
- **D1**: `DonorReportExportService` uses BSoft.XlsxForge, which MM already references, so no package was added. Each sheet has a title, the applied filters, the column headers, the rows and a totals row. Cell text is written as values, never as formulas. Exports are capped at 10,000 rows; above that the API returns 422 with a clear message. The phase 6 survey report also exports, with a summary sheet and an answers sheet (one row per respondent).
- **D2**: `DonorReportController` (`/api/DonorReport/*`) provides the donor list (joined-date filter), top donors, donations (event, organization, family and individual, money or gifts), circles, failed donations (online or rejected cheques) and pledges. Each report is paged, sorted (whitelisted keys sent as column numbers) and searched in SQL, with the totals in the same call. Each report has an Export action.
- **D3**: `GET /api/DonorDashboard/GetMyDashboard` shows only the donor's own figures. A donor of a church Platform organization now lands on `/member/donor-dashboard`, which is also the first item of their menu. Other role 5 users keep `/Event-BillingSummary`.
- **D4**: `GET /api/DonorDashboard/GetFundraisingDashboard?year=` returns the yearly KPIs (including retention), the months, the top 5 donors and the top 5 events.
- **Access**: `[OrganizationType(Church)]`, plus the donor admin (Full or ReadOnly) for reports and D4, and the donor only for D3. Refusals happen before any database call.
- **Frontend**: the admin pages are Donor Reports (`/donor-reports`) and Fundraising Dashboard (`/fundraising-dashboard`). The donor page is Dashboard (`/member/donor-dashboard`). The phase 6 Survey Report page has an Export button. The donor event details page has an "Answer Survey" button, shown when the event offers a survey that the donor has not answered.
- **Tests**: `DonorReportTests` (58) and `MattMoneyMenuBuilderDonorReportsTests` pass. Only the 6 known failures remain.

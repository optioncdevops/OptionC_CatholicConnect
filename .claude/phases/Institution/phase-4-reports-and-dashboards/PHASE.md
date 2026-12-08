# Phase IN4 - Reports and dashboards

State: **In Progress** (2026-12-02; two helpers: A = Diocese, Parish, Congregation; B = ParishAcutis) | Depends on: IN0 (`dbo.Institution`, `InstitutionParish`, `InstitutionStaff`), IN1 (portal scope of `dbo.usp_Institution_Manage` v3, script 726; `Parish.fn_ParishInstitutions` 707; `Congregation.fn_PortalScope`), IN3 (`Institution.JobRole`, role category Head, IN32) | Design: `Doc/Migration/Institution/README.md` section 7, section 8 (IN4 row), decisions IN6, IN22, IN27, IN32 | Script numbers: helper A 734 to 676, helper B 737 to 681 (gaps closed by the lead)

An Institutions report and a dashboard card for each owner portal (Diocese, Parish, Congregation) from one shared procedure in `dbo` (DPCommon), and the all-dioceses read-only institution list and dashboard count for the platform admin (ParishAcutis). Scope always from the token (`UserContextData`); read only; names and roles only (no staff contact data).

## 1. Scope (items)

| Id | Item | Page | API | DB | Helper | State |
|---|---|---|---|---|---|---|
| IN4-1 | Diocese: Institution Report (paged, sorted, searched, filters, export, print) + dashboard card | app `diocese` `/reports/institutions` | Diocese API `InstitutionReport/*` (3) | `dbo.usp_InstitutionReport_Get` (734), menu 74 (735) | A | Built (not applied) |
| IN4-2 | Parish: Institution Report (relation owned / located in / supported) + dashboard card | app `parish` `/institution-report` | Parish API `InstitutionReport/*` (3) | 734, menu 128 (736) | A | Built (not applied) |
| IN4-3 | Congregation: Institution Report (with the diocese column) + dashboard tiles | app `congregation` `/institution-report` | Congregation API `InstitutionReport/*` (3) | 734 (no menu script) | A | Built (not applied) |
| IN4-4 | ParishAcutis: all-dioceses institution list (read only) + dashboard count | app `parish-acutis` | ParishAcutis API | helper B scripts | B | In Progress |
| IN4-5 | Tests and notes | | | | A, B | Not Started |

## 2. Design

### 2.1 Decisions taken in this phase

| # | Decision | Why |
|---|---|---|
| A1 | **One read procedure `dbo.usp_InstitutionReport_Get` (734)** for the three owner portals: 1 the report (page, then the total count), 2 the dashboard counts (one row, then the top 5 types and "Other"). The caller's scope is the rule of `dbo.usp_Institution_Manage` v3 (726), copied exactly (diocese: every kind of the diocese; parish: owned, located in or supported by the parish and its missions; congregation: kind 3 of the presences of `Congregation.fn_PortalScope`), computed once into a table variable with the three parish relation flags. | One scope rule, one place for the report and the card counts; the relation filter and the parish counts read the same flags. |
| A2 | **Head** = the current staff row (`DateTo` NULL, live) whose job role has category 1 Head (IN32), several: the earliest `DateFrom`, then Id; **Current Staff** = current live staff rows; **Staff Who Can Sign In** = those rows whose `Institution.InstitutionUser` row is active (the rule of 733). Head, staff and sign-in are computed for the page only and are not sortable. Status: Active = `IsActive` 1, Closed = 0 (closing sets it). | IN32; same counts as the Institution portal dashboard; a sortable computed column would read every row. |
| A3 | **Filter lists reuse `dbo.usp_Institution_Manage` action 6** (types and parishes, same scope) through `IInstitutionRepository.GetOptionsAsync`; the report service answers only the types and parishes (`GetInstitutionReportOptions`). | No second options action; a report reader needs no right on the Institutions page. |
| A4 | **DPCommon holds everything but the controllers**: `IInstitutionReportRepository` / repository, `IInstitutionReportService` / service, `InstitutionReportQueryDTOValidator`, `InstitutionReportQueryDTO`, results, `InstitutionReportLimits`. Each portal gets its own thin `InstitutionReportController` (GET `GetInstitutionReport`, `GetInstitutionReportSummary`, `GetInstitutionReportOptions`). | Diocese and Parish keep each report in its own controller (`CongregationReportController`, `MassRequestReportController`); the same shape in the Congregation API. |
| A5 | **Rights**: Diocese feature **74** "Institution Report" under 31 General Reports, `/reports/institutions` (735; Admin Read/Write in every diocese and the new-diocese template); Parish feature **128** "Institution Report" under 69 General Reports, `/institution-report` (736; Admin default row Read/Write; 127 is Report Settings on `origin/dev`); Congregation: **no new menu entry**: the report is the page `/institution-report` opened with View Report on the Institutions list, under the right of feature 8 Institutions, Provincial only, like that page. | IN27; the Congregation app shows no report anywhere (its Reports feature 14 is inactive, no page), so the report follows the Institutions page it belongs to. |
| A6 | **Export / print**: the export reads the whole filtered list page by page (`fetchAllPages`, page size 100 = `Constant.Paging.MaxPageSize`), the existing pattern of the report tables; no export action. Diocese uses its `ReportTable` (Print prints every row); Parish and Congregation use `DataTable` `exportAll` (CSV of every row; Print prints the page on screen). | The existing pattern; no second "all rows" endpoint. |
| A7 | **Dashboard cards call the summary endpoint from the dashboard page** (no change to the dashboard procedures); shown, and asked for, only when the role may read the report (Diocese 74, Parish 128) or the Institutions menu (Congregation 8). Every figure comes from the API. | The smaller change; a role without the report right never sees or asks for the counts. |
| A8 | **Pages**: Diocese `src/modules/reports/reports/pages/InstitutionReportPage.tsx` and Parish `src/modules/reports/reports/pages/InstitutionReportPage.tsx` (apps whose module is about reports keep the screens in `pages/`, F-1); Congregation `src/modules/congregation/institutions/reports/InstitutionReportPage.tsx` (F-1 report folder of the feature), `NAV_ACTIVE_FOR` keeps Institutions highlighted. | F-1, F-30. |
| A9 | **The old Diocese institution report stays**: `Diocese.usp_Report_Manage` action 7 (712) and `Report/GetInstitutionReport` are left in place; no menu entry links them since RC9 (script 422) and the new report replaces them. | Do not break the Reports page; removal is an open item. |

## 3. Work breakdown

- [x] Phase files, `PHASES.md` IN4 row In Progress (helper A)
- [x] IN4-1 Diocese report + card (helper A)
- [x] IN4-2 Parish report + card (helper A)
- [x] IN4-3 Congregation report + card (helper A)
- [ ] IN4-4 Acutis list + count (helper B)
- [ ] Build 0 / 0, tests, `npm run check` in every touched app
- [ ] Apply the scripts on a development database (twice), check script, plan check on 100,000 rows
- [ ] Architecture notes, `Doc/` (lead)
- [ ] `TEST.md`, review, close

## 4. Definition of done

Scripts applied twice; build 0 warnings 0 errors; tests of every new controller, validator and service, access tests (another owner's institution never listed, the scope from the token); `npm run check` in every touched app; notes updated in both places; owner review.

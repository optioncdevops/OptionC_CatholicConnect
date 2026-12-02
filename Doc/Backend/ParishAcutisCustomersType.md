# ParishAcutis: Customers Type, Bishop Name, Parish Priest and the dashboard (2026-11-30)

What changed for the Diocese Details and Parish Details pages of the Acutis portal (`Source/Frontend/parish-acutis`) and the ParishAcutis API:

- **Customers Type (Category)**: 1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed, on the Diocese and the Parish. It is a radio group on the add and edit forms (it replaces the Temporarily Closed switch) and a Category column in both grids. A diocese saved as Temporarily Closed is also closed (`IsClosed`), so the Diocese portal and the sign-in as the diocese behave as before.
- **Status** shows Active or Inactive in both grids (Inactive = Temporarily Closed; there is no separate active flag).
- **Bishop Name** (Diocese) and **Parish Priest** (Parish): optional names typed on the form and shown in the grid.
- **Sorting** on Mobile, Address, Email and Status (and Category, Bishop Name, Parish Priest) on both grids, in SQL.
- **Forms**: Start Date and Establishment Date are optional; Contact Details come above Address Details (on the Parish form they are now two sections); the Parish form no longer shows the Settings section (the online registration link, handled in the Parish portal) or the Pastor And Clergy section.
- **Parish Details** and **Diocese Details** have a Category radio filter (All and the four Customers Types) above the grid; the first grid column is headed Parish Code / Diocese Code.
- **Dashboard**: cards with the number of dioceses and parishes and their split by Customers Type (`Dashboard/GetDashboardSummary`).

Database: script `635_ParishAcutis_DioceseParish_CustomersType.sql`; notes: `.claude/architecture/ParishAcutis/{backend,database,frontend}.md`.

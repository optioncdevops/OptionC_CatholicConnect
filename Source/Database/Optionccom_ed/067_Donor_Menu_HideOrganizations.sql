-- Hides Organization Access Rights and Organizations from the SuperAdmin menu of the Donor app (owner decision 2026-11-26: the organisations, their access rights,
-- their logo and their CFR sync are kept in the Acutis portal (CHMS, ParishAcutis phase 11), which reads and writes this database). Menu only: the Donor pages, routes,
-- API and procedures stay as they are for now.
-- Rows of Donor.Menu_List set to IsDeleted = 1 for RoleId 1 (SuperAdmin): 104 'Organization Access Rights' (/organization-access-rights, seeded by 003) and
-- 109 'Organizations' (/organizations, seeded by 008). 103 'Add Organization' is already hidden by 046. The group 102 Administration keeps 105 General Settings and
-- 106 Default Survey, so it is not hidden.
-- The menu read (Donor.usp_Authentication_GetUser, 006) keeps only rows with IsDeleted = 0, so the entries leave the menu at the next sign-in.
-- To show them again: run 003 and 008 again (their MERGE brings IsDeleted back to 0); re-run 003 or 008 only together with this script otherwise.
-- Objects: none created; seed rows changed. ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003).
-- Depends on: 003, 008. Safe to run more than once: only rows not yet hidden are updated. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

UPDATE Donor.Menu_List
SET IsDeleted = 1
WHERE RoleId = 1
  AND Menu_Id IN (104, 109)
  AND IsDeleted = 0;

PRINT CONCAT(@@ROWCOUNT, ' SuperAdmin menu row(s) hidden (Organization Access Rights, Organizations).');
GO

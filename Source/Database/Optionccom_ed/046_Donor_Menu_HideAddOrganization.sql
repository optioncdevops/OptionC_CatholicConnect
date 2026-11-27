-- Hides Add Organization from the SuperAdmin menu of the Donor app (owner request, 2026-11-25: the Organizations page (menu 109,
-- /organizations, script 008) already has its own Add action). Menu only: the /add-organization page, its route, the API and the
-- procedures stay as they are and are still reached from the Organizations page.
-- Row of Donor.Menu_List (seeded by 003) set to IsDeleted = 1 for RoleId 1 (SuperAdmin): 103 'Add Organization' (/add-organization).
-- The group 102 Administration keeps 104 Organization Access Rights and 109 Organizations, so it is not hidden.
-- The menu read (Donor.usp_Authentication_GetUser, 006) keeps only rows with IsDeleted = 0, so the entry leaves the menu at the next sign-in.
-- To show it again: run 003 again (its MERGE brings IsDeleted back to 0); re-run 003 only together with this script otherwise.
-- Objects: none created; seed row changed. ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003).
-- Depends on: 003. Safe to run more than once: only a row not yet hidden is updated. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

UPDATE Donor.Menu_List
SET IsDeleted = 1
WHERE RoleId = 1
  AND Menu_Id = 103
  AND IsDeleted = 0;

PRINT CONCAT(@@ROWCOUNT, ' SuperAdmin menu row(s) hidden (Add Organization).');
GO

-- Hides the Default Survey and its Survey Report from the SuperAdmin menu of the Donor app (owner request, 2026-11-25: "remove the
-- default survey and survey report from the menu only"). Menu only: the pages (/default-survey, /default-survey-report), their routes,
-- the API and the procedures stay as they are and can still be opened by their address.
-- Rows of Donor.Menu_List (seeded by 003) set to IsDeleted = 1 for RoleId 1 (SuperAdmin):
--   106 'Default Survey' (/default-survey), 108 'Survey Report' (/default-survey-report), and 107 'Reports', the group whose only
--   entry was 108 (an empty group heading would otherwise stay in the menu).
-- The Admin entries (212 Survey Details, 222 Survey Report) and the Donor entry (308 Survey) are not touched.
-- The menu read (Donor.usp_Authentication_GetUser, 006) keeps only rows with IsDeleted = 0, so the entries leave the menu at the next sign-in.
-- To show them again: run 003 again (its MERGE brings IsDeleted back to 0); re-run 003 only together with this script otherwise.
-- Objects: none created; seed rows changed. ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003).
-- Depends on: 003. Safe to run more than once: only rows not yet hidden are updated. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

UPDATE Donor.Menu_List
SET IsDeleted = 1
WHERE RoleId = 1
  AND Menu_Id IN (106, 107, 108)
  AND IsDeleted = 0;

PRINT CONCAT(@@ROWCOUNT, ' SuperAdmin menu row(s) hidden (Default Survey, Reports, Survey Report).');
GO

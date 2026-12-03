-- The Admin sidebar entry "Charitable Organization Donation" is named "Charitable Donation" (owner request 2026-12-03).
--
-- Objects: Donor.Menu_List: Menu_Id 204 (RoleId 2), Menu_Name 'Charitable Organization Donation' -> 'Charitable Donation'. Route
-- (/charitable-organization-donation) and icon unchanged.
-- ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003). Plan check: a seek on (RoleId, Menu_Id).
-- Depends on: 003 (the menu). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;

UPDATE Donor.Menu_List SET Menu_Name = 'Charitable Donation'
WHERE RoleId = 2 AND Menu_Id = 204 AND Menu_Name = 'Charitable Organization Donation';
GO

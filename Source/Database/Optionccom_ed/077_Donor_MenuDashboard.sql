-- The first sidebar entry of every Donor role is named "Dashboard" instead of "Home" (owner request 2026-12-02): it opens the dashboard (/dashboard).
--
-- Objects: Donor.Menu_List: Menu_Id 101 (RoleId 1), 201 (RoleId 2) and 301 (RoleId 3), Menu_Name 'Home' -> 'Dashboard'. Route and icon unchanged.
-- ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003). Plan check: a seek on (RoleId, Menu_Id).
-- Depends on: 003 (the menu). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;

UPDATE Donor.Menu_List SET Menu_Name = 'Dashboard'
WHERE ((RoleId = 1 AND Menu_Id = 101) OR (RoleId = 2 AND Menu_Id = 201) OR (RoleId = 3 AND Menu_Id = 301)) AND Menu_Name = 'Home';
GO

-- Parish.ModuleFeature: the menu entries of the modules the owner dropped (Doc/Migration/ParishPortal/README.md P51, owner decision
-- 2026-11-13; removed from the menu by owner decision 2026-11-14, P65) are made inactive: 62 Mass Requests, 25 Facility Management with its
-- children 26 Buildings And Rooms, 27 Assets, 28 Request Form, 29 Maintenance, 108 Budget and 75 Mass Requests (General Reports).
-- An inactive feature is kept for its id (the legacy ids stay reserved) but is left out of the menu (Parish.usp_Authentication_GetUser,
-- script 055) and of the User Rights page, which also refuses a right on it (Parish.usp_UserRight_Manage, script 057). Their ModuleRight rows
-- are kept; nothing reads them while the feature is inactive. No API action carries these features.
-- Order: runs after 054_Parish_ModuleFeature.sql, whose MERGE seeds IsActive = 1 for these rows; a re-run of 054 must be followed by this script.
-- Depends on: 054_Parish_ModuleFeature.sql. Safe to run more than once. Run with sqlcmd -I.
-- No list procedure is added or changed: no plan check.

UPDATE Parish.ModuleFeature
SET IsActive = 0
WHERE Id IN (25, 26, 27, 28, 29, 62, 75, 108)
  AND IsActive = 1;
GO

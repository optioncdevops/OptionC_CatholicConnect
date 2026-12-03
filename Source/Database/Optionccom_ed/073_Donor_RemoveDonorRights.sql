-- Donor Rights removed (owner review 2026-12-01): an Admin no longer switches a donor's Donor access on a separate page; the Activate / Deactivate of
-- the user management (Donor Details) is used instead. The page, its route and the Donor/GetRights and Donor/SaveRights endpoints are removed from
-- the code in the same change.
--
-- Objects: Donor.Menu_List: Admin (RoleId 2) Menu_Id 223 'Donor Rights' (/donor-rights) set IsDeleted = 1.
-- Kept on purpose: Donor.usp_Donor_Manage ActionId 7 (rights list) and 8 (rights save) and the table type behind @AccessList stay in the procedure:
-- they sit in the middle of the ActionId sequence (rule 0.25: no renumbering, no reuse) and no code calls them any more. The column
-- IsDmsAccess keeps its values; a donor whose access was switched off before this script stays off until an Admin activates the account.
-- ActionIds: none. Indexes relied on: UX_Menu_List_RoleId_Menu_Id (003). Plan check: a seek on (RoleId, Menu_Id).
-- Depends on: 003 (the menu). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;

UPDATE Donor.Menu_List SET IsDeleted = 1 WHERE RoleId = 2 AND Menu_Id = 223 AND IsDeleted = 0;
GO

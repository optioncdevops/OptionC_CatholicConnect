-- Seminary Portal (owner request 2026-12-07): the Administration menu "Audit Log" (route /audit-log, Seminary.ModuleFeature Id 14) is taken out of the menu.
-- The row is switched off (IsActive = 0), not deleted: Seminary.ModuleRight rows that point at it stay valid (FK_SeminaryModuleRight_Feature), the id stays reserved for
-- the page once its API is built (switch it on again then), and Seminary.usp_Authentication_Manage ActionId 4 (the menu) already lists only IsActive = 1 rows, so no
-- procedure changes. The Seminary.AuditLog table and the rows the procedures write to it are untouched: only the menu entry goes.
-- Re-runnable: the UPDATE changes the row only while it is still active.
-- Depends on 614_Seminary_Setup.sql (Seminary.ModuleFeature.IsActive) and 623_Seminary_Authentication.sql (the row). Run against optionccom_parish with sqlcmd -C -I -b.

UPDATE Seminary.ModuleFeature
SET IsActive = 0
WHERE Id = 14 AND IsActive = 1;
GO

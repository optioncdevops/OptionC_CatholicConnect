-- =============================================================================================================
-- Script      : 913_Parish_ModuleFeature_DocumentCenter.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC1: the two menu items and their default rights.
--   Parish.ModuleFeature 320  Document Library (/document-library): a main item of the Administration section (header 2; ParentId NULL, Kind 1,
--                             SortOrder 48 like General Settings and Report Settings), icon FileText (a name of the shared navIcons map).
--   Parish.ModuleFeature 321  Documents Center (/documents): a child of 300 My Family (Kind 2, SortOrder 12 like Family Profile), no icon.
--   Default rights (Parish.ModuleRight, ParishId NULL = the default of every parish; a parish row overrides it; a right that exists is never changed):
--     320 Read/Write (AccessRight 1) for role 1 Admin and role 6 Pastor only (decision D1; the API also refuses a change by any other role);
--     321 Read Only (AccessRight 2) for every role that has at least one default right (decision D2: every parishioner of the parish reads it).
--   The script stops (THROW 50004) when 320 or 321 belongs to another row.
-- Indexes     : none new (Parish.ModuleRight is read by its existing indexes).
-- Plan check  : no procedure, no list.
-- Depends on  : 054_Parish_ModuleFeature.sql, 148_Parish_ModuleFeature_OwnerMenu.sql, 848_Parish_MemberPortal.sql (300 My Family).
-- Re-runnable : yes (NOT EXISTS). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 320)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (320, NULL, N'Document Library', 1, N'/document-library', N'FileText', 48, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 320 AND RoutePath = N'/document-library')
    THROW 50004, 'Parish.ModuleFeature 320 is used by another row: choose the next free id for Document Library.', 1;

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 321)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (321, 300, N'Documents Center', 2, N'/documents', NULL, 12, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 321 AND RoutePath = N'/documents')
    THROW 50004, 'Parish.ModuleFeature 321 is used by another row: choose the next free id for Documents Center.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, 320, 1
FROM (VALUES (1), (6)) AS d (RoleId)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = 320);

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, r.RoleId, 321, 2
FROM (SELECT DISTINCT mr.RoleId FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.FeatureId <> 321) AS r
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = r.RoleId AND mr.FeatureId = 321);

COMMIT TRANSACTION;
GO

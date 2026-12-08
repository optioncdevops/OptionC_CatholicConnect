-- =============================================================================================================
-- Script      : 736_Parish_ModuleFeature_InstitutionReport.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Institutions, phase IN4 item IN4-2 (Doc/Migration/Institution/README.md decision IN27): the Parish menu entry of the Institutions report.
--                 128 Institution Report   /institution-report   (Kind 2 under 69 General Reports; ParishFeature.InstitutionReport), SortOrder 97 (the same as 95 Tags, the
--                                                                last General Reports row: the menu orders by SortOrder, then Id, so it shows last in the group and no
--                                                                existing row moves).
--               Id 128: 127 is used by origin/dev (612_Parish_CertificateTemplate.sql, Report Settings); 128 is free on every remote branch (git grep, 2026-12-02).
--               Rights (Parish.ModuleRight; ParishId NULL is the default of every parish): Read/Write for role 1 Admin as the default row (IN27); other roles get a right on
--               User Rights. A right that exists is never changed.
-- Plan check  : none (no procedure, no list).
-- Depends on  : 054_Parish_ModuleFeature.sql.
-- Re-runnable : yes (MERGE and NOT EXISTS). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

MERGE Parish.ModuleFeature AS target
USING (VALUES (128, 69, N'Institution Report', 2, N'/institution-report', CAST(NULL AS nvarchar(50)), 97, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> ISNULL(source.ParentId, -1) OR target.Title <> source.Title OR target.Kind <> source.Kind
    OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
    OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

-- Read/Write for the Admin role (1), the default row of every parish.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 1, 128, 1
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 1 AND FeatureId = 128);

COMMIT TRANSACTION;
GO

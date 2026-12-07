-- =============================================================================================================
-- Script      : 734_Diocese_ModuleFeature_InstitutionReport.sql
-- Database    : optionccom_parish
-- Schema      : Diocese
-- Purpose     : Institutions, phase IN4 item IN4-1 (Doc/Migration/Institution/README.md decision IN27): the Diocese menu entry of the Institutions report.
--                 75 Institution Report   /reports/institutions (Kind 2 under 31 General Reports; DioceseFeature.InstitutionReport). It takes the SortOrder of 44 Pastor Transfer
--                                                           and sorts after it by Id (the menu is read ORDER BY SortOrder, Id), so no existing row is changed.
--               Id 75: the next free id after 74 (Seminaries, dev script 626; 73 is Institutions); checked 2026-12-07 against origin/dev.
--               Default rights, as every new Diocese feature (626): Read/Write for role 1 Admin in every live diocese and in the template a new diocese copies
--               (ParishAcutis.DioceseDefaultRight); other roles get a right on User Rights (IN27).
-- Plan check  : none (no procedure, no list).
-- Depends on  : 008_Diocese_ModuleFeature.sql, 029_ParishAcutis_DioceseDefaultRight.sql.
-- Re-runnable : yes (MERGE and NOT EXISTS). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Diocese.ModuleFeature WHERE Id = 44), 40);

BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (75, 31, N'Institution Report', 2, N'/reports/institutions')) AS source (Id, ParentId, Title, Kind, RoutePath)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> source.ParentId OR target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> source.RoutePath
                  OR target.Icon IS NOT NULL OR target.SortOrder <> @SortOrder OR target.IsActive = 0) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = NULL, SortOrder = @SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, NULL, @SortOrder);

-- Read/Write for the Admin role (1) in every live diocese.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.Id, 1, 75, 1
FROM dbo.Diocese AS d
WHERE d.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = 75);

-- The template a new diocese copies (ParishAcutis.usp_Diocese_Manage action 1).
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT 1, 75, 1
WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId = 75);

COMMIT TRANSACTION;
GO

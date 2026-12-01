-- Institutions, phase IN0 (Doc/Migration/Institution/README.md decision IN27): the Diocese menu entry of the institution register and its default rights.
--   73 Institutions    /institutions    (Kind 1, top level; DioceseFeature.Institutions). It takes the SortOrder of the retired Institutes entry (12, hidden by script 470) and sorts
--                                        after it by Id (the menu is read ORDER BY SortOrder, Id), so no existing row is changed.
-- Id 73: the ids 59 to 72 are used on this or other branches (checked 2026-11-27 with git grep on every remote branch; 67 is free but left alone next to the used block).
-- Default rights, as every new Diocese feature (464): Read/Write for role 1 Admin in every live diocese and in the template a new diocese copies (ParishAcutis.DioceseDefaultRight);
-- other roles get a right on User Rights (IN27).
-- No procedure, no list: no plan check. Depends on: 008_Diocese_ModuleFeature.sql, 029_ParishAcutis_DioceseDefaultRight.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Diocese.ModuleFeature WHERE Id = 12), 8);

BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (73, N'Institutions', 1, N'/institutions', N'School')) AS source (Id, Title, Kind, RoutePath, Icon)
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> source.RoutePath
                  OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> @SortOrder OR target.IsActive = 0) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = @SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, @SortOrder);

-- Read/Write for the Admin role (1) in every live diocese.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.Id, 1, 73, 1
FROM dbo.Diocese AS d
WHERE d.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = 73);

-- The template a new diocese copies (ParishAcutis.usp_Diocese_Manage action 1).
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT 1, 73, 1
WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId = 73);

COMMIT TRANSACTION;
GO

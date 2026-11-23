-- Religious Congregations, phase RC0 (README decision RC3, PHASE.md RC0.4): the Diocese menu group and its two menus, and their default rights.
--   70 Religious Congregations        group (Kind 1, no route), beside Institutes (12)
--   71 Religious Men Congregations    /religious-men-congregations    (Kind 2, parent 70; DioceseFeature.ReligiousMenCongregations)
--   72 Religious Women Congregations  /religious-women-congregations  (Kind 2, parent 70; DioceseFeature.ReligiousWomenCongregations)
-- Ids 45 to 58 are used in the development database by other work and are never used here. The three rows take the SortOrder of Institutes (12) and sort after it by Id (the
-- menu is read ORDER BY SortOrder, Id), so no existing row is changed, wherever Institutes stands in the menu of a database.
-- Default rights, the way the latest Diocese features were seeded (ids 45 to 58 in the development database, checked 2026-11-19): Read/Write for role 1 Admin in every live
-- diocese (Diocese.ModuleRight, routed features only) and in the template a new diocese copies (ParishAcutis.DioceseDefaultRight). Other roles get no row until the diocese
-- administrator grants one on User Rights (PHASES.md open item 1; RC6 adds the Congregation Superior role).
-- Depends on: 008_Diocese_ModuleFeature.sql, 029_ParishAcutis_DioceseDefaultRight.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Diocese.ModuleFeature WHERE Id = 12), 13);
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon) VALUES
    (70, NULL, N'Religious Congregations',       1, NULL,                               N'BookUser'),
    (71, 70,   N'Religious Men Congregations',   2, N'/religious-men-congregations',   NULL),
    (72, 70,   N'Religious Women Congregations', 2, N'/religious-women-congregations', NULL);

-- Two passes (the group, then its children) so the self foreign key is always satisfied.
MERGE Diocese.ModuleFeature AS target
USING (SELECT Id, ParentId, Title, Kind, RoutePath, Icon FROM @Feature WHERE ParentId IS NULL) AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> source.Kind OR target.RoutePath IS NOT NULL
                  OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'') OR target.SortOrder <> @SortOrder) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = source.Kind, RoutePath = NULL, Icon = source.Icon, SortOrder = @SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, source.Kind, NULL, source.Icon, @SortOrder);

MERGE Diocese.ModuleFeature AS target
USING (SELECT Id, ParentId, Title, Kind, RoutePath, Icon FROM @Feature WHERE ParentId IS NOT NULL) AS source
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, 0) <> source.ParentId OR target.Title <> source.Title OR target.Kind <> source.Kind
                  OR ISNULL(target.RoutePath, N'') <> source.RoutePath OR target.Icon IS NOT NULL OR target.SortOrder <> @SortOrder) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = NULL, SortOrder = @SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, NULL, @SortOrder);

-- Read/Write for the Admin role (1) in every live diocese, on the routed features only.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.Id, 1, f.Id, 1
FROM dbo.Diocese AS d
CROSS JOIN @Feature AS f
WHERE d.IsDeleted = 0 AND f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = f.Id);

-- The template a new diocese copies (ParishAcutis.usp_Diocese_Manage action 1).
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS x WHERE x.RoleId = 1 AND x.FeatureId = f.Id);
GO

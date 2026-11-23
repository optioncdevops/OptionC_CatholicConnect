-- Religious Congregations, phase RC0 (README 6.1, PHASE.md RC0.4): the two new Acutis menu features and their default right.
--   10 Congregations          /congregations          the global congregation master (ParishAcutisFeature.Congregations)
--   11 Congregation Requests  /congregation-requests  the review of the dioceses' requests (ParishAcutisFeature.CongregationRequests)
-- Both are top items (Kind 1) in the Administration section, placed after Parish: they take Parish's SortOrder and sort after it by Id (the menu is read ORDER BY SortOrder, Id),
-- so no existing row is changed.
-- Right: Read/Write for role 1 Acutis Admin only (ParishAcutis.Role, script 051); every other role has none until the User Rights screen grants it (PHASES.md open item 2).
-- Depends on: 020_ParishAcutis_ModuleFeature.sql, 051_ParishAcutis_UserDetails_Role.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 4), 4);
DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (10, N'Congregations',         N'/congregations',         N'Building'),
    (11, N'Congregation Requests', N'/congregation-requests', N'ClipboardCheck');

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> 1 OR ISNULL(target.RoutePath, N'') <> source.RoutePath
                  OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> @SortOrder) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = 1, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = @SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, 1, source.RoutePath, source.Icon, @SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);
GO

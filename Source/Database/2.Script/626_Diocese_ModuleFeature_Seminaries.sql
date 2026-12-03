-- Seminary Portal, owner side (URD 7.1, 7.13; owner decision 2026-11-30, the owner approved these menu rows): the Diocese menu entry of the diocese's seminaries and its default rights.
--   74 Seminaries    /seminaries    (Kind 1, top level; DioceseFeature.Seminaries). It takes the SortOrder of the Directory entry (13) and sorts after it by Id (the menu is read
--                                    ORDER BY SortOrder, Id), so no existing row is changed.
-- Id 74: 59 to 73 are used on this or other branches (73 Institutions on dev_institution; checked 2026-11-30 on every remote branch and in the database, MAX(Id) = 72).
-- Default rights, as every new Diocese feature (scripts 464, 611): Read/Write for role 1 Admin in every live diocese and in the template a new diocese copies
-- (ParishAcutis.DioceseDefaultRight); other roles get a right on User Rights.
-- Only new rows are inserted (MERGE / INSERT WHERE NOT EXISTS); no existing row, table or column is changed. No procedure, no list: no plan check.
-- Depends on: 008_Diocese_ModuleFeature.sql, 029_ParishAcutis_DioceseDefaultRight.sql. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Diocese.ModuleFeature WHERE Id = 13), 13);

BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (74, N'Seminaries', 1, N'/seminaries', N'GraduationCap')) AS source (Id, Title, Kind, RoutePath, Icon)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, source.Kind, source.RoutePath, source.Icon, @SortOrder);

-- Read/Write for the Admin role (1) in every live diocese.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT d.Id, 1, 74, 1
FROM dbo.Diocese AS d
WHERE d.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = d.Id AND mr.RoleId = 1 AND mr.FeatureId = 74);

-- The template a new diocese copies (ParishAcutis.usp_Diocese_Manage action 1).
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT 1, 74, 1
WHERE NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = 1 AND FeatureId = 74);

COMMIT TRANSACTION;
GO

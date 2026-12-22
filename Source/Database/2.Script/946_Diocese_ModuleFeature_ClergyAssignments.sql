-- Diocese menu: "Clergy Assignments" (owner request 2026-12-22, frontend prototype `modules/directory/clergy-assignments`, route /clergy-assignments).
--   Diocese.ModuleFeature 77 "Clergy Assignments", Kind 2, child of 13 Directory, no icon (a child is drawn without one), the SortOrder of 33 Transfer (19 in the menu of script 142; the
--   menu orders by SortOrder, then Id, so the new row comes right after Transfer). 33 Transfer (/pastor-transfer) stays: this script hides and renames nothing.
-- Rights: whoever has a right on 33 Transfer gets the same right on 77 (in every diocese: Diocese.ModuleRight; for a new diocese: the template
--   ParishAcutis.DioceseDefaultRight). A right that exists is never changed; rights are edited afterwards on the User Rights page.
-- The page answers from sample data (no API yet), so no right is checked on the server for this feature id yet.
-- The script stops, changing nothing, when 13 is not a group (it is titled Members before script 142 and Directory after it), 33 is not Transfer, or 77 belongs to another page.
-- Depends on 008 (menu 13 and 33; 142 only renames 13 to Directory), 094 (ParishAcutis.DioceseDefaultRight). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 13 AND Kind = 1 AND RoutePath IS NULL)
    THROW 50004, 'Diocese.ModuleFeature 13 is not the Directory group (a Kind 1 row without a route): run 008 first.', 1;

IF NOT EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 33 AND RoutePath = N'/pastor-transfer')
    THROW 50004, 'Diocese.ModuleFeature 33 is not Transfer (/pastor-transfer): the rights of Clergy Assignments are copied from it.', 1;

IF EXISTS (SELECT 1 FROM Diocese.ModuleFeature WHERE Id = 77 AND ISNULL(RoutePath, N'') <> N'/clergy-assignments')
    THROW 50004, 'Diocese.ModuleFeature 77 is used by another page: choose the next free id for Clergy Assignments.', 1;

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Diocese.ModuleFeature WHERE Id = 33), 19);

BEGIN TRANSACTION;

MERGE Diocese.ModuleFeature AS target
USING (VALUES (77, 13, N'Clergy Assignments', 2, N'/clergy-assignments', CAST(NULL AS nvarchar(50)), @SortOrder, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> source.ParentId OR target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> source.RoutePath
                  OR target.Icon IS NOT NULL OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

-- Existing dioceses: the right of each role on 33 Transfer.
INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight)
SELECT t.DioceseId, t.RoleId, 77, t.AccessRight
FROM Diocese.ModuleRight AS t
WHERE t.FeatureId = 33
  AND NOT EXISTS (SELECT 1 FROM Diocese.ModuleRight AS mr WHERE mr.DioceseId = t.DioceseId AND mr.RoleId = t.RoleId AND mr.FeatureId = 77);

-- New dioceses: the same rows in the template a new diocese copies.
INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT t.RoleId, 77, t.AccessRight
FROM ParishAcutis.DioceseDefaultRight AS t
WHERE t.FeatureId = 33
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dr WHERE dr.RoleId = t.RoleId AND dr.FeatureId = 77);

COMMIT TRANSACTION;
GO

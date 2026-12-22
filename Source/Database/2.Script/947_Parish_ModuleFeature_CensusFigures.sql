-- Parish menu: "Census Figures" in the Administration section (owner request 2026-12-22, frontend prototype `modules/administration/census-figures`, route /census-figures).
--   Parish.ModuleFeature 314 "Census Figures", Kind 1 (a top link, no parent), icon ClipboardList, the SortOrder of 65 General Settings (48 in the owner menu of script 148,
--   where it ends the Administration section with 117 Virtual Store, 118 Store Settings and 127 Report Settings); the menu orders by SortOrder, then Id, so the
--   new row comes after them. Taking the SortOrder of 65 keeps it inside Administration on a database whose menu order differs.
-- Rights: whoever has a right on 65 General Settings gets the same right on 314, as the default of a role (ParishId NULL) and in each parish that set its own right.
--   A right that exists is never changed; rights are edited afterwards on the User Rights page.
-- The page answers from sample data (no API yet), so no right is checked on the server for this feature id yet.
-- The script stops, changing nothing, when 65 is not General Settings or 314 belongs to another page.
-- Depends on 054 (menu and rights), 148 (owner menu). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 65 AND RoutePath = N'/general-settings')
    THROW 50004, 'Parish.ModuleFeature 65 is not General Settings (/general-settings): the rights of Census Figures are copied from it.', 1;

IF EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 314 AND ISNULL(RoutePath, N'') <> N'/census-figures')
    THROW 50004, 'Parish.ModuleFeature 314 is used by another page: choose the next free id for Census Figures.', 1;

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM Parish.ModuleFeature WHERE Id = 65), 48);

BEGIN TRANSACTION;

MERGE Parish.ModuleFeature AS target
USING (VALUES (314, CAST(NULL AS int), N'Census Figures', 1, N'/census-figures', N'ClipboardList', @SortOrder, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> source.Kind OR ISNULL(target.RoutePath, N'') <> source.RoutePath
                  OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

-- The role defaults and the rights set for a parish: the right of each role on 65 General Settings.
INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT t.ParishId, t.RoleId, 314, t.AccessRight
FROM Parish.ModuleRight AS t
WHERE t.FeatureId = 65
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE ISNULL(mr.ParishId, -1) = ISNULL(t.ParishId, -1) AND mr.RoleId = t.RoleId AND mr.FeatureId = 314);

COMMIT TRANSACTION;
GO

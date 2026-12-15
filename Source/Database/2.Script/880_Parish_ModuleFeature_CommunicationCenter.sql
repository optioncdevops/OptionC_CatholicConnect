-- Parish Communication Center on the menu (owner request 2026-12-14): the page /communication-center (script 698) gets its own top menu link, and the bell of the
-- top bar opens a menu of the newest unread notifications again, whose View More link opens the Communication Center.
-- Menu: Parish.ModuleFeature 139 "Communication Center" (/communication-center, Kind 1, top link, icon Megaphone, SortOrder 2: right after the Dashboard).
-- Default rights (ParishId NULL; a right that exists is never changed): Read/Write for Admin 1, Pastor 6, Staff 7, Member 10, Associate Pastor 11 and Assistant Pastor 12
-- (every signed-in user has the page). Every right stays editable on the User Rights page.
-- No procedure, no list, no new index: no plan check. Depends on 054_Parish_ModuleFeature.sql, 057_Parish_UserRight.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 139)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (139, NULL, N'Communication Center', 1, N'/communication-center', N'Megaphone', 2, 1);
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 139 AND RoutePath = N'/communication-center')
    THROW 50004, N'Parish.ModuleFeature 139 is used by another row: choose the next free id for Communication Center.', 1;
GO

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (1, 139, 1), (6, 139, 1), (7, 139, 1), (10, 139, 1), (11, 139, 1), (12, 139, 1)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
GO

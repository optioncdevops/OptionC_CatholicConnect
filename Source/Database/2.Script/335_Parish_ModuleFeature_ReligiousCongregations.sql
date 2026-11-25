-- Religious Congregations, phase RC5 (decision RC12, README sections 6.3 and 7.3): the Parish portal menu entry of the read-only page /religious-congregations.
--   Parish.ModuleFeature 113 Religious Congregations: Kind 1 (top-level page), route /religious-congregations, icon Church, SortOrder 12 (the same as 100 Institutions: the
--   menu orders by SortOrder, then Id, so it shows right after Institutions without moving any other row). 113 was the next free id in the database on 2026-11-20 (the
--   highest was 112 Notifications, seeded by another branch's script 148_Parish_ModuleFeature_OwnerMenu.sql).
--   Rights (Parish.ModuleRight; ParishId NULL is the default of every parish, a parish row overrides it), seeded the way script 148 seeded its new rows: every role and parish
--   row that has a right on the similar feature 100 Institutions gets the same right on 113 (today: roles 1, 6, 7, 11, 12 Read/Write, 10 Member Read Only). The page only
--   reads, so Read/Write and Read Only see the same. A right that exists is never changed; every right stays editable on the User Rights page.
-- No procedure, no list, no new index: no plan check. Depends on 054_Parish_ModuleFeature.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

MERGE Parish.ModuleFeature AS target
USING (VALUES (113, NULL, N'Religious Congregations', 1, N'/religious-congregations', N'Church', 12, 1)) AS source (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, -1) <> ISNULL(source.ParentId, -1) OR target.Title <> source.Title OR target.Kind <> source.Kind
    OR ISNULL(target.RoutePath, N'') <> ISNULL(source.RoutePath, N'') OR ISNULL(target.Icon, N'') <> ISNULL(source.Icon, N'')
    OR target.SortOrder <> source.SortOrder OR target.IsActive <> source.IsActive) THEN
    UPDATE SET ParentId = source.ParentId, Title = source.Title, Kind = source.Kind, RoutePath = source.RoutePath, Icon = source.Icon, SortOrder = source.SortOrder, IsActive = source.IsActive
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder, source.IsActive);

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT s.ParishId, s.RoleId, 113, s.AccessRight
FROM Parish.ModuleRight AS s
WHERE s.FeatureId = 100
  AND NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr
                  WHERE mr.FeatureId = 113 AND mr.RoleId = s.RoleId
                    AND (mr.ParishId = s.ParishId OR (mr.ParishId IS NULL AND s.ParishId IS NULL)));

COMMIT TRANSACTION;
GO
